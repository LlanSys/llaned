using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

internal sealed class PricePlanHandler(IControlPlaneUnitOfWork work, BillingWriter writer) :
    IRequestHandler<CreatePricePlanCommand, AppResponse<Guid>>,
    IRequestHandler<PublishPricePlanVersionCommand, AppResponse<int>>,
    IRequestHandler<RetirePricePlanCommand, AppResponse<bool>>
{
    private const string NoPlan = "The price plan was not found.";

    public async Task<AppResponse<Guid>> Handle(CreatePricePlanCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var name = request.Name.Trim();

        if (await work.PricePlans.AnyAsync(plan => plan.Name == name, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("Another price plan has this name.");
        }

        var plan = new PricePlan
        {
            Name = name,
            Currency = request.Currency,
            PeriodKind = Enum.Parse<BillingPeriodKind>(request.PeriodKind),
            Model = Enum.Parse<PricingModel>(request.Model),
            CreatedAt = writer.Now
        };

        if (await FindProblemAsync(plan, request.Amounts, cancellationToken).ConfigureAwait(false) is { } problem)
        {
            return AppResponses.Failure<Guid>(problem);
        }

        await work.PricePlans.CreateAsync(plan, cancellationToken).ConfigureAwait(false);
        await work.PricePlanVersions.CreateAsync(Version(plan, 1, request.Amounts), cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(plan.Id, $"Added the price plan {name}.", request.Reason, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppResponse<int>> Handle(PublishPricePlanVersionCommand command, CancellationToken cancellationToken)
    {
        var plan = await work.PricePlans.FirstOrDefaultAsync(item => item.Id == command.PlanId, cancellationToken).ConfigureAwait(false);

        if (plan is null)
        {
            return AppResponses.NotFound<int>(NoPlan);
        }

        if (plan.IsRetired)
        {
            return AppResponses.Failure<int>("A retired plan cannot get a new version.");
        }

        if (await FindProblemAsync(plan, command.Request.Amounts, cancellationToken).ConfigureAwait(false) is { } problem)
        {
            return AppResponses.Failure<int>(problem);
        }

        var latest = await work.PricePlanVersions.CountAsync(version => version.PricePlanId == plan.Id, cancellationToken).ConfigureAwait(false);

        if (latest != command.Request.BasedOnNumber)
        {
            return AppResponses.Failure<int>("Someone else published a newer version. Reload and try again.");
        }

        await work.PricePlanVersions.CreateAsync(Version(plan, latest + 1, command.Request.Amounts), cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(latest + 1, $"Published version {latest + 1} of {plan.Name}. Clients on earlier versions keep them.", command.Request.Reason, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(RetirePricePlanCommand command, CancellationToken cancellationToken)
    {
        var plan = await work.PricePlans.FindByIdAsync(command.PlanId, cancellationToken).ConfigureAwait(false);

        if (plan is null)
        {
            return AppResponses.NotFound<bool>(NoPlan);
        }

        plan.IsRetired = true;
        return await writer.SaveAsync(true, $"Retired the price plan {plan.Name}.", command.Request.Reason, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string?> FindProblemAsync(PricePlan plan, PricePlanAmounts amounts, CancellationToken cancellationToken)
    {
        if (plan.Model == PricingModel.CostPlus && amounts.MarkupPercent is null)
        {
            return "Enter the markup for a cost-plus plan.";
        }

        if (plan.Model == PricingModel.PerScript && amounts.MarkupPercent is not null)
        {
            return "Only a cost-plus plan has a markup.";
        }

        if (plan.Model == PricingModel.CostPlus && (amounts.IncludedScripts != 0 || amounts.ExtraScriptPrice != 0))
        {
            return "A cost-plus plan charges the recorded cost, so it has no script prices.";
        }

        if (string.IsNullOrWhiteSpace(amounts.TaxCode))
        {
            return null;
        }

        var code = TaxRate.NormalizeCode(amounts.TaxCode);
        return await work.TaxRates.AnyAsync(rate => rate.Code == code, cancellationToken).ConfigureAwait(false) ? null : "Add the tax code before using it in a plan.";
    }

    private PricePlanVersion Version(PricePlan plan, int number, PricePlanAmounts amounts)
    {
        return new PricePlanVersion
        {
            PricePlanId = plan.Id,
            Number = number,
            BaseFee = amounts.BaseFee,
            IncludedScripts = amounts.IncludedScripts,
            ExtraScriptPrice = amounts.ExtraScriptPrice,
            MinimumCharge = amounts.MinimumCharge,
            MarkupPercent = amounts.MarkupPercent,
            TargetMarginPercent = amounts.TargetMarginPercent,
            TaxCode = string.IsNullOrWhiteSpace(amounts.TaxCode) ? null : TaxRate.NormalizeCode(amounts.TaxCode),
            PublishedAt = writer.Now,
            PublishedBy = writer.ActorId
        };
    }
}
