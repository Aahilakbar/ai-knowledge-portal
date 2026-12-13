# Architecture

## Overview

```
Browser ──HTTPS──> nginx (web/)  ──/api/*──>  ASP.NET Core API (src/Portal.Api)  ──>  SQL Server
                   static files                stateless, N instances                 single database
```

- **Front end (`web/`)**: plain HTML, CSS and JavaScript modules. It holds no business rules; every permission, validation and score is decided by the API. `js/app.js` covers public and learner journeys, `js/admin.js` the staff area, `js/core.js` the API client, `js/i18n.js` the interface text in three languages. Urdu switches the document to right-to-left.
- **Back end (`src/Portal.Api`)**: ASP.NET Core 9 minimal APIs grouped by audience: `PublicEndpoints`, `AuthEndpoints` (auth and learner self-service), `AdminEndpoints` (staff). Services live in `Services/`.
- **Database**: SQL Server through EF Core 9. Schema changes are migrations in `Data/Migrations`; `db/schema.sql` is the same schema as an idempotent script for DBAs.

## Data model

Tables follow BRD §6.3.

| Table | Purpose |
|---|---|
| `Users` | Learners and staff. `Role` is `learner`, `content`, `super` or `coordinator`. Staff have a password hash; learners sign in with emailed one-time codes. |
| `ConsentRecords` | Append-only outreach-consent decisions with the privacy notice version (FR-02.05, FR-12.05). |
| `LoginCodes` | Hashed one-time codes, 15-minute expiry, five attempts. |
| `Resources` | One row per language/format variant. `FamilyId` links variants of the same topic (FR-04.06, FR-08.05). `Language` is the content's own language, separate from interface language (FR-01.07). `RowVersion` guards concurrent edits. |
| `LearningPaths`, `LearningPathItems` | Ordered, curated paths (FR-05.03). |
| `Quizzes`, `Questions`, `QuestionTexts` | One engine for content quizzes and the literacy assessment (`Purpose`). `QuestionTexts` holds each language's wording against one shared answer key (FR-09.08, FR-09.09). |
| `Attempts` | Quiz and assessment results for registered learners; `Purpose` keeps the two apart in reports (FR-06.06). |
| `SavedResources`, `ProgressRecords` | Learner bookmarks and declared progress. |
| `Feedback` | Ratings and comments, stored without a user id. |
| `Requests` | Institutional support requests. |
| `Events` | Anonymous usage events: time, type, resource, registered-or-guest. No user id, IP address or location (NFR-02, FR-10.05). |
| `Audit` | Who did what and when for privileged actions, refused access and publication (FR-08.08, FR-11.04). |
| `Settings` | One JSON document: taxonomies, thresholds, schedules, notice text, email templates (Module 12). |

## Security

- **Authentication**: a signed JWT in an `HttpOnly`, `SameSite=Strict` cookie (`Secure` over HTTPS). Learners: 30 days. Staff: 8 hours. The API keeps no session state.
- **Authorisation**: policies `learner`, `content` (content and super admins), `reports` (all staff), `super`. They are enforced on the server for every `/api/admin` route. Any 401/403 on those routes is written to `Audit` (UAT-11).
- **Passwords**: staff passwords are hashed with ASP.NET Core's `PasswordHasher` (PBKDF2). Learners have no password.
- **Rate limits** per client address: sign-in and requests 10/minute, writes 60/minute, AI drafting 12/minute.
- **Uploads**: extension allow-list, 50 MB limit, server-generated file names, stored outside the web root.
- **Headers**: CSP, `X-Frame-Options: DENY`, `nosniff`, HSTS in production.
- **Secrets**: only through environment variables or untracked files (`.env`, `appsettings.Development.json`).

## AI governance (NFR-09)

`Services/AiDrafter.cs` drafts metadata and quiz questions. With `Ai:ApiKey` set it calls Claude through the official Anthropic C# SDK; without a key it uses a transparent rule-based drafter. In both cases:

- output is stored as a **draft** and labelled with its generator, time and requester;
- a question needs an answer, an explanation and a staff member's confirmation that it was checked against the source before it can be approved;
- drafts produced without source text are flagged as weak evidence;
- learners are only ever served questions with status `approved` in a quiz that staff published;
- editing an approved question returns it to draft; editing the English wording resets translation review.

## Designed for scale

- The API is stateless, so it scales horizontally behind a load balancer.
- `AddDbContextPool` with SQL Server connection resiliency (automatic retry on transient faults).
- Catalogue endpoints are paged, filtered in SQL, covered by indexes, and output-cached for 30 seconds with tag-based eviction when staff change content.
- Usage events go through an in-memory queue and are written in batches, so page views never wait on an insert.
- `/healthz` checks database connectivity for load balancers and orchestrators.

Before a large rollout, do these (also listed in [OPEN-ITEMS.md](OPEN-ITEMS.md)):

1. Move the output cache and settings cache to Redis so all API instances share them.
2. Put uploads in object storage (for example Azure Blob Storage) instead of a volume.
3. Add SQL Server full-text search on `Resources` for title and summary search; the current `LIKE` search is fine for thousands of rows, not millions.
4. Partition or archive `Events` by month, and move analytics queries to a read replica.
5. Run load tests against agreed targets (NFR-06, NFR-08).
