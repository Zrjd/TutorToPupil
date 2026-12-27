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
AuthController.Register -> IAccountService -> UserManager<UserEntity>
                                          -> UserProfileRepository (Tutor/Pupil profile)
AuthController.Login    -> SignInManager   -> JWT (role, uid, securityStamp)
API request             -> JwtBearer       -> securityStamp check -> [Authorize]
```

Public registration allows only `Tutor` and `Pupil`. Registration creates and
links the matching `TutorEntity` or `PupilEntity` in one transaction. `Admin` is
created only by the idempotent startup bootstrap from `Admin__Email`,
`Admin__Password`, `Admin__FullName`.

JWT claims: `role` for authorization, `uid` for the account id, and
`securityStamp`. A successful password reset changes the Identity security
stamp, so older JWTs are rejected on the next request. Endpoints that need the
current account read `uid`; auth endpoints that read the current role and linked
profiles call `GET /api/auth/me`.

## Tutoring network flow

- Profiles and catalog: tutor profile stores name, `Bio`, fixed CEFR levels and
  `IsAvailable`; catalog exposes only available tutors with at least one level.
- Invitations: shared invites are reusable until revoked; personal invites are
  consumed on the first request. Both are resolved to a tutor card and open a
  request form; they never enroll a pupil directly.
- Requests and links: a pupil request selects one of the tutor's levels and
  creates/reuses the direct conversation in the same transaction. Accepting
  activates a `TutorStudentLinkEntity`; declining keeps the request usable in
  chat. One open request per tutor-pupil pair is enforced by a filtered unique
  index.
- Active pupils can be added to groups and receive individual assignments.
  Ending tuition deactivates the link, removes group membership for that tutor
  and posts the reason into the personal chat. Individual assignments remain
  hidden unless the tutor-pupil link is active; public exercises are unaffected.
- Password recovery uses Identity reset tokens, a single-use 1-hour link sent by
  SMTP, a metadata-only journal for admins, and rate limiting by IP and
  normalized email. Development returns the one-time link in the response; it is
  never persisted.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/TutorProfileControllers.cs`
- `Backend/src/TutorPupil.Api/Controllers/TutorInvitesControllers.cs`
- `Backend/src/TutorPupil.Api/Controllers/StudentRequestsController.cs`
- `Backend/src/TutorPupil.Api/Controllers/PasswordResetControllers.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/AppDbContext.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/TutorProfileRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/TutorInviteRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/StudentRequestRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/PasswordResetRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/DirectConversationFactory.cs`
- `frontend/shared/TutorPupil.Client.Services/TutoringNetworkServices.cs`
- `frontend/web/TutorPupil.Web.Client/Pages/`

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

## Public exercise flow

```
ExercisesController (role Tutor)
  -> POST /api/exercises/{id}/publish|unpublish
  -> IExerciseService.PublishAsync|UnpublishAsync
  -> ExerciseRepository (owner only; archive clears IsPublic)

PublicExercisesController (roles Tutor, Pupil)
  -> GET /api/public/exercises[?type=&query=]
  -> GET /api/public/exercises/{id}
  -> IExerciseService.GetPublicAsync|GetPublicDetailAsync

PupilAssignmentsController (role Pupil)
  -> POST /api/pupil/assignments/public/{exerciseId}
  -> IPupilExerciseService.TakePublicAsync
  -> AssignmentEntity(IsSelfAssigned = true, TutorId = exercise owner)
```

Public exercises are visible only to authenticated `Tutor` and `Pupil`
accounts. A foreign tutor may assign a public non-archived exercise to their
active pupil; editing and archiving stay with the author. A pupil without a
tutor takes a public exercise once: repeated calls return the same
`IsSelfAssigned` assignment, which stays visible after unpublishing. Model is
reference-based: author edits apply to every issued assignment. Private and
archived exercises return 404 from the public catalog.

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/PublicExercisesController.cs`
- `Backend/src/TutorPupil.Application/DTO/TakePublicAssignmentDto.cs`
- `Backend/src/TutorPupil.Infrastructure/Entities/ExerciseEntity.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/ExerciseRepository.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/TutorAssignmentRepository.cs`
- `frontend/web/TutorPupil.Web.Client/Pages/PublicExercises.razor`
- `frontend/mobile/TutorPupil.Maui/ViewModels/PublicExercisesViewModel.cs`

Relevant files:

- `Backend/src/TutorPupil.Api/Controllers/ExercisesController.cs`
- `Backend/src/TutorPupil.Application/Services/IExerciseService.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/ExerciseRepository.cs`
- `Backend/src/TutorPupil.Application/Validators/Create*ExerciseRequestValidator.cs`

## Tutor exercise test flow

```
ExercisesController (role Tutor)
  -> POST /api/exercises/{id}/test/vocabulary|gap-fill|sentence-build
  -> IExerciseService.TestVocabularyAsync|TestGapFillAsync|TestSentenceBuildAsync
  -> ExerciseRepository -> ExerciseAnswerGrader
```

A tutor may test their own exercises and active public exercises of other
tutors. A foreign private exercise returns 404; a mismatched type, duplicate
answer or foreign item id returns 409. The test returns `Score`, `MaxScore` and
`Answers`, and never writes `Assignments` or `Submissions` or locks anything.
Pupil submissions use the same `ExerciseAnswerGrader`.

Relevant files:

- `Backend/src/TutorPupil.Application/Services/ExerciseAnswerGrader.cs`
- `Backend/src/TutorPupil.Application/DTO/ExerciseTestResultDto.cs`
- `Backend/src/TutorPupil.Infrastructure/Data/ExerciseRepository.Testing.cs`
- `frontend/web/TutorPupil.Web.Client/Pages/TestExercise.razor`
- `frontend/mobile/TutorPupil.Maui/ViewModels/TestExerciseViewModel.cs`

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

## Web client UI

The Blazor WASM client uses one visual system, "Тетрадь": warm paper
background, ink typography, a single vermilion accent, hard offset shadows.

| File | Purpose |
|---|---|
| `frontend/web/TutorPupil.Web.Client/wwwroot/css/fonts.css` | `@font-face` rules for self-hosted woff2 subsets |
| `frontend/web/TutorPupil.Web.Client/wwwroot/fonts/` | Literata, Golos Text, JetBrains Mono (latin + cyrillic) |
| `frontend/web/TutorPupil.Web.Client/wwwroot/css/app.css` | design tokens and Bootstrap component overrides |
| `frontend/web/TutorPupil.Web.Client/wwwroot/lib/bootstrap/` | vendored Bootstrap CSS; the grid and utility classes stay in use |
| `frontend/web/TutorPupil.Web.Client/AuthLayout.razor` | two-column shell for `/login` and `/register` |

Rules:

- No external CDN: fonts and Bootstrap are served from `wwwroot`.
- Change colors, spacing, radius, and shadows only through the CSS custom
  properties at the top of `app.css`.
- Pages keep Bootstrap grid classes (`row`, `col-md-*`, `d-flex`). Visual
  classes (`card`, `btn`, `badge`, `alert`, `table`) are restyled in `app.css`.
- Every page has exactly one `<h1>`; section and card headings start at `<h2>`.

## Localization

Supported UI languages are Russian (`ru`) and English (`en`); English is the
fallback. A new language requires a `Strings/<code>.json` catalog and an entry
in `I18n.SupportedLanguages` (shared client), `UiLanguages.Supported` (API),
and a matching backend message catalog entry.

- Shared client: `frontend/shared/TutorPupil.Client.Localization` holds `I18n`,
  embedded `Strings/ru.json` and `Strings/en.json`, and language/culture
  helpers. Web and MAUI use Russian source text or semantic keys such as
  `kitten.unfinished.one` as keys. Web and MAUI date values use
  `I18n.CurrentCulture`.
- Backend API: request culture comes from `Accept-Language` (`ru`/`en`, fallback
  `en`). `ApiText` translates user-facing messages and validator templates from
  Russian source keys using `Resources/ApiText.en.json`; `AuthMessages` uses
  resource files. `LocalizationResultFilter` localizes `ProblemDetails`,
  validation errors, and string results. `ExceptionHandlingMiddleware` parses
  `Accept-Language` itself for unhandled errors.
- Profile language: `UserEntity.PreferredUiLanguage` stores `ru` or `en`.
  Registration and login infer a missing value from request culture;
  `PUT /api/auth/me/language` updates it. `CurrentUserDto` exposes it to clients.
- Web: `WebLocale` initializes from local storage or browser language before
  first render. Authenticated profile language syncs and updates on login.
  `LanguageSwitcher` is available in the main and auth layouts. The shared
  `ApiClient` sends `Accept-Language` from `I18n.CurrentLanguage`.
- MAUI: `LanguageManager` initializes from `Preferences` or device culture.
  Profile language syncs on session restore/login, and changing language
  persists and reloads the Shell. `LanguageManager` uses the `ui.language`
  preference key.

Relevant files:

- `frontend/shared/TutorPupil.Client.Localization/I18n.cs`
- `Backend/src/TutorPupil.Application/Resources/ApiText.cs`
- `Backend/src/TutorPupil.Api/MiddleWare/LocalizationResultFilter.cs`
- `Backend/src/TutorPupil.Api/Controllers/AuthController.cs`
- `frontend/web/TutorPupil.Web.Client/Services/WebLocale.cs`
- `frontend/mobile/TutorPupil.Maui/Services/LanguageManager.cs`

## Unimplemented endpoints

None. Groups and conversations were implemented on 2026-12-02; the flows above
describe the current behavior. `ServiceErrorKind.NotImplemented` stays in the
contract for future stubs, but no repository returns it, so the `_ => 501`
branches in the controllers are unreachable.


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
