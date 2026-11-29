# Plan: Phase 1 — AcademicRegistry bounded context

> Status: approved plan for roadmap Phase 1, implemented and merged in LlanSys/llaned#5 (2026-11-27), with
> follow-ups in #6. Kept as a reference record of what was planned. Where the build differed, the
> [roadmap](llaned-roadmap.md) Phase 1 gate and [academic-registry.md](academic-registry.md) describe what
> was actually built: identifier-only lecturer IDs checked through the staff directory, all-or-nothing
> roster import, archiving that frees codes, a single page-level Add button with tabs kept alive, and the
> `staff-directory.search` permission instead of `users.view`.

## Context
Roadmap Phase 1 (`docs/architecture/llaned-roadmap.md`) is the first product context and the pattern every later context copies. Assessment, Intake and Reporting all need institutions' teaching structure and student rosters, so they depend on it.

Decisions so far:
- **Scope:** the core teaching model, with roster import in **CSV only**. CSV needs no new package.
- **Lecturers** are IAM users and are referenced by user id only, through stable IAM contracts. **Students** are roster records, not IAM accounts.
- **Branch:** `feat/phase1-academic-registry` (already created from `main` at `883514a`).

Phase 0 carried one item into this phase: render a shared RCL screen inside the Interactive Server area. AcademicRegistry's screens do that.

## Domain model (tenant-scoped; all derive `BaseEntity`: Guid v7, TenantId, audit fields, RowVersion; soft delete via `ISoftDeletable`)
| Entity | Key fields | Rules |
|---|---|---|
| Faculty | Code, Name | Code unique per tenant |
| Department | FacultyId, Code, Name, HeadOfDepartmentUserId? | Code unique per tenant |
| Programme | DepartmentId, Code, Name, Level (Certificate/Diploma/Degree/Postgraduate), DurationTerms | Code unique per tenant |
| Course (unit) | DepartmentId, Code (e.g. CSC 301), Title, CreditHours | Code unique per tenant, normalised upper/space |
| AcademicTerm | Name (e.g. "2026/27 Semester 1"), Kind (Semester/Trimester/Term), StartsOn, EndsOn, Status (Planned/Active/Closed) | No overlapping Active terms; Closed is read-only |
| CourseOffering | CourseId, TermId, Code/Group (e.g. "A"), Status | Unique (Course, Term, Group) |
| OfferingLecturer | OfferingId, UserId, Role (Lead/Assistant/Moderator) | At least one Lead to activate an offering |
| Student | RegistrationNumber, FullName, Email?, ProgrammeId? | RegistrationNumber unique per tenant, normalised |
| Enrollment | OfferingId, StudentId, Status (Active/Withdrawn) | Unique (Offering, Student) |
| RosterImport | OfferingId, FileName, counts (rows/created/updated/rejected), report JSON, ImportedBy | Append-only audit of each import |

Domain events: `RosterImported` and `LecturerAssigned`. They go on the existing domain-event base and are published via MediatR, the way Shared does it today. Wiring the outbox is deferred until another context consumes them.

## Implementation steps (copy Shared/OrgSettings, traced end to end)
1. **Domain** (`src/Backend/Domain/LE.Domain/Features/AcademicRegistry/{Faculties,Departments,Programmes,Courses,Terms,Offerings,Students}/{Entities,Enums,Contracts/Repositories}`):
   - `IAcademicRegistryUnitOfWork : ITransactionalUnitOfWork`, modelled on `Features/Shared/Contracts/ISharedUnitOfWork.cs`.
   - Invariants live in entity methods, for example `AcademicTerm.Close()`, `CourseOffering.Activate()` and `Enrollment.Withdraw()`.
2. **Persistence** (`src/Backend/Persistence/LE.Persistence/Features/AcademicRegistry/`):
   - `DataContext/AcademicRegistryDBContext`, `AcademicRegistryPostgreSqlDBContext` and `…Factory`. Use connection `AcademicRegistryConnection`, history table `__EFMigrationsHistory_AcademicRegistry`, and the `IdempotentNpgsqlMigrationsSqlGenerator`.
   - Copy the constructor shape from `SharedDBContext`. Use `DBContextHelper.ApplyStandardModelConventions` for the tenant and soft-delete filters, and a namespace filter `LE.Persistence.Features.AcademicRegistry`.
   - Add EntityConfigurations with unique indexes on `(TenantId, Code)` or `(TenantId, RegistrationNumber)`.
   - Generic `Repository<T>`. Concrete repositories only for paged rosters and import upserts.
   - `AcademicRegistryUnitOfWork : BaseUnitOfWork<…>`, `Extensions/AcademicRegistryPersistenceDI.cs`, and the initial migration in `Migrations/PostgreSql`.
3. **Wire the 4th context.** Every touch point found:
   - `LE.Api/Program.cs` (the `Add*Persistence` calls)
   - `LE.Infrastructure/.../Provisioning/TenantDatabaseReadiness.cs` (`CreateAcademicRegistry`)
   - `tools/LE.DatabaseTools/LocalDatabaseTarget.cs` and `LocalMigrationWorkflow.cs`, so `update-local-database.ps1`, `refresh-local-stack.ps1` and the Docker deployment migrate it
   - `scripts/setup-local-platform.ps1:197` (connection names) and `scripts/provision-isolated-stamp.ps1`
   - `.github/workflows/deploy-azure.yml` and `non-azure-deploy.yml` (bundle build, env vars, run order)
   - `ops/digitalocean/app.yaml`
4. **Application** (`LE.Application/Features/AcademicRegistry/{Feature}/{Command}/…`): MediatR commands and queries with FluentValidation. They return `AppResponse<T>` and use `ICachableRequest` / `ICacheInvalidatorRequest` with tenant-aware cache groups.
   - Commands: create/update/archive for faculty, department, programme and course; create/activate/close term; create offering; assign/unassign lecturer; enroll/withdraw student; import roster.
   - Queries are paged: lists, offering detail with lecturers, and the roster.
   - Lecturer assignment validates the user through an IAM query contract (an existing user lookup). It never touches IAM entities, persistence or UoW, which `ContextDependencyTests` enforces.
5. **Roster CSV import:**
   - **Parser:** `LE.Infrastructure/Features/AcademicRegistry/RosterImport/CsvRosterParser.cs`. Hand-written, RFC 4180 quoting, UTF-8 with BOM, required header `RegistrationNumber,FullName,Email,ProgrammeCode`, max 5,000 rows / 2 MB.
   - **Command:** `ImportRosterCommand(offeringId, stream, fileName)` validates every row first, then upserts students by normalised registration number and enrolls them. Everything happens in one transaction.
   - **Result:** returns a report (created, updated, already enrolled, rejected rows with reasons), stored as a `RosterImport` record, and raises `RosterImported`.
   - **API:** multipart endpoint copying the KYC upload pattern (`KycDocumentsController.cs:52-60`): `[EnableRateLimiting("FileUploadPolicy")]`, `[RequestSizeLimit]`, `[FromForm] IFormFile`.
   - **Template:** a downloadable CSV template endpoint.
6. **API** (`LE.Api/Features/AcademicRegistry/{Feature}/Controllers`):
   - Route `api/v1/academic-registry/...`, `BaseController`, `[ApiVersion("1.0")]`, `[Authorize]`.
   - `[RequirePermission]` per action, plus `[RequireModule("academic-registry", …)]`.
7. **Permissions and module:**
   - Workspace permissions in `IAM/Permissions/Seeds/PermissionSeed.cs` (fixed GUIDs) with context and resource labels in `IamReferenceDataSeed.cs`: `academic-structure.view|manage` (faculties, departments, programmes, courses, terms), `course-offerings.view|manage`, `rosters.view|import`.
   - Module key `academic-registry` added to `DeployedModuleManifest.cs`, the `LE.UI.Blazor/Program.cs:65` module list, and the default tenant modules seed.
   - Menu items in `MenuItemSeed.cs` and page floors in `AdministrationPageAccess.cs`.
   - These seed changes need an IAM/ControlPlane migration. The template seeds through migrations, so it follows the existing pattern.
8. **SharedKernel contracts** (`LE.SharedKernel/Features/AcademicRegistry/{Feature}/Dtos`) and portable request validators (`LE.SharedKernel.Validation/Features/AcademicRegistry/...`), used by both the API and the RCL forms.
9. **UI** (first real RCL feature):
   - `LE.UI.Rcl/Features/AcademicRegistry/{Structure,Terms,Offerings,Rosters}/{Pages,Components,Services}` with `I{Feature}Client` interfaces in `Services`.
   - Pages: Academic structure (tabs: faculties, departments, programmes, courses), Terms, Offerings (lecturer assignment), Roster (paged list, enroll/withdraw, CSV import with a result report).
   - **Host wiring** (`LE.UI.Blazor`):
     - Adapters implement the clients via `IBackendApiClient`.
     - Endpoints go in `BackendApiSettings` and `appsettings`.
     - The RCL assembly is added to the server `Router` `AdditionalAssemblies` in `Routes.razor`.
     - Pages carry `[Authorize(Policy = "Page:/academic/...")]`.
     - Links between the server area and `/marking` use a full page load.
   - This closes the Phase 0 carry-over item.
10. **Tests:**
    - **Unit:** entity invariants, code normalisation, CSV parser (quoting, BOM, duplicates, limits, bad header).
    - **Integration:** CRUD and paging per resource. Roster import end to end (multipart, report counts, re-import updates without duplicates, one transaction on failure). Tenant isolation (tenant B can't read or modify A's data, and per-tenant codes don't collide). Permission and module denial (403). Extend `RegisterTenantAsync` to accept modules.
    - **Fixture wiring:** `LlanEdWebApplicationFactory.RewireDbContext` / `CreateTablesAsync` and `FreshStarterMigrationTests`.
    - **Architecture:** `MigrationGuardrailTests`, `IdempotentMigrationsGuardrailTests` and `PersistenceLayerTests:243` get the new context. `ApiAuthorizationTests` and `BlazorAuthorizationTests` pass without exemptions.
11. **Docs:**
    - `docs/development/database-migrations.md`, `starter-setup.md`, `azure-cicd-configuration.md` and `downstream-configuration-checklist.md` (4th context).
    - The context table in `docs/architecture/downstream-architecture-adoption-plan.md`.
    - Roadmap Phase 1 checkboxes and gate.
    - A new `docs/architecture/academic-registry.md`: model, rules and the import format.

## Delivery
One branch, committed per step (domain + persistence + wiring → application + API → import → UI → tests and docs), so the review can follow the layers. One PR to `LlanSys/llaned`. A review pass and CI green before merge.

## Verification
- `dotnet build`: 0 errors. Architecture, unit and integration suites pass (`dotnet test` per project; integration uses Testcontainers PostgreSQL).
- `scripts/check-package-policy.ps1` passes (no new packages).
- `scripts/refresh-local-stack.ps1` migrates the new context in the local Docker stack (`AcademicRegistryPostgreSqlDBContext: 0 pending` after the run), and the API and web containers restart with 0 restarts.
- In the browser, as a seeded admin of a tenant with the `academic-registry` module:
  - Create a faculty, department, course and term, then an offering, and assign a lecturer.
  - Import a sample CSV and check the report.
  - Re-import and confirm there are no duplicates.
  - Confirm the screens render from `LE.UI.Rcl` under Interactive Server.
- CI on the PR is green. The Build & Test workflow on `main` passes after merge.

## Open item to settle during implementation (no user decision needed unless it surprises)
- The local Docker stack has no admin user yet. Browser verification needs one, so I'll create a dev admin through the existing DevelopmentSeed settings in local user-secrets / `ops/local/.env`, never committed, and report how to sign in.
