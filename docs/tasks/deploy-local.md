---
description: Recipe for running the backend and web client locally with Docker Compose.
globs: ["Backend/docker-compose.yml", "Backend/Dockerfile*", "frontend/Dockerfile", "frontend/nginx.conf"]
last_verified: 2026-12-04
---

# Deploy locally

## Prerequisites

- Docker Desktop or another Docker engine.
- .NET 10 SDK for migrations and tests.

## Compose

From the repository root:

```bash
docker compose -f Backend/docker-compose.yml up --build
```

Expected services:

- `tutorpupil_db` on `localhost:5433`,
- `tutorpupil_mailpit`: SMTP on `localhost:1025`, web UI on `http://localhost:8025`,
- `tutorpupil_api` on `localhost:5001` with `ASPNETCORE_ENVIRONMENT=Development`,
- `tutorpupil_web` on `localhost:5123`.

The web container serves the Blazor WASM client through nginx and proxies `/api/`
to the API container. Open `http://localhost:5123`. For LAN testing, open
`http://<host-ip>:5123` from another machine and allow port `5123` in the host
firewall.

Check the API:

```bash
curl http://localhost:5001/swagger/v1/swagger.json
```

Swagger UI is enabled because the compose service sets
`ASPNETCORE_ENVIRONMENT=Development`. Open `http://localhost:5001/`.

## Migrations

If the database is empty, apply migrations from the host:

```bash
dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

The connection string in `appsettings.json` points to `localhost:5433`, matching
Compose.

## VS Code debugging

See [Local Run Modes](../run-modes.md) for all launch profiles, CLI equivalents,
layer-by-layer debugging, and troubleshooting.

## Logs and stop

```bash
docker compose -f Backend/docker-compose.yml logs -f api
docker compose -f Backend/docker-compose.yml down
```

Add `-v` to `down` only when you intend to delete the database volume.

## Password recovery and admin bootstrap

The local Compose stack sends password reset emails to Mailpit. Open
`http://localhost:8025` to read the email and follow the reset link.

If you run the API on the host with `dotnet run`, start only Mailpit:

```bash
docker compose -f Backend/docker-compose.yml up -d mailpit
dotnet run --project Backend/src/TutorPupil.Api
```

The `http`, `https` and `IIS Express` launch profiles in
`Backend/src/TutorPupil.Api/Properties/launchSettings.json` point the API to
`localhost:1025` with SSL disabled and no credentials, matching Mailpit.

In VS Code use the `Web + Backend` launch configuration. It starts Mailpit,
PostgreSQL and the API, and passes the Mailpit SMTP settings to the API.
`Web (Blazor WASM, full)` starts only the web client and does not start the API.

For admin bootstrap, set non-secret variables in the environment and keep
credentials out of tracked files, for example:

```bash
export PasswordReset__WebPublicUrl=http://localhost:5123
export Admin__Email=admin@example.org
export Admin__Password=...
```

`POST /api/auth/forgot-password` always sends the reset link by SMTP and never
returns it in the response. In production the link is sent by the hosting SMTP
server. See `docs/deployment.md` for the full variable list.

## Kubernetes

Canonical chart: `Backend/tutorpupilV2`. See `docs/deployment.md`.

## Before finishing

1. API responds on `localhost:5001`.
2. Swagger loads.
3. Migrations are applied.
4. Compose logs show no startup errors.
