using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LE.Persistence.Features.ControlPlane.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class AddBillingPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoices_CreditsInvoiceId",
                table: "Invoices");

            migrationBuilder.AddColumn<string>(
                name: "IssuedBy",
                table: "Invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                table: "InvoiceDeliveries",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "StatementId",
                table: "InvoiceDeliveries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BillingPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReferenceKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ReceivedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReversesPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingPayments", x => x.Id);
                    table.CheckConstraint("CK_BillingPayments_Sign", "(\"ReversesPaymentId\" IS NULL AND \"Amount\" > 0) OR (\"ReversesPaymentId\" IS NOT NULL AND \"Amount\" < 0)");
                    table.ForeignKey(
                        name: "FK_BillingPayments_BillingAccounts_BillingAccountId",
                        column: x => x.BillingAccountId,
                        principalTable: "BillingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BillingPayments_BillingPayments_ReversesPaymentId",
                        column: x => x.ReversesPaymentId,
                        principalTable: "BillingPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillingStatements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    Checksum = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingStatements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillingStatements_BillingAccounts_BillingAccountId",
                        column: x => x.BillingAccountId,
                        principalTable: "BillingAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_BillingPayments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "BillingPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CreditsInvoiceId",
                table: "Invoices",
                column: "CreditsInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceDeliveries_StatementId",
                table: "InvoiceDeliveries",
                column: "StatementId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InvoiceDeliveries_OneDocument",
                table: "InvoiceDeliveries",
                sql: "(\"InvoiceId\" IS NULL) <> (\"StatementId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_BillingPayments_BillingAccountId_ReceivedOn",
                table: "BillingPayments",
                columns: new[] { "BillingAccountId", "ReceivedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_BillingPayments_Method_ReferenceKey",
                table: "BillingPayments",
                columns: new[] { "Method", "ReferenceKey" },
                unique: true,
                filter: "\"ReversesPaymentId\" IS NULL AND \"ReversedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BillingPayments_ReversesPaymentId",
                table: "BillingPayments",
                column: "ReversesPaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillingStatements_BillingAccountId_CreatedAt",
                table: "BillingStatements",
                columns: new[] { "BillingAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_InvoiceId",
                table: "PaymentAllocations",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_PaymentId",
                table: "PaymentAllocations",
                column: "PaymentId");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceDeliveries_BillingStatements_StatementId",
                table: "InvoiceDeliveries",
                column: "StatementId",
                principalTable: "BillingStatements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Money entries are corrected by further entries, so the database refuses to edit or delete them. A payment may only
            // be marked as reversed, once.
            migrationBuilder.Sql("""
                CREATE FUNCTION keep_billing_payment() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP = 'DELETE' OR OLD."ReversedAt" IS NOT NULL OR NEW."ReversedAt" IS NULL
                        OR to_jsonb(NEW) - 'ReversedAt' <> to_jsonb(OLD) - 'ReversedAt' THEN
                        RAISE EXCEPTION 'A recorded payment cannot change. Reverse it with a new entry.';
                    END IF;

                    RETURN NEW;
                END $$;

                CREATE FUNCTION keep_billing_entry() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A recorded billing entry cannot change.';
                END $$;

                CREATE TRIGGER keep_billing_payment BEFORE UPDATE OR DELETE ON "BillingPayments" FOR EACH ROW EXECUTE FUNCTION keep_billing_payment();
                CREATE TRIGGER keep_payment_allocation BEFORE UPDATE OR DELETE ON "PaymentAllocations" FOR EACH ROW EXECUTE FUNCTION keep_billing_entry();
                CREATE TRIGGER keep_billing_statement BEFORE UPDATE OR DELETE ON "BillingStatements" FOR EACH ROW EXECUTE FUNCTION keep_billing_entry();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The earlier version knows neither statement emails nor paid invoices.
            migrationBuilder.Sql("""
                DELETE FROM "InvoiceDeliveries" WHERE "StatementId" IS NOT NULL;
                UPDATE "Invoices" SET "State" = 4 WHERE "State" IN (6, 7);
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceDeliveries_BillingStatements_StatementId",
                table: "InvoiceDeliveries");

            migrationBuilder.DropTable(
                name: "BillingStatements");

            migrationBuilder.DropTable(
                name: "PaymentAllocations");

            migrationBuilder.DropTable(
                name: "BillingPayments");

            migrationBuilder.Sql("""
                DROP FUNCTION keep_billing_payment();
                DROP FUNCTION keep_billing_entry();
                """);

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CreditsInvoiceId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceDeliveries_StatementId",
                table: "InvoiceDeliveries");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InvoiceDeliveries_OneDocument",
                table: "InvoiceDeliveries");

            migrationBuilder.DropColumn(
                name: "IssuedBy",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "StatementId",
                table: "InvoiceDeliveries");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                table: "InvoiceDeliveries",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CreditsInvoiceId",
                table: "Invoices",
                column: "CreditsInvoiceId",
                unique: true);
        }
    }
}
