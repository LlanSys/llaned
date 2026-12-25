using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddUsageLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BillableUnitEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsHistorical = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillableUnitEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProviderPrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    InputPrice = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    OutputPrice = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    PerQuantity = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderPrices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsageLedgerStart",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageLedgerStart", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsageCostEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EstimatedInput = table.Column<long>(type: "bigint", nullable: false),
                    EstimatedOutput = table.Column<long>(type: "bigint", nullable: false),
                    InputQuantity = table.Column<long>(type: "bigint", nullable: false),
                    OutputQuantity = table.Column<long>(type: "bigint", nullable: false),
                    ProviderPriceId = table.Column<Guid>(type: "uuid", nullable: true),
                    InputPrice = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: true),
                    OutputPrice = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: true),
                    PricePerQuantity = table.Column<int>(type: "integer", nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: true),
                    State = table.Column<int>(type: "integer", nullable: false),
                    IsHistorical = table.Column<bool>(type: "boolean", nullable: false),
                    RequestId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsageCostEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsageCostEntries_ProviderPrices_ProviderPriceId",
                        column: x => x.ProviderPriceId,
                        principalTable: "ProviderPrices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ProviderPrices",
                columns: new[] { "Id", "Currency", "EffectiveFrom", "InputPrice", "Model", "OutputPrice", "PerQuantity", "Provider", "Source", "Unit" },
                values: new object[,]
                {
                    { new Guid("0194f700-0000-7000-8000-000000000111"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4m, "claude-opus-5-5", 20m, 1000000, "anthropicapi", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000112"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2m, "claude-sonnet-5-5", 10m, 1000000, "anthropicapi", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000113"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4m, "claude-opus-5-5", 20m, 1000000, "foundryclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000114"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2m, "claude-sonnet-5-5", 10m, 1000000, "foundryclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000115"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4m, "anthropic.claude-opus-5-5", 20m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Global endpoint; regional endpoints cost 10% more. Check against the AWS bill", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000116"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2m, "anthropic.claude-sonnet-5-5", 10m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Global endpoint; regional endpoints cost 10% more. Check against the AWS bill", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000117"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.4m, "us.anthropic.claude-opus-5-5", 22m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Regional endpoint: global price plus 10%", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000118"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2.2m, "us.anthropic.claude-sonnet-5-5", 11m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Regional endpoint: global price plus 10%", "token" },
                    { new Guid("0194f700-0000-7000-8000-000000000119"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 4.4m, "eu.anthropic.claude-opus-5-5", 22m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Regional endpoint: global price plus 10%", "token" },
                    { new Guid("0194f700-0000-7000-8000-00000000011a"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2.2m, "eu.anthropic.claude-sonnet-5-5", 11m, 1000000, "bedrockclaude", "https://platform.claude.com/docs/en/about-claude/pricing, read 2026-12-25. Regional endpoint: global price plus 10%", "token" },
                    { new Guid("0194f700-0000-7000-8000-00000000011b"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.33m, "amazon.nova-2-lite-v1", 2.75m, 1000000, "bedrocknova", "AWS price list, AmazonBedrock us-east-1, published 2026-12-23", "token" },
                    { new Guid("0194f700-0000-7000-8000-00000000011c"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0.30m, "global.amazon.nova-2-lite-v1", 2.50m, 1000000, "bedrocknova", "AWS price list, AmazonBedrock us-east-1, published 2026-12-23", "token" },
                    { new Guid("0194f700-0000-7000-8000-00000000011d"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.50m, "detect-document-text", 0m, 1000, "awstextract", "AWS price list, AmazonTextract us-east-1, first million pages a month, published 2026-11-18", "page" },
                    { new Guid("0194f700-0000-7000-8000-00000000011e"), "USD", new DateTimeOffset(new DateTime(2026, 12, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1.50m, "prebuilt-read", 0m, 1000, "azuredocumentintelligence", "Azure Retail Prices API, S0 Read Pages, first million pages a month, read 2026-12-25", "page" }
                });

            // Counting begins now, before any host that records usage starts. Scripts graded earlier are never invoiced.
            migrationBuilder.Sql("""
                INSERT INTO "UsageLedgerStart" ("Id", "StartedAt")
                VALUES ('0194f700-0000-7000-8000-000000000101', now())
                ON CONFLICT ("Id") DO NOTHING;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_BillableUnitEntries_TenantId_OccurredAt",
                table: "BillableUnitEntries",
                columns: new[] { "TenantId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BillableUnitEntries_TenantId_Unit_SourceId",
                table: "BillableUnitEntries",
                columns: new[] { "TenantId", "Unit", "SourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderPrices_Provider_Model_Unit_EffectiveFrom",
                table: "ProviderPrices",
                columns: new[] { "Provider", "Model", "Unit", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_IdempotencyKey",
                table: "UsageCostEntries",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_OccurredAt",
                table: "UsageCostEntries",
                column: "OccurredAt",
                filter: "\"State\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_ProviderPriceId",
                table: "UsageCostEntries",
                column: "ProviderPriceId");

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_SourceType_SourceId",
                table: "UsageCostEntries",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_TenantId_OccurredAt",
                table: "UsageCostEntries",
                columns: new[] { "TenantId", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillableUnitEntries");

            migrationBuilder.DropTable(
                name: "UsageCostEntries");

            migrationBuilder.DropTable(
                name: "UsageLedgerStart");

            migrationBuilder.DropTable(
                name: "ProviderPrices");
        }
    }
}
