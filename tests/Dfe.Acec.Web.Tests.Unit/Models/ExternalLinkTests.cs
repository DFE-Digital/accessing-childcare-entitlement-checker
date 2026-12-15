using Dfe.Acec.Web.Models;

namespace Dfe.Acec.Web.Tests.Unit.Models;

public class ExternalLinkTests
{
    public static bool RunningInCI => Environment.GetEnvironmentVariable("CI") == "true";

    [Theory(Skip = "These tests are only run in CI to avoid over-hitting the external sites", SkipUnless = "RunningInCI")]
    [Trait("NightlyOnly", "true")]
    [InlineData(ExternalLinks.CitizensAdviceImmigrationBenefits)]
    [InlineData(ExternalLinks.FeedbackForm)]
    [InlineData(ExternalLinks.GovUk)]
    [InlineData(ExternalLinks.GovUkRoot)]
    [InlineData(ExternalLinks.GovUkAccessibilityStatement)]
    [InlineData(ExternalLinks.GovUkAdjustedNetIncome)]
    [InlineData(ExternalLinks.GovUkBreakfastClubs)]
    [InlineData(ExternalLinks.GovUkCrownCopyright)]
    [InlineData(ExternalLinks.GovUkEuEea)]
    [InlineData(ExternalLinks.GovUkFamilyHubLocalArea)]
    [InlineData(ExternalLinks.GovUkFreeChildcareIfWorking)]
    [InlineData(ExternalLinks.GovUkGetChildcare)]
    [InlineData(ExternalLinks.GovUkOpenLicence)]
    [InlineData(ExternalLinks.GovUkPrivacyInformation)]
    [InlineData(ExternalLinks.GovUkSchemeFreeChildcareThreeToFourYearOlds)]
    [InlineData(ExternalLinks.GovUkSchemeFreeChildcareTwoYearOlds)]
    [InlineData(ExternalLinks.GovUkStartPage)]
    [InlineData(ExternalLinks.GovUkSupportWhileYouStudy)]
    [InlineData(ExternalLinks.GovUkTaxFreeChildcare)]
    [InlineData(ExternalLinks.GovUkUniversalCredit)]
    public async Task LinkReturnsSuccessfulStatusCode(string link)
    {
        using var httpClient = new HttpClient();
        using var request = new HttpRequestMessage
        {
            Method = HttpMethod.Head,
            RequestUri = new Uri(link),
        };

        var result = await httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccessStatusCode);
    }
}
