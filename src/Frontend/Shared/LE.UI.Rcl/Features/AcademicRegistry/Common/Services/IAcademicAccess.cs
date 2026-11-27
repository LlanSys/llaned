namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>Host-provided permission check used only to show or hide actions. The API enforces access.</summary>
public interface IAcademicAccess
{
    bool Can(string permission);
}
