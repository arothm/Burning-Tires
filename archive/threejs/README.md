# Burning Tires

A street-racing game for desktop browsers, built with **Three.js only**. It uses no physics engine, no game engine and no downloaded assets. Every car, building, texture and sound is generated procedurally at runtime.

## Run

```bash
npm install
npm run dev        # Vite prints the local URL
npm run build      # production build in dist/
npm run preview    # serve the production build
```

## Controls

| Key | Action |
| --- | --- |
| W / ↑ | Throttle |
| S / ↓ | Brake, then reverse |
| A D / ← → | Steer |
| Space | Handbrake (drift) |
| Shift | Nitro |
| C | Cycle camera (chase, far chase, hood, bumper) |
| B | Look back |
| Enter | Enter a race, garage, dealer or tuning shop |
| Tab | City map (click a marker to set a GPS route) |
| R | Reset car onto the road |
| Esc / P | Pause |
| M | Mute |

Gamepads are supported: RT/LT for throttle and brake, the left stick to steer, A for the handbrake, and B or X for nitro.

## Career

1. **New Career**: pick one of four Tier E starter cars and a paint colour. You start with $3,000.
2. **Open world**: drive around a 2.4 km × 2.4 km city (about 5.8 km²) with a downtown, midtown, outskirts and parks.
   - A river crosses the city. Seven bridges span it, including a red steel arch bridge on the main avenue.
   - An elevated **skyway** runs about 1.8 km along the central boulevard, 8.5 m above the street. Its ramps join the boulevard near each end, and the boulevard traffic passes underneath.
   - Light traffic follows the lanes, crosses the bridges and turns at intersections, and you can crash into it. People walk the sidewalks.
   - The minimap (bottom left) and the **Tab** map show every location.
3. **Race events**: 15 events, three per tier, all raced on the city streets.
   - Each circuit is a loop around a group of city blocks. When the race starts, the side streets are closed with barriers, chevron boards mark the corners and a start gantry spans the grid. Some circuits cross the river; four of them climb onto the skyway.
   - Each event is rated **Easy**, **Medium** or **Hard**, which sets the opponents and how fast they drive; the laps depend on the circuit's length.
   - Stop on the chequered marker and press **Enter** to see the event card (circuit map, lap length, corners, bridges or skyway) and start the race.
   - Prize money goes to the top three, other finishers get 10%, and your first win at each event pays a 50% bonus.
   - After the race you drive on from where you finished.
4. **Night races and police**: a race started at night (19:30 to 05:30) brings the police.
   - Pursuit cars, the fastest model of the event's tier and slightly tuned, join the chase during the race. They chase you down and ram you.
   - When you cross the finish line the race is over but the chase is not. The barriers come down, traffic returns, and more units join. Lose them: stay out of their sight until the 12 s cooldown fills.
   - **Escaped**: you keep your prize plus an escape bonus (25% of the event's prize, plus $250 for every police car you disabled).
   - **Busted**: stop next to a police car for 3 s and you lose the prize, pay a fine and your car is impounded at the nearest garage. This can happen during the race too.
   - The pursuit panel at the top of the screen shows the units chasing you, the cooldown and the bust meter. Police cars flash red and blue on the minimap, and a siren follows the nearest one.
5. **Tiers E, D, C, B, A**: 20 cars, four per tier. A car's tier comes from its performance index (PI), which upgrades raise. You can only enter events at your car's tier or above.
6. **Car dealers** (three, each selling two tiers): buy new cars.
7. **Garages** (three): switch between the cars you own, or sell one.
8. **Tuning shops** (three):
   - Performance parts: engine, forced induction, transmission, tyres, brakes, suspension and aero, weight and nitrous, each at Street, Sport and Race level.
   - Cosmetics: paint, rims, calipers and underglow.
   - Repairs.
9. **Damage**: crashes dent the body, break lights, dull the paint, cut engine power and make smoke and then fire. The condition carries between races and the city until you repair the car.
10. **Wrecks**: when the condition reaches 0%, or after a head-on impact above about 135 km/h, the car is wrecked. It is towed to the nearest garage and you pay its full repair bill.
11. **Day/night cycle**: one in-game hour lasts 30 seconds. Dawn, day, sunset and night change the sky, sun, fog, window lights, street lamps and headlights. Races use the time of day at which you start them.

Progress saves automatically in the browser's local storage.

## Features

- **20 cars across five tiers**, built from seven body types (hatch, sedan, compact, muscle, GT, super and hyper). Each car has its own engine, gearing and handling.
- **Detailed procedural car models**:
  - A lofted body with wheel arches, glass greenhouse, lights, grilles, vents, diffuser, wing and interior.
  - A driver whose steering wheel turns.
  - Wheels with tyres with sidewall lettering, multi-spoke rims, drilled brake discs that glow when hot, and calipers.
- **Animation**:
  - Ackermann steering, suspension travel at each wheel, and body pitch, roll and heave from the physics.
  - Kerb rumble, brake lights, reverse lights and exhaust flames on backfire.
  - Damage dents.
- **Vehicle physics**:
  - A Pacejka-style tyre model, load transfer, downforce, a traction circle and an automatic gearbox.
  - Nitro, and collisions with walls, buildings and other cars.
  - Sport handling assists: stability, traction control and gentle wall impacts.
- **AI opponents**:
  - They follow a racing line, plan their speed for corners, overtake, use nitro and recover when stuck.
  - They adapt to how you are doing.
  - On harder events they drive faster cars.
- **City circuits**: 15 race loops planned on the city's street grid, with bridges over the river and an elevated skyway. The physics tracks the two layers, street and deck, so cars drive under the skyway and on top of it.
- **Rendering**: HDR bloom, motion blur at speed, tyre smoke, skid marks and sparks.
- **Synthesised audio**: engines, turbo, tyre squeal, wind, nitro and impacts.
- **Settings**: quality presets (low to ultra), volume and camera.

## Model catalog

Click **Model Catalog** on the title screen to browse every model in the game: 37 models in 28 entries, covering all 20 cars, the wheel and brake assembly, and the track and city props. Each one comes with all of its animations:

- **Cars:** steering, rolling wheels, suspension, launch squat, braking dive with disc heat, body roll, revving, backfire, headlights and reverse lights, nitro, burnout smoke and underglow. **Auto-play** loops through all of them.
- **Wheel & brake assembly:** spinning, steering, an exploded view, and a hard stop that makes the disc glow.
- **Track and city props:** start-light sequence, lamp warm-up, rotating adverts, tree wind sway, barrier sparks, crowd cheering and building window lights.

You also get camera presets, studio or night lighting, slow motion, a wireframe view and triangle/material stats. Drag to orbit, right-drag to pan, use the mouse wheel to zoom, and press Esc to go back.

## Project layout

```
src/
  core/      renderer and post-processing, input, audio, procedural textures
  world/     open-world city (river, bridges, skyway), race routes, traffic, pedestrians, track geometry, sky and day/night lighting, props
  vehicles/  car specs and tiers, car model builder, physics, damage, AI driver
  fx/        particles, skid marks, exhaust flames, damage smoke and fire
  game/      career and save file, free roam, races, camera rig, showroom, catalog/
  ui/        HUD, minimap and city map, title, shops, event card, results
```
