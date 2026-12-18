# Quickstart: Validate the Weekly Report

Set up and run as in the [001 quickstart](../001-daily-spend-tracking/quickstart.md). Run tests
with `dotnet test`. No new configuration is needed.

A real week boundary is slow to wait for, so record purchases dated in **last** week: the service
creates that report within 5 minutes (restart `beady-web` to run it at once).

| # | Do | Expect |
|---|----|--------|
| 1 | Open the category list as a new user | The seven starter categories |
| 2 | Record purchases with and without a category, dated last week | Category or "Uncategorised" shown |
| 3 | Restart `beady-web`, open weekly reports | One report for last week |
| 4 | Check the report | Totals match; categories highest first; 7 days highest first |
| 5 | Edit an amount in that week | Report updated at once, with a new "last updated" |
| 6 | Move a purchase to the week before | Both weeks correct |
| 7 | Rename, then remove a category | Report shows the new name, then "Uncategorised" |
| 8 | Restart twice | Still one report per week |
| 9 | As a second user, open the first user's report week | Only their own report, or 404 |

Details: [contracts/web-ui.md](./contracts/web-ui.md), [data-model.md](./data-model.md).
