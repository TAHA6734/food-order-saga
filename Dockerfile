# Tek Dockerfile, tüm servisler için: hangi projenin derleneceğini PROJECT argümanı seçer.
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
ARG PROJECT
WORKDIR /src
COPY src/ .
# shortcut: whole src is copied before restore, so any code change re-runs restore; split csproj copy if builds get slow.
RUN dotnet publish "$PROJECT/$PROJECT.csproj" -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
ARG PROJECT
ENV APP_DLL=$PROJECT.dll
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
# exec: dotnet becomes PID 1 so it receives docker stop's SIGTERM
ENTRYPOINT ["sh", "-c", "exec dotnet $APP_DLL"]
