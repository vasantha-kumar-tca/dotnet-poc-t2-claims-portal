# Builds two images from the backend folder: "migrator" (updates the database) and "web" (the app).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS source
WORKDIR /src

# Restore on its own layer, so a code change doesn't download the packages again.
COPY global.json ./
COPY src/ClaimTrack.Contracts/ClaimTrack.Contracts.csproj src/ClaimTrack.Contracts/
COPY src/ClaimTrack.Data/ClaimTrack.Data.csproj src/ClaimTrack.Data/
COPY src/ClaimTrack.DbMigrator/ClaimTrack.DbMigrator.csproj src/ClaimTrack.DbMigrator/
COPY src/ClaimTrack.Services/ClaimTrack.Services.csproj src/ClaimTrack.Services/
COPY src/ClaimTrack.Web/ClaimTrack.Web.csproj src/ClaimTrack.Web/
RUN dotnet restore src/ClaimTrack.Web/ClaimTrack.Web.csproj \
    && dotnet restore src/ClaimTrack.DbMigrator/ClaimTrack.DbMigrator.csproj

COPY src/ src/

FROM source AS migrator-build
RUN dotnet publish src/ClaimTrack.DbMigrator/ClaimTrack.DbMigrator.csproj -c Release -o /app --no-restore

FROM source AS web-build
RUN dotnet publish src/ClaimTrack.Web/ClaimTrack.Web.csproj -c Release -o /app --no-restore

# The db folder is mounted at /db, so a script change doesn't need a new image.
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS migrator
WORKDIR /app
COPY --from=migrator-build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "ClaimTrack.DbMigrator.dll", "/db"]

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS web
WORKDIR /app
COPY --from=web-build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ClaimTrack.Web.dll"]
