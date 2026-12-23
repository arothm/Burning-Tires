// Pursuit-unit kit: a low-profile LED light bar, push bar with siren speaker, grille / mirror /
// rear-window strobes, an A-pillar spotlight, antennas, a prisoner cage and an original livery.
// Everything opaque is one merged mesh with one material (the LED modules are emissive segments
// picked by a per-vertex index and lit by a flash-pattern function in the shader); everything
// that glows (polycarbonate cover, halos, headlight wig-wag, coloured ground spill) is one
// additive mesh. Two draw calls per unit for bar + equipment.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, attribute, varyingProperty, positionGeometry, normalGeometry, normalLocal, normalView, positionViewDirection,
  modelViewMatrix, transformNormalToView, cameraProjectionMatrix, materialColor, materialMetalness, materialRoughness,
  materialEmissive, texture, vec2, vec3, vec4, float, fract, sin, cos, dot, floor, abs, exp, pow, length, mod, select,
  normalize, mix as tmix, step as tstep, smoothstep as tsmooth, clamp as tclamp, max as tmax,
} from 'three/tsl';
import { slots, U as Uni, fxOut } from '../core/nodeMat.js';

export const PATTERNS = ['Alternating', 'Wig-wag', 'Quad flash', 'Sweep'];

// segment indices: 0–4 blue (−X side), 5–9 red (+X side); aux white lights above 19
const SEG = { take: 20, alleyL: 21, alleyR: 22, spot: 23, wigL: 30, wigR: 31 };

// ------------------------------------------------------------ flash patterns (GLSL + JS twin)
// TSL twins of pFlash / pLevel / pColor below (U: the bar's uniforms)
function nFlash(i, t, pat) {
  const s = tstep(4.5, i), right = s.greaterThan(0.5);
  const k = select(right, i.sub(5), float(4).sub(i));
  // alternating double flash
  const ph0 = fract(t.mul(1.25)), q0 = fract(ph0.mul(2));
  const on0 = select(right, tstep(ph0, 0.5), tstep(0.5, ph0)).mul(tstep(q0, 0.16).add(tstep(0.3, q0).mul(tstep(q0, 0.46))));
  // wig-wag, outer and inner modules crossed
  const a1 = tstep(fract(t.mul(1.6)), 0.5), side1 = select(right, a1, float(1).sub(a1));
  const on1 = select(k.greaterThan(2.5), side1, float(1).sub(side1));
  // quad flash
  const ph2 = fract(t.mul(0.8)), q2 = fract(ph2.mul(2));
  const on2 = select(right, tstep(ph2, 0.5), tstep(0.5, ph2)).mul(tstep(q2, 0.84)).mul(tstep(fract(q2.div(0.84).mul(4)), 0.55));
  // sweep
  const pos = float(1).sub(abs(fract(t.mul(0.7)).mul(2).sub(1))).mul(9);
  const on3 = tclamp(float(1.7).sub(abs(i.sub(pos))), 0, 1);
  return select(pat.lessThan(0.5), on0, select(pat.lessThan(1.5), on1, select(pat.lessThan(2.5), on2, on3)));
}
function nLevel(U, seg) {
  seg = float(seg);
  const a = tstep(fract(U.uTime.mul(2.5)), 0.5);
  let l = U.uWig.mul(U.uOn).mul(select(seg.lessThan(30.5), a, float(1).sub(a)));
  l = select(seg.lessThan(23.5), U.uSpot, l);
  l = select(seg.lessThan(22.5), U.uAlley, l);
  l = select(seg.lessThan(20.5), U.uTake, l);
  l = select(seg.lessThan(9.5), select(U.uManual.greaterThan(0.5), select(seg.greaterThan(4.5), U.uR, U.uB), U.uOn.mul(nFlash(seg, U.uTime, U.uPat))), l);
  return select(seg.lessThan(-0.5), float(0), l);
}
const nColor = (seg) => select(float(seg).greaterThan(19.5), vec3(1, 0.97, 0.92), select(float(seg).greaterThan(4.5), vec3(1, 0.05, 0.03), vec3(0.06, 0.24, 1)));

function pFlash(i, t, pat) {
  const fract = (x) => x - Math.floor(x), step = (e, x) => (x >= e ? 1 : 0);
  const s = i > 4.5 ? 1 : 0, k = s ? i - 5 : 4 - i;
  if (pat === 0) { const ph = fract(t * 1.25), side = s ? step(ph, 0.5) : step(0.5, ph), q = fract(ph * 2); return side * (step(q, 0.16) + step(0.3, q) * step(q, 0.46)); }
  if (pat === 1) { const a = step(fract(t * 1.6), 0.5), side = s ? a : 1 - a; return k > 2.5 ? side : 1 - side; }
  if (pat === 2) { const ph = fract(t * 0.8), side = s ? step(ph, 0.5) : step(0.5, ph), q = fract(ph * 2); return side * step(q, 0.84) * step(fract((q / 0.84) * 4), 0.55); }
  const pos = (1 - Math.abs(fract(t * 0.7) * 2 - 1)) * 9;
  return Math.max(0, Math.min(1, 1.7 - Math.abs(i - pos)));
}

// light level of each side (0..1), for point lights and the CPU side of the effects
export function barLevels(bar) {
  const U = bar.U;
  if (U.uManual.value > 0.5) return { red: U.uR.value, blue: U.uB.value };
  let red = 0, blue = 0;
  for (let i = 0; i < 10; i++) {
    const l = pFlash(i, U.uTime.value, U.uPat.value) * U.uOn.value;
    if (i > 4.5) red += l; else blue += l;
  }
  return { red: red / 5, blue: blue / 5 };
}

// ------------------------------------------------------------ geometry builder
class Kit {
  constructor() { this.parts = []; this.tris = 0; }
  // add a primitive: converts to non-indexed, applies the matrix, fills the kit attributes
  add(geo, m, { color = 0x141518, metal = 0.3, rough = 0.5, seg = -1, anim = 0 } = {}) {
    let g = geo.index ? geo.toNonIndexed() : geo;
    if (g !== geo) geo.dispose();
    g.applyMatrix4(m);
    const n = g.attributes.position.count;
    const c = new THREE.Color(color);
    const col = new Float32Array(n * 3), mr = new Float32Array(n * 2), sg = new Float32Array(n), an = new Float32Array(n);
    for (let i = 0; i < n; i++) { col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b; mr[i * 2] = metal; mr[i * 2 + 1] = rough; sg[i] = seg; an[i] = anim; }
    const uv = g.attributes.uv ? g.attributes.uv.array : new Float32Array(n * 2);
    const out = new THREE.BufferGeometry();
    out.setAttribute('position', g.attributes.position);
    out.setAttribute('normal', g.attributes.normal);
    out.setAttribute('aUv', new THREE.BufferAttribute(new Float32Array(uv), 2));
    out.setAttribute('color', new THREE.BufferAttribute(col, 3));
    out.setAttribute('aMR', new THREE.BufferAttribute(mr, 2));
    out.setAttribute('aSeg', new THREE.BufferAttribute(sg, 1));
    out.setAttribute('aAnim', new THREE.BufferAttribute(an, 1));
    g.dispose();
    this.parts.push(out);
    this.tris += n / 3;
    return out;
  }
  box(cx, cy, cz, sx, sy, sz, o, rot = null) {
    const m = new THREE.Matrix4();
    if (rot) m.makeRotationFromEuler(rot);
    m.setPosition(cx, cy, cz);
    return this.add(new THREE.BoxGeometry(sx, sy, sz), m, o);
  }
  // cylinder between two points
  tube(a, b, r0, r1, n, o, caps = true) {
    const d = new THREE.Vector3().subVectors(b, a), len = d.length();
    const g = new THREE.CylinderGeometry(r1, r0, len, n, 1, !caps);
    const q = new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), d.normalize());
    const m = new THREE.Matrix4().compose(new THREE.Vector3().addVectors(a, b).multiplyScalar(0.5), q, new THREE.Vector3(1, 1, 1));
    return this.add(g, m, o);
  }
  // a (z, y) profile extruded along x from x0 to x1, with fan caps
  extrude(profile, x0, x1, o) {
    const pos = [], uv = [];
    const P = profile;
    for (let i = 0; i < P.length - 1; i++) {
      const [z0, y0] = P[i], [z1, y1] = P[i + 1];
      pos.push(x0, y0, z0, x1, y0, z0, x1, y1, z1, x0, y0, z0, x1, y1, z1, x0, y1, z1);
      uv.push(0, 0, 1, 0, 1, 1, 0, 0, 1, 1, 0, 1);
    }
    const cz = P.reduce((s, p) => s + p[0], 0) / P.length, cy = P.reduce((s, p) => s + p[1], 0) / P.length;
    for (let i = 0; i < P.length - 1; i++) {
      const [z0, y0] = P[i], [z1, y1] = P[i + 1];
      pos.push(x0, cy, cz, x0, y1, z1, x0, y0, z0); uv.push(0, 0, 0, 0, 0, 0);
      pos.push(x1, cy, cz, x1, y0, z0, x1, y1, z1); uv.push(0, 0, 0, 0, 0, 0);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    g.computeVertexNormals();
    return this.add(g, new THREE.Matrix4(), o);
  }
  build() {
    const g = mergeGeometries(this.parts);
    for (const p of this.parts) p.dispose();
    this.parts = [];
    return g;
  }
}

// additive layer: cover shell, halos (camera-facing quads), ground spill
class Glow {
  constructor() { this.pos = []; this.nrm = []; this.cor = []; this.dir = []; this.seg = []; this.kind = []; this.tris = 0; }
  v(p, n, c, d, seg, kind) { this.pos.push(p[0], p[1], p[2]); this.nrm.push(n[0], n[1], n[2]); this.cor.push(c[0], c[1]); this.dir.push(d[0], d[1], d[2]); this.seg.push(seg); this.kind.push(kind); }
  halo(p, size, seg, dir = [0, 0, 0]) {
    for (const [cx, cy] of [[-1, -1], [1, -1], [1, 1], [-1, -1], [1, 1], [-1, 1]]) this.v([p.x, p.y, p.z], [0, 0, 1], [cx * size, cy * size], dir, seg, 1);
    this.tris += 2;
  }
  spill(y, w, l) {
    for (const [cx, cz] of [[-1, -1], [1, 1], [1, -1], [-1, -1], [-1, 1], [1, 1]]) this.v([cx * w, y, cz * l], [0, 1, 0], [cx, cz], [0, 0, 0], -3, 2);
    this.tris += 2;
  }
  // clear dome over the modules: (z, y) profile extruded along x
  cover(profile, x0, x1) {
    const P = profile;
    for (let i = 0; i < P.length - 1; i++) {
      const [z0, y0] = P[i], [z1, y1] = P[i + 1];
      const nz = y1 - y0, ny = -(z1 - z0), l = Math.hypot(nz, ny) || 1;
      const n = [0, ny / l, nz / l];
      const q = [[x0, y0, z0], [x1, y0, z0], [x1, y1, z1], [x0, y0, z0], [x1, y1, z1], [x0, y1, z1]];
      for (const p of q) this.v(p, n, [0, 0], [0, 0, 0], -2, 0);
      this.tris += 2;
    }
    const cz = P.reduce((s, p) => s + p[0], 0) / P.length, cy = P.reduce((s, p) => s + p[1], 0) / P.length;
    for (const [x, sx] of [[x0, -1], [x1, 1]]) for (let i = 0; i < P.length - 1; i++) {
      const [z0, y0] = P[i], [z1, y1] = P[i + 1];
      for (const p of [[x, cy, cz], [x, y0, z0], [x, y1, z1]]) this.v(p, [sx, 0, 0], [0, 0], [0, 0, 0], -2, 0);
      this.tris += 1;
    }
  }
  build() {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.pos, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(this.nrm, 3));
    g.setAttribute('aCorner', new THREE.Float32BufferAttribute(this.cor, 2));
    g.setAttribute('aDir', new THREE.Float32BufferAttribute(this.dir, 3));
    g.setAttribute('aSeg', new THREE.Float32BufferAttribute(this.seg, 1));
    g.setAttribute('aKind', new THREE.Float32BufferAttribute(this.kind, 1));
    return g;
  }
}

// ------------------------------------------------------------ materials
function kitMaterial(U) {
  // vertex colours are applied by hand: LED modules replace the colour instead of tinting it
  const m = new THREE.MeshStandardMaterial({ roughness: 0.5, metalness: 0.3, envMapIntensity: 0.9 });
  const aSeg = attribute('aSeg', 'float'), aMR = attribute('aMR', 'vec2'), aUv = attribute('aUv', 'vec2');
  const isLed = aSeg.greaterThan(-0.5);
  // LED module: chrome reflector cups around a row of LED dies
  const cell = fract(aUv.mul(vec2(3, 1))).sub(0.5).mul(vec2(1, 2));
  const d = length(cell);
  const kLed = tsmooth(0.34, 0.22, d);
  const kRef = tsmooth(0.55, 0.3, d).mul(float(1).sub(kLed));
  slots(m, {
    position: () => {
      const p = positionGeometry, an = attribute('aAnim', 'float');
      const c = cos(U.uSpotYaw), sn = sin(U.uSpotYaw);
      // spotlight swivel about its stalk
      const isSpot = an.greaterThan(0.5).and(an.lessThan(1.5));
      const dS = p.sub(U.uSpotPivot);
      const spot = U.uSpotPivot.add(vec3(c.mul(dS.x).add(sn.mul(dS.z)), dS.y, sn.negate().mul(dS.x).add(c.mul(dS.z))));
      // siren speaker cone pulses
      const spk = U.uSpkPivot.add(p.sub(U.uSpkPivot).mul(vec3(U.uSiren.mul(0.06).add(1), U.uSiren.mul(0.06).add(1), U.uSiren.mul(0.35).add(1))));
      // whip antennas sway with speed (aAnim = 3 + base height)
      const h = tmax(0, p.y.sub(an).add(3));
      const w = h.mul(h).mul(U.uSway).mul(sin(U.uTime.mul(7).add(p.x.mul(9))).mul(0.4).add(0.6));
      const ant = p.add(vec3(sin(U.uTime.mul(3.1)).mul(w).mul(0.25), 0, w.negate()));
      const n = normalGeometry;
      normalLocal.assign(select(isSpot, vec3(c.mul(n.x).add(sn.mul(n.z)), n.y, sn.negate().mul(n.x).add(c.mul(n.z))), n));
      return select(isSpot, spot, select(an.greaterThan(1.5).and(an.lessThan(2.5)), spk, select(an.greaterThan(2.5), ant, p)));
    },
    color: () => vec4(select(isLed, tmix(vec3(0.75), nColor(aSeg).mul(0.22).add(0.03), kLed), materialColor.rgb.mul(attribute('color', 'vec3'))), materialColor.a),
    metalness: () => select(isLed, tmix(1, 0, kLed), aMR.x),
    roughness: () => select(isLed, tmix(0.16, 0.3, kLed), aMR.y),
    emissive: () => materialEmissive.add(select(isLed,
      nColor(aSeg).mul(nLevel(U, aSeg)).mul(kLed.mul(select(aSeg.greaterThan(19.5), float(5), float(8))).add(kRef.mul(2.2)).add(0.25)), vec3(0))),
  });
  return m;
}

// light bar cover (kind 0), halos (kind 1, camera-facing quads) and the coloured road spill (kind 2)
function glowMaterial(U) {
  const m = new NodeMaterial();
  m.name = 'policeGlow';
  m.transparent = true; m.depthWrite = false; m.side = THREE.DoubleSide;
  m.blending = THREE.CustomBlending; m.blendSrc = THREE.OneFactor; m.blendDst = THREE.OneFactor;
  m.blendSrcAlpha = THREE.ZeroFactor; m.blendDstAlpha = THREE.OneFactor;
  const aCorner = attribute('aCorner', 'vec2'), aDir = attribute('aDir', 'vec3'), aSeg = attribute('aSeg', 'float'), aKind = attribute('aKind', 'float');
  const vFace = varyingProperty('float', 'vPolFace'), vLv = varyingProperty('float', 'vPolLv');
  const vRed = varyingProperty('float', 'vPolRed'), vBlue = varyingProperty('float', 'vPolBlue');
  m.vertexNode = Fn(() => {
    const mv = modelViewMatrix.mul(vec4(positionGeometry, 1)).toVar();
    const vV = normalize(mv.xyz.negate());
    const halo = aKind.greaterThan(0.5).and(aKind.lessThan(1.5));
    const lv = nLevel(U, aSeg);
    vLv.assign(select(halo, lv, float(0)));
    const face = select(dot(aDir, aDir).greaterThan(0), tsmooth(-0.15, 0.55, dot(normalize(transformNormalToView(aDir)), vV)), float(1));
    vFace.assign(select(halo, face, float(1)));
    const dist = length(mv.xyz);
    const off = vec3(aCorner.mul(dist.mul(0.012).add(1)).mul(lv.mul(0.45).add(0.55)), 0).add(vV.mul(0.25));
    mv.xyz.addAssign(select(halo, off, vec3(0)));
    let red = float(0), blue = float(0);
    for (let i = 0; i < 5; i++) { blue = blue.add(nLevel(U, i)); red = red.add(nLevel(U, i + 5)); }
    const spill = aKind.greaterThan(1.5);
    vRed.assign(select(spill, red.mul(0.2), float(0))); vBlue.assign(select(spill, blue.mul(0.2), float(0)));
    return cameraProjectionMatrix.mul(mv);
  })();
  m.fragmentNode = Fn(() => {
    const vP = positionGeometry, vC = aCorner;
    const night = U.uNight.mul(0.65).add(0.35);
    // polycarbonate cover: faint fresnel sheen plus light scattered inside from the lit module below
    const f = pow(float(1).sub(abs(dot(normalView, positionViewDirection))), 3);
    const i = tclamp(floor(vP.x.sub(U.uBarX0).div(U.uBarX1.sub(U.uBarX0)).mul(10)), 0, 9);
    const col0 = vec3(0.05).mul(f).add(nColor(i).mul(nLevel(U, i)).mul(f.mul(0.8).add(0.35)));
    // halo
    const c = vC.div(tmax(1e-3, select(length(vC).greaterThan(0), tmax(abs(vC.x), abs(vC.y)), float(1))));
    const r2 = dot(c, c).mul(0.5);
    const a = exp(r2.mul(-10)).mul(0.45).add(exp(r2.mul(-40)).mul(1.2));
    const col1 = tmix(nColor(aSeg), vec3(1), exp(r2.mul(-50)).mul(0.6)).mul(a).mul(vLv).mul(vFace).mul(night).mul(select(aSeg.greaterThan(19.5), float(0.6), float(1)));
    // coloured light thrown onto the road
    const xr = vP.x.sub(U.uSpillX), xb = vP.x.add(U.uSpillX), zz = vP.z.mul(vP.z).mul(0.13);
    const r = exp(xr.mul(xr).mul(0.4).add(zz).negate()), b = exp(xb.mul(xb).mul(0.4).add(zz).negate());
    const edge = tsmooth(1, 0.55, length(vC));
    const col2 = vec3(1, 0.06, 0.03).mul(r).mul(vRed).add(vec3(0.08, 0.25, 1).mul(b).mul(vBlue)).mul(0.45).mul(U.uNight).mul(edge);
    return vec4(select(aKind.lessThan(0.5), col0, select(aKind.lessThan(1.5), col1, col2)), 0);
  })();
  return fxOut(m);
}

// ------------------------------------------------------------ livery (box-projected onto the paint)
function liveryTexture(G, unit) {
  const c = document.createElement('canvas'); c.width = 1024; c.height = 512;
  const x = c.getContext('2d');
  const H = 192;
  const X = (z) => ((G.zMax - z) / (G.zMax - G.zMin)) * 1024;
  const Y = (y) => ((G.yMax - y) / (G.yMax - G.yMin)) * H;
  for (const side of [0, 1]) {
    x.save();
    x.translate(0, side * H);
    x.beginPath(); x.rect(0, 0, 1024, H); x.clip();
    const XX = (z) => (side ? 1024 - X(z) : X(z));
    // white door panel with a swept front edge
    const y0 = Y(G.panelTop), y1 = Y(G.panelBot);
    const fA = XX(G.panelFront), fB = XX(G.panelFront - 0.22), rA = XX(G.panelRear + 0.18), rB = XX(G.panelRear);
    x.fillStyle = 'rgba(236,238,240,1)';
    x.beginPath(); x.moveTo(fA, y0); x.lineTo(rA, y0); x.lineTo(rB, y1); x.lineTo(fB, y1); x.closePath(); x.fill();
    // thin blue pinstripe along the panel's swept edges
    x.strokeStyle = 'rgba(20,60,190,1)'; x.lineWidth = 5;
    x.beginPath(); x.moveTo(fA + (side ? -8 : 8), y0); x.lineTo(fB + (side ? -8 : 8), y1); x.stroke();
    x.beginPath(); x.moveTo(rA + (side ? 8 : -8), y0); x.lineTo(rB + (side ? 8 : -8), y1); x.stroke();
    // lettering, readable on both flanks
    const cx = (XX(G.panelFront - 0.1) + XX(G.panelRear + 0.1)) / 2, cy = (y0 + y1) / 2;
    const span = Math.abs(XX(G.panelFront - 0.25) - XX(G.panelRear + 0.25));
    x.fillStyle = '#0f1218'; x.textAlign = 'center'; x.textBaseline = 'middle';
    const fs = Math.min((y1 - y0) * 0.56, 64);
    x.font = `900 ${fs}px "Arial Black", Arial, sans-serif`;
    const w = x.measureText('PURSUIT').width;
    x.save(); x.translate(cx, cy - fs * 0.12); x.scale(Math.min(1, (span * 0.92) / w), 1); x.fillText('PURSUIT', 0, 0); x.restore();
    x.font = `700 ${fs * 0.26}px Arial, sans-serif`;
    x.fillStyle = '#1a3fb8';
    x.fillText('CITY TRAFFIC DIVISION', cx, cy + fs * 0.5);
    // invented emblem on the front wing: a hexagon with a chevron
    const ex = XX(G.emblemZ), ey = Y(G.emblemY), er = Math.min(26, H * 0.12);
    x.fillStyle = '#e9ecef'; x.beginPath();
    for (let k = 0; k < 6; k++) { const a = (k / 6) * Math.PI * 2 + Math.PI / 6; x.lineTo(ex + Math.cos(a) * er, ey + Math.sin(a) * er); }
    x.closePath(); x.fill();
    x.fillStyle = '#163ea8'; x.beginPath();
    for (let k = 0; k < 6; k++) { const a = (k / 6) * Math.PI * 2 + Math.PI / 6; x.lineTo(ex + Math.cos(a) * er * 0.8, ey + Math.sin(a) * er * 0.8); }
    x.closePath(); x.fill();
    x.strokeStyle = '#e9ecef'; x.lineWidth = 4; x.beginPath(); x.moveTo(ex - er * 0.4, ey - er * 0.05); x.lineTo(ex, ey + er * 0.3); x.lineTo(ex + er * 0.4, ey - er * 0.05); x.stroke();
    // unit number on the rear quarter
    x.fillStyle = '#e9ecef'; x.font = `800 ${H * 0.1}px Arial, sans-serif`;
    x.fillText('UNIT ' + String(unit).padStart(2, '0'), XX(G.unitZ), Y(G.unitY));
    x.restore();
  }
  // roof number, read from above (front of the car at the top)
  x.save();
  x.translate(128, 448); x.scale(1, 80 / 142);
  x.fillStyle = '#e9ecef'; x.fillRect(-110, -95, 220, 190);
  x.fillStyle = '#0f1218'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.font = '900 150px "Arial Black", Arial, sans-serif';
  x.fillText(String(unit).padStart(2, '0'), 0, 8);
  x.restore();
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  return t;
}

function applyLivery(model, G, unit) {
  const tex = liveryTexture(G, unit);
  const U = {
    uLivery: texture(tex), // .value: the livery texture
    ...Uni({
      uLivOn: 1, uRetro: 0,
      uLivBox: new THREE.Vector4(G.zMin, G.zMax, G.yMin, G.yMax),
      uLivRoof: new THREE.Vector4(G.roofZ, G.roofY, 0, 0),
      uBand: new THREE.Vector2(G.bandBot, G.bandTop),
    }),
  };
  const mat = model.paint;
  // composed over the paint's own nodes (flakes, grime, identity regions)
  const prev = { color: mat.colorNode, roughness: mat.roughnessNode, metalness: mat.metalnessNode, emissive: mat.emissiveNode };
  const ln = normalize(normalGeometry), lp = positionGeometry;
  const fz = tclamp(U.uLivBox.y.sub(lp.z).div(U.uLivBox.y.sub(U.uLivBox.x)), 0, 1);
  const fy = tclamp(lp.y.sub(U.uLivBox.z).div(U.uLivBox.w.sub(U.uLivBox.z)), 0, 1);
  const sideW = tsmooth(0.3, 0.5, abs(ln.x));
  const uvS = select(ln.x.greaterThan(0), vec2(fz, fy.mul(0.375).add(0.625)), vec2(float(1).sub(fz), fy.mul(0.375).add(0.25)));
  const Ls = U.uLivery.sample(uvS).mul(sideW);
  const topW = tsmooth(0.6, 0.85, ln.y);
  const ruv = vec2(float(0.9).sub(lp.x).div(1.8).mul(0.25), float(0.25).sub(U.uLivRoof.x.add(0.8).sub(lp.z).div(1.6).mul(0.25)));
  const onRoof = topW.greaterThan(0).and(lp.y.greaterThan(U.uLivRoof.y)).and(ruv.x.greaterThan(0)).and(ruv.x.lessThan(0.25)).and(ruv.y.greaterThan(0)).and(ruv.y.lessThan(0.25));
  const R = U.uLivery.sample(ruv);
  const Lr = select(onRoof, tmix(Ls, vec4(R.rgb, 1), R.a.mul(topW)), Ls);
  const band = sideW.mul(tstep(U.uBand.x, lp.y)).mul(tstep(lp.y, U.uBand.y));
  const chk = mod(floor(lp.z.div(0.06)).add(floor(lp.y.sub(U.uBand.x).div(0.03))), 2);
  const bandCol = tmix(vec3(0.92), vec3(0.04, 0.16, 0.62), chk);
  const Lrgb = tmix(Lr.rgb, bandCol, band), La = tmax(Lr.a, band).mul(U.uLivOn);
  slots(mat, {
    color: () => { const base = prev.color ?? materialColor; return vec4(tmix(base.rgb, Lrgb, La), base.a); },
    metalness: () => tmix(prev.metalness ?? materialMetalness, 0.05, La),
    roughness: () => tmix(prev.roughness ?? materialRoughness, 0.38, La),
    // retro-reflective band lights up toward the camera at night
    emissive: () => (prev.emissive ?? materialEmissive).add(bandCol.mul(band).mul(U.uLivOn).mul(U.uRetro).mul(pow(tmax(dot(normalView, positionViewDirection), 0), 6))),
  });
  return { tex, U };
}

// ------------------------------------------------------------ fitting the kit to a body
function caster(model) {
  const target = model.lod0 || model.body;
  model.root.updateMatrixWorld(true);
  const ray = new THREE.Raycaster();
  const inv = new THREE.Matrix4().copy(model.body.matrixWorld).invert();
  const toW = (p) => p.clone().applyMatrix4(model.body.matrixWorld);
  return (o, d) => {
    ray.set(toW(o), d.clone().transformDirection(model.body.matrixWorld));
    const hit = ray.intersectObject(target, true).find((h) => h.object.isMesh && !h.object.userData.noShadow && !h.object.userData.isProxy && h.object.material?.blending !== THREE.AdditiveBlending);
    return hit ? hit.point.clone().applyMatrix4(inv) : null;
  };
}

// light bar + (optionally) the pursuit equipment and livery on one car model
export function buildLightBar(model, opts = {}) {
  const body = model.body;
  const box = new THREE.Box3().setFromObject(model.lod0 || body);
  model.root.updateMatrixWorld(true);
  box.applyMatrix4(new THREE.Matrix4().copy(body.matrixWorld).invert());
  const len = box.max.z - box.min.z, cz = (box.min.z + box.max.z) / 2, halfW = (box.max.x - box.min.x) / 2;
  const cast = caster(model);
  const DOWN = new THREE.Vector3(0, -1, 0);
  let best = null;
  for (let k = 0; k <= 6; k++) {
    const z = cz + len * (-0.16 + 0.035 * k);
    const h = cast(new THREE.Vector3(0, box.max.y + 2, z), DOWN);
    if (h && (!best || h.y > best.y + 0.01)) best = h;
  }
  const top = best || new THREE.Vector3(0, box.max.y, cz);
  const B = model.B || model.spec?.body || {};
  const rh = B.rideHeight ?? box.min.y + 0.12;

  const U = Uni({
    uTime: 0, uPat: opts.pattern ?? 0, uOn: 1, uManual: 0, uR: 0, uB: 0,
    uTake: 0, uAlley: 0, uSpot: 0, uWig: 0, uNight: 1,
    uSpotYaw: 0, uSiren: 0, uSway: 0,
    uSpotPivot: new THREE.Vector3(), uSpkPivot: new THREE.Vector3(),
    uBarX0: 0, uBarX1: 1, uSpillX: 1.6,
  });
  const kit = new Kit(), glow = new Glow();
  const BLACK = { color: 0x16181c, metal: 0.2, rough: 0.55 };

  // ---- light bar: moulded base on four feet, ten LED modules, end alley lights, take-downs
  const bw = Math.min(1.24, Math.max(0.92, halfW * 2 * 0.62)), hx = bw / 2, bd = 0.3;
  const y0 = top.y, zc = top.z;
  const footY = y0 + 0.025;
  for (const sx of [-1, 1]) for (const sz of [-1, 1]) kit.box(sx * (hx - 0.06), footY, zc + sz * 0.09, 0.07, 0.05, 0.06, BLACK);
  const by = y0 + 0.05;
  const base = [[-bd / 2, by], [-bd / 2 - 0.012, by + 0.012], [-bd / 2 - 0.012, by + 0.03], [-bd / 2 + 0.01, by + 0.036], [bd / 2 - 0.01, by + 0.036], [bd / 2 + 0.012, by + 0.03], [bd / 2 + 0.012, by + 0.012], [bd / 2, by]];
  kit.extrude(base.map(([z, y]) => [zc + z, y]), -hx - 0.03, hx + 0.03, { color: 0x1b1d22, metal: 0.25, rough: 0.45 });
  const mw = (bw - 0.08) / 10, my = by + 0.036 + 0.028;
  for (let i = 0; i < 10; i++) {
    const x = -hx + 0.04 + mw * (i + 0.5);
    kit.box(x, my, zc, mw - 0.008, 0.05, bd - 0.05, { seg: i });
  }
  kit.box(0, my + 0.03, zc, bw - 0.06, 0.01, 0.06, { color: 0x202227, metal: 0.4, rough: 0.4 }); // spine
  // alley lights on the ends (white), take-downs facing forward in the middle
  for (const sx of [-1, 1]) kit.box(sx * (hx + 0.005), my, zc, 0.02, 0.04, 0.12, { seg: sx > 0 ? SEG.alleyR : SEG.alleyL });
  for (const sx of [-1, 1]) kit.box(sx * 0.07, my - 0.004, zc + bd / 2 - 0.02, 0.1, 0.03, 0.012, { seg: SEG.take });
  U.uBarX0.value = -hx + 0.04; U.uBarX1.value = hx - 0.04;
  const coverP = [];
  for (let k = 0; k <= 8; k++) { const a = (k / 8) * Math.PI; coverP.push([zc - Math.cos(a) * (bd / 2 + 0.004), by + 0.036 + Math.sin(a) * 0.072]); }
  glow.cover(coverP, -hx - 0.02, hx + 0.02);
  for (let i = 0; i < 10; i++) glow.halo(new THREE.Vector3(-hx + 0.04 + mw * (i + 0.5), my, zc), 0.26, i);
  for (const sx of [-1, 1]) glow.halo(new THREE.Vector3(sx * (hx + 0.02), my, zc), 0.4, sx > 0 ? SEG.alleyR : SEG.alleyL, [sx, 0, 0]);
  glow.halo(new THREE.Vector3(0, my, zc + bd / 2), 0.5, SEG.take, [0, 0, 1]);
  const barTris = kit.tris + glow.tris;

  let equipTris = 0, livery = null;
  if (opts.kit) {
    const t0 = kit.tris + glow.tris;
    const FWD = new THREE.Vector3(0, 0, -1), BACK = new THREE.Vector3(0, 0, 1);
    // ---- push bar on the front bumper, with the siren speaker and two strobes
    let zf = -Infinity;
    for (const x of [-0.3, 0.3]) for (const y of [rh + 0.18, rh + 0.36]) { const h = cast(new THREE.Vector3(x, y, box.max.z + 2), FWD); if (h) zf = Math.max(zf, h.z); }
    if (!isFinite(zf)) zf = box.max.z;
    const pz = zf + 0.09, pyB = rh + 0.02, pyT = Math.max(rh + 0.52, Math.min((B.noseHeight ?? 0.6) + 0.1, rh + 0.7)), ux = 0.34;
    const STEEL = { color: 0x101114, metal: 0.5, rough: 0.5 }, RUBBER = { color: 0x0b0b0c, metal: 0, rough: 0.9 };
    for (const sx of [-1, 1]) {
      kit.box(sx * ux, (pyB + pyT) / 2, pz, 0.055, pyT - pyB, 0.06, STEEL);
      kit.box(sx * ux, (pyB + pyT) / 2 + 0.02, pz + 0.04, 0.07, (pyT - pyB) * 0.75, 0.025, RUBBER);
      kit.box(sx * ux, rh + 0.16, (pz + zf - 0.2) / 2, 0.04, 0.04, pz - zf + 0.22, STEEL); // bracket under the bumper
      kit.box(sx * ux, pyT + 0.018, pz + 0.01, 0.05, 0.03, 0.03, { seg: sx > 0 ? 8 : 1 }); // strobe heads
      glow.halo(new THREE.Vector3(sx * ux, pyT + 0.02, pz + 0.03), 0.28, sx > 0 ? 8 : 1, [0, 0, 1]);
    }
    for (const y of [rh + 0.16, pyT - 0.05]) kit.tube(new THREE.Vector3(-ux - 0.03, y, pz), new THREE.Vector3(ux + 0.03, y, pz), 0.024, 0.024, 8, STEEL);
    // siren speaker: housing plus a pulsing cone face
    const sy = rh + 0.28;
    kit.box(0, sy, pz - 0.01, 0.24, 0.15, 0.08, { color: 0x15161a, metal: 0.3, rough: 0.55 });
    kit.box(0, sy, pz + 0.035, 0.2, 0.12, 0.012, { color: 0x2a2c31, metal: 0.6, rough: 0.35, anim: 2 });
    U.uSpkPivot.value.set(0, sy, pz + 0.03);
    // ---- grille strobes
    const gy = rh + Math.max(0.2, ((B.noseHeight ?? 0.62) - rh) * 0.72);
    for (const sx of [-1, 1]) {
      const h = cast(new THREE.Vector3(sx * 0.22, gy, box.max.z + 2), FWD);
      if (!h) continue;
      kit.box(h.x, h.y, h.z + 0.004, 0.09, 0.025, 0.016, { seg: sx > 0 ? 7 : 2 });
      glow.halo(new THREE.Vector3(h.x, h.y, h.z + 0.02), 0.3, sx > 0 ? 7 : 2, [0, 0, 1]);
    }
    // ---- mirror strobes (same mounting point as the car's mirrors)
    let mirror = null;
    if (typeof model.sidePoint === 'function' && typeof model.zOf === 'function' && B.uWB !== undefined) {
      const z = model.zOf(B.uWB) - 0.16;
      mirror = (sd) => model.sidePoint(z, 0.97, sd).add(new THREE.Vector3(sd * 0.13, 0.065, -0.01));
    } else mirror = (sd) => new THREE.Vector3(sd * halfW * 0.98, top.y - 0.35, top.z + 0.75);
    for (const sd of [-1, 1]) {
      const p = mirror(sd);
      kit.box(p.x + sd * 0.03, p.y - 0.005, p.z + 0.068, 0.06, 0.016, 0.01, { seg: sd > 0 ? 9 : 0 });
      glow.halo(new THREE.Vector3(p.x + sd * 0.03, p.y, p.z + 0.09), 0.28, sd > 0 ? 9 : 0, [0, 0, 1]);
    }
    // ---- rear-window strobe strip, just inside the glass
    for (const sx of [-1, 1]) {
      let hit = null;
      for (let z = top.z - 0.2; z > box.min.z + 0.3; z -= 0.04) {
        const h = cast(new THREE.Vector3(sx * 0.3, box.max.y + 1, z), DOWN);
        if (h && h.y < top.y - 0.07) { hit = h; break; }
      }
      if (!hit) continue;
      kit.box(hit.x, hit.y - 0.03, hit.z, 0.26, 0.022, 0.03, { seg: sx > 0 ? 6 : 3 });
      glow.halo(new THREE.Vector3(hit.x, hit.y - 0.01, hit.z - 0.03), 0.32, sx > 0 ? 6 : 3, [0, 0, -1]);
    }
    // ---- A-pillar spotlight (driver side, +X), swivels about its stalk
    const mp = mirror(1);
    const sp = new THREE.Vector3(mp.x - 0.06, mp.y + 0.16, mp.z - 0.1);
    U.uSpotPivot.value.copy(sp);
    const SPOT = { color: 0xb8bcc2, metal: 0.9, rough: 0.25, anim: 1 };
    kit.tube(new THREE.Vector3(sp.x, sp.y - 0.14, sp.z), new THREE.Vector3(sp.x, sp.y, sp.z), 0.012, 0.012, 6, { ...STEEL, anim: 1 });
    kit.tube(new THREE.Vector3(sp.x, sp.y + 0.05, sp.z - 0.06), new THREE.Vector3(sp.x, sp.y + 0.05, sp.z + 0.1), 0.05, 0.062, 10, SPOT);
    kit.tube(new THREE.Vector3(sp.x, sp.y + 0.05, sp.z + 0.1), new THREE.Vector3(sp.x, sp.y + 0.05, sp.z + 0.107), 0.056, 0.056, 10, { seg: SEG.spot, anim: 1 });
    kit.tube(new THREE.Vector3(sp.x, sp.y - 0.005, sp.z), new THREE.Vector3(sp.x, sp.y + 0.03, sp.z), 0.02, 0.02, 6, { ...STEEL, anim: 1 });
    // ---- antennas: one on the roof, one on the boot lid (sway with speed)
    const ant = (x, z, h) => {
      const b = cast(new THREE.Vector3(x, box.max.y + 1, z), DOWN);
      if (!b) return;
      kit.tube(new THREE.Vector3(b.x, b.y - 0.005, b.z), new THREE.Vector3(b.x, b.y + 0.025, b.z), 0.022, 0.016, 6, BLACK);
      kit.tube(new THREE.Vector3(b.x, b.y + 0.02, b.z), new THREE.Vector3(b.x, b.y + h, b.z), 0.0045, 0.0022, 4, { color: 0x0c0c0e, metal: 0.4, rough: 0.5, anim: 3 + b.y + 0.02 }, false);
    };
    ant(-0.32, top.z - 0.42, 0.55);
    ant(0.34, box.min.z + Math.min(0.32, len * 0.07), 0.38);
    // ---- prisoner cage behind the front seats (silhouette through the glass)
    const fr = typeof model._cabinFrame === 'function' ? model._cabinFrame() : null;
    const cageZ = fr ? fr.seatZ - 0.32 : top.z - 0.15;
    const cw = (fr ? fr.cabW : halfW * 1.4) * 0.46;
    const cy0 = rh + 0.3, cy1 = (cast(new THREE.Vector3(0, box.max.y + 1, cageZ), DOWN)?.y ?? top.y) - 0.08;
    const CAGE = { color: 0x2b2d31, metal: 0.6, rough: 0.5 };
    for (const sx of [-1, 1]) kit.box(sx * cw, (cy0 + cy1) / 2, cageZ, 0.025, cy1 - cy0, 0.025, CAGE);
    for (const y of [cy0, (cy0 + cy1) * 0.5, cy1]) kit.box(0, y, cageZ, cw * 2, 0.022, 0.022, CAGE);
    for (let k = 1; k < 8; k++) { const x = -cw + (2 * cw * k) / 8; kit.box(x, (cy0 * 0.5 + cy1 * 1.5) / 2, cageZ, 0.008, (cy1 - cy0) * 0.5, 0.008, CAGE); }
    // ---- headlight wig-wag glows (additive, only when switched on)
    for (const p of model.headPos || []) glow.halo(new THREE.Vector3(p.x, p.y, p.z + 0.04), 0.5, p.x > 0 ? SEG.wigR : SEG.wigL, [0, 0, 1]);
    // ---- coloured spill on the road
    glow.spill(0.035, 5.5, 5);
    U.uSpillX.value = halfW + 0.9;
    equipTris = kit.tris + glow.tris - t0;
    // ---- livery
    const fr2 = fr || { belt: rh + (top.y - rh) * 0.55 };
    const zF = model.zF ?? box.max.z - len * 0.2, zR = model.zR ?? box.min.z + len * 0.2, aR = model.archR ?? 0.36;
    livery = applyLivery(model, {
      zMin: box.min.z, zMax: box.max.z, yMin: rh, yMax: box.max.y,
      panelFront: zF - aR - 0.02, panelRear: zR + aR + 0.12, panelTop: fr2.belt - 0.11, panelBot: rh + 0.14,
      bandTop: fr2.belt - 0.03, bandBot: fr2.belt - 0.09,
      emblemZ: zF + aR * 0.2, emblemY: fr2.belt - 0.2, unitZ: zR - 0.05, unitY: fr2.belt - 0.2,
      roofZ: top.z - 0.75, roofY: top.y - 0.12,
    }, opts.unit ?? 1 + Math.floor(Math.random() * 98));
  }

  // ---- meshes
  const kitGeo = kit.build();
  const kitMat = kitMaterial(U);
  const solid = new THREE.Mesh(kitGeo, kitMat);
  const glowGeo = glow.build();
  const glowMat = glowMaterial(U);
  const glowMesh = new THREE.Mesh(glowGeo, glowMat);
  glowMesh.frustumCulled = false; glowMesh.renderOrder = 4; glowMesh.userData.noFrame = true;
  for (const m of [solid, glowMesh]) { m.castShadow = false; m.receiveShadow = m === solid; m.userData.noShadow = m !== solid; m.userData.noDent = true; m.userData.noCast = true; }
  const g = new THREE.Group();
  g.name = 'pursuit-kit';
  g.add(solid, glowMesh);
  body.add(g);
  if (model.mats) model.mats.push(kitMat, glowMat);

  const bar = {
    group: g, solid, glow: glowMesh, U, model, livery, top: top.clone(), halfW,
    tris: { bar: barTris, equipment: equipTris },
    spotPivot: U.uSpotPivot.value, spotYaw: 0,
    setPattern(p) { U.uPat.value = p; U.uManual.value = 0; },
    dispose() {
      body.remove(g);
      kitGeo.dispose(); glowGeo.dispose(); kitMat.dispose(); glowMat.dispose();
      livery?.tex.dispose();
    },
  };
  // the old API's handles, for code that still pokes at them
  bar.red = { get emissiveIntensity() { return U.uR.value * 9; } };
  bar.blue = { get emissiveIntensity() { return U.uB.value * 9; } };
  return bar;
}

// manual red / blue levels (the original API); switches the bar out of pattern mode
export function setLightBar(bar, r, b) {
  bar.U.uManual.value = 1;
  bar.U.uR.value = r; bar.U.uB.value = b;
}

// pattern mode: per-frame state for one unit
export function updateLightBar(bar, t, o = {}) {
  const U = bar.U;
  U.uManual.value = 0;
  U.uTime.value = t;
  if (o.pattern !== undefined) U.uPat.value = o.pattern;
  if (o.on !== undefined) U.uOn.value = o.on ? 1 : 0;
  if (o.night !== undefined) { U.uNight.value = o.night ? 1 : 0; if (bar.livery) bar.livery.U.uRetro.value = o.night ? 0.6 : 0; }
  if (o.takedown !== undefined) U.uTake.value = o.takedown ? 1 : 0;
  if (o.alley !== undefined) U.uAlley.value = o.alley ? 1 : 0;
  if (o.wigwag !== undefined) U.uWig.value = o.wigwag ? 1 : 0;
  if (o.spot !== undefined) U.uSpot.value = o.spot ? 1 : 0;
  if (o.spotYaw !== undefined) { U.uSpotYaw.value = o.spotYaw; bar.spotYaw = o.spotYaw; }
  if (o.siren !== undefined) U.uSiren.value = o.siren;
  if (o.sway !== undefined) U.uSway.value = o.sway;
  if (o.livery !== undefined && bar.livery) bar.livery.U.uLivOn.value = o.livery ? 1 : 0;
}

// ------------------------------------------------------------ shared lights for the nearest unit
// two coloured point lights (a wash on nearby surfaces) and the pillar spotlight with a volumetric
// cone. One set for the whole pursuit; it follows whichever unit is closest.
export function createPursuitFx(parent) {
  const group = new THREE.Group();
  const red = new THREE.PointLight(0xff2010, 0, 16, 2);
  const blue = new THREE.PointLight(0x2050ff, 0, 16, 2);
  const spot = new THREE.SpotLight(0xfff4e0, 0, 70, 0.2, 0.45, 1.4);
  spot.castShadow = false;
  const target = new THREE.Object3D();
  spot.target = target;
  const L = 22, R = Math.tan(0.2) * L;
  const cg = new THREE.ConeGeometry(R, L, 18, 1, true);
  cg.translate(0, -L / 2, 0); cg.rotateX(-Math.PI / 2); // apex at the origin, opening along +Z
  const coneMat = new NodeMaterial();
  coneMat.uniforms = Uni({ uI: 0, uL: L });
  const CU = coneMat.uniforms;
  coneMat.fragmentNode = Fn(() => {
    const t = tclamp(positionGeometry.z.div(CU.uL), 0, 1);
    const edge = pow(abs(dot(normalView, positionViewDirection)), 1.5);
    const a = CU.uI.mul(edge).mul(pow(float(1).sub(t), 1.6)).mul(tsmooth(0, 0.06, t)).mul(0.1);
    return vec4(vec3(1, 0.95, 0.85).mul(a), 0);
  })();
  coneMat.transparent = true; coneMat.depthWrite = false; coneMat.side = THREE.DoubleSide;
  coneMat.blending = THREE.CustomBlending; coneMat.blendSrc = THREE.OneFactor; coneMat.blendDst = THREE.OneFactor;
  coneMat.blendSrcAlpha = THREE.ZeroFactor; coneMat.blendDstAlpha = THREE.OneFactor;
  fxOut(coneMat);
  const cone = new THREE.Mesh(cg, coneMat);
  cone.frustumCulled = false; cone.renderOrder = 5; cone.visible = false;
  cone.userData.noShadow = true; cone.userData.noFrame = true;
  group.add(red, blue, spot, target, cone);
  parent.add(group);
  const v = new THREE.Vector3(), d = new THREE.Vector3();
  return {
    group, red, blue, spot, cone,
    // bar: the unit to follow (null hides everything); night 0..1; spotOn toggles the beam
    follow(bar, night = 1, spotOn = false) {
      if (!bar) { red.intensity = blue.intensity = spot.intensity = 0; cone.visible = false; return; }
      const M = bar.model.body.matrixWorld, top = bar.top;
      const lv = barLevels(bar);
      v.set(top.x + 0.45, top.y + 0.2, top.z).applyMatrix4(M); red.position.copy(v);
      v.set(top.x - 0.45, top.y + 0.2, top.z).applyMatrix4(M); blue.position.copy(v);
      red.intensity = lv.red * 9 * night; blue.intensity = lv.blue * 12 * night;
      const on = spotOn && bar.U.uSpot.value > 0.5;
      cone.visible = on && night > 0.5;
      spot.intensity = on ? 260 : 0;
      if (!on) return;
      const P = bar.spotPivot, yaw = bar.spotYaw;
      v.set(P.x, P.y + 0.05, P.z).add(d.set(Math.sin(yaw) * 0.11, 0, Math.cos(yaw) * 0.11)).applyMatrix4(M);
      spot.position.copy(v); cone.position.copy(v);
      d.set(P.x + Math.sin(yaw) * 12, P.y - 0.9, P.z + Math.cos(yaw) * 12).applyMatrix4(M);
      target.position.copy(d); target.updateMatrixWorld();
      cone.lookAt(d);
      coneMat.uniforms.uI.value = night;
    },
    dispose() { parent.remove(group); cg.dispose(); coneMat.dispose(); spot.dispose(); red.dispose(); blue.dispose(); },
  };
}
