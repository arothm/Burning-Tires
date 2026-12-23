// Per-car identity atlas: one 1024×512 set of maps (albedo, emissive, normal,
// ORM = R clearcoat / G roughness / B metalness) holding every surface that
// gives a platform car its own face: grilles, lamp lenses, seat fabric,
// clusters, intercooler fins, louvres, mesh panels. All of it is drawn by one
// material (with the lamp-zone shader), so a car's identity costs ~1 draw call.
import * as THREE from 'three';
import { texUtil } from '../carTextures.js';
import { mulberry32 } from '../../core/textures.js';

const { canvas, tex, normalFromHeight, heightOf, once } = texUtil;
const AW = 1024, AH = 512, G = 64; // grid unit 64 px → 16 × 8 units

// ------------------------------------------------------------ painters
// p(x, W, H, L, o): L = 'a' albedo | 'e' emissive | 'h' height | 'o' orm
const orm = (cc, r, m) => `rgb(${Math.round(cc * 255)},${Math.round(r * 255)},${Math.round(m * 255)})`;
const fill = (x, W, H, c) => { x.fillStyle = c; x.fillRect(0, 0, W, H); };
const rr = (x, X, Y, w, h, r) => { x.beginPath(); x.roundRect(X, Y, w, h, r); };
const lin = (x, x0, y0, x1, y1, stops) => { const g = x.createLinearGradient(x0, y0, x1, y1); stops.forEach(([t, c]) => g.addColorStop(t, c)); return g; };
const rad = (x, cx, cy, r0, r1, stops) => { const g = x.createRadialGradient(cx, cy, r0, cx, cy, r1); stops.forEach(([t, c]) => g.addColorStop(t, c)); return g; };

export const PAINTERS = {
  // grille slats / bars. dir 'h' | 'v', chrome, n, accent colour line
  slats(x, W, H, L, p) {
    const n = p.n || 7, dir = p.dir || 'h', chrome = p.chrome !== false;
    const len = dir === 'h' ? H : W;
    if (L === 'a') fill(x, W, H, '#060607');
    if (L === 'h') fill(x, W, H, '#303030');
    if (L === 'o') fill(x, W, H, orm(0, 0.7, 0));
    if (L === 'e') { fill(x, W, H, '#000'); return; }
    for (let i = 0; i < n; i++) {
      const a = ((i + 0.18) / n) * len, b = ((i + (p.fill || 0.62)) / n) * len;
      const g = dir === 'h' ? lin(x, 0, a, 0, b, [[0, '#f2f4f6'], [0.45, '#8d9196'], [1, '#2a2c30']]) : lin(x, a, 0, b, 0, [[0, '#2a2c30'], [0.5, '#e8eaee'], [1, '#2a2c30']]);
      x.fillStyle = L === 'a' ? (chrome ? g : '#141416') : L === 'h' ? (dir === 'h' ? lin(x, 0, a, 0, b, [[0, '#c0c0c0'], [1, '#808080']]) : '#b0b0b0') : chrome ? orm(0, 0.08, 1) : orm(0.6, 0.35, 0.1);
      if (dir === 'h') x.fillRect(0, a, W, b - a); else x.fillRect(a, 0, b - a, H);
    }
    if (p.accent && L === 'a') { x.fillStyle = p.accent; x.fillRect(0, H * 0.05, W, Math.max(2, H * 0.04)); }
    if (p.frame && L !== 'e') { x.strokeStyle = L === 'a' ? '#d8dadc' : L === 'h' ? '#e0e0e0' : orm(0, 0.08, 1); x.lineWidth = 6; x.strokeRect(3, 3, W - 6, H - 6); }
  },
  // egg-crate grid (black)
  egg(x, W, H, L, p) {
    const nx = p.nx || 10, ny = p.ny || 3;
    fill(x, W, H, L === 'a' ? '#050506' : L === 'h' ? '#202020' : L === 'o' ? orm(0, 0.6, 0) : '#000');
    if (L === 'e') return;
    x.fillStyle = L === 'a' ? '#1d1d20' : L === 'h' ? '#d0d0d0' : orm(0.3, 0.45, 0.1);
    for (let i = 0; i <= nx; i++) x.fillRect((i / nx) * W - 3, 0, 6, H);
    for (let j = 0; j <= ny; j++) x.fillRect(0, (j / ny) * H - 3, W, 6);
  },
  // honeycomb with an optional accent line
  honey(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? '#040405' : L === 'h' ? '#141414' : L === 'o' ? orm(0, 0.7, 0) : '#000');
    if (L === 'e') return;
    const r = p.r || 9;
    x.strokeStyle = L === 'a' ? '#262629' : L === 'h' ? '#e0e0e0' : orm(0.5, 0.35, 0.2); x.lineWidth = 3;
    for (let j = 0, y = 0; y < H + r * 2; j++, y += r * 1.5) for (let X = (j % 2) * r * 0.866; X < W + r * 2; X += r * 1.732) {
      x.beginPath(); for (let k = 0; k < 6; k++) { const a = Math.PI / 6 + (k * Math.PI) / 3; x.lineTo(X + Math.cos(a) * r, y + Math.sin(a) * r); } x.closePath(); x.stroke();
    }
    if (p.accent && L === 'a') { x.fillStyle = p.accent; x.fillRect(0, 2, W, 4); }
  },
  // fine 3D diamond mesh
  mesh(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? '#030304' : L === 'h' ? '#101010' : L === 'o' ? orm(1, 0.1, 0.2) : '#000');
    if (L === 'e') return;
    const s = p.s || 10;
    x.strokeStyle = L === 'a' ? (p.chrome ? '#9a9ea4' : '#1c1c20') : L === 'h' ? '#f0f0f0' : orm(1, 0.12, p.chrome ? 1 : 0.2); x.lineWidth = 2.4;
    for (let k = -H; k < W + H; k += s) { x.beginPath(); x.moveTo(k, 0); x.lineTo(k + H, H); x.stroke(); x.beginPath(); x.moveTo(k + H, 0); x.lineTo(k, H); x.stroke(); }
  },
  // intercooler core: fine vertical fins between end tanks
  fins(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? '#7d8288' : L === 'h' ? '#808080' : L === 'o' ? orm(0, 0.4, 0.9) : '#000');
    if (L === 'e') return;
    for (let i = 0; i < W; i += 4) { x.fillStyle = L === 'a' ? (i % 8 ? '#3a3d42' : '#9ea3a8') : L === 'h' ? (i % 8 ? '#404040' : '#c0c0c0') : orm(0, 0.5, 0.8); x.fillRect(i, 0, 2, H); }
    if (p.tanks !== false) {
      x.fillStyle = L === 'a' ? '#a9aeb4' : L === 'h' ? '#d8d8d8' : orm(0, 0.3, 1);
      x.fillRect(0, 0, W * 0.07, H); x.fillRect(W * 0.93, 0, W * 0.07, H);
    }
  },
  // louvre slats (vents, heat extractors, engine cover)
  louvre(x, W, H, L, p) {
    const n = p.n || 8, dir = p.dir || 'h';
    fill(x, W, H, L === 'a' ? '#020203' : L === 'h' ? '#101010' : L === 'o' ? orm(0, 0.8, 0) : '#000');
    if (L === 'e') return;
    for (let i = 0; i < n; i++) {
      const a = (i / n) * (dir === 'h' ? H : W), b = ((i + 0.55) / n) * (dir === 'h' ? H : W);
      x.fillStyle = L === 'a' ? (p.color || '#151517') : L === 'h' ? (dir === 'h' ? lin(x, 0, a, 0, b, [[0, '#f0f0f0'], [1, '#606060']]) : lin(x, a, 0, b, 0, [[0, '#f0f0f0'], [1, '#606060']])) : orm(p.cc ?? 0.6, 0.3, 0.1);
      if (dir === 'h') x.fillRect(2, a, W - 4, b - a); else x.fillRect(a, 2, b - a, H - 4);
    }
  },
  // halogen headlamp: faceted chrome reflector, bulb shield, clear lens
  headHalogen(x, W, H, L, p) {
    if (L === 'a') {
      fill(x, W, H, '#5c6066');
      const cols = 10, rows = 4;
      for (let i = 0; i < cols; i++) for (let j = 0; j < rows; j++) {
        x.fillStyle = `hsl(210,4%,${40 + ((i * 37 + j * 53) % 45)}%)`;
        x.fillRect((i / cols) * W + 1, (j / rows) * H + 1, W / cols - 2, H / rows - 2);
      }
      x.fillStyle = '#e8eaee'; x.beginPath(); x.arc(W * 0.38, H * 0.5, H * 0.13, 0, Math.PI * 2); x.fill();
      if (p.amber) { x.fillStyle = '#ff9a1a'; x.fillRect(W * 0.84, H * 0.08, W * 0.15, H * 0.84); }
    } else if (L === 'e') {
      fill(x, W, H, '#000');
      x.fillStyle = rad(x, W * 0.38, H * 0.5, 2, H * 0.9, [[0, '#ffffff'], [0.25, '#fff0d8'], [0.7, 'rgba(255,220,170,0.35)'], [1, 'rgba(0,0,0,0)']]);
      x.fillRect(0, 0, W * (p.amber ? 0.83 : 1), H);
    } else if (L === 'h') {
      fill(x, W, H, '#808080');
      for (let i = 0; i < 10; i++) x.fillRect((i / 10) * W, 0, 1.5, H);
    } else fill(x, W, H, orm(1, 0.12, 0.9));
  },
  // quad rectangular sealed beams in a dark bezel
  headQuad(x, W, H, L) {
    fill(x, W, H, L === 'a' ? '#0b0b0c' : L === 'h' ? '#606060' : L === 'o' ? orm(0.6, 0.3, 0.2) : '#000');
    for (const cx of [0.05, 0.53]) {
      const X = W * cx, w = W * 0.42, Y = H * 0.14, h = H * 0.72;
      if (L === 'a') { x.fillStyle = lin(x, X, Y, X, Y + h, [[0, '#d8dce2'], [0.5, '#7c8188'], [1, '#c0c4ca']]); rr(x, X, Y, w, h, 6); x.fill(); x.strokeStyle = '#e8eaec'; x.lineWidth = 3; x.stroke(); }
      else if (L === 'e') { x.fillStyle = rad(x, X + w / 2, Y + h / 2, 2, w * 0.6, [[0, '#fff'], [0.5, '#ffe9c8'], [1, 'rgba(0,0,0,0)']]); rr(x, X, Y, w, h, 6); x.fill(); }
      else if (L === 'h') { for (let k = 0; k < w; k += 7) { x.fillStyle = '#a0a0a0'; x.fillRect(X + k, Y, 3, h); } }
      else { x.fillStyle = orm(1, 0.06, 0.8); x.fillRect(X, Y, w, h); }
    }
  },
  // twin round lamps
  headRound(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? (p.bezel || '#0a0a0b') : L === 'h' ? '#606060' : L === 'o' ? orm(0.5, 0.3, 0.3) : '#000');
    const n = p.n || 2;
    for (let i = 0; i < n; i++) {
      const cx = W * ((i + 0.5) / n), cy = H * 0.5, r = Math.min(H * 0.44, W / n * 0.44);
      if (L === 'a') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#f4f6f8'], [0.3, '#b0b4ba'], [0.8, '#5a5e64'], [1, '#d8dadc']]); x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); x.strokeStyle = '#e6e8ea'; x.lineWidth = 4; x.stroke(); }
      else if (L === 'e') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#ffffff'], [0.45, p.warm ? '#ffe2b8' : '#e8f0ff'], [1, 'rgba(0,0,0,0)']]); x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); }
      else if (L === 'h') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#606060'], [0.9, '#b0b0b0'], [1, '#f0f0f0']]); x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); }
      else { x.fillStyle = orm(1, 0.06, 0.9); x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); }
    }
  },
  // LED headlamp housing: dark, small projectors, light-guide strokes drawn by 'ledStroke'
  headLed(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? '#0c0d0f' : L === 'h' ? '#707070' : L === 'o' ? orm(1, 0.15, 0.6) : '#000');
    const np = p.proj ?? 2;
    for (let i = 0; i < np; i++) {
      const cx = W * (0.3 + i * 0.32), cy = H * (p.angular ? 0.55 : 0.5), r = H * 0.22;
      if (L === 'a') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#dfe6ee'], [0.6, '#3a3e44'], [1, '#9aa0a8']]); }
      else if (L === 'e') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#ffffff'], [0.7, '#cfe0ff'], [1, 'rgba(0,0,0,0)']]); }
      else if (L === 'h') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#505050'], [1, '#c0c0c0']]); }
      else x.fillStyle = orm(1, 0.05, 1);
      if (p.angular) { x.beginPath(); x.moveTo(cx - r, cy - r * 0.6); x.lineTo(cx + r, cy - r); x.lineTo(cx + r * 0.8, cy + r * 0.7); x.lineTo(cx - r, cy + r * 0.6); x.closePath(); x.fill(); }
      else { x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); }
    }
    if (p.crystal && L !== 'e') {
      const R = mulberry32(4);
      for (let k = 0; k < 60; k++) { const X = R() * W, Y = R() * H, s = 3 + R() * 7; x.fillStyle = L === 'a' ? `rgba(255,255,255,${0.15 + R() * 0.4})` : L === 'h' ? '#e0e0e0' : orm(1, 0.02, 1); x.beginPath(); x.moveTo(X, Y - s); x.lineTo(X + s, Y); x.lineTo(X, Y + s); x.lineTo(X - s, Y); x.fill(); }
    }
  },
  // a light-guide stroke (DRL / tail strip): bright core
  stroke(x, W, H, L, p) {
    const lit = p.color || '#ffffff';
    if (L === 'a') { fill(x, W, H, p.off || '#cfd3d8'); }
    else if (L === 'e') { fill(x, W, H, '#000'); x.fillStyle = lin(x, 0, 0, 0, H, [[0, 'rgba(0,0,0,0)'], [0.5, lit], [1, 'rgba(0,0,0,0)']]); x.fillRect(0, 0, W, H); }
    else if (L === 'h') { fill(x, W, H, '#808080'); if (p.seg) for (let i = 0; i < W; i += p.seg) { x.fillStyle = '#404040'; x.fillRect(i, 0, 2, H); } }
    else fill(x, W, H, orm(1, 0.1, 0));
    if (p.seg && (L === 'e' || L === 'a')) { x.fillStyle = 'rgba(0,0,0,0.55)'; for (let i = 0; i < W; i += p.seg) x.fillRect(i, 0, 2, H); }
  },
  // tail lens: red; style flute | ribbed | smoked | segment | plain
  tail(x, W, H, L, p) {
    const smoked = p.style === 'smoked';
    if (L === 'a') {
      fill(x, W, H, smoked ? '#1a0405' : '#5a0606');
      if (p.style === 'ribbed') for (let j = 0; j < H; j += 6) { x.fillStyle = '#7a0a0a'; x.fillRect(0, j, W, 3); }
      else if (p.style !== 'plain') for (let i = 0; i < W; i += 8) { x.fillStyle = smoked ? '#2a0606' : '#7a0a0a'; x.fillRect(i, 0, 4, H); }
    } else if (L === 'e') {
      x.fillStyle = lin(x, 0, 0, 0, H, [[0, '#501010'], [0.5, '#ffffff'], [1, '#501010']]); x.fillRect(0, 0, W, H);
      if (p.style === 'segment') { x.fillStyle = 'rgba(0,0,0,0.8)'; for (let i = 0; i < W; i += W / (p.n || 12)) x.fillRect(i, 0, 3, H); }
      if (p.style === 'ribbed') { x.fillStyle = 'rgba(0,0,0,0.35)'; for (let j = 0; j < H; j += 6) x.fillRect(0, j + 3, W, 3); }
    } else if (L === 'h') {
      fill(x, W, H, '#808080');
      if (p.style === 'ribbed') for (let j = 0; j < H; j += 6) { x.fillStyle = lin(x, 0, j, 0, j + 6, [[0, '#606060'], [0.5, '#c0c0c0'], [1, '#606060']]); x.fillRect(0, j, W, 6); }
      else if (p.style !== 'plain') for (let i = 0; i < W; i += 8) { x.fillStyle = lin(x, i, 0, i + 8, 0, [[0, '#606060'], [0.5, '#b0b0b0'], [1, '#606060']]); x.fillRect(i, 0, 8, H); }
      if (p.style === 'segment') for (let i = 0; i < W; i += W / (p.n || 12)) { x.fillStyle = '#202020'; x.fillRect(i, 0, 3, H); }
    } else fill(x, W, H, orm(1, smoked ? 0.08 : 0.15, 0));
  },
  lens(x, W, H, L, p) { // amber / white / clear lens with fluting
    const c = p.color || '#ff8a10';
    if (L === 'a') { fill(x, W, H, c); for (let i = 0; i < W; i += 6) { x.fillStyle = 'rgba(255,255,255,0.12)'; x.fillRect(i, 0, 2, H); } }
    else if (L === 'e') fill(x, W, H, '#ffffff');
    else if (L === 'h') { fill(x, W, H, '#808080'); for (let i = 0; i < W; i += 6) { x.fillStyle = '#a8a8a8'; x.fillRect(i, 0, 3, H); } }
    else fill(x, W, H, orm(1, 0.12, 0));
  },
  // round lamp (fog / aux / rear fog) in a bezel
  round(x, W, H, L, p) {
    const cx = W / 2, cy = H / 2, r = Math.min(W, H) * 0.46;
    fill(x, W, H, L === 'a' ? '#0a0a0b' : L === 'h' ? '#505050' : L === 'o' ? orm(0.5, 0.4, 0.2) : '#000');
    if (L === 'a') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, p.color === 'red' ? '#ff5050' : '#f8fafc'], [0.5, p.color === 'red' ? '#600808' : '#9aa0a8'], [0.92, '#40444a'], [1, '#e0e2e4']]); }
    else if (L === 'e') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#fff'], [0.7, p.color === 'red' ? '#ff9090' : p.color === 'amber' ? '#ffd080' : '#fff6e0'], [1, 'rgba(0,0,0,0)']]); }
    else if (L === 'h') { x.fillStyle = rad(x, cx, cy, 1, r, [[0, '#909090'], [0.85, '#a0a0a0'], [0.93, '#ffffff'], [1, '#606060']]); }
    else x.fillStyle = orm(1, 0.06, 0.9);
    x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill();
    if (L === 'h') for (let k = -r; k < r; k += 6) { x.fillStyle = 'rgba(200,200,200,0.5)'; x.fillRect(cx + k, cy - r * 0.8, 2, r * 1.6); }
  },
  // seat upholstery: cloth | quilt | tuck | bucket | tan | race | carbon
  seat(x, W, H, L, p) {
    const base = p.color || '#1a1a1c';
    const R = mulberry32(9);
    if (L === 'e') { fill(x, W, H, '#000'); return; }
    if (L === 'o') { fill(x, W, H, orm(p.kind === 'carbon' ? 1 : 0, p.kind === 'tuck' ? 0.35 : p.kind === 'cloth' ? 0.95 : 0.6, 0)); return; }
    fill(x, W, H, L === 'a' ? base : '#808080');
    if (p.kind === 'cloth') { // woven: fine crossing threads
      for (let j = 0; j < H; j += 3) for (let i = (j / 3) % 2 ? 0 : 3; i < W; i += 6) { x.fillStyle = L === 'a' ? `rgba(${R() < 0.5 ? '255,255,255' : '0,0,0'},0.07)` : '#a8a8a8'; x.fillRect(i, j, 3, 2); }
    } else if (p.kind === 'quilt') { // diamond stitching
      x.strokeStyle = L === 'a' ? 'rgba(0,0,0,0.35)' : '#404040'; x.lineWidth = 2;
      for (let k = -H; k < W + H; k += 22) { x.beginPath(); x.moveTo(k, 0); x.lineTo(k + H, H); x.stroke(); x.beginPath(); x.moveTo(k + H, 0); x.lineTo(k, H); x.stroke(); }
      if (L === 'a') { x.strokeStyle = p.stitch || 'rgba(255,240,220,0.35)'; x.lineWidth = 1; x.setLineDash([2, 3]); x.strokeRect(5, 5, W - 10, H - 10); x.setLineDash([]); }
    } else if (p.kind === 'tuck') { // tuck-and-roll vertical pleats
      for (let i = 0; i < W; i += 16) { x.fillStyle = L === 'a' ? lin(x, i, 0, i + 16, 0, [[0, 'rgba(0,0,0,0.35)'], [0.5, 'rgba(255,255,255,0.12)'], [1, 'rgba(0,0,0,0.35)']]) : lin(x, i, 0, i + 16, 0, [[0, '#404040'], [0.5, '#e0e0e0'], [1, '#404040']]); x.fillRect(i, 0, 16, H); }
    } else if (p.kind === 'bucket' || p.kind === 'race') { // bolsters + harness slots + centre panel
      x.fillStyle = L === 'a' ? (p.panel || '#26262a') : '#909090'; x.fillRect(W * 0.25, 0, W * 0.5, H);
      if (L === 'a' && p.stitch) { x.strokeStyle = p.stitch; x.lineWidth = 1.5; x.setLineDash([3, 3]); x.strokeRect(W * 0.25, 2, W * 0.5, H - 4); x.setLineDash([]); }
      x.fillStyle = L === 'a' ? '#050506' : '#202020';
      for (const sx of [0.36, 0.58]) x.fillRect(W * sx, H * 0.08, W * 0.06, H * 0.1);
      if (L === 'h') for (let j = 0; j < H; j += 10) { x.fillStyle = '#a0a0a0'; x.fillRect(W * 0.25, j, W * 0.5, 2); }
    } else if (p.kind === 'carbon') {
      for (let j = 0; j < H; j += 8) for (let i = 0; i < W; i += 8) { const o = ((i + j) / 8) % 2; x.fillStyle = L === 'a' ? (o ? '#18181b' : '#2a2a2f') : o ? '#707070' : '#909090'; x.fillRect(i, j, 8, 8); }
    } else { // leather grain
      for (let k = 0; k < 900; k++) { x.fillStyle = L === 'a' ? `rgba(0,0,0,${R() * 0.12})` : `rgb(${100 + R() * 60 | 0},${100 + R() * 60 | 0},${100 + R() * 60 | 0})`; x.fillRect(R() * W, R() * H, 2, 2); }
    }
  },
  // instrument clusters
  cluster(x, W, H, L, p) {
    const kind = p.kind || 'analogue';
    if (L === 'o') { fill(x, W, H, orm(1, 0.1, 0)); return; }
    if (L === 'h') { fill(x, W, H, '#808080'); return; }
    fill(x, W, H, L === 'a' ? '#050506' : '#000');
    const glow = L === 'e';
    const col = p.color || (kind === 'digital' ? '#40c8ff' : '#ffffff');
    x.strokeStyle = glow ? col : '#8a8d92'; x.fillStyle = glow ? col : '#c8cacc'; x.lineWidth = 3;
    if (kind === 'analogue' || kind === 'boost') {
      const dials = kind === 'boost' ? [[0.5, 0.5, 0.42]] : [[0.27, 0.55, 0.36], [0.73, 0.55, 0.36]];
      for (const [cx, cy, r] of dials) {
        const X = W * cx, Y = H * cy, R0 = H * r;
        x.beginPath(); x.arc(X, Y, R0, Math.PI * 0.75, Math.PI * 2.25); x.stroke();
        for (let k = 0; k <= 10; k++) { const a = Math.PI * 0.75 + (k / 10) * Math.PI * 1.5; x.beginPath(); x.moveTo(X + Math.cos(a) * R0 * 0.8, Y + Math.sin(a) * R0 * 0.8); x.lineTo(X + Math.cos(a) * R0, Y + Math.sin(a) * R0); x.stroke(); }
        x.strokeStyle = glow ? '#ff5020' : '#d04010'; x.beginPath(); x.moveTo(X, Y); x.lineTo(X + Math.cos(2.4) * R0 * 0.85, Y + Math.sin(2.4) * R0 * 0.85); x.stroke();
        x.strokeStyle = glow ? col : '#8a8d92';
      }
    } else if (kind === 'digital' || kind === 'display') {
      x.fillStyle = glow ? lin(x, 0, 0, W, 0, [[0, 'rgba(0,0,0,0)'], [0.15, col], [0.85, col], [1, 'rgba(0,0,0,0)']]) : '#101820';
      x.fillRect(W * 0.04, H * 0.62, W * 0.92, H * 0.06);
      x.beginPath(); x.arc(W * 0.5, H * 0.5, H * 0.32, Math.PI, Math.PI * 2); x.lineWidth = 6; x.strokeStyle = glow ? col : '#203040'; x.stroke();
      x.font = `bold ${H * 0.28 | 0}px Arial`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = glow ? '#ffffff' : '#30404a'; x.fillText(kind === 'display' ? '3' : '88', W * 0.5, H * 0.45);
    } else if (kind === 'energy') {
      for (let k = 0; k < 10; k++) { x.fillStyle = glow ? '#ffffff' : '#18202a'; x.fillRect(W * (0.05 + k * 0.09), H * 0.3, W * 0.07, H * 0.4); }
    }
  },
  // perforated rear mesh panel that glows with exhaust heat
  meshPanel(x, W, H, L) {
    fill(x, W, H, L === 'a' ? '#060606' : L === 'h' ? '#c0c0c0' : L === 'o' ? orm(0, 0.6, 0.4) : '#000');
    for (let j = 4; j < H; j += 9) for (let i = (j / 9) % 2 ? 4 : 8.5; i < W; i += 9) {
      x.fillStyle = L === 'a' ? '#000' : L === 'h' ? '#101010' : L === 'e' ? '#ff5010' : orm(0, 1, 0);
      x.beginPath(); x.arc(i, j, 3, 0, Math.PI * 2); x.fill();
    }
  },
  // headliner with fibre-optic stars
  stars(x, W, H, L) {
    fill(x, W, H, L === 'a' ? '#1a1a22' : L === 'h' ? '#808080' : L === 'o' ? orm(0, 1, 0) : '#000');
    if (L !== 'a' && L !== 'e') return;
    const R = mulberry32(21);
    for (let k = 0; k < 140; k++) { const s = R() < 0.1 ? 2.5 : 1.3; x.fillStyle = L === 'e' ? `rgba(255,250,235,${0.5 + R() * 0.5})` : '#3a3a44'; x.beginPath(); x.arc(R() * W, R() * H, s, 0, Math.PI * 2); x.fill(); }
  },
  // textured black plastic (arch extensions, cladding) with rivets along the edge
  plastic(x, W, H, L, p) {
    const R = mulberry32(13);
    fill(x, W, H, L === 'a' ? '#151516' : L === 'h' ? '#808080' : L === 'o' ? orm(0, 0.82, 0) : '#000');
    if (L === 'h') for (let k = 0; k < 1500; k++) { x.fillStyle = R() < 0.5 ? '#909090' : '#707070'; x.fillRect(R() * W, R() * H, 2, 2); }
    if (p.rivets && L !== 'e') for (let i = 6; i < W; i += 18) { x.fillStyle = L === 'a' ? '#8a8d92' : L === 'h' ? rad(x, i, H * 0.25, 0, 4, [[0, '#ffffff'], [1, '#808080']]) : orm(0, 0.3, 1); x.beginPath(); x.arc(i, H * 0.25, 4, 0, Math.PI * 2); x.fill(); }
  },
  // brushed aluminium (skid plate, blocks)
  brushed(x, W, H, L) {
    const R = mulberry32(17);
    fill(x, W, H, L === 'a' ? '#a8acb2' : L === 'h' ? '#808080' : L === 'o' ? orm(0, 0.35, 1) : '#000');
    if (L === 'a' || L === 'h') for (let j = 0; j < H; j++) { x.fillStyle = `rgba(${L === 'a' ? '0,0,0' : '255,255,255'},${R() * 0.12})`; x.fillRect(0, j, W, 1); }
  },
  // ribbed blower case / cam covers (crinkle paint with fins)
  ribs(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? (p.color || '#b8bcc2') : L === 'h' ? '#808080' : L === 'o' ? orm(0, p.rough ?? 0.3, p.metal ?? 1) : '#000');
    if (L === 'e') return;
    for (let i = 0; i < W; i += 10) { x.fillStyle = L === 'a' ? 'rgba(0,0,0,0.3)' : L === 'h' ? lin(x, i, 0, i + 10, 0, [[0, '#404040'], [0.5, '#f0f0f0'], [1, '#404040']]) : orm(0, 0.25, 1); x.fillRect(i, 0, L === 'h' ? 10 : 3, H); }
    if (p.text && L === 'a') { x.fillStyle = '#f0f0f0'; x.font = `bold ${H * 0.3 | 0}px Arial`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(p.text, W / 2, H / 2); }
  },
  // drive belt (ribbed rubber, scrolls with rpm)
  belt(x, W, H, L) {
    fill(x, W, H, L === 'a' ? '#0c0c0c' : L === 'h' ? '#808080' : L === 'o' ? orm(0, 0.8, 0) : '#000');
    if (L === 'a' || L === 'h') for (let i = 0; i < W; i += 8) { x.fillStyle = L === 'a' ? '#2a2a2a' : '#d0d0d0'; x.fillRect(i, 0, 3, H); }
  },
  // flat colour swatch (trim colours not in the kit)
  solid(x, W, H, L, p) { fill(x, W, H, L === 'a' ? p.color : L === 'h' ? '#808080' : L === 'o' ? orm(p.cc ?? 0, p.r ?? 0.5, p.m ?? 0) : p.glow || '#000'); },
  // emissive strip (ambient light, hybrid accents)
  glow(x, W, H, L, p) {
    if (L === 'e') { fill(x, W, H, '#000'); x.fillStyle = lin(x, 0, 0, 0, H, [[0, 'rgba(0,0,0,0)'], [0.5, '#ffffff'], [1, 'rgba(0,0,0,0)']]); x.fillRect(0, 0, W, H); }
    else fill(x, W, H, L === 'a' ? (p.color || '#d8e0ff') : L === 'h' ? '#808080' : orm(1, 0.1, 0));
  },
  // plate recess (dark surround behind the number plate)
  recess(x, W, H, L) { fill(x, W, H, L === 'a' ? '#08080a' : L === 'h' ? '#505050' : L === 'o' ? orm(0, 0.7, 0) : '#000'); },
  // mud flap: rubber with an embossed wordmark
  flap(x, W, H, L, p) {
    fill(x, W, H, L === 'a' ? (p.color || '#111') : L === 'h' ? '#808080' : L === 'o' ? orm(0, 0.85, 0) : '#000');
    if (L === 'a' || L === 'h') { x.save(); x.translate(W / 2, H * 0.7); x.rotate(-Math.PI / 2); x.fillStyle = L === 'a' ? 'rgba(255,255,255,0.75)' : '#c0c0c0'; x.font = `bold ${W * 0.22 | 0}px Arial`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(p.text || 'BT', 0, 0); x.restore(); }
  },
};

// ------------------------------------------------------------ atlas
// cells: { name: { p: painter, w, h (grid units), ...params } }
export function identityAtlas(key, cells) {
  return once('id:' + key, () => {
    const L = {};
    for (const k of ['a', 'e', 'h', 'o']) L[k] = canvas(AW, AH);
    L.a[1].fillStyle = '#111'; L.a[1].fillRect(0, 0, AW, AH);
    L.e[1].fillStyle = '#000'; L.e[1].fillRect(0, 0, AW, AH);
    L.h[1].fillStyle = '#808080'; L.h[1].fillRect(0, 0, AW, AH);
    L.o[1].fillStyle = orm(0, 0.6, 0); L.o[1].fillRect(0, 0, AW, AH);
    // shelf packer on the 64 px grid
    const cols = AW / G, rows = AH / G, used = new Uint8Array(cols * rows);
    const rects = {};
    const place = (w, h) => {
      for (let j = 0; j + h <= rows; j++) for (let i = 0; i + w <= cols; i++) {
        let ok = true;
        for (let b = 0; b < h && ok; b++) for (let a = 0; a < w; a++) if (used[(j + b) * cols + i + a]) { ok = false; break; }
        if (ok) { for (let b = 0; b < h; b++) for (let a = 0; a < w; a++) used[(j + b) * cols + i + a] = 1; return [i, j]; }
      }
      throw new Error('identity atlas full: ' + key);
    };
    const order = Object.entries(cells).sort((a, b) => (b[1].w || 1) * (b[1].h || 1) - (a[1].w || 1) * (a[1].h || 1));
    for (const [name, c] of order) {
      const w = c.w || 1, h = c.h || 1;
      const [i, j] = place(w, h);
      const X = i * G, Y = j * G, W = w * G, H = h * G;
      for (const k of ['a', 'e', 'h', 'o']) {
        const x = L[k][1];
        x.save(); x.beginPath(); x.rect(X, Y, W, H); x.clip(); x.translate(X, Y);
        PAINTERS[c.p](x, W, H, k, c);
        x.restore();
      }
      // UV rect (flipY): inset by 1.5 px against bleeding
      rects[name] = [(X + 1.5) / AW, 1 - (Y + H - 1.5) / AH, (X + W - 1.5) / AW, 1 - (Y + 1.5) / AH];
    }
    const normal = normalFromHeight(heightOf(L.h[1], AW, AH), AW, AH, 2.6);
    const out = { map: tex(L.a[0]), emissive: tex(L.e[0]), normal: tex(normal, false), orm: tex(L.o[0], false), rects };
    for (const t of [out.map, out.emissive, out.normal, out.orm]) t.userData = { cached: true };
    return out;
  });
}

// body-space livery (same UVs as the body detail map): RGBA decal over the paint
export function liveryTexture(key, m, draw) {
  return once('livery:' + key, () => {
    const W = 2048, H = 1024;
    const [c, x] = canvas(W, H);
    const px = (u) => u * W, py = (s, sd) => (sd > 0 ? 1 - 0.5 * s : 0.5 * s) * H;
    draw(x, { W, H, px, py, sOf: (ny) => m.sOfNy(ny), uz: (z) => m.uOf(z), m });
    const t = tex(c);
    t.userData = { cached: true };
    return t;
  });
}

// ground decal for puddle lamps (a ring of light with a pattern)
export function puddleTexture() {
  return once('puddle', () => {
    const S = 256;
    const [c, x] = canvas(S, S);
    x.fillStyle = rad(x, S / 2, S / 2, 0, S / 2, [[0, 'rgba(255,255,255,0.9)'], [0.55, 'rgba(255,255,255,0.5)'], [1, 'rgba(255,255,255,0)']]);
    x.fillRect(0, 0, S, S);
    x.globalCompositeOperation = 'destination-out';
    x.strokeStyle = 'rgba(0,0,0,0.85)'; x.lineWidth = 6;
    for (let k = 0; k < 12; k++) { const a = (k / 12) * Math.PI * 2; x.beginPath(); x.moveTo(S / 2 + Math.cos(a) * 30, S / 2 + Math.sin(a) * 30); x.lineTo(S / 2 + Math.cos(a) * 110, S / 2 + Math.sin(a) * 110); x.stroke(); }
    x.beginPath(); x.arc(S / 2, S / 2, 70, 0, Math.PI * 2); x.stroke();
    const t = tex(c);
    t.userData = { cached: true };
    return t;
  });
}

export const ATLAS_SIZE = [AW, AH];
export { THREE };

// cross-mesh face card for the cheap mesh rims: a lattice between the main
// spokes with real holes (alpha-tested), drawn on one instanced card per car
export function meshCardTexture() {
  return once('meshCard', () => {
    const S = 256, c0 = S / 2, r0 = S * 0.12, r1 = S / 2 - 3;
    const [c, x] = canvas(S, S);
    x.clearRect(0, 0, S, S);
    x.save(); x.beginPath(); x.arc(c0, c0, r1, 0, Math.PI * 2); x.arc(c0, c0, r0, 0, Math.PI * 2, true); x.clip();
    x.strokeStyle = '#f2f2f2'; x.lineWidth = 5;
    for (let k = 0; k < 14; k++) {
      const a = (k / 14) * Math.PI * 2;
      for (const d of [1, -1]) {
        x.beginPath();
        for (let t = 0; t <= 1.001; t += 0.1) { const r = r0 + (r1 - r0) * t, an = a + d * t * 0.9; x.lineTo(c0 + Math.cos(an) * r, c0 + Math.sin(an) * r); }
        x.stroke();
      }
    }
    x.restore();
    x.strokeStyle = '#d8d8d8'; x.lineWidth = 6; x.beginPath(); x.arc(c0, c0, r1 - 2, 0, Math.PI * 2); x.stroke();
    const t = tex(c);
    t.userData = { cached: true };
    return t;
  });
}
