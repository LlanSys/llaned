# Plan: Phase 3 — Intake bounded context

> Status: approved plan for roadmap Phase 3, implemented on `feat/phase3-intake` (2026-11-29), not yet
> merged. Kept verbatim as the reference record of what was planned. Where the build differs,
> [intake.md](intake.md) and the [roadmap](llaned-roadmap.md) Phase 3 gate describe what was built.

## Context
This is roadmap Phase 3 (`docs/architecture/llaned-roadmap.md` §Intake). Phase 2 publishes exams and prints per-student booklets, each with an HMAC-signed QR code on every page (`HmacBookletQrSigner`, format `LE1|tenant|exam|schemeVersion|student|page|sig`). Phase 3 takes the completed scripts back in:
1. upload them in a batch;
2. match each one to a student;
3. extract the answers;
4. send failures to a queue a person can work through.

Grading (Phase 4) consumes the result.

**Decisions made with the user:**
- **Scan format:** one PDF per student script. No splitting of multi-script PDFs and no phone-photo support for now.
- **Extraction providers:**
  - **IronOCR** first, through the user's IronSuite sandbox licence.
  - **Azure AI Document Intelligence** also gets an adapter. It stays switched off until the user's Azure subscription is active again.
  - Text-layer PDFs (typed scripts) are read with PdfPig, which costs nothing.
- **Exception queue:** resolved by anyone with intake rights on the offering, meaning the Lead or Assistant lecturer, or an exams clerk with workspace-wide intake.

**Carried over from the Phase 2 walkthrough:**
- Prove the booklet QR codes decode from a real rendered PDF.
- Give short-answer questions an answer space that grows with marks.

## 0. Phase 2 follow-ups (first commit)
- **Answer space:** in `GetExamBookletHandler.AnswerLines`, ShortText and Numeric questions currently get a fixed 2 lines. Change ShortText to `clamp(ceil(marks), 2, 8)` lines. Numeric stays at 2 lines.
- **QR decode test:** a test that renders a booklet with `QuestPdfBookletRenderer`, rasterises the pages and decodes each QR. It then checks that the result passes `HmacBookletQrSigner.Verify` and carries the right student and page. This uses the same rasterise-and-decode code that Intake uses (step 4), so it lands with that code.

## 1. Domain (`LE.Domain/Features/Intake`, tenant-scoped `BaseEntity`)
| Entity | Key fields and rules |
|---|---|
| IntakeBatch (aggregate root) | Ids only: ExamId, CourseOfferingId, TermId, SchemeVersion (fixed at creation, from the published exam). Manifest: PaperKind, Venue, SittingDate, ExpectedScriptCount, UploadedBy. Status: Open → Submitted (uploads closed) → Processing → ReadyForGrading / NeedsAttention. Revision. |
| Script | BatchId, StudentId?, RegistrationNumber?, MatchMethod (Qr / ManualRegNo / Resolved). SourceFile: storage key, SHA-256, size, page count. Status: Uploaded → Scanned → Matched → Extracted → Ready, or Exception. Processing lease fields: LeaseId, LeaseUntil, Attempts, NextAttemptAt. |
| ScriptPage | ScriptId, PageNumber, QrPayloadVerified (bool), QrStudentId?, QrPage?, ImageKey? (rendered PNG used for review) |
| TranscribedAnswer | ScriptId, QuestionId or PartId target, Text, Confidence (0–1), Extractor name, PageRefs |
| IntakeException | ScriptId, Kind, Detail, Status (Open/Resolved/Dismissed), ResolvedBy/At, Resolution note |

`IntakeException.Kind` is one of: UnreadableQr, QrMismatch (wrong exam, tenant or student across pages), UnknownStudent, DuplicateStudent, NotOnRoster, LowConfidence, ExtractionFailed, MalwareDetected.

**Batch-level checks.** These are computed on demand, not stored:
- received vs expected script count
- duplicate students
- roster students with no script, from AcademicRegistry `GetOfferingRosterQuery`

**Events:** `ScriptMatched`, `AnswersTranscribed`, `BatchReadyForGrading`. They are dispatched after commit, like Assessment.

## 2. Persistence and sixth-context wiring
- `IntakeDBContext` plus its PostgreSQL context: connection `IntakeConnection`, history table `__EFMigrationsHistory_Intake`, migration `InitialIntake`.
- Wire it everywhere Assessment is wired:
  - `Program.cs`
  - `TenantDatabaseReadiness`
  - `LocalDatabaseTarget`, and add it to the `LocalMigrationWorkflow.ContextsAddedAfterBaseline` list
  - `setup-local-platform.ps1` and `provision-isolated-stamp.ps1`
  - `deploy-azure.yml` and `non-azure-deploy.yml`
  - `ops/digitalocean/app.yaml`
  - the test factory `RewireDbContext` and `CreateTablesAsync`
  - `FreshStarterMigrationTests`
  - the `PersistenceLayerTests` lists
- Don't map read-only collection properties: the Phase 2 bug came from EF treating ordered collection properties as extra relationships. Add `Ignore()` for each one, and a regression test that reloads a saved batch and keeps working with it.

## 3. Cross-context reads (named operations over MediatR, no shared persistence)
- **Assessment:**
  - Add `GetPublishedExamForIntakeQuery(examId)`, which returns offering and term, the active scheme version, and the gradable targets (question/part ids, labels and types) used for segmentation.
  - Reuse `IBookletQrSigner.Verify` through an Application contract. It is a pure function, so there is no cross-context data access.
- **AcademicRegistry:**
  - Reuse `GetOfferingAccessQuery` for row-level authorisation.
  - Reuse `GetOfferingRosterQuery` for roster checks and lookups by registration number.

## 4. Storage, safety scanning and page reading (Infrastructure)
- **Storage.**
  - Add a generic `IObjectStorage` with `SaveAsync`, `OpenAsync` and `DeleteAsync`, modelled on `IKycDocumentStorage`.
  - Providers: Local (following the `ProfilePictureStorage` Local provider), Azurite and AzureBlob.
  - Config section `IntakeScripts`: `Provider`, `ContainerName`, `MaxFileBytes` (default 50 MB), `MaxPages` (default 40).
  - KYC keeps its own storage untouched, to avoid scope creep.
- **Upload pipeline:** copy the steps in `KycEvidenceService.UploadAsync`:
  1. copy to a temp file with a size cap;
  2. check the file's first bytes are a PDF;
  3. hash it with SHA-256 and reject the upload if the same file is already in the batch;
  4. save the blob;
  5. commit the database record, or delete the blob if the commit fails.
- **Malware scanning:** a generic `IFileScanner` with a ClamAV implementation, extracted from `ClamAvKycDocumentScanner` (the KYC scanner then delegates to it). A script stays unprocessed until it scans clean.
- **PDF reading and QR decoding** (new packages, all on nuget.org with permissive licences):
  - `Docnet.Core` (PDFium, MIT) rasterises pages and ships native Linux and Windows binaries.
  - `ZXing.Net` (Apache-2.0) decodes QR codes.
  - `UglyToad.PdfPig` (Apache-2.0) reads text-layer PDFs.
- **QR matching:**
  - Decode the QR on every page and verify it with `IBookletQrSigner`.
  - Every page must agree on tenant, exam, scheme version and student, and the page numbers must run 1..n with no gaps.
  - Otherwise raise an exception: QrMismatch, or UnreadableQr when no page decodes.
  - The handwritten registration number is a later fallback (an OCR read of the cover box). In this phase an unreadable QR goes to the exception queue, where a person picks the student.
  - Single-script upload with a registration number skips QR matching. This follows the roadmap's per-script rule.

## 5. Extraction (`IScriptExtractor`)
- `IScriptExtractor.ExtractAsync(scriptPages, targets)` returns per-target text, a confidence score and page references.
  - Segmentation uses the booklet layout: answers sit under printed question labels ("1", "1(a)"). The extractor finds the label anchors and assigns the text between them.
- **Adapters**, chosen by `Intake:Extraction:Provider`:
  - `PdfTextExtractor` (PdfPig) is used automatically when the PDF has a text layer.
  - `IronOcrExtractor` (IronOCR package, licence key from configuration or user-secrets, never committed). This is the default handwriting adapter.
  - `AzureDocumentIntelligenceExtractor` (`Azure.AI.DocumentIntelligence`, prebuilt-read model, endpoint and key from configuration). Off by default.
  - `FakeExtractor` for tests and CI, so no vendor calls run there.
- **Cost guard:** `Intake:Extraction:MaxPagesPerScript` and a per-batch page limit. The page count is logged per batch so costs can be checked.
- Any answer below `LowConfidenceThreshold` (default 0.6) raises a LowConfidence exception. The script is not ready until a person accepts or corrects that answer.

## 6. Background processing
- An `IntakeProcessingWorker` (`BackgroundService` with a `PeriodicTimer`) copies the `KycDocumentSafetyWorker` lease pattern:
  - It leases scripts that are due.
  - It runs each script through scan, then match, then extract.
  - Failures are retried with backoff up to `MaxAttempts`, then an ExtractionFailed exception is raised.
- Quartz is not used: the repo has no recurring Quartz jobs, while the workers already have a proven lease-and-retry pattern.
- Config: `Intake:Processing:Enabled`, plus poll interval and batch size. Enabled in the local Docker stack, off in the integration factory, where tests call the processor directly.

## 7. Application and API
- **Commands:**
  - CreateBatch, which validates the manifest against the published exam and the offering;
  - UploadScript (multipart, with an optional RegistrationNumber), DeleteScript (only while the batch is Open), SubmitBatch;
  - ResolveException (assign a student, accept or correct an answer, or dismiss), ReprocessScript.
- **Queries:**
  - my batches, and batch detail with checks;
  - script detail (pages, matching, answers);
  - the exception queue (per batch, and across "my offerings");
  - a page image stream for review.
- **Routes** under `api/v1/intake/...`, with `[RequirePermission]` and `[RequireModule("intake", ...)]`:
  - an upload rate-limit policy (`FileUploadPolicy`);
  - a request size limit of `MaxFileBytes` plus headroom;
  - downloads use `nosniff`, as in `KycDocumentsController`.
- **Permissions:** `intake.view`, `intake.upload`, `intake.resolve`, `intake.manage-all` (for the exams clerk).
  - Role templates: "Lecturer" gets view, upload and resolve; "Exams Officer" and a new "Exams Clerk" get manage-all.
  - Module `intake`.
  - Row rules: the Lead or Assistant on the offering, or `intake.manage-all`. Exams a user cannot view return 404, matching Assessment.

## 8. UI (`LE.UI.Rcl/Features/Intake` with host adapters in `LE.UI.Blazor`)
- **Intake batches list:** status filter, plus one header "New Batch" button that opens the manifest form with exam selection.
- **Batch page**, with `MudTabs KeepPanelsAlive`:
  - **Scripts:** multi-file upload with per-file progress and a status chip per script.
  - **Checks:** expected vs received, missing roster students, duplicates.
  - **Exceptions:** the queue for this batch.
- **Exception resolver:** the page image beside a student picker (roster search) or an answer editor, with Accept / Correct / Dismiss.
- **Script viewer:** page images, the matched student and the transcribed answers per question, with confidence shown.
- Dates go through `PresentationPreferences`. Register pages, menus and access floors the same way Assessment did.

## 9. Tests
- **Unit:**
  - batch and script state transitions;
  - the QR consistency rules (mixed students, wrong exam, gaps, forged signature);
  - answer-line sizing;
  - extractor segmentation on synthetic text.
- **Booklet round-trip (integration):** render a roster's booklets, split the PDF into one file per student, upload them, and run the processor with `FakeExtractor` for handwriting. Every script should match its student.
- **Integration:**
  - the manifest is rejected for an unpublished exam;
  - duplicate uploads are rejected;
  - an unassigned lecturer gets 403 or 404;
  - tenant isolation;
  - a script that fails the malware scan stays quarantined (scanner fake);
  - resolving an exception moves the script to Ready, and the batch reaches ReadyForGrading.
- **Architecture:** the new context guardrails, with no new `ContextDependencyTests` exceptions.
- **Adapters:** IronOCR and Azure are not called in CI. A manual smoke check runs IronOCR locally against the user's sandbox licence.

## 10. Docs
- New `docs/architecture/intake.md`: model, pipeline, QR rules, providers, cost limits, config and secrets.
- Tick the roadmap Phase 3 checklist and resolve the open decision "OCR/handwriting provider" (IronOCR now, Azure Document Intelligence ready).
- Save this plan as `docs/architecture/phase-3-intake-plan.md` in the first commit.
- Setup and migration docs updated for six contexts. Document the secrets: `Intake:Extraction:IronOcr:LicenseKey` and `Intake:Extraction:AzureDocumentIntelligence:{Endpoint,Key}`.

## Delivery
Branch `feat/phase3-intake` from `main`. Commits:
1. Phase 2 follow-ups, plus the domain, persistence and wiring;
2. storage, scanning, QR matching and the worker;
3. extractors;
4. application and API;
5. UI;
6. tests and docs.

An implementation agent builds it. I then review the diff, rerun every suite, migrate the local stack and walk the flow in the browser before opening the PR, and merge on green only with the user's OK.

## Verification
- `dotnet build` has 0 errors. The architecture, unit and full integration suites pass, as do `check-package-policy.ps1` and `Format-Code -Check`.
- `refresh-local-stack.ps1` applies `InitialIntake` and every context shows 0 pending migrations.
- **Browser walkthrough** on the local stack, using the published CAT 1 exam from Phase 2:
  1. generate booklets;
  2. split them into 5 PDFs;
  3. create a batch with expected = 6, and upload the 5 PDFs;
  4. check that 5 scripts match by QR and that the Checks tab shows one script missing;
  5. upload a deliberately tampered or unreadable PDF, see the exception, and resolve it by picking the student;
  6. with the IronOCR licence key in user-secrets, run one handwritten (or printed-and-scanned) script and check the transcribed answer and its confidence.
- **Regression:** Assessment pages, `/marking` (WebAssembly) and the Academic Registry pages still work.
