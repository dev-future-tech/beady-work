---
description: "Task list for Daily Spend Tracking"
---

# Tasks: Daily Spend Tracking

**Input**: Design documents in `specs/001-daily-spend-tracking/` (plan.md, spec.md, research.md,
data-model.md, contracts/, quickstart.md) and `.specify/memory/constitution.md` v1.1.0

**Tests**: Included, because constitution principle V requires them. Write a story's tests first
and see them fail before implementing.

**Before starting**: Track work with `bd` (see CLAUDE.md). Do not commit or push without the
owner's approval.

## Conventions

- `Web/` means `src/BeadyWork.Web/`, `Unit/` means `tests/BeadyWork.UnitTests/`, `Integration/`
  means `tests/BeadyWork.IntegrationTests/`. Namespaces follow folders under `BeadyWork.Web`.
- `[P]` = can run in parallel with neighbouring `[P]` tasks (different files).
- Never log tokens, secrets, product names, store names, amounts or photo content.

## Phase 1: Setup

- [X] T001 Create `global.json` (SDK `10.0.400`, `rollForward: latestFeature`; SDK 11 is also installed and must not be used), `BeadyWork.sln`, web project `Web/BeadyWork.Web.csproj` (`net10.0`, Razor Pages, nullable enabled, warnings as errors), and xUnit projects `Unit/BeadyWork.UnitTests.csproj` and `Integration/BeadyWork.IntegrationTests.csproj`, both referencing the web project
- [X] T002 Add packages: in `Web/BeadyWork.Web.csproj` `Microsoft.AspNetCore.Authentication.OpenIdConnect`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, `AWSSDK.S3`, `Magick.NET-Q8-AnyCPU`; in `Integration/BeadyWork.IntegrationTests.csproj` `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers`, `Testcontainers.PostgreSql`, `Testcontainers.Keycloak`, `AngleSharp`
- [X] T003 [P] Add `.editorconfig` and `Directory.Build.props` (enable .NET analyzers, enforce code style in build) at the repository root
- [X] T004 [P] Append .NET entries (`bin/`, `obj/`, `TestResults/`, `*.user`, `.env`, `deploy/**/*.secret.env`, `*.pfx`) to `.gitignore` without removing existing lines, and add `.dockerignore` excluding `.git`, `.beads`, `specs`, `tests`, `**/bin`, `**/obj`, secret files
- [X] T005 Create multi-stage `Dockerfile` (SDK 10 build, `aspnet:10.0` runtime, `USER $APP_UID`, port 8080, `ENTRYPOINT ["dotnet","BeadyWork.Web.dll"]`) that builds on amd64 and arm64
- [X] T006 Prove the main technical risk: add `Integration/Photos/HeicDecodeTests.cs` with a small HEIC fixture containing GPS metadata in `Integration/Fixtures/photo-gps.heic`, decode it with Magick.NET, and run it inside the Linux SDK container for `linux/amd64` and `linux/arm64`. If decoding fails, stop and report to the owner before building US1 photos

## Phase 2: Foundational (blocks all stories)

- [X] T007 Create strongly typed options with startup validation in `Web/Config/AppOptions.cs`, `OidcOptions.cs`, `ObjectStorageOptions.cs`, `DataProtectionOptions.cs` for every variable in `contracts/identity-and-configuration.md`; a missing required setting stops startup with a message naming it
- [X] T008 [P] Create entity `Web/Domain/User.cs`: `Id` uuid; `Issuer`, `Subject` required, unique together; `Currency` char(3) ISO 4217; `TimeZone` IANA ID; `CreatedAt`
- [X] T009 Create `Web/Data/AppDbContext.cs` (implements `IDataProtectionKeyContext`, snake_case table names `users`, `data_protection_keys`, sensitive data logging off) with configuration in `Web/Data/Configurations/UserConfiguration.cs`, and the first migration in `Web/Data/Migrations/`
- [X] T010 In `Web/Program.cs`, add the `migrate` argument: apply migrations, exit 0 (non-zero on failure), start no web server. Normal startup must never migrate
- [X] T011 Configure data protection in `Web/Auth/DataProtectionSetup.cs`: persist keys to `AppDbContext`, set application name `BeadyWork`, encrypt with the X.509 certificate from `DataProtection__Certificate` (base64 PFX) and `DataProtection__CertificatePassword`
- [X] T012 Configure sign-in in `Web/Auth/AuthenticationSetup.cs`: cookie (`Secure`, `HttpOnly`, `SameSite=Lax`) plus OpenID Connect with code flow, PKCE, `response_mode=query`, correlation and nonce cookies `SameSite=Lax`, `MetadataAddress` override, `RequireHttpsMetadata` from config, keep only the ID token (for sign-out), map the `roles` claim
- [X] T013 In `Web/Auth/Policies.cs`, add policy `AppUser` (authenticated with role `app-user`) and set it as the fallback policy; forbidden users go to `/account/denied`
- [X] T014 Create `Web/Auth/CurrentUser.cs`: find or create the `users` row from `iss` and `sub` (safe under concurrent first requests), set `Currency` from `App__DefaultCurrency` on creation
- [X] T015 [P] Create `Web/Domain/TimeZones.cs` (validate IANA IDs, today and now in a zone, local date and time to instant, handling skipped and repeated daylight saving times) and `Web/wwwroot/js/timezone.js`, which stores `Intl.DateTimeFormat().resolvedOptions().timeZone` in a `tz` cookie; `CurrentUser` saves a valid value to `users.time_zone`, falling back to the saved zone, then `UTC`. On the first visit with no cookie the script reloads once
- [X] T016 [P] Create pages `Web/Pages/Account/SignOut.cshtml(.cs)` (POST only; ends cookie and Keycloak sessions), `SignedOut.cshtml` (anonymous) and `Denied.cshtml` (explains missing access, shows no data, offers sign-out; requires authentication only, not `app-user`)
- [X] T017 [P] Create `Web/Pages/Shared/_Layout.cshtml`, `Web/wwwroot/css/site.css` (responsive from 320px, no third-party CDN), navigation to Today, Add purchase, Daily report, and a sign-out button
- [X] T018 In `Web/Program.cs`, add `/health/live` (anonymous, no checks) and `/health/ready` (anonymous; database reachable and no pending migrations; object storage not checked), JSON console logging, forwarded headers, HSTS outside Development, a self-only Content-Security-Policy, `nosniff`, an error page without details, and graceful shutdown
- [X] T019 Create test infrastructure `Integration/Infrastructure/AppFactory.cs` (real PostgreSQL via Testcontainers, migrations applied, test authentication handler that sets `iss`, `sub`, `roles`) and `Integration/Infrastructure/HtmlForms.cs` (read anti-forgery token and post forms with AngleSharp)
- [X] T020 Create `Integration/Auth/AccessTests.cs`: anonymous requests are challenged; a user without `app-user` gets the denied page with no data; health endpoints are anonymous; a POST without an anti-forgery token is rejected
- [X] T021 Create `deploy/keycloak/beady-realm.json` per the identity contract (realm `beady`, confidential client `beady-web`, standard flow, PKCE `S256`, client role `app-user`, mapper putting it in the ID token `roles` claim, redirect and post-logout URIs for `http://localhost:8080`, no secrets or users) and `Integration/Auth/KeycloakSignInTests.cs` that signs in and out against a Keycloak container importing it

**Checkpoint**: sign-in, access control, health and migrations work.

## Phase 3: User Story 1 - Sign in and record a purchase (P1) 🎯 MVP

**Goal**: Record a purchase with an optional photo and see the purchases for a day.

**Independent Test**: Sign in, record a purchase, sign out, sign in, and see it listed under its day.

### Tests

- [X] T022 [P] [US1] `Unit/Domain/PurchaseRulesTests.cs`: names trimmed and 1-200 characters; amount > 0 and ≤ 1,000,000,000; decimals limited by currency (AUD 2, JPY 0, KWD 3); future date or time rejected using the entry zone, including midnight and daylight saving cases
- [X] T023 [P] [US1] `Integration/Purchases/RecordPurchaseTests.cs`: defaults to now in the user's zone; earlier day listed under that day; invalid input saves nothing and keeps values; same `submission_id` twice creates one row; two identical purchases with different IDs create two; "Save and add another" carries store, date and time only; anonymous POST saves nothing and after sign-in shows "not saved"
- [X] T024 [P] [US1] `Integration/Purchases/IsolationTests.cs`: a second user's lists exclude the first user's purchases; their photo URL and `?from={id}` return 404
- [X] T025 [P] [US1] `Integration/Infrastructure/SeaweedFsFixture.cs` (SeaweedFS container with S3 API and a test bucket) and `Integration/Photos/PhotoTests.cs`: JPEG, PNG, HEIC accepted; over 10 MB or wrong content rejected with other values kept; stored image has no metadata; HEIC stored as JPEG; storage down still allows saving without a photo and listing, and photo GET returns 503

### Implementation

- [X] T026 [P] [US1] `Web/Domain/Money.cs`: ISO 4217 minor-unit lookup and amount validation using `decimal` only
- [X] T027 [US1] `Web/Domain/Purchase.cs` with all fields and limits from data-model.md `purchases` (`id`, `user_id`, `submission_id`, `product_name` 1-200 trimmed, `store_name` 1-200 trimmed, `amount` numeric(19,4) >0 and ≤1,000,000,000, `currency` char(3), `purchased_date` date, `purchased_time` time to the minute, `time_zone`, `created_at`, `updated_at`) and its validation
- [X] T028 [P] [US1] `Web/Domain/Photo.cs` (`purchase_id` primary key so at most one per purchase; `object_key` unique `{user_id}/{uuid}`; `content_type` `image/jpeg` or `image/png`; `size_bytes`; `created_at`) and `Web/Domain/PendingObjectDeletion.cs` (`id` bigint, `object_key`, `attempts`, `created_at`)
- [X] T029 [US1] EF configurations in `Web/Data/Configurations/` for the three entities (unique `(user_id, submission_id)`, index `(user_id, purchased_date)`, `xmin` concurrency token on purchases, cascade photo delete) and a migration
- [X] T030 [P] [US1] `Web/Storage/IObjectStore.cs` and `S3ObjectStore.cs` (put, get, delete; `ServiceURL`, region and path style from config; static keys only if set, otherwise the default credential chain; checksum calculation and validation `WHEN_REQUIRED`; no public ACLs, no presigned URLs; short timeouts)
- [X] T031 [P] [US1] `Web/Storage/PhotoProcessor.cs`: reject over 10 MB; check file signature for JPEG, PNG, HEIC before decoding; set Magick.NET memory, width, height and time limits; auto-orient; convert to sRGB; strip all metadata; output JPEG (PNG stays PNG)
- [X] T032 [US1] `Web/Storage/PhotoService.cs`: process, upload, then insert the row; if the insert fails queue the key in `pending_object_deletions`
- [X] T033 [US1] `Web/Storage/ObjectDeletionWorker.cs` hosted service: process pending deletions with backoff, safe with several replicas (`FOR UPDATE SKIP LOCKED`), remove rows only after success
- [X] T034 [US1] `Web/Data/PurchaseStore.cs`: create (duplicate `submission_id` returns the existing row), get by id and list by date, every method requiring the user ID
- [X] T035 [US1] `Web/Pages/Purchases/New.cshtml(.cs)`: fields product name, store, amount, date, time (default now), optional photo (`accept="image/jpeg,image/png,image/heic"`), hidden submission ID; buttons "Save" and "Save and add another"; `?from={id}` carries store, date and time; on photo failure keep other values and offer "Save without photo"; request body limit 11 MB with a friendly message
- [X] T036 [US1] Handle an expired session on save in `Web/Auth/AuthenticationSetup.cs` and `Web/Pages/Purchases/New.cshtml.cs`: an unauthenticated POST is not processed, and after sign-in the form shows "Your purchase was not saved"
- [X] T037 [US1] `Web/Pages/Index.cshtml(.cs)`: purchases for today or `?date=YYYY-MM-DD` ordered by time, day total, photo link, empty state
- [X] T038 [US1] `Web/Pages/Purchases/Photo.cshtml.cs` at `/purchases/{id}/photo`: owner only (404 otherwise), stream with stored content type, `Cache-Control: private, no-store`, 503 if storage is unavailable

**Checkpoint**: MVP is usable and all US1 tests pass.

## Phase 4: User Story 2 - See daily spending (P2)

**Goal**: Daily totals and a period total with drill-down.

**Independent Test**: With purchases on several days, check every daily and period total.

- [X] T039 [P] [US2] `Unit/Domain/DailySummaryTests.cs`: zero days filled; period of 1-366 days inclusive; default is the last 30 days including today; reversed or longer periods rejected; period total equals the sum of days
- [X] T040 [P] [US2] `Integration/Reports/DailyReportTests.cs`: totals match records exactly (include amounts such as 0.10 and 0.20); other users excluded; day link lists that day; empty state; 3,650 purchases over a year render in under 2 seconds
- [X] T041 [US2] `Web/Domain/DailySummary.cs`: period validation, zero filling, totals
- [X] T042 [US2] `Web/Data/DailyReportQuery.cs`: `sum(amount)` and `count(*)` grouped by `purchased_date` for one user and period, computed in the database
- [X] T043 [US2] `Web/Pages/Reports/Daily.cshtml(.cs)` at `/reports/daily?from=&to=`: date pickers, one row per day linking to `/?date=`, period total, empty state, message instead of totals for an invalid period

**Checkpoint**: US1 and US2 pass.

## Phase 5: User Story 3 - Correct mistakes (P3)

**Goal**: Edit and delete purchases; replace and remove photos.

**Independent Test**: Edit one purchase, delete another, and see lists and totals change.

- [X] T044 [P] [US3] `Integration/Purchases/EditDeleteTests.cs`: amount and date changes update totals; delete needs confirmation; another user gets 404 on edit and delete; concurrent edit asks to reload; replacing or removing a photo and deleting a purchase remove the old object, including after a temporary storage outage
- [X] T045 [US3] Add update and delete to `Web/Data/PurchaseStore.cs` (owner filtered, `xmin` check, photo row removal and key queued in the same transaction)
- [X] T046 [US3] Add replace and remove to `Web/Storage/PhotoService.cs`: upload new, then swap the row and queue the old key in one transaction
- [X] T047 [US3] `Web/Pages/Purchases/Edit.cshtml(.cs)`: same validation as New (date and time checked in the zone chosen by the current browser, which is saved with the edit only if date or time changed), photo add, replace, remove; concurrency message
- [X] T048 [US3] `Web/Pages/Purchases/Delete.cshtml(.cs)`: GET shows a confirmation, POST deletes and returns to the day
- [X] T049 [US3] Add Edit and Delete links to `Web/Pages/Index.cshtml`

**Checkpoint**: all stories pass.

## Phase 6: Deployment and polish

- [X] T050 [P] `deploy/k8s/base/`: `kustomization.yaml`, namespace `beady`, `beady-web` Deployment and Service (port 8080, non-root, read-only root filesystem with an `emptyDir` at `/tmp`, dropped capabilities, resource limits, liveness and readiness probes), `beady-migrate` Job with the same image and argument `migrate`
- [X] T051 `deploy/k8s/overlays/local/`: PostgreSQL 18, SeaweedFS with S3 credentials and a bucket-creation Job, Keycloak 26 importing `deploy/keycloak/beady-realm.json` with `KC_HOSTNAME=http://localhost:8081` and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`, app config using in-cluster `MetadataAddress`, image `beadywork:local`, and `README.md` listing the commands that create every secret (none committed)
- [X] T052 [P] `deploy/k8s/overlays/aws/`: ALB Ingress with TLS, service account annotated with an IAM role limited to the photo bucket, settings for Amazon S3 and RDS, Keycloak deployment in production mode, secrets referenced by name, and `README.md` listing the AWS resources that must already exist (EKS, RDS, encrypted versioned private bucket with 30-day old-version expiry, certificate, IAM role) and stating that a restore test is required before real data
- [ ] T053 [P] `.github/workflows/ci.yml`: build, test, `dotnet list package --vulnerable --include-transitive` failing on high or critical, image build, Trivy scan failing on high or critical
- [X] T054 [P] Replace the placeholder Build & Test, Architecture and Conventions sections in `CLAUDE.md`, mirror them in `AGENTS.md`, and add run instructions to `README.md`
- [X] T055 Review logs from a full test run for tokens, secrets and purchase details, and fix any in `Web/`
- [ ] T056 Run every scenario in `specs/001-daily-spend-tracking/quickstart.md` on minikube and record results, correcting the guide where commands differ

## Added during implementation

- [X] T057 Add `Tiltfile`, `deploy/scripts/build-image.sh` and `local-secrets.sh` so `tilt up` runs the stack on minikube (ports 8090 and 8091)

## Implementation notes

- T025: the SeaweedFS container lives in `Integration/Infrastructure/Containers.cs`.
- T035: photos over 10 MB get a message with typed values kept (also checked in the browser before upload); only
  requests over 30 MB get a plain error, instead of the 11 MB limit first planned.
- T051: the bucket is created by the SeaweedFS container itself, not by a separate Job.

## Dependencies

- Setup → Foundational → US1 → US2 and US3 → Deployment and polish.
- US2 and US3 need the purchase model from US1 (T027, T029) and are independent of each other.
- Within US1: T026 → T027; T027, T028 → T029; T030, T031 → T032 → T033; T034 → T035-T038.
- T050-T052 can start after Foundational if a running cluster is wanted early.

## Parallel Examples

- **US1**: T022, T023, T024, T025 together; then T026, T028, T030, T031 together.
- **US2**: T039 and T040 together.
- **US3**: T044 alongside US2 work; T045-T049 are mostly sequential.
- **Polish**: T052, T053, T054 together.

## Implementation Strategy

1. **MVP**: T001-T038. Validate US1 on its own (deploy with T050-T051 to try it in minikube).
2. Add US2, validate, then US3, validate.
3. Finish deployment and polish. Do not store real data on AWS until a restore has been tested.
