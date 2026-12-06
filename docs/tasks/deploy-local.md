---
description: Recipe for running the backend locally with Docker Compose.
globs: ["Backend/docker-compose.yml", "Backend/Dockerfile*"]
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
- `tutorpupil_api` on `localhost:5001`.

Check the API:

```bash
curl http://localhost:5001/swagger/index.html
```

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

Use the Run and Debug view. Each configuration builds first and the backend
config starts Docker Desktop if needed, then PostgreSQL with a health check.

| Configuration | Starts |
|---|---|
| `Backend (API)` | PostgreSQL, then API on `localhost:5555` |
| `Web (Blazor WASM)` | Web client on `localhost:5123` |
| `Desktop (MAUI Windows)` | MAUI desktop app against `localhost:5555` |
| `Web + Backend` | Backend and web client together |
| `Desktop + Backend` | Backend and MAUI desktop app together |

The web configuration starts and stops its own dev server. The backend
configuration starts Docker Desktop when the daemon is not running.

## Logs and stop

```bash
docker compose -f Backend/docker-compose.yml logs -f api
docker compose -f Backend/docker-compose.yml down
```

Add `-v` to `down` only when you intend to delete the database volume.

## Kubernetes

Canonical chart: `Backend/tutorpupilV2`. See `docs/deployment.md`.

## Before finishing

1. API responds on `localhost:5001`.
2. Swagger loads.
3. Migrations are applied.
4. Compose logs show no startup errors.
