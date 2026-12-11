
extern alias Frontend;

using System.Net;
using Frontend::BookHive.Frontend.Controllers;
using Frontend::BookHive.Frontend.Models;
using BookHive.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace BookHive.Tests.FrontendControllers;

public class FrontendProfileControllerTests
{
    private const string ProfilePath = "/api/account/me";
    private const string UserPath = "/api/account/users/reader";

    private const string ProfileJson =
        """
        {
            "id": 5,
            "username": "reader",
            "displayName": "Reader",
            "bio": "Hello",
            "avatarUrl": "/img/avatar.png"
        }
        """;

    private const string AccountJson =
        """
        {
            "profile": {
                "id": 5,
                "username": "reader",
                "displayName": "Reader",
                "bio": "Hello",
                "avatarUrl": "/img/avatar.png"
            },
            "bookCount": 3,
            "followersCount": 10,
            "followingCount": 4,
            "reviews": []
        }
        """;

    private const string UsersJson =
        """
        [
            {
                "id": 5,
                "username": "reader",
                "displayName": "Reader",
                "avatarUrl": "/img/avatar.png"
            },
            {
                "id": 8,
                "username": "another",
                "displayName": "Another User",
                "avatarUrl": null
            }
        ]
        """;

    private static ProfileController Create(
        FakeBackend backend,
        int? userId = 5)
    {
        return new ProfileController(backend).Prepare(userId);
    }

    private static EditProfileViewModel ValidModel() => new()
    {
        DisplayName = "Reader",
        Bio = "My bio",
        AvatarUrl = "https://example.com/avatar.png"
    };
    // -------------VIEW PROFILE

    [Fact]
    public async Task ViewProfile_WhenUserDoesNotExist_ReturnsNotFound()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.NotFound));

        IActionResult result = await controller.ViewProfile("reader");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewProfile_WhenBackendFails_ReturnsBadGateway()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.InternalServerError));

        IActionResult result = await controller.ViewProfile("reader");

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(502, problem.StatusCode);
    }

    [Fact]
    public async Task ViewProfile_WhenProfileIsNull_ThrowsException()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.OK, "null"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => controller.ViewProfile("reader"));
    }

    [Fact]
    public async Task ViewProfile_WhenUserIsOwner_DoesNotRequestFollowStatus()
    {
        var backend = new FakeBackend().Respond(
            "GET", UserPath, HttpStatusCode.OK, AccountJson);

        ProfileController controller = Create(backend, userId: 5);

        IActionResult result = await controller.ViewProfile("reader");

        var model = Assert.IsType<UserAccountViewModel>(
            Assert.IsType<ViewResult>(result).Model);

        Assert.True(model.IsOwner);
        Assert.False(model.IsFollowing);

        Assert.DoesNotContain(
            backend.Calls,
            call => call.Contains("/is-following"));
    }

    [Fact]
    public async Task ViewProfile_WhenViewingAnotherUser_LoadsFollowStatus()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "GET",
                "/api/follows/5/is-following",
                HttpStatusCode.OK,
                "true");

        ProfileController controller = Create(backend, userId: 10);

        IActionResult result = await controller.ViewProfile("reader");

        var model = Assert.IsType<UserAccountViewModel>(
            Assert.IsType<ViewResult>(result).Model);

        Assert.False(model.IsOwner);
        Assert.True(model.IsFollowing);
    }

    [Fact]
    public async Task ViewProfile_WhenFollowRequestFails_ReturnsBadGateway()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "GET",
                "/api/follows/5/is-following",
                HttpStatusCode.InternalServerError);

        ProfileController controller = Create(backend, userId: 10);

        IActionResult result = await controller.ViewProfile("reader");

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(502, problem.StatusCode);
    }

    // -------------GET FOLLOW LIST

    [Theory]
    [InlineData("invalid")]
    [InlineData("friends")]
    [InlineData("")]
    public async Task GetFollowList_WhenListTypeIsInvalid_ReturnsNotFound(
        string listType)
    {
        ProfileController controller = Create(new FakeBackend());

        IActionResult result = await controller.GetFollowList(
            "reader", listType);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetFollowList_WhenProfileDoesNotExist_ReturnsNotFound()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.NotFound));

        IActionResult result = await controller.GetFollowList(
            "reader", "followers");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetFollowList_WhenProfileRequestFails_ReturnsBadGateway()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.InternalServerError));

        IActionResult result = await controller.GetFollowList(
            "reader", "followers");

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(502, problem.StatusCode);
    }

    [Fact]
    public async Task GetFollowList_WhenListRequestFails_ReturnsBadGateway()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "GET",
                "/api/follows/5/followers",
                HttpStatusCode.InternalServerError);

        ProfileController controller = Create(backend);

        IActionResult result = await controller.GetFollowList(
            "reader", "followers");

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(502, problem.StatusCode);
    }

    [Fact]
    public async Task GetFollowList_WhenSuccessful_ReturnsJson()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "GET",
                "/api/follows/5/followers",
                HttpStatusCode.OK,
                UsersJson);

        ProfileController controller = Create(backend);

        IActionResult result = await controller.GetFollowList(
            "reader", "followers");

        Assert.IsType<JsonResult>(result);
    }

    [Fact]
    public async Task GetFollowList_WhenListIsNull_ThrowsException()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "GET",
                "/api/follows/5/following",
                HttpStatusCode.OK,
                "null");

        ProfileController controller = Create(backend);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => controller.GetFollowList("reader", "following"));
    }

    // -------------FOLLOW

    [Fact]
    public async Task Follow_WhenUserRequestFails_SetsErrorAndRedirects()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.NotFound));

        IActionResult result = await controller.Follow("reader");

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(
            "Could not find this user.",
            controller.TempData["ProfileError"]);
    }

    [Fact]
    public async Task Follow_WhenUserIsNull_ThrowsException()
    {
        ProfileController controller = Create(
            new FakeBackend().Respond(
                "GET", UserPath, HttpStatusCode.OK, "null"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => controller.Follow("reader"));
    }

    [Fact]
    public async Task Follow_WhenBackendFails_SetsError()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond(
                "POST",
                "/api/follows/5",
                HttpStatusCode.InternalServerError);

        ProfileController controller = Create(backend);

        IActionResult result = await controller.Follow("reader");

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(
            "Could not follow this user. Please try again.",
            controller.TempData["ProfileError"]);
    }

    [Fact]
    public async Task Follow_WhenSuccessful_RedirectsToProfile()
    {
        var backend = new FakeBackend()
            .Respond("GET", UserPath, HttpStatusCode.OK, AccountJson)
            .Respond("POST", "/api/follows/5", HttpStatusCode.OK);

        ProfileController controller = Create(backend);

        IActionResult result = await controller.Follow("reader");

        var redirect = Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("ViewProfile", redirect.ActionName);
        Assert.Equal("reader", redirect.RouteValues!["username"]);
        Assert.False(controller.TempData.ContainsKey("ProfileError"));
    }
}
