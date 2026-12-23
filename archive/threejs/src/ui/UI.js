import { CARS, PAINTS, RIMS, CALIPERS, UNDERGLOWS, TIER_COLORS, getCar, carsInTier, carStats, horsepower, topSpeed, performanceIndex, tierOfPI } from '../vehicles/specs.js';
import { CAMERA_MODES } from '../game/CameraRig.js';
import { isNightHour } from '../game/Police.js';
import { fmt, ordinal } from '../game/Race.js';
import { Career, PARTS, PART_IDS, PART_LEVELS, DIFFICULTIES, PAYOUT, money } from '../game/Career.js';
import { MAP_HALF, LOCATION_STYLE } from '../world/OpenWorld.js';
import { clockText } from '../world/Atmosphere.js';
import { viewport } from '../core/viewport.js';
import { OPTIONS, PRESETS, applyPreset, matchPreset, defaultSettings } from '../core/settings.js';
import { IS_ELECTRON, IS_TOUCH, IS_ANDROID } from '../core/platform.js';

const $ = (id) => document.getElementById(id);
const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const badge = (t) => `<span class="tier-badge" style="background:${TIER_COLORS[t]}">${t}</span>`;
const cheapest = (t) => [...carsInTier(t)].sort((a, b) => a.price - b.price)[0];
const healthColor = (h) => (h > 0.6 ? '#39d353' : h > 0.3 ? '#ffb000' : '#ff3b30');

function statBars(P, R) {
  const s = carStats(P, R);
  const labels = { speed: 'Top speed', accel: 'Accel', handling: 'Handling', nitro: 'Nitro' };
  return Object.entries(s).map(([k, v]) => `<div class="stat"><span>${labels[k]}</span><div class="bar"><div style="width:${Math.max(3, v * 100)}%"></div></div></div>`).join('')
    + `<div class="stat"><span>Power</span><span style="text-align:right">${horsepower(P)} PS · ${Math.round(P.mass)} kg · ${topSpeed(P, R)} km/h</span></div>`;
}

// draw a circuit outline into a canvas
function drawCircuit(canvas, points, color = '#ff4d1a') {
  const c = canvas.getContext('2d'), W = canvas.width, H = canvas.height;
  c.clearRect(0, 0, W, H);
  const xs = points.map((p) => p[0]), zs = points.map((p) => p[1]);
  const minX = Math.min(...xs), maxX = Math.max(...xs), minZ = Math.min(...zs), maxZ = Math.max(...zs);
  const k = Math.min((W - 40) / (maxX - minX), (H - 40) / (maxZ - minZ));
  const tx = (x) => W / 2 + (x - (minX + maxX) / 2) * k, tz = (z) => H / 2 + (z - (minZ + maxZ) / 2) * k;
  c.lineJoin = 'round';
  c.strokeStyle = color; c.lineWidth = 6;
  c.beginPath();
  const n = points.length;
  c.strokeStyle = 'rgba(0,0,0,0.55)'; c.lineWidth = 11;
  c.beginPath(); points.forEach((p, i) => (i ? c.lineTo(tx(p[0]), tz(p[1])) : c.moveTo(tx(p[0]), tz(p[1])))); c.closePath(); c.stroke();
  c.strokeStyle = color; c.lineWidth = 6;
  c.beginPath();
  for (let i = 0; i <= n; i++) {
    const p = points[i % n];
    if (i === 0) c.moveTo(tx(p[0]), tz(p[1]));
    else { const q = points[(i - 1) % n]; c.quadraticCurveTo(tx(q[0]), tz(q[1]), (tx(q[0]) + tx(p[0])) / 2, (tz(q[1]) + tz(p[1])) / 2); }
  }
  c.closePath(); c.stroke();
  c.fillStyle = '#fff'; c.beginPath(); c.arc(tx(points[0][0]), tz(points[0][1]), 6, 0, Math.PI * 2); c.fill();
}

// map icon (circle + letter / flag) on a 2D canvas
function drawIcon(c, x, y, loc, r = 11) {
  c.fillStyle = 'rgba(0,0,0,0.7)';
  c.beginPath(); c.arc(x, y, r + 2, 0, Math.PI * 2); c.fill();
  c.fillStyle = loc.color;
  c.beginPath(); c.arc(x, y, r, 0, Math.PI * 2); c.fill();
  c.fillStyle = '#fff';
  c.font = `900 ${Math.round(r * 1.15)}px Arial Black, Arial`; c.textAlign = 'center'; c.textBaseline = 'middle';
  c.fillText(loc.type === 'event' ? loc.event.tier : LOCATION_STYLE[loc.type].icon, x, y + 1);
}

// ------------------------------------------------------------ HUD
class HUD {
  constructor() {
    this.el = $('hud');
    this.tacho = $('tacho').getContext('2d');
    this.map = $('minimap').getContext('2d');
    this.msgTimer = 0;
    this.lastCam = -1;
    this.camTimer = 0;
    this.boardTimer = 0;
    this.els = {
      pos: $('hudPos'), count: $('hudCount'), lap: $('hudLap'), laps: $('hudLaps'),
      lapTime: $('hudLapTime'), best: $('hudBest'), total: $('hudTotal'), board: $('board'),
      msg: $('message'), cd: $('countdown'), ww: $('wrongway'), drift: $('drift'), ds: $('driftScore'), dc: $('driftCombo'),
      toasts: $('toasts'), cam: $('camLabel'), rHealth: $('rHealth'),
      pur: $('pursuit'), pTitle: $('purTitle'), pSub: $('purSub'), pFill: $('purFill'), pBust: $('purBust'), flash: $('copFlash'),
    };
    this.purKey = '';
  }

  // police pursuit panel; p = { status, units, cooldown, bust, nearest } or null
  pursuit(p) {
    const e = this.els;
    e.pur.classList.toggle('hidden', !p);
    e.flash.classList.toggle('on', !!p && p.status === 'pursuit');
    if (!p) return;
    const st = p.status;
    const key = st + p.units;
    if (key !== this.purKey) {
      this.purKey = key;
      e.pur.className = 'pursuit ' + st;
      e.pTitle.textContent = st === 'cooldown' ? 'COOLDOWN · STAY HIDDEN' : st === 'escaped' ? 'ESCAPED' : st === 'busted' ? 'BUSTED' : 'POLICE PURSUIT';
      e.pSub.textContent = `${p.units} unit${p.units === 1 ? '' : 's'} ${st === 'cooldown' ? 'searching' : 'chasing'}`;
    }
    e.pFill.style.width = Math.round((st === 'cooldown' ? p.cooldown : st === 'escaped' ? 1 : 0) * 100) + '%';
    e.pBust.style.width = Math.round(Math.min(1, p.bust) * 100) + '%';
  }

  _copDots(c, pts, toScreen, R, t) {
    const blink = Math.sin(t * 12) > 0;
    for (const [px, pz] of pts || []) {
      let [x, y] = toScreen(px, pz);
      const dx = x - R, dy = y - R, d = Math.hypot(dx, dy);
      if (d > R - 12) { x = R + dx / d * (R - 12); y = R + dy / d * (R - 12); }
      c.fillStyle = blink ? '#ff2a2a' : '#2a5cff'; c.strokeStyle = '#fff'; c.lineWidth = 3;
      c.beginPath(); c.arc(x, y, 9, 0, Math.PI * 2); c.fill(); c.stroke();
    }
  }

  show(v) { this.el.classList.toggle('hidden', !v); }
  setRoam(v) { this.el.classList.toggle('roam', v); if (v) { this.wrongWay(false); this.drift(0); } }

  message(text, dur = 2) {
    const m = this.els.msg;
    m.textContent = text;
    m.classList.toggle('show', !!text);
    this.msgTimer = text ? dur : 0;
  }

  countdown(text) {
    const c = this.els.cd;
    c.textContent = text;
    c.classList.remove('pop'); void c.offsetWidth; c.classList.add('pop');
    c.style.color = text === 'GO!' ? '#39ff6a' : '#fff';
  }

  toast(text, cls = 'white') {
    const t = document.createElement('div');
    t.className = 'toast ' + cls;
    t.textContent = text;
    this.els.toasts.appendChild(t);
    while (this.els.toasts.children.length > 4) this.els.toasts.firstChild.remove();
    setTimeout(() => t.remove(), 2100);
  }

  wrongWay(on) { this.els.ww.style.display = on ? 'block' : 'none'; }

  drift(score, combo = 1, failed = false) {
    const d = this.els.drift;
    if (failed) { d.classList.add('fail'); setTimeout(() => { d.classList.remove('fail', 'show'); }, 600); return; }
    d.classList.toggle('show', score > 0);
    if (score > 0) { this.els.ds.textContent = score.toLocaleString(); this.els.dc.textContent = 'DRIFT  x' + combo.toFixed(1); }
  }

  update(d, dt = 1 / 60) {
    const e = this.els;
    if (this.msgTimer > 0) { this.msgTimer -= dt; if (this.msgTimer <= 0) e.msg.classList.remove('show'); }
    if (d.lap !== undefined) {
      e.pos.textContent = d.pos; e.count.textContent = d.count;
      e.lap.textContent = d.lap; e.laps.textContent = d.laps;
      e.lapTime.textContent = fmt(d.lapTime) === '--:--.---' ? '0:00.000' : fmt(d.lapTime);
      e.best.textContent = fmt(d.best);
      e.total.textContent = fmt(d.total) === '--:--.---' ? '0:00.000' : fmt(d.total);
      this.boardTimer -= dt;
      if (this.boardTimer <= 0) {
        this.boardTimer = 0.25;
        e.board.innerHTML = d.board.map((c, i) => `<div class="r ${c.player ? 'me' : ''}"><b>${i + 1}</b><span class="dot" style="background:${c.color}"></span><span>${c.name}</span></div>`).join('');
      }
      if (d.health !== undefined) { e.rHealth.style.width = Math.max(0, d.health * 100) + '%'; e.rHealth.style.background = healthColor(d.health); }
    }
    if (d.camera !== this.lastCam) {
      if (this.lastCam !== -1) { e.cam.textContent = 'Camera: ' + CAMERA_MODES[d.camera]; e.cam.style.opacity = 1; this.camTimer = 1.5; }
      this.lastCam = d.camera;
    }
    if (this.camTimer > 0) { this.camTimer -= dt; if (this.camTimer <= 0) e.cam.style.opacity = 0; }
    this._drawTacho(d);
    if (d.worldMap) this._drawWorldMap(d.worldMap);
    else this._drawMap(d.map);
  }

  _drawTacho(d) {
    const c = this.tacho, S = 560, cx = S / 2, cy = S / 2;
    c.clearRect(0, 0, S, S);
    const a0 = Math.PI * 0.75, a1 = Math.PI * 2.25;
    const maxRpm = Math.ceil((d.redline + 500) / 1000) * 1000;
    const ang = (r) => a0 + (a1 - a0) * Math.min(1, r / maxRpm);
    const g = c.createRadialGradient(cx, cy, 60, cx, cy, 250);
    g.addColorStop(0, 'rgba(0,0,0,0.65)'); g.addColorStop(1, 'rgba(0,0,0,0.25)');
    c.fillStyle = g; c.beginPath(); c.arc(cx, cy, 250, 0, Math.PI * 2); c.fill();
    c.lineWidth = 18; c.strokeStyle = 'rgba(255,40,30,0.85)';
    c.beginPath(); c.arc(cx, cy, 214, ang(d.redline), a1); c.stroke();
    c.strokeStyle = 'rgba(255,255,255,0.85)'; c.fillStyle = '#fff';
    c.font = 'italic 900 30px Arial Black, Arial'; c.textAlign = 'center'; c.textBaseline = 'middle';
    for (let r = 0; r <= maxRpm; r += 500) {
      const a = ang(r), major = r % 1000 === 0;
      c.lineWidth = major ? 5 : 2;
      c.beginPath();
      c.moveTo(cx + Math.cos(a) * (major ? 196 : 206), cy + Math.sin(a) * (major ? 196 : 206));
      c.lineTo(cx + Math.cos(a) * 224, cy + Math.sin(a) * 224);
      c.stroke();
      if (major) c.fillText(String(r / 1000), cx + Math.cos(a) * 166, cy + Math.sin(a) * 166);
    }
    const grad = c.createLinearGradient(0, S, S, 0);
    grad.addColorStop(0, '#ff7a00'); grad.addColorStop(1, '#ff2a00');
    c.lineWidth = 10; c.strokeStyle = grad;
    c.beginPath(); c.arc(cx, cy, 236, a0, ang(d.rpm)); c.stroke();
    const a = ang(d.rpm);
    c.save();
    c.shadowColor = 'rgba(255,60,0,0.9)'; c.shadowBlur = 18;
    c.strokeStyle = '#ff3a10'; c.lineWidth = 7; c.lineCap = 'round';
    c.beginPath(); c.moveTo(cx - Math.cos(a) * 26, cy - Math.sin(a) * 26); c.lineTo(cx + Math.cos(a) * 214, cy + Math.sin(a) * 214); c.stroke();
    c.restore();
    c.fillStyle = '#111'; c.beginPath(); c.arc(cx, cy, 30, 0, Math.PI * 2); c.fill();
    c.strokeStyle = 'rgba(255,255,255,0.3)'; c.lineWidth = 3; c.stroke();
    c.fillStyle = '#fff';
    c.font = 'italic 900 100px Arial Black, Arial';
    c.fillText(String(Math.round(d.speed)), cx + 10, cy + 108);
    c.font = 'bold 22px Arial'; c.fillStyle = 'rgba(255,255,255,0.6)';
    c.fillText('KM/H', cx + 10, cy + 172);
    c.font = 'italic 900 64px Arial Black, Arial';
    c.fillStyle = d.rpm > d.redline * 0.95 ? '#ff3b30' : '#ffb000';
    c.fillText(String(d.gear), cx + 120, cy - 30);
    const n0 = Math.PI * 0.82, n1 = Math.PI * 1.32;
    c.lineWidth = 14; c.strokeStyle = 'rgba(255,255,255,0.12)';
    c.beginPath(); c.arc(cx, cy, 120, n0, n1); c.stroke();
    c.strokeStyle = d.nitroActive ? '#7fd8ff' : '#2a9dff';
    if (d.nitroActive) { c.shadowColor = '#3cb4ff'; c.shadowBlur = 20; }
    c.beginPath(); c.arc(cx, cy, 120, n1 - (n1 - n0) * d.nitro, n1); c.stroke();
    c.shadowBlur = 0;
    c.font = 'bold 18px Arial'; c.fillStyle = 'rgba(160,210,255,0.85)';
    c.fillText('N2O', cx - 112, cy - 50);
  }

  _drawMap(m) {
    const c = this.map, S = 440, R = S / 2;
    c.clearRect(0, 0, S, S);
    c.save();
    c.beginPath(); c.arc(R, R, R - 4, 0, Math.PI * 2); c.clip();
    c.translate(R, R);
    const k = 0.42;
    c.scale(k, k);
    c.rotate(m.yaw + Math.PI);
    c.translate(-m.x, -m.z);
    c.lineJoin = 'round'; c.lineCap = 'round';
    c.strokeStyle = 'rgba(0,0,0,0.6)'; c.lineWidth = 40;
    c.beginPath();
    m.path.forEach(([x, z], i) => (i ? c.lineTo(x, z) : c.moveTo(x, z)));
    c.closePath(); c.stroke();
    c.strokeStyle = 'rgba(235,235,235,0.9)'; c.lineWidth = 24; c.stroke();
    c.strokeStyle = '#ff4d1a'; c.lineWidth = 10;
    const [sx, sz] = m.path[0];
    c.beginPath(); c.moveTo(sx - 14, sz); c.lineTo(sx + 14, sz); c.stroke();
    for (const car of m.cars) {
      if (car.player) continue;
      c.fillStyle = car.color; c.strokeStyle = '#000'; c.lineWidth = 6;
      c.beginPath(); c.arc(car.x, car.z, 16, 0, Math.PI * 2); c.fill(); c.stroke();
    }
    c.restore();
    if (m.police?.length) {
      const th = m.yaw + Math.PI, cs = Math.cos(th), sn = Math.sin(th);
      this._copDots(c, m.police, (wx, wz) => { const dx = (wx - m.x) * k, dz = (wz - m.z) * k; return [R + dx * cs - dz * sn, R + dx * sn + dz * cs]; }, R, m.flash || 0);
    }
    this._arrow(c, R);
  }

  _arrow(c, R) {
    c.fillStyle = '#ff4d1a'; c.strokeStyle = '#fff'; c.lineWidth = 4;
    c.beginPath(); c.moveTo(R, R - 22); c.lineTo(R + 15, R + 16); c.lineTo(R, R + 8); c.lineTo(R - 15, R + 16); c.closePath(); c.fill(); c.stroke();
  }

  // free roam: rotating city map with location icons
  _drawWorldMap(m) {
    const c = this.map, S = 440, R = S / 2;
    const zoom = 0.72; // px per metre
    const th = m.yaw + Math.PI, cs = Math.cos(th), sn = Math.sin(th);
    const toScreen = (wx, wz) => {
      const dx = (wx - m.x) * zoom, dz = (wz - m.z) * zoom;
      return [R + dx * cs - dz * sn, R + dx * sn + dz * cs];
    };
    c.clearRect(0, 0, S, S);
    c.save();
    c.beginPath(); c.arc(R, R, R - 4, 0, Math.PI * 2); c.clip();
    c.fillStyle = '#1a3a22'; c.fillRect(0, 0, S, S);
    c.translate(R, R);
    c.rotate(th);
    c.scale(zoom, zoom);
    c.translate(-m.x, -m.z);
    c.drawImage(m.world.mapCanvas, -MAP_HALF, -MAP_HALF, MAP_HALF * 2, MAP_HALF * 2);
    c.restore();
    // traffic
    c.fillStyle = 'rgba(230,230,235,0.75)';
    for (const [tx, tz] of m.traffic || []) {
      const [x, y] = toScreen(tx, tz);
      if ((x - R) ** 2 + (y - R) ** 2 > (R - 8) ** 2) continue;
      c.beginPath(); c.arc(x, y, 4, 0, Math.PI * 2); c.fill();
    }
    this._copDots(c, m.police, toScreen, R, m.flash || 0);
    // icons (upright)
    const wp = m.waypoint;
    for (const loc of m.world.locations) {
      let [x, y] = toScreen(loc.x, loc.z);
      const dx = x - R, dy = y - R, d = Math.hypot(dx, dy);
      const isWp = wp === loc;
      if (d > R - 16) {
        if (!isWp) continue;
        x = R + dx / d * (R - 16); y = R + dy / d * (R - 16);
      }
      if (isWp) { c.strokeStyle = '#fff'; c.lineWidth = 4; c.beginPath(); c.arc(x, y, 17, 0, Math.PI * 2); c.stroke(); }
      drawIcon(c, x, y, loc, isWp ? 13 : 11);
    }
    this._arrow(c, R);
    c.strokeStyle = 'rgba(255,255,255,0.15)'; c.lineWidth = 4;
    c.beginPath(); c.arc(R, R, R - 4, 0, Math.PI * 2); c.stroke();
  }
}

// ------------------------------------------------------------ free-roam overlay
class WorldUI {
  constructor() {
    this.els = {
      money: $('wMoney'), clock: $('wClock'), day: $('wDay'), tier: $('wTier'), car: $('wCar'), pi: $('wPI'),
      health: $('wHealth'), htext: $('wHealthText'), gps: $('wGps'),
      prompt: $('prompt'), pTitle: $('pTitle'), pSub: $('pSub'), pAction: $('pAction'),
      wrecked: $('wrecked'), wrSub: $('wrSub'),
    };
    this.cache = {};
  }

  _set(key, el, prop, val) {
    if (this.cache[key] === val) return;
    this.cache[key] = val;
    el[prop] = val;
  }

  update(d) {
    const e = this.els;
    this._set('money', e.money, 'textContent', money(d.money));
    this._set('clock', e.clock, 'textContent', clockText(d.hour));
    const h = d.hour;
    this._set('day', e.day, 'textContent', h < 5.5 || h >= 20.5 ? 'Night' : h < 7.5 ? 'Dawn' : h < 17.5 ? 'Day' : h < 19.5 ? 'Sunset' : 'Dusk');
    this._set('car', e.car, 'textContent', d.carName);
    this._set('pi', e.pi, 'textContent', 'PI ' + d.pi);
    if (this.cache.tier !== d.tier) { this.cache.tier = d.tier; e.tier.textContent = d.tier; e.tier.style.background = TIER_COLORS[d.tier]; }
    const hp = Math.round(Math.max(0, d.health) * 100);
    if (this.cache.hp !== hp) {
      this.cache.hp = hp;
      e.health.style.width = hp + '%';
      e.health.style.background = healthColor(d.health);
      e.htext.textContent = d.wrecked ? 'Wrecked' : `Condition ${hp}%${hp < 35 ? ' · repair at a tuning shop' : ''}`;
    }
    const gps = d.gps ? `GPS · ${d.gps.name} · ${d.gps.dist < 1000 ? Math.round(d.gps.dist / 10) * 10 + ' m' : (d.gps.dist / 1000).toFixed(1) + ' km'}` : '';
    if (this.cache.gps !== gps) {
      this.cache.gps = gps;
      e.gps.classList.toggle('hidden', !gps);
      e.gps.textContent = gps;
      if (d.gps) e.gps.style.borderColor = d.gps.color;
    }
  }

  prompt(p) {
    const e = this.els;
    const key = p ? p.title + p.sub + p.action : '';
    if (this.cache.prompt === key) return;
    this.cache.prompt = key;
    e.prompt.classList.toggle('hidden', !p);
    if (!p) return;
    e.pTitle.textContent = p.title;
    e.pSub.textContent = p.sub;
    e.pAction.textContent = p.action;
    e.pAction.style.color = p.disabled ? '#ff6a5a' : '#fff';
    e.prompt.style.borderTopColor = p.color;
  }

  wrecked(on, cost = 0) {
    this.els.wrecked.classList.toggle('hidden', !on);
    if (on) this.els.wrSub.innerHTML = `Your car is towed to the nearest garage<br>Full repair bill: ${money(cost)}`;
  }

  reset() { this.cache = {}; }
}

// ------------------------------------------------------------ big map
class BigMap {
  constructor(app) {
    this.app = app;
    this.el = $('bigmap');
    this.canvas = $('bigmapCanvas');
    this.info = $('bmInfo');
    $('bmLegend').innerHTML = [
      ['#3fbf6a', 'Race · Easy'], ['#ffb000', 'Race · Medium'], ['#ff3b30', 'Race · Hard'],
      [LOCATION_STYLE.garage.color, 'Garage (G)'], [LOCATION_STYLE.dealer.color, 'Car dealer ($)'], [LOCATION_STYLE.tuning.color, 'Tuning shop (T)'],
    ].map(([c, l]) => `<div><i style="background:${c}"></i>${l}</div>`).join('');
    this.canvas.addEventListener('mousemove', (e) => { this.hover = this._pick(e); this.draw(); });
    this.canvas.addEventListener('click', (e) => {
      const loc = this._pick(e);
      const fr = this.app.freeRoam;
      if (!fr) return;
      if (loc) { fr.setWaypoint(fr.waypoint === loc ? null : loc); this.app.audio.uiClick(); }
      this.selected = loc;
      this.draw();
    });
    window.addEventListener('resize', () => { if (!this.el.classList.contains('hidden')) this.open(); });
  }

  open() {
    this.el.classList.remove('hidden');
    // canvas pixels per stage pixel (sharp at any window size)
    const dpr = Math.min(3, (window.devicePixelRatio || 1) * viewport.scale);
    this.canvas.width = Math.round(viewport.width * dpr); this.canvas.height = Math.round(viewport.height * dpr);
    this.dpr = dpr;
    this.selected = null;
    this.draw();
  }

  close() { this.el.classList.add('hidden'); }
  get isOpen() { return !this.el.classList.contains('hidden'); }

  _layout() {
    const W = this.canvas.width, H = this.canvas.height, d = this.dpr;
    const size = Math.min(W - 380 * d, H) - 60 * d;
    return { ox: (W - 340 * d - size) / 2, oy: (H - size) / 2, size, k: size / (MAP_HALF * 2) };
  }

  _toScreen(L, x, z) { return [L.ox + (x + MAP_HALF) * L.k, L.oy + (z + MAP_HALF) * L.k]; }

  _pick(e) {
    const fr = this.app.freeRoam;
    if (!fr) return null;
    const L = this._layout();
    const [sx, sy] = viewport.toStage(e.clientX, e.clientY);
    const mx = sx * this.dpr, my = sy * this.dpr;
    let best = null, bd = 18 * this.dpr;
    for (const loc of fr.world.locations) {
      const [x, y] = this._toScreen(L, loc.x, loc.z);
      const d = Math.hypot(x - mx, y - my);
      if (d < bd) { bd = d; best = loc; }
    }
    return best;
  }

  draw() {
    const fr = this.app.freeRoam;
    if (!fr) return;
    const c = this.canvas.getContext('2d'), L = this._layout(), d = this.dpr;
    c.clearRect(0, 0, this.canvas.width, this.canvas.height);
    c.drawImage(fr.world.mapCanvas, L.ox, L.oy, L.size, L.size);
    const wp = fr.waypoint, v = fr.player;
    // gps line
    if (wp) {
      const [ax, ay] = this._toScreen(L, v.pos.x, v.pos.z), [bx, by] = this._toScreen(L, wp.x, wp.z);
      c.setLineDash([10 * d, 8 * d]); c.strokeStyle = 'rgba(255,255,255,0.7)'; c.lineWidth = 3 * d;
      c.beginPath(); c.moveTo(ax, ay); c.lineTo(bx, by); c.stroke(); c.setLineDash([]);
    }
    for (const loc of fr.world.locations) {
      const [x, y] = this._toScreen(L, loc.x, loc.z);
      const big = loc === this.hover || loc === wp;
      if (loc === wp) { c.strokeStyle = '#fff'; c.lineWidth = 3 * d; c.beginPath(); c.arc(x, y, 19 * d, 0, Math.PI * 2); c.stroke(); }
      drawIcon(c, x, y, loc, (big ? 14 : 11) * d);
    }
    // player
    const [px, py] = this._toScreen(L, v.pos.x, v.pos.z);
    c.save(); c.translate(px, py); c.rotate(-v.yaw + Math.PI); c.scale(d, d);
    c.fillStyle = '#ff4d1a'; c.strokeStyle = '#fff'; c.lineWidth = 3;
    c.beginPath(); c.moveTo(0, -14); c.lineTo(10, 10); c.lineTo(0, 5); c.lineTo(-10, 10); c.closePath(); c.fill(); c.stroke();
    c.restore();
    // info panel
    const loc = this.hover || this.selected || wp;
    if (loc) {
      const dist = Math.hypot(loc.x - v.pos.x, loc.z - v.pos.z);
      const prompt = fr.promptFor(loc);
      this.info.innerHTML = `<b style="color:${loc.color}">${esc(loc.name)}</b>${esc(prompt.sub)}<br>${Math.round(dist)} m away`
        + (loc.type === 'event' && this.app.career.data.wins[loc.id] ? '<br><span class="tag green">Won</span>' : '')
        + `<br><small>${wp === loc ? 'GPS route set · click again to clear' : 'Click to set GPS route'}</small>`;
    } else this.info.textContent = 'Click a marker to set your GPS route.';
  }
}

// ------------------------------------------------------------ event card
class EventCard {
  constructor(app) {
    this.app = app;
    this.el = $('eventCard');
    $('evCancel').onclick = () => { app.audio.uiClick(); app.closeEventCard(); };
    $('evStart').onclick = () => { app.audio.uiClick(); app.startEvent(this.event); };
  }

  show(event) {
    const career = this.app.career, owned = career.current, d = DIFFICULTIES[event.diff];
    this.event = event;
    const loc = this.app.freeRoam.world.locations.find((l) => l.type === 'event' && l.event.id === event.id);
    const route = loc.route;
    $('evTier').textContent = event.tier; $('evTier').style.background = TIER_COLORS[event.tier];
    $('evDiff').textContent = d.label; $('evDiff').style.color = d.color;
    $('evName').textContent = event.name;
    const feats = [route.sky ? 'Skyway' : null, route.bridges ? 'River bridges' : null].filter(Boolean);
    $('evCircuit').textContent = `City circuit · ${(route.length / 1000).toFixed(2)} km lap · ${route.corners} corners${feats.length ? ' · ' + feats.join(' + ') : ''} · Tier ${event.tier} cars or slower`;
    drawCircuit($('evTrack'), route.preview, d.color);
    const first = career.isFirstWin(event);
    const p = (i) => money(Math.round(event.reward * PAYOUT[i] / 10) * 10);
    $('evGrid').innerHTML = [
      [route.laps, 'Laps'], [d.opponents, 'Opponents'], [d.label, 'Difficulty'],
      [money(event.reward + (first ? Math.round(event.reward * 0.5 / 10) * 10 : 0)), '1st prize' + (first ? ' + bonus' : '')], [p(1), '2nd'], [p(2), '3rd'],
    ].map(([b, s]) => `<div><b>${b}</b><span>${s}</span></div>`).join('');
    const warns = [];
    const night = isNightHour(career.data.hour);
    $('evPolice').classList.toggle('hidden', !night);
    if (owned.health < 0.5) warns.push(`Your car is at ${Math.round(owned.health * 100)}% condition: less power and closer to being wrecked.`);
    if (career.data.wins[event.id]) warns.push(`Won ${career.data.wins[event.id]}× already.`);
    $('evWarn').textContent = warns.join(' ');
    this.el.classList.remove('hidden');
  }

  hide() { this.el.classList.add('hidden'); }
}

// ------------------------------------------------------------ title + starter
class TitleUI {
  constructor(app) {
    this.app = app;
    this.el = $('title');
    $('continueBtn').onclick = () => { app.audio.uiClick(); app.continueCareer(); };
    $('newBtn').onclick = () => {
      app.audio.uiClick();
      if (app.career && !confirm('Start a new career? Your current save will be replaced.')) return;
      app.openStarter();
    };
    $('catalogBtn').onclick = () => { app.audio.uiClick(); app.openCatalog(); };
    $('settingsBtn').onclick = () => { app.audio.uiClick(); app.ui.settings.open(); };
  }

  show(v) {
    this.el.classList.toggle('hidden', !v);
    if (!v) return;
    const c = this.app.career;
    $('continueBtn').classList.toggle('hidden', !c);
    if (c) {
      const cur = c.current;
      $('continueInfo').textContent = `${getCar(cur.id).name} · ${money(c.money)} · ${c.data.stats.wins} wins · ${c.data.cars.length} car${c.data.cars.length > 1 ? 's' : ''}`;
    }
  }
}

class StarterUI {
  constructor(app) {
    this.app = app;
    this.el = $('starter');
    this.cars = carsInTier('E');
    this.i = 0;
    this.color = this.cars[0].defaultColor;
    $('prevCar').onclick = () => this.cycle(-1);
    $('nextCar').onclick = () => this.cycle(1);
    $('starterBack').onclick = () => { app.audio.uiClick(); app.toTitle(); };
    $('starterGo').onclick = () => { app.audio.uiClick(); app.startCareer(this.cars[this.i].id, this.color); };
    const el = $('paints');
    this.swatches = PAINTS.map((c) => {
      const d = document.createElement('div');
      d.className = 'swatch';
      d.style.background = `radial-gradient(circle at 35% 30%, #ffffff55, ${c} 45%, #000 120%)`;
      d.onclick = () => { this.color = c; app.showroom.setPaint(c); app.audio.uiMove(); this._sw(); };
      el.appendChild(d);
      return [d, c];
    });
  }

  _sw() { this.swatches.forEach(([d, c]) => d.classList.toggle('active', c === this.color)); }

  show(v) {
    this.el.classList.toggle('hidden', !v);
    if (v) this.refresh();
  }

  cycle(dir) {
    this.i = (this.i + dir + this.cars.length) % this.cars.length;
    this.color = this.cars[this.i].defaultColor;
    this.app.audio.uiMove();
    this.refresh();
  }

  refresh() {
    const car = this.cars[this.i];
    this.app.showroom.setCar(car, { color: this.color, rim: 'Silver', caliper: '#d01818', underglow: null });
    $('carName').textContent = car.name;
    $('carClass').textContent = car.class;
    const pi = performanceIndex(car.physics, car.body.wheelRadius);
    $('starterTier').textContent = tierOfPI(pi);
    $('starterTier').style.background = TIER_COLORS[tierOfPI(pi)];
    $('starterPI').textContent = `Performance index ${pi}`;
    $('stats').innerHTML = statBars(car.physics, car.body.wheelRadius);
    this._sw();
  }
}

// ------------------------------------------------------------ shops
class ShopUI {
  constructor(app) {
    this.app = app;
    this.el = $('shop');
    $('shopLeave').onclick = () => { app.audio.uiClick(); app.leaveShop(); };
  }

  get career() { return this.app.career; }
  show(v) { this.el.classList.toggle('hidden', !v); }

  open(loc) {
    this.loc = loc;
    this.type = loc.type;
    $('shopKind').textContent = LOCATION_STYLE[loc.type].label;
    $('shopName').textContent = loc.name;
    if (loc.type === 'garage') { this.tabs = null; this.sel = this.career.current.uid; }
    if (loc.type === 'dealer') { this.tabs = loc.dealer.tiers.map((t) => ['T' + t, 'Tier ' + t]); this.tab = this.tabs[0][0]; this.sel = cheapest(loc.dealer.tiers[0]).id; }
    if (loc.type === 'tuning') { this.tabs = [['perf', 'Performance'], ['visual', 'Visual'], ['repair', 'Repair']]; this.tab = this.career.current.health < 0.999 ? 'repair' : 'perf'; }
    this.show(true);
    this.render(true);
  }

  _tabs() {
    const el = $('shopTabs');
    el.classList.toggle('hidden', !this.tabs);
    if (!this.tabs) return;
    el.innerHTML = this.tabs.map(([id, l]) => `<button class="tab ${id === this.tab ? 'active' : ''}" data-id="${id}">${l}</button>`).join('');
    el.querySelectorAll('button').forEach((b) => (b.onclick = () => {
      this.tab = b.dataset.id;
      if (this.type === 'dealer') this.sel = cheapest(this.tab.slice(1)).id;
      this.app.audio.uiClick();
      this.render(true);
    }));
  }

  render(preview = false) {
    $('shopMoney').textContent = money(this.career.money);
    this._tabs();
    const body = $('shopBody'), foot = $('shopFoot');
    body.onclick = null;
    if (this.type === 'garage') this._garage(body, foot, preview);
    else if (this.type === 'dealer') this._dealer(body, foot, preview);
    else this._tuning(body, foot, preview);
  }

  _carTitle(name, sub) { $('shopCarName').textContent = name; $('shopCarSub').innerHTML = sub; }

  _bind(root, sel, fn) { root.querySelectorAll(sel).forEach((el) => (el.onclick = () => fn(el))); }

  // -------------------------------------------------------------- garage
  _garage(body, foot, preview) {
    const c = this.career;
    const owned = c.data.cars.find((o) => o.uid === this.sel) || c.current;
    if (preview) this.app.showroom.setOwned(owned);
    const spec = Career.specFor(owned);
    const tier = Career.tier(owned);
    this._carTitle(spec.name, `${badge(tier)} PI ${Career.pi(owned)} · ${spec.class}`);
    body.innerHTML = `<div class="label">Your cars (${c.data.cars.length})</div>` + c.data.cars.map((o) => {
      const s = getCar(o.id), t = Career.tier(o);
      return `<button class="card ${o.uid === owned.uid ? 'active' : ''}" data-uid="${o.uid}">${badge(t)}<div><b>${esc(s.name)}${o.uid === c.data.current ? '<span class="tag on">Driving</span>' : ''}</b><small>PI ${Career.pi(o)} · condition ${Math.round(o.health * 100)}%</small></div><div class="right"><span style="color:${o.color}">●</span></div></button>`;
    }).join('') + `<div class="label">Stats</div><div class="stats">${statBars(spec.physics, spec.body.wheelRadius)}</div>`;
    this._bind(body, '.card', (el) => { this.sel = el.dataset.uid; this.app.audio.uiMove(); this.render(true); });
    const driving = owned.uid === c.data.current;
    const canSell = c.data.cars.length > 1 && !driving;
    foot.innerHTML = `<button class="primary wide-btn" id="gDrive" ${driving ? 'disabled' : ''}>${driving ? 'Currently driving' : 'Drive this car'}</button>
      <button class="ghost wide-btn" id="gSell" style="margin-top:8px" ${canSell ? '' : 'disabled'}>${canSell ? 'Sell for ' + money(c.sellValue(owned)) : driving ? 'Switch cars to sell this one' : 'Your only car'}</button>`;
    $('gDrive').onclick = () => { c.setCurrent(owned.uid); this.app.audio.uiClick(); this.app.ui.hud.toast(spec.name.toUpperCase() + ' SELECTED', 'gold'); this.render(); };
    $('gSell').onclick = () => {
      if (!canSell || !confirm(`Sell your ${spec.name} for ${money(c.sellValue(owned))}?`)) return;
      c.sellCar(owned.uid);
      this.sel = c.data.current;
      this.app.audio.uiClick();
      this.render(true);
    };
  }

  // -------------------------------------------------------------- dealer
  _dealer(body, foot, preview) {
    const c = this.career;
    const tier = this.tab.slice(1);
    const list = [...carsInTier(tier)].sort((a, b) => a.price - b.price);
    const spec = getCar(this.sel);
    if (preview) this.app.showroom.setCar(spec, { color: spec.defaultColor, rim: 'Silver', caliper: '#d01818', underglow: null });
    const pi = performanceIndex(spec.physics, spec.body.wheelRadius);
    this._carTitle(spec.name, `${badge(spec.tier)} PI ${pi} · ${spec.class}`);
    body.innerHTML = list.map((s) => {
      const p = performanceIndex(s.physics, s.body.wheelRadius);
      const own = c.data.cars.filter((o) => o.id === s.id).length;
      return `<button class="card ${s.id === spec.id ? 'active' : ''}" data-id="${s.id}">${badge(s.tier)}<div><b>${esc(s.name)}${own ? `<span class="tag green">Owned${own > 1 ? ' ×' + own : ''}</span>` : ''}</b><small>${esc(s.class)} · PI ${p}</small></div><div class="right" style="color:${c.money >= s.price ? '#6dff8a' : '#ff6a5a'}">${money(s.price)}</div></button>`;
    }).join('') + `<div class="label">Stats</div><div class="stats">${statBars(spec.physics, spec.body.wheelRadius)}</div>`;
    this._bind(body, '.card', (el) => { this.sel = el.dataset.id; this.app.audio.uiMove(); this.render(true); });
    const can = c.money >= spec.price;
    foot.innerHTML = `<button class="primary wide-btn" id="dBuy" ${can ? '' : 'disabled'}>${can ? 'Buy for ' + money(spec.price) : 'Need ' + money(spec.price - c.money) + ' more'}</button>`;
    $('dBuy').onclick = () => {
      if (!confirm(`Buy the ${spec.name} for ${money(spec.price)}? It becomes your current car.`)) return;
      if (c.buyCar(spec.id)) {
        this.app.audio.uiClick();
        this.app.ui.hud.toast('NEW CAR: ' + spec.name.toUpperCase(), 'gold');
        this.render(false);
      }
    };
  }

  // -------------------------------------------------------------- tuning
  _tuning(body, foot, preview) {
    const c = this.career, owned = c.current;
    if (preview) this.app.showroom.setOwned(owned);
    const spec = Career.specFor(owned), pi = Career.pi(owned), tier = Career.tier(owned);
    this._carTitle(spec.name, `${badge(tier)} PI ${pi} · condition ${Math.round(owned.health * 100)}%`);
    foot.innerHTML = '';
    if (this.tab === 'perf') {
      body.innerHTML = `<div class="pi-box"><span>Performance</span><span>${badge(tier)}<b>${pi}</b></span></div>
        <div class="stats">${statBars(spec.physics, spec.body.wheelRadius)}</div>`
        + PART_IDS.map((id) => {
          const part = PARTS[id], cur = owned.parts[id] || 0;
          return `<div class="part"><div class="ptitle"><span>${part.label}</span><span style="color:var(--accent2)">${PART_LEVELS[cur]}</span></div><div class="pinfo">${part.info}</div><div class="levels">`
            + PART_LEVELS.map((name, l) => {
              const has = c.partOwned(owned, id, l), cost = c.partCost(owned, id, l);
              // preview the PI this level would give
              const test = { ...owned, parts: { ...owned.parts, [id]: l } };
              const npi = Career.pi(test), nt = tierOfPI(npi);
              const sub = l === cur ? 'Installed' : has ? 'Owned' : money(cost);
              const dis = !has && c.money < cost;
              return `<button class="lvl ${l === cur ? 'on' : ''}" data-part="${id}" data-l="${l}" ${dis ? 'disabled' : ''} title="PI ${npi} (Tier ${nt})">${name}<small>${sub}</small><small style="color:${nt !== tier ? TIER_COLORS[nt] : 'inherit'}">PI ${npi}${nt !== tier ? ' · ' + nt : ''}</small></button>`;
            }).join('') + '</div></div>';
        }).join('');
      this._bind(body, '.lvl', (el) => {
        const id = el.dataset.part, l = +el.dataset.l;
        if (owned.parts[id] === l) return;
        const before = Career.tier(owned);
        if (!c.partOwned(owned, id, l) && !confirm(`Buy ${PART_LEVELS[l]} ${PARTS[id].label} for ${money(c.partCost(owned, id, l))}?`)) return;
        if (c.buyPart(owned, id, l)) {
          this.app.audio.uiClick();
          const after = Career.tier(owned);
          if (after !== before) this.app.ui.hud.toast(`NOW TIER ${after}`, 'gold');
          this.render(false);
        }
      });
    } else if (this.tab === 'visual') {
      const sec = (kind, label, list, cur, chip) => {
        const cost = c.cosmeticCost(owned, kind);
        return `<div class="label">${label}<span class="cost">${money(cost)} each</span></div><div class="${chip ? 'chips' : 'swatches'}">`
          + list.map((v) => chip
            ? `<button class="chip ${cur === v ? 'active' : ''}" data-kind="${kind}" data-v="${v}">${v}</button>`
            : `<div class="swatch ${v ? '' : 'none'} ${cur === v ? 'active' : ''}" data-kind="${kind}" data-v="${v ?? ''}" style="${v ? `background:radial-gradient(circle at 35% 30%, #ffffff55, ${v} 45%, #000 120%)` : ''}"></div>`).join('') + '</div>';
      };
      body.innerHTML = sec('paint', 'Paint', PAINTS, owned.color) + sec('rim', 'Rims', Object.keys(RIMS), owned.rim, true)
        + sec('caliper', 'Brake calipers', CALIPERS, owned.caliper) + sec('underglow', 'Underglow', UNDERGLOWS, owned.underglow);
      this._bind(body, '[data-kind]', (el) => {
        const kind = el.dataset.kind, v = el.dataset.v || null;
        const field = kind === 'paint' ? 'color' : kind;
        if (owned[field] === v) return;
        if (c.money < c.cosmeticCost(owned, kind)) { this.app.ui.hud.toast('NOT ENOUGH MONEY', 'red'); return; }
        if (c.buyCosmetic(owned, kind, v)) {
          this.app.audio.uiClick();
          const m = this.app.showroom;
          if (kind === 'paint') m.setPaint(v);
          else if (kind === 'rim') m.model.setRims(RIMS[v]);
          else if (kind === 'caliper') m.model.setCaliper(v);
          else m.setOwned(owned);
          this.render(false);
        }
      });
    } else {
      const cost = c.repairCost(owned), hp = Math.round(owned.health * 100);
      body.innerHTML = `<div class="repair-box"><div class="label">Condition</div><div class="big" style="color:${healthColor(owned.health)}">${hp}%</div>
        <div class="w-health" style="height:10px"><div style="width:${hp}%;background:${healthColor(owned.health)}"></div></div>
        <p class="blurb">Damage lowers engine power and brings the car closer to being wrecked. A wreck costs the <b>full repair bill (${money(c.fullRepairCost(owned))})</b>.</p></div>`;
      foot.innerHTML = `<button class="primary wide-btn" id="tRepair" ${cost <= 0 || c.money < cost ? 'disabled' : ''}>${cost <= 0 ? 'No repairs needed' : c.money < cost ? 'Repair: need ' + money(cost) : 'Repair for ' + money(cost)}</button>`;
      $('tRepair').onclick = () => {
        if (c.repair(owned)) { this.app.audio.uiClick(); this.app.ui.hud.toast('CAR REPAIRED', 'gold'); this.render(true); }
      };
    }
  }
}

// ------------------------------------------------------------ settings
const SET_TABS = [['display', 'Display'], ['graphics', 'Graphics'], ['audio', 'Audio'], ['controls', 'Controls']];
const KEYS_HELP = [
  ['W / ↑', 'Throttle'], ['S / ↓', 'Brake / Reverse'], ['A D / ← →', 'Steer'], ['Space', 'Handbrake'],
  ['Shift', 'Nitro'], ['C', 'Camera'], ['Enter', 'Enter location'], ['Tab', 'City map'],
  ['B', 'Look back'], ['R', 'Reset car'], ['Esc', 'Pause'], ['M', 'Mute'], ['Alt+Enter', 'Fullscreen'],
];

class SettingsUI {
  constructor(app) {
    this.app = app;
    this.el = $('settings');
    this.tab = 'display';
    this.pendingRestart = false;
    const tabs = $('setTabs');
    for (const [id, label] of SET_TABS) {
      const b = document.createElement('button');
      b.className = 'tab'; b.textContent = label; b.dataset.tab = id;
      b.onclick = () => { this.tab = id; app.audio.uiMove(); this.render(); };
      tabs.appendChild(b);
    }
    $('settingsClose').onclick = () => { app.audio.uiClick(); this.close(); };
    $('settingsDefaults').onclick = () => {
      const keepVol = app.settings.volume, keepCam = app.settings.cameraMode;
      Object.assign(app.settings, defaultSettings(), { volume: keepVol, cameraMode: keepCam });
      app.applySettings();
      this.render();
    };
    $('eraseBtn').onclick = () => {
      if (!confirm('Delete your career save? Your money, cars and progress are lost for good.')) return;
      app.eraseCareer();
      this.close();
    };
  }

  open() {
    this.el.classList.remove('hidden');
    $('eraseWrap').classList.toggle('hidden', !this.app.career || this.app.state !== 'title');
    // the pause card steps aside while settings are open
    this.hidPause = !$('pause').classList.contains('hidden');
    if (this.hidPause) $('pause').classList.add('hidden');
    this.render();
  }

  close() {
    this.el.classList.add('hidden');
    if (this.hidPause) { this.hidPause = false; $('pause').classList.remove('hidden'); }
  }
  get isOpen() { return !this.el.classList.contains('hidden'); }
  refresh() { this.render(); }

  _visible(o) {
    if (o.desktopOnly && !IS_ELECTRON) return false;
    return true;
  }

  render() {
    const app = this.app, s = app.settings;
    for (const b of $('setTabs').children) b.classList.toggle('active', b.dataset.tab === this.tab);
    const body = $('setBody');
    body.innerHTML = '';
    for (const o of OPTIONS) {
      if (o.tab !== this.tab || !this._visible(o)) continue;
      const row = document.createElement('div');
      row.className = 'set-row' + (o.id === 'preset' ? ' preset' : '');
      const name = document.createElement('span');
      name.innerHTML = esc(o.label) + (o.restart && IS_ELECTRON ? '<i class="tagr">restart</i>' : '') + (o.help ? `<small>${esc(o.help)}</small>` : '');
      row.appendChild(name);
      if (o.range) {
        const r = document.createElement('input');
        r.type = 'range'; r.min = o.range[0]; r.max = o.range[1]; r.step = o.range[2]; r.value = s[o.id];
        r.oninput = () => this.set(o, Number(r.value), false);
        row.appendChild(r);
      } else {
        let values = o.values;
        if (o.id === 'cameraMode') values = CAMERA_MODES.map((label, value) => ({ value, label }));
        if (o.id === 'preset') values = values.filter((v) => v.value !== 'mobile');
        if (o.id === 'preset' && IS_ANDROID) values = [{ value: 'mobile', label: 'Mobile' }, ...values];
        const chips = document.createElement('div');
        chips.className = 'chips';
        for (const v of values) {
          const b = document.createElement('button');
          b.className = 'chip' + (s[o.id] === v.value ? ' active' : '');
          b.textContent = v.label;
          b.onclick = () => { app.audio.uiMove(); this.set(o, v.value); };
          chips.appendChild(b);
        }
        row.appendChild(chips);
      }
      body.appendChild(row);
    }
    if (this.tab === 'controls') {
      const k = document.createElement('div');
      k.className = 'controls';
      k.innerHTML = KEYS_HELP.map(([key, what]) => `<div><b>${key}</b> ${what}</div>`).join('')
        + '<div class="pad">Gamepad supported (RT/LT, stick, A handbrake, B/X nitro)</div>'
        + (IS_TOUCH ? '<div class="pad">Touch: steer with the left pad, pedals and nitro on the right.</div>' : '');
      body.appendChild(k);
    }
    if (this.tab === 'graphics') {
      const info = document.createElement('div');
      info.className = 'set-info';
      info.textContent = `Renderer: ${app.engine.backendName || 'WebGL2'} · 3D view ${viewport.renderW}×${viewport.renderH}`;
      body.appendChild(info);
    }
    $('setNote').textContent = this.pendingRestart ? 'Some changes apply after restarting the game.' : '';
  }

  set(o, value, rerender = true) {
    const app = this.app, s = app.settings;
    if (s[o.id] === value) return;
    if (o.id === 'preset') applyPreset(s, value);
    else {
      s[o.id] = value;
      if (PRESETS.high[o.id] !== undefined) s.preset = matchPreset(s);
    }
    if (o.restart || (o.id === 'preset' && IS_ELECTRON)) this.pendingRestart = true;
    if (o.id === 'volume') { app.audio.volume = value; app.audio.setMuted(app.audio.muted); app.save(); }
    else if (o.id === 'cameraMode') { app.save(); app.setCameraMode(value); }
    else app.applySettings(o.id);
    if (rerender) this.render();
  }
}

export class UI {
  constructor(app) {
    this.app = app;
    this.hud = new HUD();
    this.world = new WorldUI();
    this.bigmap = new BigMap(app);
    this.eventCard = new EventCard(app);
    this.title = new TitleUI(app);
    this.starter = new StarterUI(app);
    this.shop = new ShopUI(app);
    this.settings = new SettingsUI(app);
    $('resumeBtn').onclick = () => app.resume();
    $('restartBtn').onclick = () => app.restartRace();
    $('abandonBtn').onclick = () => app.abandonRace();
    $('pauseSettingsBtn').onclick = () => this.settings.open();
    $('quitBtn').onclick = () => app.quitToTitle();
    $('againBtn').onclick = () => app.retryEvent();
    $('menuBtn').onclick = () => app.resultsContinue();
  }

  loading(p, text) {
    $('loadfill').style.width = Math.round(p * 100) + '%';
    if (text) $('loadtext').textContent = text;
  }

  showLoading(v) { $('loading').classList.toggle('hidden', !v); }

  showPause(v, inRace = false) {
    $('pause').classList.toggle('hidden', !v);
    $('restartBtn').classList.toggle('hidden', !inRace);
    $('abandonBtn').classList.toggle('hidden', !inRace);
    $('quitBtn').classList.toggle('hidden', inRace);
  }

  // info: { position, prize, firstWin, wrecked, wreck: {cost, paid}, busted, fine: {cost, paid}, bonus, police, drift }
  showResults(list, info) {
    const me = info.position;
    $('resultTitle').textContent = info.wrecked ? 'Wrecked' : info.busted ? 'Busted' : me === 1 ? 'Victory!' : ordinal(me) + ' place';
    $('resultTable').innerHTML = '<tr><th>Pos</th><th>Driver</th><th>Car</th><th>Time</th><th>Best lap</th></tr>'
      + list.map((r, i) => `<tr class="${r.player ? 'me' : ''}"><td>${r.dnf ? '–' : i + 1}</td><td><span style="display:inline-block;width:10px;height:10px;border-radius:50%;background:${r.color};margin-right:8px"></span>${esc(r.name)}</td><td>${esc(r.car)}</td><td class="t">${r.dnf ? 'DNF' : fmt(r.time) + (r.est ? '*' : '')}</td><td class="t">${fmt(r.best)}</td></tr>`).join('');
    const extra = [];
    if (info.drift > 0) extra.push(`Drift points: ${info.drift.toLocaleString()}`);
    extra.push(`Car condition: ${Math.round(info.health * 100)}%`);
    if (info.police?.disabled) extra.push(`Police units disabled: ${info.police.disabled}`);
    $('resultExtra').textContent = extra.join(' · ');
    const bal = `Balance ${money(this.app.career.money)}`;
    $('resultPrize').innerHTML = info.wrecked
      ? `<span style="color:#ff4a3d">−${money(info.wreck.paid)}</span><small>Full repair bill for the wreck${info.wreck.paid < info.wreck.cost ? ' (all the money you had)' : ''}. Your car was towed to the nearest garage.</small>`
      : info.busted
        ? `<span style="color:#ff4a3d">−${money(info.fine.paid)}</span><small>The police caught you: no prize money, a fine${info.fine.paid < info.fine.cost ? ' (all the money you had)' : ''}, and your car was impounded at the nearest garage · ${bal}</small>`
        : info.bonus
          ? `+${money(info.prize + info.bonus)}<small>You lost the police! Prize ${money(info.prize)} + escape bonus ${money(info.bonus)}${info.firstWin ? ' · includes the first-win bonus' : ''} · ${bal}</small>`
          : `+${money(info.prize)}<small>${info.firstWin ? 'Includes the first-win bonus · ' : ''}${bal}</small>`;
    $('results').classList.remove('hidden');
  }

  hideResults() { $('results').classList.add('hidden'); }
}
