using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddBillingPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BillableUnitEntries_TenantId_Unit_SourceId",
                table: "BillableUnitEntries");

            migrationBuilder.AddColumn<Guid>(
                name: "CorrectsEntryId",
                table: "UsageCostEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "UsageCostEntries",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "BillableUnitEntries",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversesEntryId",
                table: "BillableUnitEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BillingAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TaxPin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    BillingEmails = table.Column<List<string>>(type: "text[]", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    PeriodKind = table.Column<int>(type: "integer", nullable: false),
                    PaymentDays = table.Column<int>(type: "integer", nullable: false),
                    AutomaticSending = table.Column<bool>(type: "boolean", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false, defaultValue: new byte[0])
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BillingChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ShowsCosts = table.Column<bool>(type: "boolean", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ChangedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ChangedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingChanges", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExchangeRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FromCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ToCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Rate = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                    AsOf = table.Column<DateOnly>(type: "date", nullable: false),
                    Source = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExchangeRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonthlyCosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonthlyCosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PricePlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    PeriodKind = table.Column<int>(type: "integer", nullable: false),
                    Model = table.Column<int>(type: "integer", nullable: false),
                    IsRetired = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricePlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Percent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BillingAccountWorkspaces",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingAccountWorkspaces", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillingAccountWorkspaces_BillingAccounts_BillingAccountId",
                        column: x => x.BillingAccountId,
                        principalTable: "BillingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BillingAccountWorkspaces_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillingPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillingPeriods_BillingAccounts_BillingAccountId",
                        column: x => x.BillingAccountId,
                        principalTable: "BillingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PricePlanVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PricePlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    BaseFee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IncludedScripts = table.Column<int>(type: "integer", nullable: false),
                    ExtraScriptPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinimumCharge = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    MarkupPercent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    TargetMarginPercent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    TaxCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PublishedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricePlanVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PricePlanVersions_PricePlans_PricePlanId",
                        column: x => x.PricePlanId,
                        principalTable: "PricePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PricePlanVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountPlans_BillingAccounts_BillingAccountId",
                        column: x => x.BillingAccountId,
                        principalTable: "BillingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountPlans_PricePlanVersions_PricePlanVersionId",
                        column: x => x.PricePlanVersionId,
                        principalTable: "PricePlanVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsageCostEntries_CorrectsEntryId",
                table: "UsageCostEntries",
                column: "CorrectsEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_BillableUnitEntries_ReversesEntryId",
                table: "BillableUnitEntries",
                column: "ReversesEntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillableUnitEntries_TenantId_Unit_SourceId",
                table: "BillableUnitEntries",
                columns: new[] { "TenantId", "Unit", "SourceId" },
                unique: true,
                filter: "\"ReversesEntryId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AccountPlans_BillingAccountId_StartsOn",
                table: "AccountPlans",
                columns: new[] { "BillingAccountId", "StartsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountPlans_PricePlanVersionId",
                table: "AccountPlans",
                column: "PricePlanVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_BillingAccounts_LegalName",
                table: "BillingAccounts",
                column: "LegalName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillingAccountWorkspaces_BillingAccountId",
                table: "BillingAccountWorkspaces",
                column: "BillingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BillingAccountWorkspaces_TenantId",
                table: "BillingAccountWorkspaces",
                column: "TenantId",
                unique: true,
                filter: "\"EndsOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BillingAccountWorkspaces_TenantId_StartsOn",
                table: "BillingAccountWorkspaces",
                columns: new[] { "TenantId", "StartsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_BillingChanges_BillingAccountId_ChangedAt",
                table: "BillingChanges",
                columns: new[] { "BillingAccountId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BillingChanges_ChangedAt",
                table: "BillingChanges",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BillingPeriods_BillingAccountId_StartsOn",
                table: "BillingPeriods",
                columns: new[] { "BillingAccountId", "StartsOn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillingPeriods_StartsOn_EndsOn",
                table: "BillingPeriods",
                columns: new[] { "StartsOn", "EndsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ExchangeRates_AsOf",
                table: "ExchangeRates",
                column: "AsOf");

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyCosts_Month_Kind",
                table: "MonthlyCosts",
                columns: new[] { "Month", "Kind" });

            migrationBuilder.CreateIndex(
                name: "IX_PricePlans_Name",
                table: "PricePlans",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PricePlanVersions_PricePlanId_Number",
                table: "PricePlanVersions",
                columns: new[] { "PricePlanId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxRates_Code_EffectiveFrom",
                table: "TaxRates",
                columns: new[] { "Code", "EffectiveFrom" });

            migrationBuilder.AddForeignKey(
                name: "FK_BillableUnitEntries_BillableUnitEntries_ReversesEntryId",
                table: "BillableUnitEntries",
                column: "ReversesEntryId",
                principalTable: "BillableUnitEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UsageCostEntries_UsageCostEntries_CorrectsEntryId",
                table: "UsageCostEntries",
                column: "CorrectsEntryId",
                principalTable: "UsageCostEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BillableUnitEntries_BillableUnitEntries_ReversesEntryId",
                table: "BillableUnitEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_UsageCostEntries_UsageCostEntries_CorrectsEntryId",
                table: "UsageCostEntries");

            migrationBuilder.DropTable(
                name: "AccountPlans");

            migrationBuilder.DropTable(
                name: "BillingAccountWorkspaces");

            migrationBuilder.DropTable(
                name: "BillingChanges");

            migrationBuilder.DropTable(
                name: "BillingPeriods");

            migrationBuilder.DropTable(
                name: "ExchangeRates");

            migrationBuilder.DropTable(
                name: "MonthlyCosts");

            migrationBuilder.DropTable(
                name: "TaxRates");

            migrationBuilder.DropTable(
                name: "PricePlanVersions");

            migrationBuilder.DropTable(
                name: "BillingAccounts");

            migrationBuilder.DropTable(
                name: "PricePlans");

            migrationBuilder.DropIndex(
                name: "IX_UsageCostEntries_CorrectsEntryId",
                table: "UsageCostEntries");

            migrationBuilder.DropIndex(
                name: "IX_BillableUnitEntries_ReversesEntryId",
                table: "BillableUnitEntries");

            migrationBuilder.DropIndex(
                name: "IX_BillableUnitEntries_TenantId_Unit_SourceId",
                table: "BillableUnitEntries");

            migrationBuilder.DropColumn(
                name: "CorrectsEntryId",
                table: "UsageCostEntries");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "UsageCostEntries");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "BillableUnitEntries");

            migrationBuilder.DropColumn(
                name: "ReversesEntryId",
                table: "BillableUnitEntries");

            migrationBuilder.CreateIndex(
                name: "IX_BillableUnitEntries_TenantId_Unit_SourceId",
                table: "BillableUnitEntries",
                columns: new[] { "TenantId", "Unit", "SourceId" },
                unique: true);
        }
    }
}
