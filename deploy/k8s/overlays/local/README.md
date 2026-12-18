# Local environment (minikube)

Run from the repository root with Tilt:

```bash
tilt up --port 10351
```

- App: http://localhost:8090 (use Chrome or Firefox; Safari may not keep secure cookies over plain HTTP)
- Keycloak: http://localhost:8091
- Tilt UI: http://localhost:10351

Sign in as `alice` or `bob` (access) or `carol` (no access). Their shared password, and the Keycloak `admin`
password, are in the ignored file `infra.secret.env` here:

```bash
grep -E 'DEV_USER_PASSWORD|KC_ADMIN_PASSWORD' deploy/k8s/overlays/local/infra.secret.env
```

## Secrets

`deploy/scripts/local-secrets.sh` creates `web.secret.env` and `infra.secret.env` once, and the Tiltfile runs it for
you. Neither is committed.

## Without Tilt

```bash
deploy/scripts/local-secrets.sh
deploy/scripts/build-image.sh localhost/beadywork:local .
kubectl apply -k deploy/k8s/overlays/local
kubectl -n beady port-forward svc/beady-web 8090:8080 &
kubectl -n beady port-forward svc/keycloak 8091:8080 &
```

## Stop and reset

`tilt down` removes the workloads but keeps the data volumes. To delete all local data as well:

```bash
tilt down --delete-namespaces
rm -f deploy/k8s/overlays/local/*.secret.env
```
