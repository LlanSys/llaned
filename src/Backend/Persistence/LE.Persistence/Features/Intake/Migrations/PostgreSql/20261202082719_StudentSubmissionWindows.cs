using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.Intake.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class StudentSubmissionWindows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLate",
                table: "Scripts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedByStudentId",
                table: "Scripts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DueAt",
                table: "IntakeBatches",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GraceMinutes",
                table: "IntakeBatches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OpensAt",
                table: "IntakeBatches",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "IntakeBatches",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "StaffUpload");

            migrationBuilder.CreateIndex(
                name: "IX_Scripts_TenantId_BatchId_SubmittedByStudentId",
                table: "Scripts",
                columns: new[] { "TenantId", "BatchId", "SubmittedByStudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_IntakeBatches_TenantId_Source_Status_DueAt",
                table: "IntakeBatches",
                columns: new[] { "TenantId", "Source", "Status", "DueAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Scripts_TenantId_BatchId_SubmittedByStudentId",
                table: "Scripts");

            migrationBuilder.DropIndex(
                name: "IX_IntakeBatches_TenantId_Source_Status_DueAt",
                table: "IntakeBatches");

            migrationBuilder.DropColumn(
                name: "IsLate",
                table: "Scripts");

            migrationBuilder.DropColumn(
                name: "SubmittedByStudentId",
                table: "Scripts");

            migrationBuilder.DropColumn(
                name: "DueAt",
                table: "IntakeBatches");

            migrationBuilder.DropColumn(
                name: "GraceMinutes",
                table: "IntakeBatches");

            migrationBuilder.DropColumn(
                name: "OpensAt",
                table: "IntakeBatches");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "IntakeBatches");
        }
    }
}
