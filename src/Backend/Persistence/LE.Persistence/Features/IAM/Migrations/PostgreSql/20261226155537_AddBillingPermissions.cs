using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddBillingPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Action", "Context", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "ModuleKey", "Resource", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { new Guid("0194f700-0000-7000-8000-0000000001b4"), "view_billing", "ControlPlane", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "00000000-0000-0000-0000-000000000001", null, null, "Platform operation: view billing accounts, plans and calculated charges.", true, false, "control_plane.view_billing", "iam", "control_plane", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f700-0000-7000-8000-0000000001b5"), "view_billing_margins", "ControlPlane", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "00000000-0000-0000-0000-000000000001", null, null, "Platform operation: view costs, markups and margins.", true, false, "control_plane.view_billing_margins", "iam", "control_plane", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null },
                    { new Guid("0194f700-0000-7000-8000-0000000001b6"), "manage_billing_prices", "ControlPlane", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "00000000-0000-0000-0000-000000000001", null, null, "Platform operation: manage billing accounts, plans, prices, tax codes and exchange rates.", true, false, "control_plane.manage_billing_prices", "iam", "control_plane", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null }
                });

            // Only someone who holds a permission can grant it, so the staff who manage staff receive these to pass on.
            migrationBuilder.Sql("""
                INSERT INTO "UserClaims" ("UserId", "ClaimType", "ClaimValue")
                SELECT u."Id", 'permission', p."Permission"
                FROM "Users" u
                CROSS JOIN (VALUES ('control_plane.view_billing'),('control_plane.view_billing_margins'),('control_plane.manage_billing_prices')) p("Permission")
                WHERE EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='platform_staff' AND c."ClaimValue"='true')
                AND EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='permission' AND c."ClaimValue"='control_plane.manage_platform_staff')
                AND NOT EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='permission' AND c."ClaimValue"=p."Permission");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "UserClaims" WHERE "ClaimType"='permission'
                AND "ClaimValue" IN ('control_plane.view_billing','control_plane.view_billing_margins','control_plane.manage_billing_prices');
                """);

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001b4"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001b5"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001b6"));
        }
    }
}
