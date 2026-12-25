using LE.Api.Features.Shared.Payments.Workers;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.ControlPlane.Modules;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace LE.Tests.Unit.Infrastructure.Payments;

public sealed class PaymentsSwitchTests
{
    [Fact]
    public void PaymentsIsOffUnlessADeploymentTurnsItOn()
    {
        var shipped = new DeployedModules(Options.Create(new PaymentSettings()));
        var enabled = new DeployedModules(Options.Create(new PaymentSettings { Enabled = true }));

        Assert.False(shipped.Contains("Payments"));
        Assert.True(shipped.Contains("grading"));
        Assert.True(enabled.Contains("Payments"));
        Assert.Empty(enabled.SwitchedOff);
        Assert.False(enabled.Contains("not-deployed"));
    }

    [Fact]
    public async Task TheReconciliationWorkerTouchesNothingWhileOff()
    {
        var services = Substitute.For<IServiceProvider>();
        using var worker = new PaymentReconciliationWorker(services, TimeProvider.System, Options.Create(new PaymentSettings()),
            NullLogger<PaymentReconciliationWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Empty(services.ReceivedCalls());
    }
}
