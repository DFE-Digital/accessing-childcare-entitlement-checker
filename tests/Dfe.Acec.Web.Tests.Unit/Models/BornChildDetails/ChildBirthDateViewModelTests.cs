using System.ComponentModel.DataAnnotations;
using Dfe.Acec.Web.Models.BornChildDetails;
using Dfe.Acec.Web.Services;
using Microsoft.Extensions.Localization;
using NSubstitute;

namespace Dfe.Acec.Web.Tests.Unit.Models.BornChildDetails;

public class ChildBirthDateViewModelTests
{
    private readonly JourneyState _journeyState;
    private readonly ITodayFactory _dateTimeFactory;
    private readonly Func<Type, object> _serviceProviderFunc;

    public ChildBirthDateViewModelTests()
    {
        _journeyState = new JourneyState
        {
            Children = { ["child-a"] = new Child("child-a", "Child A") }
        };
        _dateTimeFactory = Substitute.For<ITodayFactory>();
        var localizerFactory = Substitute.For<IStringLocalizerFactory>();

        var localizer = Substitute.For<IStringLocalizer<ChildBirthDateViewModel>>();
        var localizedString = new LocalizedString("Enter a date of birth in the past", "TEST");
        localizer["Enter a date of birth in the past"].Returns(localizedString);

        localizerFactory.Create(typeof(ChildBirthDateViewModel)).Returns(localizer);

        _serviceProviderFunc = serviceType =>
        {
            if (serviceType == typeof(ITodayFactory))
            {
                return _dateTimeFactory;
            }
            if (serviceType == typeof(IStringLocalizerFactory))
            {
                return localizerFactory;
            }
            return null!;
        };
    }

    [Fact]
    public void ValidateReturnsErrorForFutureDate()
    {
        var now = DateTime.UtcNow;
        _dateTimeFactory.Today.Returns(DateOnly.FromDateTime(now));
        Assert.True(_journeyState.Children.TryGetValue("child-a", out var child));
        Assert.NotNull(child);

        var model = new ChildBirthDateViewModel(child, "backLink")
        {
            ChildBirthDate = DateOnly.FromDateTime(now.AddDays(1)),
        };

        var validationContext = new ValidationContext(model);
        validationContext.InitializeServiceProvider(_serviceProviderFunc);

        var validationResults = model.Validate(validationContext).ToList();

        var validationResult = Assert.Single(validationResults);
        Assert.Equal("TEST", validationResult.ErrorMessage);
    }

    [Theory]
    [InlineData(2026, 12, 2, "30 6 2026")]   // normal case, 30-day month
    [InlineData(2026, 12, 31, "30 6 2026")]  // today is already a month end
    [InlineData(2026, 4, 30, "31 10 2025")]  // month end to a longer month end, crosses a year boundary
    [InlineData(2026, 3, 15, "30 9 2025")]   // crosses a year boundary
    [InlineData(2026, 1, 1, "31 7 2025")]    // January, crosses a year boundary
    [InlineData(2026, 9, 10, "31 3 2026")]   // does not cross a year boundary
    [InlineData(2026, 8, 31, "28 2 2026")]   // Feb in a non-leap year (AddMonths clamps)
    [InlineData(2028, 8, 31, "29 2 2028")]   // Feb in a leap year
    public void GetBirthDateExampleReturnsLastDayOfMonthSixMonthsAgo(
        int year, int month, int day, string expected)
    {
        var today = new DateOnly(year, month, day);

        var example = ChildBirthDateViewModel.GetBirthDateExample(today);

        Assert.Equal(expected, example);
    }
}
