# Deployment Plan

## Steps
1. Add `ConnectionStrings__DefaultConnection` in the host’s environment settings.
2. Keep `BootstrapAdmin:Enabled` set to `false` in production by default.
3. If one-time bootstrap is needed, set `BootstrapAdmin__Enabled=true` and provide:
   - `BootstrapAdmin__Email`
   - `BootstrapAdmin__Password`
   - `BootstrapAdmin__DisplayName`
   - `BootstrapAdmin__FirmName`
   - Optional: `BootstrapAdmin__AccountName`, `BootstrapAdmin__InitialCompanyName`
4. Start the app once to seed the initial Accountant Administrator and tenant records.
5. Immediately set `BootstrapAdmin__Enabled=false` and recycle the app.
6. Configure Backblaze using host environment settings or development user secrets:
   - `Backblaze__ServiceUrl`, `Backblaze__Region`, and `Backblaze__BucketName`
   - `Backblaze__ApplicationKeyId` and `Backblaze__ApplicationKey` as secrets; never commit their values.
   - Use a private, version-preserving bucket and configure its CORS rules to allow the exact application origin, `PUT`, and the `Content-Type` request header. Configure local origins separately for development.
   - Verify the bucket retains the exact object versions referenced by receipt metadata; lifecycle rules must not delete versions still in use.
7. Run migrations during deployment, including `AddVerifiedUploadIntents`:

```powershell
dotnet ef database update --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```

8. Before enabling uploads for users, validate direct browser PUT, CORS, provider metadata, and version-specific retention using a dedicated test bucket and non-sensitive test files. The application rejects oversized declared sizes and mismatched stored object sizes at verified-upload finalization, but signed PUT enforcement of the 10 MiB limit at the storage boundary is unverified; address this resource-consumption risk before production. Also implement cleanup for abandoned objects and expired intents and secure the unverified edited-image flow.

## Local development database

The `http` and `https` launch profiles select the dedicated `ReceiptFishLocalDevelopment` LocalDB database with Windows authentication, overriding the existing connection in development user secrets. The launch profiles do not change that secret. A fresh local database has its own data and does not contain accounts from another database.

EF commands and launches without a profile do not automatically use these profile environment variables and may instead target the connection in user secrets or other configuration. To apply migrations explicitly to the local database, run from the solution directory:

```powershell
dotnet ef database update --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext --connection "Server=(localdb)\MSSQLLocalDB;Database=ReceiptFishLocalDevelopment;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" -- --environment Development
```

Verify the target of any other database command before running it. The deployment command above is for an explicitly authorized deployment target, not for selecting the local profile.
