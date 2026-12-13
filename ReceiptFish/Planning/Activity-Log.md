# ReceiptFish Planning and Implementation Activity Log

## Scope
This log now includes both planning activity and implementation activity completed in the current workspace session.

## Session Summary

### 1) Planning and architecture alignment
- Confirmed clean architecture direction for .NET 10 Blazor + Web API + SQL Server.
- Finalized planning artifacts:
  - `Initial-plan.md`
  - `Database-Design.md`
  - `Page-Implementation-Plan.md`
- Added deployment planning note for production secret handling:
  - `ConnectionStrings__DefaultConnection` in host environment settings.

### 2) Secrets and environment setup
- Confirmed `dotnet user-secrets` usage against explicit project path.
- Added/verified `UserSecretsId` usage in web project.
- Clarified production secret guidance (environment variables, not committed appsettings secrets).

### 3) Database phased execution tracking
- Created and maintained: `Planning/Database-Implementation-Phases.md`.
- Executed phased implementation with checkpoints (build, migrations, update, replay).
- Updated `Planning/Deployment-plan.md` with bootstrap and migration runbook steps.

### 4) Build/Tooling remediation completed
- Fixed application DI compilation issue by adding:
  - `Microsoft.Extensions.DependencyInjection.Abstractions` to `ReceiptFish.Application`.
- Fixed infrastructure auth extension availability by adding:
  - `FrameworkReference Include="Microsoft.AspNetCore.App"` to `ReceiptFish.Infrastructure`.
- Created local tool manifest and installed:
  - `dotnet-ef` version `10.0.0`.

### 5) EF Core schema implementation completed (Phases 1–5)
Implemented entities, enums, configurations, DbSets, and migrations in `ReceiptFish` web project infrastructure:

- **Phase 1 (Foundation)**
  - `Accounts`, `Companies`, `ApplicationUser` extension fields.
  - Migration: `AddFoundationAccountsCompaniesAndUserFields`.

- **Phase 2 (Onboarding/Billing intake)**
  - `RegistrationDrafts`, `SubscriptionCheckoutAttempts`.
  - Migration: `AddOnboardingAndCheckoutIntake`.

- **Phase 3 (Access/Permissions)**
  - `ClientCompanyMembership`, `AccountantClientAccess`, `UserPermissionScopes`.
  - Added scope check constraint/indexes.
  - Migration: `AddPermissionAndAccessTables`.

- **Phase 4 (Files and intake pipeline)**
  - `Images`, `ImageRevisions`, `ImageAccessRules`, `RegisteredSenderMappings`.
  - `InboundEmailMessages/Attachments`, `InboundSmsMessages/Attachments`.
  - Migration: `AddImageAndInboundIntakeTables`.

- **Phase 5 (Support tables)**
  - `UploadPointsMonthly`, `Settings`.
  - Migration: `AddSupportTablesSettingsAndUploadPoints`.

### 6) Bootstrap seeding implementation completed (Phase 6)
Added startup seeding scaffold in web infrastructure:
- `Infrastructure/Bootstrap/BootstrapAdminOptions.cs`
- `Infrastructure/Bootstrap/BootstrapAdminHostedService.cs`
- DI wiring in `Infrastructure/DependencyInjection.cs`.
- Added disabled-by-default `BootstrapAdmin` section in:
  - `appsettings.json`
  - `appsettings.Development.json`
- Verified runtime behavior:
  - Seed executes when enabled and no accountant exists.
  - Seed skips when accountant already exists.

### 7) Hardening and migration replay completed (Phase 7)
- Replayed migration chain on clean temporary database (`ReceiptFishReplayDb`).
- Verified migration history consistency.
- Confirmed successful project builds after replay.
- Documented production-safe bootstrap usage in deployment plan.

### 8) API/use-case implementation completed (next phase after DB plan)
Added onboarding application service and API endpoints:

- **Application service layer**
  - `Application/Onboarding/IOnboardingService.cs`
  - `Application/Onboarding/OnboardingService.cs`
  - `CreateRegistrationDraftRequest`
  - `CreateSubscriptionCheckoutAttemptRequest`
  - Registered in `Application/DependencyInjection.cs`.
  - Extended `Application/Abstractions/IApplicationDbContext.cs` with onboarding DbSets.

- **Web API endpoints**
  - `Controllers/OnboardingController.cs`
  - Endpoints:
    - `POST /api/onboarding/registration-drafts`
    - `POST /api/onboarding/subscription-checkout-attempts`
  - Included request/response DTOs, response metadata, and not-found handling.

- **HTTP test file**
  - Added `Onboarding.http` with runnable requests.

### 9) Test baseline and coverage updates
- Fixed test compilation baseline (`xUnit` usage/import).
- Added/updated smoke tests in `ArchitectureSmokeTests.cs`.
- Added SQL Server provider integration tests:
  - `SqlServerIntegrationTests.cs` covering key check/unique/FK behaviors.
- Added onboarding application service tests:
  - `OnboardingServiceTests.cs`.
- Added onboarding controller tests:
  - `OnboardingControllerTests.cs`.
- Verified all newly added targeted tests pass during execution.

## Key Files Updated/Created (high level)
- Planning:
  - `Planning/Database-Implementation-Phases.md`
  - `Planning/Deployment-plan.md`
  - `Planning/Activity-Log.md` (this file)
- Web app infrastructure/database:
  - `Infrastructure/Persistence/*` (entities/configs/enums)
  - `Infrastructure/Identity/ApplicationUser.cs`
  - `Infrastructure/Persistence/AppDbContext.cs`
  - `Migrations/*`
- Bootstrap:
  - `Infrastructure/Bootstrap/BootstrapAdminOptions.cs`
  - `Infrastructure/Bootstrap/BootstrapAdminHostedService.cs`
- Application:
  - `Application/Onboarding/*`
  - `Application/Abstractions/IApplicationDbContext.cs`
  - `Application/DependencyInjection.cs`
- API:
  - `Controllers/OnboardingController.cs`
  - `Onboarding.http`
- Tests:
  - `ReceiptFish.Tests/ArchitectureSmokeTests.cs`
  - `ReceiptFish.Tests/SqlServerIntegrationTests.cs`
  - `ReceiptFish.Tests/OnboardingServiceTests.cs`
  - `ReceiptFish.Tests/OnboardingControllerTests.cs`

## Current State
- Database plan phases 1–7 are implemented and checkpoint-validated.
- Bootstrap seeding scaffold is implemented and disabled by default.
- Onboarding service + API endpoints are implemented with passing targeted tests.
- Planning docs and deployment runbook have been updated to reflect implementation and operational steps.

## Resume Point
- Last completed implementation step: onboarding API + service + tests, including HTTP request file (`Onboarding.http`).
- Last completed validation step:
  - solution/project builds succeeded after changes;
  - targeted test suites passed for:
    - `ArchitectureSmokeTests`
    - `SqlServerIntegrationTests`
    - `OnboardingServiceTests`
    - `OnboardingControllerTests`.
- Effective stop point: implementation is ready to proceed from onboarding into next functional module work.

## 10) Onboarding read/query and status transition implementation completed
Extended onboarding vertical beyond create-only flows:

- **Application service layer**
  - Extended `IOnboardingService` and `OnboardingService` with:
    - registration draft read/query method,
    - checkout attempts read/query method,
    - checkout-pending status transition method.
- **Web API endpoints**
  - Added to `Controllers/OnboardingController.cs`:
    - `GET /api/onboarding/registration-drafts/{id}`
    - `GET /api/onboarding/registration-drafts/{id}/checkout-attempts`
    - `POST /api/onboarding/registration-drafts/{id}/checkout-pending`
  - Added response DTOs and not-found handling for new endpoints.
- **HTTP test file**
  - Updated `Onboarding.http` with runnable requests for the new GET and checkout-pending endpoints.
- **Tests**
  - Expanded `OnboardingServiceTests.cs` for query and transition behaviors.
  - Expanded `OnboardingControllerTests.cs` for new endpoint behaviors.
  - Added SQL Server provider onboarding workflow integration test in `SqlServerIntegrationTests.cs`.

## 11) Companies management API and tests implementation completed
Implemented the next dashboard domain vertical for company management:

- **Application service layer**
  - Added `Application/Companies/*` with:
    - `ICompaniesService`
    - `CompaniesService`
    - `CreateCompanyRequest`
    - `UpdateCompanyRequest`
  - Added account-scoped list/create/update methods and DTO projections.
- **Abstractions and DI**
  - Extended `Application/Abstractions/IApplicationDbContext.cs` with `Accounts` and `Companies` DbSets.
  - Registered `ICompaniesService` in `Application/DependencyInjection.cs`.
- **Web API endpoints**
  - Added `Controllers/CompaniesController.cs` endpoints:
    - `GET /api/companies?accountId={accountId}`
    - `POST /api/companies`
    - `PUT /api/companies/{companyId}`
  - Included request/response DTOs and not-found handling.
- **Tests**
  - Added `ReceiptFish.Tests/CompaniesServiceTests.cs`.
  - Added `ReceiptFish.Tests/CompaniesControllerTests.cs`.
  - Added SQL Server provider workflow integration coverage in `SqlServerIntegrationTests.cs` for companies list/create/update.

## 12) Users management API and tests implementation completed
Implemented dashboard users API vertical for client user management:

- **Application service layer**
  - Added `Application/Users/*` with:
    - `IUsersService`
    - `UsersService`
    - `CreateClientUserRequest`
    - `UpdateClientUserRequest`
  - Implemented company-scoped client listing plus create/update profile and company assignment flows.
- **Abstractions and DI**
  - Extended `Application/Abstractions/IApplicationDbContext.cs` with `Users` and `ClientCompanyMemberships` DbSets.
  - Updated `Infrastructure/Persistence/AppDbContext.cs` to expose `Users` for application abstraction usage.
  - Registered `IUsersService` in `Application/DependencyInjection.cs`.
- **Web API endpoints**
  - Added `Controllers/UsersController.cs` endpoints:
    - `GET /api/users?accountId={accountId}&companyId={companyId}`
    - `POST /api/users`
    - `PUT /api/users/{userId}`
  - Included request/response DTOs and not-found handling.
- **Tests**
  - Added `ReceiptFish.Tests/UsersServiceTests.cs`.
  - Added `ReceiptFish.Tests/UsersControllerTests.cs`.
  - Added SQL Server provider workflow integration coverage in `SqlServerIntegrationTests.cs` for users list/create/update with company reassignment.

## 13) Scoped authorization checks for companies/users APIs implemented
Added scoped permission enforcement to account management API verticals:

- **Service contract updates**
  - Added actor context (`ActorUserId`) to companies/users service contracts and request models.
  - Extended `IApplicationDbContext` with `UserPermissionScopes` for service-level authorization decisions.
- **Application service authorization enforcement**
  - Updated `CompaniesService` to:
    - validate actor is an Accountant in-account,
    - require company read scope (or admin scope) for list,
    - require admin scope for create,
    - require write scope (or admin scope) for update.
  - Updated `UsersService` to:
    - validate actor is an Accountant in-account,
    - require company read scope for list,
    - require company write scope for create/update.
  - Unauthorized actions now throw `UnauthorizedAccessException`.
- **Controller behavior updates**
  - Updated `CompaniesController` and `UsersController` to accept actor context and map authorization failures to `403 Forbidden` responses.
  - Preserved existing not-found behavior for missing account/company/user resources.
- **Tests**
  - Updated service tests and controller tests for authorization-aware signatures and forbidden paths.
  - Updated SQL Server provider integration tests to seed accountant actors + permission scopes and validate authorization-aware workflows.

## 14) Onboarding payment-result completion provisioning implemented
Implemented onboarding completion flow driven by checkout payment-result callbacks:

- **Application service layer**
  - Extended onboarding contract with `ProcessCheckoutPaymentResultAsync`.
  - Added payment-result request/response models for completion output (`account`, `admin user`, `default company`, replay signal).
  - Implemented payment-result workflow in `OnboardingService`:
    - resolve checkout attempt + registration draft,
    - persist payment result status and failure reason,
    - on `Succeeded`, mark draft `Completed` and provision:
      - `Account`
      - admin `Accountant` user
      - default company (`{FirmName} - Primary`)
    - enforce idempotent success replay by reusing existing provisioned artifacts.
- **Web API endpoints**
  - Added `POST /api/onboarding/subscription-checkout-attempts/{id}/payment-result` to `OnboardingController`.
  - Added payment-result request/response DTOs and not-found handling.
- **HTTP test file**
  - Updated `Onboarding.http` with runnable payment-result request.
- **Tests**
  - Expanded `OnboardingServiceTests.cs` for payment-result missing/success/idempotent/failure scenarios.
  - Expanded `OnboardingControllerTests.cs` for payment-result endpoint behavior.
  - Added SQL Server provider integration test for payment-result provisioning idempotency.

## 15) Principal-based actor resolution completed for companies/users APIs
Replaced transitional client-supplied actor fields with authenticated principal resolution:

- **Controller updates**
  - Updated `CompaniesController` and `UsersController` to resolve actor id from `ClaimTypes.NameIdentifier`.
  - Removed actor-id request/query inputs from companies/users API contracts.
  - Added `403 Forbidden` behavior when actor claim is missing or unauthorized.
- **Application contract updates**
  - Updated companies/users service signatures and request models to use actor context passed from controller principal resolution.
- **Tests**
  - Updated controller tests to inject authenticated claims principals.
  - Updated service and integration tests to align with revised signatures.

## 16) Onboarding payment-result scoped authorization hardening completed
Added tenant boundary and ownership checks to onboarding completion flow:

- **Application service authorization enforcement**
  - Extended `ProcessCheckoutPaymentResultRequest` with actor context.
  - Updated `OnboardingService` to:
    - validate actor exists, is active, and is `Accountant`,
    - enforce tenant boundary when a target account already exists,
    - enforce draft ownership (actor email matches draft email) for unprovisioned tenant flows.
- **Controller behavior updates**
  - Updated `OnboardingController` payment-result endpoint to resolve actor id from principal.
  - Mapped authorization failures to `403 Forbidden`.
  - Added safe handling when principal/claim is missing.
- **Tests**
  - Expanded `OnboardingControllerTests` with forbidden-path coverage (unauthorized actor and missing-claim scenarios).
  - Expanded `OnboardingServiceTests` with ownership and cross-tenant authorization cases.
  - Expanded `SqlServerIntegrationTests` with onboarding cross-tenant boundary coverage and actor-aware idempotent provisioning expectations.

## 17) Identity/auth module hardening completed
Implemented plan-aligned authentication and role policy enforcement:

- **Identity claims**
  - Added `ApplicationUserClaimsPrincipalFactory` with role, account, display-name, and active-status claims.
- **Authorization policies**
  - Registered `AccountantOnly`, `ClientOnly`, and `Management` policies.
  - Configured role enforcement against the custom `RoleType` claim.
- **Web API auth surface**
  - Added `POST /api/auth/login` with active-user validation and lockout-on-failure.
  - Added authorized `POST /api/auth/logout`.
  - Added non-disclosing `POST /api/auth/password-reset-start` with reset-token generation for active users.
- **Protected API alignment**
  - Added Accountant management policy to companies and users APIs.
  - Added Accountant policy to onboarding payment-result completion.

## 18) Dashboard upload vertical implemented
Implemented the next dashboard functional vertical:

- **Application upload contracts**
  - Added `IUploadsService`, upload intent/finalize/list models, and `IFileStorageService`.
  - Added upload 5 MB and supported MIME-type validation.
  - Added Accountant company-scope and assigned-client company authorization.
  - Added idempotent image finalization and monthly upload-point accumulation.
- **Storage/API seam**
  - Added local development storage implementation and short-lived intent response.
  - Added authenticated `POST /api/uploads/intents`, `POST /api/uploads/finalize`, and `GET /api/uploads` endpoints.
- **Blazor page**
  - Added authorized Interactive Server `/dashboard/upload` page.
  - Added file selection, company/notes inputs, upload status, and recent uploads grid.
- **Tests**
  - Added `UploadsServiceTests` for validation, permissions, persistence, points, and idempotency.
  - Added `UploadsControllerTests` for principal and forbidden behavior.

## 19) Dashboard search/edit vertical implemented
Implemented the next dashboard functional vertical after upload:

- **Application search/edit contracts and service**
  - Added `Application/SearchEdit/ISearchEditService.cs` and `Application/SearchEdit/SearchEditService.cs`.
  - Implemented account-scoped authorized image search (file name/company/notes query support).
  - Implemented metadata update flow with role/scope-aware write enforcement.
  - Added edited-image upload intent + finalize workflow with 5 MB/type validation.
  - Added `ImageRevision` persistence and idempotent finalize behavior for repeated object keys.
- **API surface**
  - Added authenticated `Controllers/SearchEditController.cs` with principal-based actor resolution.
  - Added endpoints:
    - `GET /api/search-edit/images`
    - `PUT /api/search-edit/images/{imageId}/metadata`
    - `POST /api/search-edit/images/{imageId}/edit-intents`
    - `POST /api/search-edit/images/{imageId}/edit-finalize`
  - Added request/response DTOs with forbidden/not-found/validation mappings.
- **Blazor page**
  - Added authorized Interactive Server `/dashboard/search-edit` page (`Components/Pages/DashboardSearchEdit.razor`).
  - Included role display, search/filter, image selection, metadata save, and edited-file finalize flow.
- **Tests and validation**
  - Added `ReceiptFish.Tests/SearchEditServiceTests.cs`.
  - Added `ReceiptFish.Tests/SearchEditControllerTests.cs`.
  - Expanded `ReceiptFish.Tests/SqlServerIntegrationTests.cs` with search/edit finalize-revision workflow coverage (including idempotent replay).
  - Validation results:
    - `dotnet build ReceiptFish.slnx` succeeded.
    - Targeted `dotnet test` filter for search/edit suites succeeded: 9/9 passed.

## 20) Dashboard reports vertical implemented
Implemented the dashboard reporting workflow at `/dashboard/reports`:

- **Application service**
  - Added date-range report contracts and `ReportsService` for account activity summaries grouped by company and user.
  - Enforced active-user, tenant, and readable-company scope checks for both Accountant and Client roles.
  - Added monthly upload-point summaries for Accountants only; Client reports omit account-wide billing usage.
  - Included every calendar month overlapping the selected range, with zero totals when no points are recorded.
- **API surface**
  - Added authenticated `GET /api/reports` with account and UTC date-range inputs.
  - Mapped invalid date ranges to validation errors and unauthorized scope to `403 Forbidden`.
- **Blazor page**
  - Added authorized Interactive Server `/dashboard/reports` page with date selection, activity totals, company/user breakdowns, and Accountant-only monthly points.
- **Tests and validation**
  - Added focused service/controller tests for date filtering, company scoping, Client restrictions, API authorization, and validation.
  - Added SQL Server provider workflow coverage for report queries and monthly upload points.
  - `dotnet build ReceiptFish.Tests\ReceiptFish.Tests.csproj` succeeded.
  - `dotnet test ReceiptFish.Tests\ReceiptFish.Tests.csproj --no-build --filter "FullyQualifiedName~Reports"` succeeded: 7/7 passed, including the SQL Server provider workflow.

## 21) Dashboard Companies vertical implemented
Implemented the Accountant management UI at `/dashboard/companies`:

- Confirmed and reused the existing Companies API and application service for scoped list, create, and update workflows.
- Added the Companies Blazor page with company list/detail editing, active status, notes, input validation, and service-backed create/update operations.
- Added Accountant-only Companies navigation links across the dashboard pages; the Users link will be added when its route is implemented.
- **Validation**
  - `dotnet build ReceiptFish\ReceiptFish.csproj` succeeded.
  - `dotnet build ReceiptFish.Tests\ReceiptFish.Tests.csproj` succeeded.
  - Targeted Companies service/controller tests passed: 13/13.

## 22) Dashboard Users vertical implemented
- Added the Accountant-only `/dashboard/users` page, scoped company selector, client list, validated create/edit form, and Accountant dashboard navigation.
- Added `GET /api/users/companies` and the corresponding service query for accessible companies and company-specific management permissions.
- Corrected Users service authorization: inactive, Client, and cross-account actors are rejected; non-admin Accountants are read-only; administrator rights are company-scoped; transferring a client requires administrator rights in both companies. Ambiguous membership updates are rejected explicitly.
- Changed routed components to use `AuthorizeRouteView` with cascading authentication state so page authorization attributes are enforced.
- **Validation**
  - Test project build succeeded; the targeted Users UI/service/controller, SQL Server Users workflow, Companies service, and Reports regression selection passed: 37/37.
  - Local smoke test: `/` returned HTTP 200; unauthenticated `/dashboard/users` returned HTTP 302 to `/Account/Login`.
- **Known limitations**
  - Creating a client currently saves a profile and company membership only; it does not provision credentials or send an invitation. The configured `/Account/Login` redirect does not yet have a corresponding page.
  - Company-management authorization still treats an administrator scope on one company as account-wide in its existing service; align it with the scoped permission requirements before relying on that page for production.

## Resume Point
- Last completed implementation step: Dashboard Users page, scoped Users authorization, and dashboard route-authorization wiring.
- Last completed validation step: see section 22.

## Next Action (for new session)
1. Provision credentials and send invitation emails for administrator-created Accountant and Client users. Implement secure, time-limited, single-use activation links, password setup, scoped resends, and explicit handling of delivery failures and expired links; test activation, replay, authorization, and sign-in.
2. Complete the login page and configure the cookie login path to it so newly activated users can sign in.
3. Align Companies management authorization with company-scoped administrator permissions and add cross-company regression tests.
4. Continue the remaining v1 work: real Backblaze B2 uploads/downloads, Stripe/Twilio/inbound email integrations, and end-to-end page/workflow tests.
