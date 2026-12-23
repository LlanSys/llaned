# AcademicRegistry

AcademicRegistry is the first LlanEd product context (roadmap Phase 1). It holds an institution's teaching structure
and the student rosters that Assessment, Intake and Reporting build on. It is the reference vertical slice: copy its
layering when adding a context.

## Where the code lives

| Layer | Location |
| --- | --- |
| Domain | `src/Backend/Domain/LE.Domain/Features/AcademicRegistry/{Faculties,Departments,Programmes,Courses,Terms,Offerings,Students,Common,Contracts}` |
| Persistence | `src/Backend/Persistence/LE.Persistence/Features/AcademicRegistry` (`AcademicRegistryDBContext`, `AcademicRegistryPostgreSqlDBContext`, factory, unit of work, configurations, `Migrations/PostgreSql`) |
| Application | `src/Backend/Application/LE.Application/Features/AcademicRegistry/{Faculties,Departments,Programmes,Courses,Terms,Offerings,Rosters}` |
| Infrastructure | `src/Backend/Infrastructure/LE.Infrastructure/Features/AcademicRegistry/RosterImport/CsvRosterParser.cs` |
| API | `src/Backend/Api/LE.Api/Features/AcademicRegistry` (routes under `api/v1/academic-registry`) |
| Contracts | `src/Shared/LE.SharedKernel/Features/AcademicRegistry` and portable validators in `src/Shared/LE.SharedKernel.Validation/Features/AcademicRegistry` |
| UI | `src/Frontend/Shared/LE.UI.Rcl/Features/AcademicRegistry` (screens and `I{Feature}Client` interfaces); host adapters in `src/Frontend/Web/LE.UI.Blazor/Features/AcademicRegistry` |

Persistence uses connection `AcademicRegistryConnection` (falling back to `DefaultConnection`), history table
`__EFMigrationsHistory_AcademicRegistry` and the idempotent Npgsql migrations generator. Apply it after ControlPlane,
IAM and Shared.

## Model

Every entity is tenant-scoped, uses a version 7 GUID, carries audit fields and a row version, and is soft deleted
("archived").

| Entity | Key fields | Rules |
| --- | --- | --- |
| Faculty | Code, Name | Code unique per workspace among active records |
| Department | FacultyId, Code, Name, HeadOfDepartmentUserId? | Code unique; faculty must exist |
| Programme | DepartmentId, Code, Name, Level, DurationTerms | Code unique; Level is Certificate, Diploma, Degree or Postgraduate; 1 to 24 terms |
| Course | DepartmentId, Code, Title, CreditHours | Code unique; 0 to 60 credit hours |
| AcademicTerm | Name, Kind, StartsOn, EndsOn, Status | Name unique; ends after it starts; Planned, then Active, then Closed; active terms never overlap; a closed term is read-only |
| CourseOffering | CourseId, TermId, GroupCode, Status | Unique per (course, term, group); a blank group becomes `A` in the domain (`CourseOffering.Create`), so clients may leave it empty; Draft, then Active, then Closed; needs a lead lecturer to activate and keeps one while active; a closed offering or term freezes lecturers and roster |
| OfferingLecturer | OfferingId, UserId, Role | Role is Lead, Assistant or Moderator; one assignment per user per offering |
| Student | RegistrationNumber, FullName, Email?, ProgrammeId? | Registration number unique; students are roster records, not IAM accounts |
| Enrollment | OfferingId, StudentId, Status | Unique per (offering, student); Active or Withdrawn; withdrawn students can be re-enrolled |
| RosterImport | OfferingId, FileName, counts, ReportJson, ImportedBy | Append-only audit of each applied import |

**Codes.** Faculty, department, programme, course and group codes and registration numbers are normalised: trimmed,
internal whitespace collapsed to one space, upper case (` csc  301 ` becomes `CSC 301`). Uniqueness is checked on the
normalised value. Unique indexes cover active rows only, so archiving a record releases its code.

**Archiving.** A faculty with active departments, a department with programmes or courses, and a course with
offerings cannot be archived.

**Lecturers and IAM.** Lecturers and heads of department are IAM users referenced by their stable user identifier.
AcademicRegistry never reads IAM entities, persistence or units of work (`ContextDependencyTests` enforces this). Assigning
a lecturer, or choosing a new head of department, checks the identifier through IAM's `ResolveStaffDirectoryQuery`
(`AcademicStaff`): unknown identifiers, deactivated accounts, students and people in other workspaces are refused. A
head who has since left doesn't block other edits to the department. The UI picks users through IAM's staff directory API
(`GET api/v1/iam/directory/users?search=&take=` and `POST api/v1/iam/directory/users/resolve`, both requiring
`staff-directory.search`). It returns only the identifier, display name and email of active users in the caller's
workspace; search returns at most 20 results and resolve accepts at most 100 identifiers. Without the permission
the pickers say what to ask for. The directory marks people who haven't accepted their invitation yet (`Invited`).

**Inviting a lecturer.** When the person isn't in the picker, a registrar with `course-offerings.manage` uses
**Invite By Email** on the offering (`POST offerings/{id}/lecturers/invite`: first name, last name, email, role). The
handler (`LecturerInvitationHandler`) works across contexts only through named commands:

1. The offering must exist, not be closed, and its term must be open, so a refused invitation leaves no account.
2. An email on any class list (`Students`, compared in lower case) is refused with `LECTURER_INVITATION_STUDENT`.
   Students keep their emailed-code sign-in; the refusal only affects this invitation box.
3. IAM's `CreateInvitedLecturerAccountCommand` creates the staff account. It refuses a student account
   (`..._STUDENT`), any existing account in the workspace (`..._EXISTING_ACCOUNT`, the UI then offers **Assign** for that
   person, or says to ask the administrator when the account is switched off), a removed account (`..._REMOVED_ACCOUNT`), and
   a workspace whose administrator hasn't approved any role for invited lecturers (`..._NO_ROLES`). The account is
   active with no password and an unconfirmed email, goes through normal admission (seat limit), and gets only the
   approved roles. Existing accounts are never changed.
4. `AssignLecturerCommand` adds the person to the offering, then IAM's ordinary account invitation email is sent
   (`InviteAdminUserCommand`). If the email fails, the lecturer stays assigned and the panel offers **Resend**
   (`POST offerings/{id}/lecturers/{userId}/invitation`, only while the lecturer is on the offering and still invited).

An offering can be activated while its lead is still invited. If an invited lecturer is removed from every offering,
the unaccepted account stays: Identity reserves removed emails, so deleting it would block inviting them again.
Administrators can switch it off under Users.

**Roles for invited lecturers.** A registrar can't give roles (IAM delegation needs the giver to hold every permission
of the role), so an administrator approves roles in advance: the **Invited Lecturers** switch under Roles
(`PUT iam/admin/roles/{roleId}/invited-lecturers`, `roles.edit`, plus the usual delegation check). Only roles with
permissions, none of them administrative (IAM other than `staff-directory.search`, Control Panel, or unknown), in an
enabled module, qualify; this is rechecked at every invitation (`InvitedLecturerRoles`), so a role that later gains an
administrator permission stops being given out. Roles made from the lecturer templates (`assessment-lecturer`,
`intake-lecturer`, `grading-lecturer`, `review-lecturer`, `reporting-lecturer`) start out approved, including
existing ones (migration `AddInvitedLecturerRoles`).

**Domain events.** `LecturerAssignedEvent` and `RosterImportedEvent` are published through MediatR after the change is
committed. No other context consumes them yet, so the outbox is not wired.

## Access

The API and pages require the `academic-registry` module entitlement and these workspace permissions:

| Permission | Grants |
| --- | --- |
| `academic-structure.view` | List faculties, departments, programmes, courses and terms; open `/academic/structure` and `/academic/terms` |
| `academic-structure.manage` | Create, edit and archive structure records; create, edit, activate and close terms |
| `course-offerings.view` | List and open offerings; open `/academic/offerings` |
| `course-offerings.manage` | Create offerings, assign and remove lecturers, activate and close offerings |
| `rosters.view` | Read rosters, import history and the CSV template; open `/academic/rosters/{offeringId}` |
| `rosters.import` | Enroll and withdraw students and import roster files |

The `Academic Registrar` role template bundles all six plus IAM's `staff-directory.search` for the lecturer and
head-of-department pickers; the Tenant Administrator template includes it with the other IAM permissions. The default seeded workspace has the module.
Give it to another workspace from Control Panel → Tenants → Manage modules; that workspace's Tenant Administrator then
receives these permissions and can delegate them. See [module rollout](module-rollout.md).

## Roster CSV format

- UTF-8, with or without a byte order mark. Comma separated. RFC 4180 quoting: wrap a value in double quotes to
  include commas or line breaks, and double a quote inside a quoted value (`"Otieno, ""Brian"""`).
- The first non-blank row must be the header `RegistrationNumber,FullName,Email,ProgrammeCode` (case-insensitive).
- `RegistrationNumber` and `FullName` are required. `Email` and `ProgrammeCode` are optional; a programme code must
  match an existing programme.
- At most 5,000 student rows and 2 MB. Blank rows are ignored.
- Download a template from `GET api/v1/academic-registry/roster-template` or the roster screen. A sample lives at
  [academic-registry-roster-sample.csv](academic-registry-roster-sample.csv).

**Import behaviour.** `POST api/v1/academic-registry/offerings/{offeringId}/roster/import` (multipart field `File`)
validates every row first. If any row is rejected (missing or repeated registration number, invalid email, unknown
programme, wrong column count) nothing is written. The report then has `Applied: false`, `ImportId: null`,
`TotalRows`, `Rejected` and `RejectedRows` (line and reason); its change counts (`Created`, `Updated`, `Enrolled`,
`AlreadyEnrolled`) are zero. The screen shows only the rejected count and reasons.
Otherwise, in one transaction and under a per-offering lock, students are matched by normalised registration number
(new ones created, changed names, emails or programmes updated), enrolled or re-enrolled, and a `RosterImport` record
is stored. Re-importing the same file creates no duplicates; it reports the students as already enrolled. A file that
is not UTF-8, lacks the header, exceeds the limits or has broken quoting is refused with a 422 response.

## Dates

Registry lists and date pickers follow the workspace presentation settings (Organization Settings: Regional Format
and Date Format; defaults `en-GB` and `dd MMM yyyy`, both day-first). Pickers use the numeric form of the chosen
format (`dd/MM/yyyy` for `en-GB` and `en-KE`). The host provides this through `IAcademicPresentation`; the
WebAssembly marking area defaults to `en-GB`.
