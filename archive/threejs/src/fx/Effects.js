import * as THREE from 'three';
import { NodeMaterial, MeshBasicNodeMaterial } from 'three/webgpu';
import {
  Fn, attribute, varyingProperty, texture, vec2, vec3, vec4, float, int, select, mix, smoothstep, step, clamp, length,
  abs, floor, mod, min as tmin, max as tmax, sqrt, dot, sin, cos, exp, pow, normalize, cameraViewMatrix, cameraProjectionMatrix,
  modelViewMatrix, positionGeometry, positionWorld, cameraPosition, normalView, positionViewDirection, uv,
  materialColor, PI2,
} from 'three/tsl';
import { U as Uni, fxOut } from '../core/nodeMat.js';
import { FX_CFG, pushHaze } from './fxShared.js';

// particle caps per quality preset (buffers are sized for the largest; the rest is a draw range)
const CAPS = {
  low: { smoke: 700, sparks: 260, chips: 70 },
  medium: { smoke: 1100, sparks: 480, chips: 110 },
  high: { smoke: 1600, sparks: 700, chips: 160 },
  ultra: { smoke: 2000, sparks: 900, chips: 160 },
};
const MAX = { smoke: 2000, sparks: 900, chips: 160 };

// ------------------------------------------------------------ procedural noise (texture baking)
function hash2(x, y, s) {
  let n = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(s, 982451653);
  n = Math.imul(n ^ (n >>> 13), 1274126177);
  return ((n ^ (n >>> 16)) >>> 0) / 4294967295;
}
function vnoise(x, y, s) {
  const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
  const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
  const a = hash2(xi, yi, s), b = hash2(xi + 1, yi, s), c = hash2(xi, yi + 1, s), d = hash2(xi + 1, yi + 1, s);
  return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v;
}
function fbm(x, y, s, oct = 3) {
  let a = 0, w = 0.5, f = 1, t = 0;
  for (let i = 0; i < oct; i++) { a += vnoise(x * f, y * f, s + i * 17) * w; t += w; f *= 2.03; w *= 0.5; }
  return a / t;
}
const sstep = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); };

// 1024×512 atlas: left half a 4×4 flipbook of billowing smoke (RG normal, B self-shadow, A density),
// right half a 4×4 flipbook of flame tongues (R heat, A mask). A DataTexture keeps RGB intact where
// alpha is low (a canvas would premultiply it away).
let ATLAS = null;
function fxAtlas() {
  if (ATLAS) return ATLAS;
  const W = 1024, H = 512, C = 128;
  const data = new Uint8Array(W * H * 4);
  const D = new Float32Array(C * C);
  for (let f = 0; f < 16; f++) {
    const e = f / 15, cx0 = (f % 4) * C, cy0 = Math.floor(f / 4) * C;
    // ---- smoke: a cluster of puffs that spreads and thins as it ages
    const puffs = [];
    for (let k = 0; k < 7; k++) {
      const a = hash2(k, 3, 91) * Math.PI * 2, r = (0.04 + 0.15 * hash2(k, 5, 91)) * (1 + e * 1.1);
      puffs.push([Math.cos(a) * r, Math.sin(a) * r + e * 0.05, (0.09 + 0.06 * hash2(k, 7, 91)) * (1 + e * 0.9)]);
    }
    for (let j = 0; j < C; j++) for (let i = 0; i < C; i++) {
      const x = i / C - 0.5, y = j / C - 0.5;
      let d = 0;
      for (const [px, py, pr] of puffs) { const q = ((x - px) ** 2 + (y - py) ** 2) / (pr * pr); d += Math.exp(-q * 1.4); }
      // billows: the noise is advected outwards and up as the puff ages, and eats holes into it
      const n = fbm(x * 5.5 * (1 - e * 0.3) + 11 + e * 0.8, y * 5.5 * (1 - e * 0.3) - e * 1.6, 5, 4);
      d *= Math.pow(n, 1.6) * 2.6;
      d *= 1 - e * 0.45;
      d *= sstep(0.5, 0.33, Math.hypot(x, y));
      D[j * C + i] = Math.max(0, d);
    }
    for (let j = 0; j < C; j++) for (let i = 0; i < C; i++) {
      const d = D[j * C + i];
      const dx = (D[j * C + Math.min(C - 1, i + 1)] - D[j * C + Math.max(0, i - 1)]) * 3.2;
      const dy = (D[Math.min(C - 1, j + 1) * C + i] - D[Math.max(0, j - 1) * C + i]) * 3.2;
      const l = Math.hypot(dx, dy, 1);
      const o = ((cy0 + j) * W + cx0 + i) * 4;
      data[o] = Math.round((-dx / l * 0.5 + 0.5) * 255);
      data[o + 1] = Math.round((-dy / l * 0.5 + 0.5) * 255);
      data[o + 2] = Math.round((1 - 0.55 * sstep(0.3, 1.6, d)) * 255);
      data[o + 3] = Math.round((1 - Math.exp(-d * 1.15)) * 255);
    }
    // ---- fire: flame tongues licking upwards, breaking up as the particle ages
    for (let j = 0; j < C; j++) for (let i = 0; i < C; i++) {
      const x = i / C - 0.5, y = j / C; // y up from the base
      const sway = Math.sin(y * 7 + f * 0.9) * 0.07 * y;
      const w = 0.36 * Math.pow(Math.max(0, 1 - y), 0.75) + 0.02;
      let h = sstep(w, w * 0.15, Math.abs(x + sway)) * Math.pow(Math.max(0, 1 - y), 0.7);
      const n = fbm(x * 7 + 3, y * 5 - f * 0.45, 23, 3);
      h *= 0.3 + 1.2 * n;
      h *= sstep(0.0, 0.1, y) * (1 - e * 0.35);
      const o = ((cy0 + j) * W + 512 + cx0 + i) * 4;
      data[o] = Math.round(Math.min(1, h * 1.25) * 255);
      data[o + 1] = 0; data[o + 2] = 0;
      data[o + 3] = Math.round(sstep(0.03, 0.55, h) * 255);
    }
  }
  const t = new THREE.DataTexture(data, W, H, THREE.RGBAFormat);
  t.generateMipmaps = true; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter;
  t.needsUpdate = true;
  ATLAS = t;
  return t;
}

// tread-patterned skid: dark rubber in the middle, block pattern and sipes, dusty frayed edges
let TREAD = null;
function treadTexture() {
  if (TREAD) return TREAD;
  const c = document.createElement('canvas'); c.width = 64; c.height = 256;
  const x = c.getContext('2d');
  const img = x.createImageData(64, 256);
  for (let j = 0; j < 256; j++) for (let i = 0; i < 64; i++) {
    const u = i / 63, v = j / 256;
    const edge = Math.min(u, 1 - u);
    const fray = fbm(u * 9, v * 40, 41, 3);
    const core = sstep(0.04, 0.2 + fray * 0.08, edge);
    // tread: four circumferential grooves and staggered blocks with diagonal sipes
    const groove = [0.24, 0.42, 0.58, 0.76].some((g) => Math.abs(u - g) < 0.022) ? 0.45 : 1;
    const block = (Math.floor(v * 32 + (u > 0.5 ? 0.5 : 0)) % 2) ? 0.82 : 1;
    const sipe = Math.abs(((v * 64 + u * 3) % 1) - 0.5) < 0.06 ? 0.8 : 1;
    const rub = core * groove * block * sipe * (0.75 + 0.35 * fbm(u * 20, v * 90, 7, 2));
    const dust = (1 - core) * sstep(0.0, 0.12, edge) * 0.3 * fray;
    const a = Math.min(1, rub + dust);
    const o = (j * 64 + i) * 4;
    const k = rub / Math.max(1e-3, a); // dusty edge is a lighter brown-grey, the rubber nearly black
    img.data[o] = Math.round((0.04 * k + 0.17 * (1 - k)) * 255);
    img.data[o + 1] = Math.round((0.04 * k + 0.16 * (1 - k)) * 255);
    img.data[o + 2] = Math.round((0.045 * k + 0.15 * (1 - k)) * 255);
    img.data[o + 3] = Math.round(a * 255);
  }
  x.putImageData(img, 0, 0);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.wrapT = THREE.RepeatWrapping; t.anisotropy = 4;
  TREAD = t;
  return t;
}

// ------------------------------------------------------------ smoke + fire (one premultiplied draw)
// smoke is alpha-blended and lit by the sun from its flipbook normals; fire writes zero alpha so the
// same blend adds it. Both fade where the sprite meets the ground.
class ParticleSystem {
  constructor(max, owner) {
    this.max = max; this.limit = max;
    this.pos = new Float32Array(max * 3);
    this.col = new Float32Array(max * 3);
    this.alpha = new Float32Array(max);
    this.size = new Float32Array(max);
    this.rot = new Float32Array(max);
    this.info = new Float32Array(max * 4); // age, kind, ground, seed
    this.vel = new Float32Array(max * 3);
    this.life = new Float32Array(max);
    this.maxLife = new Float32Array(max);
    this.grow = new Float32Array(max);
    this.a0 = new Float32Array(max);
    this.drag = new Float32Array(max);
    this.grav = new Float32Array(max);
    this.spin = new Float32Array(max);
    this.cursor = 0;
    // one camera-facing quad per particle (WebGPU has no point sprites): a shared quad,
    // per-instance position, colour, alpha, size, rotation and info (age, kind, ground, seed)
    const g = new THREE.InstancedBufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(new Float32Array(12), 3));
    g.setAttribute('corner', new THREE.Float32BufferAttribute([-0.5, -0.5, 0.5, -0.5, 0.5, 0.5, -0.5, 0.5], 2));
    g.setIndex([0, 1, 2, 0, 2, 3]);
    const ia = (arr, n) => new THREE.InstancedBufferAttribute(arr, n).setUsage(THREE.DynamicDrawUsage);
    g.setAttribute('iPos', ia(this.pos, 3));
    g.setAttribute('iCol', ia(this.col, 3));
    g.setAttribute('iAlpha', ia(this.alpha, 1));
    g.setAttribute('iSize', ia(this.size, 1));
    g.setAttribute('iRot', ia(this.rot, 1));
    g.setAttribute('iInfo', ia(this.info, 4));
    g.instanceCount = max;
    g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e7);
    this.geometry = g;
    const atlas = fxAtlas();
    this.U = Uni({
      tint: new THREE.Color(1, 1, 1), uSunV: new THREE.Vector3(0, 1, 0),
      uSunCol: new THREE.Color(0.75, 0.72, 0.68), uAmbCol: new THREE.Color(0.48, 0.5, 0.55),
    });
    const U = this.U;
    const corner = attribute('corner', 'vec2');
    const iPos = attribute('iPos', 'vec3'), iCol = attribute('iCol', 'vec3'), iAlpha = attribute('iAlpha', 'float');
    const iSize = attribute('iSize', 'float'), iRot = attribute('iRot', 'float'), iInfo = attribute('iInfo', 'vec4');
    const m = new NodeMaterial();
    m.name = 'fxSmoke';
    m.vertexNode = Fn(() => {
      const mv = modelViewMatrix.mul(vec4(iPos, 1)).toVar();
      mv.xy.addAssign(corner.mul(iSize));
      // dead particles collapse out of the view
      return select(iAlpha.greaterThan(0), cameraProjectionMatrix.mul(mv), vec4(2, 2, 2, 1));
    })();
    m.fragmentNode = Fn(() => {
      const pc = corner; // x right, y up across the sprite
      const q = vec2(select(iInfo.w.greaterThan(0.5), pc.x.negate(), pc.x), pc.y);
      const c = cos(iRot), sn = sin(iRot);
      const p = vec2(c.mul(q.x).sub(sn.mul(q.y)), sn.mul(q.x).add(c.mul(q.y)));
      const inside = step(abs(p.x), 0.5).mul(step(abs(p.y), 0.5));
      const fire = step(0.5, iInfo.y);
      const fr = iInfo.x.mul(15), f0 = floor(fr), fk = fr.sub(f0), f1 = tmin(f0.add(1), 15);
      const inner = p.add(0.5).mul(0.94).add(0.03).mul(vec2(0.125, 0.25));
      const base = vec2(fire.mul(0.5), 0);
      const cellUV = (f) => base.add(vec2(mod(f, 4).mul(0.125), floor(f.div(4)).mul(0.25))).add(inner);
      const t = mix(texture(atlas, cellUV(f0)), texture(atlas, cellUV(f1)), fk);
      // soft contact with the ground under the particle
      const up = cameraViewMatrix.element(1).y;
      const fy = iPos.y.add(up.mul(pc.y).mul(iSize));
      const soft = smoothstep(0, iSize.mul(0.16).add(0.04), fy.sub(iInfo.z));
      // round off the cell so no square edge shows
      const a = t.a.mul(iAlpha).mul(soft).mul(float(1).sub(smoothstep(0.32, 0.5, length(p)))).mul(inside);
      // fire: partial cover so stacked flames converge instead of summing to white
      const h = t.r;
      const fc = mix(mix(vec3(0.85, 0.1, 0.02), vec3(1, 0.45, 0.07), smoothstep(0.1, 0.45, h)), vec3(1, 0.9, 0.65), smoothstep(0.55, 0.95, h));
      const fireOut = vec4(fc.mul(iCol).mul(h.mul(1.3).add(0.45)).mul(a), a.mul(0.45));
      // smoke: flipbook normal back to screen space (undo the sprite's rotation and flip), sun-lit
      const n2r = t.rg.mul(2).sub(1);
      const n2 = vec2(c.mul(n2r.x).add(sn.mul(n2r.y)), sn.negate().mul(n2r.x).add(c.mul(n2r.y)));
      const n2f = vec2(select(iInfo.w.greaterThan(0.5), n2.x.negate(), n2.x), n2.y);
      const n = vec3(n2f, sqrt(tmax(0, float(1).sub(dot(n2f, n2f)))));
      const diff = clamp(dot(n, U.uSunV).mul(0.5).add(0.5), 0, 1);
      const light = U.uAmbCol.add(U.uSunCol.mul(diff).mul(t.b.mul(0.45).add(0.55)));
      const smokeOut = vec4(iCol.mul(U.tint).mul(light).mul(a), a);
      return select(fire.greaterThan(0.5), fireOut, smokeOut);
    })();
    m.transparent = true; m.depthWrite = false;
    m.blending = THREE.CustomBlending; m.blendEquation = THREE.AddEquation;
    m.blendSrc = THREE.OneFactor; m.blendDst = THREE.OneMinusSrcAlphaFactor;
    m.blendSrcAlpha = THREE.OneFactor; m.blendDstAlpha = THREE.OneMinusSrcAlphaFactor;
    this.material = fxOut(m);
    this.points = new THREE.Mesh(g, m);
    this.points.frustumCulled = false;
    this.points.renderOrder = 5;
    this.points.userData.noShadow = true;
    this.points.onBeforeRender = (r, sc, cam) => owner?._beforeParticles?.(cam);
  }

  setLimit(n) {
    n = Math.min(this.max, n);
    if (n < this.limit) for (let i = n; i < this.limit; i++) { this.life[i] = 0; this.alpha[i] = 0; }
    this.limit = n;
    this.cursor %= n;
    this.geometry.instanceCount = n;
  }

  // o: life, size, grow, color, alpha, drag, gravity, spin, kind ('fire' or 0/1), ground
  spawn(p, v, o) {
    const i = this.cursor;
    this.cursor = (this.cursor + 1) % this.limit;
    this.pos[i * 3] = p.x; this.pos[i * 3 + 1] = p.y; this.pos[i * 3 + 2] = p.z;
    this.vel[i * 3] = v.x; this.vel[i * 3 + 1] = v.y; this.vel[i * 3 + 2] = v.z;
    const c = o.color;
    if (c) { this.col[i * 3] = c[0]; this.col[i * 3 + 1] = c[1]; this.col[i * 3 + 2] = c[2]; } else this.col.fill(1, i * 3, i * 3 + 3);
    this.life[i] = this.maxLife[i] = o.life || 1;
    this.size[i] = o.size || 1;
    this.grow[i] = o.grow || 0;
    this.a0[i] = this.alpha[i] = o.alpha ?? 1;
    this.drag[i] = o.drag ?? 1;
    this.grav[i] = o.gravity ?? 0;
    this.rot[i] = Math.random() * 6.28;
    this.spin[i] = (Math.random() - 0.5) * (o.spin ?? 1);
    const k = i * 4;
    this.info[k] = 0;
    this.info[k + 1] = o.kind === 'fire' || o.kind === 1 ? 1 : 0;
    this.info[k + 2] = o.ground ?? p.y - 0.35;
    this.info[k + 3] = Math.random();
  }

  update(dt) {
    const L = this.limit, inf = this.info;
    for (let i = 0; i < L; i++) {
      if (this.life[i] <= 0) { this.alpha[i] = 0; continue; }
      this.life[i] -= dt;
      const t = 1 - this.life[i] / this.maxLife[i];
      const dr = Math.exp(-this.drag[i] * dt);
      const j = i * 3;
      this.vel[j] *= dr; this.vel[j + 2] *= dr;
      this.vel[j + 1] = this.vel[j + 1] * dr - this.grav[i] * dt;
      this.pos[j] += this.vel[j] * dt;
      this.pos[j + 1] += this.vel[j + 1] * dt;
      this.pos[j + 2] += this.vel[j + 2] * dt;
      // smoke that sinks rolls along the ground instead of passing through it
      const gy = inf[i * 4 + 2] + this.size[i] * 0.22;
      if (this.pos[j + 1] < gy) { this.pos[j + 1] = gy; if (this.vel[j + 1] < 0) this.vel[j + 1] = 0; }
      this.size[i] += this.grow[i] * dt * (1 - t * 0.5);
      this.rot[i] += this.spin[i] * dt;
      inf[i * 4] = Math.min(1, t);
      const fire = inf[i * 4 + 1] > 0.5;
      this.alpha[i] = fire ? this.a0[i] * Math.min(1, t * 10) * (1 - t * t) : this.a0[i] * Math.min(1, t * 8) * (1 - t) * (1 - t * 0.3);
      if (this.life[i] <= 0) this.alpha[i] = 0;
    }
    const g = this.geometry;
    for (const k of ['iPos', 'iAlpha', 'iSize', 'iRot', 'iCol', 'iInfo']) {
      const a = g.attributes[k];
      a.clearUpdateRanges(); a.addUpdateRange(0, L * a.itemSize); a.needsUpdate = true;
    }
  }

  clear() { this.life.fill(0); this.alpha.fill(0); }
}

// ------------------------------------------------------------ sparks: velocity-stretched streaks
// one instanced quad per spark, stretched along its screen-space velocity; also ground glows (flat,
// at night) and rising embers. Hot white-yellow cooling through orange to red.
const SPARK_KIND = { streak: 0, glow: 1, ember: 2 };
class Sparks {
  constructor(max) {
    this.max = max; this.limit = max; this.cursor = 0;
    this.pos = new Float32Array(max * 3);
    this.vel = new Float32Array(max * 3);
    this.col = new Float32Array(max * 3);
    this.data = new Float32Array(max * 4); // size, age, kind, alpha
    this.life = new Float32Array(max); this.maxLife = new Float32Array(max);
    this.drag = new Float32Array(max); this.grav = new Float32Array(max); this.a0 = new Float32Array(max);
    this.ground = new Float32Array(max); this.gen = new Uint8Array(max);
    const g = new THREE.InstancedBufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(new Float32Array(12), 3));
    g.setAttribute('corner', new THREE.Float32BufferAttribute([-1, 0, 1, 0, 1, 1, -1, 1], 2));
    g.setIndex([0, 1, 2, 0, 2, 3]);
    const ia = (arr, n) => new THREE.InstancedBufferAttribute(arr, n).setUsage(THREE.DynamicDrawUsage);
    g.setAttribute('iPos', ia(this.pos, 3));
    g.setAttribute('iVel', ia(this.vel, 3));
    g.setAttribute('iCol', ia(this.col, 3));
    g.setAttribute('iData', ia(this.data, 4));
    g.instanceCount = max;
    g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e7);
    this.U = Uni({ uStretch: 0.06, uNight: 0, uTime: 0 });
    const U = this.U;
    const corner = attribute('corner', 'vec2');
    const iPos = attribute('iPos', 'vec3'), iVel = attribute('iVel', 'vec3'), iCol = attribute('iCol', 'vec3'), iData = attribute('iData', 'vec4');
    const vC = varyingProperty('vec2', 'vSparkC');
    const m = new NodeMaterial();
    m.name = 'fxSparks';
    m.vertexNode = Fn(() => {
      const size = iData.x, kind = iData.z, alpha = iData.w;
      const isGlow = kind.greaterThan(0.5).and(kind.lessThan(1.5));
      const ember = kind.greaterThan(1.5);
      // ground glow: a flat disc on the ground
      const c2 = vec2(corner.x, corner.y.mul(2).sub(1));
      const glowPos = cameraProjectionMatrix.mul(cameraViewMatrix.mul(vec4(iPos.add(vec3(c2.x.mul(size), 0.04, c2.y.mul(size))), 1)));
      // streak / ember: stretched along the screen-space velocity
      const h = cameraViewMatrix.mul(vec4(iPos, 1));
      const t = cameraViewMatrix.mul(vec4(iPos.sub(iVel.mul(U.uStretch).mul(select(ember, float(0.6), float(1)))), 1));
      const d = h.xy.div(tmax(0.05, h.z.negate())).sub(t.xy.div(tmax(0.05, t.z.negate())));
      const dl = length(d);
      const dir = select(dl.greaterThan(1e-6), d.div(tmax(dl, 1e-6)), vec2(0, 1));
      const pv = mix(t, h, corner.y).toVar();
      const w = size.mul(0.5);
      pv.xy.addAssign(vec2(dir.y.negate(), dir.x).mul(corner.x).mul(w).mul(select(ember, float(0.6), float(0.28)))); // thin streak, round-ish embers
      pv.xy.addAssign(dir.mul(corner.y.mul(2).sub(1)).mul(w));
      const streakPos = cameraProjectionMatrix.mul(pv);
      vC.assign(select(isGlow, c2, corner));
      return select(alpha.lessThanEqual(0), vec4(2, 2, 2, 1), select(isGlow, glowPos, streakPos));
    })();
    m.fragmentNode = Fn(() => {
      const age = iData.y, kind = iData.z, vA = iData.w;
      const isGlow = kind.greaterThan(0.5).and(kind.lessThan(1.5));
      const r = length(vC);
      const ga = exp(r.mul(r).mul(-4)).mul(float(1).sub(smoothstep(0.8, 1, r)));
      const glow = vec4(vec3(1, 0.42, 0.1).mul(ga).mul(vA).mul(U.uNight).mul(0.55), 0);
      const a = float(1).sub(smoothstep(0.2, 1, abs(vC.x)));
      const T = float(1).sub(age);
      const c = mix(mix(vec3(0.85, 0.1, 0.02), vec3(1, 0.48, 0.1), smoothstep(0.15, 0.55, T)), vec3(1, 0.94, 0.72), smoothstep(0.62, 0.95, T));
      const I = mix(0.8, 4, T.mul(T)).mul(select(kind.greaterThan(1.5), sin(U.uTime.mul(31).add(vC.y.mul(3)).add(vA.mul(40))).mul(0.45).add(0.55), float(1)));
      const streak = vec4(c.mul(iCol).mul(a).mul(vA).mul(I), 0);
      return select(isGlow, glow, streak);
    })();
    m.transparent = true; m.depthWrite = false; m.side = THREE.DoubleSide; // streak winding flips with direction
    m.blending = THREE.CustomBlending; m.blendSrc = THREE.OneFactor; m.blendDst = THREE.OneFactor;
    m.blendSrcAlpha = THREE.ZeroFactor; m.blendDstAlpha = THREE.OneFactor;
    this.material = fxOut(m);
    this.mesh = new THREE.Mesh(g, this.material);
    this.mesh.frustumCulled = false;
    this.mesh.renderOrder = 6;
    this.mesh.userData.noShadow = true;
    // compatibility: old code reads .points
    this.points = this.mesh;
  }

  setLimit(n) {
    n = Math.min(this.max, n);
    if (n < this.limit) for (let i = n; i < this.limit; i++) { this.life[i] = 0; this.data[i * 4 + 3] = 0; }
    this.limit = n;
    this.cursor %= n;
    this.mesh.geometry.instanceCount = n;
  }

  // o: life, size, gravity, drag, color, alpha, kind ('streak' | 'glow' | 'ember'), ground
  spawn(p, v, o, gen = 0) {
    const i = this.cursor;
    this.cursor = (this.cursor + 1) % this.limit;
    const j = i * 3;
    this.pos[j] = p.x; this.pos[j + 1] = p.y; this.pos[j + 2] = p.z;
    this.vel[j] = v.x; this.vel[j + 1] = v.y; this.vel[j + 2] = v.z;
    const c = o.color;
    // the colour now only tints: temperature does the rest
    if (c) { const m = Math.max(c[0], c[1], c[2], 1e-3); this.col[j] = 0.75 + 0.25 * c[0] / m; this.col[j + 1] = 0.75 + 0.25 * c[1] / m; this.col[j + 2] = 0.75 + 0.25 * c[2] / m; } else this.col.fill(1, j, j + 3);
    this.life[i] = this.maxLife[i] = o.life || 0.5;
    this.drag[i] = o.drag ?? 0.4;
    this.grav[i] = o.gravity ?? 9.8;
    this.a0[i] = o.alpha ?? 1;
    this.ground[i] = o.ground ?? p.y - 0.6;
    this.gen[i] = gen;
    const k = i * 4;
    const kind = SPARK_KIND[o.kind] ?? 0;
    this.data[k] = kind === 1 ? o.size || 1 : (o.size || 0.08) * (kind === 2 ? 0.55 : 0.6);
    this.data[k + 1] = 0; this.data[k + 2] = kind; this.data[k + 3] = this.a0[i];
  }

  update(dt, time) {
    this.U.uTime.value = time;
    const L = this.limit, P = this.pos, V = this.vel, Dd = this.data;
    for (let i = 0; i < L; i++) {
      if (this.life[i] <= 0) { Dd[i * 4 + 3] = 0; continue; }
      this.life[i] -= dt;
      const j = i * 3, k = i * 4;
      const t = Math.min(1, 1 - this.life[i] / this.maxLife[i]);
      Dd[k + 1] = t;
      const kind = Dd[k + 2];
      if (kind === 1) { Dd[k + 3] = this.a0[i] * (1 - t) * (1 - t); if (this.life[i] <= 0) Dd[k + 3] = 0; continue; }
      const dr = Math.exp(-this.drag[i] * dt);
      V[j] *= dr; V[j + 2] *= dr;
      V[j + 1] = V[j + 1] * dr - this.grav[i] * dt;
      P[j] += V[j] * dt; P[j + 1] += V[j + 1] * dt; P[j + 2] += V[j + 2] * dt;
      if (kind === 0 && P[j + 1] < this.ground[i]) {
        P[j + 1] = this.ground[i];
        if (V[j + 1] < -1.2) {
          V[j + 1] *= -0.32; V[j] *= 0.62; V[j + 2] *= 0.62;
          // fewer, smaller children on a hard bounce
          if (this.gen[i] === 0 && Dd[k] > 0.02 && Math.random() < 0.35 && this.life[i] > 0.08) {
            _cp.set(P[j], P[j + 1] + 0.01, P[j + 2]);
            _cv.set(V[j] + (Math.random() - 0.5) * 2, Math.abs(V[j + 1]) * (0.6 + Math.random() * 0.5), V[j + 2] + (Math.random() - 0.5) * 2);
            _co.life = this.life[i] * 0.6; _co.size = Dd[k] / 0.6 * 0.55; _co.gravity = this.grav[i]; _co.drag = this.drag[i]; _co.alpha = this.a0[i] * 0.8; _co.ground = this.ground[i]; _co.color = null; _co.kind = 'streak';
            this.spawn(_cp, _cv, _co, 1);
          }
        } else { V[j + 1] = 0; V[j] *= 0.9; V[j + 2] *= 0.9; }
      }
      Dd[k + 3] = this.a0[i] * (1 - t * t * t);
      if (this.life[i] <= 0) Dd[k + 3] = 0;
    }
    const g = this.mesh.geometry;
    for (const n of ['iPos', 'iVel', 'iCol', 'iData']) {
      const a = g.attributes[n];
      a.clearUpdateRanges(); a.addUpdateRange(0, L * a.itemSize); a.needsUpdate = true;
    }
  }

  clear() { this.life.fill(0); for (let i = 0; i < this.max; i++) this.data[i * 4 + 3] = 0; }
}
const _cp = new THREE.Vector3(), _cv = new THREE.Vector3(), _co = {};

// ------------------------------------------------------------ skid marks
// tread pattern, darker where passes overlap (alpha accumulates), a faint rubber sheen (lit,
// low roughness), dusty edges; small slides lay a lighter, narrower scrub mark
class SkidMarks {
  constructor(max = 4000) {
    this.max = max;
    this.pos = new Float32Array(max * 4 * 3);
    this.col = new Float32Array(max * 4 * 4);
    this.uv = new Float32Array(max * 4 * 2);
    const nrm = new Float32Array(max * 4 * 3);
    for (let i = 0; i < max * 4; i++) nrm[i * 3 + 1] = 1;
    const idx = new Uint32Array(max * 6);
    for (let i = 0; i < max; i++) idx.set([i * 4, i * 4 + 2, i * 4 + 1, i * 4 + 1, i * 4 + 2, i * 4 + 3], i * 6);
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(this.pos, 3).setUsage(THREE.DynamicDrawUsage));
    g.setAttribute('normal', new THREE.BufferAttribute(nrm, 3));
    g.setAttribute('color', new THREE.BufferAttribute(this.col, 4).setUsage(THREE.DynamicDrawUsage));
    g.setAttribute('uv', new THREE.BufferAttribute(this.uv, 2).setUsage(THREE.DynamicDrawUsage));
    g.setIndex(new THREE.BufferAttribute(idx, 1));
    g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e7);
    // unlit dark rubber (reads on any asphalt) with a faint sheen at grazing angles
    const mat = new MeshBasicNodeMaterial({
      map: treadTexture(), transparent: true, depthWrite: false,
      polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3,
    });
    const sheen = float(1).sub(clamp(normalize(cameraPosition.sub(positionWorld)).y, 0, 1)).pow(5);
    const vcol = attribute('color', 'vec4');
    mat.colorNode = vec4(materialColor.rgb.mul(vcol.rgb).add(vec3(0.045, 0.045, 0.05).mul(sheen)), materialColor.a.mul(vcol.a));
    this.mesh = new THREE.Mesh(g, mat);
    this.mesh.frustumCulled = false;
    this.mesh.renderOrder = 1;
    this.mesh.receiveShadow = true;
    this.mesh.userData.noShadow = true;
    this.cursor = 0;
    this.trails = new Map();
    this.dirty = false;
    this.lo = max; this.hi = -1;
  }

  add(key, p, right, width, intensity) {
    const scrub = intensity < 0.5;
    const hw = (scrub ? width * 0.8 : width) / 2;
    const lx = p.x - right.x * hw, lz = p.z - right.z * hw, rx = p.x + right.x * hw, rz = p.z + right.z * hw, y = p.y + 0.025;
    let tr = this.trails.get(key);
    if (!tr) { tr = { l: new THREE.Vector3(), r: new THREE.Vector3(), a: 0, v: 0, on: false }; this.trails.set(key, tr); }
    if (!tr.on) { tr.l.set(lx, y, lz); tr.r.set(rx, y, rz); tr.a = intensity; tr.v = 0; tr.on = true; return; }
    const dist = Math.hypot(tr.l.x - lx, tr.l.y - y, tr.l.z - lz);
    if (dist < 0.35) return;
    if (dist > 3) { tr.l.set(lx, y, lz); tr.r.set(rx, y, rz); tr.a = intensity; tr.v = 0; return; }
    const i = this.cursor;
    this.cursor = (this.cursor + 1) % this.max;
    const P = this.pos, C = this.col, U = this.uv;
    let o = i * 12;
    P[o] = tr.l.x; P[o + 1] = tr.l.y; P[o + 2] = tr.l.z;
    P[o + 3] = tr.r.x; P[o + 4] = tr.r.y; P[o + 5] = tr.r.z;
    P[o + 6] = lx; P[o + 7] = y; P[o + 8] = lz;
    P[o + 9] = rx; P[o + 10] = y; P[o + 11] = rz;
    const sh = (a) => (a < 0.5 ? 1.0 : 0.62);
    const al = (a) => (a < 0.5 ? a * 0.55 : Math.min(0.85, a));
    const s0 = sh(tr.a), s1 = sh(intensity), a0 = al(tr.a), a1 = al(intensity);
    o = i * 16;
    for (let k = 0; k < 4; k++) {
      const s = k < 2 ? s0 : s1, a = k < 2 ? a0 : a1;
      C[o + k * 4] = s; C[o + k * 4 + 1] = s; C[o + k * 4 + 2] = s; C[o + k * 4 + 3] = a;
    }
    const v1 = tr.v + dist / 2;
    o = i * 8;
    U[o] = 0; U[o + 1] = tr.v; U[o + 2] = 1; U[o + 3] = tr.v; U[o + 4] = 0; U[o + 5] = v1; U[o + 6] = 1; U[o + 7] = v1;
    tr.l.set(lx, y, lz); tr.r.set(rx, y, rz); tr.a = intensity; tr.v = v1;
    this.lo = Math.min(this.lo, i); this.hi = Math.max(this.hi, i);
    this.dirty = true;
  }

  end(key) { const tr = this.trails.get(key); if (tr) tr.on = false; }

  clear() {
    this.col.fill(0);
    this.trails.clear();
    this.lo = 0; this.hi = this.max - 1;
    this.dirty = true;
  }

  update() {
    if (!this.dirty) return;
    const g = this.mesh.geometry;
    const lo = this.lo, n = this.hi - this.lo + 1;
    // ranges accumulate until the next upload (three clears them after uploading), so segments
    // added over several updates between two renders all reach the GPU
    for (const [k, per] of [['position', 12], ['color', 16], ['uv', 8]]) {
      const a = g.attributes[k];
      a.addUpdateRange(lo * per, n * per); a.needsUpdate = true;
    }
    this.lo = this.max; this.hi = -1;
    this.dirty = false;
  }
}

// ------------------------------------------------------------ exhaust flames
// a cone per tailpipe; the shader makes it volumetric (bright where you look through the middle),
// turbulent, and for nitro adds a white core and shock diamonds
// volumetric-looking exhaust flame (TSL); U: time, intensity, nitro, seed
function flameMaterial(U) {
  const m = new NodeMaterial();
  m.name = 'fxFlame';
  m.fragmentNode = Fn(() => {
    const along = float(1).sub(uv().y); // 0 at the tip, 1 at the exhaust
    const ang = uv().x.mul(PI2);
    const core = abs(dot(normalize(normalView), positionViewDirection)).pow(1.3);
    const turb = sin(along.mul(21).sub(U.time.mul(57)).add(sin(ang.mul(3).add(U.time.mul(11)).add(U.seed)).mul(2.2))).mul(0.38).add(0.62);
    const body = smoothstep(0, 0.4, along);
    // nitro: blue-violet with a white core and shock diamonds
    const z = float(1).sub(along);
    const dia = pow(cos(z.mul(PI2).mul(3.2).sub(0.6)).mul(0.5).add(0.5), 10).mul(smoothstep(0.75, 0.15, z));
    const nCol = mix(vec3(0.32, 0.2, 1), vec3(0.78, 0.86, 1), core.mul(core)).mul(core.mul(2.4).add(1.1)).add(vec3(1, 0.97, 1).mul(dia).mul(core).mul(5));
    const nA = body.mul(core.mul(0.7).add(0.3)).mul(mix(0.8, 1, turb));
    const bCol = mix(vec3(1, 0.32, 0.05), vec3(1, 0.86, 0.55), core.mul(core).mul(along)).mul(core.mul(along).mul(2.8).add(1.4));
    const bA = body.mul(core.mul(0.75).add(0.25)).mul(turb);
    const isN = U.nitro.greaterThan(0.5);
    const a = select(isN, nA, bA).mul(U.intensity);
    return vec4(select(isN, nCol, bCol).mul(a), a);
  })();
  m.transparent = true; m.depthWrite = false; m.blending = THREE.AdditiveBlending; m.side = THREE.DoubleSide;
  m.uniforms = U;
  return fxOut(m);
}

const _BACK = new THREE.Vector3(0, 0, -1);
class Flames {
  constructor(vehicle) {
    this.v = vehicle;
    this.meshes = [];
    this.material = flameMaterial(Uni({ time: 0, intensity: 0, nitro: 0, seed: Math.random() * 10 }));
    const mdl = vehicle.model;
    mdl.exhaustPoints.forEach((p, i) => {
      const g = new THREE.ConeGeometry(0.075, 0.7, 12, 1, true);
      g.translate(0, 0.35, 0); // base ring at y=0, apex at +Y
      g.rotateX(-Math.PI / 2); // apex now points backwards (-Z)
      const m = new THREE.Mesh(g, this.material);
      m.position.copy(p);
      m.userData.kind = mdl.exhaustKinds?.[i] || 'main';
      m.userData.size = mdl.exhaustSizes?.[i] || 1;
      if (mdl.exhaustDirs?.[i]) m.quaternion.setFromUnitVectors(_BACK, mdl.exhaustDirs[i]);
      m.visible = false;
      m.renderOrder = 6;
      m.userData.noShadow = true;
      m.castShadow = false;
      vehicle.model.body.add(m);
      this.meshes.push(m);
    });
    this.pop = 0;
    this.popped = false;
    this.kinds = ['main'];
  }

  backfire(opts) {
    this.pop = 0.09 + Math.random() * 0.06;
    this.popScale = (0.8 + Math.random() * 0.8) * (opts?.scale ?? 1);
    this.kinds = opts?.kinds || ['main'];
    this.popped = true;
  }

  update(dt, time) {
    this.pop -= dt;
    const nitro = this.v.nitroActive;
    const on = nitro || this.pop > 0;
    const u = this.material.uniforms;
    u.time.value = time;
    u.nitro.value = nitro ? 1 : 0;
    u.intensity.value = nitro ? 0.95 : Math.min(1, this.pop / 0.05 + 0.4);
    const dirs = this.v.model.dynamicFlames ? this.v.model.exhaustDirs : null;
    for (let i = 0; i < this.meshes.length; i++) {
      const m = this.meshes[i];
      const k = m.userData.kind;
      m.visible = nitro ? k === 'main' : on && this.kinds.includes(k);
      if (m.visible) {
        const s = (nitro ? 1.9 + Math.random() * 0.45 : this.popScale * (0.7 + Math.random() * 0.6)) * m.userData.size;
        const w = (nitro ? 1.1 : 1.5) * Math.min(1.3, 0.55 + m.userData.size * 0.45);
        m.scale.set(w, w, s);
        if (dirs) m.quaternion.setFromUnitVectors(_BACK, dirs[i]);
      }
    }
  }
}

// ------------------------------------------------------------ barrier scuffs (persistent decals)
function scuffTexture() {
  const c = document.createElement('canvas'); c.width = 256; c.height = 64;
  const x = c.getContext('2d');
  for (let i = 0; i < 70; i++) {
    const y = 14 + Math.random() * 36, l = 60 + Math.random() * 180, x0 = Math.random() * (256 - l);
    const g = x.createLinearGradient(x0, 0, x0 + l, 0);
    g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(0.3, `rgba(255,255,255,${0.2 + Math.random() * 0.4})`); g.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = g; x.fillRect(x0, y, l, 1 + Math.random() * 3);
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
class Scuffs {
  constructor(max = 120) {
    this.max = max; this.n = 0; this.cursor = 0;
    const mat = new THREE.MeshStandardMaterial({ map: scuffTexture(), transparent: true, depthWrite: false, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -4 });
    this.mesh = new THREE.InstancedMesh(new THREE.PlaneGeometry(1, 1), mat, max);
    this.mesh.count = 0; this.mesh.frustumCulled = false; this.mesh.renderOrder = 2; this.mesh.userData.noShadow = true;
    this.mesh.setColorAt(0, new THREE.Color());
    this.last = new THREE.Vector3(1e9, 0, 0); this._m = new THREE.Matrix4(); this._x = new THREE.Vector3(); this._y = new THREE.Vector3(); this._n = new THREE.Vector3(); this._c = new THREE.Color();
  }
  add(p, normal, dir, color) {
    if (p.distanceToSquared(this.last) < 0.36) return; // one streak per ~0.6 m of grinding
    this.last.copy(p);
    const n = this._n.copy(normal).setY(0).normalize();
    const x = this._x.copy(dir).addScaledVector(n, -dir.dot(n)).setY(0);
    if (x.lengthSq() < 1e-4) x.set(-n.z, 0, n.x);
    x.normalize();
    const len = 0.8 + Math.random() * 0.9, h = 0.12 + Math.random() * 0.16;
    x.multiplyScalar(len);
    this._m.makeBasis(x, this._y.set(0, h, 0), n);
    this._m.setPosition(p.x + n.x * 0.015, p.y + (Math.random() - 0.5) * 0.2, p.z + n.z * 0.015);
    const i = this.cursor; this.cursor = (this.cursor + 1) % this.max; this.n = Math.min(this.max, this.n + 1);
    this.mesh.setMatrixAt(i, this._m);
    this.mesh.setColorAt(i, color && Math.random() < 0.4 ? this._c.set(color) : this._c.setRGB(0.04, 0.04, 0.04));
    this.mesh.count = this.n;
    this.mesh.instanceMatrix.needsUpdate = true; this.mesh.instanceColor.needsUpdate = true;
  }
  clear() { this.n = 0; this.cursor = 0; this.mesh.count = 0; }
}

// ------------------------------------------------------------ debris: chips that bounce and settle
// one instanced mesh for concrete chips, plastic shards, glass glints and tyre marbles
const DEBRIS = {
  concrete: { color: 0xb9b5ac, s: [0.045, 0.035, 0.04], life: 7, bounce: 0.35 },
  plastic: { color: 0x17181b, s: [0.05, 0.012, 0.035], life: 8, bounce: 0.3 },
  glass: { color: 0xd8f0f8, s: [0.022, 0.006, 0.018], life: 8, bounce: 0.25 },
  marble: { color: 0x0e0e0f, s: [0.011, 0.009, 0.011], life: 12, bounce: 0.15 },
};
class Chips {
  constructor(max = 160) {
    this.max = max; this.limit = max; this.cursor = 0;
    const g = new THREE.OctahedronGeometry(1, 0);
    this.mesh = new THREE.InstancedMesh(g, new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.42, metalness: 0.05, envMapIntensity: 1.3 }), max);
    this.mesh.frustumCulled = false; this.mesh.castShadow = true; this.mesh.count = max;
    this.mesh.setColorAt(0, new THREE.Color());
    this.p = new Float32Array(max * 3); this.v = new Float32Array(max * 3); this.life = new Float32Array(max); this.ground = new Float32Array(max);
    this.rot = new Float32Array(max * 3); this.size = new Float32Array(max * 3); this.bounce = new Float32Array(max); this.spinV = new Float32Array(max);
    this._m = new THREE.Matrix4(); this._q = new THREE.Quaternion(); this._e = new THREE.Euler(); this._s = new THREE.Vector3(); this._pp = new THREE.Vector3(); this._c = new THREE.Color();
    for (let i = 0; i < max; i++) this._hide(i);
    this.mesh.instanceMatrix.needsUpdate = true;
  }
  _hide(i) { this._m.makeScale(0, 0, 0); this.mesh.setMatrixAt(i, this._m); }
  setLimit(n) { n = Math.min(this.max, n); for (let i = n; i < this.limit; i++) { this.life[i] = 0; this._hide(i); } this.limit = n; this.cursor %= n; this.mesh.count = n; this.mesh.instanceMatrix.needsUpdate = true; }
  // p, normal (or null), ground height, count, kind ('concrete' | 'plastic' | 'glass' | 'marble'), optional colour
  spawn(p, normal, ground, n, kind = 'concrete', color = null, speed = 1) {
    const K = DEBRIS[kind] || DEBRIS.concrete;
    for (let k = 0; k < n; k++) {
      const i = this.cursor; this.cursor = (this.cursor + 1) % this.limit;
      const j = i * 3;
      this.p[j] = p.x; this.p[j + 1] = p.y; this.p[j + 2] = p.z;
      const nx = normal ? normal.x : 0, nz = normal ? normal.z : 0;
      this.v[j] = (nx * (2 + Math.random() * 4) + (Math.random() - 0.5) * 3) * speed;
      this.v[j + 1] = (1.5 + Math.random() * 3.5) * speed;
      this.v[j + 2] = (nz * (2 + Math.random() * 4) + (Math.random() - 0.5) * 3) * speed;
      this.life[i] = K.life * (0.7 + Math.random() * 0.5); this.ground[i] = ground; this.bounce[i] = K.bounce;
      const sc = 0.6 + Math.random() * 0.9;
      this.size[j] = K.s[0] * sc; this.size[j + 1] = K.s[1] * sc; this.size[j + 2] = K.s[2] * sc;
      this.rot[j] = Math.random() * 6; this.rot[j + 1] = Math.random() * 6; this.rot[j + 2] = Math.random() * 6;
      this.spinV[i] = kind === 'marble' ? 10 : 4;
      this.mesh.setColorAt(i, this._c.set(color ?? K.color));
    }
    this.mesh.instanceColor.needsUpdate = true;
  }
  update(dt) {
    let any = false;
    for (let i = 0; i < this.limit; i++) {
      if (this.life[i] <= 0) continue;
      any = true;
      this.life[i] -= dt;
      const P = this.p, Vv = this.v, j = i * 3;
      Vv[j + 1] -= 9.8 * dt;
      P[j] += Vv[j] * dt; P[j + 1] += Vv[j + 1] * dt; P[j + 2] += Vv[j + 2] * dt;
      const moving = Math.abs(Vv[j]) + Math.abs(Vv[j + 1]) + Math.abs(Vv[j + 2]) > 0.05;
      const rest = this.ground[i] + this.size[j + 1] * 0.8;
      if (P[j + 1] < rest) {
        P[j + 1] = rest;
        Vv[j + 1] = Math.abs(Vv[j + 1]) > 0.6 ? -Vv[j + 1] * this.bounce[i] : 0;
        const f = Vv[j + 1] === 0 ? Math.exp(-dt * 6) : 0.6;
        Vv[j] *= f; Vv[j + 2] *= f;
        if (Vv[j + 1] === 0) { this.rot[j] = Math.round(this.rot[j] / Math.PI) * Math.PI * 0.2 + this.rot[j] * 0.8; this.rot[j + 2] *= 0.8; } // settle flat
      }
      if (moving) { this.rot[j] += Vv[j] * dt * this.spinV[i]; this.rot[j + 2] += Vv[j + 2] * dt * this.spinV[i]; }
      const sc = Math.min(1, this.life[i] / 1.5);
      this._q.setFromEuler(this._e.set(this.rot[j], this.rot[j + 1], this.rot[j + 2]));
      this._m.compose(this._pp.set(P[j], P[j + 1], P[j + 2]), this._q, this._s.set(this.size[j] * sc, this.size[j + 1] * sc, this.size[j + 2] * sc));
      this.mesh.setMatrixAt(i, this._m);
      if (this.life[i] <= 0) this._hide(i);
    }
    if (any || this._was) this.mesh.instanceMatrix.needsUpdate = true;
    this._was = any;
  }
  clear() { this.life.fill(0); for (let i = 0; i < this.max; i++) this._hide(i); this.mesh.instanceMatrix.needsUpdate = true; }
}

// ------------------------------------------------------------ manager
const _q = new THREE.Quaternion(), _d = new THREE.Vector3(), _w = new THREE.Vector3(), _UP = new THREE.Vector3(0, 1, 0);
const _sunDir = new THREE.Vector3(), _col = new THREE.Color();

export class Effects {
  constructor(scene) {
    this.scene = scene;
    this.smoke = new ParticleSystem(MAX.smoke, this);
    this.sparks = new Sparks(MAX.sparks);
    this.skids = new SkidMarks(5000);
    this.scuffs = new Scuffs(120);
    this.chips = new Chips(MAX.chips);
    // one shared light for exhaust pops (nearest car) and wreck fires; in the scene from the start
    // so the light count never changes mid-race
    this.light = new THREE.PointLight(0xff7a2a, 0, 9, 2);
    this.light.castShadow = false;
    scene.add(this.smoke.points, this.sparks.mesh, this.skids.mesh, this.scuffs.mesh, this.chips.mesh, this.light);
    this.flames = new Map();
    this.time = 0;
    this.tmpV = new THREE.Vector3();
    this.tmpP = new THREE.Vector3();
    this.engineLocal = new THREE.Vector3();
    this.camPos = new THREE.Vector3(0, 1e6, 0);
    this.flash = { t: 0, p: new THREE.Vector3(), d2: Infinity };
    this.fire = { p: new THREE.Vector3(), d2: Infinity, on: false };
    this.night = 0;
    this.quality = null;
    this.lights = null; this.lightScan = 0;
  }

  setTint(color) {
    this.smoke.U.tint.value.set(color);
    const c = this.smoke.U.tint.value;
    // dark tints are night: sparks throw a glow on the ground, fires light up their surroundings
    this.night = Math.max(0, Math.min(1, (0.8 - (c.r * 0.3 + c.g * 0.55 + c.b * 0.15)) / 0.3));
  }

  register(vehicle) { this.flames.set(vehicle, new Flames(vehicle)); }

  backfire(vehicle, opts) { this.flames.get(vehicle)?.backfire(opts); }

  // opts.ground: ground height under the hit; opts.concrete: a wall hit (false: car or prop); opts.color: paint
  impact(point, normal, strength, opts = {}) {
    const ground = opts.ground ?? point.y - 0.5;
    const n = Math.min(60, 8 + strength * 2.4);
    for (let k = 0; k < n; k++) {
      const v = this.tmpV.set((Math.random() - 0.5) * 8, Math.random() * 5 + 1, (Math.random() - 0.5) * 8);
      if (normal) v.addScaledVector(normal, 4 + Math.random() * strength * 0.4);
      _co.life = 0.35 + Math.random() * 0.55; _co.size = 0.06 + Math.random() * 0.1; _co.gravity = 14; _co.drag = 0.6; _co.color = null; _co.alpha = 1; _co.ground = ground; _co.kind = 'streak';
      this.sparks.spawn(point, v, _co);
    }
    if (this.night > 0.05) { _w.set(point.x, ground, point.z); _co.life = 0.25; _co.size = 1.1 + strength * 0.015; _co.alpha = 1; _co.kind = 'glow'; this.sparks.spawn(_w, _d.set(0, 0, 0), _co); }
    for (let k = 0; k < Math.min(8, strength * 0.4); k++) {
      this.smoke.spawn(point, this.tmpV.set((Math.random() - 0.5) * 2, 1 + Math.random(), (Math.random() - 0.5) * 2), { life: 1.2, size: 1.1, grow: 2.2, color: [0.62, 0.6, 0.58], alpha: 0.35, drag: 1.5, ground });
    }
    if (opts.concrete !== false && strength > 8) {
      for (let k = 0; k < Math.min(14, strength * 0.5); k++) {
        const v = this.tmpV.set((Math.random() - 0.5) * 2.5, 0.4 + Math.random() * 1.4, (Math.random() - 0.5) * 2.5);
        if (normal) v.addScaledVector(normal, 1 + Math.random() * 2);
        this.smoke.spawn(point, v, { life: 1.6 + Math.random(), size: 0.5 + Math.random() * 0.6, grow: 1.6, color: [0.8, 0.78, 0.72], alpha: 0.5, drag: 1.8, gravity: 0.25, ground });
      }
      this.chips.spawn(point, normal, ground, Math.min(16, Math.round(strength * 0.4)));
    }
    if (strength > 10) {
      // bits of the car: trim / bumper plastic and glass glints
      this.chips.spawn(point, normal, ground, Math.min(10, Math.round(strength * 0.25)), 'plastic', opts.color && Math.random() < 0.5 ? opts.color : null);
      if (strength > 16) this.chips.spawn(point, normal, ground, Math.min(14, Math.round(strength * 0.35)), 'glass', null, 0.8);
    }
  }

  // opts: { normal (out of the wall), dir (car travel), color (paint), ground } leave a scuff on the wall
  scrape(point, speed, opts) {
    const ground = opts?.ground ?? point.y - 0.45;
    const dir = opts?.dir;
    for (let k = 0; k < 3; k++) {
      const v = this.tmpV.set((Math.random() - 0.5) * 4, Math.random() * 3, (Math.random() - 0.5) * 4);
      if (dir) v.addScaledVector(dir, speed * (0.15 + Math.random() * 0.2));
      _co.life = 0.25 + Math.random() * 0.35; _co.size = 0.05 + Math.random() * 0.07; _co.gravity = 12; _co.drag = 0.4; _co.color = null; _co.alpha = 1; _co.ground = ground; _co.kind = 'streak';
      this.sparks.spawn(point, v, _co);
    }
    if (this.night > 0.05 && this.time - (this._glowT || 0) > 0.05) {
      this._glowT = this.time;
      _w.set(point.x, ground, point.z); _co.life = 0.18; _co.size = 1.1; _co.alpha = 0.8; _co.kind = 'glow';
      this.sparks.spawn(_w, _d.set(0, 0, 0), _co);
    }
    if (opts?.normal) this.scuffs.add(point, opts.normal, opts.dir || this.tmpV.set(-opts.normal.z, 0, opts.normal.x), opts.color);
  }

  // a wheel hitting the kerb: a puff of dust and a spray of grit (race code hook)
  kerbStrike(point, speed = 20) {
    const k = Math.min(1, speed / 40);
    for (let i = 0; i < 3 + k * 4; i++) {
      this.smoke.spawn(point, this.tmpV.set((Math.random() - 0.5) * 1.5, 0.4 + Math.random() * 0.8, (Math.random() - 0.5) * 1.5), { life: 0.9 + Math.random() * 0.6, size: 0.4 + Math.random() * 0.4, grow: 1.4, color: [0.66, 0.6, 0.5], alpha: 0.4, drag: 2, gravity: 0.2, ground: point.y - 0.05 });
    }
    for (let i = 0; i < 6 + k * 10; i++) {
      this.smoke.spawn(point, this.tmpV.set((Math.random() - 0.5) * 3, 1 + Math.random() * 2.5, (Math.random() - 0.5) * 3), { life: 0.5 + Math.random() * 0.3, size: 0.05 + Math.random() * 0.05, color: [0.18, 0.16, 0.14], alpha: 0.9, drag: 0.3, gravity: 9.8, spin: 0, ground: point.y - 0.3 });
    }
  }

  // called from the smoke draw: camera-dependent uniforms (sun in view space) and the nearest-car tests
  _beforeParticles(cam) {
    this.camPos.copy(cam.position);
    const U = this.smoke.U;
    const L = this.lights;
    if (L?.sun) {
      _sunDir.copy(L.sun.position);
      if (L.sun.target) _sunDir.sub(L.sun.target.position);
      _sunDir.normalize();
    } else _sunDir.set(0.4, 0.8, 0.3).normalize();
    U.uSunV.value.copy(_sunDir).transformDirection(cam.matrixWorldInverse);
  }

  _scanLights() {
    let sun = null, hemi = null, amb = null;
    this.scene.traverse((o) => {
      if (o.isDirectionalLight && (!sun || o.intensity > sun.intensity)) sun = o;
      else if (o.isHemisphereLight && !hemi) hemi = o;
      else if (o.isAmbientLight && !amb) amb = o;
    });
    this.lights = { sun, hemi, amb };
  }

  _lightColors() {
    const U = this.smoke.U, L = this.lights;
    // sun hue (orange at sunset) with fixed weight; ambient from the sky
    if (L?.sun) { _col.copy(L.sun.color); const m = Math.max(_col.r, _col.g, _col.b, 1e-3); U.uSunCol.value.setRGB(_col.r / m, _col.g / m, _col.b / m).multiplyScalar(0.72); }
    if (L?.hemi) { _col.copy(L.hemi.color).lerp(L.hemi.groundColor, 0.35); const m = Math.max(_col.r, _col.g, _col.b, 1e-3); U.uAmbCol.value.setRGB(_col.r / m, _col.g / m, _col.b / m).multiplyScalar(0.46); }
  }

  _applyQuality() {
    const q = FX_CFG.quality;
    if (q === this.quality) return;
    this.quality = q;
    const C = CAPS[q] || CAPS.high;
    this.smoke.setLimit(C.smoke);
    this.sparks.setLimit(C.sparks);
    this.chips.setLimit(C.chips);
  }

  update(dt, vehicles) {
    this.time += dt;
    this._applyQuality();
    this.lightScan -= dt;
    if (!this.lights || (!this.lights.sun && this.lightScan <= 0)) { this._scanLights(); this.lightScan = 3; }
    this._lightColors();
    this.sparks.U.uNight.value = this.night;
    FX_CFG.hazeN = 0;
    this.fire.on = false; this.fire.d2 = Infinity;
    for (const v of vehicles) {
      const f = this.flames.get(v);
      if (f) {
        f.update(dt, this.time);
        if (f.popped) { f.popped = false; this._popFx(f); }
        if (v.nitroActive) for (const m of f.meshes) if (m.visible) { m.getWorldPosition(_w); m.getWorldQuaternion(_q); _d.copy(_BACK).applyQuaternion(_q); pushHaze(_w, _d, 1.6, 0.22, 1); break; }
      }
      const offroad = v.surfaceGrip < 1;
      for (let i = 0; i < 4; i++) {
        const slip = v.wheelSlip[i];
        const key = v.name + i;
        const cp = v.contactWheels[i];
        if (slip > 0.22 && v.speed > 2) {
          this.skids.add(key, cp, v.left, i < 2 ? v.B.tireWidthF : v.B.tireWidthR, Math.min(1, slip * 1.2));
          // tyre smoke: dense, white-grey, rolls along the ground and lingers
          const ex = Math.min(1, (slip - 0.3) / 0.5);
          const rate = ex > 0 ? ex * (20 + v.speed * 1.0) * (i < 2 && !v.model?.frontSmoke ? 0.35 : 1) * (v.model?.smokeStyle?.rate || 1) : 0;
          let n = rate * dt;
          while (n > 0) {
            if (Math.random() < n) {
              this.tmpP.set(cp.x + (Math.random() - 0.5) * 0.4, cp.y + 0.25, cp.z + (Math.random() - 0.5) * 0.4);
              const vv = this.tmpV.set(v.vel.x * 0.22 + (Math.random() - 0.5) * 1.8, 0.25 + Math.random() * 0.55, v.vel.z * 0.22 + (Math.random() - 0.5) * 1.8);
              const sty = v.model?.smokeStyle;
              const c = offroad ? [0.62, 0.55, 0.45] : sty?.color || [0.9, 0.9, 0.92];
              this.smoke.spawn(this.tmpP, vv, { life: 1.5 + Math.random() * 1.7, size: (0.75 + Math.random() * 0.45) * (sty?.size || 1), grow: 1.5 + Math.random() * 1.2, color: c, alpha: Math.min(0.5, (0.09 + ex * 0.2) * (sty?.alpha || 1)), drag: 1.1, gravity: -0.08, spin: 0.8, ground: cp.y });
            }
            n -= 1;
          }
          // tyre marbles flicked out at the edges of heavy slides
          if (slip > 0.6 && v.speed > 5 && Math.random() < dt * 3) {
            const side = Math.random() < 0.5 ? -1 : 1, hw = (i < 2 ? v.B.tireWidthF : v.B.tireWidthR) / 2 + 0.05 + Math.random() * 0.2;
            _w.set(cp.x + v.left.x * hw * side, cp.y + 0.05, cp.z + v.left.z * hw * side);
            this.chips.spawn(_w, null, cp.y, 1, 'marble', null, 0.25);
          }
        } else this.skids.end(key);
      }
      if (v.health !== undefined && v.health < 0.4) this._damageSmoke(v, dt);
      v.model?.emitFx?.(this, dt, v);
      // white-hot front discs shed tiny incandescent sparks (near cars only)
      const mdl = v.model;
      if (mdl?.wheels && mdl.heatVis > (mdl.sparkHeat ?? 0.88) && v.speed > 4 && mdl.lodApplied <= 0) {
        for (let i = 0; i < 2; i++) {
          if (Math.random() > dt * 14) continue;
          const w = mdl.wheels[i];
          w.group.getWorldPosition(this.tmpP);
          const a = Math.random() * Math.PI * 2, r = v.B.wheelRadius * v.B.rimRatio * 0.8;
          this.tmpP.y += Math.cos(a) * r;
          if (v.forward) this.tmpP.addScaledVector(v.forward, Math.sin(a) * r);
          this.sparks.spawn(this.tmpP, this.tmpV.set(v.vel.x * 0.6 + (Math.random() - 0.5), 0.5 + Math.random(), v.vel.z * 0.6 + (Math.random() - 0.5)), { life: 0.2 + Math.random() * 0.25, size: 0.04, gravity: 9, drag: 0.4, color: [1, 0.72, 0.35], alpha: 1 });
        }
      }
    }
    // the shared light: an exhaust pop flash wins, otherwise the nearest wreck fire flickers
    const Lt = this.light;
    if (this.flash.t > 0) {
      this.flash.t -= dt;
      Lt.color.setRGB(1, 0.55, 0.2);
      Lt.position.copy(this.flash.p);
      Lt.intensity = Math.max(0, this.flash.t / 0.09) * 9;
      Lt.distance = 6;
    } else if (this.fire.on) {
      const fl = 0.72 + 0.18 * Math.sin(this.time * 23) * Math.sin(this.time * 7.3) + 0.1 * Math.sin(this.time * 51);
      Lt.color.setRGB(1, 0.5, 0.16);
      Lt.position.copy(this.fire.p);
      Lt.intensity = 5 * fl;
      Lt.distance = 11;
    } else Lt.intensity = 0;
    this.smoke.update(dt);
    this.sparks.update(dt, this.time);
    this.chips.update(dt);
    this.skids.update();
  }

  // an exhaust pop: a short smoke puff and (for the car nearest the camera) a flash on the bumper
  _popFx(f) {
    for (const m of f.meshes) {
      if (!m.visible) continue;
      m.getWorldPosition(_w); m.getWorldQuaternion(_q); _d.copy(_BACK).applyQuaternion(_q);
      for (let k = 0; k < 4; k++) {
        this.tmpP.copy(_w).addScaledVector(_d, 0.25 + Math.random() * 0.2);
        this.smoke.spawn(this.tmpP, this.tmpV.copy(_d).multiplyScalar(1.5 + Math.random()).add(_cv.set((Math.random() - 0.5) * 0.4, 0.3 + Math.random() * 0.3, (Math.random() - 0.5) * 0.4)), { life: 0.7 + Math.random() * 0.4, size: 0.3, grow: 1.1, color: [0.32, 0.31, 0.3], alpha: 0.4, drag: 2.5, gravity: -0.2, ground: _w.y - 0.3 });
      }
      pushHaze(_w, _d, 0.9, 0.16, 0.7);
      const d2 = _w.distanceToSquared(this.camPos);
      if (this.flash.t <= 0 || d2 < this.flash.d2) { this.flash.t = 0.09; this.flash.d2 = d2; this.flash.p.copy(_w).addScaledVector(_d, 0.35); }
    }
  }

  // engine smoke when damaged: light grey thickening to black; a wreck burns
  _damageSmoke(v, dt) {
    const ex = v.wrecked ? 1 : (0.4 - v.health) / 0.4;
    const front = v.P.weightFront > 0.48;
    this.engineLocal.set(0, 0.95, (front ? 0.3 : -0.28) * v.B.length);
    v.model.body.updateMatrixWorld();
    const p = _w.copy(this.engineLocal).applyMatrix4(v.model.body.matrixWorld);
    const gy = p.y - 0.95;
    let n = (v.wrecked ? 22 : 3 + ex * 14) * dt;
    const dark = v.wrecked ? 0.07 : 0.72 - ex * 0.58;
    while (n > 0) {
      if (Math.random() < n) {
        this.tmpP.set(p.x + (Math.random() - 0.5) * 0.5, p.y + (v.wrecked ? 0.6 : 0), p.z + (Math.random() - 0.5) * 0.5);
        const up = v.wrecked ? 2.4 + Math.random() * 1.4 : 1.2 + Math.random() * 1.0;
        this.smoke.spawn(this.tmpP, this.tmpV.set(v.vel.x * 0.4 + (Math.random() - 0.5), up, v.vel.z * 0.4 + (Math.random() - 0.5)), {
          life: 2.2 + Math.random() * 2, size: 0.6 + ex * 0.6, grow: 1.6 + ex * 2.2, color: [dark, dark, dark * 1.04], alpha: 0.28 + ex * 0.42, drag: 0.7, gravity: -0.5 - ex * 0.4, spin: 0.7, ground: gy,
        });
      }
      n -= 1;
    }
    if (!v.wrecked) return;
    // layered flipbook flames from the engine bay, embers rising, firelight
    let f = 34 * dt;
    while (f > 0) {
      if (Math.random() < f) {
        this.tmpP.set(p.x + (Math.random() - 0.5) * 0.8, p.y - 0.15 + Math.random() * 0.2, p.z + (Math.random() - 0.5) * 0.8);
        this.smoke.spawn(this.tmpP, this.tmpV.set((Math.random() - 0.5) * 0.5, 1.0 + Math.random() * 1.2, (Math.random() - 0.5) * 0.5), {
          kind: 'fire', life: 0.55 + Math.random() * 0.45, size: 0.55 + Math.random() * 0.5, grow: 0.5, color: [1, 1, 1], alpha: 0.95, drag: 1.2, gravity: -1.2, spin: 0.6, ground: gy,
        });
      }
      f -= 1;
    }
    let e = 14 * dt;
    while (e > 0) {
      if (Math.random() < e) {
        this.tmpP.set(p.x + (Math.random() - 0.5) * 0.7, p.y + 0.2, p.z + (Math.random() - 0.5) * 0.7);
        _co.life = 0.9 + Math.random() * 1.1; _co.size = 0.035 + Math.random() * 0.03; _co.gravity = -1.6; _co.drag = 0.9; _co.color = null; _co.alpha = 1; _co.kind = 'ember'; _co.ground = gy;
        this.sparks.spawn(this.tmpP, this.tmpV.set((Math.random() - 0.5) * 1.2, 1.2 + Math.random() * 1.8, (Math.random() - 0.5) * 1.2), _co);
      }
      e -= 1;
    }
    const d2 = p.distanceToSquared(this.camPos);
    if (d2 < this.fire.d2) { this.fire.d2 = d2; this.fire.on = true; this.fire.p.set(p.x, p.y + 0.5, p.z); }
    pushHaze(this.tmpP.set(p.x, p.y + 0.7, p.z), _UP, 2.6, 0.5, 1.2);
  }

  clear() {
    this.skids.clear();
    this.scuffs.clear();
    this.chips.clear();
    this.smoke.clear();
    this.sparks.clear();
    this.flash.t = 0;
    this.light.intensity = 0;
  }
}
