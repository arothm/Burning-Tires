# Model upgrade prompts: every item in the Model Catalog

There is one ready-to-paste prompt for each catalog entry: 20 cars, the shared car platform and 17 world items. Each prompt stands on its own. It includes the project context, the current state of the model (measured in the catalog), what to add for realism, animations and effects, a triangle budget, and when the work counts as done.

**Art direction:** every prompt follows [art-direction.md](art-direction.md), "maximum detail with PBR low-poly". That means smooth-shaded low-poly meshes, with all non-silhouette detail in PBR maps. When a prompt and that document disagree, the document wins.

## Suggested order

1. **P0 Car platform**, before any single car. All 19 non-hero cars are built by `src/vehicles/CarModel.js`, so the per-car prompts build on top of it.
2. Per-car prompts (C1–C20). They can run in parallel once P0 has landed. Each one adds only that car's identity.
3. **W1 Wheel & brake** can run alongside P0 if one person owns `_wheelAssembly`/`_caliper`. Otherwise do it after P0.
4. **W7 Tree**, **W5 Lamp** and **W15 Pedestrians** before **W17 Park**, **W9 River** and **W10 Skyway**, because those dioramas reuse them.

## Current numbers (measured in the catalog, studio lighting)

| Item | Tris | Meshes | Materials | Textures |
| --- | ---: | ---: | ---: | ---: |
| Pico GTi (hero) | 152,118 | 279 | 103 | 29 |
| Other 19 cars | 45,124 – 56,660 | 62 – 70 | 43 – 48 | 11 – 12 |
| Wheel & brake (one corner) | 4,216 – 5,036 | 8 | 9 | 3 |
| Start gantry | 300 | 20 | 13 | 1 |
| Track section (40 m) | 1,936 | 14 | 7 | 11 |
| Grandstand | 924 | 22 | 3 | 1 |
| Street lamp | 60 | 5 | 3 | 1 |
| Billboard | 78 | 4 | 2 | 1 |
| Street tree | 268 | 4 | 4 | 0 |
| City building | 20 – 130 | 2 – 3 | 2 – 3 | 4 |
| River & bridges | 8,394 | 22 | 13 | 15 |
| Skyway | 3,356 | 19 | 11 | 12 |
| Race furniture | 230 | 18 | 6 | 5 |
| Map marker | 204 | 4 | 4 | 1 |
| Traffic car | 876 – 900 | 11 | 5 | 0 |
| Police unit | 45,280 – 56,032 | 64 – 65 | 45 – 46 | 11 |
| Pedestrian (single / crowd of 14) | 224 / 2,980 | 3 | 3 | 0 |
| Effects lab | 45,268 | 63 | 44 | 11 |
| Park block | 11,068 | 31 | 14 | 12 |

Notes from reading the code:

- **There is no LOD anywhere.** Every AI and police car is a full 45–56k-triangle model, so a grid of 8 cars is about 400k triangles before the city.
- On a generic car, the four wheels use about 20k of the ~47k triangles, because the spokes are beveled extrusions.
- Buildings are 4-wall boxes, so city realism depends entirely on shaders.

---

## P0 · Car platform (all 19 non-hero cars)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no physics or game engine and NO downloaded assets: every mesh, texture (canvas-generated, see src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, code in src/game/catalog/). It shows tris/meshes/materials/textures and has wireframe, studio/night lighting, slow-mo, view presets and per-model animation controls. Rendering: bloom, screen-space AO and reflections (src/core/TracedLighting.js; opt in with markReflective(mat, amount)), PMREM environment, a live reflection probe for materials in PROBE_MATS; quality presets low→ultra in src/core/Engine.js.
House rules: original designs only (no real brands, logos or recognisable real car designs). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, cache shared geometry/materials at module level, keep draw calls low, dispose everything you create. Keep the existing public API so the game and the catalog keep working. Every new animation gets a catalog control (toggle/action/slider) and, where useful, a view preset. Target: 60 fps on "medium" in a full race (8 cars + city).

TASK: Upgrade the shared procedural car platform in src/vehicles/CarModel.js (used by 19 of the 20 cars via createCarModel.js; the Pico has its own hero subclass and is out of scope). Make every car look like a realistic modern production car up close while costing FEWER triangles than today, and add LODs.

Now: lofted body (130 stations × ~60 ring verts), greenhouse with pillars, patch-based lights/grille/vents/shut lines, a box interior tub with a capsule driver, wheels at ~5k tris each (~20k of the car), 45–56k tris, 62–70 meshes, 43–48 materials per car. No LOD: AI and police cars render at full detail at any distance. Public API to keep: root, body, wheels[] {group, steer, spin, front, side, baseY, x, z}, steeringWheel, exhaustPoints, headPos, zF/zR, apply(st), enableHeadlights(), setPaint/setRims/setCaliper/setUnderglow, glow, shadow, dispose(), lightsBroken, PROBE_MATS. Damage.js dents meshes flagged userData.dentable.

Realism (geometry, only where it shows in silhouette):
- Adaptive station spacing: dense at the nose, tail and wheel arches, sparse along the doors. Add a sharp shoulder/character crease and a lower door crease through the section profile, with split normals on the crease so it reads crisp at low density.
- Wheel-arch lips with a rolled edge, an inner liner that follows the tyre, real gaps between bumpers and fenders.
- Mirrors with a proper aero housing and a separate glass, a windscreen cowl, a roof drip rail, a slim shark-fin antenna.
Realism (textures/shaders, zero extra triangles):
- Panel shut lines, door handles' recess, fuel flap outline, badges and lettering as a body-space detail atlas (normal + AO + emissive), replacing the current thin patch strips.
- Paint: metallic flake (fine noise normal under the clearcoat), subtle orange peel on the clearcoat normal, paint finish choices: gloss metallic, solid, pearl (iridescence), matte (high roughness, no clearcoat). Add a "finish" swatch in the catalog.
- Glass: tint gradient at the top of the windscreen, black ceramic frit band around every window edge (alpha in a mask texture), faint interior visible through it.
- Lights: reflector bowls, projector rings, LED strips and lens fluting as emissive + normal textures on the existing patches; separate amber indicator zones; the clear cover keeps the probe reflection.
- Underbody and wheel wells get baked-style AO gradients so the car sits on the ground.
- Interior: dashboard with a gauge texture, seats with stitching/perforation normal maps, a low-poly sculpted driver (~1.5k tris: helmet, visor, gloves, racing suit with seams in texture) whose hands follow the rim with two-bone IK (reuse the IK from src/vehicles/pico/PicoInterior.js).

Animations & effects (hook into apply(st) and the existing catalog CarExhibit controls):
- Wheels: above ~25 rad/s cross-fade the spokes to a radial-blur disc texture (the classic racing-game trick: looks right at speed and costs 2 tris); below it, real spokes.
- Tyre sidewall bulges and the tread flattens at the contact patch (vertex shader on the tyre, by load: susp[i]).
- Brake discs: heat colour ramp from dark red → orange → yellow-white in a shader, hottest at the pad track, cooling over seconds; the caliper stays fixed to the knuckle.
- Lights: LED clusters switch instantly, halogen/xenon fade in over ~150 ms; brake lights ramp with pedal; amber indicators blink (add st.indicator / hazard), reverse lamps already exist.
- Body: idle vibration scaled by cylinder count (4-cyl buzzes, V8 rocks, V12 nearly still), exhaust tips shake with rpm, tips get a heat-blued tint after a rev, a faint heat-haze sprite behind the tips when hot.
- Night: soft additive glare sprites on head/tail lamps facing the camera, a headlight ground pool decal that is cheaper than the SpotLights for LOD1/LOD2 cars.
- Dirt/wear: a grime mask (lower body, behind wheels) driven by a 0..1 parameter, plus scratch/scuff marks that appear with damage, sharing the detail atlas.

LOD and performance (required):
- Build three levels with THREE.LOD (or a manual swap in Vehicle.js by camera distance): LOD0 ≤ 38k tris and ≤ 30 draw calls (player car, showroom, catalog); LOD1 ≤ 10k (no interior detail beyond silhouette seats and driver, 24-segment wheels, lights as emissive texture only), used beyond ~25 m and for shadow casting; LOD2 ≤ 2.5k (hull, glass and blurred-wheel discs) beyond ~80 m. All levels share materials.
- Wheels at LOD0 ≤ 2.5k tris each including caliper and disc (remove bevels on hidden spoke faces, lower the lathe segments where curvature is low, put drilled holes and tread in textures).
- Keep the static merge (mergeStatic); keep moving parts separate.
- Add a catalog choice "LOD: auto / 0 / 1 / 2" so each level can be inspected in wireframe.

Done when: every car in the catalog shows the new detail from all view presets, the stats show LOD0 ≤ 38k tris and ≤ 30 meshes, LOD1/LOD2 exist and switch smoothly without popping (cross-fade or hysteresis), damage dents still work, the effects lab flames/smoke still attach, before/after screenshots and stats for three cars (Breeze SE, Kestrel GT, Spectre X), no console errors, and a race on "medium" holds 60 fps. Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

---

## Cars · Tier E

### C1 · Pico GTi (hero hatchback, `src/vehicles/pico/*`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls. Rendering: bloom, screen-space AO/reflections (src/core/TracedLighting.js; markReflective(mat, amount)), PMREM env, live reflection probe for PROBE_MATS.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, cache shared geometry/materials, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: The Pico GTi (1.6 I4 front-drive hot hatch, Tier E starter) is the game's hero car: src/vehicles/pico/PicoModel.js (panelised body, opening doors/bonnet/tailgate/fuel flap, folding mirrors, detailed lights, wipers), PicoInterior.js (working gauges, IK driver, pedals, gear lever, airbags), PicoMechanics.js (engine bay, live MacPherson/twist-beam suspension), PicoDamage.js (hinges, progressive damage, debris). It is the most detailed model in the game but far too heavy: 152,118 tris, 279 meshes, 103 materials, 29 textures. Make it MORE realistic while cutting its cost roughly in half.

Optimise first:
- Visibility-gated detail: the cabin (beyond seats, driver silhouette and dashboard top) and the engine bay only build/render when the camera is close or the part is open (door/bonnet open, cockpit/hood camera, catalog engine-bay/dashboard views). Use LOD groups that keep the animated pivots intact.
- Material consolidation: 103 → ≤ 40 by atlasing trim, switchgear, labels, reflectors and badges into a few canvas atlases; same-material parts per pivot merged (_finishPivots already does part of this).
- Triangle diet: reduce curve segments on hidden or small parts (bolts, hoses, wiring loom, springs), replace geometric grilles/speaker meshes/vent slats with normal-mapped planes, and use the shared detail atlas for shut-line seals where the panel gap already shows.
- Add LOD1 (≤ 12k) and LOD2 (≤ 2.5k) for when the Pico is an AI car or far from the camera.
Budget: LOD0 exterior ≤ 70k tris; + ≤ 30k for interior/engine bay only when visible; ≤ 120 draw calls; ≤ 40 materials.

More realism:
- Paint flake/orange peel, frit bands on glass, tyre contact-patch bulge, brake heat colour ramp and the blurred-wheel disc at speed (match the shared car platform if it has landed).
- Dirt and wear mask (sills, behind wheels, tailgate), paint scratches and bare-metal scrapes where dents land, cracked plastic on bumpers.
- Interior night mode: gauge backlight with needle glow, infotainment screen glow and reflections on the windscreen inside, footwell ambient light.
- Engine bay: heat shimmer over the exhaust manifold after revs, cooling-fan blur at high speed, a hose and belt that move with engine rock.

New animations & effects (with catalog controls):
- Cold start: starter crank shake, a high idle that settles, a puff of white condensation from the tailpipe that turns into a light steam trail at idle in "night" lighting.
- FWD hot-hatch cornering: the inside rear wheel lifts off the ground in hard cornering (roll + twist-beam), torque steer tug on the steering wheel during launch.
- ABS pulse under hard braking: brake-light flicker-free, but the steering wheel and pedal tremble, the tyres chirp-smoke in short bursts.
- Wipers with a wet-glass mode: a cheap animated droplet normal map on the windscreen that the wipers clear (mask follows the wiper arc).
- Damage: crumple progression on bumpers and bonnet (vertex displacement with a crease pattern rather than smooth dents), steam from a punctured radiator after big frontal hits, a flapping loose bumper corner at speed.

Done when: all existing controls, views, opening parts and the damage demo still work; the catalog shows ≤ 70k tris in the exterior overview and ≤ 100k with the bonnet and door open; before/after screenshots from every view preset (including engine bay, dashboard, boot, underbody) and wireframe; no console errors; a free-roam drive holds 60 fps on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### C2 · Breeze SE (3.0 V6 family sedan)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Breeze SE its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; car definition in src/vehicles/specs.js: SEDAN body, no spoiler, single exhaust, five-spoke rims, default colour #3d5a80). Today it is the generic lofted sedan: 45,212 tris, 62 meshes, 43 materials. Add per-car features through a features object on the spec (or a small CarModel subclass registered in createCarModel.js); do not hard-code the car id inside CarModel.

Identity: an honest, comfortable mid-size family sedan, a few years old.
- Body: softer, rounder section profile; a separate boot lid with its own shut lines; a chrome window surround and a thin chrome strip across the boot lid; body-colour door handles and mirrors; a plate recess; small mud flaps.
- Front: wide horizontal-slat chrome grille (slats as a normal/roughness-mapped patch, only the outer frame in geometry); halogen reflector headlights (a faceted reflector texture, no projector rings); amber side markers on the front fenders.
- Rear: wraparound tail lamps with separate amber indicator and white reverse sections; a single plain round exhaust tip under the bumper.
- Wheels: 16" five-spoke alloys with a higher-profile tyre (rimRatio already 0.68) and a plain painted-silver finish; small brakes, plain black calipers by default.
- Interior: beige cloth seats with a woven normal map, a bench-style rear seat, a simple dashboard with an analogue cluster texture.

Animations & effects:
- Soft suspension: more body roll, nose dive and squat than the sports cars (scale the CarExhibit spring targets per car via the spec, e.g. body.rollScale/pitchScale), a slow float after bumps.
- V6 idle: a smooth, mild shake; a short wisp of condensation from the single tip at idle in night lighting.
- Halogen lights fade in over ~150 ms and glow warm white (3200 K tint) rather than LED blue-white.
- Wear option (slider 0..1): faded clearcoat on the roof and bonnet, light grime behind the wheels.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls; LOD1/LOD2 inherit from the platform and must show the grille and lights through textures.

Done when: the catalog shows the car's own identity from every view preset, stats within budget, before/after screenshots and wireframe, softer ride visible in "Suspension over bumps", "Cornering" and "Hard braking", no console errors, no regressions on other cars.
```

### C3 · Mako Turbo (1.8 turbo I4 compact coupe)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Mako Turbo its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: COMPACT body shortened to 4.1 m, ducktail, single exhaust, five-spoke rims, green #2fbf4a). It is also the stand-in car of the catalog's Effects lab. Today: 45,256 tris, 62 meshes, 43 materials. Add features through the spec (features object or a small subclass in createCarModel.js), not by hard-coding the id in CarModel.

Identity: a light, cheeky turbocharged two-door coupe from the tuner scene.
- Body: short overhangs, frameless door glass with a slim rear quarter window, a gentle bonnet bulge, a small ducktail with a gurney lip.
- Front: a large lower opening with a visible front-mount intercooler core behind the bumper (one box with a fin texture and two short pipes), round fog lamps, a thin upper grille.
- Rear: a single large-bore exhaust tip ("cannon"), a black diffuser panel, smoked tail lamps.
- Wheels: 15–16" five-spoke with a polished lip; slightly stretched tyre look on the rear.
- Small touches: a tow strap on the front bumper (a short red band), a boost gauge pod on the A-pillar inside.

Animations & effects:
- Turbo: on lift-off after a rev, a quick blow-off puff (a tiny white particle burst from the bumper vent) synced with the existing blowOff() sound; lag: the body squat and exhaust flame arrive ~0.2 s after the throttle.
- Turbo heat: after repeated revs, faint heat shimmer through the intercooler opening and the exhaust tip heat-blues.
- Small, buzzy 4-cylinder idle vibration; the exhaust tip visibly trembles at idle.
- Pops and crackles: a short train of small flame pops on lift-off (more than one backfire, smaller each).

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls. Keep exhaustPoints correct for the single tip so the Effects lab flames, smoke and skid marks still line up.

Done when: identity visible from every view preset (including Front wheel and Exhaust), stats within budget, before/after screenshots and wireframe, the Effects lab still works with this car, no console errors.
```

### C4 · Ranger V6 (3.8 V6 budget pony coupe)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Ranger V6 its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: MUSCLE body shortened to 4.6 m, no hood scoop, no spoiler, two exhausts, five-spoke, brown #8c5a2b). It is the cheapest car in the game. Today: 45,124 tris, 64 meshes, 44 materials. Add features through the spec (features object or a small subclass), not by hard-coding the id in CarModel.

Identity: an older, affordable long-hood/short-deck pony coupe, well used.
- Body: a flat bonnet, a long boot deck, a slightly squarer section profile; a vinyl half-roof (leather-grain normal map, darker colour, chrome edge trim); a chrome side rubbing strip.
- Front: quad rectangular headlights recessed behind a full-width black egg-crate grille (texture), chrome front bumper with rubber over-riders.
- Rear: full-width horizontal tail lamps with ribbed lenses (ribs in the normal map), centred plate, twin turned-down exhaust tips.
- Wheels: 15" five-spoke with raised white sidewall lettering (texture) and a chrome centre cap.
- Wear: light surface rust on the lower door edges and wheel arches and sun-faded paint on the roof and bonnet (mask, slider "Age" 0..1).

Animations & effects:
- Softer, older suspension: big nose dive under braking, body wallow over bumps, visible roll in corners (per-car spring scaling via the spec).
- Lumpy V6 idle: the body rocks slightly side to side; the torque reaction rolls the body on revs more than modern cars do.
- Worn engine: a blue-grey oil-smoke puff from the tips on hard throttle and at cold start (reuse the smoke particles with a tint).
- A loose-sounding rattle: the chrome bumper vibrates a fraction more than the body at idle.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, the Age slider works, stats within budget, before/after screenshots and wireframe, no console errors.
```

## Cars · Tier D

### C5 · Vector RS (2.0 turbo hot hatch)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Vector RS its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: HATCH body, 0.13 ride height, wider flares 0.05, roof spoiler, two exhausts, mesh rims, orange #ff6a00). Today: 56,080 tris, 64 meshes, 44 materials (the mesh rims are the heaviest wheels). Add features through the spec, not by hard-coding the id in CarModel.

Identity: a modern, aggressive front-drive hot hatch.
- Body: boxy bolted-look wheel-arch extensions in textured black plastic, deep side skirts, a roof spoiler with small side winglets, a black roof option (two-tone paint control).
- Front: a honeycomb grille with a thin red accent line, large corner intakes, slim LED headlights with a light-guide DRL.
- Rear: a centre twin exhaust in a black diffuser, a rear fog lamp in the diffuser, tinted rear glass.
- Wheels: mesh rims rebuilt cheaply: keep the outer frame and 7 main spokes in geometry and put the cross-mesh into an alpha-tested/normal-mapped face plane (cut the wheel cost by at least half); big front brakes with red 4-piston calipers.
- Interior: bucket seats with harness slots, a red-stitched flat-bottom wheel.

Animations & effects:
- Three-wheeling: in hard cornering the inside rear wheel lifts clear of the ground (the classic hot-hatch stance); add it to the Cornering action and a dedicated catalog toggle.
- Torque steer: the steering wheel and front wheels tug during the Launch action; light front wheelspin smoke on launch (front axle, not rear).
- Lift-off pops: small flame crackles from both tips.
- LED lights switch instantly; sequential indicators in the rear lamps.

Budget: LOD0 ≤ platform target + 3k tris (and the wheels must come down from today's cost), ≤ +4 draw calls.

Done when: identity visible from every view preset, the three-wheel cornering reads clearly in slow-mo, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C6 · Cobalt GT (2.5 turbo I5 rally-bred coupe)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Cobalt GT its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: COMPACT body, wing 0.16, split-five rims, blue #1d4ed8). Today: 48,732 tris, 62 meshes, 43 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a rally-bred all-wheel-drive turbo coupe for the street.
- Body: a bonnet scoop for a top-mounted intercooler (the intercooler core visible inside the scoop via a fin texture), vented front fenders, a raised rear wing on tall uprights.
- Front: a bumper with a pod of two round auxiliary driving lamps, a lower skid-plate look in brushed aluminium.
- Rear: red mud flaps behind each wheel, a single large exhaust tip, a rally-style rear fog lamp.
- Wheels: split-five spokes, gold finish by default (rim swatch still works), slightly taller sidewalls.
- Livery option: a subtle stripe/number decal set as a canvas texture overlay on the paint (toggle).

Animations & effects:
- Anti-lag: on lift-off, a rapid irregular series of pops with small flames and sparks for ~1 s.
- AWD launch and burnout: all four wheels spin with smoke from all four tyres (the platform burnout is rear-only).
- Mud flaps flex backward with speed and flap over bumps (vertex shader bend, no bones).
- Five-cylinder off-beat idle: an uneven rhythmic shake of the body and exhaust tip.
- Lamp pod: auxiliary lamps switch on with the headlights and throw a wide low SpotLight (LOD0 only) or a ground pool decal.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, anti-lag and AWD burnout read clearly in slow-mo, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C7 · Saber 350 (3.5 V6 executive sports sedan)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Saber 350 its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: SEDAN body lowered to 0.13, quad exhaust, hood vents, split-five rims, black #16171a). Today: 49,008 tris, 68 meshes, 46 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a discreet, expensive executive sports sedan.
- Body: taut surfaces with one sharp shoulder line, shadow-chrome window surround and trim, a panoramic glass roof, a small boot-lid lip spoiler, flush door handles.
- Front: a wide single-frame grille with a fine 3D mesh texture, slim full-LED headlights with three horizontal light-guide strokes, active grille shutters behind the lower intake.
- Rear: thin LED tail lamps joined by a light strip, quad tips integrated in a gloss-black diffuser.
- Wheels: 19" split-five with a two-tone machined face (anisotropic brushed finish via MeshPhysicalMaterial anisotropy), blue calipers by default.
- Interior: leather with quilted diamond stitching (normal map), wood or carbon trim inlay, a wide digital cluster texture.

Animations & effects:
- Welcome sequence on "Headlights" on: the LED strokes light up one after another, then the tail strip sweeps outward (~1 s).
- Sequential indicators front and rear.
- Air suspension: the body lowers ~15 mm above 120 km/h and rises again at low speed (smooth, with the wheels staying put).
- Active grille shutters open with engine heat or high rpm.
- Active exhaust: tips are quieter-looking at idle, and a small flap/flame pop shows only in a "Sport" toggle.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, the welcome sequence and air-suspension lowering are clearly visible, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C8 · Bandit V8 (5.0 V8 classic-era muscle)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Bandit V8 its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: MUSCLE body with hood scoop, no spoiler, two exhausts, five-spoke, dark red #7c1010). Today: 46,074 tris, 66 meshes, 46 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a classic-era big-block muscle coupe.
- Body: chrome front and rear blade bumpers, a power-bulge bonnet with a cowl-induction scoop, chrome drip rails and window trim, a long flat boot.
- Front: twin round headlights per side recessed in a full-width grille (bars as a texture with the outer frame in geometry), a centre badge-free emblem plate.
- Rear: twin rectangular tail lamps set into a chrome panel, twin exhaust pipes exiting under the rear valance.
- Wheels: steel wheels with chrome trim rings and small centre caps OR five-spoke (toggle), raised white-letter tyres (texture), skinny front / fat rear look.
- Interior: bench-style front seats with tuck-and-roll vinyl (normal map), a thin wood-rim wheel, a floor shifter.

Animations & effects:
- Big torque reaction: on Rev the body rolls clearly toward one side and drops back; at idle a lumpy cam rhythm rocks the body and makes the tips vibrate.
- Launch: the nose lifts noticeably and the rear squats; on an aggressive launch the front wheels lift a few centimetres (wheel-stand), then drop back.
- Heavy burnout smoke from the fat rear tyres, darker and denser than the modern cars.
- Carburettor intake: a visible air-cleaner lid inside the cowl scoop, with heat haze above the bonnet after revs.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, launch wheel-stand and torque roll read clearly in slow-mo, stats within budget, before/after screenshots and wireframe, no console errors.
```

## Cars · Tier C

### C9 · Hornet S (turbo I4 sport compact, tuner build)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Hornet S its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: COMPACT body, roof spoiler, single exhaust, mesh rims, yellow #f5c400). Today: 56,008 tris, 62 meshes, 43 materials (heavy mesh rims). Add features through the spec, not by hard-coding the id in CarModel.

Identity: a heavily modified street-tuner compact.
- Body: bolt-on widebody fender flares with visible rivets (rivets in the normal map, flare outline in geometry), a vented carbon bonnet (carbon weave texture, two-tone against the paint), front canards, a tall roof spoiler.
- Front: a big open bumper with a visible intercooler, a tow hook, a thin carbon splitter with support rods.
- Rear: a large single side-exit or centre exit "cannon" tip, a carbon diffuser, smoked tail lamps.
- Stance: static negative camber on all four wheels and a lowered ride height, stretched-tyre look.
- Wheels: mesh rims rebuilt cheaply (outer frame + main spokes in geometry, cross-mesh in an alpha-tested face plane).
- Livery: a canvas-generated vinyl graphic overlay (abstract shapes, an invented sponsor-style wordmark) with a toggle.

Animations & effects:
- Blow-off flutter: a quick chain of tiny vent puffs on lift-off with the blowOff() sound.
- Two-step launch: flames and pops from the exhaust while held at the launch rpm, then the launch.
- Underglow: keep the platform underglow and add a reflection of the glow on the wheels and bumper undersides (emissive bounce tint).
- Bonnet vents emit heat shimmer after revs.

Budget: LOD0 ≤ platform target + 3k tris (wheels must come down from today's cost), ≤ +4 draw calls.

Done when: identity visible from every view preset, camber and livery toggles work, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C10 · Tempest GT (4.0 V8 grand tourer)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Tempest GT its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: GT body, no spoiler, two exhausts, five-spoke, teal #00b7c7). Today: 45,540 tris, 64 meshes, 44 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: an elegant, long-bonnet fastback grand tourer.
- Body: a long bonnet with a gentle central power dome, a sweeping fastback roofline, side gills behind the front wheels with a thin chrome blade, a hidden rear spoiler flush in the boot lid.
- Front: a wide, low grille with fine horizontal bars (texture), slim swept-back LED headlights.
- Rear: a thin full-width tail lamp line, twin oval tips.
- Wheels: 20" five-spoke with a diamond-cut face (anisotropic finish), large ventilated discs.
- Interior: tan leather with contrast stitching, a long centre console, ambient light strips.

Animations & effects:
- Active rear spoiler: rises out of the boot lid above 100 km/h (and in a catalog toggle) on two hidden struts, tilts up as an airbrake in Hard braking, retracts when slow.
- Flush door handles: pop out when the headlights come on or the car is "unlocked" (catalog action), retract when driving.
- Welcome puddle lights: at night, a projected pattern on the ground under each mirror (decal) when unlocked.
- Ambient interior lighting glow visible through the glass at night.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, the active spoiler and door handles animate smoothly, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C11 · Ronin R (3.0 twin-turbo I6 coupe)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Ronin R its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: COMPACT body stretched to 4.4 m, 0.12 ride height, wing 0.22, hood vents, two exhausts, turbine rims, white #e8e8ea). Today: 49,060 tris, 64 meshes, 44 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a long-nose straight-six twin-turbo coupe built for time attack. Keep the design original: no round quad tail lamps.
- Body: a long bonnet with two heat-extractor vents, wide front fenders with a vertical air outlet behind each wheel, roof vortex generators (a row of small fins, instanced), a carbon roof panel.
- Front: a large central intake showing the intercooler, a carbon splitter with canards.
- Aero: an adjustable GT wing on swan-neck mounts with big endplates; a carbon diffuser with tall strakes.
- Rear: angular LED tail lamps with a horizontal blade, twin tips plus a small separate wastegate "screamer" pipe beside them.
- Wheels: turbine rims as a cheap version (fewer, flatter blades with a normal map for the twist), large drilled discs.

Animations & effects:
- Wing angle: a catalog slider for wing attack angle (0–15°); the wing visibly flexes slightly at speed.
- Twin-turbo spool: a brief delay before the squat; a flame from the screamer pipe on lift-off, separate from the main exhaust backfire (add it to exhaustPoints as a secondary flame point).
- Front fender outlets emit faint heat shimmer after hard driving.
- Brake heat glow on the big discs visible through the turbine spokes.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls (instance the vortex generators).

Done when: identity visible from every view preset, wing slider and screamer flame work, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C12 · Stallion 5.0 (5.0 V8 modern muscle)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Stallion 5.0 its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: MUSCLE body with hood scoop and stripes, small wing 0.14, quad exhaust, five-spoke, orange #ff6a00). Today: 46,458 tris, 70 meshes, 48 materials. Add features through the spec, not by hard-coding the id in CarModel. Keep it original: no tri-bar tail lamps.

Identity: a modern, aggressive V8 muscle coupe.
- Body: the racing stripes continue over the roof and boot lid (one continuous decal), a functional bonnet scoop plus heat extractors, a sharp crease along the flank, a fastback roof.
- Front: angry slim LED headlights with a vertical DRL fang, a large upper grille and a lower splitter.
- Rear: a full-width segmented LED tail lamp bar, quad tips in a black diffuser, a small decklid wing.
- Wheels: 20" five-spoke in gloss black by default (rim swatch still works), staggered wider rears.

Animations & effects:
- Line-lock burnout: in Burnout the front brake discs stay locked (no front rotation, a front caliper glow at the end) while the rears spin; heavy smoke.
- Launch control: rpm holds with a rhythmic flame pop, the rear squats deeply, then launches.
- Sequential indicators across the segmented tail lamp bar; the bar animates a sweep on startup.
- Torque roll on revs, with the bonnet scoop shimmering with heat afterwards.

Budget: ≤ platform LOD0 + 3k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, line-lock burnout and startup sweep read clearly, stats within budget, before/after screenshots and wireframe, no console errors.
```

## Cars · Tier B

### C13 · Nomad RS (supercharged front-engine V8 muscle)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Nomad RS its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: MUSCLE body with scoop, ducktail, quad exhaust, five-spoke, blue #1d4ed8; 920 Nm, the most torque in its tier). Today: 46,262 tris, 70 meshes, 48 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a pro-street supercharged V8 muscle car.
- Engine: a supercharger blower protruding through a hole in the bonnet: a ribbed blower case (ribs in the normal map), a drive belt and pulleys at the front, and a polished scoop on top with throttle butterflies. This is the car's signature; spend most of the extra triangles here (≤ 2.5k).
- Body: a cowl-less bonnet around the blower, widened rear quarters over fat rear tyres, a ducktail.
- Rear: quad tips; a parachute-pack-style box is NOT wanted, keep it street-legal.
- Wheels: polished five-spoke with deep-dish rears; narrow front tyres, tall rear sidewalls.

Animations & effects:
- The blower belt and pulleys spin with rpm (texture scroll on the belt, rotation on the pulleys); the butterflies on the scoop open with throttle.
- The engine and blower rock on the mounts on revs, so the blower visibly twists in the bonnet hole.
- A blower backfire: on a big backfire a small flame puffs out of the scoop as well as the tips.
- Heat haze above the blower after revs; at night the hot exhaust tips glow faintly.
- Launch: big rear squat, slight front lift.

Budget: ≤ platform LOD0 + 4k tris, ≤ +5 draw calls. The blower must stay visible at LOD1 as a simplified shape.

Done when: identity visible from every view preset (add an "Engine" view on the blower), blower animation tracks rpm and throttle, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C14 · Valkyr GTS (4.4 twin-turbo V8 GT, homologation special)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Valkyr GTS its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: GT body at 0.11 ride height, wing 0.18, side intakes, hood vents, quad exhaust, split-five rims, green #2fbf4a). Today: 49,444 tris, 68 meshes, 46 materials. Add features through the spec, not by hard-coding the id in CarModel.

Identity: a front-engine GT racer for the road.
- Body: louvred vents on top of the front fenders (a few louvre blades in geometry, the rest in the normal map), a carbon roof, a deep front splitter, a fixed wing on swan-neck mounts.
- Front: a large intake with a vertical-slat grille texture, slim LED headlights with a motorsport-style lower lamp.
- Rear: a central twin exhaust in a carbon diffuser, slim tail lamps.
- Wheels: split-five, centre-lock style (one large nut instead of five, with a safety-pin detail in texture), carbon-ceramic discs (grey with a carbon texture) and yellow calipers by default.
- Interior: a roll cage behind the seats (a few tubes, ≤ 600 tris), carbon bucket seats.

Animations & effects:
- Airbrake: the wing's rear flap tilts up sharply in Hard braking, then returns.
- Carbon-ceramic brakes glow more orange than steel discs and shed tiny sparks at maximum heat.
- Fender louvres and bonnet vents shimmer with heat after hard driving.
- The roll cage is visible through the glass; the driver wears a HANS-style collar.

Budget: ≤ platform LOD0 + 3.5k tris, ≤ +4 draw calls.

Done when: identity visible from every view preset, airbrake and ceramic glow read clearly in slow-mo, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C15 · Kestrel GT (mid-engine V8 supercar)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Kestrel GT its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: SUPER body, wing 0.24, side intakes, hood vents, two exhausts, split-five rims, red #c81414). Today: 49,300 tris, 64 meshes, 44 materials. Add features through the spec (or a small subclass registered in createCarModel.js), not by hard-coding the id in CarModel.

Identity: a classic mid-engine V8 supercar.
- Engine: a glass engine cover behind the cabin with the V8 visible beneath it: a low-poly engine (cam covers, plenum, intake trumpets, ≤ 2k tris), on a dark engine bay with AO.
- Doors: dihedral doors (they swing forward and up) as separate pivots with the door glass and mirror.
- Body: deep side intakes feeding the engine, a rear mesh panel (texture) that shows the exhaust heat glow, an active wing.
- Front: a short nose with a nose-lift system, slim LED headlights.
- Wheels: split-five, front 19"/rear 20", drilled discs, red calipers.

Animations & effects:
- Dihedral doors open/close with a spring-damped motion (catalog toggle + "Door open" view).
- Active wing rises at speed and tilts as an airbrake in Hard braking.
- Nose lift: the front ride height rises ~40 mm on a catalog action (for ramps).
- The V8 rocks on its mounts under the glass; heat haze over the engine cover and the rear mesh glows red after revs.

Budget: ≤ platform LOD0 + 4k tris, ≤ +6 draw calls. The engine detail only at LOD0; at LOD1 the glass cover is opaque-dark.

Done when: identity visible from every view preset (add "Engine" and "Door open" views), doors and active aero animate smoothly, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C16 · Raptor R (4.0 twin-turbo V8 track supercar)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Raptor R its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: SUPER body lowered (nose 0.46, roof 1.14), big wing 0.28, wider fenders 0.055, turbine rims, yellow #f5c400). Today: 49,300 tris, 64 meshes, 44 materials. Add features through the spec (or a small subclass), not by hard-coding the id in CarModel.

Identity: a track-focused mid-engine supercar.
- Aero: a huge swan-neck wing with a DRS-style upper flap, a deep front splitter with dive planes/canards, exposed carbon on the lower body, a roof scoop (snorkel) feeding the engine, large rear fender outlets.
- Doors: butterfly doors (hinged on the A-pillar, swinging up and out).
- Wheels: centre-lock turbine rims (cheap blades + normal map), semi-slick tyres with a shallow tread texture, huge drilled discs.
- Underbody: titanium skid blocks under the floor.

Animations & effects:
- DRS: the wing's upper flap opens (slot gap widens) at high speed on straights and closes in braking/cornering; airbrake tilt in Hard braking.
- Bottoming out: over big bumps (Suspension over bumps at high speed) the skid blocks touch the floor and throw a short shower of bright sparks (use effects.scrape at the skid-block positions).
- Butterfly doors with spring-damped motion.
- Heat shimmer from the rear fender outlets; brake glow with occasional sparks at maximum heat.

Budget: ≤ platform LOD0 + 4k tris, ≤ +6 draw calls.

Done when: identity visible from every view preset, DRS, skid-block sparks and butterfly doors work, stats within budget, before/after screenshots and wireframe, no console errors.
```

## Cars · Tier A

### C17 · Phantom V12 (6.5 V12 luxury grand tourer)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Phantom V12 its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: GT body stretched to 4.85 m, ducktail, quad exhaust, turbine rims, black #16171a). Today: 49,008 tris, 68 meshes, 46 materials. Add features through the spec (or a small subclass), not by hard-coding the id in CarModel.

Identity: a long, powerful, luxurious V12 grand tourer.
- Body: a very long bonnet with a raised power dome and two slim vents, sculpted side vents with a chrome blade, a panoramic glass roof, frameless door glass, a sculpted ducktail.
- Front: a tall, wide grille with fine vertical chrome slats (texture, frame in geometry), slim LED headlights with a crystal-cut reflector texture.
- Rear: thin horizontal tail lamps, quad tips framed in a sculpted diffuser.
- Wheels: 21" turbine rims with a polished/dark two-tone finish (cheap blades + normal map), large carbon-ceramic discs.
- Interior: quilted leather, open-pore wood trim, a star-pattern headliner (tiny emissive dots, a texture).

Animations & effects:
- Swan doors: the doors open outward and slightly upward (a few degrees of tilt) to clear kerbs.
- Active ducktail: rises a few centimetres above 120 km/h.
- Adaptive suspension: the body lowers ~10 mm at speed; V12 idle is almost perfectly still (much less vibration than other cars).
- Welcome sequence at night: puddle lights project a pattern on the ground, the starry headliner fades in, the tail lamps sweep outward.

Budget: ≤ platform LOD0 + 3.5k tris, ≤ +5 draw calls.

Done when: identity visible from every view preset, swan doors, active ducktail and welcome sequence work, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C18 · Aurora S (5.2 V10 angular supercar)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Aurora S its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: SUPER body widened to 2.02 m, nose 0.46, roof 1.13, wing 0.3, quad exhaust, mesh rims, purple #7c3aed). Today: 56,660 tris, 68 meshes, 46 materials (heavy mesh rims). Add features through the spec (or a small subclass), not by hard-coding the id in CarModel.

Identity: an angular, faceted wedge supercar with a V10 behind the cabin. Use the faceted style to SAVE triangles: flat panels with sharp creases (split normals) need far fewer vertices than smooth curves.
- Body: a sharp wedge nose, a low flat bonnet, crisp facets along the sides, large angular side intakes, a louvred engine cover over a visible V10 (low-poly, ≤ 1.5k tris).
- Doors: scissor doors that rotate straight up from a front hinge.
- Aero: a fixed wing on angular mounts; an angular diffuser with four high-mounted tips.
- Lights: angular LED signatures front and rear (emissive texture), no round lamps anywhere.
- Wheels: mesh rims rebuilt cheaply (frame + main spokes in geometry, mesh in an alpha-tested face plane), carbon-ceramic discs.

Animations & effects:
- Scissor doors with a spring-damped motion (toggle + "Door open" view).
- V10 shriek: on high revs, flames from the four high tips and heat haze over the louvres.
- Nose-lift action and an active flap in the wing that tilts in braking.
- At night, the angular light signatures play a short start-up animation.

Budget: LOD0 ≤ platform target + 3k tris (the faceted body and cheaper rims should land it below the generic cars), ≤ +5 draw calls.

Done when: identity visible from every view preset, scissor doors and V10 effects work, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C19 · Spectre X (twin-turbo V12 hypercar)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Spectre X its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: HYPER body, big wing 0.34, side intakes, hood vents, two exhausts, turbine rims, white #e8e8ea). Today: 49,300 tris, 64 meshes, 44 materials. Add features through the spec (or a small subclass), not by hard-coding the id in CarModel.

Identity: a flagship hypercar with active aerodynamics everywhere.
- Body: a teardrop cabin, a long tail, deep channels between the front fenders and the cabin, a roof scoop, a full-width rear light blade.
- Active aero: front flaps hidden in the splitter, a rear wing on hydraulic struts that can rise and change angle.
- Doors: butterfly doors.
- Wheels: centre-lock turbine rims with aero covers on the outer face (a flat disc with a few slots: cheap and realistic), carbon-ceramic discs.
- Underbody: a fully flat floor and a big venturi diffuser.

Animations & effects:
- Aero modes (catalog choice): Road (wing flush), Handling (body lowers ~30 mm, wing up, front flaps open), Top speed (wing flat and low).
- Airbrake: in Hard braking the wing rises and swings nearly vertical, and the front flaps open.
- Start-up: the light blade sweeps from the centre outward; the headlight signatures blink once.
- Ceramic brake glow with sparks at maximum heat; heat haze from the engine-cover vents.

Budget: ≤ platform LOD0 + 4k tris, ≤ +6 draw calls.

Done when: identity visible from every view preset, the three aero modes and the airbrake animate smoothly, stats within budget, before/after screenshots and wireframe, no console errors.
```

### C20 · Zenith RR (hybrid V8 hypercar)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Give the Zenith RR its own realistic identity on top of the shared car platform (src/vehicles/CarModel.js; spec in src/vehicles/specs.js: HYPER body widened to 2.08 m, nose 0.42, roof 1.1, wing 0.38, fender 0.07, split-five rims, red #ff3b30). It is the most expensive car in the game. Today: 49,300 tris, 64 meshes, 44 materials. Add features through the spec (or a small subclass), not by hard-coding the id in CarModel.

Identity: a hybrid race-derived hypercar.
- Exhaust: top-exit exhausts that leave through the engine cover behind the cabin. Move exhaustPoints there so the existing flames, backfire and nitro come out of the top (check the Effects system still works).
- Body: a dorsal shark fin along the engine cover, battery cooling ducts on the flanks, exposed carbon (weave texture) on the lower third, a huge fixed wing.
- Doors: dihedral doors.
- Lights: thin LED signatures plus blue hybrid accent lights (badge strip and a light line in the front intake).
- Interior: an exposed carbon tub, minimal race seats, a steering wheel with a display.
- Wheels: split-five centre-lock, carbon-ceramic discs.

Animations & effects:
- EV mode (catalog toggle): the car rolls silently with the engine still and the blue accents lit; switching to hybrid gives a start shudder, the accents turn white and the top exits puff.
- Regenerative braking: in Hard braking the blue accents pulse and a small energy meter in the cabin fills.
- Top-exit flames on backfire and nitro, rising and curling backward with speed.
- Heat haze above the top exits after revs; ceramic brake glow.

Budget: ≤ platform LOD0 + 4k tris, ≤ +6 draw calls.

Done when: identity visible from every view preset (make the Exhaust view target the top exits), EV mode and top-exit flames work, the Effects system attaches correctly, stats within budget, before/after screenshots and wireframe, no console errors.
```

---

## World items

### W1 · Wheel & brake assembly (`CarModel._wheelAssembly`, `_caliper`; `WheelExhibit` in `PropExhibits.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or logos). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the wheel & brake corner assembly used by every car (src/vehicles/CarModel.js _wheelAssembly/_caliper; catalog exhibit WheelExhibit in src/game/catalog/PropExhibits.js with variants Pico, Saber, Ronin, Kestrel, Spectre: five, split5, turbine, split5, turbine spokes). Today: 4,216–5,036 tris, 8 meshes, 9 materials per corner. Four of these are ~40% of a car's triangles. Make it look like a real motorsport-grade corner at fewer triangles.

Realism:
- Tyre: lathe profile with a realistic shoulder and bead; tread blocks, sipes and wear indicators in a normal/AO map; sidewall with raised lettering, size code and a rim protector rib (normal map). The rubber is slightly satin, with brake dust and road grime on the lower sidewall.
- Rim: silhouette spokes in geometry without bevels on hidden faces; machined/brushed faces with anisotropic reflection (MeshPhysicalMaterial anisotropy); barrel with a two-piece seam and tiny bolts in the normal map; valve stem; stick-on balance weights inside the barrel; brake-dust gradient toward the spoke roots.
- Disc: two-piece floating disc: an aluminium hat with bobbins (texture plus a few geometry bumps) and a vented ring whose cooling vanes show at the edge; drilled holes and slots in an alpha/normal mask; a bright pad track with concentric scoring marks.
- Caliper: a multi-piston monobloc shape with bridge bolts, a bleed nipple and an invented-wordmark decal; brake line and a short hose to the knuckle.
- Hub/upright: a visible knuckle with the lower ball joint and a stub of the control arm and the tie rod, so the steering pivot makes sense.

Animations & effects:
- Spin, steering and the exploded view must keep working (keep offsets per part).
- Speed blur: above ~25 rad/s the spokes cross-fade to a radial-blur disc texture.
- Steering pivots around a kingpin axis with caster and camber (not just the vertical axis); camber gain with suspension travel.
- Contact patch: the tyre flattens and bulges at the bottom under load (vertex shader), more with lower tyre pressure (new slider).
- Braking: the pads visibly clamp (a millimetre), the disc glows from dark red to orange to yellow-white, hottest on the pad track, and cools over seconds; at maximum heat, tiny incandescent sparks fly off the disc edge.
- Lock-up: on the Hard stop action, the wheel stops instantly, a flat-spot puff of tyre smoke comes from the contact patch and the tyre gets a shiny flat-spot mark.

Budget: LOD0 ≤ 2,500 tris per corner including disc and caliper, ≤ 5 draw calls per corner (merge per material); LOD1 ≤ 600; LOD2 = a 2-tri textured disc card. The disc glow and caliper colour swatches still work.

Done when: all five variants look right from Face, Inside and Tread views, exploded view still separates every part, stats within budget, before/after screenshots and wireframe, no console errors, and a car using the new wheels holds 60 fps in a race.
```

### W2 · Start gantry (`createStartGantry` in `src/world/props.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands, logos or real sponsors). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the race start gantry (createStartGantry(span) in src/world/props.js; used by races and by GantryExhibit in src/game/catalog/PropExhibits.js). Today: two box pillars, a box beam, two banner planes and five box pods with 10 circle lamps: 300 tris, 20 meshes, 13 materials. Keep the return value { group, bannerMat, lights, setLights(n, green), lightsX }.

Realism:
- Structure: an aluminium box-truss beam and truss legs. Put the lattice in an alpha-tested texture on a few boxes (not real tubes), with corner chords as thin boxes for the silhouette. Add base plates with ballast blocks, cable trays and a cable run down one leg.
- Start lights: five pods with deep lens hoods (visors) so the lamps are hidden from the side, LED-pixel lenses (emissive texture with a pixel grid), a row of amber "abort" lamps, a small digital lap/clock display.
- Banners: stretched fabric banners with a soft wrinkle normal map and invented sponsor art; a lighting rig of small floodlights on top pointing at the banners at night.
- A small camera platform with a TV camera silhouette on one side.

Animations & effects:
- Start sequence: reds light one by one with an LED snap (instant on) plus bloom; at green, a brief white flash on the track surface below (a ground decal); "abort" action flashes the amber row.
- Banner flutter in a vertex shader (gentle wind; stronger with a wind slider).
- Night: the floodlights light the banners (emissive gradient on the banner), lens glare sprites on lit start lamps that fade with viewing angle.
- Lap display counts down/up on a canvas texture redrawn only when the value changes.

Budget: ≤ 2,000 tris, ≤ 6 draw calls (drive all 10+5 lamps from one mesh with a per-vertex lamp index and a uniform array, instead of one material per lamp).

Done when: race starts in the game still use setLights correctly, all catalog views (Grid view, Start lights, Behind) show the new detail, stats within budget, before/after screenshots and wireframe, no console errors.
```

### W3 · Track section (`Track._buildRoad/_buildCurbs/_buildBarriers/_buildSidewalks`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls. Rendering has screen-space reflections (src/core/TracedLighting.js; markReflective(mat, amount)).
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the circuit surfaces built by src/world/Track.js (_buildRoad, _buildCurbs, _buildBarriers, _buildSidewalks; sweep() builds them along the track). The catalog shows a 40 m slice (TrackSectionExhibit in PropExhibits.js): 1,936 tris, 14 meshes, 7 materials, 11 textures. These surfaces run for kilometres, so all realism must come from textures and shaders, not triangles.

Realism:
- Asphalt: aggregate-detail normal and roughness at two scales (a detail map tiled at 1 m blended with the existing map to kill tiling), darker polished racing line with rubber build-up, tyre marks at braking zones, patch repairs and crack-sealant lines, painted lines with chipped edges and a slight raised paint thickness in the normal map.
- Wet patches: optional puddles with low roughness and markReflective so they mirror the sky and lights (a world-space noise mask, toggle "Wet").
- Kerbs: a sawtooth rumble profile in the sweep profile (only a few more verts per section), worn red/white paint with tyre rubber on the top edge.
- Barriers: concrete segments with visible joints and connector bolts every 4 m (normal map), dirt streaks at the base, black tyre scuffs and paint transfer marks at random heights.
- Catch fence: diamond mesh with correct alpha and a slight sheen; posts with top brackets.
- Sidewalk: paving slabs with joint grime and the occasional cracked slab; a granite kerb edge.

Animations & effects:
- Wall scrape: besides the existing sparks, leave persistent black scuff decals and paint transfer on the barrier where the car grinds (a small decal pool, oldest recycled).
- Barrier impact: sparks + concrete dust + small chips that bounce and settle.
- Heat haze above the asphalt on bright days (screen-space distortion near the horizon, quality "high" and up only).
- Kerb strike: a puff of dust and grit when a wheel hits the kerb (hook for the race code).

Budget: no more than +30% triangles for the same track length (the sawtooth kerb is the only geometry change), ≤ +2 draw calls, textures shared with the city where possible.

Done when: the catalog views (Driver view, Kerb & barrier, Top) show the new detail, the Wall scrape toggle leaves marks, stats within budget, before/after screenshots and wireframe, no console errors, and a race holds 60 fps on "medium".
```

### W4 · Grandstand (`Track._buildGrandstand`, `crowdTexture`/`animateCrowd` in `props.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the grandstand (src/world/Track.js _buildGrandstand; crowd from crowdTexture()/animateCrowd() in src/world/props.js; catalog GrandstandExhibit in PropExhibits.js). Today: ten stepped strips with a painted crowd texture that jumps 2 px, a flat roof and a back wall: 924 tris, 22 meshes, 3 materials.

Realism:
- Structure: concrete risers with stairs/aisles every few metres (texture + a few steps in geometry), individual seats as a texture with plastic sheen, front safety glass panels, railings (alpha-tested), a steel roof with exposed trusses (alpha-tested lattice planes), lighting rigs and PA speakers under the roof, sponsor boards (invented brands) along the front.
- Spectators: replace the painted crowd with real instanced spectators: camera-facing impostor cards (2 tris each) using a canvas-generated atlas of ~16 people silhouettes (different clothes, hats, flags, phones), seated and standing variants. One InstancedMesh, one draw call, a per-instance colour tint and random variant.

Animations & effects (vertex shader, per instance, no CPU per-frame updates):
- Idle: slight sway, people turning their heads (swap to side-view frame now and then).
- Cheering: people stand up and bounce with random phase; arms-up frame; flags wave (flag frames in the atlas).
- Mexican wave: a wave that travels along the stand (catalog action), driven by one uniform.
- Night: camera-flash sparkles (tiny additive sprites, random) and a bright floodlit roof underside.
- Excitement slider drives cheer probability; finish-line moment: everyone stands.

Budget: structure ≤ 3,000 tris and ≤ 6 draw calls; spectators 2 tris each (up to ~2,000 people = 4k tris in 1 draw call). Keep animateCrowd(tex, time, excitement) working as a thin wrapper over the new uniforms so the race code needs no change.

Done when: the catalog views (Overview, From the track, Close up) show individual spectators and structure, cheering and wave work, stats within budget, before/after screenshots and wireframe, no console errors, race performance unchanged on "medium".
```

### W5 · Street lamp (`lampGeometries`/`lampMaterials` in `props.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the street lamp (lampGeometries() and lampMaterials() in src/world/props.js; instanced by the hundreds in src/world/OpenWorld.js _buildLamps and used by the track, river, skyway and park; catalog LampExhibit). Today: a cylinder pole, a box arm, a box head and a plane bulb: 60 tris. Keep the return shapes ({ pole, arm, head, bulb, reach, bulbY } and { steel, bulb, pool }) or update every caller.

Realism:
- Pole: tapered octagonal steel pole (8 sides is enough) with a wider base, base plate and anchor bolts (normal map), an access hatch, a galvanised finish with grime near the bottom and a little rust streaking (texture).
- Arm: a gently curved outreach arm (a few segments) with a mounting bracket.
- Lantern: a flat modern LED luminaire with a diffuser lens on the underside, a cooling-fin texture on top, a small photocell bump.
- Bulb: an emissive LED-array texture on the lens (a grid of bright points) instead of a flat plane.

Animations & effects:
- Light cone: a cheap open cone mesh under the lantern with a fresnel/fade shader (additive, soft at the edges), visible in fog and at night; it fades with distance so far lamps don't stack.
- Light pool: keep the ground decal, add a slightly warmer centre and a faint asymmetric "throw" toward the road.
- Switch-on: two lamp types (choice): LED (instant on with a tiny flicker) and sodium (starts dim red-pink, warms to orange over ~5 s).
- Failing lamp variant: random flicker and buzz (per-instance seed in the shader, so only a few lamps in the city flicker).
- Moths: a few tiny additive points circling the lantern at night, only within ~30 m of the camera.

Budget: LOD0 ≤ 250 tris including the cone, 3 draw calls when instanced (steel, emissive, additive); LOD1 ≤ 60 (today's level) beyond ~80 m. Must stay one InstancedMesh per part in the city.

Done when: the catalog views (Overview, Lantern, From road) show the detail, both lamp types and the failing variant work, the city's lamps still instance correctly, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W6 · Billboard (`createBillboard` in `props.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, adTexture in src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (all brands invented). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the trackside billboard (createBillboard(material, frameMat) in src/world/props.js; catalog BillboardExhibit in PropExhibits.js with advert cycling and backlight). Today: a 12 × 3 m plane, a back box and two legs: 78 tris.

Realism:
- Structure: a steel back frame with trusses (alpha-tested lattice planes), a walkway catwalk with a grating texture and a railing along the bottom edge, a ladder up one leg (alpha-tested), two to four floodlights on arms over the top edge.
- Face, two types (choice): (a) a printed poster with visible paper panel seams, slight wrinkles and a peeling corner; (b) an LED screen with a pixel grid, slight moiré at a distance and a black bezel.
- Back: the structure and a plain painted back panel with weathering.

Animations & effects:
- Poster mode: at night the floodlights light the poster with a bright gradient near the top (shader, no real lights); a "Floodlights" toggle.
- LED mode: adverts animate (scrolling text/simple motion drawn on the canvas at a low frame rate), a brief refresh scan line when the advert changes.
- Tri-vision option: the face is a row of triangular prisms (instanced, 3 adverts on the three faces) that rotate in a cascade every few seconds, a classic roadside sign.
- Power-cycle flicker on change (keep the current behaviour).

Budget: ≤ 600 tris (tri-vision ≤ 1,200 with instanced prisms), ≤ 5 draw calls.

Done when: the catalog views (Overview, Face on, Back) show the structure, all three face types work with the advert choice and cycling, stats within budget, before/after screenshots and wireframe, no console errors.
```

### W7 · Street tree (`treeGeometries`/`leafMaterial` in `props.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the street tree (treeGeometries() and leafMaterial() in src/world/props.js; thousands are instanced in the city (OpenWorld._buildTrees), the park and the track; catalog TreeExhibit with 3 seeds). Today: a 7-sided trunk and three flat-shaded noisy icosahedron leaf clumps: 268 tris. It reads as a toy.

Realism:
- Trunk and branches: a tapered trunk that splits into 4–6 main branches (a few low-segment tapered tubes, merged), a bark normal map with vertical fissures, a root flare at the base and a tree grate or soil circle decal.
- Canopy: leaf clusters made of intersecting alpha-tested leaf cards placed on the branch tips, using a canvas-generated leaf-cluster texture (several leaf shapes, colour variation, alpha). Normals bent outward from the canopy centre (spherical normals) so the canopy shades as a soft volume instead of showing card edges.
- Translucency: leaves glow slightly when back-lit by the sun (wrap lighting / subsurface term in onBeforeCompile).
- Species variety: 3 seeds become 3 species (rounded plane-tree style, upright narrow, wide spreading), with per-instance hue/lightness variation.

Animations & effects (vertex shader, instanced-safe, keep PROP_TIME and the wind uniform):
- Hierarchical wind: the trunk sways slowly, branches sway at a different phase, leaf cards flutter fast with small amplitude; gusts roll through the city as a travelling wave (world-position phase).
- Strong wind slider: the canopy leans and leaves flip (show the lighter underside colour).
- Optional falling leaves: a few particles drifting from trees near the camera.

Budget and LOD (critical: thousands of instances): LOD0 ≤ 800 tris (within ~40 m), LOD1 ≤ 150 (fewer, bigger cards), LOD2 = a 2-tri camera-facing impostor generated at startup by rendering each species to a small texture (or an octahedral impostor). Each LOD stays one InstancedMesh per material; switch by distance with a short dither cross-fade.

Done when: the catalog shows all three species from Overview and Canopy views, wind and strong wind look natural, the city and park still instance trees, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged or better on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W8 · City building (`World._addBuilding`, `facadeTextures` in `textures.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, facadeTextures/roofTexture in src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls. Rendering has screen-space reflections (src/core/TracedLighting.js; markReflective(mat, amount)).
House rules: original designs only (invented shop names). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the city buildings (World._addBuilding / _box in src/world/World.js; the open world uses the same style data; one merged mesh per style; catalog BuildingExhibit variants Glass tower, Office block, Brick walk-up, Modern). Today a building is four textured walls, a roof quad and 1–3 rooftop boxes: 20–130 tris. The whole city is drawn this way, so keep it cheap.

Realism with zero or few extra triangles:
- Interior mapping: a facade shader that fakes 3D rooms behind every window (ray-box intersection in the fragment shader against a room atlas: floors, ceilings, back walls, furniture silhouettes, curtains/blinds per window). This is the main upgrade: deep, parallax-correct windows for no triangles.
- Facade normal/roughness/AO: window frames and mullions, sills, panel joints, brick bond with mortar (brick walk-up), spandrel panels (office), dirt streaks under sills, a darker grimy ground floor.
- Glass tower: curtain wall with reflective glass (markReflective, low roughness, slight panel-to-panel normal variation so the reflections break up like real glass), vertical mullion fins in the normal map.
- Few cheap geometry additions per building (≤ 300 tris): a cornice/parapet lip, a ground-floor storefront band with a recessed entrance and awnings (alpha or thin boxes), a rooftop water tank (brick walk-up), AC units, a stair core, antennas; fire escapes on the brick walk-up as an alpha-tested plane.

Animations & effects:
- Window lights: each room turns on/off over the evening (per-room hash + time of day in the shader), with warm/cool variety, TV flicker in a few rooms, some blinds half closed.
- Storefront signs glowing at night (emissive), the occasional neon flicker.
- Aviation beacon with a glow sprite and a proper blink pattern; rooftop extractor fans spinning (a few tris, instanced).

Budget: ≤ 450 tris per building on average, still one draw call per style plus one for rooftop props (instanced); distant skyline ring uses the plain old facade (no interior mapping) as LOD.

Done when: all four catalog variants show deep windows from Street level, Overview and Roof views, window lights change across Day/Sunset/Night and the Lights switching toggle, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W9 · River & bridges (`OpenWorld._buildRiver`, `_buildBridges`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls. Rendering has screen-space reflections (src/core/TracedLighting.js; markReflective(mat, amount)).
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the river and its bridges (src/world/OpenWorld.js _buildRiver and _buildBridges; built with the ribbon() helper; catalog RiverExhibit in WorldExhibits.js builds a short piece). Today: a flat water plane with a scrolling normal map, plain quay walls, instanced railing posts, a concrete girder bridge on piers and a red tied steel arch bridge with tube arches and box hangers: 8,394 tris, 22 meshes, 13 materials. Physics solids must not change.

Realism:
- Water: two scrolling normal maps at different scales and directions plus a slow large swell in the vertex shader (the plane needs a modest grid, ≤ 2k tris near the camera); depth colour from murky green-brown to dark; foam lines where water meets quays and piers (distance-to-edge mask computed in the shader from the river bounds, no depth texture needed); flow streaks; sun glitter.
- Quays: dressed stone blocks with mortar and wet darkening near the waterline (a tide line), mooring rings and bollards (instanced), stairs down to the water at one point, drainage outlets with stains.
- Steel arch bridge: riveted plates and bolted splices on the arches (normal map), proper hanger cables (thin, with clamps), deck edge girders with stiffeners, bearing pads at the abutments, expansion joints across the deck, light rust and pigeon stains under the deck.
- Girder bridge: I-beam girders under the deck (the I-profile only on the visible edge beams), pier caps with bearings, water staining on the piers and a cutwater shape at the waterline.

Animations & effects:
- Flow with a "Flow speed" slider; ripples and small wake around piers.
- Floating debris and leaves drifting downstream (a few instanced cards).
- A small barge or tour boat (≤ 600 tris) that passes under the bridges now and then, with a wake (catalog toggle).
- Night: lamp reflections stretch into long shimmering streaks on the water; the arch bridge gets architectural floodlights (emissive gradient on the arches).
- Gulls: a few low-poly birds circling (≤ 30 tris each, vertex-animated wings).

Budget: ≤ 14,000 tris for the catalog piece, ≤ 25 draw calls; in the full world keep the river and bridges within +40% of today's cost.

Done when: all catalog views (Overview, Arch bridge, Girder bridge, On the deck, Water level) show the new detail, flow/boat/night effects work, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W10 · Skyway (`OpenWorld._buildSkyway`, `_skySolids`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the elevated skyway over the central boulevard (src/world/OpenWorld.js _buildSkyway; solids from _skySolids must not change; catalog SkywayExhibit in WorldExhibits.js). Today: a ribbon deck that is a solid wall until there is head room, then a slab on simple box piers, barrier-textured parapets, lamps and two green "SKYWAY" signs: 3,356 tris, 19 meshes, 11 materials.

Realism:
- Concrete: board-formed concrete texture with tie holes, construction joints, water staining streaks below the deck edges and pier caps, efflorescence, a few graffiti tags on piers (invented, tasteful).
- Deck: a box-girder underside with a chamfered edge (a few more verts on the ribbon profile), drip edges, expansion joints with steel teeth across the deck, drainage scuppers with downpipes on the piers.
- Piers: hammerhead pier caps with bearing pads under the deck, a slight taper.
- Ramps: retaining walls with panel joints, a crash cushion at each nose where the ramp splits from the street.
- Signs: overhead sign gantries with retroreflective green signs (exit arrows, invented place names) and an LED variable-message sign.
- Parapets: a steel top rail on the concrete parapet, reflective delineators every few metres.

Animations & effects:
- LED variable-message sign scrolling messages (canvas texture redrawn rarely).
- Delineators and retroreflective signs brighten when facing the camera/headlights (a view-angle term in the shader).
- Night: under-deck lighting along the boulevard (emissive strips), lamp pools on the deck.
- Optional: a light dust/grit layer that kicks up when a car drives on the expansion joints (hook only).

Budget: ≤ 6,000 tris for the catalog piece, ≤ 22 draw calls; the full skyway within +50% of today's cost.

Done when: all catalog views (Overview, Ramp, Under the deck, On the deck) show the detail, signs and delineators react at night, physics and the street traffic underneath behave as before, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W11 · Race furniture (`RaceFurnitureExhibit`, `src/world/RaceRoute.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated, stripeTexture/chevronTexture in src/world/RaceRoute.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade what a race puts into the streets (src/world/RaceRoute.js: barriers closing side streets, chevron boards, start line and grid slots; catalog RaceFurnitureExhibit in WorldExhibits.js). Today: stretched striped boxes, chevron planes on two posts, a chequered plane and grid bars: 230 tris, 18 meshes, 6 materials. The barrier footprints are physics solids: keep them.

Realism:
- Barriers: real precast concrete safety-barrier profile (wide base, sloped faces, narrow top) as a short extruded profile, 4 m segments with connector loops and pins at the joints (instanced), chipped red/white paint stripes with scuffs, lifting slots at the base.
- Alternative barrier type (choice): water-filled plastic barriers in alternating red/white with a moulded normal map, a fill cap and a slight translucency.
- Tyre walls on the outside of corners: stacked tyres (instanced low-poly tyres, ≤ 60 tris each) with a conveyor-belt facing band in front.
- Chevron boards: an aluminium panel with a frame on proper posts with base plates, retroreflective sheeting texture.
- Start line and grid: the chequered line and grid slots with paint wear, tyre rubber across them, painted grid numbers.
- Extras: a marshal post with a flag stand, traffic cones (instanced, ≤ 40 tris each).

Animations & effects:
- Retroreflective response: stripes, chevrons and cone bands brighten sharply when the view direction lines up with the light (headlights/camera), not just a flat night emissive.
- Marshal flags waving in a vertex shader (yellow/green/chequered choice).
- Impact: barriers jolt and slide a few centimetres when hit, with dust and concrete chips; cones tip and roll.

Budget: ≤ 1,500 tris for the catalog layout, ≤ 8 draw calls (instance everything repeated).

Done when: the catalog views (Overview, Grid, Corner) show the new detail, both barrier types and the reflective response work, races still close streets with correct solids, stats within budget, before/after screenshots and wireframe, no console errors.
```

### W12 · Map markers (`createLocationMarker` in `OpenWorld.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the career location markers (createLocationMarker(type, color) in src/world/OpenWorld.js; types garage/dealer/tuning/event with difficulty colours; catalog MarkerExhibit in WorldExhibits.js). Today: an additive ring, a glow disc, an open-cylinder beam with a scrolling shader and an icon sprite: 204 tris. Keep the return value { group, ring, disc, beam, icon, beamMat }. These are game-UI holograms: aim for a polished, believable sci-fi projection rather than real-world realism.

Upgrade:
- Ground: a projected decal with animated concentric rings rippling outward, a fine scanline/hex pattern, and soft fade at the edge; it sits on the asphalt and lights it (a subtle additive colour wash).
- Ring: a thin emissive ring with an energy shader (noise flowing along it) and small rotating dashes.
- Beam: a beam with turbulent noise, brighter edges (fresnel), a heat-haze-like wobble, and particles rising inside it (GPU points, ≤ 200).
- Icon: a low-poly extruded 3D icon (G, $, T, chequered flag) as a hologram with scanlines, slight chromatic offset and an occasional flicker, slowly spinning; keep the sprite as the distant LOD.
- Distance behaviour: the beam is visible across the city but fades as you approach (so it does not block the view), the ground decal brightens instead.

Animations & effects:
- Proximity: when the player is inside the ring, the ring pulses faster, the icon pops, and a short upward particle burst plays (catalog action "Player enters").
- Idle: bob and pulse (keep the current toggles), a slow colour shimmer.
- Event markers: difficulty colour plus a small floating difficulty label.

Budget: ≤ 600 tris + particles, ≤ 5 draw calls, cheap shaders (it is visible from everywhere).

Done when: every catalog variant (Garage, Dealer, Tuning, Race easy/medium/hard) shows the new hologram from Overview, Driving up and From above, the Player enters action works, the free-roam markers still open locations, stats within budget, before/after screenshots and wireframe, no console errors. Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W13 · Traffic car (`buildVariant`/`wheelGeometry` in `src/world/Traffic.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real brands or recognisable real cars). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the city traffic cars (src/world/Traffic.js: VARIANTS sedan/hatch/van, buildVariant(V) → { body, dark, lights }, wheelGeometry(); in the city each style is ONE InstancedMesh draw call; catalog TrafficCarExhibit in WorldExhibits.js). Today a car is one extruded side profile with a grown glass box, two trim boxes, box lamps and 14-sided cylinder wheels: ~900 tris, untextured. This is the biggest realism gap in the city.

Realism (the classic high-quality mobile-racing approach):
- Body: a real low-poly car mesh per style (~1.6k tris): plan-view taper (narrower nose/tail), rounded section, a separate greenhouse with tumblehome, wheel arches cut out, bumpers. Build it procedurally (e.g. a small loft like CarModel but at very low density) rather than a flat extrusion.
- One canvas atlas per style holding: windows with a faint interior, headlight and tail-lamp graphics, grille, panel lines, door handles, mirrors' shading, plate, badges (invented); normal + roughness + emissive channels. Per-instance paint colour stays.
- Wheels: an 18-sided tyre with a rim face texture (spokes painted in the texture) and a tread texture.
- Variety: per-instance random dirt amount, plate text index and roof rack/taxi sign option (via instance attributes), and two new styles: pickup and taxi (taxi = sedan + roof sign + livery atlas).

Animations & effects (all per instance in the vertex shader, no per-car meshes):
- Wheel spin and front-wheel steer angle from instance attributes (speed, steer).
- Body pitch on braking/accelerating and roll in turns (instance attribute), a small bounce over junction bumps.
- Lights: brake lights, indicators before turns and hazards after a crash via an instance "light state" bitmask read by the emissive shader; headlights at night with a cheap ground pool decal per car (instanced).
- Knock: keep the existing knocked spin/hop behaviour in the catalog and the city.

Budget and LOD: LOD0 ≤ 2,000 tris within ~40 m, LOD1 ≤ 400 beyond; still one draw call per style per LOD. 34 cars in the city must cost less than one player car does today.

Done when: all catalog variants (Sedan, Hatch, Van, plus the new ones) look like believable cars from Front, Rear and Side views, driving/lights/knock work, the city traffic still instances, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged or better on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W14 · Police pursuit unit (`buildLightBar`/`setLightBar` in `src/game/Police.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only (no real police agency names, crests or liveries). Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the police pursuit units (src/game/Police.js: the unit is the fastest car of the tier in black #0f1218 with blue calipers, plus buildLightBar(model) placed by raycasting onto the roof and setLightBar(bar, r, b); catalog PoliceExhibit in WorldExhibits.js with tiers E–A). Today: the full car (45–56k tris) plus a box light bar with two box lamps and two glow sprites. Up to several units chase the player at night, so cost matters.

Realism:
- Light bar: a modern low-profile LED bar: a moulded base with feet, a clear polycarbonate cover over multiple LED modules (8–12 modules as emissive segments driven by one shader with a per-segment index, not separate materials), chrome reflector texture behind each module, white take-down and alley lights at the ends.
- Car equipment: a push bar on the front bumper (≤ 600 tris), hidden LED strobes in the grille, mirror housings and rear window (emissive patches), a pillar-mounted spotlight that can swivel, antennas on the roof/boot, a cage between the seats (silhouette only).
- Livery: an original canvas livery overlay on the paint (e.g. "PURSUIT" lettering, unit number on the roof, a reflective chequer band); works on any body via the car's body-space UVs or a box projection.

Animations & effects:
- Flash patterns (catalog choice): alternating, wig-wag, quad flash, sweep; grille/mirror strobes in sync; headlight wig-wag flasher option.
- Coloured light spill: cheap red/blue ground decals and a faint colour wash on nearby surfaces (two point lights only on LOD0/nearest unit; the rest use decals).
- The spotlight sweeps left/right with a real SpotLight beam and a volumetric cone (nearest unit only).
- Siren speaker on the push bar visibly "pulses" (scale) with the siren LFO.

Budget: light bar ≤ 1,500 tris and 2 draw calls; equipment ≤ 2,000 tris; the car itself uses the shared car platform's LODs (LOD1 for chasing units beyond ~25 m). Keep buildLightBar(model)/setLightBar(bar, r, b) working (extend with a pattern API rather than replacing).

Done when: all five catalog tiers show the new equipment from Overview, Light bar, Front and Rear views, all flash patterns work in night lighting, a night race with police holds 60 fps on "medium", stats within budget, before/after screenshots and wireframe, no console errors. Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W15 · Pedestrians (`figureGeometries`/`walkMaterial` in `src/world/Pedestrians.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the pedestrians (src/world/Pedestrians.js: figureGeometries() → { clothes, skin } built from boxes and a sphere head; walkMaterial(time) swings legs/arms around hip and shoulder pivots in the vertex shader using aPart and aWalk instance data; up to 160 instanced in the city; catalog PedestrianExhibit (Crowd/Single) and the park diorama). Today: 224 tris per person, two draw calls for everyone.

Realism:
- Body: a properly proportioned low-poly human (~700 tris): shaped torso, hips, thighs/shins with knees, upper/lower arms with elbows, hands as mittens, a neck and a head with a nose/brow silhouette, hair as a shaped cap. Two body shapes (and a child scale) via per-instance parameters.
- Clothing via a small canvas atlas plus per-instance tints: shirts, jackets, hoodies, dresses, trousers, shorts, skirts, shoes; optional bags/backpacks and a phone in hand (tiny meshes in the merged geometry, enabled per instance by a mask so the geometry stays shared).
- Skin tones (existing SKINS) and hair colours per instance; simple face shading (eyes/brows as a tiny texture).

Animations (vertex texture animation, instanced, no per-person CPU skinning):
- Bake a few clips into a data texture of bone transforms (or per-vertex offsets): walk (with knee bend, foot roll, hip sway, counter-swinging arms, head bob), idle standing (weight shift), looking at phone, running, and a quick side-step/jump-away reaction. Per-instance clip index, phase and speed attributes; blend between two clips with a weight.
- Reaction hook: when a car comes close, nearby pedestrians switch to the jump-away clip, then run a few steps (the city code sets the instance attributes).
- Keep the walk speed tied to the movement speed so feet do not slide.

Budget and LOD: LOD0 ≤ 800 tris within ~30 m, LOD1 ≤ 200 (similar to today, using the same animation data), LOD2 a 2-tri impostor card beyond ~90 m; one or two draw calls per LOD for the whole city.

Done when: the catalog Single and Crowd variants show realistic figures from Overview, Front and Side views, every clip is selectable in a new catalog choice, the pace slider keeps feet planted, the park and the city still use the shared geometry, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```

### W16 · Effects lab (`src/fx/Effects.js`: smoke, skids, sparks, fire, flames)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated: smokeTexture, skidTexture, radialSprite in src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Merge static parts per material, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working (register(vehicle), backfire(vehicle), impact(point, normal, strength), scrape(point, speed), update(dt, vehicles), setTint(), clear(), flames map). Every new effect gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the race effects system in src/fx/Effects.js (catalog EffectsExhibit in WorldExhibits.js drives it on a stand-in car: drift smoke + skid marks, wall-scrape sparks, nitro, backfire, crash impact, damage smoke by condition, wreck fire). Today: GPU point-sprite particles (smoke, sparks; two draw calls), ribbon skid marks that fade, cone-mesh exhaust flames with a noise shader, damage smoke. Make every effect look filmed, at the same or lower GPU cost.

Smoke:
- A canvas-generated 4×4 flipbook of billowing smoke (with a normal map channel) so puffs evolve instead of only scaling; lit by the sun direction and ambient colour (fake normal lighting), so smoke has a bright and a shadow side and turns orange at sunset.
- Soft particles: fade where the sprite meets the ground or the car (depth-based fade), no hard intersection lines.
- Tyre smoke is white-grey and dense, rolls along the ground and lingers; damage smoke goes from light grey to thick black with health; wreck fire smoke is black and rises fast.
Skids:
- Tread-patterned skid marks whose darkness builds up with repeated passes, a slight rubber sheen, and dusty edges; a short lighter "scrub" mark for small slides.
- Tyre marbles (tiny rubber crumbs) scattered at the edges of heavy slides.
Sparks:
- Velocity-stretched streaks (billboards aligned to velocity), hot white-yellow cooling to orange-red, gravity and bounce on the ground with fewer, smaller children; a short-lived glow on the ground near the spark source at night.
Flames:
- Exhaust pops: a quick flame burst with a bright core, a short smoke puff and a light flash on the bumper (one shared PointLight at most, nearest car only).
- Nitro: a long blue-violet flame with a white core and mach diamonds (shock diamonds) visible in the plume, slight flicker and heat haze.
- Wreck fire: layered flipbook flames from the engine bay with embers rising, flickering firelight on the ground (a light or a decal), and smoke above.
Extras:
- Impact debris: small instanced chips (plastic, glass glints) that bounce and settle, recycled from a pool.
- Optional heat haze (screen-space distortion) behind exhausts and over fires, enabled from the "high" quality preset up.

Budget: keep the particle systems at the current draw-call count (+2 at most for debris and haze), particle caps scaled by the quality preset (low/medium/high/ultra), no per-frame allocations.

Done when: every Effects lab control looks clearly better in studio and night lighting and in slow-mo, the race still uses the same API, before/after screenshots and short clips of drift, scrape, nitro, backfire, impact and fire, no console errors, and an 8-car race with drifting and crashes holds 60 fps on "medium".
```

### W17 · Park block (`ParkExhibit` in `WorldExhibits.js`; world parks in `OpenWorld.js`)

```text
Context: "Burning Tires" is a browser street-racing game built with Three.js 0.187 and Vite, with no engines and NO downloaded assets: every mesh, texture (canvas-generated: grassTextures, sidewalkTextures, roadTextures in src/core/textures.js) and sound is generated at runtime. Every model appears in the in-game Model Catalog (main menu → Model Catalog, src/game/catalog/), which shows tris/meshes/materials/textures, wireframe, studio/night lighting, slow-mo, view presets and animation controls.
House rules: original designs only. Silhouette gets triangles; surface detail goes into canvas-generated normal/roughness/AO/emissive maps and shaders. Merge static parts per material, instance repeats, keep draw calls low, dispose what you create. Keep the public API so the game and the catalog keep working. Every new animation gets a catalog control. Target 60 fps on "medium" in a full race.

TASK: Upgrade the city park block (catalog ParkExhibit in src/game/catalog/WorldExhibits.js: lawn box, sidewalk frame, four street planes, 26 instanced trees, 4 lamps and 18 walking pedestrians; the world's parks are built in src/world/OpenWorld.js with the same rules). Today: 11,068 tris, 31 meshes, 14 materials. This prompt assumes the upgraded tree (W7), lamp (W5) and pedestrian (W15) are available; reuse them, do not fork them.

Realism:
- Grass: near the camera (≤ ~25 m) an instanced field of grass blade clumps (a few tris per clump, GPU-instanced in a grid that follows the camera, faded out by distance); beyond, the lawn texture with a matching colour. Colour variation patches, worn paths across the lawn, darker grass under trees (AO).
- Layout: curved gravel/asphalt paths through the park, a small plaza with a fountain, flower beds with low hedges (alpha cards), park benches, bins, a few bollards and a notice board (instanced, low-poly with textures).
- Edges: granite kerbs, a low iron fence with gates (alpha-tested), manhole covers and drains on the streets, fallen leaves decals under trees.

Animations & effects:
- Wind: grass clumps bend in waves that travel across the park in sync with the tree wind (same uniforms).
- Fountain: animated water jets (a few particle streams or a scrolling-texture jet mesh), a rippling basin, spray mist; lit at night.
- Life: pedestrians walking the paths, some sitting on benches (W15's idle clip), pigeons pecking and flying off when a car or person gets close (tiny instanced birds with vertex-animated wings).
- Falling leaves drifting down from trees near the camera.

Budget: ≤ 20,000 tris for the catalog block including grass (the grass alone ≤ 8,000 tris and 1 draw call), ≤ 30 draw calls; in the world, the grass field only exists near the camera so the cost does not grow with the number of parks.

Done when: catalog views (Overview, Under the trees, Sidewalk, Top down) show the new park, wind/fountain/birds work, the world's parks use the same builders, stats within budget, before/after screenshots and wireframe, no console errors, free-roam fps unchanged on "medium". Before testing in free roam, back up the career save in localStorage: the autosave on page unload overwrites it.
```
