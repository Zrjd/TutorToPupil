# Отладка в двух окнах VS Code

Раздельная отладка backend и frontend. Второе окно не останавливает backend,
когда завершается frontend-сессия.

Все команды выполняются из корня репозитория, если не указано иное.

## 1. Предусловия

- .NET SDK 10.0.404.
- Расширения VS Code: C# Dev Kit и .NET MAUI.
- Workload `maui-windows` для desktop-клиента:

  ```bash
  dotnet workload list
  dotnet workload install maui-windows
  ```

- Docker Desktop установлен. Конфигурация `Backend (API)` запускает его сама,
  если демон не работает.
- Локальный `Backend/src/TutorPupil.Api/appsettings.Development.json` с
  `Jwt:Key`, `Jwt:Issuer` и строкой подключения. Файл не хранится в git.

## 2. Окно backend

Откройте репозиторий в VS Code обычным способом:

```powershell
code D:\WORK.PET\Tutor_PUPIL\TuturPupilService
```

В `Run and Debug` выберите **Backend (API)** и нажмите `F5`.

Что произойдёт:

1. Задача `docker-start` запустит Docker Desktop, если демон не работает.
2. Задача `db-up` запустит `tutorpupil_db` и дождётся healthcheck.
3. Задача `build` соберёт API.
4. API начнёт слушать `http://localhost:5555`.
5. Swagger откроется на `http://localhost:5555/swagger`.

Это окно оставьте запущенным. Backend останавливается только здесь.

## 3. Окно frontend

В **первом окне** откройте палитру команд: `Ctrl+Shift+P`.

Выполните:

```text
Workspaces: Duplicate Workspace in New Window
```

Откроется второе окно с тем же репозиторием. Не используйте
`File > Open Folder` для того же пути: VS Code переключится на первое окно.

В новом окне в `Run and Debug` выберите один вариант:

| Конфигурация | Что запускает | Адрес |
|---|---|---|
| `Web (Blazor WASM)` | Blazor WASM и Edge | `http://localhost:5123` |
| `Desktop (MAUI Windows)` | MAUI-приложение | API `http://localhost:5555` |
| `Android (MAUI)` | Android-эмулятор | API `http://10.0.2.2:5555` |

Нажмите `F5`.

Web-конфигурация сама запускает и останавливает dev server. Отдельная задача
для `dotnet run` не нужна.

## 4. Правила двух окон

- Не запускайте `Backend (API)` во втором окне: порт `5555` уже занят.
- Не используйте `Web + Backend` и `Desktop + Backend`: они нужны для одного
  окна.
- PostgreSQL поднимается только из backend-окна.
- Оба окна видят одни файлы. Точки останова работают независимо.
- Сначала останавливайте frontend, затем backend.

## 5. Проверка портов

```powershell
netstat -ano | findstr ":5555 :5123"
```

Ожидаемо:

- `5555` слушает backend;
- `5123` слушает web, если запущен `Web (Blazor WASM)`;
- для `Desktop (MAUI Windows)` порт `5123` не нужен.

## 6. Диагностика

| Симптом | Причина | Что делать |
|---|---|---|
| VS Code открывает существующее окно | `File > Open Folder` для того же пути | `Workspaces: Duplicate Workspace in New Window` |
| `Не удалось найти выполняемый проект` | web-конфигурация запущена не из папки проекта | проверить `cwd` в `.vscode/launch.json` |
| `port 5555 already in use` | backend уже запущен в другом окне | остановить лишнюю сессию |
| `docker-start` не находит Docker Desktop | неверный путь установки | установить Docker Desktop в стандартную папку |
| `docker-start` падает по таймауту | демон не поднялся за 180 секунд | запустить Docker Desktop вручную и повторить `F5` |
| Web: CORS-ошибка | origin `5123` не разрешён | добавить `http://localhost:5123` в `Cors:AllowedOrigins` и перезапустить API |
| Desktop: окно не открывается | не установлен workload | `dotnet workload install maui-windows` |
| Desktop: нет связи с API | API не запущен или другой адрес | проверить `http://localhost:5555` в `MauiProgram.cs` |

## 7. Связанные инструкции

- Desktop и web: `run-desktop-web.md`.
- Android и web: `run-android-web.md`.
- Миграции: `migrations/`.
