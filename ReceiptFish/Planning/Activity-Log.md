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

## Historical Current State (after Step 27)
- Database plan phases 1–7 are implemented and checkpoint-validated.
- Bootstrap seeding scaffold is implemented and disabled by default.
- Onboarding, companies/users management, scoped authorization hardening, identity/auth policies, and dashboard/public Blazor workflows are implemented through step 27.
- Credential-free Stripe/Twilio provider scaffold is implemented with disabled-safe behavior and status endpoints.
- Post-merge package warning/vulnerability remediation is completed.
- Planning docs and deployment runbook reflect implementation and operational steps through the remediation update.

## Historical Resume Point (after Step 27)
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

## 29) Local provider secrets configured
- Added Twilio, Backblaze B2, and Stripe configuration values to the local .NET User Secrets store for development.
- Stripe values belong to the Stripe test account and are for test-mode use only.
- No credential values are recorded in this activity log.

## 30) Mobile upload planning update added
- Updated `Planning/Initial-plan.md` to include mobile-only dashboard upload behavior.
- Documented that mobile app users navigating to Dashboard Upload should be routed to a dedicated mobile-only page with camera-first upload flow.
- Documented that the mobile flow must still capture company selection and optional comments and continue to use existing API authorization contracts.
- Removed temporary `scripts/Set-BackblazeUserSecrets.ps1` per user preference to avoid keeping the script in the repository.

## 31) Mobile camera-first scope promoted to primary plan
- Updated `Planning/Initial-plan.md` to remove phase-2 wording for mobile-only camera-first upload.
- Confirmed mobile-only dashboard upload routing and camera-first behavior are now primary-plan scope.

## Historical Resume Point (after Step 31)
- Last completed implementation/configuration step:
  - Mobile camera-first upload scope promoted to primary plan (`Step 31`).
- Last completed validation step:
  - Solution build succeeded with `0` warnings.
  - Vulnerability scan reported no vulnerable packages across all projects.

## Historical Next Actions (after Step 31)
1. Define how the app identifies "mobile app" context at runtime and map `/dashboard/upload` to the new mobile-only camera-first page for that context.
2. Design and implement the mobile-only upload page UX (camera-first capture, company selection, optional comments, and submit).
3. Ensure the mobile upload page reuses current upload API contracts and permission checks without introducing weaker authorization paths.
4. Implement `POST /api/providers/stripe/webhook` endpoint in the web API.
5. Validate Stripe webhook signature using `Stripe:WebhookSecret`; use test-mode credentials and Stripe CLI forwarding for local webhook testing.
6. Handle required Stripe checkout events and map them to onboarding payment-result processing.
7. Add/update tests for webhook signature validation, event routing, idempotent result handling, and mobile upload routing behavior.
8. Implement real Twilio SDK SMS and inbound webhook/signature handling using the configured development credentials.
9. Add Backblaze configuration binding and S3-compatible storage integration using the configured B2 values.
10. Push migrations to Everleap SQL Server after the new connection secret is configured by the user.

## 32) Phone-browser upload routing started
- Selected mobile browsers on phones as the trigger, rather than a native app or installed web app. Browser mobile hints and phone user-agent fallback are presentation heuristics only, not authorization checks.
- Added routing from `/dashboard/upload` to the authenticated `/dashboard/upload/mobile` destination for recognized phones; desktop and tablet browsers stay on the existing route.
- The mobile destination explicitly indicates that camera upload is not yet available.
- Discovered that the existing dashboard upload opens the selected file but does not transfer its contents; finalization records metadata and upload points without verifying stored bytes. The local storage provider returns an upload URL, but no content endpoint is implemented. Do not copy this behavior into the mobile flow or treat an intent as a completed upload.
- Validation: solution build succeeded; all 48 targeted `PageNavigationTests` passed. Browser-level redirect testing remains outstanding.

## 33) Verified upload groundwork implemented
- Added a Backblaze S3-compatible provider, strongly typed configuration, short-lived signed PUT URLs, and object metadata/version checks. Credentials remain in user secrets or host settings.
- Added persisted upload intents bound to account, company, user, file details, and expiry. Finalization checks the stored object's provider, bucket, key, size, content type, and immutable version before recording image metadata, access rules, and points in one save.
- The desktop dashboard now sends the selected file to the signed URL before requesting finalization. Added migration `AddVerifiedUploadIntents`; it has been tested on an isolated temporary SQL Server database but not applied to the configured application database.
- Restricted unfiltered recent-upload results to companies the user is authorized to read.
- Validation: solution build succeeded; all 176 .NET tests passed; the EF model matches the last migration; the vulnerability scan found no vulnerable packages. The headless Edge transfer harness passed with mocked HTTP responses; it does not test a real Backblaze upload or bucket CORS.
- The installed EF CLI reports that its version (`10.0.0`) is older than the runtime (`10.0.16`); migration generation and model verification succeeded despite the warning.
- Remaining risks: signed PUTs are not size-limited at the storage boundary; abandoned objects/intents need cleanup; the edited-image flow remains on the older unverified local provider; and version-specific downloads have not been implemented. Do not treat this as production-ready until addressed.

## 34) Handoff and next-action decisions
- The user selected the configured isolated Backblaze test bucket for live upload validation and authorized applying `AddVerifiedUploadIntents` only if the effective application database is verified to be local development.
- Neither the live Backblaze test nor the application database migration has been run. The temporary SQL Server integration-test database was migrated and removed by the test; it is not the application database.
- No credentials, connection strings, signed URLs, or other secret values are recorded in this log.
- The user requested that this session log progress and next actions only; no further coding or deployment is authorized as part of this logging request.

## 35) Development database target safety check
- Examined the web application's database registration and Development configuration precedence without recording connection values or credentials.
- The effective Development connection comes from local user secrets. Its configured server is not a loopback name, does not match this computer's name, and does not resolve exclusively to addresses on this computer; it is therefore not confirmed to be a local development database.
- No database connection, migration, or other database change was attempted. `AddVerifiedUploadIntents` remains unapplied to the configured application database unless independently established otherwise.
- Next step: ask the user to configure a confirmed local development database and recheck the effective connection, or identify and explicitly authorize the existing target before any remote database change.

## 36) Dedicated local development database configured
- The user chose a local database. Verified that SQL Server LocalDB is available and that the dedicated `ReceiptFishLocalDevelopment` database did not already exist.
- Configured the `http` and `https` development launch profiles to use that LocalDB database with Windows authentication, without changing the existing connection in user secrets. Launches without those profiles and EF commands may still use the existing secret or other configuration; see `Deployment-plan.md` for the explicit local migration command.
- Applied all six migrations, including `AddVerifiedUploadIntents`, to the explicitly selected LocalDB database. Verified the migration history, `UploadIntents` table, and `Images.StorageVersionId` column. No remote database was changed.
- Validation: solution build succeeded and the targeted `VerifiedUploadSqlServerTests` test passed (1/1). A live Backblaze browser upload was not performed. The new local database is separate and does not contain existing accounts from another database.
- Next step: validate the configured isolated Backblaze test bucket with a non-sensitive file and the verified local application, including browser PUT/CORS, storage metadata and version ID, finalization, and failure behavior. Clean up only test-created objects and versions; do not expose secrets or signed URLs.

## 37) Backblaze live-test prerequisite check
- Verified that the migrated local development database is reachable and the required Backblaze configuration fields are present, without recording their values.
- The effective Backblaze service URL is a bare S3 hostname with surrounding whitespace, not the absolute HTTPS URI required by the current provider. The configured signing region does not match the endpoint's region, even after trimming.
- For a read-only preflight probe only, constructed an HTTPS endpoint from the trimmed hostname without changing configuration. PUT preflights for `http://localhost:5175` and `https://localhost:7285`, requesting the `Content-Type` header, both returned HTTP 403 `AccessDenied` with no matching CORS allow headers. This alone does not establish whether the configured bucket is incorrect or its CORS rules are missing.
- No local test account, remote object, object version, or bucket configuration was created or changed; no cleanup was needed. No live browser PUT, stored metadata/version check, finalization, or failure-path validation was performed. No build or test suite was run in this prerequisite-only session.
- Next step: correct the Development service URL to an absolute HTTPS endpoint and the signing region to the endpoint's region; verify the configured bucket is the authorized isolated test bucket and configure its CORS to allow the exact local origins, `PUT`, and `Content-Type`. Recheck preflight before attempting the live test. Do not record credentials or signed URLs.

## 38) Backblaze prerequisite recheck after user configuration changes
- The user reported correcting the settings and CORS and selected a recheck-only session. No configuration edits, database access, account creation, signed uploads, or bucket mutations were performed.
- Checked Development appsettings, local user secrets, and current-process environment overrides in memory. All required Backblaze fields are present; the service URL parses as absolute HTTPS with a recognized Backblaze S3 hostname, and its region matches the configured signing region. Surrounding endpoint whitespace remains, but `System.Uri` accepts it; no normalization was persisted. Neither development launch profile overrides Backblaze settings. A separately running IDE/application process may have different environment overrides.
- Repeated anonymous `OPTIONS` probes against an object path in the configured bucket for `http://localhost:5175` and `https://localhost:7285`, requesting `PUT` and `content-type`. Both returned HTTP 403 `AccessDenied` without CORS allow-origin, allow-methods, or allow-headers. The probes did not send credentials or write objects.
- CORS prerequisites remain blocked. These results do not distinguish an incorrect bucket target from missing or mismatched bucket CORS rules, and do not verify credentials or the isolated test bucket's identity.
- No live browser PUT, stored metadata/version check, finalization, or failure-path validation was performed. No credentials, endpoint/bucket values, signed URLs, or provider response bodies were logged. No cleanup is needed because no objects or versions were created.
- Validation: solution build succeeded. Application code was unchanged; automated tests were not rerun. Reviewed the activity-log update for accurate scope and secret-free results.
- Next step: verify that the effective bucket is the authorized isolated test bucket and inspect its saved S3-compatible CORS rules for both exact origins, `PUT`, and `Content-Type`; repeat the same preflights before any live upload. Configuration changes require separate authorization. After preflights pass and live testing is authorized, use a non-sensitive file and the explicit LocalDB launch profile, verify stored metadata/version and finalization, and clean up only test-created objects/versions. Stripe remains a separate future task: use test-mode credentials and Stripe CLI forwarding for local signature/idempotency testing.

## 39) Local test setup and login cookie fix
- The user reported saving B2 CORS rules and provided successful HTTP 200 preflight responses for both local origins with `PUT` and `content-type`. The effective application bucket still needs to be confirmed as the authorized isolated test bucket before a live upload.
- The user ran the local bootstrap with the `https` launch profile; its output reported successful accountant administrator provisioning. A SQL Server MARS/savepoints warning was emitted; no bootstrap failure was reported. No passwords or storage credentials are recorded here.
- A login attempt failed because the interactive Blazor handler tried to issue an Identity cookie after the response started. Changed the login form to static SSR with form-bound state so cookie creation occurs during the HTTP form POST. The existing active-user check, password verification, lockout behavior, and destination remain in place.
- Added isolated in-memory HTTP tests for successful cookie issuance and rejection of incorrect passwords, inactive users, and missing users. The isolated solution build and all 180 tests passed. A normal build was blocked by the still-running application locking its executable; validation used separate temporary build artifacts instead. The user's running application must be stopped and restarted to use the fix.
- The direct `/login` route should be used for the next check; the default unauthenticated Identity redirect path may still point to a route this application does not implement. Browser sign-in and the real B2 upload have not been retested after the fix.

## Current Resume Point
- The user-reported B2 preflights passed for both local origins after CORS configuration. Confirm the effective app bucket is the authorized isolated test bucket before any live upload.
- Both development launch profiles target the migrated `ReceiptFishLocalDevelopment` LocalDB database. The pre-existing database connection secret remains unchanged and is not known to be local; do not run an unqualified EF database update against it.
- The desktop upload implementation and `AddVerifiedUploadIntents` migration are in the workspace. The mobile camera-first page, version-specific downloads, and verified edited-image uploads remain unimplemented.
- Latest validation: isolated solution build succeeded and all 180 tests passed, including HTTP login tests. The Edge transfer harness used mocked HTTP responses, not a live B2 bucket or browser CORS check.
- The implementation is not production-ready: the signed PUT does not enforce the 5 MB limit at the storage boundary, expired intents and abandoned objects lack cleanup, and the edited-image flow remains unverified.

## Next Actions (for a future implementation session)
1. Stop the old app, disable bootstrap in its launch environment, rebuild and restart using the explicit local `https` launch profile, and verify browser sign-in at `/login` without sharing credentials. Investigate the separate default Identity login redirect and the MARS/savepoint warning.
2. Confirm the effective Backblaze bucket is the authorized isolated test bucket. With live-test authorization, use a non-sensitive file to validate browser PUT, stored metadata and version ID, finalization, and failure behavior. Limit cleanup to test-created objects and versions and coordinate it with test database records; do not expose credentials or signed URLs. Do not claim version-specific download validation until implemented and tested.
3. Enforce the 5 MB limit at the storage boundary and implement safe cleanup of expired intents and abandoned objects; add coverage for failures and concurrent finalization.
4. Secure edited-image upload and version-specific download paths, preserving account, company, user, and object-version authorization.
5. Build and test the phone-browser camera-first upload form with company selection and optional comments, reusing the verified upload flow and existing permissions. Complete browser-level mobile routing tests.
6. Implement the Stripe webhook, validate signatures and event idempotency, and use Stripe test-mode credentials with Stripe CLI forwarding for local testing.
7. Complete Twilio integration and, after the user configures the Everleap connection secret and authorizes deployment, apply migrations to Everleap SQL Server.

## 40) Step 1 implementation: login-path stabilization and MARS warning reduction
- Implemented login route aliases so default Identity unauthenticated redirects that target `/Account/Login` or `/Identity/Account/Login` resolve to the existing custom login page. This preserves current `/login` behavior while preventing dead-end redirects.
- Updated development connection strings used by launch profiles and fallback appsettings to `MultipleActiveResultSets=false` to reduce SQL Server savepoint warning noise during local transactional flows.
- Added HTTP integration coverage for both alias routes to ensure they render the login page, alongside existing redirect/cookie tests.
- Validation: targeted login HTTP tests and a solution build were run successfully after the changes.
- Next step strategy: proceed to live Backblaze validation only after confirming the effective bucket is the authorized isolated test bucket; run the explicit local `https` profile and verify browser PUT/CORS + metadata/version/finalization/failure behavior with non-sensitive files and scoped cleanup only.
- Stripe local testing strategy note: keep Stripe work isolated to a later step using test-mode API keys, webhook signature secret, and Stripe CLI `listen --forward-to` for idempotent local webhook replay.

## 41) Step 2 implementation support: explicit upload verification metadata in API/UI
- Implemented step-2 support changes so live upload validation can explicitly confirm stored metadata and immutable object version after finalization without exposing signed URLs or secrets.
- Extended upload summary contracts and API responses to include `BucketName` and `StorageVersionId`, mapped from persisted `Images` records.
- Updated dashboard upload UX to display bucket + version columns for recent uploads and include version status in the success message, enabling immediate operator verification after a live test upload.
- Added/updated test coverage for the extended upload summary contract and metadata assertions; full test suite passed.
- Validation: solution build succeeded; test run completed with 183 passed and 0 failed.
- Next step strategy: execute the authorized live test run against the isolated bucket (intent -> browser PUT -> finalize), verify the displayed bucket/version values match persisted records, then perform failure-path validation and scoped cleanup for only test-created objects/versions and records.
- Stripe local testing strategy note: unchanged from step 1; keep Stripe webhook validation isolated to later work with test-mode keys and Stripe CLI forwarding/replay.

## 42) Live upload validation prerequisites and harness planning
- The user confirmed that the configured bucket is the authorized isolated test bucket and authorized cleanup only of data created by the test.
- The solution build succeeded. The explicit local HTTPS launch profile was started with bootstrap disabled; the dedicated LocalDB database has the verified-upload migration, an accountant, and a company. No remote database was accessed.
- Read-only CORS preflights for both development origins returned HTTP 200 with the required allow-origin, PUT, and content-type headers. No live object or version was created by these checks.
- Browser automation and exact-version cleanup are not available in the existing workspace. The user selected building a scoped test harness; the live browser upload, metadata verification, failure checks, and cleanup have not yet been performed.
- Resume point: design and validate a harness that uses a uniquely named temporary LocalDB database and test identity, tracks only test-created object keys and versions, and preserves recovery information if cleanup fails. Do not send live uploads until safe cleanup and secret-free reporting are verified.
- Stripe remains separate: use test-mode credentials and Stripe CLI forwarding/replay for later local webhook signature and idempotency testing.

## 43) Scoped live-upload harness and offline checks
- Added a standalone opt-in harness under `tools/LiveUploadHarness` and isolated cleanup-safety tests under `tools/LiveUploadHarness.Tests`. The harness uses a uniquely created LocalDB database and test identity, checks the child server's own binding, and avoids the configured application database.
- Added guarded deletion of an exact test object version only after matching the version and run-specific bytes; unexpected versions, truncated listings, uncertain upload outcomes, and cleanup errors retain recovery data rather than deleting unrelated objects. A failed cleanup produces a nonzero exit code.
- Eight offline cleanup tests passed. A headless Edge prerequisite check passed. The local sign-in and interactive upload page check passed after correcting the harness's match for fingerprinted JavaScript assets and committing the notes binding; each temporary database was removed and no storage was accessed.
- The authorized live run stopped at the read-only version-list preflight with HTTP 403 `InvalidAccessKeyId`. Confirmed its temporary LocalDB database was not created; no object or version was uploaded, and no cleanup was needed. The key ID and key fields are present without surrounding whitespace or control characters; no values are recorded here.
- Added `--check-storage` to repeat only signed version listing and CORS preflights, with sanitized error reporting and no database or object creation. The harness documentation describes the opt-in live run and conservative recovery procedure.
- Resume point: the user should verify the configured Backblaze application key ID and matching key belong to the correct account, region, and authorized isolated bucket, with permissions for version listing, reading, writing, and deleting test versions. Do not share credentials. Re-run `--check-storage` after configuration changes; only then retry the authorized live test and scoped cleanup. The browser PUT, metadata/version checks, and failure-path validation remain outstanding.
- Stripe remains a later task: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency testing.

## 44) Live upload retry and scoped recovery
- The user refreshed the keys and requested the live test again. Signed version listing and CORS preflights passed, and finalization without an uploaded object was rejected.
- The browser reported an exception during the upload phase. The harness retained local database `ReceiptFishLiveUpload_dde8eb8d7a85484495d380bceb7715a2`; inspection showed two intents, one completed intent, and one image. The test server stopped. No credentials, storage object keys, versions, or signed URLs are recorded here.
- After both intents expired, a read-only recovery inspection verified the isolated test records, the exact stored object version, and the run-specific file bytes. The authorized recovery removed only that version, verified its absence, and deleted the retained test database. No application database was changed.
- Added narrowly scoped `--inspect-recovery` and `--recover` harness commands for the matching one-missing/one-completed test shape, with database ownership, expiry, version, and bytes checks. Added offline coverage for mismatched identities, buckets, versions, unexpired intents, unrelated data, and read-only inspection; 27 harness tests passed.
- Validation: solution build succeeded, all 15 targeted upload-service tests passed, and the recovered test database was confirmed absent.
- Resume point: diagnose the browser-side `PlaywrightException` before claiming the end-to-end live test passed. The harness now reports finer-grained browser stages without sensitive data. The live PUT, finalization, stored version, bytes, missing-object rejection, and scoped cleanup were observed; browser success-message/version-display verification remains outstanding. Do not retry live uploads until prepared to recover any new test objects.
- Stripe remains separate: use test-mode credentials and Stripe CLI forwarding/replay for later local webhook signature and idempotency testing.

## 45) Current resume point and next-context strategy
- Latest completed work: the live test's exact object version was verified and deleted, its isolated LocalDB test database was removed, and scoped recovery commands and tests were added. There is no outstanding cleanup from that run.
- The end-to-end live test has **not** passed: a `PlaywrightException` occurred during the browser upload phase, and the original diagnostic did not identify the precise operation. The stored test image and its version/bytes were verified independently, but the browser success message and displayed version were not verified. The cause may be in the browser automation or the application; it has not been determined.
- Next implementation strategy: first reproduce and diagnose the browser upload flow without live storage writes, using a mocked or controlled storage path while exercising the actual Blazor component and Playwright interactions. Use the harness's finer-grained stage diagnostics; do not print credentials, signed URLs, or provider response bodies. Fix the demonstrated root cause and add focused regression coverage.
- Validate the fix with the standalone harness tests, relevant upload-service tests, the local browser check, and a solution build. Once the offline flow passes, verify the effective bucket is still the authorized isolated test bucket and confirm live-test authorization before rerunning the browser PUT/finalize/display checks. Clean up only test-created versions and local records; preserve recovery information if ownership or cleanup is uncertain. `tools/LiveUploadHarness/README.md` documents the inspection and recovery commands and their supported scope.
- The `http` and `https` development profiles select the dedicated `ReceiptFishLocalDevelopment` LocalDB database; unqualified EF commands may use a different connection from user secrets. Do not make remote database changes without explicit target verification and authorization.
- Stripe remains separate future work: use test-mode credentials and Stripe CLI forwarding/replay for local webhook signature and idempotency testing.
- This session's request was to record progress and next actions only; no further implementation, live test, configuration change, or deployment was performed or authorized by this logging request.

## 46) Offline Playwright exception investigation
- Reproduced the exception with the actual Blazor component and upload service using a loopback-only, in-memory storage substitute and a temporary LocalDB database; no real storage credentials or external storage were used. The broad success-text locator matched both the success paragraph and the table, producing a Playwright strict-mode violation.
- Scoped the success assertion to the paragraph and verified the persisted version in both the success message and the matching file's table row. The new `--check-offline-upload` regression also confirms the original broad locator matches multiple elements, and verifies the uploaded bytes and version against the isolated store.
- Validation: the offline upload regression and existing local browser check passed; each temporary database was cleaned up. All 27 standalone harness tests and 15 targeted upload-service tests passed, and the solution build succeeded.
- Resume point: the prior live end-to-end run has not been rerun and is not yet a full pass. Before another live run, confirm the effective bucket is still the authorized isolated test bucket and obtain live-test authorization; verify browser PUT, finalization, and both version displays, then clean only test-created versions and records while retaining recovery information if cleanup is uncertain. No live upload was attempted during this investigation.
- Stripe remains separate future work: use test-mode credentials and Stripe CLI forwarding/replay for local webhook signature and idempotency testing.

## 47) Authorized live browser upload validation
- The user confirmed the configured Backblaze bucket is the isolated test bucket and authorized a live test with cleanup limited to test-created versions and temporary LocalDB records. The solution and standalone harness built successfully; the local test port was available, and read-only version-list and CORS preflights passed.
- The live run rejected finalization without an uploaded object and verified the browser PUT, finalization, persisted and stored metadata, and the version in both the success message and the matching upload row. The harness verified run-specific bytes and deleted only the matching test version, then verified its absence and removed its temporary LocalDB database. An independent LocalDB query confirmed the database is absent. No configured application database was changed.
- No credentials, connection strings, signed URLs, storage object keys, or version values are recorded here. The live browser test passed, but version-specific downloads were not tested and the upload implementation is not production-ready.
- Resume point and next-step strategy: address the 5 MB storage-boundary limit and safe cleanup of expired intents and abandoned objects; add failure and concurrent-finalization coverage. Then secure edited-image upload and version-specific downloads, and implement the phone-browser camera-first flow using existing authorization. Verify targets and obtain authorization before any further live writes or remote database changes.
- Stripe remains separate future work: use test-mode credentials, validate webhook signatures and idempotency, and use Stripe CLI forwarding/replay for local testing.

## 48) Upload hardening investigation
- The browser currently receives a reusable presigned PUT URL without a storage-enforced size bound. Finalization checks object size after upload; intent completion uses a database concurrency token. Safe cleanup must account for in-flight uploads, multiple object versions, and concurrent finalization.
- The user chose to retain direct Backblaze uploads and verify provider support. Backblaze documents that browser uploads using presigned POST are unsupported. An offline SDK test confirms an exact `Content-Length` can be included in the PUT signed headers, but does not prove Backblaze enforces it or that a browser supplies it correctly.
- The user confirmed the configured bucket is isolated and authorized a scoped live size probe with deletion limited to test-created versions. Forty standalone harness tests and the intercepted offline browser probe passed; read-only bucket version-list and CORS preflights passed.
- The live probe stopped during its mismatched-length browser PUT with a Playwright exception. It retained `%TEMP%/ReceiptFishSizeProbe_a033cd635bc64fdd945a62ecb1d31323.json`; no production application code or database was changed.
- Added size-probe inspection and recovery commands that verify the run, bucket, endpoint, exact versions, and deterministic test bytes, and reject premature deletion. After the URLs expired and the additional grace period elapsed, no Playwright Edge process remained. Read-only inspection verified one matching test version and both other keys absent; authorized recovery deleted only that version, verified absence, and removed the manifest.
- Improved the probe's negative cases to use a no-redirect HTTP client so browser CORS cannot hide an error response; the matching case still uses a browser. The first failure cause remains unestablished. All 49 standalone harness tests pass; the solution build succeeded.
- The authorized retry stopped during the oversized PUT with `HttpRequestException`. After the browser stopped and the URLs expired plus the recovery grace period, inspection verified one matching test version and both other keys absent. Authorized recovery deleted only that version, verified absence, and removed the retained manifest. No test cleanup remains outstanding.
- Added allowlisted per-case status and HTTP error-category diagnostics for future runs without logging response bodies, signed URLs, or arbitrary provider values. All 50 standalone harness tests passed and the solution build succeeded.
- The user chose offline analysis. A loopback-only HTTPS diagnostic sent the same oversized test payload: an immediate simulated 403 was read successfully, while a simulated connection abort produced `HttpRequestException` with category `Unknown`. This demonstrates a possible transport symptom, not the cause of the Backblaze failure. The diagnostic passed without accessing external storage; no new live probe or database change occurred.
- Resume point: investigate the real transport failure using the sanitized per-case diagnostics or a user-approved debugger, with explicit authorization and scoped recovery before further live writes. Do not rely on storage-boundary enforcement until provider rejection is verified. Then implement enforcement and coordinated cleanup with failure and concurrency tests.
- Stripe remains separate future work: use test-mode credentials and Stripe CLI forwarding/replay to test webhook signatures and idempotency.

## 49) Current handoff: signed-length investigation and upload hardening
- The normal verified browser upload was successfully tested against the isolated Backblaze bucket in section 47, including finalization, stored metadata/version, browser display, and scoped cleanup. That success does **not** establish enforcement of the 5 MB storage-boundary limit or version-specific downloads.
- Direct browser-to-Backblaze uploads remain the chosen architecture. Backblaze documents presigned browser POST uploads as unsupported; the installed S3 SDK can include an exact `Content-Length` in a presigned PUT signature. Provider enforcement of that length has not been established. The application still issues reusable PUT URLs without an enforced storage-side size bound and verifies size only during finalization. The upload-hardening plan is blocked at provider verification; no production enforcement or automatic abandoned-object cleanup was implemented.
- Two authorized signed-length probes were interrupted: the first during a mismatched browser PUT with a `PlaywrightException`, and the second during an oversized HTTP PUT with `HttpRequestException`. Each run's matching test version was independently verified against its run-specific bytes and deleted after the browser stopped, URLs expired, and the recovery grace period elapsed. The other test keys were confirmed absent; both retained manifests were removed. There is no known outstanding cleanup from either run. Neither failure proves whether Backblaze enforces the signed length.
- The standalone harness now contains the signed-length probe, secret-free per-case diagnostics, exact-version inspection/recovery, and offline browser and loopback transport checks. Relevant files are `tools/LiveUploadHarness/SignedLengthProbe.cs`, `SignedLengthProbeSafety.cs`, `SignedLengthProbeRecovery.cs`, `SignedLengthTransportCheck.cs`, the corresponding `tools/LiveUploadHarness.Tests` tests, and `tools/LiveUploadHarness/README.md`. `ReceiptFish.Tests/BackblazeFileStorageServiceTests.cs` includes the offline SDK signed-header test. The loopback diagnostic's simulated connection abort is only a possible explanation, not a diagnosis of the live provider failure.
- Latest validation before this logging-only update: all 50 standalone harness tests passed, the loopback transport diagnostic passed, and the solution build succeeded. The standalone harness is outside the solution's normal test run. No tests, live storage writes, database changes, deployment, or application implementation changes were performed for this logging request.

### Resume strategy
1. Continue diagnosing the oversized PUT transport failure with controlled offline tests or a user-approved debugger. The harness now records only allowlisted per-case outcomes and HTTP error categories; never log credentials, connection strings, signed URLs, object keys, version values, or provider response bodies.
2. Before another live probe, reconfirm that the effective bucket is the isolated test bucket and obtain explicit authorization for the intended writes and exact-version cleanup. Ensure the recovery manifest is created before writes. If an outcome or browser shutdown is uncertain, retain it; inspect only the exact test keys and verify their versions and run-specific bytes before any deletion. URL expiry and a grace period alone do not prove an upload is no longer in flight. See the harness README for supported commands and limits.
3. Verify that a matching browser PUT works and that mismatched and oversized requests are rejected for the expected reason. Consider replayed URLs, in-flight requests, and multiple versions in the safety design. Do not represent signed-length enforcement as verified or production-ready based solely on SDK signing or the loopback simulation.
4. Once provider behavior is demonstrated, implement the storage-boundary limit while retaining direct uploads. Design cleanup and finalization coordination so expired intents, in-flight transfers, object versions, failed deletions, and concurrent finalizations cannot delete completed or unrelated data; add focused failure and concurrency coverage.
5. Then secure edited-image uploads and version-specific downloads, and build the phone-browser camera-first flow using existing authorization. Keep the existing account/company permission rules intact.
6. Development launch profiles target the dedicated `ReceiptFishLocalDevelopment` LocalDB database; unqualified EF commands may use a different connection from user secrets. Do not change a remote database or deploy without explicit target verification and authorization. For later Stripe work, use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 50) Offline oversized PUT investigation
- The user reaffirmed direct browser-to-Backblaze uploads and requested offline investigation only. No live storage request or database change was performed.
- The existing loopback check observed a simulated HTTP 403 signature mismatch and, separately, an aborted connection reported as `HttpRequestException` with category `Unknown`. Neither establishes the cause of the earlier live exception.
- In-memory tests reproduced a diagnostic gap: an error-response body failure after headers caused the harness to lose the already-received status. The prior live exception was not recorded with enough detail to establish whether that was its cause.
- Updated the harness to report only the known HTTP status for an interrupted body, stop, and preserve the recovery manifest; it does not treat the status alone as proof of length enforcement. Tightened the loopback check so a transport error cannot pass as an observed 403. Added offline coverage for interrupted bodies and failures before headers.
- Validation: all 54 standalone harness tests passed, the updated loopback transport check passed, and the solution build succeeded. The standalone harness is outside the solution's normal test run.
- Resume strategy: reconfirm the effective isolated test bucket and obtain explicit authorization before any new live write or exact-version cleanup. Use the sanitized diagnostics and preserve the manifest if the outcome or browser shutdown is uncertain. Only a matching browser PUT plus demonstrated expected rejection of mismatched and oversized requests can support proceeding with storage-boundary enforcement and coordinated cleanup.
- Stripe remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency testing.

## 51) Read-only Backblaze CORS preflight recheck
- The first `--check-storage` run passed version listing and the HTTPS-origin preflight, but inspection found the harness checked only `https://localhost:7285`.
- Updated `tools/LiveUploadHarness/Program.cs` so the read-only storage check validates `PUT` and `content-type` preflight response headers for both configured local origins: `http://localhost:5175` and `https://localhost:7285`.
- Reran `dotnet run --project .\\tools\\LiveUploadHarness\\LiveUploadHarness.csproj -- --check-storage`; signed version listing and both CORS preflights passed. The command confirms no database or object was created. No PUT upload was attempted.
- Next step: the CORS preflight prerequisite is satisfied; before a signed-length probe, reconfirm that effective Development storage config points to the authorized isolated bucket and explicitly authorize the test uploads and exact-version cleanup. CORS success does not prove signed-length enforcement.

## 52) 10 MB limit planning handoff (direct Backblaze architecture retained)
- The user asked for the easiest path to move from 5 MB to 10 MB while staying close to the original architecture. The chosen direction is to keep direct browser-to-Backblaze uploads and raise app-enforced limits to 10 MB, without introducing a server-side upload gateway.
- Planning scope captured for implementation:
  - Upload flow: update `ReceiptFish/Application/Uploads/UploadsService.cs` max size and `ReceiptFish/Controllers/UploadsController.cs` DTO range validation to 10 MB.
  - Edited-image flow: update `ReceiptFish/Application/SearchEdit/SearchEditService.cs` max size and `ReceiptFish/Controllers/SearchEditController.cs` DTO range validation to 10 MB.
  - Blazor UX guard: add early user-facing size rejection in `ReceiptFish/Components/Pages/DashboardUpload.razor` / `DashboardUpload.razor.js` for files over 10 MB (convenience only; not a security boundary).
  - Tests: update upload/search-edit service/controller tests for 10 MB boundary behavior (10 MB accepted, 10 MB + 1 rejected).
  - Planning docs: add a dedicated 10 MB upload plan markdown file and align `Planning/Initial-plan.md` + `Planning/Page-Implementation-Plan.md` wording to 10 MB while preserving the direct-upload decision.
- Explicit architecture/risk note for handoff: this remains app-level enforcement with direct signed PUT uploads. Storage-side pre-rejection before upload is still not guaranteed/proven.
- No 10 MB code/test limit changes were applied in this logging handoff step; this section records the implementation strategy for a fresh context.

### Resume point (new context)
- Start implementation of the 10 MB plan from the files listed above, then validate with targeted tests, full solution build, and read-only `--check-storage` preflight.
- Keep direct browser-to-Backblaze upload architecture unchanged.
- Do not perform remote database changes or deployment actions without explicit target verification and authorization.
- Stripe remains separate future work: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 53) 10 MB application-limit implementation and pause
- Updated normal-upload and edited-image service and DTO size limits to 10 MiB (10,485,760 bytes), with a dashboard early size message and an aligned edited-image stream cap. The normal verified upload continues to transfer directly from the browser to Backblaze.
- Added service and DTO boundary tests and `Planning/10-MB-Upload-Plan.md`; aligned current planning and deployment guidance. The solution build succeeded after resolving a component name collision, and all 34 targeted upload/search-edit service and controller tests passed. The dashboard size guard has not been browser-tested.
- The read-only `--check-storage` preflight invocation was canceled by the terminal tool without returning results; its outcome is unconfirmed. No live PUT or remote database change was initiated during this implementation session.
- The older edited-image flow still does not transfer or verify file bytes and must not be treated as a completed verified upload. Direct signed PUT enforcement of the 10 MiB storage-boundary limit remains unproven, so the upload flow is not production-ready.
- The existing signed-length probe's oversized case is 5 MiB plus one byte and no longer exceeds the new limit. Its expected object shape also supports recovery, so it was left unchanged. Do not use it to establish the 10 MiB boundary; redesign it with recovery-manifest compatibility and offline safety tests before seeking authorization for any live writes or cleanup.
- Resume point at the end of this implementation session: rerun the read-only `--check-storage` preflight and browser-test the 10 MiB dashboard guard without live writes. Next, pursue storage-side enforcement and coordinated cleanup without changing the direct-upload architecture. Reconfirm the isolated bucket and obtain explicit authorization before live writes, exact-version cleanup, remote database changes, or deployment. Later Stripe work should use test-mode credentials and Stripe CLI forwarding/replay for signature and idempotency tests.

## 54) User-reported browser upload and storage-preflight verification
- The user reported that a file larger than 10 MiB was rejected in the dashboard with `File size must be no more than 10 MB.` This verifies the application-level guard, not Backblaze's storage-side size enforcement.
- A smaller file was successfully uploaded. A read-only query of `ReceiptFishLocalDevelopment` confirmed its original filename was retained in both `UploadIntents` and `Images`, the intent was finalized, and the image has a storage version ID. Backblaze's generated object key is distinct from the original filename.
- The user ran `--check-storage`; the reported result confirms version listing and browser CORS preflights passed for both local origins. The check created no database or object.
- Resume point at the end of the user-validation session: redesign the signed-length probe for 10 MiB + 1 byte and validate recovery-manifest compatibility and cleanup safety offline. Do not use the existing 5 MiB + 1 probe for the new limit. Before any live size probe or exact-version cleanup, reconfirm the effective bucket is the isolated test bucket and obtain explicit authorization. Keep direct browser-to-Backblaze uploads.
- Remaining risks: storage-side 10 MiB rejection is unproven; expired intents/abandoned objects need coordinated cleanup; edited-image uploads and version-specific downloads remain incomplete; mobile camera-first upload remains unimplemented.
- Stripe remains separate future work: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 55) 10 MiB signed-length probe and legacy recovery update
- Updated new signed-length probe runs to use a 10 MiB + 1 byte oversized case while retaining the 1 KiB matching browser case and 2 KiB mismatched case, all signed for 1 KiB. No live Backblaze probe was run.
- Added explicit probe-version metadata. Recovery recognizes the prior manifest shape without version metadata as the legacy 5 MiB + 1 byte case, validates exact known object sets, and inspects/deletes only manifest-matching keys, versions, and deterministic run-specific bytes.
- Updated `tools/LiveUploadHarness/README.md` with the new case and legacy recovery behavior.
- Validation: 57 harness tests passed; the intercepted Edge size-probe check verified exact payload bytes including the 10 MiB + 1 case; the loopback transport diagnostic passed with simulated 403 and connection-abort outcomes; harness build succeeded. No external storage, object, or database was accessed.
- Next step: before running `--probe-signed-length`, reconfirm the effective bucket is the authorized isolated test bucket and obtain explicit authorization for live probe writes and exact-version cleanup. Do not interpret offline results as proof of Backblaze size enforcement.
- Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 58) Signed-length probe preparation checkpoint (offline readiness)
- Completed offline readiness checks with no external storage access:
  - `dotnet test .\tools\LiveUploadHarness.Tests\LiveUploadHarness.Tests.csproj` passed (57/57).
  - `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-size-probe-browser` passed.
  - `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-size-probe-transport` passed.
- Updated `Planning/Backblaze-Verification-Checklist.md` with explicit Go/No-Go authorization gate language and staged live command status (`prepared, not executed`).
- The live command remains staged only:
  - `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --probe-signed-length`
- No live probe run, Backblaze write/delete, remote database change, or deployment action was performed in this checkpoint.
- Next step strategy: obtain explicit authorization only after effective isolated-bucket verification is satisfied; then execute one live probe run with manifest-preserving stop rules if execution or cleanup certainty is in doubt.
- Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 56) Session pause and next-session handoff
- The user will resume tomorrow. Work is paused; no live signed-length probe, Backblaze write/delete, remote database change, or deployment is currently authorized for the updated 10 MiB probe.
- Completed this session: probe now defines a 10 MiB + 1 byte oversized case; older manifests without version metadata remain recoverable using their legacy 5 MiB + 1 byte layout; recovery stays restricted to exact known manifests, keys, versions, and deterministic test bytes. README and prior progress sections updated.
- Validation completed offline: 57/57 harness tests passed; the intercepted Edge check verified probe payloads including 10 MiB + 1; loopback transport check passed; harness build succeeded. No external storage was contacted during these validations.
- Tomorrow's first step: privately inspect the effective `Backblaze:BucketName`, endpoint, and region after configuration precedence (appsettings, Development appsettings, User Secrets, then environment variables), and compare them to the intended isolated test bucket in Backblaze. Do not share application keys or other credentials. The earlier `--check-storage` result passed but does not itself prove the bucket is isolated.
- Only after that verification, explicitly authorize one `--probe-signed-length` live run and cleanup limited to exact verified versions created by that run. Preserve any recovery manifest and stop for inspection if the probe is interrupted or cleanup is uncertain. Storage-side 10 MiB enforcement remains unproven until a live result is confirmed.
- Later Stripe local testing strategy: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency testing.

## 57) Backblaze verification checkpoint (pre-probe, no live writes)
- Reviewed Backblaze configuration precedence sources in Development context: `appsettings.json`, `appsettings.Development.json`, launch profiles, User Secrets path for the web project `UserSecretsId`, and current process environment variable keys.
- In this shell/runtime context, effective non-secret Backblaze fields (`BucketName`, `ServiceUrl`, `Region`) resolved empty, so isolated-bucket verification is currently **not satisfied**.
- Executed read-only `--check-storage`; it failed during configuration with a sanitized `InvalidOperationException`. No storage object/version write or delete was attempted, and no database mutation was performed.
- Added `Planning/Backblaze-Verification-Checklist.md` to track non-secret verification, authorization gate text, and staged command status without recording credentials or signed URLs.
- Explicit status: no live `--probe-signed-length` run was executed in this checkpoint.
- Next step strategy: resolve active Development Backblaze configuration sourcing so effective non-secret fields are populated, then rerun `--check-storage` and reconfirm isolated-bucket match before any live probe authorization.
- Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 58) User-secrets mismatch diagnosis logged for follow-up session
- Confirmed `ReceiptFish/ReceiptFish.csproj` uses `UserSecretsId` `a6247c33-eadd-445b-924e-81b0a8333c5f`, and that secrets file currently exists but is empty (`{}`).
- Found a different local User Secrets folder (`8c0601ad-2c61-47eb-97dd-555bd487ad99`) containing unrelated connection string data, indicating prior secret writes targeted a different project identity/context.
- Diagnosis recorded: the missing Backblaze values are most likely due to setting secrets against the wrong project/secret ID (for example by running `dotnet user-secrets` without `--project` or from a different startup directory/project).
- No credentials were copied into planning docs; no live Backblaze write/delete, remote database change, or deployment action was performed in this logging step.
- Resume point: repopulate Backblaze secrets against `ReceiptFish/ReceiptFish.csproj` with explicit `--project`, then verify key presence by name only and rerun read-only `--check-storage`.
- Next step strategy: once `--check-storage` passes, privately validate effective `BucketName`/`ServiceUrl`/`Region` against the intended isolated test bucket, then obtain explicit authorization before one `--probe-signed-length` live run with manifest-preserving stop rules.
- Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 59) Development Backblaze read-only preflight rerun
- The user clarified that the Backblaze User Secrets are present; the earlier empty-secrets diagnosis is stale and secrets were not changed during this step.
- Ran `dotnet run --project .\\tools\\LiveUploadHarness\\LiveUploadHarness.csproj -- --check-storage` from the solution directory. Effective configuration loaded successfully; signed version listing and CORS preflights passed for both local origins.
- The harness reported that no database or object was created. No live upload, write, delete, deployment, or remote database change was performed. No credential or signed URL was displayed or recorded.
- This confirms preflight connectivity/configuration but does not prove the configured bucket is the intended isolated test bucket.
- Resume point: privately compare the effective non-secret `BucketName`, `ServiceUrl`, and `Region` against the intended isolated test bucket. Do not run `--probe-signed-length` until that match is verified and the user explicitly authorizes the one live probe and its exact-version cleanup.
- The harness build emitted existing warning BL0008 in `ReceiptFish/Components/Pages/Login.razor(43,24)`; unrelated to this preflight and not changed.
- Later Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 60) Authorized signed-length probe interrupted; exact-version recovery completed
- The user explicitly authorized one `--probe-signed-length` run against the confirmed isolated test bucket, with cleanup limited to exact verified versions from that run.
- Confirmed the harness HTTPS port was free, then ran the probe once. It stopped during upload case 1 with `PlaywrightException`; the harness preserved its recovery manifest and did not complete cleanup. No response details or signed URLs were recorded.
- Confirmed no headless Edge process remained. Read-only manifest inspection verified one matching test-object version; the other two known probe keys were absent.
- After the manifest expiry plus the harness's five-minute grace period, ran only `--recover-size-probe`. It revalidated the manifest and exact bytes, deleted the one matching version, confirmed all probe keys absent, and removed the manifest. No unrelated objects were touched; this probe used no database.
- Result: the live probe was interrupted and is **inconclusive**. Storage-side 10 MiB enforcement remains unproven. Do not retry unless separately authorized; investigate the Playwright failure before another live run.
- Resume point: inspect the Playwright failure path and improve offline diagnostics without contacting Backblaze; require fresh explicit authorization before any further live probe or storage write.
- Later Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 61) Offline Playwright failure investigation
- Traced the failure path: `UploadAsync` awaits the browser `fetch` via `IPage.EvaluateAsync`; a rejected browser fetch surfaces as `PlaywrightException`. The original top-level catch logged only the exception type, so the exact browser/network reason from the completed run cannot be recovered.
- Re-ran offline validation only: `LiveUploadHarness.Tests` passed 60/60; `--check-size-probe-browser` passed with intercepted requests and no external storage access; `--check-size-probe-transport` passed on loopback (expected 403 signature mismatch and connection abort).
- Added safe diagnostics: the harness now emits only a recognized Chromium `net::ERR_*` token, a generic browser-fetch-rejected classification, or `PlaywrightException`. It does not emit raw exception messages, URLs, signed query data, or provider response bodies. Added tests for classification and redaction.
- Finding: no offline test reproduces a live Backblaze browser fetch failure because the browser test intercepts all requests. The original cause remains unknown; offline success does not prove live CORS/provider/network behavior.
- Resume point: do not run another live probe without fresh explicit authorization. If a new run is later authorized, use the sanitized diagnostic result to guide investigation and continue the existing manifest-preserving recovery rules.
- Later Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 62) Conditional live-probe authorization; read-only CORS gate blocked
- The user chose isolated-bucket verification followed by one live signed-length probe and exact-version cleanup. This conditional authorization has not been used: no live probe was run.
- Reviewed the harness's effective Development configuration order: base appsettings, Development appsettings, web-assembly User Secrets, then environment variables. User Secrets were not changed or assumed absent; no credentials or effective target values were displayed or recorded.
- Ran `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-storage`. Configuration and the preceding version-list request completed, but the read-only storage CORS preflight stopped with sanitized `InvalidOperationException`. The check does not identify which origin, status, or required CORS header failed; the cause remains unestablished.
- No storage write/delete, probe recovery manifest, database change, or deployment was created by this checkpoint. The intended isolated bucket has not yet been independently matched against the effective target in this session.
- The harness command emitted the existing BL0008 warning in `Login.razor`; it was not changed. No application code was modified and tests were not rerun for this logging-only checkpoint. Standalone `dotnet build` of the harness passed; the workspace build command cannot target this project because it is outside the solution.
- Resume point and next-step strategy: inspect the failed CORS preflight using allowlisted status/origin/header-presence diagnostics without exposing credentials, signed URLs, or arbitrary response bodies. Keep the direct browser-to-Backblaze architecture. After the read-only check passes, privately confirm the effective bucket, endpoint, and region against the user's isolated test bucket before using the conditional one-run authorization. Preserve manifest-based stop and exact-version recovery rules if a later probe is interrupted. Storage-side 10 MiB enforcement remains unproven.
- Later Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 63) User-requested read-only preflight retry
- The user requested a retry because antivirus might have caused the failure. Reran `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-storage` once; it again stopped during storage CORS preflight with sanitized `InvalidOperationException`. This result does not establish an antivirus cause.
- No live signed-length probe, storage write/delete, database change, configuration change, or deployment was performed. No credentials, signed URLs, or provider response bodies were displayed or recorded. Only this activity log was edited.
- Resume point and next-step strategy: add sanitized CORS status/origin/header-presence diagnostics to identify the failing requirement, then rerun the read-only preflight. Keep live probing blocked until preflight passes and the isolated bucket is independently confirmed; the conditional one-run authorization remains unused.
- Later Stripe local testing strategy remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.

## 64) Sanitized CORS diagnostics implementation
- Added `tools/LiveUploadHarness/StorageCorsPreflight.cs` and replaced the inline check in `Program.cs`. Preserved existing acceptance criteria and direct browser-to-Backblaze uploads. Each fixed local origin now reports numeric status and `pass`/`missing`/`mismatch` classifications for allowed origin, PUT method, and content-type header. Both origins are examined when responses arrive; transport failures emit only an error category or timeout/cancellation classification.
- Response bodies are not read; arbitrary provider headers, reason phrases, target URLs, bucket names, credentials, and exception messages are not printed by the helper. Existing failure gates still prevent database creation and uploads when preflight fails. Development configuration continues to use the existing web-project User Secrets and environment precedence; no secret or configuration changes were made.
- Added `tools/LiveUploadHarness.Tests/StorageCorsPreflightTests.cs` with 17 offline cases covering request shape, both origins, status range, missing/mismatched/wildcard headers, second-origin failure, redaction, unread/disposed response bodies, and transport/cancellation classification. The standalone tests are outside the solution and were not discoverable in Test Explorer; ran them with `dotnet test` instead.
- Validation: solution build passed; all 77 standalone harness tests passed (0 failed/skipped). Updated the harness README and verification checklist.
- Reran only read-only `--check-storage`: signed version listing completed; both local origins returned HTTP 403 with all three required CORS headers missing. The generic preflight exception remains intentional. This identifies the failing requirements, not the source of the denial; antivirus involvement is unproven.
- No live signed-length probe, storage write/delete, recovery manifest, database change, deployment, or production application change occurred. The conditional one-run authorization remains unused, and storage-side 10 MiB enforcement remains unproven.
- Resume point and next-step strategy: privately review the isolated bucket's CORS rules for both exact local origins, PUT, and content-type, and inspect local security/filtering logs without disabling protections. Do not automatically change Backblaze configuration. After resolving the denial, rerun the read-only preflight and independently confirm effective bucket/endpoint/region against the intended isolated target before any authorized live probe. Continue manifest-preserving stop rules and exact-version-only cleanup for any later run.
- Stripe local testing remains separate: use test-mode credentials and Stripe CLI forwarding/replay for webhook signature and idempotency tests.
