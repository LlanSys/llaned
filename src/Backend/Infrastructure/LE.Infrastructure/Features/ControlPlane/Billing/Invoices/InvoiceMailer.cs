using System.Net;
using LE.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.ControlPlane.Billing.Payments;
using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>
/// Sends the emails that are due, each in its own scope. The attempt is saved before the email leaves. If the host stops
/// between sending and saving the result, that one email is sent again; the invoice itself is never made twice.
/// </summary>
internal sealed partial class InvoiceMailer(IServiceScopeFactory scopes, IOptions<EmailSettings> email, IOptions<BillingSettings> billing, TimeProvider clock, ILogger<InvoiceMailer> logger)
{
    private const int Batch = 50;
    private const string Damaged = "The stored PDF is missing or does not match its checksum";

    public async Task<int> SendDueAsync(CancellationToken cancellationToken)
    {
        List<Guid> due;
        var scope = scopes.CreateAsyncScope();

        await using (scope.ConfigureAwait(false))
        {
            var now = clock.GetUtcNow();
            due = await scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>().InvoiceDeliveries.ListAsync(query => query
                .Where(delivery => delivery.State == InvoiceDeliveryState.Pending && delivery.NextAttemptAt <= now)
                .OrderBy(delivery => delivery.NextAttemptAt).ThenBy(delivery => delivery.Id)
                .Take(Batch)
                .Select(delivery => delivery.Id), cancellationToken).ConfigureAwait(false);
        }

        var sent = 0;

        foreach (var id in due)
        {
            sent += await SendOnceAsync(id, cancellationToken).ConfigureAwait(false) ? 1 : 0;
        }

        return sent;
    }

    private async Task<bool> SendOnceAsync(Guid id, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var delivery = await work.InvoiceDeliveries.FindByIdAsync(id, cancellationToken).ConfigureAwait(false);

        if (delivery?.TryStart(clock.GetUtcNow()) != true)
        {
            return false;
        }

        try
        {
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (BillingWriter.IsConflict(exception))
        {
            // Another host is sending it.
            return false;
        }

        var sent = false;

        try
        {
            sent = await SendAsync(work, scope.ServiceProvider.GetRequiredService<PaymentBook>(), scope.ServiceProvider.GetRequiredService<IEmailService>(), delivery, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailure(logger, delivery.Id, exception.GetType().Name);
        }

        delivery.Report(sent, clock.GetUtcNow());
        // The email has gone, so its result is saved even while the host is stopping.
        await work.CompleteAsync(CancellationToken.None).ConfigureAwait(false);
        return sent;
    }

    private async Task<bool> SendAsync(IControlPlaneUnitOfWork work, PaymentBook book, IEmailService sender, InvoiceDelivery delivery, CancellationToken cancellationToken)
    {
        // Without a mail provider nothing would leave, so it must not count as sent.
        if (string.IsNullOrWhiteSpace(email.Value.Provider) || string.Equals(email.Value.Provider, "NoOp", StringComparison.OrdinalIgnoreCase))
        {
            LogNoProvider(logger, delivery.Id);
            return false;
        }

        if (delivery.StatementId is { } statementId)
        {
            var statement = await work.BillingStatements.FirstOrDefaultAsync(item => item.Id == statementId, cancellationToken).ConfigureAwait(false);

            if (statement is not { IsIntact: true })
            {
                LogFailure(logger, delivery.Id, Damaged);
                return false;
            }

            var account = await work.BillingAccounts.FirstOrDefaultAsync(item => item.Id == statement.BillingAccountId, cancellationToken).ConfigureAwait(false);
            return (await sender.SendEmailAsync(Compose(statement, account!.LegalName, delivery.Recipient), cancellationToken).ConfigureAwait(false)).IsSuccess;
        }

        var invoice = await work.Invoices.FirstOrDefaultAsync(item => item.Id == delivery.InvoiceId, cancellationToken).ConfigureAwait(false);
        var file = await work.InvoiceFiles.FirstOrDefaultAsync(item => item.InvoiceId == delivery.InvoiceId, cancellationToken).ConfigureAwait(false);

        if (invoice is null || file is not { IsIntact: true })
        {
            LogFailure(logger, delivery.Id, Damaged);
            return false;
        }

        var left = (await book.MoneyAsync(invoice.Id, cancellationToken).ConfigureAwait(false)).Left(invoice);
        var result = await sender.SendEmailAsync(Compose(invoice, file, left, delivery.Recipient), cancellationToken).ConfigureAwait(false);
        return result.IsSuccess;
    }

    private SendEmailRequest Compose(Invoice invoice, InvoiceFile file, decimal left, string recipient)
    {
        var isCredit = invoice.Kind == InvoiceKind.CreditNote;
        var name = isCredit ? "credit note" : "invoice";
        var seller = billing.Value.Seller.LegalName;
        var amount = $"{invoice.Currency} {InvoiceWording.Money(Math.Abs(invoice.Total))}";
        var period = InvoiceWording.Period(new BillingRange(invoice.StartsOn, invoice.EndsOn));
        var sentence = isCredit
            ? $"Attached is credit note {invoice.Number} for {amount}, for LlanEd from {period}. It cancels the invoice it names, so there is nothing to pay on that invoice."
            : $"Attached is invoice {invoice.Number} for {amount}, for LlanEd from {period}. {Payment(invoice, left)}";

        return Compose(recipient, $"{seller}: {name} {invoice.Number}", invoice.ClientName, sentence, $"{invoice.Number}.pdf", file.Content);
    }

    private SendEmailRequest Compose(BillingStatement statement, string client, string recipient)
    {
        var days = new BillingRange(statement.StartsOn, statement.EndsOn);
        return Compose(recipient, $"{billing.Value.Seller.LegalName}: statement", client,
            $"Attached is your statement for LlanEd from {InvoiceWording.Period(days)}. It lists your invoices and payments, and your balance.", StatementMaker.FileName(days), statement.Content);
    }

    /// <summary>What is left to pay when the email leaves, so an invoice sent again never asks for money already received.</summary>
    private static string Payment(Invoice invoice, decimal left)
    {
        if (left <= 0)
        {
            return "There is nothing left to pay on it.";
        }

        var covered = left < invoice.Total ? $"{invoice.Currency} {InvoiceWording.Money(left)} is left to pay. " : string.Empty;
        return $"{covered}Payment is due by {BillingBook.Day(invoice.DueOn!.Value)}. Please give {invoice.Number} as the payment reference.";
    }

    private SendEmailRequest Compose(string recipient, string subject, string client, string sentence, string fileName, byte[] file)
    {
        return new SendEmailRequest
        {
            To = recipient,
            Subject = subject,
            Body = $"<p>Hello {WebUtility.HtmlEncode(client)},</p><p>{WebUtility.HtmlEncode(sentence)}</p><p>{WebUtility.HtmlEncode(billing.Value.Seller.LegalName)}</p>",
            Attachments = [new EmailAttachment(fileName, "application/pdf", file)]
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Billing email {DeliveryId} failed ({Cause}). It is tried again later.")]
    private static partial void LogFailure(ILogger logger, Guid deliveryId, string cause);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Billing email {DeliveryId} was not sent because no email provider is configured.")]
    private static partial void LogNoProvider(ILogger logger, Guid deliveryId);
}
