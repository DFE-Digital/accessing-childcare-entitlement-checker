using System.ComponentModel.DataAnnotations;
using Dfe.Acec.Web.Models.ExpectedChildDetails;
using Dfe.Acec.Web.Services;
using Microsoft.Extensions.Localization;
using NSubstitute;

namespace Dfe.Acec.Web.Tests.Unit.Models.ExpectedChildDetails;

public class ChildDueDateViewModelTests
{
    private readonly JourneyState _journeyState;
    private readonly ITodayFactory _dateTimeFactory;
    private readonly Func<Type, object> _serviceProviderFunc;

    public ChildDueDateViewModelTests()
    {
        _journeyState = new JourneyState
        {
            Children = { ["child-a"] = new Child("child-a", "Jack") }
        };
        _dateTimeFactory = Substitute.For<ITodayFactory>();
        var localizerFactory = AcecSubstitute.ForLocalizerFactory();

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
    public void ValidateReturnsErrorForPastDate()
    {
        var now = DateTime.UtcNow;
        _dateTimeFactory.Today.Returns(DateOnly.FromDateTime(now));
        Assert.True(_journeyState.Children.TryGetValue("child-a", out var child));
        var model = new ChildDueDateViewModel(child, "backLink")
        {
            ChildDueDate = DateOnly.FromDateTime(now.AddDays(-1)),
        };

        var validationContext = new ValidationContext(model);
        validationContext.InitializeServiceProvider(_serviceProviderFunc);

        var validationResults = model.Validate(validationContext).ToList();

        var validationResult = Assert.Single(validationResults);
        Assert.Equal("Enter a due date in the future", validationResult.ErrorMessage);
    }

    [Theory]
    [InlineData(2026, 12, 2, "30 6 2027")]   // normal case, 30-day month
    [InlineData(2026, 12, 31, "30 6 2027")]  // today is already a month end
    [InlineData(2026, 3, 31, "30 9 2026")]   // month end to a shorter month end
    [InlineData(2026, 8, 31, "28 2 2027")]   // Feb in a non-leap year (AddMonths clamps)
    [InlineData(2027, 8, 31, "29 2 2028")]   // Feb in a leap year
    [InlineData(2026, 7, 15, "31 1 2027")]   // 31-day month, crosses a year boundary
    [InlineData(2026, 1, 1, "31 7 2026")]    // does not cross a year boundary
    public void GetDueDateExampleReturnsLastDayOfMonthSixMonthsAhead(
        int year, int month, int day, string expected)
    {
        var today = new DateOnly(year, month, day);

        var example = ChildDueDateViewModel.GetDueDateExample(today);

        Assert.Equal(expected, example);
    }
}
