// River surface, quays and bridge details (used by OpenWorld._buildRiver/_buildBridges and the catalog).
// Water: one camera-following grid (~1.3k tris) with a slow swell in the vertex shader, two scrolling
// normal maps, murky depth colour, foam along quays and around piers, flow streaks, a boat wake, sun
// glitter and long shimmering lamp reflections at night. Plus: stained/tide-lined concrete, dressed
// stone quay walls, bollards with mooring rings, floating debris, a tour boat and circling gulls.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { mulberry32 } from '../core/textures.js';
import { markReflective } from '../core/TracedLighting.js';
import {
  Fn, If, Loop, uniform, uniformArray, attribute, texture, uv, vec2, vec3, vec4, float, fract, sin, cos, dot, floor, abs, sign,
  pow, exp, length, normalize, reflect, mix, smoothstep, step, select, mod, clamp as tclamp, max as tmax, min as tmin,
  positionGeometry, positionWorld, normalWorldGeometry, cameraPosition, cameraViewMatrix, materialColor, materialEmissive,
  materialRoughness,
} from 'three/tsl';
import { slots, U as Uni } from '../core/nodeMat.js';

const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
// value noise (same hash and fade as the old GLSL)
const rHs = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
const rNs = (p) => {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  return mix(mix(rHs(i), rHs(i.add(vec2(1, 0))), f.x), mix(rHs(i.add(vec2(0, 1))), rHs(i.add(vec2(1, 1))), f.x), f.y);
};
const swellH = (p, t) => sin(p.x.mul(0.09).add(t.mul(0.7))).mul(0.6).add(sin(p.x.mul(0.05).sub(p.y.mul(0.11)).add(t.mul(0.45))).mul(0.4));
// uniform arrays: the JS side keeps `{ value: [Vector4...] }` (updated in place); the node reads the same array
const ARR = new WeakMap();
const arrNode = (o) => { let n = ARR.get(o); if (!n) { n = uniformArray(o.value, 'vec4'); ARR.set(o, n); } return n; };
export const MAX_PIERS = 8, MAX_LAMPS = 16;

// shared state of one river: flow time, night, boat, piers, lamps
export function riverUniforms(R, waterY, ext) {
  return {
    ...Uni({
      uTime: 0, uFlowT: 0, uCamX: 0, uExt: ext, uSwell: 0.07, uW0: R.w0, uW1: R.w1, uWaterY: waterY, uNStr: 0.35, uNight: 0,
      uSunDir: new THREE.Vector3(0.3, 0.8, 0.2).normalize(), uSunI: 1, uBoat: new THREE.Vector4(0, 0, 1, 0),
    }),
    uPiers: { value: Array.from({ length: MAX_PIERS }, () => new THREE.Vector4(0, 0, -1, -1)) },
    uLamps: { value: Array.from({ length: MAX_LAMPS }, () => new THREE.Vector4(0, 0, 0, 0)) },
  };
}

// ---------------------------------------------------------------- water
export function createWater(R, waterY, ext, waterNormal, U) {
  // grid: position.x holds a parameter t in -1..1 (spread around the camera in the shader), z is real
  const NX = 64, NZ = 10, pos = [], idx = [];
  for (let j = 0; j <= NZ; j++) for (let i = 0; i <= NX; i++) pos.push(-1 + (2 * i) / NX, 0, R.w0 + ((R.w1 - R.w0) * j) / NZ);
  for (let j = 0; j < NZ; j++) for (let i = 0; i < NX; i++) { const a = j * (NX + 1) + i, b = a + 1, c = a + NX + 1, d = c + 1; idx.push(a, c, b, b, c, d); }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('normal', new THREE.Float32BufferAttribute(new Float32Array(pos.length).map((_, k) => (k % 3 === 1 ? 1 : 0)), 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(new Float32Array((pos.length / 3) * 2), 2));
  g.setIndex(idx);
  const m = new THREE.MeshStandardMaterial({ color: 0x163845, roughness: 0.06, metalness: 0.15, envMapIntensity: 1.2 });
  U.uWN = { value: waterNormal };
  const piers = arrNode(U.uPiers), lamps = arrNode(U.uLamps);
  // grid x is a parameter t in -1..1, spread around the camera; a slow swell
  m.positionNode = Fn(() => {
    const P = positionGeometry, tt = P.x, ax = abs(tt);
    const wx = tclamp(U.uCamX.add(sign(tt).mul(ax.mul(220).add(pow(ax, 4).mul(U.uExt).mul(2)))), U.uExt.negate(), U.uExt);
    return vec3(wx, swellH(vec2(wx, P.z), U.uTime).mul(U.uSwell), P.z);
  })();
  // per-pixel water state, evaluated once per shader: xy = normal offset, z = foam, w = distance to the nearest quay
  const WD = Fn(() => {
    const lp = positionWorld.xz;
    // two scrolling normal maps (different scales and directions)
    const n1 = texture(waterNormal, lp.add(vec2(U.uFlowT, U.uFlowT.mul(0.15))).div(18)).xyz.mul(2).sub(1);
    const q2 = lp.add(vec2(U.uFlowT.mul(0.6), U.uFlowT.mul(-0.25)));
    const n2 = texture(waterNormal, vec2(q2.x.mul(0.8).add(q2.y.mul(0.6)), q2.x.mul(-0.6).add(q2.y.mul(0.8))).div(6.5)).xyz.mul(2).sub(1);
    const e = tmin(lp.y.sub(U.uW0), U.uW1.sub(lp.y)); // distance to the nearest quay
    // pier foam, ripples and wakes (flow runs toward +x)
    const pf = float(0).toVar(), rip = float(0).toVar();
    Loop(MAX_PIERS, ({ i }) => {
      const P = piers.element(i);
      If(P.z.greaterThanEqual(0), () => {
        const q = lp.sub(P.xy), d = length(tmax(abs(q).sub(P.zw), 0));
        pf.addAssign(float(1).sub(smoothstep(0, rNs(lp.mul(3).add(U.uTime)).mul(0.5).add(0.7), d)));
        const behind = q.x.sub(P.z), lat = tmax(abs(q.y).sub(P.w), 0);
        pf.addAssign(step(0, behind).mul(exp(lat.mul(lat).mul(-1.5))).mul(exp(behind.div(-14)))
          .mul(step(0.55, rNs(vec2(behind.mul(0.9).sub(U.uFlowT.mul(2)), q.y.mul(2.5))))).mul(0.8));
        rip.addAssign(sin(d.mul(5).sub(U.uTime.mul(4))).mul(exp(d.mul(-0.35))));
      });
    });
    // boat wake: Kelvin arms (19.5 degrees) and a turbulent wash behind the hull
    const bw = float(0).toVar();
    If(U.uBoat.w.greaterThan(0.5), () => {
      const q = lp.sub(U.uBoat.xy), behind = q.x.negate().mul(U.uBoat.z), lat = abs(q.y);
      If(behind.greaterThan(-2), () => {
        const arm = exp(pow(lat.sub(tmax(behind, 0).mul(0.354)).sub(1.6), 2).negate().div(behind.mul(0.03).add(0.4)))
          .mul(smoothstep(-2, 3, behind)).mul(exp(behind.div(-70)));
        const wash = exp(lat.mul(lat).negate().div(behind.mul(0.05).add(2))).mul(exp(behind.div(-30))).mul(step(0, behind));
        bw.assign(arm.mul(step(0.5, rNs(vec2(behind.mul(1.5), lat.mul(3)))).mul(0.5).add(0.5)).add(wash.mul(rNs(lp.mul(2).add(U.uTime)).mul(0.4).add(0.6))));
        rip.addAssign(arm.mul(sin(behind.mul(2.2))).mul(1.5));
      });
    });
    const qf = float(1).sub(smoothstep(0, rNs(lp.mul(vec2(0.6, 2)).add(vec2(U.uFlowT, 0))).mul(0.9).add(1.2), e))
      .mul(rNs(lp.mul(4).sub(vec2(U.uFlowT.mul(2), 0))).mul(0.5).add(0.5));
    const foam = tclamp(qf.mul(0.75).add(pf.mul(0.7)).add(bw), 0, 1);
    const nxy = n1.xy.add(n2.xy.mul(0.7)).mul(U.uNStr).add(vec2(rip.mul(0.04), 0));
    return vec4(nxy, foam, e).toVar('riverWD');
  }).once()();
  const wFoam = WD.z;
  const wN = normalize(vec3(WD.x.negate(), 1, WD.y.negate()));
  slots(m, {
    // murky green-brown near the banks to dark mid-channel, lighter along flow streaks
    color: () => {
      const lp = positionWorld.xz;
      const streak = rNs(vec2(lp.x.sub(U.uFlowT.mul(3)).mul(0.035), lp.y.mul(0.7)));
      const col = mix(vec3(0.10, 0.11, 0.07), vec3(0.022, 0.04, 0.045), smoothstep(1.5, 16, WD.w)).mul(streak.mul(0.25).add(0.9));
      return vec4(mix(col, vec3(0.78, 0.8, 0.78), wFoam.mul(0.85)), materialColor.a);
    },
    roughness: () => mix(materialRoughness, 0.75, wFoam),
    normal: () => normalize(cameraViewMatrix.mul(vec4(wN, 0)).xyz),
    emissive: () => {
      const vWW = positionWorld;
      const Rf = reflect(normalize(vWW.sub(cameraPosition)), wN);
      // sun glitter: sparse sparkles where the facets catch the sun
      const spark = step(0.975, rHs(floor(vWW.xz.mul(6)).add(floor(U.uTime.mul(10)))));
      const glit = vec3(1, 0.95, 0.85).mul(spark).mul(pow(tmax(dot(Rf, U.uSunDir), 0), 900)).mul(U.uSunI).mul(3).mul(float(1).sub(wFoam));
      // lamp reflections: long streaks pointing at the camera, shimmering with the ripples
      const acc = vec3(0).toVar();
      If(U.uNight.greaterThan(0.01), () => {
        Loop(MAX_LAMPS, ({ i }) => {
          const L = lamps.element(i);
          If(L.w.greaterThanEqual(0.5), () => {
            const hC = tmax(cameraPosition.y.sub(U.uWaterY), 0.2), hL = tmax(L.y.sub(U.uWaterY), 0.1);
            const ps = cameraPosition.xz.add(L.xz.sub(cameraPosition.xz).mul(hC.div(hC.add(hL)))); // mirror point on the water
            const dc = cameraPosition.xz.sub(ps), dist = length(dc), dir = dc.div(tmax(dist, 1e-3));
            const r = vWW.xz.sub(ps), al = dot(r, dir), lt = dot(r, vec2(dir.y.negate(), dir.x));
            const len = dist.mul(0.3).add(2), wid = dist.mul(0.004).add(0.12);
            const sh = exp(lt.mul(lt).negate().div(wid.mul(wid))).mul(exp(al.mul(al).negate().div(len.mul(len))))
              .mul(rNs(vec2(al.mul(1.6).sub(U.uTime.mul(2.5)), float(i).mul(7))).mul(0.55).add(0.45));
            acc.addAssign(vec3(1, 0.72, 0.38).mul(sh));
          });
        });
      });
      return materialEmissive.add(glit).add(acc.mul(U.uNight).mul(1.6));
    },
  });
  markReflective(m, 0.8);
  const mesh = new THREE.Mesh(g, m);
  mesh.position.y = waterY;
  mesh.frustumCulled = false; mesh.receiveShadow = true; mesh.name = 'river-water';
  let sunL = null, look = 0;
  mesh.onBeforeRender = (renderer, scene, camera) => {
    const inv = mesh.parent ? mesh.parent.matrixWorld.elements[12] : 0;
    U.uCamX.value = Math.round((camera.position.x - inv) / 8) * 8;
    if (!sunL || --look < 0) { look = 120; sunL = null; scene.traverse((o) => { if (!sunL && o.isDirectionalLight) sunL = o; }); }
    if (sunL) { U.uSunDir.value.subVectors(sunL.position, sunL.target.position).normalize(); U.uSunI.value = Math.min(1.5, sunL.intensity / 3) * (U.uSunDir.value.y > 0.05 ? 1 : 0); }
  };
  return { mesh, material: m };
}

// ---------------------------------------------------------------- concrete with stains (bridges, skyway)
// opts: tide (water level y or null), boards (board-formed texture), graffiti (tags on vertical faces near the ground)
export function stainedConcrete(base, opts = {}) {
  const m = base.clone();
  const U = Uni({ uTide: opts.tide ?? -1e4, uBoards: opts.boards ? 1 : 0, uTags: opts.graffiti ? 1 : 0, uPanels: opts.panels ? 1 : 0 });
  if (opts.graffiti) U.uTagTex = { value: graffitiTexture() };
  m.userData.U = U;
  slots(m, {
    color: () => {
      const vCW = positionWorld, vCN = normalWorldGeometry;
      const c = materialColor.rgb.toVar();
      const hz = select(abs(vCN.x).greaterThan(abs(vCN.z)), vCW.z, vCW.x); // horizontal coordinate along a vertical face
      const vert = float(1).sub(abs(vCN.y));
      // board-formed concrete: 0.15 m boards, tie holes, construction joints every 1.2 m of height
      If(U.uBoards.greaterThan(0.5), () => {
        const b = fract(vCW.y.div(0.15));
        c.mulAssign(float(1).sub(vert.mul(step(0.93, b).mul(0.06).add(rHs(vec2(floor(vCW.y.div(0.15)), floor(hz.div(2.4)))).mul(0.04)))));
        const th = vec2(fract(hz.div(1.2)).sub(0.5), fract(vCW.y.div(1.2).add(0.5)).sub(0.5));
        c.mulAssign(float(1).sub(vert.mul(0.5).mul(float(1).sub(smoothstep(0.02, 0.035, length(th.mul(1.2)))))));
        c.mulAssign(float(1).sub(vert.mul(0.12).mul(step(abs(fract(vCW.y.div(1.2)).sub(0.5)), 0.006))));
      });
      // precast retaining-wall panels: 3 m wide, 2.5 m tall, recessed joints
      If(U.uPanels.greaterThan(0.5), () => {
        c.mulAssign(float(1).sub(vert.mul(0.45).mul(step(0.49, tmax(abs(fract(hz.div(3)).sub(0.5)), abs(fract(vCW.y.div(2.5)).sub(0.5)))))));
        c.mulAssign(float(1).sub(vert.mul(0.05).mul(rHs(vec2(floor(hz.div(3)), floor(vCW.y.div(2.5)))))));
      });
      // water staining streaks running down vertical faces, efflorescence near joints
      const st = rNs(vec2(hz.mul(2.2), vCW.y.mul(0.12))).mul(rNs(vec2(hz.mul(0.6), 3)));
      c.mulAssign(float(1).sub(vert.mul(0.32).mul(smoothstep(0.25, 0.7, st))));
      c.assign(mix(c, vec3(0.86, 0.85, 0.8), vert.mul(0.25).mul(smoothstep(0.78, 0.95, rNs(vec2(hz.mul(1.3), vCW.y.mul(2)))))));
      // undersides: grime and pigeon droppings
      const under = smoothstep(-0.4, -0.8, vCN.y);
      c.mulAssign(float(1).sub(under.mul(0.3)));
      c.assign(mix(c, vec3(0.85), under.mul(step(0.996, rHs(floor(vCW.xz.mul(14))))).mul(step(0.6, rNs(vCW.xz.mul(0.3)))).mul(0.7)));
      // tide line: wet and dark below, an algae band at the waterline
      const wet = float(1).sub(smoothstep(U.uTide.add(0.35), U.uTide.add(0.9), vCW.y));
      c.mulAssign(float(1).sub(wet.mul(0.5)));
      c.assign(mix(c, vec3(0.12, 0.16, 0.08), float(1).sub(smoothstep(0, 0.35, abs(vCW.y.sub(U.uTide).sub(0.25)))).mul(0.6).mul(step(-1e3, U.uTide))));
      if (opts.graffiti) {
        // a few tags on the lower part of vertical faces
        const cellN = floor(hz.div(7)), pick = rHs(vec2(cellN, 9));
        const tuv = vec2(fract(hz.div(7)).mul(1.6).sub(0.3), vCW.y.sub(0.5).div(2.4));
        const inside = step(0, tuv.x).mul(step(tuv.x, 1)).mul(step(0, tuv.y)).mul(step(tuv.y, 1));
        const on = U.uTags.greaterThan(0.5).and(vert.greaterThan(0.9)).and(vCW.y.lessThan(3.2)).and(vCW.y.greaterThan(0.4)).and(pick.lessThan(0.35));
        const tg = texture(U.uTagTex.value, vec2(floor(pick.mul(11.43)).add(tuv.x).mul(0.25), tuv.y));
        c.assign(mix(c, tg.rgb, select(on, tg.a.mul(0.9).mul(inside), float(0))));
      }
      return vec4(c, materialColor.a);
    },
  });
  return m;
}

let TAGS = null;
function graffitiTexture() {
  if (TAGS) return TAGS;
  // invented tags; DataTexture so the alpha does not eat the colour (canvas alpha is premultiplied)
  const W = 512, H = 128, [c, x] = canvas(W, H);
  const tags = [['ZIPPO', '#e8452c', '#ffd23a'], ['KR8', '#2c8ae8', '#ffffff'], ['NOVA', '#3ac06a', '#111111'], ['SKRT', '#c03ad0', '#f0f0f0']];
  tags.forEach(([t, a, b], k) => {
    x.save(); x.translate(k * 128 + 64, 70); x.rotate(-0.12 + k * 0.06);
    x.font = 'italic 900 40px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.lineWidth = 7; x.strokeStyle = b; x.strokeText(t, 0, 0); x.fillStyle = a; x.fillText(t, 0, 0);
    x.restore();
  });
  const img = x.getImageData(0, 0, W, H).data, data = new Uint8Array(W * H * 4);
  for (let y = 0; y < H; y++) for (let i = 0; i < W; i++) {
    const s = ((H - 1 - y) * W + i) * 4, d = (y * W + i) * 4, a = img[s + 3];
    data[d] = a ? Math.min(255, (img[s] * 255) / a) : 0; data[d + 1] = a ? Math.min(255, (img[s + 1] * 255) / a) : 0; data[d + 2] = a ? Math.min(255, (img[s + 2] * 255) / a) : 0; data[d + 3] = a;
  }
  const t = new THREE.DataTexture(data, W, H, THREE.RGBAFormat); t.colorSpace = THREE.SRGBColorSpace; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearFilter; t.needsUpdate = true;
  TAGS = t;
  return t;
}

// ---------------------------------------------------------------- quay walls: dressed stone with tide line and outlets
let STONE = null;
export function quayMaterial(waterY, curb) {
  if (!STONE) {
    const S = 512, [c, x] = canvas(S, S), [bc, bx] = canvas(S, S), r = mulberry32(19);
    x.fillStyle = '#6b6862'; x.fillRect(0, 0, S, S); bx.fillStyle = '#000'; bx.fillRect(0, 0, S, S);
    const rows = 8, rh = S / rows;
    for (let k = 0; k < rows; k++) {
      let px = -r() * 80;
      while (px < S) {
        const bw = 110 + r() * 70, l = 0.36 + r() * 0.12, g = 0.34 + r() * 0.1;
        x.fillStyle = `rgb(${l * 255},${(l - 0.01) * 255},${(l - 0.03) * 255})`; x.fillRect(px + 3, k * rh + 3, bw - 6, rh - 6);
        for (let i = 0; i < 60; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.07)`; x.fillRect(px + r() * bw, k * rh + r() * rh, 2 + r() * 4, 2); }
        bx.fillStyle = `rgb(${g * 255 + 90},${g * 255 + 90},${g * 255 + 90})`; bx.fillRect(px + 4, k * rh + 4, bw - 8, rh - 8);
        px += bw;
      }
    }
    const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace; map.wrapS = map.wrapT = THREE.RepeatWrapping; map.anisotropy = 8;
    const bump = new THREE.CanvasTexture(bc); bump.wrapS = bump.wrapT = THREE.RepeatWrapping;
    STONE = { map, bump };
  }
  const m = new THREE.MeshStandardMaterial({ map: STONE.map, bumpMap: STONE.bump, bumpScale: 3, roughness: 0.88 });
  const U = Uni({ uWaterY: waterY, uCurb: curb });
  m.userData.U = U;
  slots(m, {
    color: () => {
      const vQW = positionWorld, y = vQW.y;
      const c = materialColor.rgb.toVar();
      const tide = U.uWaterY.add(0.7).add(rNs(vec2(vQW.x.mul(0.5), 1)).mul(0.12));
      const wet = float(1).sub(smoothstep(tide.sub(0.1), tide.add(0.15), y));
      c.mulAssign(float(1).sub(wet.mul(0.55)));
      c.assign(mix(c, vec3(0.1, 0.15, 0.07), float(1).sub(smoothstep(0, 0.3, abs(y.sub(U.uWaterY).sub(0.25)))).mul(0.7)));
      // drainage outlets every 55 m with a rust/grime stain below
      const dx = mod(vQW.x.add(20), 55).sub(27.5), oy = U.uCurb.sub(1.25);
      const hole = float(1).sub(smoothstep(0.26, 0.3, length(vec2(dx, y.sub(oy)))));
      const stain = step(abs(dx), rNs(vec2(y.mul(2), 3)).mul(0.12).add(0.32)).mul(step(y, oy)).mul(float(1).sub(smoothstep(0, 2.6, oy.sub(y))));
      c.mulAssign(float(1).sub(stain.mul(0.45)));
      c.assign(mix(c, vec3(0.03), hole));
      c.assign(mix(c, vec3(0.22, 0.24, 0.25), float(1).sub(smoothstep(0.3, 0.36, length(vec2(dx, y.sub(oy))))).mul(float(1).sub(hole))));
      return vec4(c, materialColor.a);
    },
  });
  return m;
}

// stairs down to the water along a quay (adds to a ribbon/quad data set using the quad() helper)
export function quayStairs(quad, d, x0, zWall, side, curb, waterY) {
  // side: +1 = water lies toward +z of zWall
  const steps = 14, run = 0.6, w = 1.5, drop = (curb - (waterY + 0.3)) / steps;
  const Z0 = zWall, Z1 = zWall + side * w;
  const lo = Math.min(Z0, Z1), hi = Math.max(Z0, Z1);
  for (let k = 0; k < steps; k++) {
    const xa = x0 + k * run, xb = xa + run, yt = curb - (k + 1) * drop, yb = waterY - 1.5;
    quad(d, [[xa, yt, hi], [xb, yt, hi], [xb, yt, lo], [xa, yt, lo]], [0, 1, 0], [[xa / 4, hi / 4], [xb / 4, hi / 4], [xb / 4, lo / 4], [xa / 4, lo / 4]]);
    quad(d, [[xa, yt + drop, lo], [xa, yt + drop, hi], [xa, yt, hi], [xa, yt, lo]], [-1, 0, 0], [[lo / 4, (yt + drop) / 4], [hi / 4, (yt + drop) / 4], [hi / 4, yt / 4], [lo / 4, yt / 4]]);
    const zo = side > 0 ? hi : lo, n = [0, 0, side];
    quad(d, side > 0 ? [[xa, yb, zo], [xb, yb, zo], [xb, yt, zo], [xa, yt, zo]] : [[xb, yb, zo], [xa, yb, zo], [xa, yt, zo], [xb, yt, zo]], n, [[xa / 4, yb / 4], [xb / 4, yb / 4], [xb / 4, yt / 4], [xa / 4, yt / 4]]);
  }
  // landing at the bottom
  const xa = x0 + steps * run, xb = xa + 2.4, yt = waterY + 0.3;
  quad(d, [[xa, yt, hi], [xb, yt, hi], [xb, yt, lo], [xa, yt, lo]], [0, 1, 0], [[xa / 4, hi / 4], [xb / 4, hi / 4], [xb / 4, lo / 4], [xa / 4, lo / 4]]);
  const zo = side > 0 ? hi : lo;
  quad(d, side > 0 ? [[xa, waterY - 1.5, zo], [xb, waterY - 1.5, zo], [xb, yt, zo], [xa, yt, zo]] : [[xb, waterY - 1.5, zo], [xa, waterY - 1.5, zo], [xa, yt, zo], [xb, yt, zo]], [0, 0, side], [[xa / 4, 0], [xb / 4, 0], [xb / 4, 0.4], [xa / 4, 0.4]]);
  quad(d, [[xb, waterY - 1.5, lo], [xb, waterY - 1.5, hi], [xb, yt, hi], [xb, yt, lo]], [1, 0, 0], [[0, 0], [0.4, 0], [0.4, 0.4], [0, 0.4]]);
}

// bollards with a mooring ring on the quay face (instanced). spots: [{x, z, side}] side +1: water toward +z
export function bollards(spots, curb, mat) {
  const parts = [];
  const body = new THREE.CylinderGeometry(0.16, 0.19, 0.55, 6, 1, true).translate(0, 0.275, 0);
  const cap = new THREE.CylinderGeometry(0.06, 0.23, 0.12, 6, 1, true).translate(0, 0.61, 0);
  const top = new THREE.CircleGeometry(0.06, 6).rotateX(-Math.PI / 2).translate(0, 0.67, 0);
  const ring = new THREE.TorusGeometry(0.14, 0.025, 3, 6).translate(0, -0.75, 0.34);
  for (const g of [body, cap, top, ring]) { const ng = g.index ? g.toNonIndexed() : g; for (const k of Object.keys(ng.attributes)) if (!['position', 'normal'].includes(k)) ng.deleteAttribute(k); parts.push(ng); }
  const geo = mergeGeometries(parts);
  const im = new THREE.InstancedMesh(geo, mat, Math.max(1, spots.length));
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
  spots.forEach((s, i) => { q.setFromAxisAngle(up, s.side > 0 ? 0 : Math.PI); m4.compose(new THREE.Vector3(s.x, curb, s.z), q, new THREE.Vector3(1, 1, 1)); im.setMatrixAt(i, m4); });
  im.count = spots.length; im.castShadow = true; im.receiveShadow = true; im.name = 'bollards';
  im.computeBoundingSphere();
  return im;
}

// ---------------------------------------------------------------- bridge steel: rivets, splices, flood lighting
let RIVET = null;
export function archSteelMaterial() {
  if (!RIVET) {
    const S = 256, [c, x] = canvas(S, S);
    x.fillStyle = '#808080'; x.fillRect(0, 0, S, S);
    x.fillStyle = '#5a5a5a'; x.fillRect(0, 126, S, 4); x.fillRect(126, 0, 4, S); // plate seams
    x.fillStyle = '#a8a8a8'; x.fillRect(96, 0, 64, S); x.fillStyle = '#808080'; x.fillRect(100, 0, 56, S); // splice plate
    x.fillStyle = '#d0d0d0';
    for (let i = 0; i < S; i += 16) for (const cx of [8, 108, 148, 248]) { x.beginPath(); x.arc(cx, i + 8, 3.2, 0, 6.3); x.fill(); }
    for (let i = 0; i < S; i += 16) for (const cy of [8, 248]) { x.beginPath(); x.arc(i + 8, cy, 3.2, 0, 6.3); x.fill(); }
    RIVET = new THREE.CanvasTexture(c); RIVET.wrapS = RIVET.wrapT = THREE.RepeatWrapping; RIVET.repeat.set(6, 1);
  }
  const m = new THREE.MeshStandardMaterial({ color: 0xc23a1c, metalness: 0.55, roughness: 0.48, bumpMap: RIVET, bumpScale: 1.2, emissive: 0xffc890, emissiveIntensity: 0 });
  const U = Uni({ uDeckY: 4.2 });
  m.userData.U = U;
  slots(m, {
    // light rust: streaks and patches, more on undersides
    color: () => {
      const vSW = positionWorld, vSN = normalWorldGeometry;
      const rs = rNs(vSW.xz.mul(0.8).add(vSW.y.mul(0.6))).mul(rNs(vec2(vSW.x.add(vSW.z), vSW.y.mul(3)).mul(1.7)));
      const under = smoothstep(0, -0.7, vSN.y);
      return vec4(mix(materialColor.rgb, vec3(0.32, 0.16, 0.08), tclamp(smoothstep(0.35, 0.6, rs).mul(0.6).add(under.mul(0.25)), 0, 0.8)), materialColor.a);
    },
    // architectural flood lighting from the deck: strongest at the springing, fading up the arch
    emissive: () => materialEmissive.mul(float(1).sub(smoothstep(0, 14, positionWorld.y.sub(U.uDeckY))).mul(0.82).add(0.18))
      .mul(tmax(0.25, normalWorldGeometry.y.mul(0.5).add(0.6))),
  });
  return m;
}

// dark steel details: hanger cables, clamps, bearings, expansion joints
export function detailSteelMaterial() {
  return new THREE.MeshStandardMaterial({ color: 0x2c3035, metalness: 0.7, roughness: 0.42 });
}

// ---------------------------------------------------------------- floating debris (instanced cards)
export function createDebris(R, waterY, ext, U, n = 40) {
  const [c, x] = canvas(256, 64), r = mulberry32(55);
  x.clearRect(0, 0, 256, 64);
  // leaf, twig, leaf cluster, bottle
  x.fillStyle = '#7a5a20'; x.beginPath(); x.ellipse(32, 32, 26, 12, 0.4, 0, 6.3); x.fill(); x.strokeStyle = '#4a3410'; x.lineWidth = 2; x.beginPath(); x.moveTo(10, 40); x.lineTo(54, 24); x.stroke();
  x.strokeStyle = '#4a3a28'; x.lineWidth = 5; x.beginPath(); x.moveTo(70, 50); x.lineTo(124, 14); x.moveTo(100, 30); x.lineTo(118, 44); x.stroke();
  for (let k = 0; k < 5; k++) { x.fillStyle = ['#8a6a1a', '#5a6a20', '#9a4a18'][k % 3]; x.beginPath(); x.ellipse(160 + (r() - 0.5) * 30, 32 + (r() - 0.5) * 24, 12, 7, r() * 3, 0, 6.3); x.fill(); }
  x.fillStyle = '#5aa0c0'; x.fillRect(206, 24, 36, 16); x.fillRect(240, 28, 10, 8); x.fillStyle = '#e0f0f8'; x.fillRect(210, 26, 20, 4);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace;
  const g = new THREE.PlaneGeometry(0.7, 0.7).rotateX(-Math.PI / 2);
  const a = new Float32Array(n * 4);
  for (let i = 0; i < n; i++) a.set([(r() - 0.5) * 2, R.w0 + 1.5 + r() * (R.w1 - R.w0 - 3), 0.6 + r() * 0.8, Math.floor(r() * 4)], i * 4);
  g.setAttribute('aD', new THREE.InstancedBufferAttribute(a, 4));
  const m = new THREE.MeshStandardMaterial({ map: tex, alphaTest: 0.5, side: THREE.DoubleSide, roughness: 0.8 });
  const DU = { ...U, uOn: uniform(1) };
  const aD = attribute('aD', 'vec4');
  slots(m, {
    // drifts with the flow inside a window around the camera, spins slowly, bobs on the swell
    position: () => {
      const win = tmin(300, DU.uExt.mul(2));
      const dx = aD.x.mul(win).mul(0.5).add(DU.uFlowT.mul(aD.z).mul(1.6)).sub(DU.uCamX);
      const wx = DU.uCamX.add(mod(dx.add(win.mul(0.5)), win)).sub(win.mul(0.5));
      const ang = DU.uTime.mul(0.2).mul(aD.z.sub(1)).add(aD.x.mul(20));
      const P = positionGeometry, co = cos(ang), si = sin(ang);
      // GLSL mat2(c, -s, s, c) * p.xz
      const r = vec2(co.mul(P.x).add(si.mul(P.z)), si.negate().mul(P.x).add(co.mul(P.z)));
      return vec3(r.x, 0, r.y).mul(step(0.5, DU.uOn)).add(vec3(wx, swellH(vec2(wx, aD.y), DU.uTime).mul(DU.uSwell).add(0.03), aD.y));
    },
    color: () => texture(tex, vec2(aD.w.add(uv().x).mul(0.25), uv().y)),
  });
  const mesh = new THREE.InstancedMesh(g, m, n);
  mesh.position.y = waterY;
  mesh.frustumCulled = false; mesh.name = 'river-debris';
  mesh.userData.U = DU;
  return mesh;
}

// ---------------------------------------------------------------- tour boat (~250 tris)
export function createBoat() {
  const [c, x] = canvas(512, 256);
  x.fillStyle = '#f2f0ea'; x.fillRect(0, 0, 512, 128); x.fillStyle = '#1f4f8a'; x.fillRect(0, 70, 512, 22); x.fillStyle = '#b8282a'; x.fillRect(0, 96, 512, 6); // hull
  x.fillStyle = '#e8e6e0'; x.fillRect(0, 128, 512, 128);
  for (let k = 0; k < 10; k++) { x.fillStyle = '#20303c'; x.fillRect(10 + k * 50, 150, 40, 46); x.fillStyle = 'rgba(160,200,230,0.35)'; x.fillRect(12 + k * 50, 152, 16, 42); } // cabin windows
  x.fillStyle = '#1f4f8a'; x.fillRect(0, 222, 512, 12);
  const map = new THREE.CanvasTexture(c); map.colorSpace = THREE.SRGBColorSpace;
  const [ec, ex] = canvas(512, 256); ex.fillStyle = '#000'; ex.fillRect(0, 0, 512, 256);
  for (let k = 0; k < 10; k++) { ex.fillStyle = '#ffd59a'; ex.fillRect(10 + k * 50, 150, 40, 46); }
  const emis = new THREE.CanvasTexture(ec); emis.colorSpace = THREE.SRGBColorSpace;
  const mat = new THREE.MeshStandardMaterial({ map, emissiveMap: emis, emissive: 0xffffff, emissiveIntensity: 0, roughness: 0.5, metalness: 0.1 });
  const remap = (g, v0, v1) => { const uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setY(i, v0 + uv.getY(i) * (v1 - v0)); return g; };
  // hull: deck outline with a pointed bow, extruded down
  const L = 22, B = 5, sh = new THREE.Shape();
  sh.moveTo(-L / 2, -B / 2); sh.lineTo(L / 2 - 4, -B / 2); sh.quadraticCurveTo(L / 2, -B / 4, L / 2 + 0.6, 0); sh.quadraticCurveTo(L / 2, B / 4, L / 2 - 4, B / 2); sh.lineTo(-L / 2, B / 2); sh.lineTo(-L / 2, -B / 2);
  const hull = new THREE.ExtrudeGeometry(sh, { depth: 1.8, bevelEnabled: false, curveSegments: 3 });
  hull.rotateX(Math.PI / 2).translate(0, 1.2, 0); // deck at y = 1.2, keel at -0.6
  { const p = hull.attributes.position, uv = hull.attributes.uv; for (let i = 0; i < p.count; i++) uv.setXY(i, (p.getX(i) + L / 2) / L, 0.5 + ((p.getY(i) + 0.6) / 1.8) * 0.5); }
  const cabin = remap(new THREE.BoxGeometry(13, 2.1, 3.8).translate(-1.5, 2.25, 0), 0.0, 0.5);
  const roof = new THREE.BoxGeometry(14, 0.18, 4.3).translate(-1.5, 3.4, 0); remap(roof, 0.92, 0.94);
  const wheel = remap(new THREE.BoxGeometry(2.6, 1.4, 2.6).translate(4.2, 4.15, 0), 0.0, 0.5);
  const parts = [hull, cabin, roof, wheel].map((g) => { const ng = g.index ? g.toNonIndexed() : g; return ng; });
  const geo = mergeGeometries(parts);
  const mesh = new THREE.Mesh(geo, mat);
  mesh.castShadow = true; mesh.name = 'tour-boat';
  return mesh;
}

// ---------------------------------------------------------------- gulls (instanced, wings flap in the vertex shader)
export function createGulls(centers, U) {
  // local: forward +x, wings along z, up y. aW: 0 body, 1 inner wing, 2 outer wing
  const P = [], W = [], C = [];
  const tri = (a, b, c, w, col) => { P.push(...a, ...b, ...c); W.push(...w); for (let k = 0; k < 3; k++) C.push(...col); };
  const white = [0.92, 0.92, 0.9], grey = [0.62, 0.65, 0.68], tip = [0.08, 0.08, 0.09], beak = [0.9, 0.7, 0.2];
  tri([0.32, 0, 0], [-0.3, 0.04, 0.06], [-0.3, 0.04, -0.06], [0, 0, 0], white);
  tri([0.32, 0, 0], [-0.3, 0.04, -0.06], [-0.3, -0.05, 0], [0, 0, 0], white);
  tri([0.32, 0, 0], [-0.3, -0.05, 0], [-0.3, 0.04, 0.06], [0, 0, 0], white);
  tri([0.42, 0, 0], [0.32, 0.02, 0.02], [0.32, 0.02, -0.02], [0, 0, 0], beak);
  tri([-0.3, 0.04, 0.05], [-0.45, 0.02, 0.1], [-0.45, 0.02, -0.1], [0, 0, 0], white); // tail
  for (const s of [-1, 1]) {
    tri([0.12, 0.02, 0.05 * s], [-0.12, 0.02, 0.05 * s], [-0.05, 0.02, 0.45 * s], [1, 1, 1], grey);
    tri([0.12, 0.02, 0.05 * s], [-0.05, 0.02, 0.45 * s], [0.08, 0.02, 0.45 * s], [1, 1, 1], grey);
    tri([0.08, 0.02, 0.45 * s], [-0.05, 0.02, 0.45 * s], [-0.12, 0.02, 0.85 * s], [2, 2, 2], tip);
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3));
  g.setAttribute('aW', new THREE.Float32BufferAttribute(W, 1));
  g.setAttribute('color', new THREE.Float32BufferAttribute(C, 3));
  g.computeVertexNormals();
  const n = centers.length, a = new Float32Array(n * 4), b = new Float32Array(n * 4), r = mulberry32(3);
  centers.forEach((c, i) => { a.set([c.x, c.z, 10 + r() * 18, (r() < 0.5 ? -1 : 1) * (6 + r() * 4)], i * 4); b.set([c.y + 8 + r() * 14, r() * 6.28, 0.8 + r() * 0.4, r()], i * 4); });
  g.setAttribute('aG', new THREE.InstancedBufferAttribute(a, 4));
  g.setAttribute('aH', new THREE.InstancedBufferAttribute(b, 4));
  const GU = { uTime: U.uTime, uOn: uniform(1) };
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.8, side: THREE.DoubleSide });
  const aW = attribute('aW', 'float'), aG = attribute('aG', 'vec4'), aH = attribute('aH', 'vec4');
  slots(m, {
    // circling flight with flapping (or gliding) wings and a banked turn
    position: () => {
      const t = GU.uTime;
      const ga = aH.y.add(t.mul(aG.w).div(aG.z));
      const glide = smoothstep(0.2, 0.6, sin(t.mul(0.4).add(aH.w.mul(9))));
      const flap = mix(sin(t.mul(7).mul(aH.z).add(aH.w.mul(30))).mul(0.75), 0.12, glide);
      const P = positionGeometry, side = sign(P.z), zz = abs(P.z);
      const inner = aW.greaterThan(0.5), outer = aW.greaterThan(1.5);
      const py = P.y.add(select(inner, zz.mul(sin(flap)), float(0))).add(select(outer, zz.sub(0.45).mul(sin(flap)).mul(0.6), float(0)));
      const pz = select(inner, side.mul(zz).mul(cos(flap)), P.z);
      const p = vec3(P.x, py, pz).mul(1.3);
      const fwd = normalize(vec3(sin(ga).negate(), 0, cos(ga)).mul(sign(aG.w)));
      const rt0 = normalize(vec3(fwd.z, 0, fwd.x.negate())); // cross(up, fwd)
      const bank = sign(aG.w).mul(0.35);
      const up = normalize(vec3(0, 1, 0).mul(cos(bank)).add(rt0.mul(sin(bank))));
      const rt = normalize(up.cross(fwd));
      const tr = fwd.mul(p.x).add(up.mul(p.y)).sub(rt.mul(p.z))
        .add(vec3(aG.x.add(cos(ga).mul(aG.z)), aH.x.add(sin(t.mul(0.25).add(aH.w.mul(5))).mul(2)), aG.y.add(sin(ga).mul(aG.z))));
      return tr.mul(step(0.5, GU.uOn));
    },
  });
  const mesh = new THREE.InstancedMesh(g, m, n);
  mesh.frustumCulled = false; mesh.castShadow = false; mesh.name = 'gulls';
  mesh.userData.U = GU;
  return mesh;
}

// ---------------------------------------------------------------- river controller
// The world and the catalog both call update(dt, camera); options: flow speed, boat, debris, gulls, night.
export class RiverFX {
  constructor({ U, water, debris, boat, gulls, lampSpots, archMats = [], piers = [], laneZ, span, waterY }) {
    Object.assign(this, { U, water, debris, boat, gulls, lampSpots: lampSpots || [], archMats, piers, laneZ, span, waterY });
    this.speed = 1; this.boatOn = true; this.boatT = 0; this.night = 0;
  }

  setNight(v) {
    this.night = v ? 1 : 0;
    this.U.uNight.value = this.night;
    for (const m of this.archMats) m.emissiveIntensity = v ? 0.38 : 0;
    if (this.boat) this.boat.material.emissiveIntensity = v ? 1.6 : 0;
  }

  update(dt, camera, time) {
    const U = this.U;
    U.uTime.value = time;
    U.uFlowT.value += dt * this.speed;
    // boat: crosses the visible stretch, then waits before the next pass
    if (this.boat) {
      const L = this.span, sp = 5.5, period = (2 * L) / sp + 25;
      this.boatT = (this.boatT + dt) % period;
      const t = this.boatT, x = -L + t * sp;
      const vis = this.boatOn && t * sp < 2 * L && Math.abs(x) < L - 11;
      this.boat.visible = vis;
      if (vis) {
        const sw = Math.sin(x * 0.09 + time * 0.7) * 0.6 + Math.sin(x * 0.05 - this.laneZ * 0.11 + time * 0.45) * 0.4;
        this.boat.position.set(x, this.waterY + sw * U.uSwell.value - 0.1, this.laneZ);
        this.boat.rotation.set(Math.sin(time * 0.8) * 0.015, 0, Math.sin(time * 0.6) * 0.012);
      }
      U.uBoat.value.set(x + 11, this.laneZ, 1, vis ? 1 : 0);
    }
    // nearest piers (foam, ripples and wakes)
    if (camera && this.piers.length) {
      const cx = camera.position.x, cz = camera.position.z;
      const near = this.piers.length > MAX_PIERS ? this.piers.map((p) => [p, (p.x - cx) ** 2 + (p.z - cz) ** 2]).sort((a, b) => a[1] - b[1]).map((a) => a[0]) : this.piers;
      U.uPiers.value.forEach((v, i) => { const p = near[i]; if (p) v.set(p.x, p.z, p.hx, p.hz); else v.set(0, 0, -1, -1); });
    }
    // nearest lamps for the reflection streaks
    if (this.night && camera && this.lampSpots.length) {
      const cx = camera.position.x, cz = camera.position.z;
      const near = this.lampSpots.map((l) => [l, (l.x - cx) ** 2 + (l.z - cz) ** 2]).sort((a, b) => a[1] - b[1]).slice(0, MAX_LAMPS);
      U.uLamps.value.forEach((v, i) => { const l = near[i]?.[0]; if (l) v.set(l.x, l.y + 5.6, l.z, 1); else v.w = 0; });
    }
  }
}
