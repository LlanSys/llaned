# Database Migrations Workflow

Each bounded context (IAM, Shared, ControlPlane, AcademicRegistry, Assessment, Intake, Grading, Review, Reporting and later product contexts) owns its own migrations and migration history table (`__EFMigrationsHistory_<Context>`, for example `__EFMigrationsHistory_AcademicRegistry`). The template ships SQL Server and PostgreSQL migrations side by side. A fork keeps only the provider chosen at rename time; see [database provider selection](../architecture/database-provider-selection.md). Every provider kept in the repository needs a migration for every schema change.

## Core Principles

1. **Never use the base `DbContext` for migrations.**
   The base `DbContext` classes (e.g., `SharedDBContext`, `IamDBContext`) contain the `DbSet` properties and business logic, but they are NOT used to generate migrations.
2. **Always use the provider-specific derived `DbContext`.**
   Migrations MUST be generated using the provider-specific contexts listed below.
3. **Always output to the provider-specific folder.**
   PostgreSQL migrations go to `Features/{Context}/Migrations/PostgreSql`.

## How to generate a Migration

Whenever you add a new property, column, class, or make any schema changes, run the command below for every provider present in the repository, from the repository root.


### PostgreSQL
```powershell
dotnet ef migrations add <MigrationName> `
  --context <ContextName>PostgreSqlDBContext `
  --output-dir Features/<ContextName>/Migrations/PostgreSql `
  --project src\Backend\Persistence\LE.Persistence\LE.Persistence.csproj `
  --startup-project src\Backend\Api\LE.Api\LE.Api.csproj
```

Example, a new property in a Shared feature:
```powershell
dotnet ef migrations add AddNewProperty `
  --context SharedPostgreSqlDBContext `
  --output-dir Features/Shared/Migrations/PostgreSql `
  --project src\Backend\Persistence\LE.Persistence\LE.Persistence.csproj `
  --startup-project src\Backend\Api\LE.Api\LE.Api.csproj
```

## Applying Migrations in CI/CD
The GitHub Actions workflow `deploy-azure.yml` uses the `efbundle` tool to apply migrations for the configured provider. It executes a bundle per bounded context in the order ControlPlane, IAM, Shared, AcademicRegistry, Assessment, Intake, Grading, Review, Reporting (`efbundle-controlplane`, `efbundle-iam`, `efbundle-shared`, `efbundle-academicregistry`, `efbundle-assessment`, `efbundle-intake`, `efbundle-grading`, `efbundle-review`, `efbundle-reporting`). `non-azure-deploy.yml` builds and runs the same nine bundles.

If the pipeline reports a missing table or object, it usually means:
- The migration was accidentally generated against the base `DbContext` rather than the provider-specific `DbContext`.
- An earlier migration was deleted or skipped.
- The snapshot is out of sync.
Always verify that your migrations exist in the correct provider folder (e.g., `Features/Shared/Migrations/<Provider>`).
