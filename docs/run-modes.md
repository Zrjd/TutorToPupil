---
description: Local run and debug modes for backend, web dev server, browser, and MAUI.
globs: [".vscode/**", "frontend/**", "Backend/**"]
last_verified: 2026-12-17
---

# Local Run Modes

How to run and debug TutorPupil layers locally with VS Code or the CLI.

## Ports and services

| Service | Address | Notes |
|---|---|---|
| Backend API | `http://localhost:5055` | Development profile |
| Web dev server | `http://localhost:5123` | Blazor WebAssembly client |
| PostgreSQL | `localhost:5433` | Docker Compose service `db` |
| Mailpit SMTP | `localhost:1025` | Docker Compose service `mailpit` |
| Mailpit web UI | `http://localhost:8025` | Read password reset emails |
| Blazor debug proxy | `5312-5314` on `127.0.0.1` | Internal, full WASM debug only |

Web client API URL comes from `frontend/web/TutorPupil.Web.Client/wwwroot/appsettings.Development.json` (`ApiBaseUrl = http://localhost:5055`). The dev server must run with `ASPNETCORE_ENVIRONMENT=Development`.

## Mode 1: Backend only

VS Code profile: `Backend (API)`.

1. The `prepare-backend` task starts Docker Desktop when needed, starts PostgreSQL with a health check, starts Mailpit, and builds the API.
2. The API starts on `http://localhost:5055` and uses Mailpit at `localhost:1025`.
3. Swagger opens automatically: `http://localhost:5055/` in Development.
4. Password reset emails are available at `http://localhost:8025`.

CLI equivalent (from the repository root):

```bash
docker compose -f Backend/docker-compose.yml up -d --wait db
docker compose -f Backend/docker-compose.yml up -d mailpit
dotnet run --project Backend/src/TutorPupil.Api --launch-profile http
```

## Mode 2: Web layers in separate windows

Recommended for layer-by-layer debugging. Start each profile in its own VS Code window, in this order:

1. `Backend (API)` — API and C# breakpoints on `localhost:5055`.
2. `DevServer (Web)` — `dotnet run --no-build --launch-profile http` from the client project, debugger attached to the dev server process on `localhost:5123`.
3. `Web (Browser)` — Chrome browser debug against `http://localhost:5123`. JavaScript, network, and console only; no C# breakpoints in WebAssembly.

Why split: the `blazorwasm` adapter starts BrowserDebugHost, which connects to Chrome through `localhost`. On Windows `localhost` resolves to `::1`, while Chrome listens only on `127.0.0.1`. The failed connection appears as:

```text
Unable to launch browser: "Unable to attach to browser"
```

The split profiles avoid that proxy. Keep `DevServer (Web)` running before starting `Web (Browser)`. `Web (Browser)` waits up to 90 seconds for port `5123` before launching Chrome.

Before starting the dev server, stop the Docker web container if it runs: `docker stop tutorpupil_web`. It publishes host port `5123`.

CLI equivalent for the dev server:

```bash
dotnet run --project frontend/web/TutorPupil.Web.Client/TutorPupil.Web.Client.csproj --launch-profile http
```

## Mode 3: Full Blazor WASM debug (single window)

VS Code profiles: compound `Web (Blazor WASM, full)` or `Web + Backend`.

`Web (Blazor WASM, full)` is a compound of `DevServer (Web)` and `Web (Browser)`. It builds and starts the dev server, waits for port `5123`, then launches Chrome with the debugger. JavaScript, network, console, and backend C# breakpoints work. C# breakpoints in WebAssembly are not available in this mode because the `blazorwasm` BrowserDebugHost proxy is bypassed.

Do not use the old `"type": "blazorwasm"` configuration on Windows: it fails with `Unable to attach to browser`.

The dialog `.NET Application Server is already running` can come from an earlier Blazor debug session that left a dev server running. Stop the previous debug session, or stop the process listening on `5123` before starting again.

Do not run `Web (Blazor WASM, full)` in the same workspace while `DevServer (Web)` is already serving port `5123`. This compound starts only the web client; use `Web + Backend` or start `Backend (API)` separately when testing password reset emails.

## Mode 4: MAUI clients

VS Code profiles:

| Configuration | Starts |
|---|---|
| `Desktop (MAUI Windows)` | MAUI Windows app against `localhost:5055` |
| `Android (MAUI)` | MAUI Android app against the emulator host API |
| `Desktop + Backend` | Backend and MAUI Windows app together |
| `Android + Backend` | Backend and MAUI Android app together |

Run `Backend (API)` first when using a MAUI profile alone. Android emulator reaches the host API at `http://10.0.2.2:5055`; Windows desktop uses `http://localhost:5055`.

## Password reset emails

In Development the API sends password reset emails to Mailpit at `localhost:1025` without SSL or authentication. Open `http://localhost:8025` to read them. `Backend (API)` and `Web + Backend` start Mailpit through the `mailpit-up` task. The API never returns the reset link in the response.

## Quick verification

```bash
curl http://localhost:5123/
curl http://localhost:5055/swagger/v1/swagger.json
```

Show listeners:

```powershell
Get-NetTCPConnection -State Listen -LocalPort 5123,5055 -ErrorAction SilentlyContinue |
    Select-Object LocalPort, OwningProcess
```

## Troubleshooting

- `Unable to launch browser: "Unable to attach to browser"` — `blazorwasm` BrowserDebugHost resolves `localhost` to `::1` while Chrome listens on `127.0.0.1`; use `Web (Blazor WASM, full)` compound or Mode 2 split profiles.
- `.NET Application Server is already running` — stale Blazor debug session; stop it or free port `5123`.
- Web app calls fail or hit port `5123` instead of `5055` — verify the dev server runs with `ASPNETCORE_ENVIRONMENT=Development`; otherwise `appsettings.Development.json` is not loaded and `ApiBaseUrl` falls back to the page origin.
- Browser CORS errors — Development config allows `http://localhost:5123`; see `Cors:AllowedOrigins` in `Backend/src/TutorPupil.Api/appsettings.Development.json`.
- Port already in use — check listeners with the command above and stop only the conflicting process; do not kill the backend when restarting the web dev server.
- Password reset email not arriving — verify Mailpit is running (`http://localhost:8025`) and the API was started in Development; check the admin password reset journal for `Failed` status.
- Mailpit UI unavailable — start the container with `docker compose -f Backend/docker-compose.yml up -d mailpit`.
