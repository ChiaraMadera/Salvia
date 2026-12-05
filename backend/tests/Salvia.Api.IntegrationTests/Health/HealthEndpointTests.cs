using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Salvia.Api.IntegrationTests.Infrastructure;

namespace Salvia.Api.IntegrationTests.Health;

public sealed class HealthEndpointTests : IClassFixture<SalviaWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(SalviaWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_WhenDatabaseIsReachable_ReturnsOkWithHealthyStatus()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        HealthResponse? payload = await response.Content.ReadFromJsonAsync<HealthResponse>();
        payload.Should().NotBeNull();
        payload!.Status.Should().Be("Healthy");
        payload.Database.Should().Be("Healthy");
    }

    private sealed record HealthResponse(string Status, string Database);
}
