using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class ReportingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000b2"),
                column: "PermissionKeys",
                value: new[] { "exams.view", "exams.author", "exams.moderate", "exams.publish", "exams.manage-all", "reporting.view", "reporting.issue", "reporting.manage-all", "reporting.settings", "course-offerings.view", "rosters.view", "staff-directory.search" });

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000c2"),
                column: "PermissionKeys",
                value: new[] { "intake.view", "intake.upload", "intake.resolve", "intake.manage-all", "intake.windows", "grading.view", "grading.run", "grading.manage-all", "review.view", "review.mark", "review.moderate", "review.release", "review.manage-all", "reporting.view", "reporting.issue", "reporting.manage-all", "reporting.settings", "course-offerings.view", "rosters.view" });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e01"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "reporting.view", 1, "reporting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View marksheets on offerings you lecture or departments you head.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e02"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "reporting.issue", 1, "reporting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Issue marksheets and choose which exams count as an offering's lead lecturer.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e03"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "reporting.manage-all", 1, "reporting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Exams officer: view and issue marksheets for every offering.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e04"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "reporting.settings", 1, "reporting", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Change CAT and exam weights, and grade scales.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10b01"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 13, null, "Assignment", true, "reporting-marksheets", 0, "reporting", null, "/reporting/marksheets", new[] { "reporting.view" }, "Sidebar", new string[0], new byte[0], true, "Marksheets", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10b02"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 14, null, "Tune", true, "reporting-settings", 0, "reporting", null, "/reporting/settings", new[] { "reporting.settings" }, "Sidebar", new string[0], new byte[0], true, "Marksheet Settings", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000000f3"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "reporting-lecturer", 2, "reporting", null, "", new[] { "reporting.view", "reporting.issue", "course-offerings.view" }, "Sidebar", new string[0], new byte[0], false, "Marksheet Lecturer", null, null, 1 }
                });

            migrationBuilder.InsertData(
                table: "ModuleDefinitions",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DependencyKeys", "Description", "IsActive", "IsRetired", "Key", "Name", "RowVersion", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-00000000001b"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new[] { "core" }, "Final marks become course results, marksheets and files for the university system.", true, false, "reporting", "Reporting", new byte[0], null, null });

            migrationBuilder.InsertData(
                table: "TenantModules",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "ExpiresAt", "IsActive", "ModuleKey", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-00000000000d"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, true, "reporting", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e01"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e02"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e03"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10e04"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10b01"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10b02"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000f3"));

            migrationBuilder.DeleteData(
                table: "ModuleDefinitions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-00000000001b"));

            migrationBuilder.DeleteData(
                table: "TenantModules",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-00000000000d"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000b2"),
                column: "PermissionKeys",
                value: new[] { "exams.view", "exams.author", "exams.moderate", "exams.publish", "exams.manage-all", "course-offerings.view", "rosters.view", "staff-directory.search" });

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000c2"),
                column: "PermissionKeys",
                value: new[] { "intake.view", "intake.upload", "intake.resolve", "intake.manage-all", "intake.windows", "grading.view", "grading.run", "grading.manage-all", "review.view", "review.mark", "review.moderate", "review.release", "review.manage-all", "course-offerings.view", "rosters.view" });
        }
    }
}
