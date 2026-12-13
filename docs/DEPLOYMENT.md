# Deployment

## Status

A **test deployment** is running at https://ai.145.239.72.188.sslip.io/ (deployed 21 November 2026). It is for stakeholder testing, not production: hosting, domain and budget remain open stakeholder decisions (BRD OD-01, OD-10).

### Test deployment record

- **Host:** shared OVH VPS (Ubuntu 26.04, 2 vCPU, 4 GB RAM, no swap) that also runs other test sites.
- **Location:** `/opt/testing-apps/ai-portal`, Docker Compose project `ai-portal` (containers `ai-portal-db-1`, `ai-portal-api-1`, `ai-portal-web-1`).
- **Network:** the web container listens on `127.0.0.1:8095` only. Host nginx (`/etc/nginx/sites-available/ai-portal`) terminates HTTPS with a Let's Encrypt certificate managed by Certbot.
- **Settings in `.env` on the server** (mode 600, not in Git): generated SQL password, signing key and super-administrator password; `MSSQL_MEMORY_LIMIT_MB=1280` to protect the other apps; `SHOW_CODE_ON_SCREEN=true`.
- **Known limits:** no email provider, so sign-up codes are shown on screen and email addresses are not verified. No AI key, so drafting is rule-based. No backups are scheduled for the `ai-portal_mssql-data` and `ai-portal_uploads` volumes. The address depends on the free sslip.io DNS service.
- **Update:** from a checkout, `git archive HEAD | ssh <user>@<host> 'tar -x -C /opt/testing-apps/ai-portal'`, then on the server `docker compose -p ai-portal up -d --build`. Migrations apply at startup.
- **Stop or remove:** `docker compose -p ai-portal down` (add `-v` to delete the database and uploads).

The rest of this page describes deployment in general.

## Configuration

All settings can be supplied as environment variables (double underscore for nesting).

| Setting | Required | Purpose |
|---|---|---|
| `ConnectionStrings__Portal` | yes | SQL Server connection string |
| `Jwt__Key` | yes | Signing key, at least 32 random characters. Changing it signs everyone out |
| `Seed__Staff__0__Email`, `__Password`, `__Name`, `__Role` | first run | Creates the first super administrator if that email does not exist |
| `Storage__Path` | recommended | Folder for uploaded files (a persistent volume) |
| `Smtp__Host`, `__Port`, `__User`, `__Password`, `__From` | for real users | Sends verification codes. Without it, codes are only logged, and are shown on screen only in the Development environment |
| `Ai__ApiKey`, `Ai__Model` | optional | Anthropic API key and model for AI drafting. Without a key a rule-based drafter is used |
| `Auth__ShowCodeOnScreen` | test servers only | With no SMTP configured, shows the sign-up code on the page. Removes email verification, so never use it for real users |
| `Database__MigrateOnStartup` | optional | `true` by default. Set `false` if a DBA applies `db/schema.sql` |
| `Web__Root` | development only | Lets the API serve the `web/` folder for a single-process local run |

## Option A: one server with Docker Compose

Suitable for a pilot.

1. Install Docker on a Linux server (4 GB RAM or more; SQL Server needs 2 GB).
2. Copy the repository and create `.env` from `.env.example`.
3. Run `docker compose up -d --build`.
4. Put a TLS-terminating reverse proxy (Caddy, nginx or a cloud load balancer) in front of port 8080. The API trusts `X-Forwarded-Proto`, so cookies are marked `Secure` behind HTTPS.
5. Back up the `mssql-data` and `uploads` volumes.

## Option B: managed cloud (recommended for scale)

Example on Azure; other clouds have equivalents.

| Tier | Service |
|---|---|
| Database | Azure SQL Database or SQL Managed Instance, with automated backups and geo-replication |
| API | Azure App Service or Container Apps running the `src/Portal.Api` image, two or more instances, autoscale on CPU |
| Web | Azure Static Web Apps, or Storage plus CDN, serving `web/` with `/api/*` routed to the API |
| Files | Azure Blob Storage (needs the upload storage code swapped, see OPEN-ITEMS) |
| Cache | Azure Cache for Redis (needs the Redis output cache enabled) |
| Secrets | Key Vault references for `Jwt__Key`, the connection string, SMTP and AI keys |

Keep the web app and the API on the same origin by routing `/api/*` through the web host. The sign-in cookie is `SameSite=Strict` and the API sends no CORS headers by design.

## Operations

- **Health**: `GET /healthz` returns `Healthy` when the API can reach the database.
- **Migrations**: applied at startup by default. For controlled releases, run `dotnet ef database update` or apply `db/schema.sql` (idempotent) and set `Database__MigrateOnStartup=false`.
- **Backups**: SQL Server full plus log backups; test a restore before go-live (NFR-07). Uploaded files need their own backup.
- **Logs**: the API writes logs to stdout, including email and AI drafting failures, without personal data (NFR-11). Ship them to your log platform and alert on error rate and `/healthz`.
- **Staff passwords**: set by a super administrator when provisioning. There is no self-service reset yet.
