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

## Phase plan

| Phase | Scope | three.js source |
|---|---|---|
| 0 | Walking skeleton: project boots, CLI batch build (Mac+WebGL), FPS controller in a graybox, screenshot probe harness | player.js (movement only) |
| 1 | Ship interior: deck generation, colliders, lifts | dungeon.js, bridge.js, lift.js, town.js |
| 2 | Combat: enemies, weapons, projectiles, loot | enemies.js, spells.js, projectiles.js, loot.js, viewmodel.js |
| 3 | Stations & meta: touchscreens, missions, shop/skills | touchscreens.js, missions.js, machines.js, config.js |
| 4 | Space: fighters, WAR sim, docking, hull-relative rendering | space.js, ship.js, shipmeshes.js |
| 5 | Landfall: city, LZ, campaign arc to victory | landfall.js, sectors.js, commander.js |
| 6 | Co-op (last): Netcode/relay replacing PeerJS | net.js, builds.js |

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
