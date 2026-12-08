# ECommerceBackend — Neon conversion and deployment

## Current verified state

- Isolated Neon project: `depprojects-ecommerce` / `autumn-dream-40460155`, organization `org-calm-resonance-61031565`; PostgreSQL 17, `aws-eu-central-1`, fixed 0.25 CU, provider-default suspension retained.
- Database `ecommerce`, role `ecommerce_owner`. ChatApp, pre-existing `Yzn` resources and portfolio were not changed.
- The coordinator verified the direct endpoint against authenticated Neon metadata before accessing PostgreSQL.
- **Real transaction-isolation test: 1 passed, 0 failed/skipped.** This proves the actual unit-of-work callback uses a serializable PostgreSQL transaction, not checkout rollback, inventory concurrency or restart durability. Evidence: `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/ecommerce-verification/live/live-transaction.trx`.
- **Migration `20261103093911_InitialPostgres` applied successfully.** A separate `inspect` process read back that exact migration and **all 21 application tables, each empty**. This is actual schema application/readback, not only generated SQL.
- **No seed has run.** The separate execution request for explicit seed/inspect/rerun timed out; the whole script did not execute and was not retried, rephrased or routed through another tool. Administrator/catalog creation and seed-rerun durability remain pending.
- No ECommerce commit, push, Render service or Netlify production deployment has occurred in this phase.

## Server-only secrets

The file reader denied the existing protected `.env`; it was not read or changed. Authorized Neon CLI lookups instead retrieved this isolated project's URIs privately for direct environment injection, without printing values.

The user explicitly chose administrator email **`yazan.b.n@gmail.com`** and approved fresh secret generation. Fresh pooled/direct URIs, signing key and bootstrap settings were saved successfully in **ignored `.env.deployment.local`**, after verifying its Git ignore rule. This is the intended deployment configuration; do not silently substitute the older `.env`. No administrator exists in the database yet. Render environment configuration has not been performed.

Never commit, publish, download through chat or copy these secret files into the frontend. Never use `VITE_*` for server secrets. .NET does not load the root files automatically; use private maintenance/server process environments and Render's server environment. No URI, password, signing key or token was displayed.

## Implemented and verified offline

- Npgsql-only runtime through `DATABASE_URL`, verified TLS, bounded ten-connection pool; no SQL Server fallback.
- Archived SQL Server migration/designer/snapshot outside compiled source. PostgreSQL structural comparison matched 21 tables, 211 columns, 21 primary keys, 25 foreign keys and 38 indexes. Design-time scaffolding does not host the API.
- Explicit maintenance console (`migrate`, `seed`, `inspect`), no HTTP hosting or automatic `.env` loading; project/database/role guards, connected-identity readback and direct-host migration requirement. Seven offline console guard tests pass.
- API startup never migrates/seeds; legacy Blazor pages/circuit are Development-only; production uses React admin. `/health` is liveness, not database readiness.
- Production DB/signing configuration guards, committed credential defaults removed, configured bootstrap credentials and Identity policy validated before seed DB access.
- Auth current-role/security-stamp checks, inactive-user refresh rejection, lockout/session revocation, failed Identity-result propagation.
- Request validation including inherited DTOs, UTC date-only/offset-free semantics and explicit-instant preservation; string-token guard rejects incorrect timestamp token types with `JsonException`.
- Cart quantity/overflow, product/variant ownership/availability, aggregate inventory, effective-price and orphan-row safeguards. Serializable checkout callback and bounded conflict retries.
- Manual/demo cash-on-delivery only, unsupported payment methods rejected server-side; no online payment provider configured.
- Seeder preserves existing admin/security/operator values, rejects non-admin collisions, checks Identity results, repairs defaults by natural keys, and uses a shared relational transaction. These are offline behavioral results, not live seed proof.
- Safe approved-review average and tested category depth cap; the latter is not package-wide advisory remediation.

## Test and review evidence

- **172 offline backend tests passed together, 0 failed/skipped**, explicitly excluding the opt-in live transaction method. Evidence: `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/ecommerce-verification/offline-post-review/offline-post-review.trx`.
- **49 frontend tests / 11 files and production build passed**. Synthetic browser evidence: 38 routes/12 dialogs, no recorded page errors, route axe violations or overflow. This does not prove live backend behavior.
- Release solution build: zero errors, inherited AutoMapper advisory warnings; existing development-only MudBlazor warnings remain.
- Original 31-file independent review (`deleg_1843bf13`) found one converter exception-type issue, no security concerns. Five direct regressions reproduced it; HTTP probes already returned correct 400 responses, so the speculative HTTP 500 was not reproduced.
- Independent delta review (`deleg_265c10cc`) passed the converter/test/documentation fix without concerns. All 32 original/delta file hashes matched at acceptance, recorded in `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/depprojects-deployment-review/commerce-5eccd425aff7465aad8421102b9bf7a2/accepted-review.json`.
- Subsequent status-doc changes and the new `tests/ECommerceBackend.Infrastructure.Tests/LivePostgresCommerceTests.cs` are outside that accepted snapshot. The three opt-in tests cover post-save rollback, synchronized final-stock checkout and recreated-context/physical-connection durability (not an OS/database restart). The coordinator read the complete file, found no matches in the narrow credential/schema-reset/raw-delete/secret-read static scan, verified all 31 previously reviewed non-documentation file hashes unchanged, and freshly reran **172 offline tests, all passed, none skipped**, with every live test explicitly excluded. Evidence: `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/ecommerce-verification/live-harness-review/offline-with-live-harness.trx`. An initial offline run hung; only its verified abandoned process tree was terminated, and a bounded diagnostic rerun passed without reproducing it. Independent source-only review of the new harness **failed** (`deleg_9f6f6dbc`): a project-ID environment label plus matching database/role was insufficient to bind the connection URI to the authorized project. No new live test has run. The coordinator reread authenticated Neon metadata and verified the exact direct endpoint, then added five constructor-only synthetic-URI regressions: **3 expected rejection cases failed, 2 valid-host cases passed**. This reproduced the gap without opening any database connection. A third-party, file-bounded correction (`deleg_2a77a2f4`) now enforces the exact provider-verified direct host before any connection and limits durability wording to recreated scopes/connections within one process. The focused five guards passed, and the coordinator reran **177 offline tests together: all passed, none skipped**, with every live PostgreSQL method excluded. Final evidence: `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/ecommerce-verification/live-harness-review/offline-target-guard-final.trx`. Final independent review passed (`deleg_19c83ae8`), with no security concerns or logic errors. The coordinator verified that both current file hashes still match the reviewed snapshot and revalidated the 177-pass TRX. Accepted evidence: `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/ecommerce-verification/live-harness-review/accepted-target-guard-review.json`. Ambiguous setup-commit recovery and cleanup-error masking remain non-blocking review limitations, not verified recovery guarantees. No new live tests or seed execution occurred; source review does not reopen the separate live-execution gate.

## Remaining gates

1. Fresh separate execution approval for explicit seeding, count inspection and fresh-process rerun. Do not silently retry the latest blocked seed script.
2. Real PostgreSQL checkout rollback, concurrent inventory protection, restart/session/order persistence and exact-fixture cleanup. Never reset the database or delete unrelated rows.
3. Deployment configuration, reviewed commit/push as `YazanM <yazan.b.n@gmail.com>`, Render API and Netlify frontend deployment, production browser/API verification.
4. Remaining risks: inherited AutoMapper 12.0.1 high-severity uncontrolled-recursion advisory (category depth limit is only a narrow mitigation); no unapproved paid license/major upgrade/forced dependency change. Refresh storage remains single-session/plaintext rather than a hashed multi-session redesign.

ECommerce is not complete. Do not move to Zaka until its remaining gates are satisfied.

