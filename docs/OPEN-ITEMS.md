# Open items

## Needed before real users

1. **Production hosting and domain** (OD-01, OD-10). Only a shared test server is running (see DEPLOYMENT.md); it has no backups, no verified email and a temporary address.
2. **Email provider** (INT-04). Set the `Smtp__*` settings. Until then verification codes are only written to the server log.
3. **Language review** (R-02). Urdu and Gujarati interface text, the literacy check and the sample guide were drafted without native-speaker review.
4. **Literacy blueprint and thresholds** (OD-04). The nine questions and the 45% / 78% bands are a starting point, not a calibrated instrument.
5. **Privacy notice, retention and deletion SLAs** (OD-07). The notice text in Settings is a placeholder.
6. **Security review and load test** (NFR-01, NFR-06, NFR-08).
7. **Accessibility audit** against WCAG 2.2 AA (NFR-03).
8. **Staff password reset.** Today a super administrator must disable and re-provision an account.

## Catalogue data to check

The recommended-learning list was imported as supplied. Two things were flagged automatically:

- Two links are not valid web addresses, so those resources were imported as drafts: "IBM – Generative AI for Data Scientists" and "MLOps – Machine Learning Operations".
- "BCS – Essentials Certificate in AI" and "UNITAR – AI & Professional Skills" share the same link, so the second is marked as a possible duplicate.

A content administrator should also review rows where the stated audience looks mismatched with the title (for example "Wharton – AI for Business" listed for middle and high school educators).

## Scaling work (before a large rollout)

- Shared Redis cache for output caching and settings across API instances.
- Object storage for uploads.
- SQL Server full-text search for the catalogue.
- Partition or archive the `Events` table; run analytics on a read replica.

## Not built (Phase 2 in the BRD)

Extra interface languages (FR-01.08), institutional sign-in (FR-02.08), adaptive assessment (FR-03.08), semantic search (FR-04.08), adaptive recommendations (FR-05.07), interactive exercises (FR-06.07), institutional collections (FR-07.05), bulk import (FR-08.09), multi-reviewer approval (FR-08.10), visual video analysis (FR-09.12), cohort analysis (FR-10.08), regional admin roles (FR-11.06), Jamatkhana system integration (FR-12.06), integration adapters (FR-12.07), offline support (NFR-14).

Also not connected: automatic caption download and speech-to-text for videos (FR-09.02), and text extraction from uploaded PDFs and slides (FR-09.01). Staff paste the text in for now.
