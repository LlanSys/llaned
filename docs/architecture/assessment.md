# Assessment

Assessment is the second product context (roadmap Phase 2). Lecturers set exams on LlanEd: sections and
questions, a stored marking scheme with rubrics, a moderation workflow, and printable per-student booklets
with signed QR codes. Intake (Phase 3) matches scripts to the booklets, and Grading (Phase 4) marks against
the active scheme version. The approved plan is kept in [phase-2-assessment-plan.md](phase-2-assessment-plan.md).

## Where the code lives

| Layer | Location |
|---|---|
| Domain | `src/Backend/Domain/LE.Domain/Features/Assessment/{Common,Exams,Sections,Questions,Schemes,Moderation}` |
| Persistence | `src/Backend/Persistence/LE.Persistence/Features/Assessment` (`AssessmentDBContext`, PostgreSQL context, factory, `InitialAssessment` migration, history table `__EFMigrationsHistory_Assessment`, connection `AssessmentConnection`) |
| Application | `src/Backend/Application/LE.Application/Features/Assessment/{Common,Exams,Booklets}` |
| Booklet rendering | `src/Backend/Infrastructure/LE.Infrastructure/Features/Assessment/Booklets` (QuestPDF + QRCoder, HMAC signer) |
| API | `src/Backend/Api/LE.Api/Features/Assessment` (`api/v1/assessment/exams`, `.../{examId}/booklets`) |
| Contracts | `src/Shared/LE.SharedKernel/Features/Assessment` (DTOs, `AssessmentAccess`, `AssessmentOptions`); validators in `LE.SharedKernel.Validation/Features/Assessment` |
| UI | `src/Frontend/Shared/LE.UI.Rcl/Features/Assessment` (pages and components), host adapter `src/Frontend/Web/LE.UI.Blazor/Features/Assessment` |

Assessment is the fifth DbContext. It is wired the same way as AcademicRegistry: API `Program.cs`, tenant
database readiness, `LocalDatabaseTarget` / `LocalMigrationWorkflow` (its "added after baseline" list),
`setup-local-platform.ps1`, `provision-isolated-stamp.ps1`, both deploy workflows (`efbundle-assessment`),
the integration test factory and the fresh-migration tests.

## Model

`Exam` is the aggregate root. Every record is tenant-scoped, audited and soft deleted.

| Entity | Notes |
|---|---|
| Exam | `CourseOfferingId` and `TermId` (identifiers only), title, kind (`Cat`, `MainExam`, `Supplementary`), instructions, duration, optional date, computed `TotalMarks`, status, `CurrentSchemeVersion` |
| ExamSection | Order, title, instructions, optional `RequiredAnswers` ("answer any N of M") |
| Question | Number label (unique in the exam), order, type, stem, marks, options for choice types |
| QuestionPart | Structured questions only: label, stem, marks, non-structured type, optional parent part. Up to three levels, for example 1(b)(i) |
| QuestionOption | Labelled A, B, C… for MCQ and multi-select questions or parts |
| MarkingScheme | Version 1, 2, …; status `Draft`, `Active` or `Superseded`; reason required for versions after 1 |
| SchemeAnswer | One per gradable target, stored as typed columns: correct options and partial credit, accepted answers and case rule, numeric value with tolerance and unit, essay model answer |
| RubricCriterion | Ordered criteria per target with marks and optional level descriptors |
| ModerationEvent | Append-only log: submitted, approved, changes requested, published, scheme revised, archived |

### Question types

`Mcq` (one correct option), `MultiSelect` (several, optional partial credit), `TrueFalse`, `ShortText`
(accepted answers), `Numeric` (value plus or minus tolerance), `Essay` (model answer plus rubric criteria)
and `Structured` (marked through its leaf parts). A *gradable target* is a non-structured question or a
leaf part; the scheme must cover every target.

### Rules

- Part marks add up to their parent's marks; rubric criteria add up to the target's marks.
- An "answer any N of M" section needs at least N + 1 questions, all carrying the same marks. Its
  available marks are N times the question mark, and the exam total is the sum of section totals.
- Questions, parts, marks and the draft scheme change only while the exam is `Draft` or `ChangesRequested`.
- Publishing needs an `Approved` exam whose scheme covers every target (an essay needs a model answer and at
  least one criterion).
- After publishing, questions and marks are frozen. A scheme fix is a revision: version N + 1 with a
  required reason; version N becomes `Superseded` and stays in the history.

### Workflow

```
Draft ──submit──► InModeration ──approve──► Approved ──publish──► Published ──revise scheme──► Published (vN+1)
  ▲                    │
  └─ request changes ◄─┘   (comment required; ChangesRequested is editable and can be resubmitted)
```

Any status except `Archived` can be archived. Domain events `ExamSubmittedForModeration`, `ExamApproved`,
`ExamChangesRequested`, `ExamPublished` and `MarkingSchemeRevised` are published through MediatR after the
commit. The outbox is deferred until Intake and Grading consume them.

## Access

Permissions (module `assessment`): `exams.view`, `exams.author`, `exams.moderate`, `exams.publish` and
`exams.manage-all`. The module catalogue seeds two role templates: **Lecturer** (view, author, moderate,
publish) and **Exams Officer** (all five, plus offering and roster views).

Assessment is the first context with row-level scoping. Handlers read the user's role on the offering
through the named AcademicRegistry operation `GetOfferingAccessQuery` (never its persistence), and apply
`ExamAccessRules`:

| Capability | Who |
|---|---|
| View | Any lecturer on the offering, or the head of the course's department |
| Author (edit, scheme, submit) | Lead or Assistant lecturer |
| Moderate (approve, request changes) | The offering's Moderator, or the head of department |
| Publish, archive, revise scheme | Lead lecturer |
| Booklets | Lead or Assistant lecturer |

`exams.manage-all` (exams officer) overrides every row rule. The permission is still required: the
endpoint checks it first, then the row rule. Exams the user cannot view return 404 and are left out of
lists; a visible exam the user cannot act on returns 403.

## Booklets

`GET api/v1/assessment/exams/{examId}/booklets` returns one PDF for the offering's active roster;
`.../booklets/students/{studentId}` returns one student's booklet. Booklets are available once the exam is
`Approved` or `Published`. The roster comes from the AcademicRegistry operation `GetOfferingRosterQuery`.

Each booklet has a cover (student, course, exam, instructions) and answer pages with an answer area per
question sized from its type and marks. Every page carries a QR code and page number.

QR payload: `LE1|tenantShort|examId|schemeVersion|studentId|page|signature`. The signature is an HMAC over
the preceding fields, keyed by `AssessmentBooklets:QrSigningKey` (32 or more characters). Set the key per
environment as a secret; `appsettings.json` ships it empty, and an unset key makes booklet requests fail
instead of printing unsigned codes. Development uses a local-only key in `appsettings.Development.json`.

## UI

`/assessment/exams` lists the exams the user can see, filtered by status, with a single page-level
**Add Exam** button. `/assessment/exams/{id}` has tabs (kept alive) for Questions, Marking Scheme,
Moderation and Booklets. The page header holds the one **Add Section** button; questions are added inside
their section. The question editor shows a live total for structured parts, and the scheme editor shows
each target's rubric total. Published schemes are revised with a reason, and the version history is listed
under the scheme. Dates use `PresentationPreferences`.
