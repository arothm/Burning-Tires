// A race circuit inside the open-world city. The circuit follows the outline of a
// group of city blocks (planned by OpenWorld), with rounded corners through the
// intersections. While a race runs, side streets are closed with barriers,
// chevron boards mark the corners and a start gantry spans the grid.
import * as THREE from 'three';
import { Track } from './Track.js';
import { createStartGantry } from './props.js';
import { createRaceFurniture } from './raceFurniture.js';

const ARC_R = 12;
const TARGET_DIST = { easy: 3800, medium: 5000, hard: 6200 };
export const ROUTE_HALF_WIDTH = 4.5;

let STRIPE_TEX = null, CHEVRON_TEX = null;
export function stripeTexture() {
  if (STRIPE_TEX) return STRIPE_TEX;
  const c = document.createElement('canvas'); c.width = 512; c.height = 64;
  const x = c.getContext('2d');
  x.fillStyle = '#f2f2f2'; x.fillRect(0, 0, 512, 64);
  x.fillStyle = '#d61f1f';
  for (let k = -2; k < 20; k++) { x.beginPath(); x.moveTo(k * 40, 64); x.lineTo(k * 40 + 20, 64); x.lineTo(k * 40 + 52, 0); x.lineTo(k * 40 + 32, 0); x.closePath(); x.fill(); }
  STRIPE_TEX = new THREE.CanvasTexture(c); STRIPE_TEX.colorSpace = THREE.SRGBColorSpace;
  return STRIPE_TEX;
}
export function chevronTexture() {
  if (CHEVRON_TEX) return CHEVRON_TEX;
  const c = document.createElement('canvas'); c.width = 512; c.height = 128;
  const x = c.getContext('2d');
  x.fillStyle = '#101010'; x.fillRect(0, 0, 512, 128);
  x.fillStyle = '#ffd21a';
  for (let k = 0; k < 4; k++) {
    const ox = 40 + k * 120;
    x.beginPath(); x.moveTo(ox, 14); x.lineTo(ox + 40, 14); x.lineTo(ox + 90, 64); x.lineTo(ox + 40, 114); x.lineTo(ox, 114); x.lineTo(ox + 50, 64); x.closePath(); x.fill();
  }
  x.strokeStyle = '#ffd21a'; x.lineWidth = 6; x.strokeRect(3, 3, 506, 122);
  CHEVRON_TEX = new THREE.CanvasTexture(c); CHEVRON_TEX.colorSpace = THREE.SRGBColorSpace;
  return CHEVRON_TEX;
}

export class RaceRoute {
  constructor(world, plan, event) {
    this.world = world;
    this.plan = plan;
    this.event = event;
    this.sky = !!plan.sky;
    this._buildPath();
  }

  // ------------------------------------------------------------ centre line
  _buildPath() {
    const W = this.world, loop = this.plan.loop, n = loop.length;
    const P = loop.map(([i, j]) => W.nodePos(i, j));
    const dir = (a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], l = Math.hypot(dx, dz); return [dx / l, dz / l, l]; };
    this.nodes = [];
    const keys = [];
    for (let k = 0; k < n; k++) {
      const a = P[(k - 1 + n) % n], b = P[k], c = P[(k + 1) % n];
      const din = dir(a, b), dout = dir(b, c);
      const corner = din[0] * dout[0] + din[1] * dout[1] < 0.5;
      this.nodes.push({ node: loop[k], p: b, din, dout, corner });
      if (!corner) continue;
      const r = Math.min(ARC_R, din[2] / 2 - 1, dout[2] / 2 - 1);
      // arc tangent to both centre lines: A = P - din*r, B = P + dout*r, centre O = A + dout*r
      const Ax = b[0] - din[0] * r, Az = b[1] - din[1] * r;
      const Ox = Ax + dout[0] * r, Oz = Az + dout[1] * r;
      const ux = Ax - Ox, uz = Az - Oz, vx = din[0] * r, vz = din[1] * r;
      for (let s = 0; s <= 10; s++) {
        const ph = (s / 10) * Math.PI / 2;
        keys.push([Ox + ux * Math.cos(ph) + vx * Math.sin(ph), Oz + uz * Math.cos(ph) + vz * Math.sin(ph)]);
      }
    }
    // densify the straights
    const pts = [];
    for (let k = 0; k < keys.length; k++) {
      const a = keys[k], b = keys[(k + 1) % keys.length];
      const l = Math.hypot(b[0] - a[0], b[1] - a[1]);
      const m = Math.max(1, Math.ceil(l / 4));
      for (let s = 0; s < m; s++) pts.push([a[0] + (b[0] - a[0]) * s / m, a[1] + (b[1] - a[1]) * s / m]);
    }
    // start line: on the start street, short of the next intersection
    const e = this.plan.start?.edge ?? 0;
    const A = P[e], B = P[(e + 1) % n];
    const [dx, dz, len] = dir(A, B);
    const along = loop[e][0] === loop[(e + 1) % n][0] ? 'z' : 'x';
    const crossW = along === 'z' ? W.zLines[loop[(e + 1) % n][1]].w : W.xLines[loop[(e + 1) % n][0]].w;
    const back = Math.min(crossW / 2 + 16, len * 0.4);
    const sx = B[0] - dx * back, sz = B[1] - dz * back;
    let si = 0, bd = Infinity;
    pts.forEach((p, i) => { const d = (p[0] - sx) ** 2 + (p[1] - sz) ** 2; if (d < bd) { bd = d; si = i; } });
    const ordered = pts.slice(si).concat(pts.slice(0, si));
    const S = W.sky;
    this.points = ordered.map(([x, z]) => {
      const onSky = this.sky && Math.abs(z - S.z) < 0.5 && x > S.xw0 && x < S.xe0;
      return [x, z, onSky ? W.skyH(x) : W.groundH(x, z)];
    });
    this.startWidth = along === 'z' ? W.xLines[loop[e][0]].w : W.zLines[loop[e][1]].w;
    let L = 0;
    for (let k = 0; k < this.points.length; k++) {
      const a = this.points[k], b = this.points[(k + 1) % this.points.length];
      L += Math.hypot(b[0] - a[0], b[1] - a[1]);
    }
    this.length = L;
    this.laps = Math.max(1, Math.min(5, Math.round(TARGET_DIST[this.event.diff] / L)));
    this.corners = this.nodes.filter((nd) => nd.corner).length;
    this.preview = this.points.filter((_, i) => i % 3 === 0).map((p) => [p[0], p[1]]);
    const R = W.river;
    this.bridges = this.points.some((pt) => pt[1] > R.w0 && pt[1] < R.w1);
  }

  get track() {
    if (!this._track) {
      this._track = new Track(this.points, { divisions: this.points.length * 4, cornerFactor: 1.05 });
      this._track.halfWidth = ROUTE_HALF_WIDTH;
    }
    return this._track;
  }

  // world position + heading at distance s with a lateral offset (positive = right)
  placement(s, lateral = 0) {
    const T = this.track;
    const p = T.pointAt(s, lateral);
    const yaw = T.yawAt(s);
    const W = this.world, S = W.sky;
    const onSky = this.sky && Math.abs(p.z - S.z) < 6.6 && p.x > S.xw0 + 2 && p.x < S.xe0 - 2 && W.skyH(p.x) > 0.3;
    return { x: p.x, z: p.z, yaw, layer: onSky ? 1 : -1 };
  }

  // ------------------------------------------------------------ race furniture
  _furniture() {
    const W = this.world, S = W.sky;
    const barriers = [], chevrons = [];
    const n = this.nodes.length;
    for (let k = 0; k < n; k++) {
      const nd = this.nodes[k];
      const [i, j] = nd.node;
      if (this.sky && j === W.jb && i > S.i0 && i < S.i1) continue; // under the skyway
      const prev = this.nodes[(k - 1 + n) % n].node, next = this.nodes[(k + 1) % n].node;
      const used = [[Math.sign(prev[0] - i), Math.sign(prev[1] - j)], [Math.sign(next[0] - i), Math.sign(next[1] - j)]];
      const [cx, cz] = nd.p;
      for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
        if (used.some((u) => u[0] === dx && u[1] === dz)) continue;
        const exists = dx ? W.roadOpen('x', j, dx > 0 ? i : i - 1) : W.roadOpen('z', i, dz > 0 ? j : j - 1);
        if (!exists) continue;
        const wl = dx ? W.zLines[j].w : W.xLines[i].w; // closed road
        const wc = dx ? W.xLines[i].w : W.zLines[j].w; // road through the node
        const bx = cx + dx * (wc / 2 + 0.9), bz = cz + dz * (wc / 2 + 0.9);
        barriers.push({ x: bx, z: bz, len: wl + 1.2, alongZ: !!dx, side: [dx, dz] });
      }
      if (nd.corner) {
        const din = nd.din, dout = nd.dout;
        const right = Math.abs(dout[0] - -din[1]) < 0.1 && Math.abs(dout[1] - din[0]) < 0.1;
        const wc = din[1] !== 0 ? W.zLines[j].w : W.xLines[i].w;
        const wl = din[1] !== 0 ? W.xLines[i].w : W.zLines[j].w;
        chevrons.push({ x: cx + din[0] * (wc / 2 + 1.5), z: cz + din[1] * (wc / 2 + 1.5), yaw: Math.atan2(-din[0], -din[1]), w: Math.min(12, wl - 2), right });
      }
    }
    if (this.sky) {
      // close the street lanes beside the ramps so the only way on is up
      for (const x of [S.xw0 + 2, S.xe0 - 2]) {
        for (const s of [-1, 1]) {
          const z0 = S.z + s * 6.7, z1 = S.z + s * (W.zLines[W.jb].w / 2 + 0.6);
          barriers.push({ x, z: (z0 + z1) / 2, len: Math.abs(z1 - z0), alongZ: true });
        }
      }
    }
    return { barriers, chevrons };
  }

  _buildGroup() {
    const W = this.world, T = this.track;
    const g = new THREE.Group();
    const { barriers, chevrons } = this._furniture();
    this.solids = barriers.map((b) => (b.alongZ
      ? { x0: b.x - 0.35, x1: b.x + 0.35, z0: b.z - b.len / 2, z1: b.z + b.len / 2 }
      : { x0: b.x - b.len / 2, x1: b.x + b.len / 2, z0: b.z - 0.35, z1: b.z + 0.35 }));
    // barriers, tyre walls, chevrons, cones, marshal post, start line and grid (raceFurniture.js)
    const gh = (x, z) => W.groundH(x, z);
    const cones = [];
    for (const b of barriers) {
      if (!b.side) continue; // skyway lane closures get no cones
      const [dx, dz] = b.side;
      for (const t of [-0.3, 0.3]) {
        const x = b.x - dx * 1.5 + (b.alongZ ? 0 : b.len * t), z = b.z - dz * 1.5 + (b.alongZ ? b.len * t : 0);
        cones.push({ x, y: gh(x, z), z });
      }
    }
    const yaw0 = T.yawAt(0), p0 = T.pointAt(0);
    const lat = this.startWidth / 2 + 2.6, mx = p0.x + Math.cos(yaw0) * lat, mz = p0.z - Math.sin(yaw0) * lat;
    const slots = [], numbers = [], rubber = [];
    for (let k = 0; k < 8; k++) {
      const ss = T.length - T.gridS(k) + 2.6, l = T.gridLateral(k);
      const pp = T.pointAt(ss, l), pn = T.pointAt(ss - 1.0, l);
      slots.push({ x: pp.x, y: pp.y, z: pp.z, yaw: T.yawAt(ss) });
      numbers.push({ x: pn.x, y: pn.y, z: pn.z, yaw: T.yawAt(ss - 1.0) });
    }
    for (const l of [-3.4, 3.4]) for (const d of [-0.8, 0.8]) {
      const sr = T.length - 6, pr = T.pointAt(sr, l + d);
      rubber.push({ x: pr.x, y: pr.y, z: pr.z, yaw: T.yawAt(sr), len: 24, r0: Math.floor(Math.abs(l * 97 + d * 300)) % 900 });
    }
    this.furn = createRaceFurniture({
      type: this.event?.diff === 'easy' ? 'water' : 'concrete',
      barriers: barriers.map((b) => ({ ...b, y: gh(b.x, b.z) })),
      chevrons: chevrons.map((c) => ({ ...c, y: gh(c.x, c.z) })),
      tyreWalls: chevrons.map((c) => {
        const fx = -Math.sin(c.yaw), fz = -Math.cos(c.yaw), x = c.x + fx * 1.0, z = c.z + fz * 1.0; // behind the boards
        return { x, y: gh(x, z), z, yaw: c.yaw, len: Math.min(c.w, 3.9), rows: 2 };
      }),
      cones,
      marshals: [{ x: mx, y: gh(mx, mz), z: mz, yaw: yaw0 - Math.PI / 2 }],
      start: { x: p0.x, y: p0.y, z: p0.z, yaw: yaw0, width: this.startWidth, slots, numbers, rubber },
    });
    g.add(this.furn.group);
    const gantry = createStartGantry(this.startWidth + 1.4);
    gantry.group.position.copy(p0);
    gantry.group.rotation.y = T.yawAt(0);
    g.add(gantry.group);
    this.gantry = gantry;
    this.group = g;
  }

  setStartLights(n, green = false) { this.gantry?.setLights(n, green); }

  setNight(night) {
    if (this.gantry) this.gantry.bannerMat.emissiveIntensity = night ? 1.8 : 0.4; // floodlights follow
    this.furn?.setNight(night);
  }

  // per frame while the race runs: contacts (barrier jolts, cones), debris, retroreflection
  // cars: [{pos, vel}], eye: camera position, src: headlight position (the player's car)
  update(dt, cars, eye, src) { this.furn?.update(dt, cars, eye, src); }
  setFlag(i) { this.furn?.setFlag(i); }

  // put the furniture into the world (barriers become solid)
  show(scene) {
    if (!this.group) this._buildGroup();
    this.setStartLights(0);
    scene.add(this.group);
    if (!this.solidsOn) { for (const b of this.solids) this.world.addSolid(b); this.solidsOn = true; }
  }

  // remove the barriers but keep the gantry (used once the race is over)
  openStreets() {
    if (this.solidsOn) { for (const b of this.solids) this.world.removeSolid(b); this.solidsOn = false; }
    this.furn?.setClosed(false);
  }

  hide(scene) {
    this.openStreets();
    if (this.group) {
      scene.remove(this.group);
      this.furn?.reset();
      this.furn?.setClosed(true);
    }
  }
}
