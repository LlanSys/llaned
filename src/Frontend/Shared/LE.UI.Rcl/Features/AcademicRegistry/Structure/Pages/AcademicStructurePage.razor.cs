using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Components;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.AcademicRegistry.Structure.Pages;

public partial class AcademicStructurePage
{
    private int _activeTab;
    private FacultiesTab? _faculties;
    private DepartmentsTab? _departments;
    private ProgrammesTab? _programmes;
    private CoursesTab? _courses;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    private string AddLabel => _activeTab switch
    {
        1 => "Add Department",
        2 => "Add Programme",
        3 => "Add Course",
        _ => "Add Faculty"
    };

    private Task AddAsync()
    {
        return _activeTab switch
        {
            1 => _departments?.BeginCreateAsync() ?? Task.CompletedTask,
            2 => _programmes?.BeginCreateAsync() ?? Task.CompletedTask,
            3 => _courses?.BeginCreateAsync() ?? Task.CompletedTask,
            _ => _faculties?.BeginCreateAsync() ?? Task.CompletedTask
        };
    }
}
