import * as THREE from 'three';
import { adTexture, AD_COUNT, mulberry32 } from '../core/textures.js';
import { addBuilding, buildCityMeshes } from './buildings.js';
import { createBillboard, PROP_TIME, animateCrowd } from './props.js';
import { TreeField } from './trees.js';
import { Atmosphere, resolveTime, TIMES } from './Atmosphere.js';

export { TIMES };

export class World {
  constructor(engine, track) {
    this.engine = engine;
    this.track = track;
    this.scene = new THREE.Scene();
    this.rng = mulberry32(1337);
  }

  build(time = 'sunset') {
    const scene = this.scene;
    this.track.build(scene);
    this.atmosphere = new Atmosphere(this.engine, scene);
    this.sun = this.atmosphere.sun;
    this._buildCity();
    this._buildTrees();
    this._buildBillboards();
    this.applyTime(time);
  }

  setShadowMapSize(size) { this.atmosphere.setShadowMapSize(size); }

  // ------------------------------------------------------------ city
  _clear(x, z, r) {
    const t = this.track;
    if (t.distToCenterline(x, z) < t.sidewalkOuter + r) return false;
    // grandstand zone
    for (const b of this.placed) if ((b.x - x) ** 2 + (b.z - z) ** 2 < (b.r + r) ** 2) return false;
    return true;
  }

  _buildCity() {
    const t = this.track, r = this.rng;
    this.placed = [];
    // block the grandstand footprint
    const gs = t.grandstand;
    for (let s = gs.s0; s <= gs.s0 + gs.len; s += 10) {
      const p = t.pointAt(s, gs.side * (t.wallOffset + 13));
      this.placed.push({ x: p.x, z: p.z, r: 11 });
    }
    const styles = ['glass', 'office', 'brick', 'modern'];
    this.buildData = styles.map((st) => ({ pos: [], nor: [], uv: [], idx: [], style: st }));
    this.roofData = { pos: [], nor: [], uv: [], idx: [] };
    this.beacons = [];

    const tryPlace = (x, z, w, d, h, yaw, styleIdx) => {
      const rad = Math.hypot(w, d) / 2;
      const cs = Math.cos(yaw), sn = Math.sin(yaw);
      // check centre + corners
      const pts = [[0, 0], [w / 2, d / 2], [-w / 2, d / 2], [w / 2, -d / 2], [-w / 2, -d / 2]];
      for (const [lx, lz] of pts) {
        const wx = x + lx * cs + lz * sn, wz = z - lx * sn + lz * cs;
        if (t.distToCenterline(wx, wz) < t.sidewalkOuter + 2.5) return false;
      }
      for (const b of this.placed) if ((b.x - x) ** 2 + (b.z - z) ** 2 < (b.r + rad * 0.85) ** 2) return false;
      this.placed.push({ x, z, r: rad * 0.85 });
      const gy = t.groundHeight(x, z) - 1.5;
      this._addBuilding(this.buildData[styleIdx], x, gy, z, w, d, h + 1.5, yaw);
      return true;
    };

    // front rows lining the circuit
    for (const side of [-1, 1]) {
      for (const row of [0, 1]) {
        let s = 0;
        while (s < t.length) {
          const w = 14 + r() * 22, d = 14 + r() * 18;
          const h = row === 0 ? 10 + r() * 38 : 25 + r() * 80;
          const lat = side * (t.sidewalkOuter + 3 + d / 2 + r() * 4 + row * 34);
          const p = t.pointAt(s + w / 2, lat);
          const yaw = t.yawAt(s + w / 2);
          const ok = tryPlace(p.x, p.z, w, d, h, yaw, Math.floor(r() * 4));
          s += ok ? w + 2 + r() * 5 : 5;
        }
      }
    }
    // fill the rest of the city with a jittered grid
    const b = t.bounds, m = 380;
    for (let x = b.minX - m; x < b.maxX + m; x += 42) {
      for (let z = b.minZ - m; z < b.maxZ + m; z += 42) {
        const px = x + (r() - 0.5) * 14, pz = z + (r() - 0.5) * 14;
        const w = 16 + r() * 20, d = 16 + r() * 20;
        const distC = Math.hypot(px - (b.minX + b.maxX) / 2, pz - (b.minZ + b.maxZ) / 2);
        const tall = Math.max(0, 1 - distC / 900);
        const h = 12 + r() * 40 + tall * r() * 110;
        if (r() < 0.12) continue; // plazas / parks
        tryPlace(px, pz, w, d, h, (r() < 0.5 ? 0 : 0.06), Math.floor(r() * 4));
      }
    }
    // distant skyline ring
    const cx = (b.minX + b.maxX) / 2, cz = (b.minZ + b.maxZ) / 2;
    for (let k = 0; k < 260; k++) {
      const a = r() * Math.PI * 2, rad = 1300 + r() * 1100;
      const w = 30 + r() * 50, h = 40 + r() * 220;
      const x = cx + Math.cos(a) * rad, z = cz + Math.sin(a) * rad;
      this._addBuilding(this.buildData[Math.floor(r() * 4)], x, -6, z, w, w * (0.7 + r() * 0.6), h, r() * Math.PI, true);
    }

    this.city = buildCityMeshes(this, this.buildData, styles, 100);
    this.facadeMaterials = this.city.facadeMaterials;
    this.scene.add(this.city.group);
  }

  _geo(d) {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(d.pos, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(d.nor, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(d.uv, 2));
    if (d.b?.length) g.setAttribute('aB', new THREE.Float32BufferAttribute(d.b, 4)); // facades: street height, seed, along, wall length
    g.setIndex(d.idx);
    return g;
  }

  _quad(d, a, b, c, e, n, uvs) {
    const base = d.pos.length / 3;
    for (const p of [a, b, c, e]) d.pos.push(p.x, p.y, p.z), d.nor.push(n.x, n.y, n.z);
    for (const u of uvs) d.uv.push(u[0], u[1]);
    d.idx.push(base, base + 1, base + 2, base, base + 2, base + 3);
  }

  // walls, roof and rooftop props of one building: see buildings.js (far = skyline LOD, plain facade)
  _addBuilding(d, x, y, z, w, dep, h, yaw, far = false) { addBuilding(this, d, x, y, z, w, dep, h, yaw, far); }

  _box(d, P, cx, y, cz, w, h, dep, Nn) {
    const hw = w / 2, hd = dep / 2;
    const up = new THREE.Vector3(0, 1, 0);
    const faces = [
      [P(cx - hw, y, cz + hd), P(cx + hw, y, cz + hd), P(cx + hw, y + h, cz + hd), P(cx - hw, y + h, cz + hd), Nn(0, 1)],
      [P(cx + hw, y, cz - hd), P(cx - hw, y, cz - hd), P(cx - hw, y + h, cz - hd), P(cx + hw, y + h, cz - hd), Nn(0, -1)],
      [P(cx + hw, y, cz + hd), P(cx + hw, y, cz - hd), P(cx + hw, y + h, cz - hd), P(cx + hw, y + h, cz + hd), Nn(1, 0)],
      [P(cx - hw, y, cz - hd), P(cx - hw, y, cz + hd), P(cx - hw, y + h, cz + hd), P(cx - hw, y + h, cz - hd), Nn(-1, 0)],
      [P(cx - hw, y + h, cz + hd), P(cx + hw, y + h, cz + hd), P(cx + hw, y + h, cz - hd), P(cx - hw, y + h, cz - hd), up],
    ];
    for (const [a, b, c, e, n] of faces) this._quad(d, a, b, c, e, n, [[0, 0], [w / 8, 0], [w / 8, h / 8], [0, h / 8]]);
  }

  // ------------------------------------------------------------ trees
  _buildTrees() {
    const t = this.track, r = this.rng;
    const spots = [];
    for (const side of [-1, 1]) {
      for (let s = 0; s < t.length; s += 9 + r() * 8) {
        const lat = side * (t.sidewalkOuter - 1.2);
        const p = t.pointAt(s, lat);
        if (this._clearTree(p.x, p.z, 2.5)) spots.push([p.x, p.y + 0.15, p.z]);
      }
    }
    const nearCount = spots.length;
    const b = t.bounds;
    for (let k = 0; k < 900; k++) {
      const x = b.minX - 300 + r() * (b.maxX - b.minX + 600), z = b.minZ - 300 + r() * (b.maxZ - b.minZ + 600);
      if (t.distToCenterline(x, z) < t.sidewalkOuter + 3) continue;
      if (!this._clearTree(x, z, 4)) continue;
      spots.push([x, t.groundHeight(x, z), z]);
    }
    // street trees along the sidewalk get grates; the rest stand in soil circles
    const tr = mulberry32(911);
    const trees = spots.map(([x, y, z], i) => {
      const near = i < nearCount, u = tr();
      return { x, y, z, s: 0.78 + tr() * 0.38, rot: tr() * 6.28, sp: near ? (u < 0.6 ? 0 : 1) : (u < 0.4 ? 2 : u < 0.75 ? 0 : 1), hue: (tr() - 0.5) * 1.2, light: 0.82 + tr() * 0.36, grate: near, seed: tr() };
    });
    for (let k = 0; k < spots.length * 23; k++) r(); // keep the shared rng stream as before for what is built next
    this.trees = new TreeField(trees);
    this.scene.add(this.trees.group);
  }

  _clearTree(x, z, r) {
    for (const b of this.placed) if ((b.x - x) ** 2 + (b.z - z) ** 2 < (b.r + r) ** 2) return false;
    return true;
  }

  // ------------------------------------------------------------ billboards
  _buildBillboards() {
    const t = this.track, r = this.rng;
    this.signMaterials = [];
    const mats = [];
    for (let i = 0; i < AD_COUNT; i++) {
      const tex = adTexture(i);
      const m = new THREE.MeshStandardMaterial({ map: tex, emissiveMap: tex, emissive: 0xffffff, emissiveIntensity: 0.5, roughness: 0.45 });
      mats.push(m);
      this.signMaterials.push(m);
    }
    const frameMat = new THREE.MeshStandardMaterial({ color: 0x222428, metalness: 0.6, roughness: 0.5 });
    let k = 0;
    for (let s = 120; s < t.length - 60; s += 170 + r() * 120) {
      const side = r() < 0.5 ? -1 : 1;
      const p = t.pointAt(s, side * (t.wallOffset + 3.2));
      if (!this._clearTree(p.x, p.z, 4)) continue;
      const g = createBillboard(mats[k % mats.length], frameMat, { mode: ['poster', 'led', 'poster', 'trivision'][k % 4] });
      (this.billboards ||= []).push(g.userData.billboard);
      g.position.copy(p);
      // face the oncoming cars, angled toward the road
      g.rotation.y = t.yawAt(s) + Math.PI + side * 0.5;
      this.scene.add(g);
      this.placed.push({ x: p.x, z: p.z, r: 6 });
      k++;
    }
  }

  // ------------------------------------------------------------ time of day
  // t: preset name ('day' | 'sunset' | 'night'), an hour (0-24) or a lighting object
  applyTime(t) {
    const T = resolveTime(t);
    this.time = T;
    this.atmosphere.apply(T);
    const night = T.sky === 'night';
    this.city.setTime(T);
    this.track.lampMaterial.emissiveIntensity = T.lamps;
    this.track.poolMaterial.opacity = T.pools;
    this.track.poolMaterial.visible = T.pools > 0;
    this.track.roadMaterial.roughness = T.roadRough;
    for (const m of [...this.signMaterials, ...this.track.emissiveSigns]) m.emissiveIntensity = T.signs;
    this.track.crowdTexture?.setNight?.(night);
    for (const b of this.billboards || []) b.setNight(night);
    this.engine.haze = T.sky === 'sky' && (T.elevation ?? 0) > 25 && (T.clouds ?? 0) < 0.5 ? 1 : 0; // heat haze on bright days
  }

  update(dt, focus, time) {
    this.atmosphere.update(focus, time);
    PROP_TIME.value = time;
    this.trees?.update(focus, dt);
    this.track.lamps?.update(focus, dt);
    for (const b of this.billboards || []) b.update(dt);
    animateCrowd(this.track.crowdTexture, time, 0.35);
  }

  dispose() { this.engine.haze = 0; this.atmosphere.dispose(); }
}
