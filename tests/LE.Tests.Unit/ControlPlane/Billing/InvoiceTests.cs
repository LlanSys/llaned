using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class InvoiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 4, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 5, 4);
    private static readonly InvoiceClient Client = new("Client", "P1", ["Workspace"]);

    [Fact]
    public void ADraftIsApprovedThenIssuedAndOnlyThenGetsANumber()
    {
        var invoice = Draft(100m);
        Assert.Throws<InvalidOperationException>(() => Issue(invoice));

        invoice.Approve(Now);
        Assert.Null(invoice.Number);
        Issue(invoice);

        Assert.Equal((InvoiceState.Issued, "INV-1", Today.AddDays(30)), (invoice.State, invoice.Number, invoice.DueOn));
        Assert.Throws<InvalidOperationException>(() => Issue(invoice));
        Assert.Throws<InvalidOperationException>(invoice.Discard);
        Assert.Throws<InvalidOperationException>(() => invoice.Recalculate(Content(5m), Now));
    }

    [Fact]
    public void AnIncompleteOrNegativeDraftCannotBeApproved()
    {
        Assert.Throws<InvalidOperationException>(() => Draft(100m, isComplete: false).Approve(Now));
        Assert.Throws<InvalidOperationException>(() => Draft(-1m).Approve(Now));
        Draft(0m).Approve(Now);
    }

    [Fact]
    public void ACreditNoteTakesEveryLineBackOnce()
    {
        var invoice = Draft(100m);
        Assert.Throws<InvalidOperationException>(() => invoice.Credit("CN-1", null, Today, Now, "staff", 0m, 0m));
        invoice.Approve(Now);
        Issue(invoice);

        var note = invoice.Credit("CN-1", null, Today, Now, "staff", 0m, 0m);

        Assert.Equal((InvoiceKind.CreditNote, InvoiceState.Issued, invoice.Id, null), (note.Kind, note.State, note.CreditsInvoiceId, note.DueOn));
        Assert.Equal((-100m, -16m, -116m), (note.Net, note.Tax, note.Total));
        Assert.Equal(InvoiceState.Credited, invoice.State);
        Assert.Throws<InvalidOperationException>(() => invoice.Credit("CN-2", null, Today, Now, "staff", 0m, 0m));
        Assert.Throws<InvalidOperationException>(() => note.Credit("CN-2", null, Today, Now, "staff", 0m, 0m));
    }

    [Fact]
    public void PaymentsMoveAnInvoiceBetweenIssuedPartlyPaidAndPaid()
    {
        var invoice = Issued(100m);

        invoice.Settle(40m, 0m);
        Assert.Equal(InvoiceState.PartlyPaid, invoice.State);
        invoice.Settle(116m, 0m);
        Assert.Equal(InvoiceState.Paid, invoice.State);
        Assert.Throws<InvalidOperationException>(() => invoice.Credit("CN-1", null, Today, Now, "staff", 116m, 0m));
        invoice.Settle(0m, 0m);
        Assert.Equal(InvoiceState.Issued, invoice.State);

        Assert.Throws<InvalidOperationException>(() => invoice.Settle(116.01m, 0m));
        Assert.Throws<InvalidOperationException>(() => invoice.Settle(-1m, 0m));
        Assert.Throws<InvalidOperationException>(() => Draft(100m).Settle(1m, 0m));
    }

    [Fact]
    public void CreditingAPartlyPaidInvoiceTakesBackOnlyTheBalanceWithItsShareOfTax()
    {
        var invoice = Issued(100m);
        invoice.Settle(50m, 0m);

        var note = invoice.Credit("CN-1", null, Today, Now, "staff", 50m, 0m);

        // 66.00 of 116.00 is left, and 16 of every 116 is tax: 9.10.
        Assert.Equal((-56.90m, -9.10m, -66m), (note.Net, note.Tax, note.Total));
        Assert.Equal((InvoiceState.Paid, true), (invoice.State, invoice.IsCharged));

        // The payment bounces, so 50.00 is owed again. Crediting that too leaves nothing charged.
        invoice.Settle(0m, 66m);
        Assert.Equal(InvoiceState.PartlyPaid, invoice.State);
        Assert.Equal(-50m, invoice.Credit("CN-2", null, Today, Now, "staff", 0m, 66m).Total);
        Assert.Equal((InvoiceState.Credited, false), (invoice.State, invoice.IsCharged));
    }

    [Fact]
    public void AnInvoiceForNothingCanStillBeCredited()
    {
        var invoice = Issued(0m);

        Assert.Equal(0m, invoice.Credit("CN-1", null, Today, Now, "staff", 0m, 0m).Total);
        Assert.Equal(InvoiceState.Credited, invoice.State);
    }

    [Fact]
    public void APaymentIsReversedOnceByAnOppositeEntry()
    {
        var account = new BillingAccount { LegalName = "Client", Currency = "KES" };
        var payment = BillingPayment.Record(account, PaymentMethod.MobileMoney, " QX 12ab ", 100m, Today, "staff", Now);
        var reversal = payment.Reverse("wrong client", Today.AddDays(1), "other", Now);

        Assert.Equal(("QX 12ab", "qx12ab"), (payment.Reference, payment.ReferenceKey));
        Assert.Equal((-100m, payment.Id, "wrong client", "other"), (reversal.Amount, reversal.ReversesPaymentId, reversal.Reason, reversal.CreatedBy));
        Assert.Throws<InvalidOperationException>(() => payment.Reverse("again", Today, "staff", Now));
        Assert.Throws<InvalidOperationException>(() => reversal.Reverse("again", Today, "staff", Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => BillingPayment.Record(account, PaymentMethod.Cheque, "1", 0m, Today, "staff", Now));
    }

    [Fact]
    public void AnAdjustmentIsTaxedButGetsNoMinimumOrDiscount()
    {
        var terms = new InvoiceTerms(PricingModel.PerScript, 100m, 0, 0m, 200m, null);
        var result = InvoiceCalculator.Calculate(new InvoiceInput(terms, 30, 30, 0, 50m, null, 10m, [40m, -15m]));

        Assert.Equal([100m, 0m, 100m, -100m, 40m, -15m, 12.5m], result.Lines.Select(line => line.Amount));
        Assert.Equal((125m, 137.5m), (result.Net, result.Total));
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(100, 150, 0)]
    [InlineData(100, 151, 1)]
    [InlineData(100, 50, 0)]
    [InlineData(100, 49, 1)]
    [InlineData(100, 0, 2)]
    public void ATotalFarFromTheLastOneIsHeld(decimal last, decimal total, int reasons)
    {
        Assert.Equal(reasons, InvoiceHold.Reasons(Calculation(total), last, false, []).Count);
    }

    [Fact]
    public void AFirstInvoiceUnresolvedUsageAndProblemsAreHeld()
    {
        Assert.Equal(["No tax rate.", "Some paid calls in this period have no confirmed cost yet.", "This is the client's first invoice."],
            InvoiceHold.Reasons(Calculation(10m), null, true, ["No tax rate."]));
    }

    [Fact]
    public void AnEmailIsLeasedRetriedLaterAndFinallyGivenUp()
    {
        var now = Now;
        var delivery = InvoiceDelivery.Create(Guid.CreateVersion7(), "a@example.test", now);

        for (var attempt = 1; attempt <= InvoiceDelivery.MaxAttempts; attempt++)
        {
            Assert.True(delivery.TryStart(now));
            Assert.False(delivery.TryStart(now.AddMinutes(9)));
            delivery.Report(false, now);
            Assert.Equal(attempt == InvoiceDelivery.MaxAttempts ? InvoiceDeliveryState.Failed : InvoiceDeliveryState.Pending, delivery.State);
            Assert.False(delivery.TryStart(now));
            now = now.AddDays(2);
        }

        var lost = InvoiceDelivery.Create(Guid.CreateVersion7(), "a@example.test", Now);
        Assert.True(lost.TryStart(Now));
        Assert.True(lost.TryStart(Now.AddMinutes(10)));
        lost.Report(true, Now);
        Assert.Equal((InvoiceDeliveryState.Sent, 2), (lost.State, lost.Attempts));
    }

    private static InvoiceCalculation Calculation(decimal total)
    {
        return new InvoiceCalculation([new InvoiceLine(InvoiceLineKind.BaseFee, 1, total, total)]);
    }

    private static InvoiceDraft Content(decimal net, bool isComplete = true)
    {
        return new InvoiceDraft(Client, "Plan", 0, null, isComplete, [],
        [
            new InvoiceItem { Position = 1, Kind = InvoiceLineKind.BaseFee, Description = "Base fee", Amount = net },
            new InvoiceItem { Position = 2, Kind = InvoiceLineKind.Tax, Description = "Tax", Amount = net * 0.16m }
        ]);
    }

    private static Invoice Draft(decimal net, bool isComplete = true)
    {
        var period = new BillingPeriod { BillingAccountId = Guid.CreateVersion7(), StartsOn = new DateOnly(2026, 4, 1), EndsOn = new DateOnly(2026, 4, 30) };
        return Invoice.Create(period, "KES", Content(net, isComplete), Now);
    }

    private static Invoice Issued(decimal net)
    {
        var invoice = Draft(net);
        invoice.Approve(Now);
        Issue(invoice);
        return invoice;
    }

    private static void Issue(Invoice invoice)
    {
        invoice.Issue("INV-1", null, Client, Today, 30, Now, "staff");
    }
}
