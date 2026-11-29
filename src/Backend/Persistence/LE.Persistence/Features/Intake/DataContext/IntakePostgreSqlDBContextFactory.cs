using LE.Persistence.Common.DesignTime;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.Intake.DataContext;

public class IntakePostgreSqlDBContextFactory : IDesignTimeDbContextFactory<IntakePostgreSqlDBContext>
{
    public IntakePostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<IntakePostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(
            configuration, "IntakeConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
                connectionString,
                pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_Intake"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new IntakePostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System, null!, null!);
    }
}
