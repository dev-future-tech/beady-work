# Beady Work

A secure site that records what you buy each day and reports your daily spending. It is also an experiment in using
the SpecKit framework with Beads.

One ASP.NET Core application (.NET 10) with Keycloak sign-in, PostgreSQL for records and S3-compatible storage for
photos.

## Run it on minikube

You need minikube (running, and the current kubectl context), Podman, Tilt and kubectl.

```bash
tilt up --port 10351
```

| What | Where |
|------|-------|
| App | http://localhost:8090 |
| Keycloak | http://localhost:8091 |
| Tilt UI | http://localhost:10351 |

Sign in as `alice` or `bob`; `carol` is a user without access. The password is generated on first run:

```bash
grep DEV_USER_PASSWORD deploy/k8s/overlays/local/infra.secret.env
```

Use Chrome or Firefox. More in [deploy/k8s/overlays/local/README.md](deploy/k8s/overlays/local/README.md).

## Develop

```bash
dotnet build
dotnet test      # needs a container engine: PostgreSQL, SeaweedFS and Keycloak run in containers
dotnet ef migrations add <Name> -p src/BeadyWork.Web -o Data/Migrations   # after `dotnet tool restore`
```

## Layout

- `src/BeadyWork.Web`: the application (`Domain`, `Data`, `Storage`, `Auth`, `Pages`)
- `tests`: unit and integration tests
- `deploy`: Kubernetes overlays (`local`, `aws`), Keycloak realm and scripts
- `specs`: feature specifications, plans and tasks
