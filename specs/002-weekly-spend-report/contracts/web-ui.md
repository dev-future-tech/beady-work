# Contract: Web Interface (additions)

Rules of the [001 contract](../../001-daily-spend-tracking/contracts/web-ui.md) apply: sign-in with
`app-user`, anti-forgery on POST, and 404 for anything belonging to someone else.

| Route | Method | Behaviour |
|-------|--------|-----------|
| `/purchases/new`, `/purchases/{id}/edit` | GET, POST | Gain a category list, "Uncategorised" first and selected by default |
| `/` | GET | Shows each purchase's category |
| `/categories` | GET, POST | List, add, rename |
| `/categories/{id}/delete` | GET, POST | Confirm, showing how many purchases become Uncategorised |
| `/reports/weekly` | GET | Stored reports, newest first: date range and total; 52 per page; empty state |
| `/reports/weekly/{weekStart}` | GET | Date range, total, category totals, seven days, "last updated" |

A `weekStart` that is not a stored Monday returns 404. A blank, over-long, duplicate or reserved
category name redisplays the form with a message.
