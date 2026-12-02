---
description: Recipe for building and running the test suite.
globs: ["Backend/tests/**", "Backend/TutorPupilBackend.slnx"]
last_verified: 2026-11-22
---

# Run tests

## Commands

From the repository root:

```bash
dotnet build Backend/TutorPupilBackend.slnx
dotnet test Backend/TutorPupilBackend.slnx
```

One layer:

```bash
dotnet test Backend/tests/TutorPupil.Application.Tests/TutorPupil.Application.Tests.csproj
dotnet test Backend/tests/TutorPupil.Infrastructure.Tests/TutorPupil.Infrastructure.Tests.csproj
dotnet test Backend/tests/TutorPupil.Api.Tests/TutorPupil.Api.Tests.csproj
```

One test:

```bash
dotnet test Backend/TutorPupilBackend.slnx --filter FullyQualifiedName~TutorsControllerTests
```

## Layout

| Project | Tests |
|---|---|
| `TutorPupil.Application.Tests` | FluentValidation rules |
| `TutorPupil.Infrastructure.Tests` | repositories and EF model |
| `TutorPupil.Api.Tests` | endpoints, auth, middleware |

API tests use `WebApplicationFactory<Program>` with an EF Core InMemory database.
Infrastructure tests also use InMemory. Docker is not required.

## Adding a test

- Put the test in the project for the layer whose behavior changed.
- Name the class `<TypeUnderTest>Tests`.
- Assert observable behavior, not private methods.
- Do not call external services.

## Before finishing

1. Full suite passes.
2. New behavior is covered by at least one test.
3. No test depends on execution order or shared mutable state.
