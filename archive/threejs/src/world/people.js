// Instanced people with vertex-texture animation.
// A 13-bone rigid skeleton; clips (walk, idle, phone, run, jump-away) are baked at startup into a
// float data texture of bone rotations + pivots. Each instance carries two clips + phases and a
// blend weight; the vertex shader skins every vertex to its bone. No per-person CPU skinning.
// LOD0 ≈ 700 tris, LOD1 ≤ 200 tris (same animation), LOD2 a 2-tri camera-facing card.
// Clothes: a small canvas atlas (greyscale detail) tinted per instance (packed RGB attributes),
// with garment styles and optional props (phone, bag, backpack, long hair) switched by mask bits.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import {
  Fn, attribute, varyingProperty, texture, textureLoad, uniformArray, uv, int, ivec2, vec2, vec3, vec4, float, floor, fract,
  mod, pow, dot, mix, normalize, select, step, cos, sin, clamp as tclamp, min as tmin, positionGeometry, normalGeometry,
  cameraPosition, cameraViewMatrix, modelWorldMatrix, modelWorldMatrixInverse, transformNormalToView, materialColor,
} from 'three/tsl';
import { slots } from '../core/nodeMat.js';

export const SHIRTS = ['#c0392b', '#2c3e50', '#ecf0f1', '#27ae60', '#2980b9', '#8e44ad', '#f39c12', '#7f8c8d', '#16a085', '#d35400', '#1b1b1b', '#e84393'];
export const SKINS = ['#f1c27d', '#e0ac69', '#c68642', '#8d5524', '#ffdbac', '#a8714a'];
const BOTTOMS = ['#2b3442', '#1f2a44', '#3a3f4a', '#4a3b2c', '#6b6f75', '#1b1b1b', '#5a6b3a', '#c8b89a'];
const HAIRS = ['#1b140f', '#2a1d14', '#4a3020', '#7a5a35', '#b8925a', '#d9c27a', '#8a8a8a', '#a0402a'];
const SHOES = ['#202020', '#f2f2f2', '#5a3a22', '#2a3550', '#8a1a1a'];

export const CLIPS = ['walk', 'idle', 'phone', 'run', 'jump'];
export const CLIP = { walk: 0, idle: 1, phone: 2, run: 3, jump: 4 };
const FRAMES = [24, 40, 40, 20, 30], LOOP = [1, 1, 1, 1, 0];
export const STRIDE = { walk: 1.42, run: 2.5 }; // metres per cycle at scale 1
export const DUR = { idle: 5, phone: 6, jump: 0.9 };
export const MASK = { phone: 1, bag: 2, backpack: 4, longHair: 8 };
const TOP = { tee: 0, long: 1, jacket: 2, hoodie: 3, dress: 4 }, BOTTOM = { trousers: 0, jeans: 1, shorts: 2, skirt: 3 };

// ---------------------------------------------------------------- skeleton
const V = (x, y, z) => new THREE.Vector3(x, y, z);
const BONES = [
  [-1, V(0, 0.96, 0)], [0, V(0, 1.12, 0)], [1, V(0, 1.5, 0)],
  [1, V(0.2, 1.43, 0)], [3, V(0.215, 1.15, 0)], [1, V(-0.2, 1.43, 0)], [5, V(-0.215, 1.15, 0)],
  [0, V(0.095, 0.93, 0)], [7, V(0.1, 0.51, 0)], [8, V(0.1, 0.09, 0)],
  [0, V(-0.095, 0.93, 0)], [10, V(-0.1, 0.51, 0)], [11, V(-0.1, 0.09, 0)],
];
const NB = BONES.length;
// slots (what a vertex is: decides its colour)
const S = { skin: 0, torso: 1, upperArm: 2, forearm: 3, hand: 4, pelvis: 5, thigh: 6, shin: 7, shoe: 8, hair: 9, face: 10, skirt: 11, bag: 12, phone: 13, longHair: 14, backpack: 15 };

// ---------------------------------------------------------------- clips (local Euler per bone + root offset)
const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
function pose(clip, u) {
  const R = Array.from({ length: NB }, () => [0, 0, 0]), off = [0, 0, 0];
  const ph = u * Math.PI * 2, s = Math.sin(ph), c = Math.cos(ph);
  const legs = (thA, knA, knB, lean = 0) => {
    for (const [t, k, f, sg] of [[7, 8, 9, 1], [10, 11, 12, -1]]) {
      const ss = s * sg, cc = c * sg;
      R[t][0] = -thA * ss - lean;
      R[k][0] = knA + knB * Math.pow(Math.max(0, cc), 1.6);
      R[f][0] = -(R[t][0] + R[k][0]) * 0.85 + 0.3 * Math.max(0, -ss);
    }
  };
  if (clip === 0) { // walk
    off[1] = 0.022 * Math.cos(2 * ph) - 0.012;
    R[0] = [0, 0.07 * s, 0.04 * c];
    R[1] = [0.03, -0.11 * s, -0.02 * c]; R[2] = [-0.02, 0.05 * s, 0];
    legs(0.42, 0.06, 0.95);
    R[3] = [0.32 * s, 0, 0.09]; R[5] = [-0.32 * s, 0, -0.09];
    R[4] = [-0.28 - 0.18 * Math.max(0, -s), 0, 0]; R[6] = [-0.28 - 0.18 * Math.max(0, s), 0, 0];
  } else if (clip === 3) { // run
    off[1] = 0.045 * Math.cos(2 * ph) - 0.05;
    R[0] = [0.1, 0.12 * s, 0.05 * c];
    R[1] = [0.12, -0.2 * s, 0]; R[2] = [-0.18, 0.08 * s, 0];
    legs(0.78, 0.3, 1.5, 0.12);
    R[3] = [0.7 * s, 0, 0.12]; R[5] = [-0.7 * s, 0, -0.12];
    R[4] = [-1.45 - 0.2 * s, 0, 0]; R[6] = [-1.45 + 0.2 * s, 0, 0];
  } else if (clip === 1 || clip === 2) { // idle (weight shift, looking around) / phone
    off[0] = 0.03 * s; off[1] = -0.005 - 0.006 * Math.abs(s);
    R[0] = [0, 0.04 * s, -0.035 * s];
    R[7] = [0, 0, 0.035 * s]; R[10] = [0, 0, 0.035 * s];
    R[8][0] = 0.05 + 0.14 * Math.max(0, -s); R[11][0] = 0.05 + 0.14 * Math.max(0, s);
    R[9][0] = -R[8][0]; R[12][0] = -R[11][0];
    R[1] = [0.02 + 0.015 * Math.sin(4 * ph), -0.02 * s, 0.02 * s];
    R[3] = [0.04, 0, 0.08]; R[5] = [0.04, 0, -0.08]; R[4] = [-0.12, 0, 0]; R[6] = [-0.12, 0, 0];
    R[2] = [0.02, 0.38 * Math.sin(2 * ph + 0.7) * sm(0.1, 0.3, u) * (1 - sm(0.75, 0.95, u)), 0];
    if (clip === 2) { // looking at a phone in the right hand, thumb scrolling
      R[2] = [0.42, 0.03 * s, 0]; R[1][0] = 0.08;
      R[5] = [-0.55, 0.32, -0.1]; R[6] = [-1.5 + 0.04 * Math.sin(8 * ph), 0, 0];
      R[3] = [-0.2, -0.2, 0.06]; R[4] = [-0.9, 0, 0]; // the left hand rests on the right forearm
    }
  } else { // jump away to the left (+X): crouch, spring, fly with arms out, land, recover
    const crouch = sm(0, 0.2, u) * (1 - sm(0.22, 0.35, u)) + sm(0.66, 0.78, u) * (1 - sm(0.82, 1, u));
    const air = sm(0.3, 0.42, u) * (1 - sm(0.62, 0.72, u));
    const k = Math.min(1, Math.max(0, (u - 0.25) / 0.5));
    off[0] = 0.85 * (k * k * (3 - 2 * k));
    off[1] = -0.14 * crouch + 0.26 * Math.sin(Math.PI * Math.min(1, Math.max(0, (u - 0.3) / 0.38)));
    R[0] = [0.15 * crouch, 0, -0.25 * air];
    R[1] = [0.25 * crouch, 0, -0.15 * air];
    R[2] = [-0.1, -0.5 * air, 0.1 * air];
    for (const [t, kn, f, sg] of [[7, 8, 9, 1], [10, 11, 12, -1]]) {
      R[t] = [-0.9 * crouch - 0.6 * air, 0, sg * 0.15 * air + 0.25 * air];
      R[kn][0] = 1.5 * crouch + 1.1 * air;
      R[f][0] = -(R[t][0] + R[kn][0]) * 0.8;
    }
    R[3] = [-0.5 * crouch - 0.4 * air, 0, 0.1 + 1.3 * air]; R[5] = [-0.5 * crouch - 0.4 * air, 0, -0.1 - 1.3 * air];
    R[4] = [-0.6 - 0.4 * crouch, 0, 0]; R[6] = [-0.6 - 0.4 * crouch, 0, 0];
  }
  return { R, off };
}

let ANIM = null;
function animTexture() {
  if (ANIM) return ANIM;
  const rows = FRAMES.reduce((a, b) => a + b, 0), W = NB * 2;
  const data = new Float32Array(W * rows * 4);
  const clipInfo = [];
  const e = new THREE.Euler(), ql = new THREE.Quaternion();
  let row = 0;
  FRAMES.forEach((nf, ci) => {
    clipInfo.push(new THREE.Vector4(row, nf, LOOP[ci], 0));
    for (let f = 0; f < nf; f++) {
      const u = LOOP[ci] ? f / nf : f / (nf - 1);
      const { R, off } = pose(ci, u);
      const Q = [], P = [];
      for (let b = 0; b < NB; b++) {
        const [par, rest] = BONES[b];
        e.set(R[b][0], R[b][1], R[b][2], 'YXZ'); ql.setFromEuler(e);
        if (par < 0) { Q[b] = ql.clone(); P[b] = rest.clone().add(V(...off)); }
        else { Q[b] = Q[par].clone().multiply(ql); P[b] = rest.clone().sub(BONES[par][1]).applyQuaternion(Q[par]).add(P[par]); }
        const i = ((row + f) * W + b * 2) * 4;
        data.set([Q[b].x, Q[b].y, Q[b].z, Q[b].w], i);
        data.set([P[b].x, P[b].y, P[b].z, 1], i + 4);
      }
    }
    row += nf;
  });
  const tex = new THREE.DataTexture(data, W, rows, THREE.RGBAFormat, THREE.FloatType);
  tex.minFilter = tex.magFilter = THREE.NearestFilter; tex.needsUpdate = true;
  ANIM = { tex, clipInfo };
  return ANIM;
}

// ---------------------------------------------------------------- atlas (512×256, greyscale detail)
// v rows: tops [0.5,1] (tee | jacket | hoodie | dress) · bottoms [0.25,0.5] (trousers | jeans | knit | shoe) · misc [0,0.25] (face | hair | bag | phone)
const CELL = (col, row) => [col * 0.25, row * 0.25, col * 0.25 + 0.25, row * 0.25 + (row === 2 ? 0.5 : 0.25)];
const C = { top: CELL(0, 2), legs: CELL(0, 1), knit: CELL(2, 1), shoe: CELL(3, 1), face: CELL(0, 0), hair: CELL(1, 0), bag: CELL(2, 0), phone: CELL(3, 0) };
let ATLAS = null;
function atlas() {
  if (ATLAS) return ATLAS;
  const W = 512, H = 256, cv = document.createElement('canvas'); cv.width = W; cv.height = H;
  const x = cv.getContext('2d'), r = mulberry32(5);
  const box = (rg) => [rg[0] * W, (1 - rg[3]) * H, (rg[2] - rg[0]) * W, (rg[3] - rg[1]) * H];
  const fabric = (X, Y, w, h, base, n = 900, a = 0.06) => {
    x.fillStyle = base; x.fillRect(X, Y, w, h);
    for (let i = 0; i < n; i++) { x.fillStyle = r() < 0.5 ? `rgba(255,255,255,${a})` : `rgba(0,0,0,${a})`; x.fillRect(X + r() * w, Y + r() * h, 1 + r() * 2, 1); }
  };
  // tops: tee (plain knit + collar), jacket (zip, pockets, seams), hoodie (pocket, drawstrings), dress (waist seam, soft pleats)
  for (let k = 0; k < 4; k++) {
    const [X, Y, w, h] = box([k * 0.25, 0.5, k * 0.25 + 0.25, 1]);
    fabric(X, Y, w, h, '#e6e6e6');
    x.strokeStyle = 'rgba(0,0,0,0.25)'; x.lineWidth = 2;
    x.beginPath(); x.moveTo(X, Y + h * 0.42); x.lineTo(X + w, Y + h * 0.42); x.stroke(); // side/sleeve seam band
    const fx = X + w * 0.25; // the cylinder's front (+Z) sits at u = 0.25
    if (k === 0) { x.strokeStyle = 'rgba(0,0,0,0.3)'; x.beginPath(); x.arc(fx, Y, 10, 0, Math.PI); x.stroke(); }
    if (k === 1) {
      x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(fx - 1.5, Y, 3, h);
      x.strokeStyle = 'rgba(0,0,0,0.3)'; x.strokeRect(fx - 26, Y + h * 0.62, 18, 14); x.strokeRect(fx + 8, Y + h * 0.62, 18, 14);
      x.fillStyle = 'rgba(0,0,0,0.18)'; x.fillRect(X, Y + h * 0.9, w, h * 0.1);
    }
    if (k === 2) {
      x.strokeStyle = 'rgba(0,0,0,0.3)'; x.strokeRect(fx - 22, Y + h * 0.6, 44, 20);
      x.strokeStyle = 'rgba(255,255,255,0.6)'; x.beginPath(); x.moveTo(fx - 6, Y); x.lineTo(fx - 7, Y + 26); x.moveTo(fx + 6, Y); x.lineTo(fx + 7, Y + 26); x.stroke();
      x.fillStyle = 'rgba(0,0,0,0.15)'; x.fillRect(X, Y + h * 0.88, w, h * 0.12);
    }
    if (k === 3) {
      x.fillStyle = 'rgba(0,0,0,0.2)'; x.fillRect(X, Y + h * 0.7, w, 3);
      for (let i = 0; i < 12; i++) { x.fillStyle = 'rgba(0,0,0,0.07)'; x.fillRect(X + i * w / 12, Y + h * 0.72, w / 24, h * 0.28); }
      for (let i = 0; i < 40; i++) { x.fillStyle = 'rgba(255,255,255,0.18)'; x.beginPath(); x.arc(X + r() * w, Y + r() * h * 0.68, 2, 0, 6.3); x.fill(); }
    }
  }
  // trousers (crease, seams), jeans (denim twill, stitching), knit, shoe (sole, laces)
  let [X, Y, w, h] = box(C.legs);
  fabric(X, Y, w, h, '#dcdcdc'); x.fillStyle = 'rgba(0,0,0,0.12)'; x.fillRect(X + w * 0.24, Y, 2, h); x.fillRect(X + w * 0.74, Y, 2, h);
  [X, Y, w, h] = box(CELL(1, 1));
  fabric(X, Y, w, h, '#d2d6de', 2500, 0.1);
  for (let i = 0; i < 60; i++) { x.strokeStyle = 'rgba(255,255,255,0.07)'; x.beginPath(); x.moveTo(X + i * 4, Y); x.lineTo(X + i * 4 - 30, Y + h); x.stroke(); }
  x.strokeStyle = 'rgba(200,150,60,0.6)'; x.setLineDash([3, 3]); x.beginPath(); x.moveTo(X + w * 0.5, Y); x.lineTo(X + w * 0.5, Y + h); x.stroke(); x.setLineDash([]);
  [X, Y, w, h] = box(C.knit); fabric(X, Y, w, h, '#e8e8e8', 1500, 0.08);
  [X, Y, w, h] = box(C.shoe);
  x.fillStyle = '#d8d8d8'; x.fillRect(X, Y, w, h); x.fillStyle = '#9a9a9a'; x.fillRect(X, Y + h * 0.78, w, h * 0.22);
  x.strokeStyle = 'rgba(0,0,0,0.4)'; for (let i = 0; i < 4; i++) { x.beginPath(); x.moveTo(X + w * 0.2, Y + 10 + i * 8); x.lineTo(X + w * 0.32, Y + 10 + i * 8); x.stroke(); }
  // face: brows, eyes, nose shadow, mouth (front of the head sphere at u = 0.25)
  [X, Y, w, h] = box(C.face);
  x.fillStyle = '#f0f0f0'; x.fillRect(X, Y, w, h);
  const fx = X + w * 0.25, fy = Y + h * 0.45;
  x.fillStyle = 'rgba(40,25,20,0.85)'; x.fillRect(fx - 13, fy - 9, 9, 2); x.fillRect(fx + 4, fy - 9, 9, 2);
  x.fillStyle = '#ffffff'; x.fillRect(fx - 12, fy - 5, 7, 4); x.fillRect(fx + 5, fy - 5, 7, 4);
  x.fillStyle = '#2a1d14'; x.fillRect(fx - 10, fy - 5, 3, 4); x.fillRect(fx + 7, fy - 5, 3, 4);
  x.fillStyle = 'rgba(120,60,50,0.55)'; x.fillRect(fx - 5, fy + 12, 10, 2);
  x.fillStyle = 'rgba(0,0,0,0.08)'; x.fillRect(fx - 2, fy - 2, 4, 10);
  // hair strands, bag leather, phone (dark glass, lit screen)
  [X, Y, w, h] = box(C.hair);
  x.fillStyle = '#d8d8d8'; x.fillRect(X, Y, w, h);
  for (let i = 0; i < 260; i++) { x.strokeStyle = r() < 0.5 ? 'rgba(0,0,0,0.12)' : 'rgba(255,255,255,0.15)'; x.beginPath(); const sx = X + r() * w; x.moveTo(sx, Y); x.lineTo(sx + (r() - 0.5) * 8, Y + h); x.stroke(); }
  [X, Y, w, h] = box(C.bag); fabric(X, Y, w, h, '#cfcfcf', 600, 0.1); x.strokeStyle = 'rgba(0,0,0,0.35)'; x.strokeRect(X + 6, Y + 6, w - 12, h * 0.4);
  [X, Y, w, h] = box(C.phone); x.fillStyle = '#1a1c20'; x.fillRect(X, Y, w, h); x.fillStyle = '#8fb6e8'; x.fillRect(X + 10, Y + 8, w - 20, h - 16);
  const map = new THREE.CanvasTexture(cv); map.colorSpace = THREE.SRGBColorSpace;
  ATLAS = map;
  return map;
}

// ---------------------------------------------------------------- geometry
class PB {
  constructor() { this.parts = []; }
  add(g, bone, slot, cell, bulk = 0) {
    g = g.index ? g.toNonIndexed() : g;
    for (const k of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(k)) g.deleteAttribute(k);
    const n = g.attributes.position.count, uv = g.attributes.uv;
    for (let i = 0; i < n; i++) uv.setXY(i, cell[0] + uv.getX(i) * (cell[2] - cell[0]), cell[1] + uv.getY(i) * (cell[3] - cell[1]));
    // bone, slot, bulk in one attribute (WebGPU allows 8 vertex buffers)
    const sk = new Float32Array(n * 3); for (let i = 0; i < n; i++) sk.set([bone, slot, bulk], i * 3);
    g.setAttribute('aSkin', new THREE.Float32BufferAttribute(sk, 3));
    this.parts.push(g);
  }
  // tapered limb from a to b (closed), radial sides, flattened in z by fz
  limb(a, b, r0, r1, sides, bone, slot, cell, { rings = 1, fz = 1, bulk = 0, caps = true } = {}) {
    const d = b.clone().sub(a), L = d.length();
    const g = new THREE.CylinderGeometry(r1, r0, L, sides, rings, !caps);
    g.scale(1, 1, fz);
    g.translate(0, L / 2, 0);
    g.applyQuaternion(new THREE.Quaternion().setFromUnitVectors(V(0, 1, 0), d.normalize()));
    g.translate(a.x, a.y, a.z);
    this.add(g, bone, slot, cell, bulk);
  }
  build() { const g = mergeGeometries(this.parts); this.parts.forEach((p) => p.dispose()); g.computeBoundingSphere(); return g; }
}

function buildFigure(lod) {
  const b = new PB(), hi = !lod;
  const top = [C.top[0], C.top[1], C.top[0] + 0.25, C.top[3]];
  const sleeve = [top[0], top[1], top[2], top[1] + 0.2];
  // torso: lathe (waist → chest → shoulders), flattened front to back
  const tp = hi ? [[0.13, 1.0], [0.15, 1.08], [0.165, 1.22], [0.19, 1.36], [0.17, 1.44], [0.07, 1.5]] : [[0.14, 1.0], [0.18, 1.3], [0.08, 1.49]];
  const torso = new THREE.LatheGeometry(tp.map(([rr, y]) => new THREE.Vector2(rr, y)), hi ? 8 : 5);
  torso.scale(1, 1, 0.66); torso.rotateY(-Math.PI / 2); // lathe u = 0 at +X: turn so the front (+Z) lands at u = 0.25
  b.add(torso, 1, S.torso, top, 1);
  // hips / pelvis
  const pp = hi ? [[0.06, 0.8], [0.15, 0.84], [0.16, 0.94], [0.135, 1.03]] : [[0.08, 0.8], [0.16, 0.9], [0.13, 1.03]];
  const pelvis = new THREE.LatheGeometry(pp.map(([rr, y]) => new THREE.Vector2(rr, y)), hi ? 8 : 5);
  pelvis.scale(1, 1, 0.72); b.add(pelvis, 0, S.pelvis, C.legs, 1);
  // neck + head (with a nose), hair cap
  if (hi) b.limb(V(0, 1.46, 0), V(0, 1.56, 0.005), 0.05, 0.045, 6, 2, S.skin, C.face, { caps: false });
  const head = new THREE.SphereGeometry(0.105, hi ? 10 : 6, hi ? 7 : 3);
  const hp = head.attributes.position;
  for (let i = 0; i < hp.count; i++) { // jaw narrower, back of the head rounder, brow ridge
    let x = hp.getX(i), y = hp.getY(i), z = hp.getZ(i);
    if (y < 0) { x *= 1 - 0.25 * (-y / 0.105); z *= 1 - 0.12 * (-y / 0.105); }
    if (z > 0.06 && y > 0.01 && y < 0.04) z += 0.008;
    hp.setXYZ(i, x * 0.88, y * 1.12, z);
  }
  head.computeVertexNormals(); head.translate(0, 1.65, 0.005);
  b.add(head, 2, S.face, C.face);
  if (hi) { const nose = new THREE.ConeGeometry(0.016, 0.04, 3); nose.rotateX(Math.PI / 2 + 0.5); nose.translate(0, 1.645, 0.105); b.add(nose, 2, S.skin, C.face); }
  const hair = new THREE.SphereGeometry(0.113, hi ? 10 : 6, hi ? 4 : 1, 0, Math.PI * 2, 0, Math.PI * 0.52);
  hair.scale(0.9, 1.1, 1.04); hair.translate(0, 1.665, -0.008);
  b.add(hair, 2, S.hair, C.hair);
  if (hi) { // long hair down the back (mask bit)
    const lh = new THREE.CylinderGeometry(0.1, 0.12, 0.3, 6, 1, true, Math.PI * 0.55, Math.PI * 0.9);
    lh.translate(0, 1.5, -0.01); b.add(lh, 2, S.longHair, C.hair);
  }
  // arms
  for (const sd of [1, -1]) {
    const ua = sd > 0 ? 3 : 5, fa = sd > 0 ? 4 : 6;
    b.limb(V(sd * 0.2, 1.45, 0), V(sd * 0.215, 1.15, 0), 0.048, 0.042, hi ? 6 : 4, ua, S.upperArm, sleeve, { caps: hi });
    b.limb(V(sd * 0.215, 1.16, 0), V(sd * 0.225, 0.9, 0.01), 0.043, 0.034, hi ? 6 : 4, fa, S.forearm, sleeve, { caps: hi });
    const hand = new THREE.SphereGeometry(0.042, hi ? 6 : 4, hi ? 4 : 2); hand.scale(0.7, 1.35, 0.9); hand.translate(sd * 0.227, 0.84, 0.012);
    b.add(hand, fa, S.hand, C.face);
  }
  // legs + shoes
  for (const sd of [1, -1]) {
    const th = sd > 0 ? 7 : 10, sh = sd > 0 ? 8 : 11, ft = sd > 0 ? 9 : 12;
    b.limb(V(sd * 0.095, 0.95, 0), V(sd * 0.1, 0.5, 0.005), 0.085, 0.06, hi ? 7 : 4, th, S.thigh, C.legs, { caps: false, bulk: 0.7 });
    b.limb(V(sd * 0.1, 0.52, 0.005), V(sd * 0.1, 0.1, -0.01), 0.058, 0.042, hi ? 6 : 4, sh, S.shin, C.legs, { caps: hi });
    const shoe = new THREE.BoxGeometry(0.1, 0.08, 0.25, 1, 1, hi ? 2 : 1);
    const sp = shoe.attributes.position;
    for (let i = 0; i < sp.count; i++) if (sp.getZ(i) > 0.1 && sp.getY(i) > 0) sp.setY(i, sp.getY(i) - 0.03); // toe slopes down
    shoe.computeVertexNormals(); shoe.translate(sd * 0.1, 0.045, 0.045);
    b.add(shoe, ft, S.shoe, C.shoe);
  }
  // skirt / dress hem (mask by style), props (mask bits)
  b.add(new THREE.CylinderGeometry(0.165, 0.27, 0.44, hi ? 9 : 4, 1, true).translate(0, 0.74, 0), 0, S.skirt, C.knit, 1);
  if (hi) {
    const bag = new THREE.BoxGeometry(0.06, 0.2, 0.26); bag.translate(0.24, 0.98, 0.0); b.add(bag, 1, S.bag, C.bag);
    const strap = new THREE.BoxGeometry(0.02, 0.5, 0.035); strap.rotateZ(-0.55); strap.translate(0.06, 1.25, 0.11); b.add(strap, 1, S.bag, C.bag);
    const pack = new THREE.BoxGeometry(0.28, 0.36, 0.14); pack.translate(0, 1.26, -0.17); b.add(pack, 1, S.backpack, C.bag);
    const phone = new THREE.BoxGeometry(0.075, 0.012, 0.145); phone.translate(-0.225, 0.86, 0.05); b.add(phone, 6, S.phone, C.phone);
  }
  return b.build();
}

// far card: a 2-tri quad with a colour-coded silhouette (R = region id) in two stride frames
let CARD = null;
function cardTexture() {
  if (CARD) return CARD;
  const W = 64, H = 64, c = document.createElement('canvas'); c.width = W * 2; c.height = H;
  const x = c.getContext('2d');
  const id = (k) => `rgb(${k * 32},0,0)`; // 1 top, 2 bottom, 3 skin, 4 hair, 5 shoe
  for (let f = 0; f < 2; f++) {
    const ox = f * W + W / 2, sc = H / 1.8;
    const rect = (k, cx, y0, w, h) => { x.fillStyle = id(k); x.fillRect(ox + (cx - w / 2) * sc, H - (y0 + h) * sc, w * sc, h * sc); };
    const spread = f ? 0.12 : 0.02;
    rect(2, -spread / 2 - 0.05, 0.08, 0.13, 0.9); rect(2, spread / 2 + 0.05, 0.08, 0.13, 0.9);
    rect(5, -spread / 2 - 0.05, 0, 0.14, 0.09); rect(5, spread / 2 + 0.05, 0, 0.14, 0.09);
    rect(2, 0, 0.82, 0.32, 0.2); rect(1, 0, 0.98, 0.38, 0.5);
    rect(1, -0.23, 1.0, 0.1, 0.44); rect(1, 0.23, 1.0, 0.1, 0.44);
    rect(3, -0.23, 0.82, 0.08, 0.18); rect(3, 0.23, 0.82, 0.08, 0.18);
    rect(3, 0, 1.46, 0.09, 0.1);
    x.fillStyle = id(3); x.beginPath(); x.ellipse(ox, H - 1.64 * sc, 0.1 * sc, 0.12 * sc, 0, 0, 6.3); x.fill();
    x.fillStyle = id(4); x.beginPath(); x.ellipse(ox, H - 1.7 * sc, 0.105 * sc, 0.08 * sc, 0, Math.PI, 0); x.fill();
  }
  const t = new THREE.CanvasTexture(c); t.minFilter = t.magFilter = THREE.NearestFilter; t.generateMipmaps = false;
  CARD = t;
  return t;
}
function buildCard() {
  const g = new THREE.PlaneGeometry(1.8, 1.8); g.translate(0, 0.9, 0);
  g.setAttribute('aSkin', new THREE.Float32BufferAttribute(new Float32Array(12), 3));
  return g;
}

let GEO = null;
export function figureGeometries() {
  if (GEO) return GEO;
  GEO = { lod0: buildFigure(0), lod1: buildFigure(1), card: buildCard() };
  return GEO;
}

// ---------------------------------------------------------------- materials
// Per instance: aAnim (clipA, phaseA, clipB, phaseB), aMix (blend, scale, mask + 16 × body, styles),
// aCol (packed RGB: top, bottom, skin, hair), aXf (x, y, z, yaw). Per vertex: aSkin (bone, slot, bulk).
const aSkin = attribute('aSkin', 'vec3'), aAnim = attribute('aAnim', 'vec4'), aMix = attribute('aMix', 'vec4');
const aCol = attribute('aCol', 'vec4'), aXf = attribute('aXf', 'vec4');
const unpackRGB = (v) => vec3(floor(v.div(65536)), mod(floor(v.div(256)), 256), mod(v, 256)).div(255);
const toLin = (c) => pow(c, vec3(2.2));
const colTop = () => toLin(unpackRGB(aCol.x)), colBot = () => toLin(unpackRGB(aCol.y));
const colSkin = () => toLin(unpackRGB(aCol.z)), colHair = () => toLin(unpackRGB(aCol.w));
const qrot = (q, v) => v.add(q.xyz.cross(q.xyz.cross(v).add(v.mul(q.w))).mul(2));
// instance transform: yaw about +y, uniform scale, then the position (what the instance matrix did)
const yawRot = (v, yaw) => { const c = cos(yaw), s = sin(yaw); return vec3(v.x.mul(c).add(v.z.mul(s)), v.y, v.x.negate().mul(s).add(v.z.mul(c))); };
const between = (x, a, b) => x.greaterThan(a).and(x.lessThan(b));

function boneAt(anim, clipInfo, clip, ph, b) {
  const C = clipInfo.element(int(clip.add(0.5)));
  const loop = C.z.greaterThan(0.5);
  const f = select(loop, fract(ph), tclamp(ph, 0, 1).mul(C.y.sub(1)).div(C.y)).mul(C.y);
  const f0 = floor(f), f1 = select(loop, mod(f0.add(1), C.y), tmin(f0.add(1), C.y.sub(1))), t = f.sub(f0);
  const a0 = ivec2(b.mul(2), int(C.x.add(f0))), a1 = ivec2(b.mul(2), int(C.x.add(f1)));
  const q0 = textureLoad(anim, a0), q1r = textureLoad(anim, a1);
  const q1 = select(dot(q0, q1r).lessThan(0), q1r.negate(), q1r);
  return {
    q: normalize(mix(q0, q1, t)),
    p: mix(textureLoad(anim, a0.add(ivec2(1, 0))).xyz, textureLoad(anim, a1.add(ivec2(1, 0))).xyz, t),
  };
}

// which optional parts this person shows (1 = hidden)
function hiddenPart(slot, mask, styles) {
  const topS = floor(styles.div(8)), botS = mod(styles, 8);
  const off = (c) => select(c, float(1), float(0));
  const bit = (k) => mod(floor(mask.div(k)), 2).lessThan(0.5);
  return select(between(slot, 10.5, 11.5), off(botS.greaterThan(2.5).or(topS.greaterThan(3.5)).not()),
    select(between(slot, 11.5, 12.5), off(bit(2)),
      select(between(slot, 12.5, 13.5), off(bit(1)),
        select(between(slot, 13.5, 14.5), off(bit(8)),
          select(slot.greaterThan(14.5), off(bit(4)), float(0))))));
}

export function crowdMaterial(time) {
  const A = animTexture();
  const U = { uTime: time, uAnim: { value: A.tex }, uPiv: { value: BONES.map((b) => b[1]) }, uClip: { value: A.clipInfo } };
  const piv = uniformArray(U.uPiv.value, 'vec3'), clipInfo = uniformArray(U.uClip.value, 'vec4');
  const m = new THREE.MeshStandardMaterial({ map: atlas(), roughness: 0.82 });
  const vN = varyingProperty('vec3', 'vCrowdN');
  slots(m, {
    // two-clip rigid skinning from the baked animation texture, then the instance transform
    position: () => {
      const bI = int(aSkin.x.add(0.5));
      const sA = boneAt(A.tex, clipInfo, aAnim.x, aAnim.y, bI), sB = boneAt(A.tex, clipInfo, aAnim.z, aAnim.w, bI);
      const qB = select(dot(sA.q, sB.q).lessThan(0), sB.q.negate(), sB.q);
      const sQ = normalize(mix(sA.q, qB, aMix.x)), sP = mix(sA.p, sB.p, aMix.x);
      const body = floor(aMix.z.div(16)), mask = mod(aMix.z, 16);
      const l0 = positionGeometry.sub(piv.element(bI));
      const k = aSkin.z.mul(body).mul(0.2).add(1); // broad body type
      const sLoc = vec3(l0.x.mul(k), l0.y, l0.z.mul(k)).mul(float(1).sub(hiddenPart(aSkin.y, mask, aMix.w))); // collapse parts this person does not wear
      vN.assign(yawRot(qrot(sQ, normalGeometry), aXf.w));
      return yawRot(qrot(sQ, sLoc).add(sP).mul(aMix.y), aXf.w).add(aXf.xyz);
    },
    normal: () => normalize(transformNormalToView(vN)),
    color: () => {
      const styles = aMix.w, topS = floor(styles.div(8)), botS = mod(styles, 8), sl = aSkin.y;
      // garment style picks the atlas cell (tops: tee|jacket|hoodie|dress, legs: trousers|jeans)
      const du = select(between(sl, 0.5, 3.5), select(topS.lessThan(1.5), float(0), topS.sub(1)).mul(0.25), float(0))
        .add(select(between(sl, 4.5, 7.5).and(between(botS, 0.5, 1.5)), float(0.25), float(0)));
      const tex = texture(m.map, uv().add(vec2(du, 0)));
      const top = colTop(), bot = colBot(), skin = colSkin(), hair = colHair();
      const c = select(between(sl, 0.5, 2.5), top,                                            // torso, upper arms
        select(between(sl, 2.5, 3.5), select(between(topS, 0.5, 3.5), top, skin),             // forearms: sleeves or bare
          select(between(sl, 4.5, 5.5), select(topS.greaterThan(3.5), top, bot),              // pelvis (a dress covers it)
            select(between(sl, 5.5, 6.5), select(topS.greaterThan(3.5).or(botS.greaterThan(2.5)), skin, bot),
              select(between(sl, 6.5, 7.5), select(botS.lessThan(1.5), bot, skin),            // shins: bare in shorts/skirts
                select(between(sl, 7.5, 8.5), bot.mul(0.25).add(0.04),                        // shoes
                  select(between(sl, 8.5, 9.5).or(between(sl, 13.5, 14.5)), hair,
                    select(between(sl, 10.5, 11.5), select(topS.greaterThan(3.5), top, bot),  // skirt / dress hem
                      select(between(sl, 11.5, 12.5).or(sl.greaterThan(14.5)), bot.mul(0.3).add(vec3(0.09, 0.07, 0.06)), // bags
                        select(between(sl, 12.5, 13.5), vec3(1), skin))))))))));               // phone
      return vec4(tex.rgb.mul(materialColorRGB(m)).mul(c), tex.a);
    },
  });
  m.userData.U = U;
  return m;
}
const materialColorRGB = (material) => vec3(material.color.r, material.color.g, material.color.b);

// old name kept for the public API
export const walkMaterial = (time) => crowdMaterial(time);

function cardMaterial() {
  const m = new THREE.MeshStandardMaterial({ map: cardTexture(), alphaTest: 0.5, roughness: 0.9, transparent: false });
  const cOrg = modelWorldMatrix.mul(vec4(aXf.xyz, 1)).xyz;
  const toCam = () => { const d = cameraPosition.sub(cOrg); return normalize(vec3(d.x, 0, d.z).add(vec3(1e-4, 0, 0))); };
  slots(m, {
    // cylindrical billboard at the person's position, scaled like the figure
    position: () => {
      const cToC = toCam(), cRight = vec3(cToC.z, 0, cToC.x.negate()), cS = aMix.y, P = positionGeometry;
      return modelWorldMatrixInverse.mul(vec4(cOrg.add(cRight.mul(P.x).mul(cS)).add(vec3(0, P.y.mul(cS), 0)), 1)).xyz;
    },
    normal: () => normalize(cameraViewMatrix.mul(vec4(normalize(toCam().add(vec3(0, 0.4, 0))), 0)).xyz),
    color: () => {
      // stride frame: legs apart twice per cycle while walking or running
      const moving = aAnim.x.lessThan(0.5).or(between(aAnim.x, 2.5, 3.5));
      const fr = select(moving, step(0.5, fract(aAnim.y.mul(2).add(0.25))), float(0));
      const tex = texture(m.map, vec2(uv().x.add(fr).mul(0.5), uv().y));
      const id = floor(tex.r.mul(8).add(0.5));
      const c = select(id.lessThan(1.5), colTop(), select(id.lessThan(2.5), colBot(), select(id.lessThan(3.5), colSkin(), select(id.lessThan(4.5), colHair(), vec3(0.05)))));
      return vec4(c, tex.a);
    },
  });
  return m;
}

// ---------------------------------------------------------------- looks
const packHex = (h) => { const c = parseInt(h.slice(1), 16); return c; };
// a random person: garments, colours, props, body type and scale
export function randomLook(r = Math.random) {
  const pick = (a) => a[Math.floor(r() * a.length)];
  const u = r();
  const top = u < 0.3 ? TOP.tee : u < 0.5 ? TOP.long : u < 0.7 ? TOP.jacket : u < 0.88 ? TOP.hoodie : TOP.dress;
  const v = r();
  const bottom = top === TOP.dress ? BOTTOM.trousers : v < 0.35 ? BOTTOM.jeans : v < 0.65 ? BOTTOM.trousers : v < 0.85 ? BOTTOM.shorts : BOTTOM.skirt;
  let mask = 0;
  if (r() < 0.22) mask |= MASK.phone;
  if (r() < 0.2) mask |= MASK.bag; else if (r() < 0.15) mask |= MASK.backpack;
  if (top === TOP.dress || bottom === BOTTOM.skirt ? r() < 0.75 : r() < 0.15) mask |= MASK.longHair;
  const child = r() < 0.08;
  return {
    top, bottom, mask, body: r() < 0.35 ? 1 : 0, scale: child ? 0.6 + r() * 0.1 : 0.93 + r() * 0.14,
    col: [packHex(pick(SHIRTS)), packHex(pick(BOTTOMS)), packHex(pick(SKINS)), packHex(pick(HAIRS))],
  };
}

// ---------------------------------------------------------------- the renderer
// Each frame: begin(), add() every visible person, end(). LOD by distance to a focus point.
export class Crowd {
  constructor(max, time, { lod0 = 30, lod1 = 90, castShadow = true } = {}) {
    this.max = max; this.time = time; this.lodD = [lod0, lod1];
    const G = figureGeometries();
    this.mat = crowdMaterial(time);
    this.cardMat = cardMaterial();
    this.group = new THREE.Group(); this.group.name = 'crowd';
    this.meshes = [G.lod0, G.lod1, G.card].map((base, l) => {
      // own buffers (disposing one crowd never touches another); the shader does the instance transform
      const g = new THREE.InstancedBufferGeometry().copy(base);
      g.instanceCount = 0;
      for (const [k, n] of [['aAnim', 4], ['aMix', 4], ['aCol', 4], ['aXf', 4]]) {
        const a = new THREE.InstancedBufferAttribute(new Float32Array(max * n), n); a.setUsage(THREE.DynamicDrawUsage); g.setAttribute(k, a);
      }
      g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e5);
      const m = new THREE.Mesh(g, l < 2 ? this.mat : this.cardMat);
      m.frustumCulled = false; m.count = 0;
      m.castShadow = castShadow && l < 2; m.receiveShadow = l < 2;
      if (l < 2) m.userData.wireMat = this._wire(); // shadows reuse the skinning position node
      else m.userData.noShadow = true;
      this.group.add(m);
      return m;
    });
    this.forced = null;
  }
  // wireframe view (catalog) that still runs the skinning
  _wire() {
    if (!this.wireMat) {
      const w = (this.wireMat = crowdMaterial(this.time));
      w.wireframe = true; w.color.set(0x5cc8ff); w.emissive.set(0x1a4a66);
    }
    return this.wireMat;
  }
  begin(focus) { this.focus = focus; this.n = [0, 0, 0]; }
  // p: { x, y, z, yaw, look, clipA, phA, clipB, phB, w }
  add(p) {
    let l = 0;
    if (this.forced !== null) l = this.forced;
    else if (this.focus) { const d = Math.hypot(p.x - this.focus.x, p.z - this.focus.z); l = d < this.lodD[0] ? 0 : d < this.lodD[1] ? 1 : 2; }
    const M = this.meshes[l], k = this.n[l]++;
    if (k >= this.max) return;
    const L = p.look;
    const g = M.geometry.attributes;
    g.aXf.setXYZW(k, p.x, p.y, p.z, p.yaw);
    g.aAnim.setXYZW(k, p.clipA, p.phA, p.clipB ?? p.clipA, p.phB ?? p.phA);
    g.aMix.setXYZW(k, p.w || 0, L.scale, L.mask + 16 * L.body, L.top * 8 + L.bottom);
    g.aCol.setXYZW(k, L.col[0], L.col[1], L.col[2], L.col[3]);
  }
  end() {
    this.meshes.forEach((M, l) => {
      M.count = Math.min(this.n[l], this.max); M.visible = M.count > 0;
      M.geometry.instanceCount = M.count;
      for (const k of ['aAnim', 'aMix', 'aCol', 'aXf']) M.geometry.attributes[k].needsUpdate = true;
    });
  }
  dispose() {
    for (const M of this.meshes) M.geometry.dispose();
    this.mat.dispose(); this.cardMat.dispose(); this.wireMat?.dispose();
    this.group.removeFromParent();
  }
}
