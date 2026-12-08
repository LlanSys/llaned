using LE.Domain.Features.Reporting.Marksheets.Entities;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Reporting.Contracts;

public interface IReportingUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<WeightingRule> Weightings
    {
        get;
    }

    IRepository<GradeScale> GradeScales
    {
        get;
    }

    IRepository<OfferingExamExclusion> Exclusions
    {
        get;
    }

    IRepository<IssuedMarksheet> Issued
    {
        get;
    }

    /// <summary>
    /// Saves every tracked change. When another user saved first, forgets the tracked changes and raises
    /// <see cref="Common.ReportingConflictException"/>.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
