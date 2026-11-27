using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.UI.Blazor.Features.AcademicRegistry.Common;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Structure.Implementations;

internal sealed class AcademicStructureClient(IBackendApiClient api, AcademicRegistryEndpoints endpoints) : IAcademicStructureClient
{
    public Task<AppResponse<AcademicPage<FacultyResponse>>> GetFacultiesAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        return ListAsync<FacultyResponse>("faculties", query, ct);
    }

    public Task<AppResponse<FacultyResponse>> SaveFacultyAsync(Guid? id, FacultyRequest request, CancellationToken ct = default)
    {
        return SaveAsync<FacultyResponse>("faculties", id, request, ct);
    }

    public Task<AppResponse<bool>> ArchiveFacultyAsync(Guid id, CancellationToken ct = default)
    {
        return ArchiveAsync("faculties", id, ct);
    }

    public Task<AppResponse<AcademicPage<DepartmentResponse>>> GetDepartmentsAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        return ListAsync<DepartmentResponse>("departments", query, ct);
    }

    public Task<AppResponse<DepartmentResponse>> SaveDepartmentAsync(Guid? id, DepartmentRequest request, CancellationToken ct = default)
    {
        return SaveAsync<DepartmentResponse>("departments", id, request, ct);
    }

    public Task<AppResponse<bool>> ArchiveDepartmentAsync(Guid id, CancellationToken ct = default)
    {
        return ArchiveAsync("departments", id, ct);
    }

    public Task<AppResponse<AcademicPage<ProgrammeResponse>>> GetProgrammesAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        return ListAsync<ProgrammeResponse>("programmes", query, ct);
    }

    public Task<AppResponse<ProgrammeResponse>> SaveProgrammeAsync(Guid? id, ProgrammeRequest request, CancellationToken ct = default)
    {
        return SaveAsync<ProgrammeResponse>("programmes", id, request, ct);
    }

    public Task<AppResponse<bool>> ArchiveProgrammeAsync(Guid id, CancellationToken ct = default)
    {
        return ArchiveAsync("programmes", id, ct);
    }

    public Task<AppResponse<AcademicPage<CourseResponse>>> GetCoursesAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        return ListAsync<CourseResponse>("courses", query, ct);
    }

    public Task<AppResponse<CourseResponse>> SaveCourseAsync(Guid? id, CourseRequest request, CancellationToken ct = default)
    {
        return SaveAsync<CourseResponse>("courses", id, request, ct);
    }

    public Task<AppResponse<bool>> ArchiveCourseAsync(Guid id, CancellationToken ct = default)
    {
        return ArchiveAsync("courses", id, ct);
    }

    private Task<AppResponse<AcademicPage<T>>> ListAsync<T>(string resource, AcademicListQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        return api.SendAsync<AcademicPage<T>>(HttpMethod.Get, endpoints.Path(resource) + query.ToQueryString(), cancellationToken: ct);
    }

    private Task<AppResponse<T>> SaveAsync<T>(string resource, Guid? id, object request, CancellationToken ct)
    {
        return id is { } existing
            ? api.SendAsync<T>(HttpMethod.Put, endpoints.Path($"{resource}/{existing:D}"), request, cancellationToken: ct)
            : api.SendAsync<T>(HttpMethod.Post, endpoints.Path(resource), request, cancellationToken: ct);
    }

    private Task<AppResponse<bool>> ArchiveAsync(string resource, Guid id, CancellationToken ct)
    {
        return api.SendAsync<bool>(HttpMethod.Delete, endpoints.Path($"{resource}/{id:D}"), cancellationToken: ct);
    }
}
