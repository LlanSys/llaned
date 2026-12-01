using LE.Persistence.Common.DesignTime;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.Grading.DataContext;

public class GradingPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<GradingPostgreSqlDBContext>
{
    public GradingPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<GradingPostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(
            configuration, "GradingConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
                connectionString,
                pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_Grading"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new GradingPostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System, null!, null!);
    }
}
