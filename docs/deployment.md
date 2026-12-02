---
description: Local and cluster deployment for the TutorPupil backend.
globs: ["Backend/Dockerfile*", "Backend/docker-compose.yml", "Backend/tutorpupilV2/**"]
last_verified: 2026-11-22
---

# Deployment

## Local Docker Compose

Run from the repository root:

```bash
docker compose -f Backend/docker-compose.yml up --build
```

- API: `http://localhost:5001`
- Swagger: `http://localhost:5001/swagger`
- PostgreSQL: `localhost:5433`
- Database name: `tutor_pupil_db`

The compose file passes the connection string and JWT settings through
environment variables. Do not add real production secrets to this file.

## Migrations

Apply migrations with the local EF tool while the database container is running:

```bash
dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

Alternative: build and run the migration image.

```bash
docker build -f Backend/Dockerfile.migrations -t tutorpupil-migrations Backend
```

`Dockerfile.migrations` installs `dotnet-ef` and runs `dotnet ef database update`
with the Infrastructure project. It needs the same `ConnectionStrings__DefaultConnection`
environment variable as the API.

## Helm

Canonical chart: `Backend/tutorpupilV2`.

```bash
helm upgrade --install tutorpupil Backend/tutorpupilV2 \
  --namespace tutorpupil --create-namespace
```

The chart deploys:

- `tutorpupil-db`: PostgreSQL with a persistent volume.
- `tutorpupil-api`: the API image.
- Secrets for database credentials and JWT.

The chart does not run migrations. Apply them before or after rollout with the
command above.

Build images before installing:

```bash
docker build -f Backend/Dockerfile -t tutorpupil-api:latest Backend
```

The archived chart in `docs/archive/tutorpupil-chart-v1/` is historical only.
Do not use it for new deployments.

## Tests

```bash
dotnet test Backend/TutorPupilBackend.slnx
```

Tests use EF Core InMemory and do not require Docker. See
`docs/tasks/run-tests.md`.
