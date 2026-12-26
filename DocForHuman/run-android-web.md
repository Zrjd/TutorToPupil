# Запуск Android (MAUI) и Web (Blazor WASM)

Проверка фронтенда на локальном бэкенде. Все команды выполняются из корня
репозитория, если не указано иное.

## 1. Предусловия

- .NET SDK 10.0.404 (см. `frontend/mobile/TutorPupil.Maui/global.json`).
- Workload `android` и `maui`:

  ```bash
  dotnet workload list
  dotnet workload install android maui
  ```

- Android SDK и эмулятор (AVD) или подключённое устройство с включённой
  отладкой по USB:

  ```bash
  adb devices
  ```

- PostgreSQL для API. Проще всего поднять его через `docker compose`:

  ```bash
  docker compose -f Backend/docker-compose.yml up -d db
  ```

- Для dev-запуска API нужен `Backend/src/TutorPupil.Api/appsettings.Development.json`
  с `Jwt:Key`, `Jwt:Issuer` и строкой подключения. Файл не хранится в git,
  создайте его локально по образцу `appsettings.json`.

## 2. Бэкенд (API)

```bash
dotnet run --project Backend/src/TutorPupil.Api
```

Профиль `http` слушает `http://localhost:5555`
(`Backend/src/TutorPupil.Api/Properties/launchSettings.json`). Swagger доступен
на `http://localhost:5555/swagger`.

API должен быть запущен до проверки клиентов.

## 3. Web (Blazor WASM)

В VS Code выберите конфигурацию **Web (Blazor WASM)** и нажмите F5. Порт —
`http://localhost:5123` (задан в
`frontend/web/TutorPupil.Web.Client/Properties/launchSettings.json`).

Из терминала:

```bash
dotnet run --project frontend/web/TutorPupil.Web.Client
```

### Адрес API

Web-клиент читает базовый адрес API из конфигурации:

```csharp
var apiUrl = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;
```

Для локальной отладки адрес задан в
`frontend/web/TutorPupil.Web.Client/wwwroot/appsettings.Development.json`:

```json
{
  "ApiBaseUrl": "http://localhost:5555"
}
```

Dev-настройка backend также должна разрешать origin web-клиента в
`Backend/src/TutorPupil.Api/appsettings.Development.json`:

```json
"Cors": {
  "AllowedOrigins": [
    "http://localhost:5123"
  ]
}
```

Если `Cors:AllowedOrigins` пуст, API разрешает любой origin. Если список задан,
добавьте в него `http://localhost:5123` и перезапустите API.

## 4. Android (MAUI)

В VS Code выберите конфигурацию **Android (MAUI)** и нажмите F5. Конфигурация
использует тип `maui` (расширение .NET MAUI) и target framework
`net10.0-android`. Расширение ищет проект в загруженном решении, поэтому
`dotnet.defaultSolution` в `.vscode/settings.json` указывает на корневой
`TutorPupil.slnx`, а не на `Backend/TutorPupilBackend.slnx`. Если открыть
только backend-решение, профиль завершится ошибкой «startup project not
found».

Из терминала:

```bash
dotnet build frontend/mobile/TutorPupil.Maui/TutorPupil.Maui.csproj -t:Run -f net10.0-android
```

Или задача VS Code **run-maui-android** (`Terminal > Run Task`).

### Адрес API

`MauiProgram.cs` читает переменную окружения `TUTORPUPIL_API_BASE_URL`, а без
неё выбирает адрес по платформе:

```csharp
var configured = Environment.GetEnvironmentVariable("TUTORPUPIL_API_BASE_URL");
if (!string.IsNullOrWhiteSpace(configured))
{
    return configured;
}

return DeviceInfo.Platform == DevicePlatform.Android
    ? "http://10.0.2.2:5555"
    : "http://localhost:5555";
```

- **Эмулятор Android.** `10.0.2.2` — это хост-машина из эмулятора. Отдельная
  настройка не нужна: конфигурация `Android (MAUI)` запускается с этим адресом
  по умолчанию.
- **Физическое устройство.** `10.0.2.2` недоступен. Укажите LAN-адрес
  компьютера в коде (`MauiProgram.cs`), разрешите входящие подключения к
  порту 5555 и пересоберите приложение:

  ```bash
  ipconfig
  ```

  Телефон и компьютер должны быть в одной сети.

`env` в конфигурации `type: "maui"` не поддерживается расширением .NET MAUI:
переменные окружения хоста не попадают в процесс Android. Поэтому адрес API
задаётся в коде, а не в `launch.json`.

Android блокирует HTTP без TLS, но это уже разрешено в
`frontend/mobile/TutorPupil.Maui/Platforms/Android/AndroidManifest.xml`:

```xml
<application android:usesCleartextTraffic="true" />
```

Это только для локальной проверки. Для production используйте HTTPS.

## 5. Порядок проверки

1. Поднять PostgreSQL.
2. Запустить API на `http://localhost:5555`.
3. Запустить эмулятор: `adb devices` должен показать устройство.
4. Запустить **Android (MAUI)**. Проверить вход и загрузку данных.
5. Запустить **Web (Blazor WASM)**. Адрес API и CORS уже заданы в конфигурации.
6. Проверить те же сценарии в браузере.

Раздельная отладка backend и frontend описана в
`run-two-vscode-windows.md`. Desktop-клиент: `run-desktop-web.md`.

## 6. Диагностика

| Симптом | Причина | Что делать |
|---|---|---|
| `adb devices` пуст | эмулятор не запущен или USB-отладка выключена | запустить AVD, проверить кабель и разрешение на устройстве |
| MAUI: `error MSB3954` | нет `Resources/appicon.svg` | блок с иконками закомментирован в `.csproj`; не раскомментировать до создания файлов |
| Android: сеть недоступна | API не запущен, неверный адрес или firewall | запустить API, проверить `http://10.0.2.2:5555` в `MauiProgram.cs`, открыть порт 5555 |
| Web: 404 на `/api/...` | неверный `ApiBaseUrl` | проверить `http://localhost:5555` в `wwwroot/appsettings.Development.json` |
| Web: CORS-ошибка | origin не в списке | добавить `http://localhost:5123` в `Cors:AllowedOrigins` и перезапустить API |
| API: 401/403 | нет токена или роль не совпадает | войти под нужной ролью (Tutor/Pupil) |
| `dotnet run` API падает на старте | нет `appsettings.Development.json` или `Jwt:Key` | создать локальный конфиг или задать переменные окружения |
