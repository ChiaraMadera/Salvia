using FluentValidation;
using Salvia.Application.Abstractions;
using Salvia.Domain.Common;
using Salvia.Domain.Profile;

namespace Salvia.Application.Features.Profile;

public sealed record UpsertMedicalProfileCommand(
    string? InsuranceName,
    string? InsurancePlan,
    string? InsuranceMemberId,
    string? InsurancePhone,
    string? PrimaryDoctorName,
    string? PrimaryDoctorSpecialty,
    string? PrimaryDoctorContact,
    string? Diagnosis,
    string? EmergencyNotes);

public sealed record MedicalProfileResponse(
    string? InsuranceName,
    string? InsurancePlan,
    string? InsuranceMemberId,
    string? InsurancePhone,
    string? PrimaryDoctorName,
    string? PrimaryDoctorSpecialty,
    string? PrimaryDoctorContact,
    string? Diagnosis,
    string? EmergencyNotes,
    DateTimeOffset? UpdatedAt)
{
    public static readonly MedicalProfileResponse Empty = new(
        null, null, null, null, null, null, null, null, null, null);

    public static MedicalProfileResponse FromEntity(MedicalProfile entity) =>
        new(
            entity.InsuranceName,
            entity.InsurancePlan,
            entity.InsuranceMemberId,
            entity.InsurancePhone,
            entity.PrimaryDoctorName,
            entity.PrimaryDoctorSpecialty,
            entity.PrimaryDoctorContact,
            entity.Diagnosis,
            entity.EmergencyNotes,
            entity.UpdatedAt);
}

public sealed class UpsertMedicalProfileCommandValidator : AbstractValidator<UpsertMedicalProfileCommand>
{
    public UpsertMedicalProfileCommandValidator()
    {
        RuleFor(x => x.InsuranceName).MaximumLength(150);
        RuleFor(x => x.InsurancePlan).MaximumLength(100);
        RuleFor(x => x.InsuranceMemberId).MaximumLength(100);
        RuleFor(x => x.InsurancePhone).MaximumLength(80);
        RuleFor(x => x.PrimaryDoctorName).MaximumLength(150);
        RuleFor(x => x.PrimaryDoctorSpecialty).MaximumLength(150);
        RuleFor(x => x.PrimaryDoctorContact).MaximumLength(250);
        RuleFor(x => x.Diagnosis).MaximumLength(250);
        RuleFor(x => x.EmergencyNotes).MaximumLength(2000);
    }
}

public interface IMedicalProfileService
{
    Task<MedicalProfileResponse> GetAsync(Guid userId, CancellationToken ct);
    Task<Result<MedicalProfileResponse>> UpsertAsync(Guid userId, UpsertMedicalProfileCommand command, CancellationToken ct);
}

public sealed class MedicalProfileService : IMedicalProfileService
{
    private readonly IMedicalProfileRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public MedicalProfileService(
        IMedicalProfileRepository repository,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<MedicalProfileResponse> GetAsync(Guid userId, CancellationToken ct)
    {
        MedicalProfile? profile = await _repository.GetByUserIdAsync(userId, ct);
        return profile is null
            ? MedicalProfileResponse.Empty
            : MedicalProfileResponse.FromEntity(profile);
    }

    public async Task<Result<MedicalProfileResponse>> UpsertAsync(
        Guid userId,
        UpsertMedicalProfileCommand command,
        CancellationToken ct)
    {
        DateTimeOffset now = _clock.UtcNow;
        MedicalProfile? existing = await _repository.GetByUserIdAsync(userId, ct);

        if (existing is null)
        {
            Result<MedicalProfile> created = MedicalProfile.Create(
                userId,
                command.InsuranceName,
                command.InsurancePlan,
                command.InsuranceMemberId,
                command.InsurancePhone,
                command.PrimaryDoctorName,
                command.PrimaryDoctorSpecialty,
                command.PrimaryDoctorContact,
                command.Diagnosis,
                command.EmergencyNotes,
                now);

            if (created.IsFailure)
            {
                return Result.Failure<MedicalProfileResponse>(created.Error);
            }

            await _repository.AddAsync(created.Value, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Success(MedicalProfileResponse.FromEntity(created.Value));
        }

        existing.Update(
            command.InsuranceName,
            command.InsurancePlan,
            command.InsuranceMemberId,
            command.InsurancePhone,
            command.PrimaryDoctorName,
            command.PrimaryDoctorSpecialty,
            command.PrimaryDoctorContact,
            command.Diagnosis,
            command.EmergencyNotes,
            now);

        await _unitOfWork.SaveChangesAsync(ct);
        return Result.Success(MedicalProfileResponse.FromEntity(existing));
    }
}
