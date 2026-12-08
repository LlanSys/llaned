using LE.Persistence.Common.DesignTime;
using LE.Persistence.Features.Shared.Migrations.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LE.Persistence.Features.Review.DataContext;

public class ReviewPostgreSqlDBContextFactory : IDesignTimeDbContextFactory<ReviewPostgreSqlDBContext>
{
    public ReviewPostgreSqlDBContext CreateDbContext(string[] args)
    {
        var configuration = DesignTimeConfigurationFactory.Create();
        var optionsBuilder = new DbContextOptionsBuilder<ReviewPostgreSqlDBContext>();
        var connectionString = DesignTimeConfigurationFactory.GetConnectionString(
            configuration, "ReviewConnection", "DefaultPostgreSqlConnection");

        optionsBuilder.UseNpgsql(
                connectionString,
                pgOptions => DesignTimeConfigurationFactory.ConfigurePostgreSql(pgOptions, "__EFMigrationsHistory_Review"))
            .ReplaceService<IMigrationsSqlGenerator, IdempotentNpgsqlMigrationsSqlGenerator>();

        return new ReviewPostgreSqlDBContext(optionsBuilder.Options, TimeProvider.System, null!, null!);
    }
}
