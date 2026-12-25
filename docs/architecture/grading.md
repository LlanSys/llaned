# Grading

Roadmap Phase 4. Grading marks every ready script of an intake batch against the exam's marking scheme. The
approved plan is kept in [phase-4-grading-plan.md](phase-4-grading-plan.md); this page describes what was built.

## How a script is graded

1. **Trigger.** When Intake reports `BatchReadyForGrading`, a `GradingRun` is queued for the batch at the batch's
   own scheme version (once per batch and version). A lecturer can also start a run by hand (re-grade) from the
   Grading page; a batch has at most one unfinished run. When a scheme is revised, every batch with a completed run
   on an earlier version gets a `SchemeRevised` run on the new version.
2. **Inputs.** The page images Intake stored (greyscale PNGs), downscaled so the long edge is at most
   `Grading:MaxImageEdge` (2000 px). A page whose image is missing or unreadable is rendered again from the original
   PDF after its size and checksum are verified; PDFium stays behind `ScriptPdfReader`'s lock. The scheme comes from
   Assessment's named read `GetMarkingSchemeForGradingQuery(examId, schemeVersion)`.
3. **One vision call per script.** The model receives the system prompt, the instructions (each target's label,
   type, marks, stem and options; for essays the model answer and rubric criteria) and every page, each labelled
   `Page N`. Objective targets carry **no** correct answers: the model only reads them. It returns, per target, the
   transcription, chosen options, a diagram flag, page references, an unreadable flag, a confidence and, for
   essays, a score and one-line reason per criterion. Everything is validated in C# before use.
   - **Labels.** `ReadingLabels` matches each reading to a target by its exact label (ignoring case and spaces). A
     target still without one takes a reading that starts with exactly that label in square brackets, because some
     models copy the prompt's heading (`[2] type Essay, 8 mark(s)`). `[10]`, `[1(a)]` and `[1](a)` never match
     question 1, and a reading serves at most one target.
   - **Left-out answers.** When a valid reply has no reading for some targets, `ScriptGradingPipeline` asks for those
     targets alone, once, with every page, if the cost limits allow it (see the cost guard below). This works the same
     for every provider. Both calls' tokens, cost and request ids go on the script's audit. An answer that is still
     missing scores 0 and is flagged, and the reason says whether it was asked for again, the second call failed, or
     the cost limit stopped it. A failed second call never discards the first call's readings. A script makes at most
     three calls: one, a retry if its output was invalid or cut off, and this one.
4. **Scoring is split.**
   - Objective targets are scored in code (`ObjectiveScorer`): single answer and true/false exactly; multi-select
     all-or-nothing, or with partial credit where each correct option earns its share and each wrong option takes
     one share back (never below zero); short answers against the accepted texts with the scheme's case rule and
     whitespace normalised; numeric answers within the tolerance.
   - Essay criteria take the model's scores, each clamped to its maximum, summed and clamped to the target's marks.
   - Typed scripts read by PdfText at full confidence, whose targets are all objective, skip the model when
     `Grading:SkipModelForTypedObjective` is true.
5. **Review flags.** An answer needs review when it is unreadable or missing, its confidence is below
   `Grading:ReviewThreshold` (0.7), it contains a diagram and `Grading:ReviewDiagrams` is true, the model did not
   score a criterion, or scored one outside its range. A refusal, or output that is still invalid after one retry,
   leaves the whole script `NeedsReview` with the reason. Accepting or overriding is Phase 5.
6. **Audit.** Each script grade keeps the provider, model, prompt version (`g1-` plus a hash of the template and
   schema, never of exam content), the vendor request or message id, input and output tokens, the estimated cost,
   the duration, attempts and the model's raw JSON gzip-compressed (two documents, one after the other, when left-out
   answers were asked for again). Page images are referenced by key, not copied. The version is only recorded and
   shown; nothing compares it. `PromptVersionAndSchemaAreStable` pins it so the prompt is never changed by accident.

## Model

| Aggregate | Notes |
|---|---|
| `GradingRun` | Batch, exam, offering, scheme version, trigger, provider and model chosen when queued, status (Queued, Running, Paused, Completed, CompletedWithReview, Failed, Cancelled), tally, tokens and estimated cost. Raises `GradingRunCompleted`. |
| `ScriptGrade` | Run, script, student, scheme version, page count, status (Pending, Graded, NeedsReview, Failed), totals, review count, `IsCurrent`, grading lease and attempts, audit fields. Owns `AnswerGrade` (method, reading, chosen options, score, confidence, diagram flag, page references, review reason) and its `CriterionScore` rows. Raises `ScriptGraded`. |

Only one grade per script and scheme version is current (a filtered unique index); a newer grade supersedes the
script's earlier current grades in the same transaction, and older grades stay as history. A criterion score is
identified by its order in the graded scheme version (schemes are immutable once active) and keeps the criterion
description, because the scheme DTOs carry no criterion ids. Run counts use each script's latest grade in the run;
tokens and spend add up every grade the run paid for.

## Cross-context reads

| Owner | Operation | Used for |
|---|---|---|
| Assessment | `GetMarkingSchemeForGradingQuery` | Targets with marks, anchors (labels and stems) and one scheme version. System read for the worker. |
| Assessment | `GetPublishedExamsForIntakeQuery` (existing) | Exam titles in lists. |
| Intake | `GetScriptsForGradingQuery` | A batch with its ready, matched scripts (page image keys, original key and checksum, transcriptions). Keys stay in Application records. |
| Intake | `GetReadyBatchesForGradingQuery` | The Grade Batch picker: ready batches on the caller's offerings, searched and paged, those without a run first. |
| Intake | `GetLateScriptsForGradingQuery` | Scripts students uploaded in a window's grace period, shown with a Late chip (Phase 4b). |
| Intake | `IGradingPageSource` (Infrastructure, Intake folder) | Page images for the model and the script grade page. |
| AcademicRegistry | `GetOfferingAccessQuery`, `GetStaffOfferingsQuery`, `GetOfferingRosterQuery` | Row-level access, the offerings a picker covers, and student names. |
| Review | `IGradeBlinding`, owned by Grading and implemented by Review | Hides runs and grades from an exam's second marker until moderation. |

## Model providers

`Grading:Provider` is parsed once by `GradingModelRouter`:

| Value | Adapter | Default model |
|---|---|---|
| `Auto` (default) | First enabled and configured of Bedrock Claude, Bedrock Nova, Foundry Claude, Anthropic API. None configured: grading fails fast with a clear message. | |
| `BedrockClaude` | Anthropic C# SDK `AnthropicBedrockMantleClient` (Messages API on the `bedrock-mantle` endpoint), AWS default credential chain. | `anthropic.claude-opus-5-5` in `us-east-1` |
| `BedrockNova` | `AWSSDK.BedrockRuntime` Converse API; the output schema is a forced `record_grades` tool. | `us.amazon.nova-2-lite-v1:0` (US geo profile) in `us-east-1` |
| `FoundryClaude` | `AnthropicFoundryClient` with the resource and key. | `claude-opus-5-5` |
| `AnthropicApi` | `AnthropicClient` with the key. | `claude-opus-5-5` |
| `Fake` | Deterministic, no vendor call. Objective targets read as the scheme expects; criteria score their maximum. Markers: `[fake-refuse]` in the exam title refuses, `[fake-low]` in a stem reads at 0.4 confidence, `[fake-diagram]` in a stem reports a diagram, `[fake-omit]` in a stem leaves that answer out unless it is asked for alone. | `fake-grader` |

`Grading:Model` overrides the chosen provider's default. Claude calls send structured output through
`output_config.format` (JSON schema) and an explicit `output_config.effort` (`Grading:Effort`, default `high`).
Claude Opus 5.5 always thinks, so no thinking configuration is sent, and nothing is prefilled. `MaxTokens` is
16,000 (non-streaming). The stop reason is always checked: `refusal` becomes a review reason with its category,
`max_tokens` is retried once like invalid output.

Errors: rate limits, overload, 5xx and network faults are transient and use the worker's backoff; credential,
access, payment and request errors (`AccessDenied` on a Bedrock account without model access, for example) fail
the script at once with a message staff can act on, and are not retried.

### Bedrock model ids and regions

Verified on 2026-12-01 against the AWS Bedrock model cards (`docs.aws.amazon.com/bedrock/latest/userguide/`
`model-card-anthropic-claude-opus-5-5.html` and `model-card-amazon-nova-2-lite.html`):

- Claude Opus 5.5 model id `anthropic.claude-opus-5-5`. On `bedrock-mantle` it is available in-region in
  `us-east-1` (also `ap-southeast-4` and `us-gov-west-1`); Mantle does not do cross-Region inference. On
  `bedrock-runtime` it is in-region only in `eu-west-2`, with `us.`/`eu.`/`au.`/`jp.` geo and `global.` profiles.
- Nova 2 Lite model id `amazon.nova-2-lite-v1:0`, with no in-region endpoint: use `us.`, `eu.` or `jp.`
  geo profiles, or `global.`. It supports image input and client tool calling through Converse, but not
  Bedrock structured outputs, hence the forced tool.
- Cape Town (`af-south-1`) has only global cross-Region inference for these models, so no option processes data in
  Africa; Foundry Claude runs in East US 2 or Sweden Central. Script storage stays in the deployment's region. This
  is recorded for the universities' data protection reviews.

IAM permissions: `bedrock-mantle:CreateInference` for Bedrock Claude through Mantle, `bedrock:InvokeModel` on the
Nova inference profile and its foundation model in each destination Region, and `textract:DetectDocumentText` for
the reader. A first call to an Anthropic model on Bedrock may also need the AWS Marketplace subscription to be
accepted in the console.

## Background processing and cost guard

`GradingWorker` polls when `Grading:Processing:Enabled` is true; `ScriptGradingProcessor` follows the Intake
pattern: per-workspace scopes through `IModuleTenantDirectory` (tenants with the `grading` module), the lease saved
before the slow call, exponential backoff (30 s doubling, at most 15 min) until `MaxAttempts`, and up to
`MaxParallelCalls` scripts graded at once, each in its own scope.

Each pass first applies the cost guard. A script's estimate is its pages times `EstimatedTokensPerPage` plus
`EstimatedPromptTokens` input and `EstimatedOutputTokens` output, priced from the platform's `ProviderPrices` (by
provider and model, else `Grading:DefaultPrice`). When the run's spend so far plus the scripts already chosen in the pass plus the estimate
would pass `Grading:MaxRunCostUsd`, or the workspace's spend this month (grades created since the first of the
month, UTC) would pass `Grading:MonthlyBudgetUsd`, the run is **paused** with the reason; scripts already within
the limit finish. A person resumes it after raising the limit.

A follow-up call for left-out answers passes the same limits first. `GradingSpendLedger` holds each selected script's
estimate until its cost is saved, and allows the extra call only when the saved spend, the other scripts' reservations,
what this script has cost and the extra estimate (the script estimate, with input no lower than the first call really
used) stay within both limits. When they would not, the answer stays flagged and the run is not paused for it. Like the
guard before each pass, the ledger does not see scripts another API instance is grading at that moment.

This sits on top of any provider-side protection
such as the AWS Free plan. Every graded script logs its provider, tokens and estimated cost. Prices are rows in
the platform's `ProviderPrices` table, not settings. When a provider changes a price, add a row with a later start date.

Every paid call is also recorded in the usage ledger before it is sent. If the ledger cannot be written, the call is not
made and the script waits a minute without losing an attempt. After a script is graded it is counted once for billing.
See [vendor-billing-plan.md](vendor-billing-plan.md#pull-request-2-usage-ledger).

## Access

Permissions `grading.view`, `grading.run` and `grading.manage-all`; module `grading`. Row rule: the offering's Lead
or Assistant lecturers, or `grading.manage-all` (exams clerk). Runs, grades and pages a user cannot grade return
404. Role templates: **Grading Lecturer** (view, run, `course-offerings.view`) and the Intake **Exams Clerk**
template now also carries the three grading permissions.

## API

`api/v1/grading`, all with `[RequireModule("grading")]` and `[RequirePermission]`:

| Route | Permission |
|---|---|
| `GET runs?status=`, `GET runs/{id}` | view |
| `GET runs/batches`, `POST runs`, `POST runs/{id}/cancel`, `POST runs/{id}/resume` | run |
| `GET scripts/{id}`, `GET scripts/history/{scriptId}`, `GET scripts/{id}/pages/{n}/image` | view |
| `POST scripts/{id}/regrade` | run |

## Screens

`/grading/runs` lists runs with a status filter and one **Grade Batch** action. `/grading/runs/{id}` has Scripts,
Needs Review and Summary tabs (mark distribution, provider and model, tokens and cost against the limit) and one
Cancel or Resume action. `/grading/scripts/{id}` shows, in the order of the graded scheme version's targets, the page images beside each answer's marks, reading, chosen
options, diagram flag, review reason and criterion scores with reasons, the audit line and the grading history,
with one Grade Again action. Completed runs have a **Review** link ([review.md](review.md)). Scripts a student uploaded late to a submission window carry a **Late** chip on the run and
script pages; superseded uploads are never graded ([student-submissions.md](student-submissions.md)).

## Configuration and secrets

| Key | Default | Notes |
|---|---|---|
| `Grading:Provider` / `Model` | `Auto` / empty (`Fake` in Development) | See above. |
| `Grading:MaxImageEdge`, `ReviewThreshold`, `ReviewDiagrams`, `SkipModelForTypedObjective` | 2000, 0.7, true, true | |
| `Grading:MaxRunCostUsd`, `MonthlyBudgetUsd` | 25, 100 | 0 means no limit. |
| `Grading:MaxTokens`, `Effort` | 16000, `high` | Claude only. |
| `Grading:DefaultPrice` | 5 in, 25 out | US dollars per million tokens. Used by the cost limits only, for a model with no provider price. |
| `Grading:Processing:Enabled`, `PollSeconds`, `BatchSize`, `LeaseSeconds`, `MaxAttempts`, `MaxParallelCalls` | true, 10, 10, 900, 4, 2 | Off in the integration test host, which calls the processor directly. |
| `Grading:AnthropicApi:Enabled`, `ApiKey`, `Model` | false, empty | **Secret** key. |
| `Grading:BedrockClaude:Enabled`, `Region`, `Model` | false, `us-east-1` | AWS default credential chain. |
| `Grading:BedrockNova:Enabled`, `Region`, `Model` | false, `us-east-1` | AWS default credential chain. |
| `Grading:FoundryClaude:Enabled`, `Resource`, `ApiKey`, `Model` | false, empty | **Secret** key. |
| `Intake:Extraction:AwsTextract:Enabled`, `Region` | false, `us-east-1` | Extra Intake reader (`Provider=AwsTextract`, or `Auto` after IronOCR and Azure). |

Keys come only from user-secrets locally and Key Vault or app settings when deployed; on AWS use an IAM role
instead of access keys. The local Docker stack reads them from the gitignored `ops/local/.env` (documented in
`ops/local/.env.example`) and defaults to the Fake model:

```text
APP_GRADING_PROVIDER=BedrockClaude      # Fake, BedrockClaude, BedrockNova, FoundryClaude, AnthropicApi or Auto
APP_GRADING_MODEL=                      # optional override, for example anthropic.claude-sonnet-5-5
APP_AWS_REGION=us-east-1
APP_AWS_ACCESS_KEY_ID=<IAM user key id>
APP_AWS_SECRET_ACCESS_KEY=<IAM user secret>
APP_TEXTRACT_ENABLED=false
APP_FOUNDRY_RESOURCE=
APP_FOUNDRY_API_KEY=
APP_ANTHROPIC_API_KEY=
```

`docker-compose.apps.yml` maps the AWS values to the standard `AWS_REGION`, `AWS_ACCESS_KEY_ID` and
`AWS_SECRET_ACCESS_KEY` variables inside the API container.

## Evaluation harness

`tools/LE.GradingEval` grades a folder of marked scripts through the production pipeline with a chosen provider
and model, and reports agreement with the lecturer per question (exact matches, mean absolute error), answers
flagged for review, tokens, estimated cost and time:

```powershell
dotnet run --project tools/LE.GradingEval -- sample eval
dotnet run --project tools/LE.GradingEval -- run --scripts eval --marks eval/marks.csv --scheme eval/scheme.json --provider BedrockClaude --out eval/report.csv
```

`scheme.json` has the shape of `MarkingSchemeForGrading` (the `sample` command writes one); `marks.csv` has the
columns `script,label,marks`. Credentials come from `--settings <file.json>` (a `Grading` section) or environment
variables such as `Grading__AnthropicApi__ApiKey` and the standard AWS variables. It is how the provider and model
are chosen, once real marked scripts with diagrams are available.

## Not built yet

- Message Batches for the Anthropic API (`Grading:AnthropicApi:UseBatches` in the plan): runs use one synchronous
  call per script.

Accepting or overriding suggestions is in [Review](review.md), which reads current grades through
`GetGradesForReviewQuery`, `GetGradeForReviewQuery` and `GetGradedBatchesForReviewQuery` and listens to
`GradingRunCompletedEvent`. Grading does not depend on Review.
