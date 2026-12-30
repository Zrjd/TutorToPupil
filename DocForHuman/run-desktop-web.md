# Запуск Desktop (MAUI Windows) и Web (Blazor WASM)

Проверка desktop- и web-клиентов на локальном бэкенде. Все команды выполняются
из корня репозитория, если не указано иное.

## 1. Предусловия

- Windows 10 версии 1809 или новее.
- .NET SDK 10.0.404.
- Workload `maui-windows`:

  ```bash
  dotnet workload list
  dotnet workload install maui-windows
  ```

- Расширения VS Code: C# Dev Kit и .NET MAUI.
- Docker Desktop установлен. Конфигурация `Backend (API)` запускает его сама,
  если демон не работает, и ждёт статус `Healthy`.
- Локальный `Backend/src/TutorPupil.Api/appsettings.Development.json` с
  `Jwt:Key`, `Jwt:Issuer` и строкой подключения. Файл не хранится в git.
- Mailpit для писем: контейнер `tutorpupil_mailpit`. Задача `mailpit-up`
  запускает его перед API.

## 2. Бэкенд (API)

В VS Code выберите **Backend (API)** и нажмите `F5`.

Из терминала:

```bash
dotnet run --project Backend/src/TutorPupil.Api
```

API слушает `http://localhost:5055`, Swagger — на
`http://localhost:5055/swagger`. API должен быть запущен до проверки клиентов.

Из терминала сначала поднимите Mailpit, если запускаете API без VS Code:

```bash
docker compose -f Backend/docker-compose.yml up -d mailpit
dotnet run --project Backend/src/TutorPupil.Api
```

### Письма и Mailpit

В режиме разработки письма восстановления пароля уходят в Mailpit:
SMTP — `localhost:1025`, веб-интерфейс — `http://localhost:8025`.
Профили запуска API уже содержат настройки Mailpit без SSL и авторизации.
В VS Code профиль `Backend (API)` запускает `mailpit-up` автоматически.
Ссылку на сброс пароля API в ответе не возвращает — её нужно открыть в письме
в Mailpit.

## 3. Web (Blazor WASM)

В VS Code выберите **Web (Blazor WASM)** и нажмите `F5`. Клиент откроется на
`http://localhost:5123`.

Профиль `Web (Blazor WASM, full)` запускает только Web-клиент без API. Для
проверки писем используйте `Web + Backend` или сначала запустите
`Backend (API)`.

Из терминала:

```bash
dotnet run --project frontend/web/TutorPupil.Web.Client
```

Базовый адрес API задан в
`frontend/web/TutorPupil.Web.Client/wwwroot/appsettings.Development.json`:

```json
{
  "ApiBaseUrl": "http://localhost:5055"
}
```

Backend в `Backend/src/TutorPupil.Api/appsettings.Development.json` должен
разрешать origin `http://localhost:5123` в `Cors:AllowedOrigins`. Если список
пуст, API разрешает любой origin.

## 4. Desktop (MAUI Windows)

В VS Code выберите **Desktop (MAUI Windows)** и нажмите `F5`.

Конфигурация использует target framework `net10.0-windows10.0.19041.0`.
Проект собирается как unpackaged-приложение (`WindowsPackageType=None`),
поэтому оно может обращаться к API на `localhost`.

Из терминала:

```bash
dotnet build frontend/mobile/TutorPupil.Maui/TutorPupil.Maui.csproj \
  -t:Run -f net10.0-windows10.0.19041.0
```

Или задача VS Code **build-maui-windows** (`Terminal > Run Task`) — только
сборка, без запуска.

### Адрес API

`MauiProgram.cs` читает переменную окружения `TUTORPUPIL_API_BASE_URL`, а без
неё на Windows использует `http://localhost:5055`:

```csharp
var configured = Environment.GetEnvironmentVariable("TUTORPUPIL_API_BASE_URL");
if (!string.IsNullOrWhiteSpace(configured))
{
    return configured;
}

return DeviceInfo.Platform == DevicePlatform.Android
    ? "http://10.0.2.2:5055"
    : "http://localhost:5055";
```

Конфигурация `Desktop (MAUI Windows)` не задаёт `env`: расширение .NET MAUI
не поддерживает это свойство в `launch.json`. Адрес совпадает со значением по
умолчанию, поэтому отдельная настройка не нужна. Если нужен другой адрес,
задайте переменную окружения в системе до запуска VS Code.

## 5. Порядок проверки

1. Запустить **Backend (API)**. Задача `docker-start` поднимет Docker Desktop,
   если нужно. Дождаться `Healthy` и `Now listening on`.
2. Запустить **Desktop (MAUI Windows)**. Проверить вход и загрузку данных.
3. Запустить **Web (Blazor WASM)**. Проверить те же сценарии в браузере.

Раздельная отладка backend и frontend в двух окнах описана в
`run-two-vscode-windows.md`.

## 6. Диагностика

| Симптом | Причина | Что делать |
|---|---|---|
| Окно MAUI не открывается | не установлен workload | `dotnet workload install maui-windows` |
| Ошибка target framework | нет Windows-таргета в `.csproj` | проверить `net10.0-windows10.0.19041.0` |
| Desktop: нет связи с API | API не запущен или другой адрес | проверить `http://localhost:5055` в `MauiProgram.cs` |
| Desktop: connection refused | API не запущен | запустить **Backend (API)** |
| Web: 404 на `/api/...` | неверный `ApiBaseUrl` | проверить `wwwroot/appsettings.Development.json` |
| Web: CORS-ошибка | origin не в списке | добавить `http://localhost:5123` в `Cors:AllowedOrigins` |
| `docker-start` падает по таймауту | демон не поднялся за 180 секунд | запустить Docker Desktop вручную и повторить `F5` |
| `port 5055 already in use` | API уже запущен | остановить лишнюю сессию |
| API: 401/403 | нет токена или роль не совпадает | войти под нужной ролью (Tutor/Pupil) |
| Письмо восстановления не приходит | Mailpit не запущен или API запущен в `Production` | проверить `http://localhost:8025` и вкладку «Журнал» сброса пароля |
| `http://localhost:8025` недоступен | контейнер `mailpit` не запущен | `docker compose -f Backend/docker-compose.yml up -d mailpit` |

## 7. Связанные инструкции

- Android и web: `run-android-web.md`.
- Два окна VS Code: `run-two-vscode-windows.md`.
- Миграции: `migrations/`.
