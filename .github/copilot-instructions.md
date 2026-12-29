# Copilot Instructions

## Project Guidelines
- ReceiptFish domain requirements: only two roles (Accountant, Client); clients are grouped by Company as an organizational construct (not a role); multiple accountants may share clients; only accountants can access management settings and billing information.
- Registration creates an Account from registrant name and firm; AccountId is the tenancy key for associated accountants/users; hosting target is Everleap.com; inbound email processing extracts attachments and subject/body text and maps sender emails to Account and Company.
- Log implementation progress in `ReceiptFish/Planning/Activity-Log.md`, include resume point, and record explicit next-step strategy notes (including Stripe local testing strategy). Verify effective Development configuration/read-only preflight, as Backblaze User Secrets are present; do not assume they are absent.
- For ReceiptFish verified uploads, retain direct browser-to-Backblaze uploads rather than routing uploaded file bytes through the app; investigate Backblaze enforcement of the upload size limit.

## Role and Permission Rules
- Registrant + subscriber becomes Accountant with Administrator permissions.
- Accountant Administrator can create Accountant/Client users and Companies (R/W/D).
- Client has R/W on own uploaded images and read-only on other company images.
- Non-admin Accountant has read-only access to assigned company data.
- Administrator permissions can be scoped to some companies/clients.
- Client Administrator has R/W permissions within their company only.

## Implementation Guidelines
- Log progress continuously during implementation work, keep track of completed steps, and always state the next step.