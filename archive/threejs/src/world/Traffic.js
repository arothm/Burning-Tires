// Light city traffic: instanced low-poly cars that follow lanes on the street
// grid, turn at intersections, keep their distance and react to the player.
import * as THREE from 'three';

// bodies, atlases, lights and the instanced renderer live in trafficCar.js
export { VARIANTS, STYLES, COLORS, WHEEL_R, LIGHT, TrafficCars, trafficGeometry } from './trafficCar.js';
import { VARIANTS, COLORS, WHEEL_R, LIGHT, TAXI_COLOR, TrafficCars } from './trafficCar.js';

const MAX_PER_VARIANT = 24;

export class Traffic {
  constructor(world, count = 34) {
    this.world = world;
    this.count = count;
    this.agents = [];
    this.enabled = true;
    this.hits = [];
    this.meshes = {};
    this.cars = new TrafficCars(MAX_PER_VARIANT);
    this.group = this.cars.group;
    for (const [name, V] of Object.entries(VARIANTS)) this.meshes[name] = { V };
    this._m = new THREE.Matrix4(); this._q = new THREE.Quaternion(); this._p = new THREE.Vector3(); this._s = new THREE.Vector3(1, 1, 1);
    this._w = new THREE.Matrix4(); this._c = new THREE.Color();
    this._up = new THREE.Vector3(0, 1, 0);
    this._ry = new THREE.Matrix4().makeRotationY(Math.PI);
    this._e = new THREE.Euler();
  }

  // ------------------------------------------------------------ road graph helpers
  _lineList(axis) { return axis === 'z' ? this.world.xLines : this.world.zLines; }   // roads running along z sit on x lines
  _crossList(axis) { return axis === 'z' ? this.world.zLines : this.world.xLines; }
  _laneOff(line) { return line.w * 0.25 - 0.4; }

  _heading(a) { return a.axis === 'z' ? [0, a.dir] : [a.dir, 0]; }

  _spawn(a, near) {
    const w = this.world;
    for (let tries = 0; tries < 40; tries++) {
      const axis = Math.random() < 0.5 ? 'x' : 'z';
      const lines = this._lineList(axis), cross = this._crossList(axis);
      const li = Math.floor(Math.random() * lines.length);
      const s = cross[0].c + Math.random() * (cross[cross.length - 1].c - cross[0].c);
      const line = lines[li];
      if (!w.roadOpen(axis, li, w.segIndex(axis, s))) continue; // no road there (river)
      const dir = Math.random() < 0.5 ? 1 : -1;
      const x = axis === 'z' ? line.c : s, z = axis === 'z' ? s : line.c;
      const d = Math.hypot(x - near.x, z - near.z);
      if (d < (near.min ?? 70) || d > near.max) continue;
      // keep clear of other cars
      if (this.agents.some((o) => o !== a && o.active && Math.hypot(o.x - x, o.z - z) < 14)) continue;
      Object.assign(a, {
        active: true, axis, line: li, dir, s, turn: null, speed: 6 + Math.random() * 4,
        cruise: (8.5 + Math.random() * 5) * (line.avenue || line.perim ? 1.25 : 1),
        knockX: 0, knockZ: 0, kvx: 0, kvz: 0, stun: 0, spin: 0, wheelRot: 0,
      });
      this._place(a);
      a.yaw = a.axis === 'z' ? (dir > 0 ? 0 : Math.PI) : (dir > 0 ? Math.PI / 2 : -Math.PI / 2);
      return true;
    }
    a.active = false;
    return false;
  }

  _place(a) {
    if (a.turn) {
      const T = a.turn, t = T.t, u = 1 - t;
      a.x = u * u * T.E[0] + 2 * u * t * T.K[0] + t * t * T.X[0];
      a.z = u * u * T.E[1] + 2 * u * t * T.K[1] + t * t * T.X[1];
      const dx = 2 * u * (T.K[0] - T.E[0]) + 2 * t * (T.X[0] - T.K[0]);
      const dz = 2 * u * (T.K[1] - T.E[1]) + 2 * t * (T.X[1] - T.K[1]);
      a.yaw = Math.atan2(dx, dz);
      return;
    }
    const line = this._lineList(a.axis)[a.line];
    const [hx, hz] = this._heading(a);
    const off = this._laneOff(line);
    // right-hand traffic: the lane sits on the heading's right, r = (-hz, hx)
    if (a.axis === 'z') { a.x = line.c - hz * off; a.z = a.s; }
    else { a.x = a.s; a.z = line.c + hx * off; }
    a.yaw = Math.atan2(hx, hz);
  }

  // next intersection index ahead of the agent along its road (or -1)
  _nextCross(a) {
    const cross = this._crossList(a.axis);
    if (a.dir > 0) { for (let j = 0; j < cross.length; j++) if (cross[j].c > a.s + 0.01) return j; }
    else { for (let j = cross.length - 1; j >= 0; j--) if (cross[j].c < a.s - 0.01) return j; }
    return -1;
  }

  _startTurn(a, j, kind) {
    const lines = this._lineList(a.axis), cross = this._crossList(a.axis);
    const line = lines[a.line], cl = cross[j];
    const [hx, hz] = this._heading(a);
    // right of heading in world space (right-hand traffic side)
    const rx = a.axis === 'z' ? -hz : 0, rz = a.axis === 'z' ? 0 : hx;
    const Ix = a.axis === 'z' ? line.c : cl.c, Iz = a.axis === 'z' ? cl.c : line.c;
    const oIn = this._laneOff(line), oOut = this._laneOff(cl);
    const nAxis = a.axis === 'z' ? 'x' : 'z';
    // new heading
    let nhx, nhz;
    if (kind === 'right') { nhx = rx; nhz = rz; } else { nhx = -rx; nhz = -rz; }
    const nrx = nAxis === 'z' ? -nhz : 0, nrz = nAxis === 'z' ? 0 : nhx;
    // entry lane line: I + r*oIn + t*h ; exit lane line: I + nr*oOut + u*nh
    // their intersection K (axis aligned so solve directly)
    const Kx = a.axis === 'z' ? Ix + rx * oIn : Ix + nrx * oOut;
    const Kz = a.axis === 'z' ? Iz + nrz * oOut : Iz + rz * oIn;
    const rad = kind === 'right' ? 5.5 : 9;
    const E = [Kx - hx * rad, Kz - hz * rad], X = [Kx + nhx * rad, Kz + nhz * rad];
    a.turn = { E, K: [Kx, Kz], X, t: 0, len: rad * 1.6, nAxis, nLine: j, nDir: (nAxis === 'z' ? nhz : nhx) > 0 ? 1 : -1, exitS: nAxis === 'z' ? X[1] : X[0] };
  }

  // along-road coordinate where a turn's arc starts
  _turnEntry(a, j, kind) {
    const cl = this._crossList(a.axis)[j];
    const rad = kind === 'right' ? 5.5 : 9;
    const kAlong = kind === 'right' ? -this._laneOff(cl) : this._laneOff(cl);
    return cl.c + a.dir * (kAlong - rad);
  }

  _decide(a) {
    // called when approaching an intersection: choose straight / left / right
    const j = this._nextCross(a);
    if (j < 0) return;
    const cross = this._crossList(a.axis), lines = this._lineList(a.axis);
    const cl = cross[j];
    const dist = Math.abs(cl.c - a.s);
    a.decided = j;
    const W = this.world;
    const canStraight = (a.dir > 0 ? j < cross.length - 1 : j > 0) && W.roadOpen(a.axis, a.line, a.dir > 0 ? j : j - 1);
    const opts = [];
    if (canStraight) opts.push('straight', 'straight', 'straight');
    // after turning, the new road must continue in that direction
    const [hx, hz] = this._heading(a);
    const rx = a.axis === 'z' ? -hz : 0, rz = a.axis === 'z' ? 0 : hx;
    const okDir = (nhx, nhz) => {
      const nAxis = a.axis === 'z' ? 'x' : 'z';
      const nd = (nAxis === 'z' ? nhz : nhx) > 0 ? 1 : -1;
      const ncross = this._crossList(nAxis);
      const here = this._lineList(a.axis)[a.line].c;
      const inside = nd > 0 ? ncross[ncross.length - 1].c > here + 1 : ncross[0].c < here - 1;
      return inside && W.roadOpen(nAxis, j, nd > 0 ? a.line : a.line - 1);
    };
    const ahead = (kind) => (this._turnEntry(a, j, kind) - a.s) * a.dir > 0;
    if (okDir(rx, rz) && ahead('right')) opts.push('right');
    if (okDir(-rx, -rz) && ahead('left')) opts.push('left');
    a.plan = opts[Math.floor(Math.random() * opts.length)] || (canStraight ? 'straight' : 'uturn');
    a.planDist = dist;
  }

  // off during races; back on afterwards (cars reappear out of sight)
  setEnabled(on) {
    if (on === this.enabled) return;
    this.enabled = on;
    for (const a of this.agents) a.active = false;
    this.respawnMin = on ? 140 : 0;
    this.hits = [];
    this._write();
  }

  // others: extra physics cars (police) that also hit and block traffic
  update(dt, player, hour, others = []) {
    if (!this.enabled) { this.hits = []; return; }
    const P = player.pos;
    // lights follow the time of day
    const night = (this.night = hour < 6.5 || hour > 19);
    this.focus = P;
    // keep a population around the player
    while (this.agents.length < this.count) { const a = { active: false }; this.agents.push(a); this._spawn(a, { x: P.x, z: P.z, min: 30, max: 380 }); }
    const rmin = this.respawnMin || 0;
    for (const a of this.agents) {
      if (!a.active) this._spawn(a, { x: P.x, z: P.z, min: Math.max(rmin, 30), max: 380 });
      else if (Math.hypot(a.x - P.x, a.z - P.z) > 460) this._spawn(a, { x: P.x, z: P.z, min: 220, max: 400 });
    }
    this.respawnMin = 0;
    const movers = [player, ...others];
    for (const a of this.agents) {
      if (!a.active) continue;
      // knocked by the player: slide off and recover
      if (a.stun > 0) {
        a.stun -= dt;
        a.knockX += a.kvx * dt; a.knockZ += a.kvz * dt;
        const damp = Math.exp(-2.5 * dt); a.kvx *= damp; a.kvz *= damp;
        a.yaw += a.spin * dt; a.spin *= damp;
        a.speed = 0;
        if (a.stun <= 0) a.recover = 1;
        continue;
      }
      if (a.recover > 0) {
        a.recover -= dt * 0.6;
        a.knockX *= Math.exp(-1.5 * dt); a.knockZ *= Math.exp(-1.5 * dt);
      }
      // desired speed: slow before turns, keep a gap
      let target = a.cruise;
      const hx = Math.sin(a.yaw), hz = Math.cos(a.yaw);
      let gap = 40;
      for (const o of this.agents) {
        if (o === a || !o.active) continue;
        const dx = o.x - a.x, dz = o.z - a.z;
        const along = dx * hx + dz * hz;
        if (along <= 0 || along > 40) continue;
        const lat = Math.abs(dx * hz - dz * hx);
        if (lat < 2.2) gap = Math.min(gap, along);
      }
      for (const mv of movers) {
        const dx = mv.pos.x - a.x, dz = mv.pos.z - a.z;
        const along = dx * hx + dz * hz, lat = Math.abs(dx * hz - dz * hx);
        if (along > 0 && along < 40 && lat < 2.6 && Math.abs(mv.pos.y - (a.y || 0)) < 2) gap = Math.min(gap, along - 1);
      }
      if (gap < 40) target = Math.min(target, Math.max(0, (gap - 7) * 0.9));
      if (a.turn) target = Math.min(target, a.plan === 'right' ? 5.5 : 7);
      else if (a.plan && a.plan !== 'straight') {
        const j = a.decided, cl = this._crossList(a.axis)[j];
        if (cl && Math.abs(cl.c - a.s) < 30) target = Math.min(target, 6.5);
      }
      const acc = target > a.speed ? 2.2 : 6;
      const v0 = a.speed;
      a.speed += Math.sign(target - a.speed) * Math.min(Math.abs(target - a.speed), acc * dt);
      a.braking = target < v0 - 0.3 || (a.speed < 0.3 && gap < 12);
      a.accel = (a.speed - v0) / Math.max(dt, 1e-3);
      const step = a.speed * dt;
      a.wheelRot += step / WHEEL_R;

      if (a.turn) {
        a.turn.t += step / a.turn.len;
        if (a.turn.t >= 1) {
          const T = a.turn;
          a.axis = T.nAxis; a.line = T.nLine; a.dir = T.nDir; a.s = T.exitS; a.turn = null; a.plan = null; a.decided = -1;
        }
      } else {
        a.s += step * a.dir;
        const j = this._nextCross(a);
        if (j < 0) { a.dir = -a.dir; continue; } // safety: map edge
        if (a.decided !== j) { if (a.decided >= 0) a.bump = 1; this._decide(a); }
        if (a.plan === 'uturn' && Math.abs(this._crossList(a.axis)[j].c - a.s) < 14) { a.dir = -a.dir; a.plan = null; a.decided = -1; this._place(a); continue; }
        if (a.plan === 'left' || a.plan === 'right') {
          // start the arc once its entry point is reached
          if ((a.s - this._turnEntry(a, j, a.plan)) * a.dir >= 0) this._startTurn(a, j, a.plan);
        }
      }
      this._place(a);
    }
    this.hits = [];
    for (const mv of movers) this._collidePlayer(mv);
    this._write();
  }

  // player vs traffic: solid cars that get shoved around
  _collidePlayer(v) {
    const out = this.hits;
    const fx = Math.sin(v.yaw), fz = Math.cos(v.yaw);
    const r = v.halfW * 0.98, o = v.halfL - r;
    const pc = [[v.pos.x + fx * o, v.pos.z + fz * o], [v.pos.x, v.pos.z], [v.pos.x - fx * o, v.pos.z - fz * o]];
    for (const a of this.agents) {
      if (!a.active) continue;
      const ax = a.x + a.knockX, az = a.z + a.knockZ;
      if ((ax - v.pos.x) ** 2 + (az - v.pos.z) ** 2 > 64) continue;
      if (Math.abs(v.pos.y - (a.y || 0)) > 2) continue; // passing over or under
      const hx = Math.sin(a.yaw), hz = Math.cos(a.yaw);
      const V = this.meshes[a.variant]?.V || VARIANTS.sedan;
      const ra = V.width * 0.5, oa = V.len / 2 - ra;
      const ac = [[ax + hx * oa, az + hz * oa], [ax, az], [ax - hx * oa, az - hz * oa]];
      let best = null;
      for (const [px, pz] of pc) for (const [qx, qz] of ac) {
        const dx = px - qx, dz = pz - qz, d = Math.hypot(dx, dz), pen = r + ra - d;
        if (pen > 0 && (!best || pen > best.pen)) best = { pen, nx: d > 1e-4 ? dx / d : 1, nz: d > 1e-4 ? dz / d : 0, x: (px + qx) / 2, z: (pz + qz) / 2 };
      }
      if (!best) continue;
      const mP = v.P.mass, mA = 1350, tot = mP + mA;
      const { nx, nz, pen } = best;
      v.pos.x += nx * pen * (mA / tot); v.pos.z += nz * pen * (mA / tot);
      a.knockX -= nx * pen * (mP / tot); a.knockZ -= nz * pen * (mP / tot);
      const avx = hx * a.speed + a.kvx, avz = hz * a.speed + a.kvz;
      const vn = (v.vel.x - avx) * nx + (v.vel.z - avz) * nz;
      if (vn >= 0) continue;
      const j = -(1.3) * vn / (1 / mP + 1 / mA);
      v.vel.x += j * nx / mP; v.vel.z += j * nz / mP;
      v.yawRate += (Math.random() - 0.5) * Math.min(1.5, -vn * 0.06);
      a.kvx -= j * nx / mA; a.kvz -= j * nz / mA;
      a.spin = (Math.random() - 0.5) * Math.min(3, -vn * 0.25);
      a.stun = 2.5 + Math.min(4, -vn * 0.2);
      a.speed = 0; a.turn = null; a.plan = null; a.decided = -1;
      // keep the lane state consistent after being knocked out of a turn
      a.axis = Math.abs(Math.sin(a.yaw)) > Math.abs(Math.cos(a.yaw)) ? 'x' : 'z';
      this._snapLane(a);
      if (-vn > 1.5) {
        v.takeDamage(-vn * 0.8, new THREE.Vector3(best.x, 0.6, best.z));
        out.push({ point: new THREE.Vector3(best.x, v.pos.y + 0.6, best.z), normal: new THREE.Vector3(nx, 0, nz), strength: -vn, vehicle: v });
      }
    }
  }

  // after a knock, re-attach the agent to the nearest road line of its axis
  _snapLane(a) {
    const x = a.x + a.knockX, z = a.z + a.knockZ;
    const lines = this._lineList(a.axis);
    let li = 0, bd = Infinity;
    lines.forEach((l, i) => { const d = Math.abs((a.axis === 'z' ? x : z) - l.c); if (d < bd) { bd = d; li = i; } });
    const hx = Math.sin(a.yaw), hz = Math.cos(a.yaw);
    a.line = li;
    a.dir = (a.axis === 'z' ? hz : hx) >= 0 ? 1 : -1;
    a.s = a.axis === 'z' ? z : x;
    this._place(a);
    // keep the car where it visibly is; the knock offset eases back to the lane
    a.knockX = x - a.x; a.knockZ = z - a.z;
  }

  _write() {
    const m = this._m, q = this._q, p = this._p, s = this._s;
    const dt = 1 / 60, night = !!this.night;
    this.cars.begin(this.focus, night);
    for (const a of this.agents) {
      if (!a.active) continue;
      if (!a.variant) {
        const r = Math.random();
        a.variant = r < 0.38 ? 'sedan' : r < 0.6 ? 'hatch' : r < 0.74 ? 'van' : r < 0.88 ? 'pickup' : 'taxi';
        a.color = a.variant === 'taxi' ? TAXI_COLOR : COLORS[Math.floor(Math.random() * COLORS.length)];
        a.dirt = Math.random() * Math.random() * 0.9; a.plate = Math.floor(Math.random() * 8); a.rack = a.variant !== 'taxi' && Math.random() < 0.15;
        a.pitchS = 0; a.rollS = 0; a.steerS = 0; a.bump = 0; a.bumpT = 0;
      }
      // follow bridge ramps
      const px = a.x + a.knockX, pz = a.z + a.knockZ;
      const W = this.world, hx = Math.sin(a.yaw) * 1.8, hz = Math.cos(a.yaw) * 1.8;
      a.y = W.groundH(px, pz);
      const slope = -Math.atan2(W.groundH(px + hx, pz + hz) - W.groundH(px - hx, pz - hz), 3.6);
      // body motion: pitch under braking / acceleration, roll and steer in turns, a bounce at junctions
      const turning = a.turn && !(a.stun > 0) ? (a.plan === 'left' ? 1 : a.plan === 'right' ? -1 : 0) : 0;
      const lat = turning ? (a.speed * a.speed) / Math.max(4, (a.turn.len || 10) / (Math.PI / 2)) : 0;
      a.pitchS += (Math.max(-0.03, Math.min(0.045, -(a.accel || 0) * 0.008)) - a.pitchS) * 0.15;
      a.rollS += (turning * Math.min(0.05, lat * 0.008) - a.rollS) * 0.12;
      a.steerS += (turning * 0.42 - a.steerS) * 0.15;
      if (a.bump > 0) { a.bumpT += dt; a.bump *= Math.exp(-dt * 5); if (a.bump < 0.02) { a.bump = 0; a.bumpT = 0; } }
      const bump = a.bump * Math.sin(a.bumpT * 22) * 0.03;
      this._e.set(slope, a.yaw, 0, 'YXZ');
      q.setFromEuler(this._e);
      p.set(px, a.y + bump, pz);
      m.compose(p, q, s);
      // lights: headlights at night, brake lights, indicators before turns, hazards after a knock
      let L = night ? LIGHT.head : 0;
      if (a.braking || a.stun > 0) L |= LIGHT.brake;
      if (a.stun > 0 || a.recover > 0) L |= LIGHT.left | LIGHT.right;
      else if (a.plan === 'left' || a.plan === 'right') {
        const j = a.decided, cl = this._crossList(a.axis)[j];
        if (a.turn || (cl && Math.abs(cl.c - a.s) < 40)) L |= a.plan === 'left' ? LIGHT.left : LIGHT.right;
      }
      this.cars.add(a.variant, m, { color: a.color, wheelRot: a.wheelRot, steer: a.steerS, pitch: a.pitchS + bump * 0.4, roll: a.rollS, dirt: a.dirt, plate: a.plate, lights: L, rack: a.rack });
    }
    this.cars.end();
  }

  // positions for the minimap
  dots() { return this.agents.filter((a) => a.active).map((a) => [a.x + a.knockX, a.z + a.knockZ]); }
}
