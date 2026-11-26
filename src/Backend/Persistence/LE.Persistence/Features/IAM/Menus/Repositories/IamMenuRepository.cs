using LE.Domain.Features.IAM.Menus.Contracts.Repositories;
using LE.Domain.Features.IAM.Menus.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.IAM.DataContext;

namespace LE.Persistence.Features.IAM.Menus.Repositories;

public sealed class IamMenuRepository(IamDBContext context)
    : Repository<MenuItem>(context), IMenuRepository;
