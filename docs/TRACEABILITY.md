# Requirements traceability

Status key: **Done** = implemented and exercised locally. **Partial** = works with the stated limit. **Not built** = Phase 2 or blocked on a decision.

File shorthand: `Public` = `src/Portal.Api/Endpoints/PublicEndpoints.cs`, `Auth` = `AuthEndpoints.cs`, `Admin` = `AdminEndpoints.cs`, `app` = `web/js/app.js`, `admin` = `web/js/admin.js`.

## Module 01: Public portal and multilingual experience

| ID | Status | Where / note |
|---|---|---|
| FR-01.01 | Done | `app` `vHome` |
| FR-01.02 | Done | `web/js/i18n.js`. Urdu and Gujarati wording is a draft that needs native-speaker review |
| FR-01.03 | Partial | RTL for Urdu and Noto fonts for both scripts. Not yet tested on a range of real devices |
| FR-01.04 | Done | Language switcher; remembered in the browser, and in the profile for learners |
| FR-01.05 | Done | All catalogue endpoints are anonymous |
| FR-01.06 | Partial | Responsive layout, keyboard focus styles, labelled controls. No formal WCAG audit yet |
| FR-01.07 | Done | `Resources.Language` is separate from interface language; detail page states the content language |
| FR-01.08 | Not built | P2 |

## Module 02: Registration and profile

| ID | Status | Where / note |
|---|---|---|
| FR-02.01 | Done | "Explore without registering" on the home page |
| FR-02.02 | Done | `Auth` register, verify. Needs SMTP configured to email codes |
| FR-02.03 | Done | Country defaults to a suggestion (Pakistan) and is editable. No location lookup is performed |
| FR-02.04 | Done | `PUT /me`; all optional |
| FR-02.05 | Done | Unchecked by default; `ConsentRecords` stores time and notice version |
| FR-02.06 | Done | Account page |
| FR-02.07 | Done | Guest notices on resource, assessment and My learning pages |
| FR-02.08 | Not built | P2 |

## Module 03: Literacy assessment

| ID | Status | Where / note |
|---|---|---|
| FR-03.01 | Done | Start, skip or leave at any time |
| FR-03.02 | Partial | Nine seeded questions across concepts, practical use and safe use. The blueprint itself awaits approval (OD-04) |
| FR-03.03 | Done | Thresholds in Settings; `PortalSettings.Band` |
| FR-03.04 | Done | Result page: level, strengths, areas to develop, recommendations |
| FR-03.05 | Done | Three language versions share one answer key |
| FR-03.06 | Done | Stored only for signed-in learners; guests are told the result is not kept |
| FR-03.07 | Done | History table with change between attempts |
| FR-03.08 | Not built | P2 |

## Module 04: Discovery and library

| ID | Status | Where / note |
|---|---|---|
| FR-04.01 | Done | `GET /resources?q=` over title, summary, source and tags |
| FR-04.02 | Done | Topic, audience, level, language, format, duration, cost; clear button |
| FR-04.03 | Partial | All formats can be catalogued and opened or downloaded. Learning paths are their own entity. No in-page media player |
| FR-04.04 | Done | Unknown values show as "Not known" |
| FR-04.05 | Done | External resources always open on the provider's site; nothing is embedded or bypassed |
| FR-04.06 | Done | `FamilyId`; unavailable languages are labelled |
| FR-04.07 | Done | Featured and recently added on the home page |
| FR-04.08 | Not built | P2 |

## Module 05: Personalised learning and paths

| ID | Status | Where / note |
|---|---|---|
| FR-05.01 | Done | `RecommendAsync` in `Public`: level, interests, audience, language |
| FR-05.02 | Done | My learning dashboard |
| FR-05.03 | Done | `admin` Learning paths: create, reorder, publish |
| FR-05.04 | Done | Save and declared progress (not started, in progress, completed) |
| FR-05.05 | Done | Nothing is locked |
| FR-05.06 | Done | Preferred language sorts first; a notice shows when none exists |
| FR-05.07 | Not built | P2 |

## Module 06: Quizzes, feedback, outcomes

| ID | Status | Where / note |
|---|---|---|
| FR-06.01 | Done | "Take the quiz" on resources with a published quiz |
| FR-06.02 | Done | Multiple choice, true/false, scenario |
| FR-06.03 | Done | Score, correct answers, explanations |
| FR-06.04 | Done | Rating and comment, stored without identity |
| FR-06.05 | Done | `Attempts`; path completion shown from progress |
| FR-06.06 | Done | `Attempts.Purpose`; separate panels in analytics |
| FR-06.07 | Not built | P2 |

## Module 07: Institutions

| ID | Status | Where / note |
|---|---|---|
| FR-07.01 | Done | "For institutions" in the main navigation |
| FR-07.02 | Done | Institutional flag on resources; upload or link |
| FR-07.03 | Done | Request form with privacy note; reference number; staff inbox |
| FR-07.04 | Partial | Filter by category; audience, topic and language come from the resource. The list of boards is free text, not yet a managed taxonomy |
| FR-07.05 | Not built | P2 |

## Module 08: CMS

| ID | Status | Where / note |
|---|---|---|
| FR-08.01 | Done | Link, file upload, or written in the portal; each creates a draft |
| FR-08.02 | Done | Enforced on the server in `SaveResource` |
| FR-08.03 | Done | `AiDrafter.SuggestMetadataAsync`; labelled and editable. Uses Claude with an API key, else rule-based |
| FR-08.04 | Done | Draft, review, published, unpublished, archived |
| FR-08.05 | Done | "Language variant of" selector |
| FR-08.06 | Done | Same link or title flags a possible duplicate |
| FR-08.07 | Done | Owner, review date, overdue indicators on dashboard and list |
| FR-08.08 | Done | `Audit` rows per resource, shown as change history |
| FR-08.09 | Not built | P2 |
| FR-08.10 | Not built | P2. A single "review" status exists |

## Module 09: AI-assisted quiz authoring

| ID | Status | Where / note |
|---|---|---|
| FR-09.01 | Partial | Drafts from text stored or pasted for the resource. No automatic text extraction from PDFs or slides yet |
| FR-09.02 | Partial | Transcript status is recorded (available, speech-to-text, unsupported). Transcripts must be pasted in; no caption download or speech-to-text service is connected (OD-05) |
| FR-09.03 | Done | Visual-demonstration flag and warning |
| FR-09.04 | Done | Count, difficulty, types, target languages |
| FR-09.05 | Done | Incomplete questions are flagged and cannot be approved |
| FR-09.06 | Done | Source reference field; missing references are pointed out |
| FR-09.07 | Done | Edit, remove, regenerate, approve; only approved questions in a published quiz are served |
| FR-09.08 | Done | Per-language wording with its own review tick; unreviewed wording is not shown to learners |
| FR-09.09 | Partial | One engine and one bank view for both purposes. Reusing a bank question in a second quiz is not built |
| FR-09.10 | Done | Weak-evidence flag plus required "checked against the source" confirmation |
| FR-09.11 | Done | Generator, time, requester, editor, approver stored per question |
| FR-09.12 | Not built | P2 |

## Module 10: Analytics

| ID | Status | Where / note |
|---|---|---|
| FR-10.01 | Done | Period filter; counts of learners, views, opens, searches |
| FR-10.02 | Done | By topic, content language, level, audience; unanswered stays "Not supplied" |
| FR-10.03 | Done | Baseline, follow-up and change, each with sample size |
| FR-10.04 | Done | Ratings, lowest rated, quiz attempts, review backlog |
| FR-10.05 | Partial | By learner-chosen country only. Regions inside a country are not collected |
| FR-10.06 | Done | CSV export, staff roles only, respects the period |
| FR-10.07 | Done | Each panel is labelled with its kind and source |
| FR-10.08 | Not built | P2 |

## Module 11: Administration and access control

| ID | Status | Where / note |
|---|---|---|
| FR-11.01 | Done | Server-side policies in `Program.cs`; refused calls are audited |
| FR-11.02 | Partial | Provision, disable, change role. No self-service password change or reset |
| FR-11.03 | Done | Only super admins manage staff and settings |
| FR-11.04 | Done | `Audit` |
| FR-11.05 | Done | Profile editing; deletion request and processing |
| FR-11.06 | Not built | P2 |

## Module 12: Configuration and integrations

| ID | Status | Where / note |
|---|---|---|
| FR-12.01 | Partial | Topics and tags are editable. Audience segments, levels, formats and languages are fixed in code |
| FR-12.02 | Done | Thresholds, assessment version, review and reassessment schedules; audited |
| FR-12.03 | Partial | Templates are editable. One template per message, not one per language |
| FR-12.04 | Done | Source organisation and link kept on every resource |
| FR-12.05 | Done | Notice version and text; recorded with each consent |
| FR-12.06 | Not built | P2 |
| FR-12.07 | Not built | P2 |

## Non-functional requirements

| ID | Status | Note |
|---|---|---|
| NFR-01 | Partial | Implemented controls are in ARCHITECTURE.md. No penetration test yet |
| NFR-02 | Partial | Minimal data, separate consent, deletion. Retention periods await OD-07 |
| NFR-03 | Partial | Semantic markup, labels, focus styles. No WCAG 2.2 AA audit |
| NFR-04 | Partial | Unicode throughout, RTL. Server error messages are English only |
| NFR-05 | Partial | Responsive CSS; checked at desktop width in a browser, not on a device matrix |
| NFR-06 | Not done | No targets agreed, no load test |
| NFR-07 | Not done | Procedures described in DEPLOYMENT.md; nothing automated |
| NFR-08 | Partial | Stateless API, pooling, caching, batched events. Not load tested |
| NFR-09 | Done | See ARCHITECTURE.md, AI governance |
| NFR-10 | Partial | Link-out only and attribution kept. No takedown workflow |
| NFR-11 | Partial | Logs to stdout; no alerting configured |
| NFR-12 | Partial | Migrations, unit tests, CI workflow. Test coverage is small |
| NFR-13 | Partial | Row versions on resources and questions; edits reset approval and translation review |
| NFR-14 | Not built | P2 |
