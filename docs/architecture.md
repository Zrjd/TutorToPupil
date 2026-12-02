---
description: Architecture, request flows, and golden examples.
globs: ["Backend/src/**", "Backend/tests/**"]
last_verified: 2026-11-22
---

# Architecture

## Layers

```
HTTP request
    |
    v
TutorPupil.Api           controllers, middleware, auth
    |
    v
TutorPupil.Application   requests, validators, DTOs, service interfaces
    |
    v
TutorPupil.Infrastructure repositories, AppDbContext, entities, migrations
    |
    v
PostgreSQL
```

## Lesson flow

```
LessonController
  -> ILessonService
  -> LessonRepository
  -> AppDbContext.Lessons
  -> LessonEntity
```

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/LessonController.cs`
- `Backend/src/TutorPupil.Application/Services/ILessonService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/LessonRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Entities/LessonEntity.cs`

## Auth flow

```
AuthController.Register -> UserManager<UserEntity> -> Identity tables
AuthController.Login    -> SignInManager        -> JWT (role claim)
API request             -> JwtBearer            -> [Authorize]
```

JWT claims: `role` for authorization and `uid` for the account id. Endpoints
that need the current account read `uid`; tokens issued before this claim was
added are rejected by those endpoints.

JWT settings come from the `Jwt` section. `Jwt:Key` and `Jwt:Issuer` are
required at startup; there is no fallback value. Issuer is also used as
audience. `JwtOptions` validates the settings, and `ApiFactory` supplies them
for integration tests. Middleware order is exception handling, Swagger in
Development only, CORS, authentication, authorization, controllers.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/AuthController.cs`
- `Backend/src/TutorPupil.Api/Program.cs`
- `Backend/src/TutorPupil.Infrastructure/Entities/UserEntity.cs`

## Exercise authoring flow

```
ExercisesController (role Tutor)
  -> IExerciseService
  -> ExerciseRepository
  -> AppDbContext.Exercises + per-kind item tables
```

`uid` maps to `Tutors.UserId`. An account without a linked tutor gets 403.

Service methods that can fail for expected reasons return `ServiceResult` or
`ServiceResult<T>` from `Application/Services/ServiceResult.cs`. The controller
maps `NotFound`, `Forbidden`, `Conflict`, and `NotImplemented` to 404, 403, 409,
and 501 with `ProblemDetails`. Unimplemented endpoints return
`ServiceResult.NotImplemented(...)` until the real logic lands.

## Dictionary flow

```
DictionaryController (role Tutor)
  -> IDictionaryService
  -> DictionaryRepository
  -> DictionaryEntries
```

A tutor sees their own entries plus shared entries (`TutorId` is null). Shared
entries are read-only for tutors. Language direction is stored as ISO 639-1
codes on both dictionary entries and exercises. A vocabulary exercise may take
items from manual input or from a dictionary entry; the values are copied into
`VocabularyItems` so later dictionary edits never change an issued exercise.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/DictionaryController.cs`
- `Backend/src/TutorPupil.Application/Services/IDictionaryService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/DictionaryRepository.cs`
- `Backend/src/TutorPupil.Application/Validators/DictionaryEntry*Validator.cs`

## Pupil exercise flow

```
PupilAssignmentsController (role Pupil)
  -> IPupilExerciseService
  -> PupilExerciseRepository
  -> Assignments, Submissions, per-kind answer tables
```

`uid` maps to `Pupils.UserId`. An account without a linked pupil gets 403.
An assignment is visible when it targets the pupil directly or one of their
groups. Attempts are unlimited and append-only. Submitting after `DueAt` is
allowed and reported as `IsLate`. Checked answers are returned to the pupil.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/PupilAssignmentsController.cs`
- `Backend/src/TutorPupil.Application/Services/IPupilExerciseService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/PupilExerciseRepository.cs`

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/ExercisesController.cs`
- `Backend/src/TutorPupil.Application/Services/IExerciseService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/ExerciseRepository.cs`
- `Backend/src/TutorPupil.Application/Validators/Create*ExerciseRequestValidator.cs`

## Teacher group flow

```
GroupsController (role Tutor)
  -> IGroupService
  -> GroupRepository
  -> Groups, GroupMembers
```

`uid` maps to `Tutors.UserId`. An account without a linked tutor gets 403.
Groups and their members are visible to the owning tutor only; a foreign group
is reported as 404.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/GroupsController.cs`
- `Backend/src/TutorPupil.Application/Services/IGroupService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/GroupRepository.cs`
- `Backend/src/TutorPupil.Application/Validators/*GroupRequestValidator.cs`

## Conversation flow

```
ConversationsController (roles Tutor, Pupil)
  -> IConversationService
  -> ConversationRepository
  -> Conversations, ConversationParticipants, Messages
```

`uid` is the `AspNetUsers` id, not a tutor or pupil id. A user sees a
conversation only when they are a participant; a foreign conversation is
reported as 404. Only a tutor creates conversations: a direct one with a pupil,
or the chat of their own group. Creating an existing conversation returns it
with 200. Group chat membership follows group membership at read and send time.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/ConversationsController.cs`
- `Backend/src/TutorPupil.Application/Services/IConversationService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/ConversationRepository.cs`
- `Backend/src/TutorPupil.Application/Validators/*Conversation*Validator.cs` and `SendMessageRequestValidator.cs`

## Unimplemented endpoints (501)

These endpoints are wired, authorized, and validated, but the service layer is a
stub. Each call returns `501 Not Implemented` with `ProblemDetails`. The flows
above describe the intended behavior, not the current one.

| Method | Route | Role |
|---|---|---|
| GET | `/api/groups` | Tutor |
| GET | `/api/groups/{id}` | Tutor |
| POST | `/api/groups` | Tutor |
| PUT | `/api/groups/{id}` | Tutor |
| POST | `/api/groups/{id}/archive` | Tutor |
| POST | `/api/groups/{id}/unarchive` | Tutor |
| POST | `/api/groups/{id}/members` | Tutor |
| DELETE | `/api/groups/{id}/members/{pupilId}` | Tutor |
| GET | `/api/conversations` | Tutor, Pupil |
| GET | `/api/conversations/{id}` | Tutor, Pupil |
| POST | `/api/conversations/direct` | Tutor |
| POST | `/api/conversations/group` | Tutor |
| GET | `/api/conversations/{id}/messages` | Tutor, Pupil |
| POST | `/api/conversations/{id}/messages` | Tutor, Pupil |

Sources: `GroupRepository` and `ConversationRepository` return
`ServiceResult.NotImplemented(...)` unconditionally. The `_ => 501` fallback in
`DictionaryController`, `ExercisesController`, and `PupilAssignmentsController`
is unreachable today; their repositories implement every method.

When a stub is implemented, remove its row here.


## Golden examples

| Task type | Reference |
|---|---|
| REST endpoint | `Backend/src/TutorPupil.Api/Controllers/TutorsController.cs` |
| Request validation | `Backend/src/TutorPupil.Application/Validators/CreateTutorRequestValidator.cs` |
| Service contract | `Backend/src/TutorPupil.Application/Services/ITutorService.cs` |
| Repository | `Backend/src/TutorPupil.Infrastructure/Data/TutorRepository.cs` |
| Migration | `Backend/src/TutorPupil.Infrastructure/Migrations/20261118082700_AddIdentityTables.cs` |
| Deployment | `Backend/tutorpupilV2/` |
| API tests | `Backend/tests/TutorPupil.Api.Tests/TutorsControllerTests.cs` |
| Repository tests | `Backend/tests/TutorPupil.Infrastructure.Tests/TutorRepositoryTests.cs` |

Use these files as the pattern. Do not invent a new structure for a common task.

## Known defects

These are documented, not fixed yet:

- `LessonRepository` and `PupilRepository` have redundant parameterless
  constructors that trigger nullable warnings.
- Several file headers are stale copy-paste text.
- `TutorsController` is role-only: any tutor can list, read, and create tutors.
  Ownership or the admin model is not defined yet.
- CORS falls back to any origin when `Cors:AllowedOrigins` is empty.
- JWT settings are required at startup. The key is no longer committed in
  `Backend/tutorpupilV2/values.yaml`; provide it via environment or secrets.
- Groups and conversations return 501; see "Unimplemented endpoints (501)".
