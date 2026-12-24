# Unity port plan

On 2026-12-20 the game moved from three.js/Electron to **Unity 6 (6000.7.1f1) with URP**, for PC (Windows) and Android from one project. The three.js game is archived in `archive/threejs/` and is the **spec** for behaviour and looks. Port what it does, not how its JavaScript does it.

## Decisions

| Topic | Decision |
| --- | --- |
| Engine | Unity 6000.7.1f1, URP 17.7 |
| Platforms | Windows (Mono) first; Android (IL2CPP, ARM64) secondary |
| Pipeline assets | `PC_RPAsset` (Forward+, SSAO) and `Mobile_RPAsset` (Forward). PC presets Low to Ultra adjust the PC asset at runtime (`GraphicsOptions`). |
| Assets | C# editor generators (`Assets/BurningTires/Editor/Generators`) create meshes, textures and materials **once** and save them to `Assets/BurningTires/Generated`. No downloaded or store assets. |
| Physics | The archived tyre, engine and gearbox model, ported to C# on a Rigidbody with raycast suspension (`VehicleController`). PhysX handles walls, kerbs, slopes and car contact. |
| Input | Input System package: keyboard, gamepad, and on-screen touch controls. |
| UI | UI Toolkit built in code (`GameUI`, `Hud`, `Menus`, `TouchControls`) on one panel scaled from 1920×1080 by the screen height (`Generated/UI/GamePanel.asset`, `UI/Game.uss`, Inter font, OFL). Icons are vectors drawn with Painter2D (`VectorIcons`). Rows, pills and sliders work with keyboard, gamepad, mouse and touch; phones get their own HUD layout, bigger targets, safe areas and no keyboard hints (`-bt-touch` shows it on PC). |
| Light Bouncing option | Replaced Ray-Tracing on 2026-12-22. One bounce of diffuse light in screen space (`LightBounceFeature`, `LightBounce.shader`), half resolution, after the opaque scene; the level sets reach and samples. Street lamps near the camera also get a bounce light, which is all the option does on phones. Screen-space reflections belong to Water Reflections (High, Ultra). |
| Ambient occlusion | SSAO and SSAO High (URP's renderer feature) in place of the spec's GTAO. |
| Suspension | Preloaded per corner so the car sits at its design ride height. |
| City | Planned on a grid in layout space and bent into curved streets by a smooth warp (`CityLayout.Warp`/`Unwarp`); generators bend finished meshes (`MeshBuilder.Bend`), runtime systems convert at the edges. Blocks are a driveable kerb-height surface with sloped kerbs (one mesh collider). A 12 km generated terrain with hills, a river valley and forests surrounds the city (`TerrainGen`). Static geometry merged per 300 m chunk and per material.. Buildings come from `BuildingGen` (eight wall styles, shop fronts, rows of houses, towers with setbacks) with the `BurningTires/Facade` shader, which traces a furnished room behind every window. Repeated parts and street furniture are instanced pieces (`CityDetailGen`, drawn by `CityDetail`); light props can be knocked over (`StreetProp`). |
| Traffic | Twenty everyday cars of their own (`Data/traffic.json`), with variants such as a taxi; kinematic cars that become dynamic bodies when knocked. |
| Pedestrians | A rigid 13-bone skinned skeleton posed on the CPU by procedural clips (walk, idle, phone, run, startled, leap back, dive and get up). They predict each car's path and step back, sprint or dive clear in time. |
| Time of day | A 24-hour clock (a day every 12 minutes) blending the archived lighting keyframes; lit windows come from an emission map over 4×4 bays; the lamps nearest the camera get real spot lights (Forward+). |
| Effects | Shared world-space particle systems fed with `Emit()` (smoke, sparks, flames); skid marks are a ring-buffer mesh rather than decals, so they also work on phones. |
| Audio | Synthesized in `OnAudioFilterRead` (engine voice, tyres, wind, nitro, siren) on a looping DC clip so 3D attenuation still applies; one-shots are generated clips. |
| Saves | `career.json` and `settings.json` in the persistent data folder, written atomically. Test runs (`-bt-autodrive`, `-bt-race`) never write the career save. |
| Installer | No installer tool on the build machine: the PC build ships as a portable zip. |

## Phases

### U0: project and first playable (done 2026-12-20)
- URP project in the repo root; three.js code archived.
- Generators: smooth lofted car body (from the CarSpec stations), lathed wheels, a city grid (roads, markings, kerbs, pavements, buildings in three facade styles, lamps), PBR textures (asphalt, paving, concrete, facades, gravel, tyre, brushed metal, paint detail, ground).
- Pico GTi with the ported physics, chase and bonnet cameras, HUD, touch controls, graphics presets (F5 to F8), test hooks (`-bt-autodrive`, `-bt-shot`, `-bt-log`, `-bt-quit`, `-bt-preset`).
- Build scripts for the PC exe and the Android APK.

### U1: driving feel and the car roster (done 2026-12-20)
- Tune the suspension, anti-roll and force height against the three.js handling. Port damage (`Damage.js`, `PicoDamage.js`) and wall-scrape events.
- Port all 19 cars: specs, identities (`identity/identities.js`, `idParts.js`) as generator parameters, LODs, liveries and paint options.
- Pico hero detail: interior, mechanics and lights (`pico/`).

### U2: the open world (done 2026-12-20)
- Port `OpenWorld.js` and `World.js` layout: districts, skyway, river and quays, park, grandstand, gantry, billboards, race furniture.
- Trees (with wind), people, traffic (`Traffic.js`, `trafficCar.js`), pedestrians.
- Static batching or GPU Resident Drawer with GPU occlusion culling; LOD groups; HLOD for distant blocks.

### U3: game flow (done 2026-12-20)
- Career, garage and showroom, free roam, race events (`Race.js`, `RaceRoute.js`, `Track.js`), AI drivers (`AIDriver.js`), police chases (`Police.js`), save files.
- Menus and settings screen (UI Toolkit), with every graphics option from the spec.

### U4: look and atmosphere (done 2026-12-20)
- Time of day and night: lit windows, street lights (Forward+), car lights with cookies, wet roads.
- Effects with Particle System (tyre smoke, sparks, nitro flames, skid marks as decals).
- Decide and build the "Ray-Tracing" option (see Decisions). Water quality and reflections.
- Audio: engine synthesis ported from `AudioSystem.js` (`OnAudioFilterRead`), or generated clips.

### U5: performance and platforms
- Targets: Medium 1080p, High 1440p, Ultra 4K at 60 fps (GPU classes in the archived roadmap). Profile with the Unity Profiler and Frame Debugger.
- Android: Mobile preset tuning, touch layout and safe areas, ASTC textures.
- Installer for Windows.
- Measured 2026-12-20 on an RX 6600 (DX12): High 1600×900 130–195 fps, Ultra 1080p about 145 fps average in a night race with police, Low about 300 fps. Startup hitch down from 18 s to 2–7 s by baking the minimap in the editor.
- First-use shader (PSO) hitches on DX12: fixed with `GraphicsStateCollection` recordings in `StreamingAssets/PSO`, warmed at startup (186 states, about 1 s on a cold driver cache). Coverage check on unrecorded scenes: 0 states missed in free roam, 1 in a skyway race (then recorded too).
- Still open: one pause of about 0.3 s roughly 5 s after a race starts (also present before the effects and time of day existed, so not shader-related; needs the Profiler); Android PSO recordings (need a device, Vulkan); profiling on an Android device.

### Graphics options (2026-12-21)
Fourteen options, each Low/Medium/High/Ultra (some also Off), shown as pills: Textures Quality, Anisotropic Filtering, Anti Aliasing, Shadows Quality, Shadows Draw Distance, Ambient Occlusion, Ray-Tracing, Frame Rates, Motion Blur, Bloom, Level of Details, Level of Details Render Distance, Water Quality, Water Reflections Quality. The model is `GraphicsOption`/`GameSettings.Options`; settings files older than version 2 get their preset re-applied.

### Test flags added 2026-12-21
`-bt-camyaw <deg>` swings the chase camera around the car for screenshots; `-bt-diag` logs the player car's wheel renderers; `-bt-touch` shows the phone HUD on PC.

### Flow added 2026-12-22
- `Boot.unity` is the first scene: a loading screen (`UI.Overlay`) while the city loads and the pipeline states compile. The same overlay covers entering the city, races and retries, and shows the frame rate.
- Garages, dealers and tuning shops open in furnished rooms (`ShowroomGen`, `World.Showroom`) with a card strip, a spec card and a car that turns (`MenusShop`). Menu pictures of the cars are rendered by `CarThumbs`.
- PC controls: WASD drive, Left Shift nitro, Space handbrake, C camera, arrow keys look (hold), L headlights, H horn, Enter/E enter, M city map (`MapView`), R reset, Esc pause.
- The artwork (`UI/Art/menu_0..4.jpg`) is painted by `KeyArt`: the game stages cars, place, hour and weather, `PlayTest` photographs the scene (views `k0` to `k4`), and `KeyArt.Paint` turns the photographs into posters. The main menu fades between all five and draws no 3D world behind them; the loading screens use 0 (start), 1 (free roam) and 3 (races). Shoot them again after the cars change.

### Point 12 (realism), step by step
Each step is shown as screenshots for approval before it ships. 1 buildings and street furniture; 2 cars; 3 people; 4 trees, plants and ground; 5 effects and weather; 6 textures and wear overall.

Step 1 was approved and shipped on 2026-12-22. Steps 2 to 6 were finished together with the 54 km² map ([map-plan.md](map-plan.md)):

- 2 cars: rebuilt bodies, cabins and lamps.
- 3 people: `PedestrianGen` builds twelve skinned people with faces, hands, hair and clothes; `Person.shader` colours each walker with one material.
- 4 trees, plants and ground: `TreeGen`, `FoliageTex` and the terrain, by region.
- 5 effects and weather: `Weather` (clear, fair, cloudy, overcast, rain, storm), `Sky.shader`, rain, splashes, spray, dust and lightning. The "Weather Effects" option sets the cost.
- 6 textures and wear: `Ground.shader` and `TextureGen.WearNoise`.

Saving a skinned mesh over an existing asset must go through `GenAssets.SaveMesh`: `EditorUtility.CopySerialized` left old vertices under new triangles.

## Mapping from the archived code

| three.js (archive/threejs/src) | Unity |
| --- | --- |
| `vehicles/Vehicle.js` | `Runtime/Vehicles/VehicleController.cs` |
| `vehicles/specs.js` | `CarSpec` assets in `Assets/BurningTires/Data` |
| `vehicles/CarModel.js`, `identity/*` | `Editor/Generators/CarGen.cs` |
| `world/OpenWorld.js`, `World.js`, `buildings.js`, `lamps.js`, `river.js`, `skyway.js`, `trees.js`, `people.js` | `Runtime/World/CityLayout.cs` (layout), `Editor/Generators/WorldGen.cs`, `TreeGen.cs`, `PedestrianGen.cs`, `PropGen.cs` |
| `world/Traffic.js`, `trafficCar.js`, `Pedestrians.js` | `Runtime/World/Traffic.cs`, `TrafficCar.cs`, `Pedestrians.cs`, `Person.cs` |
| `world/RaceRoute.js`, `Track.js`, `game/Race.js` | `Runtime/World/RaceTrack.cs`, `Runtime/Game/RaceSession.cs` |
| `game/AIDriver.js`, `game/Police.js` | `Runtime/Vehicles/AIDriver.cs`, `Runtime/Game/Police.cs` |
| `game/Career.js`, `main.js`, `FreeRoam.js` | `Runtime/Game/Career.cs`, `CareerData.cs`, `GameManager.cs` |
| `ui/*` menus | `Runtime/UI/Menus.cs`, `GameUI.cs`, `VectorIcons.cs` |
| `world/Atmosphere.js` | `Runtime/World/DayNight.cs` |
| `fx/Effects.js` | `Runtime/Vehicles/CarFx.cs` |
| `core/AudioSystem.js` | `Runtime/Vehicles/CarAudio.cs`, `Runtime/World/SirenAudio.cs` |
| `core/textures.js`, `vehicles/carTextures.js` | `Editor/Generators/TextureGen.cs` |
| `core/Input.js`, `ui/TouchControls.js` | `Runtime/Vehicles/CarInput.cs`, `Runtime/UI/TouchControls.cs` |
| `game/CameraRig.js` | `Runtime/CameraRig/ChaseCamera.cs` |
| `core/settings.js`, `core/Engine.js` options | `Runtime/Core/GraphicsOptions.cs` |
| `ui/UI.js` HUD | `Runtime/UI/Hud.cs` |
