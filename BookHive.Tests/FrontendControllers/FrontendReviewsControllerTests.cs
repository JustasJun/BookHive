extern alias Frontend;

using System.Net;
using BookHive.Models;
using BookHive.Tests.Helpers;
using Frontend::BookHive.Frontend.Controllers;
using Frontend::BookHive.Frontend.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookHive.Tests.FrontendControllers;

public class FrontendReviewsControllerTests
{
    private const string ReviewsPath = "/api/reviews/user/5";
    private const string ProfilePath = "/api/account/me";

    private const string AvatarWarning =
        "Could not load your profile photo. Showing initials instead.";

    private const string OneReviewJson =
        """[{"id":1,"userId":5,"openLibraryBookId":"OL1W","bookTitle":"Dune","bookAuthor":"Frank Herbert","coverId":null,"rating":5,"text":"Great","createdAt":"2026-01-01T00:00:00Z"}]""";

    private const string ProfileJson =
        """{"id":5,"username":"reader","displayName":"Reader","bio":"Hello","avatarUrl":"/img/a.png"}""";

    private static ReviewsController Create(FakeBackend backend, int? userId = 5) =>
        new ReviewsController(backend).Prepare(userId);

    private static WriteReviewViewModel ValidModel() => new()
    {
        BookId = "OL1W",
        Title = "Dune",
        Author = "Frank Herbert",
        CoverId = "123",
        Rating = 5,
        Text = "Great"
    };

    // ---------- Write (GET) ----------

    [Fact]
    public void WriteGet_WhenNotLoggedIn_RedirectsToLogin()
    {
        IActionResult result = Create(new FakeBackend(), userId: null)
            .Write("OL1W", "Dune", "Frank Herbert", "123");

        Assert.Equal("Login", Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public void WriteGet_WhenLoggedIn_ReturnsPrefilledModel()
    {
        IActionResult result = Create(new FakeBackend())
            .Write("OL1W", "Dune", "Frank Herbert", "123");

        var model = Assert.IsType<WriteReviewViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("OL1W", model.BookId);
        Assert.Equal("Dune", model.Title);
        Assert.Equal("Frank Herbert", model.Author);
        Assert.Equal("123", model.CoverId);
    }

    // ---------- Write (POST) ----------

    [Fact]
    public async Task WritePost_WhenNotLoggedIn_RedirectsToLogin()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null).Write(ValidModel());

        Assert.Equal("Login", Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task WritePost_WhenModelInvalid_ReturnsSameView()
    {
        ReviewsController controller = Create(new FakeBackend());
        controller.ModelState.AddModelError("Text", "required");
        WriteReviewViewModel model = ValidModel();

        IActionResult result = await controller.Write(model);

        Assert.Same(model, Assert.IsType<ViewResult>(result).Model);
    }

    [Fact]
    public async Task WritePost_WhenBackendReturnsConflict_ShowsAlreadyReviewedError()
    {
        var backend = new FakeBackend().Respond("POST", "/api/reviews", HttpStatusCode.Conflict);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.Write(ValidModel());

        Assert.IsType<ViewResult>(result);
        Assert.Contains(
            controller.ModelState.Values.SelectMany(v => v.Errors),
            e => e.ErrorMessage == "You have already reviewed this book.");
    }

    [Fact]
    public async Task WritePost_WhenBackendFails_ShowsGenericError()
    {
        var backend = new FakeBackend().Respond("POST", "/api/reviews", HttpStatusCode.InternalServerError);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.Write(ValidModel());

        Assert.IsType<ViewResult>(result);
        Assert.Contains(
            controller.ModelState.Values.SelectMany(v => v.Errors),
            e => e.ErrorMessage == "Could not save the review. Try again.");
    }

    [Fact]
    public async Task WritePost_WhenSaved_RedirectsToUserPosts()
    {
        var backend = new FakeBackend().Respond("POST", "/api/reviews", HttpStatusCode.Created);

        IActionResult result = await Create(backend).Write(ValidModel());

        RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("UserPosts", redirect.ActionName);
        Assert.Equal("Reviews", redirect.ControllerName);
    }

    // ---------- UserPosts ----------

    [Fact]
    public async Task UserPosts_WhenNotLoggedIn_ReturnsUnauthorized()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null).UserPosts();

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task UserPosts_WhenBackendReturnsReviews_ShowsThem()
    {
        var backend = new FakeBackend()
            .Respond("GET", ReviewsPath, HttpStatusCode.OK, OneReviewJson)
            .Respond("GET", ProfilePath, HttpStatusCode.OK, ProfileJson);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.UserPosts();

        var reviews = Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Dune", Assert.Single(reviews).BookTitle);
        Assert.Equal("/img/a.png", controller.ViewBag.AvatarUrl);
        Assert.Null(controller.ViewBag.AvatarWarning);
    }

    [Fact]
    public async Task UserPosts_WhenBackendReturnsNull_ShowsEmptyList()
    {
        var backend = new FakeBackend()
            .Respond("GET", ReviewsPath, HttpStatusCode.OK, "null")
            .Respond("GET", ProfilePath, HttpStatusCode.OK, ProfileJson);

        IActionResult result = await Create(backend).UserPosts();

        Assert.Empty(Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model));
    }

    [Fact]
    public async Task UserPosts_WhenBackendFails_ShowsErrorWithBadGateway()
    {
        // The profile is never requested when the reviews call fails.
        var backend = new FakeBackend().Respond("GET", ReviewsPath, HttpStatusCode.InternalServerError);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.UserPosts();

        Assert.Empty(Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model));
        Assert.Equal(502, controller.Response.StatusCode);
        Assert.Equal("Could not load your posts. Try again later.", controller.ViewData["Error"]);
        Assert.DoesNotContain($"GET {ProfilePath}", backend.Calls);
    }

    [Fact]
    public async Task UserPosts_WhenProfileRequestFails_ShowsReviewsWithAvatarWarning()
    {
        var backend = new FakeBackend()
            .Respond("GET", ReviewsPath, HttpStatusCode.OK, OneReviewJson)
            .Respond("GET", ProfilePath, HttpStatusCode.InternalServerError);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.UserPosts();

        var reviews = Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Single(reviews);
        Assert.Equal(AvatarWarning, controller.ViewBag.AvatarWarning);
        Assert.Null(controller.ViewBag.AvatarUrl);
    }

    [Fact]
    public async Task UserPosts_WhenProfileIsNull_ShowsReviewsWithAvatarWarning()
    {
        var backend = new FakeBackend()
            .Respond("GET", ReviewsPath, HttpStatusCode.OK, OneReviewJson)
            .Respond("GET", ProfilePath, HttpStatusCode.OK, "null");
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.UserPosts();

        Assert.Single(Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model));
        Assert.Equal(AvatarWarning, controller.ViewBag.AvatarWarning);
    }

    [Fact]
    public async Task UserPosts_WhenProfileJsonIsInvalid_ShowsReviewsWithAvatarWarning()
    {
        var backend = new FakeBackend()
            .Respond("GET", ReviewsPath, HttpStatusCode.OK, OneReviewJson)
            .Respond("GET", ProfilePath, HttpStatusCode.OK, "{not json");
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.UserPosts();

        Assert.Single(Assert.IsType<List<Review>>(Assert.IsType<ViewResult>(result).Model));
        Assert.Equal(AvatarWarning, controller.ViewBag.AvatarWarning);
    }

    // ---------- Delete ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Delete_WhenIdIsNotPositive_ReturnsBadRequest(int reviewId)
    {
        IActionResult result = await Create(new FakeBackend()).Delete(reviewId);

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task Delete_WhenNotLoggedIn_ReturnsUnauthorized()
    {
        IActionResult result = await Create(new FakeBackend(), userId: null).Delete(7);

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Delete_WhenDeletedOrAlreadyGone_RedirectsWithoutError(HttpStatusCode backendStatus)
    {
        var backend = new FakeBackend().Respond("DELETE", "/api/reviews/7", backendStatus);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.Delete(7);

        Assert.Equal("UserPosts", Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.False(controller.TempData.ContainsKey("Error"));
    }

    [Fact]
    public async Task Delete_WhenBackendFails_SetsErrorInTempData()
    {
        var backend = new FakeBackend().Respond("DELETE", "/api/reviews/7", HttpStatusCode.InternalServerError);
        ReviewsController controller = Create(backend);

        IActionResult result = await controller.Delete(7);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Could not delete the review. Try again later.", controller.TempData["Error"]);
    }
}
