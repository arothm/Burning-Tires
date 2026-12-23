// Pico GTi part dynamics and progressive damage.
//  - hinged parts (doors, bonnet, tailgate, fuel flap, mirrors) are spring/damper
//    driven: latched parts ease to their target; unlatched (damaged) parts swing
//    with the car's acceleration, wind and vibration
//  - impacts accumulate per zone: lenses crack, the bonnet pops, bumpers come loose
//    and dangle as pendulums before tearing off, mirrors snap off, side glass
//    cracks and shatters, the windscreen cracks, airbags fire, a wheel takes camber
//  - detached parts become debris with gravity, bounce and friction
import * as THREE from 'three';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const _v = new THREE.Vector3(), _q = new THREE.Quaternion(), _s = new THREE.Vector3(), _m = new THREE.Matrix4();

class Hinge {
  constructor(obj, axis, sign, max, opts = {}) {
    Object.assign(this, { obj, axis, sign, max, angle: 0, vel: 0, target: 0, latched: true, ajar: 0.1, kind: opts.kind || 'door', limit: opts.limit ?? max });
    this.phase = Math.random() * 10;
  }

  update(dt, ctx) {
    let goal = this.target * this.max, k = 38, c = 11, ext = 0;
    if (!this.latched) {
      goal = Math.max(goal, this.ajar);
      k = this.target > 0 ? 30 : 3; c = this.target > 0 ? 9 : 1.6;
      const sp = ctx.speed;
      if (this.kind === 'door') {
        ext = -ctx.longAcc * 0.9 + this.side * ctx.latAcc * 0.25 - sp * sp * 0.0016 + Math.sin(ctx.time * 11 + this.phase) * sp * 0.012;
      } else if (this.kind === 'hood') {
        ext = sp * sp * 0.0022 + Math.sin(ctx.time * 17 + this.phase) * sp * 0.03 - 2.2;
      } else if (this.kind === 'hatch') {
        ext = ctx.longAcc * 0.5 + ctx.heaveVel * 30 - 1.5;
      }
      ext += (Math.random() - 0.5) * ctx.rough * 6;
    }
    this.vel += (k * (goal - this.angle) - c * this.vel + ext) * dt;
    this.angle += this.vel * dt;
    const lim = this.latched ? this.max : Math.max(this.limit, this.target * this.max);
    if (this.angle < 0) { this.angle = 0; this.vel = -this.vel * 0.25; }
    if (this.angle > lim) { this.angle = lim; this.vel = -this.vel * 0.3; }
    this.obj.rotation[this.axis] = this.sign * this.angle;
  }
}

// a loose bumper hangs from one corner and swings like a pendulum
class Dangle {
  constructor(obj, cornerX) {
    this.obj = obj;
    this.base = obj.position.clone();
    this.corner = new THREE.Vector3(cornerX, 0, 0);
    this.state = 0; // 0 fitted, 1 loose, 2 gone
    this.roll = 0; this.rollV = 0; this.pitch = 0; this.pitchV = 0; this.side = 1;
  }

  loosen(side) {
    if (this.state) return;
    this.state = 1;
    this.side = side || 1;
    this.corner.x = -Math.abs(this.corner.x) * this.side; // hangs from the other corner
    this.rest = Math.sign(this.corner.x) * 0.22; // the free end drops
    this.rollV = this.rest * 8;
  }

  update(dt, ctx) {
    if (this.state !== 1) return;
    const rest = this.rest, prest = 0.1;
    // at speed the free corner flaps in the airflow
    const flap = Math.sin(ctx.time * 13 + Math.sin(ctx.time * 3.1) * 2) * Math.min(14, ctx.speed * 0.5);
    this.rollV += (-14 * (this.roll - rest) - 1.6 * this.rollV - ctx.latAcc * 0.6 * Math.sign(rest) + flap * Math.sign(rest) + (Math.random() - 0.5) * (ctx.rough * 40 + ctx.speed * 0.6)) * dt;
    this.pitchV += (-20 * (this.pitch - prest) - 2 * this.pitchV - ctx.longAcc * 0.5 + (Math.random() - 0.5) * ctx.speed * 0.4) * dt;
    this.roll += this.rollV * dt;
    this.pitch += this.pitchV * dt;
    this.roll = clamp(this.roll, -0.5, 0.5);
    this.pitch = clamp(this.pitch, -0.05, 0.35);
    const o = this.obj;
    o.rotation.set(this.pitch * (this.obj.name === 'bumperR' ? -1 : 1), 0, this.roll);
    // rotate about the attached corner rather than the centre
    _v.copy(this.corner).applyEuler(o.rotation);
    o.position.copy(this.base).add(this.corner).sub(_v);
  }

  reset() {
    this.state = 0; this.roll = this.rollV = this.pitch = this.pitchV = 0;
    this.obj.rotation.set(0, 0, 0);
    this.obj.position.copy(this.base);
    this.obj.visible = true;
  }
}

class DebrisSystem {
  constructor() { this.items = []; }

  // obj: an Object3D already in world space under `parent`
  add(obj, parent, vel, spin, groundY, life = 25) {
    parent.add(obj);
    const box = new THREE.Box3().setFromObject(obj);
    const centre = box.getCenter(new THREE.Vector3());
    this.items.push({ obj, vel: vel.clone(), spin: spin.clone(), groundY, life, rest: Math.max(0.01, obj.position.y - box.min.y) * 0.6, off: centre.sub(obj.position).y });
  }

  update(dt) {
    for (let i = this.items.length - 1; i >= 0; i--) {
      const d = this.items[i];
      d.life -= dt;
      if (d.life <= 0) { d.obj.parent?.remove(d.obj); this.items.splice(i, 1); continue; }
      const o = d.obj;
      d.vel.y -= 9.81 * dt;
      o.position.addScaledVector(d.vel, dt);
      o.rotation.x += d.spin.x * dt; o.rotation.y += d.spin.y * dt; o.rotation.z += d.spin.z * dt;
      const floor = d.groundY + d.rest;
      if (o.position.y < floor) {
        o.position.y = floor;
        if (d.vel.y < -1) { d.vel.y = -d.vel.y * 0.28; d.spin.multiplyScalar(0.6); } else d.vel.y = 0;
        const f = Math.max(0, 1 - dt * 3.5);
        d.vel.x *= f; d.vel.z *= f;
        d.spin.multiplyScalar(Math.max(0, 1 - dt * 4));
        // settle flat-ish
        o.rotation.x *= Math.max(0, 1 - dt * 2); o.rotation.z *= Math.max(0, 1 - dt * 2);
      }
    }
  }

  clear() {
    for (const d of this.items) d.obj.parent?.remove(d.obj);
    this.items = [];
  }
}

export class PicoParts {
  constructor(m) {
    this.m = m;
    const pv = m.pv;
    this.hinges = {
      doorL: new Hinge(pv.door[1], 'y', -1, 1.15), // +X door (driver)
      doorR: new Hinge(pv.door[-1], 'y', 1, 1.15),
      hood: new Hinge(pv.hood, 'x', -1, 0.95, { kind: 'hood', limit: 0.55 }),
      hatch: new Hinge(pv.hatch, 'x', 1, 1.2, { kind: 'hatch', limit: 0.5 }),
      fuel: new Hinge(pv.fuel, 'y', 1, 1.6),
      mirrorL: new Hinge(pv.mirror[1], 'y', 1, 1.2),
      mirrorR: new Hinge(pv.mirror[-1], 'y', -1, 1.2),
    };
    this.hinges.doorL.side = 1; this.hinges.doorR.side = -1;
    this.hinges.hood.ajar = 0.06; this.hinges.hatch.ajar = 0.05;
    const hw = m.B.width / 2;
    this.bumpers = { front: new Dangle(pv.bumperF, hw * 0.8), rear: new Dangle(pv.bumperR, hw * 0.8) };
    this.debris = new DebrisSystem();
    this.dmg = { front: 0, rear: 0, side1: 0, 'side-1': 0, top: 0 };
    this.wipers = 0; this.wipeT = 0;
    this.hazard = false; this.domeOn = false;
    this.lastPos = new THREE.Vector3(); this.vel = new THREE.Vector3(); this.hasPos = false;
    this.heave = 0; this.heaveVel = 0;
    this.time = 0;
    this.glass = { 1: 0, [-1]: 0 }; // 0 intact, 1 cracked, 2 shattered
    this.camber = null;
    this.steam = 0; // punctured radiator (0..1)
  }

  setOpen(part, v) {
    if (part === 'wipers') { this.wipers = v; return; }
    if (part === 'hazard') { this.hazard = !!v; return; }
    if (part === 'dome') { this.domeOn = !!v; return; }
    const h = this.hinges[part];
    if (h) h.target = clamp(v, 0, 1);
  }

  getOpen(part) {
    if (part === 'wipers') return this.wipers;
    if (part === 'hazard') return this.hazard;
    if (part === 'dome') return this.domeOn;
    return this.hinges[part]?.target ?? 0;
  }

  update(dt, st) {
    const m = this.m;
    this.time += dt;
    // car velocity from the root's motion (for debris)
    m.root.getWorldPosition(_v);
    if (this.hasPos && dt > 0) this.vel.subVectors(_v, this.lastPos).multiplyScalar(1 / dt).clampLength(0, 90);
    this.lastPos.copy(_v); this.hasPos = true;
    const hv = st.heave ?? 0;
    this.heaveVel = dt > 0 ? (hv - this.heave) / dt : 0;
    this.heave = hv;
    const ctx = {
      speed: Math.abs(st.speed ?? 0), longAcc: st.longAcc ?? 0, latAcc: st.latAcc ?? 0, time: this.time,
      heaveVel: this.heaveVel, rough: Math.abs(st.susp?.[0] ?? 0) + Math.abs(st.susp?.[2] ?? 0),
    };
    for (const h of Object.values(this.hinges)) h.update(dt, ctx);
    for (const b of Object.values(this.bumpers)) b.update(dt, ctx);
    // the dome light comes on with a door open
    this.domeAuto = this.hinges.doorL.angle > 0.05 || this.hinges.doorR.angle > 0.05;
    // bonnet prop rod follows the bonnet
    if (m.propRod) {
      const a = this.hinges.hood.angle;
      m.propRod.visible = this.hinges.hood.target > 0.5 && a > 0.6;
      m.propRod.rotation.x = -Math.PI / 2 + a * 1.1;
    }
    // wipers: parked → sweep
    const W = m.pv.wipers;
    if (this.wipers > 0 || this.wipeT % 1 > 0.02) {
      this.wipeT += dt * (this.wipers > 0 ? 0.85 : 1.2);
      if (this.wipers <= 0 && this.wipeT % 1 > 0.97) this.wipeT = Math.ceil(this.wipeT);
    }
    const sweep = Math.sin((this.wipeT % 1) * Math.PI) ** 1.3;
    W[0].userData.sweep.rotation.y = -sweep * 1.45;
    W[1].userData.sweep.rotation.y = -sweep * 1.3;
    m.pv.rearWiper.userData.sweep.rotation.y = sweep * 2.6;
    if (this.airbagT !== undefined) this.airbagT += dt;
    if (this.camber) {
      const w = m.wheels[this.camber.i];
      w.group.rotation.z += (this.camber.a - w.group.rotation.z) * clamp(dt * 8, 0, 1);
    }
    this.debris.update(dt);
  }

  // ------------------------------------------------------------ damage
  get domeOnAny() { return this.domeOn || this.domeAuto; }

  onDent(d, strength, silent) {
    const m = this.m, L = m.L;
    let zone = null;
    if (d.y > 1.22) zone = 'top';
    else if (d.z > L * 0.28) zone = 'front';
    else if (d.z < -L * 0.28) zone = 'rear';
    else if (Math.abs(d.x) > 0.4) zone = d.x > 0 ? 'side1' : 'side-1';
    if (!zone) return;
    this.dmg[zone] += strength;
    const D = this.dmg[zone], H = this.hinges;
    const side = d.x > 0 ? 1 : -1;
    if (zone === 'front') {
      if (D > 10) H.hood.latched = false;
      if (D > 16) this.bumpers.front.loosen(side);
      if (D > 34) this.detachBumper('front', silent);
      if (D > 22 || strength > 20) this.crack('windscreen');
      if (strength > 22 && this.airbagT === undefined) this.airbagT = silent ? 5 : 0;
      if (strength > 9 && !silent) this.shards(m.headPos[side > 0 ? 2 : 0], 5, 0xffffff);
      if (strength > 19 || D > 30) this.steam = Math.max(this.steam, clamp(D / 45, 0.5, 1));
    } else if (zone === 'rear') {
      if (D > 12) H.hatch.latched = false;
      if (D > 16) this.bumpers.rear.loosen(side);
      if (D > 34) this.detachBumper('rear', silent);
      if (D > 26) this.crack('rear');
    } else if (zone === 'top') {
      if (D > 12) { this.crack('windscreen'); this.crack('rear'); }
    } else {
      const s = side;
      const mz = m.pv.mirror[s].getWorldPosition(_v) && m.body.worldToLocal(_v.clone());
      if (strength > 8 && Math.abs(d.z - mz.z) < 0.7 && m.pv.mirror[s].visible) this.snapMirror(s, silent);
      if (D > 12 && this.glass[s] < 1) { this.glass[s] = 1; m.cracks.door[s].visible = true; }
      if (D > 14) H[s > 0 ? 'doorL' : 'doorR'].latched = false;
      if (D > 24 && this.glass[s] < 2) this.shatter(s, silent);
    }
  }

  onHealth(h) {
    if (h < 0.3) this.hinges.hood.latched = false;
    if (h <= 0 && !this.camber) {
      // the hardest-hit corner takes camber
      const z = this.dmg.front >= this.dmg.rear ? 'front' : 'rear';
      const s = this.dmg.side1 >= this.dmg['side-1'] ? 1 : -1;
      const i = (z === 'front' ? 0 : 2) + (s > 0 ? 0 : 1);
      this.camber = { i, a: s * 0.16 };
      this.bumpers.front.loosen(s);
    }
  }

  crack(which) {
    const c = this.m.cracks[which];
    if (c) c.visible = true;
  }

  // world matrix of an object relative to the debris parent
  _spawnParent() { return this.m.root.parent || this.m.root; }

  _detachObject(src, silent, vel, spin) {
    src.visible = false;
    if (silent) return;
    const parent = this._spawnParent();
    const clone = src.clone(true);
    clone.visible = true;
    src.updateMatrixWorld(true);
    parent.updateMatrixWorld(true);
    _m.copy(parent.matrixWorld).invert().multiply(src.matrixWorld);
    _m.decompose(clone.position, clone.quaternion, _s);
    clone.scale.copy(_s);
    clone.traverse((o) => { if (o.isMesh) o.castShadow = true; });
    const gy = this.m.root.getWorldPosition(new THREE.Vector3()).y;
    const groundLocal = parent === this.m.root ? 0 : gy - parent.getWorldPosition(new THREE.Vector3()).y;
    this.debris.add(clone, parent, vel, spin, groundLocal);
  }

  detachBumper(which, silent) {
    const b = this.bumpers[which];
    if (b.state === 2) return;
    b.state = 2;
    const fwd = new THREE.Vector3(0, 0, which === 'front' ? 1 : -1).transformDirection(this.m.root.matrixWorld);
    const vel = this.vel.clone().multiplyScalar(0.85).addScaledVector(fwd, -1.5).add(_v.set(0, 2, 0));
    this._detachObject(b.obj, silent, vel, new THREE.Vector3((Math.random() - 0.5) * 3, (Math.random() - 0.5) * 4, (Math.random() - 0.5) * 3));
  }

  snapMirror(s, silent) {
    const side = new THREE.Vector3(s, 0, 0).transformDirection(this.m.root.matrixWorld);
    const vel = this.vel.clone().multiplyScalar(0.8).addScaledVector(side, 2.5).add(_v.set(0, 1.5, 0));
    this._detachObject(this.m.pv.mirror[s], silent, vel, new THREE.Vector3(Math.random() * 8, Math.random() * 8, Math.random() * 8));
  }

  shatter(s, silent) {
    const m = this.m;
    this.glass[s] = 2;
    const glass = m.doorGlass[s];
    glass.visible = false;
    m.cracks.door[s].visible = false;
    if (silent) return;
    // shards from points on the window
    glass.updateMatrixWorld(true);
    const P = glass.geometry.attributes.position;
    for (let k = 0; k < 18; k++) {
      const i = Math.floor(Math.random() * P.count);
      _v.fromBufferAttribute(P, i).applyMatrix4(glass.matrixWorld);
      this.shards(null, 1, 0x9fb4c4, _v.clone(), s);
    }
  }

  // small glass shards at a body-space point (or world point)
  shards(local, n, color, world = null, s = 0) {
    const m = this.m;
    const parent = this._spawnParent();
    if (!this.shardMat) this.shardMat = new THREE.MeshPhysicalMaterial({ color: 0xcfe0ea, roughness: 0.05, metalness: 0.2, transparent: true, opacity: 0.7, side: THREE.DoubleSide });
    if (!this.shardGeos) {
      this.shardGeos = [0, 1, 2, 3].map(() => {
        const g = new THREE.BufferGeometry();
        const p = [];
        for (let k = 0; k < 3; k++) { const a = Math.random() * Math.PI * 2, r = 0.012 + Math.random() * 0.03; p.push(Math.cos(a) * r, Math.sin(a) * r, 0); }
        g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3));
        g.computeVertexNormals();
        return g;
      });
    }
    const gy = m.root.getWorldPosition(new THREE.Vector3()).y;
    const parentY = parent === m.root ? m.root.getWorldPosition(new THREE.Vector3()).y : parent.getWorldPosition(new THREE.Vector3()).y;
    const side = new THREE.Vector3(s, 0, 0).transformDirection(m.root.matrixWorld);
    for (let k = 0; k < n; k++) {
      const sh = new THREE.Mesh(this.shardGeos[k % 4], this.shardMat);
      const w = world ? world.clone() : local.clone().applyMatrix4(m.body.matrixWorld);
      w.add(_v.set((Math.random() - 0.5) * 0.1, (Math.random() - 0.5) * 0.1, (Math.random() - 0.5) * 0.1));
      parent.worldToLocal(w);
      sh.position.copy(w);
      sh.rotation.set(Math.random() * 6, Math.random() * 6, Math.random() * 6);
      const vel = this.vel.clone().multiplyScalar(0.9).add(_v.set((Math.random() - 0.5) * 3, 1 + Math.random() * 2, (Math.random() - 0.5) * 3)).addScaledVector(side, 1.5);
      this.debris.add(sh, parent, vel, new THREE.Vector3(Math.random() * 20, Math.random() * 20, Math.random() * 20), gy - parentY, 8);
    }
  }

  onRepair() {
    const m = this.m;
    for (const h of Object.values(this.hinges)) { h.latched = true; h.vel = 0; }
    for (const b of Object.values(this.bumpers)) b.reset();
    for (const s of [-1, 1]) {
      m.pv.mirror[s].visible = true;
      m.doorGlass[s].visible = true;
      m.cracks.door[s].visible = false;
      this.glass[s] = 0;
    }
    m.cracks.windscreen.visible = false;
    m.cracks.rear.visible = false;
    for (const b of m.cab.airbags) { b.visible = false; b.scale.setScalar(1); }
    this.airbagT = undefined;
    if (this.camber) { m.wheels[this.camber.i].group.rotation.z = 0; this.camber = null; }
    for (const k of Object.keys(this.dmg)) this.dmg[k] = 0;
    this.steam = 0;
    this.debris.clear();
  }

  dispose() {
    this.debris.clear();
    this.shardMat?.dispose();
    this.shardGeos?.forEach((g) => g.dispose());
  }
}
