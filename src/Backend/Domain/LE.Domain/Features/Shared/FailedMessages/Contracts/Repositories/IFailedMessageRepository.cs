using LE.Domain.Features.Shared.FailedMessages.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Features.Shared.FailedMessages.Contracts.Repositories;

public interface IFailedMessageRepository : IRepository<FailedMessage>
{
}
