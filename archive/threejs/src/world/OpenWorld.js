// Open-world city: a procedural street grid with downtown towers, parks, lamps
// and trees, a river crossed by bridges, an elevated skyway above the central
// boulevard, and the career locations (race events, garages, dealers, tuning
// shops). Also acts as the "track" for vehicle physics: ground heights (bridges
// and skyway ramps), solid city blocks and a two-level road on the skyway.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { markReflective } from '../core/TracedLighting.js';
import { buildCityMeshes } from './buildings.js';
import { buildSkyway } from './skyway.js';
import { createMarker } from './marker.js';
import { parkLayout, treeClear, buildParkMask, parkLawnMaterial, createGrassField, buildParkFurniture, createFountains, createPigeons } from './park.js';
import { riverUniforms, createWater, stainedConcrete, quayMaterial, quayStairs, bollards, archSteelMaterial, detailSteelMaterial, createDebris, createBoat, createGulls, RiverFX } from './river.js';
import { World } from './World.js';
import { Atmosphere, lightingAt } from './Atmosphere.js';
import {
  roadTextures, ROAD_TEX_LEN, sidewalkTextures, grassTextures, concreteTextures, mulberry32,
  barrierTexture, radialSprite,
} from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { LampField } from './lamps.js';
import { TreeField } from './trees.js';
import { EVENTS, DEALERS, DIFFICULTIES } from '../game/Career.js';
import { RaceRoute } from './RaceRoute.js';

export const MAP_HALF = 1200;
const ROAD = 16, AVENUE = 24, PERIM = 22, BOULEVARD = 36;
const CURB = 0.16;
const SIDEWALK = 4.5;
// skyway (elevated expressway over the boulevard)
export const SKY_H = 8.5;
export const SKY_ROAD = 6.0; // drivable half-width on the deck
const SKY_HW = 6.6; // outer half-width (parapets included)
const SKY_CLEAR = 4.6; // below this deck height the ramp is a solid wall at street level
// river and bridges
export const BRIDGE_H = 4.2;
const WATER_Y = -2.4;
const QUAY = 6;

export const LOCATION_STYLE = {
  garage: { color: '#26c6ff', icon: 'G', label: 'Garage' },
  dealer: { color: '#b45cff', icon: '$', label: 'Car dealer' },
  tuning: { color: '#ff8a1f', icon: 'T', label: 'Tuning shop' },
};
export const eventColor = (e) => DIFFICULTIES[e.diff].color;

const smoothstep = (t) => (t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t));

// ------------------------------------------------------------ canvas helpers
function iconTexture(letter, color, flag = false) {
  const c = document.createElement('canvas'); c.width = c.height = 256;
  const x = c.getContext('2d');
  x.fillStyle = 'rgba(0,0,0,0.55)'; x.beginPath(); x.arc(128, 128, 118, 0, Math.PI * 2); x.fill();
  x.lineWidth = 14; x.strokeStyle = color; x.beginPath(); x.arc(128, 128, 108, 0, Math.PI * 2); x.stroke();
  if (flag) {
    // chequered flag
    const s = 22, ox = 68, oy = 66;
    x.fillStyle = '#ddd'; x.fillRect(ox - 10, oy - 6, 8, 140);
    for (let i = 0; i < 6; i++) for (let j = 0; j < 4; j++) { x.fillStyle = (i + j) % 2 ? '#111' : '#fff'; x.fillRect(ox + i * s, oy + j * s, s, s); }
  } else {
    x.fillStyle = '#fff'; x.font = 'italic 900 140px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText(letter, 128, 136);
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace;
  return t;
}

function signTexture(title, sub, color) {
  const c = document.createElement('canvas'); c.width = 1024; c.height = 256;
  const x = c.getContext('2d');
  const g = x.createLinearGradient(0, 0, 0, 256); g.addColorStop(0, '#15161a'); g.addColorStop(1, '#050506');
  x.fillStyle = g; x.fillRect(0, 0, 1024, 256);
  x.fillStyle = color; x.fillRect(0, 0, 1024, 14); x.fillRect(0, 242, 1024, 14);
  x.fillStyle = '#fff'; x.font = 'italic 900 112px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.fillText(title.toUpperCase(), 512, 112);
  x.fillStyle = color; x.font = 'bold 44px Arial'; x.fillText(sub.toUpperCase(), 512, 200);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  return t;
}

// tileable ripple normal map for the river
function waterNormalTexture() {
  const S = 256;
  const c = document.createElement('canvas'); c.width = c.height = S;
  const x = c.getContext('2d');
  const img = x.createImageData(S, S);
  const waves = [];
  const r = mulberry32(77);
  for (let k = 0; k < 9; k++) waves.push({ fx: Math.round((r() - 0.5) * 12), fy: Math.round(1 + r() * 10), a: 0.4 + r(), p: r() * 6.28 });
  const h = (u, v) => { let s = 0; for (const w of waves) s += w.a * Math.sin((u * w.fx + v * w.fy) * Math.PI * 2 / S + w.p); return s; };
  for (let j = 0; j < S; j++) {
    for (let i = 0; i < S; i++) {
      const dx = h(i + 1, j) - h(i - 1, j), dy = h(i, j + 1) - h(i, j - 1);
      const nx = -dx * 2.2, ny = -dy * 2.2, l = Math.hypot(nx, ny, 1);
      const o = (j * S + i) * 4;
      img.data[o] = (nx / l * 0.5 + 0.5) * 255; img.data[o + 1] = (ny / l * 0.5 + 0.5) * 255; img.data[o + 2] = (1 / l * 0.5 + 0.5) * 255; img.data[o + 3] = 255;
    }
  }
  x.putImageData(img, 0, 0);
  const t = new THREE.CanvasTexture(c);
  t.wrapS = t.wrapT = THREE.RepeatWrapping;
  return t;
}

// map marker of a location: a hologram (marker.js) with ground decal, energy ring, beam, 3D icon and
// particles; the flat icon sprite is its distant LOD. label: a floating difficulty label (events).
export function createLocationMarker(type, color, label = null) {
  const kind = type === 'event' ? 'flag' : LOCATION_STYLE[type].icon;
  return createMarker(kind, color, iconTexture(type === 'event' ? '' : LOCATION_STYLE[type].icon, color, type === 'event'), label);
}

// ------------------------------------------------------------ geometry helpers
const newData = () => ({ pos: [], nor: [], uv: [], idx: [] });
function quad(d, pts, n, uvs) {
  const base = d.pos.length / 3;
  for (const p of pts) { d.pos.push(p[0], p[1], p[2]); d.nor.push(n[0], n[1], n[2]); }
  for (const u of uvs) d.uv.push(u[0], u[1]);
  d.idx.push(base, base + 1, base + 2, base, base + 2, base + 3);
}

// A straight beam along an axis whose top and bottom heights follow functions of
// the along-axis coordinate s. Across the axis it spans [a0, a1].
function ribbon(d, axis, a0, a1, s0, s1, top, bot, { step = 3, caps = true, faces = 'all' } = {}) {
  const n = Math.max(1, Math.ceil((s1 - s0) / step));
  const sideOnly = faces === 'sides';
  for (let k = 0; k < n; k++) {
    const sa = s0 + (s1 - s0) * k / n, sb = s0 + (s1 - s0) * (k + 1) / n;
    const t0 = top(sa), t1 = top(sb), b0 = bot(sa), b1 = bot(sb);
    const ua = sa / 4, ub = sb / 4;
    if (axis === 'z') {
      if (!sideOnly) {
        quad(d, [[a0, t1, sb], [a1, t1, sb], [a1, t0, sa], [a0, t0, sa]], [0, 1, 0], [[a0 / 4, ub], [a1 / 4, ub], [a1 / 4, ua], [a0 / 4, ua]]);
        quad(d, [[a0, b0, sa], [a1, b0, sa], [a1, b1, sb], [a0, b1, sb]], [0, -1, 0], [[a0 / 4, ua], [a1 / 4, ua], [a1 / 4, ub], [a0 / 4, ub]]);
      }
      quad(d, [[a1, b1, sb], [a1, b0, sa], [a1, t0, sa], [a1, t1, sb]], [1, 0, 0], [[ub, b1 / 4], [ua, b0 / 4], [ua, t0 / 4], [ub, t1 / 4]]);
      quad(d, [[a0, b0, sa], [a0, b1, sb], [a0, t1, sb], [a0, t0, sa]], [-1, 0, 0], [[ua, b0 / 4], [ub, b1 / 4], [ub, t1 / 4], [ua, t0 / 4]]);
      if (caps && k === n - 1) quad(d, [[a0, b1, sb], [a1, b1, sb], [a1, t1, sb], [a0, t1, sb]], [0, 0, 1], [[0, b1 / 4], [(a1 - a0) / 4, b1 / 4], [(a1 - a0) / 4, t1 / 4], [0, t1 / 4]]);
      if (caps && k === 0) quad(d, [[a1, b0, sa], [a0, b0, sa], [a0, t0, sa], [a1, t0, sa]], [0, 0, -1], [[0, b0 / 4], [(a1 - a0) / 4, b0 / 4], [(a1 - a0) / 4, t0 / 4], [0, t0 / 4]]);
    } else {
      if (!sideOnly) {
        quad(d, [[sa, t0, a1], [sb, t1, a1], [sb, t1, a0], [sa, t0, a0]], [0, 1, 0], [[ua, a1 / 4], [ub, a1 / 4], [ub, a0 / 4], [ua, a0 / 4]]);
        quad(d, [[sa, b0, a0], [sb, b1, a0], [sb, b1, a1], [sa, b0, a1]], [0, -1, 0], [[ua, a0 / 4], [ub, a0 / 4], [ub, a1 / 4], [ua, a1 / 4]]);
      }
      quad(d, [[sa, b0, a1], [sb, b1, a1], [sb, t1, a1], [sa, t0, a1]], [0, 0, 1], [[ua, b0 / 4], [ub, b1 / 4], [ub, t1 / 4], [ua, t0 / 4]]);
      quad(d, [[sb, b1, a0], [sa, b0, a0], [sa, t0, a0], [sb, t1, a0]], [0, 0, -1], [[ub, b1 / 4], [ua, b0 / 4], [ua, t0 / 4], [ub, t1 / 4]]);
      if (caps && k === n - 1) quad(d, [[sb, b1, a1], [sb, b1, a0], [sb, t1, a0], [sb, t1, a1]], [1, 0, 0], [[0, b1 / 4], [(a1 - a0) / 4, b1 / 4], [(a1 - a0) / 4, t1 / 4], [0, t1 / 4]]);
      if (caps && k === 0) quad(d, [[sa, b0, a0], [sa, b0, a1], [sa, t0, a1], [sa, t0, a0]], [-1, 0, 0], [[0, b0 / 4], [(a1 - a0) / 4, b0 / 4], [(a1 - a0) / 4, t0 / 4], [0, t0 / 4]]);
    }
  }
}

function geoFrom(d) {
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(d.pos, 3));
  g.setAttribute('normal', new THREE.Float32BufferAttribute(d.nor, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(d.uv, 2));
  g.setIndex(d.idx);
  return g;
}

export class OpenWorld {
  constructor(engine) {
    this.engine = engine;
    this.scene = new THREE.Scene();
    this.rng = mulberry32(2024);
    // physics "track" interface: no lateral limits
    this.halfWidth = 1e6; this.wallOffset = 1e6;
    this.py = new Float32Array([0, 0, 0]); this.spacing = 1;
    this.hourApplied = -1;
  }

  build(hour = 10) {
    this.atmosphere = new Atmosphere(this.engine, this.scene);
    this._layout();
    this._buildGround();
    this._buildRoads();
    this._buildBlocks();
    this._buildRiver();
    this._buildBridges();
    this._buildSkyway();
    this._buildLamps();
    this._buildTrees();
    this._buildPerimeter();
    this._placeLocations();
    this._buildLocations();
    this._buildMapCanvas();
    this.setHour(hour, true);
  }

  // ------------------------------------------------------------ layout
  _lines() {
    const r = this.rng;
    const edge = MAP_HALF - 20;
    const lines = [{ c: -edge, w: PERIM, perim: true }];
    let c = -edge;
    for (;;) {
      c += 120 + r() * 60;
      if (c > edge - 100) break;
      lines.push({ c, w: ROAD });
    }
    lines.push({ c: edge, w: PERIM, perim: true });
    // the inner line closest to the centre becomes a wide avenue
    let best = null;
    for (const l of lines) if (!l.perim && (!best || Math.abs(l.c) < Math.abs(best.c))) best = l;
    best.w = AVENUE; best.avenue = true;
    return lines;
  }

  _layout() {
    const r = this.rng;
    this.xLines = this._lines();
    this.zLines = this._lines();
    const xs = this.xLines, zs = this.zLines;
    this.xLines.forEach((l, i) => { l.index = i; l.axis = 'z'; });
    this.zLines.forEach((l, i) => { l.index = i; l.axis = 'x'; });

    // the central east-west avenue becomes a wide boulevard carrying the skyway
    const bl = zs.find((l) => l.avenue);
    bl.w = BOULEVARD; bl.boulevard = true;
    this.jb = zs.indexOf(bl);

    // river: a row of blocks in the north half, at least one row away from the boulevard
    let rj = -1, bestD = Infinity;
    for (let j = 1; j < zs.length - 2; j++) {
      if (Math.abs(j - this.jb) < 2 || Math.abs(j + 1 - this.jb) < 2) continue;
      const a = zs[j], b = zs[j + 1];
      if (b.c - b.w / 2 - (a.c + a.w / 2) < 110) continue;
      const d = Math.abs((a.c + b.c) / 2 - MAP_HALF * 0.45);
      if (d < bestD) { bestD = d; rj = j; }
    }
    this.riverJ = rj;
    const ra = zs[rj], rb = zs[rj + 1];
    const R = { j: rj, z0: ra.c + ra.w / 2, z1: rb.c - rb.w / 2 };
    R.w0 = R.z0 + QUAY; R.w1 = R.z1 - QUAY;
    R.ramp = Math.min(45, (R.z1 - R.z0) * 0.36);
    this.river = R;
    ra.riverside = rb.riverside = true;
    // bridges: the ring road, the north-south avenue and four more spread across the city
    for (const l of xs) if (l.perim || l.avenue) l.bridge = true;
    for (const tx of [-820, -420, 420, 820]) {
      let best = null;
      for (const l of xs) if (!l.bridge && (!best || Math.abs(l.c - tx) < Math.abs(best.c - tx))) best = l;
      if (best) best.bridge = true;
    }
    this.bridges = xs.filter((l) => l.bridge);

    // skyway: deck over the boulevard median between two ramps
    const segLen = (i) => xs[i + 1].c - xs[i + 1].w / 2 - (xs[i].c + xs[i].w / 2);
    let ia = xs.findIndex((l) => !l.perim && l.c > -840);
    let ib = xs.length - 1 - [...xs].reverse().findIndex((l) => !l.perim && l.c < 840);
    while (segLen(ia - 1) < 95 && ia < xs.length / 2) ia++;
    while (segLen(ib) < 95 && ib > xs.length / 2) ib--;
    const S = { z: bl.c, i0: ia - 1, i1: ib + 1, ia, ib };
    S.xw0 = xs[ia - 1].c + xs[ia - 1].w / 2 + 5; S.xw1 = xs[ia].c - xs[ia].w / 2 - 5;
    S.xe1 = xs[ib].c + xs[ib].w / 2 + 5; S.xe0 = xs[ib + 1].c - xs[ib + 1].w / 2 - 5;
    this.sky = S;

    // city blocks (the river row becomes water between the bridges)
    this.blocks = [];
    for (let i = 0; i < xs.length - 1; i++) {
      for (let j = 0; j < zs.length - 1; j++) {
        if (j === rj) continue;
        const xa = xs[i], xb = xs[i + 1], za = zs[j], zb = zs[j + 1];
        const b = { x0: xa.c + xa.w / 2, x1: xb.c - xb.w / 2, z0: za.c + za.w / 2, z1: zb.c - zb.w / 2, i, j };
        b.cx = (b.x0 + b.x1) / 2; b.cz = (b.z0 + b.z1) / 2;
        const d = Math.max(Math.abs(b.cx), Math.abs(b.cz)) / MAP_HALF;
        b.district = d < 0.28 ? 'downtown' : d < 0.6 ? 'midtown' : 'outskirts';
        b.park = b.district !== 'downtown' && r() < (b.district === 'midtown' ? 0.12 : 0.2);
        this.blocks.push(b);
      }
    }
    const bi = xs.map((l, i) => (l.bridge ? i : -1)).filter((i) => i >= 0);
    for (let k = 0; k < bi.length - 1; k++) {
      const a = xs[bi[k]], b = xs[bi[k + 1]];
      const blk = { x0: a.c + a.w / 2, x1: b.c - b.w / 2, z0: R.z0, z1: R.z1, i: bi[k], j: rj, water: true, park: false, district: 'river' };
      blk.cx = (blk.x0 + blk.x1) / 2; blk.cz = (blk.z0 + blk.z1) / 2;
      this.blocks.push(blk);
    }
    // collision grid
    this.cell = 150;
    this.grid = new Map();
    for (const b of this.blocks) this._insert(this.grid, b);
    // street-level solids that elevated traffic drives over: skyway ramps and piers,
    // plus temporary race barriers
    this.solidGrid = new Map();
    this._skySolids();
    this.bound = MAP_HALF - 20 + PERIM / 2 + 0.6;
  }

  _cells(b, fn) {
    for (let gx = Math.floor(b.x0 / this.cell); gx <= Math.floor(b.x1 / this.cell); gx++) {
      for (let gz = Math.floor(b.z0 / this.cell); gz <= Math.floor(b.z1 / this.cell); gz++) fn(gx * 1000 + gz);
    }
  }

  _insert(grid, b) { this._cells(b, (k) => { if (!grid.has(k)) grid.set(k, []); grid.get(k).push(b); }); }

  addSolid(b) { this._insert(this.solidGrid, b); }
  removeSolid(b) { this._cells(b, (k) => { const l = this.solidGrid.get(k); if (l) { const i = l.indexOf(b); if (i >= 0) l.splice(i, 1); } }); }

  _skySolids() {
    const S = this.sky;
    this.pillars = [];
    // ramp bodies: from where the deck leaves the ground until there is head room beneath
    const find = (from, to, h) => { const n = 400; for (let k = 0; k <= n; k++) { const x = from + (to - from) * k / n; if (this.skyH(x) >= h) return x; } return to; };
    const wA = find(S.xw0, S.xw1, 0.45), wB = find(S.xw0, S.xw1, SKY_CLEAR);
    const eA = find(S.xe0, S.xe1, 0.45), eB = find(S.xe0, S.xe1, SKY_CLEAR);
    S.wClear = wB; S.eClear = eB;
    this.addSolid({ x0: wA, x1: wB, z0: S.z - SKY_HW, z1: S.z + SKY_HW, sky: true });
    this.addSolid({ x0: eB, x1: eA, z0: S.z - SKY_HW, z1: S.z + SKY_HW, sky: true });
    // piers in the median, never inside an intersection
    const inCross = (x) => this.xLines.some((l) => Math.abs(x - l.c) < l.w / 2 + 4);
    for (let x = wB + 14; x < eB - 10; x += 32) {
      let px = x;
      for (let tries = 0; tries < 6 && inCross(px); tries++) px += 6;
      if (inCross(px)) continue;
      const p = { x0: px - 0.9, x1: px + 0.9, z0: S.z - 1.6, z1: S.z + 1.6, sky: true, x: px };
      this.pillars.push(p);
      this.addSolid(p);
    }
  }

  blockAt(x, z) {
    const list = this.grid.get(Math.floor(x / this.cell) * 1000 + Math.floor(z / this.cell));
    if (list) for (const b of list) if (x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1) return b;
    return null;
  }

  // road along `axis` on line li between cross lines j and j+1 exists
  roadOpen(axis, li, j) {
    const lines = axis === 'z' ? this.xLines : this.zLines, cross = axis === 'z' ? this.zLines : this.xLines;
    if (li < 0 || li >= lines.length || j < 0 || j >= cross.length - 1) return false;
    if (axis === 'z' && j === this.riverJ && !lines[li].bridge) return false;
    return true;
  }

  // index of the cross-line interval containing s (-1 outside the grid)
  segIndex(axis, s) {
    const cross = axis === 'z' ? this.zLines : this.xLines;
    for (let j = 0; j < cross.length - 1; j++) if (s >= cross[j].c && s <= cross[j + 1].c) return j;
    return -1;
  }

  // ------------------------------------------------------------ heights
  skyH(x) {
    const S = this.sky;
    if (x <= S.xw0 || x >= S.xe0) return 0;
    if (x < S.xw1) return SKY_H * smoothstep((x - S.xw0) / (S.xw1 - S.xw0));
    if (x > S.xe1) return SKY_H * smoothstep((S.xe0 - x) / (S.xe0 - S.xe1));
    return SKY_H;
  }

  bridgeH(z) {
    const R = this.river;
    return BRIDGE_H * smoothstep((z - R.z0) / R.ramp) * smoothstep((R.z1 - z) / R.ramp);
  }

  // street-level height (bridges rise over the river)
  groundH(x, z) {
    const R = this.river;
    if (z > R.z0 && z < R.z1) {
      for (const l of this.bridges) if (Math.abs(x - l.c) < l.w / 2 + 1.2) return this.bridgeH(z);
    }
    return 0;
  }

  // layer 1 = on the skyway deck
  heightAt(x, z, layer = -1) {
    if (layer === 1 && x > this.sky.xw0 && x < this.sky.xe0) return this.skyH(x);
    return this.groundH(x, z);
  }

  // ------------------------------------------------------------ physics interface
  project(x, z, hint, out = {}) {
    out.index = 0; out.t = 0; out.s = 0; out.rx = 1; out.rz = 0; out.tx = 0; out.tz = 1;
    out.lateral = 0; out.curv = 0;
    out.height = this.heightAt(x, z, hint);
    return out;
  }

  // road grade along the car's heading (rise over run), for gravity on ramps
  gradeAt(v) {
    const f = 1.3, s = Math.sin(v.yaw), c = Math.cos(v.yaw);
    return (this.heightAt(v.pos.x + s * f, v.pos.z + c * f, v.hint) - this.heightAt(v.pos.x - s * f, v.pos.z - c * f, v.hint)) / (2 * f);
  }

  onSkyway(v) { return v.hint === 1; }

  collideVehicle(v, dt) {
    v.surfaceGrip = 1;
    v.trackInfo.index = 0; v.trackInfo.lateral = 0; v.trackInfo.curv = 0;
    const S = this.sky;
    // layer changes: drive onto the skyway where its ramp meets the street
    const inX = v.pos.x > S.xw0 && v.pos.x < S.xe0;
    if (v.hint === 1) { if (!inX) v.hint = -1; }
    else if (inX && Math.abs(v.pos.z - S.z) < SKY_HW && this.skyH(v.pos.x) < 0.45) v.hint = 1;

    const fx = Math.sin(v.yaw), fz = Math.cos(v.yaw);
    const r = v.halfW * 0.98, o = v.halfL - r;
    let best = null;
    const consider = (nx, nz, pen, qx, qz) => { if (!best || pen > best.pen) best = { nx, nz, pen, qx, qz }; };
    const testBoxes = (grid, cx, cz, seen) => {
      for (const gx of [Math.floor((cx - r) / this.cell), Math.floor((cx + r) / this.cell)]) {
        for (const gz of [Math.floor((cz - r) / this.cell), Math.floor((cz + r) / this.cell)]) {
          const list = grid.get(gx * 1000 + gz);
          if (!list) continue;
          for (const b of list) {
            if (seen.has(b)) continue;
            seen.add(b);
            const qx = Math.max(b.x0, Math.min(b.x1, cx)), qz = Math.max(b.z0, Math.min(b.z1, cz));
            const dx = qx - cx, dz = qz - cz;
            const d2 = dx * dx + dz * dz;
            if (d2 > r * r) continue;
            if (d2 > 1e-8) { const d = Math.sqrt(d2); consider(dx / d, dz / d, r - d, qx, qz); }
            else {
              // centre inside the box: push out through the nearest face
              const faces = [[cx - b.x0, -1, 0], [b.x1 - cx, 1, 0], [cz - b.z0, 0, -1], [b.z1 - cz, 0, 1]];
              faces.sort((a, c) => a[0] - c[0]);
              const [dist, sx, sz] = faces[0];
              consider(-sx, -sz, dist + r, cx + sx * dist, cz + sz * dist);
            }
          }
        }
      }
    };
    const test = (cx, cz) => {
      if (v.hint === 1) {
        // skyway deck: parapets on both sides
        const lat = cz - S.z, pen = Math.abs(lat) + r - SKY_ROAD;
        if (pen > 0) consider(0, Math.sign(lat), pen, cx, S.z + Math.sign(lat) * SKY_ROAD);
        return;
      }
      const B = this.bound - r;
      if (cx > B) consider(1, 0, cx - B, cx + r, cz);
      if (cx < -B) consider(-1, 0, -B - cx, cx - r, cz);
      if (cz > B) consider(0, 1, cz - B, cx, cz + r);
      if (cz < -B) consider(0, -1, -B - cz, cx, cz - r);
      testBoxes(this.grid, cx, cz, new Set());
      testBoxes(this.solidGrid, cx, cz, new Set());
    };
    test(v.pos.x + fx * o, v.pos.z + fz * o);
    test(v.pos.x, v.pos.z);
    test(v.pos.x - fx * o, v.pos.z - fz * o);
    if (best) {
      const ext = (best.qx - v.pos.x) * best.nx + (best.qz - v.pos.z) * best.nz;
      v.wallContact(best.nx, best.nz, best.pen, Math.max(0.3, ext), Math.atan2(-best.nz, best.nx), dt);
    }
  }

  // can a point see another? (buildings block the view; parks and water do not)
  lineOfSight(x0, z0, x1, z1) {
    const d = Math.hypot(x1 - x0, z1 - z0), n = Math.ceil(d / 5);
    for (let k = 1; k < n; k++) {
      const t = k / n;
      const b = this.blockAt(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t);
      if (b && !b.park && !b.water) return false;
    }
    return true;
  }

  // nearest drivable point (road lane) for resets
  nearestRoad(x, z) {
    let bx = null, bz = null;
    for (const l of this.xLines) if (!bx || Math.abs(l.c - x) < Math.abs(bx.c - x)) bx = l;
    for (const l of this.zLines) if (!bz || Math.abs(l.c - z) < Math.abs(bz.c - z)) bz = l;
    const clampToMap = (v) => Math.max(-MAP_HALF + 20, Math.min(MAP_HALF - 20, v));
    const zOpen = this.roadOpen('z', bx.index, this.segIndex('z', z));
    if (zOpen && Math.abs(bx.c - x) < Math.abs(bz.c - z)) return { x: bx.c + Math.sign(x - bx.c || 1) * bx.w / 4, z: clampToMap(z), axis: 'z' };
    return { x: clampToMap(x), z: bz.c + Math.sign(z - bz.c || 1) * bz.w / 4, axis: 'x' };
  }

  // ------------------------------------------------------------ road graph (intersections)
  nodePos(i, j) { return [this.xLines[i].c, this.zLines[j].c]; }

  neighbors(i, j) {
    const out = [];
    if (this.roadOpen('z', i, j)) out.push([i, j + 1]);
    if (this.roadOpen('z', i, j - 1)) out.push([i, j - 1]);
    if (this.roadOpen('x', j, i)) out.push([i + 1, j]);
    if (this.roadOpen('x', j, i - 1)) out.push([i - 1, j]);
    return out;
  }

  nearestNode(x, z) {
    let bi = 0, bj = 0;
    this.xLines.forEach((l, i) => { if (Math.abs(l.c - x) < Math.abs(this.xLines[bi].c - x)) bi = i; });
    this.zLines.forEach((l, j) => { if (Math.abs(l.c - z) < Math.abs(this.zLines[bj].c - z)) bj = j; });
    return [bi, bj];
  }

  // shortest path between intersections (A*); blocked(a, b) can veto edges
  findPath(from, to, blocked = null) {
    const key = (n) => n[0] * 1000 + n[1];
    const pos = (n) => this.nodePos(n[0], n[1]);
    const h = (n) => { const [x, z] = pos(n), [tx, tz] = pos(to); return Math.abs(x - tx) + Math.abs(z - tz); };
    const open = [{ n: from, g: 0, f: h(from) }];
    const came = new Map(), gs = new Map([[key(from), 0]]);
    const goal = key(to);
    for (let iter = 0; open.length && iter < 2000; iter++) {
      let bi = 0;
      for (let k = 1; k < open.length; k++) if (open[k].f < open[bi].f) bi = k;
      const cur = open.splice(bi, 1)[0];
      const ck = key(cur.n);
      if (ck === goal) {
        const path = [cur.n];
        let k = ck;
        while (came.has(k)) { const p = came.get(k); path.unshift(p); k = key(p); }
        return path;
      }
      if (cur.g > gs.get(ck)) continue;
      const [cx, cz] = pos(cur.n);
      for (const nb of this.neighbors(cur.n[0], cur.n[1])) {
        if (blocked && blocked(cur.n, nb)) continue;
        const [nx, nz] = pos(nb);
        const g = cur.g + Math.abs(nx - cx) + Math.abs(nz - cz);
        const nk = key(nb);
        if (g < (gs.get(nk) ?? Infinity)) { gs.set(nk, g); came.set(nk, cur.n); open.push({ n: nb, g, f: g + h(nb) }); }
      }
    }
    return null;
  }

  // ------------------------------------------------------------ geometry
  _buildGround() {
    const R = this.river;
    const city = 1500, outer = 5200;
    const ct = concreteTextures();
    const nm = ct.normalMap.clone(); nm.needsUpdate = true; nm.repeat.set(1 / 10, 1 / 10);
    this.groundMaterial = new THREE.MeshStandardMaterial({ color: 0x2b2c2f, roughness: 0.92, normalMap: nm, normalScale: new THREE.Vector2(0.4, 0.4) });
    const gt = grassTextures();
    const gm = gt.map.clone(); gm.needsUpdate = true; gm.repeat.set(1 / 14, 1 / 14);
    const grassMat = new THREE.MeshStandardMaterial({ map: gm, roughness: 1, color: 0x8a9a80 });
    // split the ground into rectangles around the city square and the river channel
    const xb = [-outer, -city, city, outer], zb = [-outer, -city, R.w0, R.w1, city, outer];
    const concrete = newData(), grass = newData();
    for (let a = 0; a < xb.length - 1; a++) {
      for (let b = 0; b < zb.length - 1; b++) {
        const x0 = xb[a], x1 = xb[a + 1], z0 = zb[b], z1 = zb[b + 1];
        const cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
        if (cz > R.w0 && cz < R.w1) continue;
        const inCity = Math.abs(cx) < city && Math.abs(cz) < city;
        const d = inCity ? concrete : grass, y = inCity ? 0 : -0.02;
        quad(d, [[x0, y, z1], [x1, y, z1], [x1, y, z0], [x0, y, z0]], [0, 1, 0], [[x0, z1], [x1, z1], [x1, z0], [x0, z0]]);
      }
    }
    const cm = new THREE.Mesh(geoFrom(concrete), this.groundMaterial); cm.receiveShadow = true;
    const gmesh = new THREE.Mesh(geoFrom(grass), grassMat); gmesh.receiveShadow = true;
    this.scene.add(cm, gmesh);
  }

  _buildRoads() {
    this.roadMaterials = [];
    const byWidth = new Map();
    // hf(s): road height along its length (null = flat)
    const add = (w, ax, x0, z0, x1, z1, hf = null) => {
      if (!byWidth.has(w)) byWidth.set(w, { pos: [], uv: [], idx: [] });
      const d = byWidth.get(w);
      const len = ax === 'z' ? z1 - z0 : x1 - x0;
      if (len < 2) return;
      const n = hf ? Math.ceil(len / 3) : 1;
      const base = d.pos.length / 3;
      for (let k = 0; k <= n; k++) {
        const s = (ax === 'z' ? z0 : x0) + len * k / n;
        const y = 0.01 + (hf ? hf(s) : 0);
        const v = (len * k / n) / ROAD_TEX_LEN;
        // u across the road, v along it
        if (ax === 'z') d.pos.push(x0 - w / 2, y, s, x0 + w / 2, y, s);
        else d.pos.push(s, y, z0 + w / 2, s, y, z0 - w / 2);
        d.uv.push(0, v, 1, v);
      }
      for (let k = 0; k < n; k++) {
        const a = base + k * 2;
        d.idx.push(a, a + 3, a + 1, a, a + 2, a + 3);
      }
    };
    const R = this.river;
    // segments between intersections
    for (const xl of this.xLines) {
      for (let j = 0; j < this.zLines.length - 1; j++) {
        const a = this.zLines[j], b = this.zLines[j + 1];
        if (j === this.riverJ) { if (xl.bridge) add(xl.w, 'z', xl.c, R.z0, xl.c, R.z1, (z) => this.bridgeH(z)); continue; }
        add(xl.w, 'z', xl.c, a.c + a.w / 2, xl.c, b.c - b.w / 2);
      }
    }
    for (const zl of this.zLines) {
      for (let i = 0; i < this.xLines.length - 1; i++) {
        const a = this.xLines[i], b = this.xLines[i + 1];
        add(zl.w, 'x', a.c + a.w / 2, zl.c, b.c - b.w / 2, zl.c);
      }
    }
    // skyway deck surface
    const S = this.sky;
    add(SKY_ROAD * 2, 'x', S.xw0, S.z, S.xe0, S.z, (x) => this.skyH(x));
    for (const [w, d] of byWidth) {
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.Float32BufferAttribute(d.pos, 3));
      g.setAttribute('uv', new THREE.Float32BufferAttribute(d.uv, 2));
      g.setIndex(d.idx);
      g.computeVertexNormals();
      // the winding must face up
      const nrm = g.attributes.normal;
      if (nrm.getY(0) < 0) { for (let i = 0; i < d.idx.length; i += 3) { const t = d.idx[i + 1]; d.idx[i + 1] = d.idx[i + 2]; d.idx[i + 2] = t; } g.setIndex(d.idx); g.computeVertexNormals(); }
      const rt = roadTextures(w);
      const mat = new THREE.MeshStandardMaterial({
        map: rt.map, roughnessMap: rt.roughnessMap, normalMap: rt.normalMap, normalScale: new THREE.Vector2(0.6, 0.6), roughness: 1,
        polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -1,
      });
      markReflective(mat, 0.22);
      this.roadMaterials.push(mat);
      const m = new THREE.Mesh(g, mat);
      m.receiveShadow = true;
      this.scene.add(m);
    }
  }

  _buildBlocks() {
    const r = this.rng;
    const builder = Object.create(World.prototype);
    builder.rng = r;
    builder.roofData = { pos: [], nor: [], uv: [], idx: [] };
    builder.beacons = [];
    builder.streetOffset = 0.5; // walls start half a metre below the kerb top
    const styles = ['glass', 'office', 'brick', 'modern'];
    const buildData = styles.map((st) => ({ pos: [], nor: [], uv: [], idx: [], style: st }));
    const walk = { pos: [], nor: [], uv: [], idx: [] };
    const lawn = { pos: [], nor: [], uv: [], idx: [] };
    const V = (x, y, z) => new THREE.Vector3(x, y, z);
    const up = V(0, 1, 0);
    const slab = (d, b, top, uvScale) => {
      const { x0, x1, z0, z1 } = b;
      builder._quad(d, V(x0, top, z1), V(x1, top, z1), V(x1, top, z0), V(x0, top, z0), up,
        [[x0 / uvScale, z1 / uvScale], [x1 / uvScale, z1 / uvScale], [x1 / uvScale, z0 / uvScale], [x0 / uvScale, z0 / uvScale]]);
    };
    const curbs = (b) => {
      const { x0, x1, z0, z1 } = b, h = CURB;
      const sides = [
        [V(x0, 0, z1), V(x1, 0, z1), V(x1, h, z1), V(x0, h, z1), V(0, 0, 1), x1 - x0],
        [V(x1, 0, z0), V(x0, 0, z0), V(x0, h, z0), V(x1, h, z0), V(0, 0, -1), x1 - x0],
        [V(x1, 0, z1), V(x1, 0, z0), V(x1, h, z0), V(x1, h, z1), V(1, 0, 0), z1 - z0],
        [V(x0, 0, z0), V(x0, 0, z1), V(x0, h, z1), V(x0, h, z0), V(-1, 0, 0), z1 - z0],
      ];
      for (const [a, bb, c, e, n, len] of sides) builder._quad(walk, a, bb, c, e, n, [[0, 0], [len / 2, 0], [len / 2, h / 2], [0, h / 2]]);
    };
    this.lots = [];
    for (const b of this.blocks) {
      if (b.water) {
        // riverside promenades along both banks
        const north = { x0: b.x0, x1: b.x1, z0: b.z0, z1: b.z0 + QUAY }, south = { x0: b.x0, x1: b.x1, z0: b.z1 - QUAY, z1: b.z1 };
        for (const p of [north, south]) { curbs(p); slab(walk, p, CURB, 2); }
        continue;
      }
      curbs(b);
      if (b.park) {
        // sidewalk ring + lawn
        const s = 3;
        slab(walk, { x0: b.x0, x1: b.x1, z0: b.z0, z1: b.z0 + s }, CURB, 2);
        slab(walk, { x0: b.x0, x1: b.x1, z0: b.z1 - s, z1: b.z1 }, CURB, 2);
        slab(walk, { x0: b.x0, x1: b.x0 + s, z0: b.z0 + s, z1: b.z1 - s }, CURB, 2);
        slab(walk, { x0: b.x1 - s, x1: b.x1, z0: b.z0 + s, z1: b.z1 - s }, CURB, 2);
        slab(lawn, { x0: b.x0 + s, x1: b.x1 - s, z0: b.z0 + s, z1: b.z1 - s }, CURB + 0.02, 6);
        continue;
      }
      slab(walk, b, CURB, 2);
      // split into lots
      const iw = b.x1 - b.x0 - SIDEWALK * 2, id = b.z1 - b.z0 - SIDEWALK * 2;
      const nx = iw > 75 ? 2 : 1, nz = id > 75 ? 2 : 1;
      for (let a = 0; a < nx; a++) {
        for (let c = 0; c < nz; c++) {
          const lw = iw / nx, ld = id / nz;
          const lx = b.x0 + SIDEWALK + lw * (a + 0.5), lz = b.z0 + SIDEWALK + ld * (c + 0.5);
          const w = lw - 3 - r() * 6, dep = ld - 3 - r() * 6;
          let h;
          if (b.district === 'downtown') h = 45 + r() * 90 + (r() < 0.35 ? r() * 80 : 0);
          else if (b.district === 'midtown') h = 18 + r() * 45;
          else h = 9 + r() * 20;
          const style = b.district === 'downtown' ? (r() < 0.6 ? 0 : 3) : b.district === 'midtown' ? 1 + Math.floor(r() * 3) : (r() < 0.6 ? 2 : 1);
          const lot = { x: lx, z: lz, w, d: dep, h, style, block: b };
          this.lots.push(lot);
        }
      }
    }
    this.lotBuilder = { builder, buildData, styles };
    this.walkData = walk; this.lawnData = lawn;
  }

  // buildings are generated after locations are chosen so shops can claim lots
  _finishBuildings() {
    const { builder, buildData, styles } = this.lotBuilder;
    for (const lot of this.lots) {
      if (lot.skip) continue;
      builder._addBuilding(buildData[lot.style], lot.x, CURB - 0.5, lot.z, lot.w, lot.d, lot.h + 0.5, 0);
    }
    // distant skyline ring (kept off the river)
    const r = this.rng, R = this.river, rc = (R.w0 + R.w1) / 2;
    for (let k = 0; k < 220; k++) {
      const a = r() * Math.PI * 2, rad = 1700 + r() * 1300;
      const w = 30 + r() * 50, h = 30 + r() * 160;
      const x = Math.cos(a) * rad, z = Math.sin(a) * rad;
      if (Math.abs(z - rc) < (R.w1 - R.w0) / 2 + w + 20) continue;
      builder._addBuilding(buildData[Math.floor(r() * 4)], x, -4, z, w, w * (0.7 + r() * 0.6), h, r() * Math.PI, true);
    }
    this.city = buildCityMeshes(builder, buildData, styles, 300, { reflect: true });
    this.facadeMaterials = this.city.facadeMaterials;
    this.scene.add(this.city.group);

    const sw = sidewalkTextures();
    const walk = new THREE.Mesh(builder._geo(this.walkData), new THREE.MeshStandardMaterial({ map: sw.map, normalMap: sw.normalMap, roughness: 0.9, color: 0x9c9a96 }));
    walk.receiveShadow = true;
    this.scene.add(walk);
    const gt = grassTextures();
    // parks (park.js): lawn shader with paths/plaza/AO from a mask, grass clumps near the camera,
    // furniture/fence/beds/leaf litter/drains in one draw, fountains and pigeons
    const GY = CURB + 0.02;
    const mask = buildParkMask(this.parks, this.parkTrees, 1);
    const lawn = new THREE.Mesh(builder._geo(this.lawnData), parkLawnMaterial({ map: gt.map, normalMap: gt.normalMap, roughness: 1 }, mask));
    lawn.receiveShadow = true;
    this.scene.add(lawn);
    const streets = [];
    for (const P of this.parks) {
      const b = { x0: P.L.x0 - 3, x1: P.L.x1 + 3, z0: P.L.z0 - 3, z1: P.L.z1 + 3 };
      for (let x = b.x0 + 12; x < b.x1 - 6; x += 24) streets.push({ x, z: b.z0 - 0.45, y: 0.02, drain: true }, { x: x + 6, z: b.z1 + 0.45, y: 0.02, drain: true });
      streets.push({ x: (b.x0 + b.x1) / 2 + 9, z: b.z0 - 4.5, y: 0.02 }, { x: b.x0 - 4.5, z: (b.z0 + b.z1) / 2 - 7, y: 0.02 });
    }
    this.scene.add(buildParkFurniture(this.parks, GY, { trees: this.parkTrees, streets }));
    this.fountains = createFountains(this.parks, GY);
    this.scene.add(...this.fountains.meshes);
    this.pigeons = createPigeons(this.parks, GY, 8);
    this.scene.add(this.pigeons.mesh);
    this.grass = createGrassField(mask, GY, this.trees.wind);
    this.grass.visible = false;
    this.scene.add(this.grass);
  }

  // shared concrete for bridges, skyway and quay walls
  _concrete() {
    if (!this.concreteMat) {
      const ct = concreteTextures();
      const map = ct.map.clone(); map.needsUpdate = true;
      const nm = ct.normalMap.clone(); nm.needsUpdate = true;
      this.concreteMat = new THREE.MeshStandardMaterial({ map, normalMap: nm, normalScale: new THREE.Vector2(0.5, 0.5), roughness: 0.92, color: 0xb9b6b0 });
    }
    return this.concreteMat;
  }

  _buildRiver() {
    const R = this.river;
    // water: camera-following grid with swell, flow, foam, wakes and lamp reflections (river.js)
    const wn = waterNormalTexture();
    this.waterNormal = wn;
    const EXT = this.extent ?? 6000; // half-length of the river (the catalog builds a short piece)
    const U = (this.riverU = riverUniforms(R, WATER_Y, EXT));
    const W = createWater(R, WATER_Y, EXT, wn, U);
    this.waterMaterial = W.material;
    this.scene.add(W.mesh);
    // quay walls along both banks: dressed stone with a tide line and outlets, stairs down to the water
    const walls = newData();
    ribbon(walls, 'x', R.w0 - 0.6, R.w0, -EXT, EXT, () => CURB, () => WATER_Y - 2, { step: Math.min(200, EXT / 4), faces: 'sides', caps: false });
    ribbon(walls, 'x', R.w1, R.w1 + 0.6, -EXT, EXT, () => CURB, () => WATER_Y - 2, { step: Math.min(200, EXT / 4), faces: 'sides', caps: false });
    const wb = this.blocks.filter((b) => b.water);
    if (wb.length) {
      const b = wb[Math.floor(wb.length / 2)], x0 = b.x0 + Math.min(18, (b.x1 - b.x0) * 0.2);
      quayStairs(quad, walls, x0, R.w0, 1, CURB, WATER_Y);
      quayStairs(quad, walls, x0 + 8, R.w1, -1, CURB, WATER_Y);
    }
    const wm = new THREE.Mesh(geoFrom(walls), quayMaterial(WATER_Y, CURB));
    wm.receiveShadow = true; wm.castShadow = true; wm.name = 'quay-walls';
    this.scene.add(wm);
    // railings along the promenades
    const posts = [];
    for (const b of this.blocks) {
      if (!b.water) continue;
      for (let x = b.x0 + 1; x < b.x1 - 0.5; x += 2.4) { posts.push([x, R.w0 - 0.35]); posts.push([x, R.w1 + 0.35]); }
    }
    const steel = new THREE.MeshStandardMaterial({ color: 0x3a3f46, metalness: 0.7, roughness: 0.4 });
    const pg = new THREE.CylinderGeometry(0.04, 0.04, 1.05, 6, 1, true); pg.translate(0, 0.52, 0); // the rail caps the top
    const pm = new THREE.InstancedMesh(pg, steel, posts.length);
    const m4 = new THREE.Matrix4();
    posts.forEach(([x, z], k) => { m4.makeTranslation(x, CURB, z); pm.setMatrixAt(k, m4); });
    this.scene.add(pm);
    const rails = newData();
    for (const b of this.blocks) {
      if (!b.water) continue;
      for (const z of [R.w0 - 0.35, R.w1 + 0.35]) ribbon(rails, 'x', z - 0.04, z + 0.04, b.x0 + 0.4, b.x1 - 0.4, () => CURB + 1.08, () => CURB + 1.0, { step: 400 });
    }
    this.scene.add(new THREE.Mesh(geoFrom(rails), steel));
    // bollards with mooring rings, between the railing posts
    this.detailSteel = this.detailSteel || detailSteelMaterial();
    const bs = [];
    for (const b of wb) for (let x = b.x0 + 8.2; x < b.x1 - 4; x += 21.6) { bs.push({ x, z: R.w0 - 0.3, side: 1 }); if (x + 10.8 < b.x1 - 4) bs.push({ x: x + 10.8, z: R.w1 + 0.3, side: -1 }); }
    if (bs.length) this.scene.add(bollards(bs, CURB, this.detailSteel));
    // life on the river: floating debris, a tour boat, gulls over the bridges
    const mid = (R.w0 + R.w1) / 2;
    const debris = createDebris(R, WATER_Y, EXT, U, this.extent ? 24 : 40);
    const boat = createBoat();
    const gc = this.bridges.map((l) => ({ x: l.c, y: BRIDGE_H, z: mid + (l.avenue ? 6 : -4) }));
    if (!this.extent) for (let k = 0; k < 4; k++) gc.push({ x: -600 + k * 400, y: 0, z: mid });
    const gulls = createGulls(gc.concat(gc.slice(0, 2).map((g) => ({ ...g, x: g.x + 12 }))), U);
    this.scene.add(debris, boat, gulls);
    this.riverFx = new RiverFX({ U, water: W.mesh, debris, boat, gulls, laneZ: mid + (R.w1 - R.w0) * 0.18, span: this.extent ? this.extent : 900, waterY: WATER_Y });
  }

  _buildBridges() {
    const R = this.river;
    const deck = newData(), parapet = newData(), piers = newData(), steelD = newData();
    const details = [], pierList = [];
    const h = (z) => this.bridgeH(z);
    const box = (w, hh, d, x, y, z) => details.push(new THREE.BoxGeometry(w, hh, d).translate(x, y, z));
    for (const l of this.bridges) {
      const hw = l.w / 2;
      // deck slab: solid over the quays; over the water a box girder (arch) or a slab on I-girders
      const bot = (z) => (z < R.w0 || z > R.w1 ? 0 : Math.max(WATER_Y + 0.6, h(z) - (l.avenue ? 1.4 : 0.45)));
      ribbon(deck, 'z', l.c - hw - 0.55, l.c + hw + 0.55, R.z0, R.z1, (z) => h(z) - 0.03, bot, { step: 3 });
      // parapets
      for (const s of [-1, 1]) {
        const a = l.c + s * (hw + 0.05), b = l.c + s * (hw + 0.55);
        ribbon(parapet, 'z', Math.min(a, b), Math.max(a, b), R.z0, R.z1, (z) => h(z) + 1.0, (z) => h(z) - 0.03, { step: 3 });
      }
      // expansion joints across the deck at both ends of the span
      for (const z of [R.w0, R.w1]) box(l.w + 1.0, 0.025, 0.32, l.c, h(z) + 0.01, z);
      const span = R.w1 - R.w0;
      if (l.avenue) {
        // tied steel arches (riveted plates, bolted splices) with hanger cables
        const top = BRIDGE_H + 16;
        for (const s of [-1, 1]) {
          const x = l.c + s * (hw + 0.9);
          const pts = [];
          for (let k = 0; k <= 24; k++) {
            const z = R.w0 + 2 + (span - 4) * k / 24;
            const t = (z - R.w0 - 2) / (span - 4);
            pts.push(new THREE.Vector3(x, h(z) + (top - BRIDGE_H) * Math.sin(Math.PI * t), z));
          }
          const curve = new THREE.CatmullRomCurve3(pts);
          this._steelArch = this._steelArch || [];
          this._steelArch.push(new THREE.TubeGeometry(curve, 40, 0.55, 8, false));
          for (let z = R.w0 + 6; z < R.w1 - 5; z += 5) {
            const t = (z - R.w0 - 2) / (span - 4);
            const y0 = h(z) + 1.0, y1 = h(z) + (top - BRIDGE_H) * Math.sin(Math.PI * t) - 0.4;
            details.push(new THREE.CylinderGeometry(0.035, 0.035, y1 - y0, 5, 1, true).translate(x, (y0 + y1) / 2, z));
            box(0.16, 0.3, 0.16, x, y0 + 0.15, z); box(0.18, 0.28, 0.18, x, y1, z);
          }
          // stiffened edge girder along the deck edge, bearings at the abutments
          const xe = l.c + s * (hw + 0.62);
          ribbon(steelD, 'z', xe - 0.08, xe + 0.08, R.w0 - 0.4, R.w1 + 0.4, (z) => h(z) - 0.05, (z) => h(z) - 1.5, { step: 3 });
          for (const z of [R.w0 - 0.25, R.w1 + 0.25]) box(0.7, 0.2, 0.5, xe, h(z) - 1.6, z);
        }
        // cross bracing between the arches (high above the traffic)
        for (const t of [0.3, 0.5, 0.7]) {
          const z = R.w0 + 2 + (span - 4) * t;
          const y = h(z) + (top - BRIDGE_H) * Math.sin(Math.PI * t);
          ribbon(steelD, 'z', l.c - hw - 0.9, l.c + hw + 0.9, z - 0.3, z + 0.3, () => y + 0.3, () => y - 0.3, { step: 1 });
        }
      } else {
        // precast I-girders under the slab (flanges on the visible edge beams)
        const gx = [l.c - hw + 0.3, l.c - hw / 2, l.c, l.c + hw / 2, l.c + hw - 0.3];
        gx.forEach((x, i) => {
          ribbon(piers, 'z', x - 0.08, x + 0.08, R.w0, R.w1, (z) => h(z) - 0.45, (z) => h(z) - 1.45, { step: 6 });
          if (i === 0 || i === gx.length - 1) ribbon(piers, 'z', x - 0.32, x + 0.32, R.w0, R.w1, (z) => h(z) - 1.45, (z) => h(z) - 1.57, { step: 6 });
        });
        // concrete piers in the water: cutwaters at the waterline, hammerhead caps with bearings
        for (const t of [1 / 3, 2 / 3]) {
          const z = R.w0 + span * t;
          for (const s of [-1, 1]) {
            const x = l.c + s * (hw - 2);
            ribbon(piers, 'z', x - 0.9, x + 0.9, z - 1.2, z + 1.2, () => h(z) - 1.75, () => WATER_Y - 2, { step: 5 });
            pierList.push({ x, z, hx: 0.9, hz: 1.2 });
          }
          ribbon(piers, 'z', l.c - hw, l.c + hw, z - 1.4, z + 1.4, () => h(z) - 1.75, () => h(z) - 2.65, { step: 5 });
          for (const x of gx) box(0.55, 0.16, 0.55, x, h(z) - 1.66, z);
        }
      }
    }
    // cutwater noses (upstream and downstream) on each pier column
    for (const p of pierList) {
      const yb = WATER_Y - 2, yt = WATER_Y + 1.3;
      for (const dir of [-1, 1]) {
        const xf = p.x + dir * 0.9, xa = p.x + dir * 2.0;
        for (const s of [-1, 1]) {
          const zf = p.z + s * 1.2;
          const nrm = new THREE.Vector3(dir * 1.2, 0, s * 1.1).normalize();
          const pts = dir * s > 0 ? [[xf, yb, zf], [xa, yb, p.z], [xa, yt, p.z], [xf, yt, zf]] : [[xa, yb, p.z], [xf, yb, zf], [xf, yt, zf], [xa, yt, p.z]];
          quad(piers, pts, [nrm.x, 0, nrm.z], [[0, yb / 4], [0.3, yb / 4], [0.3, yt / 4], [0, yt / 4]]);
        }
        quad(piers, dir > 0 ? [[xf, yt, p.z + 1.2], [xa, yt, p.z], [xa, yt, p.z], [xf, yt, p.z - 1.2]] : [[xf, yt, p.z - 1.2], [xa, yt, p.z], [xa, yt, p.z], [xf, yt, p.z + 1.2]], [0, 1, 0], [[0, 0], [0.3, 0.15], [0.3, 0.15], [0, 0.3]]);
      }
    }
    const conc = (this.bridgeConc = this.bridgeConc || stainedConcrete(this._concrete(), { tide: WATER_Y }));
    const dm = new THREE.Mesh(geoFrom(deck), conc); dm.castShadow = true; dm.receiveShadow = true;
    const pm = new THREE.Mesh(geoFrom(parapet), new THREE.MeshStandardMaterial({ map: barrierTexture(), roughness: 0.85 }));
    pm.castShadow = true; pm.receiveShadow = true;
    const pi = new THREE.Mesh(geoFrom(piers), conc); pi.castShadow = true; pi.receiveShadow = true;
    this.scene.add(dm, pm, pi);
    const archMat = archSteelMaterial();
    archMat.userData.U.uDeckY.value = BRIDGE_H;
    if (this._steelArch?.length) { const m = new THREE.Mesh(mergeGeometries(this._steelArch), archMat); m.castShadow = true; m.name = 'arches'; this.scene.add(m); this._steelArch.forEach((g) => g.dispose()); this._steelArch = null; }
    const sm = new THREE.Mesh(geoFrom(steelD), archMat); sm.castShadow = true;
    this.scene.add(sm);
    if (details.length) {
      this.detailSteel = this.detailSteel || detailSteelMaterial();
      const dg = mergeGeometries(details); details.forEach((g) => g.dispose());
      const dmesh = new THREE.Mesh(dg, this.detailSteel); dmesh.castShadow = true; dmesh.name = 'bridge-details';
      this.scene.add(dmesh);
    }
    if (this.riverFx) { this.riverFx.archMats.push(archMat); this.riverFx.piers = pierList; }
  }

  _buildSkyway() {
    // deck, piers, ramps, parapets, signs and details: see skyway.js (solids come from _skySolids)
    this.skyFx = buildSkyway(this, { SKY_HW, SKY_ROAD, SKY_CLEAR });
  }

  _buildLamps() {
    const spots = [];
    const spacing = 46;
    const R = this.river, S = this.sky;
    const addLine = (ax, c, w, from, to, hf = null, off = 0.9) => {
      for (let s = from + 14; s < to - 8; s += spacing) {
        for (const side of [-1, 1]) {
          const o = c + side * (w / 2 + off);
          const y = hf ? hf(s) : CURB;
          spots.push(ax === 'z' ? { x: o, z: s, y, side, ax } : { x: s, z: o, y, side, ax });
        }
      }
    };
    for (const xl of this.xLines) for (let j = 0; j < this.zLines.length - 1; j++) {
      const a = this.zLines[j], b = this.zLines[j + 1];
      if (j === this.riverJ) { if (xl.bridge) addLine('z', xl.c, xl.w, R.z0, R.z1, (z) => this.bridgeH(z), 0.3); continue; }
      addLine('z', xl.c, xl.w, a.c + a.w / 2, b.c - b.w / 2);
    }
    for (const zl of this.zLines) for (let i = 0; i < this.xLines.length - 1; i++) {
      const a = this.xLines[i], b = this.xLines[i + 1];
      addLine('x', zl.c, zl.w, a.c + a.w / 2, b.c - b.w / 2);
    }
    // the outer side of the perimeter road has no sidewalk
    const edge = MAP_HALF - 20;
    const usable = spots.filter((p) => Math.abs(p.x) < edge + 1 && Math.abs(p.z) < edge + 1);
    // skyway lamps on its parapets
    for (let x = S.xw0 + 30; x < S.xe0 - 30; x += 44) {
      if (this.skyH(x) < 2) continue;
      for (const side of [-1, 1]) usable.push({ x, z: S.z + side * (SKY_ROAD + 0.3), y: this.skyH(x), side, ax: 'x' });
    }
    // modern LED lanterns downtown and on the skyway, older sodium lamps elsewhere; a few are failing
    const h = (x, z) => { const v = Math.sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.floor(v); };
    const lampSpots = usable.map((s) => {
      // lamp arm (+Z local) points toward the road; the light pool lies on the road surface
      const yaw = s.ax === 'z' ? (s.side > 0 ? -Math.PI / 2 : Math.PI / 2) : (s.side > 0 ? Math.PI : 0);
      const raised = s.y > CURB + 0.01, hv = h(s.x, s.z);
      const downtown = Math.abs(s.x) < MAP_HALF * 0.35 && Math.abs(s.z) < MAP_HALF * 0.35;
      return { x: s.x, y: s.y, z: s.z, yaw, poolY: raised ? s.y + 0.03 : 0.03, type: raised || downtown || hv < 0.55 ? 0 : 1, failing: hv > 0.975 };
    });
    this.lamps = new LampField(lampSpots);
    // lamps along the river and on its bridges are mirrored in the water at night
    if (this.riverFx) { const R = this.river; this.riverFx.lampSpots = lampSpots.filter((l) => l.z > R.w0 - 30 && l.z < R.w1 + 30); }
    this.lampMaterial = this.lamps.lampMaterial;
    this.poolMaterial = this.lamps.poolMaterial;
    this.scene.add(this.lamps.group);
  }

  _buildTrees() {
    const r = this.rng;
    // park layouts (own rng, so the shared stream is untouched): paths, plaza, beds, benches, gates
    const pr = mulberry32(777);
    this.parks = this.blocks.filter((b) => b.park).map((b) => parkLayout({ x0: b.x0 + 3, x1: b.x1 - 3, z0: b.z0 + 3, z1: b.z1 - 3 }, pr));
    const spots = [];
    for (const b of this.blocks) {
      if (b.water) continue;
      if (b.park) {
        const n = Math.floor(((b.x1 - b.x0) * (b.z1 - b.z0)) / 260);
        for (let k = 0; k < n; k++) spots.push([b.x0 + 6 + r() * (b.x1 - b.x0 - 12), CURB, b.z0 + 6 + r() * (b.z1 - b.z0 - 12)]);
      } else if (b.district !== 'downtown' && r() < 0.6) {
        // street trees on the sidewalk
        for (let x = b.x0 + 10; x < b.x1 - 8; x += 18 + r() * 8) { spots.push([x, CURB, b.z0 + 2.2]); spots.push([x, CURB, b.z1 - 2.2]); }
      }
    }
    // species per setting: parks get all three (spreading trees most), sidewalks the narrower two
    const tr = mulberry32(2024);
    const trees = spots.map(([x, y, z]) => {
      const park = this.blocks.some((b) => b.park && x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1);
      const u = tr();
      return {
        x, y, z, s: 0.78 + tr() * 0.38, rot: tr() * 6.28, sp: park ? (u < 0.45 ? 2 : u < 0.8 ? 0 : 1) : (u < 0.6 ? 0 : 1),
        hue: (tr() - 0.5) * 1.2, light: 0.82 + tr() * 0.36, grate: !park, seed: tr(),
      };
    });
    for (let k = 0; k < spots.length * 23; k++) r(); // keep the shared rng stream as before for what is built next
    // park trees keep clear of the paths, the plaza and the beds
    const parkOf = (t) => this.parks.find((P) => t.x > P.L.x0 - 3 && t.x < P.L.x1 + 3 && t.z > P.L.z0 - 3 && t.z < P.L.z1 + 3);
    const kept = trees.filter((t) => { const P = t.grate ? null : parkOf(t); return !P || treeClear(P, t.x, t.z); });
    this.parkTrees = kept.filter((t) => !t.grate);
    this.trees = new TreeField(kept);
    this.scene.add(this.trees.group);
  }

  _buildPerimeter() {
    // concrete barrier around the outside of the ring road (the bridges carry their own parapets)
    const mat = new THREE.MeshStandardMaterial({ map: barrierTexture(), roughness: 0.85 });
    mat.map.wrapS = THREE.RepeatWrapping;
    const B = this.bound + 0.3, R = this.river;
    const piece = (x, z, len, ry) => {
      const g = new THREE.BoxGeometry(len, 1.1, 0.6);
      const uv = g.attributes.uv;
      for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) * len / 8);
      const m = new THREE.Mesh(g, mat);
      m.position.set(x, 0.55, z); m.rotation.y = ry;
      m.castShadow = true; m.receiveShadow = true;
      this.scene.add(m);
    };
    piece(0, B, B * 2, 0);
    piece(0, -B, B * 2, 0);
    for (const x of [B, -B]) {
      piece(x, (-B + R.z0) / 2, R.z0 + B, Math.PI / 2);
      piece(x, (R.z1 + B) / 2, B - R.z1, Math.PI / 2);
    }
  }

  // ------------------------------------------------------------ locations
  _placeLocations() {
    const r = this.rng;
    // candidate spots: kerbside lane at the middle of each road segment
    const cands = [];
    const push = (ax, line, a, b, j) => {
      const from = a.c + a.w / 2, to = b.c - b.w / 2;
      if (to - from < 60) return;
      if (ax === 'z' && j === this.riverJ) return;
      const mid = (from + to) / 2;
      for (const side of [-1, 1]) {
        const off = line.c + side * (line.w / 2 - 3.2);
        const pos = ax === 'z' ? { x: off, z: mid } : { x: mid, z: off };
        // block beside the spot (where a shop building would stand)
        const probe = ax === 'z' ? this.blockAt(line.c + side * (line.w / 2 + 3), mid) : this.blockAt(mid, line.c + side * (line.w / 2 + 3));
        cands.push({ ...pos, ax, side, line, j, len: to - from, block: probe, yaw: ax === 'z' ? 0 : Math.PI / 2 });
      }
    };
    for (const xl of this.xLines) for (let j = 0; j < this.zLines.length - 1; j++) push('z', xl, this.zLines[j], this.zLines[j + 1], j);
    for (const zl of this.zLines) for (let i = 0; i < this.xLines.length - 1; i++) push('x', zl, this.xLines[i], this.xLines[i + 1], i);
    for (let i = cands.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [cands[i], cands[j]] = [cands[j], cands[i]]; }

    const chosen = [];
    const free = (c, minD) => chosen.every((o) => Math.hypot(o.x - c.x, o.z - c.z) > minD);
    const take = (c, data) => { chosen.push(c); return { ...data, x: c.x, z: c.z, yaw: c.yaw, spot: c }; };
    const shopOk = (c) => c.block && !c.block.park && !c.block.water && !c.line.perim;

    this.locations = [];
    // home garage near the centre
    const byCentre = [...cands].filter(shopOk).sort((a, b) => Math.hypot(a.x, a.z) - Math.hypot(b.x, b.z));
    const home = byCentre.find((c) => Math.hypot(c.x, c.z) > 120 && !c.line.boulevard) || byCentre[0];
    this.locations.push(take(home, { type: 'garage', id: 'garage-home', name: 'Downtown Garage' }));
    // remaining services spread out: farthest-point sampling
    const services = [
      { type: 'tuning', id: 'tune-1', name: 'Torque Lab' },
      { type: 'dealer', id: 'dealer-budget', name: DEALERS[0].name, dealer: DEALERS[0] },
      { type: 'garage', id: 'garage-2', name: 'Eastside Garage' },
      { type: 'tuning', id: 'tune-2', name: 'Redline Works' },
      { type: 'dealer', id: 'dealer-velocity', name: DEALERS[1].name, dealer: DEALERS[1] },
      { type: 'garage', id: 'garage-3', name: 'Harbor Garage' },
      { type: 'tuning', id: 'tune-3', name: 'Apex Tuning' },
      { type: 'dealer', id: 'dealer-apex', name: DEALERS[2].name, dealer: DEALERS[2] },
    ];
    for (const s of services) {
      let best = null, bestD = -1;
      for (const c of cands) {
        if (!shopOk(c) || chosen.includes(c)) continue;
        // first shops stay fairly close to home so the start is easy
        const dHome = Math.hypot(c.x - home.x, c.z - home.z);
        if (s.id === 'tune-1' && dHome > 500) continue;
        if (s.id === 'dealer-budget' && dHome > 650) continue;
        const d = Math.min(...chosen.map((o) => Math.hypot(o.x - c.x, o.z - c.z)));
        if (d > bestD) { bestD = d; best = c; }
      }
      if (best) this.locations.push(take(best, s));
    }
    // events: easier tiers closer to home; every event gets a closed city circuit
    const evCands = cands.filter((c) => !chosen.includes(c) && !c.line.boulevard && c.len >= 90)
      .sort((a, b) => Math.hypot(a.x - home.x, a.z - home.z) - Math.hypot(b.x - home.x, b.z - home.z));
    const tiers = ['E', 'D', 'C', 'B', 'A'];
    let cursor = 0;
    for (const t of tiers) {
      const evs = EVENTS.filter((e) => e.tier === t);
      for (const e of evs) {
        let loc = null;
        if (e.skyway) {
          // the circuit comes first, then a start on one of its streets
          for (let tries = 0; tries < 30 && !loc; tries++) {
            const plan = this._planSkyRoute(e);
            if (!plan) continue;
            const spot = this._spotOnPlan(plan, (c) => free(c, 200));
            if (!spot) continue;
            plan.start = spot.start;
            loc = take(spot, { type: 'event', id: e.id, name: e.name, event: e });
            loc.route = new RaceRoute(this, plan, e);
          }
        }
        if (!loc) {
          const order = [];
          for (let k = cursor; k < evCands.length; k++) order.push(evCands[k]);
          for (let k = 0; k < cursor; k++) order.push(evCands[k]);
          for (const c of order) {
            if (chosen.includes(c) || !free(c, 200)) continue;
            const li = c.line.index;
            const plan = this._planRoute(e, { ax: c.ax, li, j: c.j, spot: c });
            if (!plan) continue;
            loc = take(c, { type: 'event', id: e.id, name: e.name, event: e });
            loc.route = new RaceRoute(this, plan, e);
            break;
          }
        }
        if (loc) this.locations.push(loc);
      }
      cursor = Math.floor(evCands.length * (tiers.indexOf(t) + 1) / tiers.length * 0.85);
    }
    // shops replace the building on the lot nearest the road
    for (const loc of this.locations) {
      if (loc.type === 'event') continue;
      const c = loc.spot;
      const lots = this.lots.filter((l) => l.block === c.block);
      lots.sort((a, b) => Math.hypot(a.x - c.x, a.z - c.z) - Math.hypot(b.x - c.x, b.z - c.z));
      if (lots[0]) { lots[0].skip = true; loc.lot = lots[0]; }
    }
    this._finishBuildings();
  }

  // ------------------------------------------------------------ race circuits
  // Circuits follow the outline of a connected group of city blocks, so they
  // always run on real streets. Cells are blocks addressed by (i, j).
  _cellSides(i, j) {
    // [nodeA, nodeB, neighbour cell] for the four sides
    return [
      [[i, j], [i + 1, j], [i, j - 1]],
      [[i + 1, j], [i + 1, j + 1], [i + 1, j]],
      [[i + 1, j + 1], [i, j + 1], [i, j + 1]],
      [[i, j + 1], [i, j], [i - 1, j]],
    ];
  }

  _edgeAllowed(a, b, sky) {
    if (a[0] === b[0]) return this.roadOpen('z', a[0], Math.min(a[1], b[1]));
    const j = a[1], i = Math.min(a[0], b[0]);
    if (this.zLines[j].boulevard) return !!sky && i >= this.sky.i0 && i < this.sky.i1;
    return this.roadOpen('x', j, i);
  }

  // grow a region of cells and return its outline as a loop of intersections
  _growRegion(seedCells, forbidden, target, sky) {
    const r = this.rng;
    const nx = this.xLines.length - 1, nz = this.zLines.length - 1;
    const key = (i, j) => i * 1000 + j;
    const region = new Set();
    const has = (i, j) => region.has(key(i, j));
    const inGrid = (i, j) => i >= 0 && j >= 0 && i < nx && j < nz;
    const riverRun = (i) => {
      // all river-row cells between the two bridges around column i
      const xs = this.xLines;
      let a = i; while (a > 0 && !xs[a].bridge) a--;
      let b = i + 1; while (b < xs.length - 1 && !xs[b].bridge) b++;
      const out = [];
      for (let k = a; k < b; k++) out.push([k, this.riverJ]);
      return out;
    };
    const valid = (cells) => {
      const add = new Set(cells.map(([i, j]) => key(i, j)));
      const inR = (i, j) => region.has(key(i, j)) || add.has(key(i, j));
      for (const [i, j] of cells) {
        if (!inGrid(i, j) || forbidden.has(key(i, j))) return false;
        for (const [A, B, nb] of this._cellSides(i, j)) {
          if (inR(nb[0], nb[1])) continue;
          if (!this._edgeAllowed(A, B, sky)) return false;
        }
        // no diagonal pinches
        for (const [di, dj] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) {
          if (inR(i + di, j + dj) && !inR(i + di, j) && !inR(i, j + dj)) return false;
        }
      }
      // also pinches around existing cells next to the new ones
      for (const [i, j] of cells) {
        for (const [di, dj] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) {
          const a = i + di, b = j + dj;
          if (!inR(a, b)) continue;
          for (const [ei, ej] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) {
            if (inR(a + ei, b + ej) && !inR(a + ei, b) && !inR(a, b + ej)) return false;
          }
        }
      }
      // no holes: the outside must stay connected
      const all = [...region, ...add].map((k) => [Math.floor(k / 1000), k % 1000]);
      let i0 = Infinity, i1 = -Infinity, j0 = Infinity, j1 = -Infinity;
      for (const [i, j] of all) { i0 = Math.min(i0, i); i1 = Math.max(i1, i); j0 = Math.min(j0, j); j1 = Math.max(j1, j); }
      i0--; i1++; j0--; j1++;
      const seen = new Set([key(i0, j0)]), st = [[i0, j0]];
      while (st.length) {
        const [i, j] = st.pop();
        for (const [a, b] of [[i + 1, j], [i - 1, j], [i, j + 1], [i, j - 1]]) {
          if (a < i0 || a > i1 || b < j0 || b > j1 || inR(a, b) || seen.has(key(a, b))) continue;
          seen.add(key(a, b)); st.push([a, b]);
        }
      }
      return seen.size === (i1 - i0 + 1) * (j1 - j0 + 1) - all.length;
    };
    // the seed blocks must pass the same checks as every block added later
    if (!valid(seedCells)) return null;
    for (const [i, j] of seedCells) region.add(key(i, j));
    for (let iter = 0; iter < 200 && region.size < target; iter++) {
      const front = [];
      for (const k of region) {
        const i = Math.floor(k / 1000), j = k % 1000;
        for (const [a, b] of [[i + 1, j], [i - 1, j], [i, j + 1], [i, j - 1]]) if (!has(a, b) && inGrid(a, b)) front.push([a, b]);
      }
      if (!front.length) break;
      const [a, b] = front[Math.floor(r() * front.length)];
      const cells = b === this.riverJ ? riverRun(a) : [[a, b]];
      if (cells.some(([i, j]) => has(i, j))) continue;
      if (valid(cells)) for (const [i, j] of cells) region.add(key(i, j));
    }
    // outline: directed boundary edges (region on one side), chained into a loop
    const next = new Map();
    for (const k of region) {
      const i = Math.floor(k / 1000), j = k % 1000;
      for (const [A, B, nb] of this._cellSides(i, j)) if (!has(nb[0], nb[1])) next.set(key(A[0], A[1]), B);
    }
    const startK = next.keys().next().value;
    const loop = [];
    let k = startK;
    for (let guard = 0; guard < 2000; guard++) {
      const node = [Math.floor(k / 1000), k % 1000];
      loop.push(node);
      const b = next.get(k);
      if (!b) return null;
      k = key(b[0], b[1]);
      if (k === startK) break;
    }
    if (loop.length !== next.size) return null;
    return { loop, cells: region.size };
  }

  _planRoute(event, start) {
    const r = this.rng;
    const target = { easy: 3, medium: 5, hard: 7 }[event.diff] + Math.floor(r() * 2);
    // the start street is one side of the seed block
    const { ax, li, j } = start;
    const sides = ax === 'z' ? [[li - 1, j], [li, j]] : [[j, li - 1], [j, li]];
    const key = (i, jj) => i * 1000 + jj;
    for (let attempt = 0; attempt < 6; attempt++) {
      const pick = r() < 0.5 ? 0 : 1;
      const seed = sides[(pick + attempt) % 2], other = sides[(pick + attempt + 1) % 2];
      if (seed[1] === this.riverJ) continue;
      const res = this._growRegion([seed], new Set([key(other[0], other[1])]), target, false);
      if (!res || res.loop.length < 4) continue;
      const plan = { loop: res.loop, sky: false };
      if (r() < 0.5) plan.loop.reverse();
      // start edge: the loop edge that carries the spot
      const A = ax === 'z' ? [li, j] : [j, li], B = ax === 'z' ? [li, j + 1] : [j + 1, li];
      const n = plan.loop.length;
      for (let k = 0; k < n; k++) {
        const p = plan.loop[k], q = plan.loop[(k + 1) % n];
        if ((p[0] === A[0] && p[1] === A[1] && q[0] === B[0] && q[1] === B[1]) || (p[0] === B[0] && p[1] === B[1] && q[0] === A[0] && q[1] === A[1])) {
          plan.start = { edge: k };
          return plan;
        }
      }
    }
    return null;
  }

  // circuits that climb onto the skyway and run its whole length
  _planSkyRoute(event) {
    const r = this.rng;
    const S = this.sky;
    const key = (i, j) => i * 1000 + j;
    const north = r() < 0.5;
    const row = north ? this.jb : this.jb - 1, far = north ? this.jb - 1 : this.jb;
    const seeds = [], forbidden = new Set();
    for (let i = S.i0; i < S.i1; i++) seeds.push([i, row]);
    for (let i = S.i0 - 1; i <= S.i1; i++) forbidden.add(key(i, far));
    forbidden.add(key(S.i0 - 1, row)); forbidden.add(key(S.i1, row));
    const res = this._growRegion(seeds, forbidden, seeds.length + 2 + Math.floor(r() * 4), true);
    if (!res) return null;
    const plan = { loop: res.loop, sky: true };
    if (r() < 0.5) plan.loop.reverse();
    return plan;
  }

  // a race start on a long, ordinary street of the loop
  _spotOnPlan(plan, ok) {
    const n = plan.loop.length;
    const opts = [];
    for (let k = 0; k < n; k++) {
      const p = plan.loop[k], q = plan.loop[(k + 1) % n];
      const ax = p[0] === q[0] ? 'z' : 'x';
      const line = ax === 'z' ? this.xLines[p[0]] : this.zLines[p[1]];
      if (line.boulevard) continue;
      const [px, pz] = this.nodePos(p[0], p[1]), [qx, qz] = this.nodePos(q[0], q[1]);
      const len = Math.hypot(qx - px, qz - pz);
      if (len < 110) continue;
      // kerb on the racing line's right-hand side
      const dx = (qx - px) / len, dz = (qz - pz) / len;
      const rx = -dz, rz = dx;
      const off = line.w / 2 - 3.2;
      const mx = (px + qx) / 2 + rx * off, mz = (pz + qz) / 2 + rz * off;
      const side = ax === 'z' ? Math.sign(rx) : Math.sign(rz);
      const j = ax === 'z' ? Math.min(p[1], q[1]) : Math.min(p[0], q[0]);
      opts.push({ x: mx, z: mz, ax, side, line, j, block: null, yaw: ax === 'z' ? 0 : Math.PI / 2, start: { edge: k } });
    }
    for (let i = opts.length - 1; i > 0; i--) { const j = Math.floor(this.rng() * (i + 1)); [opts[i], opts[j]] = [opts[j], opts[i]]; }
    return opts.find(ok) || null;
  }

  _buildLocations() {
    this.markers = [];
    const t0 = new THREE.MeshStandardMaterial({ color: 0x1b1c20, roughness: 0.6, metalness: 0.3 });
    for (const loc of this.locations) {
      const color = loc.type === 'event' ? eventColor(loc.event) : LOCATION_STYLE[loc.type].color;
      loc.color = color;
      const mk = createLocationMarker(loc.type, color, loc.type === 'event' ? DIFFICULTIES[loc.event.diff].label : null);
      mk.group.position.set(loc.x, 0, loc.z);
      this.scene.add(mk.group);
      this.markers.push({ loc, ...mk });

      // shop building with a lit sign facing the road
      if (loc.lot) {
        const lot = loc.lot, s = loc.spot;
        const h = 9;
        const bw = Math.min(lot.w, 34), bd = Math.min(lot.d, 30);
        const box = new THREE.Mesh(new THREE.BoxGeometry(bw, h, bd), t0);
        box.position.set(lot.x, CURB + h / 2, lot.z);
        box.castShadow = true; box.receiveShadow = true;
        this.scene.add(box);
        const st = LOCATION_STYLE[loc.type];
        const sub = loc.type === 'dealer' ? 'Tier ' + loc.dealer.tiers.join(' · ') + ' cars' : st.label;
        const signMat = new THREE.MeshStandardMaterial({ map: signTexture(loc.name, sub, color), emissive: 0xffffff, emissiveMap: null, roughness: 0.4 });
        signMat.emissiveMap = signMat.map;
        signMat.emissiveIntensity = 0.8;
        loc.signMat = signMat;
        const sign = new THREE.Mesh(new THREE.PlaneGeometry(16, 4), signMat);
        // face the road: the road is on the opposite side of the lot from the block centre
        const toRoad = s.ax === 'z' ? new THREE.Vector3(-s.side, 0, 0) : new THREE.Vector3(0, 0, -s.side);
        const faceDist = (s.ax === 'z' ? bw : bd) / 2 + 0.05;
        sign.position.set(lot.x + toRoad.x * faceDist, CURB + h - 2.4, lot.z + toRoad.z * faceDist);
        sign.lookAt(sign.position.clone().add(toRoad));
        this.scene.add(sign);
        // glowing door strip
        const door = new THREE.Mesh(new THREE.PlaneGeometry(10, 4.5), new THREE.MeshBasicMaterial({ color: new THREE.Color(color).multiplyScalar(1.4) }));
        door.position.set(lot.x + toRoad.x * (faceDist + 0.02), CURB + 2.3, lot.z + toRoad.z * (faceDist + 0.02));
        door.lookAt(door.position.clone().add(toRoad));
        this.scene.add(door);
      }
    }
  }

  setMarkersVisible(v) { for (const mk of this.markers) mk.group.visible = v; }

  // exit point beside a location (cars leave pointing along the road)
  spawnAt(loc) {
    const s = loc.spot;
    const back = 12;
    if (s.ax === 'z') return { x: loc.x, z: loc.z - back, yaw: 0 };
    return { x: loc.x - back, z: loc.z, yaw: Math.PI / 2 };
  }

  nearestOf(type, x, z) {
    let best = null, bd = Infinity;
    for (const l of this.locations) {
      if (l.type !== type) continue;
      const d = Math.hypot(l.x - x, l.z - z);
      if (d < bd) { bd = d; best = l; }
    }
    return best;
  }

  // ------------------------------------------------------------ map image (minimap + big map)
  _buildMapCanvas() {
    const S = 1200, k = S / (MAP_HALF * 2);
    const c = document.createElement('canvas'); c.width = c.height = S;
    const x = c.getContext('2d');
    x.fillStyle = '#3a3d44'; x.fillRect(0, 0, S, S);
    const tx = (v) => (v + MAP_HALF) * k;
    for (const b of this.blocks) {
      x.fillStyle = b.water ? '#1d4a63' : b.park ? '#25402a' : b.district === 'downtown' ? '#15161a' : b.district === 'midtown' ? '#1b1d22' : '#202228';
      x.fillRect(tx(b.x0), tx(b.z0), (b.x1 - b.x0) * k, (b.z1 - b.z0) * k);
    }
    // skyway
    const sk = this.sky;
    x.fillStyle = '#a7adb8';
    x.fillRect(tx(sk.xw0), tx(sk.z - SKY_HW), (sk.xe0 - sk.xw0) * k, SKY_HW * 2 * k);
    x.fillStyle = '#e0a530';
    x.fillRect(tx(sk.xw0), tx(sk.z) - 0.6, (sk.xe0 - sk.xw0) * k, 1.2);
    x.strokeStyle = '#555a63'; x.lineWidth = 2;
    x.strokeRect(1, 1, S - 2, S - 2);
    this.mapCanvas = c;
    this.mapScale = k;
  }

  // ------------------------------------------------------------ time of day
  setHour(hour, force = false) {
    if (!force && Math.abs(hour - this.hourApplied) < 0.02) return;
    this.hourApplied = hour;
    const T = lightingAt(hour);
    this.time = T;
    this.atmosphere.apply(T);
    this.city.setTime(T);
    this.riverFx?.setNight(T.sky === 'night' || T.lamps > 2.5);
    this.skyFx?.setNight(T.sky === 'night' || T.lamps > 2.5);
    this.fountains?.setNight(T.sky === 'night' || T.lamps > 2.5);
    this.lampMaterial.emissiveIntensity = T.lamps;
    this.poolMaterial.opacity = T.pools;
    this.poolMaterial.visible = T.pools > 0.02;
    for (const m of this.roadMaterials) m.roughness = T.roadRough;
    for (const l of this.locations) if (l.signMat) l.signMat.emissiveIntensity = 0.4 + T.signs * 0.8;
    if (this.skySignMat) this.skySignMat.emissiveIntensity = 0.3 + T.signs * 0.6;
    for (const mk of this.markers) mk.beamMat.uniforms.strength.value = T.sky === 'night' ? 1.3 : 0.75;
  }

  update(dt, focus, time) {
    this.atmosphere.update(focus, time);
    PROP_TIME.value = time;
    this.trees?.update(focus, dt);
    this.lamps?.update(focus, dt);
    this.riverFx?.update(dt, { position: focus }, time);
    this.skyFx?.update(dt);
    if (this.grass) {
      // the grass field exists only near a park: one camera-following draw whatever the number of parks
      this.grass.visible = this.parks.some((P) => focus.x > P.L.x0 - 30 && focus.x < P.L.x1 + 30 && focus.z > P.L.z0 - 30 && focus.z < P.L.z1 + 30);
      this.pigeons.update([focus]);
    }
    for (const mk of this.markers) {
      // beams fade as you approach (the ground decal brightens instead); sprite icon far away
      mk.update(time, Math.hypot(mk.loc.x - focus.x, mk.loc.z - focus.z));
    }
  }

  dispose() { this.atmosphere.dispose(); }
}
