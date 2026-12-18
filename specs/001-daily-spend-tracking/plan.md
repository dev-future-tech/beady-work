# Implementation Plan: Daily Spend Tracking

**Branch**: `001-daily-spend-tracking` | **Date**: 2026-12-17 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-daily-spend-tracking/spec.md`

## Summary

Signed-in users record purchases (product, store, date and time, amount, optional photo), correct
them, and see daily spending totals. It is built as one server-rendered ASP.NET Core application
with Keycloak sign-in, PostgreSQL for records and S3-compatible storage for photos, packaged as one
image and deployed to Kubernetes with per-environment overlays. Decisions are in
[research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (LTS), SDK pinned with `global.json`

**Primary Dependencies**: ASP.NET Core Razor Pages, OpenID Connect and cookie authentication,
EF Core with Npgsql, AWSSDK.S3, Magick.NET (image processing)

**Storage**: PostgreSQL 18 (records, data-protection keys); S3-compatible object storage (photos):
SeaweedFS locally, Amazon S3 on AWS

**Testing**: xUnit, `WebApplicationFactory`, Testcontainers (PostgreSQL, SeaweedFS, Keycloak)

**Target Platform**: Linux container on Kubernetes: minikube locally, Amazon EKS on AWS

**Project Type**: Monolithic web application

**Performance Goals**: One year of typical use (about 3,650 purchases) reported in under 2 seconds

**Constraints**: Stateless container, non-root, no public objects, TLS outside localhost, photos
up to 10 MB

**Scale/Scope**: A small number of users; about 6 screens

## Constitution Check

*Checked against constitution v1.1.0, before research and again after design.*

| Principle | How the design meets it | Before | After |
|-----------|-------------------------|--------|-------|
| I. Secure by Default | Fallback authorisation policy; anti-forgery; parameterised queries; secrets from the environment; CSP; vulnerability scans | Pass | Pass |
| II. Keycloak identity | Code flow with PKCE; `app-user` role enforced on server; realm exported to the repository | Pass | Pass |
| III. Accurate, private records | Owner filter on every query; `numeric` and `decimal`; stored local date; totals computed from records | Pass | Pass |
| IV. Modular monolith | One web project with `Domain`, `Data`, `Storage` and `Pages` boundaries | Pass | Pass |
| V. Automated testing | Unit tests plus real PostgreSQL, SeaweedFS and Keycloak containers; isolation tests | Pass | Pass |
| VI. One image | Kustomize overlays differ only in configuration; migrations run as a Job from the same image | Pass | Pass |
| Technology constraints | Photos only in object storage, served through the application | Pass | Pass, with one follow-up |

**Follow-up (not a violation by design, but not delivered by this feature)**: creating the AWS
resources (EKS, RDS, S3 bucket, certificate, IAM role) and testing a restore. The `aws` overlay
assumes they exist. The constitution's backup and restore rule MUST be satisfied before real data
is stored on AWS.

## Project Structure

### Documentation (this feature)

```text
specs/001-daily-spend-tracking/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── web-ui.md
│   └── identity-and-configuration.md
└── tasks.md             # created by /speckit-tasks
```

### Source Code (repository root)

```text
src/BeadyWork.Web/
├── Domain/              # purchase rules, money, dates, daily summaries
├── Data/                # DbContext, migrations, queries
├── Storage/             # photo processing, object store, deletion worker
├── Auth/                # OIDC setup, policies, current user
├── Pages/               # Razor Pages
├── wwwroot/
└── Program.cs           # also handles the `migrate` command
tests/
├── BeadyWork.UnitTests/
└── BeadyWork.IntegrationTests/
deploy/
├── k8s/base/            # app, migration job
├── k8s/overlays/local/  # plus PostgreSQL, SeaweedFS, Keycloak
├── k8s/overlays/aws/    # ingress, service account, external endpoints, Keycloak
└── keycloak/            # realm export without secrets
Dockerfile
Tiltfile
global.json
```

**Structure Decision**: A single web project keeps the monolith simple; folders give the
boundaries the constitution asks for. Tests are split by whether they need containers.

## Complexity Tracking

No constitution violations.
