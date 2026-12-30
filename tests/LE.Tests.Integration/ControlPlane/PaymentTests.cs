using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace LE.Tests.Integration.ControlPlane;

/// <summary>Money received and tax withheld, against invoices of 1,160.00 (1,000.00 and 16% tax).</summary>
[Collection("Starter API")]
public sealed class PaymentTests(LlanEdWebApplicationFactory factory) : BillingApiTests(factory)
{
    private static readonly DateOnly April = new(2026, 4, 1);
    private static readonly DateOnly May = new(2026, 5, 1);

    private static DateOnly Today => BillingCalendar.DayOf(DateTimeOffset.UtcNow);

    [Fact]
    public async Task OnePaymentCoversSeveralInvoicesAndTheRestPaysTheNextOne()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        var may = await IssuedAsync(account, May);

        await RecordAsync(account, 1_500m, (april, 1_160m), (may, 200m));
        Assert.Equal((BillingChoices.Paid, 0m), await StateAsync(april));
        Assert.Equal((BillingChoices.PartlyPaid, 960m), await StateAsync(may));
        Assert.Equal((960m, 140m), await BalanceAsync(account));

        // The credit pays the next invoice when it is issued, and its PDF and email say so.
        var june = await IssuedAsync(account, new DateOnly(2026, 6, 1));
        Assert.Equal((BillingChoices.PartlyPaid, 1_020m), await StateAsync(june));
        Assert.Equal((1_980m, 0m), await BalanceAsync(account));
        await SendDueAsync();
        Assert.Contains("KES 1,020.00 is left to pay", (await EmailAsync((await InvoiceAsync(june)).Invoice.Number!)).GetProperty("HTML").GetString(), StringComparison.Ordinal);

        var payment = Assert.Single((await PaymentsAsync(account)).Items);
        Assert.Equal((3, 0m, false), (payment.Invoices.Count, payment.Unused, payment.IsReversed));
    }

    [Fact]
    public async Task CreditKeptEarlierCanPayAnOpenInvoice()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        await RecordAsync(account, 2_000m);
        Assert.Equal((1_160m, 2_000m), await BalanceAsync(account));

        await PostAsync<bool>($"payments/use-credit/{april}", new BillingReasonRequest("agreed"));
        Assert.Equal((BillingChoices.Paid, 0m), await StateAsync(april));
        Assert.Equal((0m, 840m), await BalanceAsync(account));
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"payments/use-credit/{april}", new BillingReasonRequest("again"))).IsSuccess);
    }

    [Fact]
    public async Task TaxWithheldSettlesAnInvoiceWithItsCertificateAndMustBelongToOne()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        var certificate = $"KRAWHT-{Guid.CreateVersion7():N}";

        Assert.False((await TryRecordAsync(account, BillingChoices.TaxWithheld, certificate, 60m, Today, (april, 50m))).IsSuccess);
        await RecordAsync(account, 1_110m, (april, 1_110m));
        Assert.True((await TryRecordAsync(account, BillingChoices.TaxWithheld, certificate, 50m, Today, (april, 50m))).IsSuccess);

        Assert.Equal((BillingChoices.Paid, 0m), await StateAsync(april));
        Assert.Contains((await InvoiceAsync(april)).Payments, payment => payment is { Method: BillingChoices.TaxWithheld, Amount: 50m } && payment.Reference == certificate);
    }

    [Fact]
    public async Task TheSameReferenceIsRefusedUntilTheFirstEntryIsReversed()
    {
        var account = await ClientAsync();
        var other = await ClientAsync();
        var april = await IssuedAsync(account, April);
        var code = $"QX{Guid.CreateVersion7():N}";
        var first = await TryRecordAsync(account, BillingChoices.MobileMoney, code, 1_160m, Today, (april, 1_160m));
        Assert.True(first.IsSuccess);

        // The same code typed with spaces and in other letters is still the same payment.
        var again = await Staff.PostAsJsonAsync($"{Root}payments", new RecordPaymentRequest(other, BillingChoices.MobileMoney, $" {code[..4].ToLowerInvariant()} {code[4..].ToUpperInvariant()} ", 5m, Today, []));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, again.StatusCode);
        Assert.Contains("already recorded", await again.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.True((await TryRecordAsync(other, BillingChoices.BankTransfer, code, 5m, Today)).IsSuccess);

        await PostAsync<bool>($"payments/{first.Data}/reverse", new BillingReasonRequest("wrong client"));
        Assert.Equal((BillingChoices.Issued, 1_160m), await StateAsync(april));
        Assert.Equal((1_160m, 0m), await BalanceAsync(account));
        Assert.Empty((await InvoiceAsync(april)).Payments);

        var entries = (await PaymentsAsync(account)).Items;
        Assert.Equal([(true, false, -1_160m, "wrong client"), (false, true, 1_160m, null)], entries.Select(entry => (entry.IsReversal, entry.IsReversed, entry.Amount, entry.Reason)));

        foreach (var entry in entries)
        {
            Assert.False((await SendAsync<bool>(HttpMethod.Post, $"payments/{entry.Id}/reverse", new BillingReasonRequest("again"))).IsSuccess);
        }

        Assert.True((await TryRecordAsync(other, BillingChoices.MobileMoney, code, 1_160m, Today)).IsSuccess);
    }

    [Fact]
    public async Task PeopleActingTogetherCannotSpendTheSameMoneyTwice()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        var may = await IssuedAsync(account, May);

        // Every payment would cover the whole invoice, so exactly one may win.
        var paid = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 1_160m, Today, (april, 1_160m))));
        Assert.Single(paid, result => result.IsSuccess);
        Assert.Equal((1_160m, 0m), await BalanceAsync(account));

        // One credit, wanted by two open invoices at once.
        await PostAsync<bool>($"payments/release/{april}", new BillingReasonRequest("test"));
        await Task.WhenAll(new[] { april, may }.Select(id => SendAsync<bool>(HttpMethod.Post, $"payments/use-credit/{id}", new BillingReasonRequest("test"))));
        Assert.Equal((1_160m, 0m), await BalanceAsync(account));

        // One payment, reversed by several people at once.
        var payment = Assert.Single((await PaymentsAsync(account)).Items).Id;
        var reversed = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync<bool>(HttpMethod.Post, $"payments/{payment}/reverse", new BillingReasonRequest("test"))));
        Assert.Single(reversed, result => result.IsSuccess);
        Assert.Equal((2_320m, 0m), await BalanceAsync(account));
    }

    [Fact]
    public async Task CreditingTheBalanceKeepsWhatWasPaidAndIsNotChargedAgain()
    {
        var (account, tenant) = await PricedClientAsync(new PricePlanAmounts(1_000m, 0, 50m, null, null, null, null), April);
        var april = await IssuedAsync(account, April);
        await RecordAsync(account, 400m, (april, 400m));

        var note = await PostAsync<string>($"invoices/{april}/credit", new CreditInvoiceRequest("agreed discount", null));
        var credited = await InvoiceAsync(april);
        Assert.Equal((BillingChoices.Paid, 0m, 400m, 760m, note), (credited.Invoice.State, credited.Invoice.LeftToPay, credited.Paid, credited.Credited, credited.RelatedNumber));
        Assert.Equal("Closed", (await PeriodAsync(account, April)).State);
        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"invoices/for-period/{(await PeriodAsync(account, April)).Id}", new BillingReasonRequest("test"))).IsSuccess);

        // The next invoice does not bring the balance back, but late usage of April is still charged.
        await ScriptAsync(tenant, BillingCalendar.StartOf(April));
        var may = await DraftAsync(account, May);
        Assert.Equal([1_000m, 0m, 50m], may.Lines.Where(line => line.Kind != "Tax").Select(line => line.Amount));
        Assert.True((await InvoiceAsync(april)).RecordedPayments);
        Assert.True((await GetAsync<AccountBalanceResponse>($"payments/balance/{account}")).IssuedCreditNotes);
    }

    [Fact]
    public async Task APaidInvoiceIsCreditedAfterItsPaymentsAreTakenOffAndTheMoneyPaysTheCorrectedOne()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        await RecordAsync(account, 1_160m, (april, 1_160m));
        Assert.False((await SendAsync<string>(HttpMethod.Post, $"invoices/{april}/credit", new CreditInvoiceRequest("wrong", null))).IsSuccess);

        await PostAsync<bool>($"payments/release/{april}", new BillingReasonRequest("wrong invoice"));
        await PostAsync<string>($"invoices/{april}/credit", new CreditInvoiceRequest("wrong", null));
        Assert.Equal((BillingChoices.Credited, null), await StateAsync(april));
        Assert.Equal((0m, 1_160m), await BalanceAsync(account));

        var corrected = await IssuedAsync(account, April);
        Assert.Equal((BillingChoices.Paid, 0m), await StateAsync(corrected));
        Assert.Equal((0m, 0m), await BalanceAsync(account));
    }

    [Fact]
    public async Task WrongFiguresAreRefusedAndNothingIsSaved()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        var foreign = await IssuedAsync(await ClientAsync(), April);
        var draft = (await DraftAsync(account, May)).Invoice.Id;

        Assert.False((await TryRecordAsync(account, "Cash", NewReference(), 10m, Today)).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, "  ", 10m, Today)).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 0m, Today)).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 1.005m, Today)).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 10m, Today.AddDays(1))).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 10m, Today, (april, 11m))).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 5_000m, Today, (april, 1_160.01m))).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 10m, Today, (april, 5m), (april, 5m))).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 10m, Today, (foreign, 5m))).IsSuccess);
        Assert.False((await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), 10m, Today, (draft, 5m))).IsSuccess);

        Assert.Empty((await PaymentsAsync(account)).Items);
        Assert.Equal((1_160m, 0m), await BalanceAsync(account));
    }

    [Fact]
    public async Task TheDatabaseRefusesToChangeOrDeleteMoneyEntries()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        await RecordAsync(account, 1_160m, (april, 1_160m));
        await PostAsync<bool>($"payments/statements/{account}", new SendStatementRequest(April, Today));
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();

        await Assert.ThrowsAsync<PostgresException>(() => db.BillingPayments.Where(item => item.BillingAccountId == account).ExecuteUpdateAsync(set => set.SetProperty(item => item.Amount, 1m)));
        await Assert.ThrowsAsync<PostgresException>(() => db.PaymentAllocations.Where(item => item.InvoiceId == april).ExecuteDeleteAsync());
        await Assert.ThrowsAsync<PostgresException>(() => db.BillingStatements.Where(item => item.BillingAccountId == account).ExecuteUpdateAsync(set => set.SetProperty(item => item.Checksum, "x")));
        await PostAsync<bool>($"payments/{Assert.Single((await PaymentsAsync(account)).Items).Id}/reverse", new BillingReasonRequest("bounced"));
        await Assert.ThrowsAsync<PostgresException>(() => db.BillingPayments.Where(item => item.BillingAccountId == account && item.ReversedAt != null).ExecuteUpdateAsync(set => set.SetProperty(item => item.ReversedAt, (DateTimeOffset?)null)));
    }

    [Fact]
    public async Task AStatementIsEmailedExactlyAsItIsKept()
    {
        var account = await ClientAsync();
        var april = await IssuedAsync(account, April);
        await RecordAsync(account, 500m, (april, 500m));
        var query = $"startsOn={April:yyyy-MM-dd}&endsOn={Today:yyyy-MM-dd}";
        Assert.True((await Staff.GetByteArrayAsync($"{Root}payments/statements/{account}/preview?{query}")).AsSpan().StartsWith("%PDF"u8));
        Assert.Empty((await GetAsync<AccountBalanceResponse>($"payments/balance/{account}")).Statements);
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"payments/statements/{account}", new SendStatementRequest(Today, Today.AddDays(1)))).IsSuccess);

        await PostAsync<bool>($"payments/statements/{account}", new SendStatementRequest(April, Today));
        await SendDueAsync();
        var sent = Assert.Single((await GetAsync<AccountBalanceResponse>($"payments/balance/{account}")).Statements);
        Assert.Equal("Sent", sent.EmailState);

        var name = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account.LegalName;
        var email = await EmailAsync("statement", name);
        var attachment = Assert.Single(email.GetProperty("Attachments").EnumerateArray());
        using var mail = new HttpClient { BaseAddress = Factory.MailpitApi };
        Assert.Equal(await Staff.GetByteArrayAsync($"{Root}payments/statements/{account}/{sent.Id}"),
            await mail.GetByteArrayAsync($"/api/v1/message/{email.GetProperty("ID").GetString()}/part/{attachment.GetProperty("PartID").GetString()}"));

        Assert.Equal(HttpStatusCode.NotFound, (await Staff.GetAsync($"{Root}payments/statements/{Guid.CreateVersion7()}/{sent.Id}")).StatusCode);
    }

    [Fact]
    public async Task OnlyStaffWithThePermissionRecordAndWorkspacesSeeNothing()
    {
        var account = await ClientAsync();
        using var issuer = await StaffAsync(PlatformPermissions.All.Except([PlatformPermissions.RecordPayments]));
        Assert.Equal(HttpStatusCode.OK, (await issuer.GetAsync($"{Root}payments?accountId={account}")).StatusCode);

        foreach (var path in new[] { "payments", $"payments/{account}/reverse", $"payments/use-credit/{account}", $"payments/release/{account}", $"payments/statements/{account}" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await issuer.PostAsJsonAsync(Root + path, new
            {
            })).StatusCode);
        }

        using var workspaceAdmin = await StaffAsync(PlatformPermissions.All, isStaff: false);

        foreach (var path in new[] { "payments", $"payments/balance/{account}", $"payments/statements/{account}/preview?startsOn=2026-04-01&endsOn=2026-04-02" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await workspaceAdmin.GetAsync(Root + path)).StatusCode);
        }
    }

    private static string NewReference()
    {
        return $"REF{Guid.CreateVersion7():N}";
    }

    private async Task<Guid> ClientAsync()
    {
        return (await PricedClientAsync(new PricePlanAmounts(1_000m, 0, 0m, null, null, null, null), April)).Account;
    }

    private async Task<Guid> IssuedAsync(Guid account, DateOnly start)
    {
        var draft = await DraftAsync(account, start);
        await ApproveAsync(draft);
        return draft.Invoice.Id;
    }

    private async Task RecordAsync(Guid account, decimal amount, params (Guid Invoice, decimal Amount)[] invoices)
    {
        var result = await TryRecordAsync(account, BillingChoices.BankTransfer, NewReference(), amount, Today, invoices);
        Assert.True(result.IsSuccess, result.Message);
    }

    private Task<AppResponse<Guid>> TryRecordAsync(Guid account, string method, string reference, decimal amount, DateOnly receivedOn, params (Guid Invoice, decimal Amount)[] invoices)
    {
        return SendAsync<Guid>(HttpMethod.Post, "payments", new RecordPaymentRequest(account, method, reference, amount, receivedOn, [.. invoices.Select(row => new PaymentAllocationRequest(row.Invoice, row.Amount))]));
    }

    private Task<BillingPage<BillingPaymentResponse>> PaymentsAsync(Guid account)
    {
        return GetAsync<BillingPage<BillingPaymentResponse>>($"payments?accountId={account}");
    }

    private async Task<(string State, decimal? Left)> StateAsync(Guid invoice)
    {
        var found = (await InvoiceAsync(invoice)).Invoice;
        return (found.State, found.LeftToPay);
    }

    private async Task<(decimal Owed, decimal Credit)> BalanceAsync(Guid account)
    {
        var balance = await GetAsync<AccountBalanceResponse>($"payments/balance/{account}");
        return (balance.Owed, balance.Credit);
    }

    private async Task SendDueAsync()
    {
        await Factory.Services.GetRequiredService<InvoiceMailer>().SendDueAsync(CancellationToken.None);
    }

    private async Task<JsonElement> EmailAsync(string subject, string? body = null)
    {
        using var mail = new HttpClient { BaseAddress = Factory.MailpitApi };
        var query = $"subject:\"{subject}\"{(body is null ? string.Empty : $" \"{body}\"")}";
        var found = await mail.GetFromJsonAsync<JsonElement>($"/api/v1/search?query={Uri.EscapeDataString(query)}");
        var id = Assert.Single(found.GetProperty("messages").EnumerateArray()).GetProperty("ID").GetString();
        return await mail.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}");
    }
}
