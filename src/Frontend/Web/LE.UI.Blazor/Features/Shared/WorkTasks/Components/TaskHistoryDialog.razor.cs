using LE.UI.Blazor.Features.Shared.BackendApi;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using LE.SharedKernel.Features.Shared.Dashboard;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;

namespace LE.UI.Blazor.Features.Shared.WorkTasks.Components;

public partial class TaskHistoryDialog : IDisposable
{
    [Inject] private IBackendApiClient Api { get; set; } = null!;
    [CascadingParameter] private IMudDialogInstance Dialog { get; set; } = null!;
    [Parameter, EditorRequired] public DashboardTaskKey Task { get; set; } = null!;
    private readonly CancellationTokenSource _lifetime = new();
    private IReadOnlyList<DashboardTaskHistoryResponse> _history = [];
    private bool _loading = true;
    private bool _disposed;
    private string? _message;

    private int _page = 1;
    private int _total;

    protected override System.Threading.Tasks.Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private System.Threading.Tasks.Task PageAsync(int page)
    {
        _page = page;
        return LoadAsync();
    }

    private async System.Threading.Tasks.Task LoadAsync()
    {
        _loading = true;

        try
        {
            var response = await Api.SendAsync<DashboardTaskHistoryPageResponse>(HttpMethod.Get,
                TaskApiRoutes.ForTask(Task, "history") + PagedQuery.For(_page, Presentation.PageSize).Replace('?', '&'), cancellationToken: _lifetime.Token);

            if (_disposed) return;
            _history = response.Data?.Items ?? [];
            _total = response.Data?.TotalRecords ?? 0;
            _page = response.Data?.Page ?? 1;

            if (!response.IsSuccess) _message = UserMessageSanitizer.Normalize(response.Message, "Assignment history could not be loaded.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        finally { _loading = false; }
    }

    private void Close()
    {
        Dialog.Close();
    }

    public void Dispose()
    {
        _disposed = true;
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
