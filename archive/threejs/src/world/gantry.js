// Race start gantry: aluminium box-truss portal (alpha-tested lattice on a few quads, corner
// chords as thin boxes), ballast bases, cable runs, a TV camera platform, flood-lit fabric
// banners and five start-light pods with deep visors, LED-pixel lenses, an amber abort row
// and a lap/clock display. Four draw calls: structure, lamps (+display), banners, additive glare.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { NodeMaterial } from 'three/webgpu';
import {
  uv, texture, attribute, varying, uniform, vec2, vec3, vec4, float, int, fract, sin, abs, pow, sqrt, exp, dot, length, normalize,
  mix, smoothstep as tsmooth, clamp as tclamp, max as tmax, sign, select, materialEmissive, materialNormal, positionLocal,
  positionGeometry, normalGeometry, positionView, positionWorld, cameraPosition, modelWorldMatrix, transformNormalToView, faceDirection,
} from 'three/tsl';
import { slots, U as Uni, fxOut } from '../core/nodeMat.js';

// scene fog as a fade to black, for additive draws (standard fog would add the fog colour)
const fogNear = uniform(1e8).onRenderUpdate(({ scene }) => (scene?.fog?.isFog ? scene.fog.near : 1e8));
const fogFar = uniform(2e8).onRenderUpdate(({ scene }) => (scene?.fog?.isFog ? scene.fog.far : 2e8));
const fogDensity = uniform(0).onRenderUpdate(({ scene }) => (scene?.fog?.isFogExp2 ? scene.fog.density : 0));
const fogFactor = () => {
  const d = positionView.z.negate();
  return select(fogDensity.greaterThan(0), float(1).sub(exp(fogDensity.mul(fogDensity).mul(d).mul(d).negate())), tsmooth(fogNear, fogFar, d));
};

// ---------------------------------------------------------------- textures
const CELLS = { lattice: 0, alu: 1, black: 2, concrete: 3, plate: 4, tray: 5, cable: 6, body: 7 };
const MR = [[0.35, 0.85], [0.3, 0.9], [0.45, 0.3], [0.9, 0], [0.5, 0.8], [0.45, 0.85], [0.7, 0], [0.5, 0.4]]; // roughness, metalness

function toNormal(src, strength, wrap = false) {
  const w = src.width, h = src.height, d = src.getContext('2d').getImageData(0, 0, w, h).data;
  const H = (x, y) => {
    if (wrap) { x = (x + w) % w; y = (y + h) % h; } else { x = Math.min(w - 1, Math.max(0, x)); y = Math.min(h - 1, Math.max(0, y)); }
    return d[(y * w + x) * 4] / 255;
  };
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  const x = c.getContext('2d'), img = x.createImageData(w, h);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
    let nx = (H(i - 1, j) - H(i + 1, j)) * strength, ny = (H(i, j + 1) - H(i, j - 1)) * strength;
    const l = Math.hypot(nx, ny, 1), k = (j * w + i) * 4;
    img.data[k] = (nx / l * 0.5 + 0.5) * 255; img.data[k + 1] = (ny / l * 0.5 + 0.5) * 255; img.data[k + 2] = (1 / l * 0.5 + 0.5) * 255; img.data[k + 3] = 255;
  }
  x.putImageData(img, 0, 0);
  const t = new THREE.CanvasTexture(c); t.anisotropy = 4;
  return t;
}

let TEX = null;
function structureTextures() {
  if (TEX) return TEX;
  const W = 1024, H = 512, S = 256, r = mulberry32(17);
  const mk = () => { const c = document.createElement('canvas'); c.width = W; c.height = H; return [c, c.getContext('2d')]; };
  const [cc, x] = mk(), [hc, hx] = mk(), [mc, mx] = mk();
  hx.fillStyle = '#808080'; hx.fillRect(0, 0, W, H);
  const at = (i) => [(i % 4) * S, Math.floor(i / 4) * S];
  const speck = (ctx, X, Y, n, a, w = 2) => { for (let k = 0; k < n; k++) { ctx.fillStyle = r() < 0.5 ? `rgba(255,255,255,${a})` : `rgba(0,0,0,${a})`; ctx.fillRect(X + r() * S, Y + r() * S, 1 + r() * w, 1 + r() * w); } };
  // roughness (G) / metalness (B) per cell
  MR.forEach(([ro, me], i) => { const [X, Y] = at(i); mx.fillStyle = `rgb(0,${Math.round(ro * 255)},${Math.round(me * 255)})`; mx.fillRect(X, Y, S, S); });
  // 0: truss lattice on transparent: top/bottom chords, one vertical, one diagonal (bevelled in the height map)
  {
    const [X, Y] = at(0);
    const bar = (x0, y0, x1, y1, w) => {
      for (const [ctx, st] of [[x, '#c4c8cc'], [hx, '#e8e8e8']]) { ctx.strokeStyle = st; ctx.lineWidth = w; ctx.lineCap = 'square'; ctx.beginPath(); ctx.moveTo(X + x0, Y + y0); ctx.lineTo(X + x1, Y + y1); ctx.stroke(); }
      hx.strokeStyle = '#ffffff'; hx.lineWidth = w * 0.4; hx.beginPath(); hx.moveTo(X + x0, Y + y0); hx.lineTo(X + x1, Y + y1); hx.stroke();
    };
    bar(0, 10, S, 10, 20); bar(0, S - 10, S, S - 10, 20); bar(8, 0, 8, S, 14); bar(8, S - 12, S - 8, 12, 12);
    x.globalCompositeOperation = 'source-atop'; speck(x, X, Y, 400, 0.08); x.globalCompositeOperation = 'source-over';
    for (const [px, py] of [[8, 10], [8, S - 10], [S - 8, 12]]) { x.fillStyle = '#9ea3a8'; x.beginPath(); x.arc(X + px, Y + py, 9, 0, 6.3); x.fill(); } // weld nodes
  }
  // 1: brushed aluminium
  { const [X, Y] = at(1); x.fillStyle = '#b9bdc1'; x.fillRect(X, Y, S, S); for (let k = 0; k < 500; k++) { x.fillStyle = `rgba(${r() < 0.5 ? '255,255,255' : '0,0,0'},0.06)`; x.fillRect(X, Y + r() * S, S, 1); } }
  // 2: black powder coat
  { const [X, Y] = at(2); x.fillStyle = '#141518'; x.fillRect(X, Y, S, S); speck(x, X, Y, 1200, 0.05); speck(hx, X, Y, 1500, 0.12, 1); }
  // 3: concrete ballast: chamfered dark edges, a hazard band, a stencil
  {
    const [X, Y] = at(3); x.fillStyle = '#8b8881'; x.fillRect(X, Y, S, S); speck(x, X, Y, 3000, 0.08, 3); speck(hx, X, Y, 3000, 0.25, 3);
    x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(X, Y, S, 8); x.fillRect(X, Y + S - 8, S, 8); x.fillRect(X, Y, 8, S); x.fillRect(X + S - 8, Y, 8, S);
    for (let k = 0; k < 10; k++) { x.fillStyle = k % 2 ? '#1a1a1a' : '#e8b820'; x.beginPath(); x.moveTo(X + k * 28, Y + 14); x.lineTo(X + k * 28 + 28, Y + 14); x.lineTo(X + k * 28 + 8, Y + 44); x.lineTo(X + k * 28 - 20, Y + 44); x.fill(); }
    x.fillStyle = 'rgba(30,30,30,0.7)'; x.font = 'bold 30px Arial'; x.fillText('1000 KG', X + 60, Y + 150);
    x.fillStyle = 'rgba(60,40,20,0.25)'; x.fillRect(X, Y + S - 50, S, 42);
  }
  // 4: steel plate with bolts
  {
    const [X, Y] = at(4); x.fillStyle = '#3d4044'; x.fillRect(X, Y, S, S); speck(x, X, Y, 800, 0.06);
    for (const [px, py] of [[30, 30], [S - 30, 30], [30, S - 30], [S - 30, S - 30], [S / 2, 30], [S / 2, S - 30]]) {
      x.fillStyle = '#5a5e63'; x.beginPath(); x.arc(X + px, Y + py, 12, 0, 6.3); x.fill();
      hx.fillStyle = '#ffffff'; hx.beginPath(); hx.arc(X + px, Y + py, 12, 0, 6.3); hx.fill();
    }
    x.fillStyle = 'rgba(120,60,20,0.25)'; x.fillRect(X, Y + S - 40, S, 40);
  }
  // 5: galvanised cable tray, perforated
  { const [X, Y] = at(5); x.fillStyle = '#8e9296'; x.fillRect(X, Y, S, S); speck(x, X, Y, 1500, 0.07); for (let i = 0; i < 8; i++) for (let j = 0; j < 8; j++) { x.fillStyle = '#2a2c2e'; x.fillRect(X + 10 + i * 31, Y + 12 + j * 31, 10, 5); hx.fillStyle = '#303030'; hx.fillRect(X + 10 + i * 31, Y + 12 + j * 31, 10, 5); } }
  // 6: cable rubber
  { const [X, Y] = at(6); x.fillStyle = '#0d0d0e'; x.fillRect(X, Y, S, S); for (let k = 0; k < 40; k++) { x.fillStyle = 'rgba(255,255,255,0.04)'; x.fillRect(X, Y + r() * S, S, 2); } }
  // 7: camera / floodlight bodies: dark grey with panel seams and vents
  {
    const [X, Y] = at(7); x.fillStyle = '#2b2d31'; x.fillRect(X, Y, S, S); speck(x, X, Y, 800, 0.05);
    x.strokeStyle = 'rgba(0,0,0,0.6)'; x.lineWidth = 2; x.strokeRect(X + 16, Y + 16, S - 32, S - 32);
    for (let k = 0; k < 10; k++) { x.fillStyle = '#111'; x.fillRect(X + 40, Y + 60 + k * 14, S - 80, 6); hx.fillStyle = '#404040'; hx.fillRect(X + 40, Y + 60 + k * 14, S - 80, 6); }
  }
  const map = new THREE.CanvasTexture(cc); map.colorSpace = THREE.SRGBColorSpace; map.anisotropy = 4;
  const mr = new THREE.CanvasTexture(mc);
  TEX = { map, normal: toNormal(hc, 3), mr };
  return TEX;
}

// banner art (invented sponsors), two rows: grid-side banner, then the back banner. Wraps along u.
let BAN = null;
function bannerTextures() {
  if (BAN) return BAN;
  const W = 1024, H = 256, r = mulberry32(23);
  const c = document.createElement('canvas'); c.width = W; c.height = H;
  const x = c.getContext('2d');
  // row 0 (front, v 0.5..1 → canvas y 0..128): chequer band + league name
  let g = x.createLinearGradient(0, 0, W, 0); g.addColorStop(0, '#0f0f12'); g.addColorStop(1, '#25262c');
  x.fillStyle = g; x.fillRect(0, 0, W, 128);
  for (let i = 0; i < 32; i++) for (let j = 0; j < 2; j++) { x.fillStyle = (i + j) % 2 ? '#f2f2f2' : '#111'; x.fillRect(i * 12, 8 + j * 12, 12, 12); x.fillRect(W - 384 + i * 12, 96 + j * 12, 12, 12); }
  x.fillStyle = '#ff4d1a'; x.font = 'italic 900 64px Arial Black, Arial'; x.textBaseline = 'middle'; x.fillText('BURNING TIRES', 400, 62);
  x.fillStyle = '#ffffff'; x.font = 'bold 22px Arial'; x.fillText('START  ·  FINISH', 40, 76);
  // row 1 (back): two invented sponsors side by side
  g = x.createLinearGradient(0, 128, W, 256); g.addColorStop(0, '#0047ff'); g.addColorStop(0.5, '#00a0ff'); g.addColorStop(0.5, '#ff3d00'); g.addColorStop(1, '#ff9100');
  x.fillStyle = g; x.fillRect(0, 128, W, 128);
  x.fillStyle = '#fff'; x.font = 'italic 900 62px Arial Black, Arial'; x.fillText('APEX OIL', 40, 186); x.fillText('NITRO-X', 560, 186);
  x.font = 'bold 18px Arial'; x.fillText('FULL SYNTHETIC', 46, 232); x.fillText('ENERGY FOR THE NIGHT', 566, 232);
  // hems, grommets (both rows)
  for (const y0 of [0, 128]) {
    x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(0, y0, W, 5); x.fillRect(0, y0 + 123, W, 5);
    for (let k = 0; k < 16; k++) for (const yy of [y0 + 8, y0 + 120]) { x.fillStyle = '#c8c8c8'; x.beginPath(); x.arc(32 + k * 64, yy, 4, 0, 6.3); x.fill(); x.fillStyle = '#333'; x.beginPath(); x.arc(32 + k * 64, yy, 2, 0, 6.3); x.fill(); }
  }
  // fabric weave
  for (let k = 0; k < 9000; k++) { x.fillStyle = `rgba(${r() < 0.5 ? '255,255,255' : '0,0,0'},0.04)`; x.fillRect(r() * W, r() * H, 2, 1); }
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.wrapS = THREE.RepeatWrapping; map.anisotropy = 4;
  // wrinkles: tension lines fanning from the grommets, soft vertical sag
  const hc = document.createElement('canvas'); hc.width = 512; hc.height = 128;
  const h = hc.getContext('2d'); h.fillStyle = '#808080'; h.fillRect(0, 0, 512, 128);
  h.filter = 'blur(3px)';
  for (let k = 0; k < 70; k++) {
    const x0 = r() * 512, y0 = r() < 0.5 ? 0 : 128, len = 20 + r() * 50, a = (y0 ? -1 : 1) * (0.5 + r() * 1.2) + (r() - 0.5);
    h.strokeStyle = r() < 0.5 ? 'rgba(255,255,255,0.35)' : 'rgba(0,0,0,0.3)'; h.lineWidth = 2 + r() * 4;
    h.beginPath(); h.moveTo(x0, y0); h.lineTo(x0 + Math.cos(a) * len * 0.4, y0 + Math.sin(Math.abs(a)) * len * (y0 ? -1 : 1)); h.stroke();
  }
  for (let k = 0; k < 14; k++) { h.fillStyle = `rgba(${r() < 0.5 ? '255,255,255' : '0,0,0'},0.12)`; h.fillRect(r() * 512, 0, 6 + r() * 14, 128); }
  h.filter = 'none';
  const normal = toNormal(hc, 2.2, true); normal.wrapS = normal.wrapT = THREE.RepeatWrapping;
  BAN = { map, normal };
  return BAN;
}

// ---------------------------------------------------------------- geometry helpers
const INSET = 2 / 1024;
function cellUV(g, cell) {
  const u0 = (cell % 4) * 0.25, v1 = 1 - Math.floor(cell / 4) * 0.5, uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setXY(i, u0 + INSET + uv.getX(i) * (0.25 - 2 * INSET), v1 - 0.5 + INSET + uv.getY(i) * (0.5 - 2 * INSET));
  return g;
}
function clean(g, keep = ['position', 'normal', 'uv']) {
  g = g.index ? g.toNonIndexed() : g;
  for (const k of Object.keys(g.attributes)) if (!keep.includes(k)) g.deleteAttribute(k);
  return g;
}
const boxAt = (w, h, d, x, y, z, rx = 0, ry = 0, rz = 0) => {
  const g = new THREE.BoxGeometry(w, h, d);
  if (rx || ry || rz) g.applyMatrix4(new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(rx, ry, rz)));
  return g.translate(x, y, z);
};
// a row of square lattice tiles on a plane: along axis a (length L), across axis b (size B), offset n
function latticeStrip(origin, along, across, L, B) {
  const n = Math.max(1, Math.round(L / B)), step = L / n, parts = [];
  const nrm = new THREE.Vector3().crossVectors(along, across).normalize();
  for (let k = 0; k < n; k++) {
    const g = new THREE.PlaneGeometry(1, 1);
    const m = new THREE.Matrix4().makeBasis(along.clone().multiplyScalar(step), across.clone().multiplyScalar(B), nrm);
    m.setPosition(origin.clone().addScaledVector(along, step * (k + 0.5)).addScaledVector(across, B * 0.5));
    g.applyMatrix4(m);
    parts.push(cellUV(clean(g), CELLS.lattice));
  }
  return parts;
}
// a box truss: four lattice faces + four corner chords, along +X (beam) or +Y (leg)
function truss(axis, p0, L, w, d) {
  const parts = [];
  const A = axis === 'x' ? new THREE.Vector3(1, 0, 0) : new THREE.Vector3(0, 1, 0);
  const B = axis === 'x' ? new THREE.Vector3(0, 1, 0) : new THREE.Vector3(1, 0, 0);
  const C = new THREE.Vector3(0, 0, 1);
  // faces at ±d/2 along C (size w along B) and at ±w/2 along B (size d along C)
  for (const s of [-1, 1]) {
    parts.push(...latticeStrip(p0.clone().addScaledVector(B, -w / 2).addScaledVector(C, s * d / 2), A, B, L, w));
    parts.push(...latticeStrip(p0.clone().addScaledVector(C, -d / 2).addScaledVector(B, s * w / 2), A, C, L, d));
  }
  const ch = 0.09;
  for (const sb of [-1, 1]) for (const sc of [-1, 1]) {
    const c = p0.clone().addScaledVector(A, L / 2).addScaledVector(B, sb * w / 2).addScaledVector(C, sc * d / 2);
    const g = axis === 'x' ? new THREE.CylinderGeometry(ch / 2, ch / 2, L, 6).rotateZ(Math.PI / 2) : new THREE.CylinderGeometry(ch / 2, ch / 2, L, 6);
    parts.push(cellUV(clean(g.translate(c.x, c.y, c.z)), CELLS.alu));
  }
  return parts;
}

// ---------------------------------------------------------------- the gantry
export function createStartGantry(span) {
  const group = new THREE.Group(); group.name = 'start-gantry';
  const T = structureTextures(), BT = bannerTextures();
  const half = span / 2, lightsX = span * 0.17;
  const BEAM_Y = 8.2, BH = 1.4, BD = 1.0, LEG = 0.8, TOP = BEAM_Y + BH / 2;
  const S = [];
  const add = (g, cell) => S.push(cellUV(clean(g), cell));
  // truss beam and legs, base plates, ballast
  S.push(...truss('x', new THREE.Vector3(-half + LEG / 2, BEAM_Y, 0), span - LEG, BH, BD));
  for (const sx of [-1, 1]) {
    S.push(...truss('y', new THREE.Vector3(sx * half, 0.12, 0), TOP + 0.08 - 0.12, LEG, LEG));
    add(boxAt(1.5, 0.08, 1.5, sx * half, 0.04, 0), CELLS.plate);
    add(boxAt(LEG + 0.12, 0.06, LEG + 0.12, sx * half, TOP + 0.11, 0), CELLS.plate); // leg cap
    for (const sz of [-1, 1]) add(boxAt(0.6, 0.6, 1.2, sx * (half + 1.08), 0.3, sz * 0.62), CELLS.concrete);
  }
  // cable tray along the beam top, a cable run down the right leg into a junction box
  add(boxAt(span - LEG, 0.07, 0.3, 0, TOP + 0.04, 0.25), CELLS.tray);
  add(boxAt(0.07, TOP - 0.3, 0.07, half - LEG / 2 - 0.06, (TOP + 0.3) / 2, LEG / 2 + 0.06), CELLS.cable);
  add(boxAt(0.12, 0.12, 0.6, half - LEG / 2 - 0.06, TOP + 0.02, 0.15), CELLS.cable);
  add(boxAt(0.5, 0.7, 0.3, half - LEG / 2 - 0.2, 1.2, LEG / 2 + 0.2), CELLS.body);
  // start-light pods (hung on the grid side), visors, abort row housing, display housing
  const lamps = [], glare = [];
  const lampGeo = (g, idx) => { g = clean(g); g.setAttribute('aLamp', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count).fill(idx), 1)); lamps.push(g); };
  const glareGeo = (x, y, z, size, idx, kind = 0) => {
    const g = clean(new THREE.PlaneGeometry(size, size).rotateY(Math.PI).translate(x, y, z));
    const n = g.attributes.position.count;
    g.setAttribute('aLamp', new THREE.Float32BufferAttribute(new Float32Array(n).fill(idx), 1));
    g.setAttribute('aKind', new THREE.Float32BufferAttribute(new Float32Array(n).fill(kind), 1));
    glare.push(g);
  };
  const pods = [];
  for (let k = 0; k < 5; k++) {
    const x = lightsX + (k - 2) * 1.1;
    add(boxAt(0.9, 1.8, 0.5, x, BEAM_Y, -0.75), CELLS.black);
    add(boxAt(0.12, 0.25, 0.3, x, TOP + 0.05, -0.6), CELLS.black); // hanger
    const pod = [];
    for (let rr = 0; rr < 2; rr++) {
      const y = BEAM_Y + 0.4 - rr * 0.78, idx = k * 2 + rr;
      // deep visor: a half-tube hood over the top and sides
      const hood = new THREE.CylinderGeometry(0.33, 0.33, 0.42, 9, 1, true, Math.PI - 1.95, 3.9).rotateX(Math.PI / 2).translate(x, y, -1.21);
      add(hood, CELLS.black);
      lampGeo(new THREE.CircleGeometry(0.27, 14).rotateY(Math.PI).translate(x, y, -1.005), idx);
      glareGeo(x, y, -1.03, 1.3, idx);
      pod.push(idx);
    }
    pods.push(pod);
    // amber abort lamp below the pod
    lampGeo(new THREE.CircleGeometry(0.1, 10).rotateY(Math.PI).translate(x, BEAM_Y - 1.18, -0.91), 10 + k);
    glareGeo(x, BEAM_Y - 1.18, -0.93, 0.6, 10 + k);
  }
  add(boxAt(4.9, 0.32, 0.3, lightsX, BEAM_Y - 1.18, -0.75), CELLS.black);
  for (const sx of [-1, 1]) add(boxAt(0.06, 0.25, 0.06, lightsX + sx * 2.2, BEAM_Y - 0.95, -0.75), CELLS.alu);
  // lap / clock display on top of the beam above the pods
  add(boxAt(1.7, 0.62, 0.3, lightsX, TOP + 0.42, -0.2), CELLS.black);
  add(boxAt(0.1, 0.12, 0.1, lightsX - 0.6, TOP + 0.08, -0.2), CELLS.alu); add(boxAt(0.1, 0.12, 0.1, lightsX + 0.6, TOP + 0.08, -0.2), CELLS.alu);
  lampGeo(new THREE.PlaneGeometry(1.52, 0.46).rotateY(Math.PI).translate(lightsX, TOP + 0.42, -0.356), 15);
  // floodlights on the beam, aimed down at the banners (two per side)
  const floods = [[-half * 0.62, -1], [-half * 0.12, -1], [-half * 0.45, 1], [half * 0.45, 1]];
  floods.forEach(([fx, side], i) => {
    const z = side * 0.42, tilt = side * -0.95;
    add(boxAt(0.06, 0.32, 0.06, fx, TOP + 0.16, z), CELLS.alu);
    const head = boxAt(0.42, 0.26, 0.18, 0, 0, 0, tilt, side < 0 ? Math.PI : 0, 0).translate(fx, TOP + 0.36, z + side * 0.06);
    add(head, CELLS.body);
    const lens = new THREE.PlaneGeometry(0.36, 0.2).applyMatrix4(new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(tilt, side < 0 ? Math.PI : 0, 0)));
    const off = new THREE.Vector3(0, 0, 0.092).applyEuler(new THREE.Euler(tilt, side < 0 ? Math.PI : 0, 0));
    lampGeo(lens.translate(fx + off.x, TOP + 0.36 + off.y, z + side * 0.06 + off.z), 16 + i);
  });
  // TV camera platform on the left leg, facing down the grid
  {
    const px = -half - 1.15, py = 5.2;
    add(boxAt(1.5, 0.1, 1.5, px, py, 0), CELLS.plate);
    add(boxAt(0.12, 0.5, 0.12, px + 0.5, py - 0.3, 0.5, 0, 0, -0.9), CELLS.alu);
    add(boxAt(0.12, 0.5, 0.12, px + 0.5, py - 0.3, -0.5, 0, 0, -0.9), CELLS.alu);
    for (const [w, d, x0, z0] of [[1.5, 0.05, px, -0.73], [1.5, 0.05, px, 0.73], [0.05, 1.5, px - 0.73, 0]]) add(boxAt(w, 0.05, d, x0, py + 1.0, z0), CELLS.alu);
    for (const [x0, z0] of [[px - 0.73, -0.73], [px - 0.73, 0.73], [px + 0.2, -0.73], [px + 0.2, 0.73]]) add(boxAt(0.05, 1.0, 0.05, x0, py + 0.5, z0), CELLS.alu);
    // tripod + camera body, lens, viewfinder, operator's handle
    for (let k = 0; k < 3; k++) { const a = k * 2.09; add(boxAt(0.035, 1.0, 0.035, px + Math.cos(a) * 0.18, py + 0.48, Math.sin(a) * 0.18, Math.sin(a) * 0.18, 0, -Math.cos(a) * 0.18), CELLS.cable); }
    add(boxAt(0.3, 0.38, 0.62, px, py + 1.2, 0.05), CELLS.body);
    add(new THREE.CylinderGeometry(0.1, 0.12, 0.42, 10).rotateX(Math.PI / 2).translate(px, py + 1.22, -0.45), CELLS.black);
    add(boxAt(0.16, 0.12, 0.16, px - 0.2, py + 1.42, 0.1), CELLS.body);
    add(boxAt(0.03, 0.03, 0.4, px + 0.1, py + 1.08, 0.45), CELLS.alu);
  }
  const structGeo = mergeGeometries(S); S.forEach((g) => g.dispose());
  const structMat = new THREE.MeshStandardMaterial({
    map: T.map, normalMap: T.normal, roughnessMap: T.mr, metalnessMap: T.mr, roughness: 1, metalness: 1,
    alphaTest: 0.5, side: THREE.DoubleSide,
  });
  const structure = new THREE.Mesh(structGeo, structMat);
  structure.castShadow = true; structure.receiveShadow = true; structure.name = 'gantry-structure';

  // ---------------- lamps + display (one mesh, per-vertex lamp index, uniform array)
  const disp = document.createElement('canvas'); disp.width = 256; disp.height = 64;
  const dispTex = new THREE.CanvasTexture(disp); dispTex.colorSpace = THREE.SRGBColorSpace;
  const U = Uni({ uOn: new Array(20).fill(0), uGreen: 0, uFlash: 0, uFlood: 0 });
  U.uDisp = { value: dispTex }; U.uTime = PROP_TIME;
  const lampMat = new THREE.MeshStandardMaterial({ color: 0x111111, roughness: 0.25, metalness: 0 });
  {
    const aLamp = attribute('aLamp', 'float');
    const vOn = varying(U.uOn.element(int(aLamp.add(0.5))), 'vGantryOn');
    const vLUv = uv();
    const lc = select(aLamp.lessThan(9.5), select(U.uGreen.greaterThan(0.5), vec3(0.12, 1, 0.3), vec3(1, 0.05, 0.01)),
      select(aLamp.lessThan(14.5), vec3(1, 0.5, 0.04), vec3(1, 0.92, 0.78)));
    const isDisp = aLamp.greaterThan(14.5).and(aLamp.lessThan(15.5)), isFlood = aLamp.greaterThan(15.5);
    // dot-matrix display
    const dg = fract(vLUv.mul(vec2(128, 32))).sub(0.5);
    const dpx = tsmooth(0.5, 0.25, tmax(abs(dg.x), abs(dg.y)));
    // LED-pixel lens: a grid of bright points under a dark diffuser
    const lg = fract(vLUv.mul(11)).sub(0.5);
    const ld = tsmooth(0.42, 0.16, length(lg));
    const rim = tsmooth(0.5, 0.44, length(vLUv.sub(0.5)));
    slots(lampMat, {
      color: () => vec4(select(isDisp, vec3(0.015), select(isFlood, vec3(0.3), mix(vec3(0.02), lc.mul(0.06), ld))), 1),
      emissive: () => select(isDisp, texture(dispTex, vLUv).rgb.mul(dpx).mul(3),
        select(isFlood, lc.mul(vOn).mul(4), lc.mul(vOn).mul(ld.mul(1.7).add(0.3)).mul(rim).mul(5))),
    });
  }
  const lampMesh = new THREE.Mesh(mergeGeometries(lamps), lampMat);
  lamps.forEach((g) => g.dispose());
  lampMesh.name = 'gantry-lamps';

  // ---------------- banners (one mesh, flutter + flood gradient)
  const bannerMat = new THREE.MeshStandardMaterial({ map: BT.map, emissive: 0xffffff, emissiveMap: BT.map, emissiveIntensity: 0.4, normalMap: BT.normal, roughness: 0.75, side: THREE.DoubleSide });
  const BU = Uni({ uWind: 1 });
  BU.uTime = PROP_TIME;
  {
    const aEdge = attribute('aEdge', 'vec3');
    const bWave = (e, wl) => {
      const x = e.x.mul(wl), t = PROP_TIME;
      const pin = sqrt(tclamp(e.y.mul(4).mul(float(1).sub(e.y)), 0, 1)).mul(tsmooth(0, 0.6, x)).mul(tsmooth(0, 0.6, wl.sub(x)));
      return sin(x.mul(1.7).sub(t.mul(2.1)).add(e.y.mul(1.5))).mul(0.6).add(sin(x.mul(4.1).add(t.mul(3.3))).mul(0.25))
        .add(sin(x.mul(0.6).add(t.mul(0.9))).mul(0.4)).mul(0.035).mul(BU.uWind).mul(pin);
    };
    const bD = bWave(aEdge.xy, aEdge.z), bD2 = bWave(aEdge.xy.add(vec2(float(0.05).div(aEdge.z), 0)), aEdge.z);
    // the flutter's tilt, added to the (normal-mapped) normal as a view-space delta
    const bent = normalize(normalGeometry.add(vec3(bD2.sub(bD).div(0.05).negate(), 0, 0).mul(sign(normalGeometry.z))));
    const dN = varying(transformNormalToView(bent).sub(transformNormalToView(normalGeometry)), 'vBannerDN');
    slots(bannerMat, {
      position: () => positionLocal.add(normalGeometry.mul(bD)),
      normal: () => normalize(materialNormal.add(dN.mul(faceDirection))),
      // lit from the floodlights above
      emissive: () => materialEmissive.mul(pow(tclamp(aEdge.y, 0, 1), 1.4).mul(0.7).add(0.3)),
    });
  }
  const banners = [];
  const banner = (x0, x1, z, row, face) => {
    const W = x1 - x0, Hb = BH - 0.22, segX = Math.max(8, Math.round(W / 0.7));
    const g = clean(new THREE.PlaneGeometry(W, Hb, segX, 3));
    const uv = g.attributes.uv, n = uv.count, e = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) {
      const u = uv.getX(i), v = uv.getY(i);
      e[i * 3] = u; e[i * 3 + 1] = v; e[i * 3 + 2] = W;
      uv.setXY(i, u * (W / (Hb * 8)), row ? v * 0.5 : 0.5 + v * 0.5);
    }
    g.setAttribute('aEdge', new THREE.BufferAttribute(e, 3));
    if (face < 0) g.rotateY(Math.PI);
    g.translate((x0 + x1) / 2, BEAM_Y, z);
    banners.push(g);
  };
  banner(-half + LEG / 2 + 0.3, lightsX - 2.9, -BD / 2 - 0.06, 0, -1);
  banner(-half + LEG / 2 + 0.3, half - LEG / 2 - 0.3, BD / 2 + 0.06, 1, 1);
  const bannerMesh = new THREE.Mesh(mergeGeometries(banners), bannerMat);
  banners.forEach((g) => g.dispose());
  bannerMesh.castShadow = true; bannerMesh.receiveShadow = true; bannerMesh.name = 'gantry-banners';

  // ---------------- additive: lamp glare (fades with viewing angle) + green flash on the track
  glareGeo(0, 0, 0, 1, 0, 1);
  { // turn the last quad into the ground flash decal in front of the line
    const g = glare[glare.length - 1];
    g.copy(clean(new THREE.PlaneGeometry(span, 14).rotateX(-Math.PI / 2).translate(0, 0.05, -7.5)));
    const n = g.attributes.position.count;
    g.setAttribute('aLamp', new THREE.Float32BufferAttribute(new Float32Array(n), 1));
    g.setAttribute('aKind', new THREE.Float32BufferAttribute(new Float32Array(n).fill(1), 1));
  }
  const glareMat = new NodeMaterial();
  glareMat.transparent = true; glareMat.depthWrite = false; glareMat.blending = THREE.AdditiveBlending; glareMat.fog = false;
  {
    const aLamp = attribute('aLamp', 'float'), aKind = attribute('aKind', 'float');
    const n = normalize(modelWorldMatrix.mul(vec4(0, 0, -1, 0)).xyz);
    const V = normalize(cameraPosition.sub(positionWorld));
    const vA = varying(select(aKind.lessThan(0.5), U.uOn.element(int(aLamp.add(0.5))).mul(pow(tmax(dot(V, n), 0), 3)), U.uFlash), 'vGlareA');
    const vC = varying(select(aKind.lessThan(0.5),
      select(aLamp.lessThan(9.5), select(U.uGreen.greaterThan(0.5), vec3(0.2, 1, 0.4), vec3(1, 0.12, 0.03)), vec3(1, 0.55, 0.08)),
      vec3(0.8, 1, 0.85)), 'vGlareC');
    const vUv = uv(), p = vUv.sub(0.5), r = length(p).mul(2);
    const lampA = pow(tmax(float(1).sub(r), 0), 3).mul(0.9).add(tmax(float(1).sub(abs(p.y).mul(40)), 0).mul(tmax(float(1).sub(r), 0)).mul(0.25));
    const flashA = vUv.y.mul(vUv.y).mul(tsmooth(0, 0.15, vUv.x)).mul(tsmooth(1, 0.85, vUv.x)).mul(0.55); // brightest at the gantry
    const a = select(aKind.lessThan(0.5), lampA, flashA);
    glareMat.fragmentNode = vec4(vC.mul(a).mul(vA).mul(float(1).sub(fogFactor())), 1);
    fxOut(glareMat);
  }
  const glareMesh = new THREE.Mesh(mergeGeometries(glare), glareMat);
  glare.forEach((g) => g.dispose());
  glareMesh.renderOrder = 5; glareMesh.userData.noShadow = true; glareMesh.userData.noFrame = true; glareMesh.name = 'gantry-glare';
  glareMesh.frustumCulled = false;

  group.add(structure, lampMesh, bannerMesh, glareMesh);

  // ---------------- state
  const st = { n: 0, green: false, greenT: -1e9, abort: false, text: '' };
  const on = U.uOn.array;
  const setLights = (n, green = false) => {
    if (green && !st.green) st.greenT = PROP_TIME.value;
    st.n = n; st.green = green;
    U.uGreen.value = green ? 1 : 0;
    for (let k = 0; k < 5; k++) on[k * 2] = on[k * 2 + 1] = green || k < n ? 1 : 0; // LED snap: instant on/off
  };
  const setDisplay = (text, color = '#ffb020') => {
    const key = text + color;
    if (key === st.text) return; // redraw only when the value changes
    st.text = key;
    const x = disp.getContext('2d');
    x.fillStyle = '#000'; x.fillRect(0, 0, 256, 64);
    x.fillStyle = color; x.font = 'bold 46px "Courier New", monospace'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText(text, 128, 34);
    dispTex.needsUpdate = true;
  };
  const setAbort = (v) => { st.abort = v; };
  // per-frame: abort blinking, flash decay, floodlights from the banner (night) level
  lampMesh.onBeforeRender = () => {
    const t = PROP_TIME.value;
    const amber = st.abort && (t * 2.5) % 1 < 0.55 ? 1 : 0;
    for (let k = 10; k < 15; k++) on[k] = amber;
    const ei = bannerMat.emissiveIntensity;
    const flood = Math.min(1, Math.max(0, (ei - 0.7) / 0.9));
    for (let k = 16; k < 20; k++) on[k] = flood;
    U.uFlash.value = st.green ? Math.exp(-Math.max(0, t - st.greenT) * 3.5) : 0;
  };
  setLights(0);
  setDisplay('--:--');
  const dispose = () => {
    for (const m of [structure, lampMesh, bannerMesh, glareMesh]) { m.geometry.dispose(); m.material.dispose(); }
    dispTex.dispose();
  };
  return { group, bannerMat, lights: pods, setLights, lightsX, setDisplay, setAbort, wind: BU.uWind, dispose };
}
