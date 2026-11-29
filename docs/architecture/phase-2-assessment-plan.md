# Plan: Phase 2 — Assessment bounded context

> Status: approved plan for roadmap Phase 2, implemented on `feat/phase2-assessment` (2026-11-29), not yet
> merged. Kept verbatim as the reference record of what was planned. Where the build differs,
> [assessment.md](assessment.md) and the [roadmap](llaned-roadmap.md) Phase 2 gate describe what was built:
> scheme coverage is enforced at publish (not at submit), archiving and scheme revision need the Lead (or
> `exams.manage-all`), booklet downloads need `exams.author` plus a Lead/Assistant role, and exams a user
> cannot view return 404 rather than 403.

## Context
Roadmap Phase 2 (`docs/architecture/llaned-roadmap.md`). Lecturers set exams on LlanEd: questions plus a stored marking scheme. Intake (Phase 3) matches scripts to it, Grading (Phase 4) marks against it, and Review (Phase 5) audits it. Phase 1 gave us the teaching structure (offerings, lecturers, rosters).

Decisions made with the user:
- **Question types (a lecturer confirmed all are in use):**
  - Objective: single and multiple-answer MCQ, and true/false.
  - Short answer / exact match, including numeric with a tolerance.
  - Essay / free text with a model answer and rubric criteria.
  - Structured questions with sub-parts such as 1(a), 1(b)(i).
- **"Answer any N of M"** rules are supported now, through sections with compulsory questions and choice counts.
- **Booklets:** a per-student PDF for each offering roster. A QR code (exam, version, student) sits on the cover and every page, with a labelled answer area per question.
- **Workflow:** Draft → Submitted for moderation → approved or returned with comments by the offering's Moderator or HOD → Published by the Lead lecturer or exams officer. Every step is audited.
- **After publishing**, questions and marks are frozen. A scheme or rubric fix creates a **new scheme version** with a required reason, and the full history is kept. Grading (Phase 4) re-grades against it.

## Domain model (tenant-scoped, `BaseEntity`; aggregate root `Exam`)
| Entity | Key fields / rules |
|---|---|
| Exam | CourseOfferingId, TermId (identifiers only), Title, Kind (CAT / MainExam / Supplementary), Instructions, DurationMinutes, ScheduledOn?, TotalMarks (computed), Status (Draft/InModeration/ChangesRequested/Approved/Published/Archived), Revision (concurrency token), CurrentSchemeVersion |
| ExamSection | ExamId, Order, Title, Instructions, ChoiceRule: all compulsory or "answer N of M", MarksPerAnsweredQuestion check |
| Question | SectionId, Number label ("1", "2"), Order, Type (Mcq/MultiSelect/TrueFalse/ShortText/Numeric/Essay/Structured), Stem (plain text + simple formatting), MaxMarks, IsCompulsory (section rules) |
| QuestionPart | QuestionId, ParentPartId? (supports (a)(i)), Label, Stem, MaxMarks, Type (any non-structured type) |
| QuestionOption | QuestionOrPartId, Label (A,B,C…), Text (for MCQ/MultiSelect) |
| MarkingScheme | ExamId, Version (1,2,…), CreatedAt/By, Reason (required for v>1), Status (Draft/Active/Superseded); immutable once Active except by creating a new version |
| SchemeAnswer | SchemeId, target QuestionId/PartId, payload by type: correct option(s) + partial-credit rule; accepted texts (case/whitespace rules); numeric value ± tolerance + unit; essay ModelAnswer |
| RubricCriterion | SchemeId, target Question/Part, Order, Description, MaxMarks, optional level descriptors |
| ModerationEvent | ExamId, Action (Submitted/Approved/ChangesRequested/Published/SchemeRevised), ActorId, Comment, At (append-only audit) |

Invariants live in domain methods:
- Part marks sum to the question's marks, and criteria marks sum to the target's marks.
- A section's choice rule is consistent with its marks.
- Questions, parts and marks can be edited only in Draft or ChangesRequested.
- Publishing requires Approved and an Active scheme that covers every gradable target.
- Revising a scheme creates version N+1 and supersedes N.

Events: `ExamSubmittedForModeration`, `ExamApproved`, `ExamChangesRequested`, `ExamPublished`, `MarkingSchemeRevised`. They go through MediatR after commit, like AcademicRegistry. The outbox is deferred until Intake and Grading consume them.

## Cross-context reads (AcademicRegistry)
Assessment stores `CourseOfferingId` and `TermId` only. It reads through **named AcademicRegistry application operations called via MediatR**, per the rule "Use stable identifiers, published events, or a named application operation" in `feature-folder-convention.md:51`. No repository, unit of work or persistence crosses contexts, which `ContextDependencyTests` enforces.
- `GetOfferingAccessQuery(offeringId, userId)` returns course/term labels and the user's role on the offering (Lead/Assistant/Moderator/none) plus department HOD.
- `GetOfferingRosterQuery(offeringId)` returns active enrolments (student id, registration number, name), used for booklets.

## Authorization (first row-level scoping in LlanEd)
- **Permissions:**
  - `exams.view`, `exams.author`, `exams.moderate`, `exams.publish`
  - `exams.manage-all`, for the exams officer: any offering in the workspace.
  - Seeded through IAM PermissionSeed, the "Lecturer" and "Exams Officer" role templates, and the `assessment` module.
- **Row rules, applied in handlers through `GetOfferingAccessQuery`:**
  - Authoring requires being Lead or Assistant on the offering.
  - Moderating requires being the offering's Moderator, or the HOD of the course's department.
  - Publishing requires being Lead.
  - `exams.manage-all` overrides all three.
  - Lists show only exams the user can access. This follows the WorkTasks "mine" pattern (`WorkTaskService.cs:42`).

## Implementation steps (copy the AcademicRegistry patterns)
1. **Domain** (`LE.Domain/Features/Assessment/{Exams,Sections,Questions,Schemes,Moderation}`): entities, enums, `IAssessmentUnitOfWork`.
2. **Persistence:**
   - `AssessmentDBContext` plus the PostgreSQL context and factory: connection `AssessmentConnection`, history `__EFMigrationsHistory_Assessment`, idempotent generator.
   - Configurations and the initial migration.
   - Scheme answer payloads are stored as typed columns per answer kind, not JSON blobs, so Grading can query them. Repositories are concrete only for loading the exam aggregate.
3. **Fifth-context wiring:** the same checklist as Phase 1 (`docs/architecture/phase-1-academic-registry-plan.md`, step 3):
   - API `Program.cs`, `TenantDatabaseReadiness`, `LocalDatabaseTarget` / `LocalMigrationWorkflow`
   - `setup-local-platform.ps1`, `provision-isolated-stamp.ps1`
   - both deploy workflows, `ops/digitalocean/app.yaml`
   - the test factory, FreshStarter tests and migration guardrails
   - **Generalisation:** change `LocalMigrationWorkflow` from naming AcademicRegistry to a list of "added after baseline" contexts, so future contexts are a one-line change.
4. **AcademicRegistry read operations:** the two queries above, in `LE.Application/Features/AcademicRegistry/Offerings`, with tests.
5. **Application** (`LE.Application/Features/Assessment/...`):
   - Exam CRUD, plus sections, questions and parts (create, update, reorder, delete in Draft).
   - Scheme editing, and the moderation commands: submit, approve, request changes, publish.
   - `ReviseSchemeCommand(reason)` and queries: my exams, exam detail, scheme history, moderation log.
   - FluentValidation, with portable field rules in `LE.SharedKernel.Validation`. A tenant-aware cache group.
6. **Booklet PDF:**
   - Generated in Infrastructure with QuestPDF, already a central package and used via `IPdfReportService`.
   - QR images use QRCoder, already central; Infrastructure only gets a project reference, so no new package. Checked with `check-package-policy.ps1`.
   - QR payload: `LE1|tenantShort|examId|schemeVersion|studentId|page`, signed with an HMAC to prevent forged booklets. The key comes from configuration.
   - Layout: a cover with student, course, exam, instructions and a QR code; per-question answer areas sized from the question type and marks; a QR and page number on every page.
   - Endpoints copy the file pattern in `KycDocumentsController.cs:86`: one booklet for a single student, or a roster bundle as one PDF. Downloads need `exams.author` or `exams.publish` and offering access.
7. **API** (`LE.Api/Features/Assessment/...`): `api/v1/assessment/...`, with `[RequirePermission]` and `[RequireModule("assessment", "/assessment/...")]`.
8. **UI** (`LE.UI.Rcl/Features/Assessment`):
   - **Screens:**
     - My Exams: exams by offering, with a status filter.
     - Exam editor: sections, questions with an editor for each type, structured parts, the choice rule and a live marks total.
     - Marking scheme editor: answers per question, rubric criteria and the essay model answer.
     - Moderation: side-by-side review, then approve or request changes with comments.
     - Publish, plus scheme revision with a reason and the version history.
     - Booklet download.
   - Host adapters in `LE.UI.Blazor`.
   - One Add button per page header, `KeepPanelsAlive` on tabs, and dates through `PresentationPreferences`. This follows the existing UI conventions.
9. **Tests:**
   - **Unit:** invariants (mark sums, choice rules, part trees, status transitions, scheme versioning) and QR payload signing and verification.
   - **Integration:** the full workflow as Lead, Moderator, HOD and exams officer, with 403s for unassigned lecturers. Tenant isolation. Published exams reject question edits. Scheme revision keeps history.
   - **Booklets:** the PDF comes back for a roster with one page set per student, and the QR decodes and verifies. Use QuestPDF's text extraction, or check page count and metadata.
   - **Architecture:** the new context guardrails. `ContextDependencyTests` passes with no new exceptions.
10. **Docs:**
    - New `docs/architecture/assessment.md`: model, workflow, question types, QR format and authorization.
    - Roadmap Phase 2 checklist and gate.
    - Save this approved plan as `docs/architecture/phase-2-assessment-plan.md`, per the user's request, in the first commit.
    - Migration and setup docs updated for five contexts.

## Delivery
Branch `feat/phase2-assessment` from `main`, committed per layer:
1. domain, persistence and wiring
2. AcademicRegistry read operations, application and API
3. booklets
4. UI
5. tests and docs

The implementation agent builds it. Then I review the diff, rerun every suite, migrate the local stack and walk the workflow in the browser, including `/marking`, before opening the PR and merging on green with the user's OK.

## Verification
- Build 0 errors. Architecture, unit and full integration suites pass. `check-package-policy.ps1` passes. `Format-Code -Check` is clean on new files.
- `refresh-local-stack.ps1` applies the Assessment migration, and every context shows 0 pending.
- **Browser check in the local Docker stack.** Using the admin and offering from Phase 1, plus a second local user as Moderator:
  1. Create a CAT with an MCQ, a numeric question, a structured question with parts and an essay with rubric criteria, plus an "answer any 2 of 3" section.
  2. Fill in the scheme, then submit for moderation, request changes, resubmit, approve and publish.
  3. Confirm question editing is locked after publishing.
  4. Revise the scheme with a reason and check the history.
  5. Download roster booklets: 5 students, a QR on every page, and the QR decodes.
- **Regression check:** `/marking` still renders under WebAssembly, and the Academic Registry pages still work.
