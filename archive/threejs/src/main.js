import { Engine } from './core/Engine.js';
import { Input } from './core/Input.js';
import { AudioSystem } from './core/AudioSystem.js';
import { UI } from './ui/UI.js';
import { Showroom } from './game/Showroom.js';
import { Race } from './game/Race.js';
import { FreeRoam } from './game/FreeRoam.js';
import { Career } from './game/Career.js';
import { CARS } from './vehicles/specs.js';
import { Catalog } from './game/catalog/Catalog.js';
import { CatalogUI } from './ui/CatalogUI.js';
import { loadSettings, saveSettings, parseResolution, legacyQuality } from './core/settings.js';
import { viewport } from './core/viewport.js';
import { IS_ELECTRON, IS_TOUCH } from './core/platform.js';
import { TouchControls } from './ui/TouchControls.js';

const $q = (id) => document.getElementById(id);

const nextFrame = () => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));

class App {
  constructor(engine) {
    this.settings = loadSettings();
    viewport.setRender(parseResolution(this.settings.resolution), this.settings.renderScale / 100);
    this.engine = engine;
    this.engine.applySettings(this.settings, legacyQuality(this.settings));
    // the live reflection probe follows the player's car in the city
    this.engine.probeSource = () => {
      const s = this.state;
      // studio scenes keep their studio environment; the city is captured live
      if (['race', 'paused', 'results'].includes(s)) return this.race?.player?.model?.root || null;
      if (['world', 'worldPaused', 'map', 'eventCard'].includes(s)) return this.freeRoam?.player?.model?.root || null;
      // loading: the scene being precompiled (Engine.compile warms the probe up too)
      if (s === 'loading') {
        const sc = this.engine.scene;
        if (this.race && sc === this.race.scene) return this.race.player?.model?.root || null;
        if (this.freeRoam && sc === this.freeRoam.scene) return this.freeRoam.player?.model?.root || null;
      }
      return null;
    };
    this.input = new Input();
    if (IS_TOUCH) this.touch = new TouchControls(this.input);
    this.audio = new AudioSystem();
    this.audio.volume = this.settings.volume;
    this.career = Career.load();
    this.showroom = new Showroom(this.engine);
    this.ui = new UI(this);
    this.freeRoam = null;
    this.race = null;
    this.toTitle();
    const unlock = () => this.audio.init();
    window.addEventListener('pointerdown', unlock);
    window.addEventListener('keydown', unlock);
    window.addEventListener('beforeunload', () => { if (this.state === 'world' || this.state === 'map') this.freeRoam?.persist(); });
    this.last = performance.now();
    this.lastFrame = 0;
    if (IS_ELECTRON) {
      $q('quitGameBtn').classList.remove('hidden');
      $q('quitGameBtn').onclick = () => { this.freeRoam?.persist?.(); window.native.quit(); };
      window.native.setDisplay?.({ resolution: this.settings.resolution, displayMode: this.settings.displayMode });
      // Alt+Enter toggles fullscreen
      window.addEventListener('keydown', (e) => {
        if (e.code === 'Enter' && e.altKey) {
          e.preventDefault();
          this.settings.displayMode = this.settings.displayMode === 'fullscreen' ? 'windowed' : 'fullscreen';
          this.applySettings('displayMode');
          if (this.ui.settings.isOpen) this.ui.settings.render();
        }
      });
    }
    this.ui.loading(1, 'Ready');
    setTimeout(() => this.ui.showLoading(false), 250);
    requestAnimationFrame((t) => this.loop(t));
  }

  save() {
    saveSettings(this.settings);
  }

  // apply the settings after a change (changed: the option id, for cheap paths)
  applySettings(changed) {
    const s = this.settings;
    if (changed === 'resolution' || changed === 'displayMode') {
      viewport.setRender(parseResolution(s.resolution), s.renderScale / 100);
      if (IS_ELECTRON) window.native.setDisplay?.({ resolution: s.resolution, displayMode: s.displayMode });
      this.save();
      return;
    }
    if (changed === 'frameRate' || changed === 'vsync') { this.save(); return; }
    this.engine.applySettings(s, legacyQuality(s));
    const atm = this.freeRoam?.world.atmosphere;
    if (atm) { atm.setShadowMapSize(this.engine.quality.shadowSize); atm.setShadowDistance(s.shadowDistance); }
    this._restoreView();
    this.save();
  }
  applyQuality() { this.applySettings(); }

  setCameraMode(i) {
    if (this.freeRoam) this.freeRoam.rig.mode = i;
    if (this.race) this.race.rig.mode = i;
  }

  // point the renderer at whatever the current state shows
  _restoreView() {
    const s = this.state;
    if (s === 'catalog') this.engine.setView(this.catalog.scene, this.catalog.camera);
    else if (['race', 'paused', 'results'].includes(s) && this.race) this.engine.setView(this.race.scene, this.race.camera);
    else if (['world', 'worldPaused', 'map', 'eventCard'].includes(s) && this.freeRoam) this.engine.setView(this.freeRoam.scene, this.freeRoam.camera);
    else this._showroomView();
  }

  _showroomView() {
    this.showroom.active = true;
    this.engine.setView(this.showroom.scene, this.showroom.camera);
    this.engine.renderer.toneMappingExposure = 1.0;
    this.engine.setBloom(0.2, 1.4, 0.4);
    this.engine.speedPass.uniforms.strength.value = 0;
    this.engine.speedPass.uniforms.nitro.value = 0;
  }

  _hideAll() {
    this.ui.title.show(false);
    this.ui.starter.show(false);
    this.ui.shop.show(false);
    this.ui.hud.show(false);
    this.ui.bigmap.close();
    this.ui.eventCard.hide();
    this.ui.world.prompt(null);
    this.ui.world.wrecked(false);
    this.ui.settings.close();
    this.ui.showPause(false);
    this.ui.hideResults();
  }

  // ---------------------------------------------------------------- title / career start
  toTitle() {
    this._hideAll();
    this.state = 'title';
    const c = this.career?.current;
    if (c) this.showroom.setOwned(c);
    else { const spec = CARS[Math.floor(Math.random() * CARS.length)]; this.showroom.setCar(spec, { color: spec.defaultColor, rim: 'Silver', caliper: '#d01818' }); }
    this._showroomView();
    this.ui.title.show(true);
  }

  openStarter() {
    this._hideAll();
    this.state = 'starter';
    this._showroomView();
    this.ui.starter.show(true);
  }

  startCareer(carId, color) {
    if (this.freeRoam) this._disposeFreeRoam(false);
    Career.erase();
    this.career = Career.create(carId, color);
    this.continueCareer(true);
  }

  eraseCareer() {
    if (this.freeRoam) this._disposeFreeRoam(false);
    Career.erase();
    this.career = null;
    this.toTitle();
  }

  async continueCareer(fresh = false) {
    this.audio.init();
    this._hideAll();
    this.state = 'loading';
    this.ui.showLoading(true);
    this.ui.loading(0.15, 'Building the city…');
    await nextFrame();
    if (!this.freeRoam) {
      this.freeRoam = new FreeRoam(this);
      this.ui.loading(0.7, 'Lighting the streets…');
      await nextFrame();
      this.freeRoam.world.setHour(this.career.data.hour, true); // the lights the first frame will use
      await this.engine.compile(this.freeRoam.scene, this.freeRoam.camera);
    } else this.freeRoam.respawnAt(null, this.career.current);
    this.ui.loading(1, 'Go!');
    await nextFrame();
    this.ui.showLoading(false);
    this.toWorld();
    if (fresh) {
      this.ui.hud.message('WELCOME TO THE CITY', 3);
      setTimeout(() => this.ui.hud.toast('DRIVE TO A RACE MARKER · PRESS ENTER', 'white'), 1800);
    }
  }

  toWorld() {
    this._hideAll();
    this.state = 'world';
    this.showroom.active = false;
    const fr = this.freeRoam;
    fr.world.setHour(this.career.data.hour, true);
    this.engine.setView(fr.scene, fr.camera);
    this.ui.world.reset();
    this.ui.hud.setRoam(true);
    this.ui.hud.show(true);
    this.last = performance.now();
  }

  _disposeFreeRoam(persist = true) {
    const fr = this.freeRoam;
    if (!fr) return;
    if (persist) fr.persist();
    fr._removePlayer();
    disposeScene(fr.scene);
    fr.world.dispose();
    this.freeRoam = null;
  }

  quitToTitle() {
    if (this.freeRoam) { this.freeRoam.persist(); this.freeRoam.pauseAudio(); }
    this.toTitle();
  }

  // ---------------------------------------------------------------- catalog
  async openCatalog() {
    this.audio.init();
    this._hideAll();
    this.showroom.active = false;
    if (!this.catalog) {
      this.ui.showLoading(true);
      this.ui.loading(0.5, 'Opening the model catalog…');
      await nextFrame();
      this.catalog = new Catalog(this);
      this.catalogUI = new CatalogUI(this);
    }
    this.state = 'catalog';
    this.catalogUI.show(true);
    this.catalogUI.measure();
    this.catalog.open();
    this.catalogUI.render();
    this.ui.showLoading(false);
    this.last = performance.now();
  }

  closeCatalog() {
    if (this.state !== 'catalog') return;
    this.catalog.close();
    this.catalogUI.show(false);
    this.toTitle();
  }

  // ---------------------------------------------------------------- world locations
  enterLocation(loc) {
    this.audio.uiClick();
    this.currentLoc = loc;
    if (loc.type === 'event') {
      this.state = 'eventCard';
      this.ui.world.prompt(null);
      this.ui.eventCard.show(loc.event);
      return;
    }
    this.openShop(loc);
  }

  closeEventCard() {
    this.ui.eventCard.hide();
    this.state = 'world';
  }

  openShop(loc) {
    const fr = this.freeRoam;
    fr.persist();
    fr.pauseAudio();
    this._hideAll();
    this.currentLoc = loc;
    this.state = 'shop';
    this._showroomView();
    this.ui.shop.open(loc);
  }

  leaveShop() {
    this.ui.shop.show(false);
    this.showroom.active = false;
    this.freeRoam.respawnAt(this.currentLoc, this.career.current);
    this.toWorld();
  }

  toggleMap() {
    if (this.state === 'map') { this.ui.bigmap.close(); this.state = 'world'; }
    else if (this.state === 'world') { this.ui.bigmap.open(); this.state = 'map'; this.ui.world.prompt(null); }
  }

  // ---------------------------------------------------------------- races
  async startEvent(event) {
    if (this.state === 'loading') return;
    this.audio.init();
    const fr = this.freeRoam;
    if (this.state === 'eventCard') fr.persist();
    fr.pauseAudio();
    this._hideAll();
    this.currentEvent = event;
    this.state = 'loading';
    this.ui.showLoading(true);
    this.ui.loading(0.2, 'Closing the streets for ' + event.name + '…');
    await nextFrame();
    if (this.race) { this.race.dispose(); this.race = null; }
    this.ui.loading(0.5, 'Gathering the grid…');
    await nextFrame();
    const loc = this.freeRoam.world.locations.find((l) => l.type === 'event' && l.event.id === event.id);
    this.currentLoc = loc;
    this.race = new Race(this, { event, loc, owned: this.career.current, hour: this.career.data.hour, cameraMode: this.settings.cameraMode });
    this.ui.loading(0.8, 'Warming up tyres…');
    await nextFrame();
    this.engine.setView(this.race.scene, this.race.camera);
    await this.engine.compile(this.race.scene, this.race.camera);
    this.ui.loading(1, 'Go!');
    await nextFrame();
    this.ui.showLoading(false);
    this.ui.hud.setRoam(false);
    this.ui.hud.show(true);
    this.state = 'race';
    this.last = performance.now();
  }

  pause() {
    if (this.state === 'race') {
      this.state = 'paused';
      this.ui.showPause(true, true);
      this.race.pauseAudio(true);
    } else if (this.state === 'world') {
      this.state = 'worldPaused';
      this.ui.showPause(true, false);
      this.freeRoam.pauseAudio();
      this.freeRoam.persist();
    }
  }

  resume() {
    if (this.state === 'paused') this.state = 'race';
    else if (this.state === 'worldPaused') this.state = 'world';
    else return;
    this.ui.settings.close();
    this.ui.showPause(false);
    this.last = performance.now();
  }

  restartRace() { this.retryEvent(); }

  retryEvent() {
    if (this.state === 'paused' || this.state === 'race') { this._writeBackRace(); this.career.data.stats.races++; }
    this.ui.showPause(false);
    this.ui.hideResults();
    // a wrecked car is towed (and repaired) before a retry
    this.startEvent(this.currentEvent);
  }

  // keep the car's damage from the race
  _writeBackRace() {
    const r = this.race;
    if (!r || r.writtenBack) return;
    r.writtenBack = true;
    const owned = r.owned, p = r.player;
    if (!p.wrecked) { owned.health = +p.health.toFixed(3); owned.dents = p.damage.serialize(); }
    this.career.save();
  }

  abandonRace() {
    this._writeBackRace();
    this.career.data.stats.races++;
    const r = this.race, fr = this.freeRoam;
    let loc = null;
    // a wrecked car is towed to the nearest garage; otherwise drive on from where you stopped
    if (r?.player.wrecked) { this.career.wreckCar(r.owned); loc = fr.world.nearestOf('garage', r.player.pos.x, r.player.pos.z); }
    this.career.save();
    this.ui.showPause(false);
    this._endRace(loc);
  }

  // called by Race when the race is over (finished or wrecked)
  // police: { outcome: 'escaped' | 'busted' | 'none', disabled } for night races
  showResults(list, police = null) {
    const r = this.race, c = this.career, ev = this.currentEvent;
    this.ui.hud.show(false);
    this.state = 'results';
    const position = r.playerPosition(list);
    const wrecked = r.player.wrecked;
    const busted = police?.outcome === 'busted';
    const firstWin = position === 1 && !busted && c.isFirstWin(ev);
    let prize = 0, wreck = null, fine = null, bonus = 0;
    this._writeBackRace();
    if (wrecked) { wreck = c.wreckCar(r.owned); c.data.stats.races++; c.save(); }
    else if (busted) fine = c.bustFine(ev);
    else {
      prize = c.awardRace(ev, position);
      if (police?.outcome === 'escaped') bonus = c.escapeBonus(ev, police.disabled);
    }
    this.raceOutcome = { wrecked, busted };
    this.ui.showResults(list, { position, prize, firstWin, wrecked, wreck, busted, fine, bonus, police, drift: r.drift.total, health: wrecked ? 0 : r.player.health });
  }

  resultsContinue() {
    this.ui.hideResults();
    const fr = this.freeRoam, p = fr.player.pos;
    // wrecks are towed and busted cars impounded at the nearest garage; otherwise drive on
    const loc = this.raceOutcome?.wrecked || this.raceOutcome?.busted ? fr.world.nearestOf('garage', p.x, p.z) : null;
    this._endRace(loc);
  }

  _endRace(loc) {
    if (this.race) { this.race.dispose(); this.race = null; }
    this.raceOutcome = null;
    if (loc) this.freeRoam.respawnAt(loc, this.career.current);
    else this.freeRoam.resumeAfterRace();
    this.toWorld();
  }

  // ---------------------------------------------------------------- loop
  loop(t) {
    requestAnimationFrame((tt) => this.loop(tt));
    // Frame Rate Limit: skip display frames that arrive before the next slot
    const cap = this.settings.frameRate;
    if (cap > 0) {
      const slot = 1000 / cap;
      if (t - this.lastFrame < slot - 1.5) return;
      this.lastFrame = Math.max(this.lastFrame + slot, t - slot);
    }
    const dt = Math.min(0.05, (t - this.last) / 1000);
    this.last = t;
    const input = this.input;
    input.update(dt);
    if (input.wasPressed('mute')) this.audio.setMuted(!this.audio.muted);
    const esc = input.wasPressed('pause');
    const settingsOpen = this.ui.settings.isOpen;
    switch (this.state) {
      case 'race':
        if (esc) this.pause();
        else this.race.update(dt);
        break;
      case 'results':
        this.race.update(dt);
        break;
      case 'paused':
      case 'worldPaused':
        if (esc) { if (settingsOpen) this.ui.settings.close(); else this.resume(); }
        break;
      case 'world':
        if (esc) this.pause();
        else if (input.wasPressed('map')) this.toggleMap();
        else this.freeRoam.update(dt);
        break;
      case 'map':
        if (esc || input.wasPressed('map')) this.toggleMap();
        else {
          this.freeRoam.update(dt, { locked: true });
          const tick = Math.floor(t / 250);
          if (tick !== this._mapTick) { this._mapTick = tick; this.ui.bigmap.draw(); }
        }
        break;
      case 'eventCard':
        if (esc) this.closeEventCard();
        else if (input.wasPressed('enter')) { if (this.ui.eventCard.event) this.startEvent(this.ui.eventCard.event); }
        else this.freeRoam.update(dt, { locked: true });
        break;
      case 'shop':
        if (esc) this.leaveShop();
        else this.showroom.update(dt);
        break;
      case 'title':
        if (esc && settingsOpen) this.ui.settings.close();
        this.showroom.update(dt);
        break;
      case 'starter':
        if (esc) this.toTitle();
        this.showroom.update(dt);
        break;
      case 'catalog':
        if (esc) this.closeCatalog();
        else { this.catalog.update(dt); this.catalogUI.sync(); }
        break;
      default:
        break;
    }
    this.engine.render(dt);
    input.endFrame();
  }
}

function disposeScene(scene) {
  scene.traverse((o) => {
    if (o.geometry) o.geometry.dispose();
    if (o.material) [].concat(o.material).forEach((m) => {
      for (const val of Object.values(m)) if (val?.isTexture) val.dispose();
      if (m.uniforms) for (const u of Object.values(m.uniforms)) if (u.value?.isTexture) u.value.dispose();
      m.dispose();
    });
    if (o.isLight && o.shadow?.map) { o.shadow.map.dispose(); o.shadow.map = null; }
  });
}

// the renderer (WebGPU device or WebGL2 context) comes up first
(async () => {
  const settings = loadSettings();
  viewport.setRender(parseResolution(settings.resolution), settings.renderScale / 100);
  let engine;
  try {
    // ?backend=webgl forces the fallback for a session (testing); the setting stays as saved
    const qb = new URLSearchParams(location.search).get('backend');
    engine = await Engine.create(document.getElementById('app'), { backend: qb || settings.backend });
  } catch (e) {
    console.error('WebGPU start failed, using WebGL2', e);
    engine = await Engine.create(document.getElementById('app'), { backend: 'webgl' });
  }
  window.app = new App(engine);
})();
