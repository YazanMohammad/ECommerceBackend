// Browser-only synthetic fixtures; never used by the application or real APIs.
// Reuses the parent's isolated QA installation. Override QA_MODULES if elsewhere.
import { createRequire } from 'node:module';
import { mkdirSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const require = createRequire(`${process.env.QA_MODULES || 'C:/Users/Yzn/AppData/Local/hermes/cache/scratch/depprojects-frontend-qa'}/package.json`);
const { chromium } = require('playwright');
const { default: AxeBuilder } = require('@axe-core/playwright');
const base = process.env.QA_BASE_URL || 'http://127.0.0.1:5182';
const out = process.env.QA_OUTPUT || '.refresh-qa';
mkdirSync(out, { recursive: true });
const product = { id: 1, name: 'QA test product', slug: 'qa-test', categoryName: 'QA category', categoryId: 1, price: 25, sku: 'QA-ONLY', stockQuantity: 4, averageRating: 0, reviewCount: 0, isActive: true, isFeatured: true, shortDescription: 'Synthetic browser test data, not store inventory.', description: 'Synthetic browser test data, not store inventory.', images: [], variants: [] };
const address = { id: 1, fullName: 'QA Test', phone: '0000000000', addressLine1: 'Test address', city: 'Test city', state: 'Test state', postalCode: '00000', country: 'Test country', isDefault: true };
const item = { id: 1, productId: 1, productName: product.name, quantity: 1, productPrice: 25, totalPrice: 25 };
const cart = { id: 1, items: [item], itemCount: 1, subTotal: 25 };
// Orders use numeric enums; dashboard aggregates expose enum names as strings.
const order = { id: 1, orderNumber: 'QA-ONLY', createdAt: '2026-11-03T12:00:00Z', customerName: 'QA Test', totalAmount: 25, itemCount: 1, status: 4 };
const orderItem = { id: 1, productId: 1, productName: product.name, quantity: 1, unitPrice: 25, totalPrice: 25 };
const coupon = { id: 1, code: 'QA-ONLY', discountType: 0, discountValue: 10, maximumDiscountAmount: 12, startDate: '2026-11-01T00:00:00Z', endDate: '2026-12-01T00:00:00Z', timesUsed: 0, isActive: true };
const pageData = (items) => ({ items, totalPages: 1, totalCount: items.length, page: 1, pageSize: 12, hasPrevious: false, hasNext: false });
const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
const results = [], errors = [], dialogs = [];
try {
    for (const width of [1440, 390]) {
        const context = await browser.newContext({ viewport: { width, height: 1000 }, reducedMotion: 'reduce' });
        await context.addInitScript(() => {
            localStorage.setItem('user', JSON.stringify({ email: 'qa@example.invalid', fullName: 'QA Test', roles: ['Admin'] }));
            localStorage.setItem('accessToken', 'synthetic-qa-token');
        });
        const page = await context.newPage();
        page.on('pageerror', (e) => errors.push(String(e)));
        await page.route(`${base}/api/**`, async (route) => {
            const path = new URL(route.request().url()).pathname.replace('/api', '');
            let data = [];
            if (path === '/cart') data = cart;
            else if (path.startsWith('/products/slug/')) data = product;
            else if (path === '/products') data = pageData([product]);
            else if (path === '/categories') data = [{ id: 1, name: 'QA category', slug: 'qa', productCount: 1 }];
            else if (path === '/addresses') data = [address];
            else if (path === '/orders') data = pageData([order]);
            else if (path === '/orders/1') data = { ...order, items: [orderItem], customerEmail: 'qa@example.invalid', shippingAddress: address, subTotal: 25, shippingCost: 0, discountAmount: 0, taxAmount: 0, payment: { method: 4, status: 0, amount: 25 } };
            else if (path === '/coupons') data = pageData([coupon]);
            else if (path === '/users') data = pageData([]);
            else if (path.startsWith('/reviews')) data = pageData([]);
            else if (path === '/settings') data = [{ key: 'storeName', value: 'QA store', group: 'General' }];
            else if (path === '/dashboard/stats') data = { totalRevenue: 25, totalOrders: 1, totalCustomers: 1, totalProducts: 1 };
            else if (path === '/dashboard/revenue-chart') data = { labels: ['2026-11-03'], values: [25] };
            else if (path === '/dashboard/orders-by-status') data = [{ status: 'Delivered', count: 1 }];
            else if (path === '/dashboard/recent-orders') data = [{ orderNumber: order.orderNumber, createdAt: order.createdAt, customerName: order.customerName, totalAmount: 25, status: 'Delivered' }];
            await route.fulfill({ json: { success: true, data } });
        });
        const routes = ['/', '/products', '/products/qa-test', '/cart', '/checkout', '/login', '/register', '/account/orders', '/account/orders/1', '/account/addresses', '/admin', '/admin/products', '/admin/orders', '/admin/categories', '/admin/users', '/admin/reviews', '/admin/banners', '/admin/coupons', '/admin/settings'];
        for (const path of routes) {
            console.log('Checking', width, path);
            await page.goto(base + path);
            await page.getByRole('main').waitFor();
            await page.waitForTimeout(300);
            await page.locator('.spinner').waitFor({ state: 'hidden' });
            assert.equal(new URL(page.url()).pathname, path, 'Route must not silently redirect');
            if (path === '/checkout') {
                await page.getByRole('heading', { name: 'Demo / manual checkout' }).waitFor();
                assert.equal(await page.getByRole('radio').count(), 1);
                assert.equal(await page.getByRole('radio', { name: 'Cash on Delivery (manual)' }).isChecked(), true);
                await page.getByText(/No payment is collected online/).waitFor();
            }
            if (['/account/orders', '/admin/orders'].includes(path)) {
                await page.getByText('Delivered', { exact: true }).waitFor();
                assert.equal(await page.getByText('Invalid Date', { exact: true }).count(), 0);
            }
            if (path === '/account/orders/1') {
                await page.getByText('Cash on Delivery', { exact: true }).waitFor();
                assert.equal(await page.locator('.status-step.current').count(), 1);
                assert.equal(await page.locator('.status-step.completed').count(), 4);
            }
            if (path === '/admin/coupons') await page.getByRole('button', { name: 'Edit QA-ONLY' }).waitFor();
            const dimensions = await page.evaluate(() => ({ viewport: innerWidth, scroll: document.documentElement.scrollWidth, bg: getComputedStyle(document.body).backgroundColor, font: getComputedStyle(document.body).fontFamily }));
            assert.ok(dimensions.scroll <= dimensions.viewport + 1, `${width} ${path} horizontal overflow: ${JSON.stringify(dimensions)}`);
            assert.equal(dimensions.bg, 'rgb(245, 245, 247)');
            if (path.startsWith('/admin')) await page.getByRole('navigation', { name: 'Admin navigation' }).waitFor();
            else await page.getByRole('link', { name: 'Products', exact: true }).waitFor();
            const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).analyze();
            const violations = axe.violations.map(v => ({ id: v.id, impact: v.impact, nodes: v.nodes.map(n => n.target) }));
            results.push({ width, path, ...dimensions, violations });
            writeFileSync(`${out}/results.json`, JSON.stringify({ results, errors }, null, 2));
            if (['/products', '/login', '/checkout', '/admin'].includes(path)) await page.screenshot({ path: `${out}/${width}-${path.slice(1) || 'home'}.png`, fullPage: true });
        }
        for (const [path, action] of [['/admin/products', 'Add Product'], ['/admin/categories', 'Add Category'], ['/admin/banners', 'Add Banner'], ['/admin/coupons', 'Add Coupon'], ['/account/addresses', 'Add Address'], ['/admin/orders', 'Manage']]) {
            await page.goto(base + path);
            const opener = page.getByRole('button', { name: action, exact: true });
            await opener.click();
            const dialog = page.getByRole('dialog');
            await dialog.waitFor();
            assert.equal(await page.evaluate(() => document.querySelector('[role=dialog]').contains(document.activeElement)), true);
            const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).analyze();
            assert.equal(axe.violations.length, 0, `Dialog accessibility: ${path} ${JSON.stringify(axe.violations.map(v => v.id))}`);
            await page.keyboard.press('Escape');
            await dialog.waitFor({ state: 'hidden' });
            assert.equal(await opener.evaluate(el => el === document.activeElement), true);
            dialogs.push({ width, path, keyboardAndAxe: 'passed' });
        }
        // Actual native keyboard activation on the refreshed controls.
        await page.goto(base + '/products');
        const filter = page.getByRole('button', { name: /QA category/ });
        await filter.focus(); await page.keyboard.press('Enter');
        await page.waitForURL('**/products?categoryId=1&page=1');
        await context.close();
    }
    writeFileSync(`${out}/results.json`, JSON.stringify({ results, dialogs, errors }, null, 2));
    console.log(JSON.stringify({ routeChecks: results.length, dialogChecks: dialogs.length, overflowFailures: 0, pageErrors: errors, accessibilityFindings: results.filter(r => r.violations.length).map(r => ({ width: r.width, path: r.path, violations: r.violations })) }, null, 2));
    assert.equal(errors.length, 0);
    assert.equal(results.filter(r => r.violations.some(v => v.impact === 'critical' || v.impact === 'serious')).length, 0, 'Serious/critical axe findings');
} finally { await browser.close(); }
