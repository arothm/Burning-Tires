// City parks (OpenWorld._buildParks and the catalog park block share these builders).
// - a park mask (lawn / paths and plaza / tree AO) rasterised once into a small texture
// - the lawn shader: colour patches, worn gravel paths, darker grass under trees
// - a camera-following field of instanced grass clumps (one draw, faded out by ~25 m) that bends in
//   the same travelling gusts as the trees (shared PROP_TIME and wind uniforms)
// - merged furniture (benches, bins, bollards, notice board, flower beds with low hedges, an iron fence
//   with gates, leaf litter under trees, manholes and drains on the streets): one alpha-tested draw
// - a fountain (basin, rippling water, animated jets, spray mist, lit at night) and pigeons that peck
//   and fly off when someone gets close
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, uniform, attribute, varying, varyingProperty, texture, uv, vec2, vec3, vec4, float, fract, sin, cos, dot, floor, abs, sign, length,
  normalize, mix, smoothstep, step, select, mod, max as tmax, instanceIndex, positionGeometry, positionLocal, positionWorld,
  cameraViewMatrix, cameraProjectionMatrix, modelViewMatrix, materialColor, materialNormal, materialEmissive,
} from 'three/tsl';
import { slots, spriteGeometry, spriteClip, pointCoord, viewDepth, pxToWorld, fxOut } from '../core/nodeMat.js';

const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
// value noise (same hash and fade as the old GLSL)
const pkH = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
const pkN = (p) => {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  return mix(mix(pkH(i), pkH(i.add(vec2(1, 0))), f.x), mix(pkH(i.add(vec2(0, 1))), pkH(i.add(vec2(1, 1))), f.x), f.y);
};
// shared JS uniform objects ({ value }) such as PROP_TIME and the trees' wind, read as nodes
const LIVE = new WeakMap();
const live = (o) => {
  if (o?.isNode) return o;
  let n = LIVE.get(o);
  if (!n) { n = uniform(o.value).onRenderUpdate(() => o.value); LIVE.set(o, n); }
  return n;
};

// ---------------------------------------------------------------- layout of one park (lawn rectangle)
export function parkLayout(L, r) {
  const cx = (L.x0 + L.x1) / 2, cz = (L.z0 + L.z1) / 2, w = L.x1 - L.x0, d = L.z1 - L.z0;
  const pr = Math.max(4.5, Math.min(7, Math.min(w, d) * 0.15));
  const gates = [
    { x: cx + (r() - 0.5) * w * 0.3, z: L.z0, nx: 0, nz: -1 }, { x: cx + (r() - 0.5) * w * 0.3, z: L.z1, nx: 0, nz: 1 },
    { x: L.x0, z: cz + (r() - 0.5) * d * 0.3, nx: -1, nz: 0 }, { x: L.x1, z: cz + (r() - 0.5) * d * 0.3, nx: 1, nz: 0 },
  ];
  const paths = gates.map((g) => {
    const dx = cx - g.x, dz = cz - g.z, len = Math.hypot(dx, dz);
    const ex = cx - (dx / len) * pr, ez = cz - (dz / len) * pr;
    const off = (r() - 0.5) * len * 0.5, mx = (g.x + ex) / 2 - (dz / len) * off, mz = (g.z + ez) / 2 + (dx / len) * off;
    const pts = [];
    for (let k = 0; k <= 12; k++) { const t = k / 12, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t; pts.push([a * g.x + b * mx + c * ex, a * g.z + b * mz + c * ez]); }
    return pts;
  });
  const P = { L, cx, cz, pr, gates, paths, benches: [], bins: [], bollards: [], beds: [], board: null };
  // benches along the paths (facing them) and around the plaza (facing the fountain)
  for (const pts of paths) for (const t of [0.35, 0.68]) {
    const i = Math.floor(t * 12), [x0, z0] = pts[i], [x1, z1] = pts[i + 1], tx = x1 - x0, tz = z1 - z0, l = Math.hypot(tx, tz);
    const s = r() < 0.5 ? 1 : -1, nx = (-tz / l) * s, nz = (tx / l) * s;
    P.benches.push({ x: x0 + nx * 2.0, z: z0 + nz * 2.0, yaw: Math.atan2(-nx, -nz) });
    if (r() < 0.5) P.bins.push({ x: x0 + nx * 2.0 + (tx / l) * 1.3, z: z0 + nz * 2.0 + (tz / l) * 1.3 });
  }
  for (let k = 0; k < 4; k++) { const a = Math.PI / 4 + (k * Math.PI) / 2, rr = pr - 1.0; P.benches.push({ x: cx + Math.cos(a) * rr, z: cz + Math.sin(a) * rr, yaw: Math.atan2(-Math.cos(a), -Math.sin(a)) }); }
  for (const g of gates) for (const s of [-1, 1]) P.bollards.push({ x: g.x + g.nx * 0.6 + (g.nz !== 0 ? s * 1.9 : 0), z: g.z + g.nz * 0.6 + (g.nx !== 0 ? s * 1.9 : 0) });
  const g0 = gates[0]; P.board = { x: g0.x + 3.2, z: g0.z + 1.2, yaw: 0 };
  // flower beds in the four quadrants, clear of the paths
  for (const [qx, qz] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
    if (r() < 0.25) continue;
    const bx = cx + qx * (pr + 4 + r() * w * 0.12), bz = cz + qz * (pr + 3 + r() * d * 0.12);
    const bw = 3 + r() * 2.5, bd = 1.8 + r() * 1.2;
    const clear = paths.every((pts) => pts.every(([x, z]) => Math.abs(x - bx) > bw / 2 + 2 || Math.abs(z - bz) > bd / 2 + 2));
    if (clear && bx - bw / 2 > L.x0 + 2 && bx + bw / 2 < L.x1 - 2 && bz - bd / 2 > L.z0 + 2 && bz + bd / 2 < L.z1 - 2) P.beds.push({ x: bx, z: bz, w: bw, d: bd, col: Math.floor(r() * 3) });
  }
  return P;
}

// is a tree spot clear of the plaza, the paths, the beds and the fence?
export function treeClear(P, x, z) {
  if (Math.hypot(x - P.cx, z - P.cz) < P.pr + 2.5) return false;
  const L = P.L; if (x < L.x0 + 1.8 || x > L.x1 - 1.8 || z < L.z0 + 1.8 || z > L.z1 - 1.8) return false;
  for (const pts of P.paths) for (const [px, pz] of pts) if (Math.hypot(x - px, z - pz) < 2.8) return false;
  for (const b of P.beds) if (Math.abs(x - b.x) < b.w / 2 + 1.4 && Math.abs(z - b.z) < b.d / 2 + 1.4) return false;
  for (const b of P.benches) if (Math.hypot(x - b.x, z - b.z) < 1.6) return false;
  return true;
}

// a walking route along one path: gate -> plaza edge (points with a small sideways offset)
export function pathRoute(P, k, side = 0) {
  const pts = P.paths[k % P.paths.length];
  return pts.map(([x, z], i) => {
    const [ax, az] = pts[Math.max(0, i - 1)], [bx, bz] = pts[Math.min(pts.length - 1, i + 1)], tx = bx - ax, tz = bz - az, l = Math.hypot(tx, tz) || 1;
    return [x - (tz / l) * side, z + (tx / l) * side];
  });
}

// ---------------------------------------------------------------- mask: R = grass (0 on paths/plaza/beds), G = tree AO
export function buildParkMask(parks, trees, texel = 1) {
  let x0 = Infinity, z0 = Infinity, x1 = -Infinity, z1 = -Infinity;
  for (const p of parks) { x0 = Math.min(x0, p.L.x0); z0 = Math.min(z0, p.L.z0); x1 = Math.max(x1, p.L.x1); z1 = Math.max(z1, p.L.z1); }
  x0 -= 4; z0 -= 4; x1 += 4; z1 += 4;
  const W = Math.min(2048, Math.ceil((x1 - x0) / texel)), H = Math.min(2048, Math.ceil((z1 - z0) / texel));
  const sx = W / (x1 - x0), sz = H / (z1 - z0);
  const data = new Uint8Array(W * H * 4);
  const each = (bx0, bz0, bx1, bz1, fn) => {
    const i0 = Math.max(0, Math.floor((bx0 - x0) * sx)), i1 = Math.min(W - 1, Math.ceil((bx1 - x0) * sx)), j0 = Math.max(0, Math.floor((bz0 - z0) * sz)), j1 = Math.min(H - 1, Math.ceil((bz1 - z0) * sz));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) fn((j * W + i) * 4, x0 + (i + 0.5) / sx, z0 + (j + 0.5) / sz);
  };
  const segD = (px, pz, ax, az, bx, bz) => { const vx = bx - ax, vz = bz - az, t = Math.max(0, Math.min(1, ((px - ax) * vx + (pz - az) * vz) / (vx * vx + vz * vz || 1))); return Math.hypot(px - ax - vx * t, pz - az - vz * t); };
  for (const p of parks) {
    const L = p.L;
    each(L.x0, L.z0, L.x1, L.z1, (o, x, z) => {
      let dmin = Math.hypot(x - p.cx, z - p.cz) - p.pr; // plaza
      for (const pts of p.paths) for (let k = 0; k < pts.length - 1; k++) dmin = Math.min(dmin, segD(x, z, pts[k][0], pts[k][1], pts[k + 1][0], pts[k + 1][1]) - 1.15);
      for (const b of p.beds) dmin = Math.min(dmin, Math.max(Math.abs(x - b.x) - b.w / 2, Math.abs(z - b.z) - b.d / 2));
      const edge = Math.min(x - L.x0, L.x1 - x, z - L.z0, L.z1 - z) - 0.6; // fence line
      data[o] = Math.round(255 * Math.max(0, Math.min(1, Math.min(dmin, edge) / 1.2 + 0.25)));
      data[o + 3] = 255;
    });
  }
  for (const t of trees) {
    const rr = 4.2 * (t.s || 1);
    each(t.x - rr, t.z - rr, t.x + rr, t.z + rr, (o, x, z) => { const v = Math.max(0, 1 - Math.hypot(x - t.x, z - t.z) / rr); data[o + 1] = Math.max(data[o + 1], Math.round(230 * Math.pow(v, 1.2))); });
  }
  const tex = new THREE.DataTexture(data, W, H, THREE.RGBAFormat);
  tex.magFilter = THREE.LinearFilter; tex.minFilter = THREE.LinearFilter; tex.needsUpdate = true;
  return { tex, box: new THREE.Vector4(x0, z0, 1 / (x1 - x0), 1 / (z1 - z0)) };
}

// lawn: colour patches, gravel where the mask says path, darker under trees
function pkLawn(base, wp, grass, ao) {
  const pn = pkN(wp.mul(0.07)), pn2 = pkN(wp.mul(0.6).add(7));
  const c = base.mul(mix(vec3(0.82, 0.95, 0.72), vec3(1.12, 1.06, 0.82), pn)).mul(pn2.mul(0.2).add(0.9));
  const gravel = vec3(0.16, 0.15, 0.125).mul(pkN(wp.mul(7)).mul(0.35).add(0.8)).mul(pkN(wp.mul(0.4)).mul(0.3).add(0.85));
  const worn = mix(c, vec3(0.38, 0.33, 0.22), 0.55);
  const c2 = mix(worn, c, smoothstep(0.45, 0.85, grass));
  return mix(gravel, c2, smoothstep(0.22, 0.42, grass)).mul(float(1).sub(ao.mul(0.5)));
}
const maskAt = (mask, wp, box) => texture(mask, wp.sub(box.xy).mul(box.zw));
export function parkLawnMaterial(params, mask) {
  const m = new THREE.MeshStandardMaterial(params);
  const box = uniform(mask.box);
  slots(m, {
    color: () => {
      const mk = maskAt(mask.tex, positionWorld.xz, box).rg;
      return vec4(pkLawn(materialColor.rgb, positionWorld.xz, mk.r, mk.g), materialColor.a);
    },
  });
  return m;
}

// ---------------------------------------------------------------- grass field (follows the camera)
let TUFT = null;
function tuftTexture() {
  if (TUFT) return TUFT;
  const W = 128, H = 64, [c, x] = canvas(W, H), r = mulberry32(14);
  x.clearRect(0, 0, W, H);
  for (let k = 0; k < 70; k++) {
    const bx = 4 + r() * (W - 8), h = H * (0.45 + r() * 0.55), lean = (r() - 0.5) * 18, wdt = 1.5 + r() * 2;
    const g = 110 + r() * 70;
    x.fillStyle = `rgb(${g * 0.45},${g},${g * 0.32})`;
    x.beginPath(); x.moveTo(bx - wdt, H); x.quadraticCurveTo(bx + lean * 0.4, H - h * 0.6, bx + lean, H - h); x.lineTo(bx + wdt, H); x.fill();
  }
  // un-premultiply into a DataTexture so blade edges keep their colour
  const img = x.getImageData(0, 0, W, H).data, data = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let i = 0; i < W; i++) {
    const s = ((H - 1 - y) * W + i) * 4, d = (y * W + i) * 4, a = img[s + 3];
    data[d] = a ? Math.min(255, (img[s] * 255) / a) : 60; data[d + 1] = a ? Math.min(255, (img[s + 1] * 255) / a) : 110; data[d + 2] = a ? Math.min(255, (img[s + 2] * 255) / a) : 40; data[d + 3] = a;
  }
  const t = new THREE.DataTexture(data, W, H, THREE.RGBAFormat); t.colorSpace = THREE.SRGBColorSpace; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true;
  TUFT = t;
  return t;
}

export function createGrassField(mask, groundY, wind, { n = 44, spacing = 1.1, radius = 25 } = {}) {
  // one clump: two crossed cards, normals up (the blades shade like the lawn they stand on)
  const q1 = new THREE.PlaneGeometry(1.1, 0.36).translate(0, 0.18, 0), q2 = q1.clone().rotateY(Math.PI / 2);
  const g = mergeGeometries([q1, q2]); q1.dispose(); q2.dispose();
  const nrm = g.attributes.normal; for (let i = 0; i < nrm.count; i++) nrm.setXYZ(i, 0, 1, 0);
  const U = { uTime: PROP_TIME, uWind: wind, uPMask: { value: mask.tex }, uPBox: { value: mask.box }, uCam: uniform(new THREE.Vector3()), uN: uniform(n), uSp: uniform(spacing), uRad: uniform(radius), uY: uniform(groundY) };
  const m = new THREE.MeshStandardMaterial({ map: tuftTexture(), alphaTest: 0.45, side: THREE.DoubleSide, roughness: 0.95 });
  const uTime = live(PROP_TIME), uWind = live(wind), box = uniform(mask.box);
  // one clump per instance on a grid cell around the camera
  const gid = float(instanceIndex);
  const cellI = floor(U.uCam.xz.div(U.uSp)).add(vec2(mod(gid, U.uN), floor(gid.div(U.uN)))).sub(floor(U.uN.mul(0.5)));
  const h1 = pkH(cellI), h2 = pkH(cellI.add(17.3));
  const wp = cellI.add(vec2(h1, h2)).mul(U.uSp);
  const mk = maskAt(mask.tex, wp, box).level(0).rg;
  const vAO = varying(mk.g, 'vGrassAO');
  slots(m, {
    position: () => {
      const dist = length(wp.sub(U.uCam.xz));
      const sc = smoothstep(0.55, 0.85, mk.r).mul(float(1).sub(smoothstep(U.uRad.mul(0.65), U.uRad, dist)));
      const ang = h1.mul(6.2832), ca = cos(ang), sa = sin(ang);
      const P = positionGeometry;
      // GLSL mat2(ca, -sa, sa, ca) * p.xz
      const p0 = vec3(ca.mul(P.x).add(sa.mul(P.z)), P.y, sa.negate().mul(P.x).add(ca.mul(P.z))).mul(vec3(1, h2.mul(0.6).add(0.7), 1)).mul(sc);
      // the trees' travelling gusts: same phase field, same wind uniform
      const gust = sin(dot(wp, vec2(0.045, 0.028)).sub(uTime.mul(1.3))).mul(0.4).add(0.6);
      const W = uWind.mul(gust);
      const bend = p0.y.mul(p0.y).mul(W.mul(W).mul(0.9 * 0.3).add(W.mul(0.35)))
        .add(p0.y.mul(sin(uTime.mul(2.4).add(dot(wp, vec2(0.35, 0.2))))).mul(0.06).mul(W));
      const dir = normalize(vec2(1, 0.35));
      const p = vec3(p0.x.add(dir.x.mul(bend)), p0.y.sub(bend.mul(bend).mul(0.6)), p0.z.add(dir.y.mul(bend)));
      return vec3(wp.x, U.uY, wp.y).add(p);
    },
    // both faces shade like the lawn
    normal: () => normalize(cameraViewMatrix.mul(vec4(0, 1, 0, 0)).xyz),
    color: () => vec4(pkLawn(vec3(0.085, 0.17, 0.035).mul(materialColor.g.mul(0.4).add(0.8)), positionLocal.xz, float(1), vAO)
      .mul(mix(0.62, 0.98, positionGeometry.y.div(0.36))), materialColor.a),
  });
  const mesh = new THREE.InstancedMesh(g, m, n * n);
  mesh.frustumCulled = false; mesh.receiveShadow = false; mesh.castShadow = false; mesh.name = 'grass'; mesh.userData.noShadow = true;
  mesh.onBeforeRender = (renderer, scene, camera) => { U.uCam.value.copy(camera.position); if (mesh.parent) mesh.parent.worldToLocal(U.uCam.value); };
  return mesh;
}

// ---------------------------------------------------------------- furniture atlas (1024 x 512)
const RG = {
  wood: [0, 0, 256, 64], iron: [0, 64, 256, 128], bin: [256, 0, 384, 128], bollard: [384, 0, 448, 128], board: [448, 0, 640, 128],
  stone: [640, 0, 896, 128], manhole: [896, 0, 1024, 128], drain: [0, 128, 128, 192], leaves: [128, 128, 384, 384], hedge: [384, 128, 640, 256],
  flowers: [384, 256, 640, 384], fence: [640, 128, 1024, 256], gate: [640, 256, 832, 384], basin: [832, 256, 1024, 384], soil: [0, 192, 128, 256],
};
let FURN = null;
function furnitureTexture() {
  if (FURN) return FURN;
  const [c, x] = canvas(1024, 512), r = mulberry32(23);
  x.clearRect(0, 0, 1024, 512);
  const fill = (R, col) => { x.fillStyle = col; x.fillRect(R[0], R[1], R[2] - R[0], R[3] - R[1]); };
  const speck = (R, n, a) => { for (let i = 0; i < n; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},${a})`; x.fillRect(R[0] + r() * (R[2] - R[0]), R[1] + r() * (R[3] - R[1]), 2, 2); } };
  // wood slats
  fill(RG.wood, '#8a5a32'); for (let k = 0; k < 4; k++) { x.fillStyle = 'rgba(0,0,0,0.45)'; x.fillRect(0, k * 16 + 13, 256, 3); } for (let i = 0; i < 40; i++) { x.fillStyle = 'rgba(60,30,10,0.25)'; x.fillRect(r() * 256, r() * 64, 20 + r() * 40, 1); }
  fill(RG.iron, '#24272b'); speck(RG.iron, 300, 0.08);
  fill(RG.bin, '#2f5a3a'); for (let yy = 8; yy < 128; yy += 10) for (let xx = 262; xx < 384; xx += 10) { x.fillStyle = '#1a2e20'; x.beginPath(); x.arc(xx, yy, 2.2, 0, 6.3); x.fill(); } x.fillStyle = '#1d3a26'; x.fillRect(256, 0, 128, 10);
  fill(RG.bollard, '#3a3d41'); x.fillStyle = '#e8e8e0'; x.fillRect(384, 14, 64, 10);
  fill(RG.board, '#5a3d22'); x.fillStyle = '#d8d2c0'; x.fillRect(456, 8, 176, 112);
  for (let k = 0; k < 5; k++) { x.fillStyle = ['#f2e6a0', '#a8d0f0', '#f0b0a0', '#ffffff', '#c0e8b0'][k]; x.fillRect(462 + (k % 3) * 56, 14 + Math.floor(k / 3) * 54, 48, 46); x.fillStyle = '#333'; for (let l = 0; l < 4; l++) x.fillRect(466 + (k % 3) * 56, 24 + Math.floor(k / 3) * 54 + l * 8, 38, 2); }
  fill(RG.stone, '#9a958c'); speck(RG.stone, 1500, 0.08); for (let k = 1; k < 4; k++) { x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(640 + k * 64, 0, 2, 128); }
  // manhole: cast iron disc with a pattern
  fill(RG.manhole, '#2a2a2a'); x.save(); x.translate(960, 64); x.fillStyle = '#4a4744'; x.beginPath(); x.arc(0, 0, 60, 0, 6.3); x.fill(); x.strokeStyle = '#2e2c2a'; x.lineWidth = 3; for (let k = 1; k < 6; k++) { x.beginPath(); x.arc(0, 0, k * 10, 0, 6.3); x.stroke(); } for (let k = 0; k < 12; k++) { x.rotate(Math.PI / 6); x.beginPath(); x.moveTo(10, 0); x.lineTo(58, 0); x.stroke(); } x.restore();
  fill(RG.drain, '#2a2a2a'); for (let k = 0; k < 10; k++) { x.fillStyle = '#0a0a0a'; x.fillRect(8 + k * 12, 136, 6, 48); }
  // fallen leaves (alpha)
  for (let k = 0; k < 160; k++) { const a = r() * 6.28, rr = Math.sqrt(r()) * 120; x.save(); x.translate(256 + Math.cos(a) * rr, 256 + Math.sin(a) * rr); x.rotate(r() * 6.28); x.fillStyle = ['#a8641e', '#c88a2a', '#7a4a18', '#9a7a28', '#6a5a22'][k % 5]; x.beginPath(); x.ellipse(0, 0, 6, 3.2, 0, 0, 6.3); x.fill(); x.restore(); }
  // hedge (alpha, leafy top edge)
  for (let k = 0; k < 600; k++) { const px = 384 + r() * 256, py = 150 + r() * 106; x.fillStyle = `rgb(${30 + r() * 30},${70 + r() * 50},${25 + r() * 20})`; x.beginPath(); x.arc(px, py, 4 + r() * 4, 0, 6.3); x.fill(); }
  // flowers (alpha): stems and blooms in three colourways
  for (let k = 0; k < 220; k++) { const px = 388 + r() * 248, py = 300 + r() * 80; x.strokeStyle = '#2d5a20'; x.lineWidth = 2; x.beginPath(); x.moveTo(px, 384); x.lineTo(px + (r() - 0.5) * 6, py); x.stroke(); x.fillStyle = ['#e8364a', '#f2c230', '#b05ad0', '#ffffff', '#f07ab0'][k % 5]; x.beginPath(); x.arc(px, py, 3 + r() * 3, 0, 6.3); x.fill(); }
  // iron fence (alpha): rails, pickets with spear tops
  { const [X0, Y0, X1, Y1] = RG.fence; x.fillStyle = '#1c1e21'; x.fillRect(X0, Y0 + 18, X1 - X0, 5); x.fillRect(X0, Y1 - 22, X1 - X0, 5); for (let i = X0 + 4; i < X1; i += 16) { x.fillRect(i, Y0 + 10, 4, Y1 - Y0 - 10); x.beginPath(); x.moveTo(i - 3, Y0 + 12); x.lineTo(i + 2, Y0 + 2); x.lineTo(i + 7, Y0 + 12); x.fill(); } }
  { const [X0, Y0, X1, Y1] = RG.gate; x.fillStyle = '#1c1e21'; x.fillRect(X0, Y0, 8, Y1 - Y0); x.fillRect(X1 - 8, Y0, 8, Y1 - Y0); x.fillRect(X0, Y0 + 20, X1 - X0, 6); x.fillRect(X0, Y1 - 24, X1 - X0, 6); for (let i = X0 + 14; i < X1 - 8; i += 14) x.fillRect(i, Y0 + 20, 4, Y1 - Y0 - 44); x.strokeStyle = '#1c1e21'; x.lineWidth = 4; x.beginPath(); x.arc((X0 + X1) / 2, Y0 + 60, 30, 0, 6.3); x.stroke(); }
  fill(RG.basin, '#a6a097'); speck(RG.basin, 900, 0.08); x.fillStyle = 'rgba(40,60,50,0.35)'; x.fillRect(832, 360, 192, 24);
  fill(RG.soil, '#3e2e20'); speck(RG.soil, 600, 0.12);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  FURN = t;
  return t;
}
const ruv = (R, s, t) => [(R[0] + s * (R[2] - R[0])) / 1024, 1 - (R[1] + (1 - t) * (R[3] - R[1])) / 512];
function regionize(g, R) { g = g.index ? g.toNonIndexed() : g; const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, ...ruv(R, uv.getX(i), uv.getY(i))); return g; }
const place = (g, x, y, z, yaw = 0) => g.rotateY(yaw).translate(x, y, z);
const card = (w, h, R, us = 1) => { const g = new THREE.PlaneGeometry(w, h); const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) * us); return regionize(g, R); };
const flat = (w, d, R) => regionize(new THREE.PlaneGeometry(w, d).rotateX(-Math.PI / 2), R);

function benchGeo() {
  const parts = [regionize(new THREE.BoxGeometry(1.8, 0.06, 0.45), RG.wood).translate(0, 0.45, 0), regionize(new THREE.BoxGeometry(1.8, 0.4, 0.05), RG.wood).rotateX(-0.2).translate(0, 0.72, -0.24)];
  for (const s of [-1, 1]) parts.push(regionize(new THREE.BoxGeometry(0.06, 0.45, 0.5), RG.iron).translate(s * 0.75, 0.225, 0));
  return mergeGeometries(parts);
}

// ---------------------------------------------------------------- park furniture for a list of layouts (one merged mesh)
export function buildParkFurniture(parks, groundY, { trees = [], streets = [], kerbs = [] } = {}) {
  const parts = [], r = mulberry32(41);
  const bench = benchGeo();
  for (const p of parks) {
    const y = groundY;
    for (const b of p.benches) parts.push(place(bench.clone(), b.x, y, b.z, b.yaw));
    for (const b of p.bins) parts.push(place(regionize(new THREE.CylinderGeometry(0.28, 0.25, 0.85, 8, 1, true), RG.bin), b.x, y + 0.425, b.z));
    for (const b of p.bollards) parts.push(place(regionize(new THREE.CylinderGeometry(0.1, 0.12, 0.9, 6, 1, true), RG.bollard), b.x, y + 0.45, b.z));
    if (p.board) {
      parts.push(place(regionize(new THREE.BoxGeometry(1.6, 1.1, 0.08), RG.board), p.board.x, y + 1.35, p.board.z, p.board.yaw));
      for (const s of [-1, 1]) parts.push(place(regionize(new THREE.BoxGeometry(0.08, 1.9, 0.08), RG.iron), p.board.x + s * 0.75, y + 0.95, p.board.z, p.board.yaw));
    }
    // flower beds: soil, flower cards, low hedge cards around
    for (const b of p.beds) {
      parts.push(place(flat(b.w, b.d, RG.soil), b.x, y + 0.03, b.z));
      for (const a of [0, Math.PI / 2]) parts.push(place(card(a ? b.d - 0.3 : b.w - 0.3, 0.45, RG.flowers, 2), b.x, y + 0.24, b.z, a));
      parts.push(place(card(b.w, 0.5, RG.hedge, 2), b.x, y + 0.25, b.z - b.d / 2), place(card(b.w, 0.5, RG.hedge, 2), b.x, y + 0.25, b.z + b.d / 2));
      parts.push(place(card(b.d, 0.5, RG.hedge), b.x - b.w / 2, y + 0.25, b.z, Math.PI / 2), place(card(b.d, 0.5, RG.hedge), b.x + b.w / 2, y + 0.25, b.z, Math.PI / 2));
    }
    // fountain basin and pedestal
    const rr = Math.min(3, p.pr * 0.5);
    parts.push(place(regionize(new THREE.CylinderGeometry(rr, rr + 0.1, 0.5, 20, 1, true), RG.basin), p.cx, y + 0.25, p.cz));
    parts.push(place(regionize(new THREE.CylinderGeometry(rr - 0.25, rr - 0.25, 0.48, 20, 1, true), RG.basin).scale(-1, 1, -1), p.cx, y + 0.24, p.cz));
    parts.push(place(regionize(new THREE.RingGeometry(rr - 0.25, rr, 20, 1).rotateX(-Math.PI / 2), RG.stone), p.cx, y + 0.5, p.cz));
    parts.push(place(regionize(new THREE.CylinderGeometry(0.28, 0.4, 0.95, 8, 1, true), RG.stone), p.cx, y + 0.47, p.cz));
    parts.push(place(regionize(new THREE.CylinderGeometry(0.85, 0.2, 0.3, 10, 1, true), RG.stone), p.cx, y + 1.05, p.cz));
    // iron fence along the lawn edge with gate openings, gate leaves swung open
    const L = p.L, inset = 0.35, gw = 3.2;
    const sides = [[L.x0 + inset, L.z0 + inset, L.x1 - inset, L.z0 + inset], [L.x1 - inset, L.z1 - inset, L.x0 + inset, L.z1 - inset], [L.x0 + inset, L.z1 - inset, L.x0 + inset, L.z0 + inset], [L.x1 - inset, L.z0 + inset, L.x1 - inset, L.z1 - inset]];
    sides.forEach(([ax, az, bx, bz], si) => {
      const g = p.gates[si], len = Math.hypot(bx - ax, bz - az), tx = (bx - ax) / len, tz = (bz - az) / len;
      const gs = (g.x - ax) * tx + (g.z - az) * tz;
      for (const [s0, s1] of [[0, gs - gw / 2], [gs + gw / 2, len]]) {
        if (s1 - s0 < 0.5) continue;
        const l = s1 - s0, mx = ax + tx * (s0 + l / 2), mz = az + tz * (s0 + l / 2);
        parts.push(place(card(l, 0.95, RG.fence, l / 2.4), mx, y + 0.475, mz, -Math.atan2(tz, tx)));
      }
      for (const s of [-1, 1]) {
        const hx = ax + tx * (gs + s * gw / 2), hz = az + tz * (gs + s * gw / 2), a = -Math.atan2(tz, tx) + s * 1.1;
        parts.push(place(card(1.5, 1.05, RG.gate).translate(-s * 0.75, 0, 0), hx, y + 0.52, hz, a));
      }
    });
  }
  // granite kerbs (rectangles: the outer edge of a sidewalk slab)
  for (const k of kerbs) {
    const w = k.x1 - k.x0, d = k.z1 - k.z0, t = 0.28, h = k.y + 0.02;
    parts.push(regionize(new THREE.BoxGeometry(w + t, h, t), RG.stone).translate((k.x0 + k.x1) / 2, h / 2, k.z0), regionize(new THREE.BoxGeometry(w + t, h, t), RG.stone).translate((k.x0 + k.x1) / 2, h / 2, k.z1));
    parts.push(regionize(new THREE.BoxGeometry(t, h, d - t), RG.stone).translate(k.x0, h / 2, (k.z0 + k.z1) / 2), regionize(new THREE.BoxGeometry(t, h, d - t), RG.stone).translate(k.x1, h / 2, (k.z0 + k.z1) / 2));
  }
  // leaf litter under trees
  for (const t of trees) parts.push(place(flat(3.4 * (t.s || 1), 3.4 * (t.s || 1), RG.leaves), t.x, groundY + 0.025 + r() * 0.004, t.z, r() * 6.28));
  // manholes and gutter drains on the streets around
  for (const s of streets) parts.push(place(flat(s.drain ? 0.9 : 1.0, s.drain ? 0.45 : 1.0, s.drain ? RG.drain : RG.manhole), s.x, s.y + 0.012, s.z, s.yaw || 0));
  bench.dispose();
  const geo = mergeGeometries(parts); parts.forEach((g) => g.dispose());
  const mat = new THREE.MeshStandardMaterial({ map: furnitureTexture(), alphaTest: 0.5, side: THREE.DoubleSide, roughness: 0.8, metalness: 0.1 });
  const mesh = new THREE.Mesh(geo, mat); mesh.castShadow = true; mesh.receiveShadow = true; mesh.name = 'park-furniture';
  return mesh;
}

// ---------------------------------------------------------------- fountains: water, jets, mist
export function createFountains(parks, groundY) {
  const U = { uTime: PROP_TIME, uNight: uniform(0), uOn: uniform(1) };
  const uTime = live(PROP_TIME);
  const waters = [], jets = [], mist = [];
  for (const p of parks) {
    const rr = Math.min(3, p.pr * 0.5) - 0.25;
    waters.push(new THREE.CircleGeometry(rr, 20).rotateX(-Math.PI / 2).translate(p.cx, groundY + 0.38, p.cz));
    // central plume: two crossed cards; six arcing jets from the rim
    for (const a of [0, Math.PI / 2]) { const g = new THREE.PlaneGeometry(0.5, 2.0, 1, 1).translate(0, 1.0, 0).rotateY(a).translate(p.cx, groundY + 1.15, p.cz); g.deleteAttribute('normal'); const k = new Float32Array(g.attributes.position.count).fill(0); g.setAttribute('aJet', new THREE.BufferAttribute(k, 1)); jets.push(g); }
    for (let j = 0; j < 6; j++) {
      const a = (j / 6) * Math.PI * 2, pos = [], uv = [], idx = [], N = 8;
      for (let k = 0; k <= N; k++) {
        const t = k / N, rad = (rr - 0.1) * (1 - t * 0.85), hgt = 0.45 + Math.sin(t * Math.PI) * 1.1 + t * 0.2;
        const cx = p.cx + Math.cos(a) * rad, cz = p.cz + Math.sin(a) * rad, sx = -Math.sin(a) * 0.07, sz = Math.cos(a) * 0.07;
        pos.push(cx - sx, groundY + hgt, cz - sz, cx + sx, groundY + hgt, cz + sz); uv.push(0, t, 1, t);
        if (k < N) { const b = k * 2; idx.push(b, b + 1, b + 2, b + 1, b + 3, b + 2); }
      }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx);
      g.setAttribute('aJet', new THREE.BufferAttribute(new Float32Array(pos.length / 3).fill(1), 1));
      jets.push(g.toNonIndexed());
    }
    for (let k = 0; k < 40; k++) mist.push(p.cx, groundY + 1.2, p.cz, k);
  }
  const jg = mergeGeometries(jets.map((g) => (g.index ? g.toNonIndexed() : g))); jets.forEach((g) => g.dispose());
  // water: ripples from the plume, a little reflective, lit from below at night
  const wg = mergeGeometries(waters); waters.forEach((g) => g.dispose());
  const wm = new THREE.MeshStandardMaterial({ color: 0x2f5560, roughness: 0.08, metalness: 0.2, emissive: 0x2a7090, emissiveIntensity: 0 });
  slots(wm, {
    normal: () => {
      const fw = positionWorld.xz;
      const ph = pkN(fw.mul(3).add(uTime.mul(0.8))).sub(0.5), ph2 = pkN(fw.mul(5).sub(uTime.mul(1.2))).sub(0.5);
      return normalize(materialNormal.add(cameraViewMatrix.mul(vec4(ph, 0, ph2, 0)).xyz.mul(0.6)));
    },
    emissive: () => materialEmissive.add(vec3(0.25, 0.6, 0.8).mul(U.uNight).mul(pkN(positionWorld.xz.mul(4).add(uTime)).mul(0.5).add(0.5))),
  });
  const water = new THREE.Mesh(wg, wm); water.name = 'fountain-water'; water.receiveShadow = true;
  // jets: scrolling streaks, additive
  const aJet = attribute('aJet', 'float');
  const jm = new NodeMaterial();
  jm.transparent = true; jm.depthWrite = false; jm.blending = THREE.AdditiveBlending; jm.side = THREE.DoubleSide;
  jm.vertexNode = cameraProjectionMatrix.mul(modelViewMatrix.mul(vec4(positionGeometry, 1))).mul(step(0.5, U.uOn));
  jm.fragmentNode = Fn(() => {
    const vUv = uv(), w = float(1).sub(abs(vUv.x.sub(0.5)).mul(2));
    const taper = mix(1, 0.25, vUv.y);
    const aPlume = smoothstep(float(1).sub(taper), 1, w).mul(pkN(vec2(vUv.x.mul(9), vUv.y.mul(6).sub(uTime.mul(7)))).mul(0.65).add(0.35))
      .mul(float(1).sub(smoothstep(0.75, 1, vUv.y)));
    const aArc = w.mul(pkN(vec2(vUv.x.mul(4), vUv.y.mul(10).sub(uTime.mul(6)))).mul(0.6).add(0.4)).mul(float(1).sub(smoothstep(0.85, 1, vUv.y)));
    const a = select(aJet.lessThan(0.5), aPlume, aArc);
    const col = mix(vec3(0.75, 0.85, 0.9), vec3(0.55, 0.85, 1), U.uNight).mul(U.uNight.mul(0.9).add(0.55));
    return vec4(col.mul(a).mul(0.7), 1);
  })();
  fxOut(jm);
  const jetMesh = new THREE.Mesh(jg, jm); jetMesh.name = 'fountain-jets'; jetMesh.renderOrder = 4; jetMesh.userData.noShadow = true;
  // spray mist: particles looping up and out from the plume
  const mg = new THREE.BufferGeometry(); const mp = new Float32Array(mist.length / 4 * 3), ms = new Float32Array(mist.length / 4);
  for (let i = 0; i < mist.length / 4; i++) { mp.set(mist.slice(i * 4, i * 4 + 3), i * 3); ms[i] = mist[i * 4 + 3]; }
  mg.setAttribute('position', new THREE.BufferAttribute(mp, 3)); mg.setAttribute('aK', new THREE.BufferAttribute(ms, 1));
  spriteGeometry(mg);
  const aK = attribute('aK', 'float');
  const h = (n) => fract(sin(n).mul(43758.5453));
  const vA = varyingProperty('float', 'vMistA');
  const mm = new NodeMaterial();
  mm.transparent = true; mm.depthWrite = false;
  mm.vertexNode = Fn(() => {
    const ph = fract(uTime.mul(h(aK).mul(0.25).add(0.35)).add(h(aK.mul(3.1))));
    const ang = h(aK.mul(7.7)).mul(6.2832);
    const p = positionGeometry.add(vec3(cos(ang), 0, sin(ang)).mul(ph).mul(1.6)).add(vec3(0, float(1).sub(ph.sub(0.6).mul(ph.sub(0.6)).mul(2.5)), 0));
    vA.assign(sin(ph.mul(3.1416)).mul(U.uOn));
    // was 90 * (0.5 + ph) / max(1, depth) pixels
    const d = viewDepth(p);
    return spriteClip(p, pxToWorld(ph.add(0.5).mul(90).div(tmax(1, d)), d));
  })();
  mm.fragmentNode = Fn(() => {
    const d = length(pointCoord.sub(0.5)).mul(2);
    return vec4(mix(vec3(0.9, 0.95, 1), vec3(0.6, 0.85, 1), U.uNight), tmax(float(1).sub(d), 0).mul(vA).mul(0.28));
  })();
  fxOut(mm);
  const mistPts = new THREE.Mesh(mg, mm); mistPts.frustumCulled = false; mistPts.name = 'fountain-mist'; mistPts.renderOrder = 5; mistPts.userData.noShadow = true;
  return {
    meshes: [water, jetMesh, mistPts], U,
    setNight(v) { U.uNight.value = v ? 1 : 0; wm.emissiveIntensity = v ? 1 : 0; },
    dispose() { for (const m of [water, jetMesh, mistPts]) { m.geometry.dispose(); m.material.dispose(); } },
  };
}

// ---------------------------------------------------------------- pigeons: peck on the plaza, fly off when someone comes close
export function createPigeons(parks, groundY, perFlock = 10) {
  const P = [], C = [], W = [];
  const tri = (a, b, c, w, col) => { P.push(...a, ...b, ...c); W.push(w, w, w); for (let k = 0; k < 3; k++) C.push(...col); };
  const body = [0.2, 0.21, 0.24], dark = [0.1, 0.1, 0.12], neck = [0.12, 0.22, 0.18];
  tri([0.16, 0.12, 0], [-0.12, 0.1, 0.06], [-0.12, 0.1, -0.06], 0, body);
  tri([0.16, 0.12, 0], [-0.12, 0.1, -0.06], [-0.1, 0.03, 0], 0, body);
  tri([0.16, 0.12, 0], [-0.1, 0.03, 0], [-0.12, 0.1, 0.06], 0, body);
  tri([0.2, 0.18, 0], [0.12, 0.12, 0.035], [0.12, 0.12, -0.035], 0, neck);
  tri([-0.12, 0.1, 0.04], [-0.22, 0.09, 0], [-0.12, 0.1, -0.04], 0, dark);
  for (const s of [-1, 1]) { tri([0.06, 0.11, 0.04 * s], [-0.08, 0.11, 0.04 * s], [-0.04, 0.11, 0.3 * s], 1, dark); }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(C, 3)); g.setAttribute('aW', new THREE.Float32BufferAttribute(W, 1));
  g.computeVertexNormals();
  const n = parks.length * perFlock, a = new Float32Array(n * 4), fly = new Float32Array(n), r = mulberry32(9);
  const flocks = parks.map((p, f) => ({ x: p.cx + p.pr * 0.6, z: p.cz - p.pr * 0.4, i0: f * perFlock, flyT: -100 }));
  flocks.forEach((fl) => { for (let k = 0; k < perFlock; k++) a.set([fl.x + (r() - 0.5) * 3, fl.z + (r() - 0.5) * 3, r() * 6.28, r()], (fl.i0 + k) * 4); });
  fly.fill(-100);
  g.setAttribute('aP', new THREE.InstancedBufferAttribute(a, 4));
  const flyA = new THREE.InstancedBufferAttribute(fly, 1); flyA.setUsage(THREE.DynamicDrawUsage);
  g.setAttribute('aFly', flyA);
  const U = { uTime: PROP_TIME, uY: uniform(groundY) };
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.85, side: THREE.DoubleSide });
  const uTime = live(PROP_TIME);
  const aP = attribute('aP', 'vec4'), aFly = attribute('aFly', 'float'), aW = attribute('aW', 'float');
  slots(m, {
    position: () => {
      const tf = uTime.sub(aFly).sub(aP.w.mul(0.5)); // flight time (staggered per bird)
      const flying = tf.greaterThan(0).and(tf.lessThan(9));
      const P = positionGeometry, side = sign(P.z), zz = abs(P.z), wing = aW.greaterThan(0.5);
      // flying: flapping wings, climbing circle
      const flap = sin(uTime.mul(16).add(aP.w.mul(20))).mul(0.9);
      const pF = vec3(P.x, P.y.add(select(wing, zz.mul(sin(flap)), float(0))), select(wing, side.mul(zz).mul(cos(flap)), P.z));
      const up = smoothstep(0, 1.5, tf).mul(float(1).sub(smoothstep(7, 9, tf)));
      const angF = aP.z.add(tf.mul(0.9));
      const baseF = vec3(aP.x.add(cos(angF).mul(6).mul(up)), U.uY.add(up.mul(aP.w.mul(3).add(5))), aP.y.add(sin(angF).mul(6).mul(up)));
      const yawF = angF.negate().sub(1.5708);
      // on the ground: pecking and slow wandering, wings folded
      const g0 = vec3(select(wing, P.x.mul(0.7), P.x), P.y.sub(0.08), select(wing, side.mul(0.05), P.z));
      const peck = tmax(0, sin(uTime.mul(3).add(aP.w.mul(30)))).mul(0.6), cp = cos(peck), sp = sin(peck);
      // GLSL mat2(c, -s, s, c) * (p.xy - (0, 0.08)) + (0, 0.08)
      const pG = vec3(cp.mul(g0.x).add(sp.mul(g0.y)), sp.negate().mul(g0.x).add(cp.mul(g0.y)).add(0.08), g0.z);
      const baseG = vec3(aP.x.add(sin(uTime.mul(0.2).add(aP.w.mul(9))).mul(0.5)), U.uY, aP.y.add(cos(uTime.mul(0.17).add(aP.w.mul(7))).mul(0.5)));
      const yawG = aP.z.add(sin(uTime.mul(0.3).add(aP.w.mul(5))));
      const p = select(flying, pF, pG), base = select(flying, baseF, baseG), yaw = select(flying, yawF, yawG);
      const cy = cos(yaw), sy = sin(yaw);
      return vec3(cy.mul(p.x).sub(sy.mul(p.z)), p.y, sy.mul(p.x).add(cy.mul(p.z))).add(base);
    },
  });
  const mesh = new THREE.InstancedMesh(g, m, n);
  mesh.frustumCulled = false; mesh.name = 'pigeons';
  return {
    mesh, flocks,
    // actors: [{x, z}] people and cars; a flock flies off when one comes within 4.5 m
    update(actors) {
      const time = U.uTime.value;
      let dirty = false;
      for (const fl of flocks) {
        if (time - fl.flyT < 10) continue;
        if (actors.some((a) => (a.x - fl.x) ** 2 + (a.z - fl.z) ** 2 < 20)) { fl.flyT = time; for (let k = 0; k < perFlock; k++) fly[fl.i0 + k] = time; dirty = true; }
      }
      if (dirty) flyA.needsUpdate = true;
    },
    scare() { const time = U.uTime.value; for (const fl of flocks) { fl.flyT = time; for (let k = 0; k < perFlock; k++) fly[fl.i0 + k] = time; } flyA.needsUpdate = true; },
    dispose() { g.dispose(); m.dispose(); },
  };
}
