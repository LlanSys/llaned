using LE.Domain.Features.Shared.OrgSettings.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Shared.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LE.Tests.Integration;

public class SharedTenantIsolationTests_Postgres : SharedTenantIsolationTests<PostgreSqlDbFixture>
{
    public SharedTenantIsolationTests_Postgres(PostgreSqlDbFixture fixture) : base(fixture) { }
}
