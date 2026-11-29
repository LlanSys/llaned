using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class IntakeModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a01"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake.view", 1, "intake", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View script batches on offerings you lecture.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a02"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake.upload", 1, "intake", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Open batches and upload scripts as an offering's lead or assistant lecturer.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a03"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake.resolve", 1, "intake", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Resolve intake exceptions and reprocess scripts on offerings you lecture.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a04"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake.manage-all", 1, "intake", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Exams clerk: take in scripts for every offering in the workspace.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10801"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 9, null, "DocumentScanner", true, "intake-batches", 0, "intake", null, "/intake/batches", new[] { "intake.view" }, "Sidebar", new string[0], new byte[0], true, "Script Intake", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10802"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 10, null, "ReportProblem", true, "intake-exceptions", 0, "intake", null, "/intake/exceptions", new[] { "intake.view" }, "Sidebar", new string[0], new byte[0], true, "Intake Exceptions", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000000c1"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake-lecturer", 2, "intake", null, "", new[] { "intake.view", "intake.upload", "intake.resolve", "course-offerings.view" }, "Sidebar", new string[0], new byte[0], false, "Intake Lecturer", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000000c2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "intake-exams-clerk", 2, "intake", null, "", new[] { "intake.view", "intake.upload", "intake.resolve", "intake.manage-all", "course-offerings.view", "rosters.view" }, "Sidebar", new string[0], new byte[0], false, "Exams Clerk", null, null, 1 }
                });

            migrationBuilder.InsertData(
                table: "ModuleDefinitions",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DependencyKeys", "Description", "IsActive", "IsRetired", "Key", "Name", "RowVersion", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-000000000017"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new[] { "core" }, "Upload completed scripts, match them to students, read answers and work the exception queue.", true, false, "intake", "Script intake", new byte[0], null, null });

            migrationBuilder.InsertData(
                table: "TenantModules",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "ExpiresAt", "IsActive", "ModuleKey", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-000000000009"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, true, "intake", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a01"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a02"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a03"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10a04"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10801"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10802"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000c1"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000c2"));

            migrationBuilder.DeleteData(
                table: "ModuleDefinitions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000017"));

            migrationBuilder.DeleteData(
                table: "TenantModules",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000009"));
        }
    }
}
