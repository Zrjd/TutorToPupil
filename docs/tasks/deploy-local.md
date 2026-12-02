---
description: Recipe for running the backend locally with Docker Compose.
globs: ["Backend/docker-compose.yml", "Backend/Dockerfile*"]
last_verified: 2026-11-22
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
