using LE.Persistence.Common.DesignTime;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.AcademicRegistry.DataContext;

public class AcademicRegistryPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<AcademicRegistryPostgreSqlDBContext>
{
    public AcademicRegistryPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<AcademicRegistryPostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(
            configuration, "AcademicRegistryConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
                connectionString,
                pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_AcademicRegistry"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new AcademicRegistryPostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System, null!, null!);
    }
}
