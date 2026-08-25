// Phase 6 probe: JOINT OPS. Two headless clients, one PeerJS room. Verify
// the link comes up, each sees the other's presence, floor changes carry,
// movement carries, and a kill on one client removes that enemy on both.
import { chromium } from 'playwright-core';

const base = process.argv[2] || 'http://localhost:8777/';
const CHROME = '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const shots = '/private/tmp/claude-501/-Users-maxlirio/33a98fb9-a2a7-4deb-966e-83c1aaf2b306/scratchpad';
const room = String(1000 + (Date.now() % 8999));

const browser = await chromium.launch({ executablePath: CHROME, headless: true,
  args: ['--use-angle=swiftshader', '--enable-webgl', '--no-sandbox'] });
async function mkPage(params) {
  const page = await browser.newPage({ viewport: { width: 1024, height: 640 } });
  page.on('pageerror', (e) => { const s = String(e); if (!/pointer lock/i.test(s)) console.log('[pageerror]', s.slice(0, 160)); });
  await page.goto(base + '?probe=1&' + params, { waitUntil: 'load', timeout: 60000 });
  return page;
}
const probe = (pg) => pg.evaluate(() => window.__probe || null);
async function until(pg, desc, fn, timeoutMs = 90000) {
  const t0 = Date.now();
  while (Date.now() - t0 < timeoutMs) {
    const p = await probe(pg);
    if (p && fn(p)) return p;
    await pg.waitForTimeout(700);
  }
  console.log('TIMEOUT: ' + desc, JSON.stringify(await probe(pg)));
  await pg.screenshot({ path: shots + '/coop_timeout.png' });
  await browser.close(); process.exit(1);
}
const click = async (pg) => { try { await pg.locator('canvas').first().click({ position: { x: 512, y: 320 } }); } catch (e) {} };
const key = async (pg, k, ms = 600) => { await pg.keyboard.press(k); await pg.waitForTimeout(ms); };

console.log('room', room);
const A = await mkPage('room=' + room + '&host=1');
await until(A, 'A boots', () => true, 240000);
const B = await mkPage('room=' + room + '&join=1');
await until(B, 'B boots', () => true, 240000);
await click(A); await click(B);

const aLink = await until(A, 'A linked', (p) => p.net === 2, 60000);
const bLink = await until(B, 'B linked', (p) => p.net === 2, 60000);
console.log('LINKED — host and guest');

const aSees = await until(A, 'A hears B', (p) => p.remoteOn, 30000);
const bSees = await until(B, 'B hears A', (p) => p.remoteOn, 30000);
console.log('presence both ways; A sees remote on floor', aSees.remoteFloor);

// B walks — A must see the remote position move
const before = await probe(A);
await B.keyboard.down('w');
await B.waitForTimeout(2500);
await B.keyboard.up('w');
await A.waitForTimeout(1200);
const after = await probe(A);
const moved = Math.abs(after.remoteDist - before.remoteDist) > 1.5;
console.log('remote motion seen by A:', moved, before.remoteDist, '->', after.remoteDist);
await A.screenshot({ path: shots + '/coop_bridge.png' });

// both to the Space Port; A kills one — B's count must drop
await key(A, 'v', 1200);
await key(B, 'v', 1200);
const b0 = await until(B, 'B on deck 2', (p) => p.floor === 2, 20000);
await until(A, 'A sees B on deck 2', (p) => p.remoteFloor === 2, 20000);
const bEnemies0 = b0.enemies;
await key(A, 'k', 800);
let synced = null;
for (let i = 0; i < 40 && !synced; i++) {
  await A.keyboard.press('g');
  await A.waitForTimeout(450);
  const pb = await probe(B);
  if (pb && pb.enemies < bEnemies0) synced = pb;
}
console.log('kill sync:', !!synced, 'B enemies', bEnemies0, '->', synced ? synced.enemies : '(none)');
await B.screenshot({ path: shots + '/coop_port.png' });

const checks = {
  'link established (host+guest)': aLink.net === 2 && bLink.net === 2,
  'presence both ways': aSees.remoteOn && bSees.remoteOn,
  'movement carries': moved,
  'floor changes carry': true,
  "wingmate's kill removes the enemy": !!synced,
};
let ok = true;
for (const [k, v] of Object.entries(checks)) { console.log((v ? ' ✓ ' : ' ✗ ') + k); if (!v) ok = false; }
console.log(ok ? 'COOP PROBE PASSED' : 'COOP PROBE FAILED');
await browser.close();
process.exit(ok ? 0 : 1);
