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
  - `Infrastructure/Identity/*`
  - `Infrastructure/Bootstrap/*`
  - `Infrastructure/Providers/*`
  - `Infrastructure/DependencyInjection.cs`
  - `Migrations/*`
- Application:
  - `Application/Onboarding/*`
  - `Application/Companies/*`
  - `Application/Users/*`
  - `Application/Uploads/*`
  - `Application/SearchEdit/*`
  - `Application/Reports/*`
  - `Application/IntakeStatus/*`
  - `Application/Providers/*`
  - `Application/Abstractions/IApplicationDbContext.cs`
  - `Application/DependencyInjection.cs`
- API:
  - `Controllers/OnboardingController.cs`
  - `Controllers/CompaniesController.cs`
  - `Controllers/UsersController.cs`
  - `Controllers/UploadsController.cs`
  - `Controllers/SearchEditController.cs`
  - `Controllers/ReportsController.cs`
  - `Controllers/IntakeStatusController.cs`
  - `Controllers/ProvidersController.cs`
  - `Onboarding.http`
- Blazor UI:
  - `Components/Routes.razor`
  - `Components/DashboardNavigationPolicy.cs`
  - `Components/Pages/*`
- Tests:
  - `ReceiptFish.Tests/ArchitectureSmokeTests.cs`
  - `ReceiptFish.Tests/SqlServerIntegrationTests.cs`
  - `ReceiptFish.Tests/*Tests.cs`

## Current State
- Database plan phases 1–7 are implemented and checkpoint-validated.
- Bootstrap seeding scaffold is implemented and disabled by default.
- Onboarding, companies/users management, scoped authorization hardening, identity/auth policies, and dashboard/public Blazor workflows are implemented through step 27.
- Credential-free Stripe/Twilio provider scaffold is implemented with disabled-safe behavior and status endpoints.
- Post-merge package warning/vulnerability remediation is completed.
- Planning docs and deployment runbook reflect implementation and operational steps through the remediation update.

## Resume Point
- Last completed implementation step: post-merge warning and vulnerability remediation (`Step 27`).
- Last completed validation step:
  - `dotnet build .\ReceiptFish.slnx` succeeded with 0 warnings;
  - `dotnet list .\ReceiptFish.slnx package --vulnerable --include-transitive` reported no vulnerable packages.
- Effective stop point: implementation is ready to proceed to real Stripe/Twilio provider integrations when credentials are available.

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
Implemented the search/edit dashboard vertical:

- **Application search/edit contracts**
  - Added `ISearchEditService` with search, detail, metadata update, edited-image intent, and edited-image finalize operations.
  - Added scoped read/write authorization for Accountant and Client roles.
  - Added 5 MB and supported content-type validation for edited-image finalization path.
- **API surface**
  - Added authenticated `SearchEditController` endpoints:
    - `GET /api/search-edit/images`
    - `GET /api/search-edit/images/{imageId}`
    - `PUT /api/search-edit/images/{imageId}/metadata`
    - `POST /api/search-edit/images/{imageId}/edited-intents`
    - `POST /api/search-edit/images/{imageId}/edited-finalize`
  - Added forbidden/not-found and validation response handling.
- **Persistence behavior**
  - Added edited-image finalization flow that creates a new `Image` record with `SourceType=Edited`.
  - Added `ImageRevision` persistence linking prior/new object keys and revision notes.
- **Blazor page**
  - Added authorized Interactive Server `/dashboard/search-edit` page.
  - Added query, row selection, metadata update, and edited finalize interactions.
- **Tests**
  - Added `SearchEditServiceTests` for scope filtering, write authorization, and revision creation.
  - Added `SearchEditControllerTests` for principal, forbidden, and not-found behavior.

## 20) Dashboard reports vertical implemented
Implemented the reports dashboard vertical:

- **Application reports contracts**
  - Added `IReportsService` and summary DTOs for company activity, user activity, and monthly upload points.
  - Added scoped authorization filtering for Accountant and Client roles.
  - Added date-range validation and monthly bucket selection logic.
- **API surface**
  - Added authenticated `ReportsController` endpoint:
    - `GET /api/reports/summary`
  - Added forbidden and validation response handling.
- **Blazor page**
  - Added authorized Interactive Server `/dashboard/reports` page.
  - Added date-range and optional company filters plus company/user/points summary tables.
- **Tests**
  - Added `ReportsServiceTests` for scope filtering, unauthorized company filtering, and monthly points range behavior.
  - Added `ReportsControllerTests` for principal, forbidden, validation, and success response behavior.

## 21) Dashboard intake status feed implemented
Implemented inbound processing visibility in the dashboard:

- **Application intake contracts/service**
  - Added `IIntakeStatusService` and feed models for unified email/SMS status items.
  - Implemented scoped authorization filtering for Accountant and Client roles.
  - Added bounded feed retrieval (`take` clamp) and cross-channel ordering by received time.
- **API surface**
  - Added authenticated `IntakeStatusController` endpoint:
    - `GET /api/intake-status/feed`
  - Added principal-based actor resolution and forbidden handling.
- **Blazor integration**
  - Updated authorized Interactive Server `/dashboard/reports` page.
  - Added inbound intake status table rendering alongside report summaries.
- **Tests**
  - Added `IntakeStatusServiceTests` for scope filtering, unauthorized company filtering, and channel ordering.
  - Added `IntakeStatusControllerTests` for principal/forbidden/success behavior.

## 22) SQL-provider reports and intake-status integration coverage completed
- Added `SqlServerIntegrationTests` coverage for reports date-range filtering, monthly upload points, and company permission boundaries.
- Added SQL Server coverage for intake-status scope filtering and email/SMS cross-channel newest-first ordering.
- Fixed `ReportsService` monthly-year-range filtering to use SQL-translatable string range predicates.
- Validation completed:
  - Test project build succeeded.
  - Reports and intake-status integration tests passed: 2/2.

## 23) Blazor navigation and role-visibility workflow completed
- Added cascading authentication and `AuthorizeRouteView` handling to the Blazor router.
- Added shared role-aware dashboard navigation for Accountant and Client users.
- Replaced duplicated dashboard links on Upload, Search/Edit, and Reports pages.
- Added Accountant-authorized `/dashboard/companies` and `/dashboard/users` management pages backed by existing application services.
- Added route discovery, dashboard authorization, management-role, and tab-visibility tests.

## 24) Public Blazor page workflows completed
- Replaced the landing template with ReceiptFish navigation and a How-It-Works demo dialog.
- Added `/login` using existing Identity sign-in validation and dashboard redirect behavior.
- Added `/register` with registration-draft creation and checkout-pending transition.
- Added `/checkout` with draft preloading and a provider-safe checkout attempt placeholder.
- Added page-lifetime demo routes:
  - `/demo/upload`
  - `/demo/email`
  - `/demo/text`
- Added public-route discovery and `[AllowAnonymous]` coverage to `PageNavigationTests`.

## 25) Login, logout, and password-reset UI completed
- Added `/forgot-password` with non-disclosing password-reset start behavior using `UserManager`.
- Added `/logout` with authenticated sign-out and landing-page redirect.
- Added the Forgot Password link to `/login`.
- Added Log Out to shared dashboard navigation.
- Extended `PageNavigationTests` for forgot-password, logout, public, and authorized route metadata.

## 26) Credential-free Stripe/Twilio provider scaffold completed
- Added strongly typed `StripeProviderOptions` and `TwilioProviderOptions` configuration sections.
- Added provider application contracts for Stripe checkout sessions and Twilio SMS sending.
- Added disabled-safe provider implementations that return no live result while providers are disabled.
- Registered both providers and non-secret configuration defaults in application infrastructure.
- Added `GET /api/providers/status` plus credential-safe 503 seams for Stripe checkout and Twilio SMS operations.
- Added `ProviderScaffoldTests` for disabled provider behavior and status reporting.

## 27) Post-merge warning and vulnerability remediation completed
- Upgraded `Microsoft.AspNetCore.Identity.EntityFrameworkCore` from `10.0.0` to `10.0.16` in:
  - `ReceiptFish/ReceiptFish.csproj`
  - `ReceiptFish.Infrastructure/ReceiptFish.Infrastructure.csproj`
- Removed redundant `System.Security.Cryptography.Xml` package reference from `ReceiptFish.Infrastructure.csproj` (resolved `NU1510`).
- Added explicit package pin in `ReceiptFish.Infrastructure.csproj`:
  - `System.Security.Cryptography.Pkcs` version `9.0.23`
  - Resolved transitive `NU1902` / `NU1903` advisories tied to older `9.0.4`.
- Validation completed:
  - `dotnet build .\ReceiptFish.slnx` succeeded with **0 warnings**.
  - `dotnet list .\ReceiptFish.slnx package --vulnerable --include-transitive` reported **no vulnerable packages**.

## 28) Stripe webhook destination configured (configuration checkpoint)
- Configured Stripe webhook destination URL in Stripe Dashboard:
  - `https://receiptfish.com/api/providers/stripe/webhook`
- Confirmed route alignment with the planned provider API structure.
- This is a configuration checkpoint only; webhook code handling is still pending implementation.

## Resume Point
- Last completed implementation step:
  - Stripe webhook destination configured (`Step 28` configuration checkpoint).
- Last completed validation step:
  - Solution build succeeded with `0` warnings.
  - Vulnerability scan reported no vulnerable packages across all projects.

## Next Action (for new session)
1. Implement `POST /api/providers/stripe/webhook` endpoint in the web API.
2. Validate Stripe webhook signature using `Stripe:WebhookSecret`.
3. Handle required Stripe checkout events and map them to onboarding payment-result processing.
4. Add/update tests for webhook signature validation, event routing, and idempotent result handling.
5. Add real Twilio SDK SMS and inbound webhook/signature implementation when Twilio credentials are available.
6. Add richer workflow tests and rendered interaction coverage for public and dashboard pages.
7. Push migrations to Everleap SQL Server after the new connection secret is configured by the user.
