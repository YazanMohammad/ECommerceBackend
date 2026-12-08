# Explicit ECommerce maintenance

This console references Infrastructure, not the web API. It never starts HTTP hosting and does not load `.env` automatically.

## Build and help (no credentials needed)

```sh
dotnet build tools/ECommerceBackend.Maintenance/ECommerceBackend.Maintenance.csproj --configuration Release
dotnet run --project tools/ECommerceBackend.Maintenance --configuration Release -- --help
```

## Isolated target and server environment

Live operations require an explicit `ECOMMERCE_PROJECT_ID=autumn-dream-40460155` opt-in. Connection configuration is restricted to database `ecommerce` and role `ecommerce_owner`; after connecting, the program verifies `current_database()` and `current_user()` before performing writes. This is an accidental-target safeguard, not a substitute for verifying the endpoint against Neon project metadata and obtaining execution approval.

Supply `DATABASE_URL` (pooled runtime/seed URL), `DIRECT_URL` (direct maintenance URL), and `BootstrapAdmin__Email` / `BootstrapAdmin__Password` through the server process environment. Never put credentials in command arguments, frontend `VITE_*` variables, committed files, or printed logs. The current approved generated settings are in ignored `.env.deployment.local`; the older protected `.env` was not read or changed and must not be silently substituted. No actual connection URI or password belongs in this document.

Once the live execution is approved and the server environment is supplied, the command order is:

```sh
ECOMMERCE_PROJECT_ID=autumn-dream-40460155 dotnet run --project tools/ECommerceBackend.Maintenance --configuration Release -- migrate
ECOMMERCE_PROJECT_ID=autumn-dream-40460155 dotnet run --project tools/ECommerceBackend.Maintenance --configuration Release -- seed
ECOMMERCE_PROJECT_ID=autumn-dream-40460155 dotnet run --project tools/ECommerceBackend.Maintenance --configuration Release -- inspect
```

- `migrate`: uses `DIRECT_URL` preferentially, refuses a pooled migration host, and runs EF migrations only.
- `seed`: requires migrations already applied, uses `DATABASE_URL`, and calls the explicit configured seeder. The merged seeder now preserves existing admin/operator values, repairs missing defaults by natural keys, checks Identity results and transacts the shared relational context. Its offline tests pass, but actual PostgreSQL commit/rollback and rerun verification have not occurred.
- `inspect`: reads applied migration IDs and row counts for tables from the compiled EF model. Identifiers are quoted and not taken from request input. It does not dump users, password hashes, tokens or financial/customer records.

Exit codes: 0 success/help; 1 configuration or operation failure; 2 invalid arguments. Do not infer a successful migration/seed from a build or help response.

## Verification boundary

Seven offline console tests pass: help, missing project opt-in for all three modes, and missing/wrong-target/pooled-migration configuration. These use synthetic configurations rejected before connecting.

Subsequently, the coordinator authenticated the isolated target against Neon metadata, passed the real transaction-isolation test, and successfully ran `migrate` followed by a separate `inspect` process. Readback showed migration `20261103093911_InitialPostgres` and all 21 application tables, each empty. This proves schema application only—not checkout rollback, concurrent inventory protection or seed durability.

The next explicit `seed`/`inspect`/fresh-process-rerun script timed out awaiting separate execution approval and did not run. It was not retried, rephrased or executed through another tool. Fresh execution approval remains required; no administrator/catalog seed or idempotency result should be inferred.
