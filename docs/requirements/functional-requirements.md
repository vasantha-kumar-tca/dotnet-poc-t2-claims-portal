# ClaimTrack — Functional Requirements

| | |
|---|---|
| **Status** | Draft v0.5, for review |
| **Owner** | Vasantha Kumar |
| **Last updated** | 2026-12-23 |
| **Related** | [Database ER diagram](../db/er-diagram.md) |

---

## 1. Purpose and scope

ClaimTrack is an internal tool for a healthcare provider's billing team. It tracks medical claims sent to insurers (payers), records the denials payers send back, supports appeals, and reports on denial rates and accounts receivable (A/R).

### In scope

- Payer administration
- Claims list with status updates
- Creating claims (screen and API)
- Editing and deleting claims (API only)
- Work queue with claim detail
- Denial and appeal recording
- Sign-in with role-based access
- Denial and A/R reports with export
- Adding patients through the API

### Out of scope

- Electronic claim submission or remittance (EDI)
- Payment posting and adjustments
- Patient registration screens
- Access for insurers or patients (internal users only)
- Real patient data (all data is synthetic)

---

## 2. Users and roles

| Role | Description |
|---|---|
| **Biller** | Billing staff member who works the claims assigned to them |
| **Supervisor** | Billing team lead; can do everything a Biller can, plus administration and reports |

Each user has one role.

---

## 3. Claim statuses

| Status | Meaning |
|---|---|
| **Submitted** | Sent to the payer, awaiting a decision |
| **Denied** | The payer refused payment |
| **Appealed** | An appeal against the denial has been filed |
| **Paid** | Payment received (final) |
| **WrittenOff** | Balance closed as uncollectable (final) |

### Allowed changes

```mermaid
stateDiagram-v2
    [*] --> Submitted : claim created
    Submitted --> Paid
    Submitted --> Denied : denial recorded
    Denied --> Appealed : appeal filed
    Denied --> WrittenOff : Supervisor only
    Appealed --> Paid : appeal won
    Appealed --> Denied : appeal lost
    Paid --> [*]
    WrittenOff --> [*]
```

| From | To | Who | Input required |
|---|---|---|---|
| Submitted | Paid | Biller, Supervisor | Paid amount |
| Submitted | Denied | Biller, Supervisor | Denial details (F5) |
| Denied | Appealed | Biller, Supervisor | Appeal details (F5) |
| Denied | WrittenOff | Supervisor | — |
| Appealed | Paid | Biller, Supervisor | Appeal outcome "Won", paid amount |
| Appealed | Denied | Biller, Supervisor | Appeal outcome "Lost" |

Any other change is rejected with a message. Paid and WrittenOff can't be changed.

---

## 4. Features

### F1. Payer admin

Supervisors maintain the list of payers.

| ID | Requirement |
|---|---|
| F1.1 | List payers with code, name, type, phone, appeal window and active flag. |
| F1.2 | Create a payer. |
| F1.3 | Edit a payer. |
| F1.4 | Fields: code (required, max 10, unique), name (required, max 100, unique), type (Commercial, Medicare, Medicaid or Other), phone (optional), appeal window in days (1–365, default 60), active. |
| F1.5 | Validation errors appear next to the field before the form is submitted, and again if the server rejects it. |
| F1.6 | If another user saved the same payer after it was opened, the save is refused and the user is asked to reload. |
| F1.7 | Delete a payer that has no patients or claims. Otherwise the delete is refused, and the user is told to deactivate the payer instead. |

**Acceptance:** A Supervisor can add a payer, see it in the list, edit it and see the change. A duplicate code shows an error on the code field.

### F2. Claim status update without page reload

| ID | Requirement |
|---|---|
| F2.1 | In the claims list, a Supervisor can change a claim's status to any allowed next status (section 3) that doesn't need the denial form: Paid and WrittenOff. |
| F2.2 | The change is saved without reloading the page, and only that claim's row is refreshed. |
| F2.3 | If the change isn't allowed, or the save fails, a message is shown and the row keeps its previous status. |

**Acceptance:** Marking a Submitted claim as Paid updates the row in place, and the page doesn't reload.

### F3. Claims grid

| ID | Requirement |
|---|---|
| F3.1 | Show all claims with claim number, patient name, payer, service date, submitted date, billed, paid, balance, status and assigned biller. |
| F3.2 | Paging with 20, 50 or 100 rows per page. Only the current page is fetched from the server. |
| F3.3 | Sort by any column; filter by status, payer and submitted date range. |
| F3.4 | Group by payer or status, with billed and balance totals per group. |
| F3.5 | Export the current filtered view to Excel. |

**Acceptance:** With 500 claims, moving to page 3 loads only that page's rows, and filtering by one payer shows only that payer's claims.

### F4. Work queue and claim detail

| ID | Requirement |
|---|---|
| F4.1 | A Biller sees the open claims (Submitted, Denied, Appealed) assigned to them. A Supervisor sees all open claims. |
| F4.2 | Order: Denied claims by nearest appeal deadline first, then other claims oldest first. |
| F4.3 | Filter by status and payer; search by claim number or patient name. Results are paged. |
| F4.4 | Denied claims whose appeal deadline has passed are visibly flagged. |
| F4.5 | Opening a claim shows its detail: claim number, patient (name, MRN, date of birth), payer, dates, billed, paid, balance, status and assigned biller. |
| F4.6 | The detail lists the claim's denials (newest first), each with its appeals (newest first). |
| F4.7 | The detail offers only the actions allowed for the claim's status and the user's role. |

**Acceptance:** A Biller signed in sees only their open claims. Opening one shows its denials, and Paid claims never appear.

### F5. Create and appeal a denial

| ID | Requirement |
|---|---|
| F5.1 | **Create denial** on a Submitted claim: reason code (required, e.g. CO-16), denied date (required, not in the future), denied amount (required, greater than 0 and no more than billed) and a note (optional). The claim becomes Denied. |
| F5.2 | The appeal deadline is set when the denial is created: denied date + the payer's appeal window. It's shown read-only. |
| F5.3 | **Appeal** a Denied claim: appeal date (required, defaults to today, no later than the appeal deadline) and appeal note (required, 10–2000 characters). The claim becomes Appealed, and the appeal outcome is Pending. A denial can be appealed again after a lost appeal, with only one appeal Pending at a time. |
| F5.4 | **Record outcome** on an Appealed claim: Won (paid amount required; the claim becomes Paid) or Lost (the claim becomes Denied). Losing an appeal doesn't extend the appeal deadline, so another appeal is possible only until the original deadline. |
| F5.5 | Errors appear next to each field as the user types, and Save is disabled while the form is invalid. |

**Acceptance:** Creating a denial moves the claim to Denied with the correct deadline. An appeal dated after the deadline is rejected. After a lost appeal, a second appeal within the deadline is accepted, and the claim detail shows both.

### F6. Login and role-restricted actions

| ID | Requirement |
|---|---|
| F6.1 | Users sign in with a username and password. |
| F6.2 | A failed sign-in shows a generic "invalid username or password" message. |
| F6.3 | The session expires after 60 minutes, and the user must sign in again. |
| F6.4 | Users can sign out. |
| F6.5 | Pages and actions the user's role doesn't allow are hidden, and are also refused if attempted directly. |

**Acceptance:** A Biller can't open the reports page or write off a claim, even by entering the address directly.

### F7. Reports

Supervisors only.

| ID | Requirement |
|---|---|
| F7.1 | **Denial rate by payer** for a chosen date range: per payer, claims submitted, claims denied, denial rate % and rank (highest rate first), shown as a table and a bar chart. |
| F7.2 | **A/R aging** as of a chosen date: per payer, open balance in the buckets 0–30, 31–60, 61–90, 91–120 and over 120 days, with a total and the payer's share of the overall balance, shown as a table and a stacked bar chart. |
| F7.3 | Each report can be exported to **Excel** (the table data) and **PDF** (title, filters used, table and date generated). |

**Acceptance:** The totals in the export match what's on screen for the same filters.

### F8. Add a patient (API only)

| ID | Requirement |
|---|---|
| F8.1 | A patient can be added through the API: MRN (required, unique), first and last name (required), date of birth (required, not in the future), gender (M, F or U), payer (required, must exist) and member ID. |
| F8.2 | Invalid input returns a clear error for each field. |

There's no screen for this.

### F9. Create a claim

| ID | Requirement |
|---|---|
| F9.1 | From the work queue, **New claim** opens a form: patient (required, searched by name or MRN), payer (required, active payers only, defaults to the patient's primary payer), service date (required, not in the future), submitted date (required, defaults to today, not before the service date, not in the future) and billed amount (required, greater than 0). |
| F9.2 | A Supervisor also chooses the assigned Biller (required). A claim created by a Biller is assigned to that Biller. |
| F9.3 | The server assigns the claim number (`CLM-` followed by 6 digits, next in sequence). The new claim starts as Submitted with a paid amount of 0. |
| F9.4 | Errors appear next to each field as the user types, and Save is disabled while the form is invalid. The server checks the same rules and returns an error for each invalid field. |
| F9.5 | After saving, the new claim number is shown and the claim's detail opens. |
| F9.6 | Claims can also be created through the API with the same rules. |

**Acceptance:** A Biller creates a claim. It gets the next claim number, appears in their work queue as Submitted, and is assigned to them. A submitted date before the service date is rejected.

### F10. Edit and delete a claim (API only)

| ID | Requirement |
|---|---|
| F10.1 | Edit a Submitted claim's patient, payer, dates, billed amount and assigned Biller, with the same validation as F9. |
| F10.2 | Delete a Submitted claim. |
| F10.3 | If another user saved the same claim after it was opened, the save is refused and the user is asked to reload. |

There's no screen for this.

---

## 5. Permissions

| Action | Biller | Supervisor |
|---|:-:|:-:|
| Work queue and claim detail | Own claims | All claims |
| Mark paid, create denial, appeal, record outcome | Own claims | All claims |
| Create a claim (F9) | Assigned to self | Any Biller |
| Write off a claim | — | ✅ |
| Payer admin (F1) | — | ✅ |
| Claims grid and in-place status update (F2, F3) | — | ✅ |
| Reports and export (F7) | — | ✅ |
| Add patient through the API (F8) | — | ✅ |

Which roles can delete a payer (F1.7) and edit or delete a claim (F10) will be decided with login (F6).

---

## 6. Report definitions

| Measure | Definition |
|---|---|
| Claims submitted | Claims whose submitted date falls in the range |
| Claims denied | Of those, claims with at least one denial |
| Denial rate % | Claims denied ÷ claims submitted × 100 |
| Open balance | Billed − paid, for claims in Submitted, Denied or Appealed |
| Age (days) | As-of date − submitted date |
| As-of date | Sets the age of each claim and leaves out claims submitted later. Status and paid amount are always the current ones, because their history isn't stored. |

---

## 7. Seed data

All synthetic:
- 8 payers across the four payer types
- About 150 patients
- **500 claims** with submitted dates over the past 12 months, either Submitted or Paid
- No denials or appeals; they are created in the app
- Users: 2 Billers and 1 Supervisor, with claims spread across the two Billers
