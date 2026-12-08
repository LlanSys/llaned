using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <summary>
    /// Phase 5 added the review module. Lecturers whose role came from the Grading Lecturer template, and clerks whose
    /// role came from the Exams Clerk template, get the review permissions without the template being applied again.
    /// The provisioned Tenant Administrator gets all of them, because administrators can only delegate what they hold.
    /// Only the default workspace is touched: it is the only one the ReviewModule migration gives the module to, and a
    /// role holding a permission from a module its workspace lacks can no longer be assigned. Nothing is added twice.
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
                  AND role."TenantId" = '0194f700-0000-7000-8000-000000000001'
                  AND NOT EXISTS (SELECT 1 FROM "RoleClaims" AS claim
                      WHERE claim."RoleId" = role."Id" AND claim."ClaimType" = 'permission' AND claim."ClaimValue" = granted."Permission");
                """);

            // As in CompleteTenantSettingsAdministration: only the provisioning-owned role, never a copy of its template.
            migrationBuilder.Sql(
                """
                INSERT INTO "RoleClaims" ("RoleId", "ClaimType", "ClaimValue")
                SELECT role."Id", 'permission', granted."Permission"
                FROM "Roles" AS role
                CROSS JOIN (VALUES ('review.view'), ('review.mark'), ('review.moderate'), ('review.release'), ('review.manage-all'))
                    AS granted ("Permission")
                WHERE role."Name" = 'Tenant Administrator' AND role."NormalizedName" = 'TENANT ADMINISTRATOR'
                  AND role."TemplateKey" = 'iam-administrator' AND NOT role."IsDeleted"
                  AND role."TenantId" = '0194f700-0000-7000-8000-000000000001'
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
