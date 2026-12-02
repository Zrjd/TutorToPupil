# Groups, Exercises, Assignments, and Chats: Data Model Design

Status: implemented
Last verified: 2026-12-02
Owner: backend
Scope: `Infrastructure` entities, `AppDbContext` configuration, EF migrations.
No controllers, services, or repositories in this change.

Implemented in `20261128131123_InitialCreate`, not in the planned
`20261122074136_AddGroupsExercisesAssignmentsChats`. The planned schema was folded
into the initial migration; later work added
`20261128145527_AddDictionaryEntriesAndExerciseLanguages`. Model shape is
covered by `Backend/tests/TutorPupil.Infrastructure.Tests/SchemaModelTests.cs`.
Check constraints and filtered indexes are enforced by PostgreSQL only; the
InMemory tests build the model but do not run them.

Every table, constraint, filtered index, and delete behavior listed below exists
in the current model. Two extensions go beyond this plan and are documented in
the later migration: `DictionaryEntries` and `Exercises.SourceLanguage` /
`Exercises.TargetLanguage`. Controllers, repositories, and DTOs (listed under
"Later changes") are also implemented now.

## Goal

Extend the schema so the API can later store:

- tutors and pupils linked to identity accounts;
- groups of pupils owned by a tutor;
- typed exercises whose content tables grow per exercise kind;
- exercise assignments to one pupil or a whole group;
- student attempts, per-kind answers, and results;
- direct tutor-pupil chat and group chat.

## Rules agreed with the product owner

1. A tutor creates an exercise; a vocabulary exercise may carry an image for a
   word.
2. Exercise kinds today: vocabulary (word / translation), gap fill, sentence
   build from words with distractors.
3. Each exercise kind has its own entities. A new kind adds new tables and a new
   migration. The assignment and response envelope never changes.
4. A client that meets an unknown exercise kind or an unsupported
   `SchemaVersion` shows "a new exercise kind was received, update the
   application" and sends nothing.
5. An assignment is issued to one pupil or to a whole group. In a group every
   pupil works alone and has their own attempts.
6. Attempts are unlimited. There is no attempt cap in the schema.
7. The application checks answers. The tutor only reads the result and never
   edits it.
8. An exercise can be edited until the first attempt on any of its assignments
   starts. After that the exercise is immutable.
9. A direct conversation is visible to the two participants only. A group
   conversation is visible to the tutor and every group member.
10. Only the tutor may start a conversation in a group.
11. Images may be stored by us or referenced by an external URL. Both are
    supported on the same word.
12. Lessons are online only.

## Decisions

- `Exercises` is a shared header: identity, ownership, `Type`, `SchemaVersion`,
  title, lifecycle. It carries no kind-specific content.
- Content lives in per-kind tables keyed by `ExerciseId`. Answer checking reads
  those tables, never a generic blob of content.
- `Type` and `SchemaVersion` are the client contract. Renaming a `Type` is a
  breaking change, so a rename means a new type.
- `Submissions` is one shared table: attempt number, score, status, timing.
  Answers live in per-kind answer tables keyed by `SubmissionId`.
- `Submissions` rows are append-only. A new attempt is a new row.
- Scores are whole numbers: correct items and total items.
- `Tutors` and `Pupils` gain a nullable `UserId` foreign key to
  `AspNetUsers`. Chat needs an account identity; existing rows stay valid until
  they are linked.
- Chat participants reference `AspNetUsers`, not tutor/pupil rows, so one
  membership table serves both kinds.
- `Lessons` gains a nullable `MeetingUrl` for the online room.
- Read receipts, message editing, message deletion, and chat attachments are
  out of scope for v1.
- `MediaFiles` stores metadata only. Bytes live behind a storage key; the
  serving endpoint is a later change.
- Exercise editing is blocked by `Assignments.IsLocked`. The flag is set by the
  application when the first attempt starts.

## Delivery envelope

The server sends one envelope shape for every kind:

```json
{
  "assignmentId": 42,
  "exerciseType": "Vocabulary",
  "schemaVersion": 1,
  "title": "Animals",
  "items": []
}
```

`items` is kind-specific and is not stored as JSON. The server reads the
per-kind tables and maps them into `items`.

The client switches on `exerciseType`. Unknown value, or a `schemaVersion` it
does not implement, means the update screen and no submission.

The client sends answers in a matching kind-specific shape; the server stores
them in the per-kind answer tables.

## Entities

Int keys, `PascalCase` properties, `..Entity` suffix, one file per entity in
`Backend/src/TutorPupil.Infrastructure/Entities/`.

### Modified

`TutorEntity`

- `UserId int?`, unique, FK `AspNetUsers`, `OnDelete: SetNull`.
- Existing columns unchanged.

`PupilEntity`

- `UserId int?`, unique, FK `AspNetUsers`, `OnDelete: SetNull`.
- Existing columns unchanged.

`LessonEntity`

- `MeetingUrl string?` (max 500).

### Groups

`GroupEntity` -> `Groups`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `TutorId` | int | FK `Tutors`, cascade delete |
| `Name` | string(200) | required |
| `CreatedAt` | timestamptz | UTC |
| `IsArchived` | bool | default false |

Index: `(TutorId, IsArchived)`.

`GroupMemberEntity` -> `GroupMembers`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `GroupId` | int | FK `Groups`, cascade delete |
| `PupilId` | int | FK `Pupils`, cascade delete |
| `JoinedAt` | timestamptz | UTC |

Unique index: `(GroupId, PupilId)`.

### Media

`MediaFileEntity` -> `MediaFiles`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `TutorId` | int | FK `Tutors`, restrict delete |
| `StorageKey` | string(500) | required, relative path or object key |
| `ContentType` | string(100) | required |
| `SizeBytes` | bigint | positive |
| `OriginalFileName` | string(260) | required |
| `CreatedAt` | timestamptz | UTC |

Index: `(TutorId, CreatedAt)`.

### Exercise header

`ExerciseEntity` -> `Exercises`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `TutorId` | int | FK `Tutors`, restrict delete |
| `Type` | string(50) | `"Vocabulary"`, `"GapFill"`, `"SentenceBuild"` today |
| `SchemaVersion` | int | `1` today |
| `Title` | string(200) | required |
| `CreatedAt` | timestamptz | UTC |
| `UpdatedAt` | timestamptz | UTC |
| `IsArchived` | bool | default false |

Index: `(TutorId, Type, IsArchived)`.

### Vocabulary kind

`VocabularyItemEntity` -> `VocabularyItems`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ExerciseId` | int | FK `Exercises`, cascade delete |
| `Order` | int | 1-based |
| `Word` | string(200) | required |
| `Translation` | string(200) | required |
| `ImageMediaFileId` | int? | FK `MediaFiles`, set null |
| `ExternalImageUrl` | string(500) | optional |

Unique index: `(ExerciseId, Order)`.
Check: `ImageMediaFileId IS NULL OR ExternalImageUrl IS NULL` (one source at
most).

### Gap fill kind

`GapFillItemEntity` -> `GapFillItems`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ExerciseId` | int | FK `Exercises`, cascade delete |
| `Order` | int | 1-based |
| `Text` | string(1000) | required, `___` marks a blank |

Unique index: `(ExerciseId, Order)`.

`GapFillBlankEntity` -> `GapFillBlanks`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ItemId` | int | FK `GapFillItems`, cascade delete |
| `Position` | int | 1-based left to right |
| `AcceptedAnswers` | jsonb | array of accepted strings, non-empty |

Unique index: `(ItemId, Position)`.

### Sentence build kind

`SentenceBuildItemEntity` -> `SentenceBuildItems`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ExerciseId` | int | FK `Exercises`, cascade delete |
| `Order` | int | 1-based |
| `Translation` | string(500) | required, the hint |

Unique index: `(ExerciseId, Order)`.

`SentenceBuildWordEntity` -> `SentenceBuildWords`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ItemId` | int | FK `SentenceBuildItems`, cascade delete |
| `Word` | string(100) | required |
| `BankOrder` | int | display order in the word bank |
| `AnswerPosition` | int? | null for a distractor |

Unique index: `(ItemId, BankOrder)`.
Unique filtered index: `(ItemId, AnswerPosition)` where `AnswerPosition IS NOT
NULL`.

### Assignments

`AssignmentEntity` -> `Assignments`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ExerciseId` | int | FK `Exercises`, restrict delete |
| `TutorId` | int | FK `Tutors`, restrict delete |
| `GroupId` | int? | FK `Groups`, cascade delete |
| `PupilId` | int? | FK `Pupils`, cascade delete |
| `AssignedAt` | timestamptz | UTC |
| `DueAt` | timestamptz? | optional |
| `IsLocked` | bool | default false, set on first started attempt |

Check: exactly one of `GroupId`, `PupilId` is not null.
Indexes: `(GroupId, AssignedAt)`, `(PupilId, AssignedAt)`, `(ExerciseId)`.

### Attempts

`SubmissionEntity` -> `Submissions`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `AssignmentId` | int | FK `Assignments`, cascade delete |
| `PupilId` | int | FK `Pupils`, restrict delete |
| `AttemptNumber` | int | from 1, no cap |
| `Score` | int | correct answers |
| `MaxScore` | int | total answers |
| `Status` | string(20) | `"InProgress"`, `"Submitted"` |
| `StartedAt` | timestamptz | UTC |
| `SubmittedAt` | timestamptz? | UTC |

Unique index: `(AssignmentId, PupilId, AttemptNumber)`.
Index: `(PupilId, Status, StartedAt)`.
Check: `Score >= 0 AND Score <= MaxScore`.

`VocabularyAnswerEntity` -> `VocabularyAnswers`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `SubmissionId` | int | FK `Submissions`, cascade delete |
| `ItemId` | int | FK `VocabularyItems`, restrict delete |
| `GivenText` | string(200) | required |
| `IsCorrect` | bool | |

Unique index: `(SubmissionId, ItemId)`.

`GapFillAnswerEntity` -> `GapFillAnswers`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `SubmissionId` | int | FK `Submissions`, cascade delete |
| `BlankId` | int | FK `GapFillBlanks`, restrict delete |
| `GivenText` | string(200) | required |
| `IsCorrect` | bool | |

Unique index: `(SubmissionId, BlankId)`.

`SentenceBuildAnswerEntity` -> `SentenceBuildAnswers`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `SubmissionId` | int | FK `Submissions`, cascade delete |
| `ItemId` | int | FK `SentenceBuildItems`, restrict delete |
| `SelectedWordIds` | jsonb | ordered array of `SentenceBuildWords.Id` |
| `IsCorrect` | bool | |

Unique index: `(SubmissionId, ItemId)`.

### Chats

`ConversationEntity` -> `Conversations`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `Kind` | string(20) | `"Direct"`, `"Group"` |
| `GroupId` | int? | FK `Groups`, cascade delete, set for `Group` |
| `CreatedByUserId` | int | FK `AspNetUsers`, restrict delete |
| `CreatedAt` | timestamptz | UTC |

Check: `Kind = 'Group'` implies `GroupId` is not null; `Kind = 'Direct'` implies
`GroupId` is null.
Unique filtered index: `(GroupId)` where `Kind = 'Group'`, so a group has one
chat.

`ConversationParticipantEntity` -> `ConversationParticipants`

| Column | Type | Notes |
|---|---|---|
| `ConversationId` | int | FK `Conversations`, cascade delete |
| `UserId` | int | FK `AspNetUsers`, cascade delete |
| `JoinedAt` | timestamptz | UTC |

Composite PK: `(ConversationId, UserId)`.

`MessageEntity` -> `Messages`

| Column | Type | Notes |
|---|---|---|
| `Id` | int | PK |
| `ConversationId` | int | FK `Conversations`, cascade delete |
| `SenderUserId` | int | FK `AspNetUsers`, restrict delete |
| `Body` | string(4000) | required |
| `SentAt` | timestamptz | UTC |

Index: `(ConversationId, SentAt)`.

## Invariants

Application code enforces these. The database holds what it can.

1. A group conversation is created only by the group's tutor.
2. A direct conversation has exactly two participants, both linked accounts.
3. A message sender is a participant of the conversation.
4. An exercise update is rejected when any assignment of it has
   `IsLocked = true`.
5. A submission's pupil is the assignment pupil, or a member of the assignment
   group.
6. A submission contains answers only for items of its assignment's exercise,
   and the answer kind matches `Exercises.Type`.
7. `MaxScore` equals the item count of the exercise for the kind.
8. Group membership changes do not alter existing assignments or submissions.
9. Adding an exercise kind means: new `Type` value, new content tables, new
   answer table, new migration. No change to `Assignments`, `Submissions`, or
   the envelope.

## PostgreSQL specifics

- `AcceptedAnswers` and `SelectedWordIds` use `HasColumnType("jsonb")`.
- Timestamps are `timestamp with time zone`.
- Check constraints via `ToTable(t => t.HasCheckConstraint(...))`.
- Filtered indexes use `HasFilter(...)` with quoted identifiers.
- InMemory tests ignore column types and filters; the model must still build.

## Migration plan

One migration: `AddGroupsExercisesAssignmentsChats`.

Order inside it:

1. Add `Tutors.UserId`, unique index, FK.
2. Add `Pupils.UserId`, unique index, FK.
3. Add `Lessons.MeetingUrl`.
4. Create `Groups`, `GroupMembers`.
5. Create `MediaFiles`.
6. Create `Exercises`.
7. Create `VocabularyItems`.
8. Create `GapFillItems`, `GapFillBlanks`.
9. Create `SentenceBuildItems`, `SentenceBuildWords`.
10. Create `Assignments`, `Submissions`.
11. Create `VocabularyAnswers`, `GapFillAnswers`, `SentenceBuildAnswers`.
12. Create `Conversations`, `ConversationParticipants`, `Messages`.

No data backfill. Every new column is nullable or defaulted, so existing rows
survive.

Command:

```bash
dotnet ef migrations add AddGroupsExercisesAssignmentsChats \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

## Later changes, not in this one

- Controllers, services, repositories, DTOs.
- Envelope mapping from per-kind tables.
- File upload and download endpoints.
- Message read receipts and chat attachments.
- Answer checking per kind.
- Real-time chat transport.

## Acceptance

- `dotnet build Backend/TutorPupilBackend.slnx` passes.
- `dotnet test Backend/TutorPupilBackend.slnx` passes.
- Migration generated and reviewed, not hand-edited.
- `AppDbContextModelSnapshot.cs` updated by the tooling only.
- `last_verified` updated in every instruction file changed.
