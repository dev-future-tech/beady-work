# Data Model: Daily Spend Tracking

## users
| Field | Type | Rules |
|-------|------|-------|
| id | uuid | primary key |
| issuer, subject | text | required; unique together |
| currency | char(3) | ISO 4217; set from configuration on first sign-in |
| time_zone | text | IANA ID; last seen from the browser |
| created_at | timestamptz | |

## purchases
| Field | Type | Rules |
|-------|------|-------|
| id | uuid | primary key |
| user_id | uuid | references users; every query filters on it |
| submission_id | uuid | unique with user_id |
| product_name | text | trimmed, 1-200 characters |
| store_name | text | trimmed, 1-200 characters |
| amount | numeric(19,4) | greater than 0, at most 1,000,000,000; decimals allowed by the currency |
| currency | char(3) | copied from the user |
| purchased_date | date | local date |
| purchased_time | time | local time, to the minute |
| time_zone | text | zone the date and time were entered in |
| created_at, updated_at | timestamptz | |

Index: (user_id, purchased_date). The row version (`xmin`) detects concurrent edits.
The date and time, read in `time_zone`, must not be in the future.

## photos
| Field | Type | Rules |
|-------|------|-------|
| purchase_id | uuid | primary key and reference to purchases, so at most one per purchase |
| object_key | text | random; `{user_id}/{uuid}`; unique |
| content_type | text | `image/jpeg` or `image/png` as stored |
| size_bytes | bigint | |
| created_at | timestamptz | |

## pending_object_deletions
| Field | Type | Rules |
|-------|------|-------|
| id | bigint | primary key |
| object_key | text | |
| attempts | int | |
| next_attempt_at | timestamptz | retry backoff; an upload queues its own key one hour ahead until a record refers to it |
| created_at | timestamptz | |

## data_protection_keys
Framework-defined table.

## Daily summary (computed, not stored)
`purchased_date`, `sum(amount)`, `count(*)` for one user over a period of 1-366 days. Days with no
purchases are filled with zero. The period total is the sum of the days.

## Lifecycle
- Add photo: process, upload object, then insert the row. A failed insert queues the object for
  deletion.
- Replace photo: upload new, swap the row and queue the old key in one transaction.
- Remove photo or delete purchase: delete rows and queue the key in one transaction.
