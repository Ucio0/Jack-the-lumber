# Timber trail (Jack the Lumber)

Single-file first-person 3D lumberjack and mining incremental game: `index.html` (three.js r128 from cdnjs, no build step). Deployed with GitHub Pages from `main`.

## Game design
- Realms: Base (village, forge, prestige), Forest (trees), Mine (rocks). 15 districts per realm, a boss per district, gold per piece `2+3*ri`.
- Classes: Lumberjack, Miner, Skinner, Botanist, Treasure finder (realm `isle`, the Lost Isles).
- Crew with Fibonacci hire costs, relics from first boss kills, throwing tools (F), gear sets (about 2% drops), 7 forge tiers (last = Corrupted, needed for the glitching last district), 4 seasons, character creator, pets (dog fetches, cat +5% crew speed, boar rams rocks), settings with separate volumes and Hard reset.
- Save: localStorage `timber-trail-v1`; settings `timber-trail-v1-set`.

## Code layout (inside the last `<script>`)
- Outer script: data and UI (`KINDS`, `ROCKS`, `ITEMS`, `DIST`, `PERKS`, `FG`, `GEAR`, `PETS`, `fresh`, `S`, `hud`, `sfx`, crew/relic/gear UI, character creator).
- `function start()`: world and game logic (scene, `update`, `frame`, bosses, workers, pets, travel). Only reachable from outside via `window.GAME`.
- Realm global `realm` is "base" | "wood" | "mine".

## Testing notes
- Headless Playwright with swiftshader renders about 1 fps, so drive time directly (e.g. `GAME.petTick(.05)` in a loop).
- Syntax check: extract the last script and run `node --check`.
- Old saves must keep loading: add new fields in `fresh()` and in the load code.

## Ideas not done yet
Split into modules, balance gear drop rates and forge costs, sound tuning, phone layout check for creator and settings.
