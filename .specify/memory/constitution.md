# Beady Work Constitution

Beady Work is a secure web application that records what a user purchases each day and reports on
their daily spending.

## Core Principles

### I. Secure by Default

- Every page and endpoint MUST require authentication unless it is explicitly listed as anonymous.
  Only health probes and the sign-in and sign-out flow qualify.
- All traffic outside localhost MUST use TLS. Session cookies MUST be `Secure`, `HttpOnly`, and set
  an appropriate `SameSite` policy.
- State-changing requests MUST have anti-forgery protection. All input MUST be validated on the
  server, and database access MUST use parameterised queries.
- Secrets MUST NOT be committed to the repository or built into images. They MUST be supplied at
  runtime by the environment.
- Known high or critical vulnerabilities in dependencies or images MUST block release.

Rationale: the application holds personal financial history.

### II. Identity Delegated to Keycloak

- Login MUST use OpenID Connect against Keycloak, using the authorization code flow with PKCE.
- The application MUST NOT store passwords or implement its own credential handling.
- Authorisation MUST be derived from Keycloak roles or claims and enforced on the server. Hiding a
  control in the user interface is not authorisation.
- Keycloak realm, client, and role configuration MUST be version-controlled and reproducible,
  excluding secrets.

Rationale: one identity provider gives a single, auditable place for access control.

### III. Accurate and Private Spending Records

- Each purchase MUST belong to exactly one user, identified by the OIDC issuer and subject. Every
  read and write MUST be scoped to that user.
- Monetary amounts MUST use `decimal` in .NET and `numeric` in PostgreSQL, never floating point,
  and MUST carry a currency. Totals MUST NOT add different currencies together.
- The day a purchase belongs to MUST be stored as a calendar date in the user's time zone, so that
  daily totals do not shift with server location.
- Daily report totals MUST reconcile exactly with the underlying purchase records.
- Logs MUST NOT contain tokens, secrets, or purchase details.

Rationale: a spending report is only useful if it is correct and visible only to its owner.

### IV. Modular Monolith and Simplicity

- The system MUST be a single .NET application that serves the user interface and persists
  structured data to PostgreSQL and BLOB data to S3-compatible object storage. Splitting it into services requires a constitution amendment.
- Code MUST be organised with clear boundaries between user interface, domain logic, and data
  access.
- New infrastructure, frameworks, or abstractions MUST be justified by a current requirement.

Rationale: the problem is small, and a monolith is the cheapest thing to run and change.

### V. Automated Testing

- Every behaviour change MUST include automated tests that pass before it is merged.
- Spending calculations, date boundaries, and currency handling MUST have unit tests.
- Data access and migrations MUST be tested against a real PostgreSQL instance, not an in-memory
  substitute.
- BLOB storage and retrieval MUST be tested against a real S3-compatible service.
- Tests MUST show that anonymous requests are rejected and that one user cannot access another
  user's data.

Rationale: the costliest failures are wrong totals and leaked data.

### VI. One Container Image, Every Environment

- The same immutable image MUST run on localhost Kubernetes and on AWS. Differences between
  environments MUST be expressed only through configuration and secrets.
- Deployment manifests MUST be declarative and version-controlled.
- The container MUST run as a non-root user and keep no durable state on its local filesystem,
  including session or data-protection keys.
- The application MUST expose liveness and readiness endpoints, write structured logs to standard
  output, and shut down gracefully.

Rationale: parity between environments catches deployment problems before they reach AWS.

## Technology and Operational Constraints

- Runtime: .NET 10 (LTS) with ASP.NET Core.
- Data store: PostgreSQL. Schema changes MUST be versioned migrations applied as a controlled
  deployment step, not implicitly by each application replica at startup.
- BLOB storage: binary data such as photos MUST be stored in an S3-compatible object storage
  service, such as SeaweedFS, not in PostgreSQL or on the container filesystem. The application
  MUST use only the S3 API, so that the service can be changed through configuration.
- Stored objects MUST NOT be publicly accessible. Access MUST be authorised by the application for
  the owning user, and any direct link MUST be short-lived.
- Identity: Keycloak over OpenID Connect.
- Platform: Kubernetes, both on localhost and on AWS (Amazon EKS).
- Persistent data on AWS, including stored objects, MUST be encrypted at rest and backed up, with a tested restore procedure.
- The full stack (application, PostgreSQL, object storage, Keycloak) MUST be runnable locally from documented steps.

## Development Workflow and Quality Gates

- Features follow the Spec Kit flow: specify, plan, tasks, implement.
- Task tracking MUST use `bd` (beads), as described in `AGENTS.md` and `CLAUDE.md`.
- Each plan MUST include a constitution check and record any justified deviation.
- Before merge, the build, tests, and dependency and image vulnerability scans MUST pass.
- Commits and pushes follow the agent authority rules in `AGENTS.md` and `CLAUDE.md`.

## Governance

This constitution takes precedence over other project practices. Explicit instructions from the
project owner about an agent's own actions, such as when to commit or push, still apply.

- Amendments MUST be made by editing this file, stating the reason, and obtaining the project
  owner's approval. Changes affecting existing code MUST include a migration plan.
- Versioning follows semantic versioning: MAJOR for removing or redefining principles, MINOR for
  adding or materially expanding guidance, PATCH for clarifications.
- Every plan and review MUST verify compliance. Deviations MUST be documented with their
  justification and the simpler alternative that was rejected.

**Version**: 1.1.0 | **Ratified**: 2026-12-17 | **Last Amended**: 2026-12-17
