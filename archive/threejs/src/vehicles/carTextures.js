// Canvas textures for the shared car platform (CarModel). Everything is drawn
// at runtime and cached at module level:
//  - kitAtlas(): one atlas (albedo, roughness/metalness/clearcoat, normal,
//    emissive) for every small dark/metal part, so trim, chrome, carbon,
//    grilles, cabin, driver, badges and plates all merge into ONE draw call
//  - bodyDetail(): body-space normal + mask maps per car body (shut lines,
//    handle recesses, fuel flap, lettering, AO, grime and scratch masks)
//  - lampAtlas(): reflector bowls, projector rings, LED strips, fluting
//  - glassFrit(): ceramic frit band and windscreen tint gradient
//  - rimTexture / wheelFaceTexture: badge cap, spoke face and speed blur
import * as THREE from 'three';
import { mulberry32 } from '../core/textures.js';

const cache = new Map();
const once = (key, fn) => { if (!cache.has(key)) cache.set(key, fn()); return cache.get(key); };

function canvas(w, h) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  return [c, c.getContext('2d', { willReadFrequently: true })];
}
function tex(c, srgb = true, repeat = false) {
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = srgb ? THREE.SRGBColorSpace : THREE.NoColorSpace;
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  t.anisotropy = 8;
  return t;
}

// height field (Float32Array, 0..1) → tangent-space normal canvas
function normalFromHeight(h, W, H, strength, wrap = false) {
  const [c, x] = canvas(W, H);
  const img = x.createImageData(W, H), d = img.data;
  const at = (i, j) => {
    if (wrap) { i = (i + W) % W; j = (j + H) % H; } else { i = Math.min(W - 1, Math.max(0, i)); j = Math.min(H - 1, Math.max(0, j)); }
    return h[j * W + i];
  };
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) {
    const nx = (at(i - 1, j) - at(i + 1, j)) * strength, ny = (at(i, j + 1) - at(i, j - 1)) * strength;
    const l = 1 / Math.hypot(nx, ny, 1);
    const k = (j * W + i) * 4;
    d[k] = (nx * l * 0.5 + 0.5) * 255; d[k + 1] = (ny * l * 0.5 + 0.5) * 255; d[k + 2] = (l * 0.5 + 0.5) * 255; d[k + 3] = 255;
  }
  x.putImageData(img, 0, 0);
  return c;
}
// read a greyscale canvas into a height array
function heightOf(ctx, W, H) {
  const d = ctx.getImageData(0, 0, W, H).data, h = new Float32Array(W * H);
  for (let i = 0; i < h.length; i++) h[i] = d[i * 4] / 255;
  return h;
}

// ============================================================ kit atlas
// 1024² atlas. Solid swatches are 64 px cells sampled at their centre; the
// textured regions are mapped with "fit" UVs. Badges and plates are drawn
// lazily into free slots the first time a car asks for them.
const KS = 1024;
const SOLIDS = [
  // name, albedo, roughness, metalness, clearcoat
  ['trim', '#0d0d0e', 0.6, 0.1, 0], ['gloss', '#060607', 0.14, 0.2, 1], ['chrome', '#e8eaec', 0.06, 1, 0],
  ['darkChrome', '#4a4d52', 0.2, 1, 0], ['under', '#0b0b0b', 0.92, 0, 0], ['well', '#070707', 0.96, 0, 0],
  ['interior', '#19191b', 0.85, 0, 0], ['alcantara', '#121214', 1, 0, 0], ['leather', '#2c1e17', 0.55, 0, 0.3],
  ['visor', '#060606', 0.05, 0.85, 1], ['soot', '#050505', 1, 0, 0], ['white', '#efefef', 0.3, 0.2, 1],
  ['metal', '#6d7076', 0.35, 0.9, 0], ['rubber', '#141414', 0.9, 0, 0], ['red', '#c81810', 0.3, 0.1, 1],
  ['mirror', '#cfd6dc', 0.02, 1, 0],
  ['helmet0', '#f4f4f4', 0.18, 0.05, 1], ['helmet1', '#ffcc00', 0.18, 0.05, 1], ['helmet2', '#e01010', 0.18, 0.05, 1],
  ['helmet3', '#1050e0', 0.18, 0.05, 1], ['helmet4', '#20c040', 0.18, 0.05, 1], ['helmet5', '#ff6a00', 0.18, 0.05, 1],
  ['glove', '#1a1a1c', 0.7, 0, 0], ['belt', '#202226', 0.8, 0, 0], ['amber', '#ff9a1a', 0.3, 0, 1],
  ['steel', '#9a9ea4', 0.3, 1, 0], ['blackPlastic', '#101011', 0.45, 0, 0], ['shark', '#0a0a0b', 0.25, 0.1, 1],
  // C1: cabin / engine-bay solids (row 1 has room for 32 cells in all)
  ['headliner', '#55575c', 0.95, 0, 0], ['carpet', '#161618', 1, 0, 0], ['block', '#3b3e43', 0.45, 0.7, 0], ['exhaustPipe', '#6b5a4a', 0.5, 0.85, 0],
];
const REGIONS = {
  carbon: [0, 128, 256, 384], grille: [256, 128, 768, 256], cowl: [256, 256, 768, 320], wellAO: [768, 128, 1024, 256],
  seat: [0, 384, 256, 640], dash: [256, 384, 512, 512], gauge: [512, 384, 768, 512], suit: [768, 384, 1024, 640],
  tip: [256, 320, 512, 384], vent: [512, 320, 768, 384], diffuser: [768, 256, 1024, 384], helmetDecal: [256, 512, 512, 640],
};
const BADGE_ROW = 640, PLATE_ROW = 768;

export function kitAtlas() {
  return once('kit', () => {
    const [ca, a] = canvas(KS, KS);  // albedo
    const [co, o] = canvas(KS, KS);  // R clearcoat, G roughness, B metalness
    const [ch, h] = canvas(KS, KS);  // height for the normal map
    const [ce, e] = canvas(KS, KS);  // emissive
    a.fillStyle = '#101010'; a.fillRect(0, 0, KS, KS);
    o.fillStyle = 'rgb(0,200,0)'; o.fillRect(0, 0, KS, KS);
    h.fillStyle = '#808080'; h.fillRect(0, 0, KS, KS);
    e.fillStyle = '#000'; e.fillRect(0, 0, KS, KS);
    const cells = {};
    const orm = (cc, r, m) => `rgb(${Math.round(cc * 255)},${Math.round(r * 255)},${Math.round(m * 255)})`;
    SOLIDS.forEach(([name, col, r, m, cc], i) => {
      const x0 = (i % 16) * 64, y0 = Math.floor(i / 16) * 64;
      a.fillStyle = col; a.fillRect(x0, y0, 64, 64);
      o.fillStyle = orm(cc, r, m); o.fillRect(x0, y0, 64, 64);
      cells[name] = [x0, y0, x0 + 64, y0 + 64];
    });
    const R = mulberry32(42);
    const region = (name, fnA, fnO, fnH, fnE) => {
      const [x0, y0, x1, y1] = REGIONS[name];
      cells[name] = REGIONS[name];
      for (const [ctx, fn] of [[a, fnA], [o, fnO], [h, fnH], [e, fnE]]) {
        if (!fn) continue;
        ctx.save(); ctx.beginPath(); ctx.rect(x0, y0, x1 - x0, y1 - y0); ctx.clip(); ctx.translate(x0, y0);
        fn(ctx, x1 - x0, y1 - y0); ctx.restore();
      }
    };
    // carbon weave: 2x2 twill, glossy clearcoat
    region('carbon', (x, W, H) => {
      const n = 32, cs = W / n;
      for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
        const hor = ((i + j) >> 1) % 2 === 0;
        const g = hor ? x.createLinearGradient(0, j * cs, 0, (j + 1) * cs) : x.createLinearGradient(i * cs, 0, (i + 1) * cs, 0);
        g.addColorStop(0, '#0a0a0b'); g.addColorStop(0.5, '#2e2f33'); g.addColorStop(1, '#0a0a0b');
        x.fillStyle = g; x.fillRect(i * cs, j * cs, cs, cs);
      }
    }, (x, W, H) => { x.fillStyle = orm(1, 0.3, 0.3); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      const n = 32, cs = W / n;
      for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
        const hor = ((i + j) >> 1) % 2 === 0;
        const g = hor ? x.createLinearGradient(0, j * cs, 0, (j + 1) * cs) : x.createLinearGradient(i * cs, 0, (i + 1) * cs, 0);
        g.addColorStop(0, '#727272'); g.addColorStop(0.5, '#8c8c8c'); g.addColorStop(1, '#727272');
        x.fillStyle = g; x.fillRect(i * cs, j * cs, cs, cs);
      }
    });
    // honeycomb grille mesh with depth
    const honey = (x, W, H, line, fill) => {
      x.fillStyle = fill; x.fillRect(0, 0, W, H);
      x.strokeStyle = line; x.lineWidth = 3;
      const r = 9, hh = Math.sqrt(3) * r;
      for (let row = -1; row < H / hh + 1; row++) for (let col = -1; col < W / (r * 1.5) + 1; col++) {
        const cx = col * r * 1.5, cy = row * hh + (col % 2 ? hh / 2 : 0);
        x.beginPath();
        for (let k = 0; k <= 6; k++) { const an = (k / 6) * Math.PI * 2; x.lineTo(cx + Math.cos(an) * r, cy + Math.sin(an) * r); }
        x.stroke();
      }
    };
    region('grille', (x, W, H) => honey(x, W, H, '#2c2c2e', '#030303'), (x, W, H) => { x.fillStyle = orm(0, 0.55, 0.35); x.fillRect(0, 0, W, H); },
      (x, W, H) => honey(x, W, H, '#c0c0c0', '#202020'));
    // cowl louvres
    region('cowl', (x, W, H) => {
      x.fillStyle = '#0b0b0c'; x.fillRect(0, 0, W, H);
      for (let i = 0; i < W; i += 10) { x.fillStyle = '#020202'; x.fillRect(i, 8, 4, H - 16); }
    }, null, (x, W, H) => {
      x.fillStyle = '#909090'; x.fillRect(0, 0, W, H);
      for (let i = 0; i < W; i += 10) { const g = x.createLinearGradient(i, 0, i + 6, 0); g.addColorStop(0, '#202020'); g.addColorStop(1, '#a0a0a0'); x.fillStyle = g; x.fillRect(i, 8, 6, H - 16); }
    });
    // wheel-well liner: textured plastic, darkest at the crown (baked AO)
    region('wellAO', (x, W, H) => {
      const g = x.createLinearGradient(0, 0, W, 0);
      g.addColorStop(0, '#191919'); g.addColorStop(0.35, '#060606'); g.addColorStop(0.65, '#060606'); g.addColorStop(1, '#191919');
      x.fillStyle = g; x.fillRect(0, 0, W, H);
      for (let i = 0; i < 1500; i++) { const v = 8 + R() * 18; x.fillStyle = `rgba(${v},${v},${v},0.6)`; x.fillRect(R() * W, R() * H, 2, 2); }
    }, (x, W, H) => { x.fillStyle = orm(0, 0.95, 0); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      for (let i = 0; i < 2500; i++) { const v = 100 + R() * 60; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(R() * W, R() * H, 2, 2); }
    });
    // sports seat: bolsters, perforated centre, contrast stitching
    region('seat', (x, W, H) => {
      x.fillStyle = '#1c1d20'; x.fillRect(0, 0, W, H);
      x.fillStyle = '#26272b'; x.fillRect(W * 0.28, 0, W * 0.44, H);
      x.fillStyle = '#0c0c0e';
      for (let j = 6; j < H; j += 9) for (let i = W * 0.3 + ((j / 9) % 2) * 4; i < W * 0.7; i += 9) x.fillRect(i, j, 2.5, 2.5);
      x.strokeStyle = '#c3221c'; x.lineWidth = 2; x.setLineDash([5, 4]);
      for (const xx of [W * 0.27, W * 0.73]) { x.beginPath(); x.moveTo(xx, 0); x.lineTo(xx, H); x.stroke(); }
      for (let j = H * 0.2; j < H; j += H * 0.2) { x.beginPath(); x.moveTo(W * 0.28, j); x.lineTo(W * 0.72, j); x.stroke(); }
    }, (x, W, H) => { x.fillStyle = orm(0, 0.8, 0); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      x.fillStyle = '#909090'; x.fillRect(0, 0, W, H);
      const g = x.createLinearGradient(0, 0, W, 0);
      g.addColorStop(0, '#c0c0c0'); g.addColorStop(0.25, '#808080'); g.addColorStop(0.28, '#404040'); g.addColorStop(0.3, '#8a8a8a');
      g.addColorStop(0.7, '#8a8a8a'); g.addColorStop(0.72, '#404040'); g.addColorStop(0.75, '#808080'); g.addColorStop(1, '#c0c0c0');
      x.fillStyle = g; x.fillRect(0, 0, W, H);
      x.fillStyle = '#505050';
      for (let j = H * 0.2; j < H; j += H * 0.2) x.fillRect(W * 0.28, j - 1.5, W * 0.44, 3);
      for (let j = 6; j < H; j += 9) for (let i = W * 0.3 + ((j / 9) % 2) * 4; i < W * 0.7; i += 9) x.fillRect(i, j, 2.5, 2.5);
    });
    // dashboard top: grained soft-touch with a stitch line
    region('dash', (x, W, H) => {
      x.fillStyle = '#141416'; x.fillRect(0, 0, W, H);
      for (let i = 0; i < 4000; i++) { const v = 14 + R() * 14; x.fillStyle = `rgb(${v},${v},${v + 2})`; x.fillRect(R() * W, R() * H, 1, 1); }
      x.strokeStyle = '#3a3a40'; x.lineWidth = 1.5; x.setLineDash([4, 3]);
      x.beginPath(); x.moveTo(0, H * 0.7); x.lineTo(W, H * 0.7); x.stroke();
    }, (x, W, H) => { x.fillStyle = orm(0, 0.9, 0); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      for (let i = 0; i < 6000; i++) { const v = 110 + R() * 40; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(R() * W, R() * H, 1, 1); }
    });
    // instrument cluster: two dials + centre display (emissive)
    const dials = (x, W, H, lit) => {
      x.fillStyle = lit ? '#000' : '#08090b'; x.fillRect(0, 0, W, H);
      for (const [cx, rr] of [[W * 0.22, H * 0.42], [W * 0.78, H * 0.42]]) {
        x.strokeStyle = lit ? '#e8f4ff' : '#2a2c30'; x.lineWidth = 3;
        x.beginPath(); x.arc(cx, H * 0.5, rr, Math.PI * 0.75, Math.PI * 2.25); x.stroke();
        for (let k = 0; k <= 10; k++) {
          const an = Math.PI * 0.75 + (k / 10) * Math.PI * 1.5;
          x.strokeStyle = lit ? (k >= 8 && cx > W / 2 ? '#ff3020' : '#d8ecff') : '#202226'; x.lineWidth = 2;
          x.beginPath(); x.moveTo(cx + Math.cos(an) * rr * 0.78, H * 0.5 + Math.sin(an) * rr * 0.78); x.lineTo(cx + Math.cos(an) * rr * 0.95, H * 0.5 + Math.sin(an) * rr * 0.95); x.stroke();
        }
        x.strokeStyle = lit ? '#ff5a1a' : '#000'; x.lineWidth = 3;
        x.beginPath(); x.moveTo(cx, H * 0.5); x.lineTo(cx + Math.cos(Math.PI * 1.1) * rr * 0.85, H * 0.5 + Math.sin(Math.PI * 1.1) * rr * 0.85); x.stroke();
      }
      x.fillStyle = lit ? '#40c8ff' : '#0a0c10'; x.fillRect(W * 0.42, H * 0.3, W * 0.16, H * 0.4);
    };
    region('gauge', (x, W, H) => dials(x, W, H, false), (x, W, H) => { x.fillStyle = orm(1, 0.2, 0); x.fillRect(0, 0, W, H); }, null, (x, W, H) => dials(x, W, H, true));
    // racing suit: panel seams and shoulder stripes (texture only)
    region('suit', (x, W, H) => {
      x.fillStyle = '#1b1d22'; x.fillRect(0, 0, W, H);
      x.fillStyle = '#c8301c'; x.fillRect(0, H * 0.18, W, H * 0.06); x.fillRect(W * 0.46, 0, W * 0.08, H);
      x.strokeStyle = '#0c0d10'; x.lineWidth = 2;
      for (const yy of [H * 0.4, H * 0.62, H * 0.84]) { x.beginPath(); x.moveTo(0, yy); x.lineTo(W, yy); x.stroke(); }
    }, (x, W, H) => { x.fillStyle = orm(0, 0.85, 0); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      x.fillStyle = '#808080'; x.fillRect(0, 0, W, H);
      x.fillStyle = '#5a5a5a'; for (const yy of [H * 0.4, H * 0.62, H * 0.84]) x.fillRect(0, yy - 1.5, W, 3);
    });
    // exhaust tip: brushed steel with a soot gradient towards the bore
    region('tip', (x, W, H) => {
      const g = x.createLinearGradient(0, 0, 0, H);
      g.addColorStop(0, '#d8dadc'); g.addColorStop(0.7, '#b0b3b6'); g.addColorStop(0.85, '#3a3836'); g.addColorStop(1, '#0a0a0a');
      x.fillStyle = g; x.fillRect(0, 0, W, H);
    }, (x, W, H) => {
      const g = x.createLinearGradient(0, 0, 0, H);
      g.addColorStop(0, orm(0, 0.15, 1)); g.addColorStop(0.8, orm(0, 0.3, 0.9)); g.addColorStop(1, orm(0, 1, 0));
      x.fillStyle = g; x.fillRect(0, 0, W, H);
    }, (x, W, H) => { for (let j = 0; j < H; j++) { const v = 120 + R() * 20; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(0, j, W, 1); } });
    // hood / intake vents: slats
    region('vent', (x, W, H) => {
      x.fillStyle = '#030303'; x.fillRect(0, 0, W, H);
      for (let j = 3; j < H; j += 8) { x.fillStyle = '#1e1e20'; x.fillRect(0, j, W, 3); }
    }, (x, W, H) => { x.fillStyle = orm(0.5, 0.4, 0.2); x.fillRect(0, 0, W, H); }, (x, W, H) => {
      x.fillStyle = '#202020'; x.fillRect(0, 0, W, H);
      for (let j = 3; j < H; j += 8) { const g = x.createLinearGradient(0, j, 0, j + 5); g.addColorStop(0, '#f0f0f0'); g.addColorStop(1, '#606060'); x.fillStyle = g; x.fillRect(0, j, W, 5); }
    });
    // diffuser / skirt: matte textured plastic with carbon-look strakes
    region('diffuser', (x, W, H) => {
      x.fillStyle = '#0c0c0d'; x.fillRect(0, 0, W, H);
      for (let i = 0; i < 2000; i++) { const v = 10 + R() * 12; x.fillStyle = `rgb(${v},${v},${v})`; x.fillRect(R() * W, R() * H, 2, 2); }
    }, (x, W, H) => { x.fillStyle = orm(0.2, 0.7, 0.05); x.fillRect(0, 0, W, H); });
    // helmet livery band (the helmet colour cell is used for the shell)
    region('helmetDecal', (x, W, H) => {
      x.fillStyle = '#f4f4f4'; x.fillRect(0, 0, W, H);
      x.fillStyle = '#d01818'; x.fillRect(0, H * 0.45, W, H * 0.12);
      x.fillStyle = '#111'; x.fillRect(0, H * 0.6, W, H * 0.04);
    }, (x, W, H) => { x.fillStyle = orm(1, 0.18, 0.05); x.fillRect(0, 0, W, H); });

    const normal = normalFromHeight(heightOf(h, KS, KS), KS, KS, 4);
    const t = {
      canvas: { albedo: ca, orm: co, emissive: ce }, ctx: { a, o, e },
      map: tex(ca), orm: tex(co, false), normal: tex(normal, false), emissive: tex(ce),
      cells, badges: new Map(), plates: new Map(),
    };
    return t;
  });
}

// atlas UV rect (0..1, three's flipped V) for a named cell
export function kitRect(name) {
  const K = kitAtlas();
  const r = K.cells[name] || K.cells.trim;
  return pxRect(r);
}
function pxRect([x0, y0, x1, y1]) {
  const ins = 2;
  return [(x0 + ins) / KS, 1 - (y1 - ins) / KS, (x1 - ins) / KS, 1 - (y0 + ins) / KS];
}

// lazily drawn badge (round enamel emblem) in the kit atlas
export function kitBadge(letter, color = '#b01010') {
  const K = kitAtlas();
  const key = letter + color;
  if (!K.badges.has(key)) {
    const i = K.badges.size % 16;
    const x0 = i * 64, y0 = BADGE_ROW;
    const { a, o } = K.ctx;
    a.save(); a.translate(x0 + 32, y0 + 32);
    a.fillStyle = '#101010'; a.fillRect(-32, -32, 64, 64);
    const g = a.createRadialGradient(0, -6, 4, 0, 0, 31);
    g.addColorStop(0, '#f4f4f4'); g.addColorStop(0.8, '#9a9a9a'); g.addColorStop(1, '#555');
    a.fillStyle = g; a.beginPath(); a.arc(0, 0, 30, 0, Math.PI * 2); a.fill();
    a.fillStyle = color; a.beginPath(); a.arc(0, 0, 24, 0, Math.PI * 2); a.fill();
    a.fillStyle = '#fff'; a.font = 'bold 30px Arial Black, Arial'; a.textAlign = 'center'; a.textBaseline = 'middle';
    a.fillText(letter, 0, 2);
    a.restore();
    o.fillStyle = 'rgb(255,70,180)'; o.fillRect(x0, y0, 64, 64);
    K.map.needsUpdate = true; K.orm.needsUpdate = true;
    K.badges.set(key, pxRect([x0 + 1, y0 + 1, x0 + 63, y0 + 63]));
  }
  return K.badges.get(key);
}

// lazily drawn registration plate (invented format) in the kit atlas
export function kitPlate(text) {
  const K = kitAtlas();
  if (!K.plates.has(text)) {
    const i = K.plates.size % 16;
    const x0 = (i % 4) * 256, y0 = PLATE_ROW + Math.floor(i / 4) * 64;
    const { a, o } = K.ctx;
    a.save(); a.translate(x0, y0);
    a.fillStyle = '#f2f2ec'; a.fillRect(0, 0, 256, 58);
    a.fillStyle = '#1d3f9a'; a.fillRect(0, 0, 26, 58);
    a.strokeStyle = '#222'; a.lineWidth = 3; a.strokeRect(1.5, 1.5, 253, 55);
    a.fillStyle = '#111'; a.font = 'bold 40px "Arial Narrow", Arial, sans-serif';
    a.textAlign = 'center'; a.textBaseline = 'middle'; a.fillText(text, 142, 31);
    a.fillStyle = '#fff'; a.font = 'bold 12px Arial'; a.fillText('BT', 13, 46);
    a.restore();
    o.fillStyle = 'rgb(0,110,0)'; o.fillRect(x0, y0, 256, 58);
    K.map.needsUpdate = true; K.orm.needsUpdate = true;
    K.plates.set(text, pxRect([x0, y0, x0 + 256, y0 + 58]));
  }
  return K.plates.get(text);
}

// remap a geometry's 0..1 UVs into an atlas rect ('fit'), or pin every vertex
// to the rect centre ('solid')
export function setRectUV(geo, rect, mode = 'fit') {
  const [u0, v0, u1, v1] = rect;
  const n = geo.attributes.position.count;
  const uv = geo.attributes.uv;
  if (!uv || mode === 'solid') {
    const arr = new Float32Array(n * 2);
    const cu = (u0 + u1) / 2, cv = (v0 + v1) / 2;
    for (let i = 0; i < n; i++) { arr[i * 2] = cu; arr[i * 2 + 1] = cv; }
    geo.setAttribute('uv', new THREE.BufferAttribute(arr, 2));
    return geo;
  }
  const c = (x) => Math.min(1, Math.max(0, x));
  for (let i = 0; i < n; i++) uv.setXY(i, u0 + c(uv.getX(i)) * (u1 - u0), v0 + c(uv.getY(i)) * (v1 - v0));
  uv.needsUpdate = true;
  return geo;
}

// ============================================================ body detail
// Body-space maps for the lofted shell. UV: u = station (tail 0 → nose 1),
// v = 0.5·s on the left (+X) side and 1 − 0.5·s on the right, where s runs
// from the bottom centre (0) up the section to the roof centre (1).
// `m` is the CarModel (shape functions) and `f` its feature list.
export function bodyDetail(m, key) {
  return once('body:' + key, () => {
    const W = 2048, H = 1024;
    const [ch, h] = canvas(W, H);   // height
    const [cm, k] = canvas(W, H);   // mask: R ao, G grime, B scratches
    h.fillStyle = '#808080'; h.fillRect(0, 0, W, H);
    k.fillStyle = 'rgb(255,0,0)'; k.fillRect(0, 0, W, H);
    const px = (u) => u * W;
    // canvas y for section param s on side sd
    const py = (s, sd) => (sd > 0 ? 1 - 0.5 * s : 0.5 * s) * H;
    const sOf = (ny) => m.sOfNy(ny);
    const L = m.L;
    const uz = (z) => m.uOf(z);
    const mPerU = L, mPerS = m.secLen; // metres per unit u / s (approx.)
    const line = (ctx, pts, w, col) => {
      ctx.strokeStyle = col; ctx.lineWidth = w; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
      ctx.beginPath(); pts.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y))); ctx.stroke();
    };
    // a groove (shut line) in both maps: dark narrow core in height, soft AO
    const groove = (ptsFn) => {
      for (const sd of [1, -1]) {
        const pts = ptsFn(sd);
        line(k, pts, 9, 'rgba(110,0,0,0.5)');
        line(k, pts, 4, 'rgb(70,0,0)');
        line(h, pts, 5, '#5a5a5a');
        line(h, pts, 2.2, '#101010');
      }
    };
    const F = m.features;
    // --- doors
    for (const d of F.doors) {
      groove((sd) => [[px(uz(d.zF)), py(sOf(0.16), sd)], [px(uz(d.zF + d.lean)), py(sOf(0.97), sd)]]);
      groove((sd) => [[px(uz(d.zR)), py(sOf(0.16), sd)], [px(uz(d.zR)), py(sOf(0.97), sd)]]);
      groove((sd) => [[px(uz(d.zR)), py(sOf(0.16), sd)], [px(uz(d.zF)), py(sOf(0.16), sd)]]);
      // handle recess: soft oval scoop
      for (const sd of [1, -1]) {
        const cx = px(uz(d.handleZ)), cy = py(sOf(0.86), sd);
        const rx = (0.1 / mPerU) * W, ry = (0.035 / mPerS) * H * 0.5;
        const g = h.createRadialGradient(cx, cy, 1, cx, cy, rx);
        g.addColorStop(0, '#3c3c3c'); g.addColorStop(1, 'rgba(128,128,128,0)');
        h.save(); h.translate(cx, cy); h.scale(1, ry / rx); h.translate(-cx, -cy);
        h.fillStyle = g; h.beginPath(); h.arc(cx, cy, rx, 0, Math.PI * 2); h.fill(); h.restore();
        k.save(); k.translate(cx, cy); k.scale(1, ry / rx); k.translate(-cx, -cy);
        const ga = k.createRadialGradient(cx, cy, 1, cx, cy, rx); ga.addColorStop(0, 'rgba(90,0,0,0.9)'); ga.addColorStop(1, 'rgba(255,0,0,0)');
        k.fillStyle = ga; k.beginPath(); k.arc(cx, cy, rx, 0, Math.PI * 2); k.fill(); k.restore();
      }
    }
    // --- bonnet: front edge across the top, sides along the shoulder crease
    const sSh = m.sCrease, sTop = 1;
    const uHood = uz(F.hoodZ), uNose = 0.955;
    groove((sd) => [[px(uHood), py(sSh, sd)], [px(uHood), py(sTop, sd)]]);
    groove((sd) => [[px(uHood), py(sSh, sd)], [px(uNose), py(sSh - 0.02, sd)]]);
    // --- front bumper split line ahead of the front arch, and its top edge
    const uFB = uz(m.zF + m.archR + 0.06);
    groove((sd) => [[px(uFB), py(sOf(0.2), sd)], [px(uFB + 0.004), py(sOf(0.6), sd)], [px(0.995), py(sOf(0.62), sd)]]);
    // --- rear bumper split behind the rear arch and across the tail
    const uRB = uz(m.zR - m.archR - 0.06);
    groove((sd) => [[px(uRB), py(sOf(0.2), sd)], [px(uRB - 0.004), py(sOf(0.6), sd)], [px(0.005), py(sOf(0.62), sd)]]);
    // --- boot lid / tailgate
    const uBoot = F.bootU;
    groove((sd) => [[px(uBoot), py(sSh, sd)], [px(uBoot), py(sTop, sd)]]);
    groove((sd) => [[px(uBoot), py(sSh, sd)], [px(0.03), py(sSh - 0.02, sd)]]);
    // --- fuel flap (left rear quarter)
    {
      const cx = px(uz(F.fuelZ)), cy = py(sOf(0.8), 1);
      const w = (0.17 / mPerU) * W, hh = (0.13 / mPerS) * H * 0.5;
      for (const [ctx, wd, col] of [[k, 6, 'rgba(110,0,0,0.6)'], [h, 2.2, '#202020']]) {
        ctx.strokeStyle = col; ctx.lineWidth = wd;
        ctx.beginPath(); ctx.roundRect(cx - w / 2, cy - hh / 2, w, hh, Math.min(w, hh) * 0.3); ctx.stroke();
      }
    }
    // --- side lettering behind the front arch (raised chrome-look letters)
    if (F.lettering) {
      for (const sd of [1, -1]) {
        const cx = px(uz(m.zF - m.archR - 0.32)), cy = py(sOf(0.55), sd);
        const sizePx = (0.045 / mPerS) * H * 0.5;
        h.save(); h.translate(cx, cy);
        h.scale(sd > 0 ? -1 : 1, sd > 0 ? 1 : -1);
        // compensate the different metre/pixel scales of u and s
        h.scale(((1 / mPerU) * W) / ((1 / mPerS) * H * 0.5), 1);
        h.fillStyle = '#d0d0d0'; h.font = `bold ${Math.round(sizePx)}px Arial, sans-serif`; h.textAlign = 'center'; h.textBaseline = 'middle';
        h.fillText(F.lettering, 0, 0);
        h.restore();
      }
    }
    // --- baked AO: underside, sills and a halo round the wheel arches
    const sSill = sOf(0.12);
    for (const sd of [1, -1]) {
      const y0 = py(0, sd), y1 = py(sSill + 0.1, sd);
      const g = k.createLinearGradient(0, y0, 0, y1);
      g.addColorStop(0, 'rgba(40,0,0,1)'); g.addColorStop(0.5, 'rgba(120,0,0,0.6)'); g.addColorStop(1, 'rgba(255,0,0,0)');
      k.fillStyle = g; k.fillRect(0, Math.min(y0, y1), W, Math.abs(y1 - y0));
    }
    // arch halo + grime spray behind the wheels (G channel)
    const R = mulberry32(7);
    k.globalCompositeOperation = 'source-over';
    for (const zA of [m.zF, m.zR]) for (const sd of [1, -1]) {
      for (let i = 0; i <= 24; i++) {
        const th = (i / 24) * Math.PI;
        const z = zA + Math.cos(th) * (m.archR + 0.02), y = m.B.wheelRadius + Math.sin(th) * (m.archR + 0.02);
        const s = m.sAtY(m.uOf(z), y);
        if (s == null) continue;
        const cx = px(uz(z)), cy = py(s, sd);
        const g = k.createRadialGradient(cx, cy, 0, cx, cy, 26);
        g.addColorStop(0, 'rgba(70,0,0,0.55)'); g.addColorStop(1, 'rgba(255,0,0,0)');
        k.fillStyle = g; k.fillRect(cx - 26, cy - 26, 52, 52);
      }
      // grime fan behind the tyre (towards -Z = lower u)
      for (let i = 0; i < 260; i++) {
        const z = zA - m.archR * (0.4 + R() * 1.6), ny = R() * 0.45;
        const cx = px(uz(z)), cy = py(sOf(ny), sd);
        const r = 4 + R() * 16;
        const a = (1 - ny / 0.45) * 0.5 * (1 - (zA - z) / (m.archR * 2.2));
        const g = k.createRadialGradient(cx, cy, 0, cx, cy, r);
        g.addColorStop(0, `rgba(0,255,0,${Math.max(0, a)})`); g.addColorStop(1, 'rgba(0,255,0,0)');
        k.globalCompositeOperation = 'lighter';
        k.fillStyle = g; k.fillRect(cx - r, cy - r, r * 2, r * 2);
        k.globalCompositeOperation = 'source-over';
      }
    }
    // overall lower-body grime gradient
    k.globalCompositeOperation = 'lighter';
    for (const sd of [1, -1]) {
      const y0 = py(0.02, sd), y1 = py(sOf(0.4), sd);
      const g = k.createLinearGradient(0, y0, 0, y1);
      g.addColorStop(0, 'rgba(0,150,0,1)'); g.addColorStop(1, 'rgba(0,0,0,0)');
      k.fillStyle = g; k.fillRect(0, Math.min(y0, y1), W, Math.abs(y1 - y0));
    }
    // scratches (B): clusters at the corners, bumpers and door edges
    for (let c = 0; c < 22; c++) {
      const sd = R() < 0.5 ? 1 : -1;
      const u = [0.03, 0.08, 0.92, 0.97, uz(F.doors[0].zF), uz(F.doors[0].zR), 0.5][Math.floor(R() * 7)] + (R() - 0.5) * 0.05;
      const s = sOf(0.25 + R() * 0.55);
      const cx = px(u), cy = py(s, sd);
      for (let i = 0; i < 9; i++) {
        const a = (R() - 0.5) * 0.7, len = 10 + R() * 50;
        const x0 = cx + (R() - 0.5) * 40, y0 = cy + (R() - 0.5) * 30;
        k.strokeStyle = `rgba(0,0,${150 + R() * 105},1)`; k.lineWidth = 0.8 + R() * 1.4;
        k.beginPath(); k.moveTo(x0, y0); k.lineTo(x0 + Math.cos(a) * len, y0 + Math.sin(a) * len); k.stroke();
      }
    }
    k.globalCompositeOperation = 'source-over';
    // per-car identity detail (extra shut lines, rivets, louvres, rust mask...)
    m.bodyDetailHook?.({ h, k, W, H, px, py, sOf, uz, groove, line, mPerU, mPerS, R });
    const normal = normalFromHeight(heightOf(h, W, H), W, H, 3.2);
    const nt = tex(normal, false), mt = tex(cm, false);
    nt.userData = mt.userData = { cached: true };
    return { normal: nt, mask: mt };
  });
}

// ============================================================ paint micro detail
// tiling noise normal for the clearcoat orange peel
export function orangePeel() {
  return once('peel', () => {
    const S = 256, R = mulberry32(3);
    const g = new Float32Array(32 * 32).map(() => R());
    const h = new Float32Array(S * S);
    for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
      const x = (i / S) * 32, y = (j / S) * 32, xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
      const at = (a, b) => g[((b + 32) % 32) * 32 + ((a + 32) % 32)];
      const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
      h[j * S + i] = at(xi, yi) * (1 - u) * (1 - v) + at(xi + 1, yi) * u * (1 - v) + at(xi, yi + 1) * (1 - u) * v + at(xi + 1, yi + 1) * u * v;
    }
    const t = tex(normalFromHeight(h, S, S, 1.2, true), false, true);
    return t;
  });
}

// ============================================================ lamps
// 512² atlas; cells used by the light patches. Albedo, emissive pattern and a
// normal map for fluting / reflector bowls.
const LS = 512;
const LAMP_CELLS = {
  headHousing: [0, 0, 256, 128], drl: [256, 0, 512, 32], tail: [0, 128, 256, 224], tailBar: [256, 32, 512, 64],
  reverse: [256, 64, 384, 128], indicator: [384, 64, 512, 128], projector: [256, 128, 384, 256], stop: [384, 128, 512, 160],
};
export function lampAtlas() {
  return once('lamps', () => {
    const [ca, a] = canvas(LS, LS), [ce, e] = canvas(LS, LS), [ch, h] = canvas(LS, LS);
    a.fillStyle = '#111'; a.fillRect(0, 0, LS, LS);
    e.fillStyle = '#000'; e.fillRect(0, 0, LS, LS);
    h.fillStyle = '#808080'; h.fillRect(0, 0, LS, LS);
    const cell = (name, fn) => {
      const [x0, y0, x1, y1] = LAMP_CELLS[name];
      for (const [ctx, layer] of [[a, 'a'], [e, 'e'], [h, 'h']]) {
        ctx.save(); ctx.beginPath(); ctx.rect(x0, y0, x1 - x0, y1 - y0); ctx.clip(); ctx.translate(x0, y0);
        fn(ctx, x1 - x0, y1 - y0, layer); ctx.restore();
      }
    };
    // headlight housing: dark chrome reflector bowls, a projector ring, LED dots
    cell('headHousing', (x, W, H, L) => {
      if (L === 'a') {
        const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#2a2c30'); g.addColorStop(1, '#0c0d0f');
        x.fillStyle = g; x.fillRect(0, 0, W, H);
        for (const cx of [W * 0.3, W * 0.68]) {
          const r = x.createRadialGradient(cx, H * 0.48, 2, cx, H * 0.48, H * 0.42);
          r.addColorStop(0, '#f4f6f8'); r.addColorStop(0.35, '#8c9096'); r.addColorStop(0.8, '#3a3d42'); r.addColorStop(1, '#16171a');
          x.fillStyle = r; x.beginPath(); x.arc(cx, H * 0.48, H * 0.42, 0, Math.PI * 2); x.fill();
          x.strokeStyle = '#c8ccd0'; x.lineWidth = 4; x.beginPath(); x.arc(cx, H * 0.48, H * 0.3, 0, Math.PI * 2); x.stroke();
        }
        x.fillStyle = '#ff9a1a'; x.fillRect(W * 0.86, H * 0.2, W * 0.12, H * 0.6);
      } else if (L === 'e') {
        for (const cx of [W * 0.3, W * 0.68]) {
          const r = x.createRadialGradient(cx, H * 0.48, 1, cx, H * 0.48, H * 0.22);
          r.addColorStop(0, '#ffffff'); r.addColorStop(0.6, '#dfe8ff'); r.addColorStop(1, 'rgba(0,0,0,0)');
          x.fillStyle = r; x.beginPath(); x.arc(cx, H * 0.48, H * 0.25, 0, Math.PI * 2); x.fill();
        }
        x.fillStyle = '#ffffff'; for (let i = 0; i < 9; i++) x.fillRect(W * 0.08 + i * W * 0.085, H * 0.88, W * 0.05, H * 0.06);
      } else {
        for (const cx of [W * 0.3, W * 0.68]) {
          const r = x.createRadialGradient(cx, H * 0.48, 2, cx, H * 0.48, H * 0.42);
          r.addColorStop(0, '#404040'); r.addColorStop(1, '#a0a0a0');
          x.fillStyle = r; x.beginPath(); x.arc(cx, H * 0.48, H * 0.42, 0, Math.PI * 2); x.fill();
        }
      }
    });
    // daytime running LED blade
    cell('drl', (x, W, H, L) => {
      x.fillStyle = L === 'h' ? '#808080' : L === 'e' ? '#000' : '#cfd4da'; x.fillRect(0, 0, W, H);
      if (L === 'e') { const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#222'); g.addColorStop(0.5, '#fff'); g.addColorStop(1, '#222'); x.fillStyle = g; x.fillRect(4, 0, W - 8, H); }
      if (L === 'h') for (let i = 0; i < W; i += 6) { x.fillStyle = '#a0a0a0'; x.fillRect(i, 0, 3, H); }
    });
    // tail cluster: red lens with fluting and an LED strip
    cell('tail', (x, W, H, L) => {
      if (L === 'a') {
        x.fillStyle = '#5a0606'; x.fillRect(0, 0, W, H);
        for (let i = 0; i < W; i += 8) { x.fillStyle = '#7a0a0a'; x.fillRect(i, 0, 4, H); }
      } else if (L === 'e') {
        const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#601010'); g.addColorStop(0.5, '#ffffff'); g.addColorStop(1, '#601010');
        x.fillStyle = g; x.fillRect(0, 0, W, H);
        x.fillStyle = 'rgba(0,0,0,0.35)'; for (let i = 0; i < W; i += 8) x.fillRect(i + 5, 0, 3, H);
      } else {
        for (let i = 0; i < W; i += 8) { const g = x.createLinearGradient(i, 0, i + 8, 0); g.addColorStop(0, '#606060'); g.addColorStop(0.5, '#b0b0b0'); g.addColorStop(1, '#606060'); x.fillStyle = g; x.fillRect(i, 0, 8, H); }
      }
    });
    cell('tailBar', (x, W, H, L) => {
      x.fillStyle = L === 'a' ? '#4a0505' : L === 'e' ? '#ffffff' : '#808080'; x.fillRect(0, 0, W, H);
      if (L === 'e') { x.fillStyle = 'rgba(0,0,0,0.5)'; for (let i = 0; i < W; i += 5) x.fillRect(i, 0, 2, H); }
    });
    cell('stop', (x, W, H, L) => { x.fillStyle = L === 'a' ? '#4a0505' : L === 'e' ? '#ffffff' : '#808080'; x.fillRect(0, 0, W, H); });
    cell('reverse', (x, W, H, L) => {
      x.fillStyle = L === 'a' ? '#c8ccd0' : L === 'e' ? '#ffffff' : '#808080'; x.fillRect(0, 0, W, H);
      if (L === 'h') for (let j = 0; j < H; j += 6) { x.fillStyle = '#a8a8a8'; x.fillRect(0, j, W, 3); }
    });
    cell('indicator', (x, W, H, L) => {
      x.fillStyle = L === 'a' ? '#ff8a10' : L === 'e' ? '#ffffff' : '#808080'; x.fillRect(0, 0, W, H);
      if (L === 'h') for (let i = 0; i < W; i += 6) { x.fillStyle = '#a8a8a8'; x.fillRect(i, 0, 3, H); }
    });
    cell('projector', (x, W, H, L) => {
      const c = W / 2;
      if (L === 'a') { x.fillStyle = '#d4d8dc'; x.fillRect(0, 0, W, H); x.fillStyle = '#20242a'; x.beginPath(); x.arc(c, c, c * 0.7, 0, Math.PI * 2); x.fill(); }
      else if (L === 'e') { const g = x.createRadialGradient(c, c, 2, c, c, c * 0.68); g.addColorStop(0, '#fff'); g.addColorStop(1, '#8090a0'); x.fillStyle = g; x.beginPath(); x.arc(c, c, c * 0.68, 0, Math.PI * 2); x.fill(); }
      else { x.fillStyle = '#808080'; x.fillRect(0, 0, W, H); x.strokeStyle = '#c0c0c0'; x.lineWidth = 6; x.beginPath(); x.arc(c, c, c * 0.75, 0, Math.PI * 2); x.stroke(); }
    });
    const normal = normalFromHeight(heightOf(h, LS, LS), LS, LS, 3);
    const rects = {};
    for (const [k, r] of Object.entries(LAMP_CELLS)) rects[k] = [(r[0] + 1) / LS, 1 - (r[3] - 1) / LS, (r[2] - 1) / LS, 1 - (r[1] + 1) / LS];
    return { map: tex(ca), emissive: tex(ce), normal: tex(normal, false), rects };
  });
}

// ============================================================ glass
// ceramic frit band around the window edges + windscreen tint at the top.
// colour (rgb) and alpha as separate textures (alphaMap: grey, so WebGL's green and the node materials' red read the same).
export function glassFrit() {
  return once('frit', () => {
    const S = 256;
    const [cc, c] = canvas(S, S), [ca, a] = canvas(S, S);
    c.fillStyle = '#0b1016'; c.fillRect(0, 0, S, S);
    a.fillStyle = 'rgb(175,175,175)'; a.fillRect(0, 0, S, S); // clear glass ≈ 0.69 opacity
    // tint band at the top (v = 1 → canvas y = 0)
    const g = c.createLinearGradient(0, 0, 0, S * 0.22); g.addColorStop(0, '#06141f'); g.addColorStop(1, 'rgba(11,16,22,0)');
    c.fillStyle = g; c.fillRect(0, 0, S, S * 0.22);
    const ga = a.createLinearGradient(0, 0, 0, S * 0.22); ga.addColorStop(0, 'rgb(235,235,235)'); ga.addColorStop(1, 'rgba(175,175,175,0)');
    a.fillStyle = ga; a.fillRect(0, 0, S, S * 0.22);
    // frit: solid band + halftone dot fade
    const band = S * 0.035;
    c.fillStyle = '#050505'; a.fillStyle = 'rgb(255,255,255)';
    for (const ctx of [c, a]) { ctx.fillRect(0, 0, S, band); ctx.fillRect(0, S - band, S, band); ctx.fillRect(0, 0, band, S); ctx.fillRect(S - band, 0, band, S); }
    for (let ring = 0; ring < 4; ring++) {
      const off = band + ring * 3.2 + 1.6, r = 1.25 - ring * 0.28;
      for (let t = 0; t < S; t += 3.2) {
        for (const [px, py] of [[t, off], [t, S - off], [off, t], [S - off, t]]) {
          for (const ctx of [c, a]) { ctx.beginPath(); ctx.arc(px, py, r, 0, Math.PI * 2); ctx.fill(); }
        }
      }
    }
    return { map: tex(cc), alpha: tex(ca, false) };
  });
}

// ============================================================ wheels (W1)
// All wheel maps are shared by every car (the geometry maps onto fixed UV
// layouts), so a whole grid costs one set of textures.

// Tyre: 2048 (around) × 512 (across the profile). V is fixed per lathe
// profile point (TYRE_V in CarModel): 0 = inboard bead, 1 = outboard bead,
// tread band (incl. shoulders) 0.37–0.63.
export const TYRE_V = [0, 0.05, 0.13, 0.22, 0.31, 0.37, 0.41, 0.59, 0.63, 0.69, 0.78, 0.87, 0.95, 1];
export function tyreMaps() {
  return once('tyreMaps', () => {
    const W = 2048, H = 512;
    const rows = (v) => (1 - v) * H;            // v → canvas row
    const rnd = mulberry32(77);
    const [ch, h] = canvas(W, H);                // height
    const [ca, a] = canvas(W, H);                // albedo
    const [cr, r] = canvas(W, H);                // roughness (G)
    h.fillStyle = '#808080'; h.fillRect(0, 0, W, H);
    a.fillStyle = '#1c1c1d'; a.fillRect(0, 0, W, H);
    r.fillStyle = 'rgb(0,190,0)'; r.fillRect(0, 0, W, H);  // satin sidewall ≈ 0.75
    // ---- tread band
    const t0 = rows(0.63), t1 = rows(0.37), th = t1 - t0;
    a.fillStyle = '#202021'; a.fillRect(0, t0, W, th);
    r.fillStyle = 'rgb(0,215,0)'; r.fillRect(0, t0, W, th);
    h.fillStyle = '#9a9a9a'; h.fillRect(0, rows(0.59), W, rows(0.41) - rows(0.59));
    // circumferential grooves (4) with wear-indicator bars
    const grooves = [0.445, 0.495, 0.545];
    for (const gv of grooves) {
      const y = rows(gv);
      h.fillStyle = '#101010'; h.fillRect(0, y - 6, W, 12);
      a.fillStyle = '#0b0b0b'; a.fillRect(0, y - 6, W, 12);
      for (let k = 0; k < 6; k++) { const x = (k + 0.5) * W / 6; h.fillStyle = '#5a5a5a'; h.fillRect(x - 5, y - 6, 10, 12); }
    }
    // lateral shoulder grooves and sipes
    for (let x = 0; x < W; x += 32) {
      for (const [v0, v1, dir] of [[0.37, 0.43, 1], [0.57, 0.63, -1]]) {
        h.strokeStyle = '#151515'; h.lineWidth = 7;
        h.beginPath(); h.moveTo(x, rows(v0)); h.lineTo(x + 10 * dir, rows(v1)); h.stroke();
        a.strokeStyle = '#0c0c0c'; a.lineWidth = 7;
        a.beginPath(); a.moveTo(x, rows(v0)); a.lineTo(x + 10 * dir, rows(v1)); a.stroke();
      }
      // sipes in the centre ribs
      h.strokeStyle = '#444'; h.lineWidth = 2;
      for (const [v0, v1] of [[0.455, 0.485], [0.505, 0.535]]) { h.beginPath(); h.moveTo(x + 16, rows(v0)); h.lineTo(x + 20, rows(v1)); h.stroke(); }
    }
    // ---- sidewalls: rim-protector rib, raised lettering, size code, dust
    for (const out of [true, false]) {
      const V = (v) => (out ? v : 1 - v);
      const ribY = rows(V(0.9));
      h.fillStyle = '#c8c8c8'; h.fillRect(0, Math.min(ribY, rows(V(0.92))), W, Math.abs(rows(V(0.92)) - rows(V(0.88))));
      // dust and road grime on the lower sidewall (towards the rim)
      const g = a.createLinearGradient(0, rows(V(0.78)), 0, rows(V(0.97)));
      g.addColorStop(0, 'rgba(60,55,48,0)'); g.addColorStop(1, 'rgba(70,62,52,0.85)');
      a.fillStyle = g; a.fillRect(0, Math.min(rows(V(0.78)), rows(V(0.97))), W, Math.abs(rows(V(0.97)) - rows(V(0.78))));
      const gr = r.createLinearGradient(0, rows(V(0.8)), 0, rows(V(0.97)));
      gr.addColorStop(0, 'rgba(0,190,0,0)'); gr.addColorStop(1, 'rgba(0,245,0,0.9)');
      r.fillStyle = gr; r.fillRect(0, Math.min(rows(V(0.8)), rows(V(0.97))), W, Math.abs(rows(V(0.97)) - rows(V(0.8))));
      for (let k = 0; k < 2; k++) {
        const ox = k * W / 2;
        const cy = rows(V(0.75));
        for (const ctx of [h, a]) {
          ctx.save();
          ctx.translate(ox + 140, cy);
          if (!out) ctx.scale(1, -1);
          ctx.textBaseline = 'middle';
          ctx.fillStyle = ctx === h ? '#d8d8d8' : '#3c3c3e';
          ctx.font = 'bold 44px Arial Black, Arial, sans-serif';
          ctx.fillText('BURNING TIRES', 0, 0);
          ctx.font = 'bold 22px Arial, sans-serif';
          ctx.fillText('SPORT CUP · ZR · 275/35 R20 98Y', 430, -2);
          ctx.font = 'bold 16px Arial, sans-serif';
          ctx.fillText('TWI ▲', 860, 0);
          ctx.restore();
        }
      }
    }
    // fine moulding noise
    const img = h.getImageData(0, 0, W, H), d = img.data;
    for (let i = 0; i < d.length; i += 4) { const n = (rnd() - 0.5) * 6; d[i] += n; d[i + 1] += n; d[i + 2] += n; }
    h.putImageData(img, 0, 0);
    const map = tex(ca, true, true), normal = tex(normalFromHeight(heightOf(h, W, H), W, H, 2.2, true), false, true), rough = tex(cr, false, true);
    return { map, normal, rough };
  });
}

// Rim: 512². TL barrel (two-piece seam, bolt ring), TR polished lip, BL
// badge cap, BR spoke faces (polar: v = radius, root at the bottom; brake
// dust towards the roots; lathe rings for the anisotropic machined look).
export function rimTexture(badge) {
  return once('rim2:' + badge, () => {
    const S = 512, Hf = S / 2;
    const [c, x] = canvas(S, S);
    x.fillStyle = '#ffffff'; x.fillRect(0, 0, S, S);
    // barrel
    x.fillStyle = '#6a6c70'; x.fillRect(0, 0, Hf, Hf);
    x.fillStyle = '#3a3b3e'; x.fillRect(0, Hf * 0.48, Hf, 3);
    x.fillStyle = '#a0a2a6';
    for (let k = 0; k < 24; k++) { x.beginPath(); x.arc((k + 0.5) * Hf / 24, Hf * 0.42, 2.2, 0, Math.PI * 2); x.fill(); }
    // lip
    const lg = x.createLinearGradient(Hf, 0, Hf, Hf); lg.addColorStop(0, '#f4f4f4'); lg.addColorStop(0.5, '#d4d4d4'); lg.addColorStop(1, '#f0f0f0');
    x.fillStyle = lg; x.fillRect(Hf, 0, Hf, Hf);
    // badge cap
    x.fillStyle = '#151515'; x.fillRect(0, Hf, Hf, Hf);
    const cx = Hf / 2, cy = Hf * 1.5;
    x.fillStyle = '#2a2a2c'; x.beginPath(); x.arc(cx, cy, Hf / 2 - 4, 0, Math.PI * 2); x.fill();
    x.fillStyle = '#f2f2f2'; x.font = 'bold 44px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(badge, cx, cy + 2);
    // spoke faces: radius runs bottom (root) → top (lip)
    const fg = x.createLinearGradient(0, S, 0, Hf);
    fg.addColorStop(0, '#77716a'); fg.addColorStop(0.22, '#a39d96'); fg.addColorStop(0.5, '#efefef'); fg.addColorStop(1, '#ffffff');
    x.fillStyle = fg; x.fillRect(Hf, Hf, Hf, Hf);
    const rnd = mulberry32(5);
    for (let y = Hf; y < S; y += 2) { x.fillStyle = `rgba(0,0,0,${rnd() * 0.06})`; x.fillRect(Hf, y, Hf, 1); }
    return tex(c);
  });
}
export function rimNormal() {
  return once('rimN', () => {
    const S = 512, Hf = S / 2;
    const [c, x] = canvas(S, S);
    x.fillStyle = '#808080'; x.fillRect(0, 0, S, S);
    x.fillStyle = '#202020'; x.fillRect(0, Hf * 0.48, Hf, 3);
    x.fillStyle = '#e0e0e0';
    for (let k = 0; k < 24; k++) { x.beginPath(); x.arc((k + 0.5) * Hf / 24, Hf * 0.42, 2.4, 0, Math.PI * 2); x.fill(); }
    x.fillStyle = '#606060'; x.beginPath(); x.arc(Hf / 2, Hf * 1.5, Hf / 2 - 4, 0, Math.PI * 2); x.fill();
    return tex(normalFromHeight(heightOf(x, S, S), S, S, 3), false);
  });
}
// UV rects inside rimTexture (u0, v0, u1, v1); small extents, never a single
// point (the anisotropic rim needs UV derivatives)
export const RIM_UV = {
  barrel: [0.01, 0.51, 0.49, 0.99], lip: [0.51, 0.51, 0.99, 0.99], cap: [0.02, 0.02, 0.48, 0.48],
  face: [0.51, 0.01, 0.99, 0.49], hub: [0.51, 0.06, 0.99, 0.1], nut: [0.6, 0.7, 0.9, 0.8], valve: [0.1, 0.9, 0.2, 0.95],
};

// Disc: 512 × 576. Top 512² = face (radial, centre 0.5, 0.5 of that square),
// bottom 64 rows = the vented edge strip (u = around).
export const DISC_FACE_V0 = 64 / 576;
export function discMaps() {
  return once('discMaps', () => {
    const W = 512, H = 576, S = 512, C = S / 2;
    const rnd = mulberry32(31);
    const [c, x] = canvas(W, H), [ch, h] = canvas(W, H), [cr, r] = canvas(W, H);
    x.fillStyle = '#222'; x.fillRect(0, 0, W, H);
    h.fillStyle = '#808080'; h.fillRect(0, 0, W, H);
    r.fillStyle = 'rgb(0,110,0)'; r.fillRect(0, 0, W, H);
    const circ = (ctx, rad, fill) => { ctx.fillStyle = fill; ctx.beginPath(); ctx.arc(C, C, rad * C, 0, Math.PI * 2); ctx.fill(); };
    // iron ring and polished pad track
    circ(x, 1, '#8c8c8c'); circ(x, 0.975, '#b8b8b8'); circ(x, 0.56, '#9c9c9c');
    circ(r, 0.975, 'rgb(0,80,0)'); circ(r, 0.56, 'rgb(0,115,0)');
    // concentric scoring on the pad track
    for (let rr = 0.56; rr < 0.975; rr += 0.004) {
      const al = rnd() * 0.12;
      x.strokeStyle = `rgba(${rnd() < 0.5 ? '0,0,0' : '255,255,255'},${al})`; x.lineWidth = 1;
      x.beginPath(); x.arc(C, C, rr * C, 0, Math.PI * 2); x.stroke();
      h.strokeStyle = `rgba(${rnd() < 0.5 ? '0,0,0' : '255,255,255'},${al})`;
      h.beginPath(); h.arc(C, C, rr * C, 0, Math.PI * 2); h.stroke();
    }
    // directional drilled holes and curved slots
    for (let k = 0; k < 12; k++) {
      const a0 = (k / 12) * Math.PI * 2;
      for (let j = 0; j < 3; j++) {
        const rr = (0.62 + j * 0.11) * C, a = a0 + j * 0.09;
        const px = C + Math.cos(a) * rr, py = C + Math.sin(a) * rr;
        for (const [ctx, f, ch2] of [[x, '#0d0d0d', '#c4c4c4'], [h, '#000', '#b0b0b0']]) {
          ctx.fillStyle = ch2; ctx.beginPath(); ctx.arc(px, py, 7.5, 0, Math.PI * 2); ctx.fill();
          ctx.fillStyle = f; ctx.beginPath(); ctx.arc(px, py, 5, 0, Math.PI * 2); ctx.fill();
        }
        r.fillStyle = 'rgb(0,255,0)'; r.beginPath(); r.arc(px, py, 5, 0, Math.PI * 2); r.fill();
      }
      const sa = a0 + Math.PI / 12;
      for (const [ctx, col] of [[x, '#151515'], [h, '#101010']]) {
        ctx.strokeStyle = col; ctx.lineWidth = 3.5; ctx.lineCap = 'round';
        ctx.beginPath(); ctx.arc(C, C, 0.8 * C, sa - 0.08, sa + 0.08); ctx.stroke();
      }
    }
    // aluminium hat, centre bore and lug holes
    circ(x, 0.46, '#2e3036'); circ(h, 0.46, '#a0a0a0'); circ(r, 0.46, 'rgb(0,90,0)');
    const hg = x.createRadialGradient(C, C, 0.2 * C, C, C, 0.46 * C); hg.addColorStop(0, 'rgba(255,255,255,0.0)'); hg.addColorStop(1, 'rgba(255,255,255,0.12)');
    x.fillStyle = hg; x.beginPath(); x.arc(C, C, 0.46 * C, 0, Math.PI * 2); x.fill();
    circ(x, 0.17, '#0c0c0c'); circ(h, 0.17, '#303030');
    for (let k = 0; k < 5; k++) {
      const a = (k / 5) * Math.PI * 2, px = C + Math.cos(a) * 0.28 * C, py = C + Math.sin(a) * 0.28 * C;
      x.fillStyle = '#0a0a0a'; x.beginPath(); x.arc(px, py, 9, 0, Math.PI * 2); x.fill();
      h.fillStyle = '#202020'; h.beginPath(); h.arc(px, py, 9, 0, Math.PI * 2); h.fill();
    }
    // floating-disc bobbins on the hat/ring joint
    for (let k = 0; k < 8; k++) {
      const a = (k / 8) * Math.PI * 2 + 0.31, px = C + Math.cos(a) * 0.5 * C, py = C + Math.sin(a) * 0.5 * C;
      x.fillStyle = '#d8d8d8'; x.beginPath(); x.arc(px, py, 10, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#3a3a3a'; x.beginPath(); x.arc(px, py, 4, 0, Math.PI * 2); x.fill();
      h.fillStyle = '#f0f0f0'; h.beginPath(); h.arc(px, py, 10, 0, Math.PI * 2); h.fill();
    }
    // vented edge strip: two cheeks and the cooling vanes between them
    const e0 = S;
    x.fillStyle = '#8a8a8a'; x.fillRect(0, e0, W, 64);
    x.fillStyle = '#050505'; x.fillRect(0, e0 + 16, W, 32);
    x.fillStyle = '#6a6a6a';
    for (let k = 0; k < 48; k++) x.fillRect(k * W / 48, e0 + 16, 4, 32);
    h.fillStyle = '#000'; h.fillRect(0, e0 + 16, W, 32);
    h.fillStyle = '#909090'; for (let k = 0; k < 48; k++) h.fillRect(k * W / 48, e0 + 16, 4, 32);
    return { map: tex(c), normal: tex(normalFromHeight(heightOf(h, W, H), W, H, 2.5), false), rough: tex(cr, false) };
  });
}

// Caliper: 256 × 128. RGB = shading (white = caliper colour), A = decal
// (1 - alpha: invented wordmark, painted white). Polar UVs on the outboard face:
// u along the arc, v from inner to outer radius.
export function caliperMaps() {
  return once('caliper', () => {
    const W = 256, H = 128;
    const [c, x] = canvas(W, H), [ch, h] = canvas(W, H);
    x.clearRect(0, 0, W, H);
    x.fillStyle = 'rgba(255,255,255,0)'; x.fillRect(0, 0, W, H);
    h.fillStyle = '#808080'; h.fillRect(0, 0, W, H);
    // piston bulges (three per side) and a chamfer frame
    for (let k = 0; k < 3; k++) {
      const px = W * (0.22 + k * 0.28), py = H * 0.42;
      const g = h.createRadialGradient(px, py, 0, px, py, 26); g.addColorStop(0, '#d0d0d0'); g.addColorStop(1, 'rgba(128,128,128,0)');
      h.fillStyle = g; h.beginPath(); h.arc(px, py, 26, 0, Math.PI * 2); h.fill();
    }
    h.strokeStyle = '#3a3a3a'; h.lineWidth = 6; h.strokeRect(3, 3, W - 6, H - 6);
    // wordmark (alpha only: white paint)
    x.fillStyle = 'rgba(255,255,255,1)'; x.font = 'bold 30px Arial Black, Arial'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText('VANTREK', W / 2, H * 0.78);
    // RGB shading lives in a second pass: start fully white, keep the alpha
    const img = x.getImageData(0, 0, W, H), d = img.data, hd = h.getImageData(0, 0, W, H).data;
    for (let i = 0; i < d.length; i += 4) {
      const sh = 0.82 + (hd[i] / 255) * 0.25;
      d[i] = d[i + 1] = d[i + 2] = Math.min(255, sh * 235);
      d[i + 3] = 255 - d[i + 3]; // alpha = 1 - decal (a zero alpha would lose the RGB)
    }
    x.putImageData(img, 0, 0);
    const map = tex(c);
    map.premultiplyAlpha = false;
    return { map, normal: tex(normalFromHeight(heightOf(h, W, H), W, H, 3), false) };
  });
}

// Spoke face seen head-on in three panels, 768 × 256:
//   [0,1/3) sharp face (LOD1 card), [1/3,2/3) radial blur, [2/3,1) LOD2
//   card: tyre ring + blurred face. White = rim colour, alpha = coverage.
export function wheelFaceTexture(style, rimRatio) {
  return once('face3:' + style + rimRatio, () => {
    const S = 256;
    const [c, x] = canvas(S * 3, S);
    const c0 = S / 2, rr = S / 2 - 2;
    const rSp0 = rr * 0.2, rSp1 = rr * 0.93;
    const drawSharp = (ox) => {
      x.save(); x.translate(ox + c0, c0);
      x.fillStyle = 'rgba(25,26,28,1)'; x.beginPath(); x.arc(0, 0, rr, 0, Math.PI * 2); x.fill();
      const spoke = (a, w0, w1, curve = 0) => {
        x.save(); x.rotate(a);
        const g = x.createLinearGradient(-w1 * rr, 0, w1 * rr, 0); g.addColorStop(0, '#9a9a9a'); g.addColorStop(0.5, '#ffffff'); g.addColorStop(1, '#8a8a8a');
        x.fillStyle = g;
        x.beginPath(); x.moveTo(-w0 * rr / 2, rSp0); x.lineTo(w0 * rr / 2, rSp0);
        x.quadraticCurveTo(w1 * rr / 2 + curve * rr, (rSp0 + rSp1) / 2, w1 * rr / 2 + curve * rr * 1.6, rSp1);
        x.lineTo(-w1 * rr / 2 + curve * rr * 1.6, rSp1);
        x.quadraticCurveTo(-w1 * rr / 2 + curve * rr, (rSp0 + rSp1) / 2, -w0 * rr / 2, rSp0);
        x.fill(); x.restore();
      };
      const k = 1 / 0.24;
      style = style.replace('Lite', '');
      if (style === 'steel') {
        x.fillStyle = '#8a8c90'; x.beginPath(); x.arc(0, 0, rr * 0.93, 0, Math.PI * 2); x.fill();
        x.fillStyle = 'rgba(10,10,12,1)';
        for (let i = 0; i < 8; i++) { const a = (i / 8) * Math.PI * 2; x.beginPath(); x.arc(Math.cos(a) * rr * 0.62, Math.sin(a) * rr * 0.62, rr * 0.09, 0, Math.PI * 2); x.fill(); }
      } else if (style === 'split5') for (let i = 0; i < 5; i++) { const a = (i / 5) * Math.PI * 2; spoke(a - 0.13, 0.04 * k / 2.3, 0.03 * k / 2.3); spoke(a + 0.13, 0.04 * k / 2.3, 0.03 * k / 2.3); }
      else if (style === 'five') for (let i = 0; i < 5; i++) spoke((i / 5) * Math.PI * 2, 0.07 * k / 2.3, 0.085 * k / 2.3);
      else if (style === 'turbine') for (let i = 0; i < 10; i++) spoke((i / 10) * Math.PI * 2, 0.035 * k / 2.3, 0.045 * k / 2.3, 0.05 * k / 2.3 / 2);
      else for (let i = 0; i < 7; i++) { const a = (i / 7) * Math.PI * 2; spoke(a, 0.04 * k / 2.3, 0.025 * k / 2.3); spoke(a + 0.22, 0.02 * k / 2.3, 0.03 * k / 2.3, -0.015); spoke(a - 0.22, 0.02 * k / 2.3, 0.03 * k / 2.3, 0.015); }
      x.strokeStyle = '#e8e8e8'; x.lineWidth = rr * 0.07; x.beginPath(); x.arc(0, 0, rr * 0.965, 0, Math.PI * 2); x.stroke();
      x.fillStyle = '#d8d8d8'; x.beginPath(); x.arc(0, 0, rSp0 * 1.15, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#202020'; x.beginPath(); x.arc(0, 0, rSp0 * 0.55, 0, Math.PI * 2); x.fill();
      x.restore();
    };
    drawSharp(0);
    // radial blur: average the sharp face around its centre, ring by ring
    const src = x.getImageData(0, 0, S, S).data;
    const ringAvg = new Map();
    const avg = (ri) => {
      if (!ringAvg.has(ri)) {
        let sr = 0, sg = 0, sb = 0, n = 0;
        for (let t = 0; t < 180; t++) {
          const an = (t / 180) * Math.PI * 2;
          const px = Math.round(c0 + Math.cos(an) * ri), py = Math.round(c0 + Math.sin(an) * ri);
          if (px < 0 || py < 0 || px >= S || py >= S) continue;
          const k2 = (py * S + px) * 4;
          sr += src[k2]; sg += src[k2 + 1]; sb += src[k2 + 2]; n++;
        }
        ringAvg.set(ri, n ? [sr / n, sg / n, sb / n] : [0, 0, 0]);
      }
      return ringAvg.get(ri);
    };
    const img = x.createImageData(S, S), d = img.data;
    for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
      const r = Math.hypot(i - c0 + 0.5, j - c0 + 0.5);
      if (r > rr) continue;
      const [ar, ag, ab] = avg(Math.round(r));
      const k2 = (j * S + i) * 4;
      d[k2] = ar; d[k2 + 1] = ag; d[k2 + 2] = ab;
      d[k2 + 3] = r > rr - 1 ? 0 : 235;
    }
    x.putImageData(img, S, 0);
    // LOD2 card: tyre ring (dark, near-black so the rim tint barely shows)
    // around the blurred face scaled to the rim ratio
    const card = x.createImageData(S, S), e = card.data;
    const RT = S / 2 - 2, RR = RT * rimRatio;
    for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
      const r = Math.hypot(i - c0 + 0.5, j - c0 + 0.5);
      const k2 = (j * S + i) * 4;
      if (r > RT) { e[k2 + 3] = 0; continue; }
      if (r > RR) {
        const t = (r - RR) / (RT - RR), v = 20 + 10 * Math.sin(t * Math.PI) + (t > 0.85 ? 6 : 0);
        e[k2] = e[k2 + 1] = e[k2 + 2] = v; e[k2 + 3] = 255; continue;
      }
      const [ar, ag, ab] = avg(Math.round((r / RR) * rr));
      e[k2] = ar; e[k2 + 1] = ag; e[k2 + 2] = ab; e[k2 + 3] = 255;
    }
    x.putImageData(card, S * 2, 0);
    return tex(c);
  });
}

// soft additive glare for lamps (white core, slight star)
export function glareTexture() {
  return once('glare', () => {
    const S = 128;
    const [c, x] = canvas(S, S);
    const g = x.createRadialGradient(S / 2, S / 2, 0, S / 2, S / 2, S / 2);
    g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.06, 'rgba(255,255,255,0.6)'); g.addColorStop(0.22, 'rgba(255,255,255,0.12)'); g.addColorStop(0.6, 'rgba(255,255,255,0.03)'); g.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = g; x.fillRect(0, 0, S, S);
    x.globalCompositeOperation = 'lighter';
    const h = x.createLinearGradient(0, 0, S, 0); h.addColorStop(0, 'rgba(255,255,255,0)'); h.addColorStop(0.5, 'rgba(255,255,255,0.35)'); h.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = h; x.fillRect(0, S / 2 - 1.5, S, 3);
    return tex(c);
  });
}

// headlight ground pool: elongated soft cone of light
export function poolTexture() {
  return once('pool', () => {
    const W = 128, H = 256;
    const [c, x] = canvas(W, H);
    for (let j = 0; j < H; j++) {
      const t = j / H; // 0 far → 1 near the car
      const w = (0.15 + 0.85 * (1 - t)) * W * 0.5;
      const a = Math.sin(Math.min(1, t * 1.3) * Math.PI) * 0.9;
      const g = x.createLinearGradient(W / 2 - w, 0, W / 2 + w, 0);
      g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(0.5, `rgba(255,255,255,${a})`); g.addColorStop(1, 'rgba(255,255,255,0)');
      x.fillStyle = g; x.fillRect(0, j, W, 1);
    }
    return tex(c);
  });
}

// shimmering heat haze above hot exhaust tips
export function hazeTexture() {
  return once('haze', () => {
    const S = 128, R = mulberry32(11);
    const [c, x] = canvas(S, S);
    for (let i = 0; i < 90; i++) {
      const cx = S / 2 + (R() - 0.5) * S * 0.5, cy = R() * S, r = 6 + R() * 18;
      const g = x.createRadialGradient(cx, cy, 0, cx, cy, r);
      g.addColorStop(0, 'rgba(255,240,220,0.18)'); g.addColorStop(1, 'rgba(255,240,220,0)');
      x.fillStyle = g; x.fillRect(cx - r, cy - r, r * 2, r * 2);
    }
    return tex(c, true, true);
  });
}

// shared canvas helpers for the per-car identity atlases (src/vehicles/identity)
export const texUtil = { canvas, tex, normalFromHeight, heightOf, once };
