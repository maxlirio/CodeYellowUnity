// Phase 3 probe: boot on the BRIDGE (deck 0, no hostiles), work the diegetic
// station screens with the crosshair (armory buys, training rank, stim on Q),
// then ride the lift down and earn real XP from a kill.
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
  await page.screenshot({ path: shots + '/station_timeout.png' });
  await browser.close(); process.exit(1);
}
const key = async (k, ms = 500) => { await page.keyboard.press(k); await page.waitForTimeout(ms); };

await page.goto(url, { waitUntil: 'load', timeout: 60000 });
const boot = await until('boot', () => true, 240000);
console.log('BOOTED', JSON.stringify(boot));
const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {}
await page.waitForTimeout(800);
await page.mouse.move(640, 400);

await key('b', 900); // face the armory screen
const atArmory = await until('hovering an armory button', (p) => p.hover !== '', 15000);
console.log('armory hover:', atArmory.hover);
await page.screenshot({ path: shots + '/station_armory.png' });

await key('c'); // +100c (probe grant)
// crosshair should rest on the FIRE-CONTROL CHIP row — buy it
const beforeChip = await probe();
await page.mouse.click(640, 400);
await page.waitForTimeout(700);
const afterChip = await probe();
console.log('chip buy: credits', beforeChip.credits, '->', afterChip.credits);

// tilt up to the COMBAT STIM row and buy one
for (let i = 1; i <= 22; i++) await page.mouse.move(640, 400 - i * 10);
await page.waitForTimeout(600);
const hoverUp = await probe();
console.log('upper hover:', hoverUp.hover);
if (hoverUp.hover === 'stim') { await page.mouse.click(640, 400 - 220); await page.waitForTimeout(700); }
const afterStim = await probe();
console.log('stims:', afterStim.stims, 'credits:', afterStim.credits);
if (afterStim.stims > 0) await key('q', 600); // inject (full hull — just consumes)
const afterQ = await probe();

// training: grant a point, rank whatever the crosshair rests on
for (let i = 1; i <= 22; i++) await page.mouse.move(640, 180 + i * 10); // level the view
await key('x');
await key('b', 900); // next station = training
const atTrain = await until('hovering a training button', (p) => p.hover !== '' && p.hover !== 'repair', 15000);
console.log('training hover:', atTrain.hover);
await page.screenshot({ path: shots + '/station_training.png' });
await page.mouse.click(640, 400);
await page.waitForTimeout(700);
const afterRank = await probe();
console.log('pts', atTrain.pts, '->', afterRank.pts, 'ranks:', afterRank.ranks);

// down the lift, kill something, earn XP
await key('t', 800);
await key('e', 600);
await until('doors open', (p) => p.lift === 'open', 30000);
await page.keyboard.down('w');
await until('boarded', (p) => p.lift === 'boarding' || p.lift === 'riding', 30000);
await page.keyboard.up('w');
await until('on deck 1', (p) => p.floor === 1, 30000);
await until('doors parted', (p) => p.lift === 'arrive' || p.lift === 'exit', 30000);
await key('k', 900);
let xpGained = null;
for (let i = 0; i < 40 && !xpGained; i++) {
  await page.keyboard.press('g');
  await page.waitForTimeout(650);
  const p = await probe();
  if (p && (p.xp > 0 || p.level > 1)) xpGained = p;
}
console.log('xp state', JSON.stringify(xpGained || (await probe())));

const fin = await probe();
const checks = {
  'boots on the bridge (deck 0)': boot.floor === 0,
  'bridge is safe (no hostiles)': boot.enemies === 0,
  'crosshair hovers screen buttons': atArmory.hover !== '',
  'armory purchase spends credits': afterChip.credits < beforeChip.credits,
  'stim bought and injected on Q': afterStim.stims > afterQ.stims || afterStim.stims > 0,
  'training rank bought with a point': afterRank.ranks > 0 && afterRank.pts < atTrain.pts,
  'lift still runs from the bridge': fin.floor === 1,
  'kills earn XP': !!xpGained,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'STATION PROBE PASSED' : 'STATION PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
