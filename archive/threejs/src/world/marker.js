// Career location marker as a sci-fi hologram (createLocationMarker in OpenWorld wraps this).
// Five draws: ground decal (ripples, hex grid, colour wash), energy ring (flowing noise, rotating
// dashes), beam (fresnel edges, turbulence, wobble; fades as you approach), holographic 3D icon
// (scanlines, chromatic offset, flicker; with a billboard difficulty label on events) and rising GPU
// particles (with a burst when the player enters). The flat sprite icon is the distant LOD.
import * as THREE from 'three';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, vec2, vec3, vec4, float, uv, fract, sin, cos, dot, floor, mix, smoothstep, step, abs, length, atan, pow, mod,
  max as tmax, normalize, positionGeometry, positionLocal, normalLocal, normalView, positionViewDirection, attribute,
  varyingProperty, modelViewMatrix, modelWorldMatrix, cameraProjectionMatrix, texture, select, Loop, int,
} from 'three/tsl';
import { U as Uni, spriteGeometry, spriteClip, pointCoord, fxOut } from '../core/nodeMat.js';

// value noise (same hash and fade as the old GLSL)
const mh = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
const mn = (p) => {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  return mix(mix(mh(i), mh(i.add(vec2(1, 0))), f.x), mix(mh(i.add(vec2(0, 1))), mh(i.add(vec2(1, 1))), f.x), f.y);
};
const fresnelV = (n) => abs(dot(normalize(n), positionViewDirection));
function addMat(fragment, { side = THREE.FrontSide, polygonOffsetFactor = 0, vertex = null } = {}) {
  const m = new NodeMaterial();
  m.transparent = true; m.depthWrite = false; m.blending = THREE.AdditiveBlending; m.side = side;
  if (polygonOffsetFactor) { m.polygonOffset = true; m.polygonOffsetFactor = polygonOffsetFactor; }
  if (vertex) m.vertexNode = vertex;
  m.fragmentNode = fragment;
  return fxOut(m);
}

// ---------------------------------------------------------------- icon shapes (unit size, centred)
function arcPts(cx, cy, r, a0, a1, n) { const p = []; for (let k = 0; k <= n; k++) { const a = a0 + ((a1 - a0) * k) / n; p.push(new THREE.Vector2(cx + Math.cos(a) * r, cy + Math.sin(a) * r)); } return p; }
function strokeShape(center, w) {
  // a thick polyline: offset the centre line both ways
  const L = [], R = [];
  for (let k = 0; k < center.length; k++) {
    const a = center[Math.max(0, k - 1)], b = center[Math.min(center.length - 1, k + 1)];
    const tx = b.x - a.x, ty = b.y - a.y, l = Math.hypot(tx, ty) || 1, nx = -ty / l, ny = tx / l;
    L.push(new THREE.Vector2(center[k].x + nx * w, center[k].y + ny * w)); R.push(new THREE.Vector2(center[k].x - nx * w, center[k].y - ny * w));
  }
  return new THREE.Shape([...L, ...R.reverse()]);
}
function iconShapes(kind) {
  if (kind === 'G') {
    const ri = 0.6, yb = -0.28, xb = Math.sqrt(ri * ri - yb * yb);
    const pts = [...arcPts(0, 0, 1, 0.6, Math.PI * 2, 14), new THREE.Vector2(0.18, 0), new THREE.Vector2(0.18, yb), ...arcPts(0, 0, ri, Math.PI * 2 + Math.atan2(yb, xb), 0.75, 12)];
    return [new THREE.Shape(pts)];
  }
  if (kind === '$') {
    const c = [...arcPts(0, 0.42, 0.42, 0.35, Math.PI * 1.5, 9), ...arcPts(0, -0.42, 0.42, Math.PI * 0.5, -Math.PI + 0.35, 9)];
    const bar = new THREE.Shape([new THREE.Vector2(-0.08, -1.08), new THREE.Vector2(0.08, -1.08), new THREE.Vector2(0.08, 1.08), new THREE.Vector2(-0.08, 1.08)]);
    return [strokeShape(c, 0.14), bar];
  }
  if (kind === 'T') return [new THREE.Shape([[-0.95, 1], [0.95, 1], [0.95, 0.66], [0.17, 0.66], [0.17, -1], [-0.17, -1], [-0.17, 0.66], [-0.95, 0.66]].map(([x, y]) => new THREE.Vector2(x, y)))];
  // chequered flag: pole and a gently waved cloth
  const pole = new THREE.Shape([[-0.82, -1.05], [-0.68, -1.05], [-0.68, 1.05], [-0.82, 1.05]].map(([x, y]) => new THREE.Vector2(x, y)));
  const top = [], bot = [];
  for (let k = 0; k <= 8; k++) { const x = -0.68 + (k / 8) * 1.6, w = Math.sin((k / 8) * Math.PI * 1.6) * 0.1; top.push(new THREE.Vector2(x, 1.0 + w)); bot.push(new THREE.Vector2(x, 0.0 + w)); }
  return [pole, new THREE.Shape([...top, ...bot.reverse()])];
}

let LABELS = {};
function labelTexture(text) {
  if (LABELS[text]) return LABELS[text];
  const c = document.createElement('canvas'); c.width = 256; c.height = 64;
  const x = c.getContext('2d');
  x.fillStyle = '#fff'; x.font = 'italic 900 44px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.fillText(text.toUpperCase(), 128, 34);
  x.fillRect(20, 6, 216, 3); x.fillRect(20, 56, 216, 3);
  const t = new THREE.CanvasTexture(c);
  LABELS[text] = t;
  return t;
}

// ---------------------------------------------------------------- the marker
// kind: 'G' | '$' | 'T' | 'flag'; spriteTex: the flat icon (distant LOD); label: e.g. 'Hard' (events)
export function createMarker(kind, color, spriteTex, label = null) {
  const g = new THREE.Group();
  const col = new THREE.Color(color);
  const U = Uni({ color: col.clone(), time: 0, strength: 1, uNear: 0, uFade: 1, uBurst: -100, uPulse: 1, uPulseSpeed: 1 });
  // -- ground decal: ripples, hex grid, soft edge, colour wash
  const discMat = addMat(Fn(() => {
    const p = uv().sub(0.5).mul(11), r = length(p).div(5.5);
    const edge = smoothstep(1, 0.72, r);
    const rip = float(0).toVar();
    for (let k = 0; k < 3; k++) {
      const ph = fract(U.time.mul(0.35).mul(U.uPulseSpeed).add(k / 3));
      rip.addAssign(smoothstep(0.035, 0, abs(r.sub(ph.mul(0.95)))).mul(float(1).sub(ph)));
    }
    // hex grid
    const h = p.mul(1.6), hq = vec2(h.x.add(h.y.mul(0.57735)), h.y.mul(1.1547));
    const f = fract(hq).sub(0.5), hex = smoothstep(0.47, 0.5, tmax(abs(f.x), abs(f.y)));
    const scan = sin(p.y.mul(18).sub(U.time.mul(4))).mul(0.5).add(0.5);
    const a = U.uNear.mul(0.22).add(0.16).mul(float(1).sub(r)).add(rip.mul(0.6).mul(U.uPulse))
      .add(hex.mul(0.12).mul(scan.mul(0.4).add(0.6)).mul(float(1).sub(r.mul(0.6))));
    return vec4(U.color.mul(a).mul(edge).mul(U.strength).mul(U.uNear.mul(0.8).add(1)), 1);
  })(), { polygonOffsetFactor: -4 });
  const disc = new THREE.Mesh(new THREE.PlaneGeometry(11, 11).rotateX(-Math.PI / 2), discMat);
  disc.position.y = 0.035; disc.renderOrder = 2;
  // -- energy ring with rotating dashes
  const ringMat = addMat(Fn(() => {
    const vP = positionLocal, r = length(vP.xz), ang = atan(vP.z, vP.x);
    const band = smoothstep(3.85, 3.95, r).mul(smoothstep(4.12, 4.02, r));
    const flow = mn(vec2(ang.mul(6).sub(U.time.mul(3).mul(U.uPulseSpeed)), r.mul(3)));
    const dash = step(0.5, fract(ang.div(6.2832).mul(28).add(U.time.mul(0.12).mul(U.uPulseSpeed)))).mul(smoothstep(4.2, 4.25, r)).mul(smoothstep(4.4, 4.33, r));
    const a = band.mul(flow.mul(0.9).add(0.55)).add(dash.mul(0.8));
    return vec4(U.color.mul(2).mul(a).mul(U.strength), 1);
  })(), { polygonOffsetFactor: -5 });
  const ring = new THREE.Mesh(new THREE.RingGeometry(3.85, 4.4, 48, 1).rotateX(-Math.PI / 2), ringMat);
  ring.position.y = 0.04; ring.renderOrder = 2;
  // -- beam: fresnel edges, turbulence, wobble; fades as you get close
  const beamMat = addMat(Fn(() => {
    const vUv = uv(), vY = vUv.y;
    const fr = pow(float(1).sub(fresnelV(normalView)), 2);
    const turb = mn(vec2(vUv.x.mul(14), vUv.y.mul(9).sub(U.time.mul(1.6)))).mul(0.6).add(mn(vec2(vUv.x.mul(31), vUv.y.mul(21).sub(U.time.mul(2.7)))).mul(0.4));
    const a = pow(float(1).sub(vY), 1.6).mul(fr.mul(0.8).add(0.12)).mul(turb.mul(0.6).add(0.55)).mul(smoothstep(0, 0.04, vY));
    return vec4(U.color.mul(a).mul(U.strength).mul(U.uFade), 1);
  })(), { side: THREE.DoubleSide });
  beamMat.positionNode = Fn(() => {
    const p = positionLocal, y = uv().y;
    return vec3(p.x.add(sin(p.y.mul(0.25).add(U.time.mul(1.7))).mul(0.18).mul(y)), p.y, p.z.add(cos(p.y.mul(0.21).sub(U.time.mul(1.3))).mul(0.18).mul(y)));
  })();
  beamMat.uniforms = U; // OpenWorld sets beamMat.uniforms.strength
  const beam = new THREE.Mesh(new THREE.CylinderGeometry(3.2, 3.6, 60, 16, 6, true), beamMat);
  beam.position.y = 30; beam.renderOrder = 3;
  // -- holographic icon (+ billboard label for events)
  const shapes = iconShapes(kind);
  let ig = new THREE.ExtrudeGeometry(shapes, { depth: 0.24, bevelEnabled: false, curveSegments: 6 }).translate(0, 0, -0.12);
  ig = ig.index ? ig.toNonIndexed() : ig;
  ig.deleteAttribute('uv');
  ig.setAttribute('aLabel', new THREE.Float32BufferAttribute(new Float32Array(ig.attributes.position.count), 1));
  if (label) {
    const lq = new THREE.PlaneGeometry(2.4, 0.6).toNonIndexed(); lq.deleteAttribute('uv');
    const lp = lq.attributes.position; for (let i = 0; i < lp.count; i++) lp.setY(i, lp.getY(i) - 1.75); // offset from the icon centre
    lq.setAttribute('aLabel', new THREE.Float32BufferAttribute(new Float32Array(lp.count).fill(1), 1));
    const merged = new THREE.BufferGeometry();
    for (const k of ['position', 'normal', 'aLabel']) { const a = ig.attributes[k], b = lq.attributes[k]; const arr = new Float32Array(a.array.length + b.array.length); arr.set(a.array); arr.set(b.array, a.array.length); merged.setAttribute(k, new THREE.BufferAttribute(arr, a.itemSize)); }
    ig.dispose(); lq.dispose(); ig = merged;
  }
  const labelTex = label ? labelTexture(label) : null;
  const HU = Uni({ uFlag: kind === 'flag' ? 1 : 0, uPop: 0 });
  const aLabel = attribute('aLabel', 'float');
  const vLuv = varyingProperty('vec2', 'vHoloLuv');
  const holoVertex = Fn(() => {
    const P = positionGeometry;
    // billboard: the label keeps facing the camera while the icon spins
    const c = modelViewMatrix.mul(vec4(0, -1.75, 0, 1));
    const lbl = cameraProjectionMatrix.mul(c.add(vec4(P.x, P.y.add(1.75), 0, 0).mul(length(modelWorldMatrix.element(0).xyz))));
    vLuv.assign(vec2(P.x.div(2.4).add(0.5), P.y.add(1.75).div(0.6).add(0.5)));
    return select(aLabel.greaterThan(0.5), lbl, cameraProjectionMatrix.mul(modelViewMatrix.mul(vec4(P, 1))));
  })();
  const holoMat = addMat(Fn(() => {
    const vO = positionGeometry;
    const flick = float(1).sub(step(0.965, mh(vec2(floor(U.time.mul(14)), 3))).mul(0.7));
    const scan = (y) => smoothstep(0.3, 0.7, fract(y.mul(14).sub(U.time.mul(1.5)))).mul(0.45).add(0.55);
    const labelA = labelTex ? texture(labelTex, vLuv).a : float(0);
    const labelOut = vec4(U.color.mul(1.6).mul(labelA).mul(flick).mul(U.strength), 1);
    const fr = pow(float(1).sub(fresnelV(normalView)), 1.5);
    const c = vec3(scan(vO.y.add(0.012)), scan(vO.y), scan(vO.y.sub(0.012))); // chromatic offset
    const q = floor(vO.xy.sub(vec2(-0.66, 0)).div(0.2));
    const check = select(mod(q.x.add(q.y), 2).lessThan(0.5), float(1.3), float(0.35));
    const body = fr.mul(0.9).add(0.35).mul(select(HU.uFlag.greaterThan(0.5).and(vO.x.greaterThan(-0.66)), check, float(1)));
    const iconOut = vec4(U.color.mul(c).mul(body).mul(HU.uPop.mul(2).add(2.3)).mul(flick).mul(U.strength), 1);
    return select(aLabel.greaterThan(0.5), labelOut, iconOut);
  })(), { side: THREE.DoubleSide, vertex: holoVertex });
  const holo = new THREE.Mesh(ig, holoMat);
  holo.scale.setScalar(1.35); holo.position.y = 6.5; holo.renderOrder = 4; holo.name = 'holo-icon';
  // -- flat sprite: the distant LOD
  const icon = new THREE.Sprite(new THREE.SpriteMaterial({ map: spriteTex, depthWrite: false, transparent: true }));
  icon.scale.set(4.2, 4.2, 1); icon.position.y = 6.5; icon.visible = false;
  // -- particles rising inside the beam (+ a burst): instanced quads
  const N = 160, pa = new Float32Array(N * 4);
  for (let i = 0; i < N; i++) { pa[i * 4] = Math.random() * 6.2832; pa[i * 4 + 1] = Math.sqrt(Math.random()) * 3.2; pa[i * 4 + 2] = Math.random(); pa[i * 4 + 3] = Math.random(); }
  const pg = new THREE.BufferGeometry();
  pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(N * 3), 3));
  pg.setAttribute('aP', new THREE.BufferAttribute(pa, 4));
  spriteGeometry(pg);
  const aP = attribute('aP', 'vec4');
  const vA = varyingProperty('float', 'vMarkA');
  const pm = addMat(Fn(() => {
    const d = length(pointCoord.sub(0.5)).mul(2);
    return vec4(U.color.mul(1.8).mul(float(1).sub(d).max(0)).mul(vA).mul(U.strength), 1);
  })(), {
    vertex: Fn(() => {
      const tb = U.time.sub(U.uBurst), burst = step(0, tb).mul(float(1).sub(smoothstep(0, 1.6, tb)));
      const sp = aP.z.mul(0.08).add(0.08);
      const ph = fract(aP.w.add(U.time.mul(sp)));
      const ang = aP.x.add(U.time.mul(0.3).mul(aP.z.sub(0.5)));
      const rad = aP.y.mul(burst.mul(0.8).add(1));
      const y = ph.mul(22).mul(aP.z.mul(0.6).add(0.4)).add(burst.mul(tb).mul(aP.z.mul(10).add(6)));
      const p = vec3(cos(ang).mul(rad), y, sin(ang).mul(rad));
      vA.assign(sin(ph.mul(3.1416)).mul(tmax(U.uFade, burst).mul(0.65).add(0.35)).add(burst));
      // was (2 + 3z + 3 burst) * 30 / depth pixels: ~0.035 m per unit at 1080p
      return spriteClip(p, aP.z.mul(3).add(2).add(burst.mul(3)).mul(0.035));
    })(),
  });
  const particles = new THREE.Mesh(pg, pm); particles.renderOrder = 5; particles.name = 'marker-particles'; particles.frustumCulled = false;
  g.add(disc, ring, beam, holo, icon, particles);
  for (const m of [disc, ring, beam, holo, particles]) m.userData.noShadow = true;

  let inside = false, pop = 0, spin = 0, last = 0;
  const mk = {
    group: g, ring, disc, beam, icon, beamMat, holo, particles, U,
    pulse: true,
    // the player drove into the ring: faster pulse, icon pop, particle burst
    enter() { U.uBurst.value = U.time.value; pop = 1; },
    // time: seconds; dist: horizontal distance to the player (or the camera); far: distance for the sprite LOD
    update(time, dist = 30, { far = 90, fade = true } = {}) {
      const dt = Math.min(0.1, Math.max(0, time - last)); last = time;
      U.time.value = time;
      const now = dist < 4.4;
      if (now && !inside) mk.enter();
      inside = now;
      U.uPulseSpeed.value += ((inside ? 3 : 1) - U.uPulseSpeed.value) * Math.min(1, dt * 4);
      U.uFade.value = fade ? THREE.MathUtils.smoothstep(dist, 12, 45) : 1;
      U.uNear.value = 1 - THREE.MathUtils.smoothstep(dist, 8, 45);
      U.uPulse.value = mk.pulse ? 1 : 0;
      pop = Math.max(0, pop - dt * 1.6);
      HU.uPop.value = pop;
      spin += dt * (0.7 + pop * 4);
      const bob = mk.pulse ? Math.sin(time * 2 + g.position.x) * 0.35 : 0;
      const lod = dist > far;
      holo.visible = !lod; icon.visible = lod;
      holo.rotation.y = spin; holo.position.y = icon.position.y = 6.5 + bob;
      holo.scale.setScalar(1.35 * (1 + Math.sin(pop * Math.PI) * 0.35));
      ring.scale.setScalar(mk.pulse ? 1 + Math.sin(time * 3 * U.uPulseSpeed.value) * 0.03 : 1);
      // a slow colour shimmer around the base colour
      U.color.value.copy(col).offsetHSL(Math.sin(time * 0.5 + g.position.z) * 0.02, 0, Math.sin(time * 0.8) * 0.03);
    },
    dispose() { for (const m of [disc, ring, beam, holo, particles]) { m.geometry.dispose(); m.material.dispose(); } icon.material.dispose(); },
  };
  return mk;
}
