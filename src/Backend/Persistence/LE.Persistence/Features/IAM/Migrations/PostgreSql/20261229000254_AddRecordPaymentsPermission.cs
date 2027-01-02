using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.IAM.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddRecordPaymentsPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Action", "Context", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "Description", "IsActive", "IsDeleted", "Key", "ModuleKey", "Resource", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-0000000001b8"), "record_payments", "ControlPlane", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "00000000-0000-0000-0000-000000000001", null, null, "Platform operation: record and reverse payments and send statements.", true, false, "control_plane.record_payments", "iam", "control_plane", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null });

            // Only someone who holds a permission can grant it, so the staff who manage staff receive it to pass on.
            migrationBuilder.Sql("""
                INSERT INTO "UserClaims" ("UserId", "ClaimType", "ClaimValue")
                SELECT u."Id", 'permission', 'control_plane.record_payments'
                FROM "Users" u
                WHERE EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='platform_staff' AND c."ClaimValue"='true')
                AND EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='permission' AND c."ClaimValue"='control_plane.manage_platform_staff')
                AND NOT EXISTS (SELECT 1 FROM "UserClaims" c WHERE c."UserId"=u."Id" AND c."ClaimType"='permission' AND c."ClaimValue"='control_plane.record_payments');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM "UserClaims" WHERE "ClaimType"='permission' AND "ClaimValue"='control_plane.record_payments';""");

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001b8"));
        }
    }
}
