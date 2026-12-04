using System.Net;
using BookHive.Tests.Helpers;

namespace BookHive.Tests.Integration;

public class ObservabilityTests
{
    [Fact]
    public async Task Get_HealthLive_ReturnsOk()
    {
        await using var factory = new BackendFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_Metrics_ReturnsPrometheusTextFormat()
    {
        await using var factory = new BackendFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/metrics");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("# TYPE", body);
    }

    [Fact]
    public async Task Get_Metrics_ContainsOnlineUsersGauge()
    {
        await using var factory = new BackendFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/metrics");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Contains("bookhive_online_users", body);
    }
}
