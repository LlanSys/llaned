using System.Net.Http.Headers;
using System.Net.Http.Json;
using LE.Domain.Features.Shared.Payments.Entities;
using LE.Domain.Features.Shared.Payments.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.ValueObjects;
using LE.Persistence.Features.Shared.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace LE.Tests.Integration.Features.Payments;

[Collection("Starter API")]
public sealed class PaymentHistoryApiTests(LlanEdWebApplicationFactory factory)
{
    // 24 December 2026 in Nairobi (UTC+3), as the payments page sends it.
    private static readonly DateTimeOffset DayStart = new(2026, 12, 23, 21, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NextDay = DayStart.AddDays(1);
    private static readonly DateTimeOffset DayEnd = NextDay.AddMicroseconds(-1);

    [Fact]
    public async Task DateRangeIncludesTheWholeEndDayAndNothingAfterIt()
    {
        var tenant = await RegisterAsync();
        await AddAsync(tenant, "before", DayStart.AddMicroseconds(-1));
        await AddAsync(tenant, "first", DayStart);
        await AddAsync(tenant, "last", DayEnd);
        await AddAsync(tenant, "after", NextDay);
        using var client = Client(tenant);

        Assert.Equal(["last", "first"], await SearchAsync(client, tenant, new() { StartDate = DayStart, EndDate = DayEnd }));
        Assert.Equal(["last", "first", "before"], await SearchAsync(client, tenant, new() { EndDate = DayEnd }));
        Assert.Equal(["after", "last", "first"], await SearchAsync(client, tenant, new() { StartDate = DayStart }));
    }

    [Fact]
    public async Task EveryOtherFilterReachesTheQuery()
    {
        var tenant = await RegisterAsync();
        await AddAsync(tenant, "card", DayStart, 100.50m, "Stripe", PaymentStatus.Pending);
        await AddAsync(tenant, "mobile", DayStart.AddHours(1), 250m, "Mpesa", PaymentStatus.Success);
        using var client = Client(tenant);

        Assert.Equal(["mobile", "card"], await SearchAsync(client, tenant, new()));
        Assert.Equal(["card"], await SearchAsync(client, tenant, new() { SearchTerm = "card-" }));
        Assert.Equal(["mobile"], await SearchAsync(client, tenant, new() { Provider = "Mpesa" }));
        Assert.Equal(["card"], await SearchAsync(client, tenant, new() { ExactAmount = 100.50m }));
        Assert.Equal(["mobile"], await SearchAsync(client, tenant, new() { MinAmount = 200m }));
        Assert.Equal(["card"], await SearchAsync(client, tenant, new() { MaxAmount = 200m }));

        // Each status the payments page offers must be one the API accepts.
        foreach (var status in new[] { "Initiated", "Pending", "Success", "Failed", "Refunded", "Cancelled" })
        {
            string[] expected = status switch { "Pending" => ["card"], "Success" => ["mobile"], _ => [] };
            Assert.Equal(expected, await SearchAsync(client, tenant, new() { Status = status }));
        }
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "payments");
        return tenant;
    }

    private HttpClient Client(Guid tenant)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", "payments-test-actor");
        client.DefaultRequestHeaders.Add("X-Test-Permissions", "payments.view");
        return client;
    }

    private static async Task<string[]> SearchAsync(HttpClient client, Guid tenant, PaymentHistoryFilterRequest filter)
    {
        var response = await client.GetAsync("/api/v1/shared/payments/history" + filter.BuildQueryString());
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var result = await response.Content.ReadFromJsonAsync<AppResponse<PaymentHistoryResponse>>();
        return [.. result!.Data!.Items.Select(item => item.PaymentReference.Replace($"-{tenant:N}", string.Empty, StringComparison.Ordinal))];
    }

    private async Task AddAsync(Guid tenant, string name, DateTimeOffset createdAt, decimal amount = 10m, string provider = "Stripe",
        PaymentStatus status = PaymentStatus.Initiated)
    {
        using var scope = factory.Services.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<SharedDBContext>().Database.GetConnectionString()!;
        var owner = Substitute.For<ICurrentTenantProvider>();
        owner.TenantId.Returns(tenant);
        var actor = Substitute.For<ICurrentActorProvider>();
        actor.ActorId.Returns("payments-test-actor");
        await using var db = new SharedPostgreSqlDBContext(
            new DbContextOptionsBuilder<SharedPostgreSqlDBContext>().UseNpgsql(connection).Options, TimeProvider.System, owner, actor);

        var payment = new PaymentRecord(Guid.CreateVersion7(), new Money(amount, "KES"), "Fees", $"{name}-{tenant:N}", provider, status: status)
        {
            CreatedBy = "payments-test-actor"
        };
        db.PaymentRecords.Add(payment);
        await db.SaveChangesAsync();
        await db.PaymentRecords.Where(item => item.Id == payment.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.CreatedAt, createdAt));
    }
}
