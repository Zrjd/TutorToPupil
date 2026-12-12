---
description: Single source of truth for engineering conventions.
globs: ["Backend/**", "docs/**"]
last_verified: 2026-11-22
---

# Conventions

This file is the canonical place for rules. Other instruction files link here
instead of copying rules.

## Layers

Dependencies point inward:

```
Api -> Application
Api -> Infrastructure -> Application
```

- `Api` handles HTTP concerns only.
- `Application` holds DTOs, requests, validators, and service interfaces.
- `Infrastructure` holds EF Core, entities, repositories, migrations.

## Naming

- Controllers: `<Resource>Controller`.
- Service interfaces: `I<Resource>Service`.
- Repositories: `<Resource>Repository`.
- Request/response contracts: `<Action><Resource>Request` and `<Resource>Dto`.
- Async methods: suffix `Async`.
- Test classes: `<TypeUnderTest>Tests`.

## Validation

- User input is validated with FluentValidation in `Application/Validators`.
- Controllers do not repeat validation checks.

```csharp
// Correct
RuleFor(x => x.HourlyRate).GreaterThan(0);

// Wrong: manual checks in the controller
if (request.HourlyRate <= 0) return BadRequest();
```

## Errors

- Use `ProblemDetails` for expected HTTP errors.
- Unhandled exceptions are converted to a safe 500 response by
  `ExceptionHandlingMiddleware`. Never include stack traces or internal
  messages in the response.
- Never swallow exceptions.

```csharp
// Correct
_logger.LogError(ex, "Unhandled error");
return StatusCodes.Status500InternalServerError;

// Wrong
catch (Exception) { }
```

## Data access

- Repositories return DTOs, not entities.
- Read-only queries use `AsNoTracking()`.
- Schema changes always get a migration.
- Generated migrations are never edited by hand.

## Configuration and secrets

- Tracked configuration holds non-secret defaults only.
- Real secrets come from environment variables, user-secrets, or Kubernetes
  Secrets.
- Do not print secret values in logs, tests, or chat.

## Tests

| Layer | Project | Scope |
|---|---|---|
| Application | `tests/TutorPupil.Application.Tests` | validators, contracts |
| Infrastructure | `tests/TutorPupil.Infrastructure.Tests` | repositories, EF model |
| API | `tests/TutorPupil.Api.Tests` | endpoints, auth, middleware |

Tests use EF Core InMemory. PostgreSQL integration tests are optional and need
Docker.

## Frontend theming

- Theme palettes live in `frontend/mobile/TutorPupil.Maui/Resources/Themes/`:
  four colour dictionaries (tutor/pupil × light/dark) and two mood style sets.
- Use `{DynamicResource Key}`, never `{StaticResource Key}`, for colours in
  views and styles.
- Never hardcode colour literals in pages; add a semantic key to all four
  palettes instead.
- Switch themes only through `ThemeManager`; it persists the choice and swaps
  the dictionaries so every page updates.
- The signed-in role picks the default mood after login. A manual choice in
  the profile overrides it.

## Forbidden

- Business logic in controllers.
- EF Core or ASP.NET Core references in `Application`.
- Returning EF entities from HTTP actions.
- Secrets in tracked configuration files.
- Editing `bin/`, `obj/`, or generated migrations.
- A second Helm chart outside `Backend/tutorpupilV2`.
- Copying this rule set into other files instead of linking here.

## Before finishing

1. `dotnet build Backend/TutorPupilBackend.slnx` passes.
2. `dotnet test Backend/TutorPupilBackend.slnx` passes.
3. No secrets or generated artifacts are staged.
4. Migration added when an entity changed.
5. `last_verified` updated in every instruction file you changed.
