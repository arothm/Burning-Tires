# Burning Tires: project instructions

This is a **PC street-racing game** for players who want the most realistic, detailed look, built in **Unity 6 (6000.7.1f1) with URP**. It targets Windows first and Android second, from one project. Meshes, textures and materials come from C# **editor generators** that save them as assets; nothing is downloaded or bought.

The original three.js/Electron version is archived in `archive/threejs/`. It is the spec for how the game behaves and looks; port its behaviour, not its JavaScript.

## Key documents

- [docs/unity-port.md](docs/unity-port.md): decisions, phases (U0 to U5) and the map from the archived JS files to Unity code.
- [docs/map-plan.md](docs/map-plan.md): the 54 km² map (regions, roads, how it is built and loaded).
- [docs/art-direction.md](docs/art-direction.md): the art style. Read it before you model, texture, light or restyle anything.
- `archive/threejs/docs/`: the old roadmap (graphics options spec, performance targets) and the asset audit.

## Project layout

- `Assets/BurningTires/Runtime`: game code (`BurningTires.Runtime` assembly). Vehicles, camera, UI, core.
- `Assets/BurningTires/Editor`: generators, scene builder, project setup and builds (`BurningTires.Editor` assembly).
- `Assets/BurningTires/Generated`: **output of the generators. Don't hand-edit it**; change the generator and regenerate.
- `Assets/BurningTires/Data`: CarSpec assets and volume profiles.
- `Assets/BurningTires/Scenes`: Boot, FreeRoam (terrain, water, far view, game objects) and `Tiles/Tile_x_z` (512 m of world each). All of it is generated.
- `Assets/Settings`: the URP assets (`PC_RPAsset`, `Mobile_RPAsset` and their renderers).

## The world

- Positions are world metres (+x east, +z north). There is no street grid: `CityLayout` holds a road graph (nodes, curved edges with height), blocks, lots, places and regions, saved by `WorldPlan` to `Resources/World/map.bytes`. Traffic, police, races, pedestrians and the map all read it.
- `WorldStream` loads and unloads the tile scenes around the car. Anything that places a car somewhere new must wait for `WorldStream.Ready`. Rivals outside the loaded tiles follow the route on rails (`RaceSession.Rails`).
- Generated meshes go into binary packs (`MeshPack`), not one asset per mesh: thousands of small assets make a run take hours.
- `Forest` draws the terrain's trees in instanced groups; Unity's own tree drawing is off (it made 30,000 draw calls). The terrain keeps their colliders.
- Terrain data must be saved as an asset **before** its layers are painted, or Unity drops the painting; `TerrainGen` checks this and logs the share of each layer.
- Junctions are level (`WorldPlanGraph.Level`) and the terrain stays below their paving (`RoadGen.Outline`). After changing roads or terrain, run `RoadCheck.Run`: it measures every junction for steps and for ground through the road.
- Anything that stands (poles, trees, furniture, piers) asks `RoadGen.Free` first: beside its own road there can be another one, and races cut corners (4 m clear of every race line, and no solid furniture within 45 m of a junction where a race turns). `RoadCheck.Obstacles` checks the whole map in about 40 seconds: things on lanes or junction corners, land over any road, and a ball driven down every lane against the real colliders. It must report 0 things and 0 places with land over a road; only the roadworks' cones stand on lanes on purpose. Guard rails go on round the outside of a junction (`RoadGen.OuterRail`): cars got stuck on the open ends.
- On motorways and boulevards the race line keeps to the right-hand carriageway (`RaceRoute.Side`); test every race to its end after changing roads or the AI.
- `Gps` finds the way to a place chosen on the city map (quickest by road type) and gives the next turn; `Hud` and `MapView` draw it. `MapStyle` has the maps' colours, light by day and dark at night. The roads are drawn as lines over `Minimap.png` and `MinimapNight.png`, which `MapPicture` always makes from the current plan. `MapPicture.Refresh` updates the maps, water materials and renderer features without generating the world.
- Water uses `BurningTires/Water`. Without reflections ("Sky only", phones) it works out the sky's colours by itself, because some phones reflect nothing and the river turned black.
- `Weather` drives wet roads, puddles, clouds, rain and grip; the ground materials use `BurningTires/Ground`.

## Rendering and options

- URP Forward+ on PC (with SSAO) and Forward on Android. Linear colour, HDR, ACES tonemapping.
- Motion blur is our own `SpeedBlurFeature` on both renderers; URP's stays off, because it copies the player's car onto the road behind it.
- `ChaseCamera.StayAbove` keeps the camera above the road and the land.
- Material colours set from code are sRGB; textures marked as data (normals, masks) are linear.
- Masks are packed for URP Lit: R metallic, G occlusion, A smoothness. One texture goes in both the metallic and the occlusion slots.
- Graphics presets Low/Medium/High/Ultra (PC) and Mobile (Android) live in `GraphicsOptions`. Anything new that costs GPU time hangs off one of the options in the archived spec.
- Resolutions 1280×720, 1920×1080, 2560×1440 and 3840×2160 (16:9). The HUD is laid out at 1920×1080 and scales with the screen height.

## Art direction (applies to every visual change)

The style is **realistic, generated by code**: the most realistic look possible, with every asset made by the generators (nothing downloaded).

- **Smooth** shading always. Geometry goes to silhouettes and to what the camera sees up close, and facets must never show on curved surfaces. Use `MeshBuilder.Grid`/`Lathe`, which compute normals from the surface; split vertices only at material seams.
- Every surface carries detail in maps: meso detail (panel gaps, vents, bolts, tread, bricks) in normals; micro detail in smoothness and colour variation; wear, grime and AO in the masks. A surface with a constant smoothness is unfinished.
- Physically plausible PBR values that look right in day, sunset and night lighting.
- As distance grows, detail moves from geometry into maps, then away (LODs share materials).

## House rules

- No real brands, logos or products anywhere in the world: shops, signs and number plates are invented.
- Cars are the exception (user's decision, 2026-12-23): each model follows its build prompt, which describes a real car, under an invented name close to the real one ("Honza CR-S Si"), with empty badge shapes and no logos. The prompt's text and numbers are the only source: no reference photos. All cars are built in order on the branch `cars`, one commit each, without stopping for approval; the branch is merged when the user approves it.
- Merge static geometry per material, instance repeated parts, share materials, and mark static objects static.
- Mesh winding: Unity front faces are clockwise. In `MeshBuilder`, a face's normal is `Cross(p1 - p0, p3 - p0)` for quads; check new generators with a screenshot.
- Unity 6.7 deprecates the Occluder/Occludee static flags; use the GPU Resident Drawer and GPU occlusion culling instead.

## Git

- `main` holds approved work. Every update or fix gets its own branch, is merged into `main` after the user approves it, and the branch is then deleted.

## Building and testing

- Unity: `C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe`. It is licensed, so batch mode works.
- Regenerate assets and the scene, then build the PC player:
  `Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.BuildScript.GenerateAndBuildPC -logFile <log> -quit`
  → `Builds/PC/Burning Tires.exe`. The first build compiles many shader variants and takes 15 to 20 minutes; later builds use the cache.
- Android APK: `Unity.exe -batchmode -projectPath . -buildTarget Android -executeMethod BurningTires.EditorTools.BuildScript.BuildAndroid -logFile <log> -quit` → `Builds/Android/BurningTires.apk`. It uses the SDK, NDK and JDK that come with Unity. `BuildAndroid` points TEMP/TMP at `D:\gtmp`, because Gradle fails with "Unable to establish loopback connection" when TEMP is the 8.3 short path (`SOMEUS~1`).
- Deliver builds to `D:\My Games` as `Burning Tires PC` (without `*_BackUpThisFolder_*`) and `BurningTires.apk`. Other games live in that folder: touch nothing else in it.
- Check a build without opening it by hand: run the exe with `-bt-autodrive -bt-shot <png> -bt-shot-at <s> -bt-log <txt> -bt-quit <s>` (and optionally `-bt-preset Ultra`, `-screen-width 1920 -screen-height 1080`). The log has the GPU, fps, worst frame time, speed, gear, rpm, grounded wheels, game mode, race state and any errors.
  - `-bt-race <eventId>` (e.g. `e1`) starts that race on autopilot; `-bt-hour <h>` sets the clock (22 for night, which brings the police); `-bt-car <id>` picks the car; `-bt-notraffic` turns traffic off. `-bt-camyaw <deg>` swings the chase camera around the car; `-bt-touch` shows the phone HUD on PC; `-bt-diag` logs the player car's wheel renderers. `-bt-ui <settings|display|sound|controls|pause|event|dealer|tuning|garage|paint|map|none>` opens a screen (`none` leaves the car standing); `-bt-rich` gives money and cars; `-bt-lane <m>` drives beside the lane (pavement tests; the log counts pedestrian dodges and overlaps); `-bt-loading` keeps loading screens in test runs; `-bt-speed 3 -bt-race-end` plays a race in faster game time and quits when it is over (judge how a car drives at normal speed only: the autopilot steers once per frame, so fast runs crash when the machine stalls); `-bt-nohud`, `-bt-noblur` and `-bt-cam x,y,z,lookX,lookY,lookZ,fov` are for artwork. The log also has CPU, render and GPU times. Test runs use a temporary career and never write the player's save.
- **Without a build:** `PlayTest.Run` plays the real game inside a batch-mode editor and saves pictures: `Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.PlayTest.Run -btPlayOut D:/shots/name -btPlayShots "12:2.5,1.1,4.6,0,0.6,0.3,36;14:game" -bt-ui none -bt-quit 999 -logFile <log>` (no `-quit`). A shot is `seconds:view`; `game` is the game's camera, `end` waits for the race to be over, otherwise camera x,y,z, target x,y,z (relative to the car) and field of view. It needs `-bt-autodrive`, `-bt-race` or `-bt-ui`, which give it a temporary career. The HUD is not in the pictures. `BuildScript.Generate` regenerates everything without building a player; `ShotRenderer.Cars` renders sheets of single cars.
  - World pictures: a shot `seconds:wX,Y,Z,X,Y,Z,fov` puts the camera and its target at world metres (`g+2` is 2 m above the ground) and waits for the tiles. Use it with `-bt-noblur`.
  - More shots: `s:live` is the running game with its motion blur and the HUD over it (1920x1080); `s:tap:<place id>` clicks that pin of the open map (`-bt-ui map`); `s:dive:x,z` throws the car down the steepest hillside nearby. `s:wall` parks it with its back to the nearest wall. Every run logs how many frames the camera spent below the ground (it must be 0). `-btPlayNoReflect` removes all reflections, as on some phones.
  - `-bt-gps <place id>` sets a destination, and `-bt-autodrive` then follows the route; the log says when it arrives.
  - `ShaderCheck.Run` compiles our shaders for Vulkan, OpenGL ES and PC without a build.
  - `-bt-at <place id | x,z>` starts the car there; `-bt-weather <clear|fair|cloudy|overcast|rain|storm>` holds the weather.
- Menu and loading artwork: `PlayTest.Run -btPlayOut <dir>/art -btPlayShots "8:k0;9:k1;10:k2;11:k3;12:k4" -btSize 2560x1440 -bt-autodrive -bt-notraffic -bt-noblur -bt-preset Ultra`, then `KeyArt.Paint -btArt <dir>/art` (scenes are listed in `KeyArt`).
- Profile: run a development player with `-profiler-enable -profiler-log-file x.raw`, then `ProfileDump.Run -btProfile x.raw` writes `x.txt` (own times, worker threads, draw calls, call tree).
- Cars come from `CarShape` (body surface), `CarGen` (shell, details, maps, prefab) and `CarParts` (cabin, lamps, wheels, interior, mirrors).
- Cars built from a prompt have `"model": "E01"` in `cars.json` and a class in `Editor/Generators/Cars` (`CarE01`), registered in `Model.For`. `Soup` meshes a distance field and cuts it along lines drawn in the side, front and top views; `CarModel` turns those into areas, shut lines, openings and separate doors, bonnet and hatch, at three levels of detail; `CarBake` makes the shading and road-dirt maps. The car keeps its old `id`, so saved careers still work.
- The roster has only cars with a model (35, seven per tier). To take a car out of the game, delete it from `cars.json` with its generated files and add its id and price to `CareerData.RemovedCars`: a save that owns one gets the price and what was spent on it back.
- Shared car parts: `CarFittings` (lamps, mirrors, wipers, plates, cabins, wheels) and `CarCoach` (`Coach`, a body with a glass house given by curves and outlines). After changing a shared file, regenerate and check every car that uses it.
  - Moving parts: groups named `Rise…` are spoilers that come up with speed (and act as air brake), `Flap…` are active flaps (`CarMovables`); doors turn as `DoorTurn` says. Rear steering, brake balance and separate wheel sizes front and rear are in the spec.
  - `Crease`, `HardFolds` and `Ridge` lay mesh edges along folds. A pressed line narrower than the mesh shows as smudges in the paint: make it softer and put a `Ridge` along it. A yellow paint shows such faults best.
  - Materials made with `Shared(...)` are shared by name between cars: two cars must never give one name different values, or the last car generated decides for both.
- Traffic cars are in `Data/traffic.json` (models `T01` to `T20`, 24 entries on the road with variants such as `viktoria_taxi`; `share` is how often one is in the pool, 0 keeps it off the road). They derive from `Everyday` (`CarEveryday.cs`; pickups from `Pickup`) and have their own budgets (20k/7k/1.5k triangles). The shading map is shared by both sides: a car with a fitting on one side only sets `OneSided`.
  - `CarCatalog.RefreshTraffic` makes them and puts them into FreeRoam without generating the world; with `-bt-keepcars` it only renews the scene's list.
  - `-bt-diag` also logs the traffic: models seen, cars standing in one another and the smallest gap in a lane (`TrafficCheck`).
- `CarStudio.Run -btCars <id> -btOut <dir> [-btGen] [-btLod 1|2] [-btViews side,front] [-btAllThumbs|-btNoThumb] -quit` regenerates a car, checks it (size within 1 %, outline, wheel places, tyre clearance, triangle budgets 130k/35k/8k, flipped or empty faces) and takes its pictures. It must log "all passed". A view can be `side@1` (farther model) or `side@0@none` (no sun shadow); `-btDump part,z0,z1,y0,y1` lists a part's triangles instead. Look at the farthest model too: the checks do not see holes.
- Shader warm-up: `Assets/StreamingAssets/PSO/*.graphicsstate` hold the GPU pipeline states the game uses (DX12), compiled at startup by `PsoWarmup`. After changing shaders, materials or render settings, re-record: build a development player (`-executeMethod BurningTires.EditorTools.BuildScript.BuildPCDev` → `Builds/PCDev`), run sessions with `-bt-record-pso <file>` (menu, free roam and night races at Low/Medium/High/Ultra), copy the files into that folder and rebuild. Tracing only works in development builds. Check coverage with `-bt-pso-misses` (the player log lists states that were not warmed).
- Add `-bt-keepcars` to `GenerateAndBuildPC` to reuse the existing car prefabs when only the world, UI or code changed (saves about 5 minutes).
- `BuildScript.QuickBuildPC` rebuilds the player without regenerating anything (code, shader or loading-art changes).
- Add `-bt-keeptex` as well to reuse the textures on disk when no texture code changed; `-bt-retex A,B` makes only those again.
- In game: F3 shows the frame rate, then details, F5 to F8 switch presets (Low to Ultra), C changes camera, the arrow keys look around, R recovers the car, L toggles headlights, H is the horn, M opens the map, Enter goes into a location, Esc pauses.
- Disk: C: is nearly full. Keep projects, logs and caches on D:.
