using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salvia.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206002325_AddMedicalProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "medical_profiles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                insurance_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                insurance_plan = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                insurance_member_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                insurance_phone = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                primary_doctor_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                primary_doctor_specialty = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                primary_doctor_contact = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                diagnosis = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                emergency_notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_medical_profiles", x => x.id);
                table.ForeignKey(
                    name: "FK_medical_profiles_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_medical_profiles_user_id",
            table: "medical_profiles",
            column: "user_id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "medical_profiles");
    }
}
