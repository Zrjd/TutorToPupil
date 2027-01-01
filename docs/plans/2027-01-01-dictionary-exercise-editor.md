# Редактор упражнения-словаря, варианты перевода и готовые словари

Date: 2027-01-01
Status: approved

## Goal

Переделать редактор упражнения «Словарь» в веб-клиенте и MAUI: выбрать направление перевода, затем добавить слова. Слово может иметь несколько правильных вариантов перевода. Готовые словари наполняются импортом FreeDict и доступны в поиске вместе с личным словарём репетитора.

## Non-goals

- Языки кроме `en` и `ru`.
- Рантайм-прокси внешних словарных API.
- Изменения других типов упражнений.

## Constraints

- ASP.NET Core, EF Core, PostgreSQL, Blazor Web, MAUI.
- Правила репозитория и слоистая структура из `AGENTS.md`.

## Data model

- `DictionaryEntryTranslations`: `Id`, `DictionaryEntryId` (FK, cascade), `Text` (до 200), `Ordinal`. Уникальный индекс `(DictionaryEntryId, Ordinal)`.
- `VocabularyItemTranslations`: `Id`, `VocabularyItemId` (FK, cascade), `Text` (до 200), `Ordinal`. Уникальный индекс `(VocabularyItemId, Ordinal)`.
- Миграция создаёт таблицы, переносит существующие `Translation` как первый вариант и удаляет старые колонки.
- Личный словарь — `DictionaryEntries` с `TutorId`. Готовые — `TutorId = null`.

## Contracts and grading

- `DictionaryEntryDto` и `VocabularyItemDto` возвращают `Translations` (список строк) вместо `Translation`.
- Запросы создания и изменения словаря и ручных слов упражнения принимают `Translations` (минимум один вариант, обрезка пробелов, дубли отбрасываются, длина до 200).
- Направление перевода: только `en` и `ru`; доступны `en→ru` и `ru→en`.
- `GET /api/dictionary` поддерживает `scope` (`all` / `shared` / `personal`) и `limit` (необязательный, максимум 200). Поиск идёт по слову и любому варианту перевода.
- `ExerciseAnswerGrader.GradeVocabulary`: ответ верен, если совпал с любым вариантом без учёта регистра после обрезки пробелов.
- При добавлении слова из словаря варианты копируются в упражнение.

## FreeDict import

- Источники: `eng-rus` (64 670 слов) и `rus-eng` (42 779 слов), издание 2026.12.07, лицензия CC BY-SA 4.0.
- Команда: `dotnet run --project Backend/src/TutorPupil.Api -- import-dictionaries --eng-rus <path.tei> --rus-eng <path.tei>`.
- TEI: `entry/form/orth` — слово, `sense/cit[@type="trans"]/quote` — варианты. UTF-8.
- Запись в общие `DictionaryEntries`; повторный запуск обновляет записи, а не дублирует.
- Инструкция: `docs/tasks/import-dictionaries.md`.

## Licenses

- Раздел в `README.md` и страница «О программе» в web и MAUI.
- Атрибуция: FreeDict+WikDict `en-ru` и `ru-en`, издание 2026.12.07, Wiktionary contributors, Karl Bartel (WikDict), CC BY-SA 4.0, ссылка `https://creativecommons.org/licenses/by-sa/4.0/`.

## UI (web и MAUI)

- Шаг 1: направление перевода. Выпадающий список с поиском по коду и названию языка.
- Шаг 2: слова. Поиск по выбранному направлению с выбором источника (готовые / личные / везде), добавление по одному. Ручной ввод слова и вариантов.
- Варианты вводятся как метки: добавление по Enter или кнопке, удаление крестиком. Тот же контрол на странице словаря.
- Редактирование упражнения открывает те же шаги с заполненными значениями.
- «О программе» — новая страница в меню.

## Work order

1. Миграция и сущности вариантов.
2. Контракты, валидаторы, проверка ответов.
3. Репозитории, поиск со `scope` и `limit`, тесты.
4. Команда импорта и документация.
5. Контроллеры и тесты API.
6. Web UI: выбор языка, мастер, редактор вариантов, «О программе».
7. MAUI UI: то же.
8. README и финальные проверки.
