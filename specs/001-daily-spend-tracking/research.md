# Research: Daily Spend Tracking

## User interface
- **Decision**: ASP.NET Core Razor Pages, server rendered, with a little JavaScript to detect the
  time zone.
- **Rationale**: Forms and tables are all that is needed; anti-forgery is built in.
- **Alternatives**: Blazor Server (needs a persistent connection and sticky sessions); a separate
  single-page app (second codebase, against principle IV).

## Sign-in
- **Decision**: Cookie session with OpenID Connect code flow and PKCE, `response_mode=query`.
  Access needs the client role `app-user`. Sign-out also ends the Keycloak session.
- **Rationale**: Standard middleware; query responses let cookies stay `SameSite=Lax`.
- **Alternatives**: Bearer tokens in the browser (unnecessary without a separate client).

## Keycloak address inside and outside the cluster
- **Decision**: Keycloak 26 with a fixed public `KC_HOSTNAME` and
  `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`; the app reads discovery from the in-cluster address.
- **Rationale**: The browser and the pod reach Keycloak by different addresses, while the token
  issuer must stay the same.
- **Alternatives**: Editing hosts files (manual and fragile).

## Local access
- **Decision**: Tilt port-forwards: app on `http://localhost:8090`, Keycloak on `http://localhost:8091`
  (8080 and 8081 are used by another local project).
- **Rationale**: No ingress controller or certificates to install on minikube. Cookies stay
  `Secure`, which Chrome and Firefox accept on localhost; Safari may not.
- **Alternatives**: Local ingress with self-signed TLS (more setup).

## Data access and migrations
- **Decision**: EF Core with Npgsql. `dotnet BeadyWork.Web.dll migrate` runs as a Kubernetes Job.
- **Rationale**: Same image, controlled step, as the constitution requires.
- **Alternatives**: Migrate at startup (forbidden); a separate migration image.

## Data-protection keys
- **Decision**: Stored in PostgreSQL and encrypted with a certificate supplied as a secret.
- **Rationale**: The container keeps no state; sessions survive restarts and extra replicas.

## Dates and time zones
- **Decision**: Store the local date, local time and IANA time zone entered. The browser supplies
  the zone in a cookie; the last value is saved on the user.
- **Rationale**: Daily totals never shift when a user travels or the server moves. The future-date
  check converts to an instant using the stored zone.
- **Alternatives**: UTC timestamp only (days move with the viewer's zone).

## Money
- **Decision**: `decimal` and `numeric(19,4)` with an ISO 4217 code; decimal places validated per
  currency. The user's currency is set from configuration when first seen.

## Photo storage
- **Decision**: AWSSDK.S3 against SeaweedFS locally and Amazon S3 on AWS. Uploads and downloads
  pass through the application; no presigned links. Endpoint and path style are configuration,
  and optional checksums are only sent when required, for compatibility.
- **Rationale**: One authorisation check, no public objects, no cross-origin setup. Files are small
  and users few. Amazon S3 avoids running storage on AWS.
- **Alternatives**: Presigned URLs (more moving parts); SeaweedFS on AWS (self-managed backups).

## Photo processing
- **Decision**: Magick.NET. Check the file signature, accept JPEG, PNG and HEIC only, apply
  orientation, convert to sRGB, strip all metadata, and save as JPEG (PNG stays PNG). Apply memory
  and pixel limits.
- **Rationale**: Browsers other than Safari do not show HEIC; re-encoding removes location data.
- **Alternatives**: ImageSharp (no HEIC; split licence); storing originals (keeps location data).
- **To verify early**: HEIC decoding in the Linux image on both amd64 and arm64.

## Deleting photos
- **Decision**: The database change that drops a photo also writes a `pending_object_deletions`
  row; a background worker deletes the object and retries on failure.
- **Rationale**: A storage outage cannot block or lose a deletion.
- **Note**: With S3 versioning for backups, deleted objects persist until old versions expire.
  Set that to 30 days.

## Duplicate submissions
- **Decision**: Each form carries a unique submission ID, unique per user in the database.
- **Rationale**: Resubmits create nothing new, while identical purchases remain possible.

## Expired session on save
- **Decision**: A save without a session is not processed; after sign-in the user returns to the
  form with a "not saved" message.
- **Rationale**: Meets the spec without holding unauthenticated input. Typed values are lost.

## Building images for minikube
- **Decision**: Tilt runs `deploy/scripts/build-image.sh`: build with Podman, then `minikube image load`.
- **Rationale**: minikube runs CRI-O, so Tilt cannot build straight into it.
