# Feature Specification: Weekly Spending Report

**Feature Branch**: `002-weekly-spend-report`

**Created**: 2026-12-17

**Status**: Draft

**Input**: User description: "At the end of each week a report is generated and stored on all spending throughout the week. The report shows a total spend and the total of each spending category. Each day of the week is then listed from most spend to least spend."

**Depends on**: [001-daily-spend-tracking](../001-daily-spend-tracking/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Give each purchase a category (Priority: P1)

When recording or editing a purchase, the user chooses a spending category for it.

**Why this priority**: The weekly report cannot total by category without it.

**Independent Test**: Record purchases in different categories and confirm each shows its category.

**Acceptance Scenarios**:

1. **Given** a signed-in user, **When** they record a purchase and pick a category, **Then** the
   purchase is saved with it.
2. **Given** a user recording a purchase, **When** they pick no category, **Then** it is saved as
   "Uncategorised".
3. **Given** the category list, **When** the user adds a category of their own, **Then** it can be
   chosen for purchases.
4. **Given** an existing purchase, **When** the user changes its category, **Then** the new one is
   shown.

---

### User Story 2 - Receive a stored weekly report (Priority: P2)

After each week ends, the system creates and keeps a report of that week without the user asking.
It shows the total spend, the total for each category, and the seven days ordered from highest to
lowest spend.

**Why this priority**: This is the requested outcome; it builds on categories.

**Independent Test**: Record purchases across a week, let the week end, and check the generated
report against the purchases.

**Acceptance Scenarios**:

1. **Given** a week that has just ended, **When** the user looks for its report, **Then** it exists
   without them having requested it.
2. **Given** a weekly report, **When** it is viewed, **Then** it shows the total spend and each
   category's total, and the category totals add up to the total spend.
3. **Given** a weekly report, **When** the days are listed, **Then** all seven appear with date and
   total, highest first; days with equal totals are in calendar order.
4. **Given** a week with no purchases, **When** it ends, **Then** its report shows a zero total.

---

### User Story 3 - Look back at past weeks (Priority: P3)

The user browses stored weekly reports and opens any one of them.

**Why this priority**: Gives lasting value to stored reports once they exist.

**Independent Test**: With reports for several weeks, open the list and open an older report.

**Acceptance Scenarios**:

1. **Given** several stored reports, **When** the user opens the list, **Then** they appear newest
   first with their date range and total.
2. **Given** a stored report, **When** the user adds, edits or deletes a purchase dated in that
   week, **Then** the report is updated to match and shows when it was last updated.

### Edge Cases

- The system is unavailable when a week ends: missing reports are created once it recovers.
- Report creation runs more than once for a week: there is still only one report per user per week.
- A purchase is moved from one week to another: both reports are updated.
- A week spanning a month or year boundary is reported as one week.
- A daylight saving change makes a day shorter or longer: purchases stay on their recorded date.
- The user changes time zone near the end of a week: no week is reported twice or skipped.
- A category is renamed or removed after reports include it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every purchase MUST have exactly one category, "Uncategorised" if none is chosen.
- **FR-002**: The system MUST provide a starting set of categories: Groceries, Dining, Transport,
  Household, Health, Entertainment and Other.
- **FR-003**: Users MUST be able to add, rename and remove their own categories. Removing one moves
  its purchases to "Uncategorised", after confirmation. "Uncategorised" cannot be removed.
- **FR-004**: The system MUST create and store a report for each user for each completed week,
  without user action, starting with the week of their first purchase.
- **FR-005**: A week MUST run Monday to Sunday in the user's time zone.
- **FR-006**: Each report MUST show the week's date range and total spend.
- **FR-007**: Each report MUST show the total for every category with spend that week, highest
  first.
- **FR-008**: Each report MUST list all seven days with their totals, highest first, with ties in
  calendar order.
- **FR-009**: Users MUST be able to list and open their stored reports.
- **FR-010**: A stored report MUST be updated when purchases or category names that it covers
  change, so that it always matches the purchase records.
- **FR-011**: Users MUST only be able to see their own reports and categories, and only when signed
  in.
- **FR-012**: Reports MUST be kept indefinitely.

### Key Entities

- **Category**: A named grouping of purchases, belonging to one user.
- **Purchase** (from feature 001): Gains one category.
- **Weekly Report**: One per user per week: date range, total, category totals, ordered daily
  totals, and when it was created and last updated.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of completed weeks have a report available within 1 hour of the week ending,
  when the system is running.
- **SC-002**: 100% of report totals match the sum of the underlying purchases, and category totals
  and daily totals each add up to the week's total.
- **SC-003**: A user can open any past week's report in under 10 seconds.
- **SC-004**: Choosing a category adds no more than 5 seconds to recording a purchase.
- **SC-005**: A report reflects a changed purchase within 1 minute.

## Assumptions

- "Stored" means the report is kept and viewed within the application. Email, notifications and
  file downloads are out of scope.
- Corrections to past purchases update the stored report rather than leaving it frozen.
- Categories are flat (no sub-categories), and category budgets are out of scope.
- Purchases recorded before categories exist are "Uncategorised".
- The user's most recently seen time zone is used when a week ends while they are away.
- The one-currency-per-user assumption of feature 001 still applies.
