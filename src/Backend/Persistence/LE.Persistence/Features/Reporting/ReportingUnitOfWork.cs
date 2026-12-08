using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Marksheets.Entities;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Reporting.DataContext;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LE.Persistence.Features.Reporting;

public sealed class ReportingUnitOfWork(ReportingDBContext context, IPublisher publisher, ILogger<ReportingUnitOfWork> logger)
    : BaseUnitOfWork<ReportingDBContext>(context, publisher, logger, context.Clock), IReportingUnitOfWork
{
    public IRepository<WeightingRule> Weightings { get; } = new Repository<WeightingRule>(context);

    public IRepository<GradeScale> GradeScales { get; } = new Repository<GradeScale>(context);

    public IRepository<OfferingExamExclusion> Exclusions { get; } = new Repository<OfferingExamExclusion>(context);

    public IRepository<IssuedMarksheet> Issued { get; } = new Repository<IssuedMarksheet>(context);

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (IsConflict(exception))
        {
            Context.ChangeTracker.Clear();
            throw new ReportingConflictException("This was changed since you opened it. The latest version is shown.", exception);
        }
    }

    private static bool IsConflict(DbUpdateException exception)
    {
        return exception is DbUpdateConcurrencyException
            || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
