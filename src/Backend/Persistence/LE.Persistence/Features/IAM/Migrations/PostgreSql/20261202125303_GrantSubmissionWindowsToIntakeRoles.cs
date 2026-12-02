using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <summary>
    /// Phase 4b added intake.windows to the Intake Lecturer and Exams Clerk role templates. Roles created from those
    /// templates before then would otherwise need the template re-applied by hand in every workspace, so the grant is
    /// added to them here. Only roles that came from those templates are touched, and nothing is added twice.
    /// </summary>
    public partial class GrantSubmissionWindowsToIntakeRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "RoleClaims" ("RoleId", "ClaimType", "ClaimValue")
                SELECT role."Id", 'permission', 'intake.windows'
                FROM "Roles" AS role
                WHERE role."TemplateKey" IN ('intake-lecturer', 'intake-exams-clerk') AND NOT role."IsDeleted"
                  AND NOT EXISTS (SELECT 1 FROM "RoleClaims" AS claim
                      WHERE claim."RoleId" = role."Id" AND claim."ClaimType" = 'permission' AND claim."ClaimValue" = 'intake.windows');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Do not remove pre-existing or subsequently delegated grants on rollback.
        }
    }
}
