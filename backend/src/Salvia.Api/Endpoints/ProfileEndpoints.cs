using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Salvia.Api.Common;
using Salvia.Application.Features.Auth;
using Salvia.Application.Features.Profile;
using Salvia.Domain.Common;

namespace Salvia.Api.Endpoints;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/api/profile")
            .RequireAuthorization();

        group.MapGet("/", async (
            ClaimsPrincipal principal,
            IMedicalProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            MedicalProfileResponse profile = await profileService.GetAsync(userId, ct);
            return Results.Ok(profile);
        })
        .WithName("GetMedicalProfile");

        group.MapPut("/", async (
            UpsertMedicalProfileCommand command,
            IValidator<UpsertMedicalProfileCommand> validator,
            ClaimsPrincipal principal,
            IMedicalProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            ValidationResult validation = await validator.ValidateAsync(command, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            Result<MedicalProfileResponse> result = await profileService.UpsertAsync(userId, command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("UpsertMedicalProfile");

        return endpoints;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        string? claim = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");
        return Guid.TryParse(claim, out userId);
    }
}
