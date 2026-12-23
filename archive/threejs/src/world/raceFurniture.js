// Race furniture (RaceRoute and the catalog's RaceFurnitureExhibit share this builder):
// - precast concrete safety barriers (4 m Jersey-profile segments, pins at the joints, chipped
//   red/white paint, lifting slots) or water-filled plastic barriers (choice), instanced
// - tyre walls with a conveyor-belt facing, chevron boards on posts with base plates, a marshal post
//   with a waving flag, traffic cones (instanced)
// - the start line and grid boxes as one decal mesh (worn paint, tyre rubber, grid numbers)
// - retroreflective response: stripes, chevrons and cone bands light up when the viewer sits close to
//   the light source (headlights), and fall off with the observation angle and distance
// - impacts: barrier segments jolt and slide a few cm with dust and concrete chips; cones tip and roll
// Draw calls: barriers (1, either type), tyres, cones, static (boards, posts, belts, marshal), decals,
// flags, debris = 7.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import { PROP_TIME } from './props.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, uv, texture, attribute, varying, uniform, vec2, vec3, vec4, float, sin, abs, pow, dot, length, normalize, Discard, select,
  smoothstep as tsmooth, max as tmax, min as tmin, diffuseColor, materialEmissive, positionLocal, positionGeometry,
  normalGeometry, positionWorld, normalWorld, normalView, positionViewDirection,
} from 'three/tsl';
import { slots, U as Uni, fxOut, spriteGeometry, spriteClip, pointCoord, viewDepth, pxToWorld } from '../core/nodeMat.js';


const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
const tex = (c, srgb = true) => { const t = new THREE.CanvasTexture(c); if (srgb) t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };

// ---------------------------------------------------------------- textures
let TEX = null;
function textures() {
  if (TEX) return TEX;
  const r = mulberry32(61);
  // -- concrete barrier: u = along 4 m, v = around the profile (0 = road-side foot, 1 = far foot)
  const [bc, b] = canvas(1024, 256), [hc, h] = canvas(1024, 256);
  b.fillStyle = '#8d8a84'; b.fillRect(0, 0, 1024, 256);
  for (let i = 0; i < 5000; i++) { b.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},${0.04 + r() * 0.05})`; b.fillRect(r() * 1024, r() * 256, 2, 2); }
  h.fillStyle = '#808080'; h.fillRect(0, 0, 1024, 256);
  // painted band over the sloped faces and the top (v 0.12 .. 0.88): diagonal red/white blocks
  const v0 = 256 * 0.12, v1 = 256 * 0.88;
  b.save(); b.beginPath(); b.rect(0, v0, 1024, v1 - v0); b.clip();
  b.fillStyle = '#ecebe6'; b.fillRect(0, v0, 1024, v1 - v0);
  b.fillStyle = '#c41d1d';
  for (let k = -2; k < 6; k++) { const x0 = k * 256; b.beginPath(); b.moveTo(x0, v1); b.lineTo(x0 + 128, v1); b.lineTo(x0 + 128 + 90, v0); b.lineTo(x0 + 90, v0); b.closePath(); b.fill(); }
  // chips: paint knocked off back to concrete, scuffs (tyre rubber) low on the road side
  for (let i = 0; i < 120; i++) { const x = r() * 1024, y = v0 + r() * (v1 - v0), s = 2 + r() * 9; b.fillStyle = '#8d8a84'; b.beginPath(); b.ellipse(x, y, s, s * (0.4 + r() * 0.6), r() * 3, 0, 6.3); b.fill(); h.fillStyle = '#6a6a6a'; h.beginPath(); h.ellipse(x, y, s, s * 0.6, 0, 0, 6.3); h.fill(); }
  b.restore();
  for (let i = 0; i < 40; i++) { const x = r() * 1024, y = 256 * (0.04 + r() * 0.3), w = 30 + r() * 140; b.fillStyle = `rgba(20,20,20,${0.12 + r() * 0.25})`; b.fillRect(x, y, w, 2 + r() * 5); }
  // lifting slots through the foot (both sides), dark and recessed
  for (const vs of [0.02, 0.94]) for (const u of [0.22, 0.78]) { b.fillStyle = '#1c1b1a'; b.fillRect(u * 1024 - 40, vs * 256, 80, 0.05 * 256); h.fillStyle = '#202020'; h.fillRect(u * 1024 - 40, vs * 256, 80, 0.05 * 256); }
  // joint chamfers at the ends
  b.fillStyle = 'rgba(0,0,0,0.35)'; b.fillRect(0, 0, 6, 256); b.fillRect(1018, 0, 6, 256);
  // -- atlas for boards, posts, belts, cones, tyres, water barriers, marshal post and flags (1024 x 512)
  const [ac, a] = canvas(1024, 512);
  a.fillStyle = '#101010'; a.fillRect(0, 0, 512, 128); // chevron sheeting
  a.fillStyle = '#ffd21a';
  for (let k = 0; k < 4; k++) { const ox = 30 + k * 120; a.beginPath(); a.moveTo(ox, 16); a.lineTo(ox + 40, 16); a.lineTo(ox + 90, 64); a.lineTo(ox + 40, 112); a.lineTo(ox, 112); a.lineTo(ox + 50, 64); a.closePath(); a.fill(); }
  for (let i = 0; i < 300; i++) { a.fillStyle = `rgba(0,0,0,${r() * 0.15})`; a.fillRect(r() * 512, r() * 128, 3, 3); } // grime
  a.strokeStyle = '#b9b9b9'; a.lineWidth = 6; a.strokeRect(3, 3, 506, 122); // aluminium frame edge
  a.fillStyle = '#9a9ea3'; a.fillRect(512, 0, 256, 128); // aluminium back, rivets and cross-braces
  a.fillStyle = '#7f8388'; a.fillRect(512, 54, 256, 20); for (let k = 0; k < 8; k++) { a.fillStyle = '#c8ccd0'; a.beginPath(); a.arc(530 + k * 30, 64, 3, 0, 6.3); a.fill(); }
  a.fillStyle = '#4a4e54'; a.fillRect(768, 0, 256, 64); // frame extrusion
  a.fillStyle = '#9aa0a2'; a.fillRect(768, 64, 256, 64); for (let i = 0; i < 400; i++) { a.fillStyle = `rgba(255,255,255,${r() * 0.12})`; a.fillRect(768 + r() * 256, 64 + r() * 64, 4, 1); } // galvanised post
  a.fillStyle = '#6d7174'; a.fillRect(0, 128, 128, 128); for (const [x, y] of [[16, 144], [112, 144], [16, 240], [112, 240]]) { a.fillStyle = '#2a2c2e'; a.beginPath(); a.arc(x, y, 6, 0, 6.3); a.fill(); } // base plate
  a.fillStyle = '#161616'; a.fillRect(128, 128, 384, 128); for (let y = 132; y < 256; y += 9) { a.fillStyle = '#222'; a.fillRect(128, y, 384, 3); } for (let x = 150; x < 512; x += 60) for (const y of [140, 244]) { a.fillStyle = '#5a5a5a'; a.beginPath(); a.arc(x, y, 4, 0, 6.3); a.fill(); } // belt
  a.fillStyle = '#e8e4dc'; a.fillRect(512, 128, 256, 128); a.fillStyle = '#e2661a'; a.fillRect(512, 128, 256, 40); a.fillRect(512, 216, 256, 40); a.fillStyle = '#1a1a1a'; a.font = 'bold 34px sans-serif'; a.textAlign = 'center'; a.fillText('POST 4', 640, 204); // marshal post
  a.fillStyle = '#5b5f63'; a.fillRect(768, 128, 256, 128); // flag stand
  // cone: u around, v up; white retro band
  a.fillStyle = '#ff5a0a'; a.fillRect(0, 256, 256, 128); a.fillStyle = '#f4f4f0'; a.fillRect(0, 256 + 128 * 0.28, 256, 128 * 0.2); a.fillStyle = '#ff5a0a'; a.fillRect(0, 256 + 128 * 0.33, 256, 4);
  for (let i = 0; i < 80; i++) { a.fillStyle = `rgba(40,30,20,${r() * 0.2})`; a.fillRect(r() * 256, 256 + 80 + r() * 48, 4, 2); }
  a.fillStyle = '#2a2a2a'; a.fillRect(0, 368, 256, 16); // base (dark rubber)
  // tyre: tread (u around, v across) then sidewall
  a.fillStyle = '#1a1a1a'; a.fillRect(256, 256, 256, 128); for (let x = 256; x < 512; x += 10) { a.fillStyle = '#0c0c0c'; a.fillRect(x, 262, 4, 116); }
  a.fillStyle = '#202020'; a.fillRect(512, 256, 256, 128); for (let y = 262; y < 384; y += 14) { a.fillStyle = 'rgba(255,255,255,0.05)'; a.fillRect(512, y, 256, 2); }
  // water barrier: moulded plastic (white, tinted per instance), ribs, a fill cap ring, lugs
  a.fillStyle = '#ecebe8'; a.fillRect(768, 256, 256, 256); for (let x = 790; x < 1024; x += 56) { a.fillStyle = 'rgba(0,0,0,0.12)'; a.fillRect(x, 300, 6, 160); }
  a.fillStyle = 'rgba(0,0,0,0.25)'; a.fillRect(768, 470, 256, 10);
  a.fillStyle = '#d8d6d0'; a.beginPath(); a.ellipse(768 + 256 * 0.25, 256 + 128, 22, 9, 0, 0, 6.3); a.fill(); a.strokeStyle = '#8a8884'; a.lineWidth = 3; a.stroke();
  // flags: yellow, green, chequered (each 128 x 96) at y 384
  a.fillStyle = '#f2d21a'; a.fillRect(0, 400, 128, 96); a.fillStyle = '#1f9a3a'; a.fillRect(128, 400, 128, 96);
  for (let i = 0; i < 8; i++) for (let j = 0; j < 6; j++) { a.fillStyle = (i + j) % 2 ? '#111' : '#f4f4f4'; a.fillRect(256 + i * 16, 400 + j * 16, 16, 16); }
  // -- decals: worn checker line, grid bracket, numbers 1..8, tyre rubber (alpha)
  const [dc, d] = canvas(1024, 512);
  d.clearRect(0, 0, 1024, 512);
  for (let i = 0; i < 32; i++) for (let j = 0; j < 4; j++) { d.fillStyle = (i + j) % 2 ? '#141414' : '#f2f2f2'; d.fillRect(i * 16, j * 16, 16, 16); }
  d.fillStyle = '#ffffff'; d.fillRect(512, 20, 256, 14); d.fillRect(512, 0, 12, 64); d.fillRect(756, 0, 12, 64);
  d.font = 'bold 100px sans-serif'; d.textAlign = 'center'; d.textBaseline = 'middle';
  for (let k = 0; k < 8; k++) { d.fillStyle = '#ffffff'; d.fillText(String(k + 1), 64 + k * 128, 64 + 64 + 6); }
  // paint wear: knock holes out of everything painted
  d.globalCompositeOperation = 'destination-out';
  for (let i = 0; i < 1600; i++) { d.fillStyle = `rgba(0,0,0,${0.3 + r() * 0.7})`; d.fillRect(r() * 1024, r() * 192, 1 + r() * 4, 1 + r() * 3); }
  d.globalCompositeOperation = 'source-over';
  // rubber streaks (black with alpha), v along the track
  for (let i = 0; i < 70; i++) { const x = r() * 1024, w = 6 + r() * 30; const g = d.createLinearGradient(0, 192, 0, 512); const al = 0.15 + r() * 0.35; g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(0.2 + r() * 0.2, `rgba(8,8,8,${al})`); g.addColorStop(1, `rgba(8,8,8,${al * 0.5})`); d.fillStyle = g; d.fillRect(x, 192, w, 320); }
  TEX = { barrier: tex(bc), barrierBump: tex(hc, false), atlas: tex(ac), decals: tex(dc) };
  TEX.barrier.wrapS = THREE.RepeatWrapping;
  TEX.barrierBump.wrapS = THREE.RepeatWrapping;
  return TEX;
}
const AR = {
  chev: [0, 0, 512, 128], alu: [512, 0, 768, 128], frame: [768, 0, 1024, 64], galv: [768, 64, 1024, 128], plate: [0, 128, 128, 256], belt: [128, 128, 512, 256],
  marshal: [512, 128, 768, 256], stand: [768, 128, 1024, 256], cone: [0, 256, 256, 368], coneBase: [0, 368, 256, 384], tread: [256, 256, 512, 384], side: [512, 256, 768, 384],
  water: [768, 256, 1024, 512], flag: [0, 400, 128, 496],
};
const DR = { checker: [0, 0, 512, 64], bracket: [512, 0, 768, 64], num: [0, 64, 128, 192], rubber: [0, 192, 1024, 512] };
const remap = (g, R, W = 1024, H = 512, flipU = false) => { g = g.index ? g.toNonIndexed() : g; const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) { const u = flipU ? 1 - uv.getX(i) : uv.getX(i); uv.setXY(i, (R[0] + u * (R[2] - R[0])) / W, 1 - (R[1] + (1 - uv.getY(i)) * (R[3] - R[1])) / H); } return g; };
// box with a region per face (+x, -x, +y, -y, +z, -z)
function boxR(w, h, d, regs) { const g = new THREE.BoxGeometry(w, h, d).toNonIndexed(); const uv = g.attributes.uv; for (let f = 0; f < 6; f++) { const R = regs[f]; for (let i = f * 6; i < f * 6 + 6; i++) uv.setXY(i, (R[0] + uv.getX(i) * (R[2] - R[0])) / 1024, 1 - (R[1] + (1 - uv.getY(i)) * (R[3] - R[1])) / 512); } return g; }

// ---------------------------------------------------------------- retroreflective shading
// stacks on an emissive node the material already has (e.g. the water barriers' translucency)
function retroShader(m, RU, mode) {
  const prev = m.emissiveNode;
  slots(m, {
    emissive: () => {
      const c = diffuseColor.rgb;
      const rm = mode === 'min' ? tsmooth(0.55, 0.72, tmin(tmin(c.r, c.g), c.b)) : tsmooth(0.45, 0.65, tmax(tmax(c.r, c.g), c.b));
      const toE = RU.uEye.sub(positionWorld), toS = RU.uSrc.sub(positionWorld);
      const obs = dot(normalize(toE), normalize(toS)); // cos of the observation angle
      const ent = tsmooth(0.05, 0.45, abs(dot(normalWorld, normalize(toS)))); // sheeting works up to ~65 deg entrance
      const retro = pow(tmax(obs, 0), 120).mul(ent).div(length(toS).mul(0.02).add(1));
      return (prev || materialEmissive).add(c.mul(rm).mul(retro).mul(RU.uNight).mul(3));
    },
  });
}

// ---------------------------------------------------------------- geometry
function concreteSegment() {
  // Jersey profile (z, y), road side first, over the top to the far foot
  const P = [[0.3, 0], [0.3, 0.08], [0.19, 0.33], [0.085, 0.81], [-0.085, 0.81], [-0.19, 0.33], [-0.3, 0.08], [-0.3, 0]];
  let per = 0; const vs = [0]; for (let k = 1; k < P.length; k++) { per += Math.hypot(P[k][0] - P[k - 1][0], P[k][1] - P[k - 1][1]); vs.push(per); }
  const pos = [], uv = [];
  for (let k = 0; k < P.length - 1; k++) {
    const [z0, y0] = P[k], [z1, y1] = P[k + 1], v0 = vs[k] / per, v1 = vs[k + 1] / per;
    pos.push(-2, y0, z0, 2, y0, z0, 2, y1, z1, -2, y0, z0, 2, y1, z1, -2, y1, z1);
    uv.push(0, v0, 1, v0, 1, v1, 0, v0, 1, v1, 0, v1);
  }
  // end caps (fan), mapped onto plain concrete
  for (const x of [-2, 2]) for (let k = 1; k < P.length - 2; k++) {
    const t = [P[0], P[k], P[k + 1]];
    const o = x > 0 ? t : [t[0], t[2], t[1]];
    for (const [z, y] of o) { pos.push(x, y, z); uv.push(0.98 + z * 0.02, 0.05); }
  }
  let g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.computeVertexNormals();
  // joint pin (open 4-sided)
  const pin = new THREE.CylinderGeometry(0.03, 0.03, 0.16, 4, 1, true).translate(1.98, 0.85, 0).toNonIndexed();
  pin.deleteAttribute('normal'); pin.computeVertexNormals();
  const puv = pin.attributes.uv; for (let i = 0; i < puv.count; i++) puv.setXY(i, 0.99, 0.5);
  g = mergeGeometries([g, pin]);
  return g;
}
function waterSegment() {
  const P = [[0.28, 0], [0.18, 0.84], [0.1, 1.0], [-0.1, 1.0], [-0.18, 0.84], [-0.28, 0]];
  const pos = [], uv = [];
  let per = 0; const vs = [0]; for (let k = 1; k < P.length; k++) { per += Math.hypot(P[k][0] - P[k - 1][0], P[k][1] - P[k - 1][1]); vs.push(per); }
  for (let k = 0; k < P.length - 1; k++) {
    const [z0, y0] = P[k], [z1, y1] = P[k + 1], v0 = vs[k] / per, v1 = vs[k + 1] / per;
    pos.push(-0.98, y0, z0, 0.98, y0, z0, 0.98, y1, z1, -0.98, y0, z0, 0.98, y1, z1, -0.98, y1, z1);
    uv.push(0, v0, 1, v0, 1, v1, 0, v0, 1, v1, 0, v1);
  }
  for (const x of [-0.98, 0.98]) for (let k = 1; k < P.length - 2; k++) { const t = [P[0], P[k], P[k + 1]]; for (const [z, y] of (x > 0 ? t : [t[0], t[2], t[1]])) { pos.push(x, y, z); uv.push(0.5, 0.1); } }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.computeVertexNormals();
  return remap(g, AR.water); // the fill cap is painted on the top face
}
function tyreGeo() {
  const outer = remap(new THREE.CylinderGeometry(0.31, 0.31, 0.25, 8, 1, true), AR.tread);
  const inner = remap(new THREE.CylinderGeometry(0.19, 0.19, 0.25, 8, 1, true).scale(-1, 1, 1), AR.side);
  const top = remap(new THREE.RingGeometry(0.19, 0.31, 8, 1).rotateX(-Math.PI / 2).translate(0, 0.125, 0), AR.side);
  for (const g of [outer, inner, top]) { g.deleteAttribute('normal'); }
  const g = mergeGeometries([outer, inner, top]); g.computeVertexNormals();
  return g.translate(0, 0.125, 0);
}
function coneGeo() {
  const body = remap(new THREE.CylinderGeometry(0.025, 0.13, 0.66, 8, 1, true), AR.cone).translate(0, 0.36, 0);
  const base = boxR(0.38, 0.03, 0.38, Array(6).fill(AR.coneBase)).translate(0, 0.015, 0);
  body.deleteAttribute('normal'); body.computeVertexNormals();
  return mergeGeometries([body, base]);
}

// ---------------------------------------------------------------- builder
// opts: barriers [{x,y,z,len,alongZ}], chevrons [{x,y,z,yaw,w,right}], tyreWalls [{x,y,z,yaw,len,rows}],
// cones [{x,y,z}], marshals [{x,y,z,yaw}], start {x,y,z,yaw,width, slots:[{x,y,z,yaw}], numbers:[{x,y,z,yaw}], rubber:[{x,y,z,yaw,len}]}
export function createRaceFurniture(opts) {
  const T = textures();
  const RU = Uni({ uEye: new THREE.Vector3(), uSrc: new THREE.Vector3(), uNight: 0 });
  const group = new THREE.Group(); group.name = 'race-furniture';
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), p = new THREE.Vector3(), s = new THREE.Vector3(1, 1, 1), up = new THREE.Vector3(0, 1, 0);
  const disposables = [];
  // ---- barrier segments (4 m concrete or 2 m water-filled), fitted to each barrier line
  const segs = { concrete: [], water: [] };
  (opts.barriers || []).forEach((b, line) => {
    for (const [type, L] of [['concrete', 4], ['water', 2]]) {
      const n = Math.max(1, Math.round(b.len / L)), l = b.len / n;
      for (let k = 0; k < n; k++) {
        const t = -b.len / 2 + l * (k + 0.5);
        segs[type].push({ x: b.alongZ ? b.x : b.x + t, y: b.y, z: b.alongZ ? b.z + t : b.z, yaw: b.alongZ ? Math.PI / 2 : 0, sx: l / L, slide: new THREE.Vector2(), jolt: -1, dir: new THREE.Vector2(), line });
      }
    }
  });
  const bMats = [], bMeshes = {};
  for (const type of ['concrete', 'water']) {
    const geo = type === 'concrete' ? concreteSegment() : waterSegment();
    const mat = type === 'concrete'
      ? new THREE.MeshStandardMaterial({ map: T.barrier, bumpMap: T.barrierBump, bumpScale: 2, roughness: 0.85, name: 'barrier-concrete' })
      : new THREE.MeshStandardMaterial({ map: T.atlas, roughness: 0.45, name: 'barrier-water' });
    if (type === 'water') {
      // a little translucency: light through the thin plastic at grazing angles
      slots(mat, { emissive: () => materialEmissive.add(diffuseColor.rgb.mul(0.12).mul(float(1).sub(abs(dot(normalView, positionViewDirection))))) });
    }
    retroShader(mat, RU, 'max');
    const list = segs[type];
    const mesh = new THREE.InstancedMesh(geo, mat, Math.max(1, list.length));
    mesh.count = list.length; mesh.castShadow = mesh.receiveShadow = true; mesh.name = 'barriers-' + type;
    list.forEach((sg, i) => { sg.i = i; m4.compose(p.set(sg.x, sg.y, sg.z), q.setFromAxisAngle(up, sg.yaw), s.set(sg.sx, 1, 1)); mesh.setMatrixAt(i, m4); if (type === 'water') mesh.setColorAt(i, new THREE.Color(i % 2 ? 0xf0f0ec : 0xd42222)); });
    mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    group.add(mesh); bMeshes[type] = mesh; bMats.push(mat); disposables.push(geo, mat);
  }
  // ---- tyre walls (tyres lie flat, stacked in columns), the belt goes into the static mesh
  const tyres = [];
  for (const w of opts.tyreWalls || []) {
    const n = Math.max(1, Math.floor(w.len / 0.64)), ca = Math.cos(w.yaw), sa = Math.sin(w.yaw);
    for (let c = 0; c < n; c++) for (let rr = 0; rr < (w.rows || 2); rr++) {
      const t = -((n - 1) * 0.64) / 2 + c * 0.64;
      tyres.push([w.x + ca * t, w.y + rr * 0.25, w.z - sa * t, (c * 7 + rr * 3) % 6]);
    }
  }
  const tg = tyreGeo(), tm = new THREE.MeshStandardMaterial({ map: T.atlas, roughness: 0.9, name: 'tyres' });
  const tyreMesh = new THREE.InstancedMesh(tg, tm, Math.max(1, tyres.length));
  tyreMesh.count = tyres.length; tyreMesh.castShadow = tyreMesh.receiveShadow = true; tyreMesh.name = 'tyre-walls';
  tyres.forEach(([x, y, z, a], i) => { m4.compose(p.set(x, y, z), q.setFromAxisAngle(up, a), s.set(1, 1, 1)); tyreMesh.setMatrixAt(i, m4); });
  group.add(tyreMesh); disposables.push(tg, tm);
  // ---- cones
  const cones = (opts.cones || []).map((c, i) => ({ i, x: c.x, y: c.y, z: c.z, home: [c.x, c.z], yaw: (i * 1.7) % 6.28, tip: 0, tipYaw: 0, vx: 0, vz: 0, spin: 0, roll: 0, t: -1 }));
  const cg = coneGeo(), cm = new THREE.MeshStandardMaterial({ map: T.atlas, roughness: 0.55, name: 'cones' });
  retroShader(cm, RU, 'min');
  const coneMesh = new THREE.InstancedMesh(cg, cm, Math.max(1, cones.length));
  coneMesh.count = cones.length; coneMesh.castShadow = true; coneMesh.name = 'cones'; coneMesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
  const coneMatrix = (c) => {
    // tip about a horizontal axis through the base edge, then roll around the cone's own axis
    const qy = new THREE.Quaternion().setFromAxisAngle(up, c.tipYaw);
    const qt = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), c.tip);
    const qr = new THREE.Quaternion().setFromAxisAngle(up, c.yaw + c.roll);
    q.copy(qy).multiply(qt).multiply(qr);
    const lift = Math.sin(c.tip) * 0.13; // lying on its side, the cone rests on its flank
    m4.compose(p.set(c.x, c.y + lift * 0.9, c.z), q, s.set(1, 1, 1));
    coneMesh.setMatrixAt(c.i, m4);
  };
  cones.forEach(coneMatrix);
  group.add(coneMesh); disposables.push(cg, cm);
  // ---- static: chevron boards, posts, base plates, tyre-wall belts, marshal posts and flag stands
  const parts = [];
  for (const c of opts.chevrons || []) {
    const n = Math.max(1, Math.round(c.w / 4)), bw = c.w / n, H = 1.0, ca = Math.cos(c.yaw), sa = Math.sin(c.yaw);
    for (let k = 0; k < n; k++) {
      const t = -c.w / 2 + bw * (k + 0.5);
      const bx = c.x + ca * t, bz = c.z - sa * t;
      // board: chevron sheeting on the front (+z), aluminium back, frame edges
      const board = boxR(bw - 0.08, H, 0.05, [AR.frame, AR.frame, AR.frame, AR.frame, c.right ? AR.chev : [AR.chev[2], AR.chev[1], AR.chev[0], AR.chev[3]], AR.alu]);
      parts.push(board.translate(0, 1.55, 0).rotateY(c.yaw).translate(bx, c.y, bz));
      for (const sd of [-1, 1]) {
        const px = bx + ca * sd * (bw / 2 - 0.35), pz = bz - sa * sd * (bw / 2 - 0.35);
        const post = remap(new THREE.CylinderGeometry(0.045, 0.045, 2.0, 6, 1, true), AR.galv); post.deleteAttribute('normal'); post.computeVertexNormals();
        parts.push(post.translate(px - sa * 0.06, c.y + 1.0, pz - ca * 0.06));
        parts.push(boxR(0.3, 0.02, 0.3, Array(6).fill(AR.plate)).rotateY(c.yaw).translate(px, c.y + 0.01, pz));
      }
    }
  }
  for (const w of opts.tyreWalls || []) {
    const rows = w.rows || 2, H = rows * 0.25 + 0.06, n = Math.max(1, Math.floor(w.len / 0.64)), L = n * 0.64 + 0.1;
    const belt = boxR(L, H, 0.03, [AR.belt, AR.belt, AR.belt, AR.belt, AR.belt, AR.belt]);
    parts.push(belt.translate(0, H / 2 + 0.02, 0.33).rotateY(w.yaw).translate(w.x, w.y, w.z));
  }
  for (const mk of opts.marshals || []) {
    parts.push(boxR(0.9, 1.1, 0.7, [AR.marshal, AR.marshal, AR.stand, AR.stand, AR.marshal, AR.marshal]).translate(0, 0.55, 0).rotateY(mk.yaw).translate(mk.x, mk.y, mk.z));
    const pole = remap(new THREE.CylinderGeometry(0.025, 0.025, 1.6, 6, 1, true), AR.stand); pole.deleteAttribute('normal'); pole.computeVertexNormals();
    parts.push(pole.translate(0.38, 1.9, 0.28).rotateY(mk.yaw).translate(mk.x, mk.y, mk.z));
  }
  let staticMesh = null;
  if (parts.length) {
    for (const g of parts) if (!g.attributes.normal) g.computeVertexNormals();
    const geo = mergeGeometries(parts.map((g) => (g.index ? g.toNonIndexed() : g))); parts.forEach((g) => g.dispose());
    const mat = new THREE.MeshStandardMaterial({ map: T.atlas, roughness: 0.55, metalness: 0.2, name: 'race-static' });
    retroShader(mat, RU, 'max');
    staticMesh = new THREE.Mesh(geo, mat); staticMesh.castShadow = staticMesh.receiveShadow = true; staticMesh.name = 'race-static';
    group.add(staticMesh); disposables.push(geo, mat);
  }
  // ---- flags on the marshal posts (vertex-shader wave), one draw
  const FU = Uni({ uFlag: 1 });
  FU.uTime = PROP_TIME;
  let flagMesh = null;
  if ((opts.marshals || []).length) {
    const fl = opts.marshals.map((mk) => {
      const g = new THREE.PlaneGeometry(0.72, 0.5, 6, 3).translate(0.36, 0, 0);
      const u = new Float32Array(g.attributes.position.count); for (let i = 0; i < u.length; i++) u[i] = g.attributes.position.getX(i) / 0.72;
      g.setAttribute('aU', new THREE.BufferAttribute(u, 1));
      return remap(g, AR.flag).rotateY(mk.yaw).translate(...new THREE.Vector3(0.38, 2.45, 0.28).applyAxisAngle(up, mk.yaw).add(new THREE.Vector3(mk.x, mk.y, mk.z)).toArray());
    });
    const geo = mergeGeometries(fl); fl.forEach((g) => g.dispose());
    const mat = new THREE.MeshStandardMaterial({ map: T.atlas, side: THREE.DoubleSide, roughness: 0.8, name: 'flags' });
    const aU = attribute('aU', 'float');
    slots(mat, {
      position: () => {
        const ph = PROP_TIME.mul(7).sub(aU.mul(6)).add(positionGeometry.y.mul(2));
        return positionLocal.add(normalGeometry.mul(sin(ph)).mul(0.09).mul(aU))
          .sub(vec3(0, aU.mul(aU).mul(0.06).mul(sin(PROP_TIME.mul(1.3)).mul(0.4).add(1)), 0));
      },
      color: () => vec4(texture(T.atlas, uv().add(vec2(FU.uFlag.mul(0.125), 0))).rgb, 1),
    });
    flagMesh = new THREE.Mesh(geo, mat); flagMesh.castShadow = true; flagMesh.name = 'flags';
    group.add(flagMesh); disposables.push(geo, mat);
  }
  // ---- start line, grid boxes, numbers, rubber: one decal mesh
  let decals = null;
  if (opts.start) {
    const S = opts.start, dp = [];
    const quad = (w, l, R, x, y, z, yaw, rot = 0) => {
      const g = new THREE.PlaneGeometry(w, l).rotateX(-Math.PI / 2);
      return remap(g, R, 1024, 512).rotateY(yaw + rot).translate(x, y + 0.035, z);
    };
    // chequered line: two halves so the checks stay square on wide roads
    const halves = Math.max(1, Math.round(S.width / 8));
    for (let k = 0; k < halves; k++) { const t = -S.width / 2 + (S.width / halves) * (k + 0.5); dp.push(quad(S.width / halves, 1.0, DR.checker, S.x + Math.cos(S.yaw) * t, S.y, S.z - Math.sin(S.yaw) * t, S.yaw)); }
    for (const sl of S.slots || []) dp.push(quad(3.2, 0.8, DR.bracket, sl.x, sl.y, sl.z, sl.yaw));
    (S.numbers || []).forEach((nm, k) => dp.push(quad(1.1, 1.1, [DR.num[0] + (k % 8) * 128, DR.num[1], DR.num[0] + (k % 8) * 128 + 128, DR.num[3]], nm.x, nm.y, nm.z, nm.yaw, Math.PI)));
    for (const rb of S.rubber || []) dp.push(quad(0.42, rb.len, [rb.r0 ?? 0, DR.rubber[1], (rb.r0 ?? 0) + 96, DR.rubber[3]], rb.x, rb.y - 0.002, rb.z, rb.yaw));
    const geo = mergeGeometries(dp); dp.forEach((g) => g.dispose());
    const mat = new THREE.MeshStandardMaterial({ map: T.decals, transparent: true, depthWrite: false, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -3, name: 'race-decals' });
    decals = new THREE.Mesh(geo, mat); decals.receiveShadow = true; decals.name = 'grid-decals'; decals.renderOrder = 1;
    group.add(decals); disposables.push(geo, mat);
  }
  // ---- debris: dust puffs and concrete chips (one Points draw, recycled pool)
  const N = 72, dPos = new Float32Array(N * 3), dCol = new Float32Array(N * 4), dSize = new Float32Array(N);
  const parts2 = Array.from({ length: N }, () => ({ life: 0, max: 1, v: new THREE.Vector3(), p: new THREE.Vector3(), chip: false }));
  const dg = new THREE.BufferGeometry();
  dg.setAttribute('position', new THREE.BufferAttribute(dPos, 3).setUsage(THREE.DynamicDrawUsage));
  dg.setAttribute('aCol', new THREE.BufferAttribute(dCol, 4).setUsage(THREE.DynamicDrawUsage));
  dg.setAttribute('aSize', new THREE.BufferAttribute(dSize, 1).setUsage(THREE.DynamicDrawUsage));
  spriteGeometry(dg);
  const dm = new NodeMaterial();
  dm.transparent = true; dm.depthWrite = false;
  {
    const aCol = attribute('aCol', 'vec4'), aSize = attribute('aSize', 'float'), pos = attribute('position', 'vec3');
    const depth = viewDepth(pos);
    // was aSize * 300 / depth pixels
    dm.vertexNode = spriteClip(pos, pxToWorld(aSize.mul(300).div(tmax(0.5, depth)), depth), { visible: aSize.greaterThan(0) });
    dm.fragmentNode = Fn(() => {
      const r = length(pointCoord.sub(0.5)).mul(2), chip = aCol.a.lessThan(0);
      Discard(chip.and(r.greaterThan(0.8)));
      return select(chip, vec4(aCol.rgb, 1), vec4(aCol.rgb, aCol.a.mul(tsmooth(1, 0.2, r))));
    })();
    fxOut(dm);
  }
  const debris = new THREE.Mesh(dg, dm); debris.frustumCulled = false; debris.name = 'debris'; debris.renderOrder = 3; debris.userData.noShadow = true;
  group.add(debris); disposables.push(dg, dm);
  let dNext = 0;
  const spawn = (x, y, z, nx, nz, strength, kind) => {
    const n = Math.round(8 + strength * 10);
    for (let k = 0; k < n; k++) {
      const P = parts2[dNext]; dNext = (dNext + 1) % N;
      const chip = kind === 'concrete' ? k % 3 === 0 : false;
      P.chip = chip; P.p.set(x + (Math.random() - 0.5) * 0.6, y + 0.2 + Math.random() * 0.5, z + (Math.random() - 0.5) * 0.6);
      const sp = chip ? 2 + Math.random() * 3 : 0.4 + Math.random() * 0.8;
      P.v.set(nx * sp + (Math.random() - 0.5) * sp, chip ? 1.5 + Math.random() * 2.5 : 0.3 + Math.random() * 0.6, nz * sp + (Math.random() - 0.5) * sp);
      P.life = P.max = chip ? 1.2 + Math.random() : 1.4 + Math.random() * 1.2;
    }
  };

  let type = opts.type || 'concrete';
  const setType = (t) => { type = t; bMeshes.concrete.visible = t === 'concrete' && segs.concrete.length > 0; bMeshes.water.visible = t === 'water' && segs.water.length > 0; };
  setType(type);
  const segMatrix = (sg, mesh, extra) => {
    m4.compose(p.set(sg.x + sg.slide.x + extra.x, sg.y + extra.y, sg.z + sg.slide.y + extra.z), q.setFromAxisAngle(up, sg.yaw + extra.r), s.set(sg.sx, 1, 1));
    mesh.setMatrixAt(sg.i, m4);
  };
  const ZERO = { x: 0, y: 0, z: 0, r: 0 };
  const activeSegs = new Set(), activeCones = new Set();
  const hitSeg = (sg, nx, nz, strength) => {
    if (sg.jolt >= 0 && sg.jolt < 0.25) return;
    const slide = Math.min(0.06, 0.012 * strength) * (type === 'water' ? 2.5 : 1);
    if (sg.slide.length() < 0.25) sg.slide.x += nx * slide, sg.slide.y += nz * slide;
    sg.dir.set(nx, nz); sg.jolt = 0; sg.str = Math.min(1.5, strength * 0.15); activeSegs.add(sg);
    spawn(sg.x, sg.y, sg.z, nx, nz, Math.min(1.5, strength * 0.15), type);
  };
  const hitCone = (c, vx, vz) => {
    const sp = Math.hypot(vx, vz); if (sp < 0.5 || c.t >= 0 && c.t < 0.6) return;
    c.vx = vx * 0.7 + (Math.random() - 0.5) * 2; c.vz = vz * 0.7 + (Math.random() - 0.5) * 2; c.tipYaw = Math.atan2(vx, vz); c.t = 0; c.spin = (Math.random() - 0.5) * 8; activeCones.add(c);
  };
  const ctl = {
    group, RU, FU, segs, cones, bMeshes,
    get type() { return type; },
    setType,
    setNight(n) { RU.uNight.value = n ? 1 : 0; },
    setFlag(i) { FU.uFlag.value = i; },
    // hide the street closures (keep start line decals): after the race
    setClosed(on) { for (const m of [bMeshes.concrete, bMeshes.water, tyreMesh, coneMesh]) m.visible = on; if (on) setType(type); },
    // index of the barrier line, side the hit comes from, strength (m/s of the car)
    hitBarrier(line, nx, nz, strength) { for (const sg of segs[type]) if (sg.line === line) { hitSeg(sg, nx, nz, strength); } },
    hitConeAt(i, vx, vz) { hitCone(cones[i], vx, vz); },
    reset() {
      for (const t of ['concrete', 'water']) for (const sg of segs[t]) { sg.slide.set(0, 0); sg.jolt = -1; segMatrix(sg, bMeshes[t], ZERO); }
      bMeshes.concrete.instanceMatrix.needsUpdate = bMeshes.water.instanceMatrix.needsUpdate = true;
      for (const c of cones) { c.x = c.home[0]; c.z = c.home[1]; c.tip = 0; c.roll = 0; c.t = -1; coneMatrix(c); }
      coneMesh.instanceMatrix.needsUpdate = true;
    },
    // cars: [{pos, vel}], eye: camera position, src: headlight position
    update(dt, cars = [], eye = null, src = null) {
      if (eye) RU.uEye.value.copy(eye);
      if (src) RU.uSrc.value.copy(src); else if (eye) RU.uSrc.value.copy(eye).y -= 1.2;
      // contacts
      if (bMeshes.concrete.visible || bMeshes.water.visible) for (const car of cars) {
        const v = car.vel, sp = Math.hypot(v.x, v.z); if (sp < 3) continue;
        for (const sg of segs[type]) {
          const L = (type === 'concrete' ? 2 : 1) * sg.sx, along = sg.yaw ? [0, 1] : [1, 0];
          const dx = car.pos.x - (sg.x + sg.slide.x), dz = car.pos.z - (sg.z + sg.slide.y);
          const a = dx * along[0] + dz * along[1], lat = dx * along[1] - dz * along[0];
          if (Math.abs(a) < L + 0.4 && Math.abs(lat) < 1.45) { const sgn = Math.sign(lat) || 1; hitSeg(sg, -along[1] * sgn, along[0] * sgn, sp); }
        }
        if (coneMesh.visible) for (const c of cones) if ((car.pos.x - c.x) ** 2 + (car.pos.z - c.z) ** 2 < 1.6) hitCone(c, v.x, v.z);
      }
      // barrier jolts
      for (const sg of activeSegs) {
        sg.jolt += dt;
        const k = Math.exp(-sg.jolt * 9) * sg.str, mesh = bMeshes[type];
        segMatrix(sg, mesh, { x: sg.dir.x * Math.sin(sg.jolt * 55) * 0.02 * k, y: Math.abs(Math.sin(sg.jolt * 40)) * 0.015 * k, z: sg.dir.y * Math.sin(sg.jolt * 55) * 0.02 * k, r: Math.sin(sg.jolt * 47) * 0.01 * k });
        mesh.instanceMatrix.needsUpdate = true;
        if (sg.jolt > 0.6) { segMatrix(sg, mesh, ZERO); activeSegs.delete(sg); }
      }
      // cones: tip over, slide and roll on their side
      for (const c of activeCones) {
        c.t += dt;
        c.tip = Math.min(1.38, c.tip + dt * 6);
        c.x += c.vx * dt; c.z += c.vz * dt;
        const f = Math.exp(-dt * 2.2); c.vx *= f; c.vz *= f; c.spin *= Math.exp(-dt * 0.8);
        c.tipYaw += c.spin * dt * 0.3; // lying cones roll in an arc around their tip
        c.roll += (Math.hypot(c.vx, c.vz) / 0.1) * dt + c.spin * dt;
        coneMatrix(c);
        if (c.t > 5 && Math.hypot(c.vx, c.vz) < 0.05) activeCones.delete(c);
      }
      if (activeCones.size) coneMesh.instanceMatrix.needsUpdate = true;
      // debris
      let any = false;
      for (let i = 0; i < N; i++) {
        const P = parts2[i];
        if (P.life <= 0) { dSize[i] = 0; continue; }
        any = true; P.life -= dt;
        if (P.chip) { P.v.y -= 9.8 * dt; if (P.p.y < 0.03 && P.v.y < 0) { P.v.y *= -0.3; P.v.x *= 0.5; P.v.z *= 0.5; P.p.y = 0.03; } }
        else { P.v.multiplyScalar(Math.exp(-dt * 1.5)); P.v.y += dt * 0.15; }
        P.p.addScaledVector(P.v, dt);
        const t = 1 - P.life / P.max;
        dPos.set([P.p.x, P.p.y, P.p.z], i * 3);
        if (P.chip) { dCol.set([0.55, 0.53, 0.5, -1], i * 4); dSize[i] = 0.05; }
        else { dCol.set([0.62, 0.58, 0.52, 0.45 * (1 - t)], i * 4); dSize[i] = 0.35 + t * 1.2; }
      }
      if (any || this._wasAny) { dg.attributes.position.needsUpdate = dg.attributes.aCol.needsUpdate = dg.attributes.aSize.needsUpdate = true; }
      this._wasAny = any;
    },
    dispose() { disposables.forEach((d) => d.dispose()); },
  };
  return ctl;
}
