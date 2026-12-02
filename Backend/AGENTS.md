---
description: Backend-wide rules for the TutorPupil ASP.NET Core solution.
globs: ["Backend/**"]
last_verified: 2026-11-22
---

# Backend

Three projects with a one-way dependency chain:

```
TutorPupil.Api -> TutorPupil.Application
TutorPupil.Api -> TutorPupil.Infrastructure -> TutorPupil.Application
```

- `Api` owns HTTP: controllers, middleware, DI, startup.
- `Application` owns contracts: DTOs, request records, validators, service interfaces.
- `Infrastructure` owns persistence: `AppDbContext`, entities, repositories, migrations.

## Where code goes

| Change | Target |
|---|---|
| New endpoint | `Api/Controllers` + `Application/Requests` + `Application/Services` + `Infrastructure/Data` |
| Validation rule | `Application/Validators` |
| Entity or relationship | `Infrastructure/Entities`, `Infrastructure/Data/AppDbContext.cs` |
| Schema change | `Infrastructure/Migrations` |
| Cross-cutting HTTP behavior | `Api/MiddleWare` or `Program.cs` |

Follow `docs/tasks/add-api-endpoint.md` for the full sequence.
Use `TutorsController` as the golden example.

## Local rules

- Async all the way for I/O. Suffix async methods with `Async`.
- Return DTOs, never EF entities, from controllers.
- Keep public HTTP contracts as records in `Application/Requests` and `Application/DTO`.
- Tests: add or update the matching project under `Backend/tests/`.

Layer-specific details live in each `AGENTS.md` under `Backend/src/`.
Global conventions live in `docs/conventions.md`.

## Before finishing

1. `dotnet build Backend/TutorPupilBackend.slnx` passes.
2. `dotnet test Backend/TutorPupilBackend.slnx` passes.
3. New behavior has a test in the layer that owns it.
4. No entity is returned directly from an API action.
