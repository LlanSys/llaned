using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>The receipt for the student's upload that counts in a window. Not found before the student uploads.</summary>
public sealed record GetStudentReceiptQuery(StudentActor Actor, Guid BatchId) : IRequest<AppResponse<StudentReceiptResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A submission receipt is proof of delivery and must reflect the stored submission exactly.";
}
