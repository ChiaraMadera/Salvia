using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salvia.Domain.Auth;
using Salvia.Domain.Profile;

namespace Salvia.Infrastructure.Persistence.Configurations;

public sealed class MedicalProfileConfiguration : IEntityTypeConfiguration<MedicalProfile>
{
    public void Configure(EntityTypeBuilder<MedicalProfile> builder)
    {
        builder.ToTable("medical_profiles");

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.Id).HasColumnName("id");
        builder.Property(profile => profile.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(profile => profile.InsuranceName).HasColumnName("insurance_name").HasMaxLength(150);
        builder.Property(profile => profile.InsurancePlan).HasColumnName("insurance_plan").HasMaxLength(100);
        builder.Property(profile => profile.InsuranceMemberId).HasColumnName("insurance_member_id").HasMaxLength(100);
        builder.Property(profile => profile.InsurancePhone).HasColumnName("insurance_phone").HasMaxLength(80);
        builder.Property(profile => profile.PrimaryDoctorName).HasColumnName("primary_doctor_name").HasMaxLength(150);
        builder.Property(profile => profile.PrimaryDoctorSpecialty).HasColumnName("primary_doctor_specialty").HasMaxLength(150);
        builder.Property(profile => profile.PrimaryDoctorContact).HasColumnName("primary_doctor_contact").HasMaxLength(250);
        builder.Property(profile => profile.Diagnosis).HasColumnName("diagnosis").HasMaxLength(250);
        builder.Property(profile => profile.EmergencyNotes).HasColumnName("emergency_notes").HasMaxLength(2000);
        builder.Property(profile => profile.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(profile => profile.UserId)
            .IsUnique()
            .HasDatabaseName("ix_medical_profiles_user_id");

        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<MedicalProfile>(profile => profile.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
