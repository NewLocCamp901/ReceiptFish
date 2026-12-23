# 10 MB Upload Limit Plan

## Scope

- Allow files from 1 through 10,485,760 bytes (10 MiB, displayed as 10 MB) in upload and edited-image request validation.
- Keep the existing direct browser-to-Backblaze signed PUT for verified uploads. The early dashboard size message is a convenience check, not a security boundary.
- Validate intent and finalization boundaries and show the maximum in intent responses. The demo upload limit remains separate.

## Limitations and next steps

- A signed PUT has not been shown to reject oversized objects at the storage boundary. The application rejects oversized declared sizes and verified normal-upload metadata mismatches, but this does not prevent storage resource consumption; do not treat this as production-ready.
- The edited-image path remains an older unverified local-provider flow that does not transfer and verify uploaded bytes. Raising its request limit does not fix that flow.
- The existing signed-length probe's oversized case is 5 MiB plus one byte, no longer oversized relative to the application limit. Before a new probe, redesign the case for 10 MiB plus one while preserving compatibility with existing recovery manifests and validating cleanup safety offline. Confirm the effective isolated bucket and obtain explicit authorization before live writes and exact-version cleanup.
- Coordinate cleanup of abandoned objects and expired intents with concurrent finalization and in-flight transfers; then secure edited-image uploads and version-specific downloads and complete the phone-browser flow.
- For later Stripe work, use test-mode credentials and Stripe CLI forwarding/replay for local webhook signature and idempotency tests.
