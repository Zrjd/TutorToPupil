# Этап 1: Сборка Blazor WASM
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["web/TutorPupil.Web.Client/TutorPupil.Web.Client.csproj", "web/TutorPupil.Web.Client/"]
COPY ["shared/TutorPupil.Client.Services/TutorPupil.Client.Services.csproj", "shared/TutorPupil.Client.Services/"]
COPY ["shared/TutorPupil.Client.Contracts/TutorPupil.Client.Contracts.csproj", "shared/TutorPupil.Client.Contracts/"]
RUN dotnet restore "web/TutorPupil.Web.Client/TutorPupil.Web.Client.csproj"

COPY . .
RUN dotnet publish "web/TutorPupil.Web.Client/TutorPupil.Web.Client.csproj" -c Release -o /app/publish --no-restore

# Этап 2: Раздача статики и проксирование /api
FROM nginx:alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
EXPOSE 80
