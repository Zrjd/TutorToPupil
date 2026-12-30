---
description: Local and cluster deployment for the TutorPupil backend.
globs: ["Backend/Dockerfile*", "Backend/docker-compose.yml", "frontend/Dockerfile", "frontend/nginx.conf", "Backend/tutorpupilV2/**"]
last_verified: 2026-11-22
---

# Deployment

## Local Docker Compose

Run from the repository root:

```bash
docker compose -f Backend/docker-compose.yml up --build
```

- Web: `http://localhost:5123`
- API: `http://localhost:5001`
- Swagger UI: `http://localhost:5001/` (API runs with `ASPNETCORE_ENVIRONMENT=Development`)
- Mailpit SMTP: `localhost:1025`
- Mailpit web UI: `http://localhost:8025`
- PostgreSQL: `localhost:5433`
- Database name: `tutor_pupil_db`

The local Compose stack runs the API in `Development` and sends password
reset emails to Mailpit. Open `http://localhost:8025` to read them.

The `web` service (`frontend/Dockerfile`) builds the Blazor WASM client and
serves it through nginx. Nginx proxies `/api/` to `http://api:8080`, so the
browser uses the web origin and no CORS configuration is needed. The web image
is defined by `frontend/Dockerfile` and `frontend/nginx.conf`.

For LAN testing, open `http://<host-ip>:5123` from another machine and allow
port `5123` through the host firewall. The same-origin proxy also works over LAN.

The compose file passes the connection string and JWT settings through
environment variables. Do not add real production secrets to this file.

## Media storage

Uploaded vocabulary images are stored on disk under `MediaStorage__RootPath`
(default `/app/media`) in a persistent volume.

- Compose mounts the named volume `media_data` at `/app/media`.
- Helm mounts a PersistentVolumeClaim (`api.mediaPersistence`) at `/app/media`
  and switches the API deployment strategy to `Recreate` so the
  `ReadWriteOnce` claim is never mounted by two pods at once.
- Uploaded files are served anonymously by unpredictable `storageKey` at
  `GET /api/mediafiles/{storageKey}` and cached for one year.
- Limits: JPEG, PNG or WebP, maximum 100 KB per image.
- Upload requires an authenticated `Tutor` account linked to a tutor profile;
  another tutor's `imageMediaFileId` is rejected when saving a dictionary entry
  or vocabulary exercise.

Keep the volume backed up if uploaded images must survive cluster rebuilds.

## Environment for password recovery and admin

Password recovery and the first administrator are configured by environment
variables (or Kubernetes Secrets). Never commit real values.

| Variable | Purpose |
|---|---|
| `Smtp__Host`, `Smtp__Port` | SMTP server and port (default 587). |
| `Smtp__UserName`, `Smtp__Password` | SMTP credentials. |
| `Smtp__FromEmail`, `Smtp__FromName` | Sender address and display name. |
| `Smtp__EnableSsl` | Use SSL/TLS (default `true`). |
| `PasswordReset__WebPublicUrl` | Public Web base URL used in reset links. |
| `PasswordReset__TokenLifetimeMinutes` | Reset link lifetime (default 60). |
| `Admin__Email`, `Admin__Password`, `Admin__FullName` | Idempotent bootstrap of the first `Admin` account at API startup. |

The reset journal is available only to accounts with role `Admin` at
`GET /api/admin/password-reset-requests` (`page`, `pageSize`). The API journals
metadata only: email, request time, expiry, delivery status, completion time and
failure code. Tokens and links are never stored or logged.

`POST /api/auth/forgot-password` always sends the reset link by SMTP and never
returns the link in the response. Locally the API sends it to Mailpit; open
`http://localhost:8025` to read the email. Production points `Smtp__Host` to the
hosting SMTP server and never returns the link.

The two schema migrations for this feature are
`AddTutorProfilesInvitesAndStudentRelations` and `AddPasswordResetJournal`.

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
- `tutorpupil-api`: the API image, with a persistent volume for uploaded
  vocabulary images (`api.mediaPersistence`, enabled by default, 1Gi,
  `ReadWriteOnce`).
- Secrets for database credentials, JWT, SMTP password and admin bootstrap.
  Set `api.secrets.smtpPassword`, `api.secrets.adminEmail`,
  `api.secrets.adminPassword`, `api.secrets.adminFullName` through values or an
  external secret management flow; non-secret SMTP settings are passed through
  `api.env` (`Smtp__Host`, `Smtp__Port`, `Smtp__UserName`, `Smtp__FromEmail`,
  `Smtp__FromName`, `Smtp__EnableSsl`, `PasswordReset__WebPublicUrl`).

For production, set `Smtp__Host` to the hosting SMTP server,
`Smtp__EnableSsl=true`, and provide `api.secrets.smtpPassword` together with the
sender and public Web URL settings. Mailpit is local development only and is
not part of the Helm chart.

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
