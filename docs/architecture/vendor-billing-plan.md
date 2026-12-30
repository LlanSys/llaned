# Plan: Vendor Billing And Automatic Suspension

Status: **approved** (2026-12-25). Pull requests 1 (Payments module off), 2 (usage
ledger), 3 (prices and calculation), 4 (invoices) and 5 (payments received) are built; the rest is not.

## Context

LlanSys needs to charge institutions for LlanEd, know what each one costs to serve, and stop serving those that do not
pay. Today there is no subscription, invoice or due date in the code. Suspension exists, but only as a manual, all-or-nothing
action. Grading stores an estimated AI cost; paid OCR stores none.

```
Usage and cost ─► period closes ─► price calculated ─► invoice ─► payment recorded
                                                          └─► reminders ─► restricted ─► suspended
```

Billing belongs to the ControlPlane context and the LlanSys admin side. It is separate from the existing Payments module,
which takes payments inside a client's workspace and which LlanEd does not need.

## Decisions

| # | Decision | Approved |
|---|---|---|
| 1 | Pricing model | A base fee per period that includes a number of scripts, plus a fixed price per extra script |
| 2 | Cost plus markup | Available for special contracts; never the default |
| 3 | What counts as a script | Each student script the first time LlanEd grades it successfully. Grading it again is free to the client, but its cost is still recorded |
| 4 | Overdue steps | Reminders on days 0, 7 and 14; restricted on day 21; suspended on day 45 |
| 5 | Invoice sending | Staff approve each invoice at first; a setting per client then turns on automatic sending |
| 6 | Full suspension | Staff confirm it until payments are matched automatically (pull request 7) |
| 7 | Billing period | Set per client: month, academic term or year. Terms use dates that staff enter |
| 8 | Currency | Each client is priced in KES or USD. Provider costs stay in the currency the provider charges |

The amounts (base fee, included scripts, extra-script price, target margin) are business decisions. Staff enter them on a
screen; they are never written in code.

## Seven pull requests

| | Delivers | Depends on |
|---|---|---|
| **1. Payments module off** | Closes the public payment callbacks | |
| **2. Usage ledger** | Cost of every paid AI and OCR call, and scripts counted for billing | |
| **3. Prices and calculation** | Client billing accounts, price plans, the calculation engine, margin report | 2 |
| **4. Invoices** | Drafts, approval, PDF, email, credit notes | 3 |
| **5. Payments received** | Staff record bank and mobile payments; balances and statements | 4 |
| **6. Reminders and suspension** | Overdue steps, extensions, automatic restore | 5 |
| **7. Automatic matching** | M-Pesa and Stripe payments matched to invoices | 6 |

Invoices can be sent for real after pull request 4, once the accountant's questions below are answered.

## Pull request 1: Payments module off

Four payment callbacks accept requests without sign-in. The three M-Pesa ones do not check who is calling, and turning the
module off for a workspace does not block them, because the module check covers signed-in users only.

- Add `Payments:Enabled`, default `false`. When it is false, every payment route returns 404, the reconciliation worker does
  not start, and the module is not offered to workspaces.
- Existing payment rows and tables stay.
- Role permissions left over from the module must not stop a workspace appointing or removing administrators
  ([module rollout](module-rollout.md#modules-switched-off-for-a-whole-deployment)).
- The callbacks stay off until pull request 7 replaces them with verified ones.

## Pull request 2: usage ledger

Two append-only tables in ControlPlane. Neither holds student names, registration numbers, answers or prompts.

**`UsageCostEntry`**, what LlanSys pays, one row per paid provider call:

| Field | Notes |
|---|---|
| Workspace, source type and source id | For example the script grade that caused the call |
| Idempotency key | Unique, so a retry never records the same call twice |
| Provider, model, unit, quantities | Tokens in and out, or pages |
| Unit price, price version, currency, cost | Copied at the time, so a later price change does not alter history |
| State | `Started`, `Settled` or `Unknown` |
| Provider request id, occurred at | For checking against the provider's bill |

**`BillableUnitEntry`**, what the client is charged for: workspace, unit (`script-graded`), script id, date. Unique per
workspace, unit and script, so a script is charged once however often it is graded.

A mistake is corrected by a new row that points to the original. Rows are never edited, except that a `Started` cost row
is completed once. Correction rows are described under [pull request 3](#as-built-1).

### Why not integration events

`MassTransitIntegrationEventPublisher` works only inside an IAM transaction, and with `Messaging:Enabled` false events are
dropped. Neither is acceptable for billing. Instead:

1. An `IUsageRecorder` contract, owned by ControlPlane, saves a `Started` row **before** the provider call.
2. The call is made, then the row is settled with the real quantities, whether or not the result was usable.
3. If the `Started` row cannot be saved, the call is not made and the script is retried later.
4. A row still `Started` after an hour becomes `Unknown`, carries an estimate, and appears in the margin report.

### Costs that are missed today

- **Failed grading:** when a second model call fails, the exception discards the tokens already used by the first
  (`ScriptGradingPipeline.ReadAsync`). Recording each call separately fixes this.
- **OCR:** `ScriptExtractionResult` has no usage. Textract is called once per page, so a failure on page 5 still costs four
  pages. Azure Document Intelligence is also charged by page. IronOCR and text PDFs have no charge per call; the IronOCR
  licence is a shared cost.

### Provider prices

`ProviderPrice` rows hold provider, model, unit, price, currency and start date. They replace `Grading:PricePerMTok` as the
source for the ledger. The grading cost limits (`MaxRunCostUsd`, `MonthlyBudgetUsd`) keep working and read the same prices, so
there is one price list. A paid call with no price is recorded with its quantities and flagged, never priced at zero.

### Counting scripts

The grading processor adds the billable row after a script is graded. A daily check on each deployment compares graded
scripts with billable rows and adds any missing ones. Existing grades are imported as historical estimates and are never
invoiced.

Demo and platform workspaces have costs recorded but are never charged.

### As built

- `IUsageMeter` wraps each paid call: grading through `MeteredGradingModel`, Textract per page, Azure per document. The `Fake`
  model, IronOCR and text PDFs are not recorded.
- A call the provider refused is settled at zero. A timeout, a dropped connection or a server error may have been charged, so
  it stays `Started` and becomes `Unknown` after an hour.
- The database migration writes the date counting began. Scripts graded before it are marked historical.
- A script whose reading the model refused, or could not be used, is not counted for the client. Its cost is recorded.
- `UsageLedgerWorker` closes lost calls hourly and compares graded scripts with the ledger one minute after start, then
  daily. It covers active workspaces only; a suspended one is caught up when it is active again.
- The daily comparison restores missing grading costs from the grade. It cannot restore missing OCR costs, because no other
  record holds them; for those calls, the row saved before the call is the safeguard.

**Check against the provider bills:**

- Claude on Bedrock costs 10% more on a regional endpoint than on the global one. A plain `anthropic.` model id does not show
  which is used; the ledger assumes global.
- Page prices are for the first million pages a month. Cheaper rates above that are not applied.
- Prices for Textract and Nova are the `us-east-1` ones. Another region may differ.
- A provider library may retry inside one call. The ledger sees one call.

## Pull request 3: prices and calculation

| Entity | Purpose |
|---|---|
| `BillingAccount` | Who pays: legal name, tax PIN, billing emails, currency, payment days, period, automatic sending |
| `BillingAccountWorkspace` | Workspaces the account pays for. A workspace has one paying account at a time |
| `PricePlan`, `PricePlanVersion` | Base fee, included scripts, extra-script price, minimum. A published version never changes |
| `AccountPlan` | The plan version a client is on, from which date, with any agreed discount |
| `BillingPeriod` | Start, end and state: `Open`, `Closing`, `Closed` |

`Tenant.CustomerReference` is printed on invoices but does not link workspaces: it is not unique and never grants anything.
Staff link workspaces to an account explicitly. `SubscriptionTier` stays a label and sets no price.

### The calculation engine

A pure class with no database access, like `ResultCalculator` in Reporting. The same inputs always give the same lines.

1. Base fee for the period, reduced by days when a client joins or leaves part-way.
2. Extra scripts = scripts counted − scripts included, never below zero, × price.
3. Raise to the minimum charge, if there is one.
4. Take off the discount.
5. Add tax by the line's tax code.
6. Round each line to the currency's smallest unit, half away from zero; the total is the sum of the rounded lines.

*Example with made-up figures:* base fee KES 100,000 including 2,000 scripts, KES 40 per extra script, 2,600 scripts graded.
Extra: 600 × 40 = 24,000. Subtotal: KES 124,000 before tax.

For a **cost-plus** contract, the usage line is the settled cost × (1 + markup). Markup and margin are different: a 50%
markup on a cost of 100 gives a price of 150, which is a 33.3% margin. The screen shows both. `Unknown` costs are never
charged to a client.

Exchange rates are entered by staff for each period with their source and date, and are fixed when the invoice is issued.

### Margin report

For LlanSys staff only: income, AI and OCR cost, share of shared costs, and margin for each client, with a warning below the
target. Staff enter two figures monthly:

- **Shared costs** (hosting, storage, email, licences), divided by scripts graded.
- **Actual provider bills**, shown against the ledger total. A difference above a set percentage is flagged.

Costs, markups and margins never appear in a client's workspace, invoice or email.

### As built

**Screens:** Control Panel > Billing holds accounts, price plans, tax rates, exchange rates, graded scripts and history. Costs
And Margins holds the margin report, monthly costs, paid calls and provider prices.

**Days and periods**

- Billing days are days in Nairobi. A script graded at 21:00 UTC on 31 March belongs to April.
- A month is a calendar month. A year is twelve months from the first day of the month the client joined. Both open by
  themselves from the client's first plan, when the plan is assigned and then hourly. Staff enter the dates of a term.
- The plan in force on a period's first day prices the whole period. A client that joins part-way through uses its first plan.
  Any later plan that starts during a period applies from the next one.
- Joining or leaving part-way reduces the base fee only. The included scripts and the minimum charge are not reduced.
- A period is `Open` until it has a draft, then `Closing`, and `Closed` once its invoice is issued. Changes to workspaces, plans
  or dates that touch a closing or closed period are refused. Ending a contract removes the open months or years after it.

**Prices**

- A plan version is published when it is saved and never changes. Clients stay on their version until staff assign another.
- An account and its plan share a currency and a kind of period. Both are fixed once the account has a plan.
- A period uses the latest exchange rate and tax rate dated on or before its last day, or today while it is running. Rates are
  fixed on the invoice.
- Anything missing (plan, tax code, tax rate, exchange rate) is listed as a problem on the preview. It is never treated as zero.

**Corrections**

- Correcting a cost adds a reversal and the right cost, both dated when the call was made, so they stay in its period. Entering
  the real cost of an `Unknown` call settles it.
- A correction in an invoiced period is charged or given back on the client's next invoice. It is refused once the period ended
  more than 366 days ago.
- Reversing a script stops it being charged; reversing it again charges it. Each entry is corrected at most once.
- Rates, prices and monthly costs are never edited. A later entry for the same day or month replaces an earlier one, which stays
  readable. A provider price needs a new start date.

**Margin report**

- One row for each billing period that touches the month, covering the whole period, so a termly client shows its term. Income
  has no tax in it.
- Shared costs are divided by all scripts graded in each calendar month, including those of Demo and unbilled workspaces.
- Workspaces with usage that no account pays for are listed separately.
- Provider bills are compared by UTC month, as providers bill. `Billing:ProviderBillTolerancePercent` (default 5) sets when a
  difference is flagged.

**Permissions:** `manage_billing_prices` also covers accounts, workspaces, terms and corrections. Only someone who holds a
permission can grant it, so the migration gives the three new ones to staff who already manage platform staff. The last three
permissions in the [Access](#access) table arrive with the pull requests that use them.

The margin report calculates from the ledger, not from invoices, so it can differ from an invoice until late usage is charged.

## Pull request 4: invoices

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Approved: Staff approve, or automatic sending is on
    Draft --> Discarded: Staff discard with a reason
    Approved --> Issued: Numbered and frozen
    Issued --> PartlyPaid
    Issued --> Paid
    PartlyPaid --> Paid
    Issued --> Credited: Full credit note
    PartlyPaid --> Paid: Credit note for the balance
    Paid --> Issued: Payments reversed or taken off
```

- **Closing a period:** a worker waits two days after the period ends for late records, then calculates and creates the draft.
  Usage that arrives later goes on the next invoice as an adjustment.
- **Issuing** freezes the lines, prices, exchange rate, tax and client details. Nothing on an issued invoice is edited;
  mistakes are fixed with a credit note that names the original.
- **Numbers** have no gaps. They come from a counter row locked in the issuing transaction, not a database sequence, which
  skips numbers when a transaction rolls back.
- **PDF** uses QuestPDF inside the existing `NativePdfLock`. The stored file and its checksum are what the client received.
- **Email:** `SendEmailRequest` has no attachments today, so it gains them. Sending is a saved job with retries, separate from
  issuing, so an email failure never creates a second invoice.
- **Automatic sending** still holds an invoice for staff when the total is more than 50% different from the last one, a
  price or tax code is missing, or the ledger has unresolved records.

### Tax

Tax rates and codes are data with start dates, not constants. Issuing goes through an `ITaxInvoiceProvider` contract:

| Provider | Behaviour |
|---|---|
| `None` | Allowed in Development and tests only |
| `Manual` | Staff raise the invoice in KRA's eTIMS or the accounting system and enter its reference before sending |
| `Etims` | Direct connection. Built only if the accountant advises it |

KRA offers system-to-system connection to eTIMS through OSCU or VSCU, and requires certification before integrating
([KRA](https://www.kra.go.ke/business/etims-electronic-tax-invoice-management-system/learn-about-etims/etims-system-to-system-integration)).
`Manual` therefore comes first, so certification does not hold up billing.

### As built

**Screens:** Control Panel > Billing > Invoices lists every invoice and credit note; an account's page lists its own. An invoice's
page shows its lines, what to check, its emails, and the actions open to staff with `control_plane.issue_invoices`.

**Drafts**

- `InvoiceWorker` makes the draft after two full days. Staff can make it as soon as the period has ended.
- A draft can be calculated again. Approving it needs the version that was read, and is refused while something is missing (plan,
  tax rate, exchange rate) or the total is below zero.
- Discarding or crediting an invoice reopens its period, which then waits for staff: the worker does not invoice it again.
- Late usage: every invoice of the last 366 days is calculated again at its own exchange rate. The difference is one adjustment
  line on the next draft, taxed, without a discount or minimum. It is charged once, also when that period is credited and
  invoiced again.
- Usage that arrives after a client's last invoice is not billed by anything. Staff must invoice it outside LlanEd.

**Issuing**

- The number, PDF, emails to send and history are saved together with the `InvoiceCounters` row. When two hosts take the same
  number, one starts again, so there are no gaps. Numbers look like `INV-000001` and `CN-000001`.
- The PDF and its SHA-256 checksum are in the database, so they are saved, backed up and restored with the invoice.
- Database triggers refuse to change or delete an issued invoice, its lines or its PDF, whatever the code does. Only its state
  may move.
- A credit note takes back what is left to pay. That is the whole invoice unless part of it was paid (see pull request 5).
- `None` marks the PDF as a test document, and the API refuses to start with it outside Development.
- With `Manual`, an approved invoice waits until staff enter the reference, also for a client with automatic sending.
- Nothing is issued until the seller's name and address are set (`Billing:Seller`).

**Email**

- One saved job per billing address. It is tried 7 times over about 33 hours, then shows as `Failed`; staff can send it again.
- A host that stops between sending and saving causes that one email to be sent twice. The invoice is never duplicated.

**Automatic sending** also holds a client's first invoice, and one with nothing to pay.

## Pull request 5: payments received

- Staff record the amount, date, method, bank or M-Pesa reference and the invoices it covers. The same method and reference
  cannot be recorded twice.
- Part payments, one payment for several invoices, and overpayments (kept as credit) are supported.
- **Tax withheld by the client** is its own entry with a certificate reference. Without it, a client that lawfully paid net of
  tax would look overdue and be suspended.
- A wrong entry is reversed by a new entry with a reason, never deleted.
- Clients can be sent a statement. A billing page inside the client's workspace is left out for now.

### As built

**Screens:** Control Panel > Billing > Payments lists every entry. An account's page shows what the client owes, how much of it is
overdue, its credit, its payments and the last five statements. An invoice's page shows what is paid and left to pay. Recording needs
`control_plane.record_payments`.

**Payments**

- Methods: bank transfer, M-Pesa, cheque, and tax withheld. The amount is in the account's currency.
- A reference is compared without spaces and without regard to case, across all clients. A cheque needs the bank's name with its
  number, because two banks can use the same number.
- What an invoice was paid is always added up from the entries. No total is stored, because an issued invoice cannot change.
- Tax withheld must be shared in full between the invoices it was withheld from.
- A reversal is a second entry with the opposite amount, dated the day it is made. The invoices are owed again, and the reference
  can be recorded once more.
- Every change gives the account a new version, so two people cannot spend the same money twice. Database triggers refuse to edit
  or delete payments, their shares and statements.

**Credit**

- Unused money pays the client's next invoice when it is issued, oldest payment first. The PDF and email then show what is left.
  Staff can also use it on an open invoice.
- LlanEd does not record refunds. Money sent back to a client must be handled outside it for now.

**Credit notes after a payment**

- On a partly paid invoice the credit note takes back only the balance, with its share of the tax. The invoice becomes `Paid`, not
  `Credited`: the paid part is still a charge. Its period stays closed and the balance is not charged again.
- To correct a paid invoice, staff first take its payments off. The money becomes credit, and it pays the corrected invoice when
  that one is issued.

**Statements** list invoices, credit notes and payments between two days, with the balance before and after, and what is still to
pay. The PDF that was emailed is kept.

**Two people:** the dialogs warn someone who records a payment after issuing that client's credit notes, or the reverse.

## Pull request 6: reminders and automatic suspension

Days count from the due date in `Africa/Nairobi`, and are settings per price plan.

| Days overdue | Step | Effect |
|---|---|---|
| -7 | Notice | Email that payment is due |
| 0, 7, 14 | Reminder | Email to the billing contacts; day 14 states the restriction date |
| 21 | **Restricted** | No new batches or submission windows and no new AI grading. A banner for workspace administrators |
| 38 | Final notice | Email with the suspension date |
| 45 | **Suspended** | The existing full suspension |

While **Restricted**, these continue: sign-in, submission windows already open and the grading of what they receive, marking,
moderation, releasing marks, reports and downloads. This gives the client time to finish and export its results.

### Rules

- **Restricted is a separate billing field, not a new `TenantStatus`.** Many checks require `Active`, so a new status would
  block everything. The check goes in `CreateBatchCommand`, `StartGradingRunCommand`, `ResumeGradingRunCommand` and the
  single-script regrade, through one platform contract. Runs already in progress finish.
- **Each step requires the one before.** If the worker was off for a month, it sends the missed notice and waits; it never
  jumps to suspension. A step also waits if its notice could not be sent.
- **Exams are protected.** Suspension waits while a submission window is open, for at most 14 days. After that, staff decide.
- **The deployment that hosts the workspace carries out the suspension**, because only it can see that client's open windows.
  This follows the module rollout worker's pattern.
- **Extensions:** staff can hold all steps until a date with a reason. A disputed invoice is held the same way.
- **The reason is stored.** Payment lifts only a suspension made for non-payment. A workspace also suspended by staff for
  another reason stays suspended.
- **Restore is automatic** once all overdue invoices are settled. It uses `ActivateTenantCommand`, so users sign in again. If
  that command refuses (a closed KYC case, for example), staff get a task.
- **No data is deleted for non-payment.** Suspension does not record the end of the relationship, so it starts no KYC
  retention clock.
- **A client paying for several workspaces** has the steps applied to all of them.
- **Emergency stop:** `Billing:EnforcementEnabled` turns off restricting and suspending everywhere; reminders continue. It
  ships as `false`.

## Pull request 7: automatic matching

- New callbacks on the LlanSys side, not the old workspace ones. The invoice number is the payment reference.
- Each callback proves its sender: Stripe by signature; M-Pesa by a secret in the registered address, an address allow-list,
  and a status query to Safaricom before the money counts.
- The amount and currency are checked. Anything that does not match exactly goes to a staff list, not to an invoice.
- Problems found in the old code are not carried over: an unmatched confirmation creating a successful payment, no amount
  check, errors reported as accepted, and Stripe sessions marked paid without checking `payment_status`.
- Tested live with small real payments before decision 6 is relaxed.

No card or bank details are stored in LlanEd.

## Access

New platform permissions, held only by LlanSys staff. Workspace roles can never grant them.

| Permission | Allows |
|---|---|
| `control_plane.view_billing` | See accounts, usage, invoices and payments |
| `control_plane.view_billing_margins` | See costs, markups and margins |
| `control_plane.manage_billing_prices` | Change accounts, plans, provider prices, tax codes and exchange rates, and correct the ledger |
| `control_plane.issue_invoices` | Approve, issue, credit and send |
| `control_plane.record_payments` | Record and reverse payments, use credit and send statements |
| `control_plane.manage_billing_enforcement` | Extensions, holds and confirming suspension |

Every change stores who, when and why. The person who records a payment should not be the one who issues credit notes; a
warning shows when they are the same, because a small team may have no choice.

## Build

| Part | Where |
|---|---|
| Entities and `InvoiceCalculator` | `LE.Domain/Features/ControlPlane/Billing` |
| Tables in the existing `ControlPlaneDBContext`, one migration per pull request | `LE.Persistence/Features/ControlPlane` |
| Commands, queries, `IUsageRecorder`, `IBillingAccess` | `LE.Application/Features/ControlPlane/Billing` |
| Workers, PDF, tax providers | `LE.Infrastructure/Features/ControlPlane/Billing` |
| API and screens: Accounts, Plans, Invoices, Payments, Margins | `LE.Api`, `LE.UI.Blazor`, under Control Panel |

- **Workers** save an expiring lease on each job, so several API copies cannot invoice or suspend twice.
- **Azure:** `containerapps.bicep` allows zero running copies, and no worker runs then. The API needs `minReplicas: 1` before
  billing goes live, which adds a small constant hosting cost.
- **Backups:** billing records must be covered by a tested backup and restore before real invoices are issued.

## Tests

- **Unit:** included scripts, minimums, discounts, part periods, rounding, tax, markup against margin, exchange rates, and each
  overdue step, including a worker that was off for weeks.
- **Integration:** retries never double-charge; a failed second call still records the first; two workers create one invoice;
  numbers have no gaps after a rollback; issued invoices cannot change; a client cannot see billing data; payment lifts only a
  billing suspension; suspension waits for an open window.
- **Restricted:** new batches and grading are refused, while an open window still accepts uploads and marks can be released.
- **Migrations:** fresh install and upgrade.

## Verification

Each pull request: clean build, architecture, unit and integration tests, format and package checks. Then in the browser, on
a test client with a short period and shortened overdue days:

1. Grade scripts and compare the ledger with the grading run's tokens.
2. Close the period and check the invoice by hand.
3. Issue it and read the emailed PDF in Mailpit.
4. Let it go overdue and watch each step.
5. Record the payment and confirm access returns.

Before the first real invoice, compare one month of the ledger with the actual AWS bill.

## Questions for the accountant

These do not hold up the build. They must be answered before the first real invoice is issued.

1. Is LlanSys registered for VAT, and which rate applies to LlanEd for universities in Kenya and abroad?
2. Must every invoice go through eTIMS, and is entering it manually acceptable at our volume?
3. Do clients withhold income tax or VAT from our invoices, and what proof should we record?
4. Does the invoice number come from LlanEd, eTIMS or the accounting system?
5. How long must invoices and payment records be kept?

Suspension steps, notice periods and price changes must also match the signed client contract. Have a lawyer check that the
contract allows restriction and suspension for non-payment.

## Left out

Client self-service sign-up and plan changes, card payments saved for automatic charging, late fees and interest, a full
accounting ledger, and billing for other LlanSys products.
