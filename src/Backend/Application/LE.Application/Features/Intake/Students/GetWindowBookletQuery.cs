using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Booklets;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>The signed-in student's own QR answer booklet for a window's exam, only while the window takes uploads.</summary>
public sealed record GetWindowBookletQuery(StudentActor Actor, Guid BatchId) : IRequest<AppResponse<BookletFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The booklet file must be the current published version, and delivery is access-controlled.";
}
