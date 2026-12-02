---
description: Rules for the persistence layer of TutorPupil.
globs: ["Backend/src/TutorPupil.Infrastructure/**"]
last_verified: 2026-11-22
---

# TutorPupil.Infrastructure

Owns EF Core, entities, repositories, and migrations. PostgreSQL is the only
supported provider.

## Layout

- `Data/AppDbContext.cs` - DbSets and relationships.
- `Data/*Repository.cs` - implementations of `Application/Services` interfaces.
- `Entities/` - persistence models.
- `Migrations/` - generated, never edit by hand.

## Rules

- Register a new `DbSet` in `AppDbContext` and configure relationships there.
- Repositories map entities to DTOs before returning.
- Use `AsNoTracking()` for read-only queries.
- Every schema change gets a migration and a repository test.
- Do not edit generated migration files. Add a new migration instead.
- Connection strings come from configuration, never hardcoded in code.

## Correct / wrong

```csharp
// Correct: project straight to a DTO
return await _db.Tutors
    .Select(t => new TutorDto(t.Id, t.Name, t.Subject, t.HourlyRate))
    .ToListAsync();

// Wrong: return the entity
return await _db.Tutors.ToListAsync();
```

## Before finishing

1. Migration generated and inspected.
2. `dotnet test Backend/tests/TutorPupil.Infrastructure.Tests/TutorPupil.Infrastructure.Tests.csproj` passes.
3. `AppDbContext` relationships match the migration.
4. No connection string or password added to source.
