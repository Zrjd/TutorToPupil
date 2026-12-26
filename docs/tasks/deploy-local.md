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
- `tutorpupil_api` on `localhost:5001`,
- `tutorpupil_web` on `localhost:5123`.

The web container serves the Blazor WASM client through nginx and proxies `/api/`
to the API container. Open `http://localhost:5123`. For LAN testing, open
`http://<host-ip>:5123` from another machine and allow port `5123` in the host
firewall.

Check the API:

```bash
curl http://localhost:5001/swagger/v1/swagger.json
```

Swagger UI is enabled only in Development. The compose service sets
`ASPNETCORE_ENVIRONMENT=Production`, so the JSON is available but the UI is not.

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

For local SMTP testing, set non-secret variables in the environment and keep
credentials out of tracked files, for example:

```bash
export Smtp__Host=smtp.example.org
export Smtp__FromEmail=noreply@example.org
export Smtp__UserName=...
export Smtp__Password=...
export PasswordReset__WebPublicUrl=http://localhost:5123
export Admin__Email=admin@example.org
export Admin__Password=...
```

In `Development` the forgot-password response includes a one-time reset link, so
SMTP is optional for local UI checks. In production the link is only sent by
SMTP and never returned by the API. See `docs/deployment.md` for the full list.

## Kubernetes

Canonical chart: `Backend/tutorpupilV2`. See `docs/deployment.md`.

## Before finishing

1. API responds on `localhost:5001`.
2. Swagger loads.
3. Migrations are applied.
4. Compose logs show no startup errors.
