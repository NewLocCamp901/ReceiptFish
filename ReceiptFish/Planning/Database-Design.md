# ReceiptFish v1 Database Design Plan

## Purpose

Define the SQL Server schema and data relationships for ReceiptFish v1, aligned to `Initial-plan.md` and `Page-Implementation-Plan.md`.

## Design Principles

- Use `AccountId` as the tenancy boundary for core business data.
- Keep role model limited to `Accountant` and `Client`.
- Represent `Company` as an organizational grouping, not a role.
- Support scoped administrator permissions at company/client levels.
- Store file binaries in Backblaze B2; store metadata/searchable text in SQL Server.
- Preserve auditability with created/updated timestamps and user attribution where needed.
- Keep demo-page data (Pages 3-5) ephemeral by default with no required persistent storage.

## Core Tables

### Accounts
- `AccountId` (PK, bigint)
- `Name` (nvarchar)
- `FirmName` (nvarchar)
- `SubscriptionStatus` (nvarchar)
- `StripeCustomerId` (nullable nvarchar)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### RegistrationDrafts
- `RegistrationDraftId` (PK, bigint)
- `Email` (nvarchar)
- `RegistrantName` (nvarchar)
- `FirmName` (nvarchar)
- `PhoneNumber` (nullable nvarchar)
- `BillingAddressJson` (nvarchar(max))
- `SelectedSubscriptionPlaceholder` (nullable nvarchar)
- `Status` (`Draft` | `CheckoutPending` | `Completed` | `Canceled`)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### SubscriptionCheckoutAttempts
- `SubscriptionCheckoutAttemptId` (PK, bigint)
- `RegistrationDraftId` (FK -> RegistrationDrafts)
- `PaymentProcessor` (nvarchar, default `Stripe`)
- `ProcessorSessionId` (nullable nvarchar)
- `ProcessorPaymentIntentId` (nullable nvarchar)
- `Amount` (decimal)
- `Currency` (nvarchar)
- `Status` (`Initiated` | `Succeeded` | `Failed` | `Canceled`)
- `FailureReason` (nullable nvarchar(max))
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### Users (Identity)
- Backed by ASP.NET Core Identity tables
- Add app-specific fields:
  - `AccountId` (FK -> Accounts)
  - `RoleType` (`Accountant` | `Client`)
  - `DisplayName` (nvarchar)
  - `PhoneNumber` (nullable nvarchar)
  - `IsActive` (bit)
  - `CreatedUtc` (datetimeoffset)
  - `UpdatedUtc` (datetimeoffset)

### Companies
- `CompanyId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `Name` (nvarchar)
- `Notes` (nullable nvarchar(max))
- `IsActive` (bit)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### ClientCompanyMembership
- `ClientCompanyMembershipId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `ClientUserId` (FK -> Users)
- `CompanyId` (FK -> Companies)
- `CreatedUtc` (datetimeoffset)

### AccountantClientAccess
- `AccountantClientAccessId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `AccountantUserId` (FK -> Users)
- `ClientUserId` (FK -> Users)
- `CreatedUtc` (datetimeoffset)

### UserPermissionScopes
- `UserPermissionScopeId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `UserId` (FK -> Users)
- `ScopeType` (`Company` | `Client`)
- `ScopeCompanyId` (nullable FK -> Companies)
- `ScopeClientUserId` (nullable FK -> Users)
- `IsAdministrator` (bit)
- `CanRead` (bit)
- `CanWrite` (bit)
- `CanDelete` (bit)
- `CreatedUtc` (datetimeoffset)

### Images
- `ImageId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `CompanyId` (FK -> Companies)
- `UploadedByUserId` (FK -> Users)
- `SourceType` (`WebUpload` | `InboundEmail` | `InboundSms` | `Edited`)
- `FileName` (nvarchar)
- `ContentType` (nvarchar)
- `FileSizeBytes` (bigint)
- `StorageProvider` (nvarchar, default `BackblazeB2`)
- `ObjectKey` (nvarchar)
- `BucketName` (nvarchar)
- `InputText` (nvarchar(max))
- `MetadataJson` (nvarchar(max))
- `UploadedUtc` (datetimeoffset)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### ImageRevisions
- `ImageRevisionId` (PK, bigint)
- `ImageId` (FK -> Images)
- `AccountId` (FK -> Accounts)
- `EditedByUserId` (FK -> Users)
- `PreviousObjectKey` (nvarchar)
- `NewObjectKey` (nvarchar)
- `RevisionNotes` (nullable nvarchar(max))
- `CreatedUtc` (datetimeoffset)

### ImageAccessRules
- `ImageAccessRuleId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `ImageId` (FK -> Images)
- `UserId` (FK -> Users)
- `CanRead` (bit)
- `CanWrite` (bit)
- `CanDelete` (bit)
- `GrantedByUserId` (FK -> Users)
- `CreatedUtc` (datetimeoffset)

### RegisteredSenderMappings
- `RegisteredSenderMappingId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `SenderEmail` (nullable nvarchar)
- `SenderPhoneNumber` (nullable nvarchar)
- `CompanyId` (nullable FK -> Companies)
- `ClientUserId` (nullable FK -> Users)
- `IsActive` (bit)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### InboundEmailMessages
- `InboundEmailMessageId` (PK, bigint)
- `AccountId` (nullable FK -> Accounts)
- `ResolvedCompanyId` (nullable FK -> Companies)
- `ResolvedClientUserId` (nullable FK -> Users)
- `SenderEmail` (nvarchar)
- `Subject` (nvarchar)
- `BodyText` (nvarchar(max))
- `ProcessingStatus` (nvarchar)
- `ReceivedUtc` (datetimeoffset)
- `ProcessedUtc` (nullable datetimeoffset)
- `ErrorMessage` (nullable nvarchar(max))

### InboundEmailAttachments
- `InboundEmailAttachmentId` (PK, bigint)
- `InboundEmailMessageId` (FK -> InboundEmailMessages)
- `ImageId` (nullable FK -> Images)
- `FileName` (nvarchar)
- `ContentType` (nvarchar)
- `FileSizeBytes` (bigint)
- `CreatedUtc` (datetimeoffset)

### InboundSmsMessages
- `InboundSmsMessageId` (PK, bigint)
- `AccountId` (nullable FK -> Accounts)
- `ResolvedCompanyId` (nullable FK -> Companies)
- `ResolvedClientUserId` (nullable FK -> Users)
- `SenderPhoneNumber` (nvarchar)
- `MessageBody` (nvarchar(max))
- `MediaCount` (int)
- `ProcessingStatus` (nvarchar)
- `ReceivedUtc` (datetimeoffset)
- `ProcessedUtc` (nullable datetimeoffset)
- `ErrorMessage` (nullable nvarchar(max))

### InboundSmsAttachments
- `InboundSmsAttachmentId` (PK, bigint)
- `InboundSmsMessageId` (FK -> InboundSmsMessages)
- `ImageId` (nullable FK -> Images)
- `MediaUrl` (nvarchar)
- `ContentType` (nvarchar)
- `FileSizeBytes` (nullable bigint)
- `CreatedUtc` (datetimeoffset)

### UploadPointsMonthly
- `UploadPointsMonthlyId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `YearMonth` (char(7), format `YYYY-MM`)
- `PointsTotal` (int)
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

### Settings
- `SettingId` (PK, bigint)
- `AccountId` (FK -> Accounts)
- `Category` (nvarchar)
- `Key` (nvarchar)
- `Value` (nvarchar(max))
- `CreatedUtc` (datetimeoffset)
- `UpdatedUtc` (datetimeoffset)

## Permission Model (Data Enforcement Targets)

- Registrant/subscriber is seeded as `Accountant` + Administrator.
- Accountant Administrator can create Accountant/Client users and Companies.
- Non-admin Accountant gets read-only access to assigned company/client data.
- Client user gets read-write on own uploaded images; read-only on other images in same company.
- Client Administrator gets read-write for data within own company.
- Management settings and billing data visible only to Accountant role.

## Suggested Indexes

- `RegistrationDrafts(Email, Status)`
- `SubscriptionCheckoutAttempts(RegistrationDraftId, Status)`
- `Users(AccountId, RoleType)`
- `Companies(AccountId, Name)` unique per account
- `ClientCompanyMembership(AccountId, CompanyId, ClientUserId)` unique
- `AccountantClientAccess(AccountId, AccountantUserId, ClientUserId)` unique
- `UserPermissionScopes(AccountId, UserId, ScopeType, ScopeCompanyId, ScopeClientUserId)`
- `Images(AccountId, CompanyId, UploadedUtc DESC)`
- `Images(AccountId, UploadedByUserId, UploadedUtc DESC)`
- `Images(AccountId, SourceType, UploadedUtc DESC)`
- `ImageRevisions(ImageId, CreatedUtc DESC)`
- `RegisteredSenderMappings(AccountId, SenderEmail)` unique active email mapping
- `RegisteredSenderMappings(AccountId, SenderPhoneNumber)` unique active phone mapping
- `InboundEmailMessages(SenderEmail, ReceivedUtc DESC)`
- `InboundSmsMessages(SenderPhoneNumber, ReceivedUtc DESC)`
- `UploadPointsMonthly(AccountId, YearMonth)` unique

## Constraints and Validation

- Max upload size: 10 MB (10 MiB) validated in the app before storage URL issuance (demo Page 3 capped at 1 MB). Direct signed PUT size enforcement at the storage boundary remains unverified.
- Allowed file types: `.pdf`, `.jpg`, `.jpeg`, `.png`, `.docx` (extensible).
- `ObjectKey` required for persisted images.
- Cross-account FK boundaries must be validated in application layer.
- Signed URLs are not stored as permanent values in SQL; only object metadata is persisted.
- Demo-page sample rows and temporary edits (Pages 3-5) are non-persistent by default.

## Migration Plan

1. Create foundational tables (`Accounts`, `Users` extension fields, `Companies`).
2. Add onboarding/billing intake tables (`RegistrationDrafts`, `SubscriptionCheckoutAttempts`).
3. Add access/permission tables (`ClientCompanyMembership`, `AccountantClientAccess`, `UserPermissionScopes`).
4. Add file and ingestion tables (`Images`, `ImageRevisions`, `ImageAccessRules`, `RegisteredSenderMappings`, `InboundEmailMessages`, `InboundEmailAttachments`, `InboundSmsMessages`, `InboundSmsAttachments`).
5. Add support tables (`UploadPointsMonthly`, `Settings`).
6. Seed baseline roles and bootstrap first registrant as Accountant Administrator.

## Open Decisions

- Soft-delete strategy for users/companies/images.
- Full-text indexing approach for `InputText`, email body text, and SMS body text.
- Retention policy for inbound email/SMS payloads and processing errors.
- Billing table design detail level versus Stripe as source of truth.
- Whether any non-production temporary demo tables are needed beyond in-memory state.
