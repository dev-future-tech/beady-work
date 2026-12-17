# Feature Specification: Daily Spend Tracking

**Feature Branch**: `001-daily-spend-tracking`

**Created**: 2026-12-17

**Status**: Draft

**Input**: User description: "Record the purchases I make each day and report my daily spending, with sign-in required"

## Clarifications

### Session 2026-12-17

- Stated by the user: a purchase captures the product name, the store it was bought from, the date
  and time of purchase, and the amount. A photo can also be attached.
- Q: When you buy several products in one store visit, how are they recorded? → A: One record per
  product; the store, date and time carry over to the next item.
- Planning constraint stated by the user: where and how photos are stored is governed by the
  [project constitution](../../.specify/memory/constitution.md).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Sign in and record a purchase (Priority: P1)

A user signs in and records something they bought: the product name, the store, the date and time
of purchase, and the amount, optionally with a photo. They can see the purchases recorded for a chosen day.

**Why this priority**: Nothing can be reported until purchases are captured privately.

**Independent Test**: Sign in, record a purchase, sign out, sign in again, and confirm the purchase
is listed under its day.

**Acceptance Scenarios**:

1. **Given** a visitor who is not signed in, **When** they open any page showing or changing
   purchases, **Then** they are asked to sign in and no purchase data is shown.
2. **Given** a signed-in user, **When** they record a product name, store and amount without
   choosing a date or time, **Then** the purchase is saved against the current date and time in
   their time zone.
3. **Given** a signed-in user, **When** they record a purchase for an earlier day, **Then** it
   appears under that day.
4. **Given** a signed-in user, **When** they submit a missing product name or store, or an amount that is not
   greater than zero, **Then** nothing is saved and the problem is explained.
5. **Given** two users, **When** either views their purchases, **Then** they see only their own.
6. **Given** a signed-in user, **When** they attach a photo to a purchase, **Then** the photo can
   be viewed from that purchase by them and nobody else.
7. **Given** a user has just saved a purchase, **When** they choose to add another from the same
   visit, **Then** the store, date and time are filled in and the other fields and photo are empty.

---

### User Story 2 - See daily spending (Priority: P2)

A user views a report of how much they spent on each day over a period, with the total for the
period, and can open any day to see the purchases behind its total.

**Why this priority**: This is the insight the user is recording purchases to get.

**Independent Test**: With purchases recorded on several days, open the report and check each daily
total and the period total against the purchases.

**Acceptance Scenarios**:

1. **Given** purchases on several days, **When** the user opens the report, **Then** the last 30
   days are shown, each with its total, plus a period total.
2. **Given** a day with no purchases, **When** it falls in the period, **Then** it shows zero.
3. **Given** the report, **When** the user selects a day, **Then** that day's purchases are listed
   and add up to the day's total.
4. **Given** the report, **When** the user chooses a different start and end date, **Then** the
   totals reflect that period.

---

### User Story 3 - Correct mistakes (Priority: P3)

A user edits or deletes a purchase they recorded wrongly.

**Why this priority**: Keeps reports trustworthy, but recording and reporting work without it.

**Independent Test**: Edit one purchase and delete another, then confirm the lists and totals
change to match.

**Acceptance Scenarios**:

1. **Given** a recorded purchase, **When** the user changes its amount or date, **Then** the
   affected daily totals update.
2. **Given** a recorded purchase, **When** the user deletes it and confirms, **Then** it no longer
   appears in any list or total.

### Edge Cases

- A purchase recorded close to midnight belongs to the date in the user's time zone.
- A user who travels and changes time zone keeps the dates of existing purchases unchanged.
- Future dates and times are rejected.
- A photo that is too large or not a supported image is rejected with an explanation, and the
  rest of what was typed is kept.
- If the photo fails to upload, the user is told and can save the purchase without it or retry.
- If photo storage is unavailable, recording, listing and reporting purchases still work; photos
  are shown as temporarily unavailable.
- Submitting the same form twice creates only one purchase; two genuinely identical purchases can
  still be recorded separately.
- If the session expires while recording, the user is asked to sign in again and is told whether
  the purchase was saved.
- A report for a period with no purchases shows a clear empty state.
- If saving fails, the user is told and what they typed is kept.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST require sign-in before showing or changing any purchase data.
- **FR-002**: Users MUST be able to sign out, after which purchase data is no longer accessible.
- **FR-003**: Only users who have been granted access to the application MUST be able to use it;
  a signed-in user without access sees an explanation and no data.
- **FR-004**: Users MUST be able to record a purchase with a product name, store name, amount, and
  purchase date and time, which default to now.
- **FR-005**: The system MUST reject a blank product name or store name, an amount of zero or less, an amount with
  more decimal places than the currency allows, and a future date or time.
- **FR-006**: Users MUST be able to list their purchases for any day.
- **FR-007**: Users MUST be able to edit and delete their own purchases, with confirmation before
  deletion.
- **FR-008**: Users MUST be able to view daily totals and a period total, defaulting to the last 30
  days including today, and MUST be able to choose another period of up to 366 days.
- **FR-009**: Users MUST be able to open a day in the report and see the purchases behind it.
- **FR-010**: Daily and period totals MUST equal the sum of the underlying purchases exactly.
- **FR-011**: Users MUST only be able to see and change their own purchases.
- **FR-012**: Purchases MUST be retained until the user deletes them.
- **FR-013**: Users MUST be able to optionally attach one photo to a purchase, when recording it or
  later, and to view, replace and remove it.
- **FR-014**: Photos MUST be JPEG, PNG or HEIC and no larger than 10 MB.
- **FR-015**: A photo MUST be visible only to the purchase's owner, MUST have embedded location
  data removed, and MUST be deleted when its purchase is deleted.
- **FR-016**: Each purchase record MUST be for one product. After saving, users MUST be able to add
  another with the store, date and time carried over and editable.

### Key Entities

- **User**: A person granted access through sign-in. Has a time zone and owns purchases.
- **Purchase**: One product bought: product name, store name, amount, currency, purchase date and
  time, owner, and an optional photo.
- **Photo**: An image attached to one purchase.
- **Daily Summary**: The total and number of purchases for one user on one date. Derived from
  purchases rather than entered.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A signed-in user can record a purchase without a photo in under 30 seconds.
- **SC-002**: A user can find what they spent on any day in the last month in under 10 seconds.
- **SC-003**: 100% of daily and period totals match the sum of their purchases.
- **SC-004**: 0 attempts to view or change purchases without sign-in, or another user's purchases,
  succeed.
- **SC-005**: Reports covering a year of typical use (about 10 purchases a day) appear within 2
  seconds.
- **SC-006**: Recording a purchase and reading the report work on both phone and desktop screens.

## Assumptions

- The application is for personal use by a small number of users, each seeing only their own data.
- Accounts and access are managed by an administrator in the existing identity provider; there is
  no self-registration in the application.
- One currency per user in this version; multi-currency and conversion are out of scope. The
  currency is a configured default.
- The user's time zone is taken from their device.
- Categories (added by feature 002-weekly-spend-report), budgets, receipt scanning, bank import, data export, charts beyond the daily report,
  offline use, and shared or household accounts are out of scope.
- A network connection is required.
- Photos depend on a separate storage service, as set out in the
  [project constitution](../../.specify/memory/constitution.md).
