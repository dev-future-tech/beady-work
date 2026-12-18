---
description: "Task list for Weekly Spending Report"
---

# Tasks: Weekly Spending Report

**Input**: Design documents in `specs/002-weekly-spend-report/` and
`.specify/memory/constitution.md` v1.1.0

**Tests**: Included (constitution principle V). Write them first and see them fail.

**Prerequisite**: Feature 001 purchase recording, editing and deleting (001 tasks T007-T049).

**Before starting**: Track work with `bd`. Do not commit or push without the owner's approval.

## Conventions

`Web/`, `Unit/` and `Integration/` mean `src/BeadyWork.Web/`, `tests/BeadyWork.UnitTests/` and
`tests/BeadyWork.IntegrationTests/`. `[P]` = can run in parallel. Never log purchase details or
category names.

No setup phase is needed: 001 provides the solution, packages and deployment.

## Phase 2: Foundational

- [ ] T001 Add `Web/Domain/Category.cs` (`id` uuid, `user_id`, `name` trimmed 1-50 characters, unique per user ignoring case, `created_at`), nullable `category_id` on `Web/Domain/Purchase.cs` (null means Uncategorised), nullable `categories_seeded_at` on `Web/Domain/User.cs`, EF configuration in `Web/Data/Configurations/CategoryConfiguration.cs` and a migration in `Web/Data/Migrations/`
- [ ] T002 Register `TimeProvider.System` in `Web/Program.cs`, use it wherever 001 reads the current time (`Web/Domain/TimeZones.cs` and callers), and add a settable `Integration/Infrastructure/TestTimeProvider.cs` wired into `AppFactory.cs`
- [ ] T003 Add `Web/Data/UserLock.cs`: a transaction-scoped PostgreSQL advisory lock keyed by user ID, with a test in `Integration/Data/UserLockTests.cs` showing two transactions for one user run one after the other

**Checkpoint**: schema and test clock ready.

## Phase 3: User Story 1 - Give each purchase a category (P1) 🎯 MVP

**Goal**: Purchases have a category from a list the user controls.

**Independent Test**: Record purchases in different categories and see each category shown.

- [ ] T004 [P] [US1] `Unit/Domain/CategoryRulesTests.cs`: name trimmed, 1-50 characters, "Uncategorised" reserved ignoring case
- [ ] T005 [P] [US1] `Integration/Categories/CategoryTests.cs`: seven starter categories seeded once (a removed one does not return); add, rename, duplicate rejected; removal asks to confirm and leaves purchases Uncategorised; a purchase saves with or without a category; another user's category ID is rejected and their category pages return 404
- [ ] T006 [US1] Name validation and the starter list (Groceries, Dining, Transport, Household, Health, Entertainment, Other) in `Web/Domain/Category.cs`
- [ ] T007 [US1] `Web/Data/CategoryStore.cs` (every method takes the user ID; list, add, rename, remove setting `category_id` to null in one transaction) and one-time seeding from `Web/Auth/CurrentUser.cs`, safe under concurrent requests
- [ ] T008 [US1] `Web/Pages/Categories/Index.cshtml(.cs)` at `/categories`: list, add, rename, with messages for blank, over-long, duplicate or reserved names; add a navigation link in `Web/Pages/Shared/_Layout.cshtml`
- [ ] T009 [US1] `Web/Pages/Categories/Delete.cshtml(.cs)` at `/categories/{id}/delete`: show how many purchases become Uncategorised, POST removes
- [ ] T010 [US1] Add a category list ("Uncategorised" first and default) to `Web/Pages/Purchases/New.cshtml(.cs)` and `Edit.cshtml(.cs)`, store it through `Web/Data/PurchaseStore.cs` after checking it belongs to the user, and show it in `Web/Pages/Index.cshtml`

**Checkpoint**: categories work without any reports.

## Phase 4: User Story 2 - Receive a stored weekly report (P2)

**Goal**: A report is created after each week without the user asking, and can be viewed.

**Independent Test**: Record purchases across a week, move the clock past it, check the report.

- [ ] T011 [P] [US2] `Unit/Domain/ReportWeekTests.cs`: Monday to Sunday; completeness in the user's time zone either side of midnight; month, year and daylight saving boundaries
- [ ] T012 [P] [US2] `Unit/Domain/WeeklyReportCalculatorTests.cs`: total; categories with spend only, highest first then name; exactly seven days, highest first then date; empty week is zero; category and day totals each sum to the total (include 0.10 and 0.20)
- [ ] T013 [P] [US2] `Integration/Reports/WeeklyGenerationTests.cs`: reports created for every completed week from the first purchase, including empty weeks and after downtime; none for the current week; running twice or concurrently gives one per week; a time zone change neither duplicates nor skips; user isolation
- [ ] T014 [US2] `Web/Domain/ReportWeek.cs`
- [ ] T015 [US2] `Web/Domain/WeeklyReport.cs` and `WeeklyReportCalculator.cs` using `decimal`
- [ ] T016 [US2] `Web/Data/Configurations/WeeklyReportConfiguration.cs` and migration: `weekly_reports` (`id`, `user_id`, `week_start` Monday unique with user, `currency` char(3), `total` numeric(19,4), `category_totals` jsonb `[{categoryId,name,total}]`, `day_totals` jsonb 7 `{date,total}`, `created_at`, `updated_at`)
- [ ] T017 [US2] `Web/Data/WeeklyReportStore.cs`: build from the week's purchases, insert if absent under `UserLock`, get by user and week
- [ ] T018 [US2] `Web/Reports/WeeklyReportService.cs` hosted service: run at startup and every 5 minutes, create missing reports for all users, one user's failure must not stop the others
- [ ] T019 [US2] `Web/Pages/Reports/Weekly/Detail.cshtml(.cs)` at `/reports/weekly/{weekStart}`: date range, total, category totals, seven days, last updated; 404 if not a stored week of this user

**Checkpoint**: reports are generated. Do not release without US3, which keeps them correct.

## Phase 5: User Story 3 - Look back at past weeks (P3)

**Goal**: Browse stored reports that stay in step with corrections.

**Independent Test**: With several reports, open an older one, correct a purchase, see it update.

- [ ] T020 [P] [US3] `Integration/Reports/WeeklyRefreshTests.cs`: list newest first; add, edit, delete and move between weeks update both reports; rename and removal of a category update every affected week; `updated_at` unchanged when contents are; an emptied week shows zero
- [ ] T021 [US3] `Web/Data/WeeklyReportRefresh.cs`: recompute existing reports for given weeks inside the caller's transaction under `UserLock`
- [ ] T022 [US3] Call the refresh from create, update and delete in `Web/Data/PurchaseStore.cs`, covering both old and new week
- [ ] T023 [US3] Call the refresh from rename and remove in `Web/Data/CategoryStore.cs` for every week with an affected purchase
- [ ] T024 [US3] `Web/Pages/Reports/Weekly/Index.cshtml(.cs)` at `/reports/weekly`: newest first with date range and total, 52 per page, empty state; navigation link in `Web/Pages/Shared/_Layout.cshtml`

**Checkpoint**: all stories pass.

## Phase 6: Polish

- [ ] T025 [P] `Integration/Reports/WeeklyConcurrencyTests.cs`: concurrent purchase writes and generation for one user leave totals equal to the records
- [ ] T026 [P] Add categories and weekly reports to `README.md`
- [ ] T027 Run `specs/002-weekly-spend-report/quickstart.md` on minikube and record results

## Dependencies

- 001 → Foundational → US1 → US2 → US3 → Polish.
- Unlike many features, the stories build on each other: reports need categories, and refresh needs
  reports.

## Parallel Examples

- **US1**: T004 with T005.
- **US2**: T011, T012 and T013 together.
- **Polish**: T025 with T026.

## Implementation Strategy

1. **MVP**: T001-T010 (categories). Useful on its own.
2. Deliver US2 and US3 together so that no release shows stale reports.
