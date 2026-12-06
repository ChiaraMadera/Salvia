using FluentAssertions;
using Salvia.Domain.Common;
using Salvia.Domain.Profile;

namespace Salvia.Domain.UnitTests.Profile;

public sealed class MedicalProfileTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidUserId_TrimsFieldsAndSetsUpdatedAt()
    {
        Guid userId = Guid.NewGuid();
        Result<MedicalProfile> result = MedicalProfile.Create(
            userId,
            insuranceName: "  OSDE  ",
            insurancePlan: " 310 ",
            insuranceMemberId: " 12345678 ",
            insurancePhone: " 0810-888-7788 ",
            primaryDoctorName: " Dra. Pérez ",
            primaryDoctorSpecialty: " Endocrinología ",
            primaryDoctorContact: " Hospital Italiano ",
            diagnosis: " HSC perdedora de sal ",
            emergencyNotes: " Hidrocortisona ante estrés agudo ",
            updatedAt: FixedNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.UserId.Should().Be(userId);
        result.Value.InsuranceName.Should().Be("OSDE");
        result.Value.InsurancePlan.Should().Be("310");
        result.Value.Diagnosis.Should().Be("HSC perdedora de sal");
        result.Value.UpdatedAt.Should().Be(FixedNow);
    }

    [Fact]
    public void Create_WithEmptyUserId_ReturnsValidationFailure()
    {
        Result<MedicalProfile> result = MedicalProfile.Create(
            Guid.Empty,
            null, null, null, null, null, null, null, null, null,
            FixedNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MedicalProfile.InvalidUser");
    }

    [Fact]
    public void Update_ReplacesValuesAndAdvancesUpdatedAt()
    {
        MedicalProfile profile = MedicalProfile.Create(
            Guid.NewGuid(),
            "OSDE", "210", "111", "0800", "Dra. A", "Endo", "Tel 1", "HSC", "Nota 1",
            FixedNow).Value;

        DateTimeOffset later = FixedNow.AddHours(2);
        profile.Update(
            "Swiss Medical", "SMG30", "222", "0810", "Dra. B", "Endocrinología", "Tel 2", "HSC perdedora de sal", "Nota 2",
            later);

        profile.InsuranceName.Should().Be("Swiss Medical");
        profile.InsurancePlan.Should().Be("SMG30");
        profile.PrimaryDoctorName.Should().Be("Dra. B");
        profile.UpdatedAt.Should().Be(later);
    }
}
