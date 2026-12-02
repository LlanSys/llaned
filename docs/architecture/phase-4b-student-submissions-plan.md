# Plan: Phase 4b — Student self-upload with submission windows

> Status: approved plan for roadmap Phase 4b, implemented on `feat/phase4b-student-submissions` (2026-12-02),
> not yet merged. Kept verbatim as the reference record of what was planned. Where the build differs,
> [student-submissions.md](student-submissions.md), [intake.md](intake.md) and the [roadmap](llaned-roadmap.md)
> Phase 4b entry describe what was built.

## Context
Today only staff upload scripts (Intake, Phase 3), and grading starts when a batch is ready (Phase 4). The user wants students to scan and upload their own answer PDF before a deadline. Grading should wait until the window closes, or until a lecturer clicks "Grade submissions", and then grade every submission as one parallel run. Staff upload stays as it is. Whole-class scan splitting is out of scope.

**Decisions made with the user:**

| Decision | Choice |
|---|---|
| Sign-in | Email code with an automatic account: registration number, then a one-time code to the roster email, then a lightweight student account created on first sign-in |
| Late uploads | Optional grace period: uploads in the grace period are accepted and flagged **Late**; after it they are refused |
| Re-uploads | The latest upload before the deadline replaces the earlier ones, which are kept for audit and not graded |
| Booklets | Students can download their own QR booklet while the window is open |

**What the codebase gives us today:**
- Students are roster records only. `Student` has no link to a user, and there is no student role, page or layout. See `docs/architecture/academic-registry.md:37`.
- Email OTP sign-in already exists and issues a full session for `Purpose = "Login"`:
  - `SendEmailOtp`
  - `VerifyEmailOtp` (`Infrastructure/.../IAM/AspNetCoreIdentity/CommandHandlers/VerifyEmailOtp.cs`)
  - `AuthController` `auth/...email-otp`
- Intake already scans, matches and reads uploads:
  - `IntakeBatch` with `Submit` / `Reevaluate`, which raises `BatchReadyForGradingEvent`
  - `UploadScriptHandler`
  - `IntakeScriptProcessor`
- Grading auto-starts from `BatchReadyForGradingHandler` → `GradingRunFactory`, which grades in parallel up to `MaxParallelCalls`.

Save this approved plan as `docs/architecture/phase-4b-student-submissions-plan.md` in the first commit, and add a Phase 4b entry to `llaned-roadmap.md`.

## 1. Student identity (IAM plus AcademicRegistry, through named queries only)
- **`AccountKind.Student`** is a new kind of account. `AppUser` gets `StudentId` (a plain Guid, set only for students). The IAM migration adds a unique index on (TenantId, StudentId).
- **AcademicRegistry queries:**
  - `GetStudentForSignInQuery(registrationNumber)` → `{StudentId, FullName, Email?}`, reading live.
  - `GetStudentEnrollmentsQuery(studentId)` → the student's Active offerings.
- **Sign-in endpoints** (anonymous, rate-limited with the existing `TwoFactorPolicy`):
  - `POST auth/student/request-code {registrationNumber}`:
    - Finds the student and requires a roster email.
    - Finds or creates the student account (email confirmed, since the roster is the authority) and assigns the tenant's **Student** role.
    - Sends a Login OTP through the existing `SendEmailOtp` path.
  - The response is always the same, with a masked email when one exists. It never reveals whether a registration number exists (no enumeration).
  - Verify uses the existing `auth/verify-email-otp`, so session and JWT creation are reused.
  - Students without an email see a fixed message ("Ask your lecturer to add your email to the roster"). The roster screen flags students with no email.
- **Withdrawn or deleted students:** no student account can be provisioned for them, and sign-in fails.
- **Claims:** a `student_id` claim from `ClaimsService` when `Kind == Student`.
- **Permissions:**
  - New permission `submissions.submit`; no staff permissions for students.
  - New role template `student` (`submissions.submit`), applied automatically and not delegable.
  - New module `submissions`.
  - Paired ControlPlane and IAM migrations, following `20261201045417_GradingModule` and `20261201045451_GradingModule`.
- **Staff permission:** `intake.windows` to open, extend and close windows, added to the Intake Lecturer and Exams Clerk templates.

## 2. Submission windows (Intake domain)
- **`IntakeBatch` gets `Source`:** `StaffUpload` (the default; existing behaviour unchanged) or `StudentSubmission`.
- **Window fields:** `OpensAt`, `DueAt` (DateTimeOffset) and `GraceMinutes` (0 to 120). Shown in the tenant zone through `PresentationPreferences`.
- **`AcceptsUploads`:**
  - Staff batch: `Open`.
  - Student batch: `Open`, at or after `OpensAt`, and before `DueAt + Grace`.
- **Window rules:**
  - Lecturers can extend `DueAt` while the batch is Open.
  - "Close and grade now" calls `Submit` early.
  - One student window per exam and offering at a time.
- **`Script` gets:**
  - `SubmittedByStudentId?`
  - `IsLate` (uploaded after `DueAt`)
  - `MatchMethod.Account` for student uploads
  - `ScriptStatus.Superseded`, which is excluded from grading and from batch completion like `Excluded`
- **Matching a student upload:**
  - The account's student is the authority.
  - If the PDF has a booklet QR, it must name the same student and exam, or a `QrMismatch` exception is raised for the lecturer. No QR is fine for plain paper.
- **Replacing an upload:** a new upload from the same student calls `Supersede()` on the previous active script. Its file stays in storage for audit. `DuplicateStudent` no longer fires for superseded scripts.
- **Upload limits:**
  - At most 10 uploads per student per window; after that it's refused and the lecturer can reopen.
  - The existing size, page, PDF and ClamAV checks all apply unchanged.

## 3. Closing and grading
- **`SubmissionWindowWorker`** follows the `BackgroundService` + `PeriodicTimer` + `IModuleTenantDirectory` pattern of `IntakeProcessingWorker`. It runs every minute.
- When `now >= DueAt + Grace` on an Open student batch, it calls `Submit(SystemActor)`.
- From there the existing `Reevaluate` → `BatchReadyForGradingEvent` → `BatchReadyForGradingHandler` path auto-grades in parallel. Grading itself doesn't change.
- **"Close and grade now"** submits early, and the same path follows.
- **No submissions:** a window with no submissions closes as empty (a new `Closed` path, since `Submit` needs at least one script) and no run is created.
- **Late scripts** are graded, and the run and script pages show a **Late** chip. The lecturer can exclude a late script with the existing Dismiss.

## 4. Student API and UI
- **API** at `api/v1/student/...`, with `[RequirePermission(submissions.submit)]`. The student comes from the `student_id` claim, never from the request.
  - `GET windows`: open and recent windows for the student's active enrolments, with status (not submitted, received, checking, accepted, problem, late) and deadline.
  - `GET windows/{id}/booklet`: the student's own QR booklet. It reuses `QuestPdfBookletRenderer` for one student, only while the window is open.
  - `POST windows/{id}/script`: upload. It reuses the upload pipeline through a new `SubmitStudentScriptCommand` and the shared upload core extracted from `UploadScriptHandler`.
  - `GET windows/{id}/receipt`: the receipt (file name, time, pages, short checksum, status, Late).
- **Student pages** (RCL plus Blazor host adapters):
  - A new `StudentLayout` with no staff sidebar and a simple header: student name and Sign out.
  - `/student/sign-in`: registration number, then code.
  - `/student`: my exams.
  - `/student/windows/{id}`: deadline countdown, booklet download, upload (the buffered upload from `ScriptUploadPanel`), receipt, Replace button.
  - The page error boundary is applied.
  - Routing keeps students out of staff pages: student accounts get no staff page claims.
- **Email receipt:** sent to the roster email through `IEmailService` when an upload is accepted (passes the virus scan), showing time, file and Late.
- **Lecturer UI:**
  - The New Batch dialog gets a "Student submissions" option with opens, due and grace fields.
  - The batch page shows the window, a countdown, **Extend** and **Close and grade now**.
  - A **Missing** tab lists enrolled students who haven't submitted.
  - Late chips appear on scripts and grades.

## 5. Tests
- **Unit:**
  - window acceptance (before open, on time, grace, late, after grace)
  - replacement and superseding
  - QR versus account match
  - the upload cap
  - no enumeration on request-code
  - empty-window close
  - the worker closing due windows
- **Integration:**
  - student sign-in through the OTP code (Mailpit/fake email)
  - student upload → scan → match by account → window closes → BatchReadyForGrading → grading run (Fake provider)
  - re-upload supersedes
  - grace-period upload flagged Late
  - after-grace upload refused
  - a student can't see another offering's window, another student's receipt or any staff route (404/403)
  - tenant isolation
  - the existing staff upload flow is unchanged
- **Architecture:**
  - no new `ContextDependencyTests` exceptions
  - one public type per file
  - the full architecture suite
  - unit tests on Linux, which CI now guards with blame crash detection

## Delivery
Branch `feat/phase4b-student-submissions` from `main`. Commits:
1. plan doc, roadmap, student identity (IAM, queries, sign-in, permission, module, migrations);
2. window domain, migration and worker;
3. student API, upload reuse, booklet, receipts and email;
4. student UI and lecturer window UI;
5. tests and docs (`intake.md` and a new `student-submissions.md`).

An implementation agent builds it, as in Phase 4. Then I review it, rerun every suite on Windows and Linux, and migrate the local stack.

## Verification
- **Automated:** build with 0 errors; architecture, unit (Windows and Linux) and integration suites pass; package policy and format clean.
- **Local, in the browser:**
  1. Give a roster student an email.
  2. Open a student window that closes in about 10 minutes, with a 5-minute grace period.
  3. As the student, request a code at `/student/sign-in`, read it in Mailpit (localhost:8030 by default; 8040 when LlanEd runs in port slot 1, see docs/development/workstation-endpoints.md), sign in and download the booklet.
  4. Upload Jane's pen-written script, then replace it; the receipt and email appear.
  5. Upload during the grace period; it's flagged Late.
  6. After the grace period, uploads are refused.
  7. The worker closes the window, and a grading run grades with Nova (or Fake).
  8. The lecturer sees the Missing tab, the Late chip and the grades.
  9. Staff upload still works, and a student can't open `/intake/batches` or `/grading/runs`.
