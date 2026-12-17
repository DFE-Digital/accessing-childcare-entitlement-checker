using Dfe.Acec.RulesEngine.Types;
using Dfe.Acec.Web.Controllers;
using Dfe.Acec.Web.Models;
using Microsoft.Extensions.Localization;

namespace Dfe.Acec.Web.Mappers;

public class EntitlementResponseMapperBase(IStringLocalizerFactory stringLocalizerFactory, string localizerBaseName)
{

    private const string UnknownSchemeCodeMessage = "Unknown scheme code";
    internal readonly IStringLocalizer Localizer = stringLocalizerFactory.Create(
           localizerBaseName,
           typeof(ResultsController).Assembly.GetName().Name!);

    protected static int GetSchemeOrder(SchemeCode schemeCode) =>
        schemeCode switch
        {
            SchemeCode.TaxFreeChildcare => 1,
            SchemeCode.UniversalCreditChildcare => 2,
            SchemeCode.ThirtyHoursForWorkingFamilies => 3,
            SchemeCode.FifteenHoursForDisadvantagedChildren => 4,
            SchemeCode.FifteenHoursUniversal => 5,

            _ => int.MaxValue
        };

    protected string GetSchemeName(SchemeCode schemeCode) =>
        schemeCode switch
        {
            SchemeCode.TaxFreeChildcare => Localizer["TaxFreeChildcare_Name"],
            SchemeCode.FifteenHoursUniversal => Localizer["FifteenHoursUniversal_Name"],
            SchemeCode.FifteenHoursForDisadvantagedChildren => Localizer["FifteenHoursForDisadvantagedChildren_Name"],
            SchemeCode.UniversalCreditChildcare => Localizer["UniversalCreditChildcare_Name"],
            SchemeCode.ThirtyHoursForWorkingFamilies => Localizer["ThirtyHoursForWorkingFamilies_Name"],

            _ => throw UnknownSchemeCode(schemeCode)
        };

    protected static string GetSchemeUrl(SchemeCode schemeCode) =>
        schemeCode switch
        {
            SchemeCode.TaxFreeChildcare => ExternalLinks.GovUkTaxFreeChildcare,
            SchemeCode.FifteenHoursUniversal => ExternalLinks.GovUkSchemeFreeChildcareThreeToFourYearOlds,
            SchemeCode.FifteenHoursForDisadvantagedChildren => ExternalLinks.GovUkSchemeFreeChildcareTwoYearOlds,
            SchemeCode.UniversalCreditChildcare => ExternalLinks.GovUkUniversalCredit,
            SchemeCode.ThirtyHoursForWorkingFamilies => ExternalLinks.GovUkFreeChildcareIfWorking,


            _ => throw UnknownSchemeCode(schemeCode)
        };

    protected string GetSchemeDescription(SchemeCode schemeCode) =>
        schemeCode switch
        {
            SchemeCode.TaxFreeChildcare => Localizer["TaxFreeChildcare_Description"],
            SchemeCode.FifteenHoursUniversal => Localizer["FifteenHoursUniversal_Description"],
            SchemeCode.FifteenHoursForDisadvantagedChildren => Localizer["FifteenHoursForDisadvantagedChildren_Description"],
            SchemeCode.UniversalCreditChildcare => Localizer["UniversalCreditChildcare_Description"],
            SchemeCode.ThirtyHoursForWorkingFamilies => Localizer["ThirtyHoursForWorkingFamilies_Description"],

            _ => throw UnknownSchemeCode(schemeCode)
        };

    protected static string GetSchemeAnalyticsName(SchemeCode schemeCode) => schemeCode switch
    {
        SchemeCode.TaxFreeChildcare => "tax_free_childcare",
        SchemeCode.FifteenHoursUniversal => "fifteen_hours_universal",
        SchemeCode.FifteenHoursForDisadvantagedChildren => "fifteen_hours_for_disadvantaged_children",
        SchemeCode.UniversalCreditChildcare => "universal_credit_childcare",
        SchemeCode.ThirtyHoursForWorkingFamilies => "thirty_hours_for_working_families",

        _ => throw UnknownSchemeCode(schemeCode)
    };

    private static ArgumentOutOfRangeException UnknownSchemeCode(SchemeCode schemeCode) =>
        new(
            nameof(schemeCode),
            schemeCode,
            UnknownSchemeCodeMessage);

}
