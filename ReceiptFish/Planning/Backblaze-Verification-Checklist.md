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

## Authorization Gate (Go / No-Go)

GO only if the effective Development `Backblaze:BucketName`, `Backblaze:ServiceUrl`, and `Backblaze:Region` are verified to match the authorized isolated test bucket. If GO, authorize exactly one live run of:

`dotnet run --project .\\tools\\LiveUploadHarness\\LiveUploadHarness.csproj -- --probe-signed-length`

Cleanup scope is limited to exact versions created by that single run and validated by manifest/key/version/bytes ownership checks. If probe execution is interrupted, browser shutdown is uncertain, or cleanup confidence is not absolute, switch to NO-GO: preserve the recovery manifest and stop for inspection before any deletion.

## Staged Command (Do not run without explicit authorization)

Status: **Prepared, not executed**.

```powershell
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --probe-signed-length
```