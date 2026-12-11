using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <summary>
    /// Roles an administrator approves for lecturers a registrar invites. Roles already made from the lecturer templates
    /// start out approved, as new ones do (LecturerInvitationRules.DefaultTemplateKeys); administrators can withdraw it.
    /// </summary>
    public partial class AddInvitedLecturerRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "GivenToInvitedLecturers",
                table: "Roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE "Roles" SET "GivenToInvitedLecturers" = TRUE
                WHERE NOT "IsDeleted"
                  AND "TemplateKey" IN ('assessment-lecturer', 'intake-lecturer', 'grading-lecturer', 'review-lecturer', 'reporting-lecturer');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GivenToInvitedLecturers",
                table: "Roles");
        }
    }
}
