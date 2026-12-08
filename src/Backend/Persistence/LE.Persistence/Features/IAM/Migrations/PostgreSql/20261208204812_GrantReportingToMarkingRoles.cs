using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <summary>
    /// Phase 6 added the reporting module. Roles made from the lecturer, moderator, exams officer and exams clerk
    /// templates get the marksheet permissions their work needs, and the provisioned Tenant Administrator gets all of
    /// them, because administrators can only delegate what they hold. Only the default workspace is touched: it is the
    /// only one the ReportingModule migration gives the module to. Nothing is added twice.
    /// </summary>
    public partial class GrantReportingToMarkingRoles : Migration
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
                    ('review-lecturer', 'reporting.view'),
                    ('review-lecturer', 'reporting.issue'),
                    ('grading-lecturer', 'reporting.view'),
                    ('grading-lecturer', 'reporting.issue'),
                    ('review-moderator', 'reporting.view'),
                    ('assessment-exams-officer', 'reporting.view'),
                    ('assessment-exams-officer', 'reporting.issue'),
                    ('assessment-exams-officer', 'reporting.manage-all'),
                    ('assessment-exams-officer', 'reporting.settings'),
                    ('intake-exams-clerk', 'reporting.view'),
                    ('intake-exams-clerk', 'reporting.issue'),
                    ('intake-exams-clerk', 'reporting.manage-all'),
                    ('intake-exams-clerk', 'reporting.settings'))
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
                CROSS JOIN (VALUES ('reporting.view'), ('reporting.issue'), ('reporting.manage-all'), ('reporting.settings'))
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
