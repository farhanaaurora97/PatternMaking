# Sample management (internal factory)

**Internal request → in-house sample room → design review & fit → approve / reject**

This module is for **your own factory and design/merchandising team**. It is not an external buyer portal.

## Roles

Assign roles in **Admin → Users**.

| Role | Label in app | Sample permissions |
|------|----------------|-------------------|
| **Admin** | Administrator | Everything + delete sample |
| **Designer** | Pattern designer | Full pipeline + pattern tools |
| **SampleRoom** | Sample room | Factory queue: start make, hand to review, remake, edit assignee/due |
| **Reviewer** | Review / fit | Create request, review queue, fit pass/fail, approve/reject |
| **Viewer** | View only | View Samples (incl. Approved/Rejected tabs) + Approved registry |

Pattern tools (Canvas, grading, etc.) remain **Admin** and **Designer** only. Sample room and reviewer accounts should use **Samples** and **Approved samples** in the sidebar.

## Pipeline

| Status | Owner |
|--------|--------|
| Pending | Internal sample request created |
| In Development | In-house sample room |
| Submitted | Sample room hands off to review team (shows in **Review queue**) |
| Under Review | Design / merchandising — fit session (legacy **Received** rows can move straight to Under Review) |
| Fit Passed / Fit Failed | Internal fit session |
| Approved / Rejected | Sign-off |
| Fit Failed → **Remake** | Returns to In Development with **Fit fail · remake** badge until handed to review again; Proto revision bumps |

**Enforcement:** Valid next statuses only (no skipping). After **Submitted**, next step is **Under Review** (no separate “Received” click). Approve requires Fit Passed; fit requires Under Review (or legacy Received).

## Desktop features

- **Queues:** All open · Factory queue · Review queue · **Approved** · **Rejected** (rejected list lives on the pipeline — type, style, date period, search)
- **Approved registry:** `module/samples/approved` — extended **Approved** filters (full registry view)
- **Counters** in header (open / factory / review / overdue)
- **Filters:** search, type, overdue only, unassigned only, sort by due / newest / style
- **Quick next step** — one click for the usual pipeline move
- **Edit** — assignee, due date, notes
- **Duplicate** — new Pending request (e.g. SMS after proto)
- **Style scope** — `?patternId=` from Style Sheet
- **Nav badge** — Samples (n) open count
- **Dashboard tiles** — Home **Sample pipeline** strip: Open · Factory · Review · Due soon (3 days) · Overdue (uses list window)
- **Print ticket** — **Ticket** on each pipeline row (or `/module/samples/ticket/{id}`) — one-page print/PDF with style, type, size, color, due, assignee, notes, CODE128 barcode `PP-S-######`
- **Activity log** — **Edit** panel on a sample row shows who changed status (e.g. Submitted), fit, approve/reject, assignee/due (PostgreSQL `sample_request_audit`; JSON file in dev)
- **Attachments** — In **Edit**, upload **photos / PDF** (fit issues, markup scans; max 8 MB). Files live under `App_Data/sample-attachments/`; metadata in `sample_attachments`. Open a file from the list to view or download. **Web:** **Edit & files** on each pipeline row (upload, download, remove).

## Sample size

- New requests use a **size dropdown**: **XS, S, M, L, XL, XXL** (same as pattern grading).
- **Desktop:** changing **Style** sets size to that style’s **base size** when it is one of those labels (otherwise **M**).
- **Web:** default selection **M**; pick another size before submit.

## Data

- PostgreSQL: `patternpro.sample_requests`
- JSON dev: `App_Data/samples.json`
- **List window:** On **Sample pipeline**, use the **Show** dropdown (3 / 6 / 12 / 24 months, or **All time**). The choice is saved in the database (`app_kv.sample_list_window_months`) for all users — **not** in `appsettings.json`. Before anyone uses **Show**, lists default to **6 months** (built-in default only). Pipeline, counts, and approved registry filter by the last N months (by `RequestedAt`, or `FitReviewedAt` for older requests updated recently). Single rows still load by id for updates.