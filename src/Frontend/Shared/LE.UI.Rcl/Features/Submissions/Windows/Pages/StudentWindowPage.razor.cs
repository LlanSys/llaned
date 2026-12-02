using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Submissions.Common;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Submissions.Windows.Pages;

/// <summary>
/// One exam's submission window for the student: deadline and countdown, their booklet, the upload (or replace)
/// panel, the receipt for the upload that counts and their upload history. Refreshes every 30 seconds so the
/// countdown and the receipt status move on their own.
/// </summary>
public partial class StudentWindowPage : IDisposable
{
    private static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(30);
    private StudentWindowDetailResponse? _detail;
    private ITimer? _timer;
    private string? _bookletHref;
    private string _bookletName = "booklet.pdf";
    private bool _bookletBusy;
    private bool _notFound;
    private bool _disposed;

    [Parameter]
    public Guid WindowId
    {
        get; set;
    }

    [Inject]
    private IStudentSubmissionsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override async Task OnParametersSetAsync()
    {
        _bookletHref = null;
        await LoadAsync();
        _timer ??= Clock.CreateTimer(_ => _ = InvokeAsync(RefreshAsync), null, RefreshEvery, RefreshEvery);
    }

    private async Task RefreshAsync()
    {
        if (_disposed)
        {
            return;
        }

        await LoadAsync();
        StateHasChanged();
    }

    private async Task LoadAsync()
    {
        var response = await Client.GetWindowAsync(WindowId);

        if (response.IsSuccess && response.Data is not null)
        {
            _detail = response.Data;
            _notFound = false;
        }
        else
        {
            _notFound = _detail is null;
        }
    }

    private string Countdown(StudentWindowResponse window)
    {
        var now = Clock.GetUtcNow();
        return window.WindowStatus switch
        {
            "Upcoming" => $"Uploads open in {SubmissionsUi.Remaining(window.OpensAt, now)}.",
            "Open" => $"Due in {SubmissionsUi.Remaining(window.DueAt, now)}.",
            "Late" => $"The deadline has passed. Uploads are still taken for {SubmissionsUi.Remaining(window.ClosesAt, now)} and are marked late.",
            _ => string.Empty
        };
    }

    private async Task DownloadBookletAsync()
    {
        _bookletBusy = true;
        _bookletHref = null;
        var response = await Client.DownloadBookletAsync(WindowId);
        _bookletBusy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            var course = new string((_detail?.Window.CourseCode ?? "exam").Select(character => char.IsAsciiLetterOrDigit(character) ? character : '-').ToArray());
            _bookletName = $"{course.Trim('-')}-booklet.pdf";
            _bookletHref = "data:application/pdf;base64," + Convert.ToBase64String(response.Data.Content);
            Snackbar.Add("Your booklet is ready to save.", Severity.Success);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Your booklet could not be prepared.", Severity.Error);
        }
    }

    private Task OnUploadedAsync(StudentReceiptResponse receipt)
    {
        return LoadAsync();
    }
}
