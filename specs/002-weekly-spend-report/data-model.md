# Data Model: Weekly Spending Report

Additions to the [001 data model](../001-daily-spend-tracking/data-model.md).

## categories
| Field | Type | Rules |
|-------|------|-------|
| id | uuid | primary key |
| user_id | uuid | references users; every query filters on it |
| name | text | trimmed, 1-50 characters; unique per user ignoring case; "Uncategorised" is reserved |
| created_at | timestamptz | |

Starter set: Groceries, Dining, Transport, Household, Health, Entertainment, Other.

## purchases (changed)
| Field | Type | Rules |
|-------|------|-------|
| category_id | uuid, null | references categories; null means Uncategorised; must belong to the same user |

## users (changed)
| Field | Type | Rules |
|-------|------|-------|
| categories_seeded_at | timestamptz, null | set when the starter set is created |

## weekly_reports
| Field | Type | Rules |
|-------|------|-------|
| id | uuid | primary key |
| user_id | uuid | references users |
| week_start | date | a Monday; unique with user_id |
| currency | char(3) | the user's currency |
| total | numeric(19,4) | zero or more |
| category_totals | jsonb | `[{categoryId, name, total}]`, only spend above zero, total highest first then name |
| day_totals | jsonb | exactly 7 `{date, total}`, total highest first then date |
| created_at, updated_at | timestamptz | `updated_at` changes only when contents change |

Invariant: `total` = sum of category totals = sum of day totals = sum of that week's purchases.

## Changes that refresh reports
| Change | Reports refreshed |
|--------|-------------------|
| Purchase added or deleted | its week |
| Purchase edited (amount, date, category) | old and new week |
| Category renamed or removed | every week with a purchase in it |

Only existing reports are refreshed; missing ones are created by the background service. A report
is never deleted, so a week whose purchases are all removed shows zero.
