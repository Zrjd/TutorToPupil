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
| Backend API | `http://localhost:5555` | Development profile |
| Web dev server | `http://localhost:5123` | Blazor WebAssembly client |
| PostgreSQL | `localhost:5433` | Docker Compose service `db` |
| Blazor debug proxy | `5312-5314` on `127.0.0.1` | Internal, full WASM debug only |

Web client API URL comes from `frontend/web/TutorPupil.Web.Client/wwwroot/appsettings.Development.json` (`ApiBaseUrl = http://localhost:5555`). The dev server must run with `ASPNETCORE_ENVIRONMENT=Development`.

## Mode 1: Backend only

VS Code profile: `Backend (API)`.

1. The `prepare-backend` task starts Docker Desktop when needed, starts PostgreSQL with a health check, and builds the API.
2. The API starts on `http://localhost:5555`.
3. Swagger opens automatically: `http://localhost:5555/` in Development.

CLI equivalent (from the repository root):

```bash
docker compose -f Backend/docker-compose.yml up -d --wait db
dotnet run --project Backend/src/TutorPupil.Api --launch-profile http
```

## Mode 2: Web layers in separate windows

Recommended for layer-by-layer debugging. Start each profile in its own VS Code window, in this order:

1. `Backend (API)` — API and C# breakpoints on `localhost:5555`.
2. `DevServer (Web)` — `dotnet run --no-build --launch-profile http` from the client project, debugger attached to the dev server process on `localhost:5123`.
3. `Web (Browser)` — Edge browser debug against `http://localhost:5123`. JavaScript, network, and console only; no C# breakpoints in WebAssembly.

Why split: the `blazorwasm` adapter generates a browser debug session with a fixed port (`5313`). On Windows, VS Code's Electron runtime can resolve `localhost` to `::1`, while Edge/Chrome listens only on `127.0.0.1:5313`. The failed connection appears as:

```text
RequestError: connect ECONNREFUSED ::1:5313
```

The split profiles avoid that fixed-port browser session. Keep `DevServer (Web)` running before starting `Web (Browser)`.

CLI equivalent for the dev server:

```bash
dotnet run --project frontend/web/TutorPupil.Web.Client/TutorPupil.Web.Client.csproj --launch-profile http
```

## Mode 3: Full Blazor WASM debug (single window)

VS Code profiles: `Web (Blazor WASM, full)` or compound `Web + Backend`.

This mode starts the dev server and Edge through the `blazorwasm` adapter and supports C# breakpoints in WebAssembly. If browser launch fails with `ECONNREFUSED ::1:5313`, force VS Code to prefer IPv4:

```powershell
[Environment]::SetEnvironmentVariable('NODE_OPTIONS','--dns-result-order=ipv4first','User')
```

Fully restart all VS Code windows after setting the variable. This affects all Node processes for the user.

The dialog `.NET Application Server is already running` means an earlier Blazor debug session left its dev server running. Click Cancel and stop the previous debug session, or stop the process listening on `5123` before starting again.

Do not run `Web (Blazor WASM, full)` in the same workspace while `DevServer (Web)` is already serving port `5123`.

## Mode 4: MAUI clients

VS Code profiles:

| Configuration | Starts |
|---|---|
| `Desktop (MAUI Windows)` | MAUI Windows app against `localhost:5555` |
| `Android (MAUI)` | MAUI Android app against the emulator host API |
| `Desktop + Backend` | Backend and MAUI Windows app together |
| `Android + Backend` | Backend and MAUI Android app together |

Run `Backend (API)` first when using a MAUI profile alone. Android emulator reaches the host API at `http://10.0.2.2:5555`; Windows desktop uses `http://localhost:5555`.

## Quick verification

```bash
curl http://localhost:5123/
curl http://localhost:5555/swagger/v1/swagger.json
```

Show listeners:

```powershell
Get-NetTCPConnection -State Listen -LocalPort 5123,5555 -ErrorAction SilentlyContinue |
    Select-Object LocalPort, OwningProcess
```

## Troubleshooting

- `connect ECONNREFUSED ::1:5313` — use Mode 2 split profiles, or set `NODE_OPTIONS=--dns-result-order=ipv4first` and restart VS Code for Mode 3.
- `.NET Application Server is already running` — stale Blazor debug session; stop it or free port `5123`.
- Web app calls fail or hit port `5123` instead of `5555` — verify the dev server runs with `ASPNETCORE_ENVIRONMENT=Development`; otherwise `appsettings.Development.json` is not loaded and `ApiBaseUrl` falls back to the page origin.
- Browser CORS errors — Development config allows `http://localhost:5123`; see `Cors:AllowedOrigins` in `Backend/src/TutorPupil.Api/appsettings.Development.json`.
- Port already in use — check listeners with the command above and stop only the conflicting process; do not kill the backend when restarting the web dev server.
