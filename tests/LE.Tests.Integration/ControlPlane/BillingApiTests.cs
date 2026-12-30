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

/// <summary>Platform staff, clients, plans and ledger entries for the billing tests.</summary>
public abstract class BillingApiTests(LlanEdWebApplicationFactory factory) : IAsyncLifetime
{
    protected const string Root = "/api/v1/control-plane/billing/";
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

    protected LlanEdWebApplicationFactory Factory { get; } = factory;

    protected HttpClient Staff => _staff;

    protected async Task<HttpClient> StaffAsync(IEnumerable<string> permissions, bool isStaff = true)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var name = $"billing-{Guid.CreateVersion7()}";
        var actor = AppUser.CreateSystemUser(DateTimeOffset.UnixEpoch, PlatformTenant, name, $"{name}@example.test", "test-actor");
        actor.IsActive = true;
        actor.EmailConfirmed = true;
        actor.TwoFactorEnabled = true;
        Assert.True((await users.CreateAsync(actor)).Succeeded);
        Assert.True((await users.AddClaimsAsync(actor, permissions.Select(key => new Claim("permission", key)).Append(new Claim("platform_staff", isStaff ? "true" : "false")))).Succeeded);

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-UserId", actor.Id);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", PlatformTenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Permissions", string.Join(',', permissions));
        client.DefaultRequestHeaders.Add("X-Test-PlatformStaff", isStaff ? "true" : "false");
        return client;
    }

    protected async Task<(Guid Account, Guid Tenant)> ClientAsync(string currency, DateOnly from)
    {
        var tenant = Guid.CreateVersion7();
        await Factory.RegisterTenantAsync(tenant);
        var account = await AccountAsync(currency, BillingChoices.Month);
        await PostAsync<Guid>($"accounts/{account}/workspaces", new LinkBillingWorkspaceRequest(tenant, from, "new client"));
        return (account, tenant);
    }

    protected Task<Guid> AccountAsync(string currency, string periodKind)
    {
        return PostAsync<Guid>("accounts", new SaveBillingAccountRequest($"Client {Guid.CreateVersion7():N}", null, ["accounts@example.test"], currency, periodKind, 30, false, null, "new client"));
    }

    protected async Task<string> TaxAsync(decimal percent, DateOnly from)
    {
        var code = $"T{Guid.CreateVersion7():N}"[..20];
        await PostAsync<Guid>("rates/tax", new AddTaxRateRequest(code, "Test tax", percent, from, "test"));
        return code;
    }

    protected async Task<(Guid Id, string Name)> PlanAsync(Guid account, DateOnly from, PricePlanAmounts amounts, string model = BillingChoices.PerScript, decimal discount = 0m)
    {
        var name = $"Plan {Guid.CreateVersion7():N}";
        var payer = (await GetAsync<BillingAccountDetailResponse>($"accounts/{account}")).Account;
        var id = await PostAsync<Guid>("plans", new CreatePricePlanRequest(name, payer.Currency, payer.PeriodKind, model, amounts, "new plan"));
        await PostAsync<Guid>($"accounts/{account}/plans", new AssignAccountPlanRequest(id, from, discount, "agreed"));
        return (id, name);
    }

    /// <summary>A client on a plan with 16% tax.</summary>
    protected async Task<(Guid Account, Guid Tenant)> PricedClientAsync(PricePlanAmounts amounts, DateOnly from, string model = BillingChoices.PerScript, decimal discount = 0m)
    {
        var client = await ClientAsync("KES", from);
        var tax = await TaxAsync(16m, new DateOnly(2026, 1, 1));
        await PlanAsync(client.Account, from, amounts with
        {
            TaxCode = tax
        }, model, discount);

        return client;
    }

    protected async Task<BillingPeriodResponse> PeriodAsync(Guid account, DateOnly start)
    {
        return (await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods?pageSize=100")).Items.Single(period => period.StartsOn == start);
    }

    protected async Task<InvoiceDetailResponse> DraftAsync(Guid account, DateOnly start)
    {
        return await InvoiceAsync(await PostAsync<Guid>($"invoices/for-period/{(await PeriodAsync(account, start)).Id}", new BillingReasonRequest("test")));
    }

    protected Task<InvoiceDetailResponse> InvoiceAsync(Guid id)
    {
        return GetAsync<InvoiceDetailResponse>($"invoices/{id}");
    }

    protected Task<string> ApproveAsync(InvoiceDetailResponse draft)
    {
        return PostAsync<string>($"invoices/{draft.Invoice.Id}/approve", new ApproveInvoiceRequest(draft.Version));
    }

    protected async Task<InvoiceCalculationResponse> CalculateAsync(Guid account, DateOnly start)
    {
        var periods = await GetAsync<BillingPage<BillingPeriodResponse>>($"accounts/{account}/periods?pageSize=100");
        return await GetAsync<InvoiceCalculationResponse>($"accounts/{account}/periods/{periods.Items.Single(period => period.StartsOn == start).Id}/calculation");
    }

    protected async Task<Guid> ScriptAsync(Guid tenant, DateTimeOffset at, bool historical = false)
    {
        var script = Guid.CreateVersion7();
        await AddAsync(new BillableUnitEntry { TenantId = tenant, Unit = UsageUnits.ScriptGraded, SourceId = script, OccurredAt = at, RecordedAt = at, IsHistorical = historical });
        return script;
    }

    protected async Task<Guid> CallAsync(Guid tenant, DateOnly day, decimal cost, bool unknown = false)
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

        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        db.UsageCostEntries.Add(entry);
        // The price was only needed for the arithmetic; the row does not exist.
        db.Entry(entry).Property(item => item.ProviderPriceId).CurrentValue = null;
        await db.SaveChangesAsync();
        return entry.Id;
    }

    protected async Task AddAsync<T>(T entity)
        where T : class
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
    }

    protected async Task<T> GetAsync<T>(string path)
    {
        var response = await SendAsync<T>(HttpMethod.Get, path, null);
        Assert.True(response.IsSuccess, $"{path}: {response.Message}");
        return response.Data!;
    }

    protected async Task<T> PostAsync<T>(string path, object body)
    {
        var response = await SendAsync<T>(HttpMethod.Post, path, body);
        Assert.True(response.IsSuccess, $"{path}: {response.Message}");
        return response.Data!;
    }

    protected async Task<AppResponse<T>> SendAsync<T>(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, Root + path) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await _staff.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True((int)response.StatusCode < 500, $"{path}: {(int)response.StatusCode} {text}");
        return JsonSerializer.Deserialize<AppResponse<T>>(text, JsonSerializerOptions.Web)!;
    }
}
