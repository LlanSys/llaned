using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class BookletPanel
{
    private string? _href;
    private string _fileName = "booklets.pdf";
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public ExamDetailResponse Exam { get; set; } = default!;

    [Inject]
    private IExamsClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private async Task GenerateAsync()
    {
        _busy = true;
        _href = null;
        var response = await Client.DownloadBookletsAsync(Exam.Summary.Id);
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _fileName = $"{Exam.Summary.CourseCode}-booklets.pdf";
            _href = "data:application/pdf;base64," + Convert.ToBase64String(response.Data.Content);
            Snackbar.Add("Booklets are ready to save.", Severity.Success);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not generate the booklets.", Severity.Error);
        }
    }
}
