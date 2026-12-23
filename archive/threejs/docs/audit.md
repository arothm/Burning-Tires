# Audit: every model against "PBR-Enhanced Low-Poly"

Date: 2026-12-19. Measured in the Model Catalog (all 37 entries, 60 exhibits including variants) with `.claude/audit.js`, plus a code read of everything the catalog does not show: city ground, grass, sidewalks, sky, skyline and showroom. The standard is [art-direction.md](art-direction.md). The plan that acts on this audit is [roadmap.md](roadmap.md).

## How to read the numbers

- **Finished**: the share of an exhibit's surface area whose material has varying roughness *and* normal detail, through maps or a custom shader. The art direction wants 100%.
- **Const. rough / No normal / No AO**: materials covering at least 2% of the surface that use a single roughness value, have no normal or bump map, or have no AO map. Custom shaders are counted as finished, and were checked by eye in the screenshots.
- **Faceted**: meshes where more than 60% of triangles are flat-shaded and point in more than 40 directions, which means a curved surface shaded as facets.
- **Albedo**: non-glass materials with no colour map that are outside sRGB 18–247. Pure white on trees, gulls and pigeons is a false positive, because those are tinted per instance.

## Scorecard

| Item | Tris | Draws | Finished | Verdict | Main gaps |
| --- | ---: | ---: | ---: | --- | --- |
| Platform cars ×19 | 24.9k–27.1k | 30–36 | 92–94% | **Good** | Faceted brake calipers; glass is spotless; no dirt or wear layer |
| Pico GTi (hero) | 60.7k | 116 | 81% | **Needs work** | 53 materials (budget 40); untextured door cards and black trim; seats and driver read as smooth grey blobs in the cockpit; 5 pure black/white albedos; 5 emissives without maps |
| Wheel & brake ×5 | 2.25k–2.36k | 9 | 59–62% | **Needs work** | 9 draws (budget 5); rim and spoke face at constant roughness with no brushed or machined finish and no brake dust; faceted caliper |
| Start gantry | 1,980 | 4 | 100% | Good | No AO at the truss joints; lamp housings too black (17) |
| Track section | 2,176 | 14 | 60% | **Needs work** | Barrier steel and posts untextured; kerbs and blocks at constant roughness |
| Grandstand | 1,424 | 4 | 27% | **Poor** | Structure and trusses untextured (71% of the surface); the roof is a flat white slab |
| Street lamp | 216 | 2 | 100% | Good | — |
| Billboard | 250 | 3 | 16% | **Poor** | Frame and back panel (84%) untextured: a plain dark slab from behind |
| Street tree ×3 | 676–740 | 1 | 100% | Good | — |
| City building ×4 | 92–206 | 3–4 | 77–93% | Fair | Roofs and roof props untextured; repetitive facades; no weathering (rain streaks, grime at street level) |
| River & bridges | 13.8k | 22 | 56% | Fair | The quay ground uses the city ground material (see below); gulls pure white |
| Skyway | 5,958 | 15 | 45% | Fair | Ground as above; concrete is clean, uniform grey; VMS housing too black (6); delineators 255 white |
| Race furniture | 1,308 | 8 | 15% | **Poor** | Road plane at constant roughness; painted decals (grid boxes, start line) have no roughness, normal or wear of their own |
| Map markers ×6 | 330–462 | 5 | 100% | Good | — |
| Traffic car ×5 | 1.1k–1.2k | 1 | 100% | Good | — |
| Police unit ×5 | 25.8k–27.4k | 33–39 | 97–98% | Good | Faceted calipers (from the platform) |
| Pedestrians | 9.8k crowd / 700 single | 1–2 | 100% / 60% | Good | The 60% is the catalog floor, not the figure |
| Effects lab | 24.9k | 31 | 98% | Good | — |
| Park block | 11.9k | 21 | 46% | **Needs work** | Street and sidewalk at constant roughness; benches and bins are faceted (1,100 tris, 76% flat); pigeons pure white |

Every catalog item is within its triangle budget. The draw-call overruns are the wheel corner (9 vs 5) and the Pico's material count (53 vs 40).

## Not in the catalog (code read)

| Surface | Where | Finding |
| --- | --- | --- |
| **City ground** (largest area in the game) | `OpenWorld._buildGround` | Flat `#2b2c2f` with constant roughness 0.92 and a faint concrete normal map at 1/10 scale. No colour variation, cracks, patches, stains, oil or puddles. **Highest-impact fix in the audit.** |
| Grass | `OpenWorld._buildGround` | Colour map only, roughness 1 constant, no normal map |
| Sidewalks | `OpenWorld` walk mesh, `Track.js` | Colour and normal maps, but constant roughness; looks overexposed in day shots |
| Concrete, steel, location frames | `OpenWorld` (concrete, steel, `t0`) | Constant roughness; the steel has no maps at all |
| Roads | `OpenWorld` road meshes | **Good**: colour, roughness and normal maps, plus reflections |
| Skyline ring and distant windows | `Atmosphere.js` | `MeshBasicMaterial` boxes. Acceptable as LOD2, but they look washed-out and generic in daylight; should become impostors of the real building styles |
| Showroom | `Showroom.js` | Turntable, walls and floor use flat materials; the hero presentation space has the least detail of all |
| Old leaf material | `props.js` `leafMaterial` | `flatShading: true`. **Dead code** (trees moved to `trees.js`); delete it |

## Findings across the whole game

1. **The wear and story layer is almost missing.** Outside the road, the tyres and a few props, nothing is dusty, wet, chipped, streaked or grimy. Cars are showroom-clean in a street race, and buildings and concrete have no weathering. This is the single biggest step from "good" to "maximum detail". It should be **one shared weathering node** (world-up dust, AO-driven grime, splash on lower surfaces, edge wear, rain wetness), not per-asset hacks.
2. **Baked AO maps are unused.** Outside custom shaders, no material has an AO map. Crevice and contact shadow comes only from screen-space AO, which disappears at its edges and when AO is turned off. Bake AO per vertex at build time, or derive it in the shader for merged props.
3. **Constant roughness on big surfaces.** City ground, grass, sidewalks, grandstand, billboard, barrier steel, race decals, rims and roof tops all use a single roughness value.
4. **Faceting on curved parts.** The brake calipers (every car and police unit) and the park furniture break the smooth-shading rule.
5. **Albedo extremes.** About 8 materials use pure black (5–17) or pure white (255): Pico trim, visor and emissive parts; gantry lamp housings; skyway VMS and delineators; gulls and pigeons. They should be clamped to sRGB 20–245.
6. **Hero interior.** In the cockpit camera the Pico's seats and driver read as smooth, grey, untextured shapes. Stitching, perforation, fabric weave, wear on the bolsters and suit seams should be visible at that distance.

## WebGPU readiness

> **Update 2026-12-19:** every blocker below is cleared. All shaders are TSL, particles are instanced sprites, and the post chain runs on `RenderPipeline`. The table is kept as the record of what the port covered. See the status in [roadmap.md](roadmap.md).

The renderer must move to `WebGPURenderer` (with automatic WebGL2 fallback). WebGPU runs **TSL node materials only**, so every custom shader has to be rewritten:

| Blocker | Count | Notes |
| --- | ---: | --- |
| `onBeforeCompile` shader injections | 59 in 21 files | Car paint, detail maps, glass, wind, traffic and police instancing, roads, water, buildings and more. All become TSL node graphs. |
| `ShaderMaterial` (raw GLSL) | 22 in 14 files | Sky, particles, sparks, flames, beams, river and others |
| GLSL source blocks | 147 in 25 files | The amount of shader code to port |
| `EffectComposer` post chain | 1 file, 5 passes | Replaced by `RenderPipeline` with GTAO/SSAO, SSR, SSGI, Bloom, MotionBlur, FXAA/SMAA/TRAA nodes |
| Custom `TracedPass` (SSAO and SSR) | 1 file | Replaced by the built-in GTAO, SSR and SSGI nodes; this is what the Ray-Tracing setting drives |
| Points with `gl_PointSize` | 16 uses in 8 files | **WebGPU draws points at 1 pixel.** Smoke, skyline lights, beams and others must become instanced sprites (`SpriteNodeMaterial`), optionally compute-driven |
| `CubeCamera` reflection probe | 1 | Supported by WebGPU; re-check its render-target setup |
| `PMREMGenerator` | 3 | Supported |

**Consequence:** each asset's visuals are being rewritten anyway. The art-direction fixes in this audit should land **in the same pass** as each asset's TSL port, not before it. Doing them in GLSL first would mean writing them twice.
