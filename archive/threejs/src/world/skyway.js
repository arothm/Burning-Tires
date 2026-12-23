// Elevated skyway over the boulevard (OpenWorld._buildSkyway). Physics solids come from _skySolids
// and are not touched here: this only draws. Board-formed, stained concrete with a few tags on the
// piers; a box-girder deck with chamfered webs, drip lips and an under-deck light strip; tapered piers
// with hammerhead caps, bearing pads, scuppers and downpipes; ramp retaining walls with panel joints
// and crash cushions at the noses; parapets with a steel cap rail and retroreflective delineators;
// overhead sign gantries (retroreflective green signs, an LED variable-message sign); expansion joints.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { stainedConcrete } from './river.js';
import { barrierTexture } from '../core/textures.js';
import {
  uniform, texture, uv, vec2, vec3, float, smoothstep, length, fract, floor, pow, dot, normalize, max as tmax,
  normalView, positionViewDirection, diffuseColor, materialEmissive,
} from 'three/tsl';
import { slots, U as Uni } from '../core/nodeMat.js';

const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
const newD = () => ({ pos: [], nor: [], uv: [], idx: [] });
function quad(d, pts, n, uvs) {
  const b = d.pos.length / 3;
  for (const p of pts) d.pos.push(p[0], p[1], p[2]), d.nor.push(n[0], n[1], n[2]);
  for (const u of uvs) d.uv.push(u[0], u[1]);
  d.idx.push(b, b + 1, b + 2, b, b + 2, b + 3);
}
function geo(d) {
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(d.pos, 3));
  g.setAttribute('normal', new THREE.Float32BufferAttribute(d.nor, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(d.uv, 2));
  g.setIndex(d.idx);
  return g;
}
// a strip along x between two cross-section points (z, y offsets from the deck height h(x))
function strip(d, xs, h, za, ya, zb, yb, n, abs = false) {
  for (let k = 0; k < xs.length - 1; k++) {
    const x0 = xs[k], x1 = xs[k + 1], h0 = abs ? 0 : h(x0), h1 = abs ? 0 : h(x1);
    quad(d, [[x0, h0 + ya, za], [x1, h1 + ya, za], [x1, h1 + yb, zb], [x0, h0 + yb, zb]], n, [[x0 / 4, (h0 + ya) / 4 + za / 4], [x1 / 4, (h1 + ya) / 4 + za / 4], [x1 / 4, (h1 + yb) / 4 + zb / 4], [x0 / 4, (h0 + yb) / 4 + zb / 4]]);
  }
}

// vertical strip at z facing +z (nz > 0) or -z; horizontal strip facing up (ny > 0) or down
const vstrip = (d, xs, h, z, y0, y1, nz) => (nz > 0 ? strip(d, xs, h, z, y0, z, y1, [0, 0, 1]) : strip(d, xs, h, z, y1, z, y0, [0, 0, -1]));
const hstrip = (d, xs, h, za, zb, y, ny) => { const lo = Math.min(za, zb), hi = Math.max(za, zb); return ny > 0 ? strip(d, xs, h, hi, y, lo, y, [0, 1, 0]) : strip(d, xs, h, lo, y, hi, y, [0, -1, 0]); };

// retroreflective material: brightens when the surface faces the viewer (headlights sit next to the eye)
function retroMaterial(params, U) {
  const m = new THREE.MeshStandardMaterial(params);
  slots(m, {
    emissive: () => {
      const facing = tmax(dot(normalize(normalView), positionViewDirection), 0);
      return materialEmissive.add(diffuseColor.rgb.mul(pow(facing, 6)).mul(U));
    },
  });
  return m;
}

function signAtlas() {
  // two green guide signs (one per ramp) + a crash-cushion chevron strip
  const [c, x] = canvas(512, 384);
  const sign = (y, lines, arrow) => {
    x.fillStyle = '#0b5a2a'; x.fillRect(0, y, 512, 160);
    x.strokeStyle = '#f4f4f4'; x.lineWidth = 6; x.strokeRect(8, y + 8, 496, 144);
    x.fillStyle = '#f4f4f4'; x.textBaseline = 'middle';
    x.font = 'bold 54px Arial'; x.fillText(lines[0], 110, y + 52);
    x.font = 'bold 32px Arial'; x.fillText(lines[1], 110, y + 112);
    // arrow
    x.save(); x.translate(56, y + 80); if (arrow === 'right') x.rotate(Math.PI / 4);
    x.beginPath(); x.moveTo(0, -44); x.lineTo(28, -8); x.lineTo(9, -8); x.lineTo(9, 44); x.lineTo(-9, 44); x.lineTo(-9, -8); x.lineTo(-28, -8); x.closePath(); x.fill(); x.restore();
    // exit tab
    x.fillStyle = '#f2c230'; x.fillRect(380, y + 12, 118, 34); x.fillStyle = '#111'; x.font = 'bold 24px Arial'; x.fillText('EXIT 4', 398, y + 30);
  };
  sign(0, ['SKYWAY', 'Ironmill · Old Quay'], 'up');
  sign(160, ['SKYWAY', 'Harbor Gate · Northgate'], 'up');
  for (let i = -64; i < 512; i += 32) { x.fillStyle = '#f2c230'; x.beginPath(); x.moveTo(i, 320); x.lineTo(i + 16, 320); x.lineTo(i + 48, 384); x.lineTo(i + 32, 384); x.fill(); x.fillStyle = '#151515'; x.beginPath(); x.moveTo(i + 16, 320); x.lineTo(i + 32, 320); x.lineTo(i + 64, 384); x.lineTo(i + 48, 384); x.fill(); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  return t;
}

// LED variable-message sign: amber dot matrix, messages scroll, canvas redrawn a few times a second
function vmsSign() {
  const [c, x] = canvas(160, 40);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; tex.minFilter = THREE.LinearFilter; tex.generateMipmaps = false;
  const U = { uLed: { value: tex }, ...Uni({ uBright: 1 }) };
  const mat = new THREE.MeshStandardMaterial({ color: 0x060606, roughness: 0.4, emissive: 0xffffff });
  // amber dot matrix: one round LED per texel of the 160 x 40 message canvas
  slots(mat, {
    emissive: () => {
      const px = uv().mul(vec2(160, 40));
      const dt = smoothstep(0.5, 0.18, length(fract(px).sub(0.5)));
      const c = texture(tex, floor(px).add(0.5).div(vec2(160, 40))).rgb;
      return c.mul(dt.add(0.25)).mul(2).mul(U.uBright);
    },
  });
  const msgs = ['SKYWAY OPEN', 'HARBOR GATE  3 MIN', 'IRONMILL  6 MIN', 'WET ROAD  SLOW DOWN', 'NO STOPPING ON DECK'];
  let t = 0, acc = 0, mi = 0;
  const draw = () => {
    x.fillStyle = '#000'; x.fillRect(0, 0, 160, 40);
    x.fillStyle = '#ffb020'; x.font = 'bold 15px monospace'; x.textBaseline = 'middle';
    const m = msgs[mi], w = x.measureText(m).width;
    const ox = w < 150 ? (160 - w) / 2 : 160 - ((t * 28) % (w + 170));
    x.fillText(m, ox, 21);
    tex.needsUpdate = true;
  };
  draw();
  return {
    mat, U,
    update(dt) {
      t += dt; acc += dt;
      if (t > 5) { t = 0; mi = (mi + 1) % msgs.length; }
      if (acc > 0.2) { acc = 0; draw(); }
    },
    dispose() { tex.dispose(); mat.dispose(); },
  };
}

// W: the OpenWorld (sky, skyH, pillars, scene, _concrete). K: { SKY_HW, SKY_ROAD, SKY_CLEAR }
export function buildSkyway(W, K) {
  const S = W.sky, h = (x) => W.skyH(x), HW = K.SKY_HW, RD = K.SKY_ROAD, z0 = S.z;
  const wClear = S.wClear ?? S.xw1, eClear = S.eClear ?? S.xe1;
  // adaptive stations: fine on the curved ramps, long on the flat deck
  const st = (a, b, step) => { const n = Math.max(1, Math.ceil((b - a) / step)), o = []; for (let k = 0; k <= n; k++) o.push(a + ((b - a) * k) / n); return o; };
  const rampW = st(S.xw0, wClear, 3), rampE = st(eClear, S.xe0, 3);
  const elev = [...st(wClear, S.xw1, 3), ...st(S.xw1, S.xe1, 24).slice(1), ...st(S.xe1, eClear, 3).slice(1)];
  // parapets and rails tolerate longer chords (a few cm of sag on the curves)
  const all = [...st(S.xw0, wClear, 6), ...st(wClear, S.xw1, 6).slice(1), ...st(S.xw1, S.xe1, 24).slice(1), ...st(S.xe1, eClear, 6).slice(1), ...st(eClear, S.xe0, 6).slice(1)];
  const deck = newD(), ramp = newD(), para = newD(), steel = newD(), under = newD();
  const details = [];
  const box = (w, hh, d, x, y, z) => details.push(new THREE.BoxGeometry(w, hh, d).translate(x, y, z));
  // ---- ramps: solid bodies with retaining walls (panel joints)
  for (const xs of [rampW, rampE]) {
    strip(ramp, xs, h, z0 + HW, -0.03, z0 - HW, -0.03, [0, 1, 0]);
    for (let k = 0; k < xs.length - 1; k++) {
      const xa = xs[k], xb = xs[k + 1], ha = h(xa) - 0.03, hb = h(xb) - 0.03;
      quad(ramp, [[xa, 0, z0 + HW], [xb, 0, z0 + HW], [xb, hb, z0 + HW], [xa, ha, z0 + HW]], [0, 0, 1], [[xa / 4, 0], [xb / 4, 0], [xb / 4, hb / 4], [xa / 4, ha / 4]]);
      quad(ramp, [[xb, 0, z0 - HW], [xa, 0, z0 - HW], [xa, ha, z0 - HW], [xb, hb, z0 - HW]], [0, 0, -1], [[xb / 4, 0], [xa / 4, 0], [xa / 4, ha / 4], [xb / 4, hb / 4]]);
    }
  }
  // abutment faces where the deck leaves the ramp body
  for (const [x, nx] of [[wClear, 1], [eClear, -1]]) {
    const y = h(x) - 0.5;
    quad(ramp, nx > 0 ? [[x, 0, z0 + HW], [x, 0, z0 - HW], [x, y, z0 - HW], [x, y, z0 + HW]] : [[x, 0, z0 - HW], [x, 0, z0 + HW], [x, y, z0 + HW], [x, y, z0 - HW]], [nx, 0, 0], [[0, 0], [HW / 2, 0], [HW / 2, y / 4], [0, y / 4]]);
  }
  // ---- elevated deck: cantilever slab, drip lips, chamfered box-girder webs, soffit
  const ZS = HW - 1.3, ZB = HW - 2.9, YS = -0.5, YB = -1.6;
  strip(deck, elev, h, z0 + HW, -0.03, z0 - HW, -0.03, [0, 1, 0]);
  for (const s of [1, -1]) {
    const zo = z0 + s * HW;
    if (s > 0) strip(deck, elev, h, zo, YS, zo, -0.03, [0, 0, 1]); else strip(deck, elev, h, zo, -0.03, zo, YS, [0, 0, -1]);
    // slab underside (outer edge to the web)
    if (s > 0) strip(deck, elev, h, z0 + ZS, YS, zo, YS, [0, -1, 0]); else strip(deck, elev, h, zo, YS, z0 - ZS, YS, [0, -1, 0]);
    // drip lip: a small downstand near the edge
    const zl = z0 + s * (HW - 0.15);
    if (s > 0) strip(deck, elev, h, zl, YS - 0.06, zl, YS, [0, 0, 1]); else strip(deck, elev, h, zl, YS, zl, YS - 0.06, [0, 0, -1]);
    // chamfered web
    const wn = new THREE.Vector3(0, -(ZS - ZB), s * (YS - YB)).normalize();
    if (s > 0) strip(deck, elev, h, z0 + ZB, YB, z0 + ZS, YS, [0, wn.y, wn.z]); else strip(deck, elev, h, z0 - ZS, YS, z0 - ZB, YB, [0, wn.y, wn.z]);
  }
  strip(deck, elev, h, z0 - ZB, YB, z0 + ZB, YB, [0, -1, 0]);
  // under-deck light strip (emissive at night) lighting the boulevard
  strip(under, elev.filter((x) => h(x) > K.SKY_CLEAR), h, z0 - 0.22, YB - 0.02, z0 + 0.22, YB - 0.02, [0, -1, 0]);
  // ---- piers: tapered columns, hammerhead caps, bearings, scuppers and downpipes
  for (const p of W.pillars) {
    const y = h(p.x), top = y + YB - 0.12, capB = top - 1.0, x = p.x;
    const col = [[0.9, 1.6], [0.72, 1.3]]; // half sizes (x, z) at the bottom and top
    const P = (lvl, sx, sz) => [x + sx * col[lvl][0], lvl ? capB : 0, z0 + sz * col[lvl][1]];
    for (const [a, b, n] of [[[-1, 1], [1, 1], [0, 0, 1]], [[1, -1], [-1, -1], [0, 0, -1]], [[1, 1], [1, -1], [1, 0, 0]], [[-1, -1], [-1, 1], [-1, 0, 0]]]) {
      quad(deck, [P(0, ...a), P(0, ...b), P(1, ...b), P(1, ...a)], n, [[0, 0], [0.6, 0], [0.6, capB / 4], [0, capB / 4]]);
    }
    // hammerhead: trapezoid in the z-y plane, extruded 2.2 m along x
    const hx = 1.1, zt = HW - 0.7, zb = 1.4;
    const cap = [[-zb, capB], [zb, capB], [zt, top - 0.35], [zt, top], [-zt, top], [-zt, top - 0.35]];
    for (const sx of [-1, 1]) { // front/back faces as a fan of quads
      const X = x + sx * hx, n = [sx, 0, 0];
      const f = (i) => [X, cap[i][1], z0 + cap[i][0]];
      if (sx < 0) { quad(deck, [f(0), f(1), f(2), f(5)], n, [[0, 0], [0.7, 0], [0.9, 0.3], [0, 0.3]]); quad(deck, [f(5), f(2), f(3), f(4)], n, [[0, 0], [1, 0], [1, 0.1], [0, 0.1]]); }
      else { quad(deck, [f(1), f(0), f(5), f(2)], n, [[0, 0], [0.7, 0], [0.9, 0.3], [0, 0.3]]); quad(deck, [f(2), f(5), f(4), f(3)], n, [[0, 0], [1, 0], [1, 0.1], [0, 0.1]]); }
    }
    for (let i = 0; i < cap.length; i++) {
      const a = cap[i], b = cap[(i + 1) % cap.length];
      const nz = a[1] - b[1], ny = b[0] - a[0], l = Math.hypot(nz, ny) || 1;
      quad(deck, [[x - hx, a[1], z0 + a[0]], [x + hx, a[1], z0 + a[0]], [x + hx, b[1], z0 + b[0]], [x - hx, b[1], z0 + b[0]]], [0, -ny / l, nz / l], [[0, 0], [0.5, 0], [0.5, 0.3], [0, 0.3]]);
    }
    for (const s of [-1, 1]) box(0.6, 0.12, 0.6, x, top + 0.06, z0 + s * (ZB - 0.3)); // bearing pads
    // scupper at the deck edge, a pipe under the soffit and a downpipe down the column
    const zp = z0 + 1.42, xp = x + 0.8, yp = y + YB + 0.25, zs = z0 + RD - 0.25;
    details.push(new THREE.CylinderGeometry(0.08, 0.08, yp, 6, 1, true).translate(xp, yp / 2, zp));
    details.push(new THREE.CylinderGeometry(0.08, 0.08, zs - zp, 6, 1, true).rotateX(Math.PI / 2).translate(xp, yp, (zp + zs) / 2));
  }
  // ---- parapets (barrier texture) with a steel cap rail
  for (const sd of [1, -1]) {
    const zi = z0 + sd * (RD + 0.05), zo = z0 + sd * HW, zr0 = z0 + sd * (RD + 0.02), zr1 = z0 + sd * (HW + 0.03);
    vstrip(para, all, h, zi, -0.1, 1.0, -sd);
    vstrip(para, all, h, zo, -0.1, 1.12, sd); // outer face runs up to the top of the cap rail
    hstrip(steel, all, h, zr0, zr1, 1.12, 1);
    vstrip(steel, all, h, zr0, 1.0, 1.12, -sd);
  }
  // ---- expansion joints (steel teeth) across the deck near both abutments and mid-span
  const joints = [wClear + 1.2, (wClear + eClear) / 2, eClear - 1.2];
  for (const x of joints) box(0.3, 0.02, RD * 2, x, h(x) + 0.008, z0);
  W.skyJoints = joints; // hook: a car crossing one may kick up grit (see skyJointNear)
  // ---- sign gantries at the ramps and a VMS gantry over the deck
  const signs = newD();
  const gantry = (x, y, dir, v0, v1, wSign, hSign) => {
    for (const s of [-1, 1]) box(0.3, y - h(x) + 1.3, 0.3, x + dir * 0.2, (h(x) + y + 1.3) / 2, z0 + s * (RD + 0.35));
    box(0.3, 0.3, RD * 2 + 1, x + dir * 0.2, y + 1.2, z0);
    const zA = z0 - (dir > 0 ? -1 : 1) * wSign / 2, zB = -zA + 2 * z0;
    quad(signs, [[x, y - hSign / 2, zA], [x, y - hSign / 2, zB], [x, y + hSign / 2, zB], [x, y + hSign / 2, zA]], [dir, 0, 0], [[0, v0], [1, v0], [1, v1], [0, v1]]);
  };
  gantry(S.xw1 - 6, h(S.xw1 - 6) + 5.2, -1, 1 - 160 / 384, 1, 7, 2.2);
  gantry(S.xe1 + 6, h(S.xe1 + 6) + 5.2, 1, 1 - 320 / 384, 1 - 160 / 384, 7, 2.2);
  // crash cushions at the ramp noses (chevron strip)
  const findX = (from, to, hh) => { const n = 200; for (let k = 0; k <= n; k++) { const x = from + ((to - from) * k) / n; if (h(x) >= hh) return x; } return to; };
  for (const [xn, dir] of [[findX(S.xw0, S.xw1, 0.45), -1], [findX(S.xe0, S.xe1, 0.45), 1]]) {
    for (const s of [-1, 1]) {
      const zc = z0 + s * (HW - 0.45), xa = xn, xb = xn + dir * 2.4, yb = 0, yt = 0.85;
      const v0 = 0, v1 = 64 / 384;
      quad(signs, dir < 0 ? [[xb, yb, zc + 0.45], [xa, yb, zc + 0.45], [xa, yt, zc + 0.45], [xb, yt, zc + 0.45]] : [[xa, yb, zc + 0.45], [xb, yb, zc + 0.45], [xb, yt, zc + 0.45], [xa, yt, zc + 0.45]], [0, 0, 1], [[0, v0], [1, v0], [1, v1], [0, v1]]);
      quad(signs, dir < 0 ? [[xa, yb, zc - 0.45], [xb, yb, zc - 0.45], [xb, yt, zc - 0.45], [xa, yt, zc - 0.45]] : [[xb, yb, zc - 0.45], [xa, yb, zc - 0.45], [xa, yt, zc - 0.45], [xb, yt, zc - 0.45]], [0, 0, -1], [[0, v0], [1, v0], [1, v1], [0, v1]]);
      quad(signs, [[xb, yb, zc - 0.45], [xb, yb, zc + 0.45], [xb, yt, zc + 0.45], [xb, yt, zc - 0.45]].map((p) => p), [dir, 0, 0], [[0, v0], [0.35, v0], [0.35, v1], [0, v1]]);
      quad(signs, [[xa, yt, zc - 0.45], [xb, yt, zc - 0.45], [xb, yt, zc + 0.45], [xa, yt, zc + 0.45]], [0, 1, 0], [[0, v0], [1, v0], [1, v1 * 0.3], [0, v1 * 0.3]]);
    }
  }
  // ---- materials and meshes
  const conc = W._concrete();
  const deckMat = (W.skyConc = W.skyConc || stainedConcrete(conc, { boards: true, graffiti: true }));
  const rampMat = stainedConcrete(conc, { panels: true });
  const U = (W.skyRetro = uniform(0.15));
  const out = [];
  const add = (m) => { m.castShadow = true; m.receiveShadow = true; W.scene.add(m); out.push(m); return m; };
  add(new THREE.Mesh(geo(deck), deckMat)).name = 'skyway-deck';
  add(new THREE.Mesh(geo(ramp), rampMat)).name = 'skyway-ramps';
  add(new THREE.Mesh(geo(para), new THREE.MeshStandardMaterial({ map: barrierTexture(), roughness: 0.85 }))).name = 'skyway-parapets';
  W.detailSteel = W.detailSteel || new THREE.MeshStandardMaterial({ color: 0x2c3035, metalness: 0.7, roughness: 0.42 });
  const railMat = new THREE.MeshStandardMaterial({ color: 0x8a9096, metalness: 0.75, roughness: 0.35 });
  add(new THREE.Mesh(geo(steel), railMat)).name = 'skyway-rail';
  const dg = mergeGeometries(details); details.forEach((g) => g.dispose());
  add(new THREE.Mesh(dg, W.detailSteel)).name = 'skyway-details';
  const signTex = signAtlas();
  const signMat = retroMaterial({ map: signTex, emissive: 0xffffff, emissiveMap: signTex, emissiveIntensity: 0.35, roughness: 0.5, side: THREE.DoubleSide }, U);
  W.skySignMat = signMat;
  add(new THREE.Mesh(geo(signs), signMat)).name = 'skyway-signs';
  const underMat = new THREE.MeshStandardMaterial({ color: 0x777777, emissive: 0xffe2b8, emissiveIntensity: 0, roughness: 0.6 });
  W.skyUnderMat = underMat;
  const um = new THREE.Mesh(geo(under), underMat); um.name = 'skyway-underlights'; W.scene.add(um);
  // VMS over the deck, facing traffic heading east
  const vms = (W.skyVms = vmsSign());
  const vx = (S.xw1 + S.xe1) / 2 - 14, vy = h(vx) + 5.6;
  const vg = new THREE.PlaneGeometry(7.2, 1.8).rotateY(-Math.PI / 2).translate(vx, vy, z0);
  const vmsMesh = new THREE.Mesh(vg, vms.mat); vmsMesh.name = 'skyway-vms'; W.scene.add(vmsMesh);
  const vmsFrame = mergeGeometries([new THREE.BoxGeometry(0.5, 2.1, 7.6).translate(vx + 0.27, vy, z0), new THREE.BoxGeometry(0.3, 0.3, RD * 2 + 1).translate(vx + 0.3, vy + 1.25, z0),
    ...[-1, 1].map((s) => new THREE.BoxGeometry(0.3, vy - h(vx) + 1.4, 0.3).translate(vx + 0.3, (h(vx) + vy + 1.4) / 2, z0 + s * (RD + 0.35)))]);
  add(new THREE.Mesh(vmsFrame, W.detailSteel)).name = 'skyway-vms-gantry';
  // delineators on the parapets: white on the right, amber on the left (instanced, retroreflective)
  const del = [];
  for (let x = S.xw0 + 4; x < S.xe0 - 4; x += 14) for (const s of [-1, 1]) del.push([x, h(x) + 0.62, z0 + s * (RD + 0.04), s]);
  const dmat = retroMaterial({ color: 0xffffff, roughness: 0.4, emissive: 0x000000 }, U);
  const dmesh = new THREE.InstancedMesh(new THREE.PlaneGeometry(0.12, 0.18), dmat, del.length);
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0), one = new THREE.Vector3(1, 1, 1), col = new THREE.Color();
  del.forEach(([x, y, z, s], i) => { q.setFromAxisAngle(up, s > 0 ? Math.PI : 0); m4.compose(new THREE.Vector3(x, y, z - s * 0.012), q, one); dmesh.setMatrixAt(i, m4); dmesh.setColorAt(i, col.set(s > 0 ? 0xffffff : 0xffa020)); });
  dmesh.name = 'skyway-delineators'; dmesh.userData.noShadow = true; dmesh.computeBoundingSphere();
  W.scene.add(dmesh);
  return {
    setNight(night) { U.value = night ? 1.4 : 0.15; underMat.emissiveIntensity = night ? 2.2 : 0; vms.U.uBright.value = night ? 0.7 : 1.3; },
    update(dt) { vms.update(dt); },
  };
}

// is (x) on one of the skyway's expansion joints? (hook for a grit/dust effect)
export function skyJointNear(W, x, tol = 0.6) { return (W.skyJoints || []).some((j) => Math.abs(j - x) < tol); }
