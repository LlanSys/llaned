using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Saving, cancelling and showing errors, for every dialog that changes billing data.</summary>
public abstract class BillingDialogBase : ComponentBase
{
    private const string Root = "api/v1/control-plane/billing/";

    [CascadingParameter]
    protected IMudDialogInstance Dialog { get; set; } = default!;

    [Inject]
    private protected IBackendApiClient Api { get; set; } = default!;

    protected string Reason { get; set; } = string.Empty;

    protected string? Error
    {
        get; set;
    }

    protected bool Saving
    {
        get; private set;
    }

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    protected void Cancel()
    {
        Dialog.Cancel();
    }

    /// <summary>Sends the change and closes the dialog, or stays open with the reason it was refused.</summary>
    protected async Task SubmitAsync<TResult>(HttpMethod method, string path, object body)
    {
        Saving = true;
        Error = null;

        try
        {
            var result = await Api.SendAsync<TResult>(method, Root + path, body);

            if (result.IsSuccess)
            {
                Dialog.Close(DialogResult.Ok(true));
            }
            else
            {
                Error = UserMessageSanitizer.Normalize(result.Message, "The change could not be saved. Check the fields.");
            }
        }
        finally
        {
            Saving = false;
        }
    }

    /// <summary>Searches one of the billing lists for a picker.</summary>
    protected async Task<AppResponse<AcademicPage<TItem>>> FindAsync<TItem>(string path, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var result = await Api.SendAsync<BillingPage<TItem>>(HttpMethod.Get, Root + path + PagedQuery.For(page, pageSize, ("search", search)), cancellationToken: cancellationToken);

        return result is { IsSuccess: true, Data: { } data }
            ? AppResponses.Success(new AcademicPage<TItem>(data.Items, data.Total, data.Page, data.PageSize))
            : AppResponses.Failure<AcademicPage<TItem>>(UserMessageSanitizer.Normalize(result.Message, "The list could not be loaded."));
    }
}
