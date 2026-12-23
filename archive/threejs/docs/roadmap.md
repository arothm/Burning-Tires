# Roadmap: PC (Electron) + WebGPU + PBR-Enhanced Low-Poly

What it takes to turn Burning Tires from a browser game into a PC game with a WebGPU renderer, full graphics options and an Android skeleton, while bringing every asset up to [art-direction.md](art-direction.md). The starting point is [audit.md](audit.md).

## Decisions (2026-12-19)

| Topic | Decision |
| --- | --- |
| Platform | **PC first, shipped as an Electron app** (Windows, macOS, Linux). Not a browser game. |
| Renderer | **`WebGPURenderer` with automatic WebGL2 fallback.** All materials are TSL node materials, so the same code runs on both backends. New `onBeforeCompile` or `ShaderMaterial` code is not allowed. |
| Ray-Tracing setting | **Screen-space ray tracing**: ray-marched reflections (SSR) plus global illumination (SSGI). No browser or Electron API exposes hardware RT cores. |
| Resolutions | 1280×720, 1920×1080, 2560×1440, 3840×2160 (16:9). |
| Android | **Skeleton only for now**: a Capacitor shell, touch controls wired into the input system, a phone HUD layout and a mobile preset. No tuning yet. |
| Art style | **PBR-Enhanced Low-Poly**: smooth low-poly meshes, all detail in PBR maps and node graphs. |

## Graphics options (target spec)

Each option maps onto a feature already in Three.js 0.187's WebGPU build.

| Option | Values | Drives |
| --- | --- | --- |
| Resolution | 720p / 1080p / 1440p / 4K (16:9), plus a render scale of 50–100% with FSR 1 upscaling | Electron window size; `renderer.setSize` and pixel ratio; `FSR1Node` |
| Display mode | Windowed / Borderless / Fullscreen | Electron `BrowserWindow` |
| Textures Quality | Low / Medium / High / Ultra | Resolution multiplier for every generated texture (×0.25, ×0.5, ×1, ×2), cached per level |
| Anisotropic Filtering | Off / 2× / 4× / 8× / 16× | Sampler `anisotropy`, capped to what the adapter supports |
| Anti-Aliasing | Off / FXAA / SMAA / TRAA / MSAA 4× | `FXAANode`, `SMAANode`, `TRAANode`, renderer `samples` |
| Shadows Quality | Off / Low / Medium / High / Ultra | Shadow map size 1024–4096, cascade count, soft filtering |
| Shadows Draw Distance | 50 / 100 / 200 / 400 m | `CSMShadowNode` far distance |
| Ambient Occlusion | Off / SSAO / GTAO / GTAO High | `SSAONode`, `GTAONode` |
| Ray-Tracing | Off / Low / Medium / High / Ultra | `SSRNode` (Low and up), `SSGINode` (High and up), ray steps and resolution per level |
| Frame Rates | 30 / 60 / 120 / 144 / 165 / 240 / Unlimited, plus VSync | Frame limiter in the game loop; Electron flags lift the refresh cap for Unlimited |
| Motion Blur | Off / Low / High | `MotionBlur` with a velocity buffer (replaces today's speed shader) |
| Bloom | Off / Low / High | `BloomNode` strength and threshold |
| Level of Details | Low / Medium / High / Ultra | LOD distance bias for cars, traffic, people, trees, lamps and buildings |
| LOD Render Distance | 250 / 500 / 1000 / 2000 m | Far-plane culling for props, traffic and people; switch to skyline impostors |
| Water Quality | Low / Medium / High | River shader: normal layers, foam, refraction, wave detail |
| Water Reflections Quality | Off / Probe / SSR / Planar (half) / Planar (full) | Reflection source for the river |

Presets are **Low, Medium, High, Ultra and Custom**. Any change to a single option switches the preset to Custom.

The **UI scales with resolution**: it is laid out at 1080p and scaled by `height / 1080`. Any window that isn't 16:9 shows the game letterboxed or pillarboxed at 16:9.

**Proposed performance targets** (to be confirmed on real hardware): Medium at 1080p and 60 fps on a GTX 1660 / RTX 3050 class GPU; High at 1440p and 60 fps on an RTX 3060 / RX 6600 XT; Ultra at 4K and 60 fps on an RTX 4080 class.

## Status (2026-12-19)

| Phase | State |
| --- | --- |
| 0: Electron shell and settings | Done. Portable Windows exe; saves and settings in files through IPC; settings schema v2 with presets. The installer and the macOS/Linux packages are not built yet. |
| 1: WebGPU core | Done. `WebGPURenderer` with WebGL2 fallback, `RenderPipeline` post chain (GTAO/SSAO, SSR, SSGI, bloom, motion blur, FXAA/SMAA/TRAA/MSAA), reflection probe. FSR upscaling and the shared TSL material library and weathering node are still open. |
| 2: port every family | **The port is done**: no `onBeforeCompile`, `ShaderMaterial`, GLSL or `Points` remain, and particles are instanced sprites. The catalog and free roam run with no console errors on real WebGPU (RX 6600, D3D12) and on WebGL2. The per-family **audit fixes** in the table below are mostly still open. |
| 3: options, presets, performance | Partly done. Every option is wired and switches live on both backends without errors. Shaders precompile on the loading screen in every render context: the scene pass's MRT, the reflection probe's cube target, and a hidden warm-up frame for shadow-map and post pipelines. Before that, free roam froze for about 30 s on its first frames under WebGPU. First measurements at 1080p on the RX 6600 (taken while other GPU work was running, so rough): Medium ≈ 47, High ≈ 43–60, Ultra ≈ 31 fps. The tuning pass and the FPS overlay are still to do. |
| 4: Android skeleton | Done as a skeleton: Capacitor project, touch controls, phone layout, Mobile preset, debug APK. |

**Port notes** (also in CLAUDE.md, TSL conventions):
- Shadow passes build a material's `colorNode` against the shadow-pass material. `slots()` returns an opaque colour there, and direct `colorNode` assignments go through `shadowOpaque()`.
- Materials with a custom fragment node get a zero MRT through `fxOut()`. The engine blends the normal, material and velocity targets with `MaterialBlending`.
- SSR and motion blur need texture inputs (`convertToTexture`). SSR is weighted by glossiness so rough surfaces don't halo the car.
- Electron smoke tests: `BT_SMOKE`, `BT_SMOKE_STEPS` and `BT_DEV_URL`. `?backend=webgl` forces the fallback for one session.

## Phases

The order matters: each phase builds on the one before. Android (phase 4) is the exception and can run at any time after phase 0.

### Phase 0: Electron shell and settings skeleton
- An Electron main process that loads the Vite build through a custom `app://` protocol, plus a dev mode that loads the Vite server.
- Window size from the Resolution setting; borderless and fullscreen modes; flags for an uncapped frame rate; WebGPU enabled on Linux.
- Saves and settings move from `localStorage` to files in the app's data folder through IPC, with a one-time migration of existing saves.
- A versioned **settings schema** for every option in the table above, with the presets. Wire what today's WebGL engine can already do.
- The settings screen is rebuilt as a PC-style menu with tabs (Display, Graphics, Audio, Controls).
- Packaging for Windows (installer), macOS and Linux.

### Phase 1: WebGPU renderer core
- `three/webgpu` `WebGPURenderer` with WebGL2 fallback; the active backend is reported in the settings screen.
- A `RenderPipeline` post chain: AO, ray tracing (SSR and SSGI), bloom, motion blur, anti-aliasing, FSR upscaling and output, each driven by its setting.
- Cascaded shadows, PMREM environment, the reflection probe and the time-of-day lighting presets.
- **A shared TSL material library**: car paint (flake and clearcoat), glass (with dirt and rain), metals (brushed and machined), rubber, plastics, concrete, asphalt, brick, foliage and emissive signage.
- **The shared weathering node** (dust, grime, splash, edge wear, wetness) and the AO bake helper. These fix the two biggest audit findings everywhere at once.
- At the end of this phase the game runs on WebGPU with simplified materials, and the catalog shows the material library.

### Phase 2: port and upgrade every asset, one family at a time
Each step ports that family's GLSL to TSL **and** applies its audit fixes in the same pass. Done means the art-direction checklist plus a catalog contact sheet on both the WebGPU and WebGL2 backends.

| Step | Family | Audit fixes included |
| --- | --- | --- |
| 2a | Car platform (19 cars) and wheels | Smooth calipers; rim finish and brake dust; wheel corner ≤ 5 draws; dirt and wear masks; dirty glass |
| 2b | Pico GTi (hero) | ≤ 40 materials; fabric, stitching and wear on seats and driver; trim and door cards; albedo and emissive fixes |
| 2c | Police and traffic | Calipers; instancing in TSL; light bars as nodes |
| 2d | Pedestrians | Baked clips in a TSL vertex graph |
| 2e | **City ground, roads, sidewalks, grass** | Colour and roughness variation, cracks, patches, stains, oil, puddles, wetness |
| 2f | Buildings and skyline | Roofs and roof props; facade weathering; impostor skyline from the real building styles |
| 2g | Trees and park | Smooth park furniture; pigeon albedo |
| 2h | River and water | Water Quality and Water Reflections options; quay ground; gulls |
| 2i | Skyway and bridges | Weathered concrete; VMS and delineator albedo |
| 2j | Race furniture, gantry, grandstand, billboard, lamps, markers | Grandstand and billboard rebuilt to 100% finished; decals take the road's roughness and wear; gantry AO |
| 2k | Effects | Particles become instanced sprites (WebGPU has no point sizes), optionally compute-driven; motion blur takes over from the speed shader |
| 2l | Sky, atmosphere, showroom, catalog | Showroom brought up to hero standard; catalog lighting on the new pipeline |

Also delete the dead `leafMaterial` and `treeGeometries` in `props.js`.

### Phase 3: options, presets and performance
- Every option fully live, presets tuned, and the Custom preset working.
- A performance pass at 720p, 1080p, 1440p and 4K on both backends against the targets above, plus an in-game FPS and frame-time overlay.
- Shader warm-up and compile hiding (precompile on the loading screen) so first-time effects don't stutter.

### Phase 4: Android skeleton (independent, can start after phase 0)
- A Capacitor project (`android/`) that wraps the same build.
- Platform detection (`desktop` / `android`) that picks input, UI layout and default preset.
- A touch input source feeding the existing input actions: steering (tilt or on-screen), throttle and brake pedals, nitro, handbrake, camera and pause.
- A phone HUD layout for 18:9 to 21:9 screens with safe-area insets.
- A Mobile graphics preset (WebGL2 fallback expected on most devices).
- No store build, no performance tuning: just the structure.

## Risks

- **Size of the port.** 147 GLSL blocks have to be re-authored as node graphs. Doing it family by family keeps the game runnable between steps.
- **WebGL2 fallback differences.** Some nodes (SSGI, large shadow cascades) may be too heavy or limited on WebGL2. Those options get capped on that backend instead of crashing.
- **Points to sprites.** The particle rewrite touches the effects that were just tuned; they must be re-checked against the W16 screenshots.
- **Linux WebGPU** in Electron still needs Vulkan flags and varies by driver; it falls back to WebGL2 there.
