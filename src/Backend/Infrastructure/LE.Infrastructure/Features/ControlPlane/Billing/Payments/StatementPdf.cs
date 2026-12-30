using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.Infrastructure.Utilities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

/// <summary>Prints a client's statement.</summary>
internal static class StatementPdf
{
    public static byte[] Render(StatementFigures figures, InvoiceSellerSettings seller, bool isReal)
    {
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(seller);

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10));
            page.Header().PaddingBottom(16).Element(header => Header(header, figures, seller, isReal));
            page.Content().Element(content => Content(content, figures, seller));
            page.Footer().AlignCenter().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1));
                text.Span("Page ");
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

    private static void Header(IContainer container, StatementFigures figures, InvoiceSellerSettings seller, bool isReal)
    {
        container.Column(column =>
        {
            if (!isReal)
            {
                column.Item().PaddingBottom(8).AlignCenter().Text("TEST DOCUMENT. NOTHING HERE IS OWED.").Bold().FontColor(Colors.Red.Darken2);
            }

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(from => InvoicePdf.Seller(from, seller));
                row.RelativeItem().AlignRight().Column(facts =>
                {
                    facts.Item().AlignRight().Text("STATEMENT").Bold().FontSize(18);
                    InvoicePdf.Fact(facts, "Period", InvoiceWording.Period(figures.Days));
                    InvoicePdf.Fact(facts, "Made on", BillingBook.Day(figures.MadeOn));
                });
            });
        });
    }

    private static void Content(IContainer container, StatementFigures figures, InvoiceSellerSettings seller)
    {
        var currency = figures.Account.Currency;

        container.Column(column =>
        {
            column.Spacing(14);
            column.Item().Column(client =>
            {
                client.Item().Text("Client").FontSize(8).FontColor(Colors.Grey.Darken1);
                client.Item().Text(figures.Account.LegalName).SemiBold();
                InvoicePdf.Line(client, string.IsNullOrWhiteSpace(figures.Account.TaxPin) ? null : $"PIN: {figures.Account.TaxPin}");
            });

            column.Item().Table(table => Entries(table, figures));
            column.Item().ShowEntire().AlignRight().Text(Balance(figures.Closing, currency)).Bold().FontSize(12);

            if (figures.Open.Count > 0)
            {
                column.Item().Text($"Invoices still to pay on {BillingBook.Day(figures.MadeOn)}").SemiBold();
                column.Item().Table(table => Open(table, figures));
                column.Item().ShowEntire().Column(pay =>
                {
                    if (seller.PaymentInstructions.Length > 0)
                    {
                        pay.Item().Text("How to pay").SemiBold();
                        InvoicePdf.Lines(pay, seller.PaymentInstructions);
                    }
                });
            }
        });
    }

    private static string Balance(decimal amount, string currency)
    {
        return amount < 0 ? $"In your favour: {currency} {InvoiceWording.Money(-amount)}" : $"Balance to pay: {currency} {InvoiceWording.Money(amount)}";
    }

    private static void Entries(TableDescriptor table, StatementFigures figures)
    {
        InvoicePdf.Heading(table, [(2, "Date", false), (5, "Entry", false), (2, "Charged", true), (2, "Paid or credited", true), (2, $"Balance, {figures.Account.Currency}", true)]);
        var balance = figures.Opening;
        Row(table, BillingBook.Day(figures.Days.Start), "Balance brought forward", string.Empty, string.Empty, InvoiceWording.Money(balance));

        foreach (var row in figures.Rows)
        {
            balance += row.Amount;
            Row(table, BillingBook.Day(row.Day), row.Description, row.Amount > 0 ? InvoiceWording.Money(row.Amount) : string.Empty,
                row.Amount > 0 ? string.Empty : InvoiceWording.Money(-row.Amount), InvoiceWording.Money(balance));
        }
    }

    private static void Row(TableDescriptor table, string day, string entry, string charged, string paid, string balance)
    {
        InvoicePdf.Cell(table).Text(day);
        InvoicePdf.Cell(table).Text(entry);
        InvoicePdf.Cell(table).AlignRight().Text(charged);
        InvoicePdf.Cell(table).AlignRight().Text(paid);
        InvoicePdf.Cell(table).AlignRight().Text(balance);
    }

    private static void Open(TableDescriptor table, StatementFigures figures)
    {
        InvoicePdf.Heading(table, [(3, "Invoice", false), (3, "Due", false), (2, "Total", true), (2, $"Left to pay, {figures.Account.Currency}", true)]);

        foreach (var (invoice, left) in figures.Open)
        {
            InvoicePdf.Cell(table).Text(invoice.Number);
            InvoicePdf.Cell(table).Text(BillingBook.Day(invoice.DueOn!.Value));
            InvoicePdf.Cell(table).AlignRight().Text(InvoiceWording.Money(invoice.Total));
            InvoicePdf.Cell(table).AlignRight().Text(InvoiceWording.Money(left));
        }
    }
}
