// Circuit surface detail: everything here is texture/shader work, so it costs no triangles.
// - asphalt: two-scale aggregate detail (kills tiling), rubbered racing line, braking-zone tyre
//   marks, patch repairs, crack sealant, chipped and slightly raised paint, optional wet puddles
// - kerb, barrier, catch-fence and paving textures
import * as THREE from 'three';
import { mulberry32 } from '../core/textures.js';
import { markReflective } from '../core/TracedLighting.js';
import {
  texture, uv, attribute, vec2, vec3, vec4, float, mix, smoothstep, step, select, exp, abs, sin, fract, floor, dot, sign, cross,
  length, normalize, dFdx, dFdy, clamp as tclamp, max as tmax, positionView, positionWorld, normalView,
  materialColor, materialRoughness, materialNormal,
} from 'three/tsl';
import { U as Uni, shadowOpaque } from '../core/nodeMat.js';

const cache = new Map();
const once = (k, f) => { if (!cache.has(k)) cache.set(k, f()); return cache.get(k); };
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
function heightNormal(src, strength, wrap = true) {
  const w = src.width, h = src.height, d = src.getContext('2d').getImageData(0, 0, w, h).data;
  const H = (x, y) => { x = wrap ? (x + w) % w : Math.min(w - 1, Math.max(0, x)); y = wrap ? (y + h) % h : Math.min(h - 1, Math.max(0, y)); return d[(y * w + x) * 4] / 255; };
  const [c, x] = canvas(w, h), img = x.createImageData(w, h);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
    const nx = (H(i - 1, j) - H(i + 1, j)) * strength, ny = (H(i, j + 1) - H(i, j - 1)) * strength, l = Math.hypot(nx, ny, 1), k = (j * w + i) * 4;
    img.data[k] = (nx / l * 0.5 + 0.5) * 255; img.data[k + 1] = (ny / l * 0.5 + 0.5) * 255; img.data[k + 2] = (1 / l * 0.5 + 0.5) * 255; img.data[k + 3] = 255;
  }
  x.putImageData(img, 0, 0);
  return c;
}
const tex = (c, srgb, repeat = true) => {
  const t = new THREE.CanvasTexture(c);
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  t.anisotropy = 8;
  return t;
};
// tileable value noise on a canvas-sized grid
function tileNoise(size, cells, seed) {
  const r = mulberry32(seed), g = new Float32Array(cells * cells).map(() => r());
  const out = new Float32Array(size * size);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const fx = (x / size) * cells, fy = (y / size) * cells, x0 = Math.floor(fx), y0 = Math.floor(fy), tx = fx - x0, ty = fy - y0;
    const a = g[(y0 % cells) * cells + (x0 % cells)], b = g[(y0 % cells) * cells + ((x0 + 1) % cells)];
    const c = g[((y0 + 1) % cells) * cells + (x0 % cells)], d = g[((y0 + 1) % cells) * cells + ((x0 + 1) % cells)];
    const u = tx * tx * (3 - 2 * tx), v = ty * ty * (3 - 2 * ty);
    out[y * size + x] = a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
  }
  return out;
}

// ---------------------------------------------------------------- asphalt detail (1 m tile)
// R: albedo variation, G: roughness variation, B: height (aggregate stones), A: long-streak noise
export function asphaltDetailTexture() {
  return once('asphaltDetail', () => {
    const S = 256, r = mulberry32(77);
    const n1 = tileNoise(S, 8, 3), n2 = tileNoise(S, 32, 5), n3 = tileNoise(S, 4, 9);
    const hgt = new Float32Array(S * S);
    for (let i = 0; i < S * S; i++) hgt[i] = n2[i] * 0.35;
    // aggregate stones: small rounded bumps
    for (let k = 0; k < 900; k++) {
      const cx = r() * S, cy = r() * S, rad = 1 + r() * 2.6, hh = 0.3 + r() * 0.5;
      for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) {
        const d = Math.hypot(x, y) / rad; if (d > 1) continue;
        const px = (Math.floor(cx + x) + S) % S, py = (Math.floor(cy + y) + S) % S;
        hgt[py * S + px] = Math.max(hgt[py * S + px], hh * Math.sqrt(1 - d * d));
      }
    }
    // raw RGBA data (a canvas would premultiply by alpha and destroy RGB where A is low)
    const data = new Uint8Array(S * S * 4);
    for (let i = 0; i < S * S; i++) {
      data[i * 4] = Math.min(1, 0.35 + 0.35 * n1[i] + hgt[i] * 0.4) * 255;
      data[i * 4 + 1] = Math.max(0, Math.min(1, 0.3 + 0.5 * n2[i] - hgt[i] * 0.3)) * 255;
      data[i * 4 + 2] = Math.min(1, hgt[i]) * 255;
      data[i * 4 + 3] = n3[i] * 255;
    }
    const t = new THREE.DataTexture(data, S, S, THREE.RGBAFormat);
    t.wrapS = t.wrapT = THREE.RepeatWrapping; t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter;
    t.generateMipmaps = true; t.anisotropy = 8; t.needsUpdate = true;
    return t;
  });
}

// per-ring racing data for the road sweep: x = racing-line position across (0..1), y = braking zone
export function racingData(T) {
  const N = T.N, hw = T.halfWidth, c = new Float32Array(N + 1), line = new Float32Array(N + 1), brake = new Float32Array(N + 1);
  for (let i = 0; i <= N; i++) c[i] = Math.tanh(T.curv[i % N] * 95);
  const at = (i) => c[((i % N) + N) % N];
  for (let i = 0; i <= N; i++) {
    // inside at the apex, outside before and after the corner
    const lat = hw * 0.62 * (-at(i) + 0.85 * 0.5 * (at(i - 14) + at(i + 14)) * 0.9);
    line[i] = THREE.MathUtils.clamp(0.5 + lat / (2 * hw), 0.12, 0.88);
    let ahead = 0;
    for (let k = 3; k <= 22; k++) ahead = Math.max(ahead, Math.abs(at(i + k)));
    brake[i] = THREE.MathUtils.smoothstep(ahead, 0.25, 0.55) * (1 - THREE.MathUtils.smoothstep(Math.abs(at(i)), 0.2, 0.5));
  }
  const sm = (a, w) => { const o = new Float32Array(a.length); for (let i = 0; i < a.length; i++) { let s = 0; for (let k = -w; k <= w; k++) s += a[((i + k) % N + N) % N]; o[i] = s / (2 * w + 1); } return o; };
  return { line: sm(line, 6), brake: sm(brake, 3) };
}

const tHash = (p) => fract(sin(dot(p, vec2(127.1, 311.7))).mul(43758.5453));
// bump from a height in screen space (the trick three.js uses for bump maps); pos, n in view space
function tBump(pos, n, h) {
  const dpx = dFdx(pos), dpy = dFdy(pos), dhx = dFdx(h), dhy = dFdy(h);
  const r1 = cross(dpy, n), r2 = cross(n, dpx), det = dot(dpx, r1);
  const g = r1.mul(dhx).add(r2.mul(dhy)).mul(sign(det));
  return normalize(n.mul(abs(det)).sub(g));
}
// slot already set by an earlier patch, else the material default (patches compose)
const prevOr = (node, fallback) => node ?? fallback;

// asphalt shader on top of the road material. uv.x = across (0..1 over `width` m), uv.y = metres / texLen.
// Optional per-vertex aRace (racing line, braking) from racingData(); uWet shows puddles.
export function patchAsphalt(mat, { width = 16, texLen = 16, race = true } = {}) {
  const detail = asphaltDetailTexture();
  const U = { uDetail: { value: detail }, ...Uni({ uWet: 0 }) };
  mat.userData.asphalt = U;
  markReflective(mat, 0.7);
  const baseColor = prevOr(mat.colorNode, materialColor), baseRough = prevOr(mat.roughnessNode, materialRoughness);
  const baseNormal = prevOr(mat.normalNode, materialNormal);
  // one graph shared by the colour, roughness and normal slots
  const vUv = uv(), m = vec2(vUv.x.mul(width), vUv.y.mul(texLen)); // metres
  const fade = smoothstep(60, 6, length(positionView));
  const d1 = texture(detail, m), d2 = texture(detail, m.mul(0.23).add(0.37));
  const c0 = vec4(baseColor).rgb;
  const paint0 = smoothstep(0.32, 0.5, dot(c0, vec3(0.3, 0.59, 0.11)));
  // chipped paint: holes where the aggregate shows through, more toward the edges of a line
  const chip = step(0.8, d1.b.add(d2.a.mul(0.3))).mul(paint0);
  const c1 = mix(c0, vec3(0.07).mul(d1.r.mul(0.4).add(0.8)), chip);
  const aPaint = paint0.mul(float(1).sub(chip));
  const c2 = c1.mul(mix(mix(d1.r, d2.r, 0.5).mul(0.36).add(0.82), 1, aPaint.mul(0.7)));
  // repairs: a patch in some 4 x 9 m cells, a crack-sealant line in others
  const cm = vec2(m.x.div(4), m.y.div(9)), cl = fract(cm), h = tHash(floor(cm));
  const isPatch = step(0.88, h), isCrack = step(0.8, h).mul(float(1).sub(isPatch));
  const q = abs(cl.sub(0.5)).sub(vec2(fract(h.mul(7)).mul(0.1).add(0.28), 0.22));
  const qm = tmax(q.x, q.y);
  const inP = step(qm, 0).mul(isPatch), edge = float(1).sub(step(0.015, abs(qm))).mul(isPatch);
  const cx = sin(cl.y.mul(5).add(h.mul(40))).mul(0.22).add(sin(cl.y.mul(23).add(h.mul(9))).mul(0.06)).add(0.5);
  const crack = float(1).sub(smoothstep(0.004, 0.011, abs(cl.x.sub(cx)))).mul(isCrack);
  let col = mix(c2, c2.mul(0.72), inP.mul(float(1).sub(aPaint))).mul(float(1).sub(edge.mul(0.5))).mul(float(1).sub(crack.mul(0.6)));
  let gloss = inP.mul(0.1).add(edge.mul(0.3)).add(crack.mul(0.12));
  const height = d1.b.mul(0.6).add(d2.b.mul(0.4)).mul(0.004).mul(fade).add(aPaint.mul(0.0012)).add(crack.mul(0.0008));
  // racing line: rubbered, darker and polished, with two wheel tracks; braking-zone tyre marks
  if (race) {
    const aRace = attribute('aRace', 'vec2');
    const dx = vUv.x.sub(aRace.x).mul(width);
    const line = exp(dx.mul(dx).div(-2.2));
    const tq = abs(dx).sub(0.8).div(0.32), tracks = exp(tq.mul(tq).negate());
    const streak = smoothstep(0.45, 0.75, texture(detail, vec2(m.x.mul(0.35), m.y.mul(0.012))).a).mul(smoothstep(0.3, 0.9, texture(detail, vec2(m.x.mul(0.9), m.y.mul(0.05))).g));
    const on = step(0, aRace.x);
    const aRub = line.mul(0.16).add(tracks.mul(0.12)).add(tracks.mul(streak).mul(aRace.y).mul(0.65)).mul(on);
    col = col.mul(float(1).sub(aRub.mul(float(1).sub(aPaint.mul(0.4)))));
    gloss = gloss.add(line.mul(0.22).mul(on));
  }
  // wet puddles (world-space mask)
  const wn = texture(detail, positionWorld.xz.mul(0.013)).a.mul(0.65).add(texture(detail, positionWorld.xz.mul(0.05).add(0.3)).r.mul(0.35));
  const aWet = smoothstep(0.42, 0.48, wn).mul(U.uWet);
  col = col.mul(float(1).sub(aWet.mul(0.55)));
  mat.colorNode = shadowOpaque(vec4(col, vec4(baseColor).a));
  const rough = tclamp(baseRough.mul(float(1).sub(gloss)).mul(float(1).sub(aPaint.mul(0.25))), 0.05, 1);
  mat.roughnessNode = mix(rough, 0.04, aWet);
  mat.normalNode = normalize(mix(tBump(positionView, baseNormal, height), normalView, aWet));
  mat.needsUpdate = true;
  return U;
}

// ---------------------------------------------------------------- kerb (u across, v = 2 m along)
export function kerbTextures() {
  return once('kerb', () => {
    const W = 256, H = 512, r = mulberry32(31);
    const [c, x] = canvas(W, H), [hc, hx] = canvas(W, H);
    for (let k = 0; k < 2; k++) { x.fillStyle = k ? '#e9e6df' : '#c8181a'; x.fillRect(0, k * 256, W, 256); }
    hx.fillStyle = '#808080'; hx.fillRect(0, 0, W, H);
    // worn paint: grey concrete shows through in blotches, mostly where the tyres run (inner half)
    for (let i = 0; i < 1400; i++) {
      const px = r() * W, py = r() * H, wear = px < W * 0.6 ? 0.5 : 0.2;
      if (r() > wear) continue;
      x.fillStyle = `rgba(120,118,112,${0.25 + r() * 0.5})`; x.beginPath(); x.ellipse(px, py, 1 + r() * 5, 1 + r() * 3, r() * 3, 0, 6.3); x.fill();
      hx.fillStyle = 'rgba(0,0,0,0.25)'; hx.fillRect(px, py, 2, 2);
    }
    // tyre rubber smeared along the top edge (inner side), streaks along the track
    for (let i = 0; i < 260; i++) {
      const px = r() * W * 0.55, py = r() * H, len = 20 + r() * 90;
      x.fillStyle = `rgba(15,15,15,${0.08 + r() * 0.25})`; x.fillRect(px, py, 2 + r() * 8, len);
    }
    // block joints
    x.fillStyle = 'rgba(0,0,0,0.5)'; x.fillRect(0, 0, W, 3); x.fillRect(0, 256, W, 3);
    hx.fillStyle = '#404040'; hx.fillRect(0, 0, W, 3); hx.fillRect(0, 256, W, 3);
    for (let i = 0; i < 4000; i++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.05)`; x.fillRect(r() * W, r() * H, 2, 2); }
    return { map: tex(c, true), normalMap: tex(heightNormal(hc, 2), false) };
  });
}

// ---------------------------------------------------------------- barrier: 16 m along, 4 m segments
export function barrierTextures() {
  return once('barrier2', () => {
    const W = 1024, H = 128, r = mulberry32(13);
    const [c, x] = canvas(W, H), [hc, hx] = canvas(W, H);
    const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#c9c6bf'); g.addColorStop(1, '#a9a69f');
    x.fillStyle = g; x.fillRect(0, 0, W, H);
    hx.fillStyle = '#808080'; hx.fillRect(0, 0, W, H);
    for (let i = 0; i < 9000; i++) { const a = 0.04 + r() * 0.06; x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},${a})`; const px = r() * W, py = r() * H; x.fillRect(px, py, 1 + r() * 2, 1 + r() * 2); hx.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.2)`; hx.fillRect(px, py, 2, 2); }
    // red/white paint band near the top
    for (let k = 0; k < 8; k++) { x.fillStyle = k % 2 ? 'rgba(235,235,230,0.85)' : 'rgba(190,20,20,0.85)'; x.fillRect(k * 128, 6, 128, 16); }
    // dirt streaks rising from the base, drips from the top
    for (let i = 0; i < 160; i++) { const px = r() * W, hh = 10 + r() * 40; const gg = x.createLinearGradient(0, H, 0, H - hh); gg.addColorStop(0, 'rgba(70,58,40,0.45)'); gg.addColorStop(1, 'rgba(70,58,40,0)'); x.fillStyle = gg; x.fillRect(px, H - hh, 3 + r() * 10, hh); }
    for (let i = 0; i < 40; i++) { x.fillStyle = 'rgba(60,55,50,0.12)'; x.fillRect(r() * W, 22, 2 + r() * 3, 10 + r() * 50); }
    // segment joints every 4 m with connector plates and bolts
    for (let k = 0; k < 4; k++) {
      const jx = k * 256;
      x.fillStyle = 'rgba(20,20,20,0.75)'; x.fillRect(jx, 0, 3, H); hx.fillStyle = '#202020'; hx.fillRect(jx, 0, 4, H);
      x.fillStyle = '#6c6e70'; x.fillRect(jx - 14, 52, 30, 30); hx.fillStyle = '#b0b0b0'; hx.fillRect(jx - 14, 52, 30, 30);
      for (const [bx, by] of [[-8, 58], [10, 58], [-8, 76], [10, 76]]) { x.fillStyle = '#3e4042'; x.beginPath(); x.arc(jx + bx, by, 3, 0, 6.3); x.fill(); hx.fillStyle = '#ffffff'; hx.beginPath(); hx.arc(jx + bx, by, 3, 0, 6.3); hx.fill(); }
      x.fillStyle = 'rgba(110,60,20,0.35)'; x.fillRect(jx - 14, 82, 30, 12); // rust run
    }
    // tyre scuffs (black arcs) and paint transfer at random heights
    for (let i = 0; i < 26; i++) {
      const px = r() * W, py = 45 + r() * 55, len = 30 + r() * 120;
      x.strokeStyle = `rgba(10,10,10,${0.25 + r() * 0.4})`; x.lineWidth = 2 + r() * 6; x.beginPath(); x.moveTo(px, py); x.quadraticCurveTo(px + len / 2, py - 6 + r() * 12, px + len, py + (r() - 0.5) * 10); x.stroke();
    }
    const paints = ['#1f5fd0', '#e0b020', '#20a040', '#d02020', '#f0f0f0'];
    for (let i = 0; i < 10; i++) { x.fillStyle = paints[i % paints.length]; x.globalAlpha = 0.35 + r() * 0.3; x.fillRect(r() * W, 50 + r() * 40, 20 + r() * 60, 2 + r() * 5); }
    x.globalAlpha = 1;
    const map = tex(c, true); map.wrapT = THREE.ClampToEdgeWrapping;
    return { map, normalMap: tex(heightNormal(hc, 2.5), false) };
  });
}

// ---------------------------------------------------------------- catch fence: diamond chain link
export function chainLinkTexture() {
  return once('chainlink', () => {
    const S = 128, [c, x] = canvas(S, S);
    x.clearRect(0, 0, S, S);
    x.strokeStyle = '#d8dde2'; x.lineWidth = 3.2; x.lineCap = 'round';
    // two zig-zag wires per tile woven into diamonds
    for (const o of [0, S / 2]) {
      x.beginPath(); x.moveTo(o, 0); x.lineTo(o + S / 2, S / 2); x.lineTo(o, S); x.stroke();
      x.beginPath(); x.moveTo(o + S / 2, 0); x.lineTo(o, S / 2); x.lineTo(o + S / 2, S); x.stroke();
    }
    x.strokeStyle = 'rgba(255,255,255,0.7)'; x.lineWidth = 1;
    for (const o of [0, S / 2]) { x.beginPath(); x.moveTo(o, 0); x.lineTo(o + S / 2, S / 2); x.stroke(); }
    const t = tex(c, true); t.anisotropy = 8;
    return t;
  });
}

// ---------------------------------------------------------------- paving slabs (2 m tile), granite edge in the shader
export function pavingTextures() {
  return once('paving', () => {
    const S = 512, r = mulberry32(55);
    const [c, x] = canvas(S, S), [hc, hx] = canvas(S, S);
    hx.fillStyle = '#909090'; hx.fillRect(0, 0, S, S);
    const n = 4, cs = S / n;
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const v = 118 + Math.floor(r() * 22);
      x.fillStyle = `rgb(${v},${v - 3},${v - 8})`; x.fillRect(i * cs, j * cs, cs, cs);
      for (let k = 0; k < 500; k++) { x.fillStyle = `rgba(${r() < 0.5 ? '0,0,0' : '255,255,255'},0.06)`; x.fillRect(i * cs + r() * cs, j * cs + r() * cs, 2, 2); }
      if (r() < 0.12) { // a cracked slab
        x.strokeStyle = 'rgba(30,30,30,0.7)'; hx.strokeStyle = '#303030'; x.lineWidth = hx.lineWidth = 2;
        let px = i * cs + r() * cs, py = j * cs; x.beginPath(); hx.beginPath(); x.moveTo(px, py); hx.moveTo(px, py);
        for (let s = 0; s < 6; s++) { px += (r() - 0.5) * 30; py += cs / 6; x.lineTo(px, py); hx.lineTo(px, py); }
        x.stroke(); hx.stroke();
      }
      if (r() < 0.25) { x.fillStyle = 'rgba(40,35,30,0.12)'; x.beginPath(); x.ellipse(i * cs + r() * cs, j * cs + r() * cs, 10 + r() * 20, 6 + r() * 14, r() * 3, 0, 6.3); x.fill(); } // stain
    }
    // joints with grime
    for (let k = 0; k <= n; k++) {
      x.fillStyle = 'rgba(45,40,35,0.85)'; x.fillRect(k * cs - 2, 0, 4, S); x.fillRect(0, k * cs - 2, S, 4);
      x.fillStyle = 'rgba(45,40,35,0.25)'; x.fillRect(k * cs - 6, 0, 12, S); x.fillRect(0, k * cs - 6, S, 12);
      hx.fillStyle = '#202020'; hx.fillRect(k * cs - 3, 0, 6, S); hx.fillRect(0, k * cs - 3, S, 6);
    }
    return { map: tex(c, true), normalMap: tex(heightNormal(hc, 2), false) };
  });
}

// granite strip at the outer kerb edge of the sidewalk (uv.x in sidewalk tiles: lat / 2)
export function patchGraniteEdge(mat, from) {
  const base = prevOr(mat.colorNode, materialColor);
  const g = uv().mul(260);
  const sv = tHash(floor(g)).mul(0.6).add(tHash(floor(g.mul(0.37))).mul(0.4));
  const granite = mix(vec3(0.42, 0.42, 0.44), vec3(0.75, 0.74, 0.72), sv).mul(step(0.92, tHash(floor(g.mul(1.7)))).mul(0.15).add(0.85));
  const b = vec4(base);
  mat.colorNode = shadowOpaque(vec4(select(uv().x.greaterThan(from), granite, b.rgb), b.a));
  mat.needsUpdate = true;
}
