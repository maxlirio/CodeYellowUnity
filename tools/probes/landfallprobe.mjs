// Phase 5 probe: OPERATION LANDFALL. Board at the port, descend to the LZ
// (atmosphere shifts on the way down), land, purge the Brood on foot, board,
// fly home, dock — campaign complete. Plus: leaving the battlefield low over
// the planet trips the RETURN TO THE BATTLEFIELD countdown.
import { chromium } from 'playwright-core';

const url = process.argv[2] || 'http://localhost:8777/?probe=1';
const CHROME = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const shots = '/private/tmp/claude-501/-Users-maxlirio/33a98fb9-a2a7-4deb-966e-83c1aaf2b306/scratchpad';

const browser = await chromium.launch({ executablePath: CHROME, headless: true,
  args: ['--use-angle=swiftshader', '--enable-webgl', '--no-sandbox'] });
const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
page.on('pageerror', (e) => { const s = String(e); if (!/pointer lock/i.test(s)) console.log('[pageerror]', s.slice(0, 200)); });

const probe = () => page.evaluate(() => window.__probe || null);
async function until(desc, fn, timeoutMs = 60000) {
  const t0 = Date.now();
  while (Date.now() - t0 < timeoutMs) {
    const p = await probe();
    if (p && fn(p)) return p;
    await page.waitForTimeout(600);
  }
  console.log('TIMEOUT: ' + desc, JSON.stringify(await probe()));
  await page.screenshot({ path: shots + '/landfall_timeout.png' });
  await browser.close(); process.exit(1);
}
const key = async (k, ms = 600) => { await page.keyboard.press(k); await page.waitForTimeout(ms); };

await page.goto(url, { waitUntil: 'load', timeout: 60000 });
await until('boot', () => true, 240000);
const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {}
await page.waitForTimeout(800);

await key('v', 1200); // the Space Port
await until('at the port', (p) => p.floor === 2, 20000);
await key('e', 900); // board
await until('flying', (p) => p.flying, 15000);
await page.keyboard.down('w');
await until('out the mouth', (p) => p.inSpace, 30000);
await page.keyboard.up('w');

await key('l', 1000); // approach the LZ (probe jump)
const above = await until('low over the district', (p) => p.alt < -200, 15000);
console.log('descending', JSON.stringify(above));
await page.screenshot({ path: shots + '/landfall_approach.png' });

// boundary discipline: fly away from the district low — the warning must trip
await page.keyboard.down('w');
const oob = await until('RETURN TO THE BATTLEFIELD trips', (p) => p.oob, 45000);
await page.keyboard.up('w');
console.log('oob tripped', JSON.stringify(oob));
await page.screenshot({ path: shots + '/landfall_oob.png' });
await key('l', 1000); // back to the approach

await key('h', 900); // landing assist
const down = await until('wheels down at the LZ', (p) => !p.flying && p.docked && p.alt < -280, 30000);
console.log('LANDED', JSON.stringify(down));
await key('e', 900); // step out onto the planet
const afoot = await until('boots on the planet', (p) => p.grounded && p.alt < -290, 15000);
console.log('on the ground', JSON.stringify(afoot), 'brood left', afoot.brood);
await page.screenshot({ path: shots + '/landfall_ground.png' });

// purge the district: K to each brood, G to kill
let lib = null;
for (let round = 0; round < 14 && !lib; round++) {
  await key('k', 700);
  for (let i = 0; i < 26; i++) {
    await page.keyboard.press('g');
    await page.waitForTimeout(420);
    const p = await probe();
    if (p && p.liberated) { lib = p; break; }
    if (p && p.hp < 40) await key('q', 300); // stim if it gets rough
  }
}
if (!lib) { console.log('NO LIBERATION', JSON.stringify(await probe())); await browser.close(); process.exit(1); }
console.log('LIBERATED', JSON.stringify(lib));
await page.screenshot({ path: shots + '/landfall_liberated.png' });

// extraction: back to the bird, board, fly home, dock
await key('j', 900); // the purge chase ended far from the fighter
await key('e', 900); // board at the LZ
await until('airborne again', (p) => p.flying, 15000);
await key('m', 1000); // extraction approach (probe jump above home pad)
await key('h', 900);
const home = await until('campaign victory', (p) => p.won, 40000);
console.log('VICTORY', JSON.stringify(home));
await page.screenshot({ path: shots + '/landfall_victory.png' });

const checks = {
  'descended low over the planet': above.alt < -200,
  'boundary warning tripped': oob.oob === true,
  'assisted landing at the LZ': down.alt < -280,
  'fought on the surface': afoot.grounded && afoot.alt < -290,
  'district liberated': lib.liberated === true,
  'flew home and docked — campaign won': home.won === true,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'LANDFALL PROBE PASSED' : 'LANDFALL PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
