// City buildings. A building is still four textured walls (one merged mesh per style), but the facade
// shader fakes a 3D room behind every window (interior mapping: a ray-box intersection against a room
// atlas), adds frames, sills, dirt streaks, brick mortar and glass-panel normal variation, a storefront
// band with shop interiors and glowing signs, and turns room lights on through the evening. A few cheap
// props per building (parapet and cornice, AC units, water tanks, a fire escape, awnings) go into one
// alpha-tested mesh; extractor fans are instanced and spin in the vertex shader; aviation beacons are
// glow sprites with a flashing pattern. The distant skyline ring keeps the plain facade (no rooms).
import * as THREE from 'three';
import { facadeTextures, FACADE_TILE, roofTexture, mulberry32 } from '../core/textures.js';
import { markReflective } from '../core/TracedLighting.js';
import { PROP_TIME } from './props.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, If, uv, texture, attribute, varying, vec2, vec3, vec4, float, mat2, fract, sin, cos, dot, floor, cross, normalize, length, abs,
  sign, pow, mix, select, step as tstep, smoothstep as tsmooth, clamp as tclamp, min as tmin, max as tmax, dFdx, dFdy, Discard,
  materialColor, materialRoughness, materialNormal, materialEmissive, positionLocal, positionGeometry, positionWorld, positionView,
  normalWorldGeometry, cameraPosition, cameraViewMatrix, instanceIndex,
} from 'three/tsl';
import { slots, U as Uni, fxOut, spriteGeometry, spriteClip, pointCoord, viewDepth, pxToWorld } from '../core/nodeMat.js';

const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };

// window sizes as drawn by facadeTextures (fraction of a 3.5 m cell) and the wall colour
export const STYLE = {
  glass: { i: 0, winW: 0.94, winH: 0.88, wall: '#3b4450', frame: '#23272c' },
  office: { i: 1, winW: 0.62, winH: 0.6, wall: '#9a958c', frame: '#3a3d42' },
  brick: { i: 2, winW: 0.46, winH: 0.58, wall: '#6e3d2e', frame: '#e6e2d8' },
  modern: { i: 3, winW: 0.84, winH: 0.42, wall: '#d8d6d0', frame: '#2b2e33' },
};

// ---------------------------------------------------------------- room atlas: 4 back walls / 4 furniture cut-outs
let ROOMS = null;
function roomAtlas() {
  if (ROOMS) return ROOMS;
  const [c, x] = canvas(1024, 512), r = mulberry32(77);
  const walls = ['#d9d5c9', '#c8a47e', '#a3b3c4', '#ece8de'];
  for (let v = 0; v < 4; v++) {
    const X = v * 256;
    x.fillStyle = walls[v]; x.fillRect(X, 0, 256, 256);
    const g = x.createLinearGradient(0, 0, 0, 256); g.addColorStop(0, 'rgba(0,0,0,0.12)'); g.addColorStop(0.5, 'rgba(0,0,0,0)'); x.fillStyle = g; x.fillRect(X, 0, 256, 256);
    x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(X, 244, 256, 12); // skirting
    if (v === 0) { // office: whiteboard, pinboard, doorway
      x.fillStyle = '#8a8d90'; x.fillRect(X + 28, 58, 128, 78); x.fillStyle = '#f4f4f2'; x.fillRect(X + 32, 62, 120, 70);
      x.strokeStyle = '#2a5ab0'; x.lineWidth = 2; x.beginPath(); x.moveTo(X + 44, 80); x.lineTo(X + 100, 84); x.moveTo(X + 44, 96); x.lineTo(X + 120, 92); x.stroke();
      x.fillStyle = '#b08a5a'; x.fillRect(X + 40, 150, 60, 40);
      x.fillStyle = '#3a3226'; x.fillRect(X + 188, 96, 50, 148); x.fillStyle = '#c9c4b8'; x.fillRect(X + 230, 170, 4, 8);
    } else if (v === 1) { // living room: bookshelf and a painting
      x.fillStyle = '#5a3d26'; x.fillRect(X + 12, 70, 62, 174);
      for (let s = 0; s < 5; s++) for (let b = 0; b < 8; b++) { x.fillStyle = `hsl(${r() * 360},45%,${30 + r() * 30}%)`; x.fillRect(X + 15 + b * 7, 76 + s * 34, 6, 26 + r() * 4); }
      x.fillStyle = '#2b2420'; x.fillRect(X + 100, 56, 104, 72);
      const pg = x.createLinearGradient(X + 104, 60, X + 200, 124); pg.addColorStop(0, '#e0b040'); pg.addColorStop(0.5, '#c04a30'); pg.addColorStop(1, '#2a5a8a'); x.fillStyle = pg; x.fillRect(X + 104, 60, 96, 64);
    } else if (v === 2) { // bedroom: wardrobe and a mirror
      x.fillStyle = '#7a5434'; x.fillRect(X + 150, 60, 92, 184); x.fillStyle = '#5e3f26'; x.fillRect(X + 195, 60, 3, 184);
      x.fillStyle = '#c8d4dc'; x.fillRect(X + 40, 70, 50, 70); x.strokeStyle = '#8a6a40'; x.lineWidth = 4; x.strokeRect(X + 40, 70, 50, 70);
    } else { // shop: shelves with products
      for (let s = 0; s < 5; s++) {
        x.fillStyle = '#6a6c70'; x.fillRect(X + 6, 40 + s * 42, 244, 5);
        for (let k = 0; k < 14; k++) { x.fillStyle = `hsl(${r() * 360},65%,${40 + r() * 25}%)`; const hh = 14 + r() * 20; x.fillRect(X + 10 + k * 17, 40 + s * 42 - hh, 13, hh); }
      }
    }
  }
  // furniture cut-outs (transparent background), floor = bottom of the region
  const F = 512;
  // desk, monitor, chair
  x.fillStyle = '#4a3a2c'; x.fillRect(30, F - 92, 170, 10); x.fillRect(36, F - 82, 8, 82); x.fillRect(186, F - 82, 8, 82);
  x.fillStyle = '#16181b'; x.fillRect(84, F - 140, 64, 44); x.fillRect(112, F - 96, 8, 6); x.fillStyle = '#7fb0e8'; x.fillRect(88, F - 136, 56, 36);
  x.fillStyle = '#202224'; x.fillRect(150, F - 120, 40, 50); x.fillRect(146, F - 72, 48, 10); x.fillRect(166, F - 62, 6, 50); x.fillRect(150, F - 14, 40, 6);
  // sofa and floor lamp
  x.fillStyle = '#3f5a7a'; x.beginPath(); x.roundRect(256 + 30, F - 100, 180, 60, 14); x.fill(); x.fillRect(256 + 30, F - 60, 180, 44);
  x.fillStyle = '#2d4058'; x.fillRect(256 + 40, F - 16, 10, 16); x.fillRect(256 + 200, F - 16, 10, 16);
  x.fillStyle = '#2a2a2a'; x.fillRect(256 + 228, F - 170, 4, 170); x.fillStyle = '#f2e2b0'; x.beginPath(); x.moveTo(256 + 214, F - 168); x.lineTo(256 + 246, F - 168); x.lineTo(256 + 238, F - 196); x.lineTo(256 + 222, F - 196); x.fill();
  // bed and a plant
  x.fillStyle = '#e8e4dc'; x.fillRect(512 + 16, F - 70, 150, 40); x.fillStyle = '#8a3a3a'; x.fillRect(512 + 60, F - 62, 106, 32); x.fillStyle = '#5a4030'; x.fillRect(512 + 10, F - 110, 10, 110); x.fillRect(512 + 16, F - 30, 150, 30);
  x.fillStyle = '#8a5a3a'; x.fillRect(512 + 196, F - 40, 36, 40);
  for (let k = 0; k < 9; k++) { x.fillStyle = k % 2 ? '#2e6a2e' : '#3d8a3a'; x.beginPath(); x.ellipse(512 + 214 + (r() - 0.5) * 40, F - 60 - r() * 60, 14, 22, r() * 2, 0, 6.3); x.fill(); }
  // shop counter and a clothes rail
  x.fillStyle = '#2c2e32'; x.fillRect(768 + 24, F - 80, 100, 80); x.fillStyle = '#c84030'; x.fillRect(768 + 24, F - 84, 100, 6);
  x.fillStyle = '#9a9ca0'; x.fillRect(768 + 150, F - 150, 90, 4); x.fillRect(768 + 152, F - 150, 4, 150); x.fillRect(768 + 234, F - 150, 4, 150);
  for (let k = 0; k < 8; k++) { x.fillStyle = `hsl(${r() * 360},55%,45%)`; x.fillRect(768 + 158 + k * 10, F - 146, 9, 60 + r() * 20); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  ROOMS = t;
  return t;
}

// ---------------------------------------------------------------- facade material (TSL)
const bHs = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
// horizontal faces have no wall tangent
const bTan = (n) => { const c = cross(vec3(0, 1, 0), n); return select(dot(c, c).greaterThan(1e-6), normalize(c), vec3(1, 0, 0)); };
const bNs = (p) => {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  return mix(mix(bHs(i), bHs(i.add(vec2(1, 0))), f.x), mix(bHs(i.add(vec2(0, 1))), bHs(i.add(vec2(1, 1))), f.x), f.y);
};
// bump a view-space normal by a procedural height (screen-space derivatives)
const bumpNormal = (n, h) => {
  const dpx = dFdx(positionView), dpy = dFdy(positionView), dhx = dFdx(h), dhy = dFdy(h);
  const r1 = cross(dpy, n), r2 = cross(n, dpx), det = dot(dpx, r1);
  return normalize(abs(det).mul(n).sub(sign(det).mul(dhx.mul(r1).add(dhy.mul(r2)))));
};
// the room behind an opening: f = position in the opening (0..1), rd = ray in room units (z into the room, depth 1)
function bRoom(room, f, rd0, kind, id) {
  const rd = vec3(select(abs(rd0.x).lessThan(1e-4), float(1e-4), rd0.x), select(abs(rd0.y).lessThan(1e-4), float(1e-4), rd0.y), tmax(rd0.z, 1e-4)).toVar();
  const ro = vec3(f, 0);
  const tb = tstep(0, rd).sub(ro).div(rd).toVar();
  const t = tmin(tmin(tb.x, tb.y), tb.z).toVar();
  const hp = ro.add(rd.mul(t)).toVar();
  const hz = hp.z.toVar();
  const wallC = mix(vec3(0.82, 0.79, 0.72), vec3(bHs(vec2(id, 1)).mul(0.3).add(0.62), 0.6, bHs(vec2(id, 2)).mul(0.3).add(0.52)), 0.5);
  const col = vec3(0).toVar(), lamp = float(0).toVar();
  If(t.equal(tb.z), () => { col.assign(texture(room, vec2(kind.add(hp.x).mul(0.25), hp.y.mul(0.5).add(0.5))).rgb); })
    .ElseIf(t.equal(tb.x), () => { col.assign(wallC.mul(hp.y.mul(0.25).add(0.75))); })
    .ElseIf(rd.y.lessThan(0), () => {
      col.assign(mix(vec3(0.36, 0.25, 0.16), vec3(0.3, 0.32, 0.35), tstep(0.5, bHs(vec2(id, 3)))).mul(tstep(0.5, fract(hp.x.mul(6))).mul(0.15).add(0.85)));
    })
    .Else(() => { col.assign(vec3(0.86)); lamp.assign(tstep(abs(hp.x.sub(0.5)), 0.2).mul(tstep(abs(hp.z.sub(0.5)), 0.12))); });
  // furniture cut-out plane at depth 0.55
  const tf = float(0.55).div(rd.z);
  If(tf.lessThan(t), () => {
    const q = ro.xy.add(rd.xy.mul(tf));
    If(q.x.greaterThan(0).and(q.x.lessThan(1)).and(q.y.greaterThan(0)).and(q.y.lessThan(1)), () => {
      const fc = texture(room, vec2(kind.add(q.x).mul(0.25), q.y.mul(0.5)));
      If(fc.a.greaterThan(0.5), () => { col.assign(fc.rgb); hz.assign(0.55); lamp.assign(0); });
    });
  });
  return { col: col.mul(float(1).sub(hz.mul(0.45))), lamp };
}

// The facade graph; built inside each slot (the GPU compiler drops what a slot does not use).
// base: diffuse colour going in; withRoom: compute the interiors (emissive only).
function facade(U, room, base, withRoom) {
  const diff = vec3(base).toVar(), emis = vec3(0).toVar(), glass = float(0).toVar(), bump = float(0).toVar(), tilt = vec2(0).toVar();
  const wl = materialEmissive.r;
  const night = tclamp(wl.div(2.4), 0, 1), anyL = tstep(0.01, wl);
  const dayIn = float(1).sub(tclamp(wl.div(1.2), 0, 1)).mul(0.2);
  const N = normalize(normalWorldGeometry), Tg = bTan(N);
  const V = normalize(positionWorld.sub(cameraPosition));
  const rd = vec3(dot(V, Tg), V.y, dot(V, N).negate());
  // facades carry aB; other walls sharing the material read WebGL's default (0, 0, 0, 1)
  const vB = Fn((_, b) => (b.geometry.hasAttribute('aB') ? attribute('aB', 'vec4') : vec4(0, 0, 0, 1)))();
  const seed = vB.y;
  const far = seed.lessThan(-0.5).or(length(positionWorld.sub(cameraPosition)).greaterThan(650)).or(U.uInterior.lessThan(0.5));
  const cu = uv().mul(8), cell = floor(cu), f = fract(cu);
  const hS = vB.x, along = vB.z, wlen = vB.w;
  const isGlassStyle = tstep(U.uStyle, 0.5);
  const rid = bHs(cell.mul(1.37).add(seed.mul(31.7)));
  const uTime = U.uTime;
  If(seed.lessThan(-1.5), () => {
    diff.assign(U.uWallCol.mul(bNs(cu.mul(6)).mul(0.1).add(0.9))); // parapet / cornice: plain wall
  }).ElseIf(hS.lessThan(4.9).and(seed.greaterThan(-0.5)).and(isGlassStyle.lessThan(0.5)), () => {
    // ---------------- storefront: plinth, shop glass with piers and a recessed door, sign band
    const bi = floor(along.div(4.5)), bx = fract(along.div(4.5));
    const door = tstep(abs(along.sub(wlen.mul(0.5))), 1.1), isDoor = door.greaterThan(0.5);
    diff.mulAssign(0.72);
    If(hS.lessThan(0.35), () => { diff.assign(vec3(0.15, 0.15, 0.16)); bump.assign(0.3); })
      .ElseIf(hS.lessThan(3.9), () => {
        const pier = tstep(bx, 0.08).mul(float(1).sub(door));
        If(pier.greaterThan(0.5), () => { bump.assign(0.6); }).Else(() => {
          const sf = select(isDoor, vec2(along.sub(wlen.mul(0.5)).add(1.1).div(2.2), hS.sub(0.35).div(3.55)), vec2(bx.sub(0.08).div(0.92), hS.sub(0.35).div(3.55)));
          const fr = tstep(tmin(tmin(sf.x, float(1).sub(sf.x)), tmin(sf.y, float(1).sub(sf.y))), 0.025).add(tstep(abs(sf.y.sub(0.78)), 0.012).mul(float(1).sub(door)));
          If(fr.greaterThan(0.5), () => { diff.assign(vec3(0.1, 0.1, 0.11)); bump.assign(0.25); }).Else(() => {
            glass.assign(1); bump.assign(-0.5);
            if (withRoom) {
              const shopId = bHs(vec2(bi, seed.mul(13)));
              const col = vec3(0.55, 0.5, 0.45).toVar();
              If(far.not(), () => {
                col.assign(bRoom(room, sf, rd.div(select(isDoor, vec3(2.2, 3.55, 1.6), vec3(4.14, 3.55, 5))), select(isDoor, float(0), float(3)), shopId).col);
              });
              const open = tstep(shopId, 0.85);
              emis.assign(col.mul(vec3(1, 0.93, 0.82).mul(open).mul(night.mul(1.1).add(0.35)).add(0.18)).mul(select(isDoor, float(0.6), float(1))));
            }
            diff.assign(vec3(0.02, 0.022, 0.025));
          });
        });
      })
      .Else(() => {
        // sign band: neon pseudo-lettering in the middle of each bay
        const sy = hS.sub(3.9);
        const hue = cos(vec3(0, 0.33, 0.67).add(bHs(vec2(bi.add(seed.mul(7)), 1))).mul(6.2831)).mul(0.45).add(0.55);
        const lx = along.mul(2.6), cx = floor(lx), qx = fract(lx);
        const row = floor(tclamp(sy.sub(0.2).div(0.6), 0, 0.999).mul(5)), col3 = floor(qx.mul(4));
        const bit = tstep(0.42, bHs(vec2(cx.mul(4).add(col3), row.add(seed.mul(20))))).mul(tstep(col3, 2.5));
        const letters = bit.mul(tstep(0.2, sy)).mul(tstep(sy, 0.8)).mul(tstep(abs(bx.sub(0.54)), 0.3));
        const flick = select(U.uNeon.greaterThan(0.5).and(bHs(vec2(bi, seed.add(4))).lessThan(0.25)), tstep(0.3, bNs(vec2(uTime.mul(5), bi.mul(7)))), float(1));
        emis.assign(hue.mul(letters).mul(night.mul(2.2).add(0.25)).mul(flick));
        diff.assign(mix(vec3(0.07, 0.07, 0.08), hue.mul(0.6), letters));
        bump.assign(letters.mul(0.3));
      });
  }).Else(() => {
    // ---------------- upper floors: windows
    const W = U.uWin;
    const d = abs(f.sub(0.5));
    const inW = tstep(d.x, W.x).mul(tstep(d.y, W.y));
    const frame = float(1).sub(inW).mul(tstep(d.x, W.x.add(0.03))).mul(tstep(d.y, W.y.add(0.03)));
    const sill = float(1).sub(isGlassStyle).mul(tstep(d.x, W.x.add(0.04))).mul(tstep(f.y, float(0.5).sub(W.y).sub(0.003))).mul(tstep(float(0.5).sub(W.y).sub(0.05), f.y));
    const below = tstep(d.x, W.x).mul(tstep(f.y, float(0.5).sub(W.y).sub(0.05)));
    const streak = below.mul(bNs(vec2(f.x.mul(70), cell.x.mul(3).add(cell.y.mul(11))))).mul(tsmooth(0, float(0.5).sub(W.y), f.y)).mul(0.45).mul(float(1).sub(isGlassStyle));
    diff.mulAssign(float(1).sub(streak));
    // office: darker spandrel panels between the window rows, with joints
    If(abs(U.uStyle.sub(1)).lessThan(0.5), () => {
      const sp = tstep(W.y.add(0.05), d.y);
      diff.mulAssign(float(1).sub(sp.mul(tstep(0.98, fract(f.x.mul(2))).mul(0.1).add(0.25))));
    });
    // brick: mortar courses (match the texture) as a bump
    If(abs(U.uStyle.sub(2)).lessThan(0.5), () => { bump.subAssign(tstep(fract(uv().y.mul(128)), 0.14).mul(0.5)); });
    // glass: mullion fins and a slight tilt per panel so reflections break up
    If(isGlassStyle.greaterThan(0.5), () => {
      bump.addAssign(tsmooth(0.02, 0, tmin(tmin(f.x, float(1).sub(f.x)), abs(f.x.sub(0.5)))).mul(0.8).add(tsmooth(0.02, 0, tmin(f.y, float(1).sub(f.y))).mul(0.5)));
      tilt.assign(vec2(bHs(cell.add(3.1).add(seed)), bHs(cell.add(7.7).add(seed))).sub(0.5).mul(0.08));
    });
    diff.assign(mix(diff, vec3(0.74, 0.72, 0.68), sill));
    diff.assign(mix(diff, U.uFrameCol, frame));
    bump.addAssign(sill.mul(0.7).add(frame.mul(0.45)).sub(inW.mul(0.6)));
    // dirt on the lowest floors
    diff.mulAssign(tsmooth(4, 14, hS).mul(0.18).add(0.82));
    If(inW.greaterThan(0.5), () => {
      glass.assign(1);
      const mull = tstep(abs(f.x.sub(0.5)), 0.007);
      if (withRoom) {
        const lamp = float(0).toVar();
        const col = vec3(0.42, 0.4, 0.37).mul(rid.mul(0.6).add(0.7)).toVar();
        If(far.not(), () => { const R = bRoom(room, f, rd.div(vec3(1, 1, 1.2)), floor(rid.mul(2.999)), rid); col.assign(R.col); lamp.assign(R.lamp); });
        const th = night.mul(0.48).add(0.1);
        const on = select(U.uSwitch.greaterThan(0.5), tstep(bHs(cell.add(floor(uTime.mul(0.3).add(rid.mul(9))).mul(0.37)).add(seed)), th), tstep(rid, th)).mul(anyL);
        const warm = tstep(0.3, bHs(cell.add(5.3).add(seed)));
        const lc = mix(vec3(0.72, 0.84, 1), vec3(1, 0.78, 0.5), warm);
        const tv = tstep(bHs(cell.add(9.1).add(seed)), 0.07).mul(float(1).sub(on)).mul(anyL);
        const tvF = bNs(vec2(uTime.mul(6), rid.mul(50))).mul(0.65).add(0.35);
        const wp = f.sub(0.5).add(W).div(W.mul(2));
        const bk = bHs(cell.add(2.7).add(seed));
        const blind = select(bk.lessThan(0.35), tstep(float(1).sub(bk.mul(1.6).add(0.15)), wp.y), float(0));
        const curtain = select(bk.greaterThan(0.82), tstep(0.33, abs(wp.x.sub(0.5))), float(0));
        const lit = lc.mul(lamp.mul(1.4).add(0.8)).mul(night.mul(0.3).add(0.5));
        const inside0 = col.mul(lit.mul(on).add(dayIn)).add(vec3(0.3, 0.45, 0.95).mul(tv).mul(tvF).mul(col.add(0.15)));
        const coverC = select(blind.greaterThan(0.5), vec3(0.8, 0.76, 0.66).mul(tstep(0.45, fract(wp.y.mul(30))).mul(0.2).add(0.8)),
          mix(vec3(0.55, 0.2, 0.18), vec3(0.72, 0.68, 0.55), bHs(cell.add(1.9))));
        const inside = mix(inside0, coverC.mul(lc.mul(on).mul(0.75).mul(night.mul(0.5).add(0.5)).add(dayIn.mul(1.3))), tmax(blind, curtain));
        emis.assign(inside.mul(float(1).sub(mull)));
      }
      diff.assign(mix(vec3(0.018, 0.02, 0.024), U.uFrameCol, mull));
    });
  });
  return { diff, emis, glass, bump, tilt };
}

export function facadeMaterial(style, seed) {
  const S = STYLE[style] || STYLE.office;
  const ft = facadeTextures(style, seed);
  const m = new THREE.MeshStandardMaterial({
    map: ft.map, roughnessMap: ft.roughnessMap, roughness: 1, metalness: style === 'glass' ? 0.55 : 0.15,
    emissive: 0xffffff, emissiveIntensity: 0,
  });
  const room = roomAtlas();
  const U = {
    uTime: PROP_TIME,
    ...Uni({ uSwitch: 0, uInterior: 1, uNeon: 1, uStyle: S.i, uWin: new THREE.Vector2(S.winW / 2, S.winH / 2), uWallCol: new THREE.Color(S.wall), uFrameCol: new THREE.Color(S.frame) }),
  };
  U.uRoom = { value: room };
  m.userData.U = U;
  slots(m, {
    color: () => vec4(facade(U, room, materialColor.rgb, false).diff, materialColor.a),
    roughness: () => mix(materialRoughness, 0.04, facade(U, room, vec3(1), false).glass),
    normal: () => {
      const r = facade(U, room, vec3(1), false);
      const n = bumpNormal(materialNormal, r.bump.mul(0.025));
      const tv = normalize(cameraViewMatrix.mul(vec4(bTan(normalize(normalWorldGeometry)), 0)).xyz);
      const up = normalize(cameraViewMatrix.mul(vec4(0, 1, 0, 0)).xyz);
      return normalize(n.add(tv.mul(r.tilt.x)).add(up.mul(r.tilt.y)));
    },
    emissive: () => facade(U, room, vec3(1), true).emis,
  });
  return m;
}

// ---------------------------------------------------------------- props atlas (alpha-tested)
let PROPS = null;
const REG = {
  ac: [0, 0, 256, 256], plant: [256, 0, 512, 256], tank: [512, 0, 768, 256], fan: [768, 0, 1024, 256],
  esc: [0, 256, 512, 512], grate: [512, 256, 1024, 384], awn: [512, 384, 1024, 512], steel: [0, 512, 256, 768], tankTop: [256, 512, 512, 768],
};
function propsTexture() {
  if (PROPS) return PROPS;
  const [c, x] = canvas(1024, 1024), r = mulberry32(31);
  x.clearRect(0, 0, 1024, 1024);
  const speck = (R, n, a) => { for (let i = 0; i < n; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},${a})`; x.fillRect(R[0] + r() * (R[2] - R[0]), R[1] + r() * (R[3] - R[1]), 2, 2); } };
  // AC unit: louvres and a round fan grille
  x.fillStyle = '#b9bdc0'; x.fillRect(0, 0, 256, 256); for (let k = 0; k < 18; k++) { x.fillStyle = '#8d9195'; x.fillRect(10, 20 + k * 12, 110, 5); }
  x.fillStyle = '#2a2c2e'; x.beginPath(); x.arc(186, 128, 56, 0, 6.3); x.fill(); x.strokeStyle = '#9a9ea2'; x.lineWidth = 3; for (let k = 1; k < 5; k++) { x.beginPath(); x.arc(186, 128, k * 12, 0, 6.3); x.stroke(); }
  speck(REG.ac, 800, 0.06);
  // plant room / stair core: concrete with a door and a louvre vent
  x.fillStyle = '#8f8c86'; x.fillRect(256, 0, 256, 256); speck(REG.plant, 1500, 0.07);
  x.fillStyle = '#4c5056'; x.fillRect(256 + 100, 110, 56, 146); x.fillStyle = '#c9c4b8'; x.fillRect(256 + 146, 180, 5, 10);
  x.fillStyle = '#5d6064'; x.fillRect(256 + 20, 40, 60, 40); for (let k = 0; k < 6; k++) { x.fillStyle = '#2e3033'; x.fillRect(256 + 22, 43 + k * 6, 56, 3); }
  x.fillStyle = 'rgba(0,0,0,0.25)'; x.fillRect(256, 0, 256, 6);
  // wooden water tank with steel hoops
  x.fillStyle = '#6e4c30'; x.fillRect(512, 0, 256, 256); for (let k = 0; k < 16; k++) { x.fillStyle = k % 2 ? 'rgba(0,0,0,0.18)' : 'rgba(255,220,180,0.06)'; x.fillRect(512 + k * 16, 0, 16, 256); x.fillStyle = 'rgba(0,0,0,0.4)'; x.fillRect(512 + k * 16, 0, 2, 256); }
  for (const hy of [30, 110, 190, 240]) { x.fillStyle = '#3a3a3c'; x.fillRect(512, hy, 256, 6); }
  speck(REG.tank, 900, 0.08);
  // fan (alpha): housing ring, five blades, hub
  x.save(); x.translate(896, 128);
  x.strokeStyle = '#55595d'; x.lineWidth = 14; x.beginPath(); x.arc(0, 0, 112, 0, 6.3); x.stroke();
  x.fillStyle = '#8a8e92'; for (let k = 0; k < 5; k++) { x.save(); x.rotate(k * 6.2832 / 5); x.beginPath(); x.ellipse(0, -56, 22, 54, 0.35, 0, 6.3); x.fill(); x.restore(); }
  x.fillStyle = '#3c3f42'; x.beginPath(); x.arc(0, 0, 18, 0, 6.3); x.fill(); x.restore();
  // fire escape front (alpha): railing at the platform, stair to the next floor
  {
    const X = 0, Y = 256, W = 512, H = 256, col = '#2b2523';
    x.fillStyle = col;
    x.fillRect(X, Y + H - 10, W, 10); // platform edge
    x.fillRect(X, Y + H - 78, W, 6); x.fillRect(X, Y + H - 44, W, 3); // rails
    for (let i = 0; i < W; i += 22) x.fillRect(X + i, Y + H - 78, 3, 70);
    x.fillRect(X, Y, 6, H); x.fillRect(X + W - 6, Y, 6, H);
    // stair: stringers from the platform (left) up to the next one (right)
    x.save(); x.beginPath(); x.moveTo(X + 60, Y + H - 10); x.lineTo(X + 330, Y + 6); x.lineWidth = 6; x.strokeStyle = col; x.stroke();
    x.beginPath(); x.moveTo(X + 60, Y + H - 70); x.lineTo(X + 330, Y - 54 + 6); x.lineWidth = 4; x.stroke(); x.restore();
    for (let k = 1; k < 12; k++) { const t = k / 12; x.fillRect(X + 60 + 270 * t - 8, Y + H - 10 - (H - 16) * t, 20, 4); }
  }
  // grating (alpha holes)
  x.fillStyle = '#3a3634'; x.fillRect(512, 256, 512, 128); for (let i = 0; i < 64; i++) for (let j = 0; j < 16; j++) x.clearRect(512 + i * 8 + 2, 256 + j * 8 + 2, 5, 5);
  // awnings: four stripe colourways
  const AW = [['#b8282a', '#f2efe6'], ['#1f6a3a', '#f2efe6'], ['#1d4f8a', '#f2efe6'], ['#151515', '#d8b040']];
  AW.forEach(([a, b], k) => { for (let i = 0; i < 512; i += 32) { x.fillStyle = (i / 32) % 2 ? b : a; x.fillRect(512 + i, 384 + k * 32, 32, 32); } x.fillStyle = 'rgba(0,0,0,0.15)'; x.fillRect(512, 384 + k * 32 + 26, 512, 6); });
  x.fillStyle = '#7d8287'; x.fillRect(0, 512, 256, 256); speck(REG.steel, 900, 0.08);
  x.fillStyle = '#3a3532'; x.fillRect(256, 512, 256, 256); for (let k = 0; k < 16; k++) { x.fillStyle = 'rgba(0,0,0,0.3)'; x.fillRect(256, 512 + k * 16, 256, 2); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  PROPS = t;
  return t;
}
// region + (s, t) in 0..1 (t = 1 at the top) -> atlas uv
const ruv = (R, s, t) => [(R[0] + s * (R[2] - R[0])) / 1024, 1 - (R[1] + (1 - t) * (R[3] - R[1])) / 1024];

// ---------------------------------------------------------------- per-building geometry
const _n = new THREE.Vector3(), _e1 = new THREE.Vector3(), _e2 = new THREE.Vector3();
function pquad(D, a, b, c, e, R, s0 = 0, s1 = 1, t0 = 0, t1 = 1, n = null) {
  if (!n) { _e1.subVectors(b, a); _e2.subVectors(e, a); n = _n.crossVectors(_e1, _e2).normalize(); }
  const base = D.pos.length / 3;
  for (const p of [a, b, c, e]) D.pos.push(p.x, p.y, p.z), D.nor.push(n.x, n.y, n.z);
  for (const [s, t] of [[s0, t0], [s1, t0], [s1, t1], [s0, t1]]) D.uv.push(...ruv(R, s, t));
  D.idx.push(base, base + 1, base + 2, base, base + 2, base + 3);
}

// add one building: walls into d (facade data of its style), roof into B.roofData, props into B.propData
export function addBuilding(B, d, x, y, z, w, dep, h, yaw, far = false) {
  const r = B.rng; // keep the original random sequence: the city layout must not change
  const r2 = (B.rng2 ||= mulberry32(9137));
  const PD = (B.propData ||= { pos: [], nor: [], uv: [], idx: [] });
  B.fans ||= [];
  const so = B.streetOffset ?? 1.5;
  const style = d.style || 'office';
  const cs = Math.cos(yaw), sn = Math.sin(yaw);
  const P = (lx, ly, lz) => new THREE.Vector3(x + lx * cs + lz * sn, y + ly, z - lx * sn + lz * cs);
  const Nn = (lx, lz) => new THREE.Vector3(lx * cs + lz * sn, 0, -lx * sn + lz * cs);
  const hw = w / 2, hd = dep / 2;
  const uo = Math.floor(r() * 8) / 8, vo = Math.floor(r() * 8) / 8;
  const T = FACADE_TILE;
  const seed = far ? -1 : r2();
  d.b ||= [];
  // sides: start corner, end corner (CCW seen from outside), outward normal, length
  const sides = [[-hw, hd, hw, hd, 0, 1, w], [hw, -hd, -hw, -hd, 0, -1, w], [hw, hd, hw, -hd, 1, 0, dep], [-hw, -hd, -hw, hd, -1, 0, dep]];
  const wallQ = (a, b, c, e, n, len, y0, y1, flag, al0 = 0, al1 = len) => {
    B._quad(d, a, b, c, e, n, [[uo + al0 / T, vo + y0 / T], [uo + al1 / T, vo + y0 / T], [uo + al1 / T, vo + y1 / T], [uo + al0 / T, vo + y1 / T]]);
    d.b.push(y0 - so, flag, al0, len, y0 - so, flag, al1, len, y1 - so, flag, al1, len, y1 - so, flag, al0, len);
  };
  for (const [ax, az, bx, bz, nx, nz, len] of sides) wallQ(P(ax, 0, az), P(bx, 0, bz), P(bx, h, bz), P(ax, h, az), Nn(nx, nz), len, 0, h, seed);
  // roof slab
  const R = B.roofData;
  B._quad(R, P(-hw, h, hd), P(hw, h, hd), P(hw, h, -hd), P(-hw, h, -hd), new THREE.Vector3(0, 1, 0), [[0, 0], [w / 8, 0], [w / 8, dep / 8], [0, dep / 8]]);
  // props: boxes with an atlas region on the sides and another on top
  const boxP = (cx, by, cz, bw, bh, bd, side, top = REG.steel, sides4 = true) => {
    const a = bw / 2, b = bd / 2;
    const fs = [[-a, b, a, b, 0, 1], [a, -b, -a, -b, 0, -1], [a, b, a, -b, 1, 0], [-a, -b, -a, b, -1, 0]];
    if (sides4) for (const [x0, z0, x1, z1, nx, nz] of fs) pquad(PD, P(cx + x0, by, cz + z0), P(cx + x1, by, cz + z1), P(cx + x1, by + bh, cz + z1), P(cx + x0, by + bh, cz + z0), side, 0, 1, 0, 1, Nn(nx, nz));
    if (top) pquad(PD, P(cx - a, by + bh, cz + b), P(cx + a, by + bh, cz + b), P(cx + a, by + bh, cz - b), P(cx - a, by + bh, cz - b), top, 0, 1, 0, 1, new THREE.Vector3(0, 1, 0));
  };
  // plant rooms / stair cores (the original rooftop units: same random draws)
  const units = 1 + Math.floor(r() * 3);
  for (let k = 0; k < units; k++) {
    const uw = 2 + r() * 5, ud = 2 + r() * 5, uh = 1 + r() * 3;
    const ux = (r() - 0.5) * (w - uw - 2), uz = (r() - 0.5) * (dep - ud - 2);
    if (far) B._box(R, P, ux, h, uz, uw, uh, ud, Nn);
    else boxP(ux, h, uz, uw, uh + 0.6, ud, REG.plant);
  }
  if (h > 90 && r() < 0.7) B.beacons.push(P(0, h + 4.1, 0));
  if (h > 90) { if (far) B._box(R, P, 0, h, 0, 0.6, 4, 0.6, Nn); else boxP(0, h, 0, 0.5, 4, 0.5, REG.steel); }
  if (far) return;

  // ---- parapet + cornice (plain wall in the facade mesh)
  const ph = style === 'glass' ? 0.8 : 1.1, o = style === 'glass' ? 0.08 : 0.3;
  for (const [ax, az, bx, bz, nx, nz, len] of sides) {
    const n = Nn(nx, nz), tx = (bx - ax) / len, tz = (bz - az) / len;
    const at = (al, out, hh) => P(ax + tx * al + nx * out, hh, az + tz * al + nz * out);
    wallQ(at(0, 0, h), at(len, 0, h), at(len, 0, h + ph - 0.4), at(0, 0, h + ph - 0.4), n, len, h, h + ph - 0.4, -2);
    wallQ(at(-o, o, h + ph - 0.4), at(len + o, o, h + ph - 0.4), at(len + o, o, h + ph), at(-o, o, h + ph), n, len, h + ph - 0.4, h + ph, -2);
    wallQ(at(-o, 0, h + ph - 0.4), at(len + o, 0, h + ph - 0.4), at(len + o, o, h + ph - 0.4), at(-o, o, h + ph - 0.4), new THREE.Vector3(0, -1, 0), len, h, h + 0.3, -2); // underside
    wallQ(at(-o, o, h + ph), at(len + o, o, h + ph), at(len + o, -0.3, h + ph), at(-o, -0.3, h + ph), new THREE.Vector3(0, 1, 0), len, h, h + 0.3, -2);   // cap
    wallQ(at(len, -0.3, h), at(0, -0.3, h), at(0, -0.3, h + ph), at(len, -0.3, h + ph), n.clone().negate(), len, h, h + ph, -2);                          // inner face
  }
  // ---- small AC units
  const nAC = Math.floor(r2() * 3);
  for (let k = 0; k < nAC; k++) boxP((r2() - 0.5) * (w - 4), h, (r2() - 0.5) * (dep - 4), 1.3, 0.9, 1.0, REG.ac);
  // ---- water tank on legs (walk-ups, some offices)
  if ((style === 'brick' && r2() < 0.8) || (style === 'office' && r2() < 0.25)) {
    const tx = (r2() - 0.5) * (w - 6), tz = (r2() - 0.5) * (dep - 6), rad = 1.4, ty = h + 1.6, th = 2.8;
    for (const [lx, lz] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) boxP(tx + lx * 0.9, h, tz + lz * 0.9, 0.16, 1.6, 0.16, REG.steel, null);
    const S = 8;
    for (let k = 0; k < S; k++) {
      const a0 = (k / S) * Math.PI * 2, a1 = ((k + 1) / S) * Math.PI * 2;
      const p0 = [Math.cos(a0) * rad, Math.sin(a0) * rad], p1 = [Math.cos(a1) * rad, Math.sin(a1) * rad];
      pquad(PD, P(tx + p1[0], ty, tz + p1[1]), P(tx + p0[0], ty, tz + p0[1]), P(tx + p0[0], ty + th, tz + p0[1]), P(tx + p1[0], ty + th, tz + p1[1]), REG.tank, k / S, (k + 1) / S, 0, 1);
      const apex = P(tx, ty + th + 1.0, tz);
      pquad(PD, P(tx + p1[0] * 1.08, ty + th, tz + p1[1] * 1.08), P(tx + p0[0] * 1.08, ty + th, tz + p0[1] * 1.08), apex, apex, REG.tankTop, 0, 1, 0, 1);
    }
  }
  // ---- extractor fans (instanced blades) on a housing
  if (style !== 'brick') {
    const nF = Math.floor(r2() * 3);
    for (let k = 0; k < nF; k++) {
      const fx = (r2() - 0.5) * (w - 4), fz = (r2() - 0.5) * (dep - 4);
      boxP(fx, h, fz, 1.5, 0.55, 1.5, REG.ac, null);
      B.fans.push({ p: P(fx, h + 0.5, fz), s: r2() });
    }
  }
  // ---- antenna mast
  if (h > 40 && h <= 90 && r2() < 0.35) boxP((r2() - 0.5) * (w - 3), h, (r2() - 0.5) * (dep - 3), 0.14, 5 + r2() * 5, 0.14, REG.steel);
  // ---- fire escape on the front of walk-ups
  if (style === 'brick' && w > 10 && h < 70) {
    const al0 = w * 0.18, al1 = al0 + 6, out = 1.3;
    const at = (al, ou, hh) => P(-hw + al, hh, hd + ou);
    for (let k = 1; so + 3.5 * k + 1.2 < h; k++) {
      const py = so + 3.5 * k, top = so + 3.5 * (k + 1) + 1.2 > h;
      pquad(PD, at(al0, out, py), at(al1, out, py), at(al1, 0.05, py), at(al0, 0.05, py), REG.grate, 0, 1, 0, 1, Nn(0, 0).set(0, 1, 0));
      const hh = top ? 1.2 : 3.5;
      pquad(PD, at(al0, out, py), at(al1, out, py), at(al1, out, py + hh), at(al0, out, py + hh), REG.esc, 0, 1, 0, hh / 3.5, Nn(0, 1));
    }
  }
  // ---- awnings over some shop bays
  if (style !== 'glass') {
    for (const [ax, az, bx, bz, nx, nz, len] of sides) {
      if (len < 9 || r2() < 0.45) continue;
      const tx = (bx - ax) / len, tz = (bz - az) / len, bays = Math.floor(len / 4.5), col = Math.floor(r2() * 4);
      const at = (al, ou, hh) => P(ax + tx * al + nx * ou, hh, az + tz * al + nz * ou);
      for (let i = 0; i < bays; i++) {
        const mid = (i + 0.5) * 4.5;
        if (Math.abs(mid - len / 2) < 2.4 || r2() < 0.4) continue;
        const a0 = i * 4.5 + 0.4, a1 = (i + 1) * 4.5 - 0.05, yT = so + 3.85, yB = so + 3.2, oo = 1.4;
        const R4 = [REG.awn[0], REG.awn[1] + col * 32, REG.awn[2], REG.awn[1] + col * 32 + 32];
        pquad(PD, at(a0, oo, yB), at(a1, oo, yB), at(a1, 0, yT), at(a0, 0, yT), R4, 0, (a1 - a0) / 2, 0, 1);
        for (const al of [a0, a1]) pquad(PD, at(al, 0, yB), at(al, oo, yB), at(al, 0, yT), at(al, 0, yT), R4, 0, 0.3, 0, 1);
      }
    }
  }
}

// ---------------------------------------------------------------- city meshes
let PROP_MAT = null;
function propsMaterial() {
  if (!PROP_MAT) {
    PROP_MAT = new THREE.MeshStandardMaterial({ map: propsTexture(), alphaTest: 0.5, side: THREE.DoubleSide, roughness: 0.65, metalness: 0.25 });
    PROP_MAT.userData.shared = true;
  }
  return PROP_MAT;
}

function fanMesh(fans) {
  const g = new THREE.PlaneGeometry(1.3, 1.3).rotateX(-Math.PI / 2);
  const uv = g.attributes.uv;
  for (let i = 0; i < uv.count; i++) uv.setXY(i, ...ruv(REG.fan, uv.getX(i), uv.getY(i)));
  const U = { uTime: PROP_TIME, ...Uni({ uSpin: 1 }) };
  const m = new THREE.MeshStandardMaterial({ map: propsTexture(), alphaTest: 0.5, side: THREE.DoubleSide, roughness: 0.5, metalness: 0.5 });
  // spin each fan about its own axis (the instance matrices only translate)
  const id = float(instanceIndex);
  const fa = U.uTime.mul(U.uSpin).mul(fract(id.mul(0.618)).mul(6).add(7)).add(id);
  const rot = mat2(cos(fa), sin(fa).negate(), sin(fa), cos(fa));
  slots(m, {
    position: () => {
      const xz = rot.mul(positionGeometry.xz);
      return positionLocal.add(vec3(xz.x, positionGeometry.y, xz.y).sub(positionGeometry));
    },
  });
  const mesh = new THREE.InstancedMesh(g, m, fans.length);
  const m4 = new THREE.Matrix4();
  fans.forEach((f, i) => mesh.setMatrixAt(i, m4.makeTranslation(f.p.x, f.p.y + 0.06, f.p.z)));
  mesh.computeBoundingSphere();
  mesh.castShadow = true; mesh.name = 'roof-fans';
  mesh.userData.U = U;
  return mesh;
}

// aviation obstruction lights: glow sprites, a medium-intensity red flashing pattern (~30 flashes a minute)
function beaconPoints(list) {
  const pos = new Float32Array(list.length * 3);
  list.forEach((p, i) => pos.set([p.x, p.y, p.z], i * 3));
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  const U = { uTime: PROP_TIME, ...Uni({ uNight: 0, uOn: 1 }) };
  spriteGeometry(g);
  const m = new NodeMaterial();
  m.transparent = true; m.depthWrite = false; m.blending = THREE.AdditiveBlending;
  {
    const pos = attribute('position', 'vec3');
    const ph = fract(U.uTime.div(2));
    const flash = tsmooth(0, 0.05, ph).mul(float(1).sub(tsmooth(0.3, 0.42, ph)));
    const vI = varying(flash.mul(0.92).add(0.08).mul(U.uOn), 'vBeaconI');
    const depth = viewDepth(pos);
    // was clamp(mix(900, 2600, night) / depth, 3, 90) * (0.35 + 0.65 I) pixels
    const px = tclamp(mix(900, 2600, U.uNight).div(tmax(1, depth)), 3, 90).mul(vI.mul(0.65).add(0.35));
    m.vertexNode = spriteClip(pos, pxToWorld(px, depth));
    m.fragmentNode = (() => {
      const d = length(pointCoord.sub(0.5)).mul(2);
      const core = tsmooth(0.28, 0.1, d), glow = pow(tmax(float(1).sub(d), 0), 2.2).mul(mix(0.35, 1, U.uNight));
      const c = vec3(1, 0.12, 0.08).mul(core.mul(2.5).add(glow)).mul(vI).add(vec3(1, 0.8, 0.7).mul(core).mul(vI).mul(0.6));
      return vec4(c.mul(tstep(d, 1)), 1); // outside the disc: nothing (additive)
    })();
    fxOut(m);
  }
  const pts = new THREE.Mesh(g, m); pts.frustumCulled = false; pts.renderOrder = 5; pts.name = 'aviation-beacons'; pts.userData.noShadow = true;
  pts.userData.U = U;
  return pts;
}

// B: the builder (World instance or a World-like object), buildData: facade data per style (parallel to styles)
export function buildCityMeshes(B, buildData, styles, seedBase, opts = {}) {
  const group = new THREE.Group(); group.name = 'city-buildings';
  const facadeMaterials = styles.map((st, i) => facadeMaterial(st, seedBase + i));
  if (opts.reflect) facadeMaterials.forEach((m, i) => markReflective(m, styles[i] === 'glass' ? 0.35 : 0.04));
  const owned = [];
  buildData.forEach((d, i) => {
    if (!d.pos.length) return;
    const mesh = new THREE.Mesh(B._geo(d), facadeMaterials[i]);
    mesh.castShadow = true; mesh.receiveShadow = true; mesh.name = 'facades-' + styles[i];
    group.add(mesh); owned.push(mesh);
  });
  const roofMat = new THREE.MeshStandardMaterial({ map: roofTexture(), roughness: 0.9, color: 0x9a9a9a });
  const roof = new THREE.Mesh(B._geo(B.roofData), roofMat); roof.castShadow = true; roof.receiveShadow = true; roof.name = 'roofs';
  group.add(roof); owned.push(roof);
  let props = null, fans = null, beacons = null;
  if (B.propData?.pos.length) { props = new THREE.Mesh(B._geo(B.propData), propsMaterial()); props.castShadow = true; props.receiveShadow = true; props.name = 'roof-props'; group.add(props); }
  if (B.fans?.length) { fans = fanMesh(B.fans); group.add(fans); }
  if (B.beacons?.length) { beacons = beaconPoints(B.beacons); group.add(beacons); }
  const city = {
    group, facadeMaterials, fans, beacons, props,
    setTime(T) {
      for (const m of facadeMaterials) m.emissiveIntensity = T.windows;
      if (beacons) beacons.userData.U.uNight.value = T.sky === 'night' || T.windows > 1.2 ? 1 : 0;
    },
    // interior | switch | neon : facade options; fans | beacon : toggles
    setOption(k, v) {
      const val = v ? 1 : 0;
      if (k === 'interior') facadeMaterials.forEach((m) => (m.userData.U.uInterior.value = val));
      if (k === 'switch') facadeMaterials.forEach((m) => (m.userData.U.uSwitch.value = val));
      if (k === 'neon') facadeMaterials.forEach((m) => (m.userData.U.uNeon.value = val));
      if (k === 'fans' && fans) fans.userData.U.uSpin.value = val;
      if (k === 'beacon' && beacons) beacons.userData.U.uOn.value = val;
    },
    dispose() {
      for (const m of owned) m.geometry.dispose();
      facadeMaterials.forEach((m) => m.dispose()); roofMat.dispose();
      props?.geometry.dispose();
      if (fans) { fans.geometry.dispose(); fans.material.dispose(); }
      if (beacons) { beacons.geometry.dispose(); beacons.material.dispose(); }
    },
  };
  return city;
}
