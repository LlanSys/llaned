# Review

Roadmap Phase 5: lecturers check grading's suggestions, a moderator who took no part checks a sample, and the marks
are released to students. The approved plan is [phase-5-review-plan.md](phase-5-review-plan.md).

## Flow

| Batch status | What happens | Next |
|---|---|---|
| Reviewing | Lecturers mark and approve every script | Submit For Moderation |
| InModeration | Marks are locked; the moderator agrees or queries each sampled script | Accept or Return |
| Returned | As Reviewing, with the moderator's comment | Submit For Moderation |
| Final | Marks are locked | Release Marks |
| Released | Students see their marks | - |

`review.manage-all` can reopen a batch that is InModeration, Final or Released, with a reason. Reopening hides
released marks from students at once.

## Model

`LE.Domain/Features/Review`, `ReviewDBContext`. `ReviewConnection` overrides the default connection.

- `BatchReview`: one per intake batch (unique index), with its status, moderation rounds and samples, contributors and
  history. Contributors and history rows are only added.
- `ScriptReview`: one per script (unique index), with its `AnswerReview` rows. The suggested mark is a snapshot.

Rules worth knowing:

- **Marks.** Between 0 and the question's maximum, rounded to two decimals. Changing a suggestion needs an internal
  reason. Unflagged suggestions stand; a flagged answer waits until a lecturer saves it, even with the same mark.
- **Maximum.** The exam's total marks, so papers where students choose questions are out of the right number. Grading's
  pages still show the sum of all questions. Approval is refused when the marks exceed the maximum.
- **Bulk approval.** Decided on the server, script by script: current grade, status Graded, no flags or missing marks,
  never touched. Skipped scripts are listed with the reason.
- **Locking.** Submitting locks every script; Return and Reopen unlock. A locked script refuses every change in the domain.
- **Conflicts.** Requests carry the row version. Every change raises `Revision` on the script or batch, so a save that
  touches only an answer still conflicts with a stale one. The response is `ErrorType.Conflict` (409); the page says so
  and shows the latest.

## Separation of duties

Everyone who saves a mark, approves, bulk approves (at least one script), reopens a script, uses a new grade or submits
becomes a contributor of the batch, for good: Return, Reopen and Use New Grade remove nobody. A contributor cannot record
a verdict, add to the sample, accept or return. The batch decides this from the signed-in user, and
`review.manage-all` does not bypass it.

## Sample

10% of the batch, at least five scripts, or all of a smaller batch. Scripts come in turn from four bands of final mark
over maximum: fail (below `Review:PassMarkPercent`, default 40), then thirds of the passing range. Scripts queried last
round are always included. `IReviewRandom` picks; tests replace it.

## Links to other contexts

Review depends on Grading, Intake, Assessment and AcademicRegistry through named queries; none depends on Review.

| Owner | Operation | Used for |
|---|---|---|
| Grading | `GradingRunCompletedEvent` | Starts or updates the review. A failure is logged and never undoes grading. |
| Grading | `GetGradesForReviewQuery`, `GetGradeForReviewQuery`, `GetGradedBatchesForReviewQuery` | Suggestions, and batches graded before this phase. |
| Intake | `GetScriptsForGradingQuery`, `GetLateScriptsForGradingQuery`, `GetBatchSittingsQuery`, `IGradingPageSource` | Which scripts are in the batch, Late chips, the sitting, page images. |
| Assessment | `GetMarkingSchemeForGradingQuery` | Questions for marking by hand. |
| AcademicRegistry | `GetOfferingAccessQuery`, `GetOfferingRosterQuery` | Row-level access and student names. |

`ReviewSync` creates and updates reviews. It runs on the event, when Review or a batch is opened, and before submitting,
so these GETs may write. It can run any number of times; when two people open Review at once the unique index stops a
second copy and the loser reloads. Intake decides which scripts are in: late arrivals join, ungraded or failed ones are
marked by hand, and ones that left are excluded.

Grading again updates untouched scripts. Touched or approved scripts keep their marks and show **New AI grade available**;
**Use New Grade** replaces the marks and comments and reopens the script. Locked batches do not change.

Emits `ScriptApprovedEvent`, `BatchModeratedEvent` and `MarksReleasedEvent`. Reporting reads final marks through
`GetFinalMarksForOfferingQuery` instead ([reporting.md](reporting.md)).

## Access

Module `review`, page `/review`. Permissions: `review.view`, `review.mark`, `review.moderate`, `review.release`,
`review.manage-all`.

| Action | Needs the permission and |
|---|---|
| View | Any lecturer on the offering, or its department head |
| Mark, submit | Lead or Assistant |
| Moderate | Moderator or department head, and not a contributor |
| Release | Lead |
| Reopen a batch | `review.manage-all` |

`review.manage-all` covers every offering for the permissions the user holds. Reviews the user cannot see are not found.
`GrantReviewToGradingRoles` gives the review permissions to existing grading roles and the Tenant Administrator role in
the default workspace, the only one that has the module when the migration runs.

## API

`api/v1/review`:

| Route | What |
|---|---|
| `GET batches`, `GET batches/{id}`, `GET batches/{id}/history` | `{id}` is the review's or the intake batch's id |
| `POST batches/{id}/approve-unflagged`, `submit`, `sample`, `verdict`, `accept`, `return`, `release`, `reopen` | Batch steps |
| `GET scripts/{id}`, `GET scripts/{id}/pages/{n}/image` | One script |
| `PUT scripts/{id}/answers/{answerId}` | Save a mark |
| `POST scripts/{id}/approve`, `reopen`, `use-new-grade` | Script steps |

Breaking a rule is 422, a stale row version 409, and a contributor moderating 403.

Students use `api/v1/student/marks` ([student-submissions.md](student-submissions.md)).

## Offline marking

Phase 5b, server side. A lecturer takes a batch offline from the online page; a browser on their device downloads it,
marks offline, and syncs. Plan: [phase-5b-offline-marking-plan.md](phase-5b-offline-marking-plan.md).

### Model

In the Review context (`Features/Review/Offline`), all tenant-scoped:

| Entity | What |
|---|---|
| `OfflineCheckout` | One batch review, one lecturer, one device. Status `Active`, `Expired`, `Returned` or `Revoked`, with the reason in words the lecturer understands. Holds the one-time code's hash until it is exchanged |
| `OfflineDevice` | A browser that exchanged a code: lecturer, label, SHA-256 of its device token, last seen |
| `OfflineSyncReceipt` | One applied change: checkout, idempotency key (unique per checkout), the script version it was made on and the version it produced |
| `OfflineAuditEntry` | NoticeAccepted, Downloaded, Synced (applied, conflicted, refused counts), Renewed, Revoked, Returned, WipeSent, Wiped |
| `OfflineMarkingBlock` | Lecturers `review.manage-all` has blocked; unblocking soft-deletes the row |

Codes and device tokens are 32 random bytes, base64url; only their SHA-256 is stored.

### Rules

- The institution turns it on with the `review.offline-marking` setting (default off).
- Only the offering's Lead or Assistant with `review.mark`, while the batch is `Reviewing` or `Returned`, and not blocked.
  `review.manage-all` does not stand in for the role. Support sessions cannot take batches offline.
- The first download needs the notice accepted (`NoticeAccepted: true`), once per lecturer.
- One live copy per lecturer per batch. A second take is refused (422) until the first is returned, revoked or expired.
- The one-time code works once, within 60 seconds. A copy whose code was never exchanged is revoked.
- A copy lasts 14 days. Every sync while it is active renews it to 14 days from the sync. An expired copy may sync once;
  it is then returned and the device is told to wipe it.
- Every device call checks expiry, then all the rules above against live state: the account is active, its permissions
  are read live as for a bearer session, the offering role, the batch status, the block list and the setting. A copy that
  fails is revoked with the reason, and the device is told to wipe it. Blocking a lecturer revokes their copies at once.
- Sync applies each change through `SaveAnswerCommand` or `ApproveScriptCommand` with the live actor, so every review rule
  holds. Outcomes: `Applied`, `AlreadyApplied` (key seen before on this checkout), `Conflict` (the script changed since; the
  server's script comes back) and `Refused` (a rule failed, the copy ended, or the script is not in the batch).
- Versions are the script's `RowVersion`, the same token the online page sends. Several changes made on one downloaded
  version apply in order as long as only this copy changed the script since.
- The online batch page shows `OfflineCopies` (everyone's) and `MyOfflineCopies`.

### Device sign-in

`POST devices/exchange` is anonymous and rate limited (`AuthPolicy`): the code becomes a device token. A browser that sends
its existing token for the same lecturer keeps it. Device calls send `Authorization: OfflineDevice <token>` and the
workspace (`X-Tenant-Id` or host). That scheme is never a default, so a device token authenticates nothing else, and the
device endpoints accept only it, not a bearer session. Live account checks share `LiveAccountAuthority` with
`LiveAuthorityMiddleware`.

### API

`api/v1/review/offline`:

| Route | Who | What |
|---|---|---|
| `POST checkouts` | Session, `review.mark` | Take a batch offline (review or intake batch id); returns the one-time code |
| `GET checkouts?batchId=&current=` | Session, `review.view` | Own copies; everyone's for `review.manage-all` |
| `POST checkouts/{id}/revoke` | Session, `review.view` | Own copy; any for `review.manage-all` |
| `GET blocks`, `POST blocks`, `DELETE blocks/{userId}` | Session, `review.manage-all` | The block list |
| `POST devices/exchange` | Anonymous, rate limited | Code for device token |
| `GET checkouts/{id}/bundle` | Device | Copy state, batch and every script (no batch when the copy has ended) |
| `GET checkouts/{id}/scripts/{scriptId}/pages/{n}/image` | Device | A page image |
| `POST sync` | Device | Changes (up to 500), copies to check, copies wiped; returns each outcome and each copy's state and wipe flag |
| `POST checkouts/{id}/return` | Device | Finished with the copy |

## Screens

In `LE.UI.Rcl/Features/Review` behind `IReviewClient`, so Phase 5b can reuse them.

- `/review`: batches, with those waiting for the user to moderate first.
- `/review/batches/{id}`: Scripts, Flagged, Moderation and History tabs, and the main step for the status.
- `/review/scripts/{id}`: pages beside answers. **Save And Next** (Ctrl+Enter) saves and moves to the next answer and its
  page. Moderators see it read-only with Agree and Query.

Completed grading runs have a **Review** link.

## Known limits

- Once a batch is locked, Intake changes such as matching a script to another student are not followed until it is
  returned or reopened.
- Offline marking has its server side only; the offline app is the next pull request.
- Not built: release emails, appeals, second marking, external examiners.
