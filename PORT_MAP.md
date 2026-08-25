# CodeYellow → Unity Port Map

Source: `~/Developer/CodeYellow` (buildless three.js, ~21k lines of JS).
Target: Unity 6.5 (6000.5.9f1), URP, **WebGL build** published to GitHub Pages
(same distribution as the original) + macOS standalone for fast local iteration.
The three.js game stays live and untouched throughout.

## Non-negotiables carried over

- **ONE WORLD**: one ship, one scene graph. No mode swaps, no cutscenes, no
  teleports. Elevation, docking, and lift rides are physical traversal.
  In Unity this means ONE persistent scene with additively-loaded sectors,
  never scene-switch-as-level-change.
- **The lift is a room**: full player control during rides; world streams in
  beyond the sealed doors (js/lift.js state machine ports almost 1:1).
- **Honest verification**: batch-mode play tests + screenshot probes before any
  "done" claim. Build the headless harness FIRST (see sprite.md lesson).

## Phase plan — ALL SIX PHASES COMPLETE (2026-08-25)

| Phase | Scope | Status |
|---|---|---|
| 0 | Walking skeleton: CLI batch builds, FPS graybox, probe harness | ✅ 0acbc25 |
| 1 | Ship interior: BSP decks, colliders, THE GRAV LIFT | ✅ ab45291 |
| 2 | Combat: 22-type roster, bolts, carbine, credits/XP | ✅ 89334d3 |
| 3 | The bridge, diegetic stations, shop/skills/levels | ✅ 95edde9 |
| 4 | THE SPACE PORT: the mouth, the war, fighters, docking | ✅ 1787e0d |
| 5 | OPERATION LANDFALL: the planet below, redesigned | ✅ 6c10619 |
| 6 | JOINT OPS co-op: PeerJS via jslib bridge (kept, not replaced) | ✅ this commit |

Every phase verified by a Playwright probe against the real WebGL build;
all five phase probes green as a regression suite on the final build.

## System translations

- three.js manual box colliders / moveWithCollision → Unity CharacterController
  + real colliders (kills the embedded-body-escape cheese class entirely).
- Canvas-texture screens (touchscreens.js, lift ticker) → world-space UI or
  RenderTexture canvases; crosshair-as-cursor via raycast, same interaction.
- Deck-coordinate space battle + hullTransformFor window rendering → actual
  single world space, or RenderTexture portals per window.
- assets/ GLBs (KayKit etc., CC0) import directly; CREDITS.md carries over.
- PeerJS co-op → defer; design player/state sync-friendly from Phase 0
  (authority flags on entities) but ship single-player first.

## CLI workflow (no Hub GUI)

- Editor: `/Applications/Unity/Hub/Editor/6000.5.9f1/Unity.app/Contents/MacOS/Unity`
- Create: `Unity -createProject <path> -batchmode -quit`
- Build/test: `-batchmode -nographics -executeMethod Builder.Build -quit -logFile -`
- Headless Hub installs: quit the Hub GUI first (it holds a LevelDB lock);
  downloads land in `~/Library/Application Support/UnityHub/downloads`.
