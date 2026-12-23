# Review

Roadmap Phase 5: lecturers check grading's suggestions, a moderator who took no part checks a sample, and the marks
are released to students. An exam can also be marked twice before moderation. The approved plans are
[phase-5-review-plan.md](phase-5-review-plan.md) and [phase-5c-second-marking-plan.md](phase-5c-second-marking-plan.md).

## Flow

| Batch status | What happens | Next |
|---|---|---|
| Reviewing | Lecturers mark and approve every script | Submit For Moderation, or Submit when the exam is second marked |
| InSecondMarking | Only when the exam is second marked. Marks are locked; the chosen scripts are marked again and settled | Moves to InModeration when the last script is settled |
| InModeration | Marks are locked; the moderator agrees or queries each sampled script | Accept or Return |
| Returned | As Reviewing, with the moderator's comment | As Reviewing |
| Final | Marks are locked | Release Marks |
| Released | Students see their marks | - |

`review.manage-all` can reopen a batch that is InSecondMarking, InModeration, Final or Released, with a reason. Reopening hides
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

The exam's second and third marker are kept apart from the first marks in both directions: they cannot save, approve or
submit first marks, and nobody who did can be chosen. They can never moderate, from the moment they are chosen.

## Second marking

Phase 5c. The Lead sets it up on the batch page: every script or a sample, the allowed difference (default 5% of the
exam's maximum), a second marker and optionally a third. Both must be lecturers on the course, in any role, and need
`review.mark` to do the work. The choice covers the exam: its other batches still before moderation change too, and a new
batch copies the latest choice. Once a batch is in second marking only its markers can change; a new second marker starts
unfinished scripts from nothing.

| `SecondMarking.Status` | Whose turn | Next |
|---|---|---|
| Open | The second marker marks every answer | **Finish Script** compares the totals: Settled (average) or Differs |
| Differs | Either marker suggests marks with a reason; the other accepts, or suggests again | Settled (agreed), or **Send To Third Marker** |
| WithThirdMarker | The third marker gives marks and a reason | Settled |
| Settled | Nobody | - |

- **Sides.** The second side is whoever finished the script. The first side is the course's Lead or Assistant (or
  `review.manage-all` with `review.mark`) who is not a second or third marker.
- **Blind.** `ReviewViews`, `SecondMarkingViews` and the history leave marks, flags and comments out of what the second
  marker receives, and the first marking endpoints refuse them before checking anything else, so no message can hint at a
  mark. They see a script's first marks once they finish it, and the rest from moderation on. Until a script is finished,
  nobody else sees its second marks. Grading hides the batch's runs and grades through `IGradeBlinding`.
- **Settling.** Settled marks replace the first ones answer by answer. The average rounds the running total, so the
  answers add up to the rounded average. The first marker's reasons and comments to the student stay.
- **Marked again.** After Return or Reopen, a settled script is second marked again only if its marks changed; the old
  record is superseded, not deleted. The totals and reason of each settlement also stay in the history. Reopening during
  second marking restarts unfinished scripts.
- **Sample.** Drawn like the moderation sample. Scripts already second marked stay in it.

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
| Grading | `IGradeBlinding`, implemented here by `ReviewGradeBlinding` | Grading asks which batches a second marker must not see yet. |
| AcademicRegistry | `GetOfferingAccessQuery`, `GetOfferingRosterQuery`, `GetOfferingLecturersQuery` | Row-level access, student names and who can be second or third marker. |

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
| Mark, submit | Lead or Assistant, and not the exam's second or third marker |
| Set up second marking (`review.mark`) | Lead |
| Second mark, decide (`review.mark`) | The exam's second or third marker, while they can see the batch |
| Moderate | Moderator or department head, not a contributor, and not the exam's second or third marker |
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
| `PUT batches/{id}/second-marking`, `GET batches/{id}/second-marking/markers` | Set up second marking; lecturers to choose from |
| `GET scripts/{id}/second-marking`, `PUT scripts/{id}/second-marking/answers/{answerId}` | One script's second marking; save a mark |
| `POST scripts/{id}/second-marking/finish`, `propose`, `accept`, `third-marker`, `decide` | Second marking steps |

Breaking a rule is 422, a stale row version 409, and a contributor moderating, or the wrong marker acting, 403.

Students use `api/v1/student/marks` ([student-submissions.md](student-submissions.md)).

## Offline marking

Phase 5b. A lecturer takes a batch offline from the online page; a browser on their device downloads it, marks offline,
and syncs. Plan: [phase-5b-offline-marking-plan.md](phase-5b-offline-marking-plan.md).

### Model

In the Review context (`Features/Review/Offline`), all tenant-scoped:

| Entity | What |
|---|---|
| `OfflineCheckout` | One batch review, one lecturer, one device. Status `Active`, `Expired`, `Returned` or `Revoked`, with the reason in words the lecturer understands. Holds the one-time code's hash until it is exchanged |
| `OfflineDevice` | A browser that exchanged a code: lecturer, label, SHA-256 of its device token and of its wipe report key, last seen |
| `OfflineSyncReceipt` | One applied change: checkout, idempotency key (unique per checkout), the script version it was made on and the version it produced |
| `OfflineAuditEntry` | NoticeAccepted, Downloaded, Synced (applied, conflicted, refused counts), Renewed, Revoked, Returned, WipeSent, Wiped |
| `OfflineMarkingBlock` | Lecturers `review.manage-all` has blocked; unblocking soft-deletes the row |

Codes, device tokens and wipe report keys are 32 random bytes, base64url; only their SHA-256 is stored.

### Rules

- The institution turns it on with the `review.offline-marking` setting (default off).
- Only the offering's Lead or Assistant with `review.mark`, while the batch is `Reviewing` or `Returned`, not blocked, and
  not the exam's second or third marker (second marking is online only).
  `review.manage-all` does not stand in for the role. Support sessions cannot take batches offline.
- The first download needs the notice accepted (`NoticeAccepted: true`), once per lecturer.
- One live copy per lecturer per batch. A second take is refused (409, `OfflineMarking.HeldElsewhere`) until the first is
  returned, revoked or expired, unless it sends `ReplaceOwnCopy: true`: then the lecturer's own active copy is revoked
  (audited as `Revoked` by the lecturer, reason `OfflineMarking.ReplacedByNewCopy`) and the new copy issued in the same
  save. Only the lecturer's own copies are ever in the way, so only they can be replaced.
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
its existing token for the same lecturer keeps it. A device also gets a wipe report key, once (a device registered
before wipe reports gets one at its next exchange).

### Wipe reports

Five wrong PINs delete the browser's store, device token included, so the device can no longer sync. The wipe report key
closes that gap. It is kept outside the encrypted store, and it can do one thing: `POST wipes` (anonymous, rate limited)
with the key ends every live copy on that device as `Revoked` with the reason `OfflineMarking.WipedAfterWrongPins`, sets
`WipedAt`, and writes a `Wiped` audit entry (actor: the device's lecturer) with the same words. A copy that had already
ended only has its wipe confirmed. A repeated report changes nothing and succeeds, so a browser whose answer was lost can
send it again. The key is not a device token: it reads no bundle and posts no change. Someone who steals it can only end
that device's copies early. A key from another workspace, a device token or an unknown key gets 404. Device calls send `Authorization: OfflineDevice <token>` and the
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
| `POST devices/exchange` | Anonymous, rate limited | Code for device token (and, once per device, a wipe report key) |
| `POST wipes` | Anonymous (wipe report key), rate limited | Ends the device's copies after five wrong PINs deleted them |
| `GET checkouts/{id}/bundle` | Device | Copy state, batch and every script (no batch when the copy has ended) |
| `GET checkouts/{id}/scripts/{scriptId}/pages/{n}/image` | Device | A page image |
| `POST sync` | Device | Changes (up to 500), copies to check, copies wiped; returns each outcome and each copy's state and wipe flag |
| `POST checkouts/{id}/return` | Device | Finished with the copy |

### Online screens

- `/review/batches/{id}` (Lead or Assistant, `Reviewing` or `Returned`): **Take Offline** asks for a device name, and the
  first time shows the data-protection notice to accept. It takes the copy and opens `/marking/take` with the one-time
  code and the workspace, as a full page load. The lecturer's own copies of the batch are listed with **Revoke**, which
  warns that changes not yet synced are lost. When their own copy is still active on another device (lost, broken, or
  out of reach), Take Offline says so and offers **End That Copy and Take the Batch Here**, warning that changes not
  synced there are lost. A refusal that arrives anyway (another tab took the batch) reopens the dialog with that offer. **Submit For Moderation** warns when copies are out.
- `/review/offline-marking` (`review.manage-all`, linked from `/review`): every offline copy with **Revoke**, and the
  blocked lecturers with **Block Lecturer** and **Unblock**. Blocking says it revokes the lecturer's copies.
- Take Offline shows whatever the setting; when the institution has it off the server's refusal is shown.

### Offline app

Interactive WebAssembly under `/marking` (`LE.UI.Blazor.Client`), with pages in `LE.UI.Rcl/Features/Review/Offline`:

| Route | What |
|---|---|
| `/marking/take?code=&workspace=` | Exchanges the code first (it lasts 60 seconds), sending the device token this browser already has for the workspace. Then sets a PIN (first time) or asks for it, checks the storage estimate, asks for persistent storage, and downloads the bundle and page images. The code is removed from the address bar at once |
| `/marking` | The batches on this device: expiry, changes not synced, state (`Active`, `Expired: locked, sync only`, `Revoked: wiping`), **Sync Now**, **Return** (sync, then remove), **Download** for a copy whose download did not finish, and storage used |
| `/marking/batches/{id}`, `/marking/scripts/{id}` | The Phase 5 `ReviewBatchView` and `ReviewScriptView` with `ReviewLinks.Offline`, over a local `IReviewClient`. Save mark (an override needs a reason), comments and approve. Submit, bulk approve, Use New Grade, moderation and history stay online. An expired copy is read-only |

Storage (`wwwroot/marking-store.js`): one IndexedDB database. Every record is AES-GCM encrypted (256-bit key, random
12-byte IV, the record name as associated data). The key comes from the PIN by PBKDF2 SHA-256 with 600,000 iterations and
a random salt kept in clear, is not extractable and lives only in the page's memory. A known value encrypted under the key
checks the PIN. Five wrong PINs in a row delete the database. The device token is kept inside the encrypted store, one per
copy. When the last copy leaves the device the whole store, PIN included, is deleted.

Kept in clear beside the salt, the verifier and the failed count: each device's wipe report key (`wipeKeys`: device,
workspace, key), stored right after the exchange, before the PIN. The wrong-PIN wipe moves them to `pendingWipes`, which
survives the deletion; any other wipe (the last copy left) drops them, because every copy on the device ended normally.
At start, on the `online` event and straight after the wipe, the app sends each pending report and forgets it once the
server took it or does not know the key (`OfflineWipeReports.Settled`); without a connection, or when the server is busy,
it waits for the next time. The PIN screen tells the lecturer the copies end once the device is online.

Sync runs on the browser's `online` event, on **Sync Now**, after **Keep Mine** and before **Return**. Changes go oldest
first, 500 a request, each with its idempotency key and the script's `RowVersion` when it was made. `Applied` and
`AlreadyApplied` leave the queue; `Refused` keeps the reason until dismissed; `Conflict` shows mine and theirs with
**Keep Mine** (sent again on the server's version, under a new key) and **Use Theirs**. Each copy's state renews its
expiry or ends it; an ended copy is deleted and the deletion confirmed with `WipedCheckoutIds` at the next sync.

The app calls the device endpoints through the web host at `/marking/api/...`, which passes only those routes, the
`OfflineDevice` token, `X-Tenant-Id` and `X-Frontend-Origin` to the API. The browser stays on one origin, so no CORS rule
is needed and the service worker can tell API calls from app files. The exchange's rate limit therefore sees the web
host's address, as the online pages' calls already do. The forwarder turns off the site's status code pages for its
responses: re-run as the not-found page, an empty 502 (API unreachable) would come back as a 400, and the app would
report a refusal instead of keeping the changes for later.

The service worker (`marking-sw.js`) keeps a versioned cache of the app shell (the `/marking` page, framework and static
files). It never caches `/marking/api/`, `/api/` or `/_blazor`. Raise `VERSION` when the caching rules change.

Pure rules (queue, sync results, conflicts, PIN, space, sync messages, wipe reports and the replace offer) are in `Offline/Model` and unit tested in
`tests/LE.Tests.Unit/Frontend/OfflineReview`.

The offline app uses the online app's theme (`LlanEdTheme` in the RCL). It cannot read the workspace's presentation
settings, so it shows times in the browser's own time zone with the offset (`02 Dec 2026 13:25 +03:00`), never a bare
time that could be read as the workspace's.

Browser checks: the Claude desktop app's browser pane cannot register service workers, so check the offline reload in
Chrome or Edge (cut the network in DevTools and reload `/marking`).

## Screens

In `LE.UI.Rcl/Features/Review` behind `IReviewClient`, so Phase 5b can reuse them.

- `/review`: batches, with those waiting for the user to moderate first.
- `/review/batches/{id}`: Scripts, Flagged, Second Marking, Moderation and History tabs, and the main step for the status.
- `/review/scripts/{id}`: pages beside answers. **Save And Next** (Ctrl+Enter) saves and moves to the next answer and its
  page. Moderators see it read-only with Agree and Query.
- `/review/scripts/{id}/second-marking`: the second marker's page, then both marks side by side with the step to settle them.

Completed grading runs have a **Review** link.

## Known limits

- Once a batch is locked, Intake changes such as matching a script to another student are not followed until it is
  returned or reopened.
- Offline: the wrong-PIN count is kept beside the encrypted store, so someone with the device and developer tools could
  reset it; PBKDF2 slows each guess, but a 6-digit PIN is not strong against a determined attacker with the device.
  Revoking the copy on the server still ends it at the next connection.
- Offline: a wipe report needs the device to come online again. A device that is lost, broken, or never connects leaves
  its copy active until it expires, is revoked, or the lecturer ends it with **End That Copy and Take the Batch Here**.
  The wipe report key sits in clear in IndexedDB, so anyone with the device can end its copies early (nothing more).
- Offline: the browser may clear storage it was not allowed to persist; the home page says so.
- Second marking: a lecturer who saw the marks before being chosen cannot be made to forget them, so choose the markers
  before first marking starts. Student names are shown to every marker.
- Not built: release emails, appeals, external examiners.
