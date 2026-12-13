# ReceiptFish v1 Implementation Plan (.NET 10, Clean Architecture)

## Selected Technical Decisions

- Database: SQL Server + EF Core
- File storage (phase 1): Backblaze B2 object storage for actual files; SQL Server stores file metadata and user-entered/extracted text.
- File transfer pattern: Short-lived signed URLs for uploads and downloads.
- Storage abstraction: `IFileStorageService` so Blazor/UI and application workflows are storage-provider agnostic.
- Authentication: ASP.NET Core Identity + cookie auth
- Hosting: Everleap.com
- Stripe: Scaffold integration + webhook handling
- Twilio SMS: Integration seams and webhook intake scaffold
- Email intake pipeline: Inbound email processing extracts attachments and associates subject/body text to image metadata in SQL Server.
- Mobile app: Deferred to phase 2
- Image editing UI: Telerik Blazor UI Image Editor for Accountant role edits on uploaded images
- UI design references: numbered image files in `ReceiptFish/Planning` are visual references only and are not runtime page assets.

## Scope Summary

Build a modern .NET 10 solution with a Blazor Web front end and a dedicated API for receipt uploads/search/reporting. Support a two-role model (Accountant, Client) with granular Administrator permissions, company-based client grouping, image metadata search, upload point tracking, and foundational billing/messaging integrations.

## Related Planning Artifacts

- `Planning/Page-Implementation-Plan.md` defines page-by-page behavior for Pages 1-13 and maps each page to API/application responsibilities.
- `Planning/Database-Design.md` defines SQL schema and constraints supporting these workflows.

## Implementation Steps

1. Establish domain model and role/company hierarchy
   - Add entities/value objects for Account, Company, Users, Roles, Receipts, Image ownership/access mapping, Settings, UploadPoints.
   - Create `Account` during registration using registrant name and firm; use `AccountId` as the tenancy key for all accountants and users within that account.
   - The registering/subscribing user automatically becomes an Accountant with Administrator permissions.
   - Encode constraints: max file size 5 MB, role boundaries for Accountant/Client, and Company-based client grouping.

2. Define application use cases and contracts
   - Add commands/queries for company/client management, uploads, search, reports, registration/checkout, and reset-policy controls.
   - Add permission-aware commands for:
     - Accountant Administrator creating Accountants, Clients, and Companies with read-write-delete permissions.
     - Assigning administrator permissions per Company/Client scope (administrator over some companies/clients but not others).
     - Client Administrator access limited to read-write within their own company.
   - Add interfaces for persistence, `IFileStorageService`, SMS/email notifications, and billing/webhooks.

3. Implement EF Core persistence with SQL Server
   - Add DbContext and mappings for domain model + Identity.
   - Store image metadata and searchable input text (OCR/manual notes/tags) in SQL Server.
   - Add migrations, key indexes, and data constraints for hierarchy and search.

4. Implement Backblaze B2 file storage service
   - Implement `IFileStorageService` with Backblaze B2 for binary file storage (`.pdf`, `.jpg`, `.png`, `.docx`, etc.).
   - Validate file size/type and generate short-lived signed URLs for direct upload/download.
   - Persist only metadata, storage object key/path, and searchable text in SQL Server.

5. Build dedicated API endpoints
   - Replace template endpoints with upload/search/report/account endpoints.
   - Add endpoints to support page workflows from `Page-Implementation-Plan.md`, including registration/checkout, dashboard tabs (upload/search-edit/reports/companies/users), and inbound email/SMS status feeds.
   - Add validation, standardized error responses, and policy-based authorization.

6. Add Stripe, Twilio, and inbound email scaffolding
   - Stripe webhook endpoint with signature validation and event dispatch scaffold.
   - Twilio inbound SMS webhook scaffold and outbound confirmation service abstraction.
   - Add inbound email processor to extract attached images and subject/body text, then associate artifacts to Account and Company using registered sender email mappings.

7. Configure Identity cookie auth and policies
   - Configure login/logout/reset and force-reset workflows.
   - Provision credentials for new Accountant and Client users through an invitation and activation workflow: send an invitation email with a time-limited, single-use link so the recipient can securely set their password.
   - Restrict invitation creation and resending to authorized administrators within their permitted scope; handle expired links and delivery failures explicitly without logging credentials or tokens.
   - Test invitation delivery, activation, expiration, replay, authorization, and successful sign-in; configure the cookie login path to the implemented login page.
   - Enforce Accountant/Client permissions plus Administrator permission scopes.
   - The registering/subscribing user is seeded as Accountant + Administrator.
   - Accountant with Administrator permissions can create Accountant and Client users, and create Companies with read-write-delete permissions.
   - Accountant without Administrator permissions has read-only rights to company data they have been assigned by an Administrator.
   - Client users have read-write permissions for images they uploaded in their company and read-only for other images in their company.
   - Client users with Administrator permissions have read-write permissions to all data within their company only.
   - Restrict management settings and billing information to Accountant role only.

8. Build Blazor pages by role
   - Implement Pages 1-13 per `Page-Implementation-Plan.md`.
   - Match numbered planning images as visual references only (no direct runtime inclusion of those image files).
   - Implement demo pages (3-5) with ephemeral page/session state by default.
   - Implement registration/checkout/login flows (6-8).
   - Implement role-aware dashboard workflows (9-13).
   - Integrate Telerik Blazor UI Image Editor where specified.

9. Implement upload points and reporting rules
   - Point logic: <1 MB = 1 point; >=1 MB = ceil(MB).
   - Track monthly totals per account and expose report queries by date range.

10. Add tests and production-ready configuration
   - Add domain/application tests for upload rules, Accountant/Client boundaries, account registration and `AccountId` association rules, company grouping rules, shared-client associations, sender-email mapping resolution, signed URL expiry handling, report aggregation, and role/permission matrix rules (Accountant Admin, Accountant non-Admin, Client, Client Admin).
   - Add UI/workflow tests for page navigation, role-based tab visibility, and demo-page non-persistence.
   - Add config sections for SQL Server, Backblaze B2, Everleap deployment, Stripe, Twilio, inbound email, and notifications.
   - Remove template/sample artifacts and align DI/startup composition.

## Core Functional Requirements Captured

- Receipt intake channels: web upload now; email/SMS intake scaffolding in v1; phone app in phase 2.
- Multi-contact identity mapping for senders (multiple emails and phone numbers).
- Registration creates an Account from registrant name and firm, and `AccountId` is used to associate all accountants/users in that tenant.
- Only two roles: Accountant and Client.
- The user who registers and purchases a subscription is automatically an Accountant with Administrator permissions.
- Accountant users with Administrator permissions can create other Accountant users, create Client users, and create Companies with read-write-delete permissions.
- Clients are grouped under Companies (organizational grouping, not a role).
- Multiple accountants can share access to the same clients.
- Accountant users without Administrator permissions have read-only rights to company data assigned by an Administrator.
- Client users have read-write permissions for their own uploaded images in their company and read-only for other images in their company.
- Administrator permissions are scoping-aware and may apply to some Companies or Clients but not others.
- Client users with Administrator permissions have read-write permissions for data within their own company only.
- Only Accountant role can access management settings and billing information.
- Uploaded images are editable by the Accountant role using Telerik Blazor UI Image Editor.
- SQL Server stores metadata and input/search text; Backblaze B2 stores the binary files.
- Inbound email processing extracts attachments and subject/body text, then associates them to Account and Company using registered sender emails.
- Short-lived signed URLs are required for upload and download operations.
- Report generation by account + date range.
- Monthly upload point tracking with billing hooks.
- Page UI follows planning image references while those images remain non-runtime assets.

## Key Data Structures (Approximation)

- Accounts
- RegistrationDrafts
- SubscriptionCheckoutAttempts
- UserRoles
- Companies (organizational grouping for clients)
- Users (with Identity fields, role, account, company links)
- UserPermissionScopes (per-user Administrator flags scoped to specific companies/clients)
- AccountantClientAccess (many-to-many mapping for shared clients across accountants)
- RegisteredSenderMappings (email address/phone -> account/company/client resolution)
- InboundEmailMessages (sender, subject, body, processing status)
- InboundSmsMessages (sender phone, body, processing status)
- Images (name, object key/path, size, content type, metadata, input text)
- ImageRevisions (tracking edited image versions)
- ImageAccessRules (uploader-based write access + company-based read access)
- Settings (per-account configuration)
- UploadPoints (monthly account totals)
