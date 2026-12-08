using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Submissions.Marks.Pages;

/// <summary>One exam's released marks for the signed-in student.</summary>
public partial class StudentMarkPage
{
    private StudentMarkDetailResponse? _mark;
    private bool _notFound;

    [Parameter]
    public Guid MarkId
    {
        get; set;
    }

    [Inject]
    private IStudentSubmissionsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        _mark = null;
        _notFound = false;
        var response = await Client.GetMarkAsync(MarkId);
        _mark = response.Data;
        _notFound = !response.IsSuccess || response.Data is null;
    }
}
