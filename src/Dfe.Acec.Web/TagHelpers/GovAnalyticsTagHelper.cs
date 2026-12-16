using System.Text.Json;
using Dfe.Acec.Web.Extensions;
using Dfe.Acec.Web.Models.Analytics;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Dfe.Acec.Web.TagHelpers;

public abstract class GovTagHelperBase : TagHelper
{
    [EditorRequired]
    [HtmlAttributeName("govg4-tool-name")]
    public string ToolName { get; set; } = string.Empty;

    [EditorRequired]
    [HtmlAttributeName("govg4-section")]
    public string Section { get; set; } = string.Empty;

    [HtmlAttributeName("govg4-action")]
    public string Action { get; set; } = string.Empty;

    [HtmlAttributeName("govg4-ui-text")]
    public string UiText { get; set; } = string.Empty;

    [HtmlAttributeName("govg4-type")]
    public string Type { get; set; } = string.Empty;

    [HtmlAttributeName("govg4-metric-name")]
    public string? MetricName { get; set; }

    [HtmlAttributeName("govg4-metric-value")]
    public int? MetricValue { get; set; }

    private string _attributeName = "govg4";

    protected abstract GovEventPayload CreatePayload();

    private static readonly JsonSerializerOptions
        _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var g4Attributes = output.GetGovG4Attributes();
        var attribute = g4Attributes.FirstOrDefault(x => GovG4EventAttributes.All.Contains(x.Name))
             ?? throw new InvalidOperationException("All G4 event tag helpers must be triggered by a 'govg4-event-name' attribute.");

        _attributeName = attribute.Name;
        await ResolveDefaultsAsync(context, output);
        Validate();
        var payload = CreatePayload();
        var json = JsonSerializer.Serialize(payload, payload.GetType(), _jsonOptions);
        output.Attributes.SetAttribute("data-govg4-event", json);

        CleanupDom(output);
    }

    private async Task ResolveDefaultsAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (string.IsNullOrWhiteSpace(UiText))
        {
            var childContent = await output.GetChildContentAsync();
            UiText = System.Net.WebUtility.HtmlDecode(childContent.GetContent()).Trim();

            if (UiText.ContainsHtml())
            {
                throw new GovAnalyticsMissingParameterException(
                    $"'{_attributeName}' inferred 'govg4-ui-text' from child content containing HTML ('{UiText}'). Please specify 'govg4-ui-text' explicitly.");
            }
        }

        if (string.IsNullOrWhiteSpace(Type))
        {
            Type = ResolveDefaultType(context.TagName);
        }
    }

    protected virtual void Validate()
    {

        if (string.IsNullOrWhiteSpace(Section))
        {
            throw new GovAnalyticsMissingParameterException(
                $"'{_attributeName}' requires 'govg4-section'.");
        }

        if (string.IsNullOrWhiteSpace(Action))
        {
            throw new GovAnalyticsMissingParameterException(
                "Analytics attribute requires 'govg4-action' and 'govg4-ui-text'");
        }

        if (Action.Contains(' ') || !Action.Equals(Action, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new GovAnalyticInvalidParameterException("Analytics attribute 'govg4-action' must use snake case");
        }

        var hasMetricName = !string.IsNullOrWhiteSpace(MetricName);
        var hasMetricValue = MetricValue is not null;

        if (hasMetricName && !hasMetricValue)
        {
            throw new GovAnalyticsMissingParameterException(
                "When setting 'govg4-metric-name', you must also provide 'govg4-metric-value'.");
        }
        if (!hasMetricName && hasMetricValue)
        {
            throw new GovAnalyticsMissingParameterException(
                "When setting 'govg4-metric-value', you must also provide 'govg4-metric-name'.");
        }
    }

    // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
    protected virtual string ResolveDefaultType(string tagName) => tagName?.ToLowerInvariant() ?? "none";


    private static void CleanupDom(TagHelperOutput output)
    {
        // Clean up helper attributes so they aren't rendered into the raw DOM
        var attributesToRemove = output.GetGovG4Attributes().ToList();
        foreach (var tagHelperAttribute in attributesToRemove)
        {
            output.Attributes.Remove(tagHelperAttribute);
        }

    }

    public class GovAnalyticsMissingParameterException(string message) : InvalidOperationException("[GovAnalytics] " + message);
    public class GovAnalyticInvalidParameterException(string message) : InvalidOperationException("[GovAnalytics] " + message);

}
