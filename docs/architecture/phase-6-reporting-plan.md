# Plan: Phase 6 Reporting

Changed while building: Excel files use Microsoft's Open XML SDK instead of ClosedXML, which conflicts with IronOCR.

## Context
LlanEd can mark, moderate and release an exam, but nothing combines a student's CATs and exam into a course result. Lecturers would have to copy marks into a spreadsheet. Phase 6 calculates results and produces marksheets as PDF, Excel and CSV, and lets configuration choose Iron Software tools.

```
Final marks (Review) ─► CAT + exam result ─► draft marksheet ─► issued marksheet ─► PDF, Excel, CSV for the ERP
```

## Three pull requests

| | Delivers |
|---|---|
| **1. Marksheets** | Reporting module, results, settings, marksheet screen, PDF, Excel and CSV |
| **2. Iron tools** | IronXL, IronPDF and IronQR as options, and the providers document |
| **3. Wider reports** | Consolidated marksheets, transcripts, grade distributions, ZIP downloads |

LlanSys/llaned#36 has merged, so each branch starts from `main`.

## Pull request 1: marksheets

### How a result is calculated
- **Only final marks count:** batches that are Final or Released in Review. Draft and AI marks are never used.
- **Total:** CAT average % × 30% + main exam % × 70%. Only the total is rounded, to the nearest whole mark (half rounds up).
- **Which exams count:** every published exam in the course offering, unless the lead lecturer leaves one out (a practice test, for example).
- **Missing mark:** shown as missing, with no total or grade. Never zero.
- **Supplementary:** replaces a failed total, capped at the pass mark. It doesn't replace a missing main exam; special exams aren't covered yet.
- **Unclear marks:** two marks for the same exam, or two main exams, are flagged and give no grade until resolved.

### Settings
- **Weights:** 30/70 for the workspace; can be changed per course or offering (0/100 for a course with no CATs).
- **Grade scales:** by programme level, and a programme can have its own (health programmes passing at 50, for example). Students with no programme use the degree scale.

| Level | Starting scale |
|---|---|
| Degree | A 70+, B 60+, C 50+, D 40+, E fail |
| Postgraduate | A 70+, B 60+, C 50+, E fail |
| Diploma, Certificate | Distinction 80+, Credit 60+, Pass 40+, Fail |

The certificate scale is my assumption; it copies the diploma one.

### Draft and issued marksheets
- A **draft** always shows current marks. Its PDF is stamped DRAFT.
- **Issuing** saves a numbered, unchangeable copy of the marks, weights and scales. The signed PDF and ERP file come only from it. A sheet with missing marks can be issued; they print as missing.
- If marks change later, the issued sheet is marked **out of date** and can be issued again as the next version.

### Who can do what

| Permission | Allows |
|---|---|
| `reporting.view` | See marksheets for offerings you teach or departments you head |
| `reporting.issue` | Lead lecturer issues; also needs `reporting.view` |
| `reporting.manage-all` | Exams officer: every offering |
| `reporting.settings` | Change weights and grade scales |

### Build

| Part | Where |
|---|---|
| Entities: `WeightingRule`, `GradeScale`, `OfferingExamExclusion`, `IssuedMarksheet`; `ResultCalculator` with no database access | new `LE.Domain/Features/Reporting` |
| `ReportingDBContext`, migration and tenant isolation | `LE.Persistence/Features/Reporting` |
| Named queries: Review `GetFinalMarksForOfferingQuery`; Assessment `GetPublishedExamsForOfferingQuery`; AcademicRegistry offering details with programme level. Reuse `GetOfferingAccessQuery` and extend the roster read | each owning context in `LE.Application` |
| `IMarksheetPdfRenderer` (QuestPDF, inside `NativePdfLock`), `ISpreadsheetWriter` (ClosedXML, MIT), CSV writer | interfaces in Application; code in `LE.Infrastructure/Features/Reporting` |
| API, client, and **Marksheets** and **Reporting settings** screens | `LE.Api`, `LE.UI.Rcl`, `LE.UI.Blazor`; row rules follow `ReviewAccessRules`, downloads follow `BookletPanel` |
| Module wiring | same places as Phase 5 (`ee48c14`): module and permission seeds, migrations, readiness, manifest, menu, role grants, context lists in tests |

- **PDF:** university, course, term, group, marks table, grade summary, page numbers, version, and signature lines for examiner, department chair and external examiner.
- **ERP file:** one general CSV: registration number, name, course code, term, group, CAT, exam, total, grade, status. University-specific layouts wait for a real ERP sample.
- **Spreadsheet safety:** text starting with `=`, `+`, `-` or `@` can't run as a formula.

**One change from the roadmap:** it says to build copies of marks from Review events. Reopening a batch raises no event, so copies could show withdrawn marks. Drafts will read Review directly, and I'll update the roadmap.

## Pull request 2: Iron tools

| Job | Setting (under `Documents`) | Empty means | Iron option |
|---|---|---|---|
| Excel | `Excel:Provider` | ClosedXML | `IronXL` |
| Marksheet PDF | `Pdf:Provider` | QuestPDF | `IronPdf` |
| Read QR codes | `QrRead:Provider` | ZXing | `IronQr` |
| Make QR codes | `QrWrite:Provider` | QRCoder | `IronQr` |

- **Key:** `Documents:Iron:LicenseKey`; if empty, the existing IronOCR key is used. Choosing an Iron tool without a valid key stops the API from starting, with an error that names the setting.
- **Unchanged:** script reading keeps `Intake:Extraction:Provider`, and exam booklets keep QuestPDF because script reading depends on their exact layout. The sign-in QR code stays QRCoder, since it's made in the web app. IronPrint is left out: it lists no Linux support.
- **Linux check first:** each Iron tool must work in the API container before I keep it. IronPDF needs Chromium and about 26 system packages, so they go behind a Docker build option that's off by default. If a tool fails or needs too much memory, I'll tell you and leave it out.
- **Document:** `docs/architecture/document-providers.md` shows each job's default, the Iron alternative, its settings and limits.

## Pull request 3: wider reports
- **Consolidated marksheet:** one programme and term, all courses. LlanEd doesn't record year of study, so it can't split by year yet.
- **Transcript:** one student, all issued results; marks and grades, or grades only.
- **Grade distribution:** students per grade, mean and pass rate for an offering.
- **ZIP:** several marksheets in one download; `Documents:Zip:Provider` chooses System.IO.Compression or IronZIP.

## Tests
- **Unit:** weights, rounding at grade boundaries, several CATs, missing marks, supplementary cap, duplicate marks, each scale, invalid scales (gaps or overlaps).
- **Integration:** tenant isolation; who can view, issue and change settings; draft marks never appear; reopening marks an issued sheet out of date; issued copies don't change; fresh install and upgrade.
- **Files:** read back the PDF, Excel and CSV and compare them with the screen; formula text is harmless.
- **Providers:** empty setting gives the default; an Iron tool without a key is refused at startup. Tests that need the real key are skipped when there isn't one.

## Verification
- **Automated, each pull request:** clean build; architecture, unit and integration suites; `Format-Code.ps1 -Check`; package policy in CI.
- **In the browser** (you sign in):
  1. Open a course with a final CAT and exam; check one student's total and grade by hand.
  2. A student without a CAT mark shows as missing, with no grade.
  3. Download the draft PDF: it says DRAFT. Issue it, then download the PDF, Excel and CSV.
  4. Reopen the batch: the issued sheet shows as out of date.
  5. Change the weights: the draft changes; the issued copy doesn't.
  6. Pull request 2: switch each Iron tool on in Docker, repeat the downloads and read a scanned booklet.

Docs updated along the way: new `docs/architecture/reporting.md`, this plan as `phase-6-reporting-plan.md`, the roadmap, `AGENTS.md` and the package and configuration guides.

I ask before pushing or opening each pull request.

## Please check with Iron Software
Not blocking: does your key cover the whole Iron Suite, and can deployed apps keep using it after the partnership year?
