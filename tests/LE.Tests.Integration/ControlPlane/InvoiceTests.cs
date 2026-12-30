using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LE.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using NSubstitute;

namespace LE.Tests.Integration.ControlPlane;

/// <summary>From an ended period to a numbered PDF in the client's mailbox, and back through a credit note.</summary>
[Collection("Starter API")]
public sealed class InvoiceTests(LlanEdWebApplicationFactory factory) : BillingApiTests(factory)
{
    private static readonly DateOnly April = new(2026, 4, 1);

    [Fact]
    public async Task AnEndedPeriodBecomesANumberedPdfInTheClientsMailbox()
    {
        var (account, tenant) = await PricedClientAsync(new PricePlanAmounts(1_000m, 1, 50m, null, null, null, null), April);
        await ScriptAsync(tenant, InApril(3));
        await ScriptAsync(tenant, InApril(4));
        var draft = await DraftAsync(account, April);

        Assert.Equal((BillingChoices.Draft, null, 1_218m), (draft.Invoice.State, draft.Invoice.Number, draft.Invoice.Total));
        Assert.Equal((1_050m, 168m, 2), (draft.Net, draft.Tax, draft.Scripts));
        Assert.Contains(draft.HoldReasons, reason => reason.Contains("first invoice", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.NotFound, (await Staff.GetAsync($"{Root}invoices/{draft.Invoice.Id}/pdf")).StatusCode);

        var number = await ApproveAsync(draft);
        var issued = await InvoiceAsync(draft.Invoice.Id);
        var today = BillingCalendar.DayOf(DateTimeOffset.UtcNow);
        Assert.StartsWith("INV-", number, StringComparison.Ordinal);
        Assert.Equal((BillingChoices.Issued, number, today.AddDays(30)), (issued.Invoice.State, issued.Invoice.Number, issued.Invoice.DueOn));
        Assert.Equal("Closed", (await PeriodAsync(account, April)).State);

        await Factory.Services.GetRequiredService<InvoiceMailer>().SendDueAsync(CancellationToken.None);
        var stored = await Staff.GetByteArrayAsync($"{Root}invoices/{draft.Invoice.Id}/pdf");
        Assert.True(stored.AsSpan().StartsWith("%PDF"u8));
        Assert.Equal(stored, await EmailedPdfAsync(number));
        Assert.Equal("Sent", (await InvoiceAsync(draft.Invoice.Id)).Invoice.EmailState);

        // Nothing is due any more, so running again sends nothing.
        await Factory.Services.GetRequiredService<InvoiceMailer>().SendDueAsync(CancellationToken.None);
        Assert.Equal(1, Assert.Single((await InvoiceAsync(draft.Invoice.Id)).Emails).Attempts);
    }

    [Fact]
    public async Task HostsWorkingTogetherMakeOneInvoiceForAPeriod()
    {
        var (account, _) = await PricedClientAsync(new PricePlanAmounts(500m, 0, 0m, null, null, null, null), April);
        var run = Factory.Services.GetRequiredService<InvoiceRun>();

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => run.RunAsync(account, CancellationToken.None)));
        await run.RunAsync(account, CancellationToken.None);

        var invoices = await GetAsync<BillingPage<InvoiceResponse>>($"invoices?accountId={account}&pageSize=100");
        var periods = await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods?pageSize=100");
        var due = periods.Items.Where(period => period.EndsOn < BillingCalendar.DayOf(DateTimeOffset.UtcNow).AddDays(-InvoiceRun.WaitDays)).Select(period => period.StartsOn).ToList();
        Assert.NotEmpty(due);
        Assert.Equal(due.Order(), invoices.Items.Select(invoice => invoice.StartsOn).Order());
        Assert.All(invoices.Items, invoice => Assert.Equal(BillingChoices.Draft, invoice.State));
    }

    [Fact]
    public async Task NumbersHaveNoGapsWhenHostsCompeteOrASaveFails()
    {
        var approved = new List<Guid>();

        for (var client = 0; client < 6; client++)
        {
            var (account, _) = await PricedClientAsync(new PricePlanAmounts(100m, 0, 0m, null, null, null, null), April);
            var draft = await DraftAsync(account, April);
            await ChangeAsync(draft.Invoice.Id, invoice => invoice.Approve(DateTimeOffset.UtcNow));
            approved.Add(draft.Invoice.Id);
        }

        var before = await LastNumberAsync();
        var tooLong = new BillingSettings { InvoicePrefix = new string('X', 50), Seller = new InvoiceSellerSettings { LegalName = "Test", Address = ["Test"] } };
        var broken = new InvoiceIssuer(Factory.Services.GetRequiredService<IServiceScopeFactory>(), new NoTaxInvoiceProvider(), Options.Create(tooLong));
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => broken.IssueAsync(approved[0], null, "test", CancellationToken.None));
        Assert.Equal(before, await LastNumberAsync());

        // The same invoice twice as well: it must get one number only.
        var issuer = Factory.Services.GetRequiredService<InvoiceIssuer>();
        var results = await Task.WhenAll(approved.Append(approved[0]).Select(id => issuer.IssueAsync(id, null, "test", CancellationToken.None)));

        Assert.Equal(6, results.Count(result => result.IsSuccess));
        var numbers = results.Where(result => result.IsSuccess).Select(result => int.Parse(result.Data!["INV-".Length..], System.Globalization.CultureInfo.InvariantCulture)).Order();
        Assert.Equal(Enumerable.Range(before + 1, 6), numbers);
        Assert.Equal(before + 6, await LastNumberAsync());
    }

    [Fact]
    public async Task TheDatabaseRefusesToChangeAnIssuedInvoice()
    {
        var (account, _) = await PricedClientAsync(new PricePlanAmounts(100m, 0, 0m, null, null, null, null), April);
        var draft = await DraftAsync(account, April);
        await ApproveAsync(draft);
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        var id = draft.Invoice.Id;

        foreach (var change in new FormattableString[]
        {
            $"UPDATE \"Invoices\" SET \"Total\" = 1 WHERE \"Id\" = {id}",
            $"UPDATE \"Invoices\" SET \"ClientName\" = 'Other' WHERE \"Id\" = {id}",
            $"UPDATE \"Invoices\" SET \"State\" = 1 WHERE \"Id\" = {id}",
            $"UPDATE \"InvoiceItems\" SET \"Amount\" = 1 WHERE \"InvoiceId\" = {id}",
            $"DELETE FROM \"InvoiceItems\" WHERE \"InvoiceId\" = {id}",
            $"UPDATE \"InvoiceFiles\" SET \"Checksum\" = '' WHERE \"InvoiceId\" = {id}",
            $"DELETE FROM \"InvoiceFiles\" WHERE \"InvoiceId\" = {id}"
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(change));
            Assert.Contains("cannot change", refused.MessageText, StringComparison.Ordinal);
        }

        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"invoices/{id}/recalculate", null)).IsSuccess);
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"invoices/{id}/discard", new BillingReasonRequest("too late"))).IsSuccess);
    }

    [Fact]
    public async Task LateUsageIsChargedOnceOnTheNextInvoiceAlsoAfterACreditNote()
    {
        var (account, tenant) = await PricedClientAsync(new PricePlanAmounts(1_000m, 1, 50m, null, null, null, null), April, discount: 10m);
        await ScriptAsync(tenant, InApril(3));
        var april = await DraftAsync(account, April);
        var number = await ApproveAsync(april);
        Assert.Equal(900m, april.Net);

        // Two scripts reach the ledger after April was invoiced: 2 x 50, less the 10% discount.
        await ScriptAsync(tenant, InApril(5));
        await ScriptAsync(tenant, InApril(6));
        var may = await DraftAsync(account, April.AddMonths(1));
        var adjustment = Assert.Single(may.Lines, line => line.Kind == "Adjustment");
        Assert.Equal(90m, adjustment.Amount);
        Assert.Contains(number, adjustment.Description, StringComparison.Ordinal);
        Assert.Equal((990m, 158.4m), (may.Net, may.Tax));
        await ApproveAsync(may);
        Assert.DoesNotContain((await DraftAsync(account, April.AddMonths(2))).Lines, line => line.Kind == "Adjustment");

        var credit = await PostAsync<string>($"invoices/{april.Invoice.Id}/credit", new CreditInvoiceRequest("wrong address", null));
        var credited = await InvoiceAsync(april.Invoice.Id);
        Assert.Equal((BillingChoices.Credited, credit), (credited.Invoice.State, credited.RelatedNumber));
        var note = Assert.Single((await GetAsync<BillingPage<InvoiceResponse>>($"invoices?search={credit}")).Items);
        Assert.Equal((BillingChoices.CreditNote, -april.Invoice.Total), (note.Kind, note.Total));
        Assert.False((await SendAsync<string>(HttpMethod.Post, $"invoices/{april.Invoice.Id}/credit", new CreditInvoiceRequest("again", null))).IsSuccess);
        Assert.False((await SendAsync<string>(HttpMethod.Post, $"invoices/{note.Id}/credit", new CreditInvoiceRequest("again", null))).IsSuccess);

        // The period waits for staff. The new invoice counts all three scripts, and gives back what May already charged.
        await Factory.Services.GetRequiredService<InvoiceRun>().RunAsync(account, CancellationToken.None);
        var reopened = await PeriodAsync(account, April);
        Assert.Equal(("Open", true, true), (reopened.State, reopened.WaitsForStaff, reopened.CanInvoice));
        var again = await DraftAsync(account, April);
        Assert.Equal((990m, -90m), (again.Net + 90m, Assert.Single(again.Lines, line => line.Kind == "Adjustment").Amount));
    }

    [Fact]
    public async Task AnExchangeRateEnteredLaterDoesNotChangeWhatWasInvoiced()
    {
        // Rates are shared by all tests, so this one uses a day of its own.
        var month = new DateOnly(2026, 2, 1);
        await PostAsync<Guid>("rates/exchange", new AddExchangeRateRequest("USD", "KES", 100m, month.AddDays(27), "test"));
        var (account, tenant) = await PricedClientAsync(new PricePlanAmounts(0m, 0, 0m, null, 50m, null, null), month, model: BillingChoices.CostPlus);
        await CallAsync(tenant, month.AddDays(3), 2m);
        var first = await DraftAsync(account, month);
        Assert.Equal(300m, first.Net);
        await ApproveAsync(first);

        await PostAsync<Guid>("rates/exchange", new AddExchangeRateRequest("USD", "KES", 200m, month.AddDays(27), "corrected"));
        Assert.DoesNotContain((await DraftAsync(account, month.AddMonths(1))).Lines, line => line.Kind == "Adjustment");

        // A late cost in February is still priced at February's rate.
        await CallAsync(tenant, month.AddDays(5), 1m);
        Assert.Equal(150m, Assert.Single((await DraftAsync(account, month.AddMonths(2))).Lines, line => line.Kind == "Adjustment").Amount);
    }

    [Fact]
    public async Task AutomaticSendingIssuesUsualInvoicesAndHoldsUnusualOnes()
    {
        var (account, tenant) = await PricedClientAsync(new PricePlanAmounts(1_000m, 0, 100m, null, null, null, null), April);
        await ApproveAsync(await DraftAsync(account, April));
        var read = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        Assert.True((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", new SaveBillingAccountRequest(read.LegalName, null, read.BillingEmails, "KES", BillingChoices.Month, 30, true, null, "trusted", read.Version))).IsSuccess);

        foreach (var day in Enumerable.Range(1, 9))
        {
            await ScriptAsync(tenant, BillingCalendar.StartOf(new DateOnly(2026, 6, day)));
        }

        await Factory.Services.GetRequiredService<InvoiceRun>().RunAsync(account, CancellationToken.None);
        var invoices = (await GetAsync<BillingPage<InvoiceResponse>>($"invoices?accountId={account}&pageSize=100")).Items.ToDictionary(invoice => invoice.StartsOn);

        Assert.Equal(BillingChoices.Issued, invoices[new DateOnly(2026, 5, 1)].State);
        var june = invoices[new DateOnly(2026, 6, 1)];
        Assert.Equal((BillingChoices.Draft, true), (june.State, june.NeedsCheck));
        Assert.Contains((await InvoiceAsync(june.Id)).HoldReasons, reason => reason.Contains("50%", StringComparison.Ordinal));
        Assert.Equal(BillingChoices.Issued, invoices[new DateOnly(2026, 7, 1)].State);
    }

    [Fact]
    public async Task AnIncompleteDraftCannotBeApprovedUntilItIsPutRight()
    {
        var (account, _) = await ClientAsync("KES", April);
        await PlanAsync(account, April, new PricePlanAmounts(100m, 0, 0m, null, null, null, null));
        var draft = await DraftAsync(account, April);
        Assert.NotNull(draft.ApprovalProblem);
        Assert.False((await SendAsync<string>(HttpMethod.Post, $"invoices/{draft.Invoice.Id}/approve", new ApproveInvoiceRequest(draft.Version))).IsSuccess);

        // The plan has no tax code, and plans are fixed while an invoice exists, so the draft goes first.
        var tax = await TaxAsync(16m, new DateOnly(2026, 1, 1));
        var plan = await GetAsync<BillingAccountDetailResponse>($"accounts/{account}");
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"accounts/{account}/plans/{plan.Plans[0].Id}/remove", new BillingReasonRequest("no tax code"))).IsSuccess);
        await PostAsync<bool>($"invoices/{draft.Invoice.Id}/discard", new BillingReasonRequest("no tax code"));
        await PostAsync<bool>($"accounts/{account}/plans/{plan.Plans[0].Id}/remove", new BillingReasonRequest("no tax code"));
        await PlanAsync(account, April, new PricePlanAmounts(100m, 0, 0m, null, null, null, tax));

        var fixedDraft = await DraftAsync(account, April);
        Assert.Equal((null, 116m), (fixedDraft.ApprovalProblem, fixedDraft.Invoice.Total));

        // Someone calculated it again after this person opened it.
        await PostAsync<bool>($"invoices/{fixedDraft.Invoice.Id}/recalculate", new
        {
        });

        Assert.False((await SendAsync<string>(HttpMethod.Post, $"invoices/{fixedDraft.Invoice.Id}/approve", new ApproveInvoiceRequest(fixedDraft.Version))).IsSuccess);
        await ApproveAsync(await InvoiceAsync(fixedDraft.Invoice.Id));
    }

    [Fact]
    public async Task ManualTaxNeedsAReferenceAndNeverIssuesByItself()
    {
        var (account, _) = await PricedClientAsync(new PricePlanAmounts(100m, 0, 0m, null, null, null, null), April);
        var draft = await DraftAsync(account, April);
        await ChangeAsync(draft.Invoice.Id, invoice => invoice.Approve(DateTimeOffset.UtcNow));
        var scopes = Factory.Services.GetRequiredService<IServiceScopeFactory>();
        var tax = new ManualTaxInvoiceProvider();
        var issuer = new InvoiceIssuer(scopes, tax, Factory.Services.GetRequiredService<IOptions<BillingSettings>>());
        var run = new InvoiceRun(scopes, issuer, tax, TimeProvider.System, Microsoft.Extensions.Logging.Abstractions.NullLogger<InvoiceRun>.Instance);

        await run.RunAsync(account, CancellationToken.None);
        Assert.False((await issuer.IssueAsync(draft.Invoice.Id, " ", "test", CancellationToken.None)).IsSuccess);
        Assert.Equal(BillingChoices.Approved, (await InvoiceAsync(draft.Invoice.Id)).Invoice.State);

        Assert.True((await issuer.IssueAsync(draft.Invoice.Id, " KRA-1 ", "test", CancellationToken.None)).IsSuccess);
        Assert.Equal("KRA-1", (await InvoiceAsync(draft.Invoice.Id)).TaxReference);
    }

    [Fact]
    public async Task AFailedEmailIsTriedAgainWithoutASecondInvoice()
    {
        var (account, _) = await PricedClientAsync(new PricePlanAmounts(100m, 0, 0m, null, null, null, null), April);
        var draft = await DraftAsync(account, April);
        await ApproveAsync(draft);
        await using var broken = Factory.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddScoped<IEmailService, RefusingEmailService>()));

        await broken.Services.GetRequiredService<InvoiceMailer>().SendDueAsync(CancellationToken.None);
        var email = Assert.Single((await InvoiceAsync(draft.Invoice.Id)).Emails);
        Assert.Equal(("Pending", 1), (email.State, email.Attempts));

        // Not due for a minute yet.
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"invoices/{draft.Invoice.Id}/send", null)).IsSuccess);
        await Factory.Services.GetRequiredService<InvoiceMailer>().SendDueAsync(CancellationToken.None);
        Assert.Equal(1, Assert.Single((await InvoiceAsync(draft.Invoice.Id)).Emails).Attempts);
        Assert.Equal(1, (await GetAsync<BillingPage<InvoiceResponse>>($"invoices?accountId={account}")).Total);
    }

    [Fact]
    public async Task OnlyStaffWithThePermissionActAndWorkspacesSeeNothing()
    {
        var (account, _) = await PricedClientAsync(new PricePlanAmounts(100m, 0, 0m, null, null, null, null), April);
        var draft = await DraftAsync(account, April);
        using var viewer = await StaffAsync([PlatformPermissions.ViewBilling, PlatformPermissions.ManageBillingPrices]);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"{Root}invoices/{draft.Invoice.Id}")).StatusCode);

        foreach (var action in new[] { "approve", "discard", "issue", "credit", "send", "recalculate" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync($"{Root}invoices/{draft.Invoice.Id}/{action}", new
            {
            })).StatusCode);
        }

        using var workspaceAdmin = await StaffAsync(PlatformPermissions.All, isStaff: false);

        foreach (var path in new[] { "invoices", $"invoices/{draft.Invoice.Id}", $"invoices/{draft.Invoice.Id}/pdf" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await workspaceAdmin.GetAsync(Root + path)).StatusCode);
        }
    }

    [Fact]
    public async Task ATaxRateInForceForAnInvoicedPeriodCannotChangeButAMissingOneCanBeAdded()
    {
        var code = await TaxAsync(16m, new DateOnly(2026, 4, 1));
        var (account, _) = await ClientAsync("KES", April);
        await PlanAsync(account, April, new PricePlanAmounts(100m, 0, 0m, null, null, null, code));
        await ApproveAsync(await DraftAsync(account, April));

        Assert.False((await SendAsync<Guid>(HttpMethod.Post, "rates/tax", new AddTaxRateRequest(code, "Test tax", 14m, new DateOnly(2026, 4, 15), "wrong rate"))).IsSuccess);
        await PostAsync<Guid>("rates/tax", new AddTaxRateRequest(code, "Test tax", 16m, new DateOnly(2026, 1, 1), "started earlier"));
    }

    [Fact]
    public void OnlyDevelopmentMayIssueWithoutATaxProvider()
    {
        var guard = Factory.Services.GetServices<IValidateOptions<BillingSettings>>().OfType<ValidateOptions<BillingSettings, IHostEnvironment>>().Single();
        var production = Substitute.For<IHostEnvironment>();
        production.EnvironmentName.Returns(Environments.Production);

        Assert.True(guard.Validation(new BillingSettings { TaxProvider = BillingSettings.NoTax }, guard.Dependency));
        Assert.False(guard.Validation(new BillingSettings { TaxProvider = BillingSettings.NoTax }, production));
        Assert.False(guard.Validation(new BillingSettings { TaxProvider = "Other" }, production));
        Assert.True(guard.Validation(new BillingSettings(), production));
    }

    private static DateTimeOffset InApril(int day)
    {
        return BillingCalendar.StartOf(April.AddDays(day - 1));
    }

    /// <summary>A client on a plan with 16% tax.</summary>
    private async Task<(Guid Account, Guid Tenant)> PricedClientAsync(PricePlanAmounts amounts, DateOnly from, string model = BillingChoices.PerScript, decimal discount = 0m)
    {
        var client = await ClientAsync("KES", from);
        var tax = await TaxAsync(16m, new DateOnly(2026, 1, 1));
        await PlanAsync(client.Account, from, amounts with
        {
            TaxCode = tax
        }, model, discount);

        return client;
    }

    private async Task<BillingPeriodResponse> PeriodAsync(Guid account, DateOnly start)
    {
        return (await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods?pageSize=100")).Items.Single(period => period.StartsOn == start);
    }

    private async Task<InvoiceDetailResponse> DraftAsync(Guid account, DateOnly start)
    {
        return await InvoiceAsync(await PostAsync<Guid>($"invoices/for-period/{(await PeriodAsync(account, start)).Id}", new BillingReasonRequest("test")));
    }

    private Task<InvoiceDetailResponse> InvoiceAsync(Guid id)
    {
        return GetAsync<InvoiceDetailResponse>($"invoices/{id}");
    }

    private Task<string> ApproveAsync(InvoiceDetailResponse draft)
    {
        return PostAsync<string>($"invoices/{draft.Invoice.Id}/approve", new ApproveInvoiceRequest(draft.Version));
    }

    private async Task ChangeAsync(Guid id, Action<Invoice> change)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        change(await db.Invoices.SingleAsync(invoice => invoice.Id == id));
        await db.SaveChangesAsync();
    }

    private async Task<int> LastNumberAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().InvoiceCounters.Where(counter => counter.Series == InvoiceCounter.Invoices).Select(counter => counter.Last).SingleAsync();
    }

    private async Task<byte[]> EmailedPdfAsync(string number)
    {
        using var mail = new HttpClient();
        mail.BaseAddress = Factory.MailpitApi;
        var found = await mail.GetFromJsonAsync<JsonElement>($"/api/v1/search?query={Uri.EscapeDataString($"subject:\"{number}\"")}");
        var id = Assert.Single(found.GetProperty("messages").EnumerateArray()).GetProperty("ID").GetString();
        var message = await mail.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}");
        var attachment = Assert.Single(message.GetProperty("Attachments").EnumerateArray());
        Assert.Equal($"{number}.pdf", attachment.GetProperty("FileName").GetString());
        return await mail.GetByteArrayAsync($"/api/v1/message/{id}/part/{attachment.GetProperty("PartID").GetString()}");
    }

    private sealed class RefusingEmailService : IEmailService
    {
        public Task<AppResponse<LE.SharedKernel.Features.Shared.Notifications.Dtos.SendEmailResponse>> SendEmailAsync(
            LE.SharedKernel.Features.Shared.Notifications.Dtos.SendEmailRequest sendEmailRequest,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(AppResponses.Failure<LE.SharedKernel.Features.Shared.Notifications.Dtos.SendEmailResponse>("The provider refused it."));
        }
    }
}
