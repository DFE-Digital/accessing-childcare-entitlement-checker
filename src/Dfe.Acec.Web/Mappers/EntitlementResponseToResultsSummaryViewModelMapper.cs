using System.Diagnostics;
using Dfe.Acec.RulesEngine.Dtos.Responses;
using Dfe.Acec.RulesEngine.Types;
using Dfe.Acec.Web.Models.Results;
using Microsoft.Extensions.Localization;

namespace Dfe.Acec.Web.Mappers;

public class EntitlementResponseToResultsSummaryViewModelMapper(
    IStringLocalizerFactory stringLocalizerFactory) : EntitlementResponseMapperBase(stringLocalizerFactory, "Views.Results.Results")
{

    public ResultsSummaryViewModel Map(EntitlementResponse response)
    {
        return new ResultsSummaryViewModel()
        {
            Children = [.. response.ChildResults.Select(MapChildResults)],
            HasAccessToPublicFunds = response.HasAccessToPublicFunds,
            UserOrPartnerIsOnSickLeave = response.UserOrPartnerIsOnSickLeave
        };
    }

    private ChildResultsViewModel MapChildResults(ChildResultDto childResult)
    {
        return new ChildResultsViewModel()
        {
            ChildId = childResult.ChildId,
            Name = childResult.ChildName,
            ShowThirtyHourWarning = GetThirtyHourWarning(childResult),
            Schemes = [.. childResult.Schemes
                .OrderBy(s => GetSchemeOrder(s.SchemeCode))
                .Select(s => MapSchemeResult(s, childResult))]
        };

    }

    private SchemeResultsViewModel MapSchemeResult(SchemeResultDto schemeResult, ChildResultDto childResult)
    {
        return new SchemeResultsViewModel()
        {
            SchemeCode = schemeResult.SchemeCode,
            AnalyticsActionPrefix = GetSchemeAnalyticsName(schemeResult.SchemeCode),
            Name = GetSchemeName(schemeResult.SchemeCode),
            Url = GetSchemeUrl(schemeResult.SchemeCode),
            WhatYouGet = GetSchemeDescription(schemeResult.SchemeCode),
            WhenToApply = GetWhenToApply(schemeResult, childResult)
        };

    }

    private string GetWhenToApply(SchemeResultDto schemeResult, ChildResultDto childResult)
    {
        var now = Localizer["WhenToApply_Now"];

        if (schemeResult.SchemeCode == SchemeCode.TaxFreeChildcare)
        {
            return GetTaxFreeChildcareWhenToApply(schemeResult, childResult);
        }

        if (schemeResult.SchemeCode == SchemeCode.FifteenHoursUniversal)
        {
            return Localizer["WhenToApply_AskProviderOrCouncil"];
        }

        if (schemeResult.SchemeCode == SchemeCode.UniversalCreditChildcare)
        {
            return schemeResult.EligibleNow ? now : Localizer["WhenToApply_WhenBorn"];
        }

        if (schemeResult.SchemeCode == SchemeCode.FifteenHoursForDisadvantagedChildren)
        {
            return schemeResult.EligibleNow ? now : Localizer["WhenToApply_FromDate", schemeResult.ApplyFromDate!.Value];
        }

        if (schemeResult.SchemeCode == SchemeCode.ThirtyHoursForWorkingFamilies)
        {
            return GetThirtyHoursWhenToApply(schemeResult, childResult);
        }

        throw new InvalidOperationException($"Unknown scheme code while mapping GetWhenToApply(): {schemeResult.SchemeCode}");
    }

    private string GetTaxFreeChildcareWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        return schemeResult.ApplyAndStartAffectedByParentalLeave switch
        {
            ParentalLeaveParty.User => Localizer["WhenToApply_TaxFreeChildcare_UserParentalLeave"],

            ParentalLeaveParty.Partner => Localizer["WhenToApply_TaxFreeChildcare_PartnerParentalLeave"],

            ParentalLeaveParty.UserAndPartner => Localizer["WhenToApply_TaxFreeChildcare_UserAndPartnerParentalLeave"],

            null => child.IsBorn
                ? Localizer["WhenToApply_Now"]
                : Localizer["WhenToApply_WhenBorn"],

            _ => throw new UnreachableException(
                $"Unsupported parental leave party while mapping GetTaxFreeChildcareWhenToApply(): " +
                $"{schemeResult.ApplyAndStartAffectedByParentalLeave}")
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

            _ => throw new UnreachableException(
                $"Unsupported parental leave party while mapping GetThirtyHoursWhenToApply(): " +
                $"{schemeResult.ApplyAndStartAffectedByParentalLeave}")
        };
    }

    private string GetStandardThirtyHoursWhenToApply(SchemeResultDto schemeResult, ChildResultDto child)
    {
        if (!child.IsBorn)
        {
            return Localizer["WhenToApply_WhenTwentyThreeWeeksOld"];
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (schemeResult.ApplyFromDate!.Value <= today)
        {
            return Localizer["WhenToApply_Now"];
        }

        return Localizer["WhenToApply_FromDate", schemeResult.ApplyFromDate.Value];
    }

    private static bool GetThirtyHourWarning(ChildResultDto childResult)
    {
        var schemes = childResult.Schemes
            .Select(s => s.SchemeCode)
            .ToList();

        return schemes.Contains(SchemeCode.ThirtyHoursForWorkingFamilies) &&
               (
                   schemes.Contains(SchemeCode.FifteenHoursUniversal) ||
                   schemes.Contains(SchemeCode.FifteenHoursForDisadvantagedChildren)
               );

    }
}
