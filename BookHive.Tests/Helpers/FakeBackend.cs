using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;

namespace BookHive.Tests.Helpers;

/// Fake "BackendApi" for Frontend controller tests. Implements IHttpClientFactory,
/// so it can be passed straight into a Frontend controller constructor.
/// Every route is registered with Respond(method, "/path?query", status, json).
public sealed class FakeBackend : IHttpClientFactory
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _routes = new();
    private readonly ConcurrentQueue<string> _calls = new();

    ///All requests received, as "METHOD /path?query".
    public IReadOnlyCollection<string> Calls => _calls;

    public FakeBackend Respond(
        string method, string pathAndQuery, HttpStatusCode status, string body = "")
    {
        _routes[$"{method.ToUpperInvariant()} {pathAndQuery}"] = (status, body);
        return this;
    }

    public FakeBackend RespondJson(
        string method, string pathAndQuery, HttpStatusCode status, object value)
    {
        return Respond(method, pathAndQuery, status,
            JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    public HttpClient CreateClient(string name)
    {
        return new HttpClient(new RouteHandler(this))
        {
            BaseAddress = new Uri("http://localhost:5254/")
        };
    }

    private sealed class RouteHandler(FakeBackend owner) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string key = $"{request.Method.Method} {request.RequestUri!.PathAndQuery}";
            owner._calls.Enqueue(key);

            if (!owner._routes.TryGetValue(key, out var route))
            {
                throw new InvalidOperationException(
                    $"FakeBackend: no route registered for '{key}'.");
            }

            return Task.FromResult(new HttpResponseMessage(route.Status)
            {
                Content = new StringContent(route.Body, Encoding.UTF8, "application/json")
            });
        }
    }
}
