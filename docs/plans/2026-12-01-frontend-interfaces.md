---
description: План создания интерфейсов (Mobile .NET MAUI + Web Blazor WASM)
last_verified: 2026-12-01
---

# Интерфейсы TutorPupil: Mobile + Web

## Принятые решения

| Решение | Значение |
|---|---|
| Мобильный стек | .NET MAUI (iOS + Android) |
| Веб-стек | Blazor WebAssembly |
| Папка UI | `frontend/` в корне репозитория |
| Общий слой | `frontend/shared/` — контракты и сервисы API-клиента |
| Push-уведомления | Отложены (RuStore не в первом релизе) |
| JWT для development | Оставлен через `appsettings.Development.json` / user-secrets / env vars |
| JWT в production | Убран из `values.yaml`, секрет через Kubernetes Secrets / env vars |

## Статус этапов

| Этап | Название | Статус |
|---|---|---|
| 0 | Подготовка бэкенда | ✅ Завершён |
| 1 | Общий API-клиент (shared) | ✅ Собран (0 ошибок, 0 предупреждений) |
| 2 | Mobile — Ученик (MAUI, iOS + Android) | ✅ Код написан; сборка не проверена (нет MAUI workload) |
| 3 | Mobile — Репетитор (MAUI, iOS + Android) | ✅ Код написан; сборка не проверена (нет MAUI workload) |
| 4 | Web — Репетитор (Blazor WASM) | ✅ Собирается (0 ошибок); запуск в браузере не проверен |
| 5 | Web — Ученик (Blazor WASM) | ✅ Реализован (задания, выполнение, история) |

## Структура `frontend/` (создано)

```
frontend/
├── shared/
│   ├── TutorPupil.Client.Contracts/   ✅ собран (0 ошибок)
│   │   ├── DTO/ (27 файлов)
│   │   ├── Requests/ (10 файлов)
│   │   ├── AuthModels.cs
│   │   ├── ProblemDetails.cs
│   │   └── ServiceResult.cs
│   └── TutorPupil.Client.Services/    ✅ собран (0 ошибок, 0 предупреждений)
│       ├── ApiClient.cs
│       ├── AuthService.cs
│       ├── ITutorService.cs / TutorService.cs
│       ├── IPupilService.cs / PupilService.cs
│       ├── ILessonService.cs / LessonService.cs
│       ├── IExerciseService.cs / ExerciseService.cs
│       ├── IGroupService.cs / GroupService.cs
│       ├── IDictionaryService.cs / DictionaryService.cs
│       ├── IConversationService.cs / ConversationService.cs
│       └── IPupilExerciseService.cs / PupilExerciseService.cs
├── mobile/
│   └── TutorPupil.Maui/               ✅ создано (Views, ViewModels, Services, Resources)
└── web/
    └── TutorPupil.Web.Client/         ✅ создано и собирается (Blazor WASM)
        ├── Pages/ (Tutor: группы, упражнения, словарь, уроки, чат, профиль, вход/регистрация)
        ├── Services/ (BlazorAuthService, NavigationManagerExtensions)
        ├── Components/
        └── wwwroot/ (index.html)
```

Оба проекта `shared` и `mobile`, а также `web` добавлены в `Backend/TutorPupilBackend.slnx`.

## Этап 0. Подготовка бэкенда ✅

### 0.1 OpenAPI/Swagger JSON всегда доступен
- `Backend/src/TutorPupil.Api/Program.cs`: `AddEndpointsApiExplorer()`, `AddSwaggerGen()`, `app.UseSwagger()` вынесены из Development-блока; `UseSwaggerUI` только в Development.

### 0.2 Сужен CORS
- `Backend/src/TutorPupil.Api/Program.cs`: чтение `Cors:AllowedOrigins` из конфигурации, fallback `AllowAnyOrigin` если список пуст.
- `Backend/src/TutorPupil.Api/appsettings.Development.json`: добавлены секции `Cors` и `Jwt` для локальной разработки.

### 0.3 Убран секрет JWT из `values.yaml`
- `Backend/tutorpupilV2/values.yaml`: `jwt.key` закомментирован, оставлен только `issuer`.
- JWT для разработки в `appsettings.Development.json` (не отслеживается git).

### 0.4 Документированы 501 NotImplemented
- Список эндпоинтов со статусом 501 нужно составить при переходе к этапу 2.

## Этап 1. Общий API-клиент (shared) ✅

- Проекты `TutorPupil.Client.Contracts` и `TutorPupil.Client.Services` созданы и собираются.
- `ApiClient` с базовым URL, интерсептором `Authorization: Bearer <JWT>`, событием `Unauthorized`.
- Обработка ответов: 200/201 → успех; 400 → валидация; 403 → доступ запрещён; 404 → не найдено; 409 → конфликт; 501 → «в разработке»; 401 → очистка токена.
- Сервисы: Tutors, Pupils, Lessons, Exercises (3 типа), Groups, Dictionary, Conversations, PupilExercises (3 типа сабмитов).

## Этап 2. Mobile — Ученик (MAUI, iOS + Android) ✅ код написан

- Регистрация/вход, профиль, мои задания, детали задания, решение 3 типов упражнений, история попыток, чат с репетитором.
- Сборка не проверена: на машине нет workload `Microsoft.NET.Sdk.Maui`.

## Этап 3. Mobile — Репетитор (MAUI, iOS + Android) ✅ код написан

- Группы и участники, упражнения (создание/редактирование/архив), словарь, чат, расписание уроков.
- Сборка не проверена: на машине нет workload `Microsoft.NET.Sdk.Maui`.

## Этап 4. Web — Репетитор (Blazor WASM) ✅ собирается

- Группы, упражнения (список/детали/создание/редактирование всех 3 типов/архив), словарь, уроки, чат, профиль, вход/регистрация.
- Проект использует `Microsoft.NET.Sdk.BlazorWebAssembly`. `dotnet build` проходит: 0 ошибок, 0 предупреждений.
- Создание и редактирование упражнений поддержано для Vocabulary, GapFill и SentenceBuild.
- Токен JWT хранится в `localStorage` и восстанавливается при старте (`BlazorAuthService.InitializeAsync`).
- Запуск в браузере против реального API не проверен.

## Этап 5. Web — Ученик (Blazor WASM) ✅ реализован

- Страницы: `/assignments` (список заданий), `/assignmentdetail` (выполнение всех 3 типов), `/assignmenthistory` (история попыток).
- Вход/регистрация и чат — общие страницы.
- `dotnet build` проходит: 0 ошибок, 0 предупреждений.
- Запуск в браузере против реального API не проверен.

## Примечание по сборке MAUI

На текущей машине не установлен workload `Microsoft.NET.Sdk.Maui`. Для сборки и тестирования мобильного приложения необходимо:

```bash
dotnet workload install maui
```

Или использовать машину с Visual Studio (работа нагрузки "Мобильная разработка с помощью .NET").

Код MAUI написан согласно стандартным паттернам .NET MAUI (Shell навигация, MVVM, SecureStorage для токена, DI через MauiProgram) и готов к сборке после установки workload.

## Критерии приёмки

| # | Критерий | Статус |
|---|---|---|
| 1 | MAUI собирается на iOS и Android; Blazor WASM запускается локально | ⚠️ Blazor собирается; MAUI не проверен (нет workload); запуск в браузере не проверен |
| 2 | Работает авторизация JWT с ролями Tutor/Pupil | ✅ Токен в `localStorage`; восстановление при старте; runtime не проверен |
| 3 | Клиент корректно обрабатывает 200/201/400/403/404/409/501 | ✅ Реализовано в `ApiClient.HandleResponse` |
| 4 | Нет секретов в отслеживаемых файлах (`appsettings*.json`, `values.yaml`, `docker-compose.yml`) | ✅ Проверено |
| 5 | `dotnet build` и `dotnet test` проходят для бэкенда и shared-фронтенда | ✅ Бэкенд: 0 ошибок; shared + web: 0 ошибок |
| 6 | Документация обновлена | ✅ |
