// Captures the Upwork portfolio screenshots from a running OpsDesk (default http://localhost:5080).
// Usage (from this folder):  npm i playwright && npx playwright install chromium && node take-screenshots.mjs
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';

const base = process.env.OPSDESK_URL ?? 'http://localhost:5080';
const out = new URL('../../docs/screenshots/', import.meta.url).pathname;
mkdirSync(out, { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1600, height: 1000 }, deviceScaleFactor: 1 });
const shot = async (name) => { await page.waitForTimeout(800); await page.screenshot({ path: `${out}${name}.png` }); console.log('saved', name); };

await page.goto(`${base}/login`);
await shot('01-login');
await page.fill('input[name=password]', 'Demo#2026');
await page.click('button:has-text("Sign in")');
await page.waitForURL(`${base}/`);
await page.waitForSelector('canvas');
await shot('02-dashboard');

await page.goto(`${base}/orders`);
await page.waitForSelector('tbody tr');
await shot('03-orders-grid');
await page.click('tbody tr >> nth=0');
await page.waitForSelector('text=Status');
await shot('04-order-detail');

await page.goto(`${base}/products`);
await page.check('input[type=checkbox]');
await page.waitForSelector('tbody tr');
await shot('05-products-low-stock');

await page.goto(`${base}/reports`);
await page.waitForSelector('tbody tr');
await shot('06-reports');

await page.goto(`${base}/users`);
await page.waitForSelector('tbody tr');
await shot('07-users-roles');

await page.goto(`${base}/audit`);
await page.waitForSelector('tbody tr');
await shot('08-audit-log');

await page.goto(`${base}/swagger`);
await page.waitForSelector('.opblock');
await shot('09-swagger');

await browser.close();
