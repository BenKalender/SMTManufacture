# SMTManufacture

Order management for an SMT (surface-mount) production line. You can create, edit, search and delete orders, boards and components, and download an order as JSON for the production line.

Built with .NET 10: an ASP.NET Core API, a Blazor Server frontend and a SQLite database.

## Start with Docker

You need Docker with Linux containers, for example Docker Desktop.

1. Create your settings file and choose your own passwords in it:

   ```bash
   cp .env.example .env
   ```

2. Start the application:

   ```bash
   docker compose up --build
   ```

3. Open http://localhost:5009 and sign in as `admin` or `operator` with the passwords from `.env`. The API documentation is at http://localhost:5220/swagger.

The first start creates the database and adds a few sample orders, boards and components.

### Settings in `.env`

| Variable | Required | Default | Purpose |
|---|---|---|---|
| `ADMIN_PASSWORD` | Yes | – | Password for the user `admin` |
| `OPERATOR_PASSWORD` | Yes | – | Password for the user `operator` |
| `WEB_PORT` | No | `5009` | Port of the frontend on your computer |
| `API_PORT` | No | `5220` | Port of the API on your computer |

Git ignores `.env`. Both ports can be reached only from your own computer.

### Everyday commands

| Task | Command |
|---|---|
| Start in the background | `docker compose up --build --detach` |
| Show status and health | `docker compose ps` |
| Follow the logs | `docker compose logs --follow` (add `api` or `web` for one service) |
| Restart | `docker compose restart` |
| Stop and keep the data | `docker compose down` |
| **Reset: delete the database** | `docker compose down --volumes` |

After changing `.env`, run `docker compose up --detach` again. A restart alone does not read the new values.

## Container architecture

```mermaid
flowchart LR
    Browser -->|localhost:5009| web
    subgraph Docker network
        web["web<br/>Blazor Server"] -->|http://api:8080| api["api<br/>ASP.NET Core + SQLite"]
    end
    api --> volume[("volume db-data<br/>/data/codingchallenge.db")]
```

- **There is no separate database container.** SQLite is not a server: it runs inside the API process and stores everything in one file. That file is in a Docker volume, so it outlives the containers.
- **Start order:** `web` starts when `api` is healthy. The API health check reads from the database, so it also fails when the database does not work.
- **Run only one `api` container.** Several containers must not share one SQLite file.
- **Images:** both use multi-stage builds. The final images contain the ASP.NET Core runtime without the SDK and do not run as root.

### Database and migrations

The API applies all pending EF Core migrations each time it starts, so there is no extra step. To change the database structure, create a migration and rebuild:

```bash
dotnet ef migrations add <Name> --project src/CodingChallenge.Api --output-dir Data/Migrations
docker compose up --build
```

This needs the .NET 10 SDK and the `dotnet-ef` tool. The container database is separate from `src/CodingChallenge.Api/codingchallenge.db`, which is used when you run the API without Docker.

### Infrastructure as code

`docker-compose.yml` describes the complete environment: services, network, storage, health checks and settings. Nothing is set up by hand, so another tool such as Terraform or Bicep would only add complexity for a local setup. It becomes useful once the application is deployed to a cloud.

## Run without Docker

You need the .NET 10 SDK. Start each project in its own terminal:

```bash
dotnet run --project src/CodingChallenge.Api --launch-profile http
dotnet run --project src/CodingChallenge.Web --launch-profile http
```

This uses the same ports as Docker, so stop the containers first. The sample users are in `src/CodingChallenge.Api/appsettings.json`.

Run the tests with:

```bash
dotnet test CodingChallenge.slnx
```

## CI pipeline

`azure-pipelines.yml` runs in Azure DevOps on every push to any branch:

1. Restore packages and build the solution
2. Run the tests and publish the results
3. Build the API image and the Web image
4. Generate an SBOM (a list of all NuGet packages) and publish it as the `sbom` artifact

A failed test stops the pipeline. To continue anyway, start a run by hand and tick **Allow test failures**.

The pipeline uses the self-hosted agent pool `Laptop`. Docker must be running on that computer. The images stay there, tagged with the build number, for example `smtmanufacture-api:20261220.1`. List them with `docker image ls "smtmanufacture-*"` and delete old ones with `docker image rm <name>:<tag>`.

## Optional: push the images to Docker Hub

Nothing in this project needs a registry. To share the images, push them by hand. Use a private repository if they should not be public.

```bash
docker login
docker tag smtmanufacture-api:local <docker-hub-user>/smtmanufacture-api:1.0
docker tag smtmanufacture-web:local <docker-hub-user>/smtmanufacture-web:1.0
docker push <docker-hub-user>/smtmanufacture-api:1.0
docker push <docker-hub-user>/smtmanufacture-web:1.0
```

Sign in with a Docker Hub access token instead of your password. If the pipeline should push later, store the token in an Azure DevOps service connection, never in the YAML file.

## Known limitations

- **Not ready for public access.** Login tokens are not signed, some API endpoints need no login, and passwords appear in the logs.
- **One login for everyone.** All browsers connected to the same `web` container share one signed-in user. Restarting the container signs everyone out.
- **No HTTPS.** The containers use HTTP only. For use beyond your own computer, put a reverse proxy with HTTPS in front.
- **The SBOM covers NuGet packages only**, not the operating system packages in the images.
