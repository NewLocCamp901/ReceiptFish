# Live upload harness

This standalone Windows/LocalDB harness is not part of the solution's normal test run. It uses installed Microsoft Edge through Playwright, a dedicated randomly named LocalDB database and test identity, and the web project's Development Backblaze configuration. It never uses the configured application database.

From the solution directory, first build and run the offline checks:

```powershell
dotnet test .\tools\LiveUploadHarness.Tests\LiveUploadHarness.Tests.csproj
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-browser
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-local
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-offline-upload
```

`--check-local` starts the app with inert storage settings, creates a temporary LocalDB database and test user, checks browser sign-in and the interactive upload page, and removes that database. It makes no storage requests.

`--check-offline-upload` uses the real Blazor component and upload service with a loopback-only HTTPS in-memory storage substitute and inert credentials. It verifies transferred bytes, finalization, the success message, and the matching table row; it also checks that the original broad locator is ambiguous. It removes its temporary LocalDB database even if the offline upload fails. It does not read the configured Backblaze credentials or contact external storage. Both local checks require the development HTTPS certificate, installed Edge, and an available `https://localhost:7285`.

`--check-size-probe-transport` sends oversized test bytes to an HTTPS server bound only to loopback, comparing an immediate 403 response with a connection abort. It requires the development HTTPS certificate, makes no external storage request, and cannot determine the cause of a live provider failure.

`--check-size-probe-browser` exercises the size probe's browser requests against intercepted responses without contacting storage. `--probe-signed-length` is a separate live test: run it only after confirming the effective bucket is an isolated test bucket and obtaining authorization for writes and exact-version cleanup. It tests a matching 1 KiB browser PUT, plus mismatched 2 KiB and oversized 10 MiB + 1 byte PUTs from a no-redirect HTTP client, each signed for 1 KiB. The non-browser negative cases avoid relying on CORS headers on error responses and retain only an allowlisted error classification. If a response body is interrupted after headers, the probe reports the status without response content, stops, and retains its recovery manifest; a status alone does not establish why a request was rejected. It records a local recovery manifest before writing and removes only versions whose exact keys and run-specific bytes match. This probe does not use a database. Do not copy manifest contents, signed URLs, or provider responses into logs.

For an interrupted size probe, preserve its manifest and stop its browser. After confirming no upload remains in flight, inspect its exact keys using `--inspect-size-probe <run-id>`. With authorization, `--recover-size-probe <run-id>` verifies all versions and bytes before deleting only matching versions; it refuses cleanup until five minutes after the signed URLs expire. Recovery validates the manifest against its exact known layout: old manifests with no probe-version field retain the previous 5 MiB + 1 byte payload definition, while new manifests use 10 MiB + 1 byte. The grace period alone does not prove an upload is no longer in flight. Preserve the manifest if ownership, browser shutdown, or cleanup is uncertain. These commands apply only to the size-probe manifest, not the LocalDB-based harness recovery below.

To check the configured bucket without creating objects or databases, run `dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --check-storage`. This sends a signed version-list request and CORS preflights for both fixed local origins. Each response summary contains only the fixed origin, numeric HTTP status, success-status flag, and `pass`/`missing`/`mismatch` checks for the allowed origin, PUT method, and content-type header. Both origins are checked even when the first response fails validation; transport errors stop the check with only a transport category or timeout/cancellation classification. Response bodies are not read and raw response headers, reason phrases, target URLs, bucket names, and exception messages are not logged. The existing strict acceptance rules are unchanged, including rejection of wildcard headers. A 403 with missing CORS headers establishes a failed preflight but does not identify whether the provider or an intermediary generated it, or prove antivirus involvement. The same diagnostics gate `--live` before uploads or database creation; passing the check does not verify bucket isolation or storage-side size enforcement.

A live run writes to the configured bucket and deletes its own exact test version. Run it only when that effective bucket is a confirmed isolated test bucket and live writes and cleanup have been authorized. Ensure the application is not already listening on `https://localhost:7285`, the local HTTPS development certificate is trusted, and no other test is using that port. The bucket credentials must allow version listing, reading and deleting the test version, in addition to the signed PUT.

```powershell
dotnet build .\ReceiptFish\ReceiptFish.csproj
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --live
```

Before uploading, the harness performs read-only CORS and version-listing checks. It tests rejection of finalization without an uploaded object, signs in as the disposable user, uploads a run-specific non-sensitive image in Edge, and compares storage metadata with the local image record and browser display. It verifies the recorded version and bytes before requesting exact-version deletion; it deletes its temporary database only after cleanup is verified. Exit code 0 requires both a completed test and successful cleanup.

The random database name is printed at startup for recovery. An interrupted or uncertain browser upload, server shutdown failure, storage error, unexpected version, or incomplete cleanup leaves the database in place when possible. Stop the test server and browser and wait until all test upload intents have expired. For a retained run with exactly one missing-object intent and one finalized image, use the lowercase 32-character suffix from its `ReceiptFishLiveUpload_` database name:

```powershell
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --inspect-recovery <run-id>
dotnet run --project .\tools\LiveUploadHarness\LiveUploadHarness.csproj -- --recover <run-id>
```

Inspection is read-only. Recovery requires the same authorized bucket, validates the isolated test database and intent expiry, matches the exact stored version and run-specific bytes, and then deletes only that version and test database. It refuses unexpected database records, additional object versions, or ambiguous state. Other failure shapes require manual investigation. Keep the database and seek assistance if ownership or deletion cannot be verified. Do not copy credentials, signed URLs, or storage response bodies into logs or issue reports.
