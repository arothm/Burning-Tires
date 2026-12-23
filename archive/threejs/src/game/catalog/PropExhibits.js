import * as THREE from 'three';
import { Exhibit } from './Exhibit.js';
import { TreeField, SPECIES } from '../../world/trees.js';
import { LampField } from '../../world/lamps.js';
import { CarModel, wheelPieces } from '../../vehicles/CarModel.js';
import { RIMS, CALIPERS } from '../../vehicles/specs.js';
import { Track, ROAD_WIDTH, RUNOFF } from '../../world/Track.js';
import { World, TIMES } from '../../world/World.js';
import {
  createStartGantry, createBillboard, animateCrowd,
} from '../../world/props.js';
import { adTexture, AD_COUNT, mulberry32 } from '../../core/textures.js';
import { buildCityMeshes } from '../../world/buildings.js';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const ease = (x) => x * x * (3 - 2 * x);

// A short straight piece of circuit. It reuses the real Track builders, so
// the road, kerbs, barriers and grandstand are generated exactly as in a race.
function straightTrack(length, curvature = 0) {
  const T = Object.create(Track.prototype);
  T.halfWidth = ROAD_WIDTH / 2;
  T.wallOffset = T.halfWidth + RUNOFF;
  const N = Math.max(4, Math.round(length / 2));
  T.N = N; T.length = length; T.spacing = length / N;
  const mk = () => new Float32Array(N + 1);
  T.px = mk(); T.py = mk(); T.pz = mk(); T.tx = mk(); T.tz = mk(); T.rx = mk(); T.rz = mk(); T.yaw = mk(); T.curv = mk();
  for (let i = 0; i <= N; i++) {
    T.pz[i] = -length / 2 + i * T.spacing;
    T.tz[i] = 1; T.rx[i] = -1; T.curv[i] = curvature;
  }
  return T;
}

function disposeTree(obj) {
  obj.traverse((o) => {
    if (o.geometry && !o.userData.sharedGeo && !o.geometry.userData.cached) o.geometry.dispose();
    if (o.material) [].concat(o.material).forEach((m) => { if (!m.userData?.shared) m.dispose(); });
  });
}

// ============================================================ wheel & brake
export class WheelExhibit extends Exhibit {
  constructor(ctx, spec) {
    super(ctx);
    this.spec = spec;
    this.info = `${spec.name} corner: treaded tyre with raised sidewall lettering and rim protector, machined ${spec.body.spokes} rim (anisotropic finish, valve, balance weights), two-piece floating disc with a vented ring, monobloc caliper, knuckle with ball joint, control-arm and tie-rod stubs. Steers around a kingpin with caster and camber.`;
    const m = (this.model = new CarModel(spec, { rimColor: RIMS.Silver, caliperColor: '#d01818' }));
    const w = (this.wheel = m.wheels[0]);
    m.root.remove(w.group);
    w.group.position.set(0, w.baseY, 0);
    this.object = new THREE.Group();
    this.object.add(w.group);
    this.R = spec.body.wheelRadius;

    // the exploded view needs every piece as its own mesh
    const P = (this.pieces = wheelPieces(spec.body, w.tw, spec.body.spokes, true));
    const inner = w.spin.children[0];
    const rim = inner.children.find((c) => c.userData.part === 'rim');
    inner.remove(rim);
    const mk = (g, mat, part) => { const o = new THREE.Mesh(g, mat); o.userData.part = part; return o; };
    inner.add(mk(P.rim, m.rimMat, 'rim'), mk(P.nuts, m.rimMat, 'nuts'), mk(P.cap, m.rimMat, 'cap'));
    const corner = w.caliper.children[0];
    w.caliper.remove(corner);
    w.caliper.add(mk(P.caliper, m.caliperMat, 'caliper'), mk(P.knuckle, m.caliperMat, 'knuckle'));
    w.stub.geometry = P.stub;
    // speed-blur card on the (non-spinning) steering knuckle
    this.blur = new THREE.Mesh(w.G.blur, m.blurMat);
    this.blur.position.x = w.tw * 0.5 * 0.86;
    this.blur.renderOrder = 2;
    w.steer.add(this.blur);

    // offsets along the axle (outward = +X)
    const OFF = { tyre: 0, rim: 0.16, nuts: 0.3, cap: 0.4, disc: -0.2, caliper: -0.36, knuckle: -0.52, stub: -0.68 };
    this.parts = [];
    for (const o of [...inner.children, ...w.caliper.children, w.stub]) this.parts.push({ o, base: o.position.x, off: OFF[o.userData.part] ?? 0 });
    this.explode = 0;
    this.rot = 0; this.steer = 0; this.heat = 0; this.omega = 0;

    this.toggle('spin', 'Wheel rotation', true, 'The whole assembly spins on its hub; caliper and knuckle stay put.');
    this.toggle('steer', 'Steering', false, 'Wheel, disc, caliper and knuckle swing around the kingpin (9° inclination, 6° caster), so the tyre leans and the contact patch moves.');
    this.toggle('explode', 'Exploded view', false, 'Separates tyre, rim, wheel nuts, centre cap, disc, caliper, knuckle and suspension stubs along the axle.');
    this.action('brake', 'Hard stop (lock-up)', 4, 'The pads clamp, the wheel locks instantly with a puff of tyre smoke and a shiny flat spot, the disc glows and slowly cools.');
    this.slider('speed', 'Road speed', 5, 250, 5, 40, 'km/h');
    this.slider('heat', 'Disc heat', 0, 1, 0.05, 0);
    this.slider('load', 'Corner load', 0, 1, 0.05, 0.3);
    this.slider('pressure', 'Tyre pressure', 0.6, 1.4, 0.05, 1, 'bar ×');
    this.slider('travel', 'Suspension travel', -1, 1, 0.05, 0);
    this.swatch('rims', 'Rim finish', Object.values(RIMS), RIMS.Silver);
    this.swatch('caliper', 'Caliper', CALIPERS, '#d01818');
    this.views = [
      { label: 'Overview' },
      { label: 'Face', yaw: Math.PI / 2, pitch: 0.05, dist: 1.0 },
      { label: 'Inside', yaw: -Math.PI / 2 + 0.5, pitch: 0.15, dist: 1.0 },
      { label: 'Tread', yaw: 0, pitch: 0.2, dist: 1.0 },
    ];
    this.demoSteps = [
      { dur: 3, start: () => this.set('speed', 200), stop: () => this.set('speed', 40) },
      { dur: 4.5, start: () => this.set('steer', true), stop: () => this.set('steer', false) },
      { dur: 4.2, start: () => { this.set('speed', 160); this.trigger('brake'); }, stop: () => this.set('speed', 40) },
      { dur: 3, start: () => this.set('pressure', 0.6), stop: () => this.set('pressure', 1) },
      { dur: 3.5, start: () => this.set('explode', true), stop: () => this.set('explode', false) },
    ];
  }

  onSet(id, v) {
    if (id === 'rims') this.model.setRims(v);
    else if (id === 'caliper') this.model.setCaliper(v);
    else if (id === 'pressure') this.model.setTyrePressure(v);
  }

  update(dt) {
    const m = this.model, w = this.wheel, fx = this.ctx.effects;
    let v = this.get('spin') ? this.get('speed') / 3.6 : 0;
    const b = this.progress('brake');
    let clampAmt = 0;
    if (b !== null) {
      if (b < 0.05) clampAmt = b / 0.05;
      else if (b < 0.85) {
        clampAmt = 1;
        if (!this.locked) {
          this.locked = true;
          m.flatSpot(0, 1);
          // flat-spot puff from the contact patch
          if (fx) for (let k = 0; k < 14; k++) fx.smoke.spawn(new THREE.Vector3((Math.random() - 0.5) * 0.2, 0.05, (Math.random() - 0.3) * 0.3), new THREE.Vector3((Math.random() - 0.5) * 0.8, 0.4 + Math.random() * 0.6, -v * 0.08 - Math.random()), { life: 1.2 + Math.random(), size: 0.35, grow: 1.6, color: [0.9, 0.9, 0.92], alpha: 0.3, drag: 1.6, gravity: -0.3, spin: 1 });
          this.heat = Math.min(1, this.heat + 0.35 + v * 0.012);
        }
        v = 0;
      } else v *= (b - 0.85) / 0.15;
    } else this.locked = false;
    this.heat = Math.max(0, this.heat - this.heat * 0.12 * dt);
    this.rot += (v / this.R) * dt;
    this.omega += ((v / this.R) - this.omega) * clamp(dt * 10, 0, 1);
    const st = this.get('steer') ? Math.sin(this.t * 1.1) * 0.5 : 0;
    this.steer += clamp(st - this.steer, -1.6 * dt, 1.6 * dt);
    w.spin.rotation.x = this.rot;
    const travel = this.get('travel') * 0.05;
    w.group.position.y = w.baseY + travel;
    m.steerCorner(w, this.steer, travel);
    const heat = Math.max(this.heat, this.get('heat'));
    if (m.discU) m.discU.uHeat.value = heat;
    if (m.cornerU) m.cornerU.uClamp.value = clampAmt * 0.001;
    // contact patch (same load on every lane: the exhibit wheel has no car)
    const ld = clamp(0.006 + this.get('load') * 0.02 + Math.max(0, travel) * 0.3, 0, 0.03);
    m.tyreU.uLoad.value.set(ld, ld, ld, ld);
    const fk = m.tyreU.uFlatK.value, fa = m.tyreU.uFlatA.value;
    fk.set(fk.x, fk.x, fk.x, fk.x); fa.set(fa.x, fa.x, fa.x, fa.x);
    // spoke blur above ~25 rad/s
    const e = ease(this.explode);
    const a = smooth(18, 32, this.omega) * (1 - e);
    m.blurMat.opacity = a * 0.95;
    this.blur.visible = a > 0.01;
    this.blur.rotation.x = this.rot * 0.05;
    m.blurMat.color.copy(m.rimMat.color);
    // white-hot disc: incandescent sparks off the disc edge while it turns
    if (fx && heat > 0.88 && this.omega > 2 && Math.random() < dt * 30) {
      const ang = Math.random() * Math.PI * 2, Rd = this.R * this.spec.body.rimRatio * 0.8;
      const p = new THREE.Vector3(-w.tw * 0.125, w.baseY + Math.cos(ang) * Rd, Math.sin(ang) * Rd);
      fx.sparks.spawn(p, new THREE.Vector3((Math.random() - 0.5) * 0.6, Math.cos(ang + 1.57) * 2.5 + 1, Math.sin(ang + 1.57) * 2.5), { life: 0.25 + Math.random() * 0.3, size: 0.035, gravity: 9, drag: 0.3, color: [1, 0.75, 0.4], alpha: 1 });
    }
    const target = this.get('explode') ? 1 : 0;
    this.explode += clamp(target - this.explode, -dt * 1.2, dt * 1.2);
    for (const p of this.parts) p.o.position.x = p.base + p.off * e;
  }

  dispose() {
    for (const g of Object.values(this.pieces)) if (g.isBufferGeometry) g.dispose();
    disposeTree(this.object);
    this.model.dispose();
  }
}

const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };

// ============================================================ start gantry
export class GantryExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'Start/finish gantry: an aluminium box truss (the lattice is an alpha-tested texture on a few quads, the corner chords are real), ballast-block bases, cable runs and a TV camera platform. Five start-light pods with deep visors and LED-pixel lenses, an amber abort row and a dot-matrix lap/clock display are one mesh driven by a uniform array; fabric banners flutter in the vertex shader and are lit by floodlights at night. Four draw calls in all.';
    const span = (ROAD_WIDTH / 2 + RUNOFF + 1.6) * 2;
    this.g = createStartGantry(span);
    this.object = this.g.group;
    this.toggle('loop', 'Loop start sequence', false, 'Repeats the race start: reds one by one, then green.');
    this.action('start', 'Race start sequence', 7.2, 'Five reds snap on one every 0.8 s, then all turn green with a white-green flash on the track.');
    this.action('abort', 'Abort start', 4, 'The amber row flashes: start aborted.');
    this.toggle('banner', 'Banner illumination', true);
    this.slider('wind', 'Wind', 0, 4, 0.1, 1);
    this.choice('display', 'Display', [{ value: 0, label: 'Clock' }, { value: 1, label: 'Lap counter' }, { value: 2, label: 'Countdown' }], 0);
    this.views = [
      { label: 'Overview' },
      { label: 'Grid view', yaw: Math.PI, pitch: 0.12, dist: 0.9 },
      { label: 'Start lights', target: new THREE.Vector3(this.g.lightsX, 8.2, -0.8), yaw: Math.PI, pitch: 0.05, distAbs: 9 },
      { label: 'Lights from the side', target: new THREE.Vector3(this.g.lightsX, 8.2, -0.8), yaw: Math.PI / 2 + 0.25, pitch: 0.05, distAbs: 7 },
      { label: 'Camera platform', target: new THREE.Vector3(-span / 2 - 1.1, 6.2, 0), yaw: Math.PI * 0.8, pitch: 0.15, distAbs: 6 },
      { label: 'Behind', yaw: 0.3, pitch: 0.2, dist: 1.0 },
    ];
    this.lastN = -1; this.t = 0; this.lap = 1;
  }

  onTrigger(id) {
    if (id === 'abort') { this.running.delete('start'); this.g.setLights(0); this.lastN = 0; this.g.setAbort(true); }
    if (id === 'start') { this.g.setAbort(false); this.lap = 1 + ((this.lap) % 3); }
  }

  update(dt) {
    this.t += dt;
    const p = this.progress('start');
    if (p === null && this.get('loop') && this.progress('abort') === null) { this.trigger('start'); return; }
    if (this.progress('abort') === null) this.g.setAbort(false);
    let n = 0, green = false;
    if (p !== null) {
      const tt = p * 7.2;
      if (tt < 0.6) n = 0;
      else if (tt < 4.6) n = Math.min(5, Math.floor((tt - 0.6) / 0.8) + 1);
      else if (tt < 5.4) n = 5;
      else if (tt < 7.0) green = true;
    }
    const key = green ? 99 : n;
    if (key !== this.lastN) {
      this.g.setLights(n, green);
      if (p !== null && (green || n > 0) && this.get('sound') !== false) this.ctx.audio.beep(green);
      this.lastN = key;
    }
    // display: wall clock, lap counter, or the start countdown
    const mode = this.get('display');
    if (mode === 0) { const s = Math.floor(9 * 3600 + 30 * 60 + this.t); this.g.setDisplay(`${String(Math.floor(s / 3600) % 24).padStart(2, '0')}:${String(Math.floor(s / 60) % 60).padStart(2, '0')}`); }
    else if (mode === 1) this.g.setDisplay(`LAP ${this.lap}/3`);
    else this.g.setDisplay(p === null ? 'READY' : green ? 'GO' : `0:0${Math.max(0, 5 - n)}`, green ? '#40ff70' : '#ff3a20');
    this.g.wind.value = this.get('wind');
    const night = this.ctx.lighting === 'night';
    this.g.bannerMat.emissiveIntensity = this.get('banner') ? (night ? TIMES.night.signs : 0.4) : 0;
  }

  dispose() { this.g.dispose(); disposeTree(this.object); }
}

// ============================================================ street lamp
export class LampExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.lighting = 'night';
    this.info = 'Street light: tapered octagonal galvanised pole (base plate, anchor bolts, access hatch, grime and rust streaks in the textures), a curved outreach arm and a flat LED luminaire with a diffuser lens, cooling fins and a photocell. At night a soft light cone hangs under the lantern and a pool with a warmer centre is thrown toward the road. The whole city is three instanced draws.';
    this.field = new LampField([{ x: 0, y: 0, z: 0, yaw: 0, poolY: 0.02, type: 0 }]);
    this.object = new THREE.Group();
    this.object.add(this.field.group);
    const fb = new THREE.Mesh(new THREE.BoxGeometry(1.2, 9.4, 4.2), new THREE.MeshBasicMaterial({ visible: false }));
    fb.position.set(0, 4.7, 1.4); fb.userData.noShadow = true; fb.userData.isWire = true;
    this.object.add(fb);
    this.level = 1;
    this.toggle('on', 'Lamp on', true, 'Lit at sunset and night: the LED lens, the light cone and the pool on the road.');
    this.choice('type', 'Lamp type', [{ value: 0, label: 'LED' }, { value: 1, label: 'Sodium' }], 0);
    this.toggle('failing', 'Failing lamp', false, 'A worn-out lamp flickers at random and buzzes. In the city a few lamps do this, picked by a per-instance seed in the shader.');
    this.action('ignite', 'Switch on', 5, 'LED: instant, with a tiny flicker. Sodium: starts dim red-pink and warms to orange over about five seconds.');
    this.choice('lod', 'Level of detail', [{ value: 0, label: 'LOD0' }, { value: 1, label: 'LOD1 (> 80 m)' }], 0);
    this.views = [
      { label: 'Overview' },
      { label: 'Lantern', target: new THREE.Vector3(0, 8.8, 2.4), yaw: 0.9, pitch: -0.25, distAbs: 4.5 },
      { label: 'From road', yaw: 0.2, pitch: 0.15, dist: 1.0 },
      { label: 'Base', target: new THREE.Vector3(0, 0.6, 0), yaw: 0.5, pitch: 0.25, distAbs: 2.6 },
    ];
    this.buzzT = 0;
  }

  onSet(id, v) {
    const U = this.field.U;
    if (id === 'type') { U.uTypeF.value = v; this.field.switchOn(); }
    if (id === 'failing') U.uFailF.value = v ? 1 : 0;
    if (id === 'lod') this.field.setLod(v);
  }

  onTrigger(id) { if (id === 'ignite') this.field.switchOn(); }

  update(dt) {
    const target = this.get('on') ? 1 : 0;
    if (this.get('on') && this.level < 0.01) this.field.switchOn();
    this.level += (target - this.level) * clamp(dt * 8, 0, 1);
    const night = this.ctx.lighting === 'night';
    this.field.lampMaterial.emissiveIntensity = this.level * (night ? TIMES.night.lamps : 3);
    this.field.poolMaterial.opacity = this.level * (night ? TIMES.night.pools : 0.3);
    this.field.update(null, dt);
    // the failing lamp's buzz
    if (this.get('failing') && this.level > 0.5 && !this.ctx.muted) {
      this.buzzT -= dt;
      if (this.buzzT <= 0) { this.buzzT = 0.15 + Math.random() * 0.5; this.ctx.audio?._tone?.({ freq: 100, dur: 0.09, type: 'sawtooth', vol: 0.025 }); }
    }
  }

  dispose() { this.field.dispose(); disposeTree(this.object); }
}

// ============================================================ billboard
export class BillboardExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'Trackside billboard: steel back frame with lattice trusses, a catwalk with grating and railing, a caged ladder, floodlights on arms and a weathered back panel. Three faces: a printed poster (panel seams, wrinkles, a peeling corner, flood-lit gradient at night), an LED screen (pixel grid, animated adverts, a refresh scan) and a tri-vision face of 24 instanced prisms turning in a cascade. All brands are invented for the game.';
    this.mat = new THREE.MeshStandardMaterial({ map: adTexture(0), emissiveMap: adTexture(0), emissive: 0xffffff, emissiveIntensity: 0.5, roughness: 0.45 });
    this.frame = new THREE.MeshStandardMaterial({ color: 0x222428, metalness: 0.6, roughness: 0.5 });
    this.object = createBillboard(this.mat, this.frame);
    this.bb = this.object.userData.billboard;
    this.choice('face', 'Face', [{ value: 'poster', label: 'Poster' }, { value: 'led', label: 'LED screen' }, { value: 'trivision', label: 'Tri-vision' }], 'poster');
    this.toggle('cycle', 'Rotate adverts', false, 'Steps through every advert with a short power-cycle flicker (LED: a refresh scan).');
    this.toggle('lit', 'Floodlights', true, 'Poster: lamps over the top edge light the face with a gradient (shader, no real lights).');
    this.choice('ad', 'Advert', Array.from({ length: AD_COUNT }, (_, i) => ({ value: i, label: `#${i + 1}` })), 0);
    this.timer = 0; this.flick = 0;
    this.views = [
      { label: 'Overview' },
      { label: 'Face on', yaw: 0, pitch: 0.12, dist: 0.85 },
      { label: 'Catwalk', target: new THREE.Vector3(3, 5.2, 0.5), yaw: 0.6, pitch: 0.2, distAbs: 6 },
      { label: 'Back', yaw: Math.PI + 0.4, pitch: 0.1, dist: 1.0 },
    ];
  }

  onSet(id, v) {
    if (id === 'ad') this._show(v);
    if (id === 'face') this.bb.setMode(v);
  }

  _show(i) {
    const t = adTexture(i);
    this.mat.map = t; this.mat.emissiveMap = t; this.mat.needsUpdate = true;
    this.bb.setAdvert(i);
    this.flick = 0.35;
  }

  update(dt) {
    if (this.get('cycle')) {
      this.timer += dt;
      if (this.timer > 2.6) { this.timer = 0; const c = this.control('ad'); c.value = (c.value + 1) % AD_COUNT; this._show(c.value); }
    }
    this.flick = Math.max(0, this.flick - dt);
    const night = this.ctx.lighting === 'night';
    this.bb.setFlood(this.get('lit'));
    this.bb.setNight(night);
    let e = night ? TIMES.night.signs : 0.5;
    if (this.flick > 0) e *= Math.random() < 0.5 ? 0.15 : 1;
    this.mat.emissiveIntensity = e;
    this.bb.update(dt);
  }

  dispose() { this.bb.dispose(); disposeTree(this.object); }
}

// ============================================================ tree
export class TreeExhibit extends Exhibit {
  constructor(ctx, seed = 1) {
    super(ctx);
    const sp = (this.sp = (seed - 1) % 3);
    const S = SPECIES[sp];
    this.info = `${S.name} (${S.desc}): a tapered trunk with a root flare splitting into ${S.n} branches, a crown of intersecting alpha leaf cards with outward (spherical) normals and back-lit translucency, bark fissures and a tree grate in the normal map. Three LODs (3D cards, big cards, a baked camera-facing impostor) cross-fade by distance; wind runs in the vertex shader (trunk, branches, leaves, travelling gusts).`;
    this.object = new THREE.Group();
    this.field = new TreeField([{ x: 0, y: 0, z: 0, s: 1, rot: 0.4, sp, hue: 0, light: 1, grate: true, seed: 0.3 }], { mode: 'shader', fallingLeaves: true });
    this.field.fall.pts.visible = false;
    this.object.add(this.field.group);
    // invisible frame so the catalog frames the whole crown
    const H = S.c[1] + S.R[1] + 0.6, Wd = 2 * Math.max(S.R[0], S.R[2]) + 1;
    const fb = new THREE.Mesh(new THREE.BoxGeometry(Wd, H, Wd), new THREE.MeshBasicMaterial({ visible: false }));
    fb.position.y = H / 2; fb.userData.noShadow = true; fb.userData.isWire = true;
    this.object.add(fb);
    this.toggle('wind', 'Wind sway', true, 'Trunk, branches and leaves sway at their own rates; gusts roll through as a travelling wave.');
    this.slider('strength', 'Wind strength', 0, 4, 0.1, 1);
    this.toggle('falling', 'Falling leaves', false, 'A few leaves drift down from the crown.');
    this.choice('lod', 'Level of detail', [
      { value: 'auto', label: 'Auto' }, { value: 0, label: 'LOD0 · 3D' }, { value: 1, label: 'LOD1 · cards' }, { value: 2, label: 'LOD2 · impostor' },
    ], 0);
    this.field.setLod(0);
    this.action('gust', 'Strong gust', 4, 'A storm gust: the crown leans and the leaves flip to their pale undersides.');
    this.views = [
      { label: 'Overview' },
      { label: 'Canopy', yaw: 0.6, pitch: -0.15, dist: 0.7 },
      { label: 'Trunk', target: new THREE.Vector3(0, 1.2, 0), yaw: 0.9, pitch: 0.2, distAbs: 4.5 },
      { label: 'Back-lit', yaw: Math.PI + 0.5, pitch: -0.05, dist: 0.8 },
    ];
  }

  onSet(id, v) {
    if (id === 'lod') this.field.setLod(v === 'auto' ? null : v);
    if (id === 'falling') this.field.fall.pts.visible = v;
  }

  update(dt) {
    let w = this.get('wind') ? this.get('strength') : 0;
    const g = this.progress('gust');
    if (g !== null) { w = Math.max(w, 3.6 * Math.sin(Math.min(1, g) * Math.PI)); if (g >= 1) this.running.delete('gust'); }
    this.field.wind.value += (w - this.field.wind.value) * clamp(dt * 3, 0, 1);
    this.field.update(null, dt);
  }

  dispose() { this.field.dispose(); disposeTree(this.object); }
}

// ============================================================ track section
export class TrackSectionExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'A 40 m slice of the circuit, built by the same sweep code as the full track. All the realism is in textures and shaders: two-scale aggregate detail, a rubbered racing line with braking-zone tyre marks, patch repairs and crack sealant, chipped paint, optional wet puddles that mirror the sky; sawtooth rumble kerbs with worn paint; barrier segments with joints, bolts, dirt and scuffs; chain-link fence; paving slabs with a granite edge.';
    const T = (this.track = straightTrack(40, 0.012));
    const g = (this.object = new THREE.Group());
    T._buildRoad(g);
    T._buildCurbs(g);
    T._buildBarriers(g);
    T._buildSidewalks(g);
    g.position.y = 0.03;
    this.toggle('wet', 'Wet', false, 'Puddles from a world-space noise mask: near-mirror roughness, flattened normals and screen-space reflections.');
    this.toggle('scrape', 'Wall scrape', false, 'A car grinding along the barrier throws sparks and leaves black rubber and paint-transfer scuffs (a pool of decals, oldest recycled).');
    this.action('impact', 'Barrier impact', 1.6, 'A heavy hit: sparks, concrete dust and chips that bounce and settle.');
    this.action('kerb', 'Kerb strike', 1.2, 'A wheel slams the kerb: a puff of dust and a spray of grit.');
    this.toggle('haze', 'Heat haze', false, 'Shimmer just below the horizon on bright days (quality high and up; in races it follows the time of day).');
    this.views = [
      { label: 'Overview' },
      { label: 'Driver view', target: new THREE.Vector3(0, 1.2, 4), yaw: Math.PI, pitch: 0.06, distAbs: 14 },
      { label: 'Kerb & barrier', target: new THREE.Vector3(-T.wallOffset, 0.6, 0), yaw: -Math.PI / 2 + 0.5, pitch: 0.25, distAbs: 7 },
      { label: 'Asphalt close-up', target: new THREE.Vector3(-2, 0, 2), yaw: 2.6, pitch: 0.55, distAbs: 4 },
      { label: 'Barrier from the track', target: new THREE.Vector3(-T.wallOffset + 0.2, 0.55, 0), yaw: Math.PI / 2 - 0.45, pitch: 0.12, distAbs: 6 },
      { label: 'Top', yaw: 0.0001, pitch: 1.4, dist: 0.9 },
    ];
    this.s = 0;
    this.n = new THREE.Vector3(1, 0, 0);
    this.dir = new THREE.Vector3(0, 0, 1);
    this.paint = new THREE.Color('#1f5fd0');
  }

  update(dt) {
    const T = this.track;
    const fx = this.ctx.effects;
    T.asphalt.uWet.value += ((this.get('wet') ? 1 : 0) - T.asphalt.uWet.value) * Math.min(1, dt * 3);
    if (this.ctx.engine) this.ctx.engine.haze = this.get('haze') ? 1 : 0;
    if (this.get('scrape')) {
      this.s = (this.s + dt * 22) % 36;
      const p = new THREE.Vector3(-(T.wallOffset - 0.05), 0.55, -18 + this.s);
      fx.scrape(p, 25, { normal: this.n, dir: this.dir, color: this.paint }); fx.scrape(p, 25);
      if (this.ctx.audio.ctx && !this.ctx.muted) this.ctx.audio.updatePlayer({ slip: 0, speed: 0, nitro: false, scrape: 14 });
    } else if (this.wasScraping) this.ctx.audio.silencePlayer();
    this.wasScraping = this.get('scrape');
    this.once('impact', 0, () => {
      fx.impact(new THREE.Vector3(-(T.wallOffset - 0.1), 0.7, 2), this.n, 30, { ground: 0.03 });
      if (!this.ctx.muted) this.ctx.audio.crash(30);
    });
    this.once('kerb', 0, () => fx.kerbStrike(new THREE.Vector3(-(T.halfWidth - 0.4), 0.12, 6), 35));
  }

  dispose() {
    if (this.ctx.engine) this.ctx.engine.haze = 0;
    this.ctx.audio.silencePlayer();
    disposeTree(this.object);
  }
}

// ============================================================ grandstand
export class GrandstandExhibit extends Exhibit {
  constructor(ctx) {
    super(ctx);
    this.info = 'Grandstand along the main straight: stepped concrete risers with seat rows and aisles, sponsor boards, safety glass and railings, a steel roof on lattice trusses with lighting rigs and PA speakers. The crowd is instanced camera-facing cards (2 triangles each) from a 16-person atlas, tinted per instance and animated entirely in the vertex shader: sway, head turns, cheering, a Mexican wave and camera flashes at night.';
    const T = straightTrack(50);
    const g = (this.object = new THREE.Group());
    T._buildGrandstand(g, 4, 42);
    this.crowd = T.crowdTexture;
    this.toggle('cheer', 'Crowd cheering', true, 'People stand up and bounce with random phase, arms up, flags waving.');
    this.slider('excite', 'Excitement', 0, 1, 0.05, 0.6);
    this.action('wave', 'Mexican wave', 7, 'A wave travels along the stand, driven by one uniform.');
    this.action('finish', 'Finish line moment', 6, 'Everyone stands up.');
    this.views = [
      { label: 'Overview', yaw: -Math.PI / 2 - 0.65, pitch: 0.22 },
      { label: 'From the track', yaw: -Math.PI / 2, pitch: 0.12, dist: 0.85 },
      { label: 'Close up', target: new THREE.Vector3(18, 3, 0), yaw: -Math.PI / 2 + 0.3, pitch: 0.15, distAbs: 9 },
      { label: 'Under the roof', target: new THREE.Vector3(20, 9.5, 8), yaw: -Math.PI / 2 - 0.2, pitch: -0.25, distAbs: 10 },
    ];
    this.time = 0;
  }

  onTrigger(id) {
    if (id === 'wave') this.crowd.wave();
    if (id === 'finish') this.crowd.standAll(6);
  }

  update(dt) {
    this.time += dt;
    this.crowd.setNight(this.ctx.lighting === 'night');
    animateCrowd(this.crowd, this.time, this.get('cheer') ? this.get('excite') : 0);
  }

  dispose() { this.crowd.dispose(); disposeTree(this.object); }
}

// ============================================================ city building
const BUILD_STYLES = [
  { style: 'glass', w: 24, d: 22, h: 112 },
  { style: 'office', w: 28, d: 20, h: 62 },
  { style: 'brick', w: 22, d: 18, h: 30 },
  { style: 'modern', w: 26, d: 26, h: 78 },
];

export class BuildingExhibit extends Exhibit {
  constructor(ctx, idx = 0) {
    super(ctx);
    const B = BUILD_STYLES[idx];
    this.info = `"${B.style}" city block: four textured walls whose shader fakes a 3D room behind every window (interior mapping against a room atlas: floors, ceilings, back walls, furniture, blinds and curtains), with frames, sills, dirt streaks and ${B.style === 'glass' ? 'glass panels that break up reflections' : 'a storefront band with shops and neon signs'}. Rooms light up through the evening. Parapet, rooftop plant, AC units${B.style === 'brick' ? ', a water tank and a fire escape' : ''}, instanced extractor fans${B.h > 90 ? ' and a flashing aviation beacon' : ''}.`;
    // borrow the city generator from World so the building is exactly as in-game
    const W = Object.create(World.prototype);
    W.rng = mulberry32(42 + idx);
    W.rng2 = mulberry32(7 + idx * 13);
    W.roofData = { pos: [], nor: [], uv: [], idx: [] };
    W.beacons = [];
    W.streetOffset = 0;
    const d = { pos: [], nor: [], uv: [], idx: [], style: B.style };
    W._addBuilding(d, 0, 0, 0, B.w, B.d, B.h, 0);
    this.city = buildCityMeshes(W, [d], [B.style], 100 + idx);
    this.object = new THREE.Group();
    this.object.add(this.city.group);
    this.choice('windows', 'Window lights', [
      { value: 'day', label: 'Day' }, { value: 'sunset', label: 'Sunset' }, { value: 'night', label: 'Night' },
    ], 'sunset');
    this.toggle('flicker', 'Lights switching', false, 'Rooms switch their lights on and off over time (per-room hash in the shader).');
    this.toggle('interior', 'Interior mapping', true, 'Fake 3D rooms behind the windows (off = the flat facade used for the distant skyline).');
    if (B.style !== 'glass') this.toggle('neon', 'Neon flicker', true, 'A few shop signs flicker.');
    if (this.city.fans) this.toggle('fans', 'Extractor fans', true, 'Rooftop fans spin (vertex shader, instanced).');
    if (this.city.beacons) this.toggle('beacon', 'Aviation beacon', true, 'Red obstruction light, about 30 flashes a minute.');
    this.views = [
      { label: 'Overview' },
      { label: 'Street level', yaw: 0.35, pitch: -0.12, dist: 0.65 },
      { label: 'Windows', target: new THREE.Vector3(-B.w * 0.15, Math.min(B.h * 0.4, 16), B.d / 2), yaw: 0.5, pitch: 0.05, distAbs: 11 },
      { label: 'Roof', target: new THREE.Vector3(0, B.h, 0), yaw: 0.8, pitch: 0.55, distAbs: B.w * 1.6 },
    ];
  }

  update() {
    const T = TIMES[this.get('windows')];
    this.city.setTime(T);
    for (const k of ['interior', 'neon', 'fans', 'beacon']) if (this.control(k)) this.city.setOption(k, this.get(k));
    this.city.setOption('switch', this.get('flicker'));
  }

  dispose() { this.city.dispose(); disposeTree(this.object); }
}
