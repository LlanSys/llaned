using System;
using System.Threading.Tasks;
using LE.Domain.Features.IAM.Menus.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.IAM.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public class IamTenantIsolationTests_Postgres : IamTenantIsolationTests<PostgreSqlDbFixture>
{
    public IamTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture) : base(fixture) { }
}
