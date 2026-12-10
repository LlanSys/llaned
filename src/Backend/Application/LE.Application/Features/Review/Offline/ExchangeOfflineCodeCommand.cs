using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Exchanges a one-time code for a device token. Anonymous: the code itself is the proof, and it works once.</summary>
public sealed record ExchangeOfflineCodeCommand(ExchangeOfflineCodeRequest Request)
    : IRequest<AppResponse<ExchangeOfflineCodeResponse>>, INoCacheInvalidation;
