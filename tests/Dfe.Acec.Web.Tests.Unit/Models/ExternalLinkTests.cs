using System.Diagnostics.CodeAnalysis;
using Dfe.Acec.Web.Models;

namespace Dfe.Acec.Web.Tests.Unit.Models;

public class ExternalLinkTests : IDisposable
{
    private readonly HttpClient _client = new();

    // This property is used by the [Theory(Skip)] below, but isn't counted as used
    [SuppressMessage("ReSharper", "UnusedMember.Global")]
    public static bool RunningInCi => Environment.GetEnvironmentVariable("CI") == "true";

    public void Dispose()
    {
        _client.Dispose();

        GC.SuppressFinalize(this);
    }

    [Theory(Skip = "These tests are only run in CI to avoid over-hitting the external sites", SkipUnless = "RunningInCi")]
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
        using var request = new HttpRequestMessage
        {
            Method = HttpMethod.Head,
            RequestUri = new Uri(link),
        };

        var result = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccessStatusCode);
    }
}
