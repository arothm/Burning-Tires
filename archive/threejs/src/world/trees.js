// Street trees: three species (rounded plane tree, upright narrow, wide spreading),
// each with three LODs that share ONE canvas atlas and one material per LOD:
//   LOD0 (≤ 800 tris)  tapered trunk + 4–6 branch tubes + intersecting alpha leaf cards
//   LOD1 (≤ 150 tris)  a few big cards on a simple trunk
//   LOD2 (2 tris)      a camera-facing impostor, baked at startup by rendering LOD0
// LODs switch by distance with a short screen-door (dither) cross-fade done in the
// shader, so a city of thousands of trees is 3 species × 3 LODs = 9 instanced draws.
// Wind is hierarchical and runs in the vertex shader (trunk sway + lean, branch sway,
// leaf flutter, travelling gusts); strong wind flips leaves to their lighter underside.
import * as THREE from 'three';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { MeshBasicNodeMaterial } from 'three/webgpu';
import {
  uniform, attribute, varying, texture, uv, vec2, vec3, vec4, float, sin, cos, dot, floor, mod, pow, distance, normalize,
  mix, smoothstep, select, bool, clamp as tclamp, max as tmax, positionGeometry, positionLocal, positionWorld, normalLocal,
  normalViewGeometry, normalMap, screenCoordinate, cameraPosition, cameraViewMatrix, cameraProjectionMatrix, modelWorldMatrix,
  modelWorldMatrixInverse, materialColor, materialEmissive,
} from 'three/tsl';
import { slots, U as Uni, spriteGeometry, spriteClip, spriteCorner } from '../core/nodeMat.js';

const lerp = (a, b, t) => a + (b - a) * t;

// ---------------------------------------------------------------- atlas
// 1024×512 canvas: bark [0,256) | broad leaves [256,512) | fine leaves [512,768) | grate (top) / soil (bottom) [768,1024)
// Leaf regions hold 2 × 4 tiles of 128 px leaf clusters.
const UVR = { bark: [0, 0, 0.25, 1], leafA: [0.25, 0, 0.5, 1], leafB: [0.5, 0, 0.75, 1], grate: [0.75, 0.5, 1, 1] };
let ATLAS = null;
function atlas() {
  if (ATLAS) return ATLAS;
  const W = 1024, H = 512;
  const c = document.createElement('canvas'); c.width = W; c.height = H;
  const x = c.getContext('2d', { willReadFrequently: true });
  const r = mulberry32(77);
  x.clearRect(0, 0, W, H);
  // ---- bark: vertical fissures between lighter plates, a little lichen, grime at the foot
  x.fillStyle = '#5b4b3d'; x.fillRect(0, 0, 256, H);
  for (let i = 0; i < 2600; i++) { const v = r(); x.fillStyle = v < 0.5 ? 'rgba(40,30,22,0.25)' : 'rgba(150,130,110,0.16)'; x.fillRect(r() * 256, r() * H, 1 + r() * 3, 2 + r() * 5); }
  for (let i = 0; i < 70; i++) { x.fillStyle = `rgba(${140 + r() * 30},${122 + r() * 25},${100 + r() * 20},0.14)`; x.fillRect(r() * 256, r() * H, 10 + r() * 22, 30 + r() * 70); }
  for (let i = 0; i < 36; i++) {
    let px = r() * 256; x.beginPath(); x.moveTo(px, 0);
    for (let y = 16; y <= H; y += 16) { px += (r() - 0.5) * 7; x.lineTo(px, y); }
    x.strokeStyle = `rgba(28,20,14,${0.65 + r() * 0.3})`; x.lineWidth = 1.5 + r() * 3.5; x.stroke();
  }
  for (let i = 0; i < 40; i++) { x.fillStyle = `hsla(${70 + r() * 30},30%,${40 + r() * 12}%,0.22)`; x.beginPath(); x.arc(r() * 256, r() * H, 3 + r() * 8, 0, 6.29); x.fill(); }
  const gg = x.createLinearGradient(0, H - 90, 0, H); gg.addColorStop(0, 'rgba(20,16,12,0)'); gg.addColorStop(1, 'rgba(20,16,12,0.45)');
  x.fillStyle = gg; x.fillRect(0, H - 90, 256, 90);
  // ---- leaf clusters
  const tile = (x0, y0, S, broad) => {
    x.save(); x.beginPath(); x.rect(x0 + 2, y0 + 2, S - 4, S - 4); x.clip();
    const cx = x0 + S / 2, cy = y0 + S / 2, tips = [];
    x.strokeStyle = '#4a3a28'; x.lineWidth = 1.6;
    for (let k = 0; k < 6; k++) {
      const a = r() * 6.28, L = S * (0.26 + r() * 0.16);
      const tx = cx + Math.cos(a) * L, ty = cy + Math.sin(a) * L;
      x.beginPath(); x.moveTo(cx, cy); x.quadraticCurveTo(cx + Math.cos(a + 0.4) * L * 0.5, cy + Math.sin(a + 0.4) * L * 0.5, tx, ty); x.stroke();
      tips.push([cx, cy, tx, ty]);
    }
    const n = broad ? 46 : 85;
    for (let i = 0; i < n; i++) {
      const t = tips[i % tips.length], f = 0.2 + r() * 0.9;
      const px = lerp(t[0], t[2], f) + (r() - 0.5) * S * 0.14, py = lerp(t[1], t[3], f) + (r() - 0.5) * S * 0.14;
      if (Math.hypot(px - cx, py - cy) > S * 0.45) continue;
      const len = broad ? S * (0.12 + r() * 0.06) : S * (0.075 + r() * 0.04), wid = len * (broad ? 0.6 : 0.3);
      const ang = Math.atan2(py - cy, px - cx) + (r() - 0.5) * 1.3;
      const h = 92 + r() * 34, s = 36 + r() * 24, l = 27 + r() * 17;
      x.save(); x.translate(px, py); x.rotate(ang);
      x.fillStyle = `hsl(${h},${s}%,${l}%)`;
      x.beginPath(); x.moveTo(0, 0);
      if (broad) { // a softly lobed broad leaf
        x.bezierCurveTo(len * 0.2, -wid * 1.1, len * 0.75, -wid * 0.9, len, 0);
        x.bezierCurveTo(len * 0.75, wid * 0.9, len * 0.2, wid * 1.1, 0, 0);
      } else { x.quadraticCurveTo(len * 0.5, -wid, len, 0); x.quadraticCurveTo(len * 0.5, wid, 0, 0); }
      x.fill();
      x.strokeStyle = `hsla(${h},${s}%,${l + 16}%,0.55)`; x.lineWidth = 0.8;
      x.beginPath(); x.moveTo(len * 0.08, 0); x.lineTo(len * 0.9, 0); x.stroke();
      x.restore();
    }
    x.restore();
  };
  for (const [rx, broad] of [[256, true], [512, false]]) for (let j = 0; j < 4; j++) for (let i = 0; i < 2; i++) tile(rx + i * 128, j * 128, 128, broad);
  // ---- tree grate (top) and soil circle (bottom)
  const disc = (cx, cy, R, ragged) => {
    x.beginPath();
    for (let k = 0; k <= 48; k++) { const a = (k / 48) * 6.283, rr = R * (ragged ? 0.9 + r() * 0.1 : 1); k ? x.lineTo(cx + Math.cos(a) * rr, cy + Math.sin(a) * rr) : x.moveTo(cx + Math.cos(a) * rr, cy + Math.sin(a) * rr); }
    x.closePath();
  };
  for (const [cy, grate] of [[128, true], [384, false]]) {
    const cx = 896;
    disc(cx, cy, 122, !grate); x.fillStyle = '#33271d'; x.fill();
    x.save(); disc(cx, cy, 122, !grate); x.clip();
    for (let i = 0; i < 900; i++) { x.fillStyle = r() < 0.5 ? 'rgba(90,60,35,0.5)' : 'rgba(18,12,8,0.5)'; x.fillRect(cx - 124 + r() * 248, cy - 124 + r() * 248, 1 + r() * 4, 1 + r() * 2); }
    x.restore();
    if (grate) {
      x.save(); x.translate(cx, cy);
      x.beginPath(); x.arc(0, 0, 120, 0, 6.29); x.arc(0, 0, 30, 0, 6.29, true); x.fillStyle = '#3b3d40'; x.fill('evenodd');
      x.fillStyle = '#1c1612';
      for (let k = 0; k < 40; k++) { x.save(); x.rotate((k / 40) * 6.283); x.fillRect(38, -2.2, 76, 4.4); x.restore(); }
      x.strokeStyle = '#2c2e31'; x.lineWidth = 3;
      for (const rr of [34, 75, 117]) { x.beginPath(); x.arc(0, 0, rr, 0, 6.29); x.stroke(); }
      x.restore();
    }
  }
  // ---- normal map from luminance (bark fissures, leaf veins, grate bars)
  const img = x.getImageData(0, 0, W, H).data;
  const hgt = new Float32Array(W * H);
  for (let i = 0; i < W * H; i++) hgt[i] = ((img[i * 4] * 0.3 + img[i * 4 + 1] * 0.55 + img[i * 4 + 2] * 0.15) / 255) * (img[i * 4 + 3] / 255);
  const nc = document.createElement('canvas'); nc.width = W; nc.height = H;
  const nx = nc.getContext('2d'), nd = nx.createImageData(W, H);
  for (let y = 0; y < H; y++) for (let xx = 0; xx < W; xx++) {
    const k = xx < 256 ? 3.2 : 1.6;
    const l = hgt[y * W + Math.max(0, xx - 1)], rr = hgt[y * W + Math.min(W - 1, xx + 1)];
    const u = hgt[Math.max(0, y - 1) * W + xx], d = hgt[Math.min(H - 1, y + 1) * W + xx];
    let a = (l - rr) * k, b = (d - u) * k; const len = Math.hypot(a, b, 1);
    const i = (y * W + xx) * 4;
    nd.data[i] = (a / len * 0.5 + 0.5) * 255; nd.data[i + 1] = (b / len * 0.5 + 0.5) * 255; nd.data[i + 2] = (1 / len * 0.5 + 0.5) * 255; nd.data[i + 3] = 255;
  }
  nx.putImageData(nd, 0, 0);
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.anisotropy = 4;
  const normal = new THREE.CanvasTexture(nc); normal.anisotropy = 4;
  ATLAS = { map, normal };
  return ATLAS;
}

// ---------------------------------------------------------------- species
export const SPECIES = [
  { name: 'Plane tree', desc: 'rounded crown', trunkH: 3.0, r0: 0.2, flare: 1.7, n: 5, bY: [2.4, 3.0], bA: [0.55, 0.85], bL: [2.3, 2.9],
    c: [0, 5.4, 0], R: [3.0, 2.5, 3.0], clusters: 92, card: 1.3, leaf: 'leafA' },
  { name: 'Column tree', desc: 'upright, narrow', trunkH: 1.8, r0: 0.17, flare: 1.5, n: 4, bY: [1.5, 1.9], bA: [0.14, 0.28], bL: [4.2, 5.0],
    c: [0, 6.0, 0], R: [1.5, 3.8, 1.5], clusters: 92, card: 1.05, leaf: 'leafB' },
  { name: 'Spreading tree', desc: 'wide, low crown', trunkH: 2.1, r0: 0.24, flare: 1.8, n: 6, bY: [1.8, 2.25], bA: [0.9, 1.15], bL: [3.2, 3.8],
    c: [0, 4.6, 0], R: [4.2, 2.0, 4.2], clusters: 96, card: 1.4, leaf: 'leafA' },
];

// geometry builder: position, normal, uv, aWind (kind, branch phase, branch weight, -)
class GB {
  constructor() { this.p = []; this.n = []; this.uv = []; this.w = []; this.i = []; }
  v(p, n, u, v, w) { this.p.push(p.x, p.y, p.z); this.n.push(n.x, n.y, n.z); this.uv.push(u, v); this.w.push(...w); return this.p.length / 3 - 1; }
  // tapered tube along a polyline; radii per point; bark UVs run 4 m per atlas height
  tube(pts, radii, sides, w) {
    const rg = UVR.bark, base = this.p.length / 3, T = new THREE.Vector3(), N = new THREE.Vector3(), B = new THREE.Vector3(), d = new THREE.Vector3();
    let along = 0;
    pts.forEach((p, k) => {
      if (k) along += p.distanceTo(pts[k - 1]);
      T.subVectors(pts[Math.min(k + 1, pts.length - 1)], pts[Math.max(k - 1, 0)]).normalize();
      N.set(0, 0, 1); if (Math.abs(T.z) > 0.9) N.set(1, 0, 0);
      B.crossVectors(T, N).normalize(); N.crossVectors(B, T).normalize();
      for (let j = 0; j <= sides; j++) {
        const a = (j / sides) * Math.PI * 2;
        d.copy(N).multiplyScalar(Math.cos(a)).addScaledVector(B, Math.sin(a));
        this.v(p.clone().addScaledVector(d, radii[k]), d, lerp(rg[0], rg[2], j / sides), Math.min(along / 4, 1) * (rg[3] - rg[1]) + rg[1], w(k / (pts.length - 1)));
      }
    });
    for (let k = 0; k < pts.length - 1; k++) for (let j = 0; j < sides; j++) {
      const a = base + k * (sides + 1) + j, b = a + sides + 1;
      this.i.push(a, b, a + 1, a + 1, b, b + 1);
    }
  }
  quad(c, ax, ay, n, uv, w) {
    const k = this.p.length / 3;
    const nf = typeof n === 'function' ? n : () => n;
    for (const [sx, sy, u, v] of [[-1, -1, uv[0], uv[1]], [1, -1, uv[2], uv[1]], [1, 1, uv[2], uv[3]], [-1, 1, uv[0], uv[3]]]) {
      const p = c.clone().addScaledVector(ax, sx).addScaledVector(ay, sy);
      this.v(p, nf(p), u, v, w);
    }
    this.i.push(k, k + 1, k + 2, k, k + 2, k + 3);
  }
  build() {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(this.uv, 2));
    g.setAttribute('aWind', new THREE.Float32BufferAttribute(this.w, 4));
    g.setIndex(this.i);
    g.computeBoundingSphere();
    return g;
  }
}

function leafTileUV(sp, r) {
  const R = UVR[sp.leaf], i = Math.floor(r() * 2), j = Math.floor(r() * 4);
  const u0 = R[0] + i * 0.125, v1 = 1 - j * 0.25;
  return [u0 + 0.004, v1 - 0.25 + 0.004, u0 + 0.125 - 0.004, v1 - 0.004];
}

function buildSpecies(sp, idx, lod) {
  const r = mulberry32(1000 + idx * 31 + lod * 7);
  const g = new GB(), V = (a, b, c) => new THREE.Vector3(a, b, c);
  const c = V(...sp.c), R = V(...sp.R);
  // trunk with a root flare
  const H = sp.trunkH + 0.6;
  const tp = lod ? [V(0, 0, 0), V(0, H * 0.5, 0), V(0, H, 0)] : [V(0, 0, 0), V(0, 0.28, 0), V(0, 1.1, 0), V(0, H, 0)];
  const tr = lod ? [sp.r0 * 1.25, sp.r0 * 0.92, sp.r0 * 0.7] : [sp.r0 * sp.flare, sp.r0 * 1.12, sp.r0, sp.r0 * 0.7];
  g.tube(tp, tr, lod ? 5 : 7, (f) => [0, 0, 0, 0]);
  // main branches (phase per branch drives their own sway)
  const branches = [];
  const nb = lod ? Math.min(3, sp.n) : sp.n;
  for (let b = 0; b < nb; b++) {
    const th = (b / nb) * Math.PI * 2 + r() * 0.6, a = lerp(sp.bA[0], sp.bA[1], r()), L = lerp(sp.bL[0], sp.bL[1], r());
    const y0 = lerp(sp.bY[0], sp.bY[1], r());
    const dir = V(Math.sin(a) * Math.cos(th), Math.cos(a), Math.sin(a) * Math.sin(th));
    const p0 = V(0, y0, 0), p2 = p0.clone().addScaledVector(dir, L);
    const p1 = p0.clone().addScaledVector(dir, L * 0.5).add(V(0, L * 0.12, 0));
    const ph = r() * 6.28;
    branches.push({ end: p2, ph });
    const pts = lod ? [p0, p2] : [p0, p1, p2];
    const rad = lod ? [sp.r0 * 0.55, sp.r0 * 0.2] : [sp.r0 * 0.6, sp.r0 * 0.38, sp.r0 * 0.14];
    g.tube(pts, rad, lod ? 4 : 5, (f) => [0, ph, f, 0]);
  }
  // leaf clusters on the crown shell, bound to the nearest branch; normals point out of the crown
  const sph = (p) => V((p.x - c.x) / (R.x * R.x), (p.y - c.y) / (R.y * R.y), (p.z - c.z) / (R.z * R.z)).normalize();
  const nCl = lod ? 18 : sp.clusters, quads = lod ? 2 : 3, size = sp.card * (lod ? 2.15 : 1);
  const q = new THREE.Quaternion(), e = new THREE.Euler();
  for (let k = 0; k < nCl; k++) {
    let d;
    do { d = V(r() * 2 - 1, r() * 2 - 1, r() * 2 - 1); } while (d.lengthSq() > 1 || d.lengthSq() < 0.05 || (d.y < -0.55 && r() < 0.6));
    d.normalize();
    const f = lod ? lerp(0.66, 0.92, r()) : lerp(0.55, 1.0, Math.sqrt(r()));
    const p = c.clone().add(V(d.x * R.x, d.y * R.y, d.z * R.z).multiplyScalar(f));
    let best = branches[0], bd = 1e9;
    for (const b of branches) { const dd = b.end.distanceToSquared(p); if (dd < bd) { bd = dd; best = b; } }
    const s = size * lerp(0.8, 1.2, r());
    e.set(r() * 6.28, r() * 6.28, r() * 6.28); q.setFromEuler(e);
    for (let j = 0; j < quads; j++) {
      const ax = V(1, 0, 0).applyQuaternion(q), ay = V(0, 1, 0).applyQuaternion(q);
      if (j === 1) { const t = ax.clone(); ax.copy(ay.clone().cross(t).normalize()); }
      if (j === 2) { const t = ay.clone(); ay.copy(ax.clone().cross(t).normalize()); }
      g.quad(p, ax.multiplyScalar(s / 2), ay.multiplyScalar(s / 2), sph, leafTileUV(sp, r), [1, best.ph + r() * 0.8, 1, 0]);
    }
  }
  // tree grate / soil circle decal (kind 2: the shader picks grate or soil per instance)
  const gu = UVR.grate;
  g.quad(V(0, 0.025, 0), V(0.95, 0, 0), V(0, 0, -0.95), V(0, 1, 0), gu, [2, 0, 0, 0]);
  return g.build();
}

// impostor quad: square, bottom at the ground, UVs into this species' third of the baked texture
function impostorGeo(sp, idx) {
  const S = impostorSize(sp);
  const g = new THREE.PlaneGeometry(S, S); g.translate(0, S / 2, 0);
  const uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setX(i, (idx + uv.getX(i)) / 3);
  g.setAttribute('aWind', new THREE.Float32BufferAttribute(new Float32Array(uv.count * 4).fill(1), 4));
  return g;
}
const impostorSize = (sp) => Math.max(2 * Math.max(sp.R[0], sp.R[2]) + sp.card, sp.c[1] + sp.R[1] + sp.card * 0.6) * 1.04;

let GEO = null;
export function treeSpeciesGeometries() {
  if (GEO) return GEO;
  GEO = SPECIES.map((sp, i) => [buildSpecies(sp, i, 0), buildSpecies(sp, i, 1), impostorGeo(sp, i)]);
  GEO.flat().forEach((g) => (g.userData.cached = true));
  return GEO;
}

// ---------------------------------------------------------------- materials
// 4×4 ordered dither (same matrix as before: 0 8 2 10 / 12 4 14 6 / 3 11 1 9 / 15 7 13 5)
const bayer2 = (q) => q.x.mul(2).add(q.y.mul(3)).sub(q.x.mul(q.y).mul(4));
const treeBayer = (p) => {
  const q = mod(floor(p), 4);
  return bayer2(mod(q, 2)).mul(4).add(bayer2(floor(q.div(2)))).add(0.5).div(16);
};
// shared JS uniform objects ({ value }) such as the wind, read as nodes; nodes pass through
const LIVE = new WeakMap();
const live = (o) => {
  if (o?.isNode) return o;
  let n = LIVE.get(o);
  if (!n) { n = uniform(o.value).onRenderUpdate(() => o.value); LIVE.set(o, n); }
  return n;
};
// the sun (first directional light of the scene being drawn) for the leaves' back-light
let SUN_L = null, SUN_SCENE = null, SUN_LOOK = 0;
const treeSun = (scene) => {
  if (scene !== SUN_SCENE || --SUN_LOOK < 0) {
    SUN_LOOK = 600; SUN_SCENE = scene; SUN_L = null;
    scene?.traverse((o) => { if (!SUN_L && o.isDirectionalLight) SUN_L = o; });
  }
  return SUN_L;
};
const _sd = new THREE.Vector3(), _st = new THREE.Vector3(), _sc = new THREE.Color();
const SUN_DIR = uniform(new THREE.Vector3(0, 1, 0)).onObjectUpdate(({ scene }) => {
  const l = treeSun(scene);
  if (l) _sd.setFromMatrixPosition(l.matrixWorld).sub(_st.setFromMatrixPosition(l.target.matrixWorld)).normalize();
  return _sd;
});
const SUN_COL = uniform(new THREE.Color(0, 0, 0)).onObjectUpdate(({ scene }) => {
  const l = treeSun(scene);
  return l ? _sc.copy(l.color).multiplyScalar(l.intensity) : _sc.setRGB(0, 0, 0);
});
const WIND_DIR = new THREE.Vector3(1, 0, 0.35).normalize();

// impostor=true: camera-facing quad (cylindrical billboard) instead of the 3D tree
export function treeMaterial({ impostor = false, map = null, wind = null } = {}) {
  const A = atlas();
  const m = new THREE.MeshStandardMaterial({
    map: impostor ? map : A.map, normalMap: impostor ? null : A.normal, normalScale: new THREE.Vector2(0.8, 0.8),
    roughness: 0.82, metalness: 0, alphaTest: 0.42, side: impostor ? THREE.FrontSide : THREE.DoubleSide,
  });
  const U = (m.userData.u = {
    uTime: PROP_TIME, uWind: wind || { value: 1 }, ...Uni({ uBand: new THREE.Vector4(-2, -1, 1e6, 1e6 + 1), uBake: 0 }),
  });
  const t = live(PROP_TIME), uWind = live(U.uWind);
  // per instance: aTint (hue, lightness, grate, seed) and aOrg (origin xyz, uniform scale), see TreeField._fill
  const aWind = attribute('aWind', 'vec4'), aTint = attribute('aTint', 'vec4'), aOrg = attribute('aOrg', 'vec4');
  const tOrg = modelWorldMatrix.mul(vec4(aOrg.xyz, 1)).xyz, tS = aOrg.w;
  const liveWind = U.uBake.lessThan(0.5);
  const isLeaf = impostor ? null : aWind.x.greaterThan(0.5).and(aWind.x.lessThan(1.5));
  const gust = sin(dot(tOrg.xz, vec2(0.045, 0.028)).sub(t.mul(1.3))).mul(0.4).add(0.6).mul(sin(t.mul(0.37).add(aTint.w.mul(6))).mul(0.2).add(0.8));
  const W = uWind.mul(gust);
  const vFadeD = varying(distance(tOrg, cameraPosition), 'vTreeFadeD');
  // strong wind flips leaf cards to their pale underside
  const P0 = positionGeometry;
  const vFlip = impostor ? float(0) : varying(select(liveWind.and(isLeaf),
    smoothstep(0.35, 1, sin(t.mul(6).add(aWind.y.mul(7)).add(P0.y.mul(2.5)).add(P0.x.mul(1.7)))).mul(smoothstep(1.4, 2.8, W)), float(0)), 'vTreeFlip');
  // soil circle instead of the grate (atlas row below)
  const uvT = impostor ? uv() : select(aWind.x.greaterThan(1.5).and(aTint.z.lessThan(0.5)), uv().sub(vec2(0, 0.5)), uv());
  // albedo with the per-tree hue/lightness (leaves, or the whole impostor)
  const albedo = (material) => {
    if (!material.map) return vec4(0); // impostor before its bake: nothing passes the alpha test
    const base = impostor ? materialColor : texture(material.map, uvT).mul(vec4(materialColorRGB(material), 1));
    const cc = vec3(base.r.mul(aTint.x.mul(0.35).add(1)), base.g, base.b.mul(float(1).sub(aTint.x.mul(0.3)))).mul(aTint.y);
    const tinted = mix(cc, cc.mul(vec3(1.3, 1.4, 1.05)).add(0.035), vFlip.mul(0.8));
    return vec4(impostor ? tinted : select(isLeaf, tinted, base.rgb), base.a);
  };
  const toCam = () => { const d = cameraPosition.sub(tOrg); return normalize(vec3(d.x, 0, d.z).add(vec3(1e-4, 0, 0))); };
  slots(m, {
    position: impostor
      // cylindrical billboard around the tree's origin
      ? () => {
        const tToC = toCam(), tRight = vec3(tToC.z, 0, tToC.x.negate()), P = positionGeometry;
        const sway = select(liveWind, sin(t.mul(0.8).add(aTint.w.mul(6.28))).mul(0.012).mul(uWind).mul(P.y).mul(P.y).div(10), float(0));
        const wp = tOrg.add(tRight.mul(P.x.mul(tS).add(sway))).add(vec3(0, P.y.mul(tS), 0));
        return modelWorldMatrixInverse.mul(vec4(wp, 1)).xyz;
      }
      // hierarchical wind, added after the instance transform (directions in instance space, times the tree's scale)
      : () => {
        const P = positionGeometry, hgt = tmax(P.y, 0), hf = hgt.mul(hgt).mul(0.004);
        const wd = vec3(WIND_DIR.x, 0, WIND_DIR.z), sd = vec3(-WIND_DIR.z, 0, WIND_DIR.x);
        // trunk: slow sway plus a steady lean that grows with the square of the wind
        const trunk = wd.mul(sin(t.mul(0.8).add(aTint.w.mul(6.28))).mul(0.35).mul(W).add(W.mul(W).mul(0.22))).mul(hf)
          .add(sd.mul(sin(t.mul(0.6).add(aTint.w.mul(3)))).mul(0.15).mul(W).mul(hf));
        // branches: their own phase, weighted toward the tips
        const br = aWind.z;
        const branch = wd.mul(sin(t.mul(1.9).add(aWind.y))).add(sd.mul(cos(t.mul(1.5).add(aWind.y.mul(1.3))))).mul(0.06).mul(br).mul(W)
          .add(vec3(0, sin(t.mul(2.1).add(aWind.y)).mul(0.03).mul(br).mul(W), 0));
        // leaf cards flutter fast
        const fl = sin(t.mul(11).add(aWind.y.mul(3)).add(P.x.mul(5)).add(P.z.mul(4)));
        const leaf = select(isLeaf, normalize(normalLocal).mul(fl).mul(0.035).mul(W.add(0.3)), vec3(0));
        return positionLocal.add(select(liveWind, trunk.add(branch).add(leaf).mul(tS), vec3(0)));
      },
    // distance cross-fade between LODs (screen-door dither, complementary between neighbours); kept pixels
    mask: () => {
      const fin = tclamp(vFadeD.sub(U.uBand.x).div(tmax(U.uBand.y.sub(U.uBand.x), 1e-3)), 0, 1);
      const fo = float(1).sub(tclamp(vFadeD.sub(U.uBand.z).div(tmax(U.uBand.w.sub(U.uBand.z), 1e-3)), 0, 1));
      const dth = treeBayer(screenCoordinate.xy);
      return liveWind.and(fin.lessThanEqual(float(1).sub(dth)).or(fo.lessThanEqual(dth))).not();
    },
    color: ({ material }) => albedo(material),
    normal: impostor
      ? () => normalize(cameraViewMatrix.mul(vec4(normalize(toCam().mul(0.55).add(vec3(0, 0.85, 0))), 0)).xyz)
      // crown normals never flip on back faces
      : ({ material }) => select(isLeaf, normalViewGeometry, material.normalMap ? normalMap(texture(material.normalMap, uvT), material.normalScale) : normalViewGeometry),
    // translucency: leaves glow when back-lit by the sun
    emissive: ({ material }) => {
      const bt = pow(tclamp(dot(normalize(positionWorld.sub(cameraPosition)), SUN_DIR), 0, 1), 4);
      const glow = albedo(material).rgb.mul(SUN_COL).mul(bt.mul(0.85).add(0.12)).mul(0.35);
      return materialEmissive.add(impostor ? glow : select(isLeaf, glow, vec3(0)));
    },
  });
  m.maskShadowNode = bool(true); // shadows: no LOD dither (it would use the light's camera)
  return m;
}
// the material's colour (white unless changed) without its map
const materialColorRGB = (material) => vec3(material.color.r, material.color.g, material.color.b);

// ---------------------------------------------------------------- impostor bake
let IMP = null;
// Renders the three species' LOD0 into one 768×256 target in a single pass (a WebGPU render clears
// the whole target, so no per-species scissor passes). Runs right after the frame that first needs it.
function bakeImpostors(renderer) {
  const rt = new THREE.RenderTarget(768, 256, { generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter });
  IMP.rt = rt;
  for (const m of IMP.waiting) { m.map = rt.texture; m.needsUpdate = true; }
  const geos = treeSpeciesGeometries();
  const mat = treeMaterial(); mat.userData.u.uBake.value = 1;
  const prev = renderer.getRenderTarget(), prevC = renderer.getClearColor(new THREE.Color()), prevA = renderer.getClearAlpha();
  renderer.setClearColor(0x2a3a1c, 0);
  const scene = new THREE.Scene();
  // ≈ albedo with a soft top-to-bottom occlusion gradient: the impostor is lit again by the scene
  scene.add(new THREE.HemisphereLight(0xffffff, 0x8a8a80, Math.PI * 0.4));
  const tmp = [];
  SPECIES.forEach((sp, i) => {
    // each species scaled into a unit cell: x in [i, i + 1], y in [0, 1]
    const k = 1 / impostorSize(sp);
    const g = geos[i][0].clone();
    g.setAttribute('aTint', new THREE.InstancedBufferAttribute(new Float32Array([0, 1, 1, 0]), 4));
    g.setAttribute('aOrg', new THREE.InstancedBufferAttribute(new Float32Array([i + 0.5, 0, 0, k]), 4));
    const mesh = new THREE.InstancedMesh(g, mat, 1);
    mesh.setMatrixAt(0, new THREE.Matrix4().compose(new THREE.Vector3(i + 0.5, 0, 0), new THREE.Quaternion(), new THREE.Vector3(k, k, k)));
    mesh.frustumCulled = false;
    scene.add(mesh); tmp.push(g);
  });
  const cam = new THREE.OrthographicCamera(0, 3, 1, 0, 0.1, 100); cam.position.set(0, 0, 40); cam.lookAt(0, 0, 0);
  renderer.setRenderTarget(rt);
  renderer.clear();
  renderer.render(scene, cam);
  tmp.forEach((g) => g.dispose());
  mat.dispose();
  renderer.setClearColor(prevC, prevA);
  renderer.setRenderTarget(prev);
}
function impostorMaterial(wind) {
  if (!IMP) IMP = { rt: null, waiting: [] };
  const m = treeMaterial({ impostor: true, map: IMP.rt ? IMP.rt.texture : null, wind });
  if (!IMP.rt) IMP.waiting.push(m);
  return m;
}

// ---------------------------------------------------------------- the field
// LOD bands (m): LOD0 fades out 36→44, LOD1 in 36→44 / out 110→125, LOD2 in 110→125.
const BANDS = [[-2, -1, 36, 44], [36, 44, 110, 125], [110, 125, 1e6, 1e6 + 1]];
const ALWAYS = [-2, -1, 1e6, 1e6 + 1];

// spots: [{ x, y, z, s (scale), rot, sp (species 0..2), hue (-1..1), light (~0.8..1.2), grate (bool), seed (0..1) }]
// mode 'cpu': instances are sorted into LODs around a focus point (big city fields);
// mode 'shader': every LOD holds every tree and the shader picks by camera distance (small dioramas).
export class TreeField {
  constructor(spots, { mode = 'cpu', castShadow = true, fallingLeaves = false } = {}) {
    this.spots = spots;
    this.mode = mode;
    this.wind = { value: 1 };
    this.group = new THREE.Group();
    this.group.name = 'trees';
    const geos = treeSpeciesGeometries();
    this.mats = [treeMaterial({ wind: this.wind }), treeMaterial({ wind: this.wind })];
    this.impMats = [];
    this.meshes = []; // [species][lod]
    this.lists = SPECIES.map((_, s) => spots.map((p, i) => i).filter((i) => spots[i].sp === s));
    // per-tree matrix + tint (copied into whichever LOD mesh shows the tree)
    const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
    this.mtx = new Float32Array(spots.length * 16);
    this.tint = new Float32Array(spots.length * 4);
    this.org = new Float32Array(spots.length * 4); // origin + scale for the wind and billboard nodes
    spots.forEach((p, i) => {
      q.setFromAxisAngle(up, p.rot || 0);
      m4.compose(new THREE.Vector3(p.x, p.y, p.z), q, new THREE.Vector3(p.s, p.s, p.s));
      m4.toArray(this.mtx, i * 16);
      this.tint.set([p.hue || 0, p.light || 1, p.grate ? 1 : 0, p.seed ?? (i * 0.618) % 1], i * 4);
      this.org.set([p.x, p.y, p.z, p.s], i * 4);
    });
    SPECIES.forEach((sp, s) => {
      const n = this.lists[s].length;
      const row = [];
      for (let lod = 0; lod < 3; lod++) {
        const base = geos[s][lod];
        const g = new THREE.BufferGeometry();
        for (const k in base.attributes) g.setAttribute(k, base.attributes[k]);
        g.setIndex(base.index);
        g.setAttribute('aTint', new THREE.InstancedBufferAttribute(new Float32Array(Math.max(1, n) * 4), 4));
        g.setAttribute('aOrg', new THREE.InstancedBufferAttribute(new Float32Array(Math.max(1, n) * 4), 4));
        let mat;
        if (lod < 2) mat = this.mats[lod];
        else { mat = impostorMaterial(this.wind); this.impMats.push(mat); }
        const mesh = new THREE.InstancedMesh(g, mat, Math.max(1, n));
        mesh.count = 0;
        mesh.frustumCulled = false;
        mesh.castShadow = castShadow && lod < 2;
        mesh.receiveShadow = lod < 2;
        mesh.userData.treeLod = lod;
        if (lod === 2) mesh.userData.noShadow = true; // a flat card casts a wrong shadow
        mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
        // bake once, right after the frame in which an impostor is first drawn (not inside that render)
        if (lod === 2) mesh.onBeforeRender = (renderer) => { if (!IMP.rt && !IMP.pending) { IMP.pending = true; queueMicrotask(() => { IMP.pending = false; if (!IMP.rt) bakeImpostors(renderer); }); } };
        this.group.add(mesh);
        row.push(mesh);
      }
      this.meshes.push(row);
    });
    this.forced = null;
    this._applyBands();
    this.last = new THREE.Vector3(1e9, 0, 0);
    this.tick = 0;
    if (mode === 'shader') this._fill(null);
    if (fallingLeaves) this._makeLeaves();
  }

  // forced LOD (0/1/2) or null for automatic switching
  setLod(lod) { this.forced = lod; this._applyBands(); this._fill(this.mode === 'shader' ? null : this.last, true); }

  _applyBands() {
    const all = [...this.mats, ...this.impMats];
    this.mats[0].userData.u.uBand.value.set(...(this.forced === null ? BANDS[0] : ALWAYS));
    this.mats[1].userData.u.uBand.value.set(...(this.forced === null ? BANDS[1] : ALWAYS));
    for (const m of this.impMats) m.userData.u.uBand.value.set(...(this.forced === null ? BANDS[2] : ALWAYS));
    return all;
  }

  // put each tree into the LOD meshes that may show it (bands widened by 12 m: the focus is
  // the car, the camera sits a few metres away; the shader does the exact cross-fade)
  _fill(focus) {
    SPECIES.forEach((_, s) => {
      const row = this.meshes[s], cnt = [0, 0, 0];
      for (const i of this.lists[s]) {
        let use;
        if (this.forced !== null) use = [this.forced === 0, this.forced === 1, this.forced === 2];
        else if (!focus) use = [true, true, true];
        else {
          const dx = this.mtx[i * 16 + 12] - focus.x, dz = this.mtx[i * 16 + 14] - focus.z, d = Math.sqrt(dx * dx + dz * dz);
          use = [d < 56, d > 24 && d < 137, d > 98];
        }
        for (let l = 0; l < 3; l++) if (use[l]) {
          const mesh = row[l], k = cnt[l]++;
          mesh.instanceMatrix.array.set(this.mtx.subarray(i * 16, i * 16 + 16), k * 16);
          mesh.geometry.attributes.aTint.array.set(this.tint.subarray(i * 4, i * 4 + 4), k * 4);
          mesh.geometry.attributes.aOrg.array.set(this.org.subarray(i * 4, i * 4 + 4), k * 4);
        }
      }
      row.forEach((mesh, l) => {
        mesh.count = cnt[l];
        mesh.visible = cnt[l] > 0;
        mesh.instanceMatrix.needsUpdate = true;
        mesh.geometry.attributes.aTint.needsUpdate = true;
        mesh.geometry.attributes.aOrg.needsUpdate = true;
      });
    });
  }

  // focus: world position the LODs centre on (the player's car); dt for falling leaves
  update(focus, dt = 1 / 60) {
    if (this.mode === 'cpu' && focus) {
      this.tick++;
      if (this.last.distanceToSquared(focus) > 9 || this.tick > 40) { this.tick = 0; this.last.copy(focus); this._fill(focus); }
    }
    if (this.fall) this._updateLeaves(focus, dt);
  }

  setWind(v) { this.wind.value = v; }

  // ---- falling leaves near the focus (a few sprites drifting down from LOD0 trees)
  _makeLeaves() {
    const N = 48, c = document.createElement('canvas'); c.width = c.height = 32;
    const x = c.getContext('2d'); x.fillStyle = '#fff';
    x.beginPath(); x.moveTo(4, 16); x.quadraticCurveTo(16, 2, 28, 16); x.quadraticCurveTo(16, 30, 4, 16); x.fill();
    const tex = new THREE.CanvasTexture(c);
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(new Float32Array(N * 3), 3));
    g.setAttribute('color', new THREE.Float32BufferAttribute(new Float32Array(N * 3), 3));
    // camera-facing quads (no point sizes on WebGPU): 0.16 attenuated like the old PointsMaterial
    spriteGeometry(g);
    const m = new MeshBasicNodeMaterial({ map: tex, alphaTest: 0.5, vertexColors: true });
    m.vertexNode = spriteClip(positionGeometry, float(0.16).div(cameraProjectionMatrix.element(1).y));
    m.colorNode = texture(tex, spriteCorner.add(0.5));
    this.fall = { pts: new THREE.Mesh(g, m), v: new Float32Array(N * 4), N, r: mulberry32(5), tex };
    this.fall.pts.frustumCulled = false;
    this.fall.v.fill(-1);
    this.group.add(this.fall.pts);
  }
  _updateLeaves(focus, dt) {
    const F = this.fall, P = F.pts.geometry.attributes.position, C = F.pts.geometry.attributes.color, r = F.r, w = this.wind.value;
    for (let k = 0; k < F.N; k++) {
      if (F.v[k * 4 + 3] <= 0) { // respawn under the crown of a nearby tree
        const cand = [];
        for (let i = 0; i < this.spots.length && cand.length < 12; i++) {
          const p = this.spots[i];
          if (!focus || (p.x - focus.x) ** 2 + (p.z - focus.z) ** 2 < 900) cand.push(p);
        }
        if (!cand.length) { P.setY(k, -999); continue; }
        const p = cand[Math.floor(r() * cand.length)], sp = SPECIES[p.sp];
        const a = r() * 6.28, rr = Math.sqrt(r()) * sp.R[0] * 0.8 * p.s;
        P.setXYZ(k, p.x + Math.cos(a) * rr, p.y + (sp.c[1] - sp.R[1] * 0.4) * p.s, p.z + Math.sin(a) * rr);
        C.setXYZ(k, 0.35 + r() * 0.3, 0.42 + r() * 0.2, 0.12);
        F.v.set([(r() - 0.5) * 0.4, -(0.5 + r() * 0.5), (r() - 0.5) * 0.4, 1], k * 4);
        F.v[k * 4 + 3] = 4 + r() * 6;
      }
      const t = (PROP_TIME.value + k) * 2.3;
      P.setXYZ(k, P.getX(k) + (F.v[k * 4] + Math.sin(t) * 0.5 + w * 0.5) * dt, P.getY(k) + F.v[k * 4 + 1] * dt, P.getZ(k) + (F.v[k * 4 + 2] + Math.cos(t * 0.8) * 0.4 + w * 0.17) * dt);
      F.v[k * 4 + 3] -= dt;
    }
    P.needsUpdate = true; C.needsUpdate = true;
  }

  stats() { return this.meshes.map((row) => row.map((m) => m.count)); }

  dispose() {
    for (const row of this.meshes) for (const m of row) m.geometry.dispose();
    for (const m of [...this.mats, ...this.impMats]) m.dispose();
    if (IMP) IMP.waiting = IMP.waiting.filter((m) => !this.impMats.includes(m));
    if (this.fall) { this.fall.pts.geometry.dispose(); this.fall.pts.material.dispose(); this.fall.tex.dispose(); }
    this.group.removeFromParent();
  }
}
