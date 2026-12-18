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

    public static IEnumerable<TheoryDataRow<string>> AllExternalLinks =>
        typeof(ExternalLinks)
            .GetFields()
            .Select(info => info.GetValue(null))
            .Where(link => link != null)
            .Select(link => new TheoryDataRow<string>(link as string ?? ""));

    [Theory(Skip = "These tests are only run in CI to avoid over-hitting the external sites", SkipUnless = "RunningInCi")]
    [Trait("NightlyOnly", "true")]
    [MemberData(nameof(AllExternalLinks))]
    public async Task LinkReturnsSuccessfulStatusCode(string link)
    {
        // Don't love having this here but it should never get triggered
        if (string.IsNullOrEmpty(link))
        {
            Assert.Fail("Something went wrong parsing Links");
        }

        using var request = new HttpRequestMessage(method: HttpMethod.Head, requestUri: new Uri(link));

        var result = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccessStatusCode);
    }
}
