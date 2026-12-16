using Dfe.Acec.Web.Extensions;

namespace Dfe.Acec.Web.Tests.Integration.Helpers;

public class AnalyticsExtensionsTests
{
    [Theory]
    [InlineData("link")]
    [InlineData("tax_free_childcare")]
    [InlineData("fifteen_hours_for_disadvantaged_children_link")]
    [InlineData("tier2_scheme")]
    [InlineData("123_456")]
    public void IsSnakeCase_WithValidSnakeCase_ReturnsTrue(string input)
    {
        var result = input.IsSnakeCase();

        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("TaxFreeChildcare")]
    [InlineData("taxFreeChildcare")]
    [InlineData("tax_free_Childcare")]
    [InlineData("tax-free-childcare")]
    [InlineData("tax free childcare")]
    [InlineData("_leading_underscore")]
    [InlineData("trailing_underscore_")]
    [InlineData("double__underscore")]
    [InlineData("special!_char")]
    public void IsSnakeCase_WithInvalidStrings_ReturnsFalse(string? input)
    {
        var result = input.IsSnakeCase();

        Assert.False(result);
    }
}
