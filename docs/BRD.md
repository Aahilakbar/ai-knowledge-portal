# Business Requirements Document (BRD)
## Pakistan AI Knowledge & Literacy Portal

| Document control | Value |
|---|---|
| Version | 1.1 — Screen mockup references added |
| Status | Draft for stakeholder review; module structure frozen |
| Date | 31 October 2026 |
| Sponsor | Pakistan AI Task Force |
| Intended repository path | `docs/BRD.md` |
| Requirement convention | `FR-MM.NN`, `NFR-NN`, `INT-NN`, `DATA-NN` |

> **Baseline note:** The twelve functional modules in §5 are frozen for BRD v1.0. Individual requirements, priorities, and acceptance criteria remain subject to formal review and change control. Proposed design choices and unresolved decisions are identified explicitly; they are not represented as approved policy.

## 1. Executive Summary

The Pakistan AI Knowledge & Literacy Portal will be a mobile-first, multilingual, self-service learning platform for members of the Jamat and institutional stakeholders. It will curate trusted AI educational resources, assess baseline AI literacy, recommend relevant learning, support learning pathways, and measure progress over time. Content administrators will maintain a multilingual library and use AI-assisted tools to extract resource metadata and generate draft quizzes from supported source material, subject to human approval.

The portal supports the Pakistan AI Task Force's AI-literacy workstream and offers reusable learning material for institutions. It is intended to be lightweight and accessible rather than a full learning management system (LMS) at launch.

## 2. Business Objectives and Outcomes

| ID | Objective | Indicative measure (targets TBD) |
|---|---|---|
| BO-01 | Improve access to practical, trustworthy AI literacy material | Unique visitors; content reach by language and region |
| BO-02 | Serve learners with different backgrounds and starting knowledge | Usage by voluntarily supplied audience segment and literacy level |
| BO-03 | Enable measurable improvement in AI literacy | Baseline versus follow-up assessment performance |
| BO-04 | Reduce effort to curate and maintain content | Average administration time per resource; review backlog |
| BO-05 | Support English, Urdu and Gujarati audiences | Resource and interface availability by language |
| BO-06 | Support institutions with reusable training materials | Downloads, resource usage and institutional requests |
| BO-07 | Share and reuse suitable global AI learning resources | Approved resources linked to Global AI Task Force sources |

Metrics must be aggregated and privacy-conscious; numerical targets will be set after pilot baselining.

## 3. Scope

### 3.1 In scope
- Public browsing and discovery without mandatory registration.
- Optional learner accounts, profiles, preferences and consent.
- Baseline and follow-up AI literacy assessments.
- Curated multilingual resource catalog and learning paths.
- Content-specific quizzes, feedback, progress and learning outcomes.
- Institutional resources and support requests.
- CMS with file upload, external links and AI-assisted metadata extraction.
- AI-assisted, source-grounded quiz authoring and human approval.
- Analytics, reporting, access control, administration and configuration.
- English, Urdu and Gujarati interface and resource-language metadata.

### 3.2 Out of scope for initial MVP
- Full LMS functions such as instructor-led class management, fees, grading transcripts and formal certification.
- Automatic production-quality translation/dubbing of all external learning materials.
- Guaranteed access to or ingestion of protected third-party video content.
- Direct modification of the Jamatkhana Utilization System (future integration only).
- Public community forums or social networking.

### 3.3 Target audiences
Youth and students; working professionals; entrepreneurs and small-business owners; parents and families; seniors; institutional staff and volunteers; educators and facilitators. These are broad configurable segments, not exhaustive or mutually exclusive categories.

## 4. Stakeholders, Roles and Principles

| Role | Responsibilities |
|---|---|
| Visitor / guest | Explore public resources, optionally complete non-persistent activities |
| Registered learner | Maintain profile, save resources, track progress and reassess |
| Institutional user | Find training packs and submit requests |
| Content administrator | Ingest, classify, translate/link variants, review and publish resources and quizzes |
| Super administrator | Manage administrators, roles, taxonomies, integrations and system configuration |
| National/regional coordinator | View appropriately scoped aggregate analytics and monitor outreach |
| Platform operator | Maintain security, availability, integrations and operational controls |

**Design principles:** mobile-first; accessible; low-friction participation; privacy by design; language inclusivity; human-reviewed AI outputs; source traceability; reusable content; modular architecture; progressive rollout.

## 5. Frozen Functional Modules and Requirements

**Priority legend:** **MVP** = required for initial launch; **P2** = subsequent phase. **Acceptance criteria** are minimum verifiable outcomes, not exhaustive test cases.

### Module 01 — Public Portal & Multilingual Experience

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-01.01 | MVP | Provide a public landing page describing the portal and its learning offerings. | Landing page displays purpose, browse entry points and accessible navigation. |
| FR-01.02 | MVP | Provide interface localization in English, Urdu and Gujarati. | User can switch language; primary public and learner interface labels display in each language. |
| FR-01.03 | MVP | Support Urdu right-to-left layout and appropriate Gujarati text rendering. | Urdu layouts mirror where appropriate; Gujarati characters display correctly on supported devices. |
| FR-01.04 | MVP | Allow language selection without registration and persist the preference when technically feasible. | A guest can change language; selection survives navigation and, where permitted, return visits. |
| FR-01.05 | MVP | Permit public browsing of eligible content without an account. | Guest can search and open public resources without login. |
| FR-01.06 | MVP | Provide responsive layouts and accessible navigation for mobile and desktop. | Core journeys work on supported screen sizes and with keyboard navigation. |
| FR-01.07 | MVP | Distinguish interface language from the actual language of a learning resource. | An English interface can show a resource correctly labeled “Urdu,” without claiming its media is translated. |
| FR-01.08 | P2 | Offer additional interface languages through configurable language packs. | Administrator can enable an added supported language without redesigning the data model. |

### Module 02 — Learner Registration & Profile

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-02.01 | MVP | Allow visitors to skip registration and explore the portal. | “Explore without registering” is available before profile collection. |
| FR-02.02 | MVP | Provide optional registration with name and email and suitable verification. | Learner can create and verify an account using the approved authentication method. |
| FR-02.03 | MVP | Capture country with an editable suggestion where approximate location is available; do not require precise location. | Country can be manually selected; access is not blocked when location is unavailable. |
| FR-02.04 | MVP | Allow optional profile attributes: age group, background, audience segments and interests. | Learner can save or skip nonessential profile fields. |
| FR-02.05 | MVP | Obtain separate, optional consent for future outreach/contact. | Consent is unchecked by default, timestamped and independently changeable. |
| FR-02.06 | MVP | Permit learners to update profile, preferred language and consent choices. | Updated settings affect subsequent sessions and recommendations. |
| FR-02.07 | MVP | Explain which activities require an account for persistence. | Guest sees clear messaging before attempting to save cross-session progress. |
| FR-02.08 | P2 | Support approved institutional identity integration if later required. | External sign-in can be added without changing learner data ownership. |

### Module 03 — AI Literacy Assessment & Profiling

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-03.01 | MVP | Offer an optional baseline AI literacy assessment. | Learner may start, skip or exit without losing access to the library. |
| FR-03.02 | MVP | Present a manageable question set covering foundational AI concepts, practical use and safe use. | Approved question blueprint and scoring rules are used consistently. |
| FR-03.03 | MVP | Assign a configurable initial literacy band (beginner/intermediate/advanced). | Results follow documented thresholds and display understandable explanations. |
| FR-03.04 | MVP | Present results, strengths, development areas and recommended next resources. | Result screen shows level and relevant suggested learning. |
| FR-03.05 | MVP | Support English, Urdu and Gujarati assessment versions with equivalent intended meaning. | Approved language versions can be selected and are linked to the same assessment blueprint. |
| FR-03.06 | MVP | Store dated results for consenting registered learners to enable comparison. | Authorized learner can see baseline and later scores; guests are not silently identified. |
| FR-03.07 | MVP | Allow follow-up reassessment and compare changes over time. | Two completed attempts show dated comparisons and level changes where applicable. |
| FR-03.08 | P2 | Introduce adaptive assessment or more detailed competency profiles. | Difficulty can vary according to an approved adaptive model. |

### Module 04 — Content Discovery & Learning Library

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-04.01 | MVP | Maintain a searchable catalog of approved resources. | Published resources are discoverable by title, summary and tags. |
| FR-04.02 | MVP | Filter by topic, audience, level, resource language, format and duration where available. | Multiple filters can be applied and cleared. |
| FR-04.03 | MVP | Support video, article/blog, tutorial, external course, slides, document/guide, audio/podcast, quiz/assessment, learning path and external AI tool/website. | Each supported type has an appropriate detail and launch/download behavior. |
| FR-04.04 | MVP | Display title, summary, actual content language, source, duration where known, level and audience. | Detail page distinguishes known metadata from unknown values. |
| FR-04.05 | MVP | Open or embed external resources only where technically and legally permitted. | Unsupported embedding falls back to an external link; no access restrictions are bypassed. |
| FR-04.06 | MVP | Link equivalent learning resources across language variants even if formats differ. | Learner can switch among available variants; unavailable languages are clearly indicated. |
| FR-04.07 | MVP | Provide featured and recently added resource sections. | Admin-designated featured resources appear in public discovery. |
| FR-04.08 | P2 | Support enhanced semantic search and discovery. | Natural-language query returns relevant catalog resources with explainable matches. |

### Module 05 — Personalized Learning & Learning Paths

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-05.01 | MVP | Recommend resources based on selected interests, audience and assessed or self-selected level. | Learner receives recommendations and can still freely browse all public content. |
| FR-05.02 | MVP | Offer a personalized home/dashboard for registered learners. | Dashboard displays recommendations and available progress indicators. |
| FR-05.03 | MVP | Support administrator-curated ordered learning paths containing existing resources. | Admin can create, reorder and publish a multi-resource path. |
| FR-05.04 | MVP | Track saved resources and learner-declared or system-observed progress where meaningful. | Registered learner can save resources and resume supported activities. |
| FR-05.05 | MVP | Allow learners to explore content outside recommendations. | No enforced path restriction for public resources. |
| FR-05.06 | MVP | Prefer the learner’s language when recommending resources while transparently showing alternatives. | Results indicate when preferred-language material is unavailable. |
| FR-05.07 | P2 | Add adaptive recommendations based on quiz results and engagement. | Recommendations adjust based on approved learner signals. |

### Module 06 — Quizzes, Feedback & Learning Outcomes

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-06.01 | MVP | Offer content-linked comprehension quizzes. | Resource detail page can launch its published quiz. |
| FR-06.02 | MVP | Support multiple choice, true/false and scenario-based questions. | Engine renders and scores supported objective question types. |
| FR-06.03 | MVP | Show score, correct answers and explanations after submission according to quiz settings. | Learner sees a result summary and approved explanations. |
| FR-06.04 | MVP | Collect optional content ratings and qualitative feedback. | Learner can submit a rating/comment without being forced to provide personal details. |
| FR-06.05 | MVP | Track quiz attempts and learning-path completion for registered learners. | Authorized learner and aggregate dashboards reflect recorded attempts/completions. |
| FR-06.06 | MVP | Keep content-comprehension quiz results analytically separate from standardized literacy assessments. | Reports distinguish quiz performance from baseline/follow-up literacy metrics. |
| FR-06.07 | P2 | Support richer interactive exercises and practice tasks. | Administrator can publish guided hands-on activities and track outcomes. |

### Module 07 — Institutional Resources & Engagement

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-07.01 | MVP | Provide a dedicated institutional resources section. | Institutional visitors can find a clearly labeled entry point. |
| FR-07.02 | MVP | Publish training packs, facilitator guides, presentation decks and reusable materials. | Approved materials can be browsed and downloaded or opened. |
| FR-07.03 | MVP | Allow users to submit an institutional support/content request. | Request captures purpose and reply details with clear privacy notice. |
| FR-07.04 | MVP | Classify institutional resources by intended board/organization, audience, topic and language. | Administrator can assign and users can filter relevant categories. |
| FR-07.05 | P2 | Offer institutional learning collections and scoped reporting. | Authorized coordinators can view aggregate uptake of assigned collections. |

### Module 08 — Content Management System (CMS)

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-08.01 | MVP | Allow administrators to add resources using external URLs, uploads or native content entry. | Each intake route creates a draft resource. |
| FR-08.02 | MVP | Support metadata: title, summary, format, topic, audience, level, language, duration, source, tags and review date. | Resource cannot publish without designated mandatory metadata. |
| FR-08.03 | MVP | Use AI to suggest metadata from supported accessible source material. | Suggestions are marked as AI-generated and editable before saving. |
| FR-08.04 | MVP | Support draft, review, published, unpublished and archived states. | Only published resources appear in public catalog. |
| FR-08.05 | MVP | Link multiple language variants to a common learning topic/resource family. | Admin can associate English, Urdu and Gujarati variants and edit each independently. |
| FR-08.06 | MVP | Flag likely duplicates using URL and metadata matching. | Admin sees warning and can review before publishing. |
| FR-08.07 | MVP | Provide content ownership, last-reviewed date and review-due indicators. | Dashboard identifies overdue or stale resources. |
| FR-08.08 | MVP | Maintain change history and attribution for edits and publication actions. | Authorized administrator can inspect who changed what and when. |
| FR-08.09 | P2 | Support bulk CSV/Excel import with validation and preview. | Admin can preview import errors and commit valid records. |
| FR-08.10 | P2 | Support editorial approval workflows with multiple reviewers. | Reviewer approval can be required before publication. |

### Module 09 — AI-Assisted Quiz & Assessment Authoring

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-09.01 | MVP | Generate draft quiz questions from approved accessible articles, PDFs, slides, documents and tutorials. | Admin can select resource, generate questions and inspect drafts. |
| FR-09.02 | MVP | Generate draft quizzes from videos using available captions/transcripts or permitted speech-to-text processing. | Video ingestion records whether transcript was available, transcribed or unsupported. |
| FR-09.03 | MVP | Where visual demonstrations materially affect meaning, flag transcript-only analysis as potentially incomplete. | Admin sees limitation and can provide additional source notes or review visuals. |
| FR-09.04 | MVP | Configure number of questions, difficulty, question types and target languages. | Generated draft reflects selected configuration where feasible. |
| FR-09.05 | MVP | Generate proposed correct answers and explanations grounded in source content. | Every generated question has an answer and explanation or is flagged incomplete. |
| FR-09.06 | MVP | Record source references such as timestamps, pages or sections where obtainable. | Admin can inspect references; missing references are visibly identified. |
| FR-09.07 | MVP | Allow admins to edit, remove, regenerate and approve individual questions. | No AI-generated question becomes public without explicit human approval. |
| FR-09.08 | MVP | Support English, Urdu and Gujarati question variants with human review of meaning and answer equivalence. | Approved translations are linked to one question concept and can be independently edited. |
| FR-09.09 | MVP | Maintain a reusable question bank and associate questions with content quizzes or literacy assessments. | Same question engine supports both purposes with separate scoring/reporting configurations. |
| FR-09.10 | MVP | Prevent unsupported factual claims by requiring source-grounding checks and human verification. | Drafts with insufficient evidence are flagged; admin must resolve before approval. |
| FR-09.11 | MVP | Preserve generation provenance, model/version metadata where available, admin edits and approval status. | Audit record can identify source and approving administrator. |
| FR-09.12 | P2 | Support deeper visual video analysis where technology, rights and cost allow. | System can analyze relevant frames and cite source moments, subject to permission. |

### Module 10 — Analytics, Monitoring & Evaluation

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-10.01 | MVP | Report visitors, registered learners, resource views and engagement. | Dashboard displays date-filtered aggregate counts. |
| FR-10.02 | MVP | Report engagement by content language, topic, audience and literacy level where data is available. | Filters work and unknown/unsupplied attributes are not guessed. |
| FR-10.03 | MVP | Report baseline and follow-up literacy results and changes over time. | Dashboard displays comparable assessment cohorts and sample sizes. |
| FR-10.04 | MVP | Report resource feedback, quiz completion and content review backlog. | Administrators can identify popular, poorly rated and stale resources. |
| FR-10.05 | MVP | Support national/regional reporting using voluntarily supplied or appropriately authorized regional data. | Reports do not infer precise location or expose individual identities. |
| FR-10.06 | MVP | Export authorized aggregate reports to CSV or spreadsheet-compatible format. | Export respects role permissions and active filters. |
| FR-10.07 | MVP | Distinguish measured improvement from self-reported satisfaction and raw engagement. | Dashboard labels each metric and its data source. |
| FR-10.08 | P2 | Support cohort analysis and program-specific campaign attribution. | Coordinators can compare approved cohorts over time. |

### Module 11 — User Administration & Access Control

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-11.01 | MVP | Implement role-based access for guest, learner, content admin, super admin and reporting coordinator. | Restricted functions reject unauthorized access server-side. |
| FR-11.02 | MVP | Provide secure administrative sign-in and account lifecycle management. | Admin accounts can be provisioned, disabled and revoked. |
| FR-11.03 | MVP | Apply least-privilege permissions to publication, configuration and reports. | Content admin cannot grant super-admin privileges. |
| FR-11.04 | MVP | Maintain audit logs for privileged changes, access control and publication. | Events record actor, action and timestamp. |
| FR-11.05 | MVP | Allow learner access to and correction of their profile data and requests for deletion, subject to policy. | Approved requests can be processed and tracked. |
| FR-11.06 | P2 | Add scoped regional/institutional administrator roles. | Regional admins can act only within assigned scope. |

### Module 12 — Platform Configuration & Integrations

| ID | Priority | Requirement | Minimum acceptance criterion |
|---|---|---|---|
| FR-12.01 | MVP | Configure topics, audience segments, skill levels, resource types, tags and supported languages. | Super admin can manage taxonomies without code changes. |
| FR-12.02 | MVP | Configure scoring thresholds, assessment settings and review schedules. | Authorized changes take effect with audit history. |
| FR-12.03 | MVP | Provide configurable email templates for account verification and essential notifications. | Messages use approved templates and learner language where available. |
| FR-12.04 | MVP | Support links to approved Global AI Task Force knowledge sources and preserve source attribution. | External resources retain source URL and ownership/attribution. |
| FR-12.05 | MVP | Provide configurable consent and privacy notice versions. | Consent records identify the notice version accepted. |
| FR-12.06 | P2 | Integrate with a future AI-event reporting capability in the Jamatkhana Utilization System, subject to API agreement. | Event references can be exchanged via an approved interface. |
| FR-12.07 | P2 | Support approved analytics, email and identity-provider integrations through documented adapters. | Integrations can be configured and disabled independently. |

## 6. Content Model and Language Requirements

### 6.1 Content types
The initial supported resource types are: video; article/blog; tutorial/how-to; external online course; presentation/slides; document/guide; audio/podcast; quiz/assessment; learning path; and external AI tool/website. Interactive exercises are planned for Phase 2. A **learning path** is a collection of ordered resources rather than a media file.

### 6.2 Language variants
- Interface language and actual content language must be distinct fields.
- A resource family may contain multiple variants, potentially with different formats (e.g., English video, Urdu video, Gujarati article).
- Translated metadata must not imply that the underlying resource has been translated.
- Subtitles and transcripts should be captured when available, with language and provenance.
- Urdu text and navigation require right-to-left support; Gujarati requires tested script/font support.
- Quiz translation requires validation of conceptual equivalence and correct answers, not literal translation alone.

### 6.3 Indicative entities
`User`, `LearnerProfile`, `ConsentRecord`, `AudienceSegment`, `Topic`, `ResourceFamily`, `ResourceVariant`, `MediaAsset`, `LearningPath`, `LearningPathItem`, `QuestionBankItem`, `QuestionTranslation`, `Quiz`, `QuizQuestion`, `AssessmentBlueprint`, `AssessmentAttempt`, `QuizAttempt`, `ProgressRecord`, `ContentFeedback`, `InstitutionalRequest`, `ContentReview`, `AuditEvent`, `Configuration`, `IntegrationConnection`.

## 7. Non-Functional Requirements

| ID | Priority | Requirement / verification approach |
|---|---|---|
| NFR-01 | MVP | **Security:** HTTPS/TLS; secure authentication; server-side authorization; safe upload handling; protection against common web vulnerabilities; secrets not stored in source control. Validate through security testing. |
| NFR-02 | MVP | **Privacy:** collect minimum necessary personal data; separate outreach consent; clear privacy notices; controlled retention and deletion. Verify consent flows and access restrictions. |
| NFR-03 | MVP | **Accessibility:** target WCAG 2.2 AA for key user journeys, including keyboard operation, contrast, labels and screen-reader semantics. Audit representative flows. |
| NFR-04 | MVP | **Localization:** consistent Unicode handling, Urdu RTL, Gujarati rendering, and translated error messages for core journeys. Test across representative browsers/devices. |
| NFR-05 | MVP | **Responsive design:** key learner and admin flows usable on common mobile and desktop sizes. Perform device/browser testing. |
| NFR-06 | MVP | **Performance:** define measurable page-load, search and quiz-response thresholds before UAT based on pilot devices/connectivity. Conduct load tests against approved targets. |
| NFR-07 | MVP | **Reliability:** backups, restore procedures, monitoring, alerting and recovery objectives documented before production. Test restoration. |
| NFR-08 | MVP | **Scalability:** modular services and storage sized for phased regional rollout; capacity targets established from pilot usage. Load-test representative concurrency. |
| NFR-09 | MVP | **AI governance:** AI outputs labeled as drafts; human review required for publication; provenance, model limitations and cost controls recorded. Audit sample generations. |
| NFR-10 | MVP | **Content rights:** respect copyright, third-party terms, embedding rules and transcription permissions. Maintain source attribution and takedown process. |
| NFR-11 | MVP | **Observability:** log application errors, ingestion failures and AI-generation failures without unnecessary personal data. Verify actionable alerts. |
| NFR-12 | MVP | **Maintainability:** version-controlled configuration, documented APIs, automated tests and CI/CD checks. Verify deployment from clean environment. |
| NFR-13 | MVP | **Data integrity:** assessment scoring, quiz approvals and language-variant links must remain consistent across edits. Test concurrency and versioning. |
| NFR-14 | P2 | **Offline/low-bandwidth enhancement:** investigate download-friendly materials and optimized delivery for constrained connectivity. Pilot with representative users. |

## 8. Integrations and External Dependencies

| ID | Dependency / interface | Phase | Notes |
|---|---|---|---|
| INT-01 | External video/content providers | MVP | Access subject to platform APIs, permissions, captions and embed restrictions. |
| INT-02 | AI model services for metadata and quiz drafting | MVP | Provider, hosting, data-processing rules, cost limits and fallback TBD. |
| INT-03 | Speech-to-text/transcript service | MVP | Use only when captions absent and processing permitted; language coverage must be validated. |
| INT-04 | Email delivery provider | MVP | Verification and essential messages; marketing messages require separate consent. |
| INT-05 | Global AI Task Force knowledge resources | MVP | Initially curated links/imports; automated synchronization depends on source access. |
| INT-06 | Jamatkhana Utilization System / AI events | P2 | Interface scope, permissions and data ownership to be agreed. |
| INT-07 | Analytics/reporting tooling | MVP | Must respect consent and privacy requirements. |

## 9. Core Business Processes

### 9.1 Guest learning
Visit portal → choose language → browse/filter → open resource → optionally take content quiz → optionally provide feedback → optionally register to preserve progress.

### 9.2 Registered learner journey
Register/verify → optional profile and outreach consent → optional baseline assessment → view literacy band and recommendations → learn through resources/paths → complete content quizzes → track progress → periodic reassessment.

### 9.3 Content administrator journey
Sign in → submit URL/upload/create content → extract metadata where possible → verify source and language → edit classifications → link language variants → save draft → review/publish → monitor feedback and review dates.

### 9.4 AI-assisted quiz authoring
Select resource → obtain permitted text/transcript and note analysis limitations → configure question count/type/difficulty/languages → generate source-grounded draft questions/answers/explanations → inspect references → edit/regenerate → review language equivalence → approve → publish and link to resource → analyze learner outcomes.

## 10. Monitoring and Evaluation Framework

| Dimension | Example measures | Important interpretation |
|---|---|---|
| Reach | Visitors, registrations, resource views | Reach does not equal learning improvement. |
| Inclusion | Language, broad audience and optional region | Unknown data must remain unknown; avoid profiling from IP. |
| Engagement | Resource opens, completions, quiz participation | External-resource completion may not be reliably observable. |
| Learning | Baseline/follow-up scores, competency changes | Compare consistent assessment versions and comparable cohorts. |
| Quality | Ratings, feedback, stale content, source coverage | Feedback may be affected by participation bias. |
| Operations | Publishing throughput, quiz approval time, AI cost | Monitor human review workload and processing expense. |

Reports should show definitions, date ranges and sample sizes. Any individual-level view requires a documented legitimate purpose and role authorization.

## 11. Assumptions, Constraints and Risks

| ID | Type | Statement / mitigation |
|---|---|---|
| A-01 | Assumption | Initial public resources will be curated and reviewed by authorized content administrators. |
| A-02 | Assumption | Learners can access core browsing without an account; persistent longitudinal progress requires an identified account or other approved mechanism. |
| A-03 | Assumption | Pakistan is an initial geographic focus, but the portal should not hard-code access to Pakistan only. |
| A-04 | Constraint | Video transcription and frame analysis depend on rights, provider capabilities, source quality and cost. |
| A-05 | Constraint | Not every resource will be available in all three languages at launch; availability must be shown accurately. |
| R-01 | Risk | AI-generated quizzes may contain incorrect or unsupported questions; mitigate through grounding, references and human approval. |
| R-02 | Risk | Literal translation may alter meaning; mitigate with language review and question equivalence checks. |
| R-03 | Risk | External links may expire or change; mitigate through review dates and link monitoring. |
| R-04 | Risk | Low-bandwidth users may struggle with videos; mitigate through transcripts, text alternatives and performance optimization. |
| R-05 | Risk | Analytics may overstate literacy gains; mitigate through standardized reassessment and clear metric definitions. |
| R-06 | Risk | Third-party source terms may prohibit copying/transcription; mitigate through provider-specific compliance checks. |

## 12. Open Decisions for Stakeholder Approval

| ID | Decision required | Suggested default, not yet approved |
|---|---|---|
| OD-01 | Portal ownership, legal/privacy controller and hosting jurisdiction | Pakistan AI Task Force to nominate accountable owner and technical operator. |
| OD-02 | Authentication method and guest progress retention | Email verification for accounts; guest progress limited to current session. |
| OD-03 | Content publication governance | One content-admin approval for MVP; multi-reviewer workflow in P2. |
| OD-04 | Exact literacy assessment blueprint, level thresholds and reassessment interval | Pilot-calibrated thresholds; prompt reassessment after approximately three months. |
| OD-05 | Approved AI model, video processing providers and per-resource cost ceilings | Choose after privacy, language and cost evaluation. |
| OD-06 | Minimum language coverage at launch | Localize core interface in all three; publish content progressively with accurate language labels. |
| OD-07 | Data retention, deletion SLAs and consent wording | Formal privacy review before implementation. |
| OD-08 | Regional reporting structure and who can view it | Aggregate, permission-scoped reporting only. |
| OD-09 | Performance, uptime, backup and recovery targets | Set quantified service levels before production UAT. |
| OD-10 | Branding, domain, deployment environment and operational budget | Confirm with sponsoring institutions. |
| OD-11 | Exact MVP release scope and delivery dates | Approve phased implementation plan after technical sizing. |
| OD-12 | Institutional request routing and response ownership | Assign central intake owner and escalation path. |

## 13. Suggested Delivery Phases

### Phase 1 — MVP
Implement all requirements marked **MVP**, with staged internal releases: (1) foundation, authentication, localization and CMS; (2) catalog and learner journeys; (3) assessment engine, learning paths and quiz generation; (4) reporting, security hardening, content seeding and pilot UAT. The sequence is indicative, not a committed schedule.

### Phase 2 — Enhancements
Implement items marked **P2**, including interactive exercises, adaptive recommendations, advanced semantic search, bulk imports, more granular administrative roles and event-system integration. Prioritize based on pilot evidence.

## 14. High-Level Acceptance and UAT Scenarios

| UAT ID | Scenario | Expected result |
|---|---|---|
| UAT-01 | Guest switches between English, Urdu and Gujarati | Core UI translates; Urdu RTL and Gujarati script render correctly. |
| UAT-02 | Guest browses and opens a resource | No account required for public content. |
| UAT-03 | Learner registers without outreach consent | Account works; optional outreach remains disabled. |
| UAT-04 | Learner completes baseline assessment | Correctly scored result and recommendations appear. |
| UAT-05 | Learner returns and takes follow-up assessment | Historical results and comparison are available. |
| UAT-06 | Admin adds English video and Urdu article as language variants | Both are linked and correctly labeled by actual format/language. |
| UAT-07 | Admin generates quiz from a transcript-supported video | Draft questions include proposed answers, explanations and source timestamps where available. |
| UAT-08 | Admin reviews a generated question with weak evidence | Question remains unpublished until corrected/approved. |
| UAT-09 | Learner takes a resource quiz | Score and explanation display; results remain separate from literacy assessment. |
| UAT-10 | Coordinator views reporting dashboard | Aggregate measures appear without unauthorized personal information. |
| UAT-11 | Unauthorized learner attempts admin operation | Server rejects request and records relevant security event. |
| UAT-12 | Resource review date becomes overdue | CMS flags resource for editorial attention. |

## 15. Traceability and Change Control

- Each functional requirement has a stable `FR-MM.NN` identifier tied to the frozen module number.
- Product backlog items, implementation commits, automated tests and UAT cases should reference these IDs.
- Material scope changes require a new BRD version, change description, impact analysis and approval.
- Proposed changes to module boundaries require explicit stakeholder approval; the twelve-module baseline remains unchanged until then.
- Maintain an issue log for open decisions (`OD-xx`) and a separate technical architecture document for technology-specific choices.

## 16. Sign-off (Pending)

| Role | Name | Decision / date |
|---|---|---|
| Pakistan AI Task Force sponsor | TBD | Pending |
| Product owner | TBD | Pending |
| Content/learning lead | TBD | Pending |
| Technology lead | TBD | Pending |
| Privacy/security reviewer | TBD | Pending |

---

## 17. Illustrative UI Screen Mockups

The following are illustrative screen designs for stakeholder review, not final approved specifications. Functional requirements and acceptance criteria in this BRD take precedence if a mockup differs.

| Screen | Preview | Related modules |
|---|---|---|
| Public landing page | in the original BRD repository | 01, 02, 04 |
| Content administration dashboard | in the original BRD repository | 08, 10 |
| Add new content / AI metadata assistance | in the original BRD repository | 08 |
| Initial AI literacy assessment | in the original BRD repository | 03 |
| Assessment results and recommended resources | in the original BRD repository | 03, 05, 06 |

### Screenshot gallery

_Screenshot: Public landing page (see the original BRD repository)._

_Screenshot: Content administration dashboard (see the original BRD repository)._

_Screenshot: Add content screen (see the original BRD repository)._

_Screenshot: AI literacy assessment (see the original BRD repository)._

_Screenshot: Assessment results (see the original BRD repository)._

**End of BRD v1.1 — draft for review.**
