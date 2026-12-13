# API reference

Base path `/api`. JSON in and out. Authentication is a cookie set by the sign-in endpoints. Errors return `{ "error": "message" }` with a 4xx status.

## Public (no account needed)

| Method | Path | Purpose |
|---|---|---|
| GET | `/config` | Topics, formats, audiences, levels, thresholds, privacy notice version |
| GET | `/home` | Featured, recently added, counts by audience |
| GET | `/resources` | Catalogue search. Query: `q, topic, aud, level, lang, format, dur, cost, inst, board, pref, page, pageSize` |
| GET | `/resources/{id}` | Resource detail, language variants, whether a quiz exists |
| POST | `/resources/{id}/open` | Records that the external link was opened |
| POST | `/resources/{id}/feedback` | `{ rating 1–5, comment? }` |
| GET | `/resources/{id}/quiz?lang=` | Published quiz questions (no answers) |
| POST | `/resources/{id}/quiz/submit` | `{ lang, answers[] }` returns score, correct answers, explanations |
| GET | `/paths`, `/paths/{id}` | Published learning paths |
| GET | `/assessment?lang=` | Literacy check questions |
| POST | `/assessment/submit` | `{ lang, answers[] }` returns score, band, domain breakdown, recommendations. Stored only for signed-in learners |
| GET | `/recommendations?level=&lang=` | Recommended resources |
| GET | `/boards` | Institutional categories |
| POST | `/requests` | `{ org, purpose, reply }` returns `{ reference }` |
| GET | `/files/{name}` | Download an uploaded file |
| GET | `/healthz` (no `/api` prefix) | Health check |

## Accounts

| Method | Path | Purpose |
|---|---|---|
| POST | `/auth/register` | `{ name, email, country, consent }`, emails a code |
| POST | `/auth/login` | `{ email }`, emails a code (same reply whether or not the account exists) |
| POST | `/auth/verify` | `{ email, code }`, signs in |
| POST | `/auth/staff-login` | `{ email, password }` |
| POST | `/auth/logout` | |
| GET | `/me` | Current user or `{ guest: true }` |
| PUT | `/me` | Profile, preferred language, outreach consent (learner) |
| GET | `/me/dashboard` | Saved items, progress, attempts, recommendations (learner) |
| PUT / DELETE | `/me/saved/{id}` | Save or unsave (learner) |
| PUT | `/me/progress/{id}` | `{ status }` where status is `ip`, `done` or empty (learner) |
| POST | `/me/deletion-request` | Ask for account deletion (learner) |

## Staff (`/admin`)

Role needed: **C** content or super admin, **R** any staff role, **S** super admin only. Every refused call is written to the audit log.

| Role | Method | Path | Purpose |
|---|---|---|---|
| C | GET | `/admin/summary` | Dashboard tiles and attention list |
| C | GET | `/admin/resources`, `/admin/resources/{id}` | All statuses; detail with change history |
| C | POST / PUT | `/admin/resources`, `/admin/resources/{id}` | Create or edit; `go` sets the status; mandatory metadata enforced for review and publish |
| C | POST | `/admin/resources/{id}/feature` | Toggle featured |
| C | POST | `/admin/ai/metadata` | `{ url, text }` returns suggested metadata (draft) |
| C | POST | `/admin/uploads` | Multipart file upload |
| C | POST | `/admin/preview-image` | `{ url }` returns the share-preview image address a page publishes |
| C | POST | `/admin/resources/fetch-images` | Finds preview images for every resource that has a link and no image |
| C | GET / POST / PUT | `/admin/paths`, `/admin/paths/{id}` | Learning paths |
| C | GET | `/admin/quiz/{resourceId}` | Quiz with all questions and translations |
| C | POST | `/admin/quiz/{resourceId}/questions` | Add a manual draft with question type, wording, options, zero-based answer and explanation |
| C | POST | `/admin/quiz/{resourceId}/generate` | Draft questions from source text |
| C | PUT / DELETE | `/admin/questions/{id}` | Edit or remove a question |
| C | POST | `/admin/questions/{id}/approve`, `/unapprove`, `/regenerate` | Human approval workflow |
| C | POST | `/admin/quiz/{resourceId}/publish` | `{ published }` |
| C | GET | `/admin/bank` | Approved question bank |
| C | GET / PUT | `/admin/assessment` | Read or publish the literacy assessment. Submit the current version and complete questions in English, Urdu and Gujarati. Earlier versions remain available for attempts already started. |
| C | GET / PUT | `/admin/requests`, `/admin/requests/{id}` | Institutional requests |
| R | GET | `/admin/analytics?days=`, `/admin/analytics.csv?days=` | Aggregate reports and CSV export |
| S | GET / POST / PUT | `/admin/staff`, `/admin/staff/{id}` | Staff accounts |
| S | GET / POST | `/admin/deletion-requests`, `/admin/deletion-requests/{id}/process` | Learner deletion |
| S | GET | `/admin/audit` | Audit log |
| S | GET / PUT | `/admin/settings` | Taxonomies, thresholds, schedules, notices, templates |
