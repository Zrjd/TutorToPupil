---
description: Recipe for adding and applying an EF Core migration.
globs: ["Backend/src/TutorPupil.Infrastructure/**"]
last_verified: 2026-11-22
---

# Add a migration

## Steps

1. Change the entity in `Infrastructure/Entities/`.
2. Update relationships or indexes in `Infrastructure/Data/AppDbContext.cs`.
3. Generate the migration from the repository root:

```bash
dotnet ef migrations add <Name> \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

4. Inspect the generated files in `Infrastructure/Migrations/`:
   - `Up` contains the intended change,
   - `Down` restores the previous schema,
   - no unrelated tables were touched.
5. Apply it:

```bash
dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

6. Add or update a repository test in `Backend/tests/TutorPupil.Infrastructure.Tests`.

## Rules

- Never edit an applied migration.
- Never delete a migration that has been applied outside local development.
- One logical schema change per migration.
- Destructive changes need an explicit data migration plan.

## Before finishing

1. Migration generated and reviewed.
2. `dotnet test Backend/TutorPupilBackend.slnx` passes.
3. Database update succeeds against a local PostgreSQL.
4. No manual SQL left outside the migration.
