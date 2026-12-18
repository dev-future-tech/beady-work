# Quickstart: Validate Daily Spend Tracking

## Prerequisites
.NET SDK 10, Docker, minikube, Podman, Tilt, kubectl, and Chrome or Firefox.

## Test
```bash
dotnet test                                   # needs Docker for the containers
dotnet list package --vulnerable --include-transitive
```

## Run on minikube
```bash
tilt up --port 10351
```
The app is on `http://localhost:8090` and Keycloak on `http://localhost:8091`. Users `alice` and `bob` have access
and `carol` does not; see [the local README](../../deploy/k8s/overlays/local/README.md) for the password and for
running without Tilt.

## Scenarios
| # | Do | Expect |
|---|----|--------|
| 1 | Open `http://localhost:8090` signed out | Keycloak sign-in; no data |
| 2 | Sign in without the role | Access explanation |
| 3 | Record a purchase with defaults | Listed under today |
| 4 | "Save and add another" | Store, date and time carried over |
| 5 | Submit amount 0, a blank store, a future time | Rejected, values kept |
| 6 | Attach a HEIC photo with location data | Displays; downloaded copy has no location |
| 7 | As the second user, open the first user's purchase and photo URLs | 404 |
| 8 | Open the daily report | 30 days, zero days shown, totals match |
| 9 | Edit and delete purchases | Totals update; deleted photo leaves storage |
| 10 | Scale `seaweedfs` to 0 | Recording and reports work; photos unavailable |
| 11 | Restart `beady-web` | Still signed in |
| 12 | Use a phone-width window | Recording and report usable |

Routes are in [contracts/web-ui.md](./contracts/web-ui.md); rules are in
[data-model.md](./data-model.md).
