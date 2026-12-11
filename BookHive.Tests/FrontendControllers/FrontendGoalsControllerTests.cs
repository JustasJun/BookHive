extern alias Frontend;

using System.Net;
using BookHive.Models;
using BookHive.Tests.Helpers;
using Frontend::BookHive.Frontend.Controllers;
using Frontend::BookHive.Frontend.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookHive.Tests.FrontendControllers;

public class FrontendGoalsControllerTests
{
    private const string ProgressJson =
        """{"period":"OneMonth","startedAt":"2026-01-01T00:00:00Z","endsAt":"2026-02-01T00:00:00Z","daysLeft":10,"targetBooks":5,"booksRead":2,"percentage":40,"expectedByNow":3,"paceDifference":-1,"isCompleted":false,"status":"Active"}""";

    private const string HistoryJson =
        """[{"id":1,"period":"OneMonth","targetBooks":5,"booksRead":5,"status":"Completed","startedAt":"2025-12-01T00:00:00Z","finishedAt":"2026-01-01T00:00:00Z"}]""";

    private static GoalsController Create(FakeBackend backend, int? userId = 1) =>
        new GoalsController(backend).Prepare(userId);

    // ---------- Index ----------

    [Fact]
    public async Task Index_WhenNotLoggedIn_RedirectsToLogin()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null).Index();

        RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Login", redirect.ActionName);
        Assert.Equal("Account", redirect.ControllerName);
    }

    [Fact]
    public async Task Index_WhenBackendReturnsEverything_FillsModel()
    {
        var backend = new FakeBackend()
            .Respond("GET", "/api/goals/progress", HttpStatusCode.OK, ProgressJson)
            .Respond("GET", "/api/goals/history", HttpStatusCode.OK, HistoryJson);

        ViewResult view = Assert.IsType<ViewResult>(await Create(backend).Index(edit: true));

        var model = Assert.IsType<GoalsPageViewModel>(view.Model);
        Assert.Equal(5, model.Current!.TargetBooks);
        Assert.Single(model.History);
        Assert.Equal(true, view.ViewData["Edit"]);
    }

    [Fact]
    public async Task Index_WhenBackendHasNoGoal_ReturnsEmptyModel()
    {
        var backend = new FakeBackend()
            .Respond("GET", "/api/goals/progress", HttpStatusCode.NotFound)
            .Respond("GET", "/api/goals/history", HttpStatusCode.NotFound);

        IActionResult result = await Create(backend).Index();

        var model = Assert.IsType<GoalsPageViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Null(model.Current);
        Assert.Empty(model.History);
    }

    [Fact]
    public async Task Index_WhenHistoryIsNull_ReturnsEmptyHistory()
    {
        var backend = new FakeBackend()
            .Respond("GET", "/api/goals/progress", HttpStatusCode.OK, ProgressJson)
            .Respond("GET", "/api/goals/history", HttpStatusCode.OK, "null");

        IActionResult result = await Create(backend).Index();

        var model = Assert.IsType<GoalsPageViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.NotNull(model.Current);
        Assert.Empty(model.History);
    }

    // ---------- SetGoal ----------

    [Fact]
    public async Task SetGoal_WhenNotLoggedIn_RedirectsToLogin()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null)
            .SetGoal(GoalPeriod.OneMonth, 5);

        Assert.Equal("Login", Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task SetGoal_WhenSaved_RedirectsToIndex()
    {
        var backend = new FakeBackend().Respond("POST", "/api/goals", HttpStatusCode.OK);

        IActionResult result = await Create(backend).SetGoal(GoalPeriod.OneMonth, 5);

        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task SetGoal_WhenBackendRejects_ReturnsIndexViewWithError()
    {
        var backend = new FakeBackend().Respond("POST", "/api/goals", HttpStatusCode.BadRequest);
        GoalsController controller = Create(backend);

        IActionResult result = await controller.SetGoal(GoalPeriod.OneMonth, 0);

        ViewResult view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        Assert.IsType<GoalsPageViewModel>(view.Model);
        Assert.Equal(true, view.ViewData["Edit"]);
        Assert.Contains(
            controller.ModelState[string.Empty]!.Errors,
            e => e.ErrorMessage == "Could not set reading goal.");
    }
}
