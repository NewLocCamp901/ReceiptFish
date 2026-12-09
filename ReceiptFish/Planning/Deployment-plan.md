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
6. Run migrations during deployment:

```powershell
dotnet ef database update --project .\ReceiptFish\ReceiptFish.csproj --startup-project .\ReceiptFish\ReceiptFish.csproj --context AppDbContext
```
