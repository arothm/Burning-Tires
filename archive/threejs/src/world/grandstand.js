// Grandstand along the main straight: stepped concrete risers with seat rows and aisles (texture),
// sponsor boards, safety glass and railings, a steel roof on alpha-tested lattice trusses with
// lighting rigs and PA speakers, and a crowd of instanced camera-facing spectator cards animated
// entirely in the vertex shader (idle sway and head turns, cheering, Mexican wave, everyone up at
// the finish), plus camera-flash sparkles at night. Five draw calls.
import * as THREE from 'three';
import { mulberry32 } from '../core/textures.js';
import { NodeMaterial } from 'three/webgpu';
import {
  uv, texture, attribute, varying, vec2, vec3, vec4, float, fract, sin, dot, floor, exp, pow, abs, length, normalize, step as tstep,
  smoothstep as tsmooth, max as tmax, mix, select, materialReference, materialEmissive, modelWorldMatrix, modelWorldMatrixInverse,
  cameraPosition, cameraViewMatrix, positionGeometry,
} from 'three/tsl';
import { slots, U as Uni, fxOut, spriteGeometry, spriteClip, pointCoord, viewDepth, pxToWorld } from '../core/nodeMat.js';

const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
const gHash = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));

// ---------------------------------------------------------------- structure atlas (u = one 8 m bay)
// rows (canvas y): seats 0-256, riser 256-352, sponsors 352-448, back wall 448-576, roof under 576-768,
// roof top 768-832, rig body 832-896, rig lamps 896-960, speaker 960-1024
const R = { seats: [0, 256], riser: [256, 352], sponsor: [352, 448], back: [448, 576], under: [576, 768], top: [768, 832], rig: [832, 896], lamps: [896, 960], speaker: [960, 1024] };
const AISLE = [0.44, 0.56];
let ATL = null;
function structureAtlas() {
  if (ATL) return ATL;
  const W = 1024, H = 1024, r = mulberry32(61);
  const [c, x] = canvas(W, H), [ec, ex] = canvas(W, H);
  ex.fillStyle = '#000'; ex.fillRect(0, 0, W, H);
  const noise = (y0, y1, n, a) => { for (let i = 0; i < n; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},${a})`; x.fillRect(r() * W, y0 + r() * (y1 - y0), 1 + r() * 3, 1 + r() * 2); } };
  // seats: walkway at the front (bottom of the region), a seat row with backs; an aisle with two steps
  {
    const [y0, y1] = R.seats, h = y1 - y0;
    x.fillStyle = '#8d8b86'; x.fillRect(0, y0, W, h); noise(y0, y1, 3000, 0.05);
    const seatW = (W * (1 - (AISLE[1] - AISLE[0]))) / 16;
    let k = 0;
    for (let px = 0; px < W; px += seatW) {
      const mid = (px + seatW / 2) / W;
      if (mid > AISLE[0] && mid < AISLE[1]) { px = AISLE[1] * W - seatW; continue; }
      const col = k++ % 9 === 4 ? '#d8d8d8' : '#1f5fb4';
      // seat pan (front) and back (rear edge = top of the region)
      x.fillStyle = col; x.beginPath(); x.roundRect(px + 4, y0 + h * 0.3, seatW - 8, h * 0.28, 6); x.fill();
      x.fillStyle = '#123a70'; x.fillRect(px + 6, y0 + h * 0.3, seatW - 12, 6);
      x.fillStyle = col; x.beginPath(); x.roundRect(px + 6, y0 + 8, seatW - 12, h * 0.2, 8); x.fill();
      x.fillStyle = 'rgba(255,255,255,0.35)'; x.fillRect(px + 10, y0 + 12, seatW - 20, 4); // plastic sheen
      x.fillStyle = 'rgba(0,0,0,0.3)'; x.fillRect(px + 4, y0 + h * 0.58, seatW - 8, 6);
    }
    // aisle steps with yellow nosings
    const ax0 = AISLE[0] * W, ax1 = AISLE[1] * W;
    x.fillStyle = '#9a9892'; x.fillRect(ax0, y0, ax1 - ax0, h);
    for (const yy of [y0 + h * 0.5, y0 + h - 8]) { x.fillStyle = '#e8c020'; x.fillRect(ax0, yy, ax1 - ax0, 8); x.fillStyle = 'rgba(0,0,0,0.3)'; x.fillRect(ax0, yy - 8, ax1 - ax0, 8); }
    x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(ax0, y0, 4, h); x.fillRect(ax1 - 4, y0, 4, h);
    x.fillStyle = 'rgba(0,0,0,0.2)'; x.fillRect(0, y1 - 10, W, 10); // front edge
  }
  // riser: concrete with stains and row letters
  { const [y0, y1] = R.riser; x.fillStyle = '#9b9892'; x.fillRect(0, y0, W, y1 - y0); noise(y0, y1, 1500, 0.06); for (let i = 0; i < 30; i++) { x.fillStyle = 'rgba(60,50,40,0.15)'; x.fillRect(r() * W, y0 + 20, 3 + r() * 6, (y1 - y0) - 20); } x.fillStyle = 'rgba(30,30,30,0.6)'; x.font = 'bold 30px Arial'; x.fillText('ROW', AISLE[0] * W + 12, y0 + 60); }
  // sponsor boards (invented brands)
  {
    const [y0, y1] = R.sponsor, h = y1 - y0;
    const ads = [['#ff3d00', '#fff', 'NITRO-X'], ['#0047ff', '#fff', 'APEX OIL'], ['#1b5e20', '#fff', 'GRIPMAX'], ['#f5f5f5', '#d10000', 'VELOCITY TV']];
    ads.forEach(([bg, fg, t], i) => {
      const x0 = i * W / 4;
      x.fillStyle = bg; x.fillRect(x0, y0, W / 4, h);
      x.fillStyle = fg; x.font = 'italic 900 44px Arial Black, Arial'; x.textBaseline = 'middle'; x.fillText(t, x0 + 14, y0 + h / 2, W / 4 - 28);
      x.fillStyle = 'rgba(0,0,0,0.4)'; x.fillRect(x0, y0, 3, h);
    });
  }
  // back wall: concrete panels with vents
  { const [y0, y1] = R.back; x.fillStyle = '#85827c'; x.fillRect(0, y0, W, y1 - y0); noise(y0, y1, 2000, 0.06); for (let k = 0; k < 4; k++) { x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(k * 256, y0, 3, y1 - y0); x.fillStyle = '#3a3d40'; x.fillRect(k * 256 + 90, y0 + 30, 70, 40); for (let s = 0; s < 6; s++) { x.fillStyle = '#1c1e20'; x.fillRect(k * 256 + 94, y0 + 34 + s * 6, 62, 3); } } }
  // roof underside: corrugated steel with purlins (emissive at night: floodlit)
  {
    const [y0, y1] = R.under, h = y1 - y0;
    for (let i = 0; i < W; i += 16) { const g = x.createLinearGradient(i, 0, i + 16, 0); g.addColorStop(0, '#b9bcc0'); g.addColorStop(0.5, '#e2e4e6'); g.addColorStop(1, '#a9acb0'); x.fillStyle = g; x.fillRect(i, y0, 16, h); }
    for (let k = 0; k < 4; k++) { x.fillStyle = '#6a6d70'; x.fillRect(0, y0 + 20 + k * 48, W, 6); }
    const g = ex.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, '#2a2a2a'); g.addColorStop(1, '#bdbdbd'); ex.fillStyle = g; ex.fillRect(0, y0, W, h); // brighter toward the front edge
  }
  { const [y0, y1] = R.top; x.fillStyle = '#c4c7ca'; x.fillRect(0, y0, W, y1 - y0); for (let i = 0; i < W; i += 16) { x.fillStyle = 'rgba(0,0,0,0.12)'; x.fillRect(i, y0, 3, y1 - y0); } }
  { const [y0, y1] = R.rig; x.fillStyle = '#2b2d30'; x.fillRect(0, y0, W, y1 - y0); noise(y0, y1, 600, 0.05); }
  {
    const [y0, y1] = R.lamps; x.fillStyle = '#1a1b1d'; x.fillRect(0, y0, W, y1 - y0);
    for (let i = 0; i < 16; i++) { const cx = 32 + i * 64; x.fillStyle = '#d8d8d0'; x.beginPath(); x.arc(cx, y0 + 32, 20, 0, 6.3); x.fill(); const g = ex.createRadialGradient(cx, y0 + 32, 2, cx, y0 + 32, 26); g.addColorStop(0, '#ffffff'); g.addColorStop(1, '#000000'); ex.fillStyle = g; ex.fillRect(cx - 32, y0, 64, 64); }
  }
  { const [y0, y1] = R.speaker; x.fillStyle = '#202124'; x.fillRect(0, y0, W, y1 - y0); for (let i = 0; i < 8; i++) { x.fillStyle = '#0d0d0e'; x.beginPath(); x.arc(64 + i * 128, y0 + 32, 22, 0, 6.3); x.fill(); } }
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.anisotropy = 8;
  const emis = new THREE.CanvasTexture(ec); emis.colorSpace = THREE.SRGBColorSpace;
  ATL = { map, emis };
  return ATL;
}
const regionV = (reg, v) => 1 - (reg[0] + v * (reg[1] - reg[0])) / 1024;

// lattice (truss) and railing, alpha-tested: rows truss 0-128, railing 128-256 (512 x 256)
let LAT = null;
function latticeAtlas() {
  if (LAT) return LAT;
  const [c, x] = canvas(512, 256);
  x.clearRect(0, 0, 512, 256);
  x.strokeStyle = '#d4d7da'; x.lineCap = 'square';
  x.lineWidth = 10; x.beginPath(); x.moveTo(0, 6); x.lineTo(512, 6); x.moveTo(0, 122); x.lineTo(512, 122); x.stroke();
  x.lineWidth = 6; x.beginPath(); for (let i = 0; i <= 8; i++) { const px = i * 64; x.moveTo(px, 6); x.lineTo(px + 32, 122); x.moveTo(px + 32, 122); x.lineTo(px + 64, 6); } x.stroke();
  // railing: top rail, mid rail, balusters
  x.strokeStyle = '#c0c4c8'; x.lineWidth = 8; x.beginPath(); x.moveTo(0, 134); x.lineTo(512, 134); x.stroke();
  x.lineWidth = 4; x.beginPath(); x.moveTo(0, 196); x.lineTo(512, 196); for (let i = 0; i < 512; i += 32) { x.moveTo(i + 4, 134); x.lineTo(i + 4, 256); } x.stroke();
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  LAT = t;
  return t;
}

// ---------------------------------------------------------------- spectators: 16 people x 4 frames
// frames: 0 seated, 1 seated looking aside, 2 standing cheer, 3 standing cheer (alternate)
// cell 64 x 128 px = 0.95 x 1.9 m, ground = the tread the person sits/stands on
let PEOPLE = null;
function peopleAtlas() {
  if (PEOPLE) return PEOPLE;
  const CW = 64, CH = 128, W = CW * 16, H = CH * 4, r = mulberry32(97);
  const [c, x] = canvas(W, H), [mc, mx] = canvas(W, H);
  const skins = ['#f1c27d', '#e0ac69', '#c68642', '#8d5524', '#ffdbac', '#a8714a'];
  const hairs = ['#1b140f', '#4a3020', '#b8925a', '#7a5a35', '#8a8a8a', '#2a1d14'];
  const hats = [null, null, 'cap', null, 'beanie', null, 'cap', null];
  const flagCols = [['#d32f2f', '#ffffff'], ['#1976d2', '#fbc02d'], ['#388e3c', '#ffffff'], ['#111111', '#ff4d1a']];
  const both = (fn) => { fn(x, false); fn(mx, true); };
  for (let v = 0; v < 16; v++) {
    const skin = skins[v % 6], hair = hairs[(v * 5) % 6], hat = hats[v % 8], flag = v % 5 === 2 ? flagCols[v % 4] : null, phone = v % 7 === 3;
    const bw = 14 + (v % 3) * 2;
    for (let f = 0; f < 4; f++) {
      const ox = v * CW + CW / 2, oy = f * CH + CH; // feet/ground
      const stand = f >= 2;
      const hipY = oy - (stand ? 62 : 30), shY = oy - (stand ? 100 : 68), headY = oy - (stand ? 112 : 80);
      const cloth = (ctx, m) => { ctx.fillStyle = m ? '#fff' : '#bdbdbd'; };
      const dark = (ctx, m) => { ctx.fillStyle = m ? '#000' : '#2d3340'; };
      // legs (trousers: dark, not tinted)
      both((ctx, m) => {
        dark(ctx, m);
        if (stand) { ctx.fillRect(ox - 9, hipY, 8, oy - hipY); ctx.fillRect(ox + 1, hipY, 8, oy - hipY); }
        else { ctx.fillRect(ox - 10, hipY, 20, 8); ctx.fillRect(ox - 10, hipY, 8, oy - hipY); ctx.fillRect(ox + 2, hipY, 8, oy - hipY); }
        // torso (tinted)
        cloth(ctx, m); ctx.beginPath(); ctx.roundRect(ox - bw / 2, shY, bw, hipY - shY + 4, 5); ctx.fill();
        // arms
        const armUp = (side, ang) => { ctx.save(); ctx.translate(ox + side * (bw / 2 - 2), shY + 3); ctx.rotate(ang); cloth(ctx, m); ctx.fillRect(-3, -30, 6, 30); ctx.fillStyle = m ? '#000' : skin; ctx.fillRect(-3, -36, 6, 7); ctx.restore(); };
        if (!stand) { cloth(ctx, m); ctx.fillRect(ox - bw / 2 - 5, shY + 2, 5, 26); ctx.fillRect(ox + bw / 2, shY + 2, 5, 26); ctx.fillStyle = m ? '#000' : skin; ctx.fillRect(ox - bw / 2 - 5, shY + 27, 5, 6); ctx.fillRect(ox + bw / 2, shY + 27, 5, 6); }
        else if (flag) { armUp(1, f === 2 ? 0.25 : 0.1); cloth(ctx, m); ctx.fillRect(ox - bw / 2 - 5, shY + 2, 5, 26); }
        else if (phone) { armUp(1, 0.15); armUp(-1, f === 2 ? -0.5 : -0.9); }
        else { armUp(1, f === 2 ? 0.45 : 0.2); armUp(-1, f === 2 ? -0.45 : -0.2); }
      });
      // neck, head, hair, hats (not tinted)
      x.fillStyle = skin; x.fillRect(ox - 3, headY + 6, 6, shY - headY - 4);
      x.beginPath(); x.ellipse(ox, headY, 8, 9.5, 0, 0, 6.3); x.fill();
      x.fillStyle = hair;
      if (f === 1) { x.beginPath(); x.ellipse(ox - 2, headY - 3, 8.5, 8, 0, Math.PI, 0); x.fill(); x.fillRect(ox - 9, headY - 3, 6, 9); x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(ox + 4, headY - 1, 2, 3); } // turned: hair to one side
      else { x.beginPath(); x.ellipse(ox, headY - 3, 9, 8, 0, Math.PI, 0); x.fill(); x.fillStyle = 'rgba(0,0,0,0.5)'; x.fillRect(ox - 4, headY, 2, 2); x.fillRect(ox + 2, headY, 2, 2); }
      if (hat === 'cap') { x.fillStyle = ['#d32f2f', '#1976d2', '#111'][v % 3]; x.beginPath(); x.ellipse(ox, headY - 5, 9.5, 6, 0, Math.PI, 0); x.fill(); x.fillRect(ox - 2, headY - 6, 13, 3); }
      if (hat === 'beanie') { x.fillStyle = ['#f57c00', '#7b1fa2'][v % 2]; x.beginPath(); x.ellipse(ox, headY - 4, 9.5, 9, 0, Math.PI, 0); x.fill(); }
      if (flag && f >= 2) { // flag on a pole in the raised right hand, waving
        const hx = ox + bw / 2 + 6, hy = shY - 34;
        x.strokeStyle = '#d8d8d8'; x.lineWidth = 2; x.beginPath(); x.moveTo(hx, hy + 10); x.lineTo(hx + 2, hy - 26); x.stroke();
        const wv = f === 2 ? 1 : -1;
        x.fillStyle = flag[0]; x.beginPath(); x.moveTo(hx + 2, hy - 26); x.quadraticCurveTo(hx + 12, hy - 26 + wv * 4, hx + 24, hy - 24); x.lineTo(hx + 24, hy - 10); x.quadraticCurveTo(hx + 12, hy - 12 - wv * 4, hx + 2, hy - 12); x.fill();
        x.fillStyle = flag[1]; x.fillRect(hx + 9, hy - 24, 5, 12);
      }
      if (phone && f >= 2) { x.fillStyle = '#111'; x.fillRect(ox + bw / 2 + 4, shY - 38, 7, 10); x.fillStyle = '#cfe4ff'; x.fillRect(ox + bw / 2 + 5, shY - 37, 5, 8); }
    }
  }
  void r;
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.generateMipmaps = true;
  const mask = new THREE.CanvasTexture(mc);
  PEOPLE = { map, mask };
  return PEOPLE;
}

// ---------------------------------------------------------------- builder
export function buildGrandstand(T, group, s0 = 60, len = 120) {
  const side = -1, base = T.wallOffset + 6.5, ROWS = 10, STEP_L = 1.1, STEP_H = 0.7, H0 = 0.6;
  const i0 = Math.floor(s0 / T.spacing), i1 = Math.floor((s0 + len) / T.spacing);
  const bay = 4; // ring step: one texture bay (~8 m) per quad
  const rings = []; for (let i = i0; i < i1; i += bay) rings.push(i); rings.push(i1);
  const P = (i, L, h) => new THREE.Vector3(T.px[i] + T.rx[i] * side * (base + L), T.py[i] + h, T.pz[i] + T.rz[i] * side * (base + L)); // L from the stand front
  const S = { pos: [], uv: [] }, Lt = { pos: [], uv: [] }, G = { pos: [], uv: [] };
  const quad = (B, a, b, c, d, u0, u1, v0, v1) => { // a,b at u0..u1 bottom (v0), c,d top (v1)
    B.pos.push(...a.toArray(), ...b.toArray(), ...c.toArray(), ...a.toArray(), ...c.toArray(), ...d.toArray());
    B.uv.push(u0, v0, u1, v0, u1, v1, u0, v0, u1, v1, u0, v1);
  };
  // a strip along the stand between two (L, h) profile points, one quad per bay
  const strip = (B, L0, h0, L1, h1, reg, flip = false, atlasV = regionV) => {
    for (let k = 0; k < rings.length - 1; k++) {
      const ia = rings[k], ib = rings[k + 1];
      const v0 = atlasV(reg, flip ? 0 : 1), v1 = atlasV(reg, flip ? 1 : 0);
      quad(B, P(ia, L0, h0), P(ib, L0, h0), P(ib, L1, h1), P(ia, L1, h1), 0, 1, v0, v1);
    }
  };
  // stepped seating: front wall (sponsor boards), risers and treads
  strip(S, 0, -0.1, 0, H0, R.sponsor);
  for (let k = 0; k < ROWS; k++) {
    const L = k * STEP_L, h = H0 + k * STEP_H;
    if (k > 0) strip(S, L, h - STEP_H, L, h, R.riser);
    strip(S, L, h, L + STEP_L, h, R.seats); // v: front of the tread = bottom of the region
  }
  const topH = H0 + (ROWS - 1) * STEP_H, backL = ROWS * STEP_L;
  strip(S, backL, topH, backL, 13.4, R.back);
  // roof: underside + top (both sides of one sheet would share uvs; two strips keep them distinct)
  strip(S, -1, 11.5, 13, 13.5, R.under);
  strip(S, -1, 11.56, 13, 13.56, R.top, true);
  // lighting rig under the front edge: lamps facing down, body front/back; PA speakers at each truss
  strip(S, 0.2, 10.95, 0.9, 10.95, R.lamps);
  strip(S, 0.2, 10.95, 0.2, 11.4, R.rig);
  strip(S, 0.9, 10.95, 0.9, 11.4, R.rig);
  const spk = [];
  for (const i of rings) {
    // lattice truss under the roof in the cross-section plane
    const a = P(i, -1, 11.5), b = P(i, backL, 13.25), c = P(i, backL, 12.0), d = P(i, -1, 11.05);
    Lt.pos.push(...d.toArray(), ...c.toArray(), ...b.toArray(), ...d.toArray(), ...b.toArray(), ...a.toArray());
    Lt.uv.push(0, 0.5, 1, 0.5, 1, 1, 0, 0.5, 1, 1, 0, 1);
    if (i !== rings[rings.length - 1]) spk.push(i + bay / 2);
  }
  for (const i of spk) {
    const ii = Math.min(i, i1);
    const c = P(ii, 1.6, 10.5), tx = T.tx[ii], tz = T.tz[ii], rx = T.rx[ii] * side, rz = T.rz[ii] * side;
    const corner = (a, b, h) => new THREE.Vector3(c.x + tx * a * 0.25 + rx * b * 0.2, c.y + h, c.z + tz * a * 0.25 + rz * b * 0.2);
    const v0 = regionV(R.speaker, 1), v1 = regionV(R.speaker, 0);
    for (const [p, q] of [[[-1, -1], [1, -1]], [[1, -1], [1, 1]], [[1, 1], [-1, 1]], [[-1, 1], [-1, -1]]]) quad(S, corner(p[0], p[1], -0.35), corner(q[0], q[1], -0.35), corner(q[0], q[1], 0.35), corner(p[0], p[1], 0.35), 0, 0.12, v0, v1);
  }
  // front railing (alpha) and safety glass on the front wall
  for (let k = 0; k < rings.length - 1; k++) {
    const ia = rings[k], ib = rings[k + 1];
    quad(Lt, P(ia, 0.04, H0), P(ib, 0.04, H0), P(ib, 0.04, H0 + 1.0), P(ia, 0.04, H0 + 1.0), 0, 4, 0, 0.5);
    quad(G, P(ia, 0.1, H0), P(ib, 0.1, H0), P(ib, 0.1, H0 + 0.95), P(ia, 0.1, H0 + 0.95), 0, 1, 0, 1);
  }
  const geo = (B) => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(B.pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(B.uv, 2)); g.computeVertexNormals(); return g; };
  // railing quads use u 0..4 across a bay: the lattice texture repeats along u only
  const A = structureAtlas();
  const U = { night: 0 };
  const structMat = new THREE.MeshStandardMaterial({ map: A.map, emissiveMap: A.emis, emissive: 0xfff4e0, emissiveIntensity: 0, roughness: 0.75, metalness: 0.1, side: THREE.DoubleSide });
  const structure = new THREE.Mesh(geo(S), structMat); structure.castShadow = true; structure.receiveShadow = true; structure.name = 'grandstand';
  const latTex = latticeAtlas(); latTex.wrapS = THREE.RepeatWrapping;
  const latMat = new THREE.MeshStandardMaterial({ map: latTex, alphaTest: 0.5, side: THREE.DoubleSide, metalness: 0.7, roughness: 0.4 });
  const lattice = new THREE.Mesh(geo(Lt), latMat); lattice.castShadow = true; lattice.name = 'grandstand-trusses';
  const glassMat = new THREE.MeshStandardMaterial({ color: 0x9fc4d8, transparent: true, opacity: 0.22, roughness: 0.05, metalness: 0.1, depthWrite: false, side: THREE.DoubleSide });
  const glass = new THREE.Mesh(geo(G), glassMat); glass.userData.noShadow = true; glass.renderOrder = 3; glass.name = 'grandstand-glass';

  // ---------------- spectators
  const r = mulberry32(1234);
  const seats = [];
  for (let k = 0; k < ROWS; k++) {
    const L = base + k * STEP_L + 0.78, h = H0 + k * STEP_H;
    for (let s = s0 + 0.4; s < s0 + len - 0.3; s += 0.55 + r() * 0.08) {
      const bayLen = bay * T.spacing, fr = (((s - s0) % bayLen) + bayLen) % bayLen / bayLen;
      if (fr > AISLE[0] - 0.02 && fr < AISLE[1] + 0.02) continue;
      if (r() > 0.86) continue;
      const p = T.pointAt(s, side * L);
      seats.push([p.x, p.y + h, p.z, Math.floor(r() * 16), r(), (s - s0) / len, k / (ROWS - 1), 0.92 + r() * 0.16]);
    }
  }
  const n = seats.length;
  const pa = peopleAtlas();
  const cardGeo = new THREE.PlaneGeometry(0.95, 1.9).translate(0, 0.95, 0);
  const cardMat = new THREE.MeshStandardMaterial({ map: pa.map, alphaTest: 0.5, roughness: 0.9 });
  const CU = Uni({ uTime: 0, uExcite: 0.4, uWave: -1, uWaveLen: len / 5, uStand: 0, uLit: 0 });
  CU.uMask = { value: pa.mask };
  {
    const aSpec = attribute('aSpec', 'vec4'), aTint = attribute('aTint', 'vec3'), aOrg = attribute('aOrg', 'vec4');
    // camera-facing card about the seat (upright, turns about Y)
    const gOrg = modelWorldMatrix.mul(vec4(aOrg.xyz, 1)).xyz;
    const to0 = cameraPosition.sub(gOrg);
    const gTo = normalize(vec3(to0.x, 0, to0.z).add(vec3(1e-4, 0, 0)));
    const gRight = vec3(gTo.z, 0, gTo.x.negate());
    const sd = aSpec.y, t = CU.uTime;
    // cheering: a random share of the crowd stands up for a few seconds, more when excited
    const cheer = tstep(gHash(vec2(floor(t.mul(0.3).add(sd.mul(13))), sd.mul(91))), CU.uExcite.mul(0.55));
    const wave = tstep(0.5, exp(pow(aSpec.z.sub(CU.uWave).mul(CU.uWaveLen).div(3), 2).negate()));
    const stand = tmax(tmax(cheer, wave), tstep(gHash(vec2(sd, 3.1)), CU.uStand));
    const turn = tstep(0.85, gHash(vec2(floor(t.mul(0.45).add(sd.mul(7))), sd.mul(13))));
    const alt = tstep(0, sin(t.mul(sd.mul(3).add(5)).add(sd.mul(40))));
    const gFrame = select(stand.greaterThan(0.5), alt.add(2), turn);
    const bounce = stand.mul(abs(sin(t.mul(sd.mul(2).add(6)).add(sd.mul(30))))).mul(0.09).mul(CU.uExcite.add(0.5)).mul(float(1).sub(wave.mul(0.5)));
    const sway = sin(t.mul(1.1).add(sd.mul(20))).mul(0.02).mul(float(1).sub(stand));
    const gS = aOrg.w;
    const world = gOrg.add(gRight.mul(positionGeometry.x.mul(gS).add(sway))).add(vec3(0, positionGeometry.y.mul(gS).add(bounce), 0));
    const nV = varying(normalize(cameraViewMatrix.mul(vec4(normalize(gTo.add(vec3(0, 0.5, 0))), 0)).xyz), 'vCrowdN');
    const cUv = varying(vec2(aSpec.x.add(uv().x).div(16), float(1).sub(gFrame.add(1).sub(uv().y).div(4))), 'vCrowdUv');
    const diffuse = () => {
      const base = materialReference('color', 'color').mul(texture(pa.map, cUv));
      const mk = texture(pa.mask, cUv).r;
      return vec4(mix(base.rgb, base.rgb.mul(aTint).mul(1.5), mk), base.a);
    };
    slots(cardMat, {
      position: () => modelWorldMatrixInverse.mul(vec4(world, 1)).xyz,
      normal: () => nV,
      color: diffuse,
      emissive: () => materialEmissive.add(diffuse().rgb.mul(CU.uLit).mul(0.45)), // floodlit from the roof rigs at night
    });
  }
  const g = cardGeo;
  const spec = new Float32Array(n * 4), tint = new Float32Array(n * 3), org = new Float32Array(n * 4);
  const cols = ['#d32f2f', '#1976d2', '#fbc02d', '#eeeeee', '#388e3c', '#f57c00', '#7b1fa2', '#222222', '#e84393', '#16a085', '#5d4037', '#90a4ae'];
  const cc = new THREE.Color();
  const crowd = new THREE.InstancedMesh(g, cardMat, n);
  const m4 = new THREE.Matrix4();
  seats.forEach((st, i) => {
    m4.makeScale(st[7], st[7], st[7]).setPosition(st[0], st[1], st[2]);
    crowd.setMatrixAt(i, m4);
    spec.set([st[3], st[4], st[5], st[6]], i * 4);
    org.set([st[0], st[1], st[2], st[7]], i * 4); // the instance origin and scale, for the billboard
    cc.set(cols[Math.floor(r() * cols.length)]); tint.set([cc.r, cc.g, cc.b], i * 3);
  });
  g.setAttribute('aSpec', new THREE.InstancedBufferAttribute(spec, 4));
  g.setAttribute('aTint', new THREE.InstancedBufferAttribute(tint, 3));
  g.setAttribute('aOrg', new THREE.InstancedBufferAttribute(org, 4));
  crowd.computeBoundingSphere();
  crowd.receiveShadow = true; crowd.userData.noShadow = true; crowd.name = 'grandstand-crowd';
  crowd.userData.wireMat = new THREE.MeshBasicMaterial({ color: 0x5cc8ff, wireframe: true }); // (catalog wire view: plain cards)

  // ---------------- camera flashes (night): points over the crowd, each flashes now and then
  const FN = Math.min(260, n);
  const fp = new Float32Array(FN * 3), fs = new Float32Array(FN);
  for (let k = 0; k < FN; k++) { const st = seats[Math.floor(r() * n)]; fp.set([st[0], st[1] + 1.35, st[2]], k * 3); fs[k] = r(); }
  const fg = new THREE.BufferGeometry(); fg.setAttribute('position', new THREE.BufferAttribute(fp, 3)); fg.setAttribute('aSeed', new THREE.BufferAttribute(fs, 1));
  const FU = { uTime: CU.uTime, uNight: Uni({ v: 0 }).v, uExcite: CU.uExcite };
  spriteGeometry(fg);
  const flashMat = new NodeMaterial();
  flashMat.transparent = true; flashMat.depthWrite = false; flashMat.blending = THREE.AdditiveBlending;
  {
    const aSeed = attribute('aSeed', 'float'), pos = attribute('position', 'vec3');
    const ph = fract(FU.uTime.mul(FU.uExcite.mul(0.12).add(0.08)).add(aSeed.mul(17)));
    const vA = varying(float(1).sub(tsmooth(0, 0.012, ph)).mul(FU.uNight), 'vFlashA');
    const depth = viewDepth(pos);
    // was 260 / depth pixels
    flashMat.vertexNode = spriteClip(pos, pxToWorld(float(260).div(tmax(1, depth)), depth), { visible: vA.greaterThan(0.01) });
    const p = pointCoord.sub(0.5), d = length(p).mul(2);
    const a = pow(tmax(0, float(1).sub(d)), 3).add(tmax(0, float(1).sub(abs(p.y).mul(30))).mul(tmax(0, float(1).sub(d))).mul(0.6));
    flashMat.fragmentNode = vec4(vec3(0.85, 0.92, 1).mul(a).mul(vA).mul(2), 1);
    fxOut(flashMat);
  }
  const flashes = new THREE.Mesh(fg, flashMat);
  flashes.frustumCulled = false; flashes.renderOrder = 6; flashes.userData.noShadow = true; flashes.name = 'grandstand-flashes';

  group.add(structure, lattice, glass, crowd, flashes);

  // ---------------- control object (passed to animateCrowd as "the crowd texture")
  const ctl = {
    isCrowd: true, U: CU, count: n, standUntil: -1, waveT: -1, time: 0,
    update(time, excitement) {
      ctl.time = time;
      CU.uTime.value = time; CU.uExcite.value = excitement;
      CU.uStand.value = time < ctl.standUntil ? 1 : 0;
      CU.uWave.value = ctl.waveT >= 0 && time - ctl.waveT < 7 ? -0.15 + (time - ctl.waveT) / 7 * 1.3 : -1;
    },
    wave() { ctl.waveT = ctl.time; },        // a Mexican wave travels along the stand
    standAll(sec = 8) { ctl.standUntil = ctl.time + sec; }, // finish-line moment
    setNight(night) { U.night = night ? 1 : 0; FU.uNight.value = U.night; CU.uLit.value = U.night; structMat.emissiveIntensity = night ? 0.9 : 0; },
    dispose() { for (const m of [structure, lattice, glass, crowd, flashes]) { m.geometry.dispose(); m.material.dispose(); } crowd.userData.wireMat.dispose(); },
  };
  return { ctl, depth: base + 13 };
}
