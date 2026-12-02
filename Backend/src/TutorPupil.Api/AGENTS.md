---
description: Rules for the HTTP layer of TutorPupil.
globs: ["Backend/src/TutorPupil.Api/**"]
last_verified: 2026-11-22
---

# TutorPupil.Api

Owns HTTP only. Controllers translate requests to service calls and results to
HTTP responses.

## Layout

- `Controllers/` - one controller per resource.
- `MiddleWare/` - cross-cutting request handling.
- `Validators/` - moved to `Application/Validators`. Do not recreate here.
- `Program.cs` - DI, auth, middleware order.
- `appsettings*.json` - non-secret defaults only.

## Rules

- Controller action: validate via FluentValidation, call one service method, map the result.
- Use `[Authorize]` on every non-public endpoint. Public endpoints are auth only.
- Use `ProducesResponseType` on actions with non-trivial results.
- Do not inject `AppDbContext` into controllers.
- Do not put business rules in controllers.
- Middleware order is exception handling, Swagger in Development only, CORS,
  authentication, authorization, controllers.
- JWT settings (`Jwt:Key`, `Jwt:Issuer`) are required; no fallback values.

## Correct / wrong

```csharp
// Correct
var tutor = await _tutorService.GetByIdAsync(id);
return tutor is null ? NotFound() : Ok(tutor);

// Wrong: EF query in a controller
var tutor = await _db.Tutors.FindAsync(id);
```

## Before finishing

1. Endpoint returns the documented status codes.
2. Request validation lives in `Application/Validators`.
3. `dotnet test Backend/tests/TutorPupil.Api.Tests/TutorPupil.Api.Tests.csproj` passes.
4. No secrets added to `appsettings*.json`.
