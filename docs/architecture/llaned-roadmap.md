# LlanEd Product Architecture And Roadmap

> Status: approved direction, 2026-11-27. This is the product plan for LlanEd. The template-era history in
> [PLAN.md](../../PLAN.md) stays as the record of the platform baseline. `AGENTS.md` remains the canonical
> working contract: where this document and `AGENTS.md` disagree, follow `AGENTS.md` until the matching
> Phase 0 change updates it.

## 1. Product Scope

LlanEd helps lecturers in Kenyan and East African universities, colleges and TVETs set, mark and moderate
assessments.

- Lecturers set exams on the platform. The marking scheme (answers, rubric criteria, model answers) is
  stored with the exam.
- Scripts arrive as typed digital submissions, scanned printed scripts, handwritten scripts or
  multiple-choice/structured sheets.
- Every answer is normalised into text mapped to a question, then graded by one engine:
  deterministic grading for MCQ and exact-match questions, and AI-assisted rubric grading for essays and
  free text.
- A human always decides. AI marks are suggestions with a confidence score; lecturers approve or
  override them, and heads of department or external examiners moderate.
- Lecturers can review and approve marks offline, then sync when they are back online.

## 2. Architecture Baseline

LlanEd keeps the template's architecture. Read `AGENTS.md` and
[feature-folder-convention.md](feature-folder-convention.md) for the rules; this section only orients.

- Modular monolith with Clean Architecture boundaries and vertical slices:
  `Features/{Context}/{Feature}` in every layer.
- Each bounded context owns its domain model, its `I{Context}UnitOfWork`, its PostgreSQL DbContext and its
  migrations. Handlers use the context's Unit of Work, not raw repositories, and call `CompleteAsync(ct)`
  after writes.
- New contexts copy the IAM chain:

| Piece | IAM example |
|---|---|
| Unit of Work contract | `src/Backend/Domain/LE.Domain/Features/IAM/Contracts/IIamUnitOfWork.cs` |
| DbContext | `src/Backend/Persistence/LE.Persistence/Features/IAM/DataContext/IamDBContext.cs` |
| Provider DbContext | `src/Backend/Persistence/LE.Persistence/Features/IAM/DataContext/IamPostgreSqlDBContext.cs` |
| Design-time factory | `src/Backend/Persistence/LE.Persistence/Features/IAM/DataContext/IamPostgreSqlDBContextFactory.cs` |
| Unit of Work | `src/Backend/Persistence/LE.Persistence/Features/IAM/IamUnitOfWork.cs` |
| DI registration | `src/Backend/Persistence/LE.Persistence/Features/IAM/Extensions/IamPersistenceDI.cs` |
| Migrations | `src/Backend/Persistence/LE.Persistence/Features/IAM/Migrations/PostgreSql/` |

- Institutions are tenants. Tenant isolation, soft delete and audit-actor rules from `AGENTS.md` apply to
  every new context.
- Background work (OCR, AI grading) runs as Quartz jobs, which the template already provides.

## 3. Bounded Contexts

| Context | Owns | Emits | Read by |
|---|---|---|---|
| AcademicRegistry | Faculties, departments, courses/units, semesters, student rosters (registration numbers), lecturer and HOD assignments | `RosterImported`, `LecturerAssigned` | Assessment, Intake, Reporting |
| Assessment | Exams, questions, versioned marking schemes and rubrics, printable booklet templates | `ExamPublished`, `MarkingSchemeRevised` | Intake, Grading, Delivery |
| Intake | Upload batches, scripts, page images, script-to-student matching, transcribed answers, exception queue | `ScriptMatched`, `AnswersTranscribed` | Grading |
| Grading | Deterministic scores, AI suggestions, confidence, grading audit records | `AutoGradingCompleted` | Review |
| Review | Lecturer approvals and overrides, HOD and external moderation, offline sync | `ScriptApproved`, `BatchModerated` | Reporting |
| Reporting | Course results, issued marksheets, CAT and exam consolidation, analytics, exports | (nothing) | — |
| Delivery (later) | Timed online sittings, autosave, lockdown, digital submission | `OnlineExamSubmitted` | Grading |

Cross-context rule: a context calls another through its operations, identifiers, projections or events. No
context writes another context's tables. This is the existing template rule, enforced by
`tests/LE.Tests.Architecture/ContextDependencyTests.cs`.

### AcademicRegistry

- Supporting context so Assessment does not become a store for registrar data.
- Roster import from CSV/Excel, keyed by registration number per institution.

### Assessment

- Once an exam is published, its questions, maximum marks and rubrics are immutable. Changes create a
  new scheme version.
- Revising a scheme after grading has started emits `MarkingSchemeRevised`; Grading runs a controlled
  re-grade against the new version and keeps the history.
- Generates printable answer booklets with a QR code (exam, student) and one box per question, so bulk
  scans can be matched and segmented.

### Intake

- **Batch manifest, required before upload** and checked against AcademicRegistry: course/unit, semester,
  exam (which fixes the scheme version), paper type (CAT or main exam), venue, expected script count and
  uploader.
- **Per script:** a single-script upload requires the registration number. Bulk scans rely on the booklet
  QR code, with the handwritten registration number as fallback.
- **Upload checks:** received vs expected count, duplicate registration numbers, roster students with no
  script.
- **Extraction** behind an `IScriptExtractor` interface: PdfPig or IronOCR for PDFs that already contain
  text; a vision model (through Semantic Kernel) or Azure AI Document Intelligence for scanned and
  handwritten pages, including segmentation by question number.
- **Exception queue** for unidentified scripts and low-confidence segmentation. Clerks or lecturers resolve
  them before answers go to Grading.
- Online sittings (Delivery) and Intake emit the same normalised-answer event, so Grading never depends on
  how the student sat the exam.

### Grading

- MCQ, true/false and exact-match questions: pure C# against the stored scheme. No AI cost.
- Essays and free text: a Semantic Kernel prompt function receives the question, model answer, rubric
  criteria and student answer, and returns structured JSON: marks per criterion, a confidence score
  (0.0–1.0) and a justification.
- Every suggestion stores an audit record: prompt version, model, inputs reference and raw output. Students
  appeal; the record must explain the mark.
- Confidence thresholds decide presentation in Review, never the final mark.

### Review

- Side-by-side verification: script image, transcription, suggested marks, justification.
- High-confidence suggestions are pre-filled for one-click approval; low-confidence, off-topic or illegible
  answers are flagged for manual marking.
- HOD and external moderation. A moderated script is locked against ordinary lecturer edits.
- Owns the offline sync endpoint (see section 6).

### Reporting

- Reads final marks from Review through a named query, never Grading's draft scores. It keeps no copy built from
  events, because reopening a batch raises none and a copy could show withdrawn marks.
- Outputs: CAT + main exam consolidation, departmental and senate marksheets, missing-mark flags, grade
  distributions, CSV/Excel exports for institutional ERPs and portals.

## 4. Frontend Profile

LlanEd uses profile B from the reference architecture: Blazor Web plus a Razor Class Library, with a .NET
MAUI Blazor Hybrid host as an option later.

| Project | Role |
|---|---|
| `LE.UI.Rcl` | Feature screens, shared components and layout, and UI client interfaces (`I{Feature}Client`). Platform needs (local storage, sync, file picking) are interfaces supplied by each host through DI. |
| `LE.UI.Blazor` | Web host. Owns render-mode choice, routing setup, API adapters, cookie/BFF authentication. Admin and setup pages stay Interactive Server. |
| `LE.UI.Blazor.Client` | WebAssembly project for the offline marking workspace. PWA manifest and service worker, IndexedDB storage adapter, browser API adapter. |
| `LE.UI.Maui` (optional, later) | Native host for Windows/Android tablets if browser storage limits or device scanning require it. Supplies SQLite storage and native adapters; renders the same RCL screens. |

- The web host is Interactive Server only today (`src/Frontend/Web/LE.UI.Blazor/Program.cs`,
  `Components/App.razor`). Phase 0 adds WebAssembly interactivity next to it.
- Marking pages use Interactive WebAssembly, not Auto: Auto starts on a server circuit, which is lost when
  the device goes offline.
- Shared components never hard-code a render mode. The host assigns it.
- The browser never references Domain, Persistence, Infrastructure or server secrets.

## 5. Contract And Validation Ownership

This is the decision record for where shared code lives.

- **Request/response DTOs stay in `LE.SharedKernel/Features/{Context}/{Feature}/Dtos`.** This is already
  the case (see [ui-to-backend-flow.md](ui-to-backend-flow.md)). The API, the RCL, the WebAssembly client
  and a future MAUI host all compile against the same types.
- **UI client interfaces move to the RCL.** Today they live in the Blazor host under
  `Features/{Context}/{Feature}/Contracts/Interfaces`, for example
  `src/Frontend/Web/LE.UI.Blazor/Features/IAM/Users/Contracts/Interfaces/IIamAdminService.cs`.
  New features put them in `LE.UI.Rcl/Features/{Context}/{Feature}/Services/`; existing features move
  when their screens move into the RCL. Each host implements them.
- **Validation is portable (decided 2026-11-27).** `LE.SharedKernel.Validation` references only
  `LE.SharedKernel`. Its one Domain dependency, the `OtpPurpose` wire enum, moved to
  `LE.SharedKernel/Features/IAM/Users/Enums`. Field rules (required, length, format, ranges) run in the API
  and in the browser. Server-side composition, trusted-context checks and lookups stay in Application;
  invariants stay in Domain.
- `AGENTS.md` (lines on Blazor references and UI contracts), `docs/architecture/ui-to-backend-flow.md` and
  `tests/LE.Tests.Architecture` (`ProjectDependencyTests.cs`, `LayerDependencyTests.cs`) change together
  in Phase 0, so documentation and enforcement never disagree.

## 6. Offline And Sync Design

- OCR, transcription and AI grading run on the server as background jobs after upload or submission.
- The lecturer downloads a review bundle (JSON: transcribed answers, suggested marks, confidence, script
  image references) into IndexedDB through the WebAssembly client.
- Approvals and overrides queue locally and sync when the device is online:
  - each change carries an idempotency key;
  - each question mark carries a row version, and the server rejects stale writes with a conflict
    outcome the lecturer resolves;
  - moderated scripts are read-only offline.
- Phase 5b settles who may take a batch offline, how long it stays (14 days, renewed on sync), and wiping on
  the next connection when access ends; see [phase-5b-offline-marking-plan.md](phase-5b-offline-marking-plan.md).

## 7. Compliance And AI Governance

- Kenya Data Protection Act 2019: decide where student data and script images are processed and stored
  (Azure region, or on-premise models such as Ollama for institutions that require it).
- Before AI suggestions are shown to lecturers, measure agreement against a sample of lecturer-marked
  scripts per question type.
- Keep the grading audit trail for the appeal period the institution requires.
- AI never finalises a mark.

## 8. Phased Roadmap

```
Phase 0  Foundations ─► Phase 1  AcademicRegistry ─► Phase 2  Assessment ─► Phase 3  Intake
                                                                                  │
Phase 6  Reporting ◄─ Phase 5  Review, 5b offline ◄─ Phase 4  Grading ◄─────────────┘
Phase 7  Delivery (online exams), optional MAUI host
```

### Phase 0: Foundations

*Goal: the solution has the frontend profile and contract rules every later phase builds on.*

- [x] Update `AGENTS.md`, `ui-to-backend-flow.md` and `feature-folder-convention.md` for section 5.
- [x] Update `ProjectDependencyTests.cs` and `LayerDependencyTests.cs` for the RCL and Client projects.
- [x] Create `LE.UI.Rcl` and `LE.UI.Blazor.Client`; register them in `LlanEd.slnx` under `/src/Frontend/`.
- [x] Add Interactive WebAssembly to the host next to Interactive Server; register the RCL assembly for routing.
  `App.razor` renders the WebAssembly router (`LE.UI.Blazor.Client/MarkingRoutes.razor`) for `/marking` and
  the existing Interactive Server router everywhere else, because interactivity cannot switch modes inside
  one component tree.
- [x] Add a PWA manifest and service worker skeleton (`LE.UI.Blazor.Client/wwwroot`: `marking.webmanifest`,
  `marking-sw.js`, `marking-pwa.js`, icons). The worker passes requests to the network; caching is Phase 5.
- [x] Decide and create the portable validation location (section 5).
- [x] Confirm the Docker image build and the local refresh still work with the new projects.

*Gate (2026-11-27):* the solution builds; architecture (70), unit (302) and integration (104, 1 skipped)
tests pass; `/marking` renders the RCL page under Interactive WebAssembly in the Docker stack, and the
existing app still renders under Interactive Server. The marking service worker registers in a desktop
browser (confirmed in Chrome/Edge; the in-app test browser does not allow service workers). Carried into
Phase 1: render a shared RCL screen inside the Interactive Server area (the first AcademicRegistry screen).

### Phase 1: AcademicRegistry

*Goal: the first complete vertical slice, used as the pattern for every later context.*

- [x] Domain model, `IAcademicRegistryUnitOfWork`, PostgreSQL DbContext, design-time factory, initial migration.
- [x] Application commands/queries, validators, API endpoints with permissions.
- [x] SharedKernel DTOs; RCL screens and client interface; host adapter.
- [x] Roster import (CSV only; Excel deferred) with validation and an import report.
- [x] Architecture, unit and integration tests, including tenant isolation.

The model, rules and CSV format are in [academic-registry.md](academic-registry.md). The approved
implementation plan is kept for reference in [phase-1-academic-registry-plan.md](phase-1-academic-registry-plan.md).

*Gate (2026-11-27):* architecture (72), unit (330) and integration (114, 1 skipped) tests pass. In the local
Docker stack, a signed-in workspace admin created a faculty, department (with a head of department chosen
from the user search), programme, course (code normalised to `CSC 301`), an active term and an offering
with a lead lecturer. Activating without a lead was refused. A roster import with an unknown programme was
rejected as a whole with per-line reasons. After adding the programme it imported 5 students. Re-importing
the same file created nothing (5 already enrolled). The screens render from `LE.UI.Rcl` under Interactive
Server, and `/marking` still renders under WebAssembly. The Phase 0 carry-over item is closed.

Follow-ups found during verification, all closed:
- Rejected imports no longer show would-be change counts (PR 6).
- Registry dates follow the workspace's regional and date formats, day-first by default (PR 6).
- The offering Group field starts empty; a blank group means `A` (PR 6).
- Clicks made while the app starts are held until the page is ready (PR 7).
- Lecturer and head-of-department pickers use the narrower `staff-directory.search`, which the Academic Registrar
  template includes, instead of `users.view` (PR 6).
- Assigning a lecturer or choosing a new head of department checks that the person is active staff in the workspace.

### Phase 2: Assessment

- [x] Exams, questions, marking schemes and rubrics with versioning.
- [x] Publish rule and immutability; `MarkingSchemeRevised`.
- [x] Printable booklets with QR codes.

The model, workflow, access rules and QR format are in [assessment.md](assessment.md). The approved
implementation plan is kept for reference in [phase-2-assessment-plan.md](phase-2-assessment-plan.md).

*Gate (2026-11-29, automated part):* architecture (74), unit (345) and integration (122, 1 skipped) tests
pass; package policy and format checks are clean. Still open before merge: the local Docker stack refresh
with the Assessment migration, and the browser walkthrough in the plan (moderator user, revision, roster
booklets with QR decode, `/marking` regression).

### Phase 3: Intake

- [x] Batch manifest and upload checks.
- [x] Script storage, QR matching, exception queue.
- [x] `IScriptExtractor` with a text-PDF adapter and one handwriting adapter.

The model, pipeline, QR rules, providers, cost limits and secrets are in [intake.md](intake.md). The approved
implementation plan is kept for reference in [phase-3-intake-plan.md](phase-3-intake-plan.md). The OCR decision
is resolved: IronOCR (handwriting reader) is the handwriting adapter now, Azure AI Document Intelligence
(`prebuilt-read`) is implemented and off until enabled, and PdfPig reads text-layer PDFs.

*Gate (2026-11-29, automated part):* architecture, unit and integration tests pass; package policy and format
checks are clean. Still open before merge: the local Docker stack refresh with `InitialIntake`, the browser
walkthrough in the plan, and a manual IronOCR smoke check against the sandbox licence.

### Phase 4: Grading

- [x] Deterministic grading.
- [x] Rubric grading from page images with structured output, confidence and audit records.
- [x] Re-grade on scheme revision.

Built as planned in [phase-4-grading-plan.md](phase-4-grading-plan.md), with the model, providers, cost guard and
secrets in [grading.md](grading.md). Scripts are graded from their page images by a vision model through the
official Anthropic C# SDK (Anthropic API, Bedrock Mantle, Foundry) or Amazon Nova on Bedrock, not through Semantic
Kernel; objective questions are scored in C# and the model only reads them. AWS Textract joins Intake as an extra
reader.

*Gate (2026-12-01, automated part):* architecture, unit (Windows and Linux) and integration tests pass; package
policy and format checks are clean. Still open before merge: the local Docker stack refresh with `InitialGrading`
and the GradingModule migrations, the browser walkthrough with the Fake model, and the live provider checks in the
plan (AWS first).

### Phase 4b: Student Submissions

- [x] Student sign-in by registration number and an emailed one-time code, with an automatic student account.
- [x] Submission windows on intake batches (opens, due, grace), student uploads that replace earlier ones, late
  flags, and closing by a background worker or by the lecturer, which starts grading.
- [x] Student pages (my exams, booklet download, upload, receipt) and the lecturer window controls.

Planned in [phase-4b-student-submissions-plan.md](phase-4b-student-submissions-plan.md); what was built is in
[student-submissions.md](student-submissions.md). Students are lightweight IAM accounts (`AccountKind.Student`)
tied to a roster record; they hold only `submissions.submit` and see no staff page.

### Phase 5: Review

The approved plan is in [phase-5-review-plan.md](phase-5-review-plan.md).

- [x] Review workspace, moderation and releasing marks to students.

Built as described in [review.md](review.md); walked through in the browser as lecturer, moderator and student on
2026-12-08.

### Phase 5b: Offline Marking

The approved plan is in [phase-5b-offline-marking-plan.md](phase-5b-offline-marking-plan.md).

- [x] Server: offline copies, device sign-in, bundle download, sync, expiry and wipe.
- [x] Browser: encrypted storage with a PIN, offline screens, queued sync and conflict handling.

### Phase 5c: Second Marking

The approved plan is in [phase-5c-second-marking-plan.md](phase-5c-second-marking-plan.md); what was built is in
[review.md](review.md#second-marking).

- [x] Optional blind second marking per exam, with averages, agreement and a third marker, before moderation.

### Phase 6: Reporting

The approved plan is in [phase-6-reporting-plan.md](phase-6-reporting-plan.md); what was built is in
[reporting.md](reporting.md).

- [x] CAT + exam results, marksheets, and PDF, Excel and CSV files.
- [x] Iron tools as options ([document-providers.md](document-providers.md)).
- [x] Consolidated marksheets, transcripts, grade distributions and ZIP downloads.

### Phase 7: Delivery And Native Host

- [ ] Online sittings with autosave and submission.
- [ ] Optional `LE.UI.Maui` host.

### Vendor Billing And Automatic Suspension

How LlanSys charges institutions, planned in [vendor-billing-plan.md](vendor-billing-plan.md) as seven pull requests.

- [x] Payments module off by default.
- [x] Usage ledger: the cost of every paid AI and OCR call, and scripts counted for billing.
- [x] Prices and calculation: billing accounts, price plans, the calculation engine and the margin report.
- [x] Invoices: drafts, approval, numbered PDFs, email and credit notes.
- [x] Payments received: part payments, withheld tax, credit, reversals and statements.
- [ ] Reminders and suspension, automatic matching.

## 9. Open Decisions

| Decision | Needed by |
|---|---|
| OCR/handwriting provider and per-page cost limits | Phase 3 (resolved: IronOCR now, Azure Document Intelligence ready; see intake.md) |
| AI model provider and data region | Phase 4 (built behind settings: Bedrock Claude, Bedrock Nova, Foundry Claude, Anthropic API; chosen with tools/LE.GradingEval on real marked scripts; no Claude option processes data in Africa, see grading.md) |
| Offline roles, retention and wipe policy | Phase 5b (resolved: Lead and Assistant lecturers, 14 days renewed on sync, wipe at next connection; see phase-5b-offline-marking-plan.md) |
| Moderation workflow detail (sampling, second marking) | Phase 5 (resolved: a banded 10% sample, at least 5 scripts; optional second marking in Phase 5c, see phase-5c-second-marking-plan.md) |
| ERP export formats per institution | Phase 6 (a general CSV for now; institution layouts wait for a real sample) |
