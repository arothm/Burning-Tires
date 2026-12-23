// City traffic cars: one lofted low-poly body per style (plan-view taper, rounded sections, a
// greenhouse with tumblehome, wheel arches, bumpers), a per-style canvas atlas (windows with a faint
// interior, lamps, grille, panel lines, handles, plates, invented badges; alpha = paint mask) and a lamp
// mask that the emissive shader drives from a per-car light bitmask. Wheels are part of the same mesh:
// spin, front-wheel steer, body pitch and roll are applied per instance in the vertex shader, so every
// style is one draw call per LOD. LOD0 (~1.1k tris) within ~40 m, LOD1 (~300) beyond.
import * as THREE from 'three';
import { mergeGeometries, mergeVertices } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, attribute, positionGeometry, normalGeometry, normalLocal, transformNormal, buffer, instanceIndex, uv, texture,
  materialEmissive, uniform, vec2, vec3, vec4, float, fract, sin, cos, dot, floor, mod, select, all, length,
  mix as tmix, smoothstep as tsmooth, step as tstep, clamp as tclamp,
} from 'three/tsl';
import { slots, fxOut } from '../core/nodeMat.js';

export const WHEEL_R = 0.33;
// stations: [z, belt, crown, cabin (greenhouse), width factor]; aFoot/aTop/cTop/cFoot: windscreen and
// rear glass (z); doors: seam positions (z); rearGlass: 'top' (sloped) or 'rear' (in the tail face)
export const STYLES = {
  sedan: {
    len: 4.55, width: 1.8, wheels: [1.36, -1.34], sill: 0.3, doors: [-0.62, 0.38, 1.1], rearGlass: 'top', badge: 'ARVO',
    aFoot: 0.82, aTop: 0.02, cTop: -0.92, cFoot: -1.5,
    st: [[-2.27, 0.7, 0.76, 0, 0.86], [-2.18, 0.86, 0.92, 0, 0.95], [-1.9, 0.92, 0.98, 0, 1], [-1.5, 0.94, 1.0, 1, 1], [-0.92, 0.94, 1.43, 1, 1], [-0.3, 0.92, 1.45, 1, 1], [0.02, 0.9, 1.43, 1, 1], [0.82, 0.86, 0.95, 1, 1], [1.4, 0.82, 0.9, 0, 1], [1.95, 0.78, 0.84, 0, 0.97], [2.2, 0.72, 0.76, 0, 0.9], [2.28, 0.58, 0.62, 0, 0.84]],
  },
  hatch: {
    len: 3.95, width: 1.74, wheels: [1.2, -1.2], sill: 0.3, doors: [-0.5, 0.55], rearGlass: 'top', badge: 'PICO',
    aFoot: 0.92, aTop: 0.22, cTop: -1.35, cFoot: -1.88,
    st: [[-1.98, 0.84, 0.9, 0, 0.92], [-1.88, 0.9, 1.02, 1, 0.97], [-1.35, 0.92, 1.45, 1, 1], [-0.5, 0.92, 1.47, 1, 1], [0.22, 0.9, 1.45, 1, 1], [0.92, 0.84, 0.96, 1, 1], [1.4, 0.8, 0.9, 0, 1], [1.8, 0.76, 0.82, 0, 0.95], [1.97, 0.66, 0.7, 0, 0.88], [2.0, 0.54, 0.58, 0, 0.84]],
  },
  van: {
    len: 4.85, width: 1.96, wheels: [1.5, -1.55], sill: 0.34, doors: [-0.6, 0.95], rearGlass: 'rear', badge: 'MULE',
    aFoot: 1.75, aTop: 1.05, cTop: -2.42, cFoot: -2.43,
    st: [[-2.43, 1.05, 1.98, 1, 0.97], [-2.2, 1.05, 2.02, 1, 1], [-0.6, 1.05, 2.04, 1, 1], [0.6, 1.05, 2.03, 1, 1], [1.05, 1.04, 1.98, 1, 1], [1.75, 1.0, 1.12, 1, 1], [2.1, 0.96, 1.02, 0, 0.98], [2.36, 0.86, 0.9, 0, 0.93], [2.43, 0.6, 0.64, 0, 0.88]],
  },
  pickup: {
    len: 5.1, width: 1.9, wheels: [1.62, -1.58], sill: 0.42, doors: [0.05, 0.98], rearGlass: 'top', badge: 'OXEN', bed: [-2.5, -0.45],
    aFoot: 1.0, aTop: 0.38, cTop: -0.42, cFoot: -0.5,
    st: [[-2.55, 0.98, 1.02, 0, 0.97], [-2.4, 1.02, 1.04, 0, 1], [-0.52, 1.02, 1.04, 0, 1], [-0.5, 1.02, 1.08, 1, 1], [-0.42, 1.02, 1.72, 1, 1], [0.38, 1.0, 1.74, 1, 1], [1.0, 0.98, 1.1, 1, 1], [1.6, 0.96, 1.04, 0, 1], [2.25, 0.9, 0.96, 0, 0.96], [2.52, 0.74, 0.78, 0, 0.9], [2.56, 0.6, 0.64, 0, 0.86]],
  },
};
STYLES.taxi = { ...STYLES.sedan, badge: 'CAB', taxi: true };
// compatibility: the old export name (length/width/wheel positions per style)
export const VARIANTS = STYLES;
export const COLORS = ['#e8e8ea', '#16171a', '#8a9099', '#1d4ed8', '#7c1010', '#2b4a2f', '#c9b28a', '#3d5a80', '#f5c400', '#c81414', '#5b5e63', '#d9d4c7'];
export const TAXI_COLOR = '#f2c200';
export const LIGHT = { head: 1, brake: 2, left: 4, right: 8 };

// ---------------------------------------------------------------- atlas regions (1024 x 512 px)
const R = {
  side: [0, 0, 1024, 128], glass: [0, 128, 1024, 256], top: [0, 256, 512, 512], front: [512, 256, 768, 384], rear: [768, 256, 1024, 384],
  under: [512, 384, 640, 448], sign: [512, 448, 640, 512], rim: [640, 384, 768, 512], tread: [768, 384, 1024, 448], paint: [768, 448, 832, 512],
};
const PLATE = [0.36, 0.08, 0.64, 0.26]; // plate rectangle inside the rear face (u0, v0, u1, v1)

let PLATES = null;
function plateTexture() {
  if (PLATES) return PLATES;
  const c = document.createElement('canvas'); c.width = 256; c.height = 128; const x = c.getContext('2d');
  const r = mulberry32(5), L = 'ABCDEFGHJKLMNPRSTUVWXYZ';
  for (let k = 0; k < 8; k++) {
    const ox = (k % 2) * 128, oy = Math.floor(k / 2) * 32;
    x.fillStyle = '#eceae2'; x.fillRect(ox + 2, oy + 2, 124, 28); x.strokeStyle = '#333'; x.lineWidth = 2; x.strokeRect(ox + 3, oy + 3, 122, 26);
    x.fillStyle = '#2050a0'; x.fillRect(ox + 3, oy + 3, 12, 26);
    x.fillStyle = '#151515'; x.font = 'bold 20px monospace'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText(`${L[Math.floor(r() * L.length)]}${L[Math.floor(r() * L.length)]} ${Math.floor(100 + r() * 899)}`, ox + 70, oy + 17);
  }
  PLATES = new THREE.CanvasTexture(c); PLATES.colorSpace = THREE.SRGBColorSpace;
  return PLATES;
}

// two canvases -> one DataTexture: RGB from the colour canvas, A from the paint mask
function packRGBA(cc, mc) {
  const W = cc.width, H = cc.height, a = cc.getContext('2d').getImageData(0, 0, W, H).data, m = mc.getContext('2d').getImageData(0, 0, W, H).data;
  const out = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let i = 0; i < W; i++) { const s = (y * W + i) * 4, d = ((H - 1 - y) * W + i) * 4; out[d] = a[s]; out[d + 1] = a[s + 1]; out[d + 2] = a[s + 2]; out[d + 3] = m[s]; }
  return out;
}
function dataTex(data, W, H, srgb) {
  const t = new THREE.DataTexture(data, W, H, THREE.RGBAFormat);
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.anisotropy = 4; t.needsUpdate = true;
  return t;
}

const ATLAS = {};
function styleAtlas(name) {
  if (ATLAS[name]) return ATLAS[name];
  const S = STYLES[name], W = 1024, H = 512, r = mulberry32(name.length * 31 + 7);
  const mk = () => { const c = document.createElement('canvas'); c.width = W; c.height = H; return [c, c.getContext('2d')]; };
  const [cc, c] = mk(), [mc, m] = mk(), [lc, l] = mk();
  c.fillStyle = '#202224'; c.fillRect(0, 0, W, H); m.fillStyle = '#000'; m.fillRect(0, 0, W, H); l.fillStyle = '#000'; l.fillRect(0, 0, W, H);
  const len = S.len, z0 = -len / 2;
  const U = (z) => ((z - z0) / len) * 1024; // z -> px in the side/glass strips
  const paint = (x0, y0, w, h, shade = '#f0f0f0') => { c.fillStyle = shade; c.fillRect(x0, y0, w, h); m.fillStyle = '#fff'; m.fillRect(x0, y0, w, h); };
  const trim = (x0, y0, w, h, col) => { c.fillStyle = col; c.fillRect(x0, y0, w, h); m.fillStyle = '#000'; m.fillRect(x0, y0, w, h); };
  // ---- side strip (v: sill at the bottom, belt at the top)
  paint(0, 0, 1024, 128);
  const g = c.createLinearGradient(0, 0, 0, 128); g.addColorStop(0, 'rgba(255,255,255,0.0)'); g.addColorStop(0.35, 'rgba(255,255,255,0.08)'); g.addColorStop(0.6, 'rgba(0,0,0,0.0)'); g.addColorStop(1, 'rgba(0,0,0,0.18)');
  c.fillStyle = g; c.fillRect(0, 0, 1024, 128);
  trim(0, 108, 1024, 20, '#151618'); // sill / rocker trim
  c.fillStyle = 'rgba(0,0,0,0.55)'; for (const dz of S.doors) c.fillRect(U(dz) - 1, 6, 3, 100); // door seams
  c.fillRect(0, 30, 1024, 2); // swage line
  for (let k = 0; k < S.doors.length - 1; k++) { const hx = U(S.doors[k + 1]) - 46; c.fillStyle = '#3a3c40'; c.fillRect(hx, 22, 30, 7); m.fillStyle = '#000'; m.fillRect(hx, 22, 30, 7); } // door handles
  trim(U(S.wheels[0] + 0.55), 40, 14, 6, '#d88a20'); // side repeater
  l.globalCompositeOperation = 'lighter'; // lamp channels add up (a brake lamp is also a tail lamp)
  // lamp mask channels are written as colours: R head, G tail, B brake; indicator goes into the alpha pass below
  const ind = []; // rects that are indicators (A channel)
  ind.push([U(S.wheels[0] + 0.55), 40, 14, 6]);
  if (S.taxi) { trim(0, 64, 1024, 14, '#111'); for (let i = 0; i < 64; i++) { c.fillStyle = i % 2 ? '#111' : '#eee'; c.fillRect(i * 16, 64 + ((i >> 0) % 2 ? 0 : 7), 16, 7); c.fillStyle = i % 2 ? '#eee' : '#111'; c.fillRect(i * 16, 64 + ((i >> 0) % 2 ? 7 : 0), 16, 7); } }
  // ---- glass strip (v: belt at the bottom, roof edge at the top): painted pillars, framed windows
  paint(0, 128, 1024, 128);
  const glassPoly = (zs) => { c.beginPath(); m.beginPath(); zs.forEach(([z, v], i) => { const px = U(z), py = 256 - v * 128; if (i) { c.lineTo(px, py); m.lineTo(px, py); } else { c.moveTo(px, py); m.moveTo(px, py); } }); c.closePath(); m.closePath(); };
  const win = (zs) => {
    glassPoly(zs); m.fillStyle = '#000'; m.fill(); c.fillStyle = '#0f1418'; c.fill();
    // faint interior: seat backs and headrests, then a sky reflection streak
    c.save(); c.clip();
    for (const sz of [S.cTop + (S.aTop - S.cTop) * 0.25, S.cTop + (S.aTop - S.cTop) * 0.7]) { c.fillStyle = 'rgba(70,74,80,0.55)'; c.fillRect(U(sz) - 22, 256 - 0.55 * 128, 44, 0.5 * 128); c.beginPath(); c.ellipse(U(sz), 256 - 0.72 * 128, 14, 10, 0, 0, 6.3); c.fill(); }
    const rg = c.createLinearGradient(0, 128, 1024, 256); rg.addColorStop(0, 'rgba(160,180,200,0.0)'); rg.addColorStop(0.45, 'rgba(170,190,210,0.22)'); rg.addColorStop(0.55, 'rgba(170,190,210,0.0)'); c.fillStyle = rg; c.fillRect(0, 128, 1024, 128);
    c.restore();
    c.strokeStyle = '#0a0a0a'; c.lineWidth = 5; glassPoly(zs); c.stroke();
  };
  const v0 = 0.12, v1 = 0.9;
  if (S.rearGlass === 'rear') { // van: front door glass and one side window
    win([[S.aFoot - 0.12, v0], [S.aTop + 0.05, v1], [S.doors[1] - 0.1, v1], [S.doors[1] - 0.1, v0]]);
    win([[S.doors[0] + 0.15, v0 + 0.1], [S.doors[0] + 0.15, v1 - 0.08], [S.doors[1] - 0.35, v1 - 0.08], [S.doors[1] - 0.35, v0 + 0.1]]);
  } else {
    const bz = S.doors[S.doors.length - 2] + 0.05; // B pillar
    win([[S.aFoot - 0.1, v0], [S.aTop + 0.06, v1], [bz + 0.06, v1], [bz + 0.06, v0]]);
    win([[bz - 0.06, v0], [bz - 0.06, v1], [S.cTop + 0.1, v1], [S.cFoot + 0.22, v0]]);
  }
  // ---- top (u across, v rear -> front)
  paint(0, 256, 512, 256);
  const T = (z) => 512 - ((z - z0) / len) * 256; // z -> px (front at the top)
  const band = (za, zb, col) => { const y0 = T(Math.max(za, zb)), y1 = T(Math.min(za, zb)); trim(14, y0, 484, y1 - y0, col); };
  band(S.aTop, S.aFoot, '#121820'); // windscreen
  if (S.rearGlass === 'top') band(S.cFoot, S.cTop, '#121820');
  c.fillStyle = 'rgba(0,0,0,0.5)'; c.fillRect(0, T(S.aFoot) + 2, 512, 2); c.fillRect(60, T(S.st[S.st.length - 1][0]) + 4, 2, T(S.aFoot) - T(S.st[S.st.length - 1][0])); c.fillRect(450, T(S.st[S.st.length - 1][0]) + 4, 2, T(S.aFoot) - T(S.st[S.st.length - 1][0]));
  if (S.bed) { trim(40, T(S.bed[1]), 432, T(S.bed[0]) - T(S.bed[1]), '#1c1c1c'); for (let k = 0; k < 8; k++) { c.fillStyle = '#2a2a2a'; c.fillRect(40, T(S.bed[1]) + 6 + k * ((T(S.bed[0]) - T(S.bed[1])) / 8), 432, 3); } }
  // windscreen wipers and a reflection
  c.fillStyle = '#050505'; c.fillRect(120, T(S.aFoot) - 6, 120, 3); c.fillRect(280, T(S.aFoot) - 6, 120, 3);
  // ---- front face (u across, v up)
  paint(512, 256, 256, 128);
  trim(512, 352, 256, 32, '#1a1b1d'); // lower bumper
  trim(560, 318, 160, 30, '#0c0d0e'); for (let i = 0; i < 9; i++) { c.fillStyle = '#26282b'; c.fillRect(562, 321 + i * 3, 156, 1); } // grille
  c.fillStyle = '#b8bcc0'; c.font = 'bold 12px sans-serif'; c.textAlign = 'center'; c.fillText(S.badge, 640, 316);
  for (const sx of [1, -1]) {
    const hx = sx > 0 ? 690 : 534, hy = 272;
    trim(hx, hy, 44, 18, '#cfd4d8'); c.fillStyle = '#f4f6f8'; c.beginPath(); c.ellipse(hx + 22, hy + 9, 8, 6, 0, 0, 6.3); c.fill();
    l.fillStyle = 'rgb(255,0,0)'; l.fillRect(hx, hy, 44, 18);
    trim(sx > 0 ? 736 : 520, 272, 10, 18, '#d88a20'); ind.push([sx > 0 ? 736 : 520, 272, 10, 18]);
  }
  // ---- rear face
  paint(768, 256, 256, 128);
  trim(768, 356, 256, 28, '#1a1b1d');
  if (S.rearGlass === 'rear') { trim(784, 262, 104, 40, '#121820'); trim(896, 262, 112, 40, '#121820'); c.fillStyle = '#000'; c.fillRect(893, 260, 3, 96); } // van rear door glass
  for (const sx of [1, -1]) {
    const tx = sx > 0 ? 960 : 774, ty = S.rearGlass === 'rear' ? 306 : 276;
    trim(tx, ty, 50, 20, '#9a0c08'); c.fillStyle = '#d0201a'; c.fillRect(tx + 4, ty + 3, 42, 6);
    l.fillStyle = 'rgb(0,255,0)'; l.fillRect(tx, ty, 50, 20); l.fillStyle = 'rgb(0,255,255)'; l.fillRect(sx > 0 ? tx : tx + 25, ty + 10, 25, 10);
    trim(sx > 0 ? 960 : 774, ty + 20, 50, 6, '#d88a20'); ind.push([sx > 0 ? 960 : 774, ty + 20, 50, 6]);
  }
  trim(768 + PLATE[0] * 256, 384 - PLATE[3] * 128, (PLATE[2] - PLATE[0]) * 256, (PLATE[3] - PLATE[1]) * 128, '#e8e6de');
  c.fillStyle = '#b8bcc0'; c.font = 'bold 12px sans-serif'; c.textAlign = 'center'; c.fillText(S.badge, 896, 340);
  // ---- small regions
  trim(...[R.under[0], R.under[1], 128, 64], '#0c0c0d');
  paint(R.paint[0], R.paint[1], 64, 64);
  trim(R.sign[0], R.sign[1], 128, 64, '#f6e9a0'); c.fillStyle = '#222'; c.font = 'bold 28px sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('CAB', 576, 480);
  // rim (u, v over the wheel face; not paint): dark tyre ring, alloy spokes painted in
  trim(640, 384, 128, 128, '#141414'); c.save(); c.translate(704, 448);
  c.fillStyle = '#9aa0a6'; c.beginPath(); c.arc(0, 0, 44, 0, 6.3); c.fill(); c.fillStyle = '#2a2c2e';
  for (let k = 0; k < 5; k++) { c.rotate((Math.PI * 2) / 5); c.beginPath(); c.moveTo(10, -9); c.lineTo(38, -14); c.lineTo(38, 2); c.lineTo(12, 4); c.fill(); }
  c.fillStyle = '#c8ccd0'; c.beginPath(); c.arc(0, 0, 9, 0, 6.3); c.fill(); c.restore();
  trim(768, 384, 256, 64, '#161616'); for (let i = 0; i < 32; i++) { c.fillStyle = '#0a0a0a'; c.fillRect(768 + i * 8, 386, 4, 60); }
  // indicators into the lamp alpha
  const lamp = l.getImageData(0, 0, W, H).data; const ldata = new Uint8Array(W * H * 4);
  const indMask = new Uint8Array(W * H); for (const [x0, y0, w, h] of ind) for (let y = Math.floor(y0); y < y0 + h; y++) for (let i = Math.floor(x0); i < x0 + w; i++) if (i >= 0 && i < W && y >= 0 && y < H) indMask[y * W + i] = 255;
  for (let y = 0; y < H; y++) for (let i = 0; i < W; i++) { const s = (y * W + i) * 4, d = ((H - 1 - y) * W + i) * 4; ldata[d] = lamp[s]; ldata[d + 1] = lamp[s + 1]; ldata[d + 2] = lamp[s + 2]; ldata[d + 3] = indMask[y * W + i]; }
  // fine grime in the paint
  for (let i = 0; i < 2500; i++) { c.fillStyle = `rgba(0,0,0,${r() * 0.05})`; c.fillRect(r() * 1024, r() * 512, 2, 2); }
  ATLAS[name] = { map: dataTex(packRGBA(cc, mc), W, H, true), lamps: dataTex(ldata, W, H, false) };
  return ATLAS[name];
}

// ---------------------------------------------------------------- geometry
function regionUV(Rg, u, v) { return [(Rg[0] + u * (Rg[2] - Rg[0])) / 1024, 1 - (Rg[1] + (1 - v) * (Rg[3] - Rg[1])) / 512]; }

function buildBody(S, lod) {
  const hw = S.width / 2, len = S.len, z0 = -len / 2;
  // stations: the style's keyframes plus wheel-arch samples (LOD0), sorted rear -> front
  const key = S.st;
  const zs = new Set(key.map((k) => k[0]));
  const archR = WHEEL_R * 1.14;
  if (lod === 0) for (const wz of S.wheels) for (const f of [-1, -0.8, -0.45, 0, 0.45, 0.8, 1]) zs.add(+(wz + f * archR).toFixed(4));
  else for (const wz of S.wheels) for (const f of [-1, 0, 1]) zs.add(+(wz + f * archR).toFixed(4));
  let Z = [...zs].sort((a, b) => a - b);
  if (lod === 1) Z = Z.filter((z, i) => i === 0 || i === Z.length - 1 || key.some((k, ki) => k[0] === z && (ki % 2 === 0 || k[3] !== key[ki - 1]?.[3])) || S.wheels.some((wz) => Math.abs(z - wz) <= archR + 1e-3));
  const lerpKey = (z) => {
    for (let i = 0; i < key.length - 1; i++) if (z >= key[i][0] && z <= key[i + 1][0]) {
      const t = (z - key[i][0]) / (key[i + 1][0] - key[i][0] || 1), a = key[i], b = key[i + 1];
      return [a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] && b[3] ? 1 : 0, a[4] + (b[4] - a[4]) * t];
    }
    const k = z < key[0][0] ? key[0] : key[key.length - 1]; return [k[1], k[2], k[3], k[4]];
  };
  const sillAt = (z) => {
    let s = S.sill;
    for (const wz of S.wheels) { const d = z - wz; if (Math.abs(d) < archR) s = Math.max(s, WHEEL_R + Math.sqrt(archR * archR - d * d)); }
    return s;
  };
  // section (right half, bottom centre -> top centre), with a band id per segment
  const section = (z) => {
    const [belt, crown, cabin, wf] = lerpKey(z), w = hw * wf, sill = sillAt(z);
    const p2y = Math.min(sill + 0.14, belt - 0.14), p3y = Math.max(p2y + 0.02, belt - 0.1);
    const gw = w * (cabin ? 0.74 : 0.6);
    const pts = lod === 0
      ? [[0, sill], [w * 0.9, sill], [w, p2y], [w * 1.01, (p2y + p3y) / 2], [w, p3y], [w * 0.97, belt], cabin ? [w * 0.92, belt + 0.03] : [w * 0.84, belt + (crown - belt) * 0.5], cabin ? [gw, crown - 0.05] : [w * 0.55, crown - 0.01], [0, crown]]
      : [[0, sill], [w * 0.95, sill], [w, p3y], [w * 0.97, belt], cabin ? [gw, crown - 0.05] : [w * 0.55, crown - 0.01], [0, crown]];
    return pts;
  };
  // band of each segment of the section: 0 under, 1 side, 2 upper side (glass strip), 3 top
  const bands = lod === 0 ? [0, 1, 1, 1, 1, 2, 2, 3] : [0, 1, 1, 2, 3];
  const secs = Z.map((z) => ({ z, pts: section(z), key: lerpKey(z), sill: sillAt(z) }));
  const pos = [], uv = [];
  const push = (p, t) => { pos.push(...p); uv.push(...t); };
  const uvFor = (band, z, x, idx, nPts, sec) => {
    const u = (z - z0) / len;
    if (band === 0) return regionUV(R.under, 0.5, 0.5);
    if (band === 1) { const [belt] = sec.key; return regionUV(R.side, u, Math.min(1, Math.max(0, (x[1] - sec.sill) / Math.max(0.05, belt - sec.sill)))); }
    if (band === 2) { const [belt, crown] = sec.key; return regionUV(R.glass, u, Math.min(1, Math.max(0, (x[1] - belt) / Math.max(0.05, crown - belt - 0.05)))); }
    return regionUV(R.top, 0.5 + x[0] / (2 * hw), u);
  };
  for (let i = 0; i < secs.length - 1; i++) {
    const A = secs[i], B = secs[i + 1];
    for (let k = 0; k < A.pts.length - 1; k++) {
      const band = bands[k];
      for (const sd of [1, -1]) {
        const a0 = [A.pts[k][0] * sd, A.pts[k][1], A.z], a1 = [A.pts[k + 1][0] * sd, A.pts[k + 1][1], A.z];
        const b0 = [B.pts[k][0] * sd, B.pts[k][1], B.z], b1 = [B.pts[k + 1][0] * sd, B.pts[k + 1][1], B.z];
        const ua0 = uvFor(band, A.z, A.pts[k].map((v, j) => (j === 0 ? v * sd : v)), k, 0, A), ua1 = uvFor(band, A.z, A.pts[k + 1].map((v, j) => (j === 0 ? v * sd : v)), k + 1, 0, A);
        const ub0 = uvFor(band, B.z, B.pts[k].map((v, j) => (j === 0 ? v * sd : v)), k, 0, B), ub1 = uvFor(band, B.z, B.pts[k + 1].map((v, j) => (j === 0 ? v * sd : v)), k + 1, 0, B);
        // outward winding: right side (sd = 1) a0, b0, b1 / a0, b1, a1; mirrored on the left
        if (sd > 0) { push(a0, ua0); push(b1, ub1); push(b0, ub0); push(a0, ua0); push(a1, ua1); push(b1, ub1); }
        else { push(a0, ua0); push(b0, ub0); push(b1, ub1); push(a0, ua0); push(b1, ub1); push(a1, ua1); }
      }
    }
  }
  // end caps: fan over the full loop, mapped onto the front / rear faces
  for (const [sec, front] of [[secs[secs.length - 1], true], [secs[0], false]]) {
    const loop = [...sec.pts.map((p) => [p[0], p[1]]), ...sec.pts.slice(1, -1).reverse().map((p) => [-p[0], p[1]])];
    const ymin = Math.min(...loop.map((p) => p[1])), ymax = Math.max(...loop.map((p) => p[1])), w = Math.max(...loop.map((p) => Math.abs(p[0])));
    const c = [0, (ymin + ymax) / 2];
    const Rg = front ? R.front : R.rear;
    const fuv = (p) => regionUV(Rg, front ? 0.5 + p[0] / (2 * w) : 0.5 - p[0] / (2 * w), (p[1] - ymin) / (ymax - ymin));
    for (let k = 0; k < loop.length; k++) {
      const p = loop[k], q = loop[(k + 1) % loop.length];
      const P = [p[0], p[1], sec.z], Q = [q[0], q[1], sec.z], C = [c[0], c[1], sec.z];
      if (front) { push(C, fuv(c)); push(P, fuv(p)); push(Q, fuv(q)); } else { push(C, fuv(c)); push(Q, fuv(q)); push(P, fuv(p)); }
    }
  }
  let g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  // smooth within each band (vertices shared where position and uv match), creases at band edges
  g = mergeVertices(g, 1e-4); g.computeVertexNormals();
  return g.toNonIndexed();
}

function wheel(S, lod, cx, cz, front) {
  const n = lod === 0 ? 18 : 8, w = 0.22;
  const tread = new THREE.CylinderGeometry(WHEEL_R, WHEEL_R, w, n, 1, true).rotateZ(Math.PI / 2).toNonIndexed();
  { const uv = tread.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...regionUV(R.tread, uv.getX(i), uv.getY(i))); }
  const face = new THREE.CircleGeometry(WHEEL_R, n).rotateY(Math.PI / 2).translate(w / 2, 0, 0).toNonIndexed();
  { const uv = face.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...regionUV(R.rim, uv.getX(i), uv.getY(i))); }
  const parts = [tread, face];
  if (lod === 0) { const inner = new THREE.CircleGeometry(WHEEL_R, n).rotateY(-Math.PI / 2).translate(-w / 2, 0, 0).toNonIndexed(); const uv = inner.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...regionUV(R.under, 0.5, 0.5)); parts.push(inner); }
  let g = mergeGeometries(parts); parts.forEach((p) => p.dispose());
  if (cx < 0) g.rotateY(Math.PI); // the rim face looks outward on both sides
  g.translate(cx, WHEEL_R, cz);
  const nv = g.attributes.position.count, aw = new Float32Array(nv * 4);
  for (let i = 0; i < nv; i++) aw.set([cx, WHEEL_R, cz, front ? 2 : 1], i * 4);
  g.setAttribute('aWheel', new THREE.BufferAttribute(aw, 4));
  return g;
}

function boxUV(w, h, d, x, y, z, Rg, opt = 0) {
  const g = new THREE.BoxGeometry(w, h, d).translate(x, y, z).toNonIndexed();
  const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...regionUV(Rg, uv.getX(i), uv.getY(i)));
  g.setAttribute('aOpt', new THREE.BufferAttribute(new Float32Array(g.attributes.position.count).fill(opt), 1));
  return g;
}

const GEO = {};
export function trafficGeometry(name, lod) {
  const k = name + lod;
  if (GEO[k]) return GEO[k];
  const S = STYLES[name], hw = S.width / 2;
  const body = buildBody(S, lod);
  body.setAttribute('aOpt', new THREE.BufferAttribute(new Float32Array(body.attributes.position.count), 1));
  const parts = [body];
  const roofY = Math.max(...S.st.map((s) => s[2]));
  if (lod === 0) {
    // mirrors at the A-pillar foot
    const kA = S.st.find((s) => s[0] >= S.aFoot - 0.01) || S.st[S.st.length - 1];
    for (const sd of [1, -1]) parts.push(boxUV(0.08, 0.12, 0.2, sd * (hw + 0.06), kA[1] + 0.12, S.aFoot - 0.12, R.paint));
    // pickup bed rails, taxi roof sign, optional roof rack (aOpt 1 = rack, 2 = sign)
    if (S.bed) for (const sd of [1, -1]) parts.push(boxUV(0.06, 0.08, S.bed[1] - S.bed[0], sd * (hw - 0.05), 1.07, (S.bed[0] + S.bed[1]) / 2, R.paint));
    const rz = (S.aTop + S.cTop) / 2, rl = Math.max(0.6, (S.aTop - S.cTop) * 0.8);
    for (const sd of [1, -1]) parts.push(boxUV(0.04, 0.05, rl, sd * hw * 0.55, roofY + 0.03, rz, R.under, 1));
    for (const f of [-0.35, 0.35]) parts.push(boxUV(hw * 1.15, 0.03, 0.04, 0, roofY + 0.07, rz + f * rl, R.under, 1));
  }
  if (S.taxi) parts.push(boxUV(0.72, 0.2, 0.26, 0, roofY + 0.1, (S.aTop + S.cTop) / 2, R.sign, 2));
  for (const p of parts) if (!p.attributes.aWheel) p.setAttribute('aWheel', new THREE.BufferAttribute(new Float32Array(p.attributes.position.count * 4), 4));
  for (const [i, wz] of S.wheels.entries()) for (const sd of [1, -1]) { const w = wheel(S, lod, sd * (hw - 0.13), wz, i === 0); w.setAttribute('aOpt', new THREE.BufferAttribute(new Float32Array(w.attributes.position.count), 1)); parts.push(w); }
  for (const p of parts) { if (!p.attributes.normal) p.computeVertexNormals(); }
  const g = mergeGeometries(parts); parts.forEach((p) => p.dispose());
  g.computeBoundingSphere();
  GEO[k] = g;
  return g;
}

// ---------------------------------------------------------------- material
// rotations as in the old GLSL rX / rY / rZ (column-major mat3)
const rX = (a, v) => { const c = cos(a), s = sin(a); return vec3(v.x, c.mul(v.y).sub(s.mul(v.z)), s.mul(v.y).add(c.mul(v.z))); };
const rY = (a, v) => { const c = cos(a), s = sin(a); return vec3(c.mul(v.x).add(s.mul(v.z)), v.y, s.negate().mul(v.x).add(c.mul(v.z))); };
const rZ = (a, v) => { const c = cos(a), s = sin(a); return vec3(c.mul(v.x).sub(s.mul(v.y)), s.mul(v.x).add(c.mul(v.y)), v.z); };
const tH = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
const tN = (p) => { const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2))); return tmix(tmix(tH(i), tH(i.add(vec2(1, 0))), f.x), tmix(tH(i.add(vec2(0, 1))), tH(i.add(vec2(1, 1))), f.x), f.y); };

function trafficMaterial(name, U) {
  const A = styleAtlas(name);
  const m = new THREE.MeshStandardMaterial({ map: A.map, roughness: 0.4, metalness: 0.35, envMapIntensity: 1.1 });
  const aWheel = attribute('aWheel', 'vec4'), aOpt = attribute('aOpt', 'float'), aCol = attribute('aCol', 'vec3');
  const aDrive = attribute('aDrive', 'vec4'), aMisc = attribute('aMisc', 'vec4');
  // wheels spin (and the fronts steer) about their hub; the body pitches and rolls about a point above the floor
  const isWheel = aWheel.w.greaterThan(0.5);
  const piv = select(isWheel, aWheel.xyz, vec3(0, 0.45, 0));
  const rot = (v) => {
    const w0 = rX(aDrive.x, v);
    return select(isWheel, select(aWheel.w.greaterThan(1.5), rY(aDrive.y, w0), w0), rX(aDrive.z, rZ(aDrive.w, v)));
  };
  const tex = texture(A.map), vObj = positionGeometry;
  const tPaint = tex.a;
  const tDirt = aMisc.x.mul(tsmooth(0.95, 0.25, vObj.y)).mul(tN(vObj.xz.mul(3).add(vObj.y.mul(5))).mul(0.55).add(0.45));
  const pr0 = vec2((768 + PLATE[0] * 256) / 1024, 1 - (384 - PLATE[1] * 128) / 512), pr1 = vec2((768 + PLATE[2] * 256) / 1024, 1 - (384 - PLATE[3] * 128) / 512);
  slots(m, {
    // the pivots act before the instance matrix: rebuild it here (positionNode runs after instancing)
    position: ({ object }) => {
      let p = piv.add(rot(positionGeometry.sub(piv)));
      p = select(aOpt.greaterThan(0.5).and(aOpt.lessThan(1.5)).and(aMisc.w.lessThan(0.5)), vec3(0, 0.6, 0), p); // no roof rack
      if (!object?.isInstancedMesh) return p;
      const IM = buffer(object.instanceMatrix.array, 'mat4', Math.max(object.instanceMatrix.count, 1)).element(instanceIndex);
      normalLocal.assign(transformNormal(rot(normalGeometry), IM));
      return IM.mul(vec4(p, 1)).xyz;
    },
    color: () => {
      let c = tmix(tex.rgb, tex.rgb.mul(aCol), tPaint);
      // number plate (rear face): one of eight plates per car
      const q = uv().sub(pr0).div(pr1.sub(pr0));
      const k = mod(aMisc.y, 8), cell = vec2(mod(k, 2), floor(k.div(2)));
      const plate = texture(plateTexture(), vec2(cell.x.add(q.x).mul(0.5), float(1).sub(cell.y.add(1).sub(q.y).mul(0.25)))).rgb;
      c = select(all(q.greaterThan(vec2(0))).and(all(q.lessThan(vec2(1)))), plate, c);
      // road dirt, heavier low down
      c = tmix(c, vec3(0.16, 0.13, 0.1), tclamp(tDirt, 0, 0.8));
      return vec4(c, 1);
    },
    roughness: () => tmix(0.55, 0.32, tPaint).add(tDirt.mul(0.4)),
    metalness: () => tmix(0.1, 0.25, tPaint).mul(float(1).sub(tDirt)),
    emissive: () => {
      const L = texture(A.lamps, uv());
      const bits = aMisc.z;
      const head = mod(bits, 2), brake = mod(floor(bits.div(2)), 2), left = mod(floor(bits.div(4)), 2), right = mod(floor(bits.div(8)), 2);
      const blink = tstep(0.5, fract(U.uTime.mul(1.6).add(aMisc.y.mul(0.13))));
      const ind = select(vObj.x.greaterThan(0), left, right).mul(blink);
      const e = vec3(1, 0.95, 0.85).mul(L.r).mul(head.mul(3.5).add(0.12))
        .add(vec3(1, 0.03, 0.02).mul(L.g).mul(head).mul(0.6))
        .add(vec3(1, 0.02, 0.01).mul(L.b).mul(brake).mul(1.8))
        .add(vec3(1, 0.45, 0).mul(L.a).mul(ind).mul(3.5));
      const sign = select(aOpt.greaterThan(1.5), vec3(1, 0.85, 0.35).mul(U.uNight.mul(1.6).add(0.3)), vec3(0));
      return materialEmissive.add(e).add(sign);
    },
  });
  return m;
}

// ---------------------------------------------------------------- renderer: one draw per style per LOD
export class TrafficCars {
  constructor(max = 24, { lodDist = 40, castShadow = true } = {}) {
    this.max = max; this.lodDist = lodDist;
    this.U = { uTime: PROP_TIME, uNight: uniform(0) };
    this.group = new THREE.Group(); this.group.name = 'traffic-cars';
    this.meshes = {};
    this.mats = [];
    for (const name of Object.keys(STYLES)) {
      const mat = trafficMaterial(name, this.U); this.mats.push(mat);
      this.meshes[name] = [0, 1].map((lod) => {
        const base = trafficGeometry(name, lod), g = new THREE.BufferGeometry();
        for (const k in base.attributes) g.setAttribute(k, base.attributes[k]);
        g.boundingSphere = base.boundingSphere;
        const add = (k, n) => { const a = new THREE.InstancedBufferAttribute(new Float32Array(max * n), n); a.setUsage(THREE.DynamicDrawUsage); g.setAttribute(k, a); };
        add('aCol', 3); add('aDrive', 4); add('aMisc', 4);
        const m = new THREE.InstancedMesh(g, mat, max);
        m.count = 0; m.frustumCulled = false; m.castShadow = castShadow && lod === 0; m.receiveShadow = true;
        m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); m.name = `traffic-${name}-lod${lod}`;
        this.group.add(m);
        return m;
      });
    }
    // headlight pools on the road (one instanced draw for all cars)
    const pg = new THREE.PlaneGeometry(4.2, 9).rotateX(-Math.PI / 2).translate(0, 0.05, 6.2);
    const pm = new NodeMaterial();
    pm.transparent = true; pm.depthWrite = false; pm.blending = THREE.AdditiveBlending;
    pm.polygonOffset = true; pm.polygonOffsetFactor = -2;
    pm.fragmentNode = Fn(() => {
      const v = uv(), p = vec2(v.x.sub(0.5).mul(2), v.y);
      const a = tsmooth(1, 0.2, length(vec2(p.x.mul(float(1.4).sub(p.y.mul(0.6))), p.y.sub(0.35).mul(1.6)))).mul(tsmooth(0, 0.15, p.y));
      return vec4(vec3(1, 0.9, 0.7).mul(a).mul(0.35), 1);
    })();
    fxOut(pm);
    this.pools = new THREE.InstancedMesh(pg, pm, max * 5);
    this.pools.count = 0; this.pools.frustumCulled = false; this.pools.renderOrder = 1; this.pools.userData.noShadow = true; this.pools.name = 'traffic-pools';
    this.group.add(this.pools);
    this._c = new THREE.Color();
  }

  begin(focus, night) { this.focus = focus; this.night = night; this.U.uNight.value = night ? 1 : 0; this.n = {}; this.np = 0; for (const k in this.meshes) this.n[k] = [0, 0]; }

  // style, matrix (world), p: { color, wheelRot, steer, pitch, roll, dirt, plate, lights, rack }
  add(style, matrix, p) {
    const e = matrix.elements;
    let lod = 0;
    if (this.forcedLod != null) lod = this.forcedLod;
    else if (this.focus) { const dx = e[12] - this.focus.x, dz = e[14] - this.focus.z; lod = dx * dx + dz * dz > this.lodDist * this.lodDist ? 1 : 0; }
    const M = this.meshes[style][lod], k = this.n[style][lod];
    if (k >= this.max) return;
    this.n[style][lod]++;
    M.setMatrixAt(k, matrix);
    const g = M.geometry.attributes, c = this._c.set(p.color);
    g.aCol.setXYZ(k, c.r, c.g, c.b);
    g.aDrive.setXYZW(k, p.wheelRot || 0, p.steer || 0, p.pitch || 0, p.roll || 0);
    g.aMisc.setXYZW(k, p.dirt || 0, p.plate || 0, p.lights || 0, p.rack ? 1 : 0);
    if (this.night && (p.lights & LIGHT.head) && this.np < this.max * 5) this.pools.setMatrixAt(this.np++, matrix);
  }

  end() {
    for (const k in this.meshes) this.meshes[k].forEach((M, lod) => {
      M.count = this.n[k][lod]; M.visible = M.count > 0;
      M.instanceMatrix.needsUpdate = true;
      for (const a of ['aCol', 'aDrive', 'aMisc']) M.geometry.attributes[a].needsUpdate = true;
    });
    this.pools.count = this.np; this.pools.visible = this.np > 0; this.pools.instanceMatrix.needsUpdate = true;
  }

  dispose() {
    for (const k in this.meshes) for (const M of this.meshes[k]) M.geometry.dispose();
    this.mats.forEach((m) => m.dispose());
    this.pools.geometry.dispose(); this.pools.material.dispose();
  }
}
