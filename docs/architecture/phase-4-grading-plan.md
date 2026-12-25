# Plan: Phase 4 — Grading bounded context

> Status: approved plan for roadmap Phase 4, implemented on `feat/phase4-grading` (2026-12-01), not yet
> merged. Kept verbatim as the reference record of what was planned. Where the build differs,
> [grading.md](grading.md) and the [roadmap](llaned-roadmap.md) Phase 4 gate describe what was built.

## Context
This is roadmap Phase 4 (`docs/architecture/llaned-roadmap.md` §Grading). Phase 3 delivers matched scripts: page images, transcribed text, and a batch in `ReadyForGrading`. Phase 4 marks every script against the exam's marking scheme.

Decisions made with the user:
- **Grading model:** grade from the page images with a vision model, because OCR text can't carry a diagram (boxes, arrows, layout). On a real pen-written test, IronOCR's handwriting reading was too poor to grade from. OCR stays as an optional reader.
- **Providers, all built behind settings:**
  - Claude through the Anthropic API.
  - Claude on Amazon Bedrock.
  - Amazon Nova on Bedrock.
  - Claude on Microsoft Foundry.
  - A Fake provider for tests and CI.
- **Readers:** add AWS Textract as an extra Intake reader. Azure Document Intelligence already exists.
- **Verification order:** AWS first (the user's trial: $100 credit, Free plan, never auto-charged), then Azure, then the Anthropic API once the user has set up the organisation.
- **Data residency:** no Claude option processes data in Africa (Bedrock Cape Town uses global inference only; Foundry Claude runs in East US 2 or Sweden Central). This is documented for the universities' data protection reviews. Storage stays in the deployment's region.

Save this approved plan as `docs/architecture/phase-4-grading-plan.md` in the first commit.

## 1. How a script is graded
1. **Trigger:** a `BatchReadyForGradingEvent` handler creates a `GradingRun` for the batch. A lecturer can also start one manually (re-grade).
2. **Inputs per script:**
   - **Page images:** the existing `ScriptPage.ImageKey` PNGs. When a key is missing, re-render the page from the original PDF with `ScriptPdfReader`. Each image is downscaled so its long edge is at most `Grading:MaxImageEdge` (default 2000 px).
   - **Scheme:** questions and parts with their labels, stems, types, max marks, scheme answers and rubric criteria. It comes from the batch's own `SchemeVersion`, not the current one.
3. **One vision call per script, structured output.** For each gradable target the model returns:
   - what it read: the transcription, and the chosen option(s) for objective questions;
   - a flag for whether the answer contains a diagram, and the page references;
   - a score and a one-line reason per rubric criterion;
   - an overall confidence.

   One call per script, rather than per question, lets the model follow answers across pages and see diagrams in context.
4. **Scoring is split:**
   - **Objective questions** (MCQ, multi-select, true/false, short exact text, numeric) are scored in **C#** against the scheme: partial credit, case rules, numeric tolerance. The model only reads the answer, so the arithmetic stays deterministic and auditable.
   - **Essay and structured questions:** the model scores each rubric criterion. C# clamps each score to the criterion's max and sums the scores.
   - **Typed scripts** (PdfText reader at confidence 1.0) can have objective questions scored from the transcription with no model call. This is configurable with `Grading:SkipModelForTypedObjective`.
5. **Review flags:** an answer is marked `NeedsReview` if any of these holds:
   - its confidence is below `Grading:ReviewThreshold` (default 0.7);
   - it contains a diagram and `Grading:ReviewDiagrams` is set (default true);
   - the model reports an unreadable or missing answer;
   - the model call refused or failed.

   Review itself (accept or override) is Phase 5. Phase 4 shows the flags.
6. **Audit, per script grade:** provider, model ID, prompt version (a hash of the prompt template), scheme version, request ID, input and output tokens, estimated cost, duration, and the time it was graded. The model's raw JSON is stored compressed for audit. Page images are referenced by key, not copied.

## 2. Domain (`LE.Domain/Features/Grading`, tenant-scoped)
| Entity | Key fields and rules |
|---|---|
| GradingRun (aggregate) | BatchId, ExamId, OfferingId, SchemeVersion, Trigger (BatchReady / Manual / SchemeRevised), Provider, Model, Status (Queued, Running, Completed, CompletedWithReview, Failed, Cancelled), counts, EstimatedCost, timestamps |
| ScriptGrade (aggregate) | RunId, ScriptId, StudentId, Status (Pending, Graded, NeedsReview, Failed), TotalMarks, MaxMarks, IsCurrent (only one current grade per script and scheme version; older ones are kept as history), lease fields, Attempts, audit fields |
| AnswerGrade | ScriptGradeId, QuestionId, PartId?, Label, Method (Deterministic / Model), Reading, ChosenOptions, Score, MaxMarks, Confidence, HasDiagram, PageRefs, NeedsReview, ReviewReason |
| CriterionScore | AnswerGradeId, CriterionId, Score, MaxMarks, Reason |

**Events:** `ScriptGraded`, `GradingRunCompleted`.

**Re-grading on scheme revision:** when a `MarkingSchemeRevised` handler sees completed runs for that exam, it queues a `SchemeRevised` run on the new version. Earlier grades stay as history (`IsCurrent=false`).

## 3. Cross-context reads (named MediatR queries, no shared persistence)
- **Assessment:** new `GetMarkingSchemeForGradingQuery(examId, schemeVersion)`. It is a system query that bypasses row-level checks, for the worker only. It returns the targets with MaxMarks (from `Exam.GradableTargets()`), the scheme answers and the rubric criteria. It reuses the DTOs in `LE.SharedKernel/Features/Assessment/Schemes/Dtos`.
- **Intake:** new `GetScriptsForGradingQuery(batchId)`, which returns Ready scripts with student, page keys and transcribed answers. It also exposes image loading through `IIntakeScriptStorage`, behind a narrow Application contract (`IGradingPageSource`).
- **AcademicRegistry:** reuse `GetOfferingAccessQuery` for row-level access.

## 4. Model providers (`IGradingModel`, Infrastructure)
| Provider | Package | Client |
|---|---|---|
| `AnthropicApi` | `Anthropic` | `AnthropicClient`. Key from config. Optionally Message Batches (half price) for large runs, via `Grading:AnthropicApi:UseBatches`. |
| `BedrockClaude` | `Anthropic.Bedrock` | `AnthropicBedrockMantleClient`. Region from config. Uses the AWS default credential chain. Model ID has the `anthropic.` prefix. |
| `BedrockNova` | `AWSSDK.BedrockRuntime` | The Converse API with image blocks and a JSON tool schema for structured output. Same AWS credential chain. |
| `FoundryClaude` | `Anthropic.Foundry` | `AnthropicFoundryClient`. Resource and key from config. |
| `Fake` | — | Deterministic output, used by tests and CI. |

- **Selection:**
  - `Grading:Provider` and `Grading:Model` choose the provider and model, with per-provider defaults.
  - Each provider has its own `Enabled` flag and credentials section.
  - `Grading:Provider=Auto` picks the first one that is enabled and configured, in the order Bedrock Claude, Bedrock Nova, Foundry, Anthropic API.
- **Same prompt and schema for every provider.** The prompt template is versioned in code. Structured output uses `output_config.format`, a JSON schema, for Claude, and a tool schema for Nova. Every response is validated in C# before it is used.
- **Model defaults:**
  - Claude: `claude-opus-5-5`, with `effort` set explicitly. Claude Sonnet 5.5 is an option to compare on the evaluation set.
  - Nova: the current Nova multimodal model ID, which the implementation agent verifies from AWS docs.
  - Bedrock model IDs and regions are verified against AWS's model-availability page.
- **Refusals and errors:**
  - A `refusal` stop reason, or invalid JSON after one retry, marks the script grade `NeedsReview` with the reason.
  - Rate limits and 5xx errors use the worker's backoff.
  - Credentials or access errors (for example `AccessDenied` on a Free-plan Bedrock account) fail fast with a clear message and don't retry.
- **Cost guard:**
  - `Grading:PricePerMTok` per model, used for estimates. (Since replaced by the platform's `ProviderPrices` rows.)
  - `Grading:MaxRunCostUsd` and `Grading:MonthlyBudgetUsd` per tenant: a hard stop that pauses the run with a clear status before it goes over. This sits on top of the AWS Free plan's no-charge protection.
  - Tokens and cost are logged per run.

## 5. Readers (Intake)
- **`TextractExtractor`** (`AWSSDK.Textract`, `AnalyzeDocument` / `DetectDocumentText`, line confidences) is added to `ScriptExtractorRouter` as provider `AwsTextract`, configured under `Intake:Extraction:AwsTextract`.
- Azure Document Intelligence and IronOCR stay as they are.

## 6. Background processing
- **`GradingWorker` + `ScriptGradingProcessor`:** copy the `IntakeProcessingWorker` / `IntakeScriptProcessor` pattern exactly:
  - per-tenant scopes through `IModuleTenantDirectory`;
  - leases saved before the slow call;
  - exponential backoff with `MaxAttempts`;
  - concurrency-safe.
- **Config:** `Grading:Processing:{Enabled, PollSeconds, BatchSize, LeaseSeconds, MaxAttempts, MaxParallelCalls}`.
- **Environments:**
  - Enabled in the local Docker stack, with Provider=Fake until real keys exist.
  - Off in the integration test factory, where tests call the processor directly.

## 7. Persistence and seventh-context wiring
- `GradingDBContext` plus the PostgreSQL context: connection `GradingConnection`, history table `__EFMigrationsHistory_Grading`, migration `InitialGrading`.
- Wire it through every touchpoint in `docs/architecture/phase-3-intake-plan.md` §2, adding Grading to `LocalMigrationWorkflow.ContextsAddedAfterBaseline`.
- `Ignore()` every computed collection, with a reload-then-modify regression test.
- One public type per file: the full architecture suite enforces it, and the pre-commit hook only runs part of it.

## 8. Application, API and permissions
- **Commands:** StartGradingRun (manual re-grade), CancelRun, RegradeScript.
- **Queries:**
  - my runs; run detail with mark distribution and review counts;
  - script grade (answers, criteria, reasons, page refs, audit);
  - grading history for a script.
- **Routes:** `api/v1/grading/...` with `[RequirePermission]` and `[RequireModule("grading", …)]`.
- **Permissions:** `grading.view`, `grading.run`, `grading.manage-all`.
  - Role templates: a "Grading Lecturer" template (view and run), and grading permissions added to the "Exams Clerk" template through a ControlPlane migration.
  - Module `grading`.
  - Row rules: the Lead or Assistant on the offering, or `grading.manage-all`. Exams a user can't see return 404.

## 9. UI (`LE.UI.Rcl/Features/Grading` with host adapters)
- **Grading runs list:** status filter. One page-header "Grade Batch" button, which picks a ready batch.
- **Run page,** using `MudTabs KeepPanelsAlive`:
  - **Scripts:** student, marks, status, and review flags.
  - **Needs review.**
  - **Summary:** mark distribution, cost and tokens, provider and model.
- **Script grade page:** page images beside the per-question marks, the criterion scores with reasons, the reading, and the diagram flag.
- Dates through `PresentationPreferences`. Pages, menus and access floors registered like Intake.

## 10. Configuration and secrets (never committed)
- **appsettings:** empty placeholders. The local Docker stack reads values from `ops/local/.env` through `docker-compose.apps.yml`, following the IronOCR pattern:
  - `APP_GRADING_PROVIDER`, `APP_GRADING_MODEL`
  - `APP_AWS_REGION`, `APP_AWS_ACCESS_KEY_ID`, `APP_AWS_SECRET_ACCESS_KEY` (standard AWS environment variables inside the container)
  - `APP_FOUNDRY_RESOURCE`, `APP_FOUNDRY_API_KEY`
  - `APP_ANTHROPIC_API_KEY`
  - `APP_TEXTRACT_ENABLED`
- **When deployed:** Key Vault or app settings. On AWS, an IAM role rather than keys.
- **Docs:** add a section in `docs/architecture/grading.md`.

## 11. Evaluation harness
- **`tools/LE.GradingEval`** (console app):
  - Input: a folder of script PDFs plus a CSV of the lecturer's marks per question, and an exam scheme exported as JSON.
  - Runs a chosen provider and model.
  - Reports agreement with the lecturer: exact match, mean absolute error per question, and how many answers were flagged for review. It also reports cost and time.
  - It is how provider and model get chosen. The user will supply real marked scripts, including diagrams, when available.

## 12. Tests
- **Unit:**
  - deterministic scoring for each type (partial credit, case rules, tolerance, sums, clamping);
  - response validation (missing target, score above max, invalid JSON);
  - review flag rules;
  - the cost guard;
  - provider selection;
  - prompt and schema snapshots.
- **Provider adapters:** each is unit-tested with a recorded or fake HTTP response (request shape, image blocks, response parsing, error mapping). No live vendor calls in CI.
- **Integration** (Fake provider):
  - BatchReadyForGrading → run → grades;
  - re-grade on scheme revision keeps the history;
  - row-level 403 and 404;
  - tenant isolation;
  - the cost guard stops a run;
  - a refusal leads to NeedsReview.
- **Architecture:** the new context guardrails, with no new `ContextDependencyTests` exceptions. Run the **full** architecture suite before every push, and the unit suite on Linux, which is where the PDFium crash surfaced.

## Delivery
Branch `feat/phase4-grading` from `main`. Commits:
1. plan doc, domain, persistence and wiring;
2. cross-context queries, scoring and review rules;
3. model providers and the Textract reader;
4. worker, application and API;
5. UI;
6. evaluation tool, tests and docs.

An implementation agent builds it. Then I review it, rerun every suite, migrate the local stack, and walk the flow with the Fake provider.

## Then: live provider verification, in order
1. **AWS** (the user drives the console; I never create keys or enter credentials):
   1. The Bedrock Playground test with Claude in a nearby region (not Cape Town). If Claude is blocked on the Free plan, use Nova. This also earns the $20 activity credit.
   2. AWS Budgets: a $5 alert, which earns the $20 activity credit.
   3. An IAM user with an inline policy limited to `bedrock:InvokeModel*`, `bedrock:Converse*` and `textract:*Document*`. The user creates its access key and pastes it into `ops/local/.env`.
   4. I wire the region and model, run one script through Textract and through Bedrock (Claude or Nova), compare the result against the lecturer's marks, and check the cost on the Billing page.
2. **Azure:** Foundry Claude (and Document Intelligence), once the subscription is active.
3. **Anthropic API:** once the user has set up the organisation and a prepaid key, with auto-reload off.

## Verification
- **Automated:** build with 0 errors; full architecture, unit (Windows and Linux) and integration suites pass; package policy and format checks clean.
- **Local stack:** `refresh-local-stack.ps1` applies `InitialGrading`.
- **Browser, Fake provider:** a ready batch from Phase 3 is graded automatically. Objective answers are scored by C#, written ones get model scores with reasons, and low-confidence or diagram answers are flagged. Revising the scheme creates a new run and keeps the history. The cost guard pauses a run. The `/marking`, Intake and Assessment pages still work.
- **Live, per provider, as above:** one real script graded, the audit shows model, tokens and cost, and the AWS Billing page matches the estimate.
