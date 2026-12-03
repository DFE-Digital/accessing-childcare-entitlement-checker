using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Dfe.Acec.Web.Controllers;
using Dfe.Acec.Web.Models;
using Dfe.Acec.Web.Models.User;
using Dfe.Acec.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NSubstitute;

namespace Dfe.Acec.Web.Tests.Unit.Controllers;

[SuppressMessage("Maintainability", "CA1502:Avoid excessive complexity", Justification = "Complexity in place before rules added. Code needs to be reviewed.")]
public class UserControllerTests : IDisposable
{
    private readonly JourneyState _journeyState;
    private readonly IJourneySession _journeySession;
    private readonly UserController _controller;

    public UserControllerTests()
    {
        _journeyState = new JourneyState();
        _journeySession = Substitute.For<IJourneySession>();
        _controller = new UserController(_journeyState, _journeySession)
        {
            Url = Substitute.For<IUrlHelper>()
        };
        _controller.Url.Action(Arg.Any<UrlActionContext>()).Returns("backlink");
    }

    [Fact]
    public void UserAgeReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.UserAge());

        Assert.Null(result.Model<UserAgeViewModel>().UserAge);
    }

    [Fact]
    public void UserAgeGetPopulatesModelFromState()
    {
        _journeyState.UserAge = AgeRange.UnderEighteen;
        var result = Assert.IsType<ViewResult>(_controller.UserAge());

        Assert.Equal(AgeRange.UnderEighteen, result.Model<UserAgeViewModel>().UserAge);
    }

    [Fact]
    public void UserAgePostValidSelectionSavesStateAndRedirects()
    {
        var model = new UserAgeViewModel
        {
            UserAge = AgeRange.UnderEighteen
        };

        var result = _controller.UserAge(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(AgeRange.UnderEighteen, _journeyState.UserAge);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(nameof(UserController.Nationality), redirect.ActionName);
    }

    [Fact]
    public void UserAgePostInvalidSelectionReturnsViewWithError()
    {
        var model = new UserAgeViewModel
        {
            UserAge = null
        };

        _controller.ModelState.AddModelError(nameof(model.UserAge), "Faked Model Binding Error");

        var result = _controller.UserAge(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.UserAge)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void NationalityReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.Nationality());

        Assert.Equal([], result.Model<NationalityViewModel>().NationalityOptions);
    }

    [Fact]
    public void NationalityGetPopulatesModelFromState()
    {
        _journeyState.NationalityOptions = [NationalityOption.BritishOrIrishCitizen];

        var result = Assert.IsType<ViewResult>(_controller.Nationality());

        Assert.Equal(NationalityOption.BritishOrIrishCitizen, result.Model<NationalityViewModel>().NationalityOptions.Single());
    }

    [Theory]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen }, null, nameof(UserController.PaidWork))]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen, NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland }, null, nameof(UserController.PaidWork))]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen, NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland, NationalityOption.CitizenOfADifferentCountry }, null, nameof(UserController.PaidWork))]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen, NationalityOption.CitizenOfADifferentCountry }, null, nameof(UserController.PaidWork))]
    [InlineData(new[] { NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland }, null, nameof(UserController.SettledStatus))]
    [InlineData(new[] { NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland, NationalityOption.CitizenOfADifferentCountry }, null, nameof(UserController.SettledStatus))]
    [InlineData(new[] { NationalityOption.CitizenOfADifferentCountry }, null, nameof(UserController.PaidWork))]
    public void NationalityPostSavesStateAndRedirects(NationalityOption[] nationalityOptions, string? returnTo, string actionName)
    {
        var model = new NationalityViewModel
        {
            NationalityOptions = [.. nationalityOptions],
            ReturnTo = returnTo
        };

        var result = _controller.Nationality(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(nationalityOptions, _journeyState.NationalityOptions);
        Assert.Null(_journeyState.SettledStatus);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void NationalityPostInvalidSelectionReturnsViewWithError()
    {
        var model = new NationalityViewModel
        {
            NationalityOptions = []
        };
        _controller.ModelState.AddModelError(nameof(model.NationalityOptions), "Faked Model Binding Error");

        var result = _controller.Nationality(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.NationalityOptions)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void HasPartnerReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.HasPartner());

        Assert.Null(result.Model<HasPartnerViewModel>().HasPartner);
    }

    [Fact]
    public void HasPartnerGetPopulatesModelFromState()
    {
        _journeyState.HasPartner = true;
        var result = Assert.IsType<ViewResult>(_controller.HasPartner());

        Assert.Equal(true, result.Model<HasPartnerViewModel>().HasPartner);
    }

    [Theory]
    [InlineData(true, nameof(PartnerController.PartnerAge), "Partner")]
    [InlineData(false, nameof(SummaryController.CheckAnswers), "Summary")]
    public void HasPartnerPostValidSelectionSavesStateAndRedirects(bool hasPartner, string actionName, string controllerName)
    {
        var model = new HasPartnerViewModel
        {
            HasPartner = hasPartner
        };

        var result = _controller.HasPartner(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(hasPartner, _journeyState.HasPartner);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
        Assert.Equal(controllerName, redirect.ControllerName);
    }

    [Fact]
    public void HasPartnerPostInvalidSelectionReturnsViewWithError()
    {
        var model = new HasPartnerViewModel
        {
            HasPartner = null
        };

        _controller.ModelState.AddModelError(nameof(model.HasPartner), "Faked Model Binding Error");

        var result = _controller.HasPartner(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.HasPartner)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void HasPartnerWhenNationalityChangesAndPartnerNationalityIsMissingRedirectsToPartnerAge()
    {

        _journeyState.JourneyMode = JourneyMode.ChangeUserDetails;
        _journeyState.HasPartner = true;
        _journeyState.NationalityOptions = [NationalityOption.CitizenOfADifferentCountry];
        _journeyState.SettledStatus = SettledStatusOption.No;
        _journeyState.PartnerNationalityOptions = [];

        var model = new HasPartnerViewModel
        {
            HasPartner = true
        };

        var result = _controller.HasPartner(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal(nameof(PartnerController.PartnerAge), redirect.ActionName);
        Assert.Equal(PartnerController.Name, redirect.ControllerName);
    }

    [Fact]
    public void HasPartnerChangeJourneyFromNoToYesRedirectsToPartnerAge()
    {

        _journeyState.JourneyMode = JourneyMode.ChangeUserDetails;
        _journeyState.HasPartner = false;


        var model = new HasPartnerViewModel
        {
            HasPartner = true
        };

        var result = _controller.HasPartner(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal(nameof(PartnerController.PartnerAge), redirect.ActionName);
        Assert.Equal(PartnerController.Name, redirect.ControllerName);

        Assert.True(_journeyState.HasPartner);
        _journeySession.Received(1).SetState(_journeyState);
    }

    [Fact]
    public void HasPartnerChangeJourneyWhenAnswerRemainsYesRedirectsToCheckAnswers()
    {
        _journeyState.JourneyMode = JourneyMode.ChangeUserDetails;
        _journeyState.HasPartner = true;
        _journeyState.NationalityOptions = [NationalityOption.BritishOrIrishCitizen];

        var model = new HasPartnerViewModel
        {
            HasPartner = true
        };

        var result = _controller.HasPartner(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal(nameof(SummaryController.CheckAnswers), redirect.ActionName);
        Assert.Equal(SummaryController.Name, redirect.ControllerName);

        _journeySession.Received(1).SetState(_journeyState);
    }


    [Theory]
    [InlineData(SettledStatusOption.Yes, null, nameof(UserController.PaidWork))]
    [InlineData(SettledStatusOption.No, null, nameof(UserController.PaidWork))]
    [InlineData(SettledStatusOption.StillWaiting, null, nameof(UserController.PaidWork))]
    [InlineData(SettledStatusOption.Yes, ReturnTo.CheckAnswers, nameof(UserController.PaidWork))]
    public void SettledStatusPostSavesStateAndRedirects(SettledStatusOption option, string? returnTo, string actionName)
    {
        _journeyState.PaidWork = PaidWorkOption.Yes;
        var model = new SettledStatusViewModel
        {
            SettledStatus = option,
            ReturnTo = returnTo
        };

        var result = _controller.SettledStatus(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(option, _journeyState.SettledStatus);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void SettledStatusPostInvalidSelectionReturnsViewWithError()
    {
        var model = new SettledStatusViewModel
        {
            SettledStatus = null
        };
        _controller.ModelState.AddModelError(nameof(model.SettledStatus), "Faked Model Binding Error");

        var result = _controller.SettledStatus(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.SettledStatus)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void SettledStatusGetPopulatesModelFromState()
    {
        _journeyState.SettledStatus = SettledStatusOption.Yes;

        var result = Assert.IsType<ViewResult>(_controller.SettledStatus());

        Assert.Equal(SettledStatusOption.Yes, result.Model<SettledStatusViewModel>().SettledStatus);
    }

    [Fact]
    public void SettledStatusReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.SettledStatus());

        Assert.Null(result.Model<SettledStatusViewModel>().SettledStatus);
    }

    [Theory]
    [InlineData(PaidWorkOption.No, null, nameof(UserController.UniversalCredit))]
    [InlineData(PaidWorkOption.ParentalLeave, null, nameof(UserController.ParentalLeave))]
    [InlineData(PaidWorkOption.Yes, null, nameof(UserController.WorkStatus))]
    [InlineData(PaidWorkOption.Yes, ReturnTo.CheckAnswers, nameof(UserController.WorkStatus))]
    public void PaidWorkPostSavesStateAndRedirects(PaidWorkOption option, string? returnTo, string actionName)
    {
        _journeyState.WorkStatus = [WorkStatusOption.SelfEmployed];
        var model = new PaidWorkViewModel
        {
            PaidWork = option,
            ReturnTo = returnTo
        };

        var result = _controller.PaidWork(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(option, _journeyState.PaidWork);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Theory]
    [InlineData(PaidWorkOption.No, nameof(UserController.UniversalCredit))]
    [InlineData(PaidWorkOption.ParentalLeave, nameof(UserController.ParentalLeave))]
    [InlineData(PaidWorkOption.SickLeave, nameof(UserController.YearlyEarnings))]
    [InlineData(PaidWorkOption.Yes, nameof(UserController.WorkStatus))]
    public void PaidWorkPostSameSelectionKeepsLaterAnswers(PaidWorkOption option, string actionName)
    {
        _journeyState.PaidWork = option;
        _journeyState.WorkStatus = [WorkStatusOption.SelfEmployed];
        _journeyState.ParentalLeaveChildrenIds = ["child-a"];
        _journeyState.SelfEmployedDuration = SelfEmployedDurationOption.NotLessThan12Months;
        _journeyState.WeeklyEarnings = WeeklyEarningsOption.AboveThreshold;
        _journeyState.YearlyEarnings = YearlyEarningsOption.BelowThreshold;
        var model = new PaidWorkViewModel
        {
            PaidWork = option,
            ReturnTo = ReturnTo.CheckAnswers
        };

        var result = _controller.PaidWork(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(option, _journeyState.PaidWork);
        Assert.Equal([WorkStatusOption.SelfEmployed], _journeyState.WorkStatus);
        Assert.Equal(["child-a"], _journeyState.ParentalLeaveChildrenIds);
        Assert.Equal(SelfEmployedDurationOption.NotLessThan12Months, _journeyState.SelfEmployedDuration);
        Assert.Equal(WeeklyEarningsOption.AboveThreshold, _journeyState.WeeklyEarnings);
        Assert.Equal(YearlyEarningsOption.BelowThreshold, _journeyState.YearlyEarnings);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void PaidWorkPostInvalidSelectionReturnsViewWithError()
    {
        var model = new PaidWorkViewModel
        {
            PaidWork = null
        };
        _controller.ModelState.AddModelError(nameof(model.PaidWork), "Faked Model Binding Error");

        var result = _controller.PaidWork(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.PaidWork)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void PaidWorkGetPopulatesModelFromState()
    {
        _journeyState.PaidWork = PaidWorkOption.Yes;

        var result = Assert.IsType<ViewResult>(_controller.PaidWork());

        Assert.Equal(PaidWorkOption.Yes, result.Model<PaidWorkViewModel>().PaidWork);
    }

    [Fact]
    public void PaidWorkReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.PaidWork());

        Assert.Null(result.Model<PaidWorkViewModel>().PaidWork);
    }

    [Theory]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen }, nameof(UserController.Nationality))]
    [InlineData(new[] { NationalityOption.BritishOrIrishCitizen, NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland }, nameof(UserController.Nationality))]
    [InlineData(new[] { NationalityOption.CitizenOfAnEuCountryEeaCountryOrSwitzerland }, nameof(UserController.SettledStatus))]
    [InlineData(new[] { NationalityOption.CitizenOfADifferentCountry }, nameof(UserController.Nationality))]
    public void PaidWorkGetBackLinkReturnsCorrectAction(NationalityOption[] nationalityOptions, string actionName)
    {
        _journeyState.NationalityOptions = [.. nationalityOptions];

        _controller.Url.Action(Arg.Is<UrlActionContext>(x => x.Action == actionName)).Returns("expectedBackLink");

        var result = Assert.IsType<ViewResult>(_controller.PaidWork());

        Assert.Equal("expectedBackLink", result.Model<PaidWorkViewModel>().BackLink);
    }

    [Fact]
    public void PaidWorkPostUnreachableCoverage()
    {
        var model = new PaidWorkViewModel
        {
            PaidWork = (PaidWorkOption)99,
        };

        Assert.Throws<UnreachableException>(() => _controller.PaidWork(model));
    }

    [Theory]
    [InlineData(WorkStatusOption.Employee, null, nameof(UserController.WeeklyEarnings))]
    [InlineData(WorkStatusOption.SelfEmployed, null, nameof(UserController.SelfEmployedDuration))]
    [InlineData(WorkStatusOption.Apprentice, null, nameof(UserController.WeeklyEarnings))]
    [InlineData(WorkStatusOption.Apprentice, ReturnTo.CheckAnswers, nameof(UserController.WeeklyEarnings))]
    public void WorkStatusPostSavesStateAndRedirects(WorkStatusOption option, string? returnTo, string actionName)
    {
        _journeyState.WeeklyEarnings = WeeklyEarningsOption.AboveThreshold;
        var model = new WorkStatusViewModel
        {
            WorkStatus = [option],
            ReturnTo = returnTo
        };

        var result = _controller.WorkStatus(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void WorkStatusPostInvalidSelectionReturnsViewWithError()
    {
        var model = new WorkStatusViewModel();
        _controller.ModelState.AddModelError(nameof(model.WorkStatus), "Faked Model Binding Error");
        var result = _controller.WorkStatus(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.WorkStatus)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void WorkStatusGetPopulatesModelFromState()
    {
        _journeyState.WorkStatus = [WorkStatusOption.Employee];
        var result = Assert.IsType<ViewResult>(_controller.WorkStatus());
        Assert.Equal([WorkStatusOption.Employee], result.Model<WorkStatusViewModel>().WorkStatus);
    }

    [Fact]
    public void WorkStatusReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.WorkStatus());
        Assert.NotNull(result.Model<WorkStatusViewModel>());
    }

    [Theory]
    [InlineData(SelfEmployedDurationOption.NotLessThan12Months, null, nameof(UserController.WeeklyEarnings))]
    [InlineData(SelfEmployedDurationOption.LessThan12Months, null, nameof(UserController.UniversalCredit))]
    [InlineData(SelfEmployedDurationOption.NotLessThan12Months, ReturnTo.CheckAnswers, nameof(UserController.WeeklyEarnings))]
    public void SelfEmployedDurationPostSavesStateAndRedirects(SelfEmployedDurationOption option, string? returnTo, string actionName)
    {
        _journeyState.WeeklyEarnings = WeeklyEarningsOption.AboveThreshold;
        var model = new SelfEmployedDurationViewModel
        {
            SelfEmployedDuration = option,
            ReturnTo = returnTo
        };

        var result = _controller.SelfEmployedDuration(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void SelfEmployedDurationPostInvalidSelectionReturnsViewWithError()
    {
        var model = new SelfEmployedDurationViewModel();
        _controller.ModelState.AddModelError(nameof(model.SelfEmployedDuration), "Faked Model Binding Error");
        var result = _controller.SelfEmployedDuration(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.SelfEmployedDuration)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void SelfEmployedDurationGetPopulatesModelFromState()
    {
        _journeyState.SelfEmployedDuration = SelfEmployedDurationOption.LessThan12Months;
        var result = Assert.IsType<ViewResult>(_controller.SelfEmployedDuration());
        Assert.Equal(SelfEmployedDurationOption.LessThan12Months, result.Model<SelfEmployedDurationViewModel>().SelfEmployedDuration);
    }

    [Fact]
    public void SelfEmployedDurationReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.SelfEmployedDuration());
        Assert.NotNull(result.Model<SelfEmployedDurationViewModel>());
    }

    [Theory]
    [InlineData(YearlyEarningsOption.AboveThreshold, null, nameof(UserController.Benefits))]
    [InlineData(YearlyEarningsOption.BelowThreshold, null, nameof(UserController.UniversalCredit))]
    [InlineData(YearlyEarningsOption.AboveThreshold, ReturnTo.CheckAnswers, nameof(UserController.Benefits))]
    public void YearlyEarningsPostSavesStateAndRedirects(YearlyEarningsOption option, string? returnTo, string actionName)
    {
        _journeyState.Benefits = [BenefitsOption.None];
        var model = new YearlyEarningsViewModel
        {
            YearlyEarnings = option,
            ReturnTo = returnTo
        };
        var result = _controller.YearlyEarnings(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void YearlyEarningsPostInvalidSelectionReturnsViewWithError()
    {
        var model = new YearlyEarningsViewModel();
        _controller.ModelState.AddModelError(nameof(model.YearlyEarnings), "Faked Model Binding Error");
        var result = _controller.YearlyEarnings(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.YearlyEarnings)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void YearlyEarningsGetPopulatesModelFromState()
    {
        _journeyState.YearlyEarnings = YearlyEarningsOption.AboveThreshold;
        var result = Assert.IsType<ViewResult>(_controller.YearlyEarnings());
        Assert.Equal(YearlyEarningsOption.AboveThreshold, result.Model<YearlyEarningsViewModel>().YearlyEarnings);
    }

    [Fact]
    public void YearlyEarningsReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.YearlyEarnings());
        Assert.NotNull(result.Model<YearlyEarningsViewModel>());
    }

    [Fact]
    public void YearlyEarningsPostUnreachableCoverage()
    {
        var model = new YearlyEarningsViewModel
        {
            YearlyEarnings = (YearlyEarningsOption)99,
        };

        Assert.Throws<UnreachableException>(() => _controller.YearlyEarnings(model));
    }

    [Theory]
    [InlineData(WeeklyEarningsOption.AboveThreshold, null, nameof(UserController.YearlyEarnings))]
    [InlineData(WeeklyEarningsOption.BelowThreshold, null, nameof(UserController.UniversalCredit))]
    [InlineData(WeeklyEarningsOption.AboveThreshold, ReturnTo.CheckAnswers, nameof(UserController.YearlyEarnings))]
    public void WeeklyEarningsPostSavesStateAndRedirects(WeeklyEarningsOption option, string? returnTo, string actionName)
    {
        _journeyState.YearlyEarnings = YearlyEarningsOption.BelowThreshold;
        var model = new WeeklyEarningsViewModel
        {
            WeeklyEarnings = option,
            ReturnTo = returnTo
        };
        var result = _controller.WeeklyEarnings(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void WeeklyEarningsPostInvalidSelectionReturnsViewWithError()
    {
        _journeyState.UserAge = AgeRange.UnderEighteen;
        _journeyState.WorkStatus = [WorkStatusOption.Employee];

        var model = new WeeklyEarningsViewModel();
        _controller.ModelState.AddModelError(nameof(model.WeeklyEarnings), "Faked Model Binding Error");
        var result = _controller.WeeklyEarnings(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.WeeklyEarnings)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void WeeklyEarningsGetPopulatesModelFromState()
    {
        _journeyState.UserAge = AgeRange.UnderEighteen;
        _journeyState.WorkStatus = [WorkStatusOption.Employee];
        _journeyState.WeeklyEarnings = WeeklyEarningsOption.AboveThreshold;
        var result = Assert.IsType<ViewResult>(_controller.WeeklyEarnings());
        Assert.Equal(WeeklyEarningsOption.AboveThreshold, result.Model<WeeklyEarningsViewModel>().WeeklyEarnings);
    }

    [Fact]
    public void WeeklyEarningsReturnsView()
    {
        _journeyState.UserAge = AgeRange.UnderEighteen;
        _journeyState.WorkStatus = [WorkStatusOption.Employee];
        var result = Assert.IsType<ViewResult>(_controller.WeeklyEarnings());
        Assert.NotNull(result.Model<WeeklyEarningsViewModel>());
    }

    [Fact]
    public void WeeklyEarningsPostUnreachableCoverage()
    {
        var model = new WeeklyEarningsViewModel
        {
            WeeklyEarnings = (WeeklyEarningsOption)99,
        };

        Assert.Throws<UnreachableException>(() => _controller.WeeklyEarnings(model));
    }

    [Theory]
    [InlineData(UniversalCreditOption.Receives, null, nameof(UserController.Benefits))]
    [InlineData(UniversalCreditOption.DoesNotReceive, null, nameof(UserController.Benefits))]
    [InlineData(UniversalCreditOption.Receives, ReturnTo.CheckAnswers, nameof(UserController.Benefits))]
    public void UniversalCreditPostSavesStateAndRedirects(UniversalCreditOption option, string? returnTo, string actionName)
    {
        _journeyState.Benefits = [BenefitsOption.None];
        var model = new UniversalCreditViewModel
        {
            UniversalCredit = option,
            ReturnTo = returnTo
        };

        var result = _controller.UniversalCredit(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(option, _journeyState.UniversalCredit);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void UniversalCreditPostInvalidSelectionReturnsViewWithError()
    {
        var model = new UniversalCreditViewModel();
        _controller.ModelState.AddModelError(nameof(model.UniversalCredit), "Faked Model Binding Error");
        var result = _controller.UniversalCredit(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.UniversalCredit)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void UniversalCreditGetPopulatesModelFromState()
    {
        _journeyState.UniversalCredit = UniversalCreditOption.Receives;
        var result = Assert.IsType<ViewResult>(_controller.UniversalCredit());
        Assert.Equal(UniversalCreditOption.Receives, result.Model<UniversalCreditViewModel>().UniversalCredit);
    }

    [Fact]
    public void UniversalCreditReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.UniversalCredit());
        Assert.NotNull(result.Model<UniversalCreditViewModel>());
    }

    [Theory]
    [InlineData(BenefitsOption.CarersAllowance, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.ContributionBasedEmploymentAndSupportAllowance, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.GuaranteedElementOfPensionCredit, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.IncapacityBenefit, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.LimitedCapabilityForWorkElementOfUC, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.LimitedCapabilityForWorkRelatedActivity, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.SevereDisablementAllowance, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.None, null, nameof(UserController.ChildcareSupport))]
    [InlineData(BenefitsOption.None, ReturnTo.CheckAnswers, nameof(UserController.ChildcareSupport))]
    public void BenefitsPostSavesStateAndRedirects(BenefitsOption option, string? returnTo, string actionName)
    {
        _journeyState.ChildcareSupport = [ChildcareSupportOption.None];
        var model = new BenefitsViewModel
        {
            Benefits = [option],
            ReturnTo = returnTo
        };

        var result = _controller.Benefits(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal([option], _journeyState.Benefits);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void BenefitsPostInvalidSelectionReturnsViewWithError()
    {
        var model = new BenefitsViewModel();
        _controller.ModelState.AddModelError(nameof(model.Benefits), "Faked Model Binding Error");
        var result = _controller.Benefits(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.Benefits)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void BenefitsGetPopulatesModelFromState()
    {
        _journeyState.Benefits = [BenefitsOption.CarersAllowance];
        var result = Assert.IsType<ViewResult>(_controller.Benefits());
        Assert.Equal([BenefitsOption.CarersAllowance], result.Model<BenefitsViewModel>().Benefits);
    }

    [Fact]
    public void BenefitsReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.Benefits());
        Assert.NotNull(result.Model<BenefitsViewModel>());
    }

    [Theory]
    [InlineData(ChildcareSupportOption.ChildcareVouchers, null, nameof(UserController.ChildcareVoucherReceipt))]
    [InlineData(ChildcareSupportOption.ChildcareBursaryOrGrant, null, nameof(UserController.HasPartner))]
    [InlineData(ChildcareSupportOption.None, null, nameof(UserController.HasPartner))]
    [InlineData(ChildcareSupportOption.ChildcareVouchers, ReturnTo.CheckAnswers, nameof(UserController.ChildcareVoucherReceipt))]
    public void ChildcareSupportPostSavesStateAndRedirects(ChildcareSupportOption option, string? returnTo, string actionName)
    {
        _journeyState.ChildcareVoucherReceipt = ChildcareVoucherReceiptOption.WorkplaceNurseryScheme;
        var model = new ChildcareSupportViewModel
        {
            ChildcareSupport = [option],
            ReturnTo = returnTo
        };

        var result = _controller.ChildcareSupport(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal([option], _journeyState.ChildcareSupport);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void ChildcareSupportPostInvalidSelectionReturnsViewWithError()
    {
        var model = new ChildcareSupportViewModel();
        _controller.ModelState.AddModelError(nameof(model.ChildcareSupport), "Faked Model Binding Error");
        var result = _controller.ChildcareSupport(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.ChildcareSupport)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void ChildcareSupportGetPopulatesModelFromState()
    {
        _journeyState.ChildcareSupport = [ChildcareSupportOption.ChildcareVouchers];
        var result = Assert.IsType<ViewResult>(_controller.ChildcareSupport());
        Assert.Equal([ChildcareSupportOption.ChildcareVouchers], result.Model<ChildcareSupportViewModel>().ChildcareSupport);
    }

    [Fact]
    public void ChildcareSupportReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.ChildcareSupport());
        Assert.NotNull(result.Model<ChildcareSupportViewModel>());
    }

    [Theory]
    [InlineData(ChildcareVoucherReceiptOption.WorkplaceNurseryScheme, null, nameof(UserController.HasPartner))]
    [InlineData(ChildcareVoucherReceiptOption.EmployerArrangesWithProvider, null, nameof(UserController.HasPartner))]
    [InlineData(ChildcareVoucherReceiptOption.ThroughSalarySacrifice, null, nameof(UserController.HasPartner))]
    [InlineData(ChildcareVoucherReceiptOption.WorkplaceNurseryScheme, ReturnTo.CheckAnswers, nameof(UserController.HasPartner))]
    public void ChildcareVoucherReceiptPostSavesStateAndRedirects(ChildcareVoucherReceiptOption option, string? returnTo, string actionName)
    {
        _journeyState.HasPartner = false;
        var model = new ChildcareVoucherReceiptViewModel
        {
            ChildcareVoucherReceipt = option,
            ReturnTo = returnTo
        };

        var result = _controller.ChildcareVoucherReceipt(model);
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        _journeySession.Received(1).SetState(_journeyState);
        Assert.Equal(option, _journeyState.ChildcareVoucherReceipt);
        Assert.True(_controller.ModelState.IsValid);
        Assert.Equal(actionName, redirect.ActionName);
    }

    [Fact]
    public void ChildcareVoucherReceiptPostInvalidSelectionReturnsViewWithError()
    {
        var model = new ChildcareVoucherReceiptViewModel();
        _controller.ModelState.AddModelError(nameof(model.ChildcareVoucherReceipt), "Faked Model Binding Error");
        var result = _controller.ChildcareVoucherReceipt(model);
        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey(nameof(model.ChildcareVoucherReceipt)));
        _journeySession.DidNotReceive().SetState(_journeyState);
    }

    [Fact]
    public void ChildcareVoucherReceiptGetPopulatesModelFromState()
    {
        _journeyState.ChildcareVoucherReceipt = ChildcareVoucherReceiptOption.WorkplaceNurseryScheme;
        var result = Assert.IsType<ViewResult>(_controller.ChildcareVoucherReceipt());
        Assert.Equal(ChildcareVoucherReceiptOption.WorkplaceNurseryScheme, result.Model<ChildcareVoucherReceiptViewModel>().ChildcareVoucherReceipt);
    }

    [Fact]
    public void ChildcareVoucherReceiptReturnsView()
    {
        var result = Assert.IsType<ViewResult>(_controller.ChildcareVoucherReceipt());
        Assert.NotNull(result.Model<ChildcareVoucherReceiptViewModel>());
    }

    [Fact]
    public void YearlyEarningsGetBackLinkReturnsPaidWorkWhenOnSickLeave()
    {
        _journeyState.PaidWork = PaidWorkOption.SickLeave;

        _controller.Url.Action(Arg.Is<UrlActionContext>(x => x.Action == nameof(UserController.PaidWork))).Returns("work");

        var result = Assert.IsType<ViewResult>(_controller.YearlyEarnings());

        Assert.Equal("work", result.Model<YearlyEarningsViewModel>().BackLink);
    }

    public void Dispose() { _controller.Dispose(); GC.SuppressFinalize(this); }
}
