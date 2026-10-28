using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using JetBrains.Annotations;

namespace Dfe.Acec.Web.Tests.Integration.Helpers;

public static class DocumentAsserts
{
    public static IDocument AssertBackLink(this IDocument document, string expectedLink)
    {
        var back = document.QuerySelector(".govuk-back-link") as IHtmlAnchorElement;
        Assert.NotNull(back);
        Assert.Contains(expectedLink, back.GetAttribute("href") ?? string.Empty);
        return document;
    }

    public static IDocument AssertCheckboxCount(this IDocument document, int expectedCount)
    {
        var checkboxes = document.QuerySelectorAll("input[type=checkbox]");
        Assert.Equal(expectedCount, checkboxes.Length);
        return document;
    }

    public static IDocument AssertRadioButtonCount(this IDocument document, int expectedCount)
    {
        var radios = document.QuerySelectorAll("input[type=radio]");
        Assert.Equal(expectedCount, radios.Length);
        return document;
    }

    [PublicAPI]
    public static IDocument AssertRadioChecked(this IDocument document, string name, string expectedValue)
    {
        var radios = document.QuerySelectorAll($"input[type=radio][name={name}]");
        Assert.NotEmpty(radios);

        var checkedRadio = Assert.Single(radios, radio => radio.HasAttribute("checked"));
        Assert.Equal(expectedValue, checkedRadio.GetAttribute("value"));
        return document;
    }

    public static IDocument AssertTextInput(this IDocument document)
    {
        var texts = document.QuerySelectorAll("input[type=text]");
        Assert.Single(texts);
        return document;
    }

    public static IDocument AssertDateInput(this IDocument document)
    {
        var texts = document.QuerySelectorAll(".govuk-date-input");
        Assert.Single(texts);
        return document;
    }

    public static IDocument AssertHeading(this IDocument document, string expectedHeading)
    {
        var headingText = document.QuerySelector("h1")?.TextContent.Trim();
        Assert.Equal(expectedHeading, headingText);
        return document;
    }

    public static IDocument AssertLegendIsPageHeading(this IDocument document)
    {
        var heading = Assert.Single(document.QuerySelectorAll("h1"));
        Assert.NotNull(heading.Closest("legend"));

        var headingText = heading.TextContent.Trim();
        var hiddenDuplicates = document
            .QuerySelectorAll(".govuk-visually-hidden")
            .Where(element => element.TextContent.Trim() == headingText);
        Assert.Empty(hiddenDuplicates);

        return document;
    }

    public static IDocument AssertValidationError(this IDocument document)
    {
        var errorMessage = document.QuerySelector(".govuk-error-message");
        Assert.NotNull(errorMessage);
        return document;
    }

    public static IElement AssertResultsSection(this IDocument document, string childName)
    {
        var resultsSection = document
            .QuerySelectorAll(".app-results-section")
            .SingleOrDefault(s => s.QuerySelector(".results-name")?.TextContent.Trim() == childName);

        Assert.NotNull(resultsSection);
        return resultsSection;
    }

    public static IDocument AssertNavigationBar(this IDocument document)
    {
        var header = document.HeaderElement();
        var nav = header.QuerySelector("section.govuk-service-navigation");
        Assert.NotNull(nav);

        var serviceName = nav
            .QuerySelector(".govuk-service-navigation__service-name a");
        Assert.NotNull(serviceName);

        var href = serviceName.GetAttribute("href");
        Assert.Equal("https://www.gov.uk/check-childcare-funding", href);

        return document;
    }

    public static IDocument AssertBetaBanner(this IDocument document)
    {
        var header = document.HeaderElement();
        var banner = header.QuerySelector(".govuk-phase-banner");
        Assert.NotNull(banner);

        var content = banner
            .QuerySelector(".govuk-phase-banner__content");
        Assert.NotNull(content);

        var tag = banner.QuerySelector(".govuk-tag");
        Assert.NotNull(tag);

        var text = tag.TextContent.Trim();
        Assert.Equal("Beta", text);

        var surveyLink = banner.QuerySelector(".govuk-phase-banner__text a");
        Assert.NotNull(surveyLink);

        var href = surveyLink.GetAttribute("href");
        const string expectedHref = "https://dferesearch.fra1.qualtrics.com/jfe/form/SV_8eotBOVwAQbdP8y";
        Assert.Equal(expectedHref, href);

        Assert.Equal("_blank", surveyLink.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", surveyLink.GetAttribute("rel"));

        return document;
    }

    [PublicAPI]
    public static IDocument AssertCookieBanner(this IDocument document)
    {
        var cookieBanner = document.QuerySelector(".govuk-cookie-banner");
        Assert.NotNull(cookieBanner);
        return document;
    }

    [PublicAPI]
    public static IDocument AssertNoCookieBanner(this IDocument document)
    {
        var cookieBanner = document.QuerySelector(".govuk-cookie-banner");
        Assert.Null(cookieBanner);
        return document;
    }

    [PublicAPI]
    public static IDocument AssertGtmTagCodePresent(this IDocument document)
    {
        var scripts = document.QuerySelectorAll("script");
        var gtmScript = scripts.FirstOrDefault(s => s.TextContent.Contains("googletagmanager.com/gtm.js"));

        // assert the GTM script loads
        Assert.NotNull(gtmScript);

        // assert Listener for our tag helper 'data-govg4-event' attribute loaded (and cover any refactor mistakes)
        Assert.Contains("DOMContentLoaded", gtmScript.TextContent);
        Assert.Contains("addEventListener('click'", gtmScript.TextContent); //make sure we are doing something on click
        Assert.Contains("data-govg4-event", gtmScript.TextContent); //make sure we are using the data-govg4-event
        Assert.Contains("JSON.parse", gtmScript.TextContent); //make sure we are parsing
        Assert.Contains("window['dataLayer'].push", gtmScript.TextContent); //make sure we are pushing to the datalayer
        return document;
    }

    [PublicAPI]
    public static IDocument AssertNoGtmTagCode(this IDocument document)
    {
        var scripts = document.QuerySelectorAll("script");
        var gtmScript = scripts.FirstOrDefault(s => s.TextContent.Contains("googletagmanager.com/gtm.js"));

        Assert.Null(gtmScript);
        return document;
    }

    [PublicAPI]
    public static IDocument AssertGroupHint(this IDocument document, string expectedHint)
    {
        var hint = document.QuerySelector(".govuk-fieldset > .govuk-hint");
        Assert.NotNull(hint);
        Assert.Equal(expectedHint, hint.TextContent.Trim());
        return document;
    }

    public static IDocument AssertMainContainsLink(this IDocument document, string expectedLink)
    {
        var link = document.QuerySelector($"main a[href='{expectedLink}']");
        Assert.NotNull(link);
        return document;
    }

    public static IDocument AssertFooterContainsLink(this IDocument document, string expectedLink)
    {
        var footer = FooterElement(document);
        var link = footer.QuerySelector($"a[href='{expectedLink}']");
        Assert.NotNull(link);
        return document;
    }

    private static IElement FooterElement(this IDocument document)
    {
        var footer = document.QuerySelector("body > footer");
        Assert.NotNull(footer);
        return footer;
    }

    private static IElement HeaderElement(this IDocument document)
    {
        var header = document.QuerySelector("body > header");
        Assert.NotNull(header);
        return header;
    }
}
