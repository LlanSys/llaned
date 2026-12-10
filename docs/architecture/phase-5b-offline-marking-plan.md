# Plan: Phase 5b Offline Marking

## Context
Lecturers often mark at home or while travelling, with a weak or no connection. Phase 5 built online review
([review.md](review.md)). Phase 5b lets a lecturer take a batch offline on their own laptop or tablet, mark it in the
browser without a connection, and sync when they are back online. The `/marking` WebAssembly area and its service
worker already exist as a placeholder (Phase 0).

```
Review batch (online) ─► Take Offline ─► bundle in the browser ─► mark offline ─► sync ─► same Review rules as online
```

## Decisions

| Decision | Choice |
|---|---|
| Who may take a batch offline | The offering's Lead and Assistant lecturers, with `review.mark`, for batches that are Reviewing or Returned |
| Turning it off | Both: for the whole institution (organisation setting), and for named lecturers (Review settings) |
| How long it stays | 14 days from download. Syncing online renews it for another 14 days |
| After expiry | Changes not yet synced are kept but locked: they can be synced, not edited |
| Ending access | Wipe at the next connection, plus expiry. Unsynced changes are sent first if they are still allowed |
| Script images | Included, encrypted on the device |
| Devices | Browser only (installable web app, Chrome or Edge), mostly lecturers' own devices. A native MAUI app comes later only if needed |
| Offline actions | Save a mark, override with a reason, comment to the student, approve a script. Submitting, bulk approval and Use New Grade stay online |
| Data protection | A notice the lecturer accepts before their first download, and an audit entry for every download, sync, renewal and wipe |

**Three points to confirm**
1. **Institution default: off.** Offline copies of scripts are a data-protection choice for each institution, so an
   administrator turns it on. The demo workspace has it on.
2. **An offline PIN.** I suggested before that the encryption key would only live "while the lecturer is signed in".
   Offline there is no sign-in, so the key comes from a PIN the lecturer sets when taking a batch offline (6 digits or
   more). Opening the offline area asks for it; 5 wrong tries wipe the device copy. Without a PIN, anyone who opens the
   laptop could read the scripts.
3. **One device per batch per lecturer.** Taking a batch offline on a second device is refused until the first copy is
   synced and returned, or revoked from the Review page (revoking loses that device's unsynced changes, with a warning).

## 1. Server: offline copies (Review context)
New aggregates in `LE.Domain/Features/Review`, in `ReviewDBContext`, with a migration.

| Aggregate | Holds |
|---|---|
| `OfflineDevice` | One per lecturer per browser: a label ("Chrome on Windows"), a hashed device token, created and last seen |
| `OfflineCheckout` | One batch on one device: issued, expires, last sync, status (Active, Returned, Revoked, Expired) and the reason |
| `OfflineAuditEntry` | Append-only: NoticeAccepted, Downloaded, Synced (counts applied, conflicted, refused), Renewed, Revoked, WipeSent, Wiped |

- **Ending access.** A checkout is revoked, and the device is told to wipe it, when: the lecturer leaves the offering or
  loses `review.mark`; the account is deactivated; the lecturer is blocked from offline marking; the institution turns
  it off; or the batch leaves Reviewing or Returned (submitted, accepted, released). These are checked on every call,
  so nothing waits for an event.
- **Expiry** is checked on every call. An expired checkout can still sync once; after that it is Returned.
- **Submitting a batch** with active offline copies shows a warning on the batch page: changes not yet synced will be
  refused once it is submitted.

## 2. Server: device sign-in
The rest of the app keeps its tokens on the server, so the browser app can't use them. Offline marking gets its own:

1. On the batch page (online), **Take Offline** asks for the notice (first time only), then creates the checkout and a
   one-time code valid for 60 seconds.
2. The page opens `/marking/take?code=…`. The WebAssembly app exchanges the code for a **device token**.
3. The device token only works on the offline endpoints below, only for its own checkouts, and only while one is
   Active. It is stored hashed on the server and inside the encrypted store on the device.

Every call with it also rechecks the lecturer's live permissions and offering access, as the normal API does.

## 3. Server: API
`api/v1/review/offline`:

| Route | What |
|---|---|
| `POST checkouts` | Take a batch offline (online session); returns the one-time code |
| `POST devices/exchange` | Code for device token (anonymous, single use) |
| `GET checkouts/{id}/bundle` | The batch for offline use (device token) |
| `GET checkouts/{id}/scripts/{scriptId}/pages/{n}/image` | Page images (device token) |
| `POST sync` | Queued changes in, results and instructions out (device token) |
| `POST checkouts/{id}/return` | Finished: sync, then remove from the device |
| `GET checkouts`, `POST checkouts/{id}/revoke` | The lecturer's own copies, and every copy for `review.manage-all` |

**Bundle:** the batch, its scripts with student name and registration number, each answer's suggestion, confidence,
flags and the lecturer's current mark, each script's revision, the question maxima and the moderator's return comment.
Never other lecturers' internal data beyond what the online page shows.

**Sync:** each change has an idempotency key and the script revision it was made on. The server applies it through the
same Review commands as the online page, so every rule holds (marks within the maximum, a reason for an override,
locking, contributors for separation of duties). Each change comes back as Applied, Already Applied, Conflict (with the
server's current version) or Refused (with the reason). The response also says: renewed until a date, or wipe, and why.

## 4. Browser: the offline marking area
In `LE.UI.Blazor.Client` and `LE.UI.Rcl/Features/Review` (Interactive WebAssembly under `/marking`).

- **Storage:** IndexedDB through a small JS module. Everything is encrypted with AES-GCM (Web Crypto), with a key from
  the PIN (PBKDF2). The app asks the browser to keep the storage (`navigator.storage.persist`), shows space used, and
  checks the bundle's size against free space before downloading.
- **App shell:** the service worker caches the `/marking` app so it opens without a connection. It never caches API
  responses; bundles live only in the encrypted store.
- **Screens:**
  - `/marking`: offline batches with expiry, unsynced changes, and Sync Now.
  - `/marking/batches/{id}` and `/marking/scripts/{id}`: the Phase 5 screens, reused through an `IReviewClient` backed
    by the local store, with an Offline banner.
  - Conflicts: each one shows mine and theirs; **Keep Mine** resends on the new revision, **Use Theirs** drops mine.
- **Sync** runs when the connection comes back, and on Sync Now. A wipe instruction deletes the batch's data, and the
  device token too when no batch is left.

## 5. Settings and screens online
- **Organisation setting** `review.offline-marking` (on or off) in the existing organisation settings, with its audit.
- **Review settings** (`review.manage-all`): lecturers blocked from offline marking, and every offline copy (who, which
  batch, device, expires, last sync) with Revoke.
- **Batch page:** Take Offline, the user's copies of this batch, and the submit warning.
- **Permissions:** no new permission. Taking a batch offline needs `review.mark` and the Lead or Assistant role.

## Not in this phase
- Wiping a device that never reconnects (expiry is the backstop), and a native MAUI app.
- Moderation, release or reporting offline. Students are unaffected.
- Bulk approval, submitting, Use New Grade offline.

## Delivery
Branch `feat/phase5b-offline` from `main`; the first commit saves this plan and updates `llaned-roadmap.md`.

| Pull request | Delivers |
|---|---|
| **1. Server** | Aggregates, migration, device sign-in, bundle, sync, settings, audit, revocation and expiry; unit and integration tests |
| **2. Browser** | Encrypted store, PIN, service worker shell, offline screens, sync and conflicts, online screens; `review.md` and `AGENTS.md` |

I ask before pushing or opening each pull request. GitHub Actions is paused by billing, so each pull request lists the
checks run locally.

## Verification
- **Automated:** clean build; architecture, unit and integration suites; package policy; `Format-Code.ps1 -Check`.
  Integration tests cover: sync with every outcome, idempotent resend, stale revision, each way access ends, expiry and
  renewal, a device token used on another checkout or on a normal endpoint, and the code used twice.
- **In the browser** (`http://llaned.localhost:8191`):
  1. As the lead lecturer, turn offline marking on, take a batch offline, set a PIN.
  2. Stop the API container (the browser is now "offline"), reload `/marking`, unlock with the PIN, override two marks
     and approve a script.
  3. Meanwhile, as an assistant lecturer online, change one of the same answers.
  4. Start the API again: one change applies, one conflicts; resolve it with Keep Mine.
  5. Block the lecturer in Review settings; on the next sync the device wipes the batch.
  6. Five wrong PINs wipe the device copy.
