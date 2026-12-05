using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Salvia.Api.IntegrationTests.Infrastructure;

namespace Salvia.Api.IntegrationTests.Auth;

public sealed class AuthEndpointsTests : IClassFixture<SalviaWebApplicationFactory>
{
    private readonly SalviaWebApplicationFactory _factory;

    public AuthEndpointsTests(SalviaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TC01_GetMe_WithoutToken_Returns401ProblemDetails()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task TC01_GetMe_WithInvalidToken_Returns401ProblemDetails()
    {
        using HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");

        HttpResponseMessage response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task TC01_GetMe_WithExpiredToken_Returns401ProblemDetails()
    {
        SymmetricSecurityKey signingKey = new(Encoding.UTF8.GetBytes(SalviaWebApplicationFactory.JwtSecret));
        JwtSecurityToken expiredJwt = new(
            issuer: "salvia-api-test",
            audience: "salvia-client-test",
            claims: [new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            notBefore: DateTime.UtcNow.AddMinutes(-20),
            expires: DateTime.UtcNow.AddMinutes(-5),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        string expiredToken = new JwtSecurityTokenHandler().WriteToken(expiredJwt);

        using HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);

        HttpResponseMessage response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task TC02_LoginRefreshLogout_ThenRefreshWithRevokedToken_Returns401()
    {
        using HttpClient client = _factory.CreateClient();

        // 1. Login
        HttpResponseMessage loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = SalviaWebApplicationFactory.SeedEmail,
            password = SalviaWebApplicationFactory.SeedPassword,
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        LoginResponse? loginPayload = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        loginPayload.Should().NotBeNull();
        loginPayload!.AccessToken.Should().NotBeNullOrWhiteSpace();

        string loginCookie = ExtractRefreshCookieHeader(loginResponse);
        loginCookie.Should().StartWith("salvia_refresh=");

        // 2. Access protected endpoint with Bearer
        using HttpRequestMessage meRequest = new(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginPayload.AccessToken);
        HttpResponseMessage meResponse = await client.SendAsync(meRequest);

        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        MeResponse? mePayload = await meResponse.Content.ReadFromJsonAsync<MeResponse>();
        mePayload!.Email.Should().Be(SalviaWebApplicationFactory.SeedEmail);

        // 3. Refresh rotates token
        using HttpRequestMessage refreshRequest = new(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add("Cookie", loginCookie);
        HttpResponseMessage refreshResponse = await client.SendAsync(refreshRequest);

        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        LoginResponse? refreshPayload = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>();
        refreshPayload!.AccessToken.Should().NotBeNullOrWhiteSpace();
        string rotatedCookie = ExtractRefreshCookieHeader(refreshResponse);
        rotatedCookie.Should().NotBe(loginCookie);

        // 4. Logout revokes rotated token
        using HttpRequestMessage logoutRequest = new(HttpMethod.Post, "/api/auth/logout");
        logoutRequest.Headers.Add("Cookie", rotatedCookie);
        HttpResponseMessage logoutResponse = await client.SendAsync(logoutRequest);
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // 5. Retry refresh with revoked token -> 401 ProblemDetails
        using HttpRequestMessage revokedRefreshRequest = new(HttpMethod.Post, "/api/auth/refresh");
        revokedRefreshRequest.Headers.Add("Cookie", rotatedCookie);
        HttpResponseMessage revokedRefreshResponse = await client.SendAsync(revokedRefreshRequest);

        revokedRefreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        revokedRefreshResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Login_WithUnknownEmailOrWrongPassword_ReturnsSameGeneric401ProblemDetails()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "nobody@salvia.local",
            password = SalviaWebApplicationFactory.SeedPassword,
        });
        HttpResponseMessage wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = SalviaWebApplicationFactory.SeedEmail,
            password = "WrongPassword123!",
        });

        unknownEmail.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        ProblemDetails? p1 = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        ProblemDetails? p2 = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        p1!.Detail.Should().Be(p2!.Detail);
    }

    [Fact]
    public async Task RegisterEndpoint_DoesNotExist()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "attacker@salvia.local",
            password = "Password123!",
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static string ExtractRefreshCookieHeader(HttpResponseMessage response)
    {
        response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies).Should().BeTrue();
        string? refreshCookie = cookies!.FirstOrDefault(c => c.StartsWith("salvia_refresh=", StringComparison.Ordinal));
        refreshCookie.Should().NotBeNull();
        refreshCookie!.Should().Contain("httponly", "refresh token cookie must be HttpOnly");
        return refreshCookie.Split(';', 2)[0];
    }

    private sealed record LoginResponse(string AccessToken);
    private sealed record MeResponse(Guid Id, string Email);
}
