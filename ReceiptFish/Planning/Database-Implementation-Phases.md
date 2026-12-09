# Database Implementation Phases Tracker

Source plans:
- `Planning/Database-Design.md`
- `Planning/Initial-plan.md`
- `Planning/Page-Implementation-Plan.md`

## Progress Checklist

- [x] Phase 0: Baseline and guardrails
- [x] Phase 1: Foundation (`Accounts`, `Companies`, `ApplicationUser` extensions)
- [x] Phase 2: Onboarding/billing intake
- [x] Phase 3: Access/permission model
- [x] Phase 4: File metadata + inbound email/SMS intake
- [x] Phase 5: Support tables (`UploadPointsMonthly`, `Settings`)
- [x] Phase 6: Seed/bootstrap registrant as Accountant Administrator
- [x] Phase 7: Verification and hardening

## Checkpoint Commands

### Baseline / EF readiness

```powershell
dotnet build .\ReceiptFish.slnx
dotnet ef migrations list --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```

### Add migration (pattern)

```powershell
dotnet ef migrations add <MigrationName> --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```

### Apply migration (pattern)

```powershell
dotnet ef database update --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```

### Replay migrations on clean temporary DB

```powershell
$env:ConnectionStrings__DefaultConnection='Server=(localdb)\mssqllocaldb;Database=ReceiptFishReplayDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True'
dotnet ef database update --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
dotnet ef migrations list --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```

## Phase Notes

### Phase 1
- Add `RoleType` enum (`Accountant`, `Client`)
- Extend `ApplicationUser` with tenancy and audit fields
- Add entities/configurations for `Accounts` and `Companies`
- Add unique index: `Companies(AccountId, Name)`

### Phase 2
- Add `RegistrationDrafts`, `SubscriptionCheckoutAttempts`
- Add indexes: `(Email, Status)`, `(RegistrationDraftId, Status)`

### Phase 3
- Add `ClientCompanyMembership`, `AccountantClientAccess`, `UserPermissionScopes`
- Add uniqueness constraints per design plan

### Phase 4
- Add `Images`, `ImageRevisions`, `ImageAccessRules`, `RegisteredSenderMappings`
- Add inbound tables for email/SMS messages + attachments
- Add search/reporting and sender resolution indexes

### Phase 5
- Add `UploadPointsMonthly`, `Settings`
- Add unique index: `UploadPointsMonthly(AccountId, YearMonth)`

### Phase 6
- Add bootstrap path for first registrant: `Accountant` + Administrator

### Phase 7
- Rebuild from clean DB and replay all migrations
- Validate schema against `Database-Design.md`

## Completion Notes

- Migration chain replay validated on clean temporary database `ReceiptFishReplayDb`.
- Bootstrap admin seeding scaffold added and validated via temporary environment-variable overrides.
- `BootstrapAdmin` remains disabled by default in `appsettings.json` and `appsettings.Development.json`.
