# Build from the repository root: docker build -f src/CodingChallenge.Web/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src

# Restore first, so packages are only downloaded again when the project file changes
COPY src/CodingChallenge.Web/CodingChallenge.Web.csproj src/CodingChallenge.Web/
RUN dotnet restore src/CodingChallenge.Web

COPY src/CodingChallenge.Web/ src/CodingChallenge.Web/

# Do not add --no-restore: .NET restores the package with blazor.web.js only when it sees
# the .razor files. Without that script the pages are shown, but no button works.
RUN dotnet publish src/CodingChallenge.Web --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
WORKDIR /app

# curl is used by the health check in docker-compose.yml
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "CodingChallenge.Web.dll"]
