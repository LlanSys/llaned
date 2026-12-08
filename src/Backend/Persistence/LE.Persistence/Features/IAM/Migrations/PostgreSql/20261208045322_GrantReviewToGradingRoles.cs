using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <summary>
    /// Phase 5 added the review module. Lecturers whose role came from the Grading Lecturer template, and clerks whose
    /// role came from the Exams Clerk template, get the review permissions without the template being applied again in
    /// every workspace. Only roles that came from those templates are touched, and nothing is added twice.
    /// </summary>
    public partial class GrantReviewToGradingRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "RoleClaims" ("RoleId", "ClaimType", "ClaimValue")
                SELECT role."Id", 'permission', granted."Permission"
                FROM "Roles" AS role
                JOIN (VALUES
                    ('grading-lecturer', 'review.view'), ('grading-lecturer', 'review.mark'), ('grading-lecturer', 'review.release'),
                    ('intake-exams-clerk', 'review.view'), ('intake-exams-clerk', 'review.mark'), ('intake-exams-clerk', 'review.moderate'),
                    ('intake-exams-clerk', 'review.release'), ('intake-exams-clerk', 'review.manage-all'))
                    AS granted ("TemplateKey", "Permission") ON granted."TemplateKey" = role."TemplateKey"
                WHERE NOT role."IsDeleted"
                  AND NOT EXISTS (SELECT 1 FROM "RoleClaims" AS claim
                      WHERE claim."RoleId" = role."Id" AND claim."ClaimType" = 'permission' AND claim."ClaimValue" = granted."Permission");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Do not remove pre-existing or subsequently delegated grants on rollback.
        }
    }
}
