// Phase 2 probe: deck 1 spawns hostiles; jump into the fight (K), put real
// bolts into the nearest one (G) until it dies — credits must flow — and
// take real return damage. All against the WebGL build.
import { chromium } from 'playwright-core';

const url = process.argv[2] || 'http://localhost:8777/?probe=1';
const CHROME = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const shots = '/private/tmp/claude-501/-Users-maxlirio/33a98fb9-a2a7-4deb-966e-83c1aaf2b306/scratchpad';

const browser = await chromium.launch({ executablePath: CHROME, headless: true,
  args: ['--use-angle=swiftshader', '--enable-webgl', '--no-sandbox'] });
const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
page.on('pageerror', (e) => { const s = String(e); if (!/pointer lock/i.test(s)) console.log('[pageerror]', s.slice(0, 220)); });

const probe = () => page.evaluate(() => window.__probe || null);
async function until(desc, fn, timeoutMs = 60000) {
  const t0 = Date.now();
  while (Date.now() - t0 < timeoutMs) {
    const p = await probe();
    if (p && fn(p)) return p;
    await page.waitForTimeout(600);
  }
  console.log('TIMEOUT: ' + desc, JSON.stringify(await probe()));
  await page.screenshot({ path: shots + '/combat_timeout.png' });
  await browser.close(); process.exit(1);
}

await page.goto(url, { waitUntil: 'load', timeout: 60000 });
const boot = await until('boot', () => true, 240000);
console.log('BOOTED', JSON.stringify(boot));
const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {}
await page.waitForTimeout(800);

await page.keyboard.press('v'); // the bridge is safe — fight at the Space Port
await page.waitForTimeout(1200);
const start = await probe();
console.log('start', JSON.stringify(start));

await page.keyboard.press('k'); // into the fight
await page.waitForTimeout(900);
const near = await until('teleported near a hostile', (p) => p.nearDist > 0 && p.nearDist < 12, 15000);
console.log('near hostile', JSON.stringify(near));
await page.screenshot({ path: shots + '/combat_face.png' });

// pour bolts into it until the kill registers
let killed = null;
for (let i = 0; i < 60 && !killed; i++) {
  await page.keyboard.press('g');
  await page.waitForTimeout(650);
  const p = await probe();
  if (p && (p.enemies < start.enemies || p.credits > 0)) killed = p;
}
if (!killed) { console.log('NO KILL', JSON.stringify(await probe())); await browser.close(); process.exit(1); }
console.log('KILL', JSON.stringify(killed));
await page.screenshot({ path: shots + '/combat_kill.png' });

// the deck shoots back — wait until we have actually been hurt
const hurt = await until('took return damage', (p) => p.hp < 115, 45000);
console.log('hurt', JSON.stringify(hurt));

const fin = await probe();
const checks = {
  'hostiles spawned': start.enemies > 0,
  'closed to contact (K)': near.nearDist < 12,
  'bolt kill registered': killed.enemies < start.enemies,
  'credits paid out': killed.credits > 0 || fin.credits > 0,
  'enemy damage lands on player': hurt.hp < 115 && hurt.hp > -50,
  'still alive or reprinted': fin.hp > 0,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'COMBAT PROBE PASSED' : 'COMBAT PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
