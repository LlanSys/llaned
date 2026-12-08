# Reporting

Roadmap Phase 6: course results from final marks, and marksheets as PDF, Excel and CSV. The approved plan is
[phase-6-reporting-plan.md](phase-6-reporting-plan.md).

## How a result is calculated

`ResultCalculator` (`LE.Domain/Features/Reporting/Results`) has no database access.

- **Marks.** Only approved scripts in Review batches that are Final or Released.
- **Total.** CAT average % × the CAT weight, plus main exam % × the rest. Only the total is rounded, half up; the CAT and
  exam parts are shown to one decimal.
- **Exams.** Every published exam of the offering, unless the lead leaves one out (`OfferingExamExclusion`).
- **Missing.** A missing mark gives no total or grade. It is never zero.
- **Supplementary.** Replaces a failed total, capped at the pass mark. It does not stand in for a missing main exam.
- **Unclear.** Two marks for one exam, or two main exams, give no grade until resolved.

## Settings

- **Weights** (`WeightingRule`): 30% CAT unless the workspace, course or offering says otherwise; the narrowest wins.
- **Grade scales** (`GradeScale`): by programme level, or a programme's own. A student with no programme uses the Degree
  scale. Starting scales are in `GradingScale`; only changed ones are stored.

## Draft and issued

A draft is worked out on every read. It reads Review directly instead of keeping a copy built from events: reopening a
batch raises no event, so a copy could show withdrawn marks.

Issuing stores an `IssuedMarksheet`: a numbered copy of the marks, weights, scales and names, which nothing changes. The
request carries the fingerprint (a SHA-256 of the results) of what the user saw; if the results differ it is refused with
409. The same fingerprint shows when the latest issued copy is out of date.

| File | Draft | Issued |
|---|---|---|
| PDF | Stamped DRAFT | Yes |
| Excel | Says DRAFT on the Details sheet | Yes |
| CSV for the university system | No | Yes |

The CSV columns are RegistrationNumber, FullName, CourseCode, Term, Group, Cat, Exam, Total, Grade and Status. CSV text
that starts like a formula gets a leading apostrophe; Excel text is written as inline strings, which never run.

## Links to other contexts

Reporting reads the others through named queries; none depends on Reporting. A failed read is an error, never a missing
mark.

| Owner | Operation | Used for |
|---|---|---|
| Review | `GetFinalMarksForOfferingQuery` | Marks |
| Assessment | `GetPublishedExamsForIntakeQuery` | Exams and their kinds |
| AcademicRegistry | `GetOfferingAccessQuery`, `GetStaffOfferingsQuery` | Row-level access and the list |
| AcademicRegistry | `GetOfferingForReportingQuery`, `GetReportingTargetsQuery` | Students and their programmes; settings choices |
| ControlPlane | `ResolveWorkspaceQuery` | The university's name |

`ReportingDBContext` holds only settings, exclusions and issued copies. `ReportingConnection` overrides the default
connection.

## Access

Module `reporting`, pages `/reporting/marksheets` and `/reporting/settings`.

| Permission | Allows |
|---|---|
| `reporting.view` | Marksheets of offerings the user lectures, or of the department they head |
| `reporting.issue` | The Lead issues and chooses which exams count; also needs `reporting.view` |
| `reporting.manage-all` | Every offering, for the permissions the user holds |
| `reporting.settings` | Weights and grade scales |

Marksheets the user cannot see are not found. `GrantReportingToMarkingRoles` gives existing roles these permissions in
the default workspace, the only one that has the module when the migration runs.

## API

`api/v1/reporting`:

| Route | What |
|---|---|
| `GET marksheets`, `GET marksheets/{offeringId}` | The list, and one draft with its issued versions |
| `POST marksheets/{offeringId}/issue` | Issue what the user saw |
| `PUT marksheets/{offeringId}/exams/{examId}` | Count an exam or leave it out |
| `GET marksheets/{offeringId}/files/{pdf, xlsx or csv}?issue=` | A file; without `issue`, the draft |
| `GET settings`, `PUT` and `DELETE` on `settings/weights` and `settings/scales` | Settings |

Breaking a rule is 422 and a stale save 409.

## Known limits

- Special exams (a first sitting on another date) are not covered.
- An exam withdrawn from publication stops counting.
- Not built yet: Iron tools as options, consolidated marksheets, transcripts, grade distributions and ZIP downloads (the
  next two pull requests), and university-specific file layouts.
