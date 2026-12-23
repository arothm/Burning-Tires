// Canvas textures for the Pico GTi hero model: gauge faces, infotainment screen,
// engine cover, seat cloth, glass cracks and small trim details. All generated
// at runtime and cached.
import * as THREE from 'three';

const cache = new Map();

function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a |= 0; a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function tex(key, w, h, draw, { linear = false, repeat = false } = {}) {
  if (cache.has(key)) return cache.get(key);
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = linear ? THREE.NoColorSpace : THREE.SRGBColorSpace;
  t.anisotropy = 8;
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  cache.set(key, t);
  return t;
}

// ---------------------------------------------------------------- gauges
// 270 degree dial, clockwise from 7:30 to 4:30
export const DIAL_START = -135, DIAL_SWEEP = 270;

export function dialTexture(kind) {
  return tex('dial-' + kind, 512, 512, (x, W) => {
    const c = W / 2;
    const g = x.createRadialGradient(c, c, 20, c, c, c);
    g.addColorStop(0, '#15171b'); g.addColorStop(0.85, '#0a0b0d'); g.addColorStop(1, '#2a2d33');
    x.fillStyle = g; x.beginPath(); x.arc(c, c, c - 2, 0, Math.PI * 2); x.fill();
    x.strokeStyle = '#8a9099'; x.lineWidth = 6; x.beginPath(); x.arc(c, c, c - 8, 0, Math.PI * 2); x.stroke();
    const tach = kind === 'tach';
    const max = tach ? 8 : 260, major = tach ? 1 : 20, minor = tach ? 0.25 : 10;
    const ang = (v) => ((DIAL_START + (v / max) * DIAL_SWEEP) - 90) * Math.PI / 180;
    if (tach) {
      x.strokeStyle = '#d6201a'; x.lineWidth = 22;
      x.beginPath(); x.arc(c, c, c - 46, ang(6.6), ang(8)); x.stroke();
    }
    for (let v = 0; v <= max + 1e-6; v += minor) {
      const isMajor = Math.abs(v / major - Math.round(v / major)) < 1e-6;
      const a = ang(v), r0 = c - (isMajor ? 70 : 52), r1 = c - 32;
      x.strokeStyle = tach && v >= 6.6 ? '#ff5a4a' : '#e8ecf2';
      x.lineWidth = isMajor ? 7 : 3;
      x.beginPath(); x.moveTo(c + Math.cos(a) * r0, c + Math.sin(a) * r0); x.lineTo(c + Math.cos(a) * r1, c + Math.sin(a) * r1); x.stroke();
      if (isMajor) {
        x.fillStyle = '#f2f4f8'; x.font = `600 ${tach ? 46 : 32}px Arial`; x.textAlign = 'center'; x.textBaseline = 'middle';
        const rt = c - 112;
        x.fillText(String(v), c + Math.cos(a) * rt, c + Math.sin(a) * rt);
      }
    }
    x.fillStyle = '#9aa3ad'; x.font = '600 26px Arial'; x.textAlign = 'center';
    x.fillText(tach ? 'x1000 r/min' : 'km/h', c, c + 120);
    x.fillStyle = '#d6201a'; x.font = 'italic 900 30px Arial';
    x.fillText(tach ? 'GTi' : 'PICO', c, c - 110);
  });
}

// small digital gear / speed readout, redrawn when the gear changes
export function gearReadout() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 128;
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  const x = c.getContext('2d');
  let last = '';
  t.draw = (gear, kmh) => {
    const key = gear + '|' + kmh;
    if (key === last) return;
    last = key;
    x.fillStyle = '#05070a'; x.fillRect(0, 0, 256, 128);
    x.fillStyle = '#ff3b30'; x.font = '900 86px Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText(String(gear), 66, 66);
    x.fillStyle = '#e8f2ff'; x.font = '700 50px Arial';
    x.fillText(String(kmh), 176, 58);
    x.fillStyle = '#7f8a96'; x.font = '600 20px Arial';
    x.fillText('km/h', 176, 100);
    t.needsUpdate = true;
  };
  t.draw('N', 0);
  return t;
}

// infotainment: navigation map with a route
export function screenTexture() {
  return tex('screen', 512, 320, (x, W, H) => {
    x.fillStyle = '#0d1520'; x.fillRect(0, 0, W, H);
    const r = rng(7);
    x.strokeStyle = '#1f2d3d'; x.lineWidth = 10;
    for (let i = 0; i < 9; i++) { const y = r() * H; x.beginPath(); x.moveTo(0, y); x.lineTo(W, y + (r() - 0.5) * 80); x.stroke(); }
    for (let i = 0; i < 9; i++) { const xx = r() * W; x.beginPath(); x.moveTo(xx, 0); x.lineTo(xx + (r() - 0.5) * 80, H); x.stroke(); }
    x.fillStyle = '#16384a'; x.fillRect(0, H * 0.62, W, 34);
    x.strokeStyle = '#2f8cff'; x.lineWidth = 9; x.lineJoin = 'round';
    x.beginPath(); x.moveTo(W * 0.5, H * 0.9); x.lineTo(W * 0.5, H * 0.5); x.lineTo(W * 0.78, H * 0.38); x.lineTo(W * 0.82, 0); x.stroke();
    x.fillStyle = '#ffffff'; x.beginPath(); x.moveTo(W * 0.5, H * 0.74); x.lineTo(W * 0.53, H * 0.82); x.lineTo(W * 0.5, H * 0.8); x.lineTo(W * 0.47, H * 0.82); x.closePath(); x.fill();
    x.fillStyle = 'rgba(5,8,12,0.85)'; x.fillRect(0, 0, W, 40);
    x.fillStyle = '#e8f2ff'; x.font = '600 22px Arial'; x.textAlign = 'left'; x.textBaseline = 'middle';
    x.fillText('PICO  ·  NAV', 14, 21);
    x.textAlign = 'right'; x.fillText('22°C   ▮▮▮', W - 14, 21);
    x.fillStyle = 'rgba(5,8,12,0.85)'; x.fillRect(W - 150, H - 70, 140, 58);
    x.fillStyle = '#2f8cff'; x.font = '700 30px Arial'; x.textAlign = 'center';
    x.fillText('↱ 240 m', W - 80, H - 41);
  });
}

// ---------------------------------------------------------------- engine bay
export function engineCoverTexture() {
  return tex('engine-cover', 512, 256, (x, W, H) => {
    x.fillStyle = '#1b1d21'; x.fillRect(0, 0, W, H);
    const r = rng(3);
    for (let i = 0; i < 9000; i++) { x.fillStyle = `rgba(255,255,255,${r() * 0.05})`; x.fillRect(r() * W, r() * H, 1.5, 1.5); }
    x.strokeStyle = '#0c0d0f'; x.lineWidth = 8;
    for (let k = 0; k < 4; k++) { const y = 46 + k * 16; x.beginPath(); x.moveTo(40, y); x.lineTo(W - 40, y); x.stroke(); }
    x.fillStyle = '#c9ccd1'; x.font = 'italic 900 64px Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText('PICO', W / 2 - 40, H * 0.66);
    x.fillStyle = '#d6201a'; x.fillText('1.6', W / 2 + 130, H * 0.66);
    x.fillStyle = '#8a9099'; x.font = '600 22px Arial'; x.fillText('16V  ·  VARIABLE TIMING', W / 2, H * 0.88);
  });
}

export function radiatorTexture() {
  return tex('radiator', 256, 256, (x, W, H) => {
    x.fillStyle = '#1a1b1d'; x.fillRect(0, 0, W, H);
    x.strokeStyle = '#3a3c40'; x.lineWidth = 1;
    for (let i = 0; i < W; i += 3) { x.beginPath(); x.moveTo(i, 0); x.lineTo(i, H); x.stroke(); }
    x.strokeStyle = '#111'; x.lineWidth = 2;
    for (let j = 0; j < H; j += 16) { x.beginPath(); x.moveTo(0, j); x.lineTo(W, j); x.stroke(); }
  }, { repeat: true });
}

export function insulationTexture() {
  return tex('insulation', 256, 256, (x, W, H) => {
    x.fillStyle = '#2b2c2e'; x.fillRect(0, 0, W, H);
    const r = rng(11);
    for (let i = 0; i < 5000; i++) { x.fillStyle = `rgba(0,0,0,${r() * 0.25})`; x.fillRect(r() * W, r() * H, 2, 2); }
    x.strokeStyle = 'rgba(0,0,0,0.5)'; x.lineWidth = 3;
    for (let k = 0; k < 8; k++) { x.beginPath(); x.moveTo(0, k * 32); x.lineTo(W, k * 32 + 32); x.stroke(); }
  }, { repeat: true });
}

// ---------------------------------------------------------------- cabin
// sport seat cloth: pleated centre, red stitching (bump in the alpha-free red channel)
export function seatTexture() {
  return tex('seat', 256, 256, (x, W, H) => {
    x.fillStyle = '#1e1f22'; x.fillRect(0, 0, W, H);
    const r = rng(5);
    for (let i = 0; i < 12000; i++) { const v = r() * 30; x.fillStyle = `rgba(${v},${v},${v + 4},0.35)`; x.fillRect(r() * W, r() * H, 1, 1); }
    // honeycomb centre insert
    x.strokeStyle = '#121315'; x.lineWidth = 3;
    const s = 18;
    for (let j = 0; j < H / (s * 0.86) + 1; j++) for (let i = 0; i < W / s + 1; i++) {
      const cx = i * s + (j % 2) * s / 2, cy = j * s * 0.86;
      x.beginPath();
      for (let k = 0; k < 6; k++) { const a = Math.PI / 6 + k * Math.PI / 3; x.lineTo(cx + Math.cos(a) * s * 0.5, cy + Math.sin(a) * s * 0.5); }
      x.closePath(); x.stroke();
    }
    x.strokeStyle = '#c3221c'; x.lineWidth = 2; x.setLineDash([5, 4]);
    for (const xx of [10, W - 10]) { x.beginPath(); x.moveTo(xx, 0); x.lineTo(xx, H); x.stroke(); }
  }, { repeat: true });
}

export function carpetTexture() {
  return tex('carpet', 256, 256, (x, W, H) => {
    x.fillStyle = '#141416'; x.fillRect(0, 0, W, H);
    const r = rng(9);
    for (let i = 0; i < 20000; i++) { const v = 10 + r() * 30; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(r() * W, r() * H, 1, 1); }
  }, { repeat: true });
}

export function speakerTexture() {
  return tex('speaker', 128, 128, (x, W) => {
    x.fillStyle = '#0d0d0f'; x.fillRect(0, 0, W, W);
    x.fillStyle = '#2a2b2f';
    for (let j = 4; j < W; j += 7) for (let i = 4 + ((j / 7) % 2) * 3; i < W; i += 7) {
      if ((i - 64) ** 2 + (j - 64) ** 2 < 58 * 58) { x.beginPath(); x.arc(i, j, 2, 0, Math.PI * 2); x.fill(); }
    }
    x.strokeStyle = '#8a9099'; x.lineWidth = 3; x.beginPath(); x.arc(64, 64, 60, 0, Math.PI * 2); x.stroke();
  });
}

export function grainTexture() {
  return tex('grain', 256, 256, (x, W, H) => {
    const r = rng(13);
    x.fillStyle = '#808080'; x.fillRect(0, 0, W, H);
    for (let i = 0; i < 16000; i++) { const v = 100 + r() * 60; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(r() * W, r() * H, 2, 2); }
  }, { linear: true, repeat: true });
}

// ---------------------------------------------------------------- glass cracks
// white crack lines on transparent: impact point near the middle, radial cracks
// plus a spider-web of rings
export function crackTexture(seed = 1) {
  return tex('crack-' + seed, 512, 512, (x, W, H) => {
    const r = rng(seed * 97 + 13);
    const cx = W * (0.35 + r() * 0.3), cy = H * (0.35 + r() * 0.3);
    const rays = [];
    const n = 14 + Math.floor(r() * 8);
    x.lineCap = 'round';
    for (let i = 0; i < n; i++) {
      const a0 = (i / n) * Math.PI * 2 + (r() - 0.5) * 0.3;
      const pts = [[cx, cy]];
      let a = a0, px = cx, py = cy;
      const len = W * (0.35 + r() * 0.5);
      for (let d = 0; d < len; d += 14 + r() * 20) {
        a += (r() - 0.5) * 0.35;
        px += Math.cos(a) * 20; py += Math.sin(a) * 20;
        pts.push([px, py]);
      }
      rays.push(pts);
      x.strokeStyle = `rgba(235,242,250,${0.55 + r() * 0.35})`;
      x.lineWidth = 1.2 + r() * 1.6;
      x.beginPath(); pts.forEach(([X, Y], k) => (k ? x.lineTo(X, Y) : x.moveTo(X, Y))); x.stroke();
    }
    // concentric web
    for (let ring = 1; ring < 6; ring++) {
      x.strokeStyle = `rgba(235,242,250,${0.5 - ring * 0.06})`;
      x.lineWidth = 1;
      x.beginPath();
      rays.forEach((pts, i) => {
        const p = pts[Math.min(pts.length - 1, ring)];
        if (i === 0) x.moveTo(p[0], p[1]); else x.lineTo(p[0], p[1]);
      });
      x.closePath(); x.stroke();
    }
    // crushed centre
    const g = x.createRadialGradient(cx, cy, 0, cx, cy, 34);
    g.addColorStop(0, 'rgba(240,245,250,0.85)'); g.addColorStop(1, 'rgba(240,245,250,0)');
    x.fillStyle = g; x.beginPath(); x.arc(cx, cy, 34, 0, Math.PI * 2); x.fill();
  });
}

// chrome "GTi" script on transparent (used as map + alpha)
export function scriptTexture(text, color = '#e6e8ea', accent = '#d6201a') {
  return tex('script-' + text + color, 256, 96, (x, W, H) => {
    x.font = 'italic 900 70px Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.lineWidth = 6; x.strokeStyle = '#1a1b1e'; x.strokeText(text, W / 2, H / 2 + 4);
    const g = x.createLinearGradient(0, 10, 0, H - 10);
    g.addColorStop(0, '#ffffff'); g.addColorStop(0.5, color); g.addColorStop(0.55, '#7b8088'); g.addColorStop(1, '#dfe3e8');
    x.fillStyle = g; x.fillText(text.slice(0, -1), W / 2 - 18, H / 2 + 4);
    x.fillStyle = accent; x.fillText(text.slice(-1), W / 2 + 62, H / 2 + 4);
  });
}

// LED segment strip for light clusters (bright dots on dark)
export function ledTexture() {
  return tex('led', 256, 32, (x, W, H) => {
    x.fillStyle = '#202020'; x.fillRect(0, 0, W, H);
    for (let i = 6; i < W; i += 12) {
      const g = x.createRadialGradient(i, H / 2, 0, i, H / 2, 7);
      g.addColorStop(0, '#ffffff'); g.addColorStop(1, '#3a3a3a');
      x.fillStyle = g; x.beginPath(); x.arc(i, H / 2, 6, 0, Math.PI * 2); x.fill();
    }
  });
}

export function reflectorTexture() {
  return tex('reflector', 128, 128, (x, W) => {
    const g = x.createRadialGradient(W / 2, W / 2, 4, W / 2, W / 2, W / 2);
    g.addColorStop(0, '#ffffff'); g.addColorStop(0.3, '#9da3ab'); g.addColorStop(0.7, '#e6e8ea'); g.addColorStop(1, '#6d7178');
    x.fillStyle = g; x.fillRect(0, 0, W, W);
    x.strokeStyle = 'rgba(0,0,0,0.25)';
    for (let r = 8; r < W / 2; r += 8) { x.beginPath(); x.arc(W / 2, W / 2, r, 0, Math.PI * 2); x.stroke(); }
  });
}

// C1: both chrome scripts ("GTi" over "PICO") in one transparent atlas so the
// tailgate and grille lettering share a single material
export const SCRIPT_UV = { gti: [0, 0.5, 1, 1], pico: [0, 0, 1, 0.5] };
export function scriptAtlas() {
  return tex('script-atlas', 256, 192, (x, W, H) => {
    const draw = (text, y, color, accent) => {
      x.font = 'italic 900 70px Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.lineWidth = 6; x.strokeStyle = '#1a1b1e'; x.strokeText(text, W / 2, y);
      const g = x.createLinearGradient(0, y - 38, 0, y + 38);
      g.addColorStop(0, '#ffffff'); g.addColorStop(0.5, color); g.addColorStop(0.55, '#7b8088'); g.addColorStop(1, '#dfe3e8');
      x.fillStyle = g;
      if (accent) { x.fillText(text.slice(0, -1), W / 2 - 18, y); x.fillStyle = accent; x.fillText(text.slice(-1), W / 2 + 62, y); } else x.fillText(text, W / 2, y);
    };
    draw('GTi', 52, '#e6e8ea', '#d6201a');
    draw('PICO', 148, '#e6e8ea', null);
  });
}

// C1: wet glass — tileable droplet height (R) + coverage (G) for the windscreen overlay
export function dropletTexture() {
  // R = drop height (dome), G = inside a drop, B = per-drop random (density gate)
  // opaque colours + 'lighten' so nothing relies on alpha-0 RGB
  return tex('droplets', 256, 256, (x, W, H) => {
    x.fillStyle = '#000'; x.fillRect(0, 0, W, H);
    x.globalCompositeOperation = 'lighten';
    const r = rng(31);
    for (let i = 0; i < 170; i++) {
      const cx = r() * W, cy = r() * H, rad = 2 + r() ** 2.5 * 7, b = Math.floor(8 + r() * 246), sy = 0.8 + r() * 0.4;
      for (const ox of [-W, 0, W]) for (const oy of [-H, 0, H]) {
        const g = x.createRadialGradient(cx + ox - rad * 0.25, cy + oy - rad * 0.3, 0, cx + ox, cy + oy, rad);
        g.addColorStop(0, `rgb(255,255,${b})`); g.addColorStop(0.85, `rgb(40,255,${b})`); g.addColorStop(1, `rgb(0,255,${b})`);
        x.fillStyle = g; x.beginPath(); x.ellipse(cx + ox, cy + oy, rad, rad * sy, 0, 0, Math.PI * 2); x.fill();
      }
    }
    x.globalCompositeOperation = 'source-over';
  }, { linear: true, repeat: true });
}
