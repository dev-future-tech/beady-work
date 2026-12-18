# Implementation Plan: Weekly Spending Report

**Branch**: `002-weekly-spend-report` | **Date**: 2026-12-17 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/002-weekly-spend-report/spec.md`

## Summary

Purchases gain a category. After each Monday-to-Sunday week the application stores a report with
the total, category totals and the seven days ordered by spend, and keeps it in step with later
corrections. It extends the application planned in
[001](../001-daily-spend-tracking/plan.md). Decisions are in [research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (LTS), as for 001

**Primary Dependencies**: Those of 001; no new packages

**Storage**: PostgreSQL 18; report contents stored as `jsonb`. No object storage use

**Testing**: xUnit, `WebApplicationFactory`, Testcontainers PostgreSQL, a controllable
`TimeProvider`

**Target Platform**: As for 001; no deployment changes

**Project Type**: Monolithic web application

**Performance Goals**: A report exists within 1 hour of its week ending; changes show within 1
minute; a report opens in under 10 seconds

**Constraints**: Safe with several application replicas

**Scale/Scope**: A small number of users; about 52 reports per user per year; 3 new screens

**Dependency**: Requires 001 purchase recording, editing and deleting (US1 and US3)

## Constitution Check

*Checked against constitution v1.1.0, before research and again after design.*

| Principle | How the design meets it | Before | After |
|-----------|-------------------------|--------|-------|
| I. Secure by Default | Existing fallback policy and anti-forgery; category names validated | Pass | Pass |
| II. Keycloak identity | No change | Pass | Pass |
| III. Accurate, private records | Owner filter everywhere; `decimal` totals; reports recomputed in the same transaction as the change | Pass | Pass |
| IV. Modular monolith | Report generation is a background service in the same application | Pass | Pass |
| V. Automated testing | Week boundary and total unit tests; real PostgreSQL; isolation and concurrency tests | Pass | Pass |
| VI. One image | No new workload or configuration; safe across replicas | Pass | Pass |
| Technology constraints | Versioned migration run by the existing job | Pass | Pass |

## Project Structure

### Documentation (this feature)

```text
specs/002-weekly-spend-report/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/web-ui.md
└── tasks.md             # created by /speckit-tasks
```

### Source Code (repository root)

```text
src/BeadyWork.Web/
├── Domain/              # Category, ReportWeek, WeeklyReport, report calculation
├── Data/                # CategoryStore, WeeklyReportStore, report refresh, migration
├── Reports/             # background generation service
└── Pages/
    ├── Categories/
    └── Reports/Weekly/
tests/
├── BeadyWork.UnitTests/
└── BeadyWork.IntegrationTests/
```

**Structure Decision**: Extends the 001 layout. The one new folder, `Reports/`, holds the
background service.

## Complexity Tracking

No constitution violations.
