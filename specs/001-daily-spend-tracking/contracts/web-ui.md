# Contract: Web Interface

All routes require a signed-in user with `app-user` unless marked anonymous. Every POST requires an
anti-forgery token. A purchase or photo that is missing or belongs to someone else returns 404.

| Route | Method | Behaviour |
|-------|--------|-----------|
| `/` | GET | Purchases for today, or `?date=YYYY-MM-DD`, with the day total |
| `/purchases/new` | GET | Form; date and time default to now. `?from={id}` carries over store, date and time |
| `/purchases/new` | POST | Save; "Save" returns to the day, "Save and add another" returns to the form |
| `/purchases/{id}/edit` | GET, POST | Edit fields and add, replace or remove the photo |
| `/purchases/{id}/delete` | GET, POST | Confirm, then delete |
| `/purchases/{id}/photo` | GET | The image, `Cache-Control: private, no-store`; 503 if storage is down |
| `/reports/daily` | GET | `?from=&to=`; defaults to the last 30 days; each day links to `/?date=` |
| `/account/signout` | POST | End the app and Keycloak sessions |
| `/account/signed-out` | GET | Anonymous |
| `/account/denied` | GET | Signed in without `app-user`; explains, shows no data, allows sign-out |
| `/health/live` | GET | Anonymous; process is running |
| `/health/ready` | GET | Anonymous; database reachable and migrated. Object storage is not checked |

## Errors
- Validation failures redisplay the form with typed values and a message per field.
- A rejected or failed photo keeps the other values and offers to save without it. The browser
  cannot keep the chosen file, so it must be picked again to retry.
- A concurrent edit asks the user to reload.
- A report period that is reversed or over 366 days shows a message and no totals.
