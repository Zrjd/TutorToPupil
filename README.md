# TutorPupil

TutorPupil is a learning platform for tutors and pupils: lessons, groups,
exercises, assignments, and a vocabulary dictionary. The repository contains the
ASP.NET Core backend, a Blazor web client, and a .NET MAUI mobile client.

## Repository layout

```
Backend/     ASP.NET Core API, application layer, infrastructure, tests
frontend/    Shared client libraries, Blazor web client, MAUI mobile client, client tests
docs/        Architecture, conventions, deployment, tasks, plans
```

## Common commands

Run from the repository root.

```bash
dotnet build Backend/TutorPupilBackend.slnx
dotnet test Backend/TutorPupilBackend.slnx
dotnet run --project Backend/src/TutorPupil.Api
docker compose -f Backend/docker-compose.yml up --build
```

Add and apply migrations:

```bash
dotnet ef migrations add <Name> \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api

dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

## Dictionaries

The dictionary supports English-Russian (`en` -> `ru`) and Russian-English
(`ru` -> `en`) directions. Words can have multiple accepted translation
variants. Tutors can keep a personal dictionary and search shared ready-made
dictionaries.

Ready-made dictionaries are imported from FreeDict with the
`import-dictionaries` CLI command. Step-by-step instructions are in
[docs/tasks/import-dictionaries.md](docs/tasks/import-dictionaries.md).

```bash
dotnet run --project Backend/src/TutorPupil.Api -- import-dictionaries \
  --eng-rus <path to eng-rus.tei> \
  --rus-eng <path to rus-eng.tei>
```

## Licenses and attribution

Shared dictionaries are generated from FreeDict+WikDict:

- FreeDict+WikDict `en-ru`, edition 2026.12.07 (64 670 headwords)
- FreeDict+WikDict `ru-en`, edition 2026.12.07 (42 779 headwords)

Copyright (C) 2002-2026 Wiktionary contributors.
Copyright (C) 2014-2026 Karl Bartel (WikDict).

The dictionaries are licensed under the
[Creative Commons Attribution-ShareAlike 4.0 International License (CC BY-SA 4.0)](https://creativecommons.org/licenses/by-sa/4.0/).
Derived dictionary data must keep the same license and attribution.

The same license notice is shown on the **About** page in the web and mobile
clients.
