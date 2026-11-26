using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Common.Interceptors;
using LE.Persistence.Features.Shared.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Xunit;

namespace LE.Tests.Integration;

public class TenantConnectionInterceptorIntegrationTests_PostgreSql : TenantConnectionInterceptorIntegrationTests<PostgreSqlDbFixture>
{
    public TenantConnectionInterceptorIntegrationTests_PostgreSql(PostgreSqlDbFixture fixture) : base(fixture) { }
}
