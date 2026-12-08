using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Reporting.Common;

namespace LE.Domain.Features.Reporting.Marksheets.Entities;

/// <summary>A published exam left out of its offering's results, such as a practice test.</summary>
public class OfferingExamExclusion : ReportingEntity
{
    [SetsRequiredMembers]
    protected OfferingExamExclusion()
    {
    }

    public Guid CourseOfferingId
    {
        get; private set;
    }
    public Guid ExamId
    {
        get; private set;
    }

    public static OfferingExamExclusion Create(Guid courseOfferingId, Guid examId)
    {
        return new OfferingExamExclusion { Id = Guid.CreateVersion7(), CourseOfferingId = courseOfferingId, ExamId = examId };
    }
}
