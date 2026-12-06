using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salvia.Domain.Auth;
using Salvia.Domain.Studies;

namespace Salvia.Infrastructure.Persistence.Configurations;

public sealed class StudyCategoryConfiguration : IEntityTypeConfiguration<StudyCategory>
{
    public void Configure(EntityTypeBuilder<StudyCategory> builder)
    {
        builder.ToTable("study_categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(c => c.Slug).HasColumnName("slug").HasMaxLength(120).IsRequired();

        builder.HasIndex(c => new { c.UserId, c.Slug })
            .IsUnique()
            .HasDatabaseName("ix_study_categories_user_id_slug");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class StudyConfiguration : IEntityTypeConfiguration<Study>
{
    public void Configure(EntityTypeBuilder<Study> builder)
    {
        builder.ToTable("studies");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(s => s.CategoryId).HasColumnName("category_id").IsRequired();
        builder.Property(s => s.AppointmentId).HasColumnName("appointment_id");
        builder.Property(s => s.StudyDate).HasColumnName("study_date").IsRequired();
        builder.Property(s => s.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(s => s.Notes).HasColumnName("notes").HasMaxLength(4000);
        builder.Property(s => s.Tags).HasColumnName("tags").HasColumnType("text[]").IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(s => new { s.UserId, s.StudyDate })
            .IsDescending(false, true)
            .HasDatabaseName("ix_studies_user_id_study_date");

        builder.HasIndex(s => s.CategoryId)
            .HasDatabaseName("ix_studies_category_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<StudyCategory>()
            .WithMany()
            .HasForeignKey(s => s.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Files)
            .WithOne()
            .HasForeignKey(f => f.StudyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.Files)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class StudyFileConfiguration : IEntityTypeConfiguration<StudyFile>
{
    public void Configure(EntityTypeBuilder<StudyFile> builder)
    {
        builder.ToTable("study_files", table =>
        {
            table.HasCheckConstraint(
                "ck_study_files_size_bytes",
                "size_bytes > 0 AND size_bytes <= 26214400");
        });

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).HasColumnName("id");
        builder.Property(f => f.StudyId).HasColumnName("study_id").IsRequired();
        builder.Property(f => f.StorageKey).HasColumnName("storage_key").IsRequired();
        builder.Property(f => f.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(f => f.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
        builder.Property(f => f.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(f => f.UploadedAt).HasColumnName("uploaded_at").IsRequired();

        builder.HasIndex(f => f.StorageKey)
            .IsUnique()
            .HasDatabaseName("ix_study_files_storage_key");
    }
}
