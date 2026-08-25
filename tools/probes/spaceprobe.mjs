// Phase 4 probe: the Space Port. The war must already be running outside the
// mouth; board a fighter on foot, fly OUT through the mouth into the same
// world, put bolts into the fleet, ride the docking assist home, disembark.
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
  await page.screenshot({ path: shots + '/space_timeout.png' });
  await browser.close(); process.exit(1);
}
const key = async (k, ms = 500) => { await page.keyboard.press(k); await page.waitForTimeout(ms); };

await page.goto(url, { waitUntil: 'load', timeout: 60000 });
const boot = await until('boot', () => true, 240000);
console.log('BOOTED', JSON.stringify(boot));
const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {}
await page.waitForTimeout(800);

await key('v', 1200); // straight to the Space Port
const port = await until('at the Space Port', (p) => p.floor === 2, 20000);
console.log('port', JSON.stringify(port));
await page.screenshot({ path: shots + '/space_bay.png' });

const war0 = await until('the war is already on', (p) => p.warF > 0 && p.warE > 0, 20000);
console.log('war', 'friendlies', war0.warF, 'fleet', war0.warE, 'kills', war0.warKills);

await key('e', 900); // board
const boarded = await until('boarded the fighter', (p) => p.flying, 15000);
console.log('boarded', JSON.stringify(boarded));

await page.keyboard.down('w'); // out through the mouth
const out = await until('flew OUT into space', (p) => p.inSpace, 30000);
await page.keyboard.up('w');
console.log('IN SPACE', JSON.stringify(out));
await page.waitForTimeout(1200);
await page.screenshot({ path: shots + '/space_out.png' });

// put bolts into the fleet
let foeHurt = false;
for (let i = 0; i < 30 && !foeHurt; i++) {
  await page.keyboard.press('g');
  await page.waitForTimeout(500);
  const p = await probe();
  if (p && p.foeHp > 0 && p.foeHp < 40) foeHurt = true;
}
console.log('foe hurt:', foeHurt, JSON.stringify(await probe()));

const warLater = await until('the war claims kills', (p) => p.warKills > war0.warKills, 60000);
console.log('war kills now', warLater.warKills);

await key('h', 800); // assisted docking
const docked = await until('docked', (p) => !p.flying && p.docked, 30000);
console.log('docked', JSON.stringify(docked));
await key('e', 900); // disembark
const afoot = await until('on foot in the bay', (p) => !p.flying && p.grounded, 15000);
await page.screenshot({ path: shots + '/space_back.png' });

const checks = {
  'reached the Space Port by V': port.floor === 2,
  'war already running outside': war0.warF > 0 && war0.warE > 0,
  'boarded on foot with E': boarded.flying === true,
  'flew out through the mouth': out.inSpace === true,
  'bolts land on the fleet': foeHurt,
  'the war claims kills': warLater.warKills > war0.warKills,
  'assisted docking landed': docked.docked === true,
  'disembarked on the deck': afoot.grounded === true,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'SPACE PROBE PASSED' : 'SPACE PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
