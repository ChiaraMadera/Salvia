using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salvia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206003037_AddStudiesAndFiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "study_categories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_study_categories", x => x.id);
                table.ForeignKey(
                    name: "FK_study_categories_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "studies",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                appointment_id = table.Column<Guid>(type: "uuid", nullable: true),
                study_date = table.Column<DateOnly>(type: "date", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                tags = table.Column<string[]>(type: "text[]", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_studies", x => x.id);
                table.ForeignKey(
                    name: "FK_studies_study_categories_category_id",
                    column: x => x.category_id,
                    principalTable: "study_categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_studies_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "study_files",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                study_id = table.Column<Guid>(type: "uuid", nullable: false),
                storage_key = table.Column<string>(type: "text", nullable: false),
                file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                size_bytes = table.Column<long>(type: "bigint", nullable: false),
                uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_study_files", x => x.id);
                table.CheckConstraint("ck_study_files_size_bytes", "size_bytes > 0 AND size_bytes <= 26214400");
                table.ForeignKey(
                    name: "FK_study_files_studies_study_id",
                    column: x => x.study_id,
                    principalTable: "studies",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_studies_category_id",
            table: "studies",
            column: "category_id");

        migrationBuilder.CreateIndex(
            name: "ix_studies_user_id_study_date",
            table: "studies",
            columns: new[] { "user_id", "study_date" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "ix_study_categories_user_id_slug",
            table: "study_categories",
            columns: new[] { "user_id", "slug" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_study_files_storage_key",
            table: "study_files",
            column: "storage_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_study_files_study_id",
            table: "study_files",
            column: "study_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "study_files");

        migrationBuilder.DropTable(
            name: "studies");

        migrationBuilder.DropTable(
            name: "study_categories");
    }
}
