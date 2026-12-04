using Microsoft.Playwright;
using Reqnroll;
using Dfe.Acec.Web.Models.BornChildDetails;
using Dfe.Acec.Web.Models.ExpectedChildDetails;

using static Microsoft.Playwright.Assertions;

namespace Dfe.Acec.Web.Tests.E2e.Steps;

[Binding]
internal sealed class DateSteps(IPage page)
{

    [Then("I should see the hint text with example date six months in the past")]
    public async Task ThenIShouldSeeTheHintTextWithExampleDateSixMonthsInThePast()
    {
        var exampleDate = ChildBirthDateViewModel.GetBirthDateExample(DateOnly.FromDateTime(DateTime.UtcNow));
        var hintText = $"We use this data to give you accurate results, such as when you may be able to apply and when your childcare support could start and end. For example, {exampleDate}";

        await Expect(page.Locator(".govuk-hint"))
            .ToHaveTextAsync(hintText);
    }

    [Then("I should see the hint text with example date six months in the future")]
    public async Task ThenIShouldSeeTheHintTextWithExampleDateSixMonthsInTheFuture()
    {
        var exampleDate = ChildDueDateViewModel.GetDueDateExample(DateOnly.FromDateTime(DateTime.UtcNow));
        var hintText = $"We use this date to give you accurate results, including when you may be able to apply and when your childcare support could start and end. For example, {exampleDate}";

        await Expect(page.Locator(".govuk-hint"))
            .ToHaveTextAsync(hintText);
    }

    [When("I enter the day {string} month {string} and year {string}")]
    public async Task WhenIEnterTheDayStringMonthStringAndYearString(string day, string month, string year)
    {
        await EnterDate(day, month, year);
    }

    [When("I enter tomorrow's date")]
    public async Task WhenIEnterTomorrowsDate()
    {
        await EnterDate(DateTime.UtcNow.AddDays(1));
    }

    [When("I do not enter a date")]
    public async Task WhenIDoNotEnterADate()
    {
        await EnterDate(string.Empty, string.Empty, string.Empty);
    }

    [When("I enter yesterdays date")]
    public async Task WhenIEnterYesterdaysDate()
    {
        await EnterDate(DateTime.UtcNow.AddDays(-1));
    }

    [When("I enter todays date")]
    public async Task WhenIEnterTodaysDate()
    {
        await EnterDate(DateTime.UtcNow);
    }

    [Then("I should see a date entry input")]
    public async Task ThenIShouldSeeADateEntryInput()
    {
        await Expect(page.GetByLabel("Day"))
            .ToBeVisibleAsync();
        await Expect(page.GetByLabel("Month"))
            .ToBeVisibleAsync();
        await Expect(page.GetByLabel("Year"))
            .ToBeVisibleAsync();
    }

    [Then("the date entry input is empty")]
    public async Task ThenTheDateEntryInputIsEmpty()
    {
        await Expect(page.GetByLabel("Day"))
            .ToHaveValueAsync(string.Empty);
        await Expect(page.GetByLabel("Month"))
            .ToHaveValueAsync(string.Empty);
        await Expect(page.GetByLabel("Year"))
            .ToHaveValueAsync(string.Empty);
    }

    private async Task EnterDate(DateTime date)
    {
        await EnterDate(
            date.Day.ToString(System.Globalization.CultureInfo.InvariantCulture),
            date.Month.ToString(System.Globalization.CultureInfo.InvariantCulture),
            date.Year.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private async Task EnterDate(string day, string month, string year)
    {
        await page.GetByLabel("Day").FillAsync(day);
        await page.GetByLabel("Month").FillAsync(month);
        await page.GetByLabel("Year").FillAsync(year);
    }
}
