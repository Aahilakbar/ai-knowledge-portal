# Pakistan AI Knowledge & Literacy Portal

A mobile-first, multilingual (English, Urdu, Gujarati) learning portal built from [BRD v1.1](docs/BRD.md). It curates AI learning resources, offers an optional AI literacy check, recommends what to learn next, and gives staff a content management area with AI-assisted drafting that always requires human approval.

**Test site:** https://ai.145.239.72.188.sslip.io/ (shared test server; see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md))

| Tier | Technology | Folder |
|---|---|---|
| Database | Microsoft SQL Server 2019+ (EF Core 9 migrations, plus a plain script in `db/schema.sql`) | `db/`, `src/Portal.Api/Data` |
| Back end | ASP.NET Core 9 Web API (C#), stateless, role-based | `src/Portal.Api` |
| Front end | Static web app (HTML, CSS, JavaScript modules; no build step), served by nginx | `web/` |
| Packaging | Docker images and `docker-compose.yml` | repository root |

The catalogue is seeded on first run with the 78 recommended courses (`src/Portal.Api/Seed/catalogue.txt`), four starter learning paths, a nine-question literacy check in three languages, and one sample native guide with a quiz.

Course cards show a thumbnail, chosen in this order: an image staff uploaded; the provider's own share-preview image (the picture messaging apps show for a pasted link), loaded from the provider's site; otherwise a cover drawn in the topic's colour. On a new database, sign in as a content administrator and press **Fetch missing course images** in **Courses & content** to collect the preview images for the seeded catalogue. Icons and the home-page artwork are inline SVG in `web/js/icons.js`, so the project ships no third-party images.

## Run it locally (Windows, SQL Server Express)

Requirements: .NET 9 SDK and a local SQL Server (Express or LocalDB).

1. Copy `src/Portal.Api/appsettings.Development.example.json` to `src/Portal.Api/appsettings.Development.json`.
2. In that file, set `Jwt:Key` to at least 32 random characters and choose passwords (12+ characters) for the three development staff accounts. Adjust the connection string if your instance is not `.\SQLEXPRESS`.
3. Start the API, which also serves the web app in development:

```bash
dotnet run --project src/Portal.Api --urls http://localhost:5080
```

4. Open <http://localhost:5080>. The database `AiKnowledgePortal` is created, migrated and seeded automatically.

In development no mail provider is needed: the verification code is shown on screen. Staff sign in at <http://localhost:5080/admin>.

## Run it with Docker (all three tiers)

```bash
cp .env.example .env
```

Fill in `.env` (SQL password, a JWT key of 32+ characters, the first super administrator's email and password), then:

```bash
docker compose up -d --build
```

The public portal is on <http://localhost:8080> and staff sign in at <http://localhost:8080/admin>. If you change `WEB_PORT`, use that port for both pages. See [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for production hosting, HTTPS, scaling and backups.

## Tests

```bash
dotnet test AiKnowledgePortal.sln
```

GitHub Actions (`.github/workflows/ci.yml`) builds, tests and builds both Docker images on every push.

## Documentation

- [docs/BRD.md](docs/BRD.md): the business requirements this was built from
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): tiers, data model, security, scaling
- [docs/API.md](docs/API.md): endpoint reference
- [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md): configuration, hosting options, operations
- [docs/TRACEABILITY.md](docs/TRACEABILITY.md): every `FR-MM.NN` requirement mapped to where it is implemented, with status
- [docs/OPEN-ITEMS.md](docs/OPEN-ITEMS.md): what is not finished, and the stakeholder decisions still open

## What is and is not done

All twelve BRD modules have working MVP screens and endpoints. Items that still need a decision or outside service before real launch are listed in [docs/OPEN-ITEMS.md](docs/OPEN-ITEMS.md). The main ones: only a test server is running and production hosting has not been chosen, email needs an SMTP provider, AI drafting needs an API key, Urdu and Gujarati wording needs review by native speakers, and load testing has not been done.
