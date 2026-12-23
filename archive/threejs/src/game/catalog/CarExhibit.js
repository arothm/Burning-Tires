import * as THREE from 'three';
import { Exhibit } from './Exhibit.js';
import { createCarModel } from '../../vehicles/createCarModel.js';
import { PAINTS, RIMS, CALIPERS } from '../../vehicles/specs.js';
import { DamageModel } from '../../vehicles/Damage.js';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const GLOWS = ['#00e5ff', '#ff00d4', '#39ff14', '#ff3b30', '#ffffff'];

// A full car with every animation the game drives: steering (Ackermann + steering
// wheel), wheel spin, suspension, weight transfer, lights, brake-disc heat, exhaust
// flames, nitro, tyre smoke and the synthesized engine.
export class CarExhibit extends Exhibit {
  constructor(ctx, spec) {
    super(ctx);
    this.spec = spec;
    this.info = `${spec.class}. Built at runtime from a lofted body spline, ${spec.body.spokes} wheels, ${spec.body.spoiler || 'no'} aero.`;
    const F = spec.features || {};
    const rim0 = F.rimDefault || RIMS.Silver, cal0 = F.caliperDefault || '#d01818';
    const m = (this.model = createCarModel(spec, { color: spec.defaultColor, rimColor: rim0, caliperColor: cal0, helmet: '#ff4d1a' }));
    this.object = m.root;
    m.enableHeadlights(0);
    this.R = spec.body.wheelRadius;

    // stand-in "vehicle" so the race effects system can drive flames and smoke
    this.fx = {
      name: `catalog-${spec.id}`, model: m, nitroActive: false, wheelSlip: [0, 0, 0, 0],
      contactWheels: [0, 1, 2, 3].map(() => new THREE.Vector3()), left: new THREE.Vector3(1, 0, 0),
      B: spec.body, speed: 0, vel: new THREE.Vector3(), surfaceGrip: 1,
    };
    ctx.effects.register(this.fx);

    this.state = { steer: 0, wheelRot: [0, 0, 0, 0], susp: [0, 0, 0, 0], pitch: 0, roll: 0, heave: 0, brake: 0, reverse: false, discHeat: 0, lightsOn: false };
    this.rpm = spec.physics.idle;
    this.pitch = 0; this.roll = 0; this.pitchVel = 0; this.rollVel = 0;
    this.heat = 0; this.road = 0; this.groundSpeed = 0;
    this.lightsApplied = -1;

    this.toggle('demo', 'Auto-play all animations', false, 'Cycles through every animation of this car.');
    this.toggle('idle', 'Engine idle', true, 'Engine runs at idle: firing pulses shake the body and the engine note plays.');
    this.toggle('steer', 'Steering', false, 'Ackermann geometry: the inner front wheel turns more than the outer. The steering wheel turns with it.');
    this.toggle('drive', 'Driving (wheels rolling)', false, 'Wheels roll at the chosen road speed while the studio floor scrolls underneath.');
    this.toggle('susp', 'Suspension over bumps', false, 'Each corner travels on its own; the body heaves, pitches and rolls on the springs.');
    this.toggle('lights', 'Headlights', false, 'Low beams plus two real spotlights that light the floor.');
    this.toggle('reverse', 'Reverse lights', false, 'White reverse lamps in the tail clusters.');
    this.toggle('nitro', 'Nitro', false, 'Blue exhaust flames and a slight squat as the nitro fires.');
    this.toggle('burnout', 'Burnout', false, 'Rear wheels spin up on the limiter, pouring tyre smoke.');
    this.toggle('glow', 'Underglow', false, 'Neon light under the car, cycling through colours.');
    this.toggle('sound', 'Engine sound', true);
    this.action('rev', 'Rev the engine', 2.4, 'Throttle blip to the limiter: engine torque rolls the body, then backfires on lift-off.');
    this.action('launch', 'Launch (acceleration squat)', 1.8, 'Weight moves to the rear: the nose lifts and the rear squats.');
    this.action('brake', 'Hard braking', 2.6, 'Nose dives, brake lights flare and the drilled discs glow from the heat.');
    this.action('corner', 'Cornering (body roll)', 3.6, 'Left then right turn: steering plus body roll from lateral grip.');
    this.action('backfire', 'Exhaust backfire', 0.6, 'Unburnt fuel ignites in the exhaust: a flame pop and a bang.');
    this.slider('speed', 'Road speed', 10, 300, 5, 90, 'km/h');
    this.slider('heat', 'Brake disc heat', 0, 1, 0.05, 0);
    this.swatch('paint', 'Paint', PAINTS, spec.defaultColor);
    this.swatch('rims', 'Rims', [...new Set([rim0, ...Object.values(RIMS)])], rim0);
    this.swatch('caliper', 'Brake calipers', [...new Set([cal0, ...CALIPERS])], cal0);
    this.choice('finish', 'Paint finish', [{ value: 'metallic', label: 'Metallic' }, { value: 'solid', label: 'Solid' }, { value: 'pearl', label: 'Pearl' }, { value: 'matte', label: 'Matte' }], 'metallic');
    if (!m.isHero) this.info += ' Three LODs (≤38k / ≤10k / ≤2.5k tris) switch by camera distance with hysteresis; shut lines, recesses and lettering are a body-space detail map.';
    else this.info += ' LOD0 keeps the cabin and engine bay detail hidden until the camera is close or a door / the bonnet opens; LOD1 (≤12k) and LOD2 (≤2.5k) take over for distant and AI cars.';
    this.choice('lod', 'LOD', [{ value: 'auto', label: 'Auto' }, { value: 0, label: 'LOD 0' }, { value: 1, label: 'LOD 1' }, { value: 2, label: 'LOD 2' }], 'auto');
    if (!m.isHero) this.choice('indicator', 'Indicators', [{ value: 0, label: 'Off' }, { value: -1, label: 'Left' }, { value: 1, label: 'Right' }, { value: 2, label: 'Hazard' }], 0);
    this.slider('grime', 'Road grime', 0, 1, 0.05, 0);
    this.slider('wear', 'Scratches (damage)', 0, 1, 0.05, 0);
    if (m.isHero) this._heroControls();
    if (m.isIdentity) this._idControls();

    const on = (id) => () => this.set(id, true);
    const off = (id) => () => this.set(id, false);
    const act = (id) => () => this.trigger(id);
    this.demoSteps = [
      { dur: 4, start: on('steer'), stop: off('steer') },
      { dur: 4.5, start: () => { this.set('speed', 120); this.set('drive', true); }, stop: off('drive') },
      { dur: 5, start: () => { this.set('drive', true); this.set('susp', true); }, stop: () => { this.set('susp', false); this.set('drive', false); } },
      { dur: 2.2, start: act('launch') },
      { dur: 3.0, start: () => { this.set('drive', true); this.trigger('brake'); }, stop: off('drive') },
      { dur: 4.0, start: act('corner') },
      { dur: 2.8, start: act('rev') },
      { dur: 1.4, start: act('backfire') },
      { dur: 3.5, start: () => { this.set('lights', true); this.set('reverse', true); }, stop: () => { this.set('lights', false); this.set('reverse', false); } },
      { dur: 3.5, start: on('nitro'), stop: off('nitro') },
      { dur: 4.5, start: on('burnout'), stop: off('burnout') },
      { dur: 4, start: on('glow'), stop: off('glow') },
    ];
    if (m.isHero) {
      this.demoSteps.push(
        { dur: 7, start: act('coldstart') },
        { dur: 3.0, start: act('abs') },
        { dur: 6, start: () => { this.set('wet', true); this.set('wipers', true); }, stop: () => { this.set('wipers', false); this.set('wet', false); } },
        { dur: 4, start: () => this.set('grime', 0.8), stop: () => this.set('grime', 0) },
      );
    }
    if (!m.isHero) {
      this.demoSteps.push(
        { dur: 3.2, start: () => this.set('indicator', 2), stop: () => this.set('indicator', 0) },
        { dur: 4, start: () => { this.set('finish', 'pearl'); this.set('grime', 0.8); }, stop: () => { this.set('finish', 'metallic'); this.set('grime', 0); } },
        { dur: 3, start: () => this.set('wear', 1), stop: () => this.set('wear', 0) },
      );
    }
    if (m.isHero) {
      this.demoSteps.push(
        { dur: 3.2, start: on('doorL'), stop: off('doorL') },
        { dur: 3.6, start: on('hood'), stop: off('hood') },
        { dur: 3.4, start: on('hatch'), stop: off('hatch') },
        { dur: 2.4, start: on('mirrors'), stop: off('mirrors') },
        { dur: 3.5, start: () => { this.set('wipers', true); this.set('hazard', true); }, stop: () => { this.set('wipers', false); this.set('hazard', false); } },
        { dur: 3.2, start: act('crashF') },
        { dur: 3.2, start: act('crashS') },
        { dur: 3.2, start: act('crashR') },
        { dur: 1.5, start: act('repair') },
      );
    }

    // camera presets (car faces +Z, driver sits on +X)
    m.root.updateMatrixWorld(true);
    const sw = new THREE.Vector3(); m.steeringWheel.getWorldPosition(sw);
    const fw = m.wheels[0].group.position.clone();
    const ex = m.exhaustPoints[0].clone();
    this.views = [
      { label: 'Overview' },
      { label: 'Front', yaw: 0, pitch: 0.08, dist: 0.95 },
      { label: 'Side', yaw: Math.PI / 2, pitch: 0.05, dist: 1.0 },
      { label: 'Rear', yaw: Math.PI, pitch: 0.12, dist: 0.95 },
      { label: 'Top', yaw: 0.0001, pitch: 1.45, dist: 1.1 },
      { label: 'Front wheel', target: fw, yaw: Math.PI / 2 + 0.35, pitch: 0.12, distAbs: 1.7 },
      // top-exit exhausts (pointing up) are seen from above and behind
      m.exhaustDirs?.[0]?.y > 0.5 ? { label: 'Exhaust', target: ex, yaw: Math.PI - 0.5, pitch: 0.62, distAbs: 1.7 } : { label: 'Exhaust', target: ex, yaw: Math.PI - 0.5, pitch: 0.2, distAbs: 1.9 },
      { label: 'Cockpit', target: sw, yaw: Math.PI + 0.75, pitch: 0.28, distAbs: 0.95 },
    ];
    if (m.isIdentity) this.views.push(...m.extraViews());
    if (m.isHero) {
      const L = spec.body.length;
      this.views.push(
        { label: 'Engine bay', target: new THREE.Vector3(0, 0.75, m.zF), yaw: 0.35, pitch: 0.75, distAbs: 1.9, open: ['hood'] },
        { label: 'Dashboard', target: new THREE.Vector3(0.2, 0.9, 0.3), yaw: Math.PI + 0.12, pitch: 0.12, distAbs: 0.75, open: ['doorL'] },
        { label: 'Driver (door open)', target: new THREE.Vector3(0.35, 0.75, 0.05), yaw: Math.PI / 2 + 0.25, pitch: 0.1, distAbs: 2.0, open: ['doorL'] },
        { label: 'Boot', target: new THREE.Vector3(0, 0.75, -L / 2 + 0.3), yaw: Math.PI, pitch: 0.4, distAbs: 1.8, open: ['hatch'] },
        { label: 'Underbody', target: new THREE.Vector3(0, 0.25, 0), yaw: 0.6, pitch: -0.05, distAbs: 3.2 },
      );
    }
  }

  // identity cars: their own animations / options (declared by the model)
  _idControls() {
    const m = this.model;
    for (const c of m.idControls()) {
      const { def, ...rest } = c;
      this._add({ ...rest, value: def, duration: c.dur });
      if (c.kind === 'action') this.demoSteps?.push({ dur: c.dur + 0.4, start: () => this.trigger(c.id) });
      else if (c.kind === 'toggle') this.demoSteps?.push({ dur: 3.5, start: () => this.set(c.id, true), stop: () => this.set(c.id, false) });
    }
  }

  // the hero car's working parts and damage demo
  _heroControls() {
    this.damage = new DamageModel(this.model);
    this.hp = 1;
    this.toggle('doorL', "Driver's door", false, 'Front-hinged door on a spring/damper hinge: thick painted skin, rubber seals, glass, mirror and door card move together. The interior light comes on.');
    this.toggle('doorR', 'Passenger door', false, 'Opens on its own hinge, revealing the sill, seat belts and cabin.');
    this.toggle('hood', 'Bonnet', false, 'Rear-hinged bonnet with the prop rod: transverse 1.6 four, intake, radiator and fan, battery and fluid reservoirs.');
    this.toggle('hatch', 'Tailgate', false, 'Roof-hinged tailgate carries the rear glass, spoiler with third brake light, tail lamps, rear wiper and plate.');
    this.toggle('fuel', 'Fuel flap', false, 'Hinged flap over the filler cap on the left rear quarter.');
    this.toggle('mirrors', 'Fold mirrors', false, 'Mirror heads fold back against the windows.');
    this.toggle('wipers', 'Wipers', false, 'Both front wipers sweep the windscreen; the rear wiper sweeps the tailgate glass.');
    this.toggle('hazard', 'Hazard lights', false, 'All indicators, the mirror repeaters and the dash hazard switch blink together.');
    this.toggle('dome', 'Interior light', false);
    this.action('crashF', 'Front crash', 2.6, 'Three frontal hits: lenses crack, the bonnet unlatches and flutters, the bumper hangs then tears off, the windscreen cracks and the airbags fire.');
    this.action('crashS', 'Side crash', 2.6, 'Hits on the driver side: the mirror snaps off, the door glass cracks then shatters and the door springs ajar.');
    this.action('crashR', 'Rear crash', 2.6, 'Rear hits: tail lamps break, the tailgate unlatches and the bumper comes loose.');
    this.action('repair', 'Repair', 1.2, 'Panels are beaten out, glass and parts refitted.');
    this.action('coldstart', 'Cold start', 7, 'Starter crank shakes the car, the engine catches with a puff of white condensation, then a high idle settles. At night a light steam trail keeps drifting from the tips.');
    this.action('abs', 'ABS stop', 2.8, 'Hard stop from speed: the ABS pulses through the brake pedal and steering wheel and the front tyres chirp short bursts of smoke.');
    this.toggle('wet', 'Wet glass', false, 'Rain droplets on the windscreen; the wipers clear their arcs and the drops build back up behind them.');
    this.choice('detail', 'Cabin / bay detail', [{ value: 'auto', label: 'Auto' }, { value: 'on', label: 'Always' }], 'auto');
  }

  _hit(x, y, z, s) {
    this.damage.dent(x, y, z, s);
    this.hp = Math.max(0.05, this.hp - s * 0.012);
    this.damage.setHealth(this.hp);
    this.pitchVel += (z > 0 ? 1 : z < 0 ? -1 : 0) * s * 0.025;
    this.rollVel += (x > 0.5 ? -1 : x < -0.5 ? 1 : 0) * s * 0.02;
    if (this.get('sound')) this.ctx.audio.crash?.(s);
    this.ctx.effects.impact(new THREE.Vector3(x, y, z).applyMatrix4(this.model.body.matrixWorld), new THREE.Vector3(0, 1, 0), s);
  }

  onSet(id, v) {
    const m = this.model;
    if (m.isIdentity && m.idSet(id, v)) return;
    if (m.isHero) {
      if (id === 'mirrors') { m.setOpen('mirrorL', v ? 1 : 0); m.setOpen('mirrorR', v ? 1 : 0); return; }
      if (['doorL', 'doorR', 'hood', 'hatch', 'fuel', 'wipers', 'hazard', 'dome'].includes(id)) { m.setOpen(id, v ? 1 : 0); return; }
      if (id === 'wet') { m.setWet(v); return; }
      if (id === 'detail') { m.detailMode = v; this.ctx.refreshStats?.(); return; }
    }
    if (id === 'finish') {
      m.setFinish(v);
      if (this.damage) Object.assign(this.damage.paint0, { roughness: m.paint.roughness, clearcoat: m.paint.clearcoat });
      return;
    }
    if (id === 'lod') { m.setLodMode(v); this.ctx.refreshStats?.(); return; }
    if (id === 'grime') { m.setGrime(v); return; }
    if (id === 'paint') m.setPaint(v);
    else if (id === 'rims') m.setRims(v);
    else if (id === 'caliper') m.setCaliper(v);
    else if (id === 'glow') m.setUnderglow(v ? GLOWS[0] : null);
    else if (id === 'nitro' && v) this.ctx.audio.nitroStart();
    else if (id === 'sound' && !v) this._mute();
  }

  onTrigger(id) {
    if (id === 'backfire') this._backfire(0.8);
    if (id === 'coldstart') { this.model.coldStart?.(); this.rpm = 0; }
    if (this.model.isIdentity) this.model.idTrigger(id);
    if (id === 'repair' && this.damage) { this.damage.repair(); this.hp = 1; }
  }

  // view presets may open parts (bonnet for the engine bay...)
  onView(v) {
    if (this.model.isIdentity && this.control('doors')) this.set('doors', !!v?.idOpen);
    if (!this.model.isHero) return;
    for (const k of ['doorL', 'hood', 'hatch']) this.set(k, !!v?.open?.includes(k));
  }

  _backfire(vol) {
    this.ctx.effects.backfire(this.fx);
    if (this.get('sound')) this.ctx.audio.backfire(vol);
  }

  _mute() {
    if (this.voice) { this.voice.stop(); this.voice = null; }
    this.ctx.audio.silencePlayer();
  }

  update(dt) {
    const P = this.spec.physics, B = this.spec.body, R = this.R, st = this.state;
    const burnout = this.get('burnout'), nitro = this.get('nitro'), drive = this.get('drive');

    // ---- engine rpm / throttle
    let rpmT = this.get('idle') || burnout || drive || this.running.has('rev') ? P.idle : 0;
    let thr = 0, limiter = false;
    if (drive) { rpmT = Math.max(rpmT, P.idle + (this.get('speed') / 300) * (P.redline - P.idle) * 0.8); thr = 0.35; }
    const rev = this.progress('rev');
    if (rev !== null) {
      const tt = rev * 2.4;
      if (tt < 0.45) { rpmT = P.redline * 0.95; thr = 1; }
      else if (tt < 0.95) { rpmT = P.redline; thr = 1; limiter = true; }
      else { thr = 0; }
      this.once('rev', 0.97, () => { this._backfire(0.7); if (P.cylinders <= 6 || this.spec.id === 'spectre') this.ctx.audio.blowOff(); });
      this.once('rev', 1.25, () => this._backfire(0.5));
    }
    if (burnout) { rpmT = P.redline * 0.88; thr = 1; limiter = Math.random() < 0.35; }
    const launch = this.progress('launch');
    if (launch !== null && launch < 0.6) { rpmT = P.redline * 0.8; thr = 1; }
    const cold = this.progress('coldstart');
    let crank = false;
    if (cold !== null) {
      const tt = cold * 7;
      if (tt < 0.9) crank = true;
      else rpmT = P.idle + (Math.max(1700, P.idle * 1.9) - P.idle) * Math.exp(-(tt - 0.9) / 1.7);
    }
    const rate = rpmT > this.rpm ? 7 : 2.6;
    this.rpm += (rpmT - this.rpm) * clamp(dt * rate, 0, 1);
    if (crank) this.rpm = 230 + Math.sin(this.t * 40) * 40;
    if (limiter) this.rpm = P.redline * (0.93 + Math.random() * 0.06);

    // ---- steering
    let steerT = this.get('steer') ? Math.sin(this.t * 0.9) * P.steerMax * 0.95 : 0;
    let latT = 0;
    const corner = this.progress('corner');
    if (corner !== null) {
      const s = Math.sin(corner * Math.PI * 2) * Math.min(1, Math.sin(corner * Math.PI) * 3);
      steerT = s * 0.2;
      latT = s * 9.5;
    }
    st.steer += clamp(steerT - st.steer, -2.4 * dt, 2.4 * dt);

    // ---- road speed, braking, launch
    let v = drive ? this.get('speed') / 3.6 : 0;
    let longT = 0, brakeAmt = 0;
    const brake = this.progress('brake');
    if (brake !== null) {
      if (brake < 0.6) { brakeAmt = 1; longT = -12; v *= 1 - brake / 0.6; this.heat = Math.min(1, this.heat + dt * 0.75); }
      else v *= (brake - 0.6) / 0.4;
    }
    const absP = this.progress('abs');
    if (absP !== null) {
      v = Math.max(v, 100 / 3.6);
      if (absP < 0.75) { brakeAmt = 1; longT = -11; v *= 1 - absP / 0.75; this.heat = Math.min(1, this.heat + dt * 0.5); } else v = 0;
    }
    let rearSpin = 0;
    const IF = this.spec.features || {};
    const lag = IF.turboLag || 0;
    if (launch !== null && launch < 0.6) { longT = 9 * clamp((launch * 1.8 - lag) / 0.15, 0, 1); rearSpin = 6; }
    if (burnout) rearSpin = 55;
    if (corner !== null) v = Math.max(v, 22);
    this.groundSpeed = v;
    const rot = (v / R) * dt;
    // drive layout: which axle spins (line-lock holds the fronts in the model)
    const dl = IF.drive || 'rwd';
    const fs = dl === 'rwd' ? 0 : dl === 'awd' ? 0.9 : 1, rs = dl === 'fwd' ? 0 : 1;
    st.wheelRot[0] += rot + (rearSpin * fs / R) * dt; st.wheelRot[1] += rot + (rearSpin * fs / R) * dt;
    st.wheelRot[2] += rot + (rearSpin * rs / R) * dt; st.wheelRot[3] += rot + (rearSpin * rs / R) * dt;

    // ---- suspension over a bumpy road
    let sHeave = 0, sPitch = 0, sRoll = 0;
    const susp = this.get('susp');
    this.road += Math.max(v, 9) * dt;
    const m = this.model;
    for (let i = 0; i < 4; i++) {
      let target = 0;
      if (susp) {
        const w = m.wheels[i];
        const x = this.road - w.z * 1.0 + (w.side > 0 ? 0 : 1.7);
        target = 0.028 * Math.sin(x * 0.9) + 0.016 * Math.sin(x * 2.3 + w.side) + 0.008 * Math.sin(x * 6.1 + i);
      }
      st.susp[i] += (target - st.susp[i]) * clamp(dt * 18, 0, 1);
    }
    if (susp) {
      const f = (st.susp[0] + st.susp[1]) / 2, r = (st.susp[2] + st.susp[3]) / 2;
      const l = (st.susp[0] + st.susp[2]) / 2, rt = (st.susp[1] + st.susp[3]) / 2;
      sHeave = (f + r) * 0.3;
      sPitch = -(f - r) / B.wheelbase * 0.6;
      sRoll = (l - rt) / B.track * 0.6;
    }

    // ---- body springs (same constants as the race physics)
    // per-car ride character (soft old saloons roll more, stiff race cars less)
    const ride = m.ride || {};
    const engineRoll = thr > 0 ? ((this.rpm - P.idle) / P.redline) * 0.012 * (ride.torque ?? 1) : 0;
    const tp = clamp(-longT * 0.0075 * (ride.pitch ?? 1), -0.09, 0.09) + (nitro ? -0.012 : 0) + (burnout ? -0.018 : 0);
    const tr = clamp(latT * 0.0075 * (ride.roll ?? 1), -0.1, 0.1) + engineRoll;
    const k = 160 * (ride.k ?? 1), c = 16 * (ride.c ?? 1);
    this.pitchVel += (k * (tp - this.pitch) - c * this.pitchVel) * dt;
    this.rollVel += (k * 0.9 * (tr - this.roll) - c * 0.9 * this.rollVel) * dt;
    this.pitch += this.pitchVel * dt;
    this.roll += this.rollVel * dt;
    let shake = 0;
    if (this.rpm > 1) shake = (Math.random() - 0.5) * 0.0025 * (this.rpm / P.idle) * (burnout ? 2 : 1) * (v > 1 ? 0.3 : 1);

    // ---- brake-disc heat
    this.heat = Math.max(0, this.heat - this.heat * 0.18 * dt);

    st.pitch = this.pitch + sPitch;
    st.roll = this.roll + sRoll + shake;
    st.heave = sHeave + (burnout ? (Math.random() - 0.5) * 0.004 : 0);
    st.brake = brakeAmt;
    st.reverse = this.get('reverse');
    st.discHeat = Math.max(this.heat, this.get('heat'));
    st.lightsOn = this.get('lights');
    if (m.isHero) {
      const L = B.length;
      this.once('crashF', 0.15, () => this._hit(0.35, 0.55, L / 2, 18));
      this.once('crashF', 0.9, () => this._hit(-0.3, 0.6, L / 2 - 0.05, 20));
      this.once('crashF', 1.7, () => this._hit(0.1, 0.62, L / 2, 25));
      this.once('crashS', 0.15, () => this._hit(0.88, 0.85, 0.62, 11));
      this.once('crashS', 0.9, () => this._hit(0.88, 0.7, 0.2, 9));
      this.once('crashS', 1.7, () => this._hit(0.88, 0.8, 0.05, 14));
      this.once('crashR', 0.15, () => this._hit(-0.3, 0.6, -L / 2, 14));
      this.once('crashR', 0.9, () => this._hit(0.35, 0.55, -L / 2, 16));
      this.once('crashR', 1.7, () => this._hit(0, 0.62, -L / 2, 12));
      Object.assign(st, {
        dt, speed: v, rpm: this.rpm, gear: v > 0.5 ? clamp(Math.ceil(v / 9), 1, 6) : 1, throttle: thr, brakePedal: brakeAmt,
        handbrake: !drive && !burnout && absP === null, longAcc: longT, latAcc: latT,
        abs: absP !== null && absP < 0.75 && v > 1.5, night: this.ctx.lighting === 'night', health: 1 - (this.get('wear') || 0),
      });
    }
    if (!m.isHero) {
      const ind = this.get('indicator') || 0;
      Object.assign(st, {
        dt, speed: v, rpm: this.rpm, throttle: thr, indicator: ind === 2 ? 0 : ind, hazard: ind === 2, health: 1 - (this.get('wear') || 0),
        longAcc: longT, latAcc: latT, brakePedal: brakeAmt, burnout, night: this.ctx.lighting === 'night',
        launchT: launch !== null ? launch * 1.8 : -1, launchHold: launch !== null && launch * 1.8 < lag + 0.05,
      });
    }
    m.apply(st);
    if (m.lodApplied !== this.lodSeen) { this.lodSeen = m.lodApplied; this.ctx.refreshStats?.(); }

    const night = this.ctx.lighting === 'night';
    const hl = st.lightsOn ? (night ? 160 : 70) : 0;
    if (hl !== this.lightsApplied) { m.enableHeadlights(hl); this.lightsApplied = hl; }
    if (this.get('glow') && m.glow) m.glow.material.color.setHSL((this.t * 0.12) % 1, 1, 0.55);

    // ---- effects stand-in (flames + smoke from the race FX system)
    const fx = this.fx;
    fx.nitroActive = nitro;
    for (let i = 0; i < 4; i++) {
      m.wheels[i].group.getWorldPosition(fx.contactWheels[i]);
      fx.contactWheels[i].y -= R;
      fx.wheelSlip[i] = burnout && (i >= 2 ? rs : fs) > 0 ? 0.95 : 0;
    }
    fx.speed = burnout ? 3 : v;
    fx.vel.set(0, 0, burnout ? -3 : 0);

    // ---- audio
    const audio = this.ctx.audio;
    if (this.get('sound') && audio.ctx && !this.ctx.muted) {
      if (!this.voice) this.voice = audio.createEngine(P);
      this.voice?.update(Math.max(this.rpm, 1), thr, this.rpm > 1 ? 0.42 : 0, 0, limiter);
      const chirp = st.abs && Math.sin(this.t * Math.PI * 2 * 7) > 0.2 ? 0.55 : 0;
      audio.updatePlayer({ slip: burnout ? 0.9 : chirp, speed: v * 0.5, nitro, scrape: 0 });
    } else if (this.voice) this._mute();
  }

  dispose() {
    this._mute();
    const fl = this.ctx.effects.flames.get(this.fx);
    if (fl) fl.material.dispose();
    this.ctx.effects.flames.delete(this.fx);
    this.model.dispose();
  }
}
