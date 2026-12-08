# Frontend refresh verification

Scope: only this `ecommerce-frontend` directory. No backend, database, migration, deployment, portfolio, parent configuration, or other project changes.

## Implemented

- Explore storefront, Operate admin, Configure forms: #f5f5f7 canvas, white surfaces, #1d1d1f text, #626269 secondary, #0071e3 interaction accent, native Apple/system font stack. No downloaded fonts, proprietary assets, copied branding, or invented inventory/reviews/metrics.
- Replaced dark gradients/glows with generous spacing, restrained headings, quiet product cards, contained images and light tables/forms. Removed unsupported delivery/price guarantees and nonfunctional support links.
- Mobile navigation and catalog filters remain available. Cart, checkout and order-detail columns collapse rather than overflow. Controls have 44px minimum targets, visible focus and reduced-motion handling.
- Added search/cart names, semantic filter/gallery/address buttons, form label associations/autofill, validation announcements, account navigation, skip links, main landmarks, keyboard-scrollable table regions and accessible modal focus/Escape/return-focus behavior.
- Fixed checkout redirecting during render before cart hydration. Existing API modules and business request payloads were preserved.
- Lazy-loaded the dashboard/chart bundle; no chunk warning suppression or TypeScript option changes.

## Actual command results

Baseline:

- `npm ci`: passed; 138 packages installed; audit reported 15 vulnerabilities (1 low, 2 moderate, 12 high).
- `npm run build`: passed (`tsc -b && vite build`), Vite 6.4.1; original main JS 802.50 kB. Existing >500 kB chunk warning was reproduced.

Test-first regressions were run red before their implementation: unlabeled navigation/auth/admin/address controls, non-keyboard catalog/gallery/address selection, missing main/account/admin navigation, checkout loading redirect, and inaccessible category dialogs. New modal test initially also failed module resolution before the component existed; the existing category-dialog regression separately reproduced the missing dialog behavior.

Final clean installation and checks:

- `npm ci`: passed; 202 packages installed; audit reports 14 vulnerabilities (1 low, 2 moderate, 11 high). No force fixes or blanket dependency upgrades.
- `npm test -- --run`: **8 test files passed; 21 tests passed**.
- `npm run build`: passed; **2303 modules transformed**. Output: main JS **379.75 kB** (112.67 kB gzip), lazy dashboard JS **426.71 kB** (115.19 kB gzip), CSS **20.48 kB** (4.72 kB gzip). No chunk-size warnings.
- `git diff --check`: passed with no output.
- `node scripts/verify-refresh.mjs`: passed using real headless Chrome, Playwright 1.56.1 and axe-core/playwright 4.11.0 from the parent's isolated QA installation. **38 route checks** (19 routes at 1440px and 390px), **12 dialog checks**, **0 document overflow failures**, **0 page exceptions**, **0 axe findings** for WCAG 2 A/AA and WCAG 2.1 AA tags in those checked states. Keyboard filter activation and dialog focus/Escape/restoration also passed. Screenshots reviewed for desktop catalog, mobile checkout and mobile admin.

Browser fixtures are explicitly synthetic and confined to the verification script's `/api/**` interception. They are not bundled into the storefront. Tests did not contact, start, seed, or migrate the backend. This verifies rendering, routing, controls and accessibility, not a live end-to-end purchase/payment/database flow. Empty chart fixtures are not real analytics.

## Failures encountered and resolved

- Initial browser harness glob also intercepted source modules under `/src/api/`; narrowed interception to the origin's `/api/**` URLs.
- Mobile order detail overflowed at 612px in a 390px viewport; replaced its fixed inline columns with the responsive checkout layout.
- axe caught blue text against light gray/pale-blue surfaces, auth inline links distinguished only by color, and a non-focusable scrollable table. Corrected surfaces/link decoration/table focus rather than suppressing axe rules.
- Browser routing revealed checkout could silently redirect to cart before hydration; reproduced with a failing test and repaired loading/empty behavior.
- An additional `npm ci` while Vite was running failed with Windows EPERM locking `esbuild.exe`. Stopped only this frontend's discovered Vite/esbuild processes and reran clean install, tests, build and diff check successfully. The process-management kill tool timed out; exact owned PIDs were then discovered and stopped through PowerShell. No preview server is intentionally left running.
- Early Vitest 3 installation introduced audit-critical transitive packages; replaced it with pinned Vitest 5.1.0. Final audit still has the dependency findings listed above. npm also warns about existing esbuild install-script approval policy and deprecated transitive whatwg-encoding; build/tests work without bypassing either policy or checks.

## Preview / repeat

```sh
npm run dev -- --host 127.0.0.1 --port 5182 --strictPort
# or, after building:
npm run preview -- --host 127.0.0.1 --port 4182 --strictPort
```

Live content requires the existing API backend; it was deliberately not started. Dev proxy remains unchanged at localhost:5261.

Browser check against a running dev/preview server:

```sh
QA_BASE_URL=http://127.0.0.1:5182 node scripts/verify-refresh.mjs
```

The browser script defaults to the parent's QA installation at `C:/Users/Yzn/AppData/Local/hermes/cache/scratch/depprojects-frontend-qa`; set `QA_MODULES` to a different installation when needed. Generated screenshots/results are under ignored `.refresh-qa/`.

## Exact source files changed/created

```text
.gitignore
FRONTEND_REFRESH.md
index.html
package.json
package-lock.json
vitest.config.ts
scripts/verify-refresh.mjs
src/App.tsx
src/index.css
src/Layout.test.tsx
src/test/setup.ts
src/components/Footer.tsx
src/components/Navbar.tsx
src/components/Navbar.test.tsx
src/components/ProductCard.tsx
src/components/Modal.tsx
src/components/Modal.test.tsx
src/pages/Home.tsx
src/pages/Products.tsx
src/pages/Products.test.tsx
src/pages/ProductDetail.tsx
src/pages/Cart.tsx
src/pages/Checkout.tsx
src/pages/CheckoutLoading.test.tsx
src/pages/Login.tsx
src/pages/Register.tsx
src/pages/Auth.test.tsx
src/pages/FormAccessibility.test.tsx
src/pages/ShoppingAccessibility.test.tsx
src/pages/account/Addresses.tsx
src/pages/account/Orders.tsx
src/pages/account/OrderDetail.tsx
src/pages/admin/AdminLayout.tsx
src/pages/admin/Dashboard.tsx
src/pages/admin/AdminProducts.tsx
src/pages/admin/AdminOrders.tsx
src/pages/admin/AdminCategories.tsx
src/pages/admin/AdminUsers.tsx
src/pages/admin/AdminReviews.tsx
src/pages/admin/AdminBanners.tsx
src/pages/admin/AdminCoupons.tsx
src/pages/admin/AdminSettings.tsx
```

No commit, push or deployment performed.

## Post-audit API contract corrections (2026-11-03)

This follow-up supersedes the original 21-test results above, while retaining the redesign and accessibility changes.

- Coupons consume the paginated `items` envelope and use `maximumDiscountAmount`. Date-only selections are serialized as UTC instants; editing an unrelated field preserves an existing timestamp.
- Orders use the shared seven-value enum, including Delivered=4, Cancelled=5 and Refunded=6; customer/admin views now consume `createdAt` and `payment.method`.
- Dashboard consumers match status strings, recent-order records without an `id`, and revenue `{ labels, values }`.
- Checkout offers only cash on delivery and explicitly says demo/manual, no online payment collected, and **Place Demo Order**. Backend payment-method rejection remains an unfinished release gate; the UI restriction is not server-side enforcement.

Coordinator rerun: `npm test -- --run` passed **48 tests in 11 files**; `npm run build` passed TypeScript/Vite with 2305 modules. Output main JS 380.62 kB (113.07 kB gzip), dashboard JS 426.75 kB (115.18 kB gzip), CSS 20.48 kB (4.72 kB gzip).

The follow-up browser evidence at `.refresh-qa/contracts/results.json` was independently parsed: **38 route checks, 12 successful keyboard/axe dialog checks, no reported page errors, route accessibility violations or horizontal overflow**. Those are synthetic API fixtures, not a live-backend result. The temporary QA preview on port 5184 was stopped after verifying its exact project/command ownership, and the port was read back closed. Original project previews were not stopped.

Additional paths beyond the original refresh manifest:

```text
src/api/coupons.ts
src/api/dashboard.ts
src/types/index.ts
src/types/orderPresentation.ts
src/pages/OrderContracts.test.tsx
src/pages/CheckoutManual.test.tsx
src/pages/admin/AdminCoupons.contract.test.tsx
```

Existing checkout/account/admin pages, form-accessibility fixtures and the browser verification script were also updated. No backend/cloud/database action, credential change or deployment was part of this frontend follow-up.

Further coordinator regression: the existing `FreeShipping=2` coupons were mislabeled as fixed discounts and missing from the editor's type options. A failing DOM test reproduced that mismatch; enum-based presentation/options now preserve the correct type. Latest rerun: **49 tests / 11 files passed**, TypeScript/Vite build passed (main JS 380.96 kB / 113.19 kB gzip). The prior fixture-browser evidence predates this small correction and was not rerun for it.
