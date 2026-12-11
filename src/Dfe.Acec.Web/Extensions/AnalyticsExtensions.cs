using System.Text.RegularExpressions;

namespace Dfe.Acec.Web.Extensions;

public static partial class AnalyticsExtensions
{
    public static string ToAnalyticsSafe(this string original)
    {
        var lowered = original.Trim().ToLowerInvariant();
        var safe = InvalidCharsRegex().Replace(lowered, "-");
        return safe.Trim('-');
    }

    // Source-generated regex (.NET 7+) avoids runtime compilation overhead
    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex InvalidCharsRegex();
}
