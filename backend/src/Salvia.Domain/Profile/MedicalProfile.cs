using Salvia.Domain.Common;

namespace Salvia.Domain.Profile;

public sealed class MedicalProfile
{
    private MedicalProfile()
    {
    }

    private MedicalProfile(
        Guid id,
        Guid userId,
        string? insuranceName,
        string? insurancePlan,
        string? insuranceMemberId,
        string? insurancePhone,
        string? primaryDoctorName,
        string? primaryDoctorSpecialty,
        string? primaryDoctorContact,
        string? diagnosis,
        string? emergencyNotes,
        DateTimeOffset updatedAt)
    {
        Id = id;
        UserId = userId;
        InsuranceName = insuranceName;
        InsurancePlan = insurancePlan;
        InsuranceMemberId = insuranceMemberId;
        InsurancePhone = insurancePhone;
        PrimaryDoctorName = primaryDoctorName;
        PrimaryDoctorSpecialty = primaryDoctorSpecialty;
        PrimaryDoctorContact = primaryDoctorContact;
        Diagnosis = diagnosis;
        EmergencyNotes = emergencyNotes;
        UpdatedAt = updatedAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string? InsuranceName { get; private set; }
    public string? InsurancePlan { get; private set; }
    public string? InsuranceMemberId { get; private set; }
    public string? InsurancePhone { get; private set; }
    public string? PrimaryDoctorName { get; private set; }
    public string? PrimaryDoctorSpecialty { get; private set; }
    public string? PrimaryDoctorContact { get; private set; }
    public string? Diagnosis { get; private set; }
    public string? EmergencyNotes { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<MedicalProfile> Create(
        Guid userId,
        string? insuranceName,
        string? insurancePlan,
        string? insuranceMemberId,
        string? insurancePhone,
        string? primaryDoctorName,
        string? primaryDoctorSpecialty,
        string? primaryDoctorContact,
        string? diagnosis,
        string? emergencyNotes,
        DateTimeOffset updatedAt)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<MedicalProfile>(DomainError.Validation(
                "MedicalProfile.InvalidUser",
                "User id is required."));
        }

        return Result.Success(new MedicalProfile(
            Guid.NewGuid(),
            userId,
            Normalize(insuranceName),
            Normalize(insurancePlan),
            Normalize(insuranceMemberId),
            Normalize(insurancePhone),
            Normalize(primaryDoctorName),
            Normalize(primaryDoctorSpecialty),
            Normalize(primaryDoctorContact),
            Normalize(diagnosis),
            Normalize(emergencyNotes),
            updatedAt));
    }

    public void Update(
        string? insuranceName,
        string? insurancePlan,
        string? insuranceMemberId,
        string? insurancePhone,
        string? primaryDoctorName,
        string? primaryDoctorSpecialty,
        string? primaryDoctorContact,
        string? diagnosis,
        string? emergencyNotes,
        DateTimeOffset updatedAt)
    {
        InsuranceName = Normalize(insuranceName);
        InsurancePlan = Normalize(insurancePlan);
        InsuranceMemberId = Normalize(insuranceMemberId);
        InsurancePhone = Normalize(insurancePhone);
        PrimaryDoctorName = Normalize(primaryDoctorName);
        PrimaryDoctorSpecialty = Normalize(primaryDoctorSpecialty);
        PrimaryDoctorContact = Normalize(primaryDoctorContact);
        Diagnosis = Normalize(diagnosis);
        EmergencyNotes = Normalize(emergencyNotes);
        UpdatedAt = updatedAt;
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}
