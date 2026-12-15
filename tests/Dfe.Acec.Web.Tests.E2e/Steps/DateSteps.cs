using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Reqnroll;

using static Microsoft.Playwright.Assertions;

namespace Dfe.Acec.Web.Tests.E2e.Steps;

[Binding]
internal sealed partial class DateSteps(IPage page)
{
    [GeneratedRegex(
        @"^\s*We use this data to give you accurate results, such as when you may be able to apply and when your childcare support could start and end\.\s+For example, \d{1,2} \d{1,2} \d{4}\s*$")]
    private static partial Regex PastHintTextRegex();

    [GeneratedRegex(
        @"^\s*We use this date to give you accurate results, including when you may be able to apply and when your childcare support could start and end\.\s+For example, \d{1,2} \d{1,2} \d{4}\s*$")]
    private static partial Regex FutureHintTextRegex();

    [Then("I should see the hint text with example date six months in the past")]
    public async Task ThenIShouldSeeTheHintTextWithExampleDateSixMonthsInThePast()
    {
        await Expect(page.Locator(".govuk-hint"))
            .ToHaveTextAsync(PastHintTextRegex());
    }

    [Then("I should see the hint text with example date six months in the future")]
    public async Task ThenIShouldSeeTheHintTextWithExampleDateSixMonthsInTheFuture()
    {
        await Expect(page.Locator(".govuk-hint"))
            .ToHaveTextAsync(FutureHintTextRegex());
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
