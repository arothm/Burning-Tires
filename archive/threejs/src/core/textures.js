// Procedural texture library: everything is generated at runtime on canvases,
// so the game ships without any external image assets.
import * as THREE from 'three';

export function mulberry32(a) {
  return function () {
    a |= 0; a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

let MAX_ANISO = 8;
export function setMaxAnisotropy(v) { MAX_ANISO = v; }

function makeCanvas(w, h) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  return [c, c.getContext('2d', { willReadFrequently: true })];
}

function toTexture(c, { srgb = true, repeat = true } = {}) {
  const t = new THREE.CanvasTexture(c);
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  t.anisotropy = MAX_ANISO;
  t.needsUpdate = true;
  return t;
}

// Tileable value noise
function makeNoise(size, seed) {
  const r = mulberry32(seed);
  const g = new Float32Array(size * size);
  for (let i = 0; i < g.length; i++) g[i] = r();
  return (x, y) => {
    const xi = Math.floor(x), yi = Math.floor(y);
    const xf = x - xi, yf = y - yi;
    const x0 = ((xi % size) + size) % size, y0 = ((yi % size) + size) % size;
    const x1 = (x0 + 1) % size, y1 = (y0 + 1) % size;
    const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
    const a = g[y0 * size + x0], b = g[y0 * size + x1], c = g[y1 * size + x0], d = g[y1 * size + x1];
    return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
  };
}

function fbm(noise, x, y, oct, period) {
  let v = 0, amp = 0.5, f = 1;
  for (let o = 0; o < oct; o++) { v += noise(x * f, y * f) * amp; amp *= 0.5; f *= 2; }
  return v;
}

function heightToNormal(h, w, hh, strength) {
  const [c, ctx] = makeCanvas(w, hh);
  const img = ctx.createImageData(w, hh);
  for (let y = 0; y < hh; y++) {
    for (let x = 0; x < w; x++) {
      const l = h[y * w + ((x - 1 + w) % w)], r = h[y * w + ((x + 1) % w)];
      const u = h[((y - 1 + hh) % hh) * w + x], d = h[((y + 1) % hh) * w + x];
      let nx = (l - r) * strength, ny = (u - d) * strength, nz = 1;
      const len = Math.hypot(nx, ny, nz); nx /= len; ny /= len; nz /= len;
      const i = (y * w + x) * 4;
      img.data[i] = (nx * 0.5 + 0.5) * 255;
      img.data[i + 1] = (ny * 0.5 + 0.5) * 255;
      img.data[i + 2] = (nz * 0.5 + 0.5) * 255;
      img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
  return toTexture(c, { srgb: false });
}

const cache = new Map();
function cached(key, fn) {
  if (!cache.has(key)) cache.set(key, fn());
  return cache.get(key);
}

// ---------------------------------------------------------------- road
// Texture covers the full road width (u) and ROAD_TEX_LEN metres of length (v).
export const ROAD_TEX_LEN = 16;
export function roadTextures(roadWidth) {
  return cached('road' + roadWidth, () => {
    const W = 1024, H = 1024;
    const noise = makeNoise(256, 11), noise2 = makeNoise(64, 12);
    const r = mulberry32(5);
    const height = new Float32Array(W * H);
    const [c, ctx] = makeCanvas(W, H);
    const [rc, rctx] = makeCanvas(W, H);
    const img = ctx.createImageData(W, H);
    const rimg = rctx.createImageData(W, H);
    const pxPerM = W / roadWidth;
    for (let y = 0; y < H; y++) {
      for (let x = 0; x < W; x++) {
        const i = y * W + x;
        const grain = noise(x * 0.9, y * 0.9) * 0.6 + noise(x * 0.23, y * 0.23) * 0.4;
        const blotch = fbm(noise2, x / 96, y / 96, 3);
        let stone = r() < 0.035 ? r() * 0.25 : 0;
        // darker rubbered racing line in lane centres
        const um = x / pxPerM;
        const lane = roadWidth / 3;
        const dl = Math.abs(((um % lane) + lane) % lane - lane / 2) / (lane / 2);
        const rubber = Math.max(0, 1 - dl * 1.6) * 0.06;
        let v = 0.2 + grain * 0.09 + (blotch - 0.5) * 0.06 + stone - rubber;
        height[i] = grain * 0.7 + stone * 2;
        const g = Math.max(0, Math.min(1, v)) * 255;
        img.data[i * 4] = g * 0.98; img.data[i * 4 + 1] = g; img.data[i * 4 + 2] = g * 1.03; img.data[i * 4 + 3] = 255;
        const rough = 0.78 + (grain - 0.5) * 0.3 - rubber * 2 - stone * 0.5;
        const rg = Math.max(0, Math.min(1, rough)) * 255;
        rimg.data[i * 4] = rg; rimg.data[i * 4 + 1] = rg; rimg.data[i * 4 + 2] = rg; rimg.data[i * 4 + 3] = 255;
      }
    }
    ctx.putImageData(img, 0, 0);
    rctx.putImageData(rimg, 0, 0);
    // markings
    const drawLine = (u0, wM, dashOn, dashOff) => {
      const x0 = u0 * pxPerM - (wM * pxPerM) / 2, lw = wM * pxPerM;
      const period = dashOn + dashOff;
      for (let m = 0; m < ROAD_TEX_LEN; m += dashOff ? period : ROAD_TEX_LEN) {
        const len = dashOff ? dashOn : ROAD_TEX_LEN;
        const y0 = (m / ROAD_TEX_LEN) * H, yl = (len / ROAD_TEX_LEN) * H;
        for (const [cx, col] of [[ctx, 'rgba(235,235,225,0.92)'], [rctx, 'rgba(120,120,120,1)']]) {
          cx.fillStyle = col;
          cx.fillRect(x0, y0, lw, yl);
        }
      }
    };
    drawLine(0.35, 0.18, 0, 0);
    drawLine(roadWidth - 0.35, 0.18, 0, 0);
    drawLine(roadWidth / 3, 0.14, 4, 4);
    drawLine((roadWidth * 2) / 3, 0.14, 4, 4);
    // wear the paint
    const wimg = ctx.getImageData(0, 0, W, H);
    for (let i = 0; i < W * H; i++) {
      const d = wimg.data;
      if (d[i * 4] > 150) {
        const k = 0.75 + noise((i % W) * 0.5, (i / W) * 0.5) * 0.25;
        d[i * 4] *= k; d[i * 4 + 1] *= k; d[i * 4 + 2] *= k;
        height[i] += 0.4;
      }
    }
    ctx.putImageData(wimg, 0, 0);
    return {
      map: toTexture(c),
      roughnessMap: toTexture(rc, { srgb: false }),
      normalMap: heightToNormal(height, W, H, 2.5),
    };
  });
}

// ---------------------------------------------------------------- generic surfaces
function noiseSurface(key, size, base, variance, scale, seed, normalStrength = 2) {
  return cached(key, () => {
    const noise = makeNoise(128, seed);
    const [c, ctx] = makeCanvas(size, size);
    const img = ctx.createImageData(size, size);
    const h = new Float32Array(size * size);
    const per = 128 / size * scale;
    for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
      const n = fbm(noise, x * per, y * per, 5);
      const f = noise(x * 0.9, y * 0.9);
      const v = n * 0.75 + f * 0.25;
      h[y * size + x] = v;
      const i = (y * size + x) * 4;
      for (let k = 0; k < 3; k++) img.data[i + k] = Math.max(0, Math.min(255, (base[k] + (v - 0.5) * variance[k]) * 255));
      img.data[i + 3] = 255;
    }
    ctx.putImageData(img, 0, 0);
    return { map: toTexture(c), normalMap: heightToNormal(h, size, size, normalStrength), canvas: c, ctx };
  });
}

export const concreteTextures = () => noiseSurface('concrete', 512, [0.55, 0.54, 0.52], [0.25, 0.25, 0.25], 4, 21);
export const grassTextures = () => noiseSurface('grass', 512, [0.2, 0.3, 0.12], [0.18, 0.22, 0.1], 6, 31, 3);
export const runoffTextures = () => noiseSurface('runoff', 512, [0.42, 0.41, 0.4], [0.18, 0.18, 0.18], 5, 41, 2);

export function sidewalkTextures() {
  return cached('sidewalk', () => {
    const base = noiseSurface('sidewalkbase', 512, [0.6, 0.59, 0.57], [0.2, 0.2, 0.2], 3, 51);
    const [c, ctx] = makeCanvas(512, 512);
    ctx.drawImage(base.canvas, 0, 0);
    ctx.strokeStyle = 'rgba(40,40,40,0.55)'; ctx.lineWidth = 3;
    for (let i = 0; i <= 4; i++) {
      ctx.beginPath(); ctx.moveTo(0, i * 128); ctx.lineTo(512, i * 128); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(i * 128, 0); ctx.lineTo(i * 128, 512); ctx.stroke();
    }
    return { map: toTexture(c), normalMap: base.normalMap };
  });
}

// ---------------------------------------------------------------- buildings
export const FACADE_TILE = 28; // metres covered by one texture repeat (8 x 8 windows)
export function facadeTextures(style, seed) {
  return cached('facade' + style + seed, () => {
    const S = 1024, N = 8, cell = S / N;
    const r = mulberry32(seed);
    const [c, ctx] = makeCanvas(S, S);
    const [e, ectx] = makeCanvas(S, S);
    const [ro, rctx] = makeCanvas(S, S);
    const palettes = {
      glass: { wall: '#3b4450', win: ['#1b2633', '#22303f', '#18212c'], frame: 0.06, winW: 0.94, winH: 0.88 },
      office: { wall: '#9a958c', win: ['#2a3340', '#26303a', '#313b47'], frame: 0.18, winW: 0.62, winH: 0.6 },
      brick: { wall: '#6e3d2e', win: ['#1f242b', '#262c33'], frame: 0.24, winW: 0.46, winH: 0.58 },
      modern: { wall: '#d8d6d0', win: ['#1d2a38', '#24364a'], frame: 0.12, winW: 0.84, winH: 0.42 },
    };
    const p = palettes[style];
    ctx.fillStyle = p.wall; ctx.fillRect(0, 0, S, S);
    ectx.fillStyle = '#000'; ectx.fillRect(0, 0, S, S);
    rctx.fillStyle = '#d0d0d0'; rctx.fillRect(0, 0, S, S);
    // wall grime
    const noise = makeNoise(64, seed + 7);
    const img = ctx.getImageData(0, 0, S, S);
    for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
      const k = 0.85 + fbm(noise, x / 64, y / 64, 4) * 0.3 - (y % cell < 4 ? 0.15 : 0);
      const i = (y * S + x) * 4;
      img.data[i] *= k; img.data[i + 1] *= k; img.data[i + 2] *= k;
    }
    ctx.putImageData(img, 0, 0);
    if (style === 'brick') {
      ctx.strokeStyle = 'rgba(0,0,0,0.18)'; ctx.lineWidth = 1;
      for (let y = 0; y < S; y += 8) {
        ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(S, y); ctx.stroke();
        for (let x = (y / 8) % 2 ? 0 : 12; x < S; x += 24) { ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x, y + 8); ctx.stroke(); }
      }
    }
    for (let fy = 0; fy < N; fy++) {
      const floorLitBias = r();
      for (let fx = 0; fx < N; fx++) {
        const w = cell * p.winW, h = cell * p.winH;
        const x = fx * cell + (cell - w) / 2, y = fy * cell + (cell - h) / 2;
        const grad = ctx.createLinearGradient(x, y, x + w, y + h);
        const wc = p.win[Math.floor(r() * p.win.length)];
        grad.addColorStop(0, wc); grad.addColorStop(1, '#0d1118');
        ctx.fillStyle = grad; ctx.fillRect(x, y, w, h);
        // sky reflection streak
        ctx.fillStyle = 'rgba(160,190,220,0.08)';
        ctx.fillRect(x, y, w * 0.4, h);
        // mullions
        ctx.fillStyle = 'rgba(20,20,22,0.9)';
        ctx.fillRect(x + w / 2 - 1.5, y, 3, h);
        rctx.fillStyle = '#141414'; rctx.fillRect(x, y, w, h);
        // lit windows (emissive)
        if (r() < 0.25 + floorLitBias * 0.35) {
          const warm = r() < 0.7;
          const b = 0.45 + r() * 0.55;
          const col = warm ? [255 * b, 196 * b, 120 * b] : [170 * b, 205 * b, 255 * b];
          const eg = ectx.createLinearGradient(x, y, x, y + h);
          eg.addColorStop(0, `rgb(${col[0] * 0.7},${col[1] * 0.7},${col[2] * 0.7})`);
          eg.addColorStop(1, `rgb(${col[0]},${col[1]},${col[2]})`);
          ectx.fillStyle = eg; ectx.fillRect(x, y, w, h);
          // blinds / silhouettes
          if (r() < 0.4) { ectx.fillStyle = 'rgba(0,0,0,0.5)'; ectx.fillRect(x, y, w, h * (0.2 + r() * 0.5)); }
          ectx.fillStyle = 'rgba(0,0,0,0.9)'; ectx.fillRect(x + w / 2 - 1.5, y, 3, h);
        }
      }
    }
    return { map: toTexture(c), emissiveMap: toTexture(e), roughnessMap: toTexture(ro, { srgb: false }) };
  });
}

export function roofTexture() {
  return noiseSurface('roof', 256, [0.33, 0.33, 0.34], [0.2, 0.2, 0.2], 3, 61).map;
}

// ---------------------------------------------------------------- vehicle parts
export function tireTexture(treadV0, treadV1) {
  return cached('tire' + treadV0 + treadV1, () => {
    const W = 2048, H = 256;
    const [c, ctx] = makeCanvas(W, H);
    ctx.fillStyle = '#202020'; ctx.fillRect(0, 0, W, H);
    const t0 = treadV0 * H, t1 = treadV1 * H, th = t1 - t0;
    // tread block pattern
    ctx.fillStyle = '#262626'; ctx.fillRect(0, t0, W, th);
    ctx.strokeStyle = '#050505';
    ctx.lineWidth = 7;
    for (const f of [0.28, 0.5, 0.72]) { ctx.beginPath(); ctx.moveTo(0, t0 + th * f); ctx.lineTo(W, t0 + th * f); ctx.stroke(); }
    ctx.lineWidth = 3;
    for (let x = 0; x < W; x += 22) {
      ctx.beginPath(); ctx.moveTo(x, t0); ctx.lineTo(x + 14, t0 + th * 0.24); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(x + 11, t0 + th); ctx.lineTo(x - 3, t0 + th * 0.76); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(x + 5, t0 + th * 0.3); ctx.lineTo(x + 9, t0 + th * 0.45); ctx.stroke();
    }
    // sidewall lettering (both sides)
    ctx.textBaseline = 'middle';
    ctx.font = 'bold 30px Arial Black, Arial, sans-serif';
    for (const [y0, y1] of [[0, t0], [t1, H]]) {
      const cy = (y0 + y1) / 2;
      ctx.fillStyle = '#4a4a4a';
      for (let k = 0; k < 2; k++) {
        const ox = k * W / 2;
        ctx.save();
        ctx.translate(ox + 120, cy);
        if (y0 > 0) ctx.scale(1, -1);
        ctx.fillText('BURNING TIRES', 0, 0);
        ctx.font = 'bold 18px Arial, sans-serif';
        ctx.fillText('SPORT CUP  ZR  275/35 R20  98Y', 330, 0);
        ctx.restore();
        ctx.font = 'bold 30px Arial Black, Arial, sans-serif';
      }
    }
    const t = toTexture(c);
    return t;
  });
}

export function brakeDiscTexture() {
  return cached('disc', () => {
    const S = 512;
    const [c, ctx] = makeCanvas(S, S);
    const g = ctx.createRadialGradient(S / 2, S / 2, 0, S / 2, S / 2, S / 2);
    g.addColorStop(0, '#2a2a2a'); g.addColorStop(0.42, '#333'); g.addColorStop(0.45, '#8d8d8d');
    g.addColorStop(0.75, '#a8a8a8'); g.addColorStop(0.98, '#7a7a7a'); g.addColorStop(1, '#333');
    ctx.fillStyle = g; ctx.fillRect(0, 0, S, S);
    // machining rings
    ctx.strokeStyle = 'rgba(0,0,0,0.08)';
    for (let rr = S * 0.23; rr < S * 0.5; rr += 2) { ctx.beginPath(); ctx.arc(S / 2, S / 2, rr, 0, Math.PI * 2); ctx.stroke(); }
    // drilled holes
    ctx.fillStyle = '#111';
    for (let ring = 0; ring < 3; ring++) {
      const rr = S * (0.29 + ring * 0.065);
      for (let k = 0; k < 24; k++) {
        const a = (k / 24) * Math.PI * 2 + ring * 0.09;
        ctx.beginPath(); ctx.arc(S / 2 + Math.cos(a) * rr, S / 2 + Math.sin(a) * rr, 5, 0, Math.PI * 2); ctx.fill();
      }
    }
    // hat bolts
    ctx.fillStyle = '#555';
    for (let k = 0; k < 10; k++) {
      const a = (k / 10) * Math.PI * 2;
      ctx.beginPath(); ctx.arc(S / 2 + Math.cos(a) * S * 0.19, S / 2 + Math.sin(a) * S * 0.19, 7, 0, Math.PI * 2); ctx.fill();
    }
    return toTexture(c, { repeat: false });
  });
}

export function honeycombTexture() {
  return cached('honey', () => {
    const S = 256;
    const [c, ctx] = makeCanvas(S, S);
    ctx.fillStyle = '#050505'; ctx.fillRect(0, 0, S, S);
    ctx.strokeStyle = '#2b2b2b'; ctx.lineWidth = 3;
    const r = 12, h = Math.sqrt(3) * r;
    for (let row = -1; row < S / h + 1; row++) for (let col = -1; col < S / (r * 1.5) + 1; col++) {
      const cx = col * r * 1.5, cy = row * h + (col % 2 ? h / 2 : 0);
      ctx.beginPath();
      for (let k = 0; k <= 6; k++) { const a = (k / 6) * Math.PI * 2; ctx.lineTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r); }
      ctx.stroke();
    }
    return toTexture(c);
  });
}

export function carbonTexture() {
  return cached('carbon', () => {
    const S = 128, n = 8, cs = S / n;
    const [c, ctx] = makeCanvas(S, S);
    for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) {
      const horiz = (x + y) % 2 === 0;
      const g = horiz ? ctx.createLinearGradient(x * cs, y * cs, x * cs, (y + 1) * cs) : ctx.createLinearGradient(x * cs, y * cs, (x + 1) * cs, y * cs);
      g.addColorStop(0, '#0b0b0c'); g.addColorStop(0.5, '#2c2d30'); g.addColorStop(1, '#0b0b0c');
      ctx.fillStyle = g; ctx.fillRect(x * cs, y * cs, cs, cs);
    }
    const t = toTexture(c);
    t.repeat.set(4, 4);
    return t;
  });
}

export function plateTexture(text) {
  const [c, ctx] = makeCanvas(512, 128);
  ctx.fillStyle = '#f2f2ec'; ctx.fillRect(0, 0, 512, 128);
  ctx.fillStyle = '#1d3f9a'; ctx.fillRect(0, 0, 54, 128);
  ctx.strokeStyle = '#222'; ctx.lineWidth = 6; ctx.strokeRect(3, 3, 506, 122);
  ctx.fillStyle = '#111'; ctx.font = 'bold 84px "Arial Narrow", Arial, sans-serif';
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(text, 286, 68);
  ctx.fillStyle = '#fff'; ctx.font = 'bold 26px Arial'; ctx.fillText('BT', 27, 100);
  return toTexture(c, { repeat: false });
}

export function badgeTexture(letter, color) {
  const [c, ctx] = makeCanvas(128, 128);
  const g = ctx.createRadialGradient(64, 50, 10, 64, 64, 64);
  g.addColorStop(0, '#f4f4f4'); g.addColorStop(0.8, '#9a9a9a'); g.addColorStop(1, '#555');
  ctx.fillStyle = g; ctx.beginPath(); ctx.arc(64, 64, 62, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = color; ctx.beginPath(); ctx.arc(64, 64, 50, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = '#fff'; ctx.font = 'bold 64px Arial Black, Arial'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(letter, 64, 68);
  return toTexture(c, { repeat: false });
}

// ---------------------------------------------------------------- sprites & decals
export function radialSprite(key, stops) {
  return cached(key, () => {
    const S = 128;
    const [c, ctx] = makeCanvas(S, S);
    const g = ctx.createRadialGradient(S / 2, S / 2, 0, S / 2, S / 2, S / 2);
    for (const [o, col] of stops) g.addColorStop(o, col);
    ctx.fillStyle = g; ctx.fillRect(0, 0, S, S);
    return toTexture(c, { repeat: false });
  });
}

export function smokeTexture() {
  return cached('smoke', () => {
    const S = 128;
    const noise = makeNoise(32, 77);
    const [c, ctx] = makeCanvas(S, S);
    const img = ctx.createImageData(S, S);
    for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
      const dx = (x - S / 2) / (S / 2), dy = (y - S / 2) / (S / 2);
      const d = Math.sqrt(dx * dx + dy * dy);
      const n = fbm(noise, x / 16, y / 16, 4);
      const a = Math.max(0, 1 - d) ** 1.6 * (0.55 + n * 0.9);
      const i = (y * S + x) * 4;
      img.data[i] = img.data[i + 1] = img.data[i + 2] = 255;
      img.data[i + 3] = Math.min(255, a * 255);
    }
    ctx.putImageData(img, 0, 0);
    return toTexture(c, { repeat: false });
  });
}

export function skidTexture() {
  return cached('skid', () => {
    const [c, ctx] = makeCanvas(64, 64);
    const img = ctx.createImageData(64, 64);
    const r = mulberry32(3);
    for (let y = 0; y < 64; y++) for (let x = 0; x < 64; x++) {
      const edge = Math.min(x, 63 - x) / 10;
      const tread = (Math.floor(x / 8) % 2 ? 0.75 : 1) * (0.8 + r() * 0.2);
      const a = Math.min(1, edge) * tread;
      const i = (y * 64 + x) * 4;
      img.data[i] = img.data[i + 1] = img.data[i + 2] = 12;
      img.data[i + 3] = a * 255;
    }
    ctx.putImageData(img, 0, 0);
    return toTexture(c);
  });
}

export function curbTexture() {
  return cached('curb', () => {
    const [c, ctx] = makeCanvas(64, 256);
    for (let i = 0; i < 2; i++) {
      ctx.fillStyle = i ? '#f1f1f1' : '#c41c1c';
      ctx.fillRect(0, i * 128, 64, 128);
    }
    ctx.fillStyle = 'rgba(0,0,0,0.15)'; ctx.fillRect(0, 0, 6, 256); ctx.fillRect(58, 0, 6, 256);
    return toTexture(c);
  });
}

export function fenceTexture() {
  return cached('fence', () => {
    const S = 128;
    const [c, ctx] = makeCanvas(S, S);
    ctx.clearRect(0, 0, S, S);
    ctx.strokeStyle = 'rgba(190,195,200,1)'; ctx.lineWidth = 2.5;
    for (let k = -S; k < S * 2; k += 16) {
      ctx.beginPath(); ctx.moveTo(k, 0); ctx.lineTo(k + S, S); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(k, S); ctx.lineTo(k + S, 0); ctx.stroke();
    }
    return toTexture(c);
  });
}

export function checkerTexture(nx = 16, ny = 2) {
  return cached('checker' + nx + ny, () => {
    const cs = 32;
    const [c, ctx] = makeCanvas(nx * cs, ny * cs);
    for (let y = 0; y < ny; y++) for (let x = 0; x < nx; x++) {
      ctx.fillStyle = (x + y) % 2 ? '#111' : '#f4f4f4';
      ctx.fillRect(x * cs, y * cs, cs, cs);
    }
    const t = toTexture(c);
    t.magFilter = THREE.NearestFilter;
    return t;
  });
}

const ADS = [
  { bg: ['#ff3d00', '#ff9100'], fg: '#fff', title: 'NITRO-X', sub: 'ENERGY FOR THE NIGHT' },
  { bg: ['#101010', '#2b2b2b'], fg: '#ff4d1a', title: 'BURNING TIRES', sub: 'STREET RACING LEAGUE' },
  { bg: ['#0047ff', '#00c3ff'], fg: '#fff', title: 'APEX OIL', sub: 'FULL SYNTHETIC 5W-40' },
  { bg: ['#f5f5f5', '#cfcfcf'], fg: '#d10000', title: 'VELOCITY', sub: 'TV  ·  LIVE MOTORSPORT' },
  { bg: ['#1b5e20', '#43a047'], fg: '#fff', title: 'GRIPMAX', sub: 'PERFORMANCE BRAKES' },
  { bg: ['#4a148c', '#d500f9'], fg: '#fff', title: 'NEON CITY', sub: 'RADIO 101.7 FM' },
];
export const AD_COUNT = ADS.length;
export function adTexture(i) {
  return cached('ad' + i, () => {
    const a = ADS[i % ADS.length];
    const [c, ctx] = makeCanvas(1024, 256);
    const g = ctx.createLinearGradient(0, 0, 1024, 256);
    g.addColorStop(0, a.bg[0]); g.addColorStop(1, a.bg[1]);
    ctx.fillStyle = g; ctx.fillRect(0, 0, 1024, 256);
    ctx.fillStyle = 'rgba(255,255,255,0.08)';
    for (let k = 0; k < 6; k++) { ctx.beginPath(); ctx.moveTo(600 + k * 70, 0); ctx.lineTo(680 + k * 70, 0); ctx.lineTo(560 + k * 70, 256); ctx.lineTo(480 + k * 70, 256); ctx.fill(); }
    ctx.fillStyle = a.fg; ctx.textBaseline = 'middle';
    ctx.font = 'italic 900 120px Arial Black, Arial, sans-serif';
    ctx.fillText(a.title, 40, 110);
    ctx.font = 'bold 40px Arial, sans-serif';
    ctx.fillText(a.sub, 46, 205);
    return toTexture(c, { repeat: false });
  });
}

export function barrierTexture() {
  return cached('barrier', () => {
    const base = concreteTextures();
    const [c, ctx] = makeCanvas(512, 128);
    ctx.drawImage(base.canvas, 0, 0, 512, 128);
    // painted red/white top band like street-circuit blocks
    for (let k = 0; k < 8; k++) {
      ctx.fillStyle = k % 2 ? 'rgba(235,235,235,0.9)' : 'rgba(200,30,30,0.9)';
      ctx.fillRect(k * 64, 0, 64, 18);
    }
    ctx.fillStyle = 'rgba(0,0,0,0.25)';
    ctx.fillRect(0, 124, 512, 4);
    ctx.fillRect(254, 0, 4, 128);
    return toTexture(c);
  });
}
