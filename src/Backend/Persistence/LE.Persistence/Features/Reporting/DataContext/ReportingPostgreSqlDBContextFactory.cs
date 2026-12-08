using LE.Persistence.Common.DesignTime;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.Reporting.DataContext;

public class ReportingPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<ReportingPostgreSqlDBContext>
{
    public ReportingPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<ReportingPostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(
            configuration, "ReportingConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
                connectionString,
                pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_Reporting"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new ReportingPostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System, null!, null!);
    }
}
