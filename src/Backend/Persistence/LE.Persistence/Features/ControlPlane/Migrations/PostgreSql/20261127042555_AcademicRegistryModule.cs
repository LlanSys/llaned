using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AcademicRegistryModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10801"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "academic-structure.view", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View faculties, departments, programmes, courses and terms.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10802"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "academic-structure.manage", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Manage faculties, departments, programmes, courses and terms.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10803"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "course-offerings.view", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View course offerings and their lecturers.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10804"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "course-offerings.manage", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Create offerings and assign lecturers.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10805"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "rosters.view", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View offering rosters and import history.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10806"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "rosters.import", 1, "academic-registry", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Enroll, withdraw and import roster students.", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10601"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 5, null, "School", true, "academic-structure", 0, "academic-registry", null, "/academic/structure", new[] { "academic-structure.view" }, "Sidebar", new string[0], new byte[0], true, "Academic Structure", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10602"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 6, null, "CalendarMonth", true, "academic-terms", 0, "academic-registry", null, "/academic/terms", new[] { "academic-structure.view" }, "Sidebar", new string[0], new byte[0], true, "Academic Terms", null, null, 1 },
                    { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10603"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 7, null, "Class", true, "academic-offerings", 0, "academic-registry", null, "/academic/offerings", new[] { "course-offerings.view" }, "Sidebar", new string[0], new byte[0], true, "Course Offerings", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000000a1"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "academic-rosters", 0, "academic-registry", null, "/academic/rosters", new[] { "rosters.view" }, "Sidebar", new string[0], new byte[0], false, "Rosters", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000000a2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "academic-registrar", 2, "academic-registry", null, "", new[] { "academic-structure.view", "academic-structure.manage", "course-offerings.view", "course-offerings.manage", "rosters.view", "rosters.import" }, "Sidebar", new string[0], new byte[0], false, "Academic Registrar", null, null, 1 }
                });

            migrationBuilder.InsertData(
                table: "ModuleDefinitions",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DependencyKeys", "Description", "IsActive", "IsRetired", "Key", "Name", "RowVersion", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-000000000015"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", new[] { "core" }, "Faculties, departments, programmes, courses, terms, offerings and rosters.", true, false, "academic-registry", "Academic registry", new byte[0], null, null });

            migrationBuilder.InsertData(
                table: "TenantModules",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "ExpiresAt", "IsActive", "ModuleKey", "RowVersion", "TenantId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { new Guid("0194f700-0000-7000-8000-000000000007"), new DateTimeOffset(new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", null, true, "academic-registry", new byte[0], new Guid("0194f700-0000-7000-8000-000000000001"), null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10801"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10802"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10803"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10804"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10805"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10806"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10601"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10602"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9c10603"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000a1"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000a2"));

            migrationBuilder.DeleteData(
                table: "ModuleDefinitions",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000015"));

            migrationBuilder.DeleteData(
                table: "TenantModules",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000007"));
        }
    }
}
