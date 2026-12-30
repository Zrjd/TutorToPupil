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
- Mailpit для писем восстановления пароля. Задача `mailpit-up` запускает его
  вместе с backend; веб-интерфейс — `http://localhost:8025`.

## 2. Окно backend

Откройте репозиторий в VS Code обычным способом:

```powershell
code D:\WORK.PET\Tutor_PUPIL\TuturPupilService
```

В `Run and Debug` выберите **Backend (API)** и нажмите `F5`.

Что произойдёт:

1. Задача `docker-start` запустит Docker Desktop, если демон не работает.
2. Задача `db-up` запустит `tutorpupil_db` и дождётся healthcheck.
3. Задача `mailpit-up` запустит `tutorpupil_mailpit`.
4. Задача `build` соберёт API.
5. API начнёт слушать `http://localhost:5055` и получит настройки SMTP
   из `.vscode/launch.json`, указывающие на Mailpit.
6. Swagger откроется на `http://localhost:5055/swagger`.
7. Письма восстановления пароля смотрите на `http://localhost:8025`.

Это окно оставьте запущенным. Backend останавливается только здесь. В том числе
здесь останавливается Mailpit; отдельно запускать его не нужно.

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
| `Web (Blazor WASM, full)` | dev server и Chrome с отладчиком | `http://localhost:5123` |
| `Desktop (MAUI Windows)` | MAUI-приложение | API `http://localhost:5055` |
| `Android (MAUI)` | Android-эмулятор | API `http://10.0.2.2:5055` |

Нажмите `F5`.

Web-конфигурация сама запускает и останавливает dev server. Отдельная задача
для `dotnet run` не нужна.

## 4. Правила двух окон

- Не запускайте `Backend (API)` во втором окне: порт `5055` уже занят.
- Не используйте `Web + Backend` и `Desktop + Backend`: они нужны для одного
  окна.
- PostgreSQL и Mailpit поднимаются только из backend-окна.
- Оба окна видят одни файлы. Точки останова работают независимо.
- Сначала останавливайте frontend, затем backend.
- `Web (Blazor WASM, full)` во втором окне запускает только Web-клиент. API и
  Mailpit уже должны работать в backend-окне.

## 5. Проверка портов

```powershell
netstat -ano | findstr ":5055 :5123"
```

Ожидаемо:

- `5055` слушает backend;
- `5123` слушает web, если запущен `Web (Blazor WASM, full)`;
- для `Desktop (MAUI Windows)` порт `5123` не нужен.

## 6. Диагностика

| Симптом | Причина | Что делать |
|---|---|---|
| VS Code открывает существующее окно | `File > Open Folder` для того же пути | `Workspaces: Duplicate Workspace in New Window` |
| `Не удалось найти выполняемый проект` | web-конфигурация запущена не из папки проекта | проверить `cwd` в `.vscode/launch.json` |
| `port 5055 already in use` | backend уже запущен в другом окне | остановить лишнюю сессию |
| `docker-start` не находит Docker Desktop | неверный путь установки | установить Docker Desktop в стандартную папку |
| `docker-start` падает по таймауту | демон не поднялся за 180 секунд | запустить Docker Desktop вручную и повторить `F5` |
| Web: CORS-ошибка | origin `5123` не разрешён | добавить `http://localhost:5123` в `Cors:AllowedOrigins` и перезапустить API |
| Desktop: окно не открывается | не установлен workload | `dotnet workload install maui-windows` |
| Desktop: нет связи с API | API не запущен или другой адрес | проверить `http://localhost:5055` в `MauiProgram.cs` |
| Письмо восстановления не приходит | Mailpit не запущен или запрос шёл без API | проверить `http://localhost:8025` и лог `mailpit-up` |
| `http://localhost:8025` недоступен | контейнер `mailpit` не запущен | перезапустить `Backend (API)` или выполнить `docker compose -f Backend/docker-compose.yml up -d mailpit` |

## 7. Связанные инструкции

- Desktop и web: `run-desktop-web.md`.
- Android и web: `run-android-web.md`.
- Миграции: `migrations/`.
