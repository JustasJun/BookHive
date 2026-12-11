using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace BookHive.Tests.Helpers;

public static class FrontendControllerTestHelper
{
    /// <summary>
    /// Gives an MVC controller everything it needs outside a real web host:
    /// a signed-in (or anonymous) user, TempData, a UrlHelper and ProblemDetails support.
    /// </summary>
    public static TController Prepare<TController>(this TController controller, int? userId)
        where TController : Controller
    {
        ClaimsIdentity identity = userId == null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()) },
                authenticationType: "Test");

        ServiceProvider services = new ServiceCollection()
            .AddSingleton<ProblemDetailsFactory, TestProblemDetailsFactory>()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity),
            RequestServices = services
        };

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new EmptyTempDataProvider());
        controller.Url = Substitute.For<IUrlHelper>();

        return controller;
    }

    private sealed class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }

    private sealed class TestProblemDetailsFactory : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(
            HttpContext httpContext, int? statusCode = null, string? title = null,
            string? type = null, string? detail = null, string? instance = null)
        {
            return new ProblemDetails { Status = statusCode, Title = title };
        }

        public override ValidationProblemDetails CreateValidationProblemDetails(
            HttpContext httpContext, ModelStateDictionary modelStateDictionary,
            int? statusCode = null, string? title = null, string? type = null,
            string? detail = null, string? instance = null)
        {
            return new ValidationProblemDetails(modelStateDictionary)
            {
                Status = statusCode,
                Title = title
            };
        }
    }
}
