using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

namespace LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;

public interface IAcademicStructureClient
{
    Task<AppResponse<AcademicPage<FacultyResponse>>> GetFacultiesAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<FacultyResponse>> SaveFacultyAsync(Guid? id, FacultyRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> ArchiveFacultyAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<DepartmentResponse>>> GetDepartmentsAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<DepartmentResponse>> SaveDepartmentAsync(Guid? id, DepartmentRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> ArchiveDepartmentAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<ProgrammeResponse>>> GetProgrammesAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<ProgrammeResponse>> SaveProgrammeAsync(Guid? id, ProgrammeRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> ArchiveProgrammeAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<CourseResponse>>> GetCoursesAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<CourseResponse>> SaveCourseAsync(Guid? id, CourseRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> ArchiveCourseAsync(Guid id, CancellationToken ct = default);
}
