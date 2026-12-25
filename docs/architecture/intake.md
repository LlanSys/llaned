# Intake

Intake is the sixth bounded context (roadmap Phase 3). It takes completed scripts back in after an exam is sat:
upload them in a batch, match each one to a student, read the answers, and send anything uncertain to a queue a
person works through. Grading (Phase 4) consumes batches that reach `ReadyForGrading`. The approved plan is kept
in [phase-3-intake-plan.md](phase-3-intake-plan.md). Phase 4b adds student submission windows, where students
upload their own scripts before a deadline; see [student-submissions.md](student-submissions.md).

## Model

All records are tenant-scoped, audited and soft deleted (`IntakeEntity`). Intake stores identifiers from other
contexts only (exam, offering, term, student).

| Aggregate | What it holds |
|---|---|
| `IntakeBatch` | Exam, offering and term ids; the scheme version fixed from the published exam at creation; the manifest (paper kind, venue, sitting date, expected script count, uploader); status and revision. `Source` is `StaffUpload` (default) or `StudentSubmission`, a window with `OpensAt`, `DueAt` and `GraceMinutes`. |
| `Script` | One PDF per student: storage key, SHA-256, size, page count; matched student, registration number and match method (`Qr`, `ManualRegNo`, `Resolved`, `Account` for a student's own upload); status; the processing lease (`LeaseId`, `LeaseUntil`, `Attempts`, `NextAttemptAt`); for student uploads `SubmittedByStudentId` and `IsLate`. Children: `ScriptPage` (QR result and review image key), `TranscribedAnswer` (target, text, confidence 0 to 1, extractor, page refs, verified/corrected) and `IntakeException`. |

`Script` is its own aggregate rather than a child of the batch, so processing one script never loads or locks the
whole batch. The batch status is derived from its scripts.

**Batch status:** `Open` (uploads allowed) → `Submitted` (uploads closed) → `Processing` → `ReadyForGrading`
(every active script `Ready`) or `NeedsAttention` (nothing in flight and at least one script waiting on a
person). It moves back to `Processing` when a person resolves or reprocesses a script. A student window that
closes with no uploads is `Closed` and is never graded.

**Script status:** `Uploaded` → `Scanned` → `Matched` → `Extracted` → `Ready`, or `Exception` while an open
exception waits for a person, or `Excluded` once a matching problem (or a failed scan) is dismissed, or
`Superseded` when the same student uploaded again to a window. Excluded and superseded scripts are left out of
batch progress, duplicate checks and grading.

**Exception kinds:** `UnreadableQr`, `QrMismatch`, `UnknownStudent`, `DuplicateStudent`, `NotOnRoster`,
`LowConfidence` (one per uncertain answer), `ExtractionFailed`, `MalwareDetected`. Resolutions: assign a student
(matching problems), accept or correct an answer (low confidence), reprocess, or dismiss. Dismissing a
low-confidence exception keeps the answer as read; dismissing anything else excludes the script.

**Batch checks** are computed on demand: received against expected, students matched to more than one active
script, and roster students (from AcademicRegistry `GetOfferingRosterQuery`) with no script.

**Events** (`ScriptMatchedEvent`, `AnswersTranscribedEvent`, `BatchReadyForGradingEvent`) are published after
commit through MediatR, as in Assessment. Nothing consumes them yet.

## Cross-context reads

All through named MediatR operations; no repository, unit of work or persistence crosses contexts.

- Assessment `GetPublishedExamForIntakeQuery(examId)`: offering, term, status, active scheme version and the
  printed anchors in booklet order (section titles, question numbers and part labels with their stems).
- Assessment `GetPublishedExamsForIntakeQuery`: published exams on the caller's offerings for the batch form, or
  titles by exam id.
- AcademicRegistry `GetStaffOfferingsQuery`: the offerings the caller may take scripts for. The exam picker narrows to
  them before it searches and pages, so other lecturers' exams never crowd theirs out.
- Assessment `IBookletQrSigner.Verify`, an Application contract and a pure function.
- AcademicRegistry `GetOfferingAccessQuery` (row-level access) and `GetOfferingRosterQuery` (roster checks,
  registration number lookups and the student picker).

The background worker lists workspaces with the `intake` module through the platform `IModuleTenantDirectory`
(outside feature folders) and opens a tenant scope per workspace, as Quartz jobs do.

## Access

Permissions: `intake.view`, `intake.upload`, `intake.resolve`, `intake.manage-all`, `intake.windows` (open,
extend and close student windows) (module `intake`). Row rule:
the offering's Lead or Assistant lecturer, or `intake.manage-all`. Batches on other offerings return 404.

Role templates in the `intake` module: **Intake Lecturer** (view, upload, resolve, windows) and **Exams Clerk**
(all five plus course offering and roster views). The existing Lecturer and Exams Officer templates are not extended:
a template is offered only when every permission in it is available, so adding intake keys would hide them from
workspaces without the intake module. Give an exams officer intake rights by also applying Exams Clerk.

## Pipeline

1. **Upload** (`POST api/v1/intake/batches/{id}/scripts`, multipart, `FileUploadPolicy` rate limit, request size
   `MaxFileBytes` + 1 MB). The KYC evidence steps: spool to a private delete-on-close temp file with a size cap,
   check the `%PDF-` signature, SHA-256 and refuse a file already in the batch, count pages (`MaxPages`), save
   the private blob, commit the record, and delete the blob if the commit fails. An optional registration
   number matches the script without its QR codes.
2. **Scan.** The worker leases due scripts (durable lease, retries with backoff up to `MaxAttempts`, then
   `ExtractionFailed`), re-reads the stored bytes, checks size and checksum, and streams them to ClamAV through
   the shared `IFileScanner` (the KYC scanner delegates to the same code). A script is never rendered or read
   until it scans clean. Unsafe or unscannable files raise `MalwareDetected` and stay quarantined; they cannot be
   reprocessed.
3. **Match.** PDFium (through PDFtoImage) rasterises each page, annotations included, which is flattened to greyscale on white; ZXing
   decodes the QR from those raw bytes (header band first, then the whole page) and PdfPig reads any text layer.
   Greyscale PNGs are stored for review. QR rules (`QrConsistencyRules`): every page must carry a QR whose
   signature verifies; all pages must name this workspace, this exam, one scheme version no newer than the
   batch's, and one student; and printed page numbers must run 1..n in scan order. No readable QR at all is
   `UnreadableQr`; anything else is `QrMismatch`. A verified student off the active roster is `NotOnRoster`; a
   student already matched in the batch is `DuplicateStudent`. Plain-paper batches and unknown registration
   numbers raise `UnknownStudent`.
4. **Extract.** `IScriptExtractor` returns one reading per gradable target. `AnswerSegmenter` assigns lines to
   targets by the booklet layout: each answer sits under its printed label and stem up to the next printed label;
   repeated page headers and footers are dropped; ticked boxes give MCQ and true/false answers. A target whose
   label cannot be found gets an empty answer with zero confidence. Answers below `LowConfidenceThreshold` raise
   one `LowConfidence` exception each; the script is ready only when a person accepts or corrects them.

## Extraction providers

`Intake:Extraction:Provider` is parsed once into a typed value:

| Value | Adapter |
|---|---|
| `Auto` (default) | IronOCR when its licence key is set, else Azure Document Intelligence, else AWS Textract when enabled and configured, else PdfText. |
| `PdfText` | PdfPig text layer. No vendor call; full confidence. Also used for any script whose every page has a text layer while `PreferTextLayer` is true. |
| `IronOcr` | IronOCR, locally (no network call). `Mode` is `Handwriting` (the default) or `Printed`. Handwriting mode reads each page twice: a printed pass finds the booklet's labels and stems with their positions, then one handwriting pass over the page keeps only the lines in the strips between them (`AnswerBandPlanner`). IronOCR's handwriting reader alone misses the printed labels, so every answer would come back empty. `Printed` uses the printed pass only. |
| `AzureDocumentIntelligence` | `prebuilt-read` on the original PDF; each line's lowest word confidence. Off unless `Enabled`. |
| `AwsTextract` | Amazon Textract `DetectDocumentText` on each rendered page image (printed and handwritten lines with their confidence), AWS default credential chain. Off unless `Enabled`; `Auto` tries it after Azure. |
| `Fake` | Deterministic answers for tests and CI. |

Azure and Textract calls are recorded in the usage ledger by page, before they are sent. If the ledger cannot be written, the
call is not made and the script is retried
([usage ledger](vendor-billing-plan.md#pull-request-2-usage-ledger)).

CI and the integration tests always use `Fake` with a scanner stand-in; IronOCR and Azure are never called there.

**Packaging.** IronOCR ships its Tesseract natives per operating system in separate packages with the same
managed assembly. `LE.Infrastructure` references `IronOcr.Linux` when it builds on Linux (CI and the deployed
containers) and `IronOcr` (Windows natives) elsewhere. Both packages are large (about 140 MB each) and their
natives are copied into every project that references Infrastructure.

## Cost limits

`Intake:Extraction:MaxPagesPerScript` (default 40) and `MaxPagesPerBatch` (default 20,000) stop extraction with
`ExtractionFailed` when exceeded. Every extraction logs the batch id, the script's pages, the batch total and the
extractor, so vendor usage can be reconciled.

## Configuration and secrets

| Key | Default | Notes |
|---|---|---|
| `IntakeScripts:Provider` | `AzureBlob` (`Local` in Development) | `Local`, `Azurite` or `AzureBlob`. |
| `IntakeScripts:ContainerName` | `intake-scripts` | Private container; refused if public. |
| `IntakeScripts:ConnectionString` / `ContainerUri` | empty | Azurite connection string, or the container URI used with managed identity. |
| `IntakeScripts:LocalRootPath` | `App_Data/intake-scripts` | Local provider only; under the API content root; ignored by git; never served. |
| `IntakeScripts:MaxFileBytes` / `MaxPages` | 50 MB / 40 | Upload limits. |
| `Intake:Processing:Enabled` | `true` | Off in the integration test host, which calls the processor directly. |
| `Intake:Processing:PollSeconds`, `BatchSize`, `LeaseSeconds`, `MaxAttempts` | 10, 5, 600, 5 | Worker. |
| `Intake:Windows:Enabled`, `PollSeconds` | `true`, 60 | Closes student windows after their deadline plus grace. |
| `Intake:Extraction:*` | see above | `LowConfidenceThreshold` 0.6, `RenderDpi` 200. |
| `Intake:Extraction:IronOcr:LicenseKey` | empty | **Secret.** User-secrets locally; Key Vault or app settings when deployed. |
| `Intake:Extraction:AzureDocumentIntelligence:Endpoint`, `Key` | empty | **Secret.** Also set `Enabled` to `true`. |
| `Intake:Extraction:AwsTextract:Enabled`, `Region` | false, `us-east-1` | Credentials from the AWS default chain (IAM role, or `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`). |

The scanner reuses `KycDocumentSafety:Host`/`Port`/`UseTls` (one ClamAV daemon per environment). The booklet QR
key is `AssessmentBooklets:QrSigningKey`; intake verifies with the same key, so it must not change while booklets
are in circulation.

To try IronOCR in the local Docker stack, set the key in the gitignored `ops/local/.env`, then recreate the API container:

```text
APP_INTAKE_IRONOCR_LICENSE_KEY=<your IronSuite key>
# Optional: false sends PDFs that already have text (such as downloaded booklets) to IronOCR too.
APP_INTAKE_PREFER_TEXT_LAYER=true
```

When the API runs outside Docker (`dotnet run`), use user-secrets instead:

```powershell
dotnet user-secrets set "Intake:Extraction:IronOcr:LicenseKey" "<your IronSuite key>" --project src/Backend/Api/LE.Api
```

With `Provider` left at `Auto`, the next API start uses IronOCR for scripts without a text layer.

## API

| Route (`api/v1/intake`) | Permission |
|---|---|
| `GET batches`, `GET batches/{id}`, `GET batches/{id}/exceptions` | view |
| `GET batches/exams`, `POST batches`, `POST batches/{id}/submit`, `POST batches/{id}/scripts`, `DELETE batches/{id}/scripts/{scriptId}` | upload |
| `POST batches/{id}/window/extend`, `POST batches/{id}/window/close` (a student window also needs windows to be opened) | windows |
| `GET scripts/{id}`, `GET scripts/{id}/pages/{n}/image` (`nosniff`) | view |
| `POST scripts/{id}/reprocess`, `POST exceptions/{id}/resolve` | resolve |
| `GET exceptions` | view |

## Screens

`/intake/batches` (list with status filter and one header **New Batch** action, which can open a student window),
`/intake/batches/{id}` (tabs: Scripts with multi-file upload and a status per file, Missing for student windows,
Checks, Exceptions; a window shows its deadline with **Extend** and **Close And Grade Now**), `/intake/scripts/{id}` (page images
beside the student picker or answer editor, transcribed answers with confidence) and `/intake/exceptions` (the
queue across the user's offerings).
