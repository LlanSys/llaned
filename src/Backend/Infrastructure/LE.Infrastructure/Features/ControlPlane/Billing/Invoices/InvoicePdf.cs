using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Utilities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>Prints an issued invoice or credit note. It uses only what the invoice stores, so it holds no cost or margin.</summary>
internal static class InvoicePdf
{
    public static byte[] Render(Invoice invoice, InvoiceSellerSettings seller, string? creditedNumber, decimal fromCredit, bool isReal)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(seller);

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10));
            page.Header().PaddingBottom(16).Element(header => Header(header, invoice, seller, creditedNumber, isReal));
            page.Content().Element(content => Content(content, invoice, seller, fromCredit));
            page.Footer().AlignCenter().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1));
                text.Span($"{invoice.Number} · Page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
        }));

        // Skia must not run alongside PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            return pdf.GeneratePdf();
        }
    }

    private static void Header(IContainer container, Invoice invoice, InvoiceSellerSettings seller, string? creditedNumber, bool isReal)
    {
        container.Column(column =>
        {
            if (!isReal)
            {
                column.Item().PaddingBottom(8).AlignCenter().Text("TEST DOCUMENT. THIS IS NOT A TAX INVOICE.").Bold().FontColor(Colors.Red.Darken2);
            }

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(from => Seller(from, seller));

                row.RelativeItem().AlignRight().Column(facts =>
                {
                    facts.Item().AlignRight().Text(invoice.Kind == InvoiceKind.CreditNote ? "CREDIT NOTE" : "INVOICE").Bold().FontSize(18);
                    Fact(facts, "Number", invoice.Number);
                    Fact(facts, "Date", invoice.IssuedOn is { } issued ? BillingBook.Day(issued) : null);
                    Fact(facts, "Due", invoice.DueOn is { } due ? BillingBook.Day(due) : null);
                    Fact(facts, "Credits invoice", creditedNumber);
                    Fact(facts, "Tax reference", invoice.TaxReference);
                });
            });
        });
    }

    private static void Content(IContainer container, Invoice invoice, InvoiceSellerSettings seller, decimal fromCredit)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            column.Item().Column(client =>
            {
                client.Item().Text("Billed to").FontSize(8).FontColor(Colors.Grey.Darken1);
                client.Item().Text(invoice.ClientName).SemiBold();
                Line(client, string.IsNullOrWhiteSpace(invoice.ClientTaxPin) ? null : $"PIN: {invoice.ClientTaxPin}");
                Lines(client, invoice.Workspaces);
            });

            column.Item().Text($"LlanEd, {InvoiceWording.Period(new BillingRange(invoice.StartsOn, invoice.EndsOn))}");
            column.Item().Table(table => Table(table, invoice));

            column.Item().ShowEntire().AlignRight().Width(220).Column(totals =>
            {
                Total(totals, "Net", invoice.Net, isFinal: false, invoice.Currency);
                Total(totals, "Tax", invoice.Tax, isFinal: false, invoice.Currency);
                Total(totals, invoice.Kind == InvoiceKind.CreditNote ? "Total credited" : "Total due", invoice.Total, isFinal: true, invoice.Currency);

                if (fromCredit > 0)
                {
                    Total(totals, "Paid from your credit", -fromCredit, isFinal: false, invoice.Currency);
                    Total(totals, "Left to pay", invoice.Total - fromCredit, isFinal: true, invoice.Currency);
                }
            });

            if (invoice.Kind == InvoiceKind.Invoice && invoice.Total > fromCredit && seller.PaymentInstructions.Length > 0)
            {
                column.Item().ShowEntire().Column(pay =>
                {
                    pay.Item().Text("How to pay").SemiBold();
                    Lines(pay, seller.PaymentInstructions);
                    pay.Item().Text($"Give {invoice.Number} as the payment reference.");
                });
            }
        });
    }

    private static void Table(TableDescriptor table, Invoice invoice)
    {
        Heading(table, [(5, "Description", false), (1.5f, "Quantity", true), (1.5f, "Price", true), (2, $"Amount, {invoice.Currency}", true)]);

        foreach (var item in invoice.Items.OrderBy(item => item.Position))
        {
            Cell(table).Text(item.Description);
            Cell(table).AlignRight().Text(item.Quantity?.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
            Cell(table).AlignRight().Text(item.UnitPrice?.ToString("#,##0.00##", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
            Cell(table).AlignRight().Text(InvoiceWording.Money(item.Amount));
        }
    }

    internal static void Seller(ColumnDescriptor column, InvoiceSellerSettings seller)
    {
        column.Item().Text(seller.LegalName).Bold().FontSize(14);
        Lines(column, seller.Address);
        Line(column, seller.Email);
        Line(column, string.IsNullOrWhiteSpace(seller.TaxPin) ? null : $"PIN: {seller.TaxPin}");
    }

    internal static void Heading(TableDescriptor table, IReadOnlyList<(float Width, string Text, bool IsNumber)> titles)
    {
        table.ColumnsDefinition(columns =>
        {
            foreach (var (width, _, _) in titles)
            {
                columns.RelativeColumn(width);
            }
        });

        table.Header(header =>
        {
            foreach (var (_, text, isNumber) in titles)
            {
                var cell = header.Cell().Background(Colors.Grey.Lighten3).Padding(5);
                (isNumber ? cell.AlignRight() : cell).Text(text).SemiBold();
            }
        });
    }

    internal static IContainer Cell(TableDescriptor table)
    {
        return table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5);
    }

    private static void Total(ColumnDescriptor column, string label, decimal amount, bool isFinal, string currency)
    {
        column.Item().PaddingVertical(2).Row(row =>
        {
            var name = row.RelativeItem().Text(label);
            var value = row.RelativeItem().AlignRight().Text($"{currency} {InvoiceWording.Money(amount)}");

            if (isFinal)
            {
                name.Bold();
                value.Bold();
            }
        });
    }

    internal static void Fact(ColumnDescriptor column, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            column.Item().AlignRight().Text($"{label}: {value}");
        }
    }

    internal static void Lines(ColumnDescriptor column, IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            Line(column, line);
        }
    }

    internal static void Line(ColumnDescriptor column, string? line)
    {
        if (!string.IsNullOrWhiteSpace(line))
        {
            column.Item().Text(line);
        }
    }
}
