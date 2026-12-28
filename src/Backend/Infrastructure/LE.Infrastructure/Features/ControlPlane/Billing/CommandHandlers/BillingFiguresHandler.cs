using System.Globalization;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

/// <summary>Figures that staff enter: rates, provider prices and monthly costs. Each one is a new row, so earlier ones stay readable.</summary>
internal sealed class BillingFiguresHandler(IControlPlaneUnitOfWork work, BillingWriter writer) :
    IRequestHandler<AddExchangeRateCommand, AppResponse<Guid>>,
    IRequestHandler<AddTaxRateCommand, AppResponse<Guid>>,
    IRequestHandler<AddProviderPriceCommand, AppResponse<Guid>>,
    IRequestHandler<RecordMonthlyCostCommand, AppResponse<Guid>>
{
    public async Task<AppResponse<Guid>> Handle(AddExchangeRateCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        if (request.AsOf > BillingCalendar.DayOf(writer.Now))
        {
            return AppResponses.Failure<Guid>("An exchange rate cannot be dated in the future.");
        }

        var rate = new ExchangeRate
        {
            FromCurrency = request.FromCurrency,
            ToCurrency = request.ToCurrency,
            Rate = request.Rate,
            AsOf = request.AsOf,
            Source = request.Source.Trim(),
            CreatedAt = writer.Now,
            CreatedBy = writer.ActorId
        };

        await work.ExchangeRates.CreateAsync(rate, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(rate.Id, Text($"Added an exchange rate for {BillingBook.Day(rate.AsOf)}: 1 {rate.FromCurrency} = {rate.Rate:0.########} {rate.ToCurrency}."),
            rate.Source, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(AddTaxRateCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var code = TaxRate.NormalizeCode(request.Code);

        // Where the code had no rate yet, no invoice can have used it, so filling that gap changes nothing already charged.
        if (await work.TaxRates.AnyAsync(rate => rate.Code == code && rate.EffectiveFrom <= request.EffectiveFrom, cancellationToken).ConfigureAwait(false)
            && await work.BillingPeriods.AnyAsync(period => period.State != BillingPeriodState.Open && period.EndsOn >= request.EffectiveFrom, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("A period on or after that date is closing or closed. Choose a later date.");
        }

        var rate = new TaxRate
        {
            Code = request.Code,
            Name = request.Name.Trim(),
            Percent = request.Percent,
            EffectiveFrom = request.EffectiveFrom,
            CreatedAt = writer.Now,
            CreatedBy = writer.ActorId
        };

        await work.TaxRates.CreateAsync(rate, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(rate.Id, Text($"Tax code {rate.Code} is {rate.Percent:0.####}% from {BillingBook.Day(rate.EffectiveFrom)}."), request.Reason,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(AddProviderPriceCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var price = new ProviderPrice
        {
            Provider = request.Provider,
            Model = request.Model,
            Unit = request.Unit,
            InputPrice = request.InputPrice,
            OutputPrice = request.OutputPrice,
            PerQuantity = request.PerQuantity,
            Currency = BillingCurrencies.Usd,
            EffectiveFrom = new DateTimeOffset(request.EffectiveFrom.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            Source = request.Source.Trim()
        };

        if (await work.ProviderPrices.AnyAsync(item => item.Provider == price.Provider && item.Model == price.Model && item.Unit == price.Unit
            && item.EffectiveFrom == price.EffectiveFrom, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("This model already has a price from that date. Prices are never edited; choose a later date.");
        }

        await work.ProviderPrices.CreateAsync(price, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(price.Id, $"Added a price for {price.Provider} {price.Model} from {BillingBook.Day(request.EffectiveFrom)}.", price.Source!,
            cancellationToken, showsCosts: true).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(RecordMonthlyCostCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var kind = Enum.Parse<MonthlyCostKind>(request.Kind);
        var name = kind == MonthlyCostKind.ProviderBill ? ProviderPriceKeys.Normalize(request.Name) : request.Name.Trim();

        if (kind == MonthlyCostKind.ProviderBill && !await work.ProviderPrices.AnyAsync(price => price.Provider == name, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("Choose a provider that has a price.");
        }

        var cost = new MonthlyCost
        {
            Month = request.Month,
            Kind = kind,
            Name = name,
            Amount = request.Amount,
            Currency = request.Currency,
            CreatedAt = writer.Now,
            CreatedBy = writer.ActorId
        };

        await work.MonthlyCosts.CreateAsync(cost, cancellationToken).ConfigureAwait(false);
        var what = kind == MonthlyCostKind.ProviderBill ? "the bill from" : "the shared cost";
        return await writer.SaveAsync(cost.Id, Text($"Entered {what} {name} for {cost.Month:MMMM yyyy}: {cost.Currency} {cost.Amount:N2}."), request.Reason, cancellationToken,
            showsCosts: true).ConfigureAwait(false);
    }

    private static string Text(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }
}
