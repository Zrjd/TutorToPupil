# Этап 1: Сборка
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Копируем файлы проектов и восстанавливаем зависимости (кэшируется Docker-ом)
COPY ["src/TutorPupil.Api/TutorPupil.Api.csproj", "src/TutorPupil.Api/"]
COPY ["src/TutorPupil.Application/TutorPupil.Application.csproj", "src/TutorPupil.Application/"]
COPY ["src/TutorPupil.Infrastructure/TutorPupil.Infrastructure.csproj", "src/TutorPupil.Infrastructure/"]
RUN dotnet restore "src/TutorPupil.Api/TutorPupil.Api.csproj"

# Копируем весь исходный код и собираем релиз
COPY . .
WORKDIR "/src/src/TutorPupil.Api"
RUN dotnet publish "TutorPupil.Api.csproj" -c Release -o /app/publish

# Этап 2: Финальный образ (только Runtime, он намного легче и безопаснее)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Указываем порт, который слушает приложение внутри контейнера
EXPOSE 8080

# Запускаем приложение
ENTRYPOINT ["dotnet", "TutorPupil.Api.dll"]