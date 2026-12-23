// Trackside billboard: steel back frame (alpha-tested lattice trusses), catwalk with grating and
// railing, a caged ladder, floodlights on arms and a weathered painted back panel. Three face types:
// a printed poster (panel seams, wrinkles, a peeling corner, flood-lit at night), an LED screen
// (pixel grid, animated adverts, refresh scan line) and a tri-vision face of 24 rotating prisms.
// Three draw calls whichever face is shown.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { adTexture, AD_COUNT, mulberry32 } from '../core/textures.js';
import {
  uv, texture, attribute, varying, vec2, vec3, vec4, float, mat3, fract, sin, cos, dot, floor, mix, smoothstep as tsmooth,
  step as tstep, abs, pow, clamp as tclamp, length, normalize, cross, sign, dFdx, dFdy, select,
  materialColor, materialNormal, materialEmissive, materialReference, positionLocal, positionGeometry, normalGeometry,
  positionView, transformNormalToView,
} from 'three/tsl';
import { slots, U as Uni } from '../core/nodeMat.js';

// value noise (same hash and fade as the old GLSL)
const pHash = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
const pNoise = (p) => {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  return mix(mix(pHash(i), pHash(i.add(vec2(1, 0))), f.x), mix(pHash(i.add(vec2(0, 1))), pHash(i.add(vec2(1, 1))), f.x), f.y);
};
// bump a view-space normal by a procedural height (screen-space derivatives)
const bumpNormal = (n, h) => {
  const dpx = dFdx(positionView), dpy = dFdy(positionView), dhx = dFdx(h), dhy = dFdy(h);
  const r1 = cross(dpy, n), r2 = cross(n, dpx), det = dot(dpx, r1);
  return normalize(abs(det).mul(n).sub(sign(det).mul(dhx.mul(r1).add(dhy.mul(r2)))));
};

const BW = 12, BH = 3, BY = 6.2; // face size and centre height
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };

// ---------------------------------------------------------------- shared materials
let MATS = null;
function materials() {
  if (MATS) return MATS;
  const r = mulberry32(8);
  // solid atlas 512 x 512: back panel (top half), steel (bottom-left), flood head (bottom-right: body | lens)
  const [c, x] = canvas(512, 512), [ec, ex] = canvas(512, 512);
  ex.fillStyle = '#000'; ex.fillRect(0, 0, 512, 512);
  x.fillStyle = '#4a5560'; x.fillRect(0, 0, 512, 256);
  for (let i = 0; i < 3000; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.05)`; x.fillRect(r() * 512, r() * 256, 2, 2); }
  for (let i = 0; i < 60; i++) { const px = r() * 512; const g = x.createLinearGradient(0, 0, 0, 256); g.addColorStop(0, 'rgba(90,60,30,0)'); g.addColorStop(0.6, 'rgba(90,60,30,0.18)'); g.addColorStop(1, 'rgba(40,30,20,0.3)'); x.fillStyle = g; x.fillRect(px, r() * 120, 2 + r() * 5, 256); }
  for (let k = 1; k < 8; k++) { x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(k * 64, 0, 2, 256); } // panel seams
  x.fillStyle = 'rgba(200,200,200,0.12)'; for (let i = 0; i < 25; i++) x.fillRect(r() * 512, r() * 256, 10 + r() * 30, 3 + r() * 8); // paint flakes
  x.fillStyle = '#5c6066'; x.fillRect(0, 256, 256, 256); for (let i = 0; i < 1500; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.06)`; x.fillRect(r() * 256, 256 + r() * 256, 2, 2); }
  x.fillStyle = 'rgba(110,60,25,0.3)'; for (let i = 0; i < 20; i++) x.fillRect(r() * 256, 256 + r() * 256, 4 + r() * 12, 2 + r() * 6);
  x.fillStyle = '#222428'; x.fillRect(256, 256, 128, 256); for (let k = 0; k < 10; k++) { x.fillStyle = '#111'; x.fillRect(262, 270 + k * 22, 116, 8); }
  x.fillStyle = '#e8e6dc'; x.fillRect(384, 256, 128, 256);
  const g2 = ex.createRadialGradient(448, 384, 10, 448, 384, 90); g2.addColorStop(0, '#fff'); g2.addColorStop(1, '#bbb'); ex.fillStyle = g2; ex.fillRect(384, 256, 128, 256);
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace;
  const emis = new THREE.CanvasTexture(ec); emis.colorSpace = THREE.SRGBColorSpace;
  const solid = new THREE.MeshStandardMaterial({ map, emissiveMap: emis, emissive: 0xfff2d8, emissiveIntensity: 0, roughness: 0.6, metalness: 0.45 });
  // alpha atlas 512 x 512: truss (0-128), grating (128-256), ladder (256-384), railing (384-512)
  const [ac, ax] = canvas(512, 512);
  ax.clearRect(0, 0, 512, 512);
  ax.strokeStyle = '#8d949b'; ax.lineWidth = 8; ax.beginPath(); ax.moveTo(0, 5); ax.lineTo(512, 5); ax.moveTo(0, 123); ax.lineTo(512, 123); ax.stroke();
  ax.lineWidth = 5; ax.beginPath(); for (let i = 0; i < 8; i++) { ax.moveTo(i * 64, 5); ax.lineTo(i * 64 + 32, 123); ax.lineTo(i * 64 + 64, 5); } ax.stroke();
  ax.fillStyle = '#7c838a'; for (let i = 0; i < 64; i++) for (let j = 0; j < 16; j++) ax.fillRect(i * 8, 128 + j * 8, 6, 2); // grating bars
  for (let i = 0; i < 64; i++) ax.fillRect(i * 8, 128, 2, 128);
  ax.fillStyle = '#9aa1a8'; ax.fillRect(0, 258, 512, 6); ax.fillRect(0, 376, 512, 6); for (let i = 0; i < 16; i++) ax.fillRect(i * 32 + 12, 256, 5, 128); // ladder (u along its length)
  ax.fillStyle = '#9aa1a8'; ax.fillRect(0, 388, 512, 7); ax.fillRect(0, 446, 512, 5); ax.fillRect(0, 500, 512, 10); for (let i = 0; i < 8; i++) ax.fillRect(i * 64 + 2, 384, 6, 128);
  const at = new THREE.CanvasTexture(ac); at.colorSpace = THREE.SRGBColorSpace; at.wrapS = THREE.RepeatWrapping;
  const alpha = new THREE.MeshStandardMaterial({ map: at, alphaTest: 0.5, side: THREE.DoubleSide, metalness: 0.6, roughness: 0.45 });
  MATS = { solid, alpha };
  return MATS;
}

// UV helpers into the two atlases (u0,v0,u1,v1 in texture space)
const SOLID = { back: [0, 0.5, 1, 1], steel: [0, 0, 0.5, 0.5], head: [0.5, 0, 0.75, 0.5], lens: [0.75, 0, 1, 0.5] };
const ALPHA = { truss: [0, 0.75, 1, 1], grating: [0, 0.5, 1, 0.75], ladder: [0, 0.25, 1, 0.5], rail: [0, 0, 1, 0.25] };
function region(g, R, repU = 1) {
  g = g.index ? g.toNonIndexed() : g;
  for (const k of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(k)) g.deleteAttribute(k);
  const uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setXY(i, R[0] + uv.getX(i) * (R[2] - R[0]) * repU, R[1] + uv.getY(i) * (R[3] - R[1]));
  return g;
}
const box = (w, h, d, x, y, z) => new THREE.BoxGeometry(w, h, d).translate(x, y, z);
const plane = (w, h, x, y, z, ry = 0, rx = 0) => { const g = new THREE.PlaneGeometry(w, h); if (rx) g.rotateX(rx); if (ry) g.rotateY(ry); return g.translate(x, y, z); };

let GEO = null;
function structureGeometries() {
  if (GEO) return GEO;
  const S = [], A = [];
  // back panel (weathered paint) and a trim frame around the face (doubles as the LED bezel)
  S.push(region(box(BW + 0.3, BH + 0.3, 0.12, 0, BY, -0.2), SOLID.back));
  for (const [w, h, x, y] of [[BW + 0.4, 0.18, 0, BY + BH / 2 + 0.05], [BW + 0.4, 0.18, 0, BY - BH / 2 - 0.05], [0.18, BH + 0.3, BW / 2 + 0.05, BY], [0.18, BH + 0.3, -BW / 2 - 0.05, BY]]) S.push(region(box(w, h, 0.2, x, y, -0.04), SOLID.steel));
  // legs (I-beam-ish boxes) and diagonal braces
  for (const px of [-3.6, 3.6]) {
    S.push(region(box(0.36, BY + BH / 2, 0.3, px, (BY + BH / 2) / 2, -0.55), SOLID.steel));
    S.push(region(box(0.9, 0.08, 0.9, px, 0.04, -0.55), SOLID.steel)); // base plate
  }
  // catwalk brackets
  for (const px of [-5.5, -1.8, 1.8, 5.5]) S.push(region(box(0.08, 0.08, 1.1, px, BY - BH / 2 - 0.22, 0.25), SOLID.steel));
  // floodlights on arms over the top edge, aimed down at the face
  for (const px of [-4, 0, 4]) {
    S.push(region(box(0.07, 0.07, 1.3, px, BY + BH / 2 + 0.25, 0.45), SOLID.steel));
    const head = new THREE.BoxGeometry(0.5, 0.22, 0.32); head.rotateX(-0.9); head.translate(px, BY + BH / 2 + 0.2, 1.1);
    S.push(region(head, SOLID.head));
    const lens = new THREE.PlaneGeometry(0.42, 0.24); lens.rotateX(Math.PI - 0.65); lens.translate(px, BY + BH / 2 + 0.1, 1.0); // faces down and back at the face
    S.push(region(lens, SOLID.lens));
  }
  // trusses behind the panel (alpha lattice): two horizontal, two vertical
  A.push(region(plane(BW, 0.9, 0, BY + 0.9, -0.55), ALPHA.truss, 6), region(plane(BW, 0.9, 0, BY - 0.9, -0.55), ALPHA.truss, 6));
  for (const px of [-5.2, 5.2]) { const vt = region(new THREE.PlaneGeometry(BH, 0.8), ALPHA.truss, 1.5); vt.rotateZ(Math.PI / 2); vt.translate(px, BY, -0.55); A.push(vt); }
  // catwalk grating, toe board rail along the bottom edge
  A.push(region(plane(BW, 1.0, 0, BY - BH / 2 - 0.18, 0.3, 0, -Math.PI / 2), ALPHA.grating, 12));
  A.push(region(plane(BW, 0.95, 0, BY - BH / 2 + 0.3, 0.8), ALPHA.rail, 6));
  // ladder up the right leg to the catwalk
  const lad = region(plane(BY - BH / 2, 0.45, 0, 0, 0), ALPHA.ladder, 4); lad.rotateZ(Math.PI / 2); lad.translate(3.6 + 0.4, (BY - BH / 2) / 2, -0.3);
  lad.rotateY(0); A.push(lad);
  GEO = { solid: mergeGeometries(S), alpha: mergeGeometries(A) };
  S.forEach((g) => g.dispose()); A.forEach((g) => g.dispose());
  return GEO;
}

// ---------------------------------------------------------------- poster face patch (on the caller's material)
function patchPoster(mat) {
  if (mat.userData.posterU) return mat.userData.posterU;
  const U = Uni({ uFlood: 1 });
  mat.userData.posterU = U;
  const M = () => uv().mul(vec2(BW, BH)); // metres
  const seamOf = (m) => float(1).sub(tsmooth(0, 0.025, abs(fract(m.x.div(1.5)).sub(0.5)).mul(1.5).sub(0.72)));
  const diagOf = (m) => { const cp = vec2(BW, BH).sub(m); return cp.x.add(cp.y); };
  const peelOf = (m) => float(1).sub(tstep(0.7, diagOf(m))); // peeling corner (top right)
  slots(mat, {
    color: () => {
      const m = M();
      // paper panels: 8 vertical strips with slightly darker overlapping seams
      let c = materialColor.rgb.mul(float(1).sub(seamOf(m).mul(0.18)));
      // the flap curls away and shows the grey backing
      const peel = peelOf(m);
      const flapShadow = tsmooth(0.95, 0.7, diagOf(m)).mul(float(1).sub(peel));
      c = mix(c, vec3(0.42, 0.43, 0.44).mul(pNoise(m.mul(30)).mul(0.3).add(0.85)), peel);
      c = c.mul(float(1).sub(flapShadow.mul(0.35)));
      // paper grain + weathering
      c = c.mul(float(0.93).add(pNoise(m.mul(40)).mul(0.07)).sub(tsmooth(0.5, 0, m.y).mul(0.06).mul(pNoise(m.mul(vec2(3, 0.5))))));
      return vec4(c, materialColor.a);
    },
    // slight wrinkles and seam ridges as a bump
    normal: () => {
      const m = M();
      const h = pNoise(m.mul(vec2(2.5, 7))).mul(0.004).add(pNoise(m.mul(14)).mul(0.0015))
        .add(float(1).sub(tsmooth(0, 0.03, abs(fract(m.x.div(1.5)).sub(0.5)).mul(1.5).sub(0.72))).mul(0.002));
      return bumpNormal(materialNormal, h);
    },
    // flood-lit from the top edge: a bright gradient near the lamps, falling off downward
    emissive: () => materialEmissive
      .mul(mix(1, pow(tclamp(uv().y, 0, 1), 2.2).mul(0.95).add(0.25), U.uFlood))
      .mul(float(1).sub(peelOf(M()).mul(0.7))),
  });
  return U;
}

// ---------------------------------------------------------------- LED face
function ledFace() {
  const [c, x] = canvas(192, 48);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; tex.minFilter = THREE.LinearFilter; tex.generateMipmaps = false;
  const U = Uni({ uScan: -1, uBright: 1 });
  U.uLed = { value: tex }; // the canvas texture itself (updated in place)
  const mat = new THREE.MeshStandardMaterial({ color: 0x050505, roughness: 0.35, emissive: 0xffffff, emissiveIntensity: 1 });
  slots(mat, {
    emissive: () => {
      const vLUv = uv();
      const px = vLUv.mul(vec2(192, 48));
      const cell = fract(px).sub(0.5);
      // RGB sub-pixel grid: each LED a soft dot; at distance the grid beats against the screen (moire)
      const dt = tsmooth(0.5, 0.2, length(cell.mul(vec2(1, 1.3))));
      const c = texture(tex, floor(px).add(0.5).div(vec2(192, 48))).rgb;
      const on = U.uScan.greaterThanEqual(0);
      const scan = select(on, tsmooth(0.03, 0, abs(vLUv.y.sub(float(1).sub(U.uScan)))), float(0));
      const above = select(on, tstep(float(1).sub(U.uScan), vLUv.y), float(1)); // the new frame is drawn from the top
      return c.mul(above).mul(dt.mul(0.9).add(0.35)).add(vec3(0.9, 1, 1).mul(scan)).mul(2.2).mul(U.uBright);
    },
  });
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(BW, BH).translate(0, BY, 0.0), mat);
  let ad = -1, t = 0, frameT = 0, scanT = -1;
  const draw = () => {
    const img = adTexture(ad).image, k = t;
    x.fillStyle = '#000'; x.fillRect(0, 0, 192, 48);
    // the advert slides in, then a ticker of its slogan scrolls along the bottom
    const slide = Math.min(1, k / 0.6), ox = (1 - slide) * -192;
    x.drawImage(img, 0, 0, img.width, img.height * 0.78, ox, 0, 192, 37);
    x.fillStyle = 'rgba(0,0,0,0.8)'; x.fillRect(0, 37, 192, 11);
    x.fillStyle = '#ffd040'; x.font = 'bold 9px monospace'; x.textBaseline = 'middle';
    const msg = '  RACE DAY  ·  LIVE ON VELOCITY TV  ·  GRIPMAX BRAKES  ·  ', w = x.measureText(msg).width;
    const sx = -((k * 30) % w);
    x.fillText(msg, sx, 43); x.fillText(msg, sx + w, 43);
    tex.needsUpdate = true;
  };
  return {
    mesh, U,
    show(i) { if (i === ad) return; ad = i; t = 0; scanT = 0; draw(); },
    update(dt) {
      t += dt; frameT += dt;
      if (scanT >= 0) { scanT += dt; U.uScan.value = Math.min(1, scanT / 0.35); if (scanT > 0.35) { scanT = -1; U.uScan.value = -1; } }
      if (frameT > 1 / 10) { frameT = 0; draw(); } // low frame rate, like a real roadside screen
    },
    dispose() { tex.dispose(); mat.dispose(); mesh.geometry.dispose(); },
  };
}

// ---------------------------------------------------------------- tri-vision face
const PRISMS = 24;
function triFace() {
  const [c, x] = canvas(1024, 768);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; tex.anisotropy = 8;
  const setAds = (ids) => { ids.forEach((id, k) => x.drawImage(adTexture(id).image, 0, k * 256, 1024, 256)); tex.needsUpdate = true; };
  // triangular prism, side faces 0..2 (face 0 toward +Z), width = column width
  const wcol = BW / PRISMS, rad = wcol / Math.sqrt(3);
  const pos = [], nor = [], uv = [], face = [];
  for (let f = 0; f < 3; f++) {
    const a0 = -Math.PI / 2 + Math.PI / 3 + f * (2 * Math.PI / 3) - Math.PI / 3 * 2, a1 = a0 + 2 * Math.PI / 3;
    // vertices of this face (angle around Y measured from +X toward +Z)
    const p0 = [Math.cos(a0) * rad, Math.sin(a0) * rad], p1 = [Math.cos(a1) * rad, Math.sin(a1) * rad];
    const nm = [(p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2], nl = Math.hypot(nm[0], nm[1]);
    const q = [[p1, -BH / 2, 0], [p0, -BH / 2, 1], [p0, BH / 2, 1], [p1, -BH / 2, 0], [p0, BH / 2, 1], [p1, BH / 2, 0]];
    for (const [p, y, u] of q) { pos.push(p[0], y, p[1]); nor.push(nm[0] / nl, 0, nm[1] / nl); uv.push(u, y > 0 ? 1 : 0); face.push(f); }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setAttribute('aFace', new THREE.Float32BufferAttribute(face, 1));
  const col = new Float32Array(PRISMS); for (let i = 0; i < PRISMS; i++) col[i] = i;
  g.setAttribute('aCol', new THREE.InstancedBufferAttribute(col, 1));
  const U = Uni({ uRot: 0, uBright: 0.5 });
  const mat = new THREE.MeshStandardMaterial({ map: tex, emissiveMap: tex, emissive: 0xffffff, emissiveIntensity: 0.5, roughness: 0.5 });
  const aFace = attribute('aFace', 'float'), aCol = attribute('aCol', 'float');
  // cascade: each column turns a little after its neighbour, eased, 120 degrees per step
  const tR = (() => {
    const tStep = tclamp(U.uRot.sub(aCol.mul(0.035)), 0, 1e9);
    const k = floor(tStep), f0 = fract(tStep), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
    const tAng = k.add(f).mul(2.0943951), tc = cos(tAng), ts = sin(tAng);
    return mat3(tc, 0, ts.negate(), 0, 1, 0, ts, 0, tc);
  })();
  const prismUv = varying(vec2(aCol.add(uv().x).div(PRISMS), float(1).sub(aFace.add(1).sub(uv().y).div(3))), 'vTriUv');
  const nObj = varying(tR.mul(normalGeometry), 'vTriN');
  slots(mat, {
    // turn about the prism axis (the instance matrices only translate)
    position: () => positionLocal.add(tR.mul(positionGeometry).sub(positionGeometry)),
    normal: () => normalize(transformNormalToView(nObj)),
    color: () => materialReference('color', 'color').mul(texture(tex, prismUv).rgb),
    emissive: () => materialReference('emissive', 'color').mul(materialReference('emissiveIntensity', 'float')).mul(texture(tex, prismUv).rgb),
  });
  const mesh = new THREE.InstancedMesh(g, mat, PRISMS);
  const m4 = new THREE.Matrix4();
  for (let i = 0; i < PRISMS; i++) mesh.setMatrixAt(i, m4.makeTranslation(-BW / 2 + wcol * (i + 0.5), BY, rad + 0.02)); // clear of the back panel while turning
  mesh.castShadow = true;
  let step = 0, t = 0;
  return {
    mesh, U, mat, setAds,
    update(dt) {
      t += dt;
      // every 4 s the faces turn one step (the turn itself takes ~1.8 s across the cascade)
      if (t > 4) { t = 0; step++; }
      U.uRot.value = step + Math.min(1 + PRISMS * 0.035, t / 1.0);
    },
    dispose() { tex.dispose(); mat.dispose(); g.dispose(); },
  };
}

// ---------------------------------------------------------------- public: createBillboard(material, frameMat, opts)
// material: the poster face (its map / emissiveIntensity are driven by the caller, as before).
// opts.mode: 'poster' | 'led' | 'trivision'. Returns a group with userData.board (the poster mesh)
// and userData.billboard (control: setMode, setAdvert, setFlood, setNight, update, dispose).
export function createBillboard(material, frameMat, opts = {}) {
  const M = materials(), G = structureGeometries();
  const g = new THREE.Group(); g.name = 'billboard';
  const solid = new THREE.Mesh(G.solid, M.solid); solid.castShadow = true; solid.receiveShadow = true;
  const alpha = new THREE.Mesh(G.alpha, M.alpha); alpha.castShadow = true;
  solid.userData.sharedGeo = alpha.userData.sharedGeo = true;
  for (const m of [M.solid, M.alpha]) m.userData.shared = true;
  const board = new THREE.Mesh(new THREE.PlaneGeometry(BW, BH), material);
  board.position.y = BY;
  const PU = patchPoster(material);
  g.add(solid, alpha, board);
  g.userData.board = board;
  let led = null, tri = null, mode = 'poster', advert = 0, flood = true, night = false;
  const ctl = {
    get mode() { return mode; },
    setMode(m) {
      mode = m;
      if (m === 'led' && !led) { led = ledFace(); g.add(led.mesh); led.show(advert); }
      if (m === 'trivision' && !tri) { tri = triFace(); g.add(tri.mesh); tri.setAds([advert, (advert + 2) % AD_COUNT, (advert + 4) % AD_COUNT]); }
      board.visible = m === 'poster';
      if (led) led.mesh.visible = m === 'led';
      if (tri) tri.mesh.visible = m === 'trivision';
    },
    setAdvert(i) { advert = i; led?.show(i); tri?.setAds([i, (i + 2) % AD_COUNT, (i + 4) % AD_COUNT]); },
    setFlood(v) { flood = v; ctl._apply(); },
    setNight(v) { night = v; ctl._apply(); },
    _apply() {
      PU.uFlood.value = flood ? 1 : 0;
      M.solid.emissiveIntensity = flood && night ? 2.5 : 0; // shared: every billboard's lamps follow the time of day
      if (led) led.U.uBright.value = night ? 0.8 : 1.3;
      if (tri) tri.mat.emissiveIntensity = night ? (flood ? 1.0 : 0.15) : 0.3;
    },
    // brightness of the poster face (a power-cycle flicker multiplies it)
    update(dt) { led?.update(dt); tri?.update(dt); },
    dispose() { board.geometry.dispose(); led?.dispose(); tri?.dispose(); },
  };
  g.userData.billboard = ctl;
  ctl.setMode(opts.mode || 'poster');
  void frameMat;
  return g;
}
