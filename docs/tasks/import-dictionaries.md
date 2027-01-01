---
description: Import shared English-Russian and Russian-English dictionaries from FreeDict.
globs: ["Backend/src/TutorPupil.Api/Cli/**", "Backend/src/TutorPupil.Infrastructure/Data/DictionaryImporter.cs"]
last_verified: 2027-01-01
---

# Import ready-made dictionaries

Ready-made dictionaries are stored in `DictionaryEntries` with `TutorId = null`.
They are shared across tutors and shown in the dictionary search with
`scope=shared` or `scope=all`.

The import command reads FreeDict TEI files and performs an idempotent upsert:

- `entry/form/orth` is used as the word.
- `sense/cit[@type="trans"]/quote` values are used as translation variants.
- Duplicate headwords are merged into one entry with deduplicated variants.
- Re-running the command updates changed variants and leaves identical entries
  unchanged.

## Source data

Download the TEI files from <https://freedict.org/downloads/>:

| Direction | Edition  | Headwords |
|-----------|----------|-----------|
| `en` - `ru` | 2026.12.07 | 64 670 |
| `ru` - `en` | 2026.12.07 | 42 779 |

## Steps

1. Apply migrations to the target database:

```bash
dotnet ef database update \
  --project Backend/src/TutorPupil.Infrastructure \
  --startup-project Backend/src/TutorPupil.Api
```

2. Set `ConnectionStrings__DefaultConnection` if the database is not the
   default local one.

3. Run the import from the repository root:

```bash
dotnet run --project Backend/src/TutorPupil.Api -- import-dictionaries \
  --eng-rus <path to freedict-eng-rus-2026.12.07.tei> \
  --rus-eng <path to freedict-rus-eng-2026.12.07.tei>
```

Either `--eng-rus` or `--rus-eng` can be omitted to import only one direction.
The command prints added, updated and unchanged entry counts for each file.

## Notes

- No secrets are required; the connection string comes from configuration or
  environment variables.
- Shared entries are read-only for tutors in the application UI.
- The import runs as a CLI branch in `Program.cs`; it does not start the web
  server.

## Licensing

FreeDict+WikDict `en-ru` and `ru-en` (edition 2026.12.07) are distributed by
FreeDict under CC BY-SA 4.0. Attribution: Wiktionary contributors and Karl
Bartel (WikDict). License text:
<https://creativecommons.org/licenses/by-sa/4.0/>.
