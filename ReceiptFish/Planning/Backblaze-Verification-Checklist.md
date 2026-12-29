# Backblaze Verification Checklist (No Secrets)

## Purpose

Track non-secret verification for the isolated Backblaze test bucket before any live signed-length probe.

## Target (fill privately)

- Intended isolated `Backblaze:BucketName`: ____________________
- Intended `Backblaze:ServiceUrl`: ____________________
- Intended `Backblaze:Region`: ____________________

## Verification Log

| Timestamp (local) | Source / Check | BucketName | ServiceUrl | Region | Result | Notes |
|---|---|---|---|---|---|---|
| 2026-12-27 | appsettings/appsettings.Development/launch profile/user-secrets/env precedence review | empty | empty | empty | Fail | Effective Development values resolved empty in current shell context; verify intended isolated bucket config is present in active runtime secret source before live probe. |
| 2026-12-27 | `--check-storage` read-only preflight | n/a | n/a | n/a | Fail | Command failed during configuration (`InvalidOperationException`, sanitized). No live write/delete was performed. |
| 2026-12-27 | Offline probe readiness (`tests`, `--check-size-probe-browser`, `--check-size-probe-transport`) | n/a | n/a | n/a | Pass | 57/57 harness tests passed; offline browser and loopback transport diagnostics passed; no external storage access. |
| 2026-12-28 | `--check-storage` read-only preflight | loaded; not recorded | loaded; not recorded | loaded; not recorded | Pass | Signed version listing and both local-origin CORS preflights passed; no database/object created. Confirms preflight only; isolated-bucket match remains to be privately verified. |
| 2026-12-28 | Authorized `--probe-signed-length`, read-only inspection, guarded recovery | not recorded | not recorded | not recorded | Interrupted; cleanup complete | Probe stopped during upload case 1 (`PlaywrightException`). Inspection found one exact matching test version; guarded recovery deleted it and confirmed all probe keys absent. Manifest removed. Size enforcement remains unproven. |
| 2026-12-28 | Offline Playwright diagnostics and regression checks | n/a | n/a | n/a | Pass; live cause unresolved | 60/60 harness tests passed; intercepted browser and loopback checks passed without contacting storage. Added allowlisted error classification/redaction. No live retry performed. |

## Authorization Gate (Go / No-Go)

GO only if the effective Development `Backblaze:BucketName`, `Backblaze:ServiceUrl`, and `Backblaze:Region` are verified to match the authorized isolated test bucket. If GO, authorize exactly one live run of:

`dotnet run --project .\\tools\\LiveUploadHarness\\LiveUploadHarness.csproj -- --probe-signed-length`

Cleanup scope is limited to exact versions created by that single run and validated by manifest/key/version/bytes ownership checks. If probe execution is interrupted, browser shutdown is uncertain, or cleanup confidence is not absolute, switch to NO-GO: preserve the recovery manifest and stop for inspection before any deletion.

## Probe Command Status

Status: **Executed once on 2026-12-28; interrupted during upload case 1; guarded exact-version cleanup completed. Do not rerun without fresh explicit authorization.**

```powershell
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --probe-signed-length
```