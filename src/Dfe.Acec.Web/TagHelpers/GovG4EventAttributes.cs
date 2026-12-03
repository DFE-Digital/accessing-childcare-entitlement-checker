using System.Collections.Frozen;

namespace Dfe.Acec.Web.TagHelpers;

public static class GovG4EventAttributes
{
    public const string Impression = "govg4-impression";
    public const string Navigation = "govg4-navigation";
    public const string Interaction = "govg4-select-content";

    public static FrozenSet<string> All { get; } = new[]
    {
        Impression,
        Navigation,
        Interaction
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
}
