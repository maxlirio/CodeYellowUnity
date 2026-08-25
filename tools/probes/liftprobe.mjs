// Phase 1 probe: spawn on deck 1, teleport to the lift lobby (T), call the
// lift (E), walk in on W, ride — verify the deck SWAPS while sealed — walk
// out on the new deck, doors close behind. All against the real WebGL build.
import { chromium } from 'playwright-core';

const url = process.argv[2] || 'http://localhost:8777/?probe=1';
const CHROME = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const shots = '/private/tmp/claude-501/-Users-maxlirio/33a98fb9-a2a7-4deb-966e-83c1aaf2b306/scratchpad';

const browser = await chromium.launch({
  executablePath: CHROME, headless: true,
  args: ['--use-angle=swiftshader', '--enable-webgl', '--no-sandbox', '--window-size=1280,800'],
});
const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
page.on('pageerror', (e) => { const s = String(e); if (!/pointer lock/i.test(s)) console.log('[pageerror]', s.slice(0, 220)); });
page.on('console', (m) => { const t = m.text(); if (/exception|abort/i.test(t) && !/pointer lock/i.test(t)) console.log('[console]', t.slice(0, 220)); });

const probe = () => page.evaluate(() => window.__probe || null);
async function until(desc, fn, timeoutMs = 90000) {
  const t0 = Date.now();
  while (Date.now() - t0 < timeoutMs) {
    const p = await probe();
    if (p && fn(p)) return p;
    await page.waitForTimeout(700);
  }
  const last = await probe();
  console.log('TIMEOUT waiting for: ' + desc, JSON.stringify(last));
  await page.screenshot({ path: shots + '/lift_timeout.png' });
  await browser.close();
  process.exit(1);
}

console.log('loading', url);
await page.goto(url, { waitUntil: 'load', timeout: 60000 });
const boot = await until('boot', () => true, 240000);
const target = boot.floor + 1; // the run starts on the bridge now
console.log('BOOTED', JSON.stringify(boot));

const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {}
await page.waitForTimeout(1000);

const spawn = await until('spawn grounded', (p) => p.grounded, 30000);
console.log('spawn ok', JSON.stringify(spawn));

await page.keyboard.press('t'); // to the lift lobby
await page.waitForTimeout(1200);
const atLift = await probe();
console.log('at lift', JSON.stringify(atLift));
await page.screenshot({ path: shots + '/lift_lobby.png' });

await page.keyboard.press('e'); // call
await page.waitForTimeout(400);
await page.keyboard.press('e'); // (again — first press can predate the input latch)
const open = await until("doors open (lift=='open')", (p) => p.lift === 'open', 30000);
console.log('doors open', JSON.stringify(open));

await page.keyboard.down('w'); // walk in on your own feet
const boarding = await until("boarded (lift riding/boarding)", (p) => p.lift === 'boarding' || p.lift === 'riding', 30000);
await page.keyboard.up('w');
console.log('in the cab', JSON.stringify(boarding));

const sealedRide = await until("riding sealed", (p) => p.lift === 'riding', 30000);
const swapped = await until('deck swap', (p) => p.floor === target, 30000);
console.log('SWAPPED while sealed', JSON.stringify(swapped));
await page.screenshot({ path: shots + '/lift_cab.png' });

const arrived = await until("doors part (arrive/exit)", (p) => p.lift === 'arrive' || p.lift === 'exit', 30000);
// you rode in facing the back wall (your spot in the cab carried over) —
// the doors opened BEHIND you, so back out the way a person would
await page.keyboard.down('s');
await page.waitForTimeout(3500);
await page.keyboard.up('s');
const closed = await until("doors closed behind (lift=='closed')", (p) => p.lift === 'closed', 40000);
const walkedDist = Math.hypot(closed.x - arrived.x, closed.z - arrived.z);
console.log('walked out, doors closed', JSON.stringify(closed), 'walkout dist=' + walkedDist.toFixed(2));

// look around and take the deck-2 shot — pitch down a touch so the lit
// floor anchors the frame (walls can legitimately sit in shadow)
for (let i = 1; i <= 30; i++) await page.mouse.move(640 + i * 22, 400 + i * 5);
await page.waitForTimeout(1200);
await page.screenshot({ path: shots + '/lift_deck2.png' });
const fin = await probe();

const checks = {
  'booted on the start deck': boot.floor === 0,
  'spawn grounded': spawn.grounded && Math.abs(spawn.y) < 1,
  'doors opened on call': open.lift === 'open' && open.doorK > 0.9,
  'walked in on W (no teleport)': boarding.floor === boot.floor,
  'world swapped while sealed': swapped.floor === target && (swapped.lift === 'riding' || swapped.lift === 'arrive'),
  'sealed during ride': sealedRide.doorK < 0.1,
  'doors closed behind': closed.lift === 'closed' && closed.doorK < 0.1,
  'actually left the cab': walkedDist > 2.2,
  'standing on the next deck': fin.floor === target && fin.grounded,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'LIFT PROBE PASSED' : 'LIFT PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
