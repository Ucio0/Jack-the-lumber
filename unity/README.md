# Timber trail - Unity port (work in progress)

Unity 6 (6000.7.1f1), Built-in render pipeline, old Input Manager.
Open this folder in Unity Hub, open any scene (an empty one is fine) and press Play.
The game builds its whole world from code at startup, exactly like the web version
paints its textures and meshes, so there are no scene or asset files to set up.
The editor script in `Assets/Editor` switches the project to Linear colour on first open.

## How the port is laid out
- `Scripts/Engine`: a small three.js-like layer. `Painter` is a software canvas that paints
  the same procedural textures, `Geo` builds the same geometries (box, cylinder, sphere, lathe...),
  `M` makes materials that behave like three's standard material, and `Sc` places meshes.
  Everything uses the web game's coordinates under a root mirrored on Z, so code ports line by line.
- `Scripts/Game`: data tables (`Data`, `Rules`), the save (`State`), world building (`World`),
  main loop (`Game`), grass, weather, post effects, the HUD (`HUD`), the Workshop and station
  dialogs (`Menu`), an IMGUI drawing kit (`UI`) and painted icons (`Icons`) that stand in for emoji.
- `Resources/Shaders`: standard/leaf, fade, unlit, sky, grass, points and post (bloom, filmic curve, vignette).

## Ported so far
- Sky dome with clouds and hills, fog, sun, ambient light, bloom and colour grade
- Painted ground with seasonal versions, dirt paths, pebbles, 10,000 wind-blown grass clumps
- Pine, oak and birch trees with the same card foliage, wind and seasonal colours
- Rocks with ore veins, gravel, far boulders, decor forest ring
- 15 districts per realm with fences, gates, signs and fog walls; portals; lumber camp and ore depot
- Movement, jumping, collisions, aiming, chopping, mining, falling trees, drops, gathering, selling
- Seasons (every 200 seconds, like the web game), weather particles and motes
- The base village: counter, sawmill with a moving blade, cobbled street with lamps and flower beds,
  8 houses that appear part by part, brickworks with smoke, jeweller, carve bench, gem cutter,
  station markers; sold goods fly to the workshops and become bricks, necklaces and rings
- Forest undergrowth: ferns, flowers, mushrooms and mossy fallen logs
- First-person gloved hand with axe, pickaxe and tool props, swing, sway and bob
- Hit effects: chips, falling leaves, rock shards, sparks, flares, dust, shock waves, trunk notches, rock cracks
- HUD: coin, backpack, pet and season chips, goal card with progress bar, realm bar, power-up cards,
  minimap, crosshair, health bars over trees and rocks, prompt, toasts, floating rewards, corner buttons, hotbar
- Workshop (Tab): upgrades with bulk buying and achievements, cosmetics (tool finish, gloves, roofs,
  lantern glow), companions (adoption), relics, rebirth and the acorn tree
- Stations: sawmill, house builder, brickworks, gem cutter, carve bench, jeweller with wearable accessories
- Village buildings: Gear (wear one set at a time) and Forge (hammer your axe or pickaxe up 7 levels)
- Power-up orbs, combo streaks, gear drops, relic rewards, all bonus formulas
- Crew: hiring, district duty, hauling, beds and rest, training, proficiency, away earnings
- Pets in the world: dog fetches, cat follows, boar rams rocks, petting
- Boss fights: intro cinematic, guardian health bar, melee slams, thrown cones and rocks, root spikes, minions,
  jump attacks, the 30 district abilities, player HP and knock-outs
- Corrupted last districts with the glitch shader, needing a Corrupted tool
- Throwing the tool (G) and the grappling hook (3)
- Character creator with a turning 3D preview, class choice, Settings (volumes, season, key bindings,
  walking sound, hard reset) and synthesized sounds and music like the web version
- Saving to PlayerPrefs (key `timber-trail-v1`) every 5 seconds and on quit

## Still to port
Nothing from v0.1 is left; the next step is testing in the editor.

Controls: WASD move, Shift run, Space jump, mouse look (click to lock), 1/2 or wheel switch tools,
F inspect the tool, G throw, 3 grapple (flies you to whatever the crosshair is on: ground, trees, rocks, buildings, pets and workers; Space lets go and you drop straight down), E sell or use a station, T call the guardian of a finished district, Tab Workshop, F3 first or third person view, Esc close a window or open the pause menu (Resume, Settings, Exit).

## Free assets
On first open, `Assets/Editor/FreeAssets.cs` downloads a few CC0 photo textures from [Poly Haven](https://polyhaven.com)
(ground, bark, rock, dirt, planks) into `Assets/Resources/Photo` (git-ignored). Menu: Timber > Download free textures.
Without them the game keeps its painted textures.

`Assets/Resources/Models` holds CC0 Poly Haven scans shrunk to game size (rocks, fallen trunk, barrel, crate, lantern) and leaf cards built from Poly Haven tree twigs. `Scripts/Engine/Models.cs` loads them; no import setup.
