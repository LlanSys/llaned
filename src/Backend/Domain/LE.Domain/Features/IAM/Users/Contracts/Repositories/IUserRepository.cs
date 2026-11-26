using LE.Domain.Shared.Contracts.Repositories;
using LE.Domain.Features.IAM.Users.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Features.IAM.Users.Contracts.Repositories;


public interface IUserRepository : IRepository<AppUser>
{

}