using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.Review.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class OfflineWipeReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WipeKeyHash",
                table: "OfflineDevices",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_OfflineDevices_WipeKeyHash",
                table: "OfflineDevices",
                column: "WipeKeyHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_OfflineDevices_WipeKeyHash",
                table: "OfflineDevices");

            migrationBuilder.DropColumn(
                name: "WipeKeyHash",
                table: "OfflineDevices");
        }
    }
}
