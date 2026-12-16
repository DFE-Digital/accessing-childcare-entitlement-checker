using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Dfe.Acec.RulesEngine.Dtos.Responses;
using Dfe.Acec.RulesEngine.Helpers;
using Dfe.Acec.RulesEngine.Types;
using Dfe.Acec.Web.Models.Results;
using Microsoft.Extensions.Localization;

namespace Dfe.Acec.Web.Mappers;

[SuppressMessage("Maintainability", "CA1502:Avoid excessive complexity", Justification = "Complexity in place before rules added. Code needs to be reviewed.")]
public class EntitlementResponseToResultsDetailsViewModelMapper(
    IStringLocalizerFactory stringLocalizerFactory) : EntitlementResponseMapperBase(stringLocalizerFactory, "Views.Results.ResultsDetailed")
{
    private const string UnknownSchemeCodeMessage = "Unknown scheme code";
    private const string StartsNowKey = "Starts_Now";

    public ResultsDetailsViewModel Map(ChildResultDto child, bool householdHasAccessToPublicFunds)
    {
        return new ResultsDetailsViewModel()
        {
            ChildId = child.ChildId,
            ChildName = child.ChildName,
            Sections = GetSections(child),
            HouseholdHasAccessToPublicFunds = householdHasAccessToPublicFunds,
        };
    }

    private List<SchemeSectionViewModel> GetSections(ChildResultDto child)
    {
        var sections = new List<SchemeSectionViewModel>();

        var helpWithCosts = child.Schemes
            .Where(x =>
                x.SchemeCode is SchemeCode.TaxFreeChildcare or
                SchemeCode.UniversalCreditChildcare)
            .ToList();

        if (helpWithCosts.Count > 0)
        {
            sections.Add(new SchemeSectionViewModel
            {
                SectionType = SchemeSectionType.HelpWithChildcareCosts,
                ShowThirtyHourWarning = false,
                Schemes = [.. helpWithCosts
                    .OrderBy(s => GetSchemeOrder(s.SchemeCode))
                    .Select(x => MapSchemeResult(x, child))]
            });
        }

        var fundedHours = child.Schemes
            .Where(x =>
                x.SchemeCode is SchemeCode.ThirtyHoursForWorkingFamilies or
                SchemeCode.FifteenHoursForDisadvantagedChildren or
                SchemeCode.FifteenHoursUniversal)
            .ToList();

        var showWarning =
            child.Schemes.Any(x => x.SchemeCode == SchemeCode.ThirtyHoursForWorkingFamilies) &&
            (
                child.Schemes.Any(x => x.SchemeCode == SchemeCode.FifteenHoursUniversal) ||
                child.Schemes.Any(x => x.SchemeCode == SchemeCode.FifteenHoursForDisadvantagedChildren)
            );


        if (fundedHours.Count > 0)
        {
            sections.Add(new SchemeSectionViewModel
            {
                SectionType = SchemeSectionType.FundedChildCareHours,
                ShowThirtyHourWarning = showWarning,
                Schemes = [.. fundedHours
                    .OrderBy(s => GetSchemeOrder(s.SchemeCode))
                    .Select(x => MapSchemeResult(x, child))]
            });
        }

        return sections;
    }

    private SchemeDetailsViewModel MapSchemeResult(
        SchemeResultDto schemeResult,
        ChildResultDto child)
    {
        return new SchemeDetailsViewModel
        {
            SchemeCode = schemeResult.SchemeCode,
            Name = GetSchemeName(schemeResult.SchemeCode),
            AnalyticsActionPrefix = GetSchemeAnalyticsName(schemeResult.SchemeCode),
            Url = GetSchemeUrl(schemeResult.SchemeCode),
            WhenToApply = GetWhenToApply(schemeResult, child),
            Starts = GetStarts(schemeResult, child),
            Ends = GetEnds(schemeResult, child),
            CanBeUsedWith = GetCanBeUsedWith(schemeResult, child)
        };
    }

    private static string GetSchemeAnalyticsName(SchemeCode schemeCode) => schemeCode switch
    {
        SchemeCode.TaxFreeChildcare => "tax_free_childcare",
        SchemeCode.FifteenHoursUniversal => "fifteen_hours_universal",
        SchemeCode.FifteenHoursForDisadvantagedChildren => "fifteen_hours_for_disadvantaged_children",
        SchemeCode.UniversalCreditChildcare => "universal_credit_childcare",
        SchemeCode.ThirtyHoursForWorkingFamilies => "thirty_hours_for_working_families",

        _ => throw UnknownSchemeCode(schemeCode)
    };

    private string GetWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.SchemeCode switch
        {
            SchemeCode.TaxFreeChildcare => GetTaxFreeChildcareWhenToApply(schemeResult, child),

            SchemeCode.UniversalCreditChildcare => child.IsBorn
                ? Localizer["WhenToApply_Now"]
                : Localizer["WhenToApply_WhenBorn"],

            SchemeCode.FifteenHoursUniversal => Localizer["WhenToApply_AskProviderOrCouncil"],

            SchemeCode.FifteenHoursForDisadvantagedChildren => schemeResult.EligibleNow
                ? Localizer["WhenToApply_Now"]
                : Localizer[
                    "WhenToApply_FromDate",
                    schemeResult.ApplyFromDate
                    ?? throw new InvalidOperationException(
                        $"{schemeResult.SchemeCode} must have an ApplyFromDate.")
                ],

            SchemeCode.ThirtyHoursForWorkingFamilies => GetThirtyHoursWhenToApply(schemeResult, child),

            _ => throw new InvalidOperationException($"{UnknownSchemeCodeMessage} {schemeResult.SchemeCode}")
        };
    }

    private string GetTaxFreeChildcareWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.ApplyAndStartAffectedByParentalLeave switch
        {
            ParentalLeaveParty.User => Localizer["WhenToApply_TaxFreeChildcare_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["WhenToApply_TaxFreeChildcare_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["WhenToApply_TaxFreeChildcare_UserAndPartnerParentalLeave"],

            null => child.IsBorn ? Localizer["WhenToApply_Now"] : Localizer["WhenToApply_WhenBorn"],

            _ => throw InvalidParentalLeaveParty(
                schemeResult.ApplyAndStartAffectedByParentalLeave,
                nameof(GetTaxFreeChildcareWhenToApply))
        };
    }

    private string GetThirtyHoursWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.ApplyAndStartAffectedByParentalLeave switch
        {
            ParentalLeaveParty.User => Localizer["WhenToApply_ThirtyHours_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["WhenToApply_ThirtyHours_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["WhenToApply_ThirtyHours_UserAndPartnerParentalLeave"],

            null => GetStandardThirtyHoursWhenToApply(schemeResult, child),

            _ => throw InvalidParentalLeaveParty(
                schemeResult.ApplyAndStartAffectedByParentalLeave,
                nameof(GetThirtyHoursWhenToApply))
        };
    }

    private string GetStandardThirtyHoursWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        if (!child.IsBorn)
        {
            return Localizer["WhenToApply_WhenTwentyThreeWeeksOld"];
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var applyFrom = schemeResult.ApplyFromDate
                        ?? throw new InvalidOperationException(
                            $"{schemeResult.SchemeCode} must have an ApplyFromDate.");

        var useFrom = schemeResult.UseFromDate
                      ?? throw new InvalidOperationException(
                          $"{schemeResult.SchemeCode} must have a UseFromDate.");


        if (applyFrom <= today && useFrom > today)
        {
            return Localizer["WhenToApply_ByDate", GetApplicationWindowEnd(useFrom)];
        }

        // Advance to the next relevant application window
        while (GetApplicationWindowEnd(useFrom) < today)
        {
            useFrom = TermDateCalculator.GetNextTermStartDate(useFrom);
        }

        var windowStart = GetApplicationWindowStart(useFrom);
        var windowEnd = GetApplicationWindowEnd(useFrom);

        if (today >= windowStart)
        {
            return Localizer["WhenToApply_ByDate", windowEnd];
        }

        // Child is less than 23 weeks old
        if (applyFrom >= today)
        {
            return Localizer["WhenToApply_FromToDate", applyFrom, windowEnd];
        }

        return Localizer["WhenToApply_FromToDate", windowStart, windowEnd];
    }

    private static DateOnly GetApplicationWindowStart(DateOnly useFromDate)
    {
        return useFromDate.Month switch
        {
            1 => new DateOnly(useFromDate.Year - 1, 9, 1),
            4 => new DateOnly(useFromDate.Year, 1, 1),
            9 => new DateOnly(useFromDate.Year, 4, 1),

            _ => throw new InvalidOperationException($"Unexpected term start date: {useFromDate}")
        };
    }

    private static DateOnly GetApplicationWindowEnd(DateOnly useFromDate)
    {
        return useFromDate.Month switch
        {
            1 => new DateOnly(useFromDate.Year - 1, 12, 31),
            4 => new DateOnly(useFromDate.Year, 3, 31),
            9 => new DateOnly(useFromDate.Year, 8, 31),

            _ => throw new InvalidOperationException($"Unexpected term start date: {useFromDate}")
        };
    }

    private string GetStarts(SchemeResultDto schemeResult, ChildResultDto child)
    {
        var startsNow = Localizer[StartsNowKey];

        return schemeResult.SchemeCode switch
        {
            SchemeCode.TaxFreeChildcare => GetTaxFreeChildcareStarts(schemeResult, child),

            SchemeCode.UniversalCreditChildcare => child.IsBorn
                ? startsNow
                : Localizer["Starts_WhenReturnToWork"],

            SchemeCode.ThirtyHoursForWorkingFamilies => GetThirtyHoursStarts(schemeResult, child),

            SchemeCode.FifteenHoursForDisadvantagedChildren => GetFifteenHoursForDisadvantagedChildrenStarts(schemeResult),

            SchemeCode.FifteenHoursUniversal => GetFifteenHoursUniversalStarts(schemeResult, child),

            _ => throw new InvalidOperationException($"{UnknownSchemeCodeMessage} {schemeResult.SchemeCode}")
        };
    }

    private string GetTaxFreeChildcareStarts(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.ApplyAndStartAffectedByParentalLeave switch
        {
            ParentalLeaveParty.User => Localizer["Starts_TaxFreeChildcare_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["Starts_TaxFreeChildcare_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["Starts_TaxFreeChildcare_UserAndPartnerParentalLeave"],

            null => child.IsBorn ? Localizer[StartsNowKey] : Localizer["Starts_WhenReturnToWork"],

            _ => throw InvalidParentalLeaveParty(
                schemeResult.ApplyAndStartAffectedByParentalLeave,
                nameof(GetTaxFreeChildcareStarts))
        };
    }

    private string GetThirtyHoursStarts(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.ApplyAndStartAffectedByParentalLeave switch
        {
            ParentalLeaveParty.User => Localizer["Starts_ThirtyHours_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["Starts_ThirtyHours_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["Starts_ThirtyHours_UserAndPartnerParentalLeave"],

            null => GetStandardThirtyHoursStarts(schemeResult, child),

            _ => throw InvalidParentalLeaveParty(
                schemeResult.ApplyAndStartAffectedByParentalLeave,
                nameof(GetThirtyHoursStarts))
        };
    }

    private string GetStandardThirtyHoursStarts(SchemeResultDto schemeResult, ChildResultDto child)
    {
        if (!child.IsBorn)
        {
            return Localizer["Starts_ThirtyHours_WhenChildTurnsNineMonths", child.ChildName];
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var useFrom = schemeResult.UseFromDate
                      ?? throw new InvalidOperationException(
                          $"{schemeResult.SchemeCode} must have a UseFromDate.");

        while (useFrom < today)
        {
            useFrom = TermDateCalculator.GetNextTermStartDate(useFrom);
        }

        return Localizer["Starts_FromDate", useFrom];
    }

    private string GetFifteenHoursForDisadvantagedChildrenStarts(SchemeResultDto schemeResult)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var useFrom = schemeResult.UseFromDate
                      ?? throw new InvalidOperationException(
                          $"{schemeResult.SchemeCode} must have a UseFromDate.");

        if (schemeResult.EligibleNow && useFrom < today)
        {
            return Localizer[StartsNowKey];
        }

        return Localizer["Starts_FromDate", useFrom];
    }

    private string GetFifteenHoursUniversalStarts(SchemeResultDto schemeResult, ChildResultDto child)
    {
        if (!child.IsBorn)
        {
            return Localizer["Starts_FifteenHoursUniversal_TermAfterTurnsThree", child.ChildName];
        }

        if (schemeResult.EligibleNow)
        {
            return Localizer[StartsNowKey];
        }

        if (schemeResult.EligibleInFuture)
        {
            return Localizer["Starts_FifteenHoursUniversal_FromDate", child.ChildName, schemeResult.UseFromDate!.Value];
        }

        throw new InvalidOperationException("Unexpected eligibility state for Fifteen Hours Universal.");
    }

    private string GetEnds(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.SchemeCode switch
        {
            SchemeCode.TaxFreeChildcare => GetTaxFreeChildcareEnds(schemeResult, child),

            SchemeCode.UniversalCreditChildcare => Localizer["Ends_UniversalCreditChildcare", child.ChildName],

            SchemeCode.FifteenHoursUniversal => Localizer["Ends_FifteenHoursUniversal", child.ChildName],

            SchemeCode.FifteenHoursForDisadvantagedChildren => Localizer["Ends_FifteenHoursForDisadvantagedChildren",
                child.ChildName],

            SchemeCode.ThirtyHoursForWorkingFamilies => GetThirtyHoursEnds(schemeResult, child),

            _ => throw new InvalidOperationException($"{UnknownSchemeCodeMessage} {schemeResult.SchemeCode}")
        };
    }

    private string GetTaxFreeChildcareEnds(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.EligibilityEndsWithParentalLeaveFor switch
        {
            ParentalLeaveParty.User => Localizer["Ends_TaxFreeChildcare_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["Ends_TaxFreeChildcare_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["Ends_TaxFreeChildcare_UserAndPartnerParentalLeave"],

            null => Localizer["Ends_TaxFreeChildcare", child.ChildName],

            _ => throw InvalidParentalLeaveParty(
                schemeResult.EligibilityEndsWithParentalLeaveFor,
                nameof(GetTaxFreeChildcareEnds))
        };
    }

    private string GetThirtyHoursEnds(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.EligibilityEndsWithParentalLeaveFor switch
        {
            ParentalLeaveParty.User => Localizer["Ends_ThirtyHours_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["Ends_ThirtyHours_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["Ends_ThirtyHours_UserAndPartnerParentalLeave"],

            null => Localizer["Ends_ThirtyHoursForWorkingFamilies", child.ChildName],

            _ => throw InvalidParentalLeaveParty(
                schemeResult.EligibilityEndsWithParentalLeaveFor,
                nameof(GetThirtyHoursEnds))
        };
    }

    private static List<SchemeCode> GetCanBeUsedWith(SchemeResultDto schemeResult, ChildResultDto child)
    {
        List<SchemeCode> compatibleSchemes = schemeResult.SchemeCode switch
        {
            SchemeCode.TaxFreeChildcare =>
            [
                SchemeCode.ThirtyHoursForWorkingFamilies,
                SchemeCode.FifteenHoursForDisadvantagedChildren,
                SchemeCode.FifteenHoursUniversal
            ],

            SchemeCode.UniversalCreditChildcare =>
            [
                SchemeCode.ThirtyHoursForWorkingFamilies,
                SchemeCode.FifteenHoursForDisadvantagedChildren,
                SchemeCode.FifteenHoursUniversal
            ],

            SchemeCode.ThirtyHoursForWorkingFamilies =>
            [
                SchemeCode.TaxFreeChildcare,
                SchemeCode.UniversalCreditChildcare,
                SchemeCode.FifteenHoursForDisadvantagedChildren,
                SchemeCode.FifteenHoursUniversal
            ],

            SchemeCode.FifteenHoursForDisadvantagedChildren =>
            [
                SchemeCode.TaxFreeChildcare,
                SchemeCode.UniversalCreditChildcare,
                SchemeCode.ThirtyHoursForWorkingFamilies
            ],

            SchemeCode.FifteenHoursUniversal =>
            [
                SchemeCode.TaxFreeChildcare,
                SchemeCode.UniversalCreditChildcare,
                SchemeCode.ThirtyHoursForWorkingFamilies
            ],

            _ => throw new InvalidOperationException($"{UnknownSchemeCodeMessage} {schemeResult.SchemeCode}")
        };

        var eligibleSchemes = child.Schemes
            .Select(x => x.SchemeCode)
            .ToHashSet();

        return [.. compatibleSchemes.Where(eligibleSchemes.Contains)];
    }

    private static UnreachableException InvalidParentalLeaveParty(ParentalLeaveParty? value, string context)
    {
        return new UnreachableException($"Unsupported parental leave party in {context}: {value}");
    }
}
