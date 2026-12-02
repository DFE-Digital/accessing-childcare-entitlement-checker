using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Dfe.Acec.Web.Services;
using GovUk.Frontend.AspNetCore;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace Dfe.Acec.Web.Models.BornChildDetails;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class ChildBirthDateViewModel : IValidatableObject
{
    private const int ExampleMonthsInPast = 6;

    public ChildBirthDateViewModel()
    {
        ChildId = string.Empty;
        BackLink = string.Empty;
    }

    public ChildBirthDateViewModel(Child child, string backLink, string? returnTo = null)
    {
        ChildId = child.ChildId;
        ChildBirthDate = child.BirthDate;
        ChildName = child.Name;
        BackLink = backLink;
        ReturnTo = returnTo;
    }

    [BindNever]
    public string BackLink { get; set; }

    public string? ReturnTo { get; set; }

    public string ChildId { get; set; }

    [BindNever]
    public string ChildName { get; set; } = string.Empty;

    [Display(Name = "What is {0}'s date of birth?", Description = "For example, 31 3 2022")]
    [Required(ErrorMessage = "Enter this child's date of birth")]
    [DateInput(ErrorMessagePrefix = "The date of birth")]
    public DateOnly? ChildBirthDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var localizerFactory = validationContext.GetService(typeof(IStringLocalizerFactory)) as IStringLocalizerFactory;
        var localizer = localizerFactory!.Create(typeof(ChildBirthDateViewModel));
        var todayFactory = validationContext.GetService(typeof(ITodayFactory)) as ITodayFactory;
        var today = todayFactory!.Today;
        if (ChildBirthDate.HasValue && ChildBirthDate.Value > today)
        {
            yield return new ValidationResult(localizer["Enter a date of birth in the past"], [nameof(ChildBirthDate)]);
        }
    }

    public static string GetBirthDateExample(DateOnly today)
    {
        var target = today.AddMonths(-ExampleMonthsInPast);
        var lastDayOfMonth = new DateOnly(
            target.Year,
            target.Month,
            DateTime.DaysInMonth(target.Year, target.Month));

        return $"{lastDayOfMonth.Day} {lastDayOfMonth.Month} {lastDayOfMonth.Year}";
    }
}
