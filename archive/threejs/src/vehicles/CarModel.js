// Procedural car platform used by every non-hero car.
//  - lofted body on adaptive stations (dense at nose, tail and arches) with a
//    shoulder crease and a lower door crease (split normals), rolled arch lips
//  - surface detail in textures: body-space shut lines / handle recesses /
//    fuel flap / lettering / AO / grime / scratches (carTextures.bodyDetail),
//    metallic flake + orange peel in the paint shader, frit + tint on glass
//  - all small parts share one atlas material (kit) and all lamps one zoned
//    emissive material, so LOD0 is ~25 draw calls
//  - three LODs (≤38k / ≤10k / ≤2.5k tris) with hysteresis switching; LOD1
//    hull is the shadow caster at every level
//  - wheels: cached geometry per size/style, tyre contact patch in the vertex
//    shader, radial-blur disc at speed, brake heat ramp
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { markReflective } from '../core/TracedLighting.js';
import { NodeMaterial } from 'three/webgpu';
import {
  texture, uv, attribute, varying, varyingProperty, positionLocal, positionGeometry, normalView, modelWorldMatrix,
  modelWorldMatrixInverse, modelViewMatrix, transformNormalToView, cameraProjectionMatrix, materialColor, materialRoughness,
  materialMetalness, materialNormal, materialEmissive, materialClearcoat, materialReference, vec2, vec3, vec4, float,
  int, mix, clamp as tclamp, smoothstep, step, length, normalize, floor, fwidth, dot, abs, sign, max, atan, sin, cos, select, Fn,
} from 'three/tsl';
import { slots, U, hash33, fxOut } from '../core/nodeMat.js';
import {
  honeycombTexture, carbonTexture, radialSprite,
} from '../core/textures.js';
import {
  kitAtlas, kitRect, kitBadge, kitPlate, setRectUV, bodyDetail, orangePeel, lampAtlas, glassFrit,
  rimTexture, rimNormal, RIM_UV, wheelFaceTexture, glareTexture, poolTexture, hazeTexture,
  tyreMaps, TYRE_V, discMaps, DISC_FACE_V0, caliperMaps,
} from './carTextures.js';
import { solveTwoBone } from './ik.js';

export function spline1D(keys) {
  const n = keys.length;
  return (u) => {
    if (u <= keys[0][0]) return keys[0][1];
    if (u >= keys[n - 1][0]) return keys[n - 1][1];
    let i = 0;
    while (u > keys[i + 1][0]) i++;
    const p0 = keys[Math.max(0, i - 1)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Math.min(n - 1, i + 2)];
    const h = p2[0] - p1[0];
    const t = (u - p1[0]) / h;
    const m1 = ((p2[1] - p0[1]) / (p2[0] - p0[0])) * h;
    const m2 = ((p3[1] - p1[1]) / (p3[0] - p1[0])) * h;
    const t2 = t * t, t3 = t2 * t;
    return (2 * t3 - 3 * t2 + 1) * p1[1] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2[1] + (t3 - t2) * m2;
  };
}
export const smooth = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
export const lerp = (a, b, t) => a + (b - a) * t;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

export function orient(geo, desired) {
  geo.computeVertexNormals();
  const n = geo.attributes.normal;
  let sx = 0, sy = 0, sz = 0;
  for (let i = 0; i < n.count; i++) { sx += n.getX(i); sy += n.getY(i); sz += n.getZ(i); }
  if (sx * desired.x + sy * desired.y + sz * desired.z < 0) {
    const idx = geo.index.array;
    for (let i = 0; i < idx.length; i += 3) { const t = idx[i + 1]; idx[i + 1] = idx[i + 2]; idx[i + 2] = t; }
    geo.index.needsUpdate = true;
    geo.computeVertexNormals();
  }
  return geo;
}

// attributes kept through the static merge (lampZone drives the lamp shader)
const KEEP = ['position', 'normal', 'uv', 'lampZone', 'aSeq'];

// Bakes every static mesh under `root` into one mesh per material (huge draw-call saving).
export function mergeStatic(root, exclude = []) {
  root.updateMatrixWorld(true);
  const inv = new THREE.Matrix4().copy(root.matrixWorld).invert();
  const buckets = new Map();
  const remove = [];
  const m4 = new THREE.Matrix4();
  root.traverse((o) => {
    if (!o.isMesh || Array.isArray(o.material) || o.userData.keep || o.isSkinnedMesh || o.isInstancedMesh) return;
    for (let p = o; p && p !== root; p = p.parent) if (exclude.includes(p)) return;
    let g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry.clone();
    for (const k of Object.keys(g.attributes)) if (!KEEP.includes(k)) g.deleteAttribute(k);
    if (!g.attributes.normal) g.computeVertexNormals();
    if (!g.attributes.uv) g.setAttribute('uv', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count * 2), 2));
    g.morphAttributes = {};
    g.clearGroups();
    g.applyMatrix4(m4.multiplyMatrices(inv, o.matrixWorld));
    const key = o.material.uuid + (o.userData.noShadow ? 'n' : '') + (o.userData.dentable ? 'd' : '');
    if (!buckets.has(key)) buckets.set(key, { mat: o.material, geos: [], noShadow: !!o.userData.noShadow, dentable: !!o.userData.dentable, order: o.renderOrder });
    buckets.get(key).geos.push(g);
    remove.push(o);
  });
  for (const o of remove) { o.parent.remove(o); if (!o.geometry.userData.cached) o.geometry.dispose(); }
  for (const b of buckets.values()) {
    // every geometry of a bucket needs the same attribute set
    if (b.geos.some((g) => g.attributes.lampZone)) {
      for (const g of b.geos) if (!g.attributes.lampZone) g.setAttribute('lampZone', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count).fill(5), 1));
    }
    if (b.geos.some((g) => g.attributes.aSeq)) {
      for (const g of b.geos) if (!g.attributes.aSeq) g.setAttribute('aSeq', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count), 1));
    }
    const g = mergeGeometries(b.geos, false);
    b.geos.forEach((x) => x.dispose());
    if (!g) continue;
    const m = new THREE.Mesh(g, b.mat);
    m.userData.noShadow = b.noShadow;
    m.userData.dentable = b.dentable;
    m.renderOrder = b.order;
    root.add(m);
  }
}

// materials that reflect the surroundings: the renderer's live reflection probe
// (when enabled) becomes their environment map
export const PROBE_MATS = new Set();

// LOD selection: the engine writes the camera each frame; distances in metres
// for a 60° vertical FOV (narrower FOVs push the switch further out)
export const CAR_LOD = { camera: null, near: 25, far: 80, bias: 1 };
// LOD1 shadow proxies live on this layer: only shadow cameras that enable it see them
export const SHADOW_LAYER = 5;

let SHARED = null;
export function shared() {
  if (SHARED) return SHARED;
  const carbon = carbonTexture();
  const honey = honeycombTexture();
  const K = kitAtlas(), F = glassFrit();
  SHARED = {
    glass: new THREE.MeshPhysicalMaterial({ color: 0x0b1016, metalness: 0.35, roughness: 0.02, transparent: true, opacity: 0.9, clearcoat: 1, clearcoatRoughness: 0, envMapIntensity: 2.2 }),
    lens: new THREE.MeshPhysicalMaterial({ color: 0xffffff, metalness: 0, roughness: 0, transparent: true, opacity: 0.22, clearcoat: 1, envMapIntensity: 2 }),
    trim: new THREE.MeshStandardMaterial({ color: 0x0b0b0c, roughness: 0.55, metalness: 0.1 }),
    gloss: new THREE.MeshPhysicalMaterial({ color: 0x050506, roughness: 0.12, metalness: 0.2, clearcoat: 1, clearcoatRoughness: 0.03 }),
    chrome: new THREE.MeshStandardMaterial({ color: 0xe6e8ea, metalness: 1, roughness: 0.07 }),
    darkChrome: new THREE.MeshStandardMaterial({ color: 0x45484c, metalness: 1, roughness: 0.18 }),
    carbon: new THREE.MeshPhysicalMaterial({ map: carbon, roughness: 0.32, metalness: 0.3, clearcoat: 1, clearcoatRoughness: 0.05 }),
    grille: new THREE.MeshStandardMaterial({ map: honey, roughness: 0.6, metalness: 0.3 }),
    interior: new THREE.MeshStandardMaterial({ color: 0x18181a, roughness: 0.85 }),
    leather: new THREE.MeshStandardMaterial({ color: 0x2a1d17, roughness: 0.6 }),
    alcantara: new THREE.MeshStandardMaterial({ color: 0x111113, roughness: 1 }),
    suit: new THREE.MeshStandardMaterial({ color: 0x1b1d22, roughness: 0.85 }),
    visor: new THREE.MeshPhysicalMaterial({ color: 0x050505, roughness: 0.05, metalness: 0.8, clearcoat: 1 }),
    well: new THREE.MeshStandardMaterial({ color: 0x060606, roughness: 0.95, side: THREE.DoubleSide }),
    under: new THREE.MeshStandardMaterial({ color: 0x0a0a0a, roughness: 0.9 }),
    rubber: null,
    disc: (() => { const D = discMaps(); return new THREE.MeshStandardMaterial({ map: D.map, normalMap: D.normal, roughnessMap: D.rough, metalness: 0.35, roughness: 1 }); })(),
    discEdge: new THREE.MeshStandardMaterial({ color: 0x5a5a5a, metalness: 0.8, roughness: 0.5 }),
    gauge: new THREE.MeshBasicMaterial({ color: 0x40c8ff }),
    shadow: new THREE.MeshBasicMaterial({
      map: radialSprite('blob', [[0, 'rgba(0,0,0,0.85)'], [0.55, 'rgba(0,0,0,0.55)'], [1, 'rgba(0,0,0,0)']]),
      transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -6,
    }),
    // ---- platform materials (shared by every platform car)
    // one atlas for trim, chrome, carbon, grilles, cabin, driver, badges, plates
    kit: new THREE.MeshPhysicalMaterial({
      map: K.map, roughnessMap: K.orm, metalnessMap: K.orm, clearcoatMap: K.orm, roughness: 1, metalness: 1,
      clearcoat: 1, clearcoatRoughness: 0.05, normalMap: K.normal, normalScale: new THREE.Vector2(0.8, 0.8),
      emissiveMap: K.emissive, emissive: 0xffffff, emissiveIntensity: 1.4, envMapIntensity: 1.2,
    }),
    // windows: tint gradient + ceramic frit band, faint cabin visible through
    glassFrit: new THREE.MeshPhysicalMaterial({
      color: 0xffffff, map: F.map, alphaMap: F.alpha, transparent: true, metalness: 0.3, roughness: 0.02,
      clearcoat: 1, clearcoatRoughness: 0, envMapIntensity: 2.2,
    }),
    shadowProxy: new THREE.MeshBasicMaterial({ color: 0x000000 }),
  };
  for (const k of ['glass', 'lens', 'gloss', 'chrome', 'darkChrome', 'carbon', 'visor', 'kit', 'glassFrit']) { SHARED[k].userData.shared = true; PROBE_MATS.add(SHARED[k]); }
  SHARED.shadowProxy.userData.shared = true;
  return SHARED;
}

// ------------------------------------------------------------ cached wheel geometry
const WHEEL_GEO = new Map();
const cachedGeo = (g) => { g.userData.cached = true; return g; };
// map a geometry's UV bounding box onto 0..1
function normUV(g) {
  const uv = g.attributes.uv;
  let u0 = Infinity, v0 = Infinity, u1 = -Infinity, v1 = -Infinity;
  for (let i = 0; i < uv.count; i++) { u0 = Math.min(u0, uv.getX(i)); u1 = Math.max(u1, uv.getX(i)); v0 = Math.min(v0, uv.getY(i)); v1 = Math.max(v1, uv.getY(i)); }
  for (let i = 0; i < uv.count; i++) uv.setXY(i, (uv.getX(i) - u0) / Math.max(1e-6, u1 - u0), (uv.getY(i) - v0) / Math.max(1e-6, v1 - v0));
  return g;
}
function flipWinding(g) {
  const idx = g.index.array;
  for (let i = 0; i < idx.length; i += 3) { const t = idx[i + 1]; idx[i + 1] = idx[i + 2]; idx[i + 2] = t; }
  const n = g.attributes.normal;
  if (n) for (let i = 0; i < n.count; i++) n.setXYZ(i, -n.getX(i), -n.getY(i), -n.getZ(i));
  return g;
}
// geometry with only position/normal/uv, non-indexed, ready to merge
function clean(g) {
  const out = g.index ? g.toNonIndexed() : g;
  for (const k of Object.keys(out.attributes)) if (!['position', 'normal', 'uv'].includes(k)) out.deleteAttribute(k);
  if (!out.attributes.normal) out.computeVertexNormals();
  out.clearGroups();
  return out;
}
const uvRect = (g, r) => {
  const uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setXY(i, lerp(r[0], r[2], clamp(uv.getX(i), 0, 1)), lerp(r[1], r[3], clamp(uv.getY(i), 0, 1)));
  return g;
};

// ---- tyre lathe profile: 14 points inboard bead → outboard bead; V is fixed
// per point (TYRE_V) so one tyre texture fits every tyre size
const TYRE_LO = [0, 2, 4, 6, 7, 9, 11, 13];
function tyreProfile(R, Rr, w, lo) {
  const h = R - Rr;
  const half = [[Rr - 0.006, 0.8], [Rr + 0.1 * h, 0.97], [Rr + 0.3 * h, 1.0], [Rr + 0.55 * h, 0.99], [R - 0.03, 0.94], [R - 0.01, 0.85], [R, 0.7]];
  let pts = [...half.map(([r, y]) => [r, -y * w]), ...half.slice().reverse().map(([r, y]) => [r, y * w])];
  let v = TYRE_V;
  if (lo) { pts = TYRE_LO.map((i) => pts[i]); v = TYRE_LO.map((i) => TYRE_V[i]); }
  return { pts: pts.map(([r, y]) => new THREE.Vector2(r, y)), v };
}
function tyreLathe(R, Rr, w, lo, segs) {
  const P = tyreProfile(R, Rr, w, lo);
  const g = new THREE.LatheGeometry(P.pts, segs);
  const uv = g.attributes.uv, n = P.pts.length;
  for (let i = 0; i < uv.count; i++) uv.setY(i, P.v[i % n]);
  g.rotateZ(-Math.PI / 2);
  return g;
}

// add per-vertex part attributes for the corner material:
// aPart = (albedo rgb, a): a = 1 → painted caliper (texture + colour swatch),
// otherwise a = roughness (metal below 0.7). aPad = pad clamp direction.
function partAttr(g, rgb, a, pad = 0) {
  g = clean(g);
  const n = g.attributes.position.count;
  const P = new Float32Array(n * 4), D = new Float32Array(n);
  for (let i = 0; i < n; i++) { P.set([rgb[0], rgb[1], rgb[2], a], i * 4); D[i] = pad; }
  g.setAttribute('aPart', new THREE.BufferAttribute(P, 4));
  g.setAttribute('aPad', new THREE.BufferAttribute(D, 1));
  return g;
}
const CAL_PLAIN = [0.05, 0.85, 0.1, 0.9];
const PARTS = {
  cast: [[0.17, 0.17, 0.18], 0.62], steel: [[0.55, 0.56, 0.58], 0.3], hose: [[0.02, 0.02, 0.022], 0.9],
  pad: [[0.07, 0.06, 0.05], 0.85], arm: [[0.04, 0.04, 0.045], 0.45], rod: [[0.42, 0.43, 0.45], 0.35],
};
const part = (g, kind, pad = 0) => partAttr(uvRect(g.index || !g.attributes.uv ? clean(g) : g, CAL_PLAIN), PARTS[kind][0], PARTS[kind][1], pad);
// shape-space (sx, sy, ez) → wheel space at polar angle φ (from +y toward +z)
const polarMatrix = (phi, x0) => new THREE.Matrix4().set(0, 0, 1, x0, Math.cos(phi), -Math.sin(phi), 0, 0, Math.sin(phi), Math.cos(phi), 0, 0, 0, 0, 0, 1);

// rim pieces: base (barrel, lip, spokes, hub, valve, weights), nuts, cap
function rimPieces(B, tw, style) {
  const R = B.wheelRadius, Rr = R * B.rimRatio, w = tw / 2;
  const base = [], nuts = [], cap = [];
  const barrel = new THREE.CylinderGeometry(Rr, Rr, tw * 0.86, 24, 1, true);
  flipWinding(barrel); barrel.rotateZ(Math.PI / 2);
  base.push(uvRect(clean(barrel), RIM_UV.barrel));
  const lip = new THREE.TorusGeometry(Rr - 0.004, 0.011, 4, 20);
  lip.rotateY(Math.PI / 2); lip.translate(w * 0.8, 0, 0);
  base.push(uvRect(clean(lip), RIM_UV.lip));
  const F = RIM_UV.face;
  const spoke = (a0, w0, w1, curve = 0, segs = 0) => {
    const s = new THREE.Shape();
    const r0 = 0.065, r1 = Rr - 0.012;
    s.moveTo(-w0 / 2, r0); s.lineTo(w0 / 2, r0);
    s.quadraticCurveTo(w1 / 2 + curve, (r0 + r1) / 2, w1 / 2 + curve * 1.6, r1);
    s.lineTo(-w1 / 2 + curve * 1.6, r1);
    s.quadraticCurveTo(-w1 / 2 + curve, (r0 + r1) / 2, -w0 / 2, r0);
    let geo = new THREE.ExtrudeGeometry(s, { depth: 0.026, bevelEnabled: false, curveSegments: segs || (style === 'mesh' ? 2 : 3) });
    if (geo.index) geo = geo.toNonIndexed();
    // drop the back cap (faces the disc, never seen)
    const P = geo.attributes.position, keep = [];
    for (let i = 0; i < P.count; i += 3) if (!(P.getZ(i) < 1e-4 && P.getZ(i + 1) < 1e-4 && P.getZ(i + 2) < 1e-4)) keep.push(i);
    const out = new THREE.BufferGeometry();
    for (const name of ['position', 'normal', 'uv']) {
      const A = geo.attributes[name], sz = A.itemSize, arr = new Float32Array(keep.length * 3 * sz);
      keep.forEach((i, k) => { for (let v = 0; v < 3; v++) for (let c = 0; c < sz; c++) arr[(k * 3 + v) * sz + c] = A.array[(i + v) * sz + c]; });
      out.setAttribute(name, new THREE.BufferAttribute(arr, sz));
    }
    geo.dispose();
    out.rotateY(Math.PI / 2);
    out.rotateZ(-0.1); // concave dish
    out.rotateX(a0);
    out.translate(w * 0.42, 0, 0);
    // polar UVs: u around (continuous across this spoke), v = radius
    const Q = out.attributes.position, U = out.attributes.uv;
    for (let i = 0; i < Q.count; i++) {
      const y = Q.getY(i), z = Q.getZ(i);
      let da = Math.atan2(z, y) - Math.atan2(Math.sin(a0), Math.cos(a0));
      da = Math.atan2(Math.sin(da), Math.cos(da));
      U.setXY(i, lerp(F[0], F[2], 0.5 + da / (Math.PI * 2)), lerp(F[1], F[3], clamp(Math.hypot(y, z) / Rr, 0, 1)));
    }
    base.push(out);
  };
  // spoke angle 0 points along +y; rotateX(a) turns +y toward +z
  const RO = B.rim || {};
  if (style === 'split5') for (let k = 0; k < 5; k++) { const a = (k / 5) * Math.PI * 2; spoke(a - 0.13, 0.04, 0.03); spoke(a + 0.13, 0.04, 0.03); }
  else if (style === 'five') for (let k = 0; k < 5; k++) spoke((k / 5) * Math.PI * 2, 0.07, 0.085);
  else if (style === 'turbine') for (let k = 0; k < 10; k++) spoke((k / 10) * Math.PI * 2, 0.035, 0.045, 0.05);
  // cheap variants: the twist / cross-mesh lives in the face card (alpha-tested, instanced)
  else if (style === 'turbineLite') for (let k = 0; k < 10; k++) spoke((k / 10) * Math.PI * 2, 0.034, 0.042, 0.035, 1);
  else if (style === 'meshLite') for (let k = 0; k < 7; k++) spoke((k / 7) * Math.PI * 2, 0.04, 0.026, 0, 1);
  else if (style === 'steel') {
    // pressed steel dish: shallow lathe with vent holes in the texture, chrome trim ring
    const pts = [[0.07, w * 0.5], [Rr * 0.45, w * 0.46], [Rr * 0.62, w * 0.3], [Rr * 0.8, w * 0.36], [Rr - 0.006, w * 0.62]].map(([r, x]) => new THREE.Vector2(r, x));
    const dish = new THREE.LatheGeometry(pts, 24);
    dish.rotateZ(-Math.PI / 2);
    flipWinding(dish);
    { const U = dish.attributes.uv, P = dish.attributes.position; for (let i = 0; i < U.count; i++) { const y = P.getY(i), z = P.getZ(i); U.setXY(i, lerp(F[0], F[2], 0.5 + Math.atan2(z, y) / (Math.PI * 2)), lerp(F[1], F[3], clamp(Math.hypot(y, z) / Rr, 0, 1))); } }
    base.push(clean(dish));
    const ring = new THREE.TorusGeometry(Rr * 0.9, 0.016, 4, 28);
    ring.rotateY(Math.PI / 2); ring.scale(0.45, 1, 1); ring.translate(w * 0.66, 0, 0);
    base.push(uvRect(clean(ring), RIM_UV.lip));
  }
  else for (let k = 0; k < 7; k++) { const a = (k / 7) * Math.PI * 2; spoke(a, 0.04, 0.025); spoke(a + 0.22, 0.02, 0.03, -0.03); spoke(a - 0.22, 0.02, 0.03, 0.03); }
  if (RO.aero) {
    // aero cover: a flat disc on the outer face split by a few slots
    for (let k = 0; k < 5; k++) {
      const seg = new THREE.RingGeometry(Rr * 0.22, Rr * 0.93, 6, 1, (k / 5) * Math.PI * 2 + 0.09, (Math.PI * 2) / 5 - 0.18);
      seg.rotateY(Math.PI / 2); seg.translate(w * 0.5, 0, 0);
      base.push(uvRect(clean(seg), RIM_UV.lip));
    }
  }
  const hub = new THREE.CylinderGeometry(0.075, 0.08, 0.05, 14);
  hub.rotateZ(Math.PI / 2); hub.translate(w * 0.55, 0, 0);
  base.push(uvRect(clean(hub), RIM_UV.hub));
  // valve stem near the lip and two stick-on balance weights inside the barrel
  const valve = new THREE.CylinderGeometry(0.0035, 0.005, 0.028, 5);
  valve.rotateZ(-Math.PI / 2 + 0.5); valve.translate(w * 0.62, Rr - 0.03, 0);
  base.push(uvRect(clean(valve), RIM_UV.valve));
  for (const a of [2.2, 2.45]) {
    const wt = new THREE.BoxGeometry(0.05, 0.005, 0.014);
    wt.translate(w * 0.1, Rr - 0.004, 0); wt.rotateX(a);
    base.push(uvRect(clean(wt), RIM_UV.nut));
  }
  const cp = new THREE.CircleGeometry(0.038, 16);
  cp.rotateY(Math.PI / 2); cp.translate(w * 0.55 + 0.026, 0, 0);
  cap.push(uvRect(clean(cp), RO.capChrome ? RIM_UV.lip : RIM_UV.cap));
  if (RO.centreLock) {
    // one big hex nut with a safety-pin ring instead of five studs
    const nut = new THREE.CylinderGeometry(0.042, 0.042, 0.04, 6, 1, false);
    nut.rotateZ(Math.PI / 2); nut.translate(w * 0.55 + 0.03, 0, 0);
    nuts.push(uvRect(clean(nut), RIM_UV.nut));
    const pin = new THREE.TorusGeometry(0.022, 0.003, 3, 10);
    pin.rotateY(Math.PI / 2); pin.translate(w * 0.55 + 0.052, 0, 0);
    nuts.push(uvRect(clean(pin), RIM_UV.valve));
  }
  for (let k = 0; k < (RO.centreLock ? 0 : 5); k++) {
    const a = (k / 5) * Math.PI * 2;
    const nut = new THREE.CylinderGeometry(0.011, 0.011, 0.03, 6, 1, true);
    nut.rotateZ(Math.PI / 2); nut.translate(w * 0.55 + 0.02, Math.cos(a) * 0.055, Math.sin(a) * 0.055);
    nuts.push(uvRect(clean(nut), RIM_UV.nut));
    const top = new THREE.CircleGeometry(0.011, 6);
    top.rotateY(Math.PI / 2); top.translate(w * 0.55 + 0.035, Math.cos(a) * 0.055, Math.sin(a) * 0.055);
    nuts.push(uvRect(clean(top), RIM_UV.nut));
  }
  const merge = (arr) => { const g = mergeGeometries(arr, false); arr.forEach((p) => p.dispose()); return g; };
  return { base: merge(base), nuts: merge(nuts), cap: merge(cap) };
}

// disc + floating hat + bobbins (wheel space; disc centre at x = xd)
function discGeometry(B, tw) {
  const R = B.wheelRadius, Rr = R * B.rimRatio, w = tw / 2;
  const Rd = Rr * 0.8, xd = -w * 0.25, th = 0.03;
  const V0 = DISC_FACE_V0, face = (u, v) => [u, V0 + v * (1 - V0)];
  const parts = [];
  const ring = new THREE.CylinderGeometry(Rd, Rd, th, 36);
  {
    const uv = ring.attributes.uv, N = ring.attributes.normal;
    for (let i = 0; i < uv.count; i++) {
      if (Math.abs(N.getY(i)) > 0.5) uv.setXY(i, ...face(uv.getX(i), uv.getY(i)));
      else uv.setXY(i, uv.getX(i), lerp(0.004, V0 - 0.004, uv.getY(i)));
    }
  }
  ring.rotateZ(Math.PI / 2); ring.translate(xd, 0, 0);
  parts.push(clean(ring));
  const hatR = Rd * 0.46, hx0 = xd + th / 2, hx1 = w * 0.55 - 0.025, hatH = Math.max(0.01, hx1 - hx0);
  const hat = new THREE.CylinderGeometry(hatR, hatR, hatH, 20, 1, true);
  hat.rotateZ(Math.PI / 2); hat.translate(hx0 + hatH / 2, 0, 0);
  uvRect(hat, [0.49, face(0, 0.69)[1], 0.51, face(0, 0.71)[1]]);
  parts.push(clean(hat));
  const top = new THREE.CircleGeometry(hatR, 20);
  { const uv = top.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...face(0.5 + (uv.getX(i) - 0.5) * 0.46, 0.5 + (uv.getY(i) - 0.5) * 0.46)); }
  top.rotateY(Math.PI / 2); top.translate(hx1, 0, 0);
  parts.push(clean(top));
  for (let k = 0; k < 8; k++) {
    const a = (k / 8) * Math.PI * 2 + 0.31;
    const b = new THREE.CylinderGeometry(0.008, 0.008, 0.006, 5);
    uvRect(b, [...face(0.5 + Math.cos(a) * 0.25, 0.5 + Math.sin(a) * 0.25), ...face(0.5 + Math.cos(a) * 0.25 + 0.004, 0.5 + Math.sin(a) * 0.25 + 0.004)]);
    b.rotateZ(Math.PI / 2); b.translate(hx0 + 0.003, Math.sin(a) * Rd * 0.5, Math.cos(a) * Rd * 0.5);
    parts.push(clean(b));
  }
  const g = mergeGeometries(parts, false);
  parts.forEach((p) => p.dispose());
  return g;
}

// caliper (+pads, bolts, bleed nipple, hose), knuckle (+ball joint, steering
// arm) and the non-steering stub (control arm, tie rod). Built for a +X
// (left) corner; the right side mirrors them. Returns the kingpin too.
function cornerPieces(B, tw, front) {
  const R = B.wheelRadius, Rr = R * B.rimRatio, w = tw / 2;
  const Rd = Rr * 0.8, xd = -w * 0.25, th = 0.03;
  const phi = front ? -0.78 : 0.68;              // caliper trails the axle at the front
  const cal = [], kn = [], stub = [];
  // monobloc halves: arcs over the pad track, outer half carries the decal
  const half = (x0, depth, r0, r1, a, decal) => {
    const s = new THREE.Shape();
    s.absarc(0, 0, r1, -a, a, false);
    s.absarc(0, 0, r0, a, -a, true);
    const g = new THREE.ExtrudeGeometry(s, { depth, bevelEnabled: false, curveSegments: 5 });
    const P = g.attributes.position, N = g.attributes.normal, U = g.attributes.uv;
    for (let i = 0; i < P.count; i++) {
      const x = P.getX(i), y = P.getY(i);
      if (decal && N.getZ(i) > 0.5) U.setXY(i, 1 - (Math.atan2(y, x) + a) / (2 * a), (Math.hypot(x, y) - r0) / (r1 - r0));
      else U.setXY(i, lerp(CAL_PLAIN[0], CAL_PLAIN[2], (i % 7) / 7), lerp(CAL_PLAIN[1], CAL_PLAIN[3], (i % 5) / 5));
    }
    g.applyMatrix4(polarMatrix(phi, x0));
    return partAttr(g, [1, 1, 1], 1);
  };
  const xo = xd + th / 2 + 0.009, xi = xd - th / 2 - 0.009;
  cal.push(half(xo, 0.028, Rd * 0.58, Rd + 0.012, 0.5, true));
  cal.push(half(xi - 0.03, 0.03, Rd * 0.6, Rd + 0.012, 0.46, false));
  // bridge over the disc edge (chord along the tangent, length along the axle)
  const bw = 2 * (Rd + 0.01) * Math.sin(0.3), bl = xo + 0.028 - (xi - 0.03);
  const br = new THREE.BoxGeometry(0.012, bw, bl);
  br.translate(Rd + 0.01, 0, bl / 2);
  br.applyMatrix4(polarMatrix(phi, xi - 0.03));
  cal.push(partAttr(uvRect(clean(br), CAL_PLAIN), [1, 1, 1], 1));
  // bridge bolts and bleed nipple (radial; shape-space x is radial)
  for (const a of [-0.2, 0.2]) {
    const b = new THREE.CylinderGeometry(0.006, 0.006, 0.012, 6);
    b.rotateZ(-Math.PI / 2); b.translate(Rd + 0.02, 0, 0);
    b.applyMatrix4(polarMatrix(phi + a, xd));
    cal.push(part(b, 'steel'));
  }
  {
    const n = new THREE.CylinderGeometry(0.003, 0.0045, 0.014, 5);
    n.rotateZ(-Math.PI / 2); n.translate(Rd + 0.018, 0, -0.01);
    n.applyMatrix4(polarMatrix(phi - 0.38, xi - 0.015));
    cal.push(part(n, 'steel'));
  }
  // pads (1 mm clear of the disc; the clamp uniform closes the gap)
  for (const [x, dir] of [[xd + th / 2 + 0.005, -1], [xd - th / 2 - 0.005, 1]]) {
    const p = new THREE.BoxGeometry(Rd * 0.36, 2 * Rd * 0.78 * Math.sin(0.38), 0.008);
    p.translate(Rd * 0.79, 0, 0);
    p.applyMatrix4(polarMatrix(phi, x));
    cal.push(part(p, 'pad', dir));
  }
  // knuckle: hub boss, upper and lower arms (inboard of the inner half)
  const xk = xi - 0.03 - 0.03;
  const box = (sx, sy, sz, x, y, z, rz = 0) => { const g = new THREE.BoxGeometry(sx, sy, sz); g.rotateZ(rz); g.translate(x, y, z); return g; };
  kn.push(part(box(0.028, 0.12, 0.12, xk, 0, 0), 'cast'));
  kn.push(part(box(0.026, Rr * 0.7, 0.04, xk - 0.008, Rr * 0.4, -0.01, -0.08), 'cast'));
  kn.push(part(box(0.03, Rr * 0.72, 0.046, xk - 0.004, -Rr * 0.42, 0.004, 0.05), 'cast'));
  kn.push(part(box(0.022, 0.03, 0.14, xk - 0.01, -0.04, -0.08), 'cast'));     // steering / toe arm
  const ballY = -Rr * 0.78, ballX = xk - 0.02;
  const ball = new THREE.SphereGeometry(0.02, 6, 4); ball.translate(ballX, ballY, 0);
  kn.push(part(ball, 'steel'));
  // brake hose: caliper inner half → knuckle
  {
    const c0 = new THREE.Vector3(xi - 0.02, Math.cos(phi - 0.35) * (Rd + 0.012), Math.sin(phi - 0.35) * (Rd + 0.012));
    const c2 = new THREE.Vector3(xk - 0.02, Rr * 0.55, -0.03);
    const c1 = c0.clone().lerp(c2, 0.5).add(new THREE.Vector3(-0.03, 0.03, 0));
    const tube = new THREE.TubeGeometry(new THREE.CatmullRomCurve3([c0, c1, c2]), 6, 0.005, 4, false);
    kn.push(part(tube, 'hose'));
  }
  // stub: control arm from the ball joint inward, tie rod from the arm end
  stub.push(part(box(0.16, 0.022, 0.05, ballX - 0.09, ballY - 0.004, 0), 'arm'));
  const rod = new THREE.CylinderGeometry(0.009, 0.009, 0.2, 6, 1, true);
  rod.rotateZ(Math.PI / 2); rod.translate(xk - 0.11, -0.04, -0.14);
  stub.push(part(rod, 'rod'));
  const merge = (arr) => { const g = mergeGeometries(arr, false); arr.forEach((p) => p.dispose()); return g; };
  // kingpin: lower ball joint → upper mount, 9° KPI (top inboard), 6° caster (top rearward)
  const lo = new THREE.Vector3(ballX, ballY, 0);
  const dy = Rr * 1.5;
  const hi = new THREE.Vector3(ballX - dy * Math.tan(0.157), ballY + dy, -dy * Math.tan(0.105));
  return { cal: merge(cal), knuckle: merge(kn), stub: merge(stub), kingpin: { lo, axis: hi.sub(lo).normalize() } };
}

function wheelGeometry(B, tw, style, front = true) {
  const R = B.wheelRadius, Rr = R * B.rimRatio, w = tw / 2;
  const key = [R, Rr, tw, style, front, JSON.stringify(B.rim || {})].join('|');
  if (WHEEL_GEO.has(key)) return WHEEL_GEO.get(key);
  const G = {};
  G.tyre = cachedGeo(tyreLathe(R, Rr, w, false, 36));
  const rp = rimPieces(B, tw, style);
  G.rim = cachedGeo(mergeGeometries([rp.base, rp.nuts, rp.cap], false));
  rp.base.dispose(); rp.nuts.dispose(); rp.cap.dispose();
  G.disc = cachedGeo(discGeometry(B, tw));
  const cp = cornerPieces(B, tw, front);
  G.corner = cachedGeo(mergeGeometries([cp.cal, cp.knuckle], false));
  cp.cal.dispose(); cp.knuckle.dispose();
  G.stub = cachedGeo(cp.stub);
  G.kingpin = cp.kingpin;
  // ---- LOD1: 20-segment tyre + flat spoke face card (left third of the face texture)
  G.tyre1 = cachedGeo(tyreLathe(R, Rr, w, true, 20));
  const face = new THREE.CircleGeometry(Rr, 20);
  face.rotateY(Math.PI / 2); face.translate(w * 0.62, 0, 0);
  { const uv = face.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) / 3); }
  G.face1 = cachedGeo(face);
  // ---- LOD2: a 2-tri card (tyre ring + blurred face, right third)
  const card = new THREE.PlaneGeometry(R * 2, R * 2);
  card.rotateY(Math.PI / 2); card.translate(w * 0.7, 0, 0);
  { const uv = card.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, 2 / 3 + uv.getX(i) / 3); }
  G.card = cachedGeo(card);
  // ---- speed-blur card (middle third)
  const blur = new THREE.PlaneGeometry(Rr * 1.94, Rr * 1.94);
  blur.rotateY(Math.PI / 2);
  { const uv = blur.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, 1 / 3 + uv.getX(i) / 3); }
  G.blur = cachedGeo(blur);
  WHEEL_GEO.set(key, G);
  return G;
}
// separate (uncached) pieces for the catalog's exploded view
export function wheelPieces(B, tw, style, front = true) {
  const rp = rimPieces(B, tw, style), cp = cornerPieces(B, tw, front);
  return { rim: rp.base, nuts: rp.nuts, cap: rp.cap, caliper: cp.cal, knuckle: cp.knuckle, stub: cp.stub, kingpin: cp.kingpin };
}

// ------------------------------------------------------------ section profile
// One side of the body section, bottom centre → roof centre, in normalised
// (nx, ny). `c` marks a crease: the vertex is duplicated so the normals split.
export const SECTION = [
  [0, 0], [0.45, 0], [0.8, 0], [0.9, 0.02], [0.94, 0.06], [0.955, 0.13], [0.962, 0.22], [0.966, 0.28, 'c'],
  [0.99, 0.325], [0.998, 0.4], [1.0, 0.48], [0.998, 0.57], [0.994, 0.65], [0.991, 0.71], [0.99, 0.755, 'c'],
  [0.968, 0.79], [0.935, 0.845], [0.88, 0.9], [0.8, 0.945], [0.68, 0.982], [0.52, 1.004], [0.34, 1.017], [0.16, 1.023], [0, 1.025],
];
const LOD_SECTION = {
  1: [0, 2, 4, 6, 7, 9, 11, 13, 14, 16, 18, 20, 23],
  2: [0, 3, 7, 11, 14, 18, 23],
};

const LAMP = { head: 0, tail: 1, rev: 3, ind: 4, none: 5 };
const _v = new THREE.Vector3(), _v2 = new THREE.Vector3(), _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion();
const _Y = new THREE.Vector3(0, 1, 0), _Z = new THREE.Vector3(0, 0, 1), _q2 = new THREE.Quaternion();

export class CarModel {
  constructor(spec, opts = {}) {
    this.spec = spec;
    const B = (this.B = spec.body);
    this.S = shared();
    this.root = new THREE.Group();
    this.root.rotation.order = 'YXZ';
    this.body = new THREE.Group();
    this.root.add(this.body);

    this.paint = new THREE.MeshPhysicalMaterial({
      color: opts.color || spec.defaultColor, metalness: 0.55, roughness: 0.32,
      clearcoat: 1, clearcoatRoughness: 0.025, envMapIntensity: 1.25,
    });
    // machined rim: lathe rings in the albedo (polar UVs) give the brushed look.
    // (MeshPhysical anisotropy was tried: with derivative tangents it flares
    // on the flat spoke faces at any strength in r187, so it stays off.)
    this.rimMat = new THREE.MeshPhysicalMaterial({ color: opts.rimColor || '#c9ccd1', metalness: 1, roughness: 0.3, normalMap: rimNormal(), envMapIntensity: 1.1 });
    const CM = caliperMaps();
    this.caliperMat = new THREE.MeshPhysicalMaterial({ color: opts.caliperColor || '#d01818', roughness: 0.28, clearcoat: 1, metalness: 0.1, map: CM.map, normalMap: CM.normal });
    this._patchCorner(this.caliperMat);
    this.tailMat = new THREE.MeshStandardMaterial({ color: 0x3a0505, emissive: 0xff1208, emissiveIntensity: 1.2, roughness: 0.3 });
    this.headMat = new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xe8f2ff, emissiveIntensity: 2.5, roughness: 0.2 });
    this.revMat = new THREE.MeshStandardMaterial({ color: 0x777777, emissive: 0xffffff, emissiveIntensity: 0, roughness: 0.2 });
    this.discGlow = this.S.disc.clone();
    this.discGlow.emissive = new THREE.Color(0xffffff);
    this.discGlow.emissiveIntensity = 0;
    this._patchDisc(this.discGlow);

    for (const m of [this.paint, this.rimMat, this.caliperMat]) PROBE_MATS.add(m);
    markReflective(this.paint, 0.18);
    this.paintU = U({ uFlake: 0.14, uGrime: 0, uScratch: 0 });
    this._patchPaint(this.paint);
    this.finish = 'metallic';
    this.grime = 0;
    this.lodLevel = 0; this.lodForce = -1; this.lodApplied = -1;
    this.animated = []; // groups that move: kept out of the static merge
    this.mats = [];     // extra per-car materials to dispose
    this._build(opts);
    mergeStatic(this.body, [this.steeringWheel, ...this.animated].filter(Boolean));

    this.root.traverse((o) => {
      if (o.isMesh && o.material !== this.S.shadow && !o.userData.noShadow) { o.castShadow = true; o.receiveShadow = true; }
    });
    if (this._wantLods) this._buildLods(opts);
    this.bodyPitch = 0; this.bodyRoll = 0;
    this.t = 0;
  }

  _build(opts) {
    this._wantLods = true;
    this._setupProfile();
    this._buildBody();
    this._buildGreenhouse();
    this._buildDetails();
    this._buildLights();
    this._buildInterior(opts);
    this._buildSpoiler();
    this._buildExhausts();
    this._buildWheels();
    this._buildShadow(opts);
  }

  // ------------------------------------------------------------ material nodes (TSL)
  // metallic flake (procedural, object space), grime + scratches from the body
  // mask (aoMap: R ao, G grime, B scratches)
  _patchPaint(mat) {
    const P = this.paintU;
    const grime = (m) => tclamp(texture(m.aoMap).g.mul(P.uGrime).mul(1.7), 0, 1);
    slots(mat, {
      color: ({ material }) => {
        if (!material.aoMap) return materialColor;
        const msk = texture(material.aoMap);
        const sc = smoothstep(0.45, 0.75, msk.b).mul(P.uScratch);
        const c = mix(mix(materialColor.rgb, vec3(0.13, 0.11, 0.085), grime(material).mul(0.85)), vec3(0.62), sc.mul(0.75));
        return vec4(c, materialColor.a);
      },
      roughness: ({ material }) => (material.aoMap ? mix(materialRoughness, 0.92, grime(material)) : materialRoughness),
      clearcoat: ({ material }) => (material.aoMap ? materialClearcoat.mul(float(1).sub(grime(material).mul(0.85))) : materialClearcoat),
      // flakes: one random tilt per 0.9 mm cell, faded out where a pixel covers several cells
      normal: () => {
        const fr = hash33(floor(positionGeometry.mul(1100))).sub(0.5);
        const fq = float(1).sub(tclamp(length(fwidth(positionGeometry)).mul(1100).sub(0.4), 0, 1));
        return normalize(materialNormal.add(fr.mul(P.uFlake).mul(fq)));
      },
    });
  }

  // brake heat: dark red → orange → yellow-white, hottest on the pad track
  _patchDisc(mat) {
    this.discU = U({ uHeat: 0 });
    const H = this.discU, V0 = DISC_FACE_V0;
    slots(mat, {
      emissive: () => {
        const v = uv();
        const edge = step(v.y, V0);
        const rr = mix(length(vec2(v.x, v.y.sub(V0).div(1 - V0)).sub(0.5)).mul(2), 0.97, edge);
        const ring = smoothstep(0.47, 0.5, rr);
        const track = smoothstep(0.54, 0.6, rr).mul(float(1).sub(smoothstep(0.95, 0.99, rr)));
        const h = H.uHeat.mul(ring).mul(track.mul(0.45).add(0.55));
        const ramp = mix(mix(vec3(0.3, 0.015, 0), vec3(1, 0.3, 0.02), smoothstep(0.4, 0.82, h)), vec3(1, 0.82, 0.5), smoothstep(0.86, 1.05, h));
        return ramp.mul(smoothstep(0.1, 0.4, h)).mul(h.mul(h).mul(h).mul(2.8).add(0.35));
      },
    });
  }

  // caliper / knuckle / stub: per-vertex part albedo and roughness (aPart),
  // painted caliper with decal (map alpha), pads clamp by uClamp metres
  _patchCorner(mat) {
    this.cornerU = U({ uClamp: 0 });
    const C = this.cornerU;
    const part = attribute('aPart', 'vec4');
    const isPaint = step(0.99, part.a);
    slots(mat, {
      position: () => positionLocal.add(vec3(attribute('aPad', 'float').mul(C.uClamp), 0, 0)),
      color: ({ material }) => {
        const base = materialReference('color', 'color');
        const tx = material.map ? texture(material.map) : vec4(1);
        const pc = mix(base.mul(tx.rgb), vec3(0.9), float(1).sub(tx.a));
        return vec4(mix(part.rgb, pc, isPaint), 1);
      },
      roughness: () => mix(part.a, materialRoughness, isPaint),
      metalness: () => mix(select(part.a.lessThan(0.7), float(0.85), float(0)), materialMetalness, isPaint),
      clearcoat: () => materialClearcoat.mul(isPaint),
    });
  }

  // tyre: flat contact patch + sidewall bulge by load (more with low
  // pressure), shiny flat spots after a lock-up; per wheel (the wheel is found
  // from the tyre's position in the car frame)
  _tyreMaterial() {
    if (!CarModel.tireMat) {
      const T = tyreMaps();
      CarModel.tireMat = new THREE.MeshStandardMaterial({ map: T.map, normalMap: T.normal, normalScale: new THREE.Vector2(1.2, 1.2), roughnessMap: T.rough, roughness: 1, metalness: 0 });
      CarModel.tireMat.userData.shared = true;
    }
    const m = CarModel.tireMat.clone();
    m.userData = {};
    this.tyreU = U({
      uCarInv: new THREE.Matrix4(), uCarUp: new THREE.Vector3(0, 1, 0),
      uLoad: new THREE.Vector4(0.006, 0.006, 0.006, 0.006), uR: this.B.wheelRadius,
      uPress: 1, uFlatA: new THREE.Vector4(), uFlatK: new THREE.Vector4(),
    });
    const T = this.tyreU;
    // which corner this tyre is on, from its position in the car frame
    const cw = T.uCarInv.mul(vec4(modelWorldMatrix.element(3).xyz, 1)).xyz;
    const pick = (v4) => select(cw.z.greaterThan(0), select(cw.x.greaterThan(0), v4.x, v4.y), select(cw.x.greaterThan(0), v4.z, v4.w));
    const da0 = atan(positionGeometry.z, positionGeometry.y).sub(pick(T.uFlatA));
    const da = atan(sin(da0), cos(da0));
    const vFlat = varying(pick(T.uFlatK).mul(float(1).sub(smoothstep(0.1, 0.17, abs(da))))
      .mul(smoothstep(T.uR.sub(0.02), T.uR.sub(0.004), length(positionGeometry.yz))));
    slots(m, {
      position: () => {
        const t = positionLocal.toVar();
        const load = pick(T.uLoad).mul(tclamp(float(2).sub(T.uPress), 0.4, 1.8));
        const down = normalize(modelWorldMatrixInverse.mul(vec4(T.uCarUp.negate(), 0)).xyz);
        const d = dot(t, down);
        const lim = T.uR.sub(load);
        const f = smoothstep(lim.sub(0.07), lim, d);
        t.subAssign(down.mul(max(d.sub(lim), 0)));
        t.x.addAssign(sign(t.x).mul(f).mul(load).mul(0.9).mul(smoothstep(0.3, 0.9, abs(t.x).div(0.12))));
        return t;
      },
      roughness: () => mix(materialRoughness, 0.32, vFlat),
      color: () => vec4(mix(materialColor.rgb, vec3(0.075), vFlat.mul(0.8)), materialColor.a),
      normal: () => normalize(mix(materialNormal, normalView, vFlat)),
    });
    this.mats.push(m);
    return m;
  }

  // ------------------------------------------------------------ shape functions
  _setupProfile() {
    const B = this.B;
    const L = (this.L = B.length);
    this.zF = B.wheelbase / 2 + B.axleShift;
    this.zR = -B.wheelbase / 2 + B.axleShift;
    this.archR = B.wheelRadius + 0.055;
    const mid = (B.uRB + B.uWB) / 2;
    this.shoulder = spline1D([
      [0, B.tailHeight * 0.86], [0.025, B.tailHeight * 0.97], [0.06, B.tailHeight], [B.uRB, B.deckHeight],
      [mid, (B.deckHeight + B.hoodHeight) / 2 + 0.02], [B.uWB, B.hoodHeight],
      [0.9, B.hoodHeight * 0.55 + B.noseHeight * 0.45], [0.975, B.noseHeight], [1, B.noseHeight * 0.8],
    ]);
    const rh = B.rideHeight;
    this.bottom = spline1D([[0, rh + 0.13], [0.07, rh + 0.03], [0.16, rh], [0.86, rh], [0.95, rh + 0.04], [1, rh + 0.1]]);
    // expanded section: crease points duplicated
    this.secRaw = [];
    this.sec = [];
    SECTION.forEach(([nx, ny, c], i) => {
      this.sec.push([nx, ny]); this.secRaw.push(i);
      if (c) { this.sec.push([nx, ny]); this.secRaw.push(i); }
    });
    // arc-length parameter s (0 bottom centre → 1 roof centre) at mid-car proportions
    const hwm = B.width / 2, hm = B.hoodHeight - rh;
    const S = [0];
    for (let k = 1; k < this.sec.length; k++) {
      const dx = (this.sec[k][0] - this.sec[k - 1][0]) * hwm, dy = (this.sec[k][1] - this.sec[k - 1][1]) * hm;
      S.push(S[k - 1] + Math.hypot(dx, dy));
    }
    this.secLen = S[S.length - 1];
    this.secS = S.map((s) => s / this.secLen);
    this.sCrease = this.secS[this.sec.findIndex(([, ny], k) => k > 0 && Math.abs(ny - 0.755) < 1e-6)];
    // per-car features (per-car prompts can override through spec.features)
    const zDoorF = this.zOf(B.uWB) - 0.08, zDoorR = this.zOf(B.uB) - 0.22;
    this.features = {
      doors: [{ zF: zDoorF, zR: zDoorR, lean: 0.06, handleZ: zDoorR + 0.16 }],
      hoodZ: this.zOf(B.uWB) + 0.02,
      bootU: Math.max(0.04, B.uRB - 0.012),
      fuelZ: this.zR + this.archR + 0.3,
      lettering: this.spec.name.split(' ')[0].toUpperCase(),
      lamps: B.noseP <= 3.6 || B.spoiler === 'wing' || B.spoiler === 'bigwing' ? 'led' : 'halogen',
      ...(this.spec.features || {}),
    };
  }

  zOf(u) { return -this.L / 2 + u * this.L; }
  uOf(z) { return (z + this.L / 2) / this.L; }

  hw(u) {
    const B = this.B;
    const e = Math.min(1, u < 0.5 ? (0.5 - u) / 0.5 : (u - 0.5) / 0.5);
    const p = u < 0.5 ? B.tailP : B.noseP;
    const s = Math.pow(Math.max(0, 1 - Math.pow(e, p)), 1 / p);
    const z = this.zOf(u);
    const f = Math.min(1, Math.exp(-(((z - this.zF) / 0.5) ** 2)) + Math.exp(-(((z - this.zR) / 0.55) ** 2)) * 1.1);
    return (B.width / 2) * s * (1 - B.fender + B.fender * f);
  }

  fenderLift(u) {
    const z = this.zOf(u), B = this.B;
    const need = (zA) => Math.max(0, B.wheelRadius + this.archR + 0.075 - this.shoulder(u)) * Math.exp(-(((z - zA) / 0.6) ** 2));
    return Math.max(need(this.zF), need(this.zR));
  }

  nxAt(ny) {
    const s = this.sec;
    for (let i = 0; i < s.length - 1; i++) {
      if (s[i + 1][1] <= 0.0001) continue;
      if (ny >= s[i][1] && ny <= s[i + 1][1]) {
        const t = (ny - s[i][1]) / Math.max(1e-6, s[i + 1][1] - s[i][1]);
        return lerp(s[i][0], s[i + 1][0], t);
      }
    }
    return 0;
  }

  nyTop(nx) {
    const s = this.sec;
    for (let i = s.length - 1; i > 0; i--) {
      if (nx >= s[i][0] && nx <= s[i - 1][0]) {
        const t = (nx - s[i][0]) / Math.max(1e-6, s[i - 1][0] - s[i][0]);
        return lerp(s[i][1], s[i - 1][1], t);
      }
      if (s[i - 1][1] < 0.4) break;
    }
    return 0.5;
  }

  // section arc parameter for a height ny on the side of the body
  sOfNy(ny) {
    const s = this.sec;
    if (ny <= 0) { let k = 0; while (s[k + 1][1] <= 0) k++; return this.secS[k]; }
    for (let i = 0; i < s.length - 1; i++) {
      if (ny >= s[i][1] && ny <= s[i + 1][1] && s[i + 1][1] > s[i][1]) return lerp(this.secS[i], this.secS[i + 1], (ny - s[i][1]) / (s[i + 1][1] - s[i][1]));
    }
    return 1;
  }

  // unclamped height of the surface (no arch cut)
  _rawY(u, nx, ny) {
    const bot = this.bottom(u), sh = this.shoulder(u);
    return bot + ny * (sh - bot) + this.fenderLift(u) * smooth(0.5, 0.95, nx) * smooth(0.3, 0.92, ny);
  }
  // section ny where the outer side reaches height y (binary search)
  _nyAtY(u, y) {
    let lo = 0, hi = 1.0;
    if (this._rawY(u, this.nxAt(hi), hi) < y) return null;
    for (let k = 0; k < 22; k++) { const m = (lo + hi) / 2; if (this._rawY(u, this.nxAt(m), m) < y) lo = m; else hi = m; }
    return (lo + hi) / 2;
  }
  sAtY(u, y) { const ny = this._nyAtY(u, y); return ny == null ? null : this.sOfNy(ny); }

  // world-local position of the lofted surface for section coords (nx, ny)
  surf(u, nx, ny, side = 1) {
    const hw = this.hw(u);
    let y = this._rawY(u, nx, ny);
    let x = nx * hw;
    const z = this.zOf(u);
    // wheel arch cut-out
    const B = this.B;
    const innerX = B.track / 2 - Math.max(B.tireWidthF, B.tireWidthR) / 2 - 0.05;
    if (x > innerX) {
      for (const zA of [this.zF, this.zR]) {
        const dz = z - zA;
        if (Math.abs(dz) < this.archR) {
          const ay = B.wheelRadius + Math.sqrt(this.archR ** 2 - dz * dz);
          if (y < ay) y = ay;
        }
      }
    }
    return new THREE.Vector3(x * side, y, z);
  }

  frontPoint(x, ny) {
    const nx = Math.max(0.05, this.nxAt(ny));
    const ax = Math.abs(x);
    let lo = 0.78, hi = 1;
    if (this.hw(lo) * nx < ax) return this.surf(lo, nx, ny, Math.sign(x) || 1);
    for (let k = 0; k < 24; k++) {
      const m = (lo + hi) / 2;
      if (this.hw(m) * nx > ax) lo = m; else hi = m;
    }
    const u = (lo + hi) / 2;
    const p = this.surf(u, nx, ny, 1);
    p.x = x;
    return p;
  }

  rearPoint(x, ny) {
    const nx = Math.max(0.05, this.nxAt(ny));
    const ax = Math.abs(x);
    let lo = 0, hi = 0.22;
    if (this.hw(hi) * nx < ax) return this.surf(hi, nx, ny, Math.sign(x) || 1);
    for (let k = 0; k < 24; k++) {
      const m = (lo + hi) / 2;
      if (this.hw(m) * nx > ax) hi = m; else lo = m;
    }
    const u = (lo + hi) / 2;
    const p = this.surf(u, nx, ny, 1);
    p.x = x;
    return p;
  }

  sidePoint(z, ny, side) { return this.surf(this.uOf(z), this.nxAt(ny), ny, side); }

  topPoint(x, z) {
    const u = this.uOf(z);
    const nx = Math.min(0.99, Math.abs(x) / this.hw(u));
    const p = this.surf(u, nx, this.nyTop(nx), Math.sign(x) || 1);
    return p;
  }

  patch(fn, nu, nv, material, desired, offset = 0.004, parent = this.body) {
    const pos = [], uv = [], idx = [];
    for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) {
      const p = fn(i / nu, j / nv);
      pos.push(p.x, p.y, p.z); uv.push(i / nu, j / nv);
    }
    for (let j = 0; j < nv; j++) for (let i = 0; i < nu; i++) {
      const a = j * (nu + 1) + i, b = a + 1, c = a + nu + 2, d = a + nu + 1;
      idx.push(a, b, c, a, c, d);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    g.setIndex(idx);
    orient(g, desired);
    // push out along normals to sit on top of the paint
    const P = g.attributes.position, N = g.attributes.normal;
    for (let i = 0; i < P.count; i++) P.setXYZ(i, P.getX(i) + N.getX(i) * offset, P.getY(i) + N.getY(i) * offset, P.getZ(i) + N.getZ(i) * offset);
    const m = new THREE.Mesh(g, material);
    parent.add(m);
    return m;
  }

  // kit-atlas patch: `cell` is a kit cell name or a UV rect
  kitPatch(fn, nu, nv, cell, desired, offset, parent) {
    const m = this.patch(fn, nu, nv, this.S.kit, desired, offset, parent);
    setRectUV(m.geometry, typeof cell === 'string' ? kitRect(cell) : cell, 'fit');
    return m;
  }
  // lamp patch: lamp-atlas cell + emissive zone
  lampPatch(fn, nu, nv, cell, zone, desired, offset, parent) {
    const m = this.patch(fn, nu, nv, this.lampMat, desired, offset, parent);
    setRectUV(m.geometry, lampAtlas().rects[cell], 'fit');
    m.geometry.setAttribute('lampZone', new THREE.Float32BufferAttribute(new Float32Array(m.geometry.attributes.position.count).fill(zone), 1));
    return m;
  }
  // a primitive mesh on the kit atlas
  kitMesh(geo, cell, mode = 'solid', parent = this.body) {
    setRectUV(geo, typeof cell === 'string' ? kitRect(cell) : cell, mode);
    const m = new THREE.Mesh(geo, this.S.kit);
    parent.add(m);
    return m;
  }
  // paint mesh with UVs pinned to a clean spot of the body detail map
  paintMesh(geo, parent = this.body) {
    setRectUV(geo, [0.5, 0.5, 0.5, 0.5], 'solid');
    const m = new THREE.Mesh(geo, this.paint);
    m.userData.dentable = true;
    parent.add(m);
    return m;
  }

  // ------------------------------------------------------------ body shell
  // adaptive station spacing: dense at nose, tail and arches
  _stations(N) {
    const M = 2000, cum = [0];
    const aw = (this.archR * 1.15) / this.L;
    const uF = this.uOf(this.zF), uR = this.uOf(this.zR);
    const dens = (u) => 1 + 2.4 * Math.exp(-(((1 - u) / 0.08) ** 2)) + 2.4 * Math.exp(-((u / 0.08) ** 2))
      + 1.8 * (Math.exp(-(((u - uF) / aw) ** 2)) + Math.exp(-(((u - uR) / aw) ** 2)));
    for (let i = 1; i <= M; i++) cum.push(cum[i - 1] + dens((i - 0.5) / M));
    const total = cum[M], out = [0];
    let j = 0;
    for (let k = 1; k < N; k++) {
      const target = (k / N) * total;
      while (cum[j + 1] < target) j++;
      out.push((j + (target - cum[j]) / (cum[j + 1] - cum[j])) / M);
    }
    out.push(1);
    return out;
  }

  // `open`: leave the cabin opening (inside the greenhouse footprint) open so
  // the interior shows through the glass
  _shellGeometry(N, lod, open = true) {
    const sec = this.sec, B = this.B;
    const pick = lod ? LOD_SECTION[lod].map((r) => this.secRaw.indexOf(r)) : sec.map((_, k) => k);
    const ring = [];
    for (const k of pick) ring.push([k, 1]);
    for (let i = pick.length - 2; i >= 1; i--) ring.push([pick[i], -1]);
    const R = ring.length;
    const pos = [], uv = [];
    const us = this._stations(N);
    const nyCab = this.nyTop(B.cabinWidth);
    const inCab = (k) => sec[k][1] >= nyCab - 1e-3 && sec[k][0] < B.cabinWidth * 0.985;
    const uIn = (u) => u > B.uRB + 0.004 && u < B.uWB - 0.004;
    for (const u of us) {
      for (const [k, side] of ring) {
        const p = this.surf(u, sec[k][0], sec[k][1], side);
        pos.push(p.x, p.y, p.z);
        const s = this.secS[k];
        uv.push(u, side > 0 ? 0.5 * s : 1 - 0.5 * s);
      }
    }
    const idx = [];
    for (let i = 0; i < N; i++) for (let k = 0; k < R; k++) {
      const k2 = (k + 1) % R;
      if (this.secRaw[ring[k][0]] === this.secRaw[ring[k2][0]] && ring[k][1] === ring[k2][1]) continue; // crease pair
      if (open && uIn(us[i]) && uIn(us[i + 1]) && inCab(ring[k][0]) && inCab(ring[k2][0])) continue; // cabin opening
      const a = i * R + k, b = i * R + k2, c = (i + 1) * R + k2, d = (i + 1) * R + k;
      idx.push(a, b, c, a, c, d);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    g.setIndex(idx);
    g.computeVertexNormals();
    // ensure outward: the roof-centre vertex of the middle station faces up
    const mid = Math.floor(N / 2) * R + (pick.length - 1);
    if (g.attributes.normal.getY(mid) < 0) {
      const a = g.index.array;
      for (let i = 0; i < a.length; i += 3) { const t = a[i + 1]; a[i + 1] = a[i + 2]; a[i + 2] = t; }
      g.computeVertexNormals();
    }
    return g;
  }

  _buildBody() {
    const B = this.B;
    // body-space detail maps on the paint (shut lines, recesses, AO, grime, scratches)
    const D = bodyDetail(this, `${this.spec.id}:${B.length}:${B.width}:${B.wheelbase}:${B.uWB}`);
    Object.assign(this.paint, {
      normalMap: D.normal, normalScale: new THREE.Vector2(1, 1), aoMap: D.mask, aoMapIntensity: 1,
      clearcoatNormalMap: orangePeel(), clearcoatNormalScale: new THREE.Vector2(0.06, 0.06),
    });
    D.mask.channel = 0;
    const pe = orangePeel(); pe.repeat.set(70, 30);
    const shell = new THREE.Mesh(this._shellGeometry(88, 0), this.paint);
    shell.userData.dentable = true;
    this.body.add(shell);
    this.shell = shell;
    // underbody tray
    const tray = this.kitMesh(new THREE.BoxGeometry(B.width * 0.8, 0.05, B.length * 0.8), 'under');
    tray.position.y = B.rideHeight + 0.03;
    this._archDetails(this.body, 0);
  }

  // rolled arch lips and per-wheel liners that follow the tyre
  _archDetails(parent, lod) {
    const B = this.B;
    for (const zA of [this.zF, this.zR]) {
      const tw = zA === this.zF ? B.tireWidthF : B.tireWidthR;
      for (const sd of [-1, 1]) {
        // lip: tube along the outer edge of the arch cut
        const pts = [];
        const n = lod ? 7 : 18;
        for (let i = 0; i <= n; i++) {
          const th = 0.06 + (i / n) * (Math.PI - 0.12);
          const z = zA + Math.cos(th) * this.archR, y = B.wheelRadius + Math.sin(th) * this.archR;
          const u = this.uOf(z), ny = this._nyAtY(u, y);
          if (ny == null) continue;
          const x = this.nxAt(ny) * this.hw(u);
          pts.push(new THREE.Vector3(sd * (x - 0.004), y + 0.004, z));
        }
        if (pts.length > 3 && !lod) {
          const tube = new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), n * 2, 0.013, 5, false);
          this.paintMesh(tube, parent);
        }
        // liner: inward-facing half drum round the tyre
        // (after rotateZ the drum angle θ maps to height r·sinθ, forward r·cosθ:
        // θ ∈ [−0.06, π+0.06] is the upper half). It stays inside the body side.
        const outer = this.hw(this.uOf(zA)) * 0.97 - 0.02, innerX = B.track / 2 - tw / 2 - 0.08;
        const lg = new THREE.CylinderGeometry(this.archR - 0.012, this.archR - 0.012, outer - innerX, lod ? 8 : 14, 1, true, -0.06, Math.PI + 0.12);
        flipWinding(lg);
        lg.rotateZ(Math.PI / 2);
        const m = this.kitMesh(lg, 'wellAO', 'fit', parent);
        m.position.set(sd * (outer + innerX) / 2, B.wheelRadius, zA);
        m.userData.noShadow = true;
      }
    }
  }

  roofY(u) {
    const B = this.B;
    const base = this.surf(u, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
    let y;
    if (u >= B.uRF) { const t = (u - B.uRF) / (B.uWB - B.uRF); y = B.roofHeight - (B.roofHeight - base) * Math.pow(Math.min(1, t), 1.45); }
    else if (u <= B.uRR) { const t = (B.uRR - u) / (B.uRR - B.uRB); y = B.roofHeight - (B.roofHeight - base) * Math.pow(Math.min(1, t), 1.3); }
    else { const t = (u - B.uRR) / (B.uRF - B.uRR); y = B.roofHeight + Math.sin(t * Math.PI) * 0.012; }
    return Math.max(base, y);
  }

  // greenhouse rings; separate glass / paint / trim geometries with UVs per
  // window panel (frit band and tint follow the panel edges)
  _greenhouseRings(dens) {
    const B = this.B, us = [];
    const span = (a, b, n) => { n = Math.max(1, Math.round(n * dens)); for (let i = 0; i < n; i++) us.push(a + ((b - a) * i) / n); };
    span(B.uRB, B.uRR, 14);
    span(B.uRR, B.uB - 0.016, 8);
    us.push(B.uB - 0.016); if (dens > 0.5) us.push(B.uB);
    span(B.uB + 0.016, B.uRF, 8);
    span(B.uRF, B.uWB, 16);
    us.push(B.uWB);
    const K = 7, rings = [];
    for (const u of us) {
      const hw = this.hw(u);
      const base = this.surf(u, B.cabinWidth, this.nyTop(B.cabinWidth)).y - 0.012;
      const top = this.roofY(u);
      const h = Math.max(0, top - base);
      const wb = hw * B.cabinWidth, wt = hw * B.roofWidth;
      const side = [
        [wb, base], [lerp(wb, wt, 0.36), base + 0.36 * h], [lerp(wb, wt, 0.7), base + 0.7 * h], [wt, base + 0.9 * h],
        [wt * 0.76, base + 0.985 * h], [wt * 0.4, base + 0.998 * h], [0, base + h],
      ];
      const ring = [];
      for (let k = 0; k < K; k++) ring.push(side[k]);
      for (let k = K - 2; k >= 0; k--) ring.push([-side[k][0], side[k][1]]);
      rings.push({ u, ring, z: this.zOf(u) });
    }
    return rings;
  }

  _buildGreenhouse(parent = this.body, dens = 1) {
    const B = this.B;
    const rings = this._greenhouseRings(dens);
    const K = 7, RS = 2 * K - 1;
    const lists = { glass: new Map(), paint: new Map(), trim: new Map() };
    const tris = { glass: [], paint: [], trim: [] };
    const verts = { glass: [], paint: [], trim: [] };
    // winding: test a roof quad's normal
    const r0 = rings[Math.floor(rings.length / 2)], r1 = rings[Math.floor(rings.length / 2) + 1];
    const pa = new THREE.Vector3(r0.ring[5][0], r0.ring[5][1], r0.z), pb = new THREE.Vector3(r0.ring[6][0], r0.ring[6][1], r0.z), pc = new THREE.Vector3(r1.ring[6][0], r1.ring[6][1], r1.z);
    const flip = new THREE.Vector3().crossVectors(pb.clone().sub(pa), pc.clone().sub(pa)).y < 0;
    const vid = (list, panel, i, j) => {
      const key = `${i},${j},${panel}`;
      const M = lists[list];
      if (M.has(key)) return M.get(key);
      const r = rings[i], [x, y] = r.ring[j];
      let uu = 0.5, vv = 0.5;
      const hk = j < K ? j : RS - 1 - j;
      if (panel === 'ws') { uu = (j - 3) / 6; vv = 1 - (r.u - B.uRF) / (B.uWB - B.uRF); }
      else if (panel === 'rw') { uu = (j - 3) / 6; vv = (r.u - B.uRB) / (B.uRR - B.uRB); }
      else if (panel === 'side') { uu = (r.u - B.uRB) / (B.uWB - B.uRB); vv = hk / 3; }
      const arr = verts[list];
      arr.push([x, y, r.z, clamp(uu, 0, 1), clamp(vv, 0, 1)]);
      M.set(key, arr.length - 1);
      return arr.length - 1;
    };
    for (let i = 0; i < rings.length - 1; i++) {
      const um = (rings[i].u + rings[i + 1].u) / 2;
      for (let j = 0; j < RS - 1; j++) {
        const kSeg = j < K - 1 ? j : RS - 2 - j;
        let list, panel = 'p';
        const bp = Math.abs(um - B.uB) < 0.016;
        if (um > B.uRF) { if (kSeg >= 3) { list = 'glass'; panel = 'ws'; } else if (kSeg === 2) list = 'paint'; else { list = 'glass'; panel = 'side'; } }
        else if (um < B.uRR) { if (kSeg >= 3) { list = 'glass'; panel = 'rw'; } else if (kSeg >= 1) list = 'paint'; else { list = 'glass'; panel = 'side'; } }
        else if (kSeg >= 3) list = 'paint';
        else if (bp) list = 'trim';
        else { list = 'glass'; panel = 'side'; }
        const a = vid(list, panel, i, j), b = vid(list, panel, i, j + 1), c = vid(list, panel, i + 1, j + 1), d = vid(list, panel, i + 1, j);
        if (flip) tris[list].push(a, c, b, a, d, c); else tris[list].push(a, b, c, a, c, d);
      }
    }
    const out = {};
    for (const list of ['glass', 'paint', 'trim']) {
      if (!tris[list].length) continue;
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.Float32BufferAttribute(verts[list].flatMap((v) => [v[0], v[1], v[2]]), 3));
      g.setAttribute('uv', new THREE.Float32BufferAttribute(verts[list].flatMap((v) => [v[3], v[4]]), 2));
      g.setIndex(tris[list]);
      g.computeVertexNormals();
      out[list] = g;
    }
    const glass = new THREE.Mesh(out.glass, this.S.glassFrit);
    glass.userData.noShadow = true;
    parent.add(glass);
    if (out.paint) this.paintMesh(out.paint, parent);
    if (out.trim) this.kitMesh(out.trim, 'gloss', 'solid', parent);
    if (dens < 1) return rings;
    // chrome window seals along the beltline and drip rails along the roof edge
    for (const side of [-1, 1]) {
      const belt = [], drip = [];
      for (let u = B.uRB + 0.01; u <= B.uWB - 0.01; u += 0.02) {
        const hw = this.hw(u);
        const base = this.surf(u, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
        belt.push(new THREE.Vector3(side * hw * B.cabinWidth, base, this.zOf(u)));
      }
      for (const r of rings) if (r.u > B.uRR - 0.04 && r.u < B.uRF + 0.05) drip.push(new THREE.Vector3(side * (r.ring[3][0] + 0.004), r.ring[3][1] + 0.006, r.z));
      this.kitMesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(belt), 40, 0.008, 4), 'chrome', 'solid', parent);
      if (drip.length > 3) this.kitMesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(drip), 24, 0.007, 4), 'gloss', 'solid', parent);
    }
    // windscreen cowl with louvres
    const hwm = B.width / 2, zc = this.zOf(B.uWB);
    this.kitPatch((a, b) => this.topPoint(lerp(-0.92, 0.92, a) * this.hw(B.uWB) * B.cabinWidth, lerp(zc - 0.01, zc + 0.12, b)), 12, 2, 'cowl', new THREE.Vector3(0, 1, 0), 0.004, parent);
    // shark-fin antenna
    const fs = new THREE.Shape();
    fs.moveTo(0, 0); fs.lineTo(0.16, 0); fs.quadraticCurveTo(0.06, 0.02, 0.02, 0.055); fs.lineTo(0, 0.05); fs.lineTo(0, 0);
    const fin = new THREE.ExtrudeGeometry(fs, { depth: 0.035, bevelEnabled: false, curveSegments: 3 });
    fin.translate(0, 0, -0.0175); fin.rotateY(-Math.PI / 2);
    const uFin = B.uRR + 0.02;
    const fm = this.kitMesh(fin, 'shark', 'solid', parent);
    fm.position.set(0, this.roofY(uFin) - 0.004, this.zOf(uFin) - 0.02);
    void hwm;
    return rings;
  }

  // ------------------------------------------------------------ details
  _buildDetails() {
    const B = this.B, hwm = B.width / 2;
    const fwd = new THREE.Vector3(0, 0, 1), back = new THREE.Vector3(0, 0, -1), up = new THREE.Vector3(0, 1, 0);
    const race = B.spoiler === 'wing' || B.spoiler === 'bigwing';
    // front grille + intakes
    const gw = B.noseP > 5 ? 0.62 : 0.42;
    this.kitPatch((a, b) => this.frontPoint(lerp(-gw, gw, a) * hwm, lerp(0.1, B.noseP > 5 ? 0.62 : 0.4, b)), 16, 4, 'grille', fwd, 0.005);
    if (B.noseP <= 5) {
      for (const sd of [-1, 1]) this.kitPatch((a, b) => this.frontPoint(sd * lerp(0.52, 0.8, a) * hwm, lerp(0.12, 0.36 + a * 0.08, b)), 6, 3, 'grille', fwd, 0.005);
    }
    // badge
    const bp = this.frontPoint(0, B.noseP > 5 ? 0.75 : 0.62);
    const badge = this.kitMesh(new THREE.CircleGeometry(0.045, 16), kitBadge(this.spec.badge), 'fit');
    badge.position.copy(bp).add(new THREE.Vector3(0, 0, 0.012));
    badge.rotation.x = -0.35;
    // splitter lip
    const sp = [];
    for (let i = 0; i <= 14; i++) { const x = lerp(-0.72, 0.72, i / 14) * hwm; sp.push(this.frontPoint(x, 0.02)); }
    const shape = new THREE.Shape();
    shape.moveTo(sp[0].x, sp[0].z + 0.06);
    for (const p of sp) shape.lineTo(p.x, p.z + 0.06);
    for (let i = sp.length - 1; i >= 0; i--) shape.lineTo(sp[i].x, sp[i].z - 0.12);
    const splitG = normUV(new THREE.ExtrudeGeometry(shape, { depth: 0.022, bevelEnabled: false }));
    splitG.rotateX(Math.PI / 2);
    const splitter = this.kitMesh(splitG, race ? 'carbon' : 'diffuser', 'fit');
    splitter.position.y = this.bottom(0.98) + 0.012;
    // side skirts
    for (const sd of [-1, 1]) {
      this.kitPatch((a, b) => this.sidePoint(lerp(this.zR + this.archR + 0.04, this.zF - this.archR - 0.04, a), lerp(0.0, 0.16, b), sd), 14, 2, race ? 'carbon' : 'diffuser', new THREE.Vector3(sd, -0.2, 0), 0.006);
    }
    // rear diffuser + strakes
    this.kitPatch((a, b) => this.rearPoint(lerp(-0.8, 0.8, a) * hwm, lerp(0.02, 0.32, b)), 14, 3, race ? 'carbon' : 'diffuser', back, 0.005);
    const fins = [];
    for (let k = -3; k <= 3; k++) {
      const p = this.rearPoint(k * 0.11 * hwm * 1.5, 0.05);
      const f = new THREE.BoxGeometry(0.012, 0.13, 0.42);
      f.translate(p.x, this.bottom(0.02) + 0.04, p.z + 0.17);
      fins.push(clean(f));
    }
    this.kitMesh(mergeGeometries(fins), race ? 'carbon' : 'diffuser', 'solid');
    fins.forEach((f) => f.dispose());
    // rear plate (deterministic per model)
    let hsh = 0; for (const ch of this.spec.id) hsh = (hsh * 31 + ch.charCodeAt(0)) >>> 0;
    this.kitPatch((a, b) => this.rearPoint(lerp(0.26, -0.26, a), lerp(0.4, 0.54, b)), 4, 1, kitPlate(`${this.spec.badge}-${100 + (hsh % 899)}`), back, 0.006);
    // door handles (the recess is in the body detail map)
    for (const d of this.features.doors) for (const sd of [-1, 1]) {
      const hp = this.sidePoint(d.handleZ, 0.86, sd);
      const handle = this.paintMesh(new RoundedBoxGeometry(0.018, 0.026, 0.15, 1, 0.008));
      handle.position.copy(hp).add(new THREE.Vector3(sd * 0.006, 0, 0));
    }
    // side intakes
    if (B.sideIntake) {
      for (const sd of [-1, 1]) {
        this.kitPatch((a, b) => this.sidePoint(lerp(this.zR + this.archR + 0.1, this.zR + this.archR + 0.62 - b * 0.18, a), lerp(0.3, 0.7, b), sd), 6, 4, 'vent', new THREE.Vector3(sd, 0, 0), 0.004);
      }
    }
    // hood vents
    if (B.hoodVents) {
      const z0 = this.zOf(B.uWB) + 0.28;
      for (const sd of [-1, 1]) this.kitPatch((a, b) => this.topPoint(sd * lerp(0.22, 0.46, a) * hwm, lerp(z0, z0 + 0.42, b)), 5, 5, 'vent', up, 0.004);
    }
    if (B.hoodScoop) {
      const z = this.zOf(B.uWB) + 0.55;
      const tp = this.topPoint(0, z);
      const scoop = this.paintMesh(new RoundedBoxGeometry(0.62, 0.12, 0.85, 2, 0.05));
      scoop.position.set(0, tp.y + 0.02, z);
      scoop.rotation.x = 0.06;
      const mouth = this.kitMesh(new THREE.PlaneGeometry(0.5, 0.07), 'grille', 'fit');
      mouth.position.set(0, tp.y + 0.05, z + 0.428);
      // twin racing stripes
      for (const sx of [-1, 1]) {
        this.kitPatch((a, b) => this.topPoint(sx * lerp(0.07, 0.2, a) * hwm, lerp(this.zOf(0.985), this.zOf(B.uWB) + 0.02, b)), 2, 20, 'white', up, 0.003);
      }
    }
    this._buildMirrors(this.body, false);
  }

  // aero mirror: cup-shaped housing (open to the rear) with a separate glass
  _buildMirrors(parent, low) {
    const B = this.B;
    for (const sd of [-1, 1]) {
      const z = this.zOf(B.uWB) - 0.16;
      const p = this.sidePoint(z, 0.97, sd);
      const g = new THREE.Group();
      g.position.copy(p);
      parent.add(g);
      const stalk = new THREE.BoxGeometry(0.09, 0.022, 0.05);
      const sm = this.kitMesh(stalk, 'gloss', 'solid', g);
      sm.position.set(sd * 0.04, 0.03, 0.01); sm.rotation.z = sd * 0.35;
      const hg = new THREE.SphereGeometry(1, low ? 6 : 12, low ? 3 : 6, 0, Math.PI * 2, 0, Math.PI / 2);
      hg.rotateX(Math.PI / 2); // dome faces +Z (forward), open face −Z
      hg.scale(0.088, 0.045, 0.07);
      const housing = this.paintMesh(hg, g);
      housing.position.set(sd * 0.13, 0.065, -0.01);
      housing.rotation.set(0.0, sd * 0.1, sd * -0.05);
      if (!low) {
        const mg = new THREE.CircleGeometry(1, 14);
        mg.scale(0.082, 0.04, 1); mg.rotateY(Math.PI);
        const glass = this.kitMesh(mg, 'mirror', 'solid', g);
        glass.position.set(sd * 0.13, 0.065, -0.006);
        glass.rotation.set(0, sd * 0.1, sd * -0.05);
      }
    }
  }

  // ------------------------------------------------------------ lights
  _lampMaterial() {
    if (this.lampMat) return this.lampMat;
    const A = lampAtlas();
    const m = new THREE.MeshStandardMaterial({ map: A.map, emissiveMap: A.emissive, emissive: 0xffffff, normalMap: A.normal, roughness: 0.22, metalness: 0.15 });
    this.lampU = U({
      uZone: [new THREE.Vector3(1, 1, 1), new THREE.Vector3(1, 0.06, 0.03), new THREE.Vector3(1, 0.06, 0.03), new THREE.Vector3(), new THREE.Vector3(1, 0.45, 0.04), new THREE.Vector3()],
      uInd: new THREE.Vector2(0, 0),
    });
    const L = this.lampU;
    // per-vertex lamp zone: 0 head, 1 tail, 2 brake, 3 reverse, 4 indicator (left/right by side), 5 off
    slots(m, {
      emissive: () => {
        const zi = int(tclamp(attribute('lampZone', 'float').add(0.5), 0, 5));
        const ind = select(positionGeometry.x.greaterThan(0), L.uInd.x, L.uInd.y);
        const zc = select(zi.equal(4), L.uZone.element(4).mul(ind), L.uZone.element(zi));
        return materialEmissive.mul(zc);
      },
    });
    this.mats.push(m);
    this.lampMat = m;
    return m;
  }

  // head/tail clusters: patch functions shared by every LOD (n = density)
  _headFn(sd) {
    const B = this.B, hwm = B.width / 2, muscle = B.noseP > 5;
    const x0 = muscle ? 0.5 : 0.42, x1 = 0.86, y0 = muscle ? 0.66 : 0.58, y1 = muscle ? 0.86 : 0.8, slant = muscle ? 0 : 0.07;
    return (a, b) => this.frontPoint(sd * (lerp(x0, x1, a) + b * slant) * hwm, lerp(y0, y1 - a * (muscle ? 0 : 0.06), b));
  }
  _tailFn(sd) {
    const B = this.B, hwm = B.width / 2, muscle = B.noseP > 5;
    const tx0 = muscle ? 0.38 : 0.36, tx1 = 0.92;
    return (a, b) => this.rearPoint(sd * lerp(tx0, tx1, a) * hwm, lerp(0.7, 0.88 + a * 0.03, b));
  }

  _lampSet(parent, lod) {
    const B = this.B, hwm = B.width / 2;
    const fwd = new THREE.Vector3(0, 0, 1), back = new THREE.Vector3(0, 0, -1);
    const k = lod ? 0.4 : 1, n = (v) => Math.max(1, Math.round(v * k));
    this._lampMaterial();
    for (const sd of [-1, 1]) {
      const fn = this._headFn(sd);
      this.lampPatch(fn, n(12), n(4), 'headHousing', LAMP.head, fwd, 0.004, parent);
      this.lampPatch((a, b) => fn(lerp(0.04, 0.98, a), lerp(0.82, 0.95, b)), n(14), 1, 'drl', LAMP.head, fwd, 0.009, parent);
      this.lampPatch((a, b) => fn(lerp(0.88, 0.99, a), lerp(0.18, 0.7, b)), 2, 1, 'indicator', LAMP.ind, fwd, 0.008, parent);
      if (!lod) this.patch(fn, 12, 4, this.S.lens, fwd, 0.03, parent);
      const tfn = this._tailFn(sd);
      this.kitPatch(tfn, n(12), n(3), 'gloss', back, 0.004, parent);
      this.lampPatch((a, b) => tfn(lerp(0.05, 0.97, a), lerp(0.62, 0.86, b)), n(14), 1, 'tail', LAMP.tail, back, 0.009, parent);
      this.lampPatch((a, b) => tfn(lerp(0.65, 0.95, a), lerp(0.18, 0.4, b)), n(6), 1, 'tail', LAMP.tail, back, 0.009, parent);
      this.lampPatch((a, b) => tfn(lerp(0.08, 0.3, a), lerp(0.2, 0.45, b)), 2, 1, 'reverse', LAMP.rev, back, 0.009, parent);
      this.lampPatch((a, b) => tfn(lerp(0.34, 0.6, a), lerp(0.2, 0.42, b)), 2, 1, 'indicator', LAMP.ind, back, 0.009, parent);
    }
    this.lampPatch((a, b) => this.rearPoint(lerp(-0.37, 0.37, a) * hwm, lerp(0.83, 0.86, b)), n(14), 1, 'tailBar', LAMP.tail, back, 0.007, parent);
  }

  _buildLights() {
    this._lampSet(this.body, 0);
    // lamp positions for spotlights / glare (two per side, as before)
    const muscle = this.B.noseP > 5;
    this.headPos = [];
    this.tailPos = [];
    for (const sd of [-1, 1]) {
      const fn = this._headFn(sd);
      for (const t of muscle ? [0.3, 0.72] : [0.38, 0.68]) this.headPos.push(fn(t, 0.42).add(new THREE.Vector3(0, 0, 0.02)));
      this.tailPos.push(this._tailFn(sd)(0.6, 0.74).add(new THREE.Vector3(0, 0, -0.02)));
    }
  }

  // ------------------------------------------------------------ interior + driver
  _cabinFrame() {
    const B = this.B;
    const zDash = this.zOf(B.uWB) - 0.3;
    const belt = this.surf(B.uB, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
    const cabW = this.hw(B.uB) * B.cabinWidth * 2;
    const seatZ = (this.zOf(B.uRF) + this.zOf(B.uRR)) / 2 - 0.05;
    const seatY = B.rideHeight + 0.2;
    const dx = cabW * 0.22;
    return { zDash, belt, cabW, seatZ, seatY, dx };
  }

  // floor, rear shelf and door cards closing the cabin opening of the shell
  _cabinShell(parent) {
    const B = this.B;
    const { belt, cabW } = this._cabinFrame();
    const z0 = this.zOf(B.uRB), z1 = this.zOf(B.uWB);
    const tub = this.kitMesh(new THREE.BoxGeometry(cabW * 1.02, 0.4, z1 - z0), 'interior', 'solid', parent);
    tub.position.set(0, belt - 0.32, (z0 + z1) / 2);
    const zr = this.zOf(B.uRR);
    const shelf = this.kitMesh(new THREE.BoxGeometry(cabW * 1.0, 0.04, Math.max(0.05, zr - z0 - 0.1)), 'alcantara', 'solid', parent);
    shelf.position.set(0, belt - 0.06, (z0 + zr - 0.1) / 2);
    for (const sd of [-1, 1]) {
      const card = this.kitMesh(new THREE.BoxGeometry(0.03, 0.3, z1 - z0), 'dash', 'fit', parent);
      card.position.set(sd * (this.hw(B.uB) * B.cabinWidth - 0.035), belt - 0.16, (z0 + z1) / 2);
    }
  }

  _buildInterior(opts) {
    const B = this.B;
    const { zDash, belt, cabW, seatZ, seatY, dx } = this._cabinFrame();
    this._cabinShell(this.body);
    const dash = this.kitMesh(new RoundedBoxGeometry(cabW * 0.92, 0.14, 0.42, 1, 0.04), 'dash', 'fit');
    dash.position.set(0, belt - 0.02, zDash);
    const gauge = this.kitMesh(new THREE.PlaneGeometry(0.24, 0.08), 'gauge', 'fit');
    gauge.position.set(dx, belt + 0.058, zDash - 0.1);
    gauge.rotation.order = 'YXZ'; gauge.rotation.set(-0.6, Math.PI, 0);
    for (const sx of [-1, 1]) {
      const x = sx * cabW * 0.22;
      const back = this.kitMesh(new RoundedBoxGeometry(0.48, 0.66, 0.12, 1, 0.05), 'seat', 'fit');
      back.position.set(x, seatY + 0.36, seatZ - 0.22); back.rotation.x = -0.22;
      const base = this.kitMesh(new RoundedBoxGeometry(0.46, 0.12, 0.48, 1, 0.04), 'seat', 'fit');
      base.position.set(x, seatY + 0.04, seatZ + 0.02);
      const head = this.kitMesh(new RoundedBoxGeometry(0.26, 0.16, 0.1, 1, 0.04), 'seat', 'fit');
      head.position.set(x, seatY + 0.76, seatZ - 0.3); head.rotation.x = -0.22;
    }
    // steering wheel: one mesh in its own (animated) group
    const wheelPos = new THREE.Vector3(dx, belt - 0.02, zDash - 0.32);
    const sw = new THREE.Group();
    sw.position.copy(wheelPos);
    sw.rotation.x = -0.35;
    const steer = new THREE.Group();
    const parts = [];
    const rim = new THREE.TorusGeometry(0.17, 0.018, 6, 28); setRectUV(rim, kitRect('alcantara'), 'solid'); parts.push(clean(rim));
    for (const ang of [-Math.PI / 2, 0, Math.PI]) {
      const sp = new THREE.BoxGeometry(0.16, 0.022, 0.012); sp.translate(0.08, 0, 0); sp.rotateZ(ang);
      setRectUV(sp, kitRect('darkChrome'), 'solid'); parts.push(clean(sp));
    }
    const hub = new THREE.CylinderGeometry(0.05, 0.05, 0.04, 12); hub.rotateX(Math.PI / 2);
    setRectUV(hub, kitRect('darkChrome'), 'solid'); parts.push(clean(hub));
    const swMesh = new THREE.Mesh(mergeGeometries(parts), this.S.kit);
    parts.forEach((p) => p.dispose());
    swMesh.userData.noShadow = true;
    steer.add(swMesh);
    sw.add(steer);
    this.body.add(sw);
    this.steeringWheel = steer;
    this.swGroup = sw;
    this._buildDriver(opts);
  }

  // ~1.3k-tri skinned driver: suit, helmet, visor, gloves. Arms are driven by
  // two-bone IK so the hands follow the steering-wheel rim.
  _buildDriver(opts) {
    const { seatZ, seatY, dx } = this._cabinFrame();
    const B = this.B;
    const helmetColors = ['helmet0', 'helmet1', 'helmet2', 'helmet3', 'helmet4', 'helmet5'];
    const hc = opts.helmet ? ({ '#ff4d1a': 'helmet5', '#ffcc00': 'helmet1', '#e01010': 'helmet2' }[opts.helmet] || 'helmet0') : helmetColors[Math.floor(Math.random() * 6)];
    const bones = [new THREE.Bone()]; // 0 root
    for (let i = 1; i <= 6; i++) { const b = new THREE.Bone(); bones[0].add(b); bones.push(b); } // 1-3 left arm, 4-6 right arm
    const geos = [];
    const add = (g, bone, cell, mode, m) => {
      setRectUV(g, kitRect(cell), mode);
      if (m) g.applyMatrix4(m);
      const c = clean(g);
      const n = c.attributes.position.count;
      c.setAttribute('skinIndex', new THREE.Uint16BufferAttribute(new Uint16Array(n * 4).fill(0).map((_, i) => (i % 4 === 0 ? bone : 0)), 4));
      c.setAttribute('skinWeight', new THREE.Float32BufferAttribute(new Float32Array(n * 4).map((_, i) => (i % 4 === 0 ? 1 : 0)), 4));
      geos.push(c);
    };
    const M = (p, rx = 0, ry = 0, rz = 0) => new THREE.Matrix4().compose(p, new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz)), new THREE.Vector3(1, 1, 1));
    add(new THREE.CapsuleGeometry(0.17, 0.3, 3, 10), 0, 'suit', 'fit', M(new THREE.Vector3(dx, seatY + 0.42, seatZ - 0.1), -0.22));
    const headY = Math.min(B.roofHeight - 0.2, seatY + 0.86);
    const hp = new THREE.Vector3(dx, headY, seatZ - 0.04);
    add(new THREE.SphereGeometry(0.14, 14, 10), 0, hc, 'solid', M(hp));
    add(new THREE.SphereGeometry(0.143, 12, 5, Math.PI / 2 - 0.9, 1.8, 1.1, 0.75), 0, 'visor', 'solid', M(hp));
    add(new THREE.CylinderGeometry(0.06, 0.07, 0.1, 8), 0, 'suit', 'solid', M(new THREE.Vector3(dx, headY - 0.15, seatZ - 0.07)));
    for (const sx of [-1, 1]) { // thighs, forward towards the pedals
      const g = new THREE.CapsuleGeometry(0.075, 0.34, 2, 8);
      add(g, 0, 'suit', 'fit', M(new THREE.Vector3(dx + sx * 0.1, seatY + 0.12, seatZ + 0.22), Math.PI / 2 - 0.15));
    }
    // arms in rest pose (built along +Y from the bone origin, then placed)
    this.armLen = { a: 0.3, b: 0.29 };
    const restBones = [];
    const { a: la, b: lb } = this.armLen;
    for (const [side, bi] of [[1, 1], [-1, 4]]) {
      const sh = new THREE.Vector3(dx + side * 0.17, seatY + 0.6, seatZ - 0.05);
      const dir = new THREE.Vector3(side * 0.05, -0.35, 1).normalize();
      const el = sh.clone().addScaledVector(dir, la);
      const hand = el.clone().addScaledVector(new THREE.Vector3(-side * 0.1, 0.3, 1).normalize(), lb);
      const segs = [[sh, el, 0.046, bi, 'suit'], [el, hand, 0.04, bi + 1, 'suit']];
      for (const [p0, p1, r, b, cell] of segs) {
        const d = p1.clone().sub(p0), len = d.length();
        const g = new THREE.CapsuleGeometry(r, len - 2 * r, 2, 8);
        g.translate(0, len / 2, 0);
        const q = new THREE.Quaternion().setFromUnitVectors(_Y, d.normalize());
        add(g, b, cell, 'fit', new THREE.Matrix4().compose(p0, q, new THREE.Vector3(1, 1, 1)));
        restBones[b] = { p: p0.clone(), q };
      }
      const glove = new THREE.SphereGeometry(0.045, 8, 6); glove.scale(0.9, 1.2, 0.8);
      const qg = restBones[bi + 1].q;
      add(glove, bi + 2, 'glove', 'solid', new THREE.Matrix4().compose(hand, qg, new THREE.Vector3(1, 1, 1)));
      restBones[bi + 2] = { p: hand.clone(), q: qg.clone() };
      restBones[bi].sh = sh;
    }
    const geo = mergeGeometries(geos);
    geos.forEach((g) => g.dispose());
    for (let i = 1; i <= 6; i++) { bones[i].position.copy(restBones[i].p); bones[i].quaternion.copy(restBones[i].q); }
    const mesh = new THREE.SkinnedMesh(geo, this.S.kit);
    mesh.add(bones[0]);
    mesh.userData.noShadow = true;
    mesh.frustumCulled = false;
    const holder = new THREE.Group();
    holder.userData.noDent = true;
    holder.add(mesh);
    this.body.add(holder);
    mesh.updateMatrixWorld(true);
    mesh.bind(new THREE.Skeleton(bones));
    this.driver = { mesh, bones, shoulders: [restBones[1].sh, restBones[4].sh], holder };
  }

  // hands on the rim (at ~10 and 2 o'clock, turning with the wheel)
  _updateDriver(steerAngle) {
    const D = this.driver;
    if (!D || !this.swGroup) return;
    const sw = this.swGroup;
    sw.updateMatrix();
    const { a, b } = this.armLen;
    const ang = clamp(-steerAngle * 9, -1.3, 1.3);
    const s = new THREE.Vector3(), t = new THREE.Vector3(), e = new THREE.Vector3(), pole = new THREE.Vector3();
    for (const [i, side] of [[0, 1], [1, -1]]) {
      const base = side > 0 ? Math.PI * 0.18 : Math.PI * 0.82;
      const th = base + ang;
      t.set(Math.cos(th) * 0.17, Math.sin(th) * 0.17, -0.025).applyMatrix4(sw.matrix);
      s.copy(D.shoulders[i]);
      pole.set(side * 0.9, -0.6, -0.2);
      solveTwoBone(s, t, a, b, pole, e);
      const bi = i === 0 ? 1 : 4;
      const bu = D.bones[bi], bf = D.bones[bi + 1], bh = D.bones[bi + 2];
      bu.position.copy(s); bu.quaternion.setFromUnitVectors(_Y, _v.subVectors(e, s).normalize());
      bf.position.copy(e); bf.quaternion.setFromUnitVectors(_Y, _v.subVectors(t, e).normalize());
      bh.position.copy(t); bh.quaternion.copy(bf.quaternion);
    }
  }

  // ------------------------------------------------------------ aero
  _buildSpoiler(parent = this.body, low = false) {
    const B = this.B;
    if (B.spoiler === 'wing' || B.spoiler === 'bigwing') {
      const big = B.spoiler === 'bigwing';
      const c = big ? 0.42 : 0.32, t = 0.13, span = B.width * (big ? 0.94 : 0.86);
      const pts = [];
      const N = low ? 8 : 18;
      for (let i = 0; i <= N; i++) {
        const xx = (1 - Math.cos((i / N) * Math.PI)) / 2;
        const yt = 5 * t * (0.2969 * Math.sqrt(xx) - 0.126 * xx - 0.3516 * xx * xx + 0.2843 * xx ** 3 - 0.1015 * xx ** 4);
        const camber = -0.06 * Math.sin(xx * Math.PI);
        pts.push([xx, camber + yt, camber - yt]);
      }
      const shape = new THREE.Shape();
      shape.moveTo(0, 0);
      for (const p of pts) shape.lineTo(p[0] * c, p[1] * c);
      for (let i = pts.length - 1; i >= 0; i--) shape.lineTo(pts[i][0] * c, pts[i][2] * c);
      const g = normUV(new THREE.ExtrudeGeometry(shape, { depth: span, bevelEnabled: false, curveSegments: 4 }));
      g.rotateY(Math.PI / 2);
      g.translate(-span / 2, 0, 0);
      const zW = this.zOf(0.035) + c * 0.6;
      const deck = this.topPoint(0, zW).y;
      const h = deck + B.wingHeight;
      const blade = this.kitMesh(g, 'carbon', 'fit', parent);
      blade.rotation.x = 0.12;
      blade.position.set(0, h, zW);
      const ep = new THREE.Shape();
      ep.moveTo(-0.04, -0.07); ep.lineTo(c + 0.06, -0.04); ep.lineTo(c + 0.08, 0.1); ep.lineTo(0.02, 0.07); ep.lineTo(-0.04, -0.07);
      for (const sd of [-1, 1]) {
        const epg = normUV(new THREE.ExtrudeGeometry(ep, { depth: 0.012, bevelEnabled: false }));
        epg.rotateY(Math.PI / 2);
        const plate = this.kitMesh(epg, 'carbon', 'fit', parent);
        plate.position.set(sd * span / 2 + (sd > 0 ? 0 : -0.012), h, zW);
        const ux = sd * span * 0.28;
        const base = this.topPoint(ux, zW - c * 0.4);
        const upH = h - base.y + 0.02;
        const upr = this.kitMesh(new THREE.BoxGeometry(0.018, upH, 0.13), 'gloss', 'solid', parent);
        upr.position.set(ux, base.y + upH / 2 - 0.01, zW - c * 0.35);
        upr.rotation.x = -0.12;
      }
    } else if (B.spoiler === 'ducktail') {
      const shape = new THREE.Shape();
      shape.moveTo(0, 0); shape.lineTo(-0.18, 0.0); shape.lineTo(-0.2, 0.07); shape.lineTo(0, 0.015);
      const g = new THREE.ExtrudeGeometry(shape, { depth: B.width * 0.82, bevelEnabled: !low, bevelSize: 0.01, bevelThickness: 0.01, bevelSegments: 1 });
      g.rotateY(Math.PI / 2); g.translate(-B.width * 0.41, 0, 0);
      const m = this.paintMesh(g, parent);
      const z = this.zOf(0.06);
      m.position.set(0, this.topPoint(0, z).y - 0.01, z);
      m.rotation.y = Math.PI;
    } else if (B.spoiler === 'roof') {
      const z = this.zOf(B.uRR) - 0.02;
      const g = low ? new THREE.BoxGeometry(this.hw(B.uRR) * B.roofWidth * 2 + 0.06, 0.03, 0.26) : new RoundedBoxGeometry(this.hw(B.uRR) * B.roofWidth * 2 + 0.06, 0.03, 0.26, 1, 0.012);
      const m = this.paintMesh(g, parent);
      m.position.set(0, this.roofY(B.uRR) + 0.005, z - 0.08);
      m.rotation.x = 0.18;
    }
  }

  // ------------------------------------------------------------ exhaust
  // all tips in one mesh (vertex colours: steel shell, sooty bore) inside a
  // group that shakes with rpm; heat-blued by iridescence after a rev
  _buildExhausts() {
    const B = this.B, hwm = B.width / 2;
    const n = B.exhaust || 2;
    const xs = n === 1 ? [0.55] : n === 2 ? [-0.18, 0.18] : [-0.62, -0.5, 0.5, 0.62];
    this.exhaustPoints = [];
    const r = n === 4 ? 0.045 : 0.058;
    const geos = [];
    const grp = new THREE.Group();
    const tipZ = [];
    for (const xf of xs) {
      const x = xf * hwm;
      const p = this.rearPoint(x, 0.2);
      const y = this.bottom(0.02) + 0.09, z = p.z + 0.02;
      const tube = new THREE.CylinderGeometry(r, r * 0.95, 0.16, 14, 1, true);
      tube.rotateX(Math.PI / 2); tube.translate(x, y, z);
      const inner = new THREE.CylinderGeometry(r * 0.9, r * 0.9, 0.1, 14, 1, true);
      flipWinding(inner); inner.rotateX(Math.PI / 2); inner.translate(x, y, z - 0.03);
      const bore = new THREE.CircleGeometry(r * 0.9, 14); bore.rotateY(Math.PI); bore.translate(x, y, z + 0.02);
      for (const [g, c] of [[tube, 1], [inner, 0.12], [bore, 0.02]]) {
        const cg = clean(g);
        cg.setAttribute('color', new THREE.Float32BufferAttribute(new Float32Array(cg.attributes.position.count * 3).fill(c), 3));
        geos.push(cg);
      }
      this.exhaustPoints.push(new THREE.Vector3(x, y, z - 0.09));
      tipZ.push([x, y, z - 0.08]);
    }
    this.tipMat = new THREE.MeshPhysicalMaterial({ vertexColors: true, color: 0xd8dadc, metalness: 1, roughness: 0.14, iridescence: 0.0001, iridescenceIOR: 1.9, iridescenceThicknessRange: [220, 520] });
    this.mats.push(this.tipMat);
    PROBE_MATS.add(this.tipMat);
    const mesh = new THREE.Mesh(mergeGeometries(geos), this.tipMat);
    geos.forEach((g) => g.dispose());
    mesh.userData.noShadow = true;
    grp.add(mesh);
    this.body.add(grp);
    this.animated.push(grp);
    this.exhaust = grp;
    // heat haze: soft shimmering cards behind the tips
    const hz = [];
    for (const [x, y, z] of tipZ) {
      const q = new THREE.PlaneGeometry(0.3, 0.42); q.translate(0, 0.16, 0); q.translate(x, y, z - 0.15);
      hz.push(q);
    }
    this.hazeMat = new THREE.MeshBasicMaterial({ map: hazeTexture(), transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
    this.mats.push(this.hazeMat);
    this.haze = new THREE.Mesh(mergeGeometries(hz), this.hazeMat);
    hz.forEach((g) => g.dispose());
    this.haze.visible = false;
    this.haze.userData.noShadow = true;
    this.haze.renderOrder = 3;
    grp.add(this.haze);
  }

  // ------------------------------------------------------------ wheels
  _buildWheels() {
    const B = this.B;
    this.wheels = [];
    this.tireMat = this._tyreMaterial();
    this.rimMat.map = rimTexture(this.spec.badge || '');
    this.rimMat.needsUpdate = true;
    const face = wheelFaceTexture(B.spokes, B.rimRatio);
    this.faceMat = new THREE.MeshStandardMaterial({ map: face, color: this.rimMat.color, metalness: 0.85, roughness: 0.3, alphaTest: 0.5 });
    this.blurMat = new THREE.MeshStandardMaterial({ map: face, color: this.rimMat.color, metalness: 0.7, roughness: 0.35, transparent: true, opacity: 0, depthWrite: false });
    this.mats.push(this.faceMat, this.blurMat);
    const defs = [
      { x: B.track / 2, z: this.zF, front: true, side: 1, tw: B.tireWidthF },
      { x: -B.track / 2, z: this.zF, front: true, side: -1, tw: B.tireWidthF },
      { x: B.track / 2, z: this.zR, front: false, side: 1, tw: B.tireWidthR },
      { x: -B.track / 2, z: this.zR, front: false, side: -1, tw: B.tireWidthR },
    ];
    for (const d of defs) {
      const G = wheelGeometry(B, d.tw, B.spokes, d.front);
      const group = new THREE.Group();
      group.position.set(d.x, B.wheelRadius, d.z);
      const steer = new THREE.Group();
      group.add(steer);
      const spin = new THREE.Group();
      steer.add(spin);
      // LOD0 corner (spin.children[0] stays the full assembly)
      const inner = new THREE.Group();
      const tyre = new THREE.Mesh(G.tyre, this.tireMat);
      tyre.castShadow = true; tyre.receiveShadow = true;
      tyre.userData.part = 'tyre';
      const rim = new THREE.Mesh(G.rim, this.rimMat); rim.userData.part = 'rim'; rim.userData.noShadow = true;
      const disc = new THREE.Mesh(G.disc, this.discGlow); disc.userData.part = 'disc'; disc.userData.noShadow = true;
      inner.add(tyre, rim, disc);
      if (d.side < 0) inner.rotation.y = Math.PI;
      spin.add(inner);
      // LOD1 / LOD2 corners
      const inner1 = new THREE.Group();
      inner1.add(new THREE.Mesh(G.tyre1, this.tireMat), new THREE.Mesh(G.face1, this.faceMat));
      inner1.children[0].castShadow = true;
      if (d.side < 0) inner1.rotation.y = Math.PI;
      inner1.visible = false;
      spin.add(inner1);
      const inner2 = new THREE.Group();
      inner2.add(new THREE.Mesh(G.card, this.faceMat));
      if (d.side < 0) inner2.rotation.y = Math.PI;
      inner2.visible = false;
      spin.add(inner2);
      // caliper + knuckle steer with the wheel; arm and tie-rod stubs do not
      // (built for the +X side, mirrored for -X)
      const holder = new THREE.Group();
      const cm = new THREE.Mesh(G.corner, this.caliperMat);
      cm.userData.part = 'corner'; cm.userData.noShadow = true;
      holder.add(cm);
      if (d.side < 0) holder.scale.x = -1;
      steer.add(holder);
      const stub = new THREE.Mesh(G.stub, this.caliperMat);
      stub.userData.part = 'stub'; stub.userData.noShadow = true;
      if (d.side < 0) stub.scale.x = -1;
      group.add(stub);
      this.root.add(group);
      for (const o of [inner, inner1, inner2, holder, stub]) o.traverse((m) => { if (m.isMesh) m.geometry.userData.cached = true; });
      const kp = G.kingpin;
      const w = {
        group, steer, spin, front: d.front, side: d.side, baseY: B.wheelRadius, x: d.x, z: d.z, lods: [inner, inner1, inner2], caliper: holder, stub, tw: d.tw, G,
        kpLo: new THREE.Vector3(kp.lo.x * d.side, kp.lo.y, kp.lo.z), kpAxis: new THREE.Vector3(kp.axis.x * d.side, kp.axis.y, kp.axis.z),
        camber0: d.front ? 0.026 : 0.017,
      };
      this.wheels.push(w);
      this.steerCorner(w, 0, 0);
    }
    // speed-blur discs for all four wheels: one instanced card
    const G0 = this.wheels[0].G;
    this.blur = new THREE.InstancedMesh(G0.blur, this.blurMat, 4);
    this.blur.userData.noShadow = true;
    this.blur.userData.noDent = true;
    this.blur.frustumCulled = false;
    this.blur.visible = false;
    this.blur.renderOrder = 2;
    this.root.add(this.blur);
    this.prevRot = [0, 0, 0, 0];
    this.wheelOmega = 0;
  }

  // steer a corner around its kingpin (9° KPI, 6° caster through the lower
  // ball joint) with static camber plus camber gain under compression
  steerCorner(w, angle, travel = 0) {
    const camber = w.side * (w.camber0 + clamp(travel, -0.08, 0.08) * 0.6);
    _q.setFromAxisAngle(w.kpAxis, angle);
    _q2.setFromAxisAngle(_Z, camber);
    _q.premultiply(_q2);
    w.steer.quaternion.copy(_q);
    w.steer.position.copy(w.kpLo).applyQuaternion(_q).negate().add(w.kpLo);
  }

  // lock-up: a shiny flat spot where the tyre currently touches the road
  flatSpot(i, amount = 1) {
    const w = this.wheels[i];
    const t = w?.lods[0].children[0];
    if (!t || !this.tyreU) return;
    t.updateWorldMatrix(true, false);
    const up = _v.set(0, 1, 0);
    if (this.root.parent) up.applyQuaternion(this.root.getWorldQuaternion(_q2));
    const dl = up.negate().transformDirection(_m4.copy(t.matrixWorld).invert());
    const comp = ['x', 'y', 'z', 'w'][i];
    this.tyreU.uFlatA.value[comp] = Math.atan2(dl.z, dl.y);
    this.tyreU.uFlatK.value[comp] = clamp(amount, 0, 1);
  }
  setTyrePressure(p) { if (this.tyreU) this.tyreU.uPress.value = p; }

  // kept for subclasses / exhibits that call it directly
  _wheelAssembly(tw) {
    const G = wheelGeometry(this.B, tw, this.B.spokes);
    const g = new THREE.Group();
    g.add(new THREE.Mesh(G.tyre, this.tireMat || this._tyreMaterial()), new THREE.Mesh(G.rim, this.rimMat), new THREE.Mesh(G.disc, this.discGlow));
    return g;
  }
  _caliper(tw, front, side) {
    const G = wheelGeometry(this.B, tw, this.B.spokes, front);
    const holder = new THREE.Group();
    holder.add(new THREE.Mesh(G.corner, this.caliperMat));
    if (side < 0) holder.scale.x = -1;
    return holder;
  }

  _buildShadow(opts) {
    const B = this.B;
    const g = new THREE.PlaneGeometry(B.width * 1.25, B.length * 1.12);
    g.rotateX(-Math.PI / 2);
    this.shadow = new THREE.Mesh(g, this.S.shadow);
    this.shadow.position.y = 0.03;
    this.shadow.userData.noShadow = true;
    this.shadow.renderOrder = 1;
    this.root.add(this.shadow);
    if (opts.underglow) this.setUnderglow(opts.underglow);
  }

  // ------------------------------------------------------------ LODs
  _buildLods() {
    const B = this.B;
    // everything built so far is LOD0
    const lod0 = (this.lod0 = new THREE.Group());
    for (const c of [...this.body.children]) lod0.add(c);
    this.body.add(lod0);
    // ---- LOD1 (≤10k): coarse hull + greenhouse, lamps as texture, silhouette cabin
    const lod1 = (this.lod1 = new THREE.Group());
    const sh1 = new THREE.Mesh(this._shellGeometry(36, 1), this.paint);
    sh1.userData.dentable = true;
    lod1.add(sh1);
    this._buildGreenhouse(lod1, 0.45);
    this._archDetails(lod1, 1);
    this._lampSet(lod1, 1);
    this.kitPatch((a, b) => this.frontPoint(lerp(-0.42, 0.42, a) * B.width / 2, lerp(0.1, B.noseP > 5 ? 0.62 : 0.4, b)), 4, 1, 'grille', new THREE.Vector3(0, 0, 1), 0.005, lod1);
    this.kitPatch((a, b) => this.rearPoint(lerp(-0.8, 0.8, a) * B.width / 2, lerp(0.02, 0.32, b)), 4, 1, 'diffuser', new THREE.Vector3(0, 0, -1), 0.005, lod1);
    this._buildMirrors(lod1, true);
    this._buildSpoiler(lod1, true);
    {
      const { belt, cabW, seatZ, seatY, dx, zDash } = this._cabinFrame();
      for (const sx of [-1, 1]) {
        const s = this.kitMesh(new THREE.BoxGeometry(0.46, 0.7, 0.14), 'seat', 'solid', lod1);
        s.position.set(sx * cabW * 0.22, seatY + 0.36, seatZ - 0.22); s.rotation.x = -0.22;
      }
      const tor = this.kitMesh(new THREE.CapsuleGeometry(0.17, 0.3, 1, 6), 'suit', 'solid', lod1);
      tor.position.set(dx, seatY + 0.42, seatZ - 0.1);
      const hd = this.kitMesh(new THREE.SphereGeometry(0.14, 8, 6), 'helmet0', 'solid', lod1);
      hd.position.set(dx, Math.min(B.roofHeight - 0.2, seatY + 0.86), seatZ - 0.04);
      const dsh = this.kitMesh(new THREE.BoxGeometry(cabW * 0.9, 0.14, 0.4), 'dash', 'solid', lod1);
      dsh.position.set(0, belt - 0.02, zDash);
      this._cabinShell(lod1);
    }
    for (const p of this.exhaustPoints) {
      const t = this.kitMesh(new THREE.CylinderGeometry(0.05, 0.05, 0.14, 8, 1, true), 'tip', 'solid', lod1);
      t.rotation.x = Math.PI / 2; t.position.set(p.x, p.y, p.z + 0.09);
    }
    mergeStatic(lod1);
    this.body.add(lod1);
    // ---- LOD2 (≤2.5k): hull, glass, lamp quads
    const lod2 = (this.lod2 = new THREE.Group());
    const sh2 = new THREE.Mesh(this._shellGeometry(16, 2, false), this.paint);
    sh2.userData.dentable = true;
    lod2.add(sh2);
    this._buildGreenhouse(lod2, 0.2);
    for (const sd of [-1, 1]) {
      this.lampPatch(this._headFn(sd), 1, 1, 'headHousing', LAMP.head, new THREE.Vector3(0, 0, 1), 0.006, lod2);
      this.lampPatch(this._tailFn(sd), 1, 1, 'tail', LAMP.tail, new THREE.Vector3(0, 0, -1), 0.006, lod2);
    }
    mergeStatic(lod2);
    this.body.add(lod2);
    // ---- shadow proxy: the LOD1 hull casts the car's shadow at every level
    const shGeos = [];
    lod1.traverse((o) => {
      if (!o.isMesh || (o.material !== this.paint && o.material !== this.S.glassFrit)) return;
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', o.geometry.attributes.position.clone());
      if (o.geometry.index) g.setIndex(o.geometry.index.clone());
      shGeos.push(g.index ? g.toNonIndexed() : g);
    });
    const proxy = new THREE.Mesh(mergeGeometries(shGeos), this.S.shadowProxy);
    shGeos.forEach((g) => g.dispose());
    proxy.layers.set(SHADOW_LAYER);
    proxy.castShadow = true; proxy.receiveShadow = false;
    proxy.userData.noShadow = true;
    proxy.userData.isProxy = true;
    this.shadowProxy = proxy;
    this.body.add(proxy);
    // shadow flags: the proxy and the tyres cast, everything receives
    for (const lod of [lod0, lod1, lod2]) lod.traverse((o) => { if (o.isMesh) { o.castShadow = false; o.receiveShadow = !o.userData.noShadow; o.userData.noCast = true; } });
    for (const w of this.wheels) for (const l of w.lods) l.traverse((o) => { if (o.isMesh) { o.castShadow = o.material === this.tireMat; o.userData.noCast = !o.castShadow; } });
    this._night();
    this.setLod(0);
  }

  // night extras: lamp glare billboards (one draw) and a headlight ground pool
  _night() {
    const pos = [], corner = [], dir = [], kind = [], quv = [];
    const quad = (p, d, k, s) => {
      for (const [cx, cy] of [[-1, -1], [1, -1], [1, 1], [-1, -1], [1, 1], [-1, 1]]) {
        pos.push(p.x, p.y, p.z); corner.push(cx * s, cy * s); dir.push(d.x, d.y, d.z); kind.push(k); quv.push(cx * 0.5 + 0.5, cy * 0.5 + 0.5);
      }
    };
    const f = new THREE.Vector3(0, 0, 1), b = new THREE.Vector3(0, 0, -1);
    this.headPos.forEach((p, i) => { if (i % 2 === 0) quad(p, f, 0, 0.2); });
    this.tailPos.forEach((p) => quad(p, b, 1, 0.14));
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('corner', new THREE.Float32BufferAttribute(corner, 2));
    g.setAttribute('dir', new THREE.Float32BufferAttribute(dir, 3));
    g.setAttribute('kind', new THREE.Float32BufferAttribute(kind, 1));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(quv, 2));
    // camera-facing glare quads at every lamp, brighter when the lamp faces the camera (TSL)
    const gm = new NodeMaterial();
    gm.name = 'carGlare';
    this.glareU = U({ uHead: 0, uTail: 0 });
    const G = this.glareU;
    const gCorner = attribute('corner', 'vec2'), gDir = attribute('dir', 'vec3'), gKind = attribute('kind', 'float');
    const vI = varyingProperty('float', 'vGlareI');
    gm.vertexNode = Fn(() => {
      const mv = modelViewMatrix.mul(vec4(positionGeometry, 1)).toVar();
      const d = transformNormalToView(gDir);
      const facing = tclamp(dot(d, normalize(mv.xyz.negate())), 0, 1);
      const dist = length(mv.xyz);
      mv.xy.addAssign(gCorner.mul(facing.mul(0.5).add(0.5)).mul(dist.mul(0.015).add(1)));
      mv.xyz.addAssign(normalize(mv.xyz.negate()).mul(0.3));
      vI.assign(select(gKind.lessThan(0.5), G.uHead, G.uTail).mul(facing.pow(1.6)));
      return cameraProjectionMatrix.mul(mv);
    })();
    const glareTex = glareTexture();
    gm.fragmentNode = Fn(() => {
      const c = select(gKind.lessThan(0.5), vec3(1, 0.96, 0.9), vec3(1, 0.08, 0.04));
      return vec4(c.mul(texture(glareTex, uv()).a).mul(vI), 0);
    })();
    gm.transparent = true; gm.depthWrite = false;
    gm.blending = THREE.CustomBlending; gm.blendSrc = THREE.OneFactor; gm.blendDst = THREE.OneFactor;
    gm.blendSrcAlpha = THREE.ZeroFactor; gm.blendDstAlpha = THREE.OneFactor;
    // keep the old uniforms API (glareMat.uniforms.uHead.value)
    gm.uniforms = G;
    this.glareMat = fxOut(gm);
    this.mats.push(this.glareMat);
    this.glare = new THREE.Mesh(g, this.glareMat);
    this.glare.frustumCulled = false;
    this.glare.visible = false;
    this.glare.renderOrder = 4;
    this.glare.userData.noShadow = true;
    this.glare.userData.noDent = true;
    this.body.add(this.glare);
    // ground pool decal (cheaper than spotlights for distant cars)
    const pg = new THREE.PlaneGeometry(this.B.width * 2.1, 9);
    pg.rotateX(-Math.PI / 2);
    pg.translate(0, 0.04, this.L / 2 + 4.6);
    this.poolMat = new THREE.MeshBasicMaterial({ map: poolTexture(), color: 0xfff4e0, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -8 });
    this.mats.push(this.poolMat);
    this.pool = new THREE.Mesh(pg, this.poolMat);
    this.pool.visible = false;
    this.pool.renderOrder = 2;
    this.pool.userData.noShadow = true;
    this.root.add(this.pool);
  }

  // show one level (−1 = automatic by camera distance)
  setLod(level) {
    if (!this.lod0) return;
    level = clamp(level | 0, 0, 2);
    this.lodLevel = level;
    if (this.lodApplied === level) return;
    this.lodApplied = level;
    this.lod0.visible = level === 0;
    this.lod1.visible = level === 1;
    this.lod2.visible = level === 2;
    if (this.shadowProxy) this.shadowProxy.visible = level < 2; // distant cars keep only the blob
    for (const w of this.wheels) {
      w.lods.forEach((l, i) => { l.visible = i === level; });
      w.caliper.visible = level === 0;
      if (w.stub) w.stub.visible = level === 0;
    }
  }
  setLodMode(mode) { this.lodForce = mode === 'auto' || mode < 0 ? -1 : +mode; if (this.lodForce >= 0) this.setLod(this.lodForce); }

  _autoLod() {
    if (!this.lod0) return;
    if (this.lodForce >= 0) { this.setLod(this.lodForce); return; }
    const cam = CAR_LOD.camera;
    if (!cam) return;
    const e = this.root.matrixWorld.elements, c = cam.matrixWorld.elements;
    let d = Math.hypot(e[12] - c[12], e[13] - c[13], e[14] - c[14]);
    if (cam.isPerspectiveCamera) d *= Math.tan((cam.fov * Math.PI) / 360) / Math.tan(Math.PI / 6) / (cam.zoom || 1);
    d /= CAR_LOD.bias;
    let l = this.lodLevel;
    const n = CAR_LOD.near, f = CAR_LOD.far;
    // hysteresis band of ±10 % around each threshold
    if (l === 0 && d > n * 1.1) l = 1;
    if (l === 1 && d < n * 0.9) l = 0;
    if (l >= 1 && d > f * 1.1) l = 2;
    if (l === 2 && d < f * 0.9) l = d < n * 0.9 ? 0 : 1;
    this.setLod(l);
  }

  // ------------------------------------------------------------ public setters
  setUnderglow(color) {
    if (this.glow) { this.root.remove(this.glow); this.glow.material.dispose(); this.glow.geometry.dispose(); this.glow = null; }
    if (!color) return;
    const g = new THREE.PlaneGeometry(this.B.width * 2.2, this.B.length * 1.5);
    g.rotateX(-Math.PI / 2);
    const mat = new THREE.MeshBasicMaterial({
      map: radialSprite('glow', [[0, 'rgba(255,255,255,0.9)'], [0.5, 'rgba(255,255,255,0.35)'], [1, 'rgba(255,255,255,0)']]),
      color, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -7,
    });
    this.glow = new THREE.Mesh(g, mat);
    this.glow.position.y = 0.035;
    this.glow.renderOrder = 2;
    this.root.add(this.glow);
  }

  enableHeadlights(intensity) {
    if (!this.spots) {
      this.spots = [];
      for (const sd of [-1, 1]) {
        const s = new THREE.SpotLight(0xf2f6ff, 0, 90, 0.42, 0.55, 1.4);
        const p = this.headPos[sd < 0 ? 0 : 2] || new THREE.Vector3(sd * 0.6, 0.65, this.L / 2);
        s.position.copy(p);
        s.target.position.set(p.x + sd * 1.5, 0, p.z + 25);
        this.body.add(s, s.target);
        this.spots.push(s);
      }
    }
    this.spotIntensity = intensity;
    for (const s of this.spots) s.intensity = intensity;
    this.headlightsOn = intensity > 0;
  }

  setPaint(color) { this.paint.color.set(color); }
  setRims(color) { this.rimMat.color.set(color); }
  setCaliper(color) { this.caliperMat.color.set(color); }
  setGrime(v) { this.grime = clamp(v, 0, 1); this.paintU.uGrime.value = this.grime; }

  // paint finish: 'metallic' | 'solid' | 'pearl' | 'matte'
  setFinish(name) {
    const p = this.paint;
    this.finish = name;
    const F = {
      metallic: { metalness: 0.55, roughness: 0.32, clearcoat: 1, clearcoatRoughness: 0.025, iridescence: 0, flake: 0.14 },
      solid: { metalness: 0.0, roughness: 0.38, clearcoat: 1, clearcoatRoughness: 0.03, iridescence: 0, flake: 0 },
      pearl: { metalness: 0.3, roughness: 0.3, clearcoat: 1, clearcoatRoughness: 0.02, iridescence: 0.85, flake: 0.12 },
      matte: { metalness: 0.25, roughness: 0.68, clearcoat: 0, clearcoatRoughness: 0.5, iridescence: 0, flake: 0.05 },
    }[name] || {};
    const iri = (F.iridescence || 0) > 0;
    if (iri !== p.iridescence > 0) p.needsUpdate = true;
    p.metalness = F.metalness; p.roughness = F.roughness; p.clearcoat = F.clearcoat; p.clearcoatRoughness = F.clearcoatRoughness;
    p.iridescence = F.iridescence; p.iridescenceIOR = 1.45; p.iridescenceThicknessRange = [320, 680];
    this.paintU.uFlake.value = F.flake;
  }

  // ------------------------------------------------------------ runtime
  // state: { steer, wheelRot[4], susp[4], pitch, roll, heave, brake, reverse, discHeat, lightsOn,
  //          optional: dt, speed, rpm, throttle, indicator (-1 left / 1 right), hazard, health }
  apply(st) {
    const B = this.B;
    const now = performance.now() / 1000;
    const dt = clamp(st.dt ?? (this._last ? now - this._last : 0.016), 0, 0.1);
    this._last = now;
    this.t += dt;
    this._autoLod();
    const lod = this.lodApplied < 0 ? 0 : this.lodApplied;
    // Ackermann steering geometry
    const d = st.steer;
    let l = d, r = d;
    if (Math.abs(d) > 1e-4) {
      const Rt = B.wheelbase / Math.tan(d);
      l = Math.atan(B.wheelbase / (Rt - B.track / 2));
      r = Math.atan(B.wheelbase / (Rt + B.track / 2));
    }
    const W = this.wheels;
    let om = 0;
    for (let i = 0; i < 4; i++) {
      W[i].spin.rotation.x = st.wheelRot[i];
      W[i].group.position.y = W[i].baseY + st.susp[i];
      this.steerCorner(W[i], i === 0 ? l : i === 1 ? r : 0, st.susp[i]);
      if (dt > 0 && this.prevRot) om = Math.max(om, Math.abs(st.wheelRot[i] - this.prevRot[i]) / dt);
      if (this.prevRot) this.prevRot[i] = st.wheelRot[i];
    }
    this.wheelOmega += ((om > 200 ? this.wheelOmega : om) - this.wheelOmega) * clamp(dt * 10, 0, 1);
    this.body.rotation.x = st.pitch;
    this.body.rotation.z = st.roll;
    this.body.position.y = st.heave;
    if (this.steeringWheel) this.steeringWheel.rotation.z = -d * 9;
    if (this.driver && lod === 0) this._updateDriver(d);

    // tyre load (contact patch) and car frame for the tyre shader
    if (this.tyreU) {
      const L4 = this.tyreU.uLoad.value;
      const ld = (i) => clamp(0.007 + Math.max(0, st.susp[i]) * 0.35, 0, 0.026);
      L4.set(ld(0), ld(1), ld(2), ld(3));
      this.tyreU.uCarInv.value.copy(this.root.matrixWorld).invert();
      const e = this.root.matrixWorld.elements;
      this.tyreU.uCarUp.value.set(e[4], e[5], e[6]).normalize();
    }
    // radial speed blur above ~25 rad/s (always on at LOD2)
    if (this.blur) {
      const a = lod === 2 ? 0 : smooth(18, 32, this.wheelOmega);
      this.blurMat.opacity = a * 0.95;
      this.blurMat.color.copy(this.rimMat.color);
      this.blur.visible = a > 0.01;
      if (this.blur.visible) {
        for (let i = 0; i < 4; i++) {
          const w = W[i];
          w.group.updateMatrix(); w.steer.updateMatrix();
          _m4.multiplyMatrices(w.group.matrix, w.steer.matrix);
          _q.setFromAxisAngle(_v.set(1, 0, 0), st.wheelRot[i] * 0.05);
          if (w.side < 0) _q.premultiply(new THREE.Quaternion().setFromAxisAngle(_Y, Math.PI));
          _v2.set(w.side * w.tw * 0.5 * 0.86, 0, 0); // just outboard of the concave spokes and hub
          const M = new THREE.Matrix4().compose(_v2, _q, _v.set(1, 1, 1));
          this.blur.setMatrixAt(i, _m4.clone().multiply(M));
        }
        this.blur.instanceMatrix.needsUpdate = true;
      }
    }
    if (this.faceMat) this.faceMat.color.copy(this.rimMat.color);

    // ---- lights
    const broken = this.lightsBroken || {};
    const led = this.features?.lamps === 'led';
    const tailT = broken.tail ? 0.05 : (st.brake > 0.05 ? 6 + st.brake * 4 : (st.lightsOn ? 1.6 : 0.6));
    const headT = broken.head ? 0.05 : (st.lightsOn ? 4 : 1.5);
    const k = led ? 1 : clamp(dt / 0.05, 0, 1); // halogen ≈150 ms to full
    this.headI = this.headI === undefined ? headT : this.headI + (headT - this.headI) * k;
    this.tailI = this.tailI === undefined ? tailT : this.tailI + (tailT - this.tailI) * (led ? 1 : clamp(dt / 0.03, 0, 1));
    this.tailMat.emissiveIntensity = this.tailI;
    this.revMat.emissiveIntensity = st.reverse && !broken.tail ? 4 : 0;
    this.headMat.emissiveIntensity = this.headI;
    // indicators / hazards
    const ind = st.hazard ? 2 : st.indicator || 0;
    if (ind) this.blinkT = (this.blinkT || 0) + dt; else this.blinkT = 0;
    const blink = ind && this.blinkT % 0.76 < 0.4 ? 4.5 : 0;
    this.indicating = st.hazard ? 0 : ind;
    this.blinkOn = blink > 0;
    if (this.lampU) {
      const Z = this.lampU.uZone.array;
      Z[0].set(1, 0.97, 0.92).multiplyScalar(this.headI);
      Z[1].set(1, 0.06, 0.03).multiplyScalar(this.tailI);
      Z[3].set(1, 1, 1).multiplyScalar(this.revMat.emissiveIntensity);
      Z[4].set(1, 0.42, 0.03);
      const left = ind === 2 || ind === -1, right = ind === 2 || ind === 1;
      this.lampU.uInd.value.set(left ? blink : 0, right ? blink : 0);
    }
    const spotsOn = !broken.head && this.headlightsOn !== false && lod === 0;
    if (this.spots) for (const s of this.spots) s.intensity = spotsOn ? this.spotIntensity || 0 : 0;
    if (this.glare) {
      this.glare.visible = !!st.lightsOn;
      this.glareMat.uniforms.uHead.value = broken.head ? 0 : (this.headI / 4) * 0.55;
      this.glareMat.uniforms.uTail.value = broken.tail ? 0 : Math.min(1, this.tailI / 6) * 0.45;
      const poolOn = st.lightsOn && !broken.head && (lod > 0 || !this.headlightsOn);
      this.pool.visible = !!poolOn;
      this.poolMat.opacity = poolOn ? 0.45 * (this.headI / 4) : 0;
    }
    // ---- brake heat (rises with the physics value, cools over seconds)
    const heat = st.discHeat || 0;
    this.heatVis = Math.max(heat, (this.heatVis || 0) - dt * 0.12);
    if (this.discU) this.discU.uHeat.value = this.heatVis;
    if (this.cornerU) this.cornerU.uClamp.value = clamp(st.brake || 0, 0, 1) * 0.001;

    // ---- engine: idle vibration by cylinder count, exhaust shake, tip heat
    const P = this.spec.physics || {};
    const rpm = st.rpm ?? (P.idle || 800);
    const running = rpm > 100;
    if (running && this.lod0) {
      const cyl = P.cylinders || 4;
      const V = { 4: [0.0009, 0.0011, 27], 5: [0.0008, 0.0009, 25], 6: [0.0006, 0.0007, 22], 8: [0.0007, 0.0032, 10], 10: [0.00035, 0.0004, 30], 12: [0.0002, 0.00018, 36] }[cyl] || [0.0007, 0.0008, 24];
      const idleF = clamp(1.6 - rpm / ((P.idle || 800) * 1.6), 0.2, 1) * ((st.speed ?? 0) > 1 ? 0.3 : 1);
      const ph = this.t * V[2] * Math.PI * 2;
      this.body.position.y += Math.sin(ph) * V[0] * idleF;
      this.body.rotation.z += Math.sin(ph * 0.5 + 1.3) * V[1] * idleF;
    }
    if (this.exhaust) {
      const rf = clamp(rpm / (P.redline || 7000), 0, 1.1);
      const amp = running ? 0.0006 + rf * rf * 0.0018 : 0;
      this.exhaust.position.set(Math.sin(this.t * 71) * amp, Math.sin(this.t * 53 + 1) * amp, 0);
      const hot = running && rf > 0.82 ? 1 : 0;
      this.tipHeat = clamp((this.tipHeat || 0) + (hot ? dt * 0.5 : -dt * 0.02), 0, 1);
      this.hazeHeat = clamp((this.hazeHeat || 0) + (hot ? dt * 1.2 : -dt * 0.25), 0, 1);
      this.tipMat.iridescence = 0.0001 + this.tipHeat * 0.9;
      this.tipMat.color.setRGB(0.85 - this.tipHeat * 0.2, 0.86 - this.tipHeat * 0.25, 0.87 - this.tipHeat * 0.05);
      this.haze.visible = this.hazeHeat > 0.02 && lod === 0;
      this.hazeMat.opacity = this.hazeHeat * 0.35;
      if (this.haze.visible) this.hazeMat.map.offset.y = -this.t * 0.9;
    }
    // ---- wear: scratches with damage, grime from the setter
    this.paintU.uScratch.value = clamp((1 - (st.health ?? 1)) * 1.5, 0, 1);
  }

  dispose() {
    this.root.traverse((o) => {
      if (o.geometry && !o.geometry.userData.cached) o.geometry.dispose();
    });
    for (const m of [this.paint, this.rimMat, this.caliperMat, this.tailMat, this.headMat, this.revMat, this.discGlow, ...this.mats]) { m.dispose(); PROBE_MATS.delete(m); }
    if (this.glow) this.glow.material.dispose();
    this.driver?.mesh.skeleton.dispose();
  }
}
