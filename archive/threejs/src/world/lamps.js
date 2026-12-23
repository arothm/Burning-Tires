// Street lamp: tapered octagonal galvanised pole with base plate, sleeve and access hatch,
// a gently curved outreach arm, a flat LED luminaire (diffuser lens with an LED array,
// cooling fins, photocell). Every city lamp is instanced in three draws:
//   body  (LOD0 ≤ 200 tris, steel + emissive lens in one material)
//   body1 (LOD1 ≤ 60 tris, beyond ~80 m)
//   glow  (additive: a soft light cone under the lantern + the light pool on the road)
// Lamp type (LED / sodium), switch-on, and the rare failing lamp run in the shaders from a
// per-instance attribute aLamp = (seed, type 0 LED / 1 sodium, failing 0/1, pool height offset).
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, attribute, varying, vec2, vec3, vec4, float, select, mix, smoothstep, step, fract, sin, floor, pow, abs, dot, length,
  normalize, clamp as tclamp, max as tmax, positionLocal, positionGeometry, positionView, positionViewDirection, normalView,
  materialEmissive, cameraProjectionMatrix, reference, rangeFogFactor, densityFogFactor,
} from 'three/tsl';
import { slots, U as Uni, spriteGeometry, spriteClip, fxOut } from '../core/nodeMat.js';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';

export const LAMP_REACH = 2.6, LAMP_BULB_Y = 8.7;

// ---------------------------------------------------------------- atlas (512²)
// shaft u[0,.5] | base u[.5,.75] v[0,.25] | lens u[.75,1] v[0,.25] | arm+lantern u[.5,1] v[.25,.5] | fins u[.5,1] v[.5,.75]
const R = { shaft: [0, 0, 0.5, 1], base: [0.5, 0.75, 0.75, 1], lens: [0.75, 0.75, 1, 1], paint: [0.5, 0.5, 1, 0.75], fins: [0.5, 0.25, 1, 0.5] };
let ATLAS = null;
function atlas() {
  if (ATLAS) return ATLAS;
  const S = 512, c = document.createElement('canvas'); c.width = c.height = S;
  const x = c.getContext('2d', { willReadFrequently: true }), r = mulberry32(31);
  const e = document.createElement('canvas'); e.width = e.height = S;
  const ex = e.getContext('2d'); ex.fillStyle = '#000'; ex.fillRect(0, 0, S, S);
  // canvas y is flipped against v: region [u0,v0,u1,v1] -> x u0*S.., y (1-v1)*S..
  const box = (rg) => [rg[0] * S, (1 - rg[3]) * S, (rg[2] - rg[0]) * S, (rg[3] - rg[1]) * S];
  // galvanised shaft: spangle mottling, vertical drips, grime at the foot, a rust streak, the access hatch
  let [X, Y, W, H] = box(R.shaft);
  x.fillStyle = '#8d9297'; x.fillRect(X, Y, W, H);
  for (let i = 0; i < 1800; i++) { x.fillStyle = r() < 0.5 ? 'rgba(255,255,255,0.07)' : 'rgba(40,44,50,0.08)'; x.fillRect(X + r() * W, Y + r() * H, 3 + r() * 9, 2 + r() * 6); }
  for (let i = 0; i < 26; i++) { x.fillStyle = 'rgba(60,64,70,0.12)'; x.fillRect(X + r() * W, Y + r() * H * 0.6, 1 + r() * 2, 30 + r() * 120); }
  const gg = x.createLinearGradient(0, Y + H * 0.8, 0, Y + H); gg.addColorStop(0, 'rgba(50,42,34,0)'); gg.addColorStop(1, 'rgba(50,42,34,0.6)');
  x.fillStyle = gg; x.fillRect(X, Y + H * 0.8, W, H * 0.2);
  for (let k = 0; k < 2; k++) { // rust streaks running down from bolts
    const rx = X + W * (0.3 + k * 0.35), ry = Y + H * (0.05 + k * 0.4);
    const rg = x.createLinearGradient(0, ry, 0, ry + 160); rg.addColorStop(0, 'rgba(140,70,30,0.55)'); rg.addColorStop(1, 'rgba(140,70,30,0)');
    x.fillStyle = rg; x.fillRect(rx, ry, 4, 160);
  }
  const hx = X + W * 0.47, hy = Y + H * 0.84; // hatch (faces the pavement)
  x.fillStyle = '#7d8287'; x.fillRect(hx, hy, 30, 52);
  x.strokeStyle = '#3a3e43'; x.lineWidth = 2; x.strokeRect(hx, hy, 30, 52);
  x.fillStyle = '#2c3034'; x.beginPath(); x.arc(hx + 15, hy + 8, 2.5, 0, 6.3); x.arc(hx + 15, hy + 44, 2.5, 0, 6.3); x.fill();
  x.fillStyle = 'rgba(20,20,20,0.75)'; x.font = 'bold 10px sans-serif'; x.fillText('L-217', X + W * 0.42, Y + H * 0.78);
  // base plate + sleeve: concrete-dusted steel, four anchor bolts
  [X, Y, W, H] = box(R.base);
  x.fillStyle = '#6f7378'; x.fillRect(X, Y, W, H);
  for (let i = 0; i < 500; i++) { x.fillStyle = r() < 0.5 ? 'rgba(150,140,120,0.15)' : 'rgba(30,30,30,0.12)'; x.fillRect(X + r() * W, Y + r() * H, 2, 2); }
  for (const [bx, by] of [[0.2, 0.2], [0.8, 0.2], [0.2, 0.8], [0.8, 0.8]]) {
    x.fillStyle = '#3c3f43'; x.beginPath(); x.arc(X + W * bx, Y + H * by, 9, 0, 6.3); x.fill();
    x.fillStyle = '#8a8e92'; x.beginPath(); x.arc(X + W * bx, Y + H * by, 5, 0, 6.3); x.fill();
    x.fillStyle = 'rgba(130,64,26,0.5)'; x.fillRect(X + W * bx - 2, Y + H * by + 6, 4, 14);
  }
  // arm + lantern housing: powder-coated dark grey
  [X, Y, W, H] = box(R.paint);
  x.fillStyle = '#3d4248'; x.fillRect(X, Y, W, H);
  for (let i = 0; i < 400; i++) { x.fillStyle = 'rgba(255,255,255,0.04)'; x.fillRect(X + r() * W, Y + r() * H, 6, 2); }
  // cooling fins on the lantern top
  [X, Y, W, H] = box(R.fins);
  x.fillStyle = '#373c42'; x.fillRect(X, Y, W, H);
  for (let i = 0; i < 22; i++) {
    const fy = Y + 6 + i * (H - 12) / 22;
    x.fillStyle = '#545a61'; x.fillRect(X + 10, fy, W - 20, 3);
    x.fillStyle = '#23272b'; x.fillRect(X + 10, fy + 3, W - 20, 2);
  }
  // diffuser lens with a grid of LED points (also the emissive map)
  [X, Y, W, H] = box(R.lens);
  x.fillStyle = '#c9ccd0'; x.fillRect(X, Y, W, H);
  x.strokeStyle = '#7d8186'; x.lineWidth = 4; x.strokeRect(X + 2, Y + 2, W - 4, H - 4);
  ex.fillStyle = '#1a1a1a'; ex.fillRect(X + 6, Y + 6, W - 12, H - 12);
  for (let j = 0; j < 8; j++) for (let i = 0; i < 4; i++) {
    const px = X + 18 + i * (W - 36) / 3, py = Y + 12 + j * (H - 24) / 7;
    for (const [ctx, col, rad] of [[x, '#f4f2ec', 5], [ex, '#ffffff', 6]]) {
      const g = ctx.createRadialGradient(px, py, 0, px, py, rad * 1.8);
      g.addColorStop(0, col); g.addColorStop(0.5, col); g.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = g; ctx.fillRect(px - rad * 2, py - rad * 2, rad * 4, rad * 4);
    }
  }
  // normal map from luminance
  const img = x.getImageData(0, 0, S, S).data, h = new Float32Array(S * S);
  for (let i = 0; i < S * S; i++) h[i] = (img[i * 4] + img[i * 4 + 1] + img[i * 4 + 2]) / 765;
  const nc = document.createElement('canvas'); nc.width = nc.height = S;
  const nx = nc.getContext('2d'), nd = nx.createImageData(S, S);
  for (let yy = 0; yy < S; yy++) for (let xx = 0; xx < S; xx++) {
    const a = (h[yy * S + Math.max(0, xx - 1)] - h[yy * S + Math.min(S - 1, xx + 1)]) * 2.5;
    const b = (h[Math.min(S - 1, yy + 1) * S + xx] - h[Math.max(0, yy - 1) * S + xx]) * 2.5;
    const l = Math.hypot(a, b, 1), i = (yy * S + xx) * 4;
    nd.data[i] = (a / l * 0.5 + 0.5) * 255; nd.data[i + 1] = (b / l * 0.5 + 0.5) * 255; nd.data[i + 2] = (1 / l * 0.5 + 0.5) * 255; nd.data[i + 3] = 255;
  }
  nx.putImageData(nd, 0, 0);
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.anisotropy = 4;
  const em = new THREE.CanvasTexture(e); em.colorSpace = THREE.SRGBColorSpace;
  const normal = new THREE.CanvasTexture(nc);
  ATLAS = { map, em, normal };
  return ATLAS;
}

// ---------------------------------------------------------------- geometry
function toRegion(g, rg) {
  const uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setXY(i, rg[0] + uv.getX(i) * (rg[2] - rg[0]), rg[1] + uv.getY(i) * (rg[3] - rg[1]));
  return g;
}
const clean = (g) => { g = g.index ? g.toNonIndexed() : g; for (const k of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(k)) g.deleteAttribute(k); return g; };

function buildBody(lod) {
  const parts = [];
  const add = (g, rg) => parts.push(clean(toRegion(g, rg)));
  if (!lod) {
    const plate = new THREE.CylinderGeometry(0.34, 0.36, 0.04, 8, 1); plate.rotateY(Math.PI / 8); plate.translate(0, 0.02, 0); add(plate, R.base);
    const sleeve = new THREE.CylinderGeometry(0.17, 0.22, 0.5, 8, 1); sleeve.rotateY(Math.PI / 8); sleeve.translate(0, 0.29, 0); add(sleeve, R.base);
    const shaft = new THREE.CylinderGeometry(0.085, 0.15, 8.2, 8, 1, true); shaft.rotateY(Math.PI / 8); shaft.translate(0, 0.54 + 4.1, 0); add(shaft, R.shaft);
    const bracket = new THREE.BoxGeometry(0.16, 0.28, 0.2); bracket.translate(0, 8.6, 0.12); add(bracket, R.paint);
    // outreach arm: a gentle upward curve toward the road (+Z)
    const curve = new THREE.CatmullRomCurve3([new THREE.Vector3(0, 8.6, 0.1), new THREE.Vector3(0, 8.86, 0.9), new THREE.Vector3(0, 8.98, 1.75), new THREE.Vector3(0, 8.98, LAMP_REACH - 0.25)]);
    add(new THREE.TubeGeometry(curve, 5, 0.05, 6, false), R.paint);
  } else {
    const shaft = new THREE.CylinderGeometry(0.09, 0.16, 8.75, 6, 1, true); shaft.translate(0, 4.375, 0); add(shaft, R.shaft);
    const arm = new THREE.BoxGeometry(0.1, 0.1, LAMP_REACH); arm.translate(0, 8.92, LAMP_REACH / 2 - 0.15); add(arm, R.paint);
  }
  // flat luminaire: a tapered slab, fins on top, diffuser lens underneath
  const head = new THREE.BoxGeometry(0.46, 0.1, 0.98);
  const hp = head.attributes.position;
  for (let i = 0; i < hp.count; i++) if (hp.getY(i) > 0) hp.setXYZ(i, hp.getX(i) * 0.82, hp.getY(i), hp.getZ(i) * 0.92 + 0.02);
  head.computeVertexNormals();
  // the top face uses the fin texture, the rest the housing paint
  const hu = head.attributes.uv;
  for (let i = 0; i < hu.count; i++) {
    const top = Math.floor(i / 4) === 2, rg = top ? R.fins : R.paint;
    hu.setXY(i, rg[0] + hu.getX(i) * (rg[2] - rg[0]), rg[1] + hu.getY(i) * (rg[3] - rg[1]));
  }
  head.translate(0, LAMP_BULB_Y + 0.17, LAMP_REACH);
  parts.push(clean(head));
  const lens = new THREE.PlaneGeometry(0.38, 0.86); lens.rotateX(Math.PI / 2); lens.translate(0, LAMP_BULB_Y + 0.115, LAMP_REACH); add(lens, R.lens);
  if (!lod) { const pc = new THREE.CylinderGeometry(0.028, 0.034, 0.05, 6, 1); pc.translate(0, LAMP_BULB_Y + 0.245, LAMP_REACH - 0.3); add(pc, R.paint); }
  const g = mergeGeometries(parts);
  parts.forEach((p) => p.dispose());
  g.computeBoundingSphere();
  return g;
}

// glow: light pool (kind 0) on the ground + open light cone (kind 1) under the lantern
function buildGlow() {
  const pool = new THREE.PlaneGeometry(22, 22); pool.rotateX(-Math.PI / 2); pool.translate(0, 0, LAMP_REACH + 1.0);
  const cone = new THREE.CylinderGeometry(0.2, 3.4, LAMP_BULB_Y - 0.1, 12, 1, true); cone.translate(0, (LAMP_BULB_Y - 0.1) / 2 + 0.1, LAMP_REACH);
  const k = (g, v) => { g = clean(g); g.setAttribute('aKind', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count).fill(v), 1)); return g; };
  const g = mergeGeometries([k(pool, 0), k(cone, 1)]);
  g.computeBoundingSphere();
  return g;
}

let GEO = null;
export function lampFieldGeometries() {
  if (GEO) return GEO;
  GEO = { body: buildBody(0), body1: buildBody(1), glow: buildGlow() };
  for (const g of Object.values(GEO)) g.userData.cached = true;
  return GEO;
}

// ---------------------------------------------------------------- shaders (TSL)
// per-instance lamp colour (shared by the body's lens and the glow); aLamp = (seed, type, failing, pool dy)
function lampColor(U) {
  const aLamp = attribute('aLamp', 'vec4');
  const seed = aLamp.x;
  const typ = select(U.uTypeF.greaterThanEqual(0), U.uTypeF, aLamp.y);
  const fail = tmax(aLamp.z, U.uFailF);
  const t = U.uTime.sub(U.uOnT);
  // sodium: starts dim red-pink, warms to orange over ~5 s
  const w = smoothstep(0, 1, tclamp(t.div(5), 0, 1));
  const sodium = mix(vec3(0.85, 0.22, 0.32).mul(0.16), vec3(1, 0.52, 0.16), w);
  // LED: instant, with a tiny start-up flicker
  const fl = select(t.lessThan(0.22), step(0.5, fract(sin(floor(t.mul(45).add(seed.mul(9))).mul(91.3)).mul(437.5))).mul(0.55).add(0.45), float(1));
  const led = vec3(1, 0.94, 0.84).mul(fl);
  // a failing lamp: bursts of random flicker
  const burst = step(0.45, fract(sin(floor(U.uTime.mul(0.8).add(seed.mul(5))).mul(7.13)).mul(4375.85)));
  const n = fract(sin(floor(U.uTime.mul(11).add(seed.mul(31))).mul(12.9898).add(seed.mul(78.2))).mul(43758.5));
  const failK = select(fail.greaterThan(0.5), mix(float(1), step(0.4, n).mul(0.9).add(0.04), burst), float(1));
  const c = select(typ.greaterThan(0.5), sodium, led).mul(failK).mul(fract(seed.mul(13.7)).mul(0.06).add(0.94));
  return varying(select(t.lessThan(0), vec3(0), c), 'vLampC');
}

function bodyMaterial(U) {
  const A = atlas();
  const m = new THREE.MeshStandardMaterial({
    map: A.map, normalMap: A.normal, metalness: 0.55, roughness: 0.5,
    emissive: 0xffffff, emissiveMap: A.em, emissiveIntensity: 3,
  });
  m.name = 'lamp-body';
  slots(m, { emissive: () => materialEmissive.mul(lampColor(U)) });
  return m;
}

// fog factor of the scene's fog (additive light fades to nothing in fog, not to the fog colour)
const fogAmount = Fn((_, builder) => {
  const f = builder.scene?.fog;
  if (!f) return float(0);
  return f.isFogExp2 ? densityFogFactor(reference('density', 'float', f)) : rangeFogFactor(reference('near', 'float', f), reference('far', 'float', f));
});

function glowMaterial(U) {
  const GU = { ...U, ...Uni({ uPool: 0, uCone: 0 }) };
  const m = new NodeMaterial();
  m.name = 'lamp-glow';
  m.transparent = true; m.depthWrite = false; m.blending = THREE.AdditiveBlending; m.side = THREE.DoubleSide;
  m.fog = false; m.polygonOffset = true; m.polygonOffsetFactor = -4;
  const aKind = attribute('aKind', 'float');
  // pool sits on the road, which can be lower than the lamp's base (instances only rotate about Y)
  m.positionNode = positionLocal.add(vec3(0, select(aKind.lessThan(0.5), attribute('aLamp', 'vec4').w, float(0)), 0));
  m.fragmentNode = Fn(() => {
    const col = lampColor(GU), vLocal = positionGeometry;
    // pool: brightest under the lantern, a warmer centre, thrown further toward the road (+Z)
    const q0 = vLocal.xz.sub(vec2(0, LAMP_REACH + 0.3));
    const q = vec2(q0.x, q0.y.div(select(q0.y.greaterThan(0), float(1.4), float(0.8))));
    const r = length(q).div(9.5);
    const aP = pow(tmax(float(1).sub(r), 0), 2.2).mul(0.5).mul(GU.uPool);
    const pool = col.mul(mix(vec3(1), vec3(1.12, 0.92, 0.72), smoothstep(0.45, 0, r))).mul(aP);
    // cone: soft at the silhouette (fresnel), brighter toward the lantern, fades with distance
    const f = abs(dot(normalize(normalView), positionViewDirection));
    const h = tclamp(vLocal.y.div(LAMP_BULB_Y), 0, 1);
    const d = length(positionView);
    const aC = pow(f, 2.4).mul(h.mul(h).mul(0.85).add(0.15)).mul(0.085).mul(smoothstep(130, 45, d)).mul(smoothstep(2, 7, d)).mul(GU.uCone);
    const out = select(aKind.lessThan(0.5), pool, col.mul(aC));
    return vec4(out.mul(float(1).sub(fogAmount())), 1);
  })();
  m.uniforms = GU; // update code sets uniforms.uPool / uCone
  return fxOut(m);
}

// ---------------------------------------------------------------- the field
// spots: [{ x, y, z, yaw (arm direction around +Y), poolY (world y of the road under the pool), type 0 LED / 1 sodium, failing }]
// Callers keep the old hooks: lampMaterial.emissiveIntensity = lamp level, poolMaterial.opacity/.visible = pool strength.
export class LampField {
  constructor(spots, { lodDist = 80, moths = true, castShadow = true } = {}) {
    const G = lampFieldGeometries();
    this.spots = spots;
    this.lodDist = lodDist;
    this.U = { uTime: PROP_TIME, ...Uni({ uOnT: -1e4, uTypeF: -1, uFailF: 0 }) };
    this.lampMaterial = bodyMaterial(this.U);
    this.glowMat = glowMaterial(this.U);
    // pool strength stays on an "opacity" like the old MeshBasicMaterial (callers set it per hour)
    this.poolMaterial = this.glowMat; this.glowMat.opacity = 0;
    this.group = new THREE.Group(); this.group.name = 'lamps';
    const n = spots.length, mk = (geo, mat) => {
      const g = new THREE.BufferGeometry();
      for (const k in geo.attributes) g.setAttribute(k, geo.attributes[k]);
      if (geo.index) g.setIndex(geo.index);
      g.setAttribute('aLamp', new THREE.InstancedBufferAttribute(new Float32Array(Math.max(1, n) * 4), 4));
      const m = new THREE.InstancedMesh(g, mat, Math.max(1, n));
      m.frustumCulled = false; m.count = 0;
      this.group.add(m);
      return m;
    };
    this.body = mk(G.body, this.lampMaterial); this.body.castShadow = castShadow; this.body.receiveShadow = true;
    this.body1 = mk(G.body1, this.lampMaterial); this.body1.castShadow = castShadow;
    this.glow = mk(G.glow, this.glowMat); this.glow.userData.noShadow = true; this.glow.renderOrder = 2;
    const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0), one = new THREE.Vector3(1, 1, 1);
    this.mtx = new Float32Array(n * 16); this.attr = new Float32Array(n * 4);
    const r = mulberry32(17);
    spots.forEach((s, i) => {
      q.setFromAxisAngle(up, s.yaw); m4.compose(new THREE.Vector3(s.x, s.y, s.z), q, one); m4.toArray(this.mtx, i * 16);
      this.attr.set([r(), s.type || 0, s.failing ? 1 : 0, (s.poolY ?? s.y + 0.03) - s.y], i * 4);
      this.glow.instanceMatrix.array.set(this.mtx.subarray(i * 16, i * 16 + 16), i * 16);
    });
    this.glow.geometry.attributes.aLamp.array.set(this.attr);
    this.glow.count = n;
    this.forced = null;
    this.last = new THREE.Vector3(1e9, 0, 0); this.tick = 0;
    this._fill(null);
    if (moths) this._makeMoths();
    this.prevLevel = 0;
  }

  setLod(l) { this.forced = l; this._fill(this.last.x > 1e8 ? null : this.last); }

  _fill(focus) {
    let a = 0, b = 0;
    const B0 = this.body, B1 = this.body1, A0 = B0.geometry.attributes.aLamp, A1 = B1.geometry.attributes.aLamp;
    for (let i = 0; i < this.spots.length; i++) {
      let near;
      if (this.forced !== null) near = this.forced === 0;
      else if (!focus) near = true;
      else { const dx = this.mtx[i * 16 + 12] - focus.x, dz = this.mtx[i * 16 + 14] - focus.z; near = dx * dx + dz * dz < this.lodDist * this.lodDist; }
      const [M, A, k] = near ? [B0, A0, a++] : [B1, A1, b++];
      M.instanceMatrix.array.set(this.mtx.subarray(i * 16, i * 16 + 16), k * 16);
      A.array.set(this.attr.subarray(i * 4, i * 4 + 4), k * 4);
    }
    B0.count = a; B1.count = b; B0.visible = a > 0; B1.visible = b > 0;
    for (const M of [B0, B1]) { M.instanceMatrix.needsUpdate = true; M.geometry.attributes.aLamp.needsUpdate = true; }
  }

  // restart the switch-on sequence (sodium warm-up, LED flicker)
  switchOn() { this.U.uOnT.value = PROP_TIME.value; }

  update(focus, dt = 1 / 60) {
    if (focus) {
      this.tick++;
      if (this.last.distanceToSquared(focus) > 16 || this.tick > 60) { this.tick = 0; this.last.copy(focus); this._fill(focus); }
    }
    // lamps switching on (time of day) replay the start-up
    const lv = this.lampMaterial.emissiveIntensity;
    if (this.prevLevel <= 0.01 && lv > 0.01) this.switchOn();
    this.prevLevel = lv;
    const p = this.glowMat.opacity;
    this.glowMat.uniforms.uPool.value = p;
    this.glowMat.uniforms.uCone.value = p;
    this.glowMat.visible = p > 0.02;
    if (this.moths) this._updateMoths(focus, dt, p);
  }

  // ---- moths: a few tiny additive points circling the nearest lanterns at night
  _makeMoths() {
    const N = 24, g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(new Float32Array(N * 3), 3));
    spriteGeometry(g); // instanced quads (WebGPU has no point size)
    const m = new NodeMaterial();
    m.name = 'lamp-moths';
    m.transparent = true; m.depthWrite = false; m.blending = THREE.AdditiveBlending;
    // PointsMaterial size 0.045 with attenuation: size / P[1][1] world units
    m.vertexNode = spriteClip(positionGeometry, float(0.045).div(cameraProjectionMatrix.element(1).y));
    m.fragmentNode = vec4(vec3(new THREE.Color(0xfff1d6)), 0.9);
    fxOut(m);
    this.moths = { pts: new THREE.Mesh(g, m), N, ph: Array.from({ length: N }, (_, i) => [mulberry32(i + 3)() * 6.28, 0.6 + (i % 5) * 0.25, 0.25 + (i % 3) * 0.12]) };
    this.moths.pts.frustumCulled = false;
    this.group.add(this.moths.pts);
  }
  _updateMoths(focus, dt, level) {
    const M = this.moths, P = M.pts.geometry.attributes.position;
    M.pts.visible = level > 0.3;
    if (!M.pts.visible) return;
    // the three nearest lamps within 30 m of the focus (or the first lamps when there is no focus)
    const near = [];
    for (let i = 0; i < this.spots.length; i++) {
      const s = this.spots[i];
      const d = focus ? (s.x - focus.x) ** 2 + (s.z - focus.z) ** 2 : i;
      if (!focus || d < 900) near.push([d, i]);
    }
    near.sort((a, b) => a[0] - b[0]);
    const lamps = near.slice(0, 3), t = PROP_TIME.value, v = new THREE.Vector3(), m4 = new THREE.Matrix4();
    for (let k = 0; k < M.N; k++) {
      const L = lamps[k % Math.max(1, lamps.length)];
      if (!L) { P.setXYZ(k, 0, -999, 0); continue; }
      const [ph, sp, rad] = M.ph[k];
      const a = t * sp * 3 + ph;
      v.set(Math.cos(a) * rad + Math.sin(a * 2.7) * 0.06, LAMP_BULB_Y - 0.05 + Math.sin(a * 1.9) * 0.18, LAMP_REACH + Math.sin(a) * rad * 1.4);
      m4.fromArray(this.mtx, L[1] * 16); v.applyMatrix4(m4);
      P.setXYZ(k, v.x, v.y, v.z);
    }
    P.needsUpdate = true;
  }

  dispose() {
    for (const m of [this.body, this.body1, this.glow]) m.geometry.dispose();
    this.lampMaterial.dispose(); this.glowMat.dispose();
    if (this.moths) { this.moths.pts.geometry.dispose(); this.moths.pts.material.dispose(); }
    this.group.removeFromParent();
  }
}
