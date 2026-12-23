// Catalog exhibits for everything in the open world that isn't a player car:
// city traffic, police pursuit units, pedestrians, the effects system, the
// river crossings, the skyway, park terrain and nature, map markers and race
// furniture. Wherever possible the real game builders are reused, so what is
// shown here is generated exactly as it is in the city.
import * as THREE from 'three';
import { Exhibit } from './Exhibit.js';
import { createCarModel } from '../../vehicles/createCarModel.js';
import { CARS, RIMS, carsInTier, performanceIndex } from '../../vehicles/specs.js';
import { VARIANTS, COLORS, WHEEL_R, LIGHT, TrafficCars } from '../../world/Traffic.js';
import { TAXI_COLOR } from '../../world/trafficCar.js';
import { FX_CFG } from '../../fx/fxShared.js';
import { animState, animStep } from '../../world/Pedestrians.js';
import { Crowd, randomLook, CLIP, CLIPS, MASK, DUR, figureGeometries } from '../../world/people.js';
import { OpenWorld, LOCATION_STYLE, createLocationMarker } from '../../world/OpenWorld.js';
import { createRaceFurniture } from '../../world/raceFurniture.js';
import { buildLightBar, updateLightBar, PATTERNS } from '../../game/Police.js';
import { createPursuitFx } from '../../game/policeKit.js';
import { DIFFICULTIES } from '../../game/Career.js';
import { TIMES } from '../../world/World.js';
import { treeGeometries } from '../../world/props.js';
import { LampField, lampFieldGeometries } from '../../world/lamps.js';
import { TreeField } from '../../world/trees.js';
import { parkLayout, treeClear, pathRoute, buildParkMask, parkLawnMaterial, createGrassField, buildParkFurniture, createFountains, createPigeons } from '../../world/park.js';
import {
  concreteTextures, grassTextures, sidewalkTextures, roadTextures, checkerTexture, mulberry32,
} from '../../core/textures.js';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// geometries cached at module level and shared with the live world
const sharedGeos = () => new Set([...Object.values(lampFieldGeometries()), ...Object.values(treeGeometries())]);

function disposeTree(obj) {
  const keep = sharedGeos();
  obj.traverse((o) => {
    if (o.geometry && !o.userData.sharedGeo && !keep.has(o.geometry)) o.geometry.dispose();
    if (o.material) [].concat(o.material).forEach((m) => { if (!m.userData?.shared) m.dispose(); });
  });
}

// invisible box so the catalog frames instanced or moving content correctly
function frameBox(w, h, d, y = h / 2) {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), new THREE.MeshBasicMaterial({ visible: false }));
  m.position.y = y;
  m.userData.noShadow = true;
  return m;
}

// ============================================================ traffic cars
export class TrafficCarExhibit extends Exhibit {
  constructor(ctx, variant) {
    super(ctx);
    const V = (this.V = VARIANTS[variant]);
    this.variant = variant;
    this.info = `City traffic ${variant}: a lofted low-poly body (plan-view taper, rounded sections, a greenhouse with tumblehome, wheel arches, bumpers) with one canvas atlas for windows with a faint interior, lamps, grille, panel lines, handles, mirrors, plates and an invented badge; the paint colour is per car. The wheels are part of the same mesh: spin, front-wheel steer, body pitch and roll come from per-car instance data in the vertex shader, and the lamps (headlights, brake lights, indicators, hazards) from a per-car light bitmask, with a headlight pool on the road at night. In the city every style is one instanced draw per LOD (LOD0 within 40 m, LOD1 beyond); cars follow lanes, indicate and turn at junctions, brake for each other and get knocked about by the player.`;
    this.cars = new TrafficCars(1, { castShadow: true });
    this.object = new THREE.Group();
    this.object.add(this.cars.group);
    this.m4 = new THREE.Matrix4();
    this.rot = 0; this.spin = 0; this.spinVel = 0; this.hop = 0; this.hopVel = 0; this.groundSpeed = 0; this.pitch = 0; this.roll = 0; this.plate = 0;
    this.toggle('drive', 'Driving', false, 'Wheels roll at city speed while the floor scrolls underneath.');
    this.slider('speed', 'Speed', 10, 70, 5, 40, 'km/h');
    this.slider('steer', 'Steer', -1, 1, 0.05, 0, '');
    this.choice('lights', 'Lights', [{ value: 0, label: 'Off (day)' }, { value: 1, label: 'Headlights' }, { value: 3, label: 'Braking' }, { value: 5, label: 'Indicating left' }, { value: 9, label: 'Indicating right' }, { value: 13, label: 'Hazards' }], 0);
    this.action('brake', 'Brake hard', 1.4, 'The nose dips under braking and the brake lights come on.');
    this.action('knock', 'Knocked by the player', 2.2, 'A hit from the player: the car is shoved, spins and settles with its hazards on, the same impulse it gets in the city.');
    this.action('plate', 'Next number plate', 0.1);
    this.slider('dirt', 'Dirt', 0, 1, 0.05, 0.15, '');
    this.toggle('rack', 'Roof rack', false);
    this.choice('lod', 'Level of detail', [{ value: 0, label: 'LOD0 (near)' }, { value: 1, label: 'LOD1 (beyond 40 m)' }], 0);
    this.swatch('color', 'Paint', COLORS, variant === 'taxi' ? TAXI_COLOR : COLORS[0]);
    this.color = variant === 'taxi' ? TAXI_COLOR : COLORS[0];
    // one car in place from the start, so the catalog can frame it
    this.cars.begin(null, false); this.cars.add(variant, this.m4.identity(), { color: this.color }); this.cars.end();
    this.bounds = this.cars.meshes[variant][0].geometry.boundingBox?.clone() || new THREE.Box3().setFromBufferAttribute(this.cars.meshes[variant][0].geometry.attributes.position);
    this.views = [
      { label: 'Overview' },
      { label: 'Front', yaw: 0, pitch: 0.12, dist: 0.9 },
      { label: 'Rear', yaw: Math.PI, pitch: 0.12, dist: 0.9 },
      { label: 'Side', yaw: Math.PI / 2, pitch: 0.05, dist: 0.9 },
    ];
  }

  onSet(id, v) { if (id === 'color') this.color = v; }
  onTrigger(id) {
    if (id === 'knock') { this.spinVel = 7 * (Math.random() < 0.5 ? -1 : 1); this.hopVel = 2.2; }
    if (id === 'plate') this.plate = (this.plate + 1) % 8;
  }

  update(dt) {
    const braking = this.running.has('brake');
    const v = this.get('drive') ? this.get('speed') / 3.6 : 0;
    this.groundSpeed = braking ? v * 0.5 : v;
    this.rot += (this.groundSpeed / WHEEL_R) * dt;
    // knock: yaw spin with friction, a hop on the springs
    this.spin += this.spinVel * dt;
    this.spinVel *= Math.exp(-dt * 1.6);
    if (!this.running.has('knock')) this.spin *= Math.exp(-dt * 0.8);
    this.hopVel -= 9.8 * dt; this.hop += this.hopVel * dt;
    if (this.hop < 0) { this.hop = 0; this.hopVel = Math.abs(this.hopVel) > 0.6 ? -this.hopVel * 0.3 : 0; }
    const steer = this.get('steer') * 0.5;
    this.pitch += ((braking ? 0.045 : 0) - this.pitch) * Math.min(1, dt * 6);
    this.roll += ((this.get('drive') ? steer * 0.1 * (v / 11) : 0) - this.roll) * Math.min(1, dt * 4);
    const q = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), this.spin);
    this.m4.compose(new THREE.Vector3(0, this.hop, 0), q, new THREE.Vector3(1, 1, 1));
    const night = this.ctx.lighting === 'night';
    let L = this.get('lights');
    if (night) L |= LIGHT.head;
    if (braking) L |= LIGHT.brake;
    if (this.running.has('knock')) L |= LIGHT.left | LIGHT.right | LIGHT.brake;
    this.cars.forcedLod = this.get('lod');
    this.cars.begin(null, night || !!(L & LIGHT.head));
    this.cars.add(this.variant, this.m4, { color: this.color, wheelRot: this.rot, steer, pitch: this.pitch, roll: this.roll + Math.sin(this.t * 13) * Math.min(0.05, Math.abs(this.spinVel) * 0.006), dirt: this.get('dirt'), plate: this.plate, lights: L, rack: this.get('rack') });
    this.cars.end();
  }

  dispose() { this.cars.dispose(); }
}

// ============================================================ police pursuit unit
export class PoliceExhibit extends Exhibit {
  constructor(ctx, tier) {
    super(ctx);
    this.lighting = 'night';
    const spec = (this.spec = carsInTier(tier).map((c) => ({ c, pi: performanceIndex(c.physics, c.body.wheelRadius) })).sort((a, b) => b.pi - a.pi)[0].c);
    const m = (this.model = createCarModel(spec, { color: '#0f1218', rimColor: '#c9ccd1', caliperColor: '#1d4ed8' }));
    this.bar = buildLightBar(m, { kit: true, unit: 10 + 'EDCBA'.indexOf(tier) * 13 });
    this.info = `Tier ${tier} pursuit unit: the quickest ${spec.name} of the tier in black with an original two-tone livery (white door panels, "PURSUIT" lettering, a retro-reflective chequer band and the unit number on the roof), box-projected onto the paint so it fits any body. The low-profile LED bar has ten modules with chrome reflector cups under a clear cover; one shader drives every module, strobe and halo from a per-segment index, so the bar and all equipment (push bar with siren speaker, grille / mirror / rear-window strobes, pillar spotlight, antennas, cage) cost two draw calls: ${this.bar.tris.bar} + ${this.bar.tris.equipment} triangles. The nearest unit carries the shared red/blue wash lights and the spotlight beam; the rest throw only a coloured decal on the road.`;
    this.object = new THREE.Group();
    this.object.add(m.root);
    this.pfx = createPursuitFx(this.object);
    m.enableHeadlights(120);
    this.state = { steer: 0, wheelRot: [0, 0, 0, 0], susp: [0, 0, 0, 0], pitch: 0, roll: 0, heave: 0, brake: 0, reverse: false, discHeat: 0, lightsOn: true, dt: 0, speed: 0, rpm: spec.physics.idle, gear: 1, throttle: 0, brakePedal: 0, handbrake: false, longAcc: 0, latAcc: 0, wrecked: false, health: 1 };
    this.rot = 0; this.groundSpeed = 0;
    this.toggle('bar', 'Light bar', true, 'Ten LED modules under one clear cover, driven by a flash-pattern shader; grille, mirror, push-bar and rear-window strobes run in sync.');
    this.choice('pattern', 'Flash pattern', PATTERNS.map((l, i) => ({ value: i, label: l })), 0);
    this.toggle('wigwag', 'Headlight wig-wag', false, 'The headlights flash left/right in turn.');
    this.toggle('takedown', 'Take-down + alley lights', false, 'White work lights on the front and ends of the bar.');
    this.toggle('spot', 'Spotlight sweep', false, 'The pillar spotlight swivels left and right, with a real spot light and a volumetric beam.');
    this.toggle('siren', 'Siren', false, 'Two detuned oscillators swept by a slow LFO through a band-pass filter; the speaker on the push bar pulses with it.');
    this.toggle('livery', 'Livery', true);
    this.toggle('drive', 'Pursuit (wheels rolling)', false, 'Wheels roll at pursuit speed while the floor scrolls underneath; the antennas bend back.');
    this.toggle('lights', 'Headlights', true);
    this.views = [
      { label: 'Overview' },
      { label: 'Light bar', yaw: 0.6, pitch: 0.5, dist: 0.55 },
      { label: 'Front', yaw: 0, pitch: 0.12, dist: 0.85 },
      { label: 'Rear', yaw: Math.PI, pitch: 0.15, dist: 0.85 },
      { label: 'Side', yaw: Math.PI / 2, pitch: 0.08, dist: 0.85 },
    ];
  }

  update(dt) {
    const night = this.ctx.lighting === 'night';
    const on = this.get('bar');
    const siren = this.get('siren');
    const v = this.get('drive') ? 26 : 0;
    const yaw = this.get('spot') ? Math.sin(this.t * 0.9) * 0.6 : 0;
    updateLightBar(this.bar, this.t, {
      on, night, pattern: this.get('pattern'), wigwag: this.get('wigwag'), takedown: this.get('takedown'), alley: this.get('takedown'),
      spot: this.get('spot'), spotYaw: yaw, livery: this.get('livery'), sway: v / 30,
      siren: siren ? 0.5 + 0.5 * Math.sin(this.t * 2 * Math.PI * 0.3) * 0.6 + 0.4 * Math.sin(this.t * 60) * 0.5 : 0,
    });
    this.object.updateMatrixWorld(true);
    this.pfx.follow(on || this.get('spot') ? this.bar : null, night ? 1 : 0.25, true);
    this.groundSpeed = v;
    this.rot += (v / this.spec.body.wheelRadius) * dt;
    const st = this.state;
    st.dt = dt; st.speed = v;
    st.wheelRot.fill(this.rot);
    st.lightsOn = this.get('lights');
    st.heave = v ? Math.sin(this.t * 17) * 0.004 : 0;
    this.model.apply(st);
    const hl = st.lightsOn ? 120 : 0;
    if (hl !== this.hl) { this.model.enableHeadlights(hl); this.hl = hl; }
    // siren
    const audio = this.ctx.audio;
    if (siren && audio.ctx && !this.ctx.muted) {
      if (!this.siren) this.siren = audio.createSiren();
      this.siren?.update(0.5, 0, false);
    } else this.siren?.update(0, 0, false);
  }

  dispose() {
    if (this.siren) { this.siren.stop(); this.siren = null; }
    this.pfx.dispose();
    this.bar.dispose();
    this.model.dispose();
  }
}

// ============================================================ pedestrians
// a strip of paving that scrolls under a person walking in place: the slabs move at ground speed,
// so planted feet stay still against them
function treadmill() {
  const c = document.createElement('canvas'); c.width = 64; c.height = 256;
  const x = c.getContext('2d');
  x.fillStyle = '#5d5a55'; x.fillRect(0, 0, 64, 256);
  x.fillStyle = '#3e3c39'; for (let i = 0; i < 4; i++) x.fillRect(0, i * 64, 64, 3);
  x.fillStyle = '#d8c25a'; x.fillRect(28, 20, 8, 24);
  const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.colorSpace = THREE.SRGBColorSpace; t.repeat.set(1, 3);
  const m = new THREE.Mesh(new THREE.PlaneGeometry(1.0, 6), new THREE.MeshStandardMaterial({ map: t, roughness: 0.95 }));
  m.rotation.x = -Math.PI / 2; m.position.y = 0.002; m.receiveShadow = true;
  return m;
}

export class PedestrianExhibit extends Exhibit {
  constructor(ctx, crowd) {
    super(ctx);
    this.count = crowd ? 14 : 1;
    this.isCrowd = crowd;
    this.info = 'Pedestrian: a ~600-triangle figure with a 13-bone rigid skeleton. Walk, idle, phone, run and jump-away clips are baked into a float texture; every instance blends two clips in the vertex shader, so a whole crowd costs one draw call per LOD. Outfits (tee, jacket, hoodie, dress; trousers, jeans, shorts, skirt), props and body shape are switched per instance from one shared mesh. LOD1 (< 200 tris) and a 2-triangle card take over with distance.';
    this.time = { value: 0 };
    this.people_ = new Crowd(this.count, this.time, { lod0: 1e9 });
    this.object = new THREE.Group();
    this.object.add(this.people_.group);
    if (!crowd) { this.belt = treadmill(); this.beltTex = this.belt.material.map; this.object.add(this.belt); }
    const fb = crowd ? frameBox(12, 1.8, 12) : frameBox(0.8, 1.8, 0.5);
    fb.traverse((o) => { o.userData.isWire = true; });
    this.object.add(fb);
    this.people = [];
    this.rng = mulberry32(7);
    const r = this.rng;
    for (let i = 0; i < this.count; i++) {
      this.people.push({ a: (i / this.count) * Math.PI * 2, rad: 3.6 + (i % 3) * 1.1, dir: i % 2 ? 1 : -1, base: 1.1 + r() * 0.5, speed: 1.2, pause: 0, react: 0, run: 0, anim: animState(CLIP.walk) });
    }
    this._dress();
    this.choice('clip', 'Clip', [{ value: -1, label: crowd ? 'Mixed (city behaviour)' : 'Walk + stops' }, ...CLIPS.map((c, i) => ({ value: i, label: ['Walk', 'Idle', 'Phone', 'Run', 'Jump away'][i] }))], -1);
    this.toggle('walk', 'Moving', true, 'Off: everyone stands still in the idle clip.');
    this.slider('pace', 'Pace', 0.3, 2.5, 0.1, 1, 'x');
    this.choice('body', 'Body', [{ value: -1, label: 'Mixed' }, { value: 0, label: 'Slim' }, { value: 1, label: 'Broad' }, { value: 2, label: 'Child' }], -1);
    this.choice('lod', 'Level of detail', [{ value: 0, label: 'LOD0' }, { value: 1, label: 'LOD1 (> 30 m)' }, { value: 2, label: 'Card (> 90 m)' }], 0);
    this.action('dress', 'New outfits', 0.5, 'Random garments, colours, hair and props (phone, bag, backpack, long hair).');
    this.action('react', 'Car comes close', 3.5, 'The reaction hook the city uses: jump away from the car, then run a few steps.');
    this.views = crowd
      ? [{ label: 'Overview', pitch: 0.3, dist: 0.55 }, { label: 'Street level', pitch: 0.05, dist: 0.45 }, { label: 'Above', pitch: 1.2, dist: 0.7 }]
      : [{ label: 'Overview' }, { label: 'Front', yaw: 0, pitch: 0.1, dist: 1.0 }, { label: 'Side', yaw: Math.PI / 2, pitch: 0.1, dist: 1.0 }, { label: 'Face', target: new THREE.Vector3(0, 1.62, 0), yaw: 0.35, pitch: 0.05, distAbs: 0.9 }];
  }

  _dress() {
    const body = this.get?.('body') ?? -1;
    for (const p of this.people) {
      p.look0 = randomLook();
      p.look = { ...p.look0 };
      this._body(p, body);
    }
  }

  _body(p, body) {
    const L0 = p.look0;
    p.look = { ...L0, body: body < 0 ? L0.body : body === 1 ? 1 : 0, scale: body < 0 ? L0.scale : body === 2 ? 0.64 : 1 };
  }

  onSet(id) { if (id === 'body') this.people.forEach((p) => this._body(p, this.get('body'))); }

  onTrigger(id) {
    if (id === 'dress') this._dress();
    if (id === 'react') for (const p of this.people) { p.react = DUR.jump + (this.isCrowd ? Math.random() * 0.25 : 0); p.run = 2.2; p.pause = 0; }
  }

  update(dt) {
    this.time.value += dt;
    const moving = this.get('walk'), pace = this.get('pace'), clip = this.get('clip');
    const C = this.people_;
    C.forced = this.get('lod');
    C.begin(null);
    for (const p of this.people) {
      let target, sp;
      if (p.react > 0) { p.react -= dt; target = CLIP.jump; sp = 0; if (p.react <= 0) { p.anim.prev = p.anim.cur = target = CLIP.run; p.anim.w = 1; p.ox = 0.85 * p.look.scale; } }
      else if (p.run > 0) { p.run -= dt; target = CLIP.run; sp = 3.6; }
      else if (!moving) { target = CLIP.idle; sp = 0; }
      else if (clip >= 0) { target = clip; sp = clip === CLIP.walk ? p.base * pace : clip === CLIP.run ? 3.4 * pace : 0; }
      else {
        if (p.pause > 0) p.pause -= dt;
        else if (Math.random() < dt * (this.isCrowd ? 0.04 : 0.08)) { p.pause = 3 + Math.random() * 3; p.clip = p.look.mask & MASK.phone || Math.random() < 0.4 ? CLIP.phone : CLIP.idle; }
        target = p.pause > 0 ? p.clip : CLIP.walk; sp = p.pause > 0 ? 0 : p.base * pace;
      }
      if (target === CLIP.jump && p.anim.cur !== CLIP.jump) p.anim.phCur = 0;
      p.speed += (sp - p.speed) * Math.min(1, dt * (target === CLIP.run ? 5 : 3));
      animStep(p.anim, target, dt, p.speed, p.look.scale);
      let x = 0, z = 0, yaw = 0;
      if (this.isCrowd) {
        // the 'car' is at the centre: leap outward (the jump clip leaps toward local +X), then ease back in
        const rad = p.rad + (p.ox || 0);
        p.a += (p.speed / rad) * p.dir * dt;
        x = Math.cos(p.a) * rad; z = Math.sin(p.a) * rad;
        yaw = target === CLIP.jump ? -p.a : -p.a + (p.dir < 0 ? Math.PI : 0);
      } else if (this.belt) {
        // treadmill: the paving scrolls back at the walking speed (texture repeat 3 over 6 m)
        this.beltTex.offset.y -= (p.speed * dt) / 2;
        x = p.ox || 0; // after a leap to the left, step back onto the belt
      }
      if (p.ox) p.ox *= 1 - Math.min(1, dt * 0.8);
      const A = p.anim;
      C.add({ x, y: 0, z, yaw, look: p.look, clipA: A.prev, phA: A.phPrev, clipB: A.cur, phB: A.phCur, w: A.w });
    }
    C.end();
  }

  dispose() { this.people_.dispose(); this.beltTex?.dispose(); disposeTree(this.object); }
}

// ============================================================ effects lab
export class EffectsExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    const spec = (this.spec = CARS.find((c) => c.id === 'mako') || CARS[0]);
    this.info = 'The race effects system on a stand-in car. Smoke and fire share one draw: a 4×4 flipbook of billowing smoke with baked normals, lit by the sun (bright and shadow sides, orange at sunset) and faded where it meets the ground, plus a 4×4 flame flipbook added through the same premultiplied blend. Sparks are velocity-stretched streaks that cool from white-yellow to red, bounce and split, and throw a glow on the ground at night. Skids carry a tread pattern that darkens with every pass; small slides leave a lighter scrub, heavy ones flick out rubber marbles. Exhaust pops flash on the bumper; nitro burns blue-violet with shock diamonds; heat haze (quality high and up) shimmers over hot exhausts and fires. Particle caps follow the quality preset.';
    const m = (this.model = createCarModel(spec, { color: '#c81414', rimColor: RIMS.Silver, caliperColor: '#d01818' }));
    this.car = m.root;
    this.object = new THREE.Group();
    this.object.add(this.car, frameBox(16, 3, 16, 1.5));
    this.fx = {
      name: 'catalog-fx', model: m, nitroActive: false, wheelSlip: [0, 0, 0, 0],
      contactWheels: [0, 1, 2, 3].map(() => new THREE.Vector3()), left: new THREE.Vector3(1, 0, 0),
      B: spec.body, P: spec.physics, speed: 0, vel: new THREE.Vector3(), surfaceGrip: 1, health: 1, wrecked: false,
    };
    ctx.effects.register(this.fx);
    this.state = { steer: 0, wheelRot: [0, 0, 0, 0], susp: [0, 0, 0, 0], pitch: 0, roll: 0, heave: 0, brake: 0, reverse: false, discHeat: 0, lightsOn: false, dt: 0, speed: 0, rpm: spec.physics.idle, gear: 1, throttle: 0, brakePedal: 0, handbrake: false, longAcc: 0, latAcc: 0, wrecked: false, health: 1 };
    this.ang = 0; this.rot = 0; this.sparkT = 0;
    this.toggle('drift', 'Drift (tyre smoke + skid marks)', false, 'The car circles sideways: all four tyres slide, laying tread-patterned skids that darken lap after lap, rolling smoke and rubber marbles.');
    this.slider('slip', 'Slide amount', 0.25, 1, 0.05, 0.85, '');
    this.toggle('scrape', 'Wall scrape sparks', false, 'Metal grinding along a barrier throws a steady stream of short sparks.');
    this.toggle('nitro', 'Nitro', false, 'A long blue-violet flame with a white core and shock diamonds, with heat haze behind it.');
    this.toggle('haze', 'Heat haze', true, 'Screen-space shimmer over hot exhausts and fires (quality high and up).');
    this.toggle('fire', 'Wrecked (engine fire)', false, 'Black smoke pours out and the engine bay burns, as on a wrecked car.');
    this.action('impact', 'Crash impact', 1.2, 'A heavy hit: a burst of sparks along the contact normal plus a puff of dust.');
    this.action('backfire', 'Exhaust backfire', 0.6, 'A flame pop from the tailpipes.');
    this.slider('health', 'Car condition', 0, 1, 0.05, 1);
    this.views = [
      { label: 'Overview', pitch: 0.35, dist: 0.6 },
      { label: 'Low', pitch: 0.06, dist: 0.5 },
      { label: 'Above', pitch: 1.1, dist: 0.7 },
      { label: 'Exhaust', yaw: Math.PI * 0.82, pitch: 0.12, dist: 0.22 },
      { label: 'Engine bay', yaw: 0.5, pitch: 0.35, dist: 0.28 },
    ];
  }

  onTrigger(id) {
    if (id === 'backfire') { this.ctx.effects.backfire(this.fx); this.ctx.audio.backfire?.(0.7); }
    if (id === 'impact') {
      const p = new THREE.Vector3(0.9, 0.6, 1.6).applyMatrix4(this.car.matrixWorld);
      const n = new THREE.Vector3(1, 0.3, 0.4).normalize().transformDirection(this.car.matrixWorld);
      this.ctx.effects.impact(p, n, 26, { ground: 0, concrete: false, color: '#c81414' });
      this.ctx.audio.crash?.(26);
    }
  }

  update(dt) {
    const fx = this.fx, m = this.model, R = this.spec.body.wheelRadius;
    const drift = this.get('drift');
    // drive in a circle, sliding sideways
    const rad = 6.5, w = drift ? 0.95 : 0;
    this.ang += w * dt;
    const yawTarget = drift ? -this.ang - 0.55 : 0;
    if (drift) {
      this.car.position.set(Math.cos(this.ang) * rad, 0, Math.sin(this.ang) * rad);
      this.car.rotation.y = yawTarget;
    } else {
      this.car.position.lerp(new THREE.Vector3(0, 0, 0), clamp(dt * 2, 0, 1));
      this.car.rotation.y += (0 - this.car.rotation.y) * clamp(dt * 2, 0, 1);
    }
    const v = rad * w;
    fx.vel.set(-Math.sin(this.ang) * v, 0, Math.cos(this.ang) * v);
    fx.speed = v;
    this.rot += (drift ? 22 : 0) * dt;
    const st = this.state;
    st.dt = dt; st.speed = v;
    st.wheelRot.fill(this.rot);
    st.steer = drift ? 0.35 : 0;
    st.roll = drift ? -0.03 : 0;
    st.lightsOn = this.ctx.lighting === 'night';
    m.apply(st);
    this.car.updateMatrixWorld(true);
    fx.left.set(1, 0, 0).transformDirection(this.car.matrixWorld);
    for (let i = 0; i < 4; i++) {
      m.wheels[i].group.getWorldPosition(fx.contactWheels[i]);
      fx.contactWheels[i].y -= R;
      fx.wheelSlip[i] = drift ? this.get('slip') : 0;
    }
    fx.nitroActive = this.get('nitro');
    FX_CFG.hazeOn = this.get('haze');
    fx.wrecked = this.get('fire');
    fx.health = fx.wrecked ? 0 : this.get('health');
    if (this.get('scrape')) {
      this.sparkT += dt;
      while (this.sparkT > 0.02) {
        this.sparkT -= 0.02;
        const p = new THREE.Vector3(-0.95, 0.45, -1 + Math.random() * 2).applyMatrix4(this.car.matrixWorld);
        this.ctx.effects.scrape(p, 20, { ground: 0, dir: (this._dir || (this._dir = new THREE.Vector3())).set(0, 0, 1).transformDirection(this.car.matrixWorld) });
      }
    }
  }

  dispose() {
    FX_CFG.hazeOn = true;
    const fl = this.ctx.effects.flames.get(this.fx);
    if (fl) fl.material.dispose();
    this.ctx.effects.flames.delete(this.fx);
    this.model.dispose();
  }
}

// ============================================================ city dioramas
// A tiny OpenWorld that holds just enough layout for the real builders.
function miniWorld({ xLines, zLines, riverJ = -1, river, sky, blocks = [], extent }) {
  const W = Object.create(OpenWorld.prototype);
  W.scene = new THREE.Group();
  W.rng = mulberry32(2024);
  W.xLines = xLines; W.zLines = zLines; W.riverJ = riverJ;
  W.river = river || { z0: 1e9, z1: 1e9, w0: 1e9, w1: 1e9, ramp: 1 };
  W.sky = sky || { z: 1e9, xw0: 0, xw1: 0, xe0: 0, xe1: 0 };
  W.bridges = xLines.filter((l) => l.bridge);
  W.blocks = blocks;
  W.pillars = [];
  W.extent = extent;
  W.addSolid = () => {};
  return W;
}

function plinth(w, d, h, mat, x = 0, z = 0) {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
  m.position.set(x, -h / 2, z);
  m.receiveShadow = true;
  return m;
}

function groundMaterial() {
  const ct = concreteTextures();
  const nm = ct.normalMap.clone(); nm.needsUpdate = true; nm.repeat.set(1 / 10, 1 / 10);
  return new THREE.MeshStandardMaterial({ color: 0x2b2c2f, roughness: 0.92, normalMap: nm, normalScale: new THREE.Vector2(0.4, 0.4) });
}

class DioramaExhibit extends Exhibit {
  _lampsUpdate(W) {
    W.lamps?.update(null, 1 / 60);
    const night = this.ctx.lighting === 'night';
    const on = this.get('lamps') !== false;
    W.lampMaterial.emissiveIntensity = on ? (night ? TIMES.night.lamps : 0.4) : 0;
    W.poolMaterial.opacity = on && night ? TIMES.night.pools : 0;
    W.poolMaterial.visible = W.poolMaterial.opacity > 0.02;
    for (const m of W.roadMaterials || []) m.roughness = night ? 0.55 : 0.85;
  }

  dispose() {
    this.trees?.dispose();
    this.lamps?.dispose();
    this.W?.lamps?.dispose();
    this.crowd?.dispose();
    disposeTree(this.object);
  }
}

export class RiverExhibit extends DioramaExhibit {
  constructor(ctx) {
    super(ctx);
    const zA = { c: -52, w: 16 }, zB = { c: 52, w: 16 };
    const xs = [{ c: -90, w: 16 }, { c: -34, w: 16, bridge: true }, { c: 30, w: 24, avenue: true, bridge: true }, { c: 90, w: 16 }];
    const R = { z0: zA.c + zA.w / 2, z1: zB.c - zB.w / 2 };
    R.w0 = R.z0 + 6; R.w1 = R.z1 - 6;
    R.ramp = Math.min(45, (R.z1 - R.z0) * 0.36);
    const water = (x0, x1) => ({ x0, x1, z0: R.z0, z1: R.z1, water: true });
    const W = (this.W = miniWorld({
      xLines: xs, zLines: [zA, zB], riverJ: 0, river: R, extent: 98,
      blocks: [water(-98, -42), water(-26, 18), water(42, 98)],
    }));
    W._buildRoads();
    W._buildRiver();
    W._buildBridges();
    W._buildLamps();
    // diorama base: both banks plus section cuts through the channel
    const base = new THREE.Group();
    const gm = groundMaterial();
    const depth = 4.4;
    const bankD = 64 - Math.abs(R.w0);
    base.add(plinth(196, bankD, depth, gm, 0, R.w0 - bankD / 2), plinth(196, bankD, depth, gm, 0, R.w1 + bankD / 2));
    const cut = new THREE.MeshStandardMaterial({ color: 0x0d2a33, roughness: 0.3 });
    for (const s of [-1, 1]) {
      const c = new THREE.Mesh(new THREE.BoxGeometry(0.4, depth - 2.4 - 0.02, R.w1 - R.w0), cut);
      c.position.set(s * 98, -depth + (depth - 2.4) / 2, 0);
      base.add(c);
    }
    W.scene.add(base);
    W.scene.position.y = depth;
    // the studio light is much closer than the sun: calmer ripples read better here
    W.riverU.uNStr.value = 0.2;
    W.waterMaterial.roughness = 0.24;
    this.object = new THREE.Group();
    this.object.add(W.scene);
    this.info = 'A cut-away piece of the city river, built by the same code as the world: the tied steel arch bridge (riveted plates, hanger cables with clamps, stiffened edge girders, bearings, expansion joints, flood-lit at night), a girder bridge on precast I-girders with cutwater piers and hammerhead caps, dressed-stone quays with a tide line, outlets, bollards and stairs to the water. The water swells and flows, foams along the quays and around the piers, carries debris and a tour boat with a wake, glitters in the sun and mirrors the lamps as long streaks at night; gulls circle the bridges.';
    this.toggle('lamps', 'Street lamps', true, 'Lamps line the bridges and the riverside streets.');
    this.slider('flow', 'Flow speed', 0, 3, 0.1, 1);
    this.toggle('boat', 'Tour boat', true, 'Passes under both bridges now and then, with a Kelvin wake.');
    this.toggle('debris', 'Floating debris', true, 'Leaves, twigs and a bottle drifting downstream.');
    this.toggle('gulls', 'Gulls', true, 'A few gulls circle over the bridges (wings flap in the vertex shader).');
    this.views = [
      { label: 'Overview', pitch: 0.42, dist: 0.55 },
      { label: 'Arch bridge', target: new THREE.Vector3(30, 12, 0), yaw: 1.1, pitch: 0.15, distAbs: 95 },
      { label: 'Girder bridge', target: new THREE.Vector3(-34, 5, 0), yaw: -1.2, pitch: 0.12, distAbs: 70 },
      { label: 'On the deck', target: new THREE.Vector3(30, 9, 10), yaw: Math.PI, pitch: 0.05, distAbs: 30 },
      { label: 'Water level', target: new THREE.Vector3(0, 3, 0), yaw: Math.PI / 2, pitch: 0.02, distAbs: 60 },
    ];
    this.time = 0;
  }

  update(dt) {
    this.time += dt;
    const fx = this.W.riverFx;
    fx.speed = this.get('flow');
    fx.boatOn = this.get('boat');
    fx.debris.userData.U.uOn.value = this.get('debris') ? 1 : 0;
    fx.gulls.userData.U.uOn.value = this.get('gulls') ? 1 : 0;
    fx.setNight(this.ctx.lighting === 'night');
    // camera in the river's local frame (the diorama is lifted)
    const cam = this.ctx.camera, p = cam.position.clone(); this.W.scene.worldToLocal(p);
    fx.update(dt, { position: p }, this.time);
    this._lampsUpdate(this.W);
  }
}

export class SkywayExhibit extends DioramaExhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'The elevated skyway over the central boulevard, from the world builder: smoothstep ramps (solid bodies with precast retaining-wall panels and crash cushions at the noses) rise to a box-girder deck with chamfered webs, drip lips and an under-deck light strip, carried on tapered piers with hammerhead caps, bearing pads, scuppers and downpipes. Board-formed concrete with tie holes, water streaks and a few tags; parapets with a steel cap rail and retroreflective delineators; overhead gantries with retroreflective guide signs and an LED message sign; expansion joints. Cars on the deck run on their own physics layer above the street traffic.';
    const S = { z: 0, xw0: -118, xw1: -48, xe1: 48, xe0: 118 };
    const W = (this.W = miniWorld({ xLines: [{ c: -132, w: 16 }, { c: 132, w: 16 }], zLines: [{ c: 0, w: 36, boulevard: true }], sky: S }));
    W._skySolids();
    W._buildRoads();
    W._buildSkyway();
    W._buildLamps();
    W.scene.add(plinth(280, 60, 0.4, groundMaterial()));
    W.scene.position.y = 0.4;
    this.object = new THREE.Group();
    this.object.add(W.scene);
    this.toggle('lamps', 'Street lamps', true);
    this.views = [
      { label: 'Overview', target: new THREE.Vector3(-20, 4, 0), yaw: -0.55, pitch: 0.3, distAbs: 120 },
      { label: 'Ramp', target: new THREE.Vector3(-85, 4, 0), yaw: -0.9, pitch: 0.15, distAbs: 50 },
      { label: 'Under the deck', target: new THREE.Vector3(0, 4, 0), yaw: 0.4, pitch: 0.04, distAbs: 28 },
      { label: 'On the deck', target: new THREE.Vector3(-20, 10, 0), yaw: -Math.PI / 2, pitch: 0.06, distAbs: 30 },
    ];
  }

  update(dt) {
    const night = this.ctx.lighting === 'night';
    this.W.skyFx.setNight(night);
    this.W.skySignMat.emissiveIntensity = night ? 1.1 : 0.35;
    this.W.skyFx.update(dt);
    this._lampsUpdate(this.W);
  }
}

// ============================================================ park: terrain and nature
export class ParkExhibit extends DioramaExhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'A city park block, built by the same park builders as the world (park.js): curved gravel paths to a plaza with a fountain (rippling basin, arcing jets, spray mist, lit at night), a lawn shader with colour patches, worn edges and darker grass under the trees, and near the camera a field of instanced grass clumps that bends in the same travelling gusts as the trees. Flower beds with low hedges, benches, bins, bollards, a notice board, an iron fence with open gates, granite kerbs, leaf litter, manholes and drains. People walk the block and the paths or rest by the benches; pigeons peck on the plaza and take off when someone comes close.';
    const g = (this.object = new THREE.Group());
    const S = 30; // park half-size
    const GY = 0.2; // lawn top
    const gt = grassTextures(), sw = sidewalkTextures();
    // the park's layout (paths, plaza, beds, benches, gates)
    const L = { x0: -S + 4.5, x1: S - 4.5, z0: -S + 4.5, z1: S - 4.5 };
    const P = (this.P = parkLayout(L, mulberry32(31)));
    // trees (same placement rule as the world's parks: clear of paths, plaza and beds)
    const r = mulberry32(11), tr = mulberry32(12);
    const spots = [];
    for (let k = 0; k < 60 && spots.length < 17; k++) { const x = -S + 7 + r() * (S * 2 - 14), z = -S + 7 + r() * (S * 2 - 14); if (treeClear(P, x, z)) spots.push({ x, z }); }
    const treeSpots = spots.map(({ x, z }) => { const u = tr(); return { x, y: GY, z, s: 0.8 + tr() * 0.35, rot: tr() * 6.28, sp: u < 0.45 ? 2 : u < 0.8 ? 0 : 1, hue: (tr() - 0.5) * 1.2, light: 0.82 + tr() * 0.36, grate: false, seed: tr() }; });
    this.trees = new TreeField(treeSpots, { mode: 'cpu', fallingLeaves: true });
    g.add(this.trees.group);
    // lawn with the park mask, sidewalk frame, streets
    const mask = (this.mask = buildParkMask([P], treeSpots, 0.25));
    const lawnMap = gt.map.clone(); lawnMap.needsUpdate = true; lawnMap.repeat.set(6, 6);
    const lawnN = gt.normalMap.clone(); lawnN.needsUpdate = true; lawnN.repeat.set(6, 6);
    const lawn = new THREE.Mesh(new THREE.BoxGeometry(S * 2 - 9, 0.2, S * 2 - 9), parkLawnMaterial({ map: lawnMap, normalMap: lawnN, roughness: 1 }, mask));
    lawn.position.y = 0.1; lawn.receiveShadow = true;
    const swMap = sw.map.clone(); swMap.needsUpdate = true; swMap.repeat.set(12, 12);
    const swN = sw.normalMap.clone(); swN.needsUpdate = true; swN.repeat.set(12, 12);
    const walk = new THREE.Mesh(new THREE.BoxGeometry(S * 2, 0.16, S * 2), new THREE.MeshStandardMaterial({ map: swMap, normalMap: swN, roughness: 0.9, color: 0x9c9a96 }));
    walk.position.y = 0.08; walk.receiveShadow = true;
    const rt = roadTextures(16);
    const roadMats = [];
    const road = (x, z, ry) => {
      const map = rt.map.clone(); map.needsUpdate = true; map.repeat.set(1, 76 / 40);
      const mat = new THREE.MeshStandardMaterial({ map, normalMap: rt.normalMap, roughnessMap: rt.roughnessMap, roughness: 1, normalScale: new THREE.Vector2(0.6, 0.6) });
      roadMats.push(mat);
      const m = new THREE.Mesh(new THREE.PlaneGeometry(16, S * 2 + 16), mat);
      m.rotation.set(-Math.PI / 2, 0, ry); m.position.set(x, ry ? 0.013 : 0.01, z); m.receiveShadow = true;
      return m;
    };
    const base = plinth(S * 2 + 34, S * 2 + 34, 0.5, groundMaterial());
    g.add(base, walk, lawn, road(S + 8, 0, 0), road(-S - 8, 0, 0), road(0, S + 8, Math.PI / 2), road(0, -S - 8, Math.PI / 2));
    this.roadMaterials = roadMats;
    // grass clumps near the camera, sharing the trees' wind
    this.grass = createGrassField(mask, GY, this.trees.wind);
    g.add(this.grass);
    // furniture, kerbs, leaf litter, manholes and drains (one draw)
    const streets = [];
    for (const s of [-1, 1]) for (const t of [-20, 0, 20]) { streets.push({ x: s * (S + 0.5), z: t, y: 0.01, drain: true, yaw: Math.PI / 2 }, { x: t + 6, z: s * (S + 0.5), y: 0.013, drain: true }); }
    for (const s of [-1, 1]) streets.push({ x: s * (S + 8), z: -12 * s, y: 0.01 }, { x: 12 * s, z: s * (S + 8), y: 0.013 });
    g.add(buildParkFurniture([P], GY, { trees: treeSpots, streets, kerbs: [{ x0: -S, x1: S, z0: -S, z1: S, y: 0.16 }] }));
    // fountain and pigeons
    this.fountains = createFountains([P], GY);
    g.add(...this.fountains.meshes);
    this.pigeons = createPigeons([P], GY, 12);
    g.add(this.pigeons.mesh);
    // corner lamps facing the street
    const lamps = (this.lamps = new LampField([[S - 1, S - 1, Math.PI / 4], [-S + 1, S - 1, -Math.PI / 4], [S - 1, -S + 1, Math.PI * 0.75], [-S + 1, -S + 1, -Math.PI * 0.75]]
      .map(([x, z, a]) => ({ x, y: 0.16, z, yaw: a, poolY: 0.02, type: 0 }))));
    this.lampMaterial = lamps.lampMaterial; this.poolMaterial = lamps.poolMaterial;
    g.add(lamps.group);
    // people: the sidewalk loop, the park paths, and a few resting by the benches
    const pr = mulberry32(13);
    this.time = { value: 0 };
    this.crowd = new Crowd(20, this.time, { lod0: 22, lod1: 70 });
    g.add(this.crowd.group);
    this.peds = [];
    const loop = (S - 2.2) * 8;
    for (let i = 0; i < 10; i++) this.peds.push({ kind: 'loop', t: pr() * loop, dir: pr() < 0.5 ? 1 : -1, base: 1.1 + pr() * 0.6, lane: (pr() - 0.5) * 1.6, look: randomLook(pr), pause: 0, anim: animState(CLIP.walk), speed: 1.2 });
    for (let i = 0; i < 5; i++) {
      const route = pathRoute(P, i, (pr() - 0.5) * 1.2), seg = [];
      let len = 0; for (let k = 1; k < route.length; k++) { const d = Math.hypot(route[k][0] - route[k - 1][0], route[k][1] - route[k - 1][1]); seg.push(d); len += d; }
      this.peds.push({ kind: 'path', route, seg, len, t: pr() * len, dir: pr() < 0.5 ? 1 : -1, base: 1.0 + pr() * 0.5, look: randomLook(pr), pause: 0, anim: animState(CLIP.walk), speed: 1.1 });
    }
    for (let i = 0; i < 4; i++) {
      const b = P.benches[(i * 3 + 1) % P.benches.length], look = randomLook(pr);
      // standing at the bench's front edge, facing out: idle or on the phone
      const fx = Math.sin(b.yaw), fz = Math.cos(b.yaw);
      this.peds.push({ kind: 'rest', x: b.x + fx * 0.55 + Math.cos(b.yaw) * (i % 2 ? 0.45 : -0.45), z: b.z + fz * 0.55 - Math.sin(b.yaw) * (i % 2 ? 0.45 : -0.45), yaw: b.yaw, look, clip: look.mask & MASK.phone ? CLIP.phone : CLIP.idle, anim: animState(CLIP.idle) });
    }
    this.S = S; this.GY = GY;
    this._cam = new THREE.Vector3();
    this.toggle('lamps', 'Street lamps', true);
    this.toggle('people', 'Pedestrians', true, 'People stroll around the block and along the park paths, with the same walk cycle as in the city; a few rest by the benches.');
    this.slider('wind', 'Wind', 0, 3, 0.1, 1, 'x');
    this.toggle('grass', 'Grass clumps', true, 'The instanced grass field near the camera (one draw, faded out by ~25 m).');
    this.toggle('fountain', 'Fountain', true, 'Jets, spray mist and the rippling basin; lit from below at night.');
    this.action('scare', 'Scare the pigeons', 9, 'The flock takes off, circles the plaza and lands again. It also flies off when anyone walks within a few metres.');
    this.views = [
      { label: 'Overview', pitch: 0.42, dist: 0.36 },
      { label: 'Under the trees', target: new THREE.Vector3(P.cx, 1.4, P.cz), yaw: 0.5, pitch: 0.1, distAbs: 13 },
      { label: 'Sidewalk', target: new THREE.Vector3(this.S - 2, 1.2, 0), yaw: Math.PI / 2 + 0.4, pitch: 0.05, distAbs: 14 },
      { label: 'Top down', pitch: 1.45, dist: 0.9 },
      { label: 'Fountain', target: new THREE.Vector3(P.cx, 1.2, P.cz), yaw: 2.2, pitch: 0.18, distAbs: 9 },
    ];
  }

  onSet(id, v) { if (id === 'wind') this.trees.setWind(v); }
  onTrigger(id) { if (id === 'scare') this.pigeons.scare(); }

  update(dt) {
    this.time.value += dt;
    const cam = this._cam.copy(this.ctx.camera.position);
    this.object.worldToLocal(cam);
    this.trees.update(cam, dt);
    const night = this.ctx.lighting === 'night';
    this.fountains.setNight(night);
    this.fountains.U.uOn.value = this.get('fountain') ? 1 : 0;
    this.fountains.meshes[2].visible = this.fountains.meshes[1].visible = !!this.get('fountain');
    this.grass.visible = !!this.get('grass');
    const show = this.get('people');
    this.crowd.group.visible = show;
    const e = this.S - 2.2, len = e * 8;
    const actors = [];
    this.crowd.begin(cam);
    for (const pd of this.peds) {
      let x, z, yaw, target;
      if (pd.kind === 'rest') {
        x = pd.x; z = pd.z; yaw = pd.yaw; target = pd.clip;
        animStep(pd.anim, target, dt, 0, pd.look.scale);
      } else {
        if (pd.pause > 0) pd.pause -= dt;
        else if (Math.random() < dt * 0.03) { pd.pause = 3 + Math.random() * 4; pd.clip = pd.look.mask & MASK.phone ? CLIP.phone : CLIP.idle; }
        target = pd.pause > 0 ? pd.clip : CLIP.walk;
        pd.speed += ((pd.pause > 0 ? 0 : pd.base) - pd.speed) * Math.min(1, dt * 3);
        if (pd.kind === 'loop') {
          pd.t = (((pd.t + pd.speed * pd.dir * dt) % len) + len) % len;
          let t = pd.t;
          const w = 2 * e;
          if (t < w) { x = -e + t; z = -e; yaw = Math.PI / 2; }
          else if ((t -= w) < w) { x = e; z = -e + t; yaw = 0; }
          else if ((t -= w) < w) { x = e - t; z = e; yaw = -Math.PI / 2; }
          else { t -= w; x = -e; z = e - t; yaw = Math.PI; }
          const nx = Math.cos(yaw), nz = -Math.sin(yaw);
          x += nx * pd.lane; z += nz * pd.lane;
          if (pd.dir < 0) yaw += Math.PI;
        } else {
          // along a park path and back (turning round at the gate and at the plaza)
          pd.t += pd.speed * pd.dir * dt;
          if (pd.t > pd.len) { pd.t = pd.len; pd.dir = -1; } else if (pd.t < 0) { pd.t = 0; pd.dir = 1; }
          let t = pd.t, k = 0;
          while (k < pd.seg.length - 1 && t > pd.seg[k]) t -= pd.seg[k++];
          const [ax, az] = pd.route[k], [bx, bz] = pd.route[k + 1], f = Math.min(1, t / pd.seg[k]);
          x = ax + (bx - ax) * f; z = az + (bz - az) * f;
          yaw = Math.atan2((bx - ax) * pd.dir, (bz - az) * pd.dir);
        }
        animStep(pd.anim, target, dt, pd.speed, pd.look.scale);
      }
      if (show) actors.push({ x, z });
      const A = pd.anim;
      this.crowd.add({ x, y: pd.kind === 'loop' ? 0.16 : this.GY, z, yaw, look: pd.look, clipA: A.prev, phA: A.phPrev, clipB: A.cur, phB: A.phCur, w: A.w });
    }
    this.crowd.end();
    this.pigeons.update(actors);
    this._lampsUpdate(this);
  }

  dispose() {
    this.fountains.dispose();
    this.pigeons.dispose();
    this.mask.tex.dispose();
    super.dispose();
  }
}

// ============================================================ map markers
export class MarkerExhibit extends Exhibit {
  constructor(ctx, type, diff = 'medium') {
    super(ctx);
    const color = type === 'event' ? DIFFICULTIES[diff].color : LOCATION_STYLE[type].color;
    const what = type === 'event' ? `${DIFFICULTIES[diff].label} race event` : LOCATION_STYLE[type].label;
    this.info = `${what} marker, as placed at every career location: a hologram projection. On the asphalt a decal with rippling rings, a hex grid and a colour wash, and a thin energy ring with flowing noise and rotating dashes; a beam with turbulent noise, bright fresnel edges and a heat-haze wobble that is visible across the city but fades as you approach (the decal brightens instead); a spinning extruded 3D icon with scanlines, chromatic offset and the odd flicker${type === 'event' ? ', with a floating difficulty label' : ''}; particles rising in the beam. Far away the flat icon sprite takes over. Drive into the ring to open the location: the ring pulses faster, the icon pops and particles burst upward.`;
    const mk = (this.mk = createLocationMarker(type, color, type === 'event' ? DIFFICULTIES[diff].label : null));
    mk.beam.userData.noFrame = true;
    this.object = new THREE.Group();
    this.object.add(mk.group, frameBox(9, 8, 9, 4));
    this.toggle('beam', 'Light beam', true, 'Turbulent fresnel beam: a landmark you can see from blocks away.');
    this.toggle('pulse', 'Pulse and bob', true);
    this.toggle('fade', 'Fade near the camera', false, 'As in the city: the beam fades as you get close and the ground decal brightens.');
    this.action('enter', 'Player enters', 1.6, 'The ring pulses faster, the icon pops and a burst of particles rises.');
    this.views = [
      { label: 'Overview' },
      { label: 'Driving up', pitch: 0.06, dist: 1.4 },
      { label: 'From above', pitch: 1.0, dist: 2.2 },
    ];
    this._c = new THREE.Vector3();
  }

  onTrigger(id) { if (id === 'enter') { this.mk.enter(); this._inside = 1.6; } }

  update(dt) {
    const mk = this.mk;
    mk.beam.visible = this.get('beam');
    mk.U.strength.value = this.ctx.lighting === 'night' ? 1.3 : 0.75;
    mk.pulse = !!this.get('pulse');
    const c = this._c.copy(this.ctx.camera.position); this.object.worldToLocal(c);
    this._inside = Math.max(0, (this._inside || 0) - dt);
    // while "entering", the player counts as inside the ring (faster pulse); else the camera distance
    mk.update(this.t, this._inside > 0 ? 0 : Math.max(5, Math.hypot(c.x, c.z)), { far: 1e9, fade: !!this.get('fade') });
  }

  dispose() { this.mk.dispose(); disposeTree(this.object); }
}

// ============================================================ race furniture
export class RaceFurnitureExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'What a race puts into the streets (raceFurniture.js, shared with the races): precast concrete safety barriers in 4 m Jersey-profile segments with joint pins, chipped red/white paint, scuffs and lifting slots (or water-filled plastic barriers) closing the side roads, solid for the physics; tyre walls with a conveyor-belt facing and chevron boards on posts with base plates on the corners; a marshal post with a waving flag; traffic cones; the chequered start line and grid boxes with worn paint, numbers and tyre rubber. Stripes, chevrons and cone bands are retroreflective: at night they flare when the light source sits close to your eye. Hits jolt the barriers a few centimetres with dust and chips; cones tip and roll.';
    const g = (this.object = new THREE.Group());
    const rt = roadTextures(16);
    const map = rt.map.clone(); map.needsUpdate = true; map.repeat.set(1, 2);
    const road = new THREE.Mesh(new THREE.PlaneGeometry(16, 60), new THREE.MeshStandardMaterial({ map, normalMap: rt.normalMap, roughness: 0.9 }));
    road.rotation.x = -Math.PI / 2; road.receiveShadow = true; road.position.y = 0.01;
    const cross = new THREE.Mesh(new THREE.PlaneGeometry(16, 30), road.material);
    cross.rotation.set(-Math.PI / 2, 0, Math.PI / 2); cross.position.set(-23, 0.011, 22); cross.receiveShadow = true;
    g.add(road, cross);
    // layout: the side street closed at x = -8.6, a barrier line along the far side, a corner with
    // chevrons over a tyre wall, cones in front of the closure, a marshal post by the grid
    const barriers = [{ x: -8.6, y: 0, z: 22, len: 16, alongZ: true }, { x: 8.6, y: 0, z: -2, len: 40, alongZ: true }];
    const slots = [], numbers = [], rubber = [];
    for (let k = 0; k < 8; k++) {
      const x = k % 2 ? 3.2 : -3.2, z = -10 - 2.6 - Math.floor(k / 2) * 4.4 - (k % 2) * 2.2;
      slots.push({ x, y: 0, z, yaw: 0 }); numbers.push({ x, y: 0, z: z - 1.0, yaw: 0 });
    }
    for (const x of [-3.2, 3.2]) for (const d of [-0.8, 0.8]) rubber.push({ x: x + d, y: 0, z: -14, len: 22, yaw: 0, r0: Math.floor(Math.abs(x * 97 + d * 300)) % 900 });
    this.rf = createRaceFurniture({
      barriers,
      chevrons: [{ x: 9.9, y: 0, z: 28.5, yaw: -Math.PI / 2, w: 8, right: true }],
      tyreWalls: [{ x: 10.7, y: 0, z: 28.5, yaw: -Math.PI / 2, len: 3.2, rows: 2 }],
      cones: [{ x: -6.8, y: 0.0, z: 16 }, { x: -6.6, y: 0, z: 19.5 }, { x: -6.7, y: 0, z: 23 }, { x: -6.6, y: 0, z: 26.5 }, { x: -6.8, y: 0, z: 29.5 }],
      marshals: [{ x: 10.6, y: 0, z: -9, yaw: -Math.PI / 2 }],
      start: { x: 0, y: 0, z: -10, yaw: 0, width: 15, slots, numbers, rubber },
    });
    g.add(this.rf.group);
    this._eye = new THREE.Vector3(); this._src = new THREE.Vector3();
    this.choice('type', 'Barriers', [{ value: 'concrete', label: 'Precast concrete' }, { value: 'water', label: 'Water-filled plastic' }], 'concrete');
    this.choice('flag', 'Marshal flag', [{ value: 0, label: 'Yellow' }, { value: 1, label: 'Green' }, { value: 2, label: 'Chequered' }], 1);
    this.toggle('glow', 'Headlights (retroreflection)', false, 'Night reflection from a light at the camera: stripes, chevrons and cone bands flare when the light sits close to your eye.');
    this.action('hit', 'Car hits the barrier', 1.2, 'A car slides along the far barrier line: segments jolt and shift a few centimetres, with dust and concrete chips.');
    this.action('cones', 'Car runs over the cones', 2.5, 'A car clips the cones in front of the closure: they tip over and roll.');
    this.action('reset', 'Reset', 0.1, 'Put barriers and cones back.');
    this.views = [
      { label: 'Overview', pitch: 0.38, dist: 0.42 },
      { label: 'Grid', target: new THREE.Vector3(0, 0.5, -16), yaw: Math.PI, pitch: 0.2, distAbs: 18 },
      { label: 'Corner', target: new THREE.Vector3(8, 1, 26), yaw: -0.8, pitch: 0.12, distAbs: 14 },
      { label: 'Closure', target: new THREE.Vector3(-8, 0.6, 22), yaw: 1.2, pitch: 0.12, distAbs: 11 },
    ];
    this.cars = [];
  }

  onSet(id, v) {
    if (id === 'type') this.rf.setType(v);
    if (id === 'flag') this.rf.setFlag(v);
  }

  onTrigger(id) {
    if (id === 'reset') this.rf.reset();
    // a stand-in car (an invisible point) scraping along the barrier line / crossing the cones
    if (id === 'hit') this.cars = [{ pos: new THREE.Vector3(7.2, 0, -16), vel: new THREE.Vector3(0.6, 0, 16), t: 1.2 }];
    if (id === 'cones') this.cars = [{ pos: new THREE.Vector3(-4.5, 0, 12), vel: new THREE.Vector3(-1.6, 0, 9), t: 2.0 }];
  }

  update(dt) {
    const night = this.get('glow') || this.ctx.lighting === 'night';
    this.rf.setNight(night);
    for (const c of this.cars) { c.pos.addScaledVector(c.vel, dt); c.t -= dt; }
    this.cars = this.cars.filter((c) => c.t > 0);
    const eye = this._eye.copy(this.ctx.camera.position); this.object.worldToLocal(eye);
    this.rf.update(dt, this.cars, eye, this._src.copy(eye).add(new THREE.Vector3(0, -1.1, 0)));
  }

  dispose() { this.rf.dispose(); disposeTree(this.object); }
}

