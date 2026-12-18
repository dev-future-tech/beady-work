# Research: Weekly Spending Report

## Generating reports
- **Decision**: A hosted background service runs at startup and every 5 minutes. For each user it
  creates any missing report for completed weeks, from the week of their earliest purchase.
- **Rationale**: Catches up after downtime with no extra deployment. Meets the 1-hour target.
- **Alternatives**: Kubernetes CronJob (another manifest, same query); generating on first view
  (the spec requires creation without user action).

## Running on several replicas
- **Decision**: Unique `(user_id, week_start)` with insert-or-ignore, under a per-user advisory
  lock.
- **Rationale**: Exactly one report per week without leader election.

## Keeping stored reports correct
- **Decision**: Any change to purchases or categories recomputes the affected existing reports in
  the same transaction, holding the per-user advisory lock.
- **Rationale**: A report can never disagree with the records, even with concurrent edits.
- **Alternatives**: Mark stale and recompute later (a window of wrong totals); compute on every
  view (not "stored").

## "Uncategorised"
- **Decision**: A purchase with no category (`category_id` null) is Uncategorised.
- **Rationale**: It cannot be renamed or removed, and existing purchases need no data migration.
- **Alternatives**: A real row per user (needs protection rules and backfill).

## Starter categories
- **Decision**: Seeded once per user, recorded on the user row, when first seen or on their next
  request after upgrade.
- **Rationale**: A removed starter category does not come back.

## Week boundaries
- **Decision**: Weeks are identified by their Monday. A week is complete when today in the user's
  saved time zone is after its Sunday. Membership uses the purchase's stored local date.
- **Rationale**: A time zone change cannot duplicate or skip a week.

## Report storage
- **Decision**: One row per report; category and day totals as `jsonb`, including category names.
- **Rationale**: Read and written as a whole.
- **Alternatives**: Child tables (more joins, no query needs them).
