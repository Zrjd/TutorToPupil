# AI Context Protocol Implementation Plan

Status: completed
Last verified: 2026-11-22
Owner: backend

## Goal

Bring the repository in line with the 13-rule AI context protocol: a small root
map, layered domain instructions, golden examples, task recipes, one source of
truth for conventions, explicit prohibitions, metadata, and a completion
checklist backed by tests.

## Decisions

- Canonical Helm chart: `Backend/tutorpupilV2/`.
- Legacy chart `Backend/tutorpupil-chart/` moves to `docs/archive/`.
- `Backend/output.yaml` is generated and gets deleted.
- Tests: one project per layer (`Api`, `Application`, `Infrastructure`).
- Documentation language: English. Existing code comments stay unchanged.
- Secrets, missing `[Authorize]`, CORS, and Swagger exposure are documented as
  known defects. Their code fixes are out of scope.

## Phase 1. Test infrastructure

- Create `Backend/tests/TutorPupil.Application.Tests`.
- Create `Backend/tests/TutorPupil.Infrastructure.Tests`.
- Create `Backend/tests/TutorPupil.Api.Tests`.
- Add `public partial class Program { }` for `WebApplicationFactory`.
- Move request records to `TutorPupil.Application/Requests`.
- Move FluentValidation validators to `TutorPupil.Application/Validators`.
- Remove the empty `Controllers/CreateTutorRequest.cs`.
- Add the test projects to `Backend/TutorPupilBackend.slnx`.
- Use EF Core InMemory for repository and API tests. PostgreSQL integration
  tests are optional and require Docker.

Acceptance:

```bash
dotnet build Backend/TutorPupilBackend.slnx
dotnet test Backend/TutorPupilBackend.slnx
```

## Phase 2. Cleanup

- Move `Backend/tutorpupil-chart/` to `docs/archive/tutorpupil-chart-v1/`.
- Delete `Backend/output.yaml`.
- Delete the empty `Controllers/CreateTutorRequest.cs`.
- Leave stale headers, duplicate constructors, and `PupilController` placement
  in place. Document them as known defects.

## Phase 3. Root map

Create `AGENTS.md` at the repository root:

- project structure;
- entry points;
- verified common commands;
- links to domain instructions and task recipes;
- `Forbidden` and `Before finishing` sections.

## Phase 4. Domain instructions

Create:

```
Backend/AGENTS.md
Backend/src/TutorPupil.Api/AGENTS.md
Backend/src/TutorPupil.Application/AGENTS.md
Backend/src/TutorPupil.Infrastructure/AGENTS.md
```

Each file has frontmatter with `description`, `globs`, and `last_verified`.

## Phase 5. Architecture and golden examples

Create `docs/architecture.md`:

- lesson flow and auth flow;
- layer map;
- golden examples for endpoint, migration, deployment, and tests;
- known defects.

## Phase 6. Task recipes

Create:

```
docs/tasks/add-api-endpoint.md
docs/tasks/add-migration.md
docs/tasks/deploy-local.md
docs/tasks/run-tests.md
```

## Phase 7. Single source of truth

Create `docs/conventions.md` with:

- layer rules, naming, validation, errors, secrets;
- `Correct` and `Wrong` examples;
- explicit `Forbidden` list;
- reference rule: other files link here instead of copying.

Create `docs/deployment.md` for Docker Compose, Helm, and migrations.

## Phase 8. Verification

- `dotnet build Backend/TutorPupilBackend.slnx`
- `dotnet test Backend/TutorPupilBackend.slnx`
- Acceptance walkthrough: "add an endpoint" path uses only root map, domain
  file, task recipe, and golden example.
- No duplicated rules across instruction files.
- All documented paths exist.

## Out of scope

- Removing secrets from configuration files.
- Adding `[Authorize]` to lesson and pupil endpoints.
- Restricting CORS.
- Disabling Swagger in production.
