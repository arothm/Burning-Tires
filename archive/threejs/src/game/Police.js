// Night-race police: pursuit units with light bars and sirens. During the race
// they chase the player along the closed circuit; after the finish the streets
// open and the player has to shake them off (stay out of sight until the
// cooldown runs out) to keep the prize. Stopping next to a unit gets you busted.
import * as THREE from 'three';
import { Vehicle } from '../vehicles/Vehicle.js';
import { AIDriver } from '../vehicles/AIDriver.js';
import { carsInTier, performanceIndex } from '../vehicles/specs.js';

export const isNightHour = (h) => h >= 19.5 || h < 5.5;
const UNITS = { E: 2, D: 3, C: 3, B: 4, A: 4 };
export const COOLDOWN = 12; // seconds out of sight to escape
const BUST_TIME = 3; // seconds stopped beside a unit
const SEE_DIST = 170;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;

// the light bar, pursuit equipment and livery live in policeKit.js (API kept here for callers)
export { buildLightBar, setLightBar, updateLightBar, PATTERNS } from './policeKit.js';
import { buildLightBar, updateLightBar, createPursuitFx } from './policeKit.js';

export class Police {
  constructor(race) {
    this.race = race;
    this.app = race.app;
    this.world = race.world;
    this.scene = race.scene;
    this.units = [];
    this.max = UNITS[race.event.tier] || 3;
    // pursuit cars are the quickest car of the event's tier, slightly tuned
    const byPI = carsInTier(race.event.tier).map((c) => ({ c, pi: performanceIndex(c.physics, c.body.wheelRadius) })).sort((a, b) => b.pi - a.pi);
    this.spec = byPI[0].c;
    this.status = 'idle'; // idle | pursuit | cooldown | escaped | busted
    this.cooldown = 0;
    this.bust = 0;
    this.disabled = 0;
    this.spawnTimer = 6;
    this.t = 0;
    this.serial = 0;
    this.lastSeen = null;
    this.nearest = Infinity;
    // coloured wash + pillar spotlight, shared by the whole pursuit and parked on the nearest unit;
    // in the scene from the start so adding units never changes the light count (no recompiles)
    this.fx = createPursuitFx(this.scene);
  }

  get vehicles() { return this.units.map((u) => u.v); }

  // ------------------------------------------------------------ units
  _makeUnit(at) {
    const v = new Vehicle(this.spec, this.world, { name: 'POLICE ' + (++this.serial), color: '#0f1218', rimColor: '#c9ccd1', caliperColor: '#1d4ed8', damageScale: 0.75 });
    v.P = { ...this.spec.physics, torque: this.spec.physics.torque * 1.06, grip: this.spec.physics.grip + 0.04 };
    v.frozen = false;
    v.isPolice = true;
    v.lightsOn = true;
    const bar = this._lightBar(v, this.serial);
    this.scene.add(v.model.root);
    this.race.effects.register(v);
    v.placeWorld(at.x, at.z, at.yaw, at.layer ?? -1);
    const u = {
      v, bar, ai: new AIDriver(v, this.race.track, { skill: 1.05, aggression: 1, place: this.race.place }),
      los: false, losTimer: 0, path: null, pathTimer: 0, seg: 0, stuck: 0, reverse: 0, stuckCount: 0, wreckTimer: 0, phase: Math.random() * 6, pattern: this.serial % 2 ? 0 : 2,
    };
    this.units.push(u);
    return u;
  }

  _lightBar(v, unit) { return buildLightBar(v.model, { kit: true, unit: 10 + unit * 7 }); }

  _removeUnit(u) {
    const v = u.v;
    if (v.engineVoice) v.engineVoice.stop();
    this.race.effects.flames.get(v)?.material?.dispose?.();
    this.race.effects.flames.delete(v);
    this.scene.remove(v.model.root);
    if (this.fxUnit === u) { this.fx.follow(null); this.fxUnit = null; }
    u.bar.dispose();
    v.dispose();
    this.units.splice(this.units.indexOf(u), 1);
  }

  // a street spot out of the player's sight, facing into the city
  _findSpawn(P, minD, maxD) {
    const W = this.world;
    for (let tries = 0; tries < 60; tries++) {
      const i = Math.floor(Math.random() * W.xLines.length), j = Math.floor(Math.random() * W.zLines.length);
      const [nx, nz] = W.nodePos(i, j);
      const d = Math.hypot(nx - P.x, nz - P.z);
      if (d < minD || d > maxD) continue;
      if (d < 280 && W.lineOfSight(nx, nz, P.x, P.z)) continue;
      const nbs = W.neighbors(i, j);
      if (!nbs.length) continue;
      const nb = nbs[Math.floor(Math.random() * nbs.length)];
      const [bx, bz] = W.nodePos(nb[0], nb[1]);
      const l = Math.hypot(bx - nx, bz - nz), ux = (bx - nx) / l, uz = (bz - nz) / l;
      const line = ux !== 0 ? W.zLines[j] : W.xLines[i];
      // drive back toward the intersection, in the right-hand lane
      const hx = -ux, hz = -uz, off = line.w * 0.25;
      const x = nx + ux * 24 - hz * off, z = nz + uz * 24 + hx * off;
      if (W.blockAt(x, z)) continue;
      if (this.race.allCars().some((c) => Math.hypot(c.pos.x - x, c.pos.z - z) < 14)) continue;
      return { x, z, yaw: Math.atan2(hx, hz) };
    }
    return null;
  }

  spawnOnRoute() {
    const r = this.race, p = r.player;
    const s = (p.routeInfo?.s ?? 0) - 150 - Math.random() * 60;
    for (let k = 0; k < 5; k++) {
      const at = r.route.placement(s - k * 12, (Math.random() - 0.5) * 3);
      if (r.allCars().some((c) => Math.hypot(c.pos.x - at.x, c.pos.z - at.z) < 10)) continue;
      const u = this._makeUnit(at);
      r._project(u.v);
      return u;
    }
    return null;
  }

  spawnInCity(minD = 160, maxD = 320) {
    const at = this._findSpawn(this.race.player.pos, minD, maxD);
    return at ? this._makeUnit(at) : null;
  }

  // ------------------------------------------------------------ phases
  startPursuit() {
    if (this.status === 'idle') {
      this.status = 'pursuit';
      this.app.ui.hud.toast('POLICE IN PURSUIT', 'red');
    }
  }

  // the race is over: streets open and the player has to get away
  startEscape() {
    this.status = 'pursuit';
    this.cooldown = 0;
    this.bust = 0;
    const want = Math.min(this.max, this.units.length + 2);
    while (this.units.length < want) if (!this.spawnInCity(110, 260)) break;
    for (const u of this.units) { u.path = null; u.pathTimer = 0; }
  }

  // ------------------------------------------------------------ per frame
  update(dt, phase) {
    const r = this.race, P = r.player;
    this.t += dt;
    if (this.status === 'escaped' || this.status === 'busted') { this._lights(); return; }
    // reinforcements
    this.spawnTimer -= dt;
    if (phase === 'race') {
      const prog = (P.progress || 0) / (r.track.length * r.laps);
      if (prog > 0.15 && this.units.length < this.max - 1 && this.spawnTimer <= 0) {
        if (this.spawnOnRoute()) { this.startPursuit(); this.spawnTimer = 22; }
      }
    } else if (this.status === 'pursuit' && this.units.length < this.max && this.spawnTimer <= 0) {
      if (this.spawnInCity()) this.spawnTimer = 14;
    }
    // drive
    let seen = false, nearest = Infinity, close = false;
    for (const u of [...this.units]) {
      const v = u.v;
      if (v.wrecked) {
        u.wreckTimer += dt;
        v.controls.throttle = 0; v.controls.brake = 1;
        if (u.wreckTimer > 6) this._removeUnit(u);
        continue;
      }
      const d = Math.hypot(P.pos.x - v.pos.x, P.pos.z - v.pos.z);
      const same = Math.abs(v.pos.y - P.pos.y) < 2.5;
      u.losTimer -= dt;
      if (u.losTimer <= 0) { u.losTimer = 0.2 + Math.random() * 0.1; u.los = same && d < 260 && this.world.lineOfSight(v.pos.x, v.pos.z, P.pos.x, P.pos.z); }
      if ((u.los && d < SEE_DIST) || (same && d < 35)) seen = true;
      if (same && d < 9) close = true;
      nearest = Math.min(nearest, d);
      // far behind and out of sight: bring the unit closer during a pursuit
      if (phase === 'escape' && this.status === 'pursuit' && d > 450 && !u.los) {
        const at = this._findSpawn(P.pos, 180, 320);
        if (at) { v.placeWorld(at.x, at.z, at.yaw); u.path = null; }
        continue;
      }
      this._drive(u, dt, phase, d, same);
    }
    this.nearest = nearest;
    // pursuit state
    if (phase === 'escape') {
      if (seen) { this.status = 'pursuit'; this.cooldown = 0; this.lastSeen = { x: P.pos.x, z: P.pos.z }; }
      else {
        if (this.status === 'pursuit') this.app.ui.hud.toast('OUT OF SIGHT · STAY HIDDEN', 'white');
        this.status = 'cooldown';
        this.cooldown += dt;
        if (this.cooldown >= COOLDOWN) this.status = 'escaped';
      }
    } else if (seen) this.lastSeen = { x: P.pos.x, z: P.pos.z };
    // busted: stopped right beside a unit
    if (close && P.speed < 2.5 && this.status !== 'idle') this.bust += dt / BUST_TIME;
    else this.bust = Math.max(0, this.bust - dt / 1.2);
    if (this.bust >= 1) this.status = 'busted';
    this._lights();
  }

  _lights() {
    const on = this.status !== 'escaped';
    for (const u of this.units) {
      const lit = on && !u.v.wrecked;
      updateLightBar(u.bar, this.t + u.phase, {
        on: lit, night: true, pattern: u.pattern, sway: clamp(Math.abs(u.v.speed || 0) / 45, 0, 1),
        spot: lit && u === this.fxUnit, spotYaw: Math.sin(this.t * 0.7 + u.phase) * 0.55,
        siren: lit ? 0.5 + 0.5 * Math.sin(this.t * (u === this.fxUnit && this.nearest < 45 ? 25 : 1.9)) : 0,
      });
    }
  }

  // ------------------------------------------------------------ driving
  _drive(u, dt, phase, d, same) {
    const v = u.v, P = this.race.player;
    const direct = u.los && same && d < (phase === 'race' ? 45 : 120);
    if (!direct && phase === 'race') { u.ai.update(dt, this.race.allCars(), { racing: true }); return; }
    let tx, tz, vmax = 75;
    if (direct) {
      // aim where the player is going; ram when close
      const lead = Math.min(1.1, d / Math.max(12, v.speed));
      tx = P.pos.x + P.vel.x * lead; tz = P.pos.z + P.vel.z * lead;
    } else {
      const goal = this.status === 'cooldown' && this.lastSeen ? this.lastSeen : { x: P.pos.x, z: P.pos.z };
      u.pathTimer -= dt;
      if (!u.path || u.pathTimer <= 0) { u.path = this._plan(v, goal); u.seg = 0; u.pathTimer = 1.2; }
      const tgt = this._follow(u);
      if (!tgt) { tx = goal.x; tz = goal.z; }
      else { tx = tgt.x; tz = tgt.z; vmax = tgt.vmax; }
      // reached the last sighting without finding anyone: search around it
      if (this.status === 'cooldown' && this.lastSeen && Math.hypot(v.pos.x - goal.x, v.pos.z - goal.z) < 30) {
        const a = Math.random() * Math.PI * 2;
        this.lastSeen = { x: goal.x + Math.cos(a) * 250, z: goal.z + Math.sin(a) * 250 };
      }
    }
    this._steer(u, tx, tz, vmax, dt, direct);
  }

  // node path from the intersection ahead of the car to the one nearest the goal
  _plan(v, goal) {
    const W = this.world;
    const f = [Math.sin(v.yaw), Math.cos(v.yaw)];
    let start = W.nearestNode(v.pos.x, v.pos.z);
    const [sx, sz] = W.nodePos(start[0], start[1]);
    if ((sx - v.pos.x) * f[0] + (sz - v.pos.z) * f[1] < -6) {
      // the nearest intersection is behind: start from the next one ahead
      let best = null, bd = -Infinity;
      for (const nb of W.neighbors(start[0], start[1])) {
        const [nx, nz] = W.nodePos(nb[0], nb[1]);
        const l = Math.hypot(nx - sx, nz - sz), dot = ((nx - sx) * f[0] + (nz - sz) * f[1]) / l;
        if (dot > bd) { bd = dot; best = nb; }
      }
      if (best && bd > 0.5) start = best;
    }
    const goalN = W.nearestNode(goal.x, goal.z);
    const path = W.findPath(start, goalN) || [start];
    const pts = [[v.pos.x, v.pos.z], ...path.map((n) => W.nodePos(n[0], n[1])), [goal.x, goal.z]];
    return pts;
  }

  // pure pursuit along the planned polyline, with braking for corners
  _follow(u) {
    const v = u.v, pts = u.path;
    if (!pts || pts.length < 2) return null;
    const px = v.pos.x, pz = v.pos.z;
    let k = u.seg, t = 0;
    for (;;) {
      const a = pts[k], b = pts[k + 1];
      const dx = b[0] - a[0], dz = b[1] - a[1], l2 = dx * dx + dz * dz || 1;
      t = ((px - a[0]) * dx + (pz - a[1]) * dz) / l2;
      if (t > 1 && k < pts.length - 2) { k++; continue; }
      break;
    }
    u.seg = k;
    t = clamp(t, 0, 1);
    let L = 7 + v.speed * 0.25;
    let ax = pts[k][0] + (pts[k + 1][0] - pts[k][0]) * t, az = pts[k][1] + (pts[k + 1][1] - pts[k][1]) * t;
    let j = k, tx = ax, tz = az;
    for (;;) {
      const b = pts[j + 1];
      const l = Math.hypot(b[0] - ax, b[1] - az);
      if (l >= L || j >= pts.length - 2) { const f = l > 0 ? Math.min(1, L / l) : 0; tx = ax + (b[0] - ax) * f; tz = az + (b[1] - az) * f; break; }
      L -= l; ax = b[0]; az = b[1]; j++;
    }
    // corner ahead
    let vmax = 75, dist = Math.hypot(pts[k + 1][0] - px, pts[k + 1][1] - pz);
    for (let c = k + 1; c < pts.length - 1 && dist < 140; c++) {
      const a = pts[c - 1], b = pts[c], n = pts[c + 1];
      const d1 = Math.atan2(b[0] - a[0], b[1] - a[1]), d2 = Math.atan2(n[0] - b[0], n[1] - b[1]);
      let ang = Math.abs(d2 - d1); if (ang > Math.PI) ang = Math.PI * 2 - ang;
      if (ang > 0.4) {
        const vc = 10 + (1 - Math.min(1, ang / 1.6)) * 14;
        vmax = Math.min(vmax, Math.sqrt(vc * vc + 2 * 7.5 * Math.max(0, dist - 8)));
      }
      dist += Math.hypot(n[0] - b[0], n[1] - b[1]);
    }
    return { x: tx, z: tz, vmax };
  }

  _steer(u, tx, tz, vmax, dt, direct) {
    const v = u.v, c = v.controls;
    const sn = Math.sin(v.yaw), cs = Math.cos(v.yaw);
    const dx = tx - v.pos.x, dz = tz - v.pos.z;
    const fwd = dx * sn + dz * cs, left = dx * cs - dz * sn;
    const ang = Math.atan2(left, fwd);
    const speed = v.speed;
    const limit = v.P.steerMax * lerp(1, 0.2, clamp((speed - 4) / 62, 0, 1));
    let steer = clamp(ang / limit, -1, 1) + clamp((v.beta || 0) * 0.9, -0.4, 0.4);
    let target = vmax;
    if (Math.abs(ang) > 1.3) target = Math.min(target, 9);
    else if (Math.abs(ang) > 0.55) target = Math.min(target, 17);
    // stuck: back out
    if (u.reverse > 0) {
      u.reverse -= dt;
      c.throttle = 0; c.brake = 1; c.steer = -Math.sign(steer) || 1; c.handbrake = false; c.nitro = false;
      return;
    }
    if (speed < 1.5 && c.throttle > 0.5) u.stuck += dt; else u.stuck = Math.max(0, u.stuck - dt);
    if (u.stuck > 1.4) {
      u.stuck = 0; u.reverse = 1.2; u.stuckCount++;
      if (u.stuckCount > 3 && !u.los) {
        const at = this._findSpawn(this.race.player.pos, 160, 300);
        if (at) { v.placeWorld(at.x, at.z, at.yaw); u.path = null; u.stuckCount = 0; }
      }
    }
    if (speed > 6) u.stuckCount = 0;
    c.throttle = speed < target - 1 ? 1 : speed < target + 1 ? 0.4 : 0;
    c.brake = speed > target + 2 ? clamp((speed - target) / 6, 0.2, 1) : 0;
    c.steer = clamp(steer, -1, 1);
    c.handbrake = Math.abs(ang) > 1.3 && speed > 9;
    c.nitro = direct && fwd > 25 && Math.abs(ang) < 0.12 && speed > 18 && v.nitro > 0.2;
  }

  // ------------------------------------------------------------ hud / audio
  hud() {
    return { status: this.status, units: this.units.filter((u) => !u.v.wrecked).length, cooldown: this.cooldown / COOLDOWN, bust: this.bust, nearest: this.nearest };
  }

  dots() { return this.units.filter((u) => !u.v.wrecked).map((u) => [u.v.pos.x, u.v.pos.z]); }

  updateSiren(camera) {
    let best = null, bd = Infinity;
    for (const u of this.units) {
      if (u.v.wrecked) continue;
      const d = u.v.pos.distanceTo(camera.position);
      if (d < bd) { bd = d; best = u; }
    }
    // the shared wash lights and spotlight follow the nearest unit within reach
    this.fxUnit = best && bd < 120 && this.status !== 'escaped' ? best : null;
    this.fx.follow(this.fxUnit?.bar || null, 1, true);
    const audio = this.app.audio;
    if (!audio.ctx) return;
    if (!this.siren) this.siren = audio.createSiren();
    if (!this.siren) return;
    const on = best && this.status !== 'escaped';
    const vol = on ? clamp(1.15 - bd / 260, 0, 1) : 0;
    let pan = 0;
    if (best) {
      const right = new THREE.Vector3().setFromMatrixColumn(camera.matrixWorld, 0);
      pan = clamp(best.v.pos.clone().sub(camera.position).normalize().dot(right), -0.8, 0.8);
    }
    this.siren.update(vol, pan, bd < 45);
  }

  silence() { this.siren?.update(0, 0, false); }

  dispose() {
    for (const u of [...this.units]) this._removeUnit(u);
    this.fx.dispose();
    if (this.siren) { this.siren.stop(); this.siren = null; }
  }
}
