import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { roadTextures, ROAD_TEX_LEN, runoffTextures, grassTextures, checkerTexture } from '../core/textures.js';
import { createStartGantry } from './props.js';
import { buildGrandstand } from './grandstand.js';
import { LampField } from './lamps.js';
import { patchAsphalt, racingData, kerbTextures, barrierTextures, chainLinkTexture, pavingTextures, patchGraniteEdge } from './trackSurface.js';

export const ROAD_WIDTH = 16;
export const RUNOFF = 1.8;

// Street circuit control points: [x, z, elevation]
export const CIRCUIT = [
  [0, 0, 0], [0, -300, 0], [20, -420, 0], [110, -470, 2], [260, -460, 6], [380, -520, 10],
  [470, -640, 12], [600, -660, 10], [700, -580, 6], [720, -440, 3], [660, -330, 0], [560, -280, 0],
  [520, -180, 0], [600, -80, 0], [700, 20, 2], [700, 160, 6], [620, 260, 8], [480, 300, 8],
  [340, 240, 5], [240, 300, 2], [120, 300, 0], [30, 220, 0], [0, 120, 0],
];

export class Track {
  // cornerFactor: how much the AI can open a corner up with its racing line (1 = none)
  constructor(points = CIRCUIT, { divisions = 200, cornerFactor = 0.82 } = {}) {
    this.cornerFactor = cornerFactor;
    this.halfWidth = ROAD_WIDTH / 2;
    this.wallOffset = this.halfWidth + RUNOFF;
    const curve = new THREE.CatmullRomCurve3(points.map((p) => new THREE.Vector3(p[0], p[2], p[1])), true, 'centripetal');
    curve.arcLengthDivisions = divisions;
    this.curve = curve;
    this.length = curve.getLength();
    const N = Math.round(this.length / 2);
    this.N = N;
    this.spacing = this.length / N;
    const pts = curve.getSpacedPoints(N);
    this.px = new Float32Array(N + 1); this.py = new Float32Array(N + 1); this.pz = new Float32Array(N + 1);
    this.tx = new Float32Array(N + 1); this.tz = new Float32Array(N + 1);
    this.rx = new Float32Array(N + 1); this.rz = new Float32Array(N + 1);
    this.yaw = new Float32Array(N + 1); this.curv = new Float32Array(N + 1);
    for (let i = 0; i <= N; i++) {
      const p = pts[i % N];
      this.px[i] = p.x; this.py[i] = p.y; this.pz[i] = p.z;
    }
    for (let i = 0; i <= N; i++) {
      const a = (i - 1 + N) % N, b = (i + 1) % N;
      let dx = this.px[b] - this.px[a], dz = this.pz[b] - this.pz[a];
      const l = Math.hypot(dx, dz); dx /= l; dz /= l;
      this.tx[i] = dx; this.tz[i] = dz;
      this.rx[i] = -dz; this.rz[i] = dx;
      this.yaw[i] = Math.atan2(dx, dz);
    }
    const raw = new Float32Array(N);
    for (let i = 0; i < N; i++) {
      let d = this.yaw[(i + 1) % N] - this.yaw[(i - 1 + N) % N];
      while (d > Math.PI) d -= Math.PI * 2;
      while (d < -Math.PI) d += Math.PI * 2;
      raw[i] = d / (2 * this.spacing);
    }
    for (let i = 0; i < N; i++) {
      let s = 0;
      for (let k = -4; k <= 4; k++) s += raw[(i + k + N) % N];
      this.curv[i] = s / 9;
    }
    this.curv[N] = this.curv[0];
    this._buildHash();
  }

  // ------------------------------------------------------------ spatial queries
  _buildHash() {
    this.cell = 32;
    this.hash = new Map();
    for (let i = 0; i < this.N; i++) {
      const k = this._key(Math.floor(this.px[i] / this.cell), Math.floor(this.pz[i] / this.cell));
      if (!this.hash.has(k)) this.hash.set(k, []);
      this.hash.get(k).push(i);
    }
  }
  _key(cx, cz) { return cx * 100003 + cz; }

  nearestIndex(x, z, maxRings = 6) {
    const cx = Math.floor(x / this.cell), cz = Math.floor(z / this.cell);
    let best = -1, bestD = Infinity;
    for (let ring = 0; ring <= maxRings; ring++) {
      for (let ix = -ring; ix <= ring; ix++) for (let iz = -ring; iz <= ring; iz++) {
        if (Math.max(Math.abs(ix), Math.abs(iz)) !== ring) continue;
        const list = this.hash.get(this._key(cx + ix, cz + iz));
        if (!list) continue;
        for (const i of list) {
          const d = (this.px[i] - x) ** 2 + (this.pz[i] - z) ** 2;
          if (d < bestD) { bestD = d; best = i; }
        }
      }
      if (best >= 0 && ring >= 1) break;
    }
    if (best < 0) {
      for (let i = 0; i < this.N; i++) {
        const d = (this.px[i] - x) ** 2 + (this.pz[i] - z) ** 2;
        if (d < bestD) { bestD = d; best = i; }
      }
    }
    return best;
  }

  distToCenterline(x, z) {
    const i = this.nearestIndex(x, z, 8);
    return Math.hypot(this.px[i] - x, this.pz[i] - z);
  }

  // Projects a world point onto the track. `hint` is the last known sample index.
  project(x, z, hint = -1, out = {}) {
    const N = this.N;
    let best = -1, bestD = Infinity;
    if (hint < 0) best = this.nearestIndex(x, z);
    else {
      for (let k = -30; k <= 30; k++) {
        const i = (hint + k + N) % N;
        const d = (this.px[i] - x) ** 2 + (this.pz[i] - z) ** 2;
        if (d < bestD) { bestD = d; best = i; }
      }
      if (bestD > 60 * 60) best = this.nearestIndex(x, z);
    }
    let seg = best, segT = 0, segD = Infinity;
    for (const j of [(best - 1 + N) % N, best]) {
      const ax = this.px[j], az = this.pz[j], bx = this.px[j + 1], bz = this.pz[j + 1];
      const abx = bx - ax, abz = bz - az;
      let t = ((x - ax) * abx + (z - az) * abz) / (abx * abx + abz * abz);
      t = Math.max(0, Math.min(1, t));
      const d = (ax + abx * t - x) ** 2 + (az + abz * t - z) ** 2;
      if (d < segD) { segD = d; seg = j; segT = t; }
    }
    const j = seg, t = segT;
    const cx = this.px[j] + (this.px[j + 1] - this.px[j]) * t;
    const cz = this.pz[j] + (this.pz[j + 1] - this.pz[j]) * t;
    const rx = this.rx[j] + (this.rx[j + 1] - this.rx[j]) * t;
    const rz = this.rz[j] + (this.rz[j + 1] - this.rz[j]) * t;
    const rl = Math.hypot(rx, rz);
    out.index = j; out.t = t;
    out.s = (j + t) * this.spacing;
    out.rx = rx / rl; out.rz = rz / rl;
    out.tx = out.rz; out.tz = -out.rx;
    out.lateral = (x - cx) * out.rx + (z - cz) * out.rz;
    out.height = this.py[j] + (this.py[j + 1] - this.py[j]) * t;
    out.curv = this.curv[j];
    return out;
  }

  wrapS(s) { return ((s % this.length) + this.length) % this.length; }

  // Position on the track at distance s with lateral offset (positive = right)
  pointAt(s, lateral = 0, out = new THREE.Vector3()) {
    s = this.wrapS(s);
    const f = s / this.spacing, i = Math.min(this.N - 1, Math.floor(f)), t = f - i;
    const rx = this.rx[i] + (this.rx[i + 1] - this.rx[i]) * t;
    const rz = this.rz[i] + (this.rz[i + 1] - this.rz[i]) * t;
    out.set(
      this.px[i] + (this.px[i + 1] - this.px[i]) * t + rx * lateral,
      this.py[i] + (this.py[i + 1] - this.py[i]) * t,
      this.pz[i] + (this.pz[i + 1] - this.pz[i]) * t + rz * lateral,
    );
    return out;
  }

  yawAt(s) {
    s = this.wrapS(s);
    const i = Math.min(this.N - 1, Math.floor(s / this.spacing));
    return this.yaw[i];
  }

  curvatureAt(s) {
    s = this.wrapS(s);
    return this.curv[Math.min(this.N - 1, Math.floor(s / this.spacing))];
  }

  // ------------------------------------------------------------ geometry helpers
  // Sweeps a 2D profile ([outward, up] pairs) along the track.
  // side: +1 right, -1 left, 0 = centred (outward = right).
  sweep(profile, { side = 1, offset = 0, range = null, hard = true, uv }) {
    const N = this.N;
    const idx = range || Array.from({ length: N + 1 }, (_, i) => i);
    const segs = [];
    let plen = 0;
    const cum = [0];
    for (let k = 0; k < profile.length - 1; k++) {
      plen += Math.hypot(profile[k + 1][0] - profile[k][0], profile[k + 1][1] - profile[k][1]);
      cum.push(plen);
    }
    const pos = [], uvs = [], index = [];
    const sgn = side === 0 ? 1 : side;
    const ringSize = hard ? (profile.length - 1) * 2 : profile.length;
    for (let r = 0; r < idx.length; r++) {
      const i = idx[r];
      const dist = r === idx.length - 1 && idx[r] === N ? this.length : i * this.spacing;
      const pushPt = (k) => {
        const lat = sgn * (offset + profile[k][0]);
        pos.push(this.px[i] + this.rx[i] * lat, this.py[i] + profile[k][1], this.pz[i] + this.rz[i] * lat);
        uvs.push(...uv(dist, cum[k] / plen, cum[k], profile[k][0]));
      };
      if (hard) for (let k = 0; k < profile.length - 1; k++) { pushPt(k); pushPt(k + 1); }
      else for (let k = 0; k < profile.length; k++) pushPt(k);
    }
    for (let r = 0; r < idx.length - 1; r++) {
      const steps = hard ? profile.length - 1 : profile.length - 1;
      for (let k = 0; k < steps; k++) {
        const ka = hard ? k * 2 : k, kb = hard ? k * 2 + 1 : k + 1;
        const a = r * ringSize + ka, d = r * ringSize + kb;
        const b = (r + 1) * ringSize + ka, c = (r + 1) * ringSize + kb;
        if (sgn > 0) index.push(a, d, b, b, d, c);
        else index.push(a, b, d, b, c, d);
      }
    }
    segs.length = 0;
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
    g.setIndex(index);
    g.computeVertexNormals();
    return g;
  }

  // ------------------------------------------------------------ scene construction
  build(scene) {
    const group = new THREE.Group();
    group.name = 'track';
    this.group = group;

    this._buildRoad(group);
    this._buildCurbs(group);
    this._buildBarriers(group);
    this._buildSidewalks(group);
    this._buildStart(group);
    this._buildLamps(group);
    this._buildGrandstand(group);
    this._buildTerrain(group);
    scene.add(group);
  }

  _buildRoad(group) {
    const hw = this.halfWidth;
    // road surface
    const rt = roadTextures(ROAD_WIDTH);
    this.roadMaterial = new THREE.MeshStandardMaterial({
      map: rt.map, roughnessMap: rt.roughnessMap, normalMap: rt.normalMap,
      normalScale: new THREE.Vector2(0.6, 0.6), roughness: 1, metalness: 0,
    });
    const roadGeo = this.sweep([[-hw, 0], [0, 0], [hw, 0]], {
      side: 0, hard: false, uv: (d, t) => [t, d / ROAD_TEX_LEN],
    });
    // racing line + braking zones per ring (3 vertices across) for the asphalt shader
    const RD = (this.racing = racingData(this)), race = new Float32Array(roadGeo.attributes.position.count * 2);
    for (let i = 0; i <= this.N; i++) for (let k = 0; k < 3; k++) { race[(i * 3 + k) * 2] = RD.line[i % this.N]; race[(i * 3 + k) * 2 + 1] = RD.brake[i % this.N]; }
    roadGeo.setAttribute('aRace', new THREE.BufferAttribute(race, 2));
    this.asphalt = patchAsphalt(this.roadMaterial, { width: ROAD_WIDTH, texLen: ROAD_TEX_LEN });
    const road = new THREE.Mesh(roadGeo, this.roadMaterial);
    road.receiveShadow = true;
    group.add(road);

    // concrete run-off strips
    const ro = runoffTextures();
    const runoffMat = new THREE.MeshStandardMaterial({ map: ro.map, normalMap: ro.normalMap, roughness: 0.9 });
    for (const side of [-1, 1]) {
      const m = new THREE.Mesh(this.sweep([[0, -0.005], [RUNOFF + 0.2, -0.005]], {
        side, offset: hw, uv: (d, t, c, lat) => [lat / 3, d / 3],
      }), runoffMat);
      m.receiveShadow = true;
      group.add(m);
    }

  }

  _buildCurbs(group) {
    const kt = kerbTextures();
    const mat = new THREE.MeshStandardMaterial({ map: kt.map, normalMap: kt.normalMap, roughness: 0.55 });
    const hw = this.halfWidth;
    const N = this.N;
    // find runs of high curvature
    const flags = [];
    for (let i = 0; i < N; i++) flags.push(Math.abs(this.curv[i]) > 1 / 140);
    let i = 0;
    const runs = [];
    while (i < N) {
      if (flags[i]) {
        let j = i;
        while (j < N && flags[j]) j++;
        if (j - i > 6) runs.push([Math.max(0, i - 6), Math.min(N, j + 6)]);
        i = j;
      } else i++;
    }
    for (const [a, b] of runs) {
      const range = [];
      for (let k = a; k <= b; k++) range.push(k);
      for (const side of [-1, 1]) {
        // sawtooth rumble profile: ridges across the kerb top, ramped at both edges
        const prof = [[-1.1, 0.0], [-0.9, 0.065], [-0.65, 0.04], [-0.4, 0.07], [-0.15, 0.04], [0.2, 0.065], [0.4, 0.0]];
        const m = new THREE.Mesh(this.sweep(prof, { side, offset: hw, range, hard: false, uv: (d, t) => [t, d / 2] }), mat);
        m.receiveShadow = true;
        group.add(m);
      }
    }
  }

  _buildBarriers(group) {
    const bt = barrierTextures();
    const mat = new THREE.MeshStandardMaterial({ map: bt.map, roughness: 0.85, normalMap: bt.normalMap });
    this.barrierMaterial = mat;
    const prof = [[0, -0.4], [0, 0.08], [0.12, 0.32], [0.2, 1.0], [0.45, 1.0], [0.53, 0.32], [0.65, 0.08], [0.65, -0.4]];
    for (const side of [-1, 1]) {
      const m = new THREE.Mesh(this.sweep(prof, { side, offset: this.wallOffset, uv: (d, t) => [d / 16, Math.min(1, t * 1.25)] }), mat);
      m.castShadow = true; m.receiveShadow = true;
      group.add(m);
    }
    // catch fence + posts
    const fence = chainLinkTexture();
    const fmat = new THREE.MeshStandardMaterial({ map: fence, alphaTest: 0.4, alphaToCoverage: true, side: THREE.DoubleSide, metalness: 0.75, roughness: 0.32, color: 0xc8cdd2 });
    // post with a top bracket leaning toward the track (catches debris over the fence)
    const postGeo = mergeGeometries([
      new THREE.CylinderGeometry(0.06, 0.06, 3.2, 6, 1, true).translate(0, 1.6, 0),
      new THREE.BoxGeometry(0.05, 0.7, 0.05).translate(0, 0.35, 0).rotateZ(0.55).translate(0, 3.15, 0),
    ].map((g) => g.toNonIndexed()));
    const postMat = new THREE.MeshStandardMaterial({ color: 0x8a8f94, metalness: 0.8, roughness: 0.35 });
    const postCount = Math.ceil(this.length / 6) * 2;
    const posts = new THREE.InstancedMesh(postGeo, postMat, postCount);
    const m4 = new THREE.Matrix4();
    let pc = 0;
    for (const side of [-1, 1]) {
      const g = this.sweep([[0, 1.0], [0, 4.2]], { side, offset: this.wallOffset + 0.33, uv: (d, t, c) => [d / 1.2, c / 1.2] });
      const m = new THREE.Mesh(g, fmat);
      group.add(m);
      for (let s = 0; s < this.length - 3; s += 6) {
        const p = this.pointAt(s, side * (this.wallOffset + 0.33));
        const i = Math.round(s / this.spacing) % this.N;
        m4.makeRotationY(Math.atan2(-side * this.rz[i], side * this.rx[i])).setPosition(p.x, p.y + 1.0, p.z); // bracket leans over the track
        posts.setMatrixAt(pc++, m4);
      }
    }
    posts.count = pc;
    posts.castShadow = true;
    group.add(posts);
    // top rail
    const railMat = postMat;
    for (const side of [-1, 1]) {
      const g = this.sweep([[-0.04, 4.15], [0.04, 4.15], [0.04, 4.23], [-0.04, 4.23], [-0.04, 4.15]], {
        side, offset: this.wallOffset + 0.33, uv: () => [0, 0],
      });
      group.add(new THREE.Mesh(g, railMat));
    }
  }

  _buildSidewalks(group) {
    const sw = pavingTextures();
    const mat = new THREE.MeshStandardMaterial({ map: sw.map, normalMap: sw.normalMap, normalScale: new THREE.Vector2(0.7, 0.7), roughness: 0.85 });
    patchGraniteEdge(mat, 2.36); // the last 0.28 m before the drop: a granite kerb edge
    const o = this.wallOffset + 0.65;
    const prof = [[0, 0.15], [5, 0.15], [5.05, 0.05], [5.1, -2.5]];
    for (const side of [-1, 1]) {
      const m = new THREE.Mesh(this.sweep(prof, { side, offset: o, uv: (d, t, c, lat) => [lat / 2, d / 2] }), mat);
      m.receiveShadow = true;
      group.add(m);
    }
    this.sidewalkOuter = o + 5;
  }

  _buildStart(group) {
    const hw = this.halfWidth;
    // checkered line
    const chk = checkerTexture(16, 2);
    const lineGeo = new THREE.PlaneGeometry(ROAD_WIDTH, 1.6);
    lineGeo.rotateX(-Math.PI / 2);
    const line = new THREE.Mesh(lineGeo, new THREE.MeshStandardMaterial({ map: chk, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -2 }));
    const p0 = this.pointAt(0);
    line.position.set(p0.x, p0.y + 0.012, p0.z);
    line.rotation.y = this.yawAt(0);
    line.receiveShadow = true;
    group.add(line);

    // grid slots
    const slotMat = new THREE.MeshBasicMaterial({ color: 0xdddddd, polygonOffset: true, polygonOffsetFactor: -2, transparent: true, opacity: 0.85 });
    const bar = new THREE.PlaneGeometry(3.2, 0.25); bar.rotateX(-Math.PI / 2);
    for (let k = 0; k < 8; k++) {
      const s = this.length - this.gridS(k) + 2.6;
      const p = this.pointAt(s, this.gridLateral(k));
      const m = new THREE.Mesh(bar, slotMat);
      m.position.set(p.x, p.y + 0.013, p.z); m.rotation.y = this.yawAt(s);
      group.add(m);
    }

    // gantry
    const span = (this.wallOffset + 1.6) * 2;
    const g = createStartGantry(span);
    g.group.position.copy(p0); g.group.rotation.y = this.yawAt(0);
    this.emissiveSigns = [g.bannerMat];
    this.gantry = g;
    group.add(g.group);
    this.setStartLights(0);
  }

  setStartLights(n, green = false) {
    if (this.gantry) this.gantry.setLights(n, green);
  }

  gridS(k) { return 10 + k * 9; }
  gridLateral(k) { return k % 2 ? 3.4 : -3.4; }

  _buildLamps(group) {
    const spacing = 42;
    const n = Math.floor(this.length / spacing);
    this.lampPositions = [];
    const spots = [];
    for (let k = 0; k < n; k++) {
      const s = k * spacing + 20;
      const side = k % 2 ? 1 : -1;
      const p = this.pointAt(s, side * (this.wallOffset + 1.3));
      // arm points toward the road: local +Z of lamp -> -side * right
      const yaw = this.yawAt(s) + (side > 0 ? -Math.PI / 2 : Math.PI / 2);
      const pp = this.pointAt(s, side * (this.wallOffset + 1.3 - 2.6));
      this.lampPositions.push(new THREE.Vector3(pp.x, pp.y + 8.7, pp.z));
      spots.push({ x: p.x, y: p.y, z: p.z, yaw, poolY: pp.y + 0.02, type: 1, failing: k % 23 === 11 });
    }
    // circuit floodlights: sodium lanterns
    this.lamps = new LampField(spots);
    this.lampMaterial = this.lamps.lampMaterial;
    this.poolMaterial = this.lamps.poolMaterial;
    group.add(this.lamps.group);
  }

  _buildGrandstand(group, s0 = 60, len = 120) {
    // stepped grandstand along the main straight (left side, facing the road): see grandstand.js
    const G = buildGrandstand(this, group, s0, len);
    this.crowdTexture = G.ctl; // animateCrowd(this.crowdTexture, time, excitement) drives it
    this.grandstand = { s0, len, side: -1, depth: G.depth };
  }

  _buildTerrain(group) {
    let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
    for (let i = 0; i < this.N; i++) {
      minX = Math.min(minX, this.px[i]); maxX = Math.max(maxX, this.px[i]);
      minZ = Math.min(minZ, this.pz[i]); maxZ = Math.max(maxZ, this.pz[i]);
    }
    const margin = 900;
    const w = maxX - minX + margin * 2, d = maxZ - minZ + margin * 2;
    const segX = 140, segZ = 140;
    const g = new THREE.PlaneGeometry(w, d, segX, segZ);
    g.rotateX(-Math.PI / 2);
    g.translate((minX + maxX) / 2, 0, (minZ + maxZ) / 2);
    const pos = g.attributes.position;
    for (let i = 0; i < pos.count; i++) {
      const x = pos.getX(i), z = pos.getZ(i);
      const j = this.nearestIndex(x, z, 4);
      const dist = Math.hypot(this.px[j] - x, this.pz[j] - z);
      const blend = Math.min(1, Math.max(0, (dist - 30) / 400));
      pos.setY(i, this.py[j] * (1 - blend * 0.8) - 0.3 - blend * 2);
    }
    g.computeVertexNormals();
    const gt = grassTextures();
    gt.map.repeat.set(w / 12, d / 12); gt.normalMap.repeat.set(w / 12, d / 12);
    const mat = new THREE.MeshStandardMaterial({ map: gt.map, normalMap: gt.normalMap, roughness: 0.95 });
    const m = new THREE.Mesh(g, mat);
    m.receiveShadow = true;
    group.add(m);
    this.bounds = { minX, maxX, minZ, maxZ };
    this.terrain = m;
  }

  groundHeight(x, z) {
    const j = this.nearestIndex(x, z, 4);
    const dist = Math.hypot(this.px[j] - x, this.pz[j] - z);
    const blend = Math.min(1, Math.max(0, (dist - 30) / 400));
    return this.py[j] * (1 - blend * 0.8) - 0.3 - blend * 2;
  }
}
