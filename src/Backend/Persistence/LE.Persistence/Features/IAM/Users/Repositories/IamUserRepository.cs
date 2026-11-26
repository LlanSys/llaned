using LE.Domain.Features.IAM.Users.Contracts.Repositories;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.IAM.DataContext;

namespace LE.Persistence.Features.IAM.Users.Repositories;

internal sealed class IamUserRepository(IamDBContext context) : Repository<AppUser>(context), IUserRepository { }
