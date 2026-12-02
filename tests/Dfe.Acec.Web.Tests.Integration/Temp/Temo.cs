using System.Net;
using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Dfe.Acec.Web.Models;
using Dfe.Acec.Web.Models.BornChildDetails;
using Dfe.Acec.Web.Services;
using Dfe.Acec.Web.Tests.Integration.Fixtures;
using Dfe.Acec.Web.Tests.Integration.Helpers;

namespace Dfe.Acec.Web.Tests.Integration;

public class Ga4InventoryExporterTests(IntegrationTestFixture factory) : IClassFixture<IntegrationTestFixture>
{
    [Fact(Skip = "Run manually to export GA4 tracking CSV for analyst")]
    public async Task ExportElementInventoryToCsv()
    {
        var routes = RouteHelper.GetEndpointsExcept(factory, "GET", ["/throw", "/robots.txt"]);

        var state = new JourneyState
        {
            Children = new Dictionary<string, Child>
            {
                ["1"] = new("1", "Child 1")
                {
                    BirthStatus = BirthStatus.Born,
                    BirthDate = new DateOnly(2020, 1, 1),
                    ChildSupportOptions = [ChildSupport.NoneOfTheseApply]
                }
            },
            UserAge = AgeRange.UnderEighteen,
            WorkStatus = [WorkStatusOption.Employee],
            HasPartner = true,
            PartnerAge = AgeRange.UnderEighteen,
            PartnerWorkStatus = [WorkStatusOption.Employee],
        };

        var sb = new StringBuilder();
        sb.AppendLine(ToCsvRow([
            "Page URL",
            "Page Title",
            "HTML Tag",
            "Selector Hint",
            "Track? (Y/N)",
            "Event Attribute (govg4-*)",
            "event_name",
            "tool_name",
            "section",
            "action",
            "ui_text",
            "type",
            "outcome",
            "response",
            "metric_name",
            "metric_value",
            "PII Risk? (Y/N + Notes)",
            "Analyst Notes"
        ]));

        foreach (var url in routes)
        {
            await using var host = factory.CreateClientWithJourneyState(state);
            using var client = host.CreateClient();
            var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
            if (!response.IsSuccessStatusCode) continue;

            var document = await HtmlHelpers.ParseHtmlAsync(response.Content);
            var pageTitle = NormalizeWhitespace(document.QuerySelector("h1")?.TextContent ?? document.Title ?? url);

            var candidates = document.QuerySelectorAll(
                "main a, main button, main input:not([type='hidden']), main select, main textarea, main summary, main .govuk-error-summary, main h2, main h3");

            foreach (var el in candidates)
            {
                var tag = el.TagName.ToLowerInvariant();
                var uiText = ResolveUiText(document, el);
                var existingJson = el.GetAttribute("data-govg4-event");
                var existing = existingJson is not null
                    ? JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(existingJson)
                    : null;

                sb.AppendLine(ToCsvRow([
                    url,
                    pageTitle,
                    tag,
                    BuildSelectorHint(el),
                    existing is not null ? "Y (Existing)" : "",
                    InferAttributeHint(el, existing),
                    GetJsonVal(existing, "event_name"),
                    GetJsonVal(existing, "tool_name") is { Length: > 0 } t ? t : "childcare_eligibility_checker",
                    GetJsonVal(existing, "section") is { Length: > 0 } s ? s : url.Trim('/').Replace("-", "_"),
                    GetJsonVal(existing, "action"),
                    GetJsonVal(existing, "ui_text") is { Length: > 0 } u ? u : uiText,
                    GetJsonVal(existing, "type") is { Length: > 0 } tp ? tp : InferElementType(el),
                    GetJsonVal(existing, "outcome"),
                    GetJsonVal(existing, "response"),
                    GetJsonVal(existing, "metric_name"),
                    GetJsonVal(existing, "metric_value"),
                    AssessPiiRisk(el, uiText),
                    ""
                ]));
            }
        }

        var outputPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            $"ga4-event-inventory-{DateTime.UtcNow:yyyyMMdd}.csv");

        // UTF-8 with BOM ensures special characters (£, –, ’) open cleanly in both Google Sheets and Excel
        await File.WriteAllTextAsync(outputPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string ToCsvRow(IEnumerable<string> fields) =>
        string.Join(',', fields.Select(EscapeCsvField));

    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        // Guard against spreadsheet formula injection if UI text starts with =, +, -, or @
        if (value[0] is '=' or '+' or '-' or '@')
            value = $"'{value}";

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }

    private static string ResolveUiText(IDocument doc, IElement el)
    {
        if (el.TagName.Equals("INPUT", StringComparison.OrdinalIgnoreCase) && el.Id is { Length: > 0 } id)
        {
            var label = doc.QuerySelector($"label[for='{id}']");
            if (label is not null) return NormalizeWhitespace(label.TextContent);
        }

        return NormalizeWhitespace(el.TextContent);
    }

    private static string InferElementType(IElement el) => el.TagName.ToLowerInvariant() switch
    {
        "a" => el.ClassList.Contains("govuk-button") ? "button" : "link",
        "button" => "button",
        "input" => el.GetAttribute("type") ?? "input",
        "summary" => "details",
        "h2" or "h3" => "heading",
        _ => el.TagName.ToLowerInvariant()
    };

    private static string InferAttributeHint(IElement el, Dictionary<string, JsonElement>? existing)
    {
        if (existing is not null && existing.TryGetValue("event_name", out var ev))
            return $"Already set ({ev})";

        if (el.ClassList.Contains("govuk-error-summary")) return "govg4-form-error";
        if (el.TagName.Equals("A", StringComparison.OrdinalIgnoreCase)) return "govg4-navigation";
        if (el.TagName.Equals("BUTTON", StringComparison.OrdinalIgnoreCase)) return "govg4-select-content";
        if (el.TagName.Equals("H2", StringComparison.OrdinalIgnoreCase) || el.TagName.Equals("H3", StringComparison.OrdinalIgnoreCase))
            return "govg4-impression (optional)";

        return "";
    }

    private static string AssessPiiRisk(IElement el, string uiText)
    {
        var inputType = el.GetAttribute("type")?.ToLowerInvariant();
        var nameOrId = $"{el.GetAttribute("name")} {el.Id} {uiText}".ToLowerInvariant();

        if (inputType is "text" or "email" or "tel" or "date" || el.TagName.Equals("TEXTAREA", StringComparison.OrdinalIgnoreCase))
            return "HIGH - Free-text/date input (never send raw input value)";

        if (nameOrId.Contains("name") || nameOrId.Contains("birth") || nameOrId.Contains("due") ||
            nameOrId.Contains("postcode") || nameOrId.Contains("salary") || nameOrId.Contains("earning") ||
            nameOrId.Contains("benefit") || nameOrId.Contains("credit"))
            return "MEDIUM - Sensitive demographic/financial attribute (review label/action)";

        return "LOW";
    }

    private static string BuildSelectorHint(IElement el)
    {
        if (el.Id is { Length: > 0 } id) return $"#{id}";
        if (el.GetAttribute("name") is { Length: > 0 } name) return $"[name='{name}']";
        if (el.GetAttribute("href") is { Length: > 0 } href) return $"a[href='{href}']";
        return el.ClassName is { Length: > 0 } cls ? $".{cls.Split(' ')[0]}" : el.TagName.ToLowerInvariant();
    }

    private static string GetJsonVal(Dictionary<string, JsonElement>? dict, string key) =>
        dict is not null && dict.TryGetValue(key, out var val) ? val.ToString() : "";

    private static string NormalizeWhitespace(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    public async Task ExportElementInventoryToHtml()
    {
        var routes = RouteHelper.GetEndpointsExcept(factory, "GET", ["/throw", "/robots.txt"]);

        var state = new JourneyState
        {
            Children = new Dictionary<string, Child>
            {
                ["1"] = new("1", "Child 1")
                {
                    BirthStatus = BirthStatus.Born,
                    BirthDate = new DateOnly(2020, 1, 1),
                    ChildSupportOptions = [ChildSupport.NoneOfTheseApply]
                }
            },
            UserAge = AgeRange.UnderEighteen,
            WorkStatus = [WorkStatusOption.Employee],
            HasPartner = true,
            PartnerAge = AgeRange.UnderEighteen,
            PartnerWorkStatus = [WorkStatusOption.Employee],
        };

        var rowsHtml = new StringBuilder();
        string? cssLinks = null;

        foreach (var url in routes)
        {
            await using var host = factory.CreateClientWithJourneyState(state);
            using var client = host.CreateClient();
            var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
            if (!response.IsSuccessStatusCode) continue;

            var document = await HtmlHelpers.ParseHtmlAsync(response.Content);

            // Grab the app's <link rel="stylesheet"> tags once and inline their CSS so the HTML file is 100% self-contained
            if (cssLinks is null)
            {
                var cssBuilder = new StringBuilder();
                foreach (var link in document.QuerySelectorAll("link[rel='stylesheet']"))
                {
                    var href = link.GetAttribute("href");
                    if (string.IsNullOrEmpty(href)) continue;
                    var cssResp = await client.GetAsync(href, TestContext.Current.CancellationToken);
                    if (cssResp.IsSuccessStatusCode)
                    {
                        cssBuilder.AppendLine("<style>");
                        cssBuilder.AppendLine(await cssResp.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
                        cssBuilder.AppendLine("</style>");
                    }
                }
                cssLinks = cssBuilder.ToString();
            }

            var pageTitle = NormalizeWhitespace(document.QuerySelector("h1")?.TextContent ?? document.Title ?? url);

            var candidates = document.QuerySelectorAll(
                "main a, main button, main input:not([type='hidden']), main select, main textarea, main summary, main .govuk-error-summary, main h2, main h3");

            foreach (var el in candidates)
            {
                var tag = el.TagName.ToLowerInvariant();
                var uiText = ResolveUiText(document, el);
                var existingJson = el.GetAttribute("data-govg4-event");
                var existing = existingJson is not null
                    ? JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(existingJson)
                    : null;

                var previewHtml = RenderContextSnippetWithHighlight(el);

                var cells = new[]
                {
                    $"<div style='zoom:0.65; max-width:420px; padding:8px; background:#fff; border:1px solid #b1b4b6;'>{previewHtml}</div>",
                    Encode(url),
                    Encode(pageTitle),
                    Encode(tag),
                    Encode(BuildSelectorHint(el)),
                    Encode(existing is not null ? "Y (Existing)" : ""),
                    Encode(InferAttributeHint(el, existing)),
                    Encode(GetJsonVal(existing, "event_name")),
                    Encode(GetJsonVal(existing, "tool_name") is { Length: > 0 } t ? t : "childcare_eligibility_checker"),
                    Encode(GetJsonVal(existing, "section") is { Length: > 0 } s ? s : url.Trim('/').Replace("-", "_")),
                    Encode(GetJsonVal(existing, "action")),
                    Encode(GetJsonVal(existing, "ui_text") is { Length: > 0 } u ? u : uiText),
                    Encode(GetJsonVal(existing, "type") is { Length: > 0 } tp ? tp : InferElementType(el)),
                    Encode(GetJsonVal(existing, "outcome")),
                    Encode(GetJsonVal(existing, "response")),
                    Encode(GetJsonVal(existing, "metric_name")),
                    Encode(GetJsonVal(existing, "metric_value")),
                    Encode(AssessPiiRisk(el, uiText)),
                    ""
                };

                rowsHtml.AppendLine("<tr>" + string.Join("", cells.Select(c => $"<td>{c}</td>")) + "</tr>");
            }
        }

        var html = $$"""
            <!DOCTYPE html>
            <html class="govuk-template">
            <head>
            <meta charset="utf-8" />
            {{cssLinks}}
            <style>
                body { margin: 16px; background: #fff; font-family: Arial, sans-serif; }
                table.inv { border-collapse: collapse; font-size: 12px; width: 100%; }
                table.inv th, table.inv td { border: 1px solid #ccc; padding: 8px; vertical-align: middle; text-align: left; }
                table.inv th { background: #f3f2f1; font-weight: bold; position: sticky; top: 0; z-index: 10; }
            </style>
            </head>
            <body class="govuk-template__body js-enabled govuk-frontend-supported">
            <table class="inv">
                <thead>
                    <tr>
                        <th>Visual Render</th>
                        <th>Page URL</th>
                        <th>Page Title</th>
                        <th>HTML Tag</th>
                        <th>Selector Hint</th>
                        <th>Track? (Y/N)</th>
                        <th>Event Attribute (govg4-*)</th>
                        <th>event_name</th>
                        <th>tool_name</th>
                        <th>section</th>
                        <th>action</th>
                        <th>ui_text</th>
                        <th>type</th>
                        <th>outcome</th>
                        <th>response</th>
                        <th>metric_name</th>
                        <th>metric_value</th>
                        <th>PII Risk? (Y/N + Notes)</th>
                        <th>Analyst Notes</th>
                    </tr>
                </thead>
                <tbody>
                    {{rowsHtml}}
                </tbody>
            </table>
            </body>
            </html>
            """;

        var outputPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            $"ga4-event-inventory-{DateTime.UtcNow:yyyyMMdd}.html");

        await File.WriteAllTextAsync(outputPath, html, Encoding.UTF8);
    }

    private static string RenderContextSnippetWithHighlight(IElement el)
    {
        var originalStyle = el.GetAttribute("style");
        el.SetAttribute("style", $"{originalStyle}; outline: 4px solid #d4351c !important; outline-offset: 2px;");

        // Grab the nearest form group, fieldset, details box, or fallback to the element itself
        var container = el.Closest(".govuk-form-group, fieldset, .govuk-error-summary, .govuk-details, .govuk-inset-text") ?? el;
        var snippet = container.OuterHtml;

        // Restore original style so subsequent elements in the same container don't stay highlighted
        if (originalStyle is null)
            el.RemoveAttribute("style");
        else
            el.SetAttribute("style", originalStyle);

        return snippet;
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "");
}
