// Geometry builders for per-car identity parts. Every function takes the
// IdentityCar `m` (shape functions + material helpers) and a feature config.
// Static parts go into m.body (merged per material by the platform); moving
// parts go into groups registered in m.animated.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { attribute, positionLocal, vec3, sin } from 'three/tsl';
import { slots, U } from '../../core/nodeMat.js';
import { lerp, mergeStatic } from '../CarModel.js';

const V = (x, y, z) => new THREE.Vector3(x, y, z);
const FWD = V(0, 0, 1), BACK = V(0, 0, -1), UP = V(0, 1, 0);
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// a pivot whose geometry stays in body coordinates (object space = body space,
// so the paint shader's position-based regions line up on moving parts)
export function pivot(m, p, parent = m.body) {
  const outer = new THREE.Group(); outer.position.copy(p);
  const inner = new THREE.Group(); inner.position.copy(p).negate();
  outer.add(inner); parent.add(outer);
  outer.rotation.order = 'YXZ';
  m.animated.push(outer);
  return { outer, inner };
}

// tube along points (kit cell)
export function tube(m, pts, r, cell, parent, segs) {
  const c = new THREE.CatmullRomCurve3(pts);
  return m.kitMesh(new THREE.TubeGeometry(c, segs || Math.max(4, pts.length * 3), r, 5, false), cell, 'solid', parent);
}

// ------------------------------------------------------------ front end
export function buildGrille(m, G) {
  const B = m.B, hwm = B.width / 2, muscle = B.noseP > 5;
  const x0 = G.x ?? (muscle ? 0.62 : 0.42), y0 = G.y0 ?? 0.1, y1 = G.y1 ?? (muscle ? 0.62 : 0.4);
  const fn = (a, b) => m.frontPoint(lerp(-x0, x0, a) * hwm, lerp(y0, y1, b));
  m.idPatch(fn, 16, 3, 'grille', FWD, 0.005);
  if (G.frame) { // outer frame in geometry
    const pts = [];
    for (const [a, b] of [[0, 0], [0.5, -0.02], [1, 0], [1.01, 0.5], [1, 1], [0.5, 1.02], [0, 1], [-0.01, 0.5], [0, 0]]) pts.push(fn(a, b).add(V(0, 0, 0.012)));
    tube(m, pts, G.frameR || 0.011, G.frame === 'gloss' ? 'gloss' : G.frame === 'dark' ? 'darkChrome' : 'chrome', m.body, 40);
  }
  if (G.lower) { // big lower opening
    const L = G.lower;
    m.idPatch((a, b) => m.frontPoint(lerp(-L.x, L.x, a) * hwm, lerp(L.y0, L.y1, b)), 14, 2, L.cell || 'lower', FWD, 0.005);
  }
  if (G.corners) for (const sd of [-1, 1]) {
    const C = G.corners;
    m.idPatch((a, b) => m.frontPoint(sd * lerp(C.x0, C.x1, a) * hwm, lerp(C.y0, C.y1 + a * (C.rise || 0), b)), 6, 2, C.cell || 'lower', FWD, 0.005);
  }
}

export function buildIntercooler(m, I) {
  const B = m.B, hwm = B.width / 2;
  const w = (I.x || 0.5) * hwm * 2, y = lerp(m.bottom(0.98), m.frontPoint(0, 0.3).y, 0.5) + (I.dy || 0), h = I.h || 0.16;
  const z = m.frontPoint(0, I.ny || 0.2).z - (I.inset || 0.09);
  const core = m.idMesh(new THREE.BoxGeometry(w, h, 0.07), 'fins', 'fit');
  core.position.set(0, y, z);
  if (I.pipes !== false) for (const sd of [-1, 1]) {
    const p0 = V(sd * w / 2, y, z - 0.02), p1 = V(sd * (w / 2 + 0.06), y + 0.02, z - 0.12), p2 = V(sd * (w / 2 + 0.04), y + 0.1, z - 0.32);
    tube(m, [p0, p1, p2], 0.032, 'metal', m.body, 8);
  }
  return { pos: V(0, y, z + 0.06), w, h };
}

export function buildFogs(m, F) {
  const B = m.B, hwm = B.width / 2;
  const out = [];
  for (const sd of [-1, 1]) {
    const p = m.frontPoint(sd * (F.x || 0.7) * hwm, F.ny || 0.2);
    const r = F.r || 0.045;
    const disc = m.idMesh(new THREE.CircleGeometry(r, 18), F.cell || 'fog', 'fit', m.body, F.zone ?? 7);
    disc.position.copy(p).add(V(0, 0, 0.012));
    const ring = m.kitMesh(new THREE.TorusGeometry(r, 0.006, 4, 18), 'chrome', 'solid');
    ring.position.copy(disc.position);
    out.push(disc.position.clone());
  }
  return out;
}

// pair of auxiliary lamps on a bar across the bumper (rally pod)
export function buildAuxPod(m, A) {
  const B = m.B, hwm = B.width / 2;
  const p = m.frontPoint(0, A.ny || 0.35);
  const y = p.y, z = p.z + 0.05;
  const bar = m.kitMesh(new THREE.BoxGeometry(hwm * 1.0, 0.025, 0.03), 'blackPlastic');
  bar.position.set(0, y - 0.07, z - 0.02);
  const pos = [];
  for (const sd of [-1, 1]) {
    const x = sd * hwm * 0.27;
    const can = m.kitMesh(new THREE.CylinderGeometry(0.075, 0.07, 0.07, 16, 1, true), 'blackPlastic');
    can.rotation.x = Math.PI / 2; can.position.set(x, y, z);
    const lens = m.idMesh(new THREE.CircleGeometry(0.072, 16), 'aux', 'fit', m.body, 7);
    lens.position.set(x, y, z + 0.036);
    const back = m.kitMesh(new THREE.CircleGeometry(0.075, 12), 'blackPlastic', 'solid');
    back.rotation.y = Math.PI; back.position.set(x, y, z - 0.036);
    const stem = m.kitMesh(new THREE.BoxGeometry(0.02, 0.07, 0.02), 'blackPlastic');
    stem.position.set(x, y - 0.05, z - 0.01);
    pos.push(V(x, y, z + 0.04));
  }
  return pos;
}

export function buildTowStrap(m, T) {
  const B = m.B, hwm = B.width / 2;
  const p = m.frontPoint((T.x ?? 0.62) * hwm, T.ny || 0.24);
  if (T.hook) {
    const g = new THREE.TorusGeometry(0.035, 0.008, 5, 12, Math.PI * 1.4);
    const h = m.kitMesh(g, 'red'); h.position.copy(p).add(V(0, 0, 0.03)); h.rotation.set(Math.PI / 2, 0, 0.6);
    return;
  }
  const g = new THREE.BoxGeometry(0.035, 0.11, 0.008);
  g.translate(0, -0.03, 0);
  const s = m.kitMesh(g, 'red'); s.position.copy(p).add(V(0, 0, 0.01)); s.rotation.x = -0.3;
}

export function buildCanards(m, C) {
  const B = m.B, hwm = B.width / 2;
  for (const sd of [-1, 1]) for (let k = 0; k < (C.n || 2); k++) {
    const p = m.frontPoint(sd * 0.9 * hwm, 0.22 + k * 0.16);
    const s = new THREE.Shape(); s.moveTo(0, 0); s.lineTo(0.16, 0); s.lineTo(0.02, 0.05); s.lineTo(0, 0);
    const g = new THREE.ExtrudeGeometry(s, { depth: 0.006, bevelEnabled: false });
    g.rotateX(Math.PI / 2); g.rotateY(sd > 0 ? -Math.PI / 2 : -Math.PI / 2);
    const c = m.kitMesh(g, 'carbon', 'fit'); c.position.copy(p).add(V(sd * 0.04, 0, -0.06)); c.rotation.z = sd * -0.15; c.rotation.x = 0.12;
    if (sd < 0) c.scale.x = -1;
  }
}

export function splitterRods(m) {
  const B = m.B, hwm = B.width / 2;
  for (const sd of [-0.5, 0.5]) {
    const p = m.frontPoint(sd * hwm, 0.08);
    tube(m, [V(p.x, m.bottom(0.98) + 0.01, p.z + 0.04), V(p.x, p.y + 0.02, p.z - 0.02)], 0.004, 'metal', m.body, 3);
  }
}

export function skidPlate(m, S) {
  const B = m.B, hwm = B.width / 2;
  m.idPatch((a, b) => m.frontPoint(lerp(-0.5, 0.5, a) * hwm, lerp(0.0, 0.1, b)), 8, 1, 'brushed', V(0, -0.4, 1), 0.012);
  void S;
}

// ------------------------------------------------------------ lamps
// lamp function on the nose: rectangle (x0..x1, y0..y1) of the front face, with slant
export const frontRect = (m, sd, x0, x1, y0, y1, slant = 0, sweep = 0) => {
  const hwm = m.B.width / 2;
  return (a, b) => m.frontPoint(sd * (lerp(x0, x1, a) + b * slant) * hwm, lerp(y0, y1, b) - a * sweep);
};
export const rearRect = (m, sd, x0, x1, y0, y1, rise = 0) => {
  const hwm = m.B.width / 2;
  return (a, b) => m.rearPoint(sd * lerp(x0, x1, a) * hwm, lerp(y0, y1, b) + a * rise);
};
// tail lamp that wraps round the rear corner onto the side
export function wrapFn(m, sd, x0, y0, y1, wrapLen) {
  const hwm = m.B.width / 2;
  const corner = m.rearPoint(sd * 0.95 * hwm, (y0 + y1) / 2);
  return (a, b) => {
    const ny = lerp(y0, y1, b);
    if (a < 0.72) return m.rearPoint(sd * lerp(x0, 0.95, a / 0.72) * hwm, ny);
    const t = (a - 0.72) / 0.28;
    return m.sidePoint(corner.z + 0.02 + t * wrapLen, ny, sd);
  };
}

// ------------------------------------------------------------ body add-ons
// bolt-on arch extensions: an extruded band following each arch, textured plastic
export function buildFlares(m, F) {
  const B = m.B, geos = [];
  for (const zA of [m.zF, m.zR]) for (const sd of [-1, 1]) {
    const out = [], inn = [];
    const n = 16, w = F.width || 0.07, push = F.push || 0.035;
    for (let i = 0; i <= n; i++) {
      const th = 0.02 + (i / n) * (Math.PI - 0.04);
      const r = m.archR + 0.005;
      const z = zA + Math.cos(th) * r, y = B.wheelRadius + Math.sin(th) * r;
      const u = m.uOf(z), ny = m._nyAtY(u, y);
      const x = ny == null ? m.hw(u) : m.nxAt(ny) * m.hw(u);
      const dir = V(0, Math.sin(th), Math.cos(th));
      inn.push(V(sd * (x + push), y, z));
      out.push(V(sd * (x + push * 0.3), y + dir.y * w, z + dir.z * w));
    }
    const pos = [], uv = [], idx = [];
    for (let i = 0; i <= n; i++) {
      for (const [p, v] of [[inn[i], 0], [out[i], 1]]) { pos.push(p.x, p.y, p.z); uv.push(i / n, v); }
      // flat under-face so the flare reads as a thick part
      const q = inn[i].clone(); q.x -= sd * push * 0.9; pos.push(q.x, q.y, q.z); uv.push(i / n, 0);
    }
    for (let i = 0; i < n; i++) {
      const a = i * 3, b = a + 3;
      idx.push(a, b, b + 1, a, b + 1, a + 1, a + 2, b + 2, b, a + 2, b, a);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
    g.setIndex(idx);
    g.computeVertexNormals();
    // make sure faces point outward (+sd)
    const N = g.attributes.normal; let sx = 0; for (let i = 0; i < N.count; i++) sx += N.getX(i);
    if (sx * sd < 0) { const a = g.index.array; for (let i = 0; i < a.length; i += 3) { const t = a[i + 1]; a[i + 1] = a[i + 2]; a[i + 2] = t; } g.computeVertexNormals(); }
    geos.push(g);
  }
  for (const g of geos) m.idMesh(g, F.cell || 'plastic', 'fit');
}

// small mud flaps behind each wheel (their own material: vertex-shader flex)
export function buildMudFlaps(m, F) {
  const B = m.B;
  const h = F.h || 0.2, w = F.w || 0.2;
  const geos = [];
  for (const [zA, tw] of [[m.zF, B.tireWidthF], [m.zR, B.tireWidthR]]) for (const sd of [-1, 1]) {
    if (F.rearOnly && zA === m.zF) continue;
    const g = new THREE.PlaneGeometry(w, h, 1, 4);
    g.translate(0, -h / 2, 0);
    // flex weight: 0 at the top edge → 1 at the bottom
    const P = g.attributes.position, wt = new Float32Array(P.count);
    for (let i = 0; i < P.count; i++) wt[i] = -P.getY(i) / h;
    g.setAttribute('aFlex', new THREE.BufferAttribute(wt, 1));
    g.rotateY(Math.PI);
    const x = sd * (B.track / 2 + tw * 0.05), y = m.bottom(m.uOf(zA - m.archR)) + h + 0.02, z = zA - m.archR * 0.92;
    g.translate(x, Math.max(y, h + 0.05), z);
    geos.push(g);
  }
  const g = mergeGeometries(geos); geos.forEach((q) => q.dispose());
  m.setRectUVId(g, 'flap', 'fit');
  const mat = m.idMat.clone();
  mat.side = THREE.DoubleSide;
  m.flapU = U({ uBend: 0, uWob: 0, uT: 0 });
  const Q = m.flapU;
  // a clone keeps no node slots: share the lamp-zone emissive, add the flex
  mat.emissiveNode = m.idMat.emissiveNode;
  slots(mat, {
    position: () => {
      const p = positionLocal, f = attribute('aFlex', 'float').pow(2);
      return vec3(p.x, p.y.add(f.mul(Q.uBend).mul(0.03)),
        p.z.sub(f.mul(Q.uBend).mul(0.12)).add(f.mul(sin(Q.uT.mul(23).add(p.x.mul(7)))).mul(Q.uWob).mul(0.025)));
    },
  });
  m.mats.push(mat);
  const mesh = new THREE.Mesh(g, mat);
  mesh.userData.keep = true; mesh.userData.noShadow = true;
  m.body.add(mesh);
  m.flaps = mesh;
}

export function buildSkirts(m, S) {
  const B = m.B;
  for (const sd of [-1, 1]) {
    m.kitPatch((a, b) => {
      const p = m.sidePoint(lerp(m.zR + m.archR + 0.04, m.zF - m.archR - 0.04, a), lerp(0.0, S.ny || 0.2, b), sd);
      p.x += sd * (1 - b) * (S.out || 0.03); p.y -= (1 - b) * (S.drop || 0.03);
      return p;
    }, 14, 2, S.cell || 'blackPlastic', V(sd, -0.3, 0), 0.008);
  }
}

// chrome / dark trim: window surround, boot strip, side rubbing strip, drip rail
export function buildTrim(m, T) {
  const B = m.B;
  const cell = T.cell || 'chrome';
  if (T.surround) for (const sd of [-1, 1]) { // top edge of the side glass
    const pts = [];
    for (let u = B.uRB + 0.015; u <= B.uWB - 0.02; u += 0.02) {
      const top = m.roofY(u), hw = m.hw(u);
      const base = m.surf(u, B.cabinWidth, m.nyTop(B.cabinWidth)).y;
      const h = top - base, x = lerp(hw * B.cabinWidth, hw * B.roofWidth, 0.88) + 0.004;
      pts.push(V(sd * x, base + 0.88 * h, m.zOf(u)));
    }
    tube(m, pts, 0.0065, T.surround === 'shadow' ? 'darkChrome' : cell, m.body, 40);
  }
  if (T.side) for (const sd of [-1, 1]) {
    const pts = [];
    const z0 = m.zR + m.archR + 0.08, z1 = m.zF - m.archR - 0.08;
    for (let k = 0; k <= 10; k++) { const p = m.sidePoint(lerp(z0, z1, k / 10), T.sideNy || 0.5, sd); p.x += sd * 0.005; pts.push(p); }
    tube(m, pts, T.sideR || 0.01, T.sideCell || cell, m.body, 30);
  }
  if (T.boot) {
    const hwm = B.width / 2;
    m.kitPatch((a, b) => m.rearPoint(lerp(-0.62, 0.62, a) * hwm, lerp(T.bootNy || 0.62, (T.bootNy || 0.62) + 0.03, b)), 10, 1, cell, BACK, 0.007);
  }
}

// bonnet / fender / extractor vents as kit or atlas patches
export function topVent(m, x0, x1, z0, z1, cell = 'vent', off = 0.004) {
  const hwm = m.B.width / 2;
  return m.anyPatch((a, b) => m.topPoint(lerp(x0, x1, a) * hwm, lerp(z0, z1, b)), 5, 5, cell, UP, off);
}
export function sideVent(m, sd, z0, z1, ny0, ny1, cell = 'vent', lean = 0) {
  return m.anyPatch((a, b) => m.sidePoint(lerp(z0, z1, a) + b * lean, lerp(ny0, ny1, b), sd), 5, 4, cell, V(sd, 0, 0), 0.004);
}

// louvre blades in geometry (the rest in the normal map)
export function louvres(m, x0, x1, z0, z1, n, sd = 0) {
  const hwm = m.B.width / 2, geos = [];
  for (let k = 0; k < n; k++) {
    const z = lerp(z0, z1, (k + 0.5) / n);
    const xa = lerp(x0, x1, 0) * hwm, xb = lerp(x0, x1, 1) * hwm;
    const pa = m.topPoint(xa, z), pb = m.topPoint(xb, z);
    const len = Math.abs(xb - xa);
    const g = new THREE.BoxGeometry(len, 0.006, (z1 - z0) / n * 0.6);
    g.rotateX(-0.5);
    g.translate((xa + xb) / 2, (pa.y + pb.y) / 2 + 0.01, z);
    geos.push(g);
  }
  const g = mergeGeometries(geos); geos.forEach((q) => q.dispose());
  void sd;
  return m.kitMesh(g, 'gloss', 'solid');
}

// instanced roof vortex generators
export function vortexGens(m, V0) {
  const B = m.B, n = V0.n || 9;
  const s = new THREE.Shape(); s.moveTo(0, 0); s.lineTo(0.07, 0); s.lineTo(0.0, 0.03); s.lineTo(0, 0);
  const g = new THREE.ExtrudeGeometry(s, { depth: 0.004, bevelEnabled: false });
  g.rotateY(-Math.PI / 2);
  m.setRectUVKit(g, 'carbon');
  const mesh = new THREE.InstancedMesh(g, m.S.kit, n);
  const u = B.uRR + 0.012, y = m.roofY(u), z = m.zOf(u);
  const w = m.hw(u) * B.roofWidth * 0.8;
  const M = new THREE.Matrix4(), q = new THREE.Quaternion();
  for (let i = 0; i < n; i++) {
    const t = i / (n - 1), x = lerp(-w, w, t);
    q.setFromEuler(new THREE.Euler(0, (t - 0.5) * 0.5 + (i % 2 ? 0.25 : -0.25), 0));
    M.compose(V(x, y - 0.002, z + 0.02), q, V(1, 1, 1));
    mesh.setMatrixAt(i, M);
  }
  mesh.userData.noShadow = true;
  m.body.add(mesh);
  return mesh;
}

// ------------------------------------------------------------ aero
function airfoil(c, t, span, N = 14) {
  const pts = [];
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
  const g = new THREE.ExtrudeGeometry(shape, { depth: span, bevelEnabled: false, curveSegments: 2 });
  g.rotateY(Math.PI / 2);
  g.translate(-span / 2, 0, 0);
  return g;
}

// rear wing: { mount: 'swan' | 'upright', h, chord, span, flap: true, drs: true, active: true }
// returns { group (whole wing, rises), blade, flap (pivot), mounts }
export function buildWing(m, W) {
  const B = m.B;
  const c = W.chord || 0.34, span = B.width * (W.span || 0.9);
  const zW = m.zOf(W.u ?? 0.035) + c * 0.6;
  const deck = m.topPoint(0, zW).y;
  const h = deck + (W.h ?? B.wingHeight ?? 0.2);
  // hinge: the whole wing swings up on its mounts about the deck (one group, one draw)
  const rise = W.hinge ? pivot(m, V(0, deck, zW + c * 0.9)) : pivot(m, V(0, deck, zW)); // whole-wing lift (active wings)
  // angle of attack / airbrake pivot (only when something tilts the blade; else it merges into the body)
  const tilt = W.hinge ? rise : W.tilts === false ? { outer: null, inner: m.body } : pivot(m, V(0, h, zW + c * 0.25), rise.inner);
  const mountPar = W.hinge ? rise.inner : W.rises ? rise.inner : m.body;
  const blade = m.kitMesh(airfoil(c, 0.12, span), W.cell || 'carbon', 'fit', tilt.inner);
  blade.rotation.x = 0.1; blade.position.set(0, h, zW);
  let flap = null;
  if (W.flap || W.drs) {
    const fp = pivot(m, V(0, h + 0.012, zW - c * 0.82), tilt.inner);
    const fb = m.kitMesh(airfoil(c * 0.45, 0.1, span * 0.98), W.cell || 'carbon', 'fit', fp.inner);
    fb.rotation.x = 0.55; fb.position.set(0, h + 0.03, zW - c * 0.86);
    flap = fp.outer;
  }
  // endplates
  const ep = new THREE.Shape();
  ep.moveTo(-0.05 - c * 0.55, -0.09); ep.lineTo(c * 0.2, -0.06); ep.lineTo(c * 0.25, 0.12); ep.lineTo(-0.02 - c * 0.6, 0.12); ep.lineTo(-0.05 - c * 0.55, -0.09);
  for (const sd of [-1, 1]) {
    const g = new THREE.ExtrudeGeometry(ep, { depth: 0.01, bevelEnabled: false });
    g.rotateY(Math.PI / 2);
    const plate = m.kitMesh(g, W.cell || 'carbon', 'fit', tilt.inner);
    plate.position.set(sd * span / 2 + (sd > 0 ? 0 : -0.01), h, zW + c * 0.25);
    plate.scale.setScalar(W.bigPlates ? 1.4 : 1);
  }
  // mounts: swan neck (from the deck, over the top of the blade) or straight uprights
  for (const sd of [-1, 1]) {
    const x = sd * span * (W.mountX || 0.26);
    const base = m.topPoint(x, zW - c * 0.3);
    if (W.mount === 'swan') {
      const pts = [V(x, base.y - 0.01, base.z + 0.06), V(x, base.y + (h - base.y) * 0.6, zW - c * 0.4), V(x, h + 0.07, zW - c * 0.05), V(x, h + 0.02, zW + c * 0.28)];
      const g = new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 10, 0.014, 4, false);
      g.scale(1, 1, 1);
      m.kitMesh(g, 'gloss', 'solid', mountPar);
    } else {
      const upH = h - base.y + 0.02;
      const up = m.kitMesh(new THREE.BoxGeometry(0.018, upH, 0.12), W.mountCell || 'gloss', 'solid', mountPar);
      up.position.set(x, base.y + upH / 2 - 0.01, zW - c * 0.3); up.rotation.x = -0.12;
    }
  }
  if (W.hinge) { mergeStatic(rise.inner); return { rise: null, tilt: rise.outer, flap: null, h, zW, hinge: true }; }
  if (tilt.outer) { mergeStatic(rise.inner, [tilt.outer]); mergeStatic(tilt.inner, flap ? [flap] : []); }
  if (flap) mergeStatic(flap.children[0]);
  return { rise: rise.outer, tilt: tilt.outer, flap, h, zW };
}

// active / hidden spoiler blade flush in the boot lid on two struts
export function buildActiveSpoiler(m, S) {
  const B = m.B, hwm = B.width / 2;
  const z = m.zOf(S.u ?? 0.07), top = m.topPoint(0, z);
  const pv = pivot(m, V(0, top.y - 0.01, z));
  const span = hwm * 2 * (S.span || 0.72);
  const g = new RoundedBoxGeometry(span, 0.02, S.chord || 0.16, 1, 0.008);
  const blade = m.paintMesh(g, pv.inner); blade.position.set(0, top.y + 0.004, z - 0.02);
  for (const sd of [-1, 1]) {
    const st = m.kitMesh(new THREE.BoxGeometry(0.02, 0.12, 0.03), 'darkChrome', 'solid', pv.inner);
    st.position.set(sd * span * 0.3, top.y - 0.055, z - 0.02);
  }
  mergeStatic(pv.inner);
  return pv.outer;
}

// gurney / lip on top of a ducktail or boot edge
export function lipSpoiler(m, L) {
  const B = m.B;
  const z = m.zOf(L.u ?? 0.03), top = m.topPoint(0, z);
  const g = new THREE.BoxGeometry(B.width * (L.span || 0.78), L.h || 0.025, 0.014);
  const s = L.paint ? m.paintMesh(g) : m.kitMesh(g, L.cell || 'gloss');
  s.position.set(0, top.y + (L.dy ?? 0.06), z - (L.dz ?? 0.15));
  s.rotation.x = -0.25;
  return s;
}

// ------------------------------------------------------------ doors
// door skin + window + mirror on a pivot. kind: dihedral | butterfly | scissor | swan
export function buildDoors(m, kind) {
  const d = m.features.doors[0], B = m.B;
  m.doorPivots = {};
  for (const sd of [-1, 1]) {
    const hinge = m.sidePoint(d.zF + d.lean * 0.6, 0.78, sd);
    const pv = pivot(m, hinge);
    const fn = (a, b) => m.sidePoint(lerp(d.zR, d.zF + d.lean * b, a), lerp(0.16, 0.985, b), sd);
    // skin with body-space UVs (shut lines and the handle recess of the detail map)
    const skin = m.patch(fn, 14, 6, m.paint, V(sd, 0, 0), 0.0045, pv.inner);
    const P = skin.geometry.attributes.position, U = skin.geometry.attributes.uv;
    for (let j = 0; j <= 6; j++) for (let i = 0; i <= 14; i++) {
      const k = j * 15 + i, a = i / 14, b = j / 6;
      const s = m.sOfNy(lerp(0.16, 0.985, b)), u = m.uOf(lerp(d.zR, d.zF + d.lean * b, a));
      U.setXY(k, u, sd > 0 ? 0.5 * s : 1 - 0.5 * s);
    }
    void P;
    skin.userData.dentable = true;
    // inner door skin, body colour (seen when open; shares the skin's draw)
    m.patch((a, b) => fn(lerp(0.03, 0.97, a), lerp(0.05, 0.97, b)).add(V(-sd * 0.05, 0, 0)), 6, 3, m.paint, V(-sd, 0, 0), 0, pv.inner).userData.dentable = true;
    // aperture: dark opening behind the door (covered by the skin when shut)
    m.kitPatch((a, b) => fn(lerp(0.015, 0.985, a), lerp(0.02, 0.99, b)), 8, 4, 'interior', V(sd, 0, 0), 0.0018, m.body);
    m.doorPivots[sd] = pv;
  }
  m.doorKind = kind;
}

// split the door window out of the greenhouse glass and into the door pivots
export function splitDoorGlass(m, glassMesh) {
  const B = m.B, g = glassMesh.geometry;
  const P = g.attributes.position, idx = Array.from(g.index.array);
  const keep = [], side = { 1: [], '-1': [] };
  const uA = B.uB + 0.01, uB = B.uRF + 0.002;
  const n = new THREE.Vector3(), a = new THREE.Vector3(), b = new THREE.Vector3(), c = new THREE.Vector3();
  for (let i = 0; i < idx.length; i += 3) {
    a.fromBufferAttribute(P, idx[i]); b.fromBufferAttribute(P, idx[i + 1]); c.fromBufferAttribute(P, idx[i + 2]);
    const zc = (a.z + b.z + c.z) / 3, uc = m.uOf(zc);
    n.subVectors(b, a).cross(c.clone().sub(a)).normalize();
    if (uc > uA && uc < uB && Math.abs(n.x) > 0.45) side[Math.sign(a.x + b.x + c.x)].push(idx[i], idx[i + 1], idx[i + 2]);
    else keep.push(idx[i], idx[i + 1], idx[i + 2]);
  }
  g.setIndex(keep);
  for (const sd of [-1, 1]) {
    if (!side[sd].length) continue;
    const q = g.clone(); q.setIndex(side[sd]);
    const mesh = new THREE.Mesh(q, glassMesh.material);
    mesh.userData.noShadow = true;
    m.doorPivots[sd].inner.add(mesh);
  }
}

// ------------------------------------------------------------ engines
// supercharger blower through the bonnet: case, belt + pulleys, scoop + butterflies
export function buildBlower(m, Bl) {
  const B = m.B;
  const z = m.zOf(B.uWB) + (Bl.dz ?? 0.55), top = m.topPoint(0, z);
  const root = pivot(m, V(0, top.y - 0.15, z));
  const P = root.inner;
  const y0 = top.y - 0.04;
  // ribbed case
  const cs = m.idMesh(new RoundedBoxGeometry(0.34, 0.2, 0.52, 2, 0.04), 'blower', 'fit', P);
  cs.position.set(0, y0 + 0.1, z);
  // adapter plate + manifold
  const ad = m.kitMesh(new THREE.BoxGeometry(0.42, 0.04, 0.6), 'metal', 'solid', P); ad.position.set(0, y0 - 0.005, z);
  // scoop on top
  const sc = m.kitMesh(new RoundedBoxGeometry(0.3, 0.11, 0.3, 2, 0.03), 'chrome', 'solid', P); sc.position.set(0, y0 + 0.26, z + 0.05);
  const mouth = m.kitMesh(new THREE.PlaneGeometry(0.24, 0.07), 'soot', 'solid', P); mouth.position.set(0, y0 + 0.265, z + 0.202);
  // butterflies (one instanced mesh: 2 plates)
  const bg = new THREE.BoxGeometry(0.1, 0.004, 0.06);
  m.setRectUVKit(bg, 'steel');
  const bf = new THREE.InstancedMesh(bg, m.S.kit, 2);
  bf.userData.noShadow = true;
  P.add(bf);
  // pulleys + belt at the front
  const pul = pivot(m, V(0, y0 + 0.08, z + 0.27), P);
  const pg = new THREE.CylinderGeometry(0.07, 0.07, 0.035, 14); pg.rotateX(Math.PI / 2);
  const pm = m.kitMesh(pg, 'steel', 'solid', pul.inner); pm.position.set(0, y0 + 0.08, z + 0.27);
  for (let k = 0; k < 3; k++) {
    const spk = m.kitMesh(new THREE.BoxGeometry(0.12, 0.012, 0.012), 'metal', 'solid', pul.inner);
    spk.position.set(0, y0 + 0.08, z + 0.29); spk.rotation.z = (k / 3) * Math.PI;
  }
  mergeStatic(pul.inner);
  // crank pulley: static (hidden below the bonnet line; saves a draw)
  const pg2 = new THREE.CylinderGeometry(0.05, 0.05, 0.035, 12); pg2.rotateX(Math.PI / 2);
  m.kitMesh(pg2, 'steel', 'solid', P).position.set(0, y0 - 0.2, z + 0.3);
  // belt: two straight runs between the pulleys; its own tiny ribbed texture
  // scrolls with rpm (one draw)
  const geos = [];
  for (const sd of [-1, 1]) {
    const bg2 = new THREE.BoxGeometry(0.03, 0.29, 0.022);
    bg2.rotateZ(sd * 0.06); bg2.translate(sd * 0.06, y0 - 0.06, z + 0.285);
    geos.push(bg2.toNonIndexed()); bg2.dispose();
  }
  const beltG = mergeGeometries(geos); geos.forEach((q) => q.dispose());
  const bc = document.createElement('canvas'); bc.width = 16; bc.height = 64;
  const bx = bc.getContext('2d'); bx.fillStyle = '#0d0d0d'; bx.fillRect(0, 0, 16, 64);
  for (let j = 0; j < 64; j += 8) { bx.fillStyle = '#3a3a3a'; bx.fillRect(0, j, 16, 3); }
  const bt = new THREE.CanvasTexture(bc); bt.wrapS = bt.wrapT = THREE.RepeatWrapping; bt.colorSpace = THREE.SRGBColorSpace; bt.repeat.set(1, 4);
  const beltMat = new THREE.MeshStandardMaterial({ map: bt, roughness: 0.8 });
  m.mats.push(beltMat);
  const belt = new THREE.Mesh(beltG, beltMat);
  belt.userData.keep = true; belt.userData.noShadow = true;
  P.add(belt);
  mergeStatic(P, [pul.outer, bf]);
  return { root: root.outer, pulleys: [pul.outer], butterflies: bf, beltMat, scoopPos: V(0, y0 + 0.27, z + 0.21), y0, z };
}

// compact V engine (cam covers, plenum, intake trumpets) for glass / louvred covers
export function buildVEngine(m, E) {
  const P = E.static ? { outer: null, inner: m.body } : pivot(m, V(0, E.y, E.z));
  const I = P.inner, cyl = E.cyl || 8, len = E.len || 0.5;
  for (const sd of [-1, 1]) {
    const cg = new RoundedBoxGeometry(0.11, 0.07, len, 1, 0.02);
    const cam = m.atlas.rects.cam ? m.idMesh(cg, 'cam', 'fit', I) : m.kitMesh(cg, E.camCell || 'red', 'solid', I);
    cam.position.set(sd * 0.17, E.y + 0.06, E.z); cam.rotation.z = sd * 0.5;
    const head = m.kitMesh(new THREE.BoxGeometry(0.14, 0.06, len * 1.02), 'block', 'solid', I);
    head.position.set(sd * 0.15, E.y, E.z); head.rotation.z = sd * 0.5;
  }
  const blk = m.kitMesh(new THREE.BoxGeometry(0.34, 0.16, len * 1.05), 'block', 'solid', I);
  blk.position.set(0, E.y - 0.1, E.z);
  const plen = m.kitMesh(new RoundedBoxGeometry(0.16, 0.06, len * 0.9, 1, 0.025), E.plenum || 'red', 'solid', I);
  plen.position.set(0, E.y + 0.1, E.z);
  // trumpets
  const tg = [];
  for (let i = 0; i < cyl; i++) {
    const sd = i % 2 ? 1 : -1, k = Math.floor(i / 2), n2 = Math.ceil(cyl / 2);
    const g = new THREE.CylinderGeometry(0.022, 0.016, 0.06, 7, 1, true);
    g.translate(sd * 0.055, E.y + 0.15, E.z + lerp(-len * 0.38, len * 0.38, n2 > 1 ? k / (n2 - 1) : 0.5));
    tg.push(g);
  }
  const g = mergeGeometries(tg); tg.forEach((q) => q.dispose());
  m.kitMesh(g, 'chrome', 'solid', I);
  // bay: dark tub with AO under the engine
  const bay = m.kitMesh(new THREE.BoxGeometry(E.bayW || 0.9, 0.02, len * 1.6), 'well', 'solid', m.body);
  bay.position.set(0, E.y - 0.2, E.z);
  if (P.outer) mergeStatic(I);
  return P.outer;
}

// roll cage: main hoop + diagonals + harness bar (≤ 600 tris)
export function buildCage(m) {
  const B = m.B;
  const { belt, cabW, seatZ } = m._cabinFrame();
  const z = seatZ - 0.42, top = m.roofY(m.uOf(z)) - 0.06, w = cabW * 0.44;
  const pts = (arr) => arr.map((a) => V(...a));
  const r = 0.016;
  tube(m, pts([[-w, belt - 0.25, z], [-w, top - 0.08, z], [-w * 0.8, top, z], [w * 0.8, top, z], [w, top - 0.08, z], [w, belt - 0.25, z]]), r, 'steel', m.body, 24);
  tube(m, pts([[-w, top - 0.08, z], [w, belt - 0.1, z - 0.02]]), r * 0.85, 'steel', m.body, 4);
  tube(m, pts([[-w, belt + 0.05, z], [w, belt + 0.05, z]]), r * 0.85, 'steel', m.body, 4);
  for (const sd of [-1, 1]) tube(m, pts([[sd * w * 0.9, top - 0.02, z], [sd * w * 0.8, belt, z - 0.55]]), r * 0.85, 'steel', m.body, 4);
  void B;
}

export { V, FWD, BACK, UP, clamp };
