using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Infrastructure.Features.ControlPlane.Billing;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.SharedKernel.Features.ControlPlane.Demo;
using LE.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.ControlPlane;

/// <summary>Each test prices its own past months, so the usage of other tests never reaches its figures.</summary>
[Collection("Starter API")]
public sealed class BillingPricesTests(LlanEdWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Root = "/api/v1/control-plane/billing/";
    private static readonly Guid PlatformTenant = Guid.Parse("0194f700-0000-7000-8000-000000000001");

    private HttpClient _staff = null!;

    public async Task InitializeAsync()
    {
        _staff = await StaffAsync(PlatformPermissions.All);
    }

    public Task DisposeAsync()
    {
        _staff.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task APartMonthIsPricedFromThePlanTheScriptsAndTheTaxCode()
    {
        var (account, tenant) = await ClientAsync("KES", new DateOnly(2024, 3, 11));
        var tax = await TaxAsync(16m, new DateOnly(2024, 1, 1));
        await PlanAsync(account, new DateOnly(2024, 3, 11), new PricePlanAmounts(31_000m, 1, 50m, null, null, null, tax), discount: 10m);

        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 10, 20, 59, 0, TimeSpan.Zero)); // 10 March in Nairobi: before the client joined.
        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 10, 21, 0, 0, TimeSpan.Zero));
        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 31, 20, 59, 0, TimeSpan.Zero));
        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 31, 12, 0, 0, TimeSpan.Zero));
        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 31, 21, 0, 0, TimeSpan.Zero)); // Already April in Nairobi.
        await ScriptAsync(tenant, new DateTimeOffset(2024, 3, 20, 0, 0, 0, TimeSpan.Zero), historical: true);

        var march = await CalculateAsync(account, new DateOnly(2024, 3, 1));

        Assert.Equal(3, march.Scripts);
        Assert.Equal([21_000m, 100m, -2_110m, 3_038.4m], march.Lines.Select(line => line.Amount));
        Assert.Equal((18_990m, 3_038.4m, 22_028.4m), (march.Net, march.Tax, march.Total));
        Assert.Equal(new DateOnly(2024, 3, 31), march.EndsOn);
        Assert.Empty(march.Problems);
        Assert.Equal(1, (await CalculateAsync(account, new DateOnly(2024, 4, 1))).Scripts);
    }

    [Fact]
    public async Task ACostPlusClientPaysSettledCostOnlyAndTheReportShowsTheMargin()
    {
        var day = new DateOnly(2023, 5, 15);
        var (account, tenant) = await ClientAsync("KES", new DateOnly(2023, 5, 1));
        var tax = await TaxAsync(0m, new DateOnly(2023, 1, 1));
        await PlanAsync(account, new DateOnly(2023, 5, 1), new PricePlanAmounts(0m, 0, 0m, null, 100m, 60m, tax), BillingChoices.CostPlus);
        var other = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(other);

        var settled = await CallAsync(tenant, day, 4m);
        await CallAsync(tenant, day, 1m, unknown: true);
        await CallAsync(other, day, 2m);
        await ScriptAsync(tenant, BillingCalendar.StartOf(day));
        await ScriptAsync(other, BillingCalendar.StartOf(day));

        var before = await CalculateAsync(account, new DateOnly(2023, 5, 1));
        Assert.Contains(before.Problems, problem => problem.Contains("exchange rate", StringComparison.Ordinal));
        Assert.DoesNotContain(before.Lines, line => line.Kind == "Usage");

        await PostAsync<Guid>("rates/exchange", new AddExchangeRateRequest("USD", "KES", 100m, new DateOnly(2023, 5, 1), "test"));
        await PostAsync<Guid>("margins/monthly-costs", new RecordMonthlyCostRequest(day, BillingChoices.Shared, "Hosting", 9m, "USD", "typed wrongly"));
        await PostAsync<Guid>("margins/monthly-costs", new RecordMonthlyCostRequest(day, BillingChoices.Shared, "Hosting", 2m, "USD", "right figure"));
        await PostAsync<Guid>("margins/monthly-costs", new RecordMonthlyCostRequest(day, BillingChoices.ProviderBill, "AwsTextract", 5m, "USD", "May bill"));

        var priced = await CalculateAsync(account, new DateOnly(2023, 5, 1));
        Assert.Equal(800m, Assert.Single(priced.Lines, line => line.Kind == "Usage").Amount);
        Assert.Contains(priced.Problems, problem => problem.Contains("not settled", StringComparison.Ordinal));

        var report = await GetAsync<MarginReportResponse>("margins?month=2023-05-01&currency=KES");
        var row = Assert.Single(report.Rows, item => item.AccountId == account);
        Assert.Equal((800m, 500m, 100m, 100m, 200m, 25m), (row.Income, row.Cost, row.EstimatedCost, row.SharedCost, row.Margin, row.MarginPercent));
        Assert.True(row.IsBelowTarget);
        var unbilled = Assert.Single(report.Rows, item => item.AccountId is null);
        Assert.Equal((200m, 100m, (decimal?)null), (unbilled.Cost, unbilled.SharedCost, unbilled.Income));
        Assert.Equal((2, 100m, 200m), (report.Scripts, report.SharedCostPerScript, report.SharedCosts));
        var bill = Assert.Single(report.Bills);
        Assert.Equal((7m, 5m, 40m, true), (bill.LedgerCost, bill.BillAmount, bill.DifferencePercent, bill.NeedsAttention));

        // Two people correct one entry at the same moment: exactly one of them may win.
        var attempts = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync<bool>(HttpMethod.Post, $"usage/costs/{settled}/correct", new CorrectUsageCostRequest(3m, "USD", "invoice shows 3"))));
        Assert.Single(attempts, attempt => attempt.IsSuccess);
        Assert.Equal(600m, Assert.Single((await CalculateAsync(account, new DateOnly(2023, 5, 1))).Lines, line => line.Kind == "Usage").Amount);
        var listed = await GetAsync<BillingPage<UsageCostResponse>>("usage/costs?month=2023-05-01");
        Assert.Equal([1m, 2m, 3m], listed.Items.Select(item => item.Cost!.Value).Order());
        Assert.Equal(1, (await GetAsync<BillingPage<UsageCostResponse>>("usage/costs?month=2023-05-01&needsAttention=true")).Total);
    }

    /// <summary>A correction adds two rows, so rivals could each hold a key the other needs. Many rounds make that likely.</summary>
    [Fact]
    public async Task RivalCorrectionsGetAClearAnswerAndExactlyOneWins()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);

        for (var round = 0; round < 25; round++)
        {
            var entry = await CallAsync(tenant, new DateOnly(2022, 3, 10), 4m);
            var attempts = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
                SendAsync<bool>(HttpMethod.Post, $"usage/costs/{entry}/correct", new CorrectUsageCostRequest(3m, "USD", "race"))));

            Assert.Single(attempts, attempt => attempt.IsSuccess);
        }
    }

    [Fact]
    public async Task ReversedScriptsAreNotChargedUntilTheyAreReversedAgain()
    {
        var (account, tenant) = await ClientAsync("USD", new DateOnly(2024, 6, 1));
        await PlanAsync(account, new DateOnly(2024, 6, 1), new PricePlanAmounts(0m, 0, 2m, null, null, null, null));
        var script = await ScriptAsync(tenant, new DateTimeOffset(2024, 6, 5, 0, 0, 0, TimeSpan.Zero));

        foreach (var (expected, charged) in new[] { (0m, false), (2m, true) })
        {
            var entry = Assert.Single((await GetAsync<BillingPage<BillableScriptResponse>>($"usage/scripts?search={script}")).Items);
            await PostAsync<bool>($"usage/scripts/{entry.Id}/reverse", new BillingReasonRequest("test"));
            Assert.Equal(expected, (await CalculateAsync(account, new DateOnly(2024, 6, 1))).Net);
            Assert.Equal(charged, Assert.Single((await GetAsync<BillingPage<BillableScriptResponse>>($"usage/scripts?search={script}")).Items).IsCharged);
        }

        Assert.Contains((await CalculateAsync(account, new DateOnly(2024, 6, 1))).Problems, problem => problem.Contains("no tax code", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AWorkspaceHasOnePayerAtATimeAndDemoHasNone()
    {
        var (first, tenant) = await ClientAsync("KES", new DateOnly(2024, 1, 1));
        var second = await AccountAsync("KES", BillingChoices.Month);
        var link = new LinkBillingWorkspaceRequest(tenant, new DateOnly(2024, 7, 1), "moves");

        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"accounts/{second}/workspaces", link)).IsSuccess);
        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"accounts/{second}/workspaces", link with
        {
            TenantId = DemoWorkspace.TenantId
        })).IsSuccess);

        var current = Assert.Single((await GetAsync<BillingAccountDetailResponse>($"accounts/{first}")).Workspaces);
        await PostAsync<bool>($"accounts/{first}/workspaces/{current.Id}/end", new EndBillingWorkspaceRequest(new DateOnly(2024, 6, 30), "moves"));
        await PostAsync<Guid>($"accounts/{second}/workspaces", link);
        Assert.False((await SendAsync<bool>(HttpMethod.Post, $"accounts/{first}/workspaces/{current.Id}/end", new EndBillingWorkspaceRequest(new DateOnly(2024, 7, 5), "too long"))).IsSuccess);
        Assert.DoesNotContain((await GetAsync<BillingPage<BillingWorkspaceOption>>("accounts/workspace-options?pageSize=100")).Items, option => option.TenantId == tenant);
    }

    [Fact]
    public async Task AnAccountWithAPlanKeepsItsCurrencyAndStaleChangesAreRefused()
    {
        var (account, _) = await ClientAsync("KES", new DateOnly(2024, 1, 1));
        await PlanAsync(account, new DateOnly(2024, 1, 1), new PricePlanAmounts(1m, 0, 0m, null, null, null, null));
        var read = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        var change = new SaveBillingAccountRequest(read.LegalName, "P0123", ["accounts@example.test"], "KES", BillingChoices.Month, 14, false, null, "new terms", read.Version);

        Assert.False((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", change with
        {
            Currency = "USD"
        })).IsSuccess);

        Assert.False((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", change with
        {
            PeriodKind = BillingChoices.Year
        })).IsSuccess);

        Assert.False((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", change with
        {
            Reason = " "
        })).IsSuccess);

        Assert.True((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", change)).IsSuccess);
        Assert.False((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", change with
        {
            PaymentDays = 7
        })).IsSuccess);

        var saved = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        Assert.Equal((14, "P0123"), (saved.PaymentDays, saved.TaxPin));
        var history = await GetAsync<BillingPage<BillingChangeResponse>>($"history?accountId={account}");
        Assert.Equal("new terms", history.Items[0].Reason);
        Assert.Equal(4, history.Total);
    }

    [Fact]
    public async Task HostsOpeningPeriodsTogetherNeverOpenOneTwiceAndARemovedFirstPlanTakesThemAway()
    {
        var (account, _) = await ClientAsync("KES", new DateOnly(2026, 1, 1));
        await PlanAsync(account, new DateOnly(2026, 1, 20), new PricePlanAmounts(1m, 0, 0m, null, null, null, null));
        var opener = factory.Services.GetRequiredService<BillingPeriodOpener>();
        var today = BillingCalendar.DayOf(DateTimeOffset.UtcNow);
        var expected = ((today.Year - 2026) * 12) + today.Month;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().BillingPeriods.Where(period => period.BillingAccountId == account).ExecuteDeleteAsync();
        }

        var opened = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => opener.OpenAsync(account, CancellationToken.None)));
        Assert.Equal(expected, opened.Sum());

        var plan = Assert.Single((await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Plans);
        await PostAsync<bool>($"accounts/{account}/plans/{plan.Id}/remove", new BillingReasonRequest("wrong date"));
        Assert.Equal(0, (await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods")).Total);
    }

    [Fact]
    public async Task EndingAContractRemovesLaterPeriodsAndReducesTheLastOne()
    {
        var (account, _) = await ClientAsync("KES", new DateOnly(2024, 1, 1));
        await PlanAsync(account, new DateOnly(2024, 1, 1), new PricePlanAmounts(29_000m, 0, 0m, null, null, null, null));
        var read = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        var ending = new SaveBillingAccountRequest(read.LegalName, null, read.BillingEmails, "KES", BillingChoices.Month, 30, false, new DateOnly(2024, 2, 10), "client left", read.Version);

        Assert.True((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", ending)).IsSuccess);

        Assert.Equal(2, (await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods")).Total);
        Assert.Equal(10_000m, (await CalculateAsync(account, new DateOnly(2024, 2, 1))).Net);
    }

    [Fact]
    public async Task ATermAfterTheContractIsNotChargedTheMinimum()
    {
        var account = await AccountAsync("KES", BillingChoices.Term);
        await PlanAsync(account, new DateOnly(2024, 1, 1), new PricePlanAmounts(10m, 0, 0m, 500m, null, null, null));
        await PostAsync<Guid>($"accounts/{account}/periods", new SaveBillingTermRequest(new DateOnly(2024, 5, 1), new DateOnly(2024, 8, 1), "Term 2"));
        var read = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        var ending = new SaveBillingAccountRequest(read.LegalName, null, read.BillingEmails, "KES", BillingChoices.Term, 30, false, new DateOnly(2024, 4, 30), "client left", read.Version);
        Assert.True((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}", ending)).IsSuccess);

        var term = await CalculateAsync(account, new DateOnly(2024, 5, 1));

        Assert.Equal(0m, term.Total);
        Assert.Contains(term.Problems, problem => problem.Contains("does not cover", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TermsAreEnteredByStaffAndNeverOverlap()
    {
        var account = await AccountAsync("KES", BillingChoices.Term);
        var term = new SaveBillingTermRequest(new DateOnly(2024, 1, 8), new DateOnly(2024, 4, 5), "Term 1");
        var id = await PostAsync<Guid>($"accounts/{account}/periods", term);

        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"accounts/{account}/periods", term with
        {
            StartsOn = new DateOnly(2024, 4, 5),
            EndsOn = new DateOnly(2024, 7, 1)
        })).IsSuccess);

        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"accounts/{account}/periods", term with
        {
            EndsOn = term.StartsOn
        })).IsSuccess);

        Assert.True((await SendAsync<Guid>(HttpMethod.Put, $"accounts/{account}/periods/{id}", term with
        {
            EndsOn = new DateOnly(2024, 4, 12)
        })).IsSuccess);

        Assert.Contains((await CalculateAsync(account, term.StartsOn)).Problems, problem => problem.Contains("no price plan", StringComparison.Ordinal));
        await PostAsync<bool>($"accounts/{account}/periods/{id}/remove", new BillingReasonRequest("mistake"));
        Assert.Equal(0, (await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods")).Total);

        var (monthly, _) = await ClientAsync("KES", new DateOnly(2024, 1, 1));
        Assert.False((await SendAsync<Guid>(HttpMethod.Post, $"accounts/{monthly}/periods", term)).IsSuccess);
    }

    [Fact]
    public async Task ANewPlanVersionLeavesClientsOnTheirOwnAndMarginsStayPrivate()
    {
        var (account, _) = await ClientAsync("KES", new DateOnly(2024, 1, 1));
        var amounts = new PricePlanAmounts(100m, 0, 0m, null, 40m, 25m, null);
        var plan = await PlanAsync(account, new DateOnly(2024, 1, 1), amounts, BillingChoices.CostPlus);
        var next = new PublishPricePlanVersionRequest(amounts with
        {
            BaseFee = 900m
        }, 1, "price rise");

        Assert.Equal(2, await PostAsync<int>($"plans/{plan.Id}/versions", next));
        Assert.False((await SendAsync<int>(HttpMethod.Post, $"plans/{plan.Id}/versions", next)).IsSuccess);
        Assert.Equal(100m, (await CalculateAsync(account, new DateOnly(2024, 1, 1))).Lines[0].Amount);

        using var viewer = await StaffAsync([PlatformPermissions.ViewBilling]);
        var seen = await viewer.GetFromJsonAsync<AppResponse<BillingPage<PricePlanResponse>>>($"{Root}plans?search={plan.Name}");
        Assert.All(Assert.Single(seen!.Data!.Items).Versions, version => Assert.Equal((null, null), (version.Amounts.MarkupPercent, version.Amounts.TargetMarginPercent)));
        Assert.Equal(40m, (await GetAsync<BillingPage<PricePlanResponse>>($"plans?search={plan.Name}")).Items[0].Versions[0].Amounts.MarkupPercent);

        foreach (var path in new[] { "margins", "usage/costs", "rates/provider-prices" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(Root + path)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync($"{Root}plans/{plan.Id}/versions", next)).StatusCode);
        await PostAsync<Guid>("rates/provider-prices", new AddProviderPriceRequest("Test", $"model-{plan.Id:N}", "token", 1m, 0m, 1_000, new DateOnly(2024, 1, 1), "price page"));
        Assert.DoesNotContain((await viewer.GetFromJsonAsync<AppResponse<BillingPage<BillingChangeResponse>>>($"{Root}history?pageSize=100"))!.Data!.Items, change => change.Summary.Contains($"model-{plan.Id:N}", StringComparison.Ordinal));
        Assert.Contains((await GetAsync<BillingPage<BillingChangeResponse>>("history?pageSize=100")).Items, change => change.Summary.Contains($"model-{plan.Id:N}", StringComparison.Ordinal));

        using var workspaceAdmin = await StaffAsync(PlatformPermissions.All, isStaff: false);
        Assert.Equal(HttpStatusCode.Forbidden, (await workspaceAdmin.GetAsync(Root + "accounts")).StatusCode);
    }

    private async Task<HttpClient> StaffAsync(IEnumerable<string> permissions, bool isStaff = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var name = $"billing-{Guid.CreateVersion7()}";
        var actor = AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, PlatformTenant, name, $"{name}@example.test", "test-actor");
        actor.IsActive = true;
        actor.EmailConfirmed = true;
        actor.TwoFactorEnabled = true;
        Assert.True((await users.CreateAsync(actor)).Succeeded);
        Assert.True((await users.AddClaimsAsync(actor, permissions.Select(key => new Claim("permission", key)).Append(new Claim("platform_staff", isStaff ? "true" : "false")))).Succeeded);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-UserId", actor.Id);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", PlatformTenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Permissions", string.Join(',', permissions));
        client.DefaultRequestHeaders.Add("X-Test-PlatformStaff", isStaff ? "true" : "false");
        return client;
    }

    private async Task<(Guid Account, Guid Tenant)> ClientAsync(string currency, DateOnly from)
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var account = await AccountAsync(currency, BillingChoices.Month);
        await PostAsync<Guid>($"accounts/{account}/workspaces", new LinkBillingWorkspaceRequest(tenant, from, "new client"));
        return (account, tenant);
    }

    private Task<Guid> AccountAsync(string currency, string periodKind)
    {
        return PostAsync<Guid>("accounts", new SaveBillingAccountRequest($"Client {Guid.CreateVersion7():N}", null, ["accounts@example.test"], currency, periodKind, 30, false, null, "new client"));
    }

    private async Task<string> TaxAsync(decimal percent, DateOnly from)
    {
        var code = $"T{Guid.CreateVersion7():N}"[..20];
        await PostAsync<Guid>("rates/tax", new AddTaxRateRequest(code, "Test tax", percent, from, "test"));
        return code;
    }

    private async Task<(Guid Id, string Name)> PlanAsync(Guid account, DateOnly from, PricePlanAmounts amounts, string model = BillingChoices.PerScript, decimal discount = 0m)
    {
        var name = $"Plan {Guid.CreateVersion7():N}";
        var payer = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        var id = await PostAsync<Guid>("plans", new CreatePricePlanRequest(name, payer.Currency, payer.PeriodKind, model, amounts, "new plan"));
        await PostAsync<Guid>($"accounts/{account}/plans", new AssignAccountPlanRequest(id, from, discount, "agreed"));
        return (id, name);
    }

    private async Task<InvoiceCalculationResponse> CalculateAsync(Guid account, DateOnly start)
    {
        var periods = await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods?pageSize=100");
        return await GetAsync<InvoiceCalculationResponse>($"accounts/{account}/periods/{periods.Items.Single(period => period.StartsOn == start).Id}/calculation");
    }

    private async Task<Guid> ScriptAsync(Guid tenant, DateTimeOffset at, bool historical = false)
    {
        var script = Guid.CreateVersion7();
        await AddAsync(new BillableUnitEntry { TenantId = tenant, Unit = UsageUnits.ScriptGraded, SourceId = script, OccurredAt = at, RecordedAt = at, IsHistorical = historical });
        return script;
    }

    private async Task<Guid> CallAsync(Guid tenant, DateOnly day, decimal cost, bool unknown = false)
    {
        var at = BillingCalendar.StartOf(day);
        var price = new ProviderPrice { Provider = "AwsTextract", Model = "test", Unit = UsageUnits.Page, InputPrice = cost, PerQuantity = 1, Currency = "USD" };
        var entry = UsageCostEntry.Start(tenant, "test", Guid.CreateVersion7(), $"test:{Guid.CreateVersion7()}", "AwsTextract", "test", UsageUnits.Page, 1, 0, price, at);

        if (unknown)
        {
            entry.MarkUnknown(at);
        }
        else
        {
            entry.Settle(1, 0, null, at);
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        db.UsageCostEntries.Add(entry);
        // The price was only needed for the arithmetic; the row does not exist.
        db.Entry(entry).Property(item => item.ProviderPriceId).CurrentValue = null;
        await db.SaveChangesAsync();
        return entry.Id;
    }

    private async Task AddAsync<T>(T entity)
        where T : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
    }

    private async Task<T> GetAsync<T>(string path)
    {
        var response = await SendAsync<T>(HttpMethod.Get, path, null);
        Assert.True(response.IsSuccess, $"{path}: {response.Message}");
        return response.Data!;
    }

    private async Task<T> PostAsync<T>(string path, object body)
    {
        var response = await SendAsync<T>(HttpMethod.Post, path, body);
        Assert.True(response.IsSuccess, $"{path}: {response.Message}");
        return response.Data!;
    }

    private async Task<AppResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, Root + path) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await _staff.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True((int)response.StatusCode < 500, $"{path}: {(int)response.StatusCode} {text}");
        return JsonSerializer.Deserialize<AppResponse<T>>(text, JsonSerializerOptions.Web)!;
    }
}
