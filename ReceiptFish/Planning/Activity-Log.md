# ReceiptFish Planning Activity Log

## Scope
This log records planning/documentation activity only. No application/page/API/database code implementation was performed as part of this logging request.

## Session Summary

### 1) Architecture and project-structure planning
- Discussed clean architecture target for .NET 10 Blazor + Web API + SQL Server.
- Captured desired project structure:
  - `ReceiptFish.Web`
  - `ReceiptFish.Core`
  - `ReceiptFish.Application`
  - `ReceiptFish.Infrastructure`
  - `ReceiptFish.Tests`

### 2) Initial plan updates (`Initial-plan.md`)
- Added/confirmed technical decisions:
  - SQL Server + EF Core
  - Backblaze B2 for binary file storage
  - SQL Server for image metadata and searchable text
  - Short-lived signed URLs for upload/download
  - `IFileStorageService` abstraction
  - Everleap hosting target
  - Inbound email ingestion model (attachments + subject/body mapping)
  - Telerik Blazor Image Editor for Accountant image editing
- Added role/permission model details:
  - Only two roles: Accountant, Client
  - Company is organizational grouping (not a role)
  - Shared clients across multiple accountants
  - Registrant/subscriber becomes Accountant + Administrator
  - Scoped administrator permissions by company/client
  - Accountant-only access to management settings and billing
  - Client RW on own uploads, RO on other company images

### 3) Database planning file creation and updates (`Database-Design.md`)
- Created dedicated database planning document.
- Added/expanded tables and schema planning for:
  - tenancy (`AccountId`) and role model
  - company/grouping and access mappings
  - images + metadata + access rules
  - inbound email mappings/messages/attachments
  - upload points and settings
- Extended planning for page workflow support:
  - registration draft + checkout attempt persistence
  - SMS intake entities
  - image revision tracking
  - sender mapping by email/phone
  - indexes, constraints, migration sequencing

### 4) Page planning (`Page-Implementation-Plan.md`)
- Created page-by-page plan (Pages 1–13) from `ReceiptFish Page Descriptions.txt`.
- Documented routing intent, actions, role-based visibility, and workflow expectations.
- Specified that numbered JPG files in `Planning` are visual references only, not runtime assets.
- Added planned API surface and testing additions tied to page workflows.

### 5) Cross-document alignment
- Synchronized terminology across planning documents:
  - `Account`, `AccountId`, `Company`
  - role and scoped-admin semantics
  - Backblaze/SQL responsibilities
  - intake channels (web upload, email, SMS)

## Files Involved
- `ReceiptFish/Planning/Initial-plan.md`
- `ReceiptFish/Planning/Database-Design.md`
- `ReceiptFish/Planning/Page-Implementation-Plan.md`
- `ReceiptFish/Planning/ReceiptFish Page Descriptions.txt`

## Explicit Non-Implementation Note
- No Blazor page coding was implemented.
- No API endpoint coding was implemented.
- No EF entity/migration code was implemented.
- No deployment actions were performed.
