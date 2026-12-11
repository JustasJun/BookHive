extern alias Frontend;

using System.Net;
using BookHive.Tests.Helpers;
using Frontend::BookHive.Frontend.Controllers;
using Frontend::BookHive.Frontend.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookHive.Tests.FrontendControllers;

// Login / Register / Logout are already covered by Integration/AccountAuthenticationTests.
// This file covers the parts they do not touch: the simple GET views and UserAccount().
public class FrontendAccountControllerTests
{
    private const string ProfilePath = "/api/account/me";
    private const string IdsPath = "/api/library/ids";
    private const string ReviewsPath = "/api/reviews/user/5";
    private const string CountsPath = "/api/follows/5/counts";

    private const string ProfileJson =
        """{"id":5,"username":"reader","displayName":"Reader","bio":"Hello","avatarUrl":null}""";

    private const string ReviewsJson =
        """[{"id":1,"userId":5,"openLibraryBookId":"OL1W","bookTitle":"Dune","bookAuthor":"Frank Herbert","coverId":null,"rating":5,"text":"Great","createdAt":"2026-01-01T00:00:00Z"}]""";

    private static FakeBackend HealthyBackend() => new FakeBackend()
        .Respond("GET", ProfilePath, HttpStatusCode.OK, ProfileJson)
        .Respond("GET", IdsPath, HttpStatusCode.OK, """["OL1W","OL2W"]""")
        .Respond("GET", ReviewsPath, HttpStatusCode.OK, ReviewsJson)
        .Respond("GET", CountsPath, HttpStatusCode.OK, """{"followers":3,"following":4}""");

    private static AccountController Create(FakeBackend backend, int? userId = 5) =>
        new AccountController(backend).Prepare(userId);

    // ---------- simple GET views ----------

    [Fact]
    public void Index_ReturnsView() =>
        Assert.IsType<ViewResult>(Create(new FakeBackend(), null).Index());

    [Fact]
    public void LoginGet_ReturnsView() =>
        Assert.IsType<ViewResult>(Create(new FakeBackend(), null).Login());

    [Fact]
    public void RegisterGet_ReturnsView() =>
        Assert.IsType<ViewResult>(Create(new FakeBackend(), null).Register());

    //UserAccount

    [Fact]
    public async Task UserAccount_WhenNotLoggedIn_ReturnsUnauthorized()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null).UserAccount();

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task UserAccount_WhenBackendReturnsEverything_BuildsViewModel()
    {
        IActionResult result = await Create(HealthyBackend()).UserAccount();

        var model = Assert.IsType<UserAccountViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("reader", model.Profile.Username);
        Assert.Equal(2, model.BookCount);
        Assert.Equal(3, model.FollowersCount);
        Assert.Equal(4, model.FollowingCount);
        Assert.Single(model.Reviews);
        Assert.True(model.IsOwner);
    }

    [Theory]
    [InlineData(ProfilePath)]
    [InlineData(IdsPath)]
    [InlineData(ReviewsPath)]
    [InlineData(CountsPath)]
    public async Task UserAccount_WhenAnyBackendCallFails_ReturnsBadGateway(string failingPath)
    {
        FakeBackend backend = HealthyBackend()
            .Respond("GET", failingPath, HttpStatusCode.InternalServerError);

        IActionResult result = await Create(backend).UserAccount();

        Assert.Equal(502, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Theory]
    [InlineData(ProfilePath)]
    [InlineData(IdsPath)]
    [InlineData(ReviewsPath)]
    [InlineData(CountsPath)]
    public async Task UserAccount_WhenBackendReturnsNullBody_ReturnsBadGateway(string nullPath)
    {
        FakeBackend backend = HealthyBackend()
            .Respond("GET", nullPath, HttpStatusCode.OK, "null");

        IActionResult result = await Create(backend).UserAccount();

        Assert.Equal(502, Assert.IsType<ObjectResult>(result).StatusCode);
    }
}
