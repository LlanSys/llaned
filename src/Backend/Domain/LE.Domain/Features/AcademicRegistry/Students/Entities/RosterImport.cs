using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Students.Events;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Students.Entities;

/// <summary>Append-only audit of one roster file import.</summary>
public class RosterImport : ArchivableAcademicEntity, IHasDomainEvents
{
    public const int FileNameMaxLength = 260;

    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid OfferingId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public int TotalRows { get; private set; }
    public int Created { get; private set; }
    public int Updated { get; private set; }
    public int Enrolled { get; private set; }
    public int AlreadyEnrolled { get; private set; }
    public int Rejected { get; private set; }
    public string ReportJson { get; private set; } = "{}";
    public string ImportedBy { get; private set; } = string.Empty;
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected RosterImport()
    {
    }

    [SetsRequiredMembers]
    private RosterImport(Guid offeringId, string fileName, string importedBy)
    {
        OfferingId = offeringId;
        FileName = fileName;
        ImportedBy = importedBy;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static RosterImport Record(
        Guid offeringId,
        string? fileName,
        string importedBy,
        RosterImportCounts counts,
        string reportJson,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var name = string.IsNullOrWhiteSpace(fileName) ? "roster.csv" : Path.GetFileName(fileName.Trim());

        if (name.Length > FileNameMaxLength)
        {
            name = name[..FileNameMaxLength];
        }

        var import = new RosterImport(offeringId, name, importedBy)
        {
            TotalRows = counts.TotalRows,
            Created = counts.Created,
            Updated = counts.Updated,
            Enrolled = counts.Enrolled,
            AlreadyEnrolled = counts.AlreadyEnrolled,
            Rejected = counts.Rejected,
            ReportJson = reportJson
        };

        import.RaiseDomainEvent(new RosterImportedEvent(import.Id, offeringId, counts.Created, counts.Updated,
            counts.Enrolled, now));

        return import;
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
