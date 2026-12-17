# Quickstart: Validate Daily Spend Tracking

These commands describe the intended layout and work once the tasks are implemented.

## Prerequisites
.NET SDK 10, Docker, minikube, kubectl, and Chrome or Firefox.

## Test
```bash
dotnet test                                   # needs Docker for the containers
dotnet list package --vulnerable --include-transitive
```

## Run on minikube
```bash
minikube start
minikube image build -t beadywork:local .
# create local secrets as described in deploy/k8s/overlays/local/README.md
kubectl apply -k deploy/k8s/overlays/local
kubectl -n beady wait --for=condition=complete job/beady-migrate --timeout=180s
kubectl -n beady rollout status deploy/beady-web
kubectl -n beady port-forward svc/beady-web 8080:8080 &
kubectl -n beady port-forward svc/keycloak 8081:8080 &
```
In Keycloak (`http://localhost:8081`), create two users with the `app-user` role and one without.

## Scenarios
| # | Do | Expect |
|---|----|--------|
| 1 | Open `http://localhost:8080` signed out | Keycloak sign-in; no data |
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
