using LE.Domain.Shared.Contracts.Common;
using Microsoft.AspNetCore.Identity;

namespace LE.Domain.Features.IAM.Users.Entities;

public sealed class AppRole : IdentityRole, ISoftDeletable
{


    public string? ModuleKey
    {
        get; set;
    }
    public string? TemplateKey
    {
        get; set;
    }
    public int TemplateVersion
    {
        get; set;
    }
    public Guid TenantId
    {
        get; set;
    }

    /// <summary>
    /// Set by an administrator: accounts a registrar invites as lecturers get this role. It is honoured only while the
    /// role stays free of administrative permissions.
    /// </summary>
    public bool GivenToInvitedLecturers
    {
        get; set;
    }
    public bool IsDeleted
    {
        get; set;
    }

    public DateTimeOffset? DeletedAt
    {
        get; set;
    }

    public string? DeletedBy
    {
        get; set;
    }

    public void MarkAsDeleted(string deletedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deletedBy);

        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
