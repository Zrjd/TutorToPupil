---
description: Rules for the application layer of TutorPupil.
globs: ["Backend/src/TutorPupil.Application/**"]
last_verified: 2026-11-22
---

# TutorPupil.Application

Owns contracts and validation. No HTTP, no EF Core, no database code.

## Layout

- `DTO/` - response records.
- `Requests/` - inbound request records.
- `Validators/` - FluentValidation rules for request records.
- `Services/` - service interfaces implemented by Infrastructure.

## Rules

- One record per request or response contract.
- Validators use FluentValidation and live next to the contracts they validate.
- Interfaces expose DTOs, never entities.
- Async methods return `Task<T>` and end with `Async`.
- No `Microsoft.EntityFrameworkCore` or ASP.NET Core references.

## Correct / wrong

```csharp
// Correct
public record CreateTutorRequest(string Name, string Subject, decimal HourlyRate);

// Wrong: persistence type in a public contract
public class CreateTutorRequest { public TutorEntity Tutor { get; set; } }
```

## Before finishing

1. New contract has a validator when it carries user input.
2. `dotnet test Backend/tests/TutorPupil.Application.Tests/TutorPupil.Application.Tests.csproj` passes.
3. No infrastructure or HTTP dependencies added.
