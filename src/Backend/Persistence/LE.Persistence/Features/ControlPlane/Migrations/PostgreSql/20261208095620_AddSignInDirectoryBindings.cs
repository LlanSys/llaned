using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddSignInDirectoryBindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000021"),
                column: "PermissionKeys",
                value: new[] { "users.view", "users.create", "users.edit", "users.deactivate", "users.manage_roles", "users.manage_permissions", "roles.view", "roles.create", "roles.edit", "roles.delete", "roles.manage_permissions", "menus.view", "menus.create", "menus.edit", "menus.delete", "tasks.assign", "sign_in.view", "sign_in.manage", "staff-directory.search", "tenant-settings.view", "tenant-settings.create", "tenant-settings.update", "tenant-settings.delete", "support.approve" });

            migrationBuilder.InsertData(
                table: "ModuleCatalogue",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DisplayOrder", "FeatureFlag", "Icon", "IsActive", "Key", "Kind", "ModuleKey", "ParentKey", "Path", "PermissionKeys", "Placement", "RoleNames", "RowVersion", "ShowInNavigation", "Title", "UpdatedAt", "UpdatedBy", "Version" },
                values: new object[,]
                {
                    { new Guid("0194f700-0000-7000-8000-0000000001a1"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "sign_in.view", 1, "iam", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "View the Microsoft directories and Google domains bound for sign-in.", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000001a2"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 0, null, "Menu", true, "sign_in.manage", 1, "iam", null, "", new string[0], "Sidebar", new string[0], new byte[0], false, "Connect and remove Microsoft directories and Google domains for sign-in.", null, null, 1 },
                    { new Guid("0194f700-0000-7000-8000-0000000001a4"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "System", 95, null, "Login", true, "sign-in-directories", 0, "iam", "admin-center", "/admin/sign-in", new[] { "sign_in.view" }, "AdminCenter", new string[0], new byte[0], true, "Sign-In Directories", null, null, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001a1"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001a2"));

            migrationBuilder.DeleteData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-0000000001a4"));

            migrationBuilder.UpdateData(
                table: "ModuleCatalogue",
                keyColumn: "Id",
                keyValue: new Guid("0194f700-0000-7000-8000-000000000021"),
                column: "PermissionKeys",
                value: new[] { "users.view", "users.create", "users.edit", "users.deactivate", "users.manage_roles", "users.manage_permissions", "roles.view", "roles.create", "roles.edit", "roles.delete", "roles.manage_permissions", "menus.view", "menus.create", "menus.edit", "menus.delete", "tasks.assign", "staff-directory.search", "tenant-settings.view", "tenant-settings.create", "tenant-settings.update", "tenant-settings.delete", "support.approve" });
        }
    }
}
