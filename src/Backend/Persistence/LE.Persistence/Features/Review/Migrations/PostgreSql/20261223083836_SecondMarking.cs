using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.Review.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class SecondMarking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSecondMarkingOnly",
                table: "ReviewContributors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SecondMarkerId",
                table: "BatchReviews",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SecondMarkingPlannedAt",
                table: "BatchReviews",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondMarkingScope",
                table: "BatchReviews",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Off");

            migrationBuilder.AddColumn<decimal>(
                name: "SecondMarkingTolerance",
                table: "BatchReviews",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 5m);

            migrationBuilder.AddColumn<string>(
                name: "ThirdMarkerId",
                table: "BatchReviews",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SecondMarkings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScriptReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    TolerancePercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxMarks = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    FirstTotal = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    SecondTotal = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    SettledTotal = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    MarkerId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProposedBy = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Reason = table.Column<string>(type: "character varying(900)", maxLength: 900, nullable: true),
                    SettledBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    SettledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsSuperseded = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecondMarkings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SecondMarkings_BatchReviews_BatchReviewId",
                        column: x => x.BatchReviewId,
                        principalTable: "BatchReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SecondMarkings_ScriptReviews_ScriptReviewId",
                        column: x => x.ScriptReviewId,
                        principalTable: "ScriptReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecondMarks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SecondMarkingId = table.Column<Guid>(type: "uuid", nullable: false),
                    AnswerReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AnswerOrder = table.Column<int>(type: "integer", nullable: false),
                    MaxMarks = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    FirstMark = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    Mark = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ProposedMark = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    SettledMark = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0]),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecondMarks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SecondMarks_SecondMarkings_SecondMarkingId",
                        column: x => x.SecondMarkingId,
                        principalTable: "SecondMarkings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BatchReviews_TenantId_ExamId",
                table: "BatchReviews",
                columns: new[] { "TenantId", "ExamId" });

            migrationBuilder.CreateIndex(
                name: "IX_SecondMarkings_BatchReviewId",
                table: "SecondMarkings",
                column: "BatchReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_SecondMarkings_ScriptReviewId_IsSuperseded",
                table: "SecondMarkings",
                columns: new[] { "ScriptReviewId", "IsSuperseded" });

            migrationBuilder.CreateIndex(
                name: "IX_SecondMarks_SecondMarkingId",
                table: "SecondMarks",
                column: "SecondMarkingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SecondMarks");

            migrationBuilder.DropTable(
                name: "SecondMarkings");

            migrationBuilder.DropIndex(
                name: "IX_BatchReviews_TenantId_ExamId",
                table: "BatchReviews");

            migrationBuilder.DropColumn(
                name: "IsSecondMarkingOnly",
                table: "ReviewContributors");

            migrationBuilder.DropColumn(
                name: "SecondMarkerId",
                table: "BatchReviews");

            migrationBuilder.DropColumn(
                name: "SecondMarkingPlannedAt",
                table: "BatchReviews");

            migrationBuilder.DropColumn(
                name: "SecondMarkingScope",
                table: "BatchReviews");

            migrationBuilder.DropColumn(
                name: "SecondMarkingTolerance",
                table: "BatchReviews");

            migrationBuilder.DropColumn(
                name: "ThirdMarkerId",
                table: "BatchReviews");
        }
    }
}
