# ReceiptFish v1 Page Implementation Plan (Blazor)

## Purpose

Define how each user-facing page (based on the numbered JPG mockups in `ReceiptFish/Planning`) will be built in Blazor and how those pages map to the existing `Initial-plan.md` architecture.

## Design Source and Usage Rules

- Numbered image files in `ReceiptFish/Planning` (`1-...jpg` through `13-...jpg`) are visual references only.
- The image files will not be rendered as runtime page content.
- Build Blazor pages/components to match the mockups while applying the role, permissions, storage, and API rules already defined in `Initial-plan.md`.

## How This Plan Interfaces with Initial-plan.md

This document expands implementation detail for these sections in `Initial-plan.md`:
- **Step 5** (API endpoints): adds page-driven endpoint requirements.
- **Step 7** (Identity and policies): enforces page/tab visibility and scoped permissions.
- **Step 8** (Blazor pages): expands into detailed page-by-page behavior for Pages 1-13.
- **Step 10** (testing): adds page workflow and authorization test scope.

## Shared Page Contracts

- UI remains storage-provider agnostic and uses application/API contracts (`IFileStorageService` abstraction remains behind the API/application layers).
- Accountants and Clients receive only role-allowed pages/tabs.
- Company and scoped-admin rules from `Initial-plan.md` apply to all page actions.
- Dashboard pages share:
  - `Account Settings` entry (management/billing features remain Accountant-only by policy).
  - `Log Out` action returning user to Landing page.

## Page-by-Page Plan

## Page 1 - Landing (`/`)
Reference: `1-Landing Page.jpg`
- `Register Your Firm` -> Page 6 (`/register`)
- `See How It Works` -> Page 2 modal
- `Login` -> Page 8 (`/login`)
- Right-side "Browse File" and "Uploaded" visuals are display-only and not interactive.

## Page 2 - See How It Works Modal
Reference: `2-See How It Works Options.jpg`
- Button routing:
  - `Upload an image` -> Page 3 (`/demo/upload`)
  - `Send an image by email` -> Page 4 (`/demo/email`)
  - `Text an image` -> Page 5 (`/demo/text`)
- `Cancel` closes modal and keeps user on Page 1.

## Page 3 - Demo Upload (`/demo/upload`)
Reference: `3-How To Upload.jpg`
- Demo-only page with page-lifetime state.
- Max file size for demo upload: 1 MB.
- Company selector uses demo values: `Company A`, `Company Z`.
- Optional note captured in temporary state.
- Save action appends row to demo grid (ID, File Name, Description, Size (MB), Date).
- Grid starts with two mock rows.
- Search filters demo grid by file name or note text.
- No required SQL persistence.

## Page 4 - Demo Email (`/demo/email`)
Reference: `4-How To Email.jpg`
- Display demo inbound email address with Copy-to-clipboard.
- Show received image + associated text from demo intake flow.
- Use Telerik Image Editor in "Cleaned Image" area.
- Save/search/grid behavior mirrors Page 3 demo behavior.
- Demo data remains temporary (page/session lifetime).

## Page 5 - Demo Text (`/demo/text`)
Reference: `5-How To Text.jpg`
- Display demo inbound SMS number.
- Show received image + associated text from Twilio demo intake flow.
- Use Telerik Image Editor in "Clean Image" area.
- Save/search/grid behavior mirrors Page 3 demo behavior.
- Demo data remains temporary (page/session lifetime).

## Page 6 - Register (`/register`)
Reference: `6-Register.jpg`
- Collect registration + firm + billing address + subscription placeholder selections.
- `Continue to Checkout` saves preliminary registration data to SQL Server with pending/TBD status, then routes to Page 7.
- `Cancel` returns to Page 1 and does not save.
- Registration/subscription completion path must align with Accountant + Administrator seeding rule in `Initial-plan.md`.

## Page 7 - Checkout (`/checkout`)
Reference: `7-Checkout.jpg`
- Pre-populate billing information from Page 6.
- `Cancel` returns to Page 6 without processing payment.
- `Complete Purchase` sends payment/subscription request through Stripe process.
- On success: confirmation popup with plan/payment summary.
- On failure: warning popup with rejection details.

## Page 8 - Login (`/login`)
Reference: described as login page in planning text
- Validate email/password.
- Success -> Page 9 dashboard.
- Failure -> red message: "Invalid email address or password".
- `Forgot password` routes to future recovery flow.
- `Register` link routes to Page 6.

## Page 9 - Dashboard Upload Tab (`/dashboard/upload`)
Reference: `9-Dashboard-Upload Tab.jpg`
- Default dashboard tab.
- Tab visibility:
  - Accountant: Upload, Search & Edit, Reports, Companies, Users
  - Client: Upload, Search & Edit, Reports
- Client company selector is fixed to assigned company.
- Uploads up to and including 10 MB (10 MiB) use a signed URL for direct browser-to-Backblaze PUT. Application validation does not prove storage-side size enforcement.
- Save metadata/notes/company and storage identifiers to SQL.
- Show uploaded files and inbound email/text processed images list.
- Phone-browser behavior:
  - If a user is accessing Dashboard Upload from a phone browser, route to a mobile upload page instead of the standard upload layout.
  - Mobile upload page is camera-first, then captures required company selection and optional comments before submit.
  - Same API contracts and authorization rules apply; mobile flow changes presentation, not security rules.

## Page 10 - Dashboard Search & Edit (`/dashboard/search-edit`)
Reference: `10-Dashboard-SearchEdit.jpg`
- Search by file name, company name, or note text.
- Default grid shows all authorized images.
- Selecting row populates preview + details.
- Telerik Image Editor used for image edits.
- Save action persists text/metadata to SQL and edited binary to Backblaze.

## Page 11 - Dashboard Reports (`/dashboard/reports`)
Reference: `11-Dashboard-Reports.jpg`
- Accountant report view: company/user activity summaries.
- Client report view: own activity + other permitted read-scope summaries.
- Supports upload point summaries by date range.

## Page 12 - Dashboard Companies (`/dashboard/companies`)
Reference: `12-Dashboard-Companies.jpg`
- Accountant-only tab.
- Add/update company name + notes.
- Left list of companies, right edit/detail panel.
- Save inserts or updates SQL data with scoped authorization checks.

## Page 13 - Dashboard Users (`/dashboard/users`)
Reference: `13-Dashboard-Users.jpg`
- Accountant-only tab.
- Company selector limited to companies where Accountant has rights.
- Grid shows clients for selected company.
- Save User inserts/updates client profile and company assignment in SQL.

## Planned API Surface Supporting Pages (No Implementation Here)

- Auth: login/logout/password reset start.
- Registration + checkout: create draft, fetch draft, complete purchase, payment result handling.
- Upload: create upload intent (signed URL), finalize upload metadata, list recent uploads/inbound results.
- Search/Edit: search, detail, metadata update, edited-image upload intent/finalization.
- Company/User management: list/add/update companies and users with scoped authorization.
- Reports: activity and upload-point summaries.
- Intake status: inbound email/SMS processing feed for dashboard display.

## Test Planning Additions

- Navigation flow tests for Pages 1-13 paths.
- Role-based tab/page visibility tests.
- Permission enforcement tests on Companies and Users pages.
- Upload and signed-URL workflow tests (including 10 MiB boundary; 1 MB cap for demo upload page).
- Demo page non-persistence tests (Pages 3-5).
- Search/Edit save-path tests (SQL metadata + Backblaze binary update).

## Open Questions

- Final route naming conventions and URL patterns.
- Final handling strategy for demo email/SMS data beyond page lifetime in non-production diagnostics.
- Final scope/details of Account Settings destination page.
