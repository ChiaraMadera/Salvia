using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Salvia.Api.Common;
using Salvia.Application.Abstractions;
using Salvia.Application.Features.Auth;
using Salvia.Application.Features.Studies;
using Salvia.Domain.Common;

namespace Salvia.Api.Endpoints;

public static class StudiesEndpoints
{
    public static IEndpointRouteBuilder MapStudiesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder categories = endpoints.MapGroup("/api/study-categories")
            .RequireAuthorization();

        categories.MapGet("/", async (
            ClaimsPrincipal principal,
            IStudyCategoryService categoryService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            IReadOnlyList<StudyCategoryResponse> list = await categoryService.ListAsync(userId, ct);
            return Results.Ok(list);
        })
        .WithName("ListStudyCategories");

        categories.MapPost("/", async (
            CreateStudyCategoryCommand command,
            IValidator<CreateStudyCategoryCommand> validator,
            ClaimsPrincipal principal,
            IStudyCategoryService categoryService,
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

            Result<StudyCategoryResponse> result = await categoryService.CreateAsync(userId, command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/study-categories/{result.Value.Id}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("CreateStudyCategory");

        RouteGroupBuilder studies = endpoints.MapGroup("/api/studies")
            .RequireAuthorization();

        studies.MapGet("/", async (
            Guid? categoryId,
            string? search,
            DateOnly? from,
            DateOnly? to,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            StudyListFilter filter = new(categoryId, search, from, to);
            IReadOnlyList<StudySummaryResponse> list = await studyService.ListAsync(userId, filter, ct);
            return Results.Ok(list);
        })
        .WithName("ListStudies");

        studies.MapPost("/", async (
            CreateStudyCommand command,
            IValidator<CreateStudyCommand> validator,
            ClaimsPrincipal principal,
            IStudyService studyService,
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

            Result<StudyDetailResponse> result = await studyService.CreateAsync(userId, command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/studies/{result.Value.Id}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("CreateStudy");

        studies.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result<StudyDetailResponse> result = await studyService.GetByIdAsync(userId, id, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GetStudy");

        studies.MapPut("/{id:guid}", async (
            Guid id,
            UpdateStudyCommand command,
            IValidator<UpdateStudyCommand> validator,
            ClaimsPrincipal principal,
            IStudyService studyService,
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

            Result<StudyDetailResponse> result = await studyService.UpdateAsync(userId, id, command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("UpdateStudy");

        studies.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result result = await studyService.DeleteAsync(userId, id, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("DeleteStudy");

        studies.MapPost("/{id:guid}/files/upload-url", async (
            Guid id,
            RequestUploadUrlCommand command,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result<UploadUrlResponse> result = await studyService.RequestUploadUrlAsync(userId, id, command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("RequestStudyFileUploadUrl");

        studies.MapPost("/{id:guid}/files/confirm", async (
            Guid id,
            ConfirmStudyFileCommand command,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result<StudyFileResponse> result = await studyService.ConfirmFileUploadAsync(userId, id, command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/studies/{id}/files/{result.Value.Id}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("ConfirmStudyFileUpload");

        studies.MapGet("/{id:guid}/files/{fileId:guid}/download-url", async (
            Guid id,
            Guid fileId,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result<DownloadUrlResponse> result = await studyService.GetDownloadUrlAsync(userId, id, fileId, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GetStudyFileDownloadUrl");

        studies.MapDelete("/{id:guid}/files/{fileId:guid}", async (
            Guid id,
            Guid fileId,
            ClaimsPrincipal principal,
            IStudyService studyService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out Guid userId))
            {
                return AuthErrors.UserNotFound.ToProblemDetails();
            }

            Result result = await studyService.DeleteFileAsync(userId, id, fileId, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("DeleteStudyFile");

        return endpoints;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        string? claim = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");
        return Guid.TryParse(claim, out userId);
    }
}
