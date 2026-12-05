using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Salvia.Api.Common;
using Salvia.Application.Features.Auth;
using Salvia.Domain.Common;

namespace Salvia.Api.Endpoints;

public static class AuthEndpoints
{
    private const string RefreshCookieName = "salvia_refresh";
    private const string RefreshCookiePath = "/api/auth";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/api/auth");

        group.MapPost("/login", async (
            LoginCommand command,
            IValidator<LoginCommand> validator,
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            ValidationResult validation = await validator.ValidateAsync(command, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            Result<AuthTokensResult> result = await authService.LoginAsync(command, ct);
            if (result.IsFailure)
            {
                return result.Error.ToProblemDetails();
            }

            SetRefreshCookie(httpContext.Response, result.Value, environment);
            return Results.Ok(new AccessTokenResponse(result.Value.AccessToken));
        })
        .WithName("Login")
        .AllowAnonymous();

        group.MapPost("/refresh", async (
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            httpContext.Request.Cookies.TryGetValue(RefreshCookieName, out string? rawRefreshToken);

            Result<AuthTokensResult> result = await authService.RefreshAsync(rawRefreshToken, ct);
            if (result.IsFailure)
            {
                ClearRefreshCookie(httpContext.Response, environment);
                return result.Error.ToProblemDetails();
            }

            SetRefreshCookie(httpContext.Response, result.Value, environment);
            return Results.Ok(new AccessTokenResponse(result.Value.AccessToken));
        })
        .WithName("RefreshToken")
        .AllowAnonymous();

        group.MapPost("/logout", async (
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            httpContext.Request.Cookies.TryGetValue(RefreshCookieName, out string? rawRefreshToken);

            await authService.LogoutAsync(rawRefreshToken, ct);
            ClearRefreshCookie(httpContext.Response, environment);
            return Results.NoContent();
        })
        .WithName("Logout")
        .AllowAnonymous();

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            IAuthService authService,
            CancellationToken ct) =>
        {
            string? userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");

            if (!Guid.TryParse(userIdClaim, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result<CurrentUserResponse> result = await authService.GetCurrentUserAsync(userId, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GetCurrentUser")
        .RequireAuthorization();

        return endpoints;
    }

    private static void SetRefreshCookie(
        HttpResponse response,
        AuthTokensResult tokens,
        IHostEnvironment environment)
    {
        bool isProduction = environment.IsProduction();

        response.Cookies.Append(RefreshCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = RefreshCookiePath,
            Expires = tokens.RefreshTokenExpiresAt,
            IsEssential = true,
        });
    }

    private static void ClearRefreshCookie(HttpResponse response, IHostEnvironment environment)
    {
        bool isProduction = environment.IsProduction();

        response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = RefreshCookiePath,
        });
    }

    private sealed record AccessTokenResponse(string AccessToken);
}
