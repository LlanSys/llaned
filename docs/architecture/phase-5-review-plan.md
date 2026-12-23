# Plan: Phase 5: Review, moderation and releasing marks

## Context
The AI grades scripts (Phase 4), but its marks are read-only. A lecturer can't correct or approve them, nobody can moderate them, and students can't see them. Phase 5 adds that workflow. AI never finalises a mark.

```
AI graded ─► Reviewing ─► In moderation ─► Final ─► Released to students
                 ▲              │
                 └── Returned ──┘
```

**Decisions made with the user:**

| Decision | Choice |
|---|---|
| Scope | Online review and moderation now; offline marking becomes Phase 5b |
| Unflagged scripts | Approved in bulk; scripts with flags must be opened and each flag settled |
| Moderation | A 10% sample (at least 5, or every script in a smaller batch), across high, middle, low and failing marks |
| Student marks | After **Release Marks**: total, per-question marks and lecturer comments |

**Rules I propose (please check these):**
- **Separation of duties:** a moderator can't be anyone who marked, approved or submitted the batch. This has no override, even for `review.manage-all`.
- **Moderators don't change marks.** They agree or return the batch with comments; the lecturer makes the changes.
- **Fail means below 40%** for sampling (`Review:PassMarkPercent`).
- **Students never see** AI reasons, confidence, internal override reasons, moderator comments or correct answers.

## 1. Review bounded context
A new `Review` context (domain, `IReviewUnitOfWork`, `ReviewDBContext`, PostgreSQL migration), copying Grading's chain in `LE.Domain`, `LE.Application` and `LE.Persistence` under `Features/Grading`.

| Aggregate | Holds |
|---|---|
| `BatchReview` | Batch, exam, offering, scheme version; status (Reviewing, InModeration, Returned, Final, Released); the moderation sample with each verdict and comment; an append-only action log |
| `ScriptReview` | Script, student, source grade id, status (Open, Approved), approver. Owns `AnswerReview`: suggested mark (a snapshot), final mark, decision (Pending, Accepted, Overridden), internal reason, comment to student |

- **Marks:** 0 to the answer's maximum, two decimals (as `GradingText.Marks`). An override needs a reason. AI suggestions are never modified; Grading keeps the original.
- **Approving a script** needs every answer to have a final mark and every flagged answer to be settled explicitly. Unflagged answers default to the suggestion.
- **Bulk approve:** the server decides eligibility (grade status `Graded`, no flags, untouched since grading) and reports any it skipped.
- **Failed or refused scripts** can be marked by hand: targets come from `GetMarkingSchemeForGradingQuery`, with no suggested marks.
- **Concurrent edits:** requests carry the row version; a stale one gets a conflict (`ErrorType.Conflict`) and the page reloads the latest. This is also what Phase 5b's sync needs.

## 2. Links to other contexts (named queries and events only)
- **Start:** a handler for `GradingRunCompletedEvent` creates the review, idempotently. Like `BatchReadyForGradingHandler`, a failure is logged and never undoes grading. Opening Review also creates any that are missing, which covers runs finished before this phase.
- **Reads:** new Grading query `GetGradesForReviewQuery` (current grades with answers and criteria). Existing: `GetOfferingAccessQuery`, `GetOfferingRosterQuery`, `GetScriptsForGradingQuery`, `GetLateScriptsForGradingQuery`.
- **Page images:** reuse `IGradingPageSource` behind Review's own access check, because moderators have no Grading access.
- **Re-grading during review:**
  - untouched script: takes the new suggestion;
  - edited or approved script: keeps the lecturer's marks and shows **New AI grade available**, with **Use New Grade** (which reopens it);
  - in moderation, final or released: nothing changes unless the batch is returned or reopened.
- **Emits** `ScriptApproved`, `BatchModerated` and `MarksReleased` for Phase 6 reporting.

## 3. Moderation and release
- **Submit For Moderation** needs every script approved. It locks marks and draws the sample: scripts are banded (fail, lower, middle, upper) and picked at random in turn from each band. The moderator can add more scripts.
- **The moderator** records Agree or Query (comment required) for each sampled script, then **Accept** (all sampled scripts agreed) or **Return** (comment required). A returned batch unlocks; resubmitting draws a fresh sample and always includes the queried scripts.
- **Release Marks** is only for a Final batch. **Reopen** (`review.manage-all`, with a reason) hides released marks and returns the batch to Reviewing. Both are logged.

## 4. Access

| Permission | Who, on the offering |
|---|---|
| `review.view` | Lead, Assistant, Moderator or department head |
| `review.mark` | Lead or Assistant: edit, approve, submit |
| `review.moderate` | Moderator or department head, following `ExamAccessRules` |
| `review.release` | Lead |
| `review.manage-all` | Exams clerk: every offering, plus Reopen |

- Rows a user can't reach return 404, as in Grading.
- Module `review`, page `/review`. Role templates **Review Lecturer** and **Review Moderator**; **Exams Clerk** gains the review permissions.
- Paired ControlPlane and IAM migrations follow the `GradingModule` pair. A data migration like #17's grants the permissions to roles already created from the Grading Lecturer and Exams Clerk templates.

## 5. API and screens
**Staff API** `api/v1/review`: list batches; batch detail; script detail and page image; save an answer; approve, reopen and bulk approve scripts; submit, verdict, accept, return, release, reopen.

**Student API** `api/v1/student/marks`: module `submissions`, permission `submissions.submit`, student from the live `student_id` claim. Own released marks only, including paper scripts that staff uploaded.

**Screens** are in `LE.UI.Rcl/Features/Review` behind `IReviewClient`, so Phase 5b can reuse them; the Blazor host supplies the adapter.

| Page | What |
|---|---|
| `/review` | Batches with status and progress; a moderator sees what is waiting for them |
| `/review/batches/{id}` | Tabs: Scripts (with **Approve Unflagged**), Flagged, Moderation, History. One main action for the current status |
| `/review/scripts/{id}` | Pages on the left, answers on the right: suggestion, AI reason, mark, internal reason, comment to student. **Save And Next**, next flagged answer, keyboard-friendly. Moderators see it read-only with Agree or Query |
| `/student` | A **My Marks** section, with `/student/marks/{id}` for one exam |

The grading pages gain a **Review** link. Errors use friendly messages, never technical details.

## 6. Wiring a new context needs
`TenantDatabaseReadiness`, `LocalMigrationWorkflow.ContextsAddedAfterBaseline`, `DeployedModuleManifest`, the module policies in `LE.UI.Blazor/Program.cs`, the IAM and ControlPlane seeds, `LlanEdWebApplicationFactory`, and the migration, persistence and fresh-install tests that list contexts. Migration order: after Grading.

## 7. Tests
- **Unit:** mark limits and override reason; approval with and without unsettled flags; bulk eligibility; every status change; sample size and banding (3, 5, 50 and 200 scripts, all pass, all fail); separation of duties; the re-grade rules.
- **Integration:**
  - graded batch (Fake model) → override → bulk approve → moderate → return → resubmit → accept → release → student sees marks;
  - a stale save gets a conflict; a locked batch refuses edits;
  - the submitter can't moderate, even with manage-all;
  - a student sees nothing before release or after reopen, never another student's marks, and never internal fields;
  - unrelated lecturer gets 404; tenant isolation; a failed script marked by hand.
- **Architecture:** no new `ContextDependencyTests` exceptions; commands declare their cache effect; one public type per file.

## Not in this phase
- Offline marking (Phase 5b) and marksheets, exports and CAT plus exam totals (Phase 6).
- Emailing students when marks are released; online appeals; second marking (added later in [Phase 5c](phase-5c-second-marking-plan.md)); external examiner accounts.
- Multi-tenant Microsoft sign-in, which comes next.

## Delivery
Branch `feat/phase5-review` from `main`. First commit saves this plan as `docs/architecture/phase-5-review-plan.md` and splits Phase 5 and 5b in `llaned-roadmap.md`. Then:
1. Review domain, persistence, module, permissions and migrations
2. Review API and Grading links
3. Moderation, release and student marks
4. Staff and student screens
5. Tests, `docs/architecture/review.md`, `AGENTS.md`

An implementation agent builds it, as in Phases 4 and 4b; I review the code and rerun every suite. I ask before pushing or opening the pull request.

## Verification
- **Automated:** clean build; architecture, unit and integration suites; package policy; `Format-Code.ps1 -Check`.
- **In the browser** (`http://llaned.localhost:8191`, Mailpit on 8040), with the Fake model so it costs nothing:
  1. Open a graded batch in Review, override a flagged answer with a reason and a comment, then approve the unflagged scripts.
  2. Submit for moderation; confirm marks lock and the submitter can't moderate.
  3. As a second user, query one script and return the batch; fix it, resubmit and accept.
  4. As the student, confirm no marks show. Release them, then confirm the total, question marks and comment appear.
  5. Reopen with a reason; confirm the student no longer sees them.
