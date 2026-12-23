// Visual + mechanical damage for a car.
//  - dents: bodywork vertices near the hit point are pushed into the car
//  - wear: paint loses its gloss and gets darker as health drops
//  - lights: a hard front hit breaks the headlights, a rear hit the tail lights
//  - health 0 (or a single very hard hit) wrecks the car
import * as THREE from 'three';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// health lost for an impact of `speed` m/s (normal component)
export function impactDamage(speed) {
  if (speed < 3) return 0;
  return Math.pow(speed - 3, 1.35) * 0.006;
}
export const FATAL_SPEED = 38; // m/s straight into something: wrecked outright

export class DamageModel {
  constructor(model) {
    this.model = model;
    this.meshes = [];
    model.body.traverse((o) => {
      if (!o.isMesh || !o.geometry?.attributes?.position) return;
      for (let p = o; p; p = p.parent) if (p.userData.noDent) return;
      if (o === model.glow || o.material?.blending === THREE.AdditiveBlending) return;
      if (o.material === model.S.shadow) return;
      this.meshes.push(o);
    });
    this.dents = [];
    this.base = new Map(); // mesh -> original positions (copied on first dent)
    this.headBroken = false;
    this.tailBroken = false;
    this.paint0 = { roughness: model.paint.roughness, clearcoat: model.paint.clearcoat, color: model.paint.color.clone() };
    this._tmp = new THREE.Vector3();
  }

  // point: world-space contact; strength: impact speed m/s
  hitWorld(point, strength) {
    const body = this.model.body;
    body.updateMatrixWorld(true);
    const local = body.worldToLocal(point.clone());
    local.y = clamp(local.y, 0.25, 1.0);
    this.dent(local.x, local.y, local.z, strength);
  }

  dent(x, y, z, strength) {
    const amount = clamp(strength * 0.0065, 0.01, 0.16);
    const radius = clamp(0.45 + strength * 0.025, 0.45, 1.25);
    const d = { x, y, z, amount, radius };
    this.dents.push(d);
    if (this.dents.length > 24) this.dents.shift();
    this._apply(d);
    const L = this.model.L;
    if (strength > 9 && z > L * 0.32) this.headBroken = true;
    if (strength > 9 && z < -L * 0.32) this.tailBroken = true;
    this.model.onDent?.(d, strength, false);
  }

  _apply(d) {
    // Each mesh may sit under a moving pivot (door, bonnet...): work in its own
    // frame. Dent centre and push direction are given in body space.
    const body = this.model.body;
    body.updateMatrixWorld(true);
    const inv = new THREE.Matrix4().copy(body.matrixWorld).invert();
    const toLocal = new THREE.Matrix4(), rot = new THREE.Matrix3();
    const c = new THREE.Vector3(), push = new THREE.Vector3(), yl = new THREE.Vector3(), pn = new THREE.Vector3(), t1 = new THREE.Vector3(), t2 = new THREE.Vector3();
    let ix = -d.x, iz = -d.z * 0.35;
    const il = Math.hypot(ix, iz) || 1;
    ix /= il; iz /= il;
    const r2 = d.radius * d.radius;
    for (const m of this.meshes) {
      const pos = m.geometry.attributes.position;
      toLocal.multiplyMatrices(inv, m.matrixWorld).invert();
      rot.setFromMatrix4(toLocal);
      c.set(d.x, d.y, d.z).applyMatrix4(toLocal);
      push.set(ix, -0.25, iz).applyMatrix3(rot);
      pn.set(ix, 0, iz).applyMatrix3(rot).normalize();
      yl.set(0, 1, 0).applyMatrix3(rot);
      t1.crossVectors(pn, yl).normalize();
      t2.crossVectors(pn, t1);
      const bb = m.geometry.boundingSphere || (m.geometry.computeBoundingSphere(), m.geometry.boundingSphere);
      const crease = !!m.userData.crease;
      if (bb.center.distanceTo(c) > bb.radius + d.radius) continue;
      const a = pos.array;
      let changed = false;
      for (let i = 0; i < a.length; i += 3) {
        const dx = a[i] - c.x, dy = a[i + 1] - c.y, dz = a[i + 2] - c.z;
        // falloff across the surface only, so stacked layers (skin, inner skin,
        // door card) move together; a soft fade with depth into the car
        const along = dx * pn.x + dy * pn.y + dz * pn.z;
        const u = dx * t1.x + dy * t1.y + dz * t1.z, v = dx * t2.x + dy * t2.y + dz * t2.z;
        const q = u * u + v * v * 1.5;
        if (q > r2 || along < -0.25) continue;
        const depth = along > 0 ? Math.exp(-((along / 0.45) ** 2)) : 1;
        if (depth < 0.02) continue;
        if (!changed && !this.base.has(m)) this.base.set(m, pos.array.slice());
        const f = (1 - Math.sqrt(q) / d.radius) ** 2 * d.amount * depth;
        let jitter = 0.75 + 0.5 * Math.sin(u * 37 + v * 23);
        if (crease) {
          // crumple: sharp fold lines across the panel instead of a smooth dish
          const tri = Math.abs(((u * 6.5 + v * 2.2) % 1 + 1) % 1 - 0.5) * 2;
          jitter *= 0.3 + 1.5 * tri * tri * (3 - 2 * tri);
        }
        a[i] += push.x * f * jitter;
        a[i + 1] += push.y * f * jitter;
        a[i + 2] += push.z * f * jitter;
        changed = true;
      }
      if (changed) { pos.needsUpdate = true; m.geometry.computeVertexNormals(); m.geometry.computeBoundingSphere(); }
    }
  }

  // paint wear + lights, called whenever health changes
  setHealth(h) {
    this.health = h;
    const p = this.model.paint, w = 1 - clamp(h, 0, 1);
    p.roughness = this.paint0.roughness + w * 0.45;
    p.clearcoat = this.paint0.clearcoat * (1 - w * 0.85);
    p.color.copy(this.paint0.color).multiplyScalar(1 - w * 0.35);
    this.model.lightsBroken = { head: this.headBroken, tail: this.tailBroken };
    this.model.onHealth?.(h);
  }

  // the base colour changes when the player repaints the car
  setPaintColor(c) { this.paint0.color.set(c); }

  repair() {
    for (const [m, arr] of this.base) {
      const pos = m.geometry.attributes.position;
      pos.array.set(arr);
      pos.needsUpdate = true;
      m.geometry.computeVertexNormals();
    }
    this.base.clear();
    this.dents = [];
    this.headBroken = this.tailBroken = false;
    this.model.onRepair?.();
    this.setHealth(1);
  }

  serialize() { return this.dents.map((d) => [d.x, d.y, d.z, d.amount, d.radius].map((v) => +v.toFixed(3))); }

  restore(list = []) {
    for (const [x, y, z, amount, radius] of list) {
      const d = { x, y, z, amount, radius };
      this.dents.push(d);
      this._apply(d);
      const L = this.model.L;
      if (amount > 0.06 && z > L * 0.32) this.headBroken = true;
      if (amount > 0.06 && z < -L * 0.32) this.tailBroken = true;
      this.model.onDent?.(d, amount / 0.0065, true);
    }
  }
}
