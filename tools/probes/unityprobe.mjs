// Drive the Unity WebGL build like a player: boot, click-lock, hold W,
// verify window.__probe (fed by the C# ProbeBridge) shows forward motion.
// Usage: node unityprobe.mjs <url>
import { chromium } from 'playwright-core';

const url = process.argv[2] || 'http://localhost:8777/';
const CHROME = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const shots = process.env.SHOTS || '/private/tmp/claude-501/-Users-maxlirio/33a98fb9-a2a7-4deb-966e-83c1aaf2b306/scratchpad';

const browser = await chromium.launch({
  executablePath: CHROME, headless: true,
  args: ['--use-angle=swiftshader', '--enable-webgl', '--no-sandbox', '--window-size=1280,800'],
});
const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
page.on('console', (m) => { const t = m.text(); if (/error|exception|abort/i.test(t)) console.log('[console]', t.slice(0, 200)); });
page.on('pageerror', (e) => console.log('[pageerror]', String(e).slice(0, 200)));

console.log('loading', url);
await page.goto(url, { waitUntil: 'load', timeout: 60000 });

// Unity boot under SwiftShader is slow — poll a sync global, generous cap
let probe = null;
for (let i = 0; i < 180; i++) {
  probe = await page.evaluate(() => window.__probe || null);
  if (probe) break;
  await page.waitForTimeout(2000);
}
if (!probe) { console.log('FAIL: probe never appeared (Unity did not boot)'); await browser.close(); process.exit(1); }
console.log('BOOTED', JSON.stringify(probe));

const canvas = page.locator('canvas').first();
try { await canvas.click({ position: { x: 640, y: 400 } }); } catch (e) {} // lock fails headless; ?probe=1 covers look
await page.waitForTimeout(1500);

const before = await page.evaluate(() => window.__probe);
await page.keyboard.down('w');
await page.waitForTimeout(5000); // sim runs slower than wall clock here
await page.keyboard.up('w');
await page.waitForTimeout(800);
const after = await page.evaluate(() => window.__probe);

await page.keyboard.down('a');
await page.waitForTimeout(3000);
await page.keyboard.up('a');
await page.waitForTimeout(800);
const strafed = await page.evaluate(() => window.__probe);

// mouse look: absolute moves produce movementX deltas Unity reads
await page.mouse.move(640, 400);
for (let i = 1; i <= 12; i++) await page.mouse.move(640 + i * 25, 400);
await page.waitForTimeout(1200);
const looked = await page.evaluate(() => window.__probe);

// turn to face back into the room before the beauty shot
for (let i = 1; i <= 40; i++) await page.mouse.move(640 + 300 + i * 20, 400);
await page.waitForTimeout(1500);
await page.screenshot({ path: shots + '/unity_web.png' });

const dz = after.z - before.z, dx = strafed.x - after.x;
const dyaw = Math.abs(((looked.yaw - strafed.yaw + 540) % 360) - 180);
console.log('before ', JSON.stringify(before));
console.log('after W', JSON.stringify(after), 'dz=' + dz.toFixed(2));
console.log('after A', JSON.stringify(strafed), 'dx=' + dx.toFixed(2));
console.log('looked ', JSON.stringify(looked), 'dyaw=' + dyaw.toFixed(1));
const checks = {
  'spawn grounded on deck': before.grounded && Math.abs(before.y) < 1,
  // sample after the player has moved off the ray line (at spawn the ray hits his own capsule)
  'floor collider answers ray': after.ray > -1.5 && after.ray < 1.5,
  'walked forward': dz > 1.5,
  'stopped by north wall': after.z < 8.2 && Math.abs(after.y) < 1,
  'strafed left': dx < -0.8,
  'mouse look turns': dyaw > 2,
  'renders at speed': after.fps > 5,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'PROBE PASSED' : 'PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
