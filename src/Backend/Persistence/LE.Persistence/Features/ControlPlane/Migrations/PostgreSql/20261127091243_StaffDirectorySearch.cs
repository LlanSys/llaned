using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class StaffDirectorySearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000021"),
                column: "PermissionKeys",
                value: new[] { "users.view", "users.create", "users.edit", "users.deactivate", "users.manage_roles", "users.manage_permissions", "roles.view", "roles.create", "roles.edit", "roles.delete", "roles.manage_permissions", "menus.view", "menus.create", "menus.edit", "menus.delete", "tasks.assign", "staff-directory.search", "tenant-settings.view", "tenant-settings.create", "tenant-settings.update", "tenant-settings.delete", "support.approve" });

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000a2"),
                column: "PermissionKeys",
                value: new[] { "academic-structure.view", "academic-structure.manage", "course-offerings.view", "course-offerings.manage", "rosters.view", "rosters.import", "staff-directory.search" });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[] { new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10301"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "staff-directory.search", 1, "iam", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Search active workspace users by name or email for pickers.", null, null, 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("018fd81d-2c94-7ad0-a4a3-f1edb9b10301"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000021"),
                column: "PermissionKeys",
                value: new[] { "users.view", "users.create", "users.edit", "users.deactivate", "users.manage_roles", "users.manage_permissions", "roles.view", "roles.create", "roles.edit", "roles.delete", "roles.manage_permissions", "menus.view", "menus.create", "menus.edit", "menus.delete", "tasks.assign", "tenant-settings.view", "tenant-settings.create", "tenant-settings.update", "tenant-settings.delete", "support.approve" });

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000000a2"),
                column: "PermissionKeys",
                value: new[] { "academic-structure.view", "academic-structure.manage", "course-offerings.view", "course-offerings.manage", "rosters.view", "rosters.import" });
        }
    }
}
