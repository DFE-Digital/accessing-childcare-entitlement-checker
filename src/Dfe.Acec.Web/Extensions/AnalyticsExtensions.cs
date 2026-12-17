using System.Text.RegularExpressions;

namespace Dfe.Acec.Web.Extensions;

public static partial class AnalyticsExtensions
{
    [GeneratedRegex("^[a-z0-9]+(?:_[a-z0-9]+)*$")]
    private static partial Regex SnakeCaseRegex();

    public static bool IsSnakeCase(this string? original) =>
        !string.IsNullOrEmpty(original) && SnakeCaseRegex().IsMatch(original);
}
