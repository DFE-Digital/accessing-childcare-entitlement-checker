using Dfe.Acec.RulesEngine.Types;
using Dfe.Acec.Web.Controllers;
using Dfe.Acec.Web.Mappers;
using Dfe.Acec.Web.Models;
using Microsoft.Extensions.Localization;
using NSubstitute;

namespace Dfe.Acec.Web.Tests.Unit.Mappers;

public class EntitlementResponseMapperBaseTests
{
    private const string LocalizerBaseName = "TestBaseName";
    private const SchemeCode UnknownSchemeCode = (SchemeCode)999;

    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly TestEntitlementResponseMapper _mapper;

    public EntitlementResponseMapperBaseTests()
    {
        _localizerFactory = Substitute.For<IStringLocalizerFactory>();
        var localizer = Substitute.For<IStringLocalizer>();

        _localizerFactory.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(localizer);

        localizer[Arg.Any<string>()]
            .Returns(call =>
            {
                var key = call.Arg<string>();

                return new LocalizedString(
                    key,
                    key);
            });

        _mapper = new TestEntitlementResponseMapper(_localizerFactory, LocalizerBaseName);
    }

    [Fact]
    public void ConstructorCreatesLocalizerWithExpectedBaseNameAndAssembly()
    {
        var expectedAssemblyName = typeof(ResultsController).Assembly.GetName().Name!;

        _localizerFactory.Received(1).Create(LocalizerBaseName, expectedAssemblyName);
    }

    [Theory]
    [InlineData(SchemeCode.TaxFreeChildcare, 1)]
    [InlineData(SchemeCode.UniversalCreditChildcare, 2)]
    [InlineData(SchemeCode.ThirtyHoursForWorkingFamilies, 3)]
    [InlineData(SchemeCode.FifteenHoursForDisadvantagedChildren, 4)]
    [InlineData(SchemeCode.FifteenHoursUniversal, 5)]
    [InlineData(UnknownSchemeCode, int.MaxValue)]
    public void GetSchemeOrderReturnsExpectedOrder(SchemeCode schemeCode, int expectedOrder)
    {
        var result = TestEntitlementResponseMapper.InvokeGetSchemeOrder(schemeCode);

        Assert.Equal(expectedOrder, result);
    }

    [Theory]
    [InlineData(SchemeCode.TaxFreeChildcare, "TaxFreeChildcare_Name")]
    [InlineData(SchemeCode.FifteenHoursUniversal, "FifteenHoursUniversal_Name")]
    [InlineData(SchemeCode.FifteenHoursForDisadvantagedChildren, "FifteenHoursForDisadvantagedChildren_Name")]
    [InlineData(SchemeCode.UniversalCreditChildcare, "UniversalCreditChildcare_Name")]
    [InlineData(SchemeCode.ThirtyHoursForWorkingFamilies, "ThirtyHoursForWorkingFamilies_Name")]
    public void GetSchemeNameReturnsLocalizedName(SchemeCode schemeCode, string expectedName)
    {
        var result = _mapper.InvokeGetSchemeName(schemeCode);

        Assert.Equal(expectedName, result);
    }

    [Theory]
    [InlineData(SchemeCode.TaxFreeChildcare, ExternalLinks.GovUkTaxFreeChildcare)]
    [InlineData(SchemeCode.FifteenHoursUniversal, ExternalLinks.GovUkSchemeFreeChildcareThreeToFourYearOlds)]
    [InlineData(SchemeCode.FifteenHoursForDisadvantagedChildren, ExternalLinks.GovUkSchemeFreeChildcareTwoYearOlds)]
    [InlineData(SchemeCode.UniversalCreditChildcare, ExternalLinks.GovUkUniversalCredit)]
    [InlineData(SchemeCode.ThirtyHoursForWorkingFamilies, ExternalLinks.GovUkFreeChildcareIfWorking)]
    public void GetSchemeUrlReturnsExpectedUrl(SchemeCode schemeCode, string expectedUrl)
    {
        var result = TestEntitlementResponseMapper.InvokeGetSchemeUrl(schemeCode);

        Assert.Equal(expectedUrl, result);
    }

    [Theory]
    [InlineData(SchemeCode.TaxFreeChildcare, "TaxFreeChildcare_Description")]
    [InlineData(SchemeCode.FifteenHoursUniversal, "FifteenHoursUniversal_Description")]
    [InlineData(SchemeCode.FifteenHoursForDisadvantagedChildren, "FifteenHoursForDisadvantagedChildren_Description")]
    [InlineData(SchemeCode.UniversalCreditChildcare, "UniversalCreditChildcare_Description")]
    [InlineData(SchemeCode.ThirtyHoursForWorkingFamilies, "ThirtyHoursForWorkingFamilies_Description")]
    public void GetSchemeDescriptionReturnsLocalizedDescription(SchemeCode schemeCode, string expectedDescription)
    {
        var result = _mapper.InvokeGetSchemeDescription(schemeCode);

        Assert.Equal(expectedDescription, result);
    }

    [Theory]
    [InlineData(SchemeCode.TaxFreeChildcare, "tax_free_childcare")]
    [InlineData(SchemeCode.FifteenHoursUniversal, "fifteen_hours_universal")]
    [InlineData(SchemeCode.FifteenHoursForDisadvantagedChildren, "fifteen_hours_for_disadvantaged_children")]
    [InlineData(SchemeCode.UniversalCreditChildcare, "universal_credit_childcare")]
    [InlineData(SchemeCode.ThirtyHoursForWorkingFamilies, "thirty_hours_for_working_families")]
    public void GetSchemeAnalyticsNameReturnsExpectedAnalyticsName(SchemeCode schemeCode, string expectedName)
    {
        var result = TestEntitlementResponseMapper.InvokeGetSchemeAnalyticsName(schemeCode);

        Assert.Equal(expectedName, result);
    }

    [Fact]
    public void GetSchemeNameWithUnknownSchemeCodeThrowsArgumentOutOfRangeException()
    {
        AssertUnknownSchemeCode(() => _mapper.InvokeGetSchemeName(UnknownSchemeCode));
    }

    [Fact]
    public void GetSchemeUrlWithUnknownSchemeCodeThrowsArgumentOutOfRangeException()
    {
        AssertUnknownSchemeCode(() => TestEntitlementResponseMapper.InvokeGetSchemeUrl(UnknownSchemeCode));
    }

    [Fact]
    public void GetSchemeDescriptionWithUnknownSchemeCodeThrowsArgumentOutOfRangeException()
    {
        AssertUnknownSchemeCode(() => _mapper.InvokeGetSchemeDescription(UnknownSchemeCode));
    }

    [Fact]
    public void GetSchemeAnalyticsNameWithUnknownSchemeCodeThrowsArgumentOutOfRangeException()
    {
        AssertUnknownSchemeCode(() => TestEntitlementResponseMapper.InvokeGetSchemeAnalyticsName(UnknownSchemeCode));
    }

    private static void AssertUnknownSchemeCode(Action action)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(action);

        Assert.Equal("schemeCode", exception.ParamName);
        Assert.Equal(UnknownSchemeCode, exception.ActualValue);
        Assert.Contains("Unknown scheme code", exception.Message);
    }

    private sealed class TestEntitlementResponseMapper(
        IStringLocalizerFactory stringLocalizerFactory,
        string localizerBaseName)
        : EntitlementResponseMapperBase(stringLocalizerFactory, localizerBaseName)
    {
        public static int InvokeGetSchemeOrder(SchemeCode schemeCode) => GetSchemeOrder(schemeCode);
        public string InvokeGetSchemeName(SchemeCode schemeCode) => GetSchemeName(schemeCode);
        public static string InvokeGetSchemeUrl(SchemeCode schemeCode) => GetSchemeUrl(schemeCode);
        public string InvokeGetSchemeDescription(SchemeCode schemeCode) => GetSchemeDescription(schemeCode);
        public static string InvokeGetSchemeAnalyticsName(SchemeCode schemeCode) => GetSchemeAnalyticsName(schemeCode);
    }
}
