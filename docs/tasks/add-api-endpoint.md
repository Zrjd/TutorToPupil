---
description: Recipe for adding a new REST endpoint.
globs: ["Backend/src/TutorPupil.Api/**", "Backend/src/TutorPupil.Application/**", "Backend/src/TutorPupil.Infrastructure/**"]
last_verified: 2026-11-22
---

# Add an API endpoint

Golden example: `TutorsController` with `ITutorService` and `TutorRepository`.

## Steps

1. Add the request record in `Application/Requests/<Action><Resource>Request.cs`.
2. Add or reuse the response DTO in `Application/DTO/`.
3. Add a validator in `Application/Validators/`.
4. Add the method to the service interface in `Application/Services/`.
5. Implement it in the matching repository in `Infrastructure/Data/`.
6. Register the service in `Program.cs` if it is new.
7. Add the action to the controller:
   - `[Authorize]` unless the endpoint is public,
   - `[ProducesResponseType]` for success and expected errors,
   - call one service method and map the result.
8. Add tests:
   - validator test in `Application.Tests`,
   - repository test in `Infrastructure.Tests`,
   - endpoint test in `Api.Tests`.

## Example shape

```csharp
[HttpPost]
[ProducesResponseType(typeof(TutorDto), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
public async Task<IActionResult> Create([FromBody] CreateTutorRequest request)
{
    var created = await _tutorService.CreateAsync(request.Name, request.Subject, request.HourlyRate);
    return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
}
```

## Do not

- Query `AppDbContext` from a controller.
- Return an entity.
- Put validation rules in the controller.
- Add a new endpoint without an authorization decision.

## Before finishing

1. `dotnet build Backend/TutorPupilBackend.slnx` passes.
2. `dotnet test Backend/TutorPupilBackend.slnx` passes.
3. Swagger shows the endpoint and its status codes.
4. Authorization is explicit.
