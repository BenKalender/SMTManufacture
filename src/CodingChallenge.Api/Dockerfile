# Build from the repository root: docker build -f src/CodingChallenge.Api/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src

# Restore first, so packages are only downloaded again when the project file changes
COPY src/CodingChallenge.Api/CodingChallenge.Api.csproj src/CodingChallenge.Api/
RUN dotnet restore src/CodingChallenge.Api

COPY src/CodingChallenge.Api/ src/CodingChallenge.Api/
RUN dotnet publish src/CodingChallenge.Api --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
WORKDIR /app

# curl is used by the health check in docker-compose.yml
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

# The app does not run as root, so it needs its own writable folders:
# /data for the SQLite file (mounted as a volume) and logs for log4net
RUN mkdir -p /data logs && chown "$APP_UID" /data logs
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "CodingChallenge.Api.dll"]
