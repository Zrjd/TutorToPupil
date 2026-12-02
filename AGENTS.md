---
description: Repository map for AI agents. Start here.
globs: ["**/*"]
last_verified: 2026-11-22
---

# TutorPupil backend

ASP.NET Core 10 API for tutors, pupils, and lessons. PostgreSQL via EF Core.
No frontend in this repository.

## Project map

```
Backend/
  src/TutorPupil.Api/             HTTP controllers, middleware, startup
  src/TutorPupil.Application/     DTOs, service interfaces, requests, validators
  src/TutorPupil.Infrastructure/  EF Core context, entities, repositories, migrations
  tests/                          xUnit tests: one project per layer
  tutorpupilV2/                   canonical Helm chart
  docker-compose.yml              local PostgreSQL + API
  Dockerfile                      API image
  Dockerfile.migrations           EF migration image
docs/
  architecture.md                 layers, flows, golden examples
  conventions.md                  single source of truth for rules
  deployment.md                   Docker, Helm, migrations
  tasks/                          step-by-step recipes
  archive/                        historical chart, not for active use
  plans/                          implementation plans
```

## Entry points

| Concern | Location |
|---|---|
| HTTP endpoints | `Backend/src/TutorPupil.Api/Controllers/` |
| Auth and JWT | `Backend/src/TutorPupil.Api/Controllers/AuthController.cs`, `Program.cs` |
| Validation | `Backend/src/TutorPupil.Application/Validators/` |
| Business contracts | `Backend/src/TutorPupil.Application/Services/` |
| Data access | `Backend/src/TutorPupil.Infrastructure/Data/` |
| Schema | `Backend/src/TutorPupil.Infrastructure/Entities/` |
| Migrations | `Backend/src/TutorPupil.Infrastructure/Migrations/` |

## Common commands

Run from the repository root.

```bash
dotnet build Backend/TutorPupilBackend.slnx
dotnet test Backend/TutorPupilBackend.slnx
dotnet run --project Backend/src/TutorPupil.Api
docker compose -f Backend/docker-compose.yml up --build
```

Add a migration:

```bash
dotnet ef migrations add <Name> \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

Apply migrations:

```bash
dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

## Instructions by area

- Backend-wide rules: `Backend/AGENTS.md`
- API layer: `Backend/src/TutorPupil.Api/AGENTS.md`
- Application layer: `Backend/src/TutorPupil.Application/AGENTS.md`
- Infrastructure layer: `Backend/src/TutorPupil.Infrastructure/AGENTS.md`
- Conventions: `docs/conventions.md`
- Architecture and examples: `docs/architecture.md`
- Deployment: `docs/deployment.md`
- Recipes: `docs/tasks/`

## Forbidden

- Business logic in controllers.
- Secrets in `appsettings*.json`, `values.yaml`, or `docker-compose.yml`.
- Empty `catch` blocks or swallowed exceptions.
- Editing generated folders: `bin/`, `obj/`.
- Using the archived chart in `docs/archive/` for new deployments.
- Adding a second source of truth for rules. Link to `docs/conventions.md`.

## Before finishing

1. `dotnet build Backend/TutorPupilBackend.slnx` passes.
2. `dotnet test Backend/TutorPupilBackend.slnx` passes.
3. No secrets added to tracked files.
4. Migration added and reviewed if an entity changed.
5. Documentation updated if a command, path, or convention changed.
