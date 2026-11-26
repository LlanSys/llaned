using LE.Domain.Features.IAM.Menus.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.IAM.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LE.Tests.Integration;

public class TenantIsolationMutationTests_PostgreSql : TenantIsolationMutationTests<PostgreSqlDbFixture>
{
    public TenantIsolationMutationTests_PostgreSql(PostgreSqlDbFixture fixture) : base(fixture) { }
}
