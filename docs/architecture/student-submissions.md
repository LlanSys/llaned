# Student submissions

Roadmap Phase 4b. Students scan and upload their own answer PDF before a deadline; grading waits until the
window closes (or the lecturer closes it early) and then grades every submission as one run. Staff upload
(Phase 3) is unchanged. The approved plan is kept in
[phase-4b-student-submissions-plan.md](phase-4b-student-submissions-plan.md); this page describes what was built.

## Student identity

Students are roster records in AcademicRegistry. A student who signs in gets a lightweight IAM account:

- `AccountKind.Student`, with `AppUser.StudentId` naming the roster student (unique per workspace). The user name is
  `student-{studentId}`, there is no password, the roster email is the confirmed email, and the account holds no
  staff seat (`MaxUsers` counts Human accounts only).
- The workspace role **Student** (template key `student`, module `submissions`) holds only `submissions.submit`. It
  is created and assigned automatically at first sign-in. It is a protected role: administrators cannot apply the
  template, create, rename, edit or delete a role with that name, or give it to a staff account.
- The `student_id` claim is issued with the token and, like roles and permissions, re-read from the live account on
  every API request. Student APIs take the student from this claim only.
- `GetCurrentUser` gives a student account only pages in the `submissions` module, so staff pages without a
  permission floor (dashboard, tasks) stay closed to students in the UI as well as the API.

### Sign-in

| Step | Endpoint (anonymous, `TwoFactorPolicy` rate limit) |
|---|---|
| Ask for a code | `POST api/v1/iam/auth/student/request-code {registrationNumber}` |
| Enter the code | `POST api/v1/iam/auth/student/verify-code {challengeId, code}` |

The request is orchestrated in the `Submissions` application feature, outside IAM: it reads the roster student
through the named AcademicRegistry query `GetStudentForSignInQuery`, then sends the IAM command
`IssueStudentSignInCodeCommand`, which finds or creates the account, assigns the Student role and sends a Login
code through the existing `SendEmailOtp` flow. A student can sign in only with a roster email and at least one
active enrollment; a withdrawn student cannot.

**No enumeration.** Every request answers with the same instructions and an opaque 256-bit challenge. For a
registration number that cannot sign in (unknown, no email, withdrawn, or an email already used by another account
in the workspace) the challenge is a decoy that the server never stored. Verification resolves the challenge from
the cache (stored by its SHA-256 with the workspace), checks the code through the existing `VerifyEmailOtp` Login
flow (session, access token and refresh token as for any email-code sign-in; `FromStudentSignIn` replaces the
password challenge and is honoured only for student accounts) and answers "The code is wrong or has
expired" for every failure, so a decoy cannot be told from a real challenge. The masked email in the plan was left
out for the same reason. The roster page flags students without an email.

## Submission windows

A window is an intake batch with `Source = StudentSubmission` (staff batches are `StaffUpload`, the default for
existing rows). It has `OpensAt`, `DueAt` and `GraceMinutes` (0 to 120); expected scripts are the roster size.

| Rule | Behaviour |
|---|---|
| Opening | Lecturers with `intake.windows` on an offering they lead or assist (or `intake.manage-all`). One open window per exam and offering. |
| Uploads | Accepted from `OpensAt` until `DueAt + grace`. After `DueAt` they are flagged **Late**. Before opening and after grace they are refused. |
| Replacing | Each upload supersedes the student's earlier active uploads in the same commit. Superseded scripts keep their file and record for audit and are never processed further or graded. |
| Cap | 10 uploads per student per window (including replaced ones). |
| Extend | Moves `DueAt` and the grace period of an open window. |
| Close and grade now | Closes the window early. |
| Closing | `SubmissionWindowWorker` (every `Intake:Windows:PollSeconds`) closes open windows once `now >= DueAt + grace`, with the system actor. A window with uploads is submitted and follows its scripts to `ReadyForGrading`, which queues the grading run as before. A window with no uploads becomes `Closed` and is never graded. |

Staff can still upload to a window (for example a paper script); **Submit Batch** is replaced by **Close and grade
now** for windows.

## Matching a student upload

The uploading account is the authority (`MatchMethod.Account`). A booklet QR is optional, so plain paper works; when
the pages carry a booklet QR it must verify and name the same student and exam, otherwise the script raises
`QrMismatch` for the lecturer (who can assign the student or dismiss, which excludes it). A student no longer on the
active roster raises `NotOnRoster`. The duplicate-student check skips superseded scripts.

## Grading

Grading itself is unchanged: it reads only Ready scripts, so superseded and excluded scripts are left out. Late
scripts are graded; run and script-grade responses carry `IsLate` (named Intake query
`GetLateScriptsForGradingQuery`) and the pages show a **Late** chip. A lecturer can drop a late script by excluding
it through its exception, or by dismissing it before closing.

## Student API

`api/v1/student/windows` — module `submissions`, page `/student`, permission `submissions.submit`, and the live
`student_id` claim (any other account gets 403). Windows on offerings the student is not actively enrolled on, and
other workspaces' windows, are not found.

| Route | What |
|---|---|
| `GET` | One page (`page`, `pageSize`) of the open, upcoming and recently closed (60 days) windows, closed ones last, with deadline, window status (Upcoming, Open, Late, Closed) and the student's status (NotSubmitted, Received, Checking, Accepted, Problem, Excluded). |
| `GET {id}` | The window, the receipt for the upload that counts, and every upload the student made. |
| `GET {id}/receipt` | File, time, pages, size, first 12 characters of the SHA-256, status, Late. 404 before the first upload. |
| `GET {id}/booklet` | The student's own QR booklet, only while the window takes uploads (named Assessment query `GetBookletForStudentQuery`). |
| `POST {id}/script` | Multipart upload (`FileUploadPolicy`), through the same `ScriptUploadCore` as staff uploads: spool, `%PDF` check, SHA-256 (duplicates checked against the student's own uploads), page count, private storage, commit. |

When a student upload passes the virus scan, the student gets a **Script received** email (exam, file, time in UTC,
pages, short checksum and the Late flag).

### Marks

`api/v1/student/marks` has the same access rules. `GET` lists the student's released marks, including paper scripts that
staff uploaded; `GET {id}` gives one exam's total, marks per question and comments. Marks that are not released, were
reopened, or belong to someone else are not found. See [review.md](review.md).

## Screens

- `/student/sign-in`: registration number, then the code (auth layout).
- `/student`: My Exams. `/student/windows/{id}`: deadline and countdown, booklet download, upload or replace (the
  browser file is buffered before sending, as on the staff upload panel), receipt and upload history.
- `/student` also lists **My Marks**; `/student/marks/{id}` shows one exam.
- Student pages use `StudentLayout`: no staff sidebar, the student's name and Sign Out, and `PageErrorBoundary`.
  A student who opens a staff page is sent back to `/student`.
- Lecturers: New Batch has **Who Uploads** (Student Submissions needs `intake.windows`) with opening, deadline and
  grace entered in the workspace time zone; the batch page shows the window with **Extend** and **Close And Grade
  Now**, a **Missing** tab of enrolled students without an upload, and Late chips.

## Configuration

| Key | Default | Notes |
|---|---|---|
| `Intake:Windows:Enabled` | `true` | Off in the integration test host, which calls `ISubmissionWindowCloser` directly. |
| `Intake:Windows:PollSeconds` | `60` | 10 to 600. |

Student sign-in codes use the existing email OTP settings and `IEmailService` (Mailpit locally). Existing workspaces
need the `submissions` module assigned (the default workspace is seeded with it; see
[module rollout](module-rollout.md) for others), and roles created from the Intake
Lecturer or Exams Clerk templates before this phase need the template re-applied (or `intake.windows` granted) to
open windows.
