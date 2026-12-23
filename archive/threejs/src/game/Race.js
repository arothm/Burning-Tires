// A race inside the open-world city. The circuit is a loop of real streets with
// the side roads closed off. Night races bring the police: they join during
// the race and, after the finish, the player has to escape them to get paid.
import * as THREE from 'three';
import { viewport } from '../core/viewport.js';
import { Career, DIFFICULTIES } from './Career.js';
import { Vehicle, resolveCarCollisions } from '../vehicles/Vehicle.js';
import { AIDriver } from '../vehicles/AIDriver.js';
import { PAINTS, AI_NAMES, RIMS, CALIPERS, UNDERGLOWS, carsInTier, performanceIndex } from '../vehicles/specs.js';
import { CameraRig } from './CameraRig.js';
import { Police, isNightHour } from './Police.js';

const STEP = 1 / 120;
const OFF_ROUTE = 24;

export class Race {
  // cfg: { event, loc (event location with its route), owned (career car), hour, cameraMode }
  constructor(app, cfg) {
    this.app = app;
    this.event = cfg.event;
    this.loc = cfg.loc;
    this.owned = cfg.owned;
    const diff = DIFFICULTIES[cfg.event.diff];
    this.diff = diff;
    const fr = app.freeRoam;
    this.fr = fr;
    this.world = fr.world;
    this.scene = fr.scene;
    this.effects = fr.effects;
    this.route = cfg.loc.route;
    this.track = this.route.track;
    this.settings = { laps: this.route.laps, opponents: diff.opponents, cameraMode: cfg.cameraMode || 0 };
    this.hour = cfg.hour;
    this.night = isNightHour(cfg.hour);
    // the city closes the circuit
    fr.traffic.setEnabled(false);
    this.world.setMarkersVisible(false);
    this.route.show(this.scene);
    const T = this.world.time;
    this.route.setNight(T.headlights > 0.3);
    this.effects.setTint(T.sky === 'night' ? 0x70757f : T.envKey === 'day' ? 0xffffff : 0xe0c8b8);
    this.camera = new THREE.PerspectiveCamera(62, viewport.aspect, 0.1, 6000);
    this.rig = new CameraRig(this.camera);
    this.rig.mode = this.settings.cameraMode;
    this.cars = [];
    this.drivers = new Map();
    this.globalEvents = [];
    this.place = (v, s, lat) => this._place(v, s, lat);
    this._spawnCars(T);
    this.minimap = [];
    for (let i = 0; i < this.track.N; i += 6) this.minimap.push([this.track.px[i], this.track.pz[i]]);
    this.police = this.night ? new Police(this) : null;
    this.restart();
  }

  get laps() { return this.settings.laps; }

  allCars() { return this.police ? this.cars.concat(this.police.vehicles) : this.cars; }

  _project(v) {
    v.routeInfo = this.track.project(v.pos.x, v.pos.z, v.routeHint ?? -1, v.routeInfo || {});
    v.routeHint = v.routeInfo.index;
  }

  _place(v, s, lateral = 0) {
    const p = this.route.placement(s, lateral);
    v.placeWorld(p.x, p.z, p.yaw, p.layer);
    v.routeHint = -1;
    this._project(v);
  }

  _spawnCars(T) {
    const owned = this.owned, fr = this.fr;
    // the player's car is rebuilt from the save so retries start clean
    fr.persist();
    fr.spawn(owned, this.route.placement(this.track.length - this.track.gridS(0), 0));
    const player = fr.player;
    this.player = player;
    this.startHealth = owned.health;
    const n = this.settings.opponents;
    const used = new Set([owned.color]);
    // easy fields use the slowest cars of the tier, hard ones the fastest (tuned)
    const byPI = carsInTier(this.event.tier).map((c) => ({ c, pi: performanceIndex(c.physics, c.body.wheelRadius) })).sort((x, y) => x.pi - y.pi).map((x) => x.c);
    const pool = this.event.diff === 'easy' ? byPI.slice(0, 2) : this.event.diff === 'hard' ? byPI.slice(-2) : byPI;
    const ais = [];
    for (let k = 0; k < n; k++) {
      const spec = pool[(k + Math.floor(Math.random() * pool.length)) % pool.length];
      let color = PAINTS[Math.floor(Math.random() * PAINTS.length)];
      for (let tries = 0; used.has(color) && tries < 20; tries++) color = PAINTS[Math.floor(Math.random() * PAINTS.length)];
      used.add(color);
      const rimNames = Object.keys(RIMS);
      const v = new Vehicle(spec, this.world, {
        name: AI_NAMES[k % AI_NAMES.length], color,
        rimColor: RIMS[rimNames[Math.floor(Math.random() * rimNames.length)]],
        caliperColor: CALIPERS[Math.floor(Math.random() * CALIPERS.length)],
        underglow: Math.random() < 0.3 ? UNDERGLOWS[1 + (k % 4)] : null,
        damageScale: 0.4,
      });
      // harder events field tuned cars
      const up = this.event.diff === 'hard' ? 1 : this.event.diff === 'medium' ? 0.5 : 0;
      if (up) v.P = { ...spec.physics, torque: spec.physics.torque * (1 + 0.06 * up), grip: spec.physics.grip + 0.03 * up };
      const skill = this.diff.skill * (0.97 + Math.random() * 0.06);
      this.drivers.set(v, new AIDriver(v, this.track, { skill, aggression: Math.random(), laneBias: (Math.random() - 0.5) * 1.5, place: this.place }));
      ais.push(v);
    }
    // grid order: the player starts from the back half of the field
    const pSlot = Math.max(0, Math.min(n, Math.ceil(n * 0.6) + Math.floor(Math.random() * 2)));
    const order = [...ais];
    order.splice(pSlot, 0, player);
    this.cars = order;
    const lights = T.headlights > 0.3;
    for (const v of ais) {
      this.scene.add(v.model.root);
      this.effects.register(v);
      v.lightsOn = lights;
    }
    this._createEngineSounds();
  }

  _createEngineSounds() {
    const audio = this.app.audio;
    if (!audio.ctx) return;
    for (const v of this.allCars()) if (!v.engineVoice) v.engineVoice = audio.createEngine(v.P);
  }

  restart() {
    const T = this.track;
    this.cars.forEach((v, k) => {
      this._place(v, T.length - T.gridS(k), T.gridLateral(k));
      v.frozen = true;
      v.lap = 0; v.halfway = false; v.prevS = v.routeInfo.s; v.finished = false; v.finishTime = 0;
      v.progress = v.routeInfo.s - T.length;
      v.nitro = 1; v.bestLap = Infinity; v.lapStart = 0; v.lapTimes = [];
      v.controls.throttle = v.controls.brake = 0; v.controls.steer = 0;
      v.autopilot = null;
      v.dnf = false;
    });
    this.rig.snap(this.player);
    this.effects.clear();
    this.state = 'intro';
    this.t = 0;
    this.raceTime = 0;
    this.lightsShown = 0;
    this.goDelay = 0.4 + Math.random() * 0.8;
    this.route.setStartLights(0);
    this.route.gantry?.setDisplay?.(`LAP 1/${this.laps}`);
    this.wrongWayTimer = 0;
    this.offRoute = 0;
    this.drift = { score: 0, total: 0, timer: 0, combo: 1 };
    this.finishTimer = 0;
    this.rig.orbit = 0;
    this.positions = [...this.cars];
    this.finalResults = null;
    this.roamHud = false;
    this.app.ui.hud.message('');
    this.app.ui.hud.pursuit(null);
  }

  _updateProgress(v) {
    const T = this.track, L = T.length, s = v.routeInfo.s;
    const prev = v.prevS;
    if (s > L * 0.4 && s < L * 0.6) v.halfway = true;
    if (prev > L * 0.75 && s < L * 0.25) {
      if (v.lap === 0 || v.halfway) {
        v.lap++;
        v.halfway = false;
        if (v.lap > 1) {
          const lt = this.raceTime - v.lapStart;
          v.lapTimes.push(lt);
          if (lt < v.bestLap) {
            v.bestLap = lt;
            if (v.isPlayer && v.lap > 2) this.app.ui.hud.toast('BEST LAP  ' + fmt(lt), 'gold');
          }
        }
        v.lapStart = this.raceTime;
        if (v.isPlayer) this.route.gantry?.setDisplay?.(v.lap > this.laps ? 'FINISH' : `LAP ${Math.max(1, v.lap)}/${this.laps}`);
        if (v.lap > this.laps && !v.finished) {
          v.finished = true;
          v.finishTime = this.raceTime;
          if (v.isPlayer) this._playerFinished();
        } else if (v.isPlayer && v.lap === this.laps && this.laps > 1) this.app.ui.hud.message('FINAL LAP', 2.2);
        else if (v.isPlayer && v.lap > 1) this.app.ui.hud.message('LAP ' + v.lap + ' / ' + this.laps, 1.6);
      }
    } else if (prev < L * 0.25 && s > L * 0.75 && v.lap > 0) {
      v.lap--; v.halfway = true;
    }
    v.prevS = s;
    v.progress = v.lap === 0 ? s - L : (v.lap - 1) * L + s;
  }

  _onWreck(v) {
    if (this.police && this.police.vehicles.includes(v)) {
      this.police.disabled++;
      this.app.ui.hud.toast('POLICE UNIT DISABLED', 'gold');
      return;
    }
    v.dnf = true;
    if (v.isPlayer && !['finished', 'busted', 'escaped'].includes(this.state)) {
      this.state = 'finished';
      this.finishTimer = 0;
      this.app.ui.hud.message('WRECKED', 4);
      this.app.ui.hud.pursuit(null);
      this.app.audio.silencePlayer();
      this.app.audio.crash(30);
    }
  }

  _playerFinished() {
    const pos = this.positions.filter((c) => c.finished).length;
    this.finalResults = this.results();
    if (this.police) {
      // the race is won, now get away
      this.state = 'escape';
      this.escapeTimer = 0;
      this.roamHud = true;
      this.route.openStreets();
      this.fr.traffic.setEnabled(true);
      this.police.startEscape();
      this.app.ui.hud.message(pos === 1 ? 'YOU WIN! NOW LOSE THE COPS' : ordinal(pos) + ' · LOSE THE COPS', 4);
      this.app.ui.hud.setRoam(true);
      return;
    }
    const p = this.player;
    this.state = 'finished';
    this.finishTimer = 0;
    p.autopilot = new AIDriver(p, this.track, { skill: 0.82, place: this.place });
    this.app.ui.hud.message(pos === 1 ? 'YOU WIN!' : 'FINISHED  ' + ordinal(pos), 4);
    this.app.audio.silencePlayer();
  }

  _busted() {
    this.state = 'busted';
    this.finishTimer = 0;
    if (!this.finalResults) {
      this.player.dnf = true;
      this.finalResults = this.results();
    }
    this.app.ui.hud.message('BUSTED', 4);
    this.app.audio.silencePlayer();
  }

  _escaped() {
    this.state = 'escaped';
    this.finishTimer = 0;
    this.app.ui.hud.message('ESCAPED!', 3.5);
    this.app.ui.hud.toast('THE POLICE LOST YOU', 'gold');
  }

  results() {
    if (this.finalResults) return this.finalResults;
    const L = this.track.length;
    const list = this.cars.map((v) => {
      let time = v.finishTime;
      let est = false;
      if (v.dnf && !v.finished) return { name: v.name, car: v.spec.name, color: v.model.paint.color.getStyle(), time: Infinity, dnf: true, best: v.bestLap, player: v.isPlayer };
      if (!v.finished) {
        const remaining = this.laps * L - v.progress;
        const avg = Math.max(20, v.progress / Math.max(1, this.raceTime));
        time = this.raceTime + remaining / avg;
        est = true;
      }
      return { name: v.name, car: v.spec.name, color: v.model.paint.color.getStyle(), time, est, best: v.bestLap, player: v.isPlayer };
    });
    list.sort((a, b) => a.time - b.time);
    return list;
  }

  // 1-based finishing position of the player, 0 if wrecked or busted
  playerPosition(list = this.results()) {
    const i = list.findIndex((r) => r.player);
    return list[i].dnf ? 0 : i + 1;
  }

  // police outcome for the results screen (null for day races)
  policeOutcome() {
    if (!this.police) return null;
    return { outcome: this.state === 'busted' ? 'busted' : this.state === 'escaped' ? 'escaped' : 'none', disabled: this.police.disabled };
  }

  update(dt) {
    const ui = this.app.ui, input = this.app.input, audio = this.app.audio;
    this.t += dt;
    const p = this.player;

    // ---- race flow
    if (this.state === 'intro') {
      if (this.t > 3.4 || input.wasPressed('camera')) { this.state = 'countdown'; this.t = 0; this.rig.snap(p); }
    } else if (this.state === 'countdown') {
      const n = Math.min(5, Math.floor(this.t / 0.8) + 1);
      if (n > this.lightsShown) { this.lightsShown = n; this.route.setStartLights(n); audio.beep(false); ui.hud.countdown(String(6 - n)); }
      if (this.t > 4 + this.goDelay) {
        this.route.setStartLights(5, true);
        audio.beep(true);
        ui.hud.countdown('GO!');
        this.state = 'racing';
        this.raceTime = 0;
        for (const v of this.cars) v.frozen = false;
        setTimeout(() => this.route.setStartLights(0), 2500);
      }
    } else {
      this.raceTime += dt;
    }
    if (this.state === 'escape') {
      this.escapeTimer += dt;
      // the other racers scatter
      if (this.escapeTimer > 3 && this.cars.length > 1) this._removeOpponents();
    }
    if (['finished', 'busted', 'escaped'].includes(this.state)) {
      this.finishTimer += dt;
      const wait = this.state === 'finished' ? 5 : 3;
      if (this.finishTimer > wait && !this.resultsShown) { this.resultsShown = true; this.app.showResults(this.results(), this.policeOutcome()); }
    }

    // ---- controls
    const racing = this.state === 'racing';
    const free = racing || this.state === 'escape';
    if (p.autopilot) p.autopilot.update(dt, this.cars, { racing: true });
    else if (free && !p.wrecked) {
      const s = input.state;
      Object.assign(p.controls, { throttle: s.throttle, brake: s.brake, steer: s.steer, handbrake: s.handbrake, nitro: s.nitro });
    } else if (this.state === 'intro' || this.state === 'countdown') {
      const s = input.state;
      Object.assign(p.controls, { throttle: s.throttle, brake: s.brake, steer: 0, handbrake: false, nitro: false });
    } else Object.assign(p.controls, { throttle: 0, brake: 1, steer: 0, handbrake: false, nitro: false });
    if (free && input.wasPressed('reset') && !p.autopilot && !p.wrecked) this._resetPlayer();
    if (input.wasPressed('camera') && this.state !== 'intro') this.rig.cycle();
    const ctx = { player: p, racing: racing || this.state === 'finished' };
    for (const [v, d] of this.drivers) if (!v.frozen && !v.wrecked) d.update(dt, this.cars, ctx);
    if (this.police && (racing || this.state === 'escape')) {
      this.police.update(dt, racing ? 'race' : 'escape');
      if (this.police.status === 'busted') this._busted();
      else if (this.police.status === 'escaped' && this.state === 'escape') this._escaped();
    }

    // ---- physics (fixed step)
    const all = this.allCars();
    this.acc = Math.min(0.1, (this.acc || 0) + dt);
    while (this.acc >= STEP) {
      for (const v of all) v.step(STEP);
      resolveCarCollisions(all, this.globalEvents);
      this.acc -= STEP;
    }
    for (const v of all) {
      v.updateVisual(dt);
      this._project(v);
    }
    if (this.state !== 'intro' && this.state !== 'countdown') {
      for (const v of this.cars) {
        if (v === p && racing) {
          // leaving the circuit does not count
          const off = Math.abs(v.routeInfo.lateral) > OFF_ROUTE;
          this.offRoute = off ? this.offRoute + dt : 0;
          if (off) {
            ui.hud.wrongWay(false);
            if (this.offRoute > 0.5) ui.hud.message('BACK TO THE CIRCUIT', 0.5);
            if (this.offRoute > 6) this._resetPlayer();
            continue;
          }
        }
        if (!(v === p && this.roamHud)) this._updateProgress(v);
      }
    }

    // ---- positions
    this.positions = [...this.cars].sort((a, b) => {
      if (a.finished && b.finished) return a.finishTime - b.finishTime;
      if (a.finished) return -1;
      if (b.finished) return 1;
      return b.progress - a.progress;
    });

    // ---- events -> fx / audio
    const camPos = this.camera.position;
    for (const v of all) {
      const dist = v.pos.distanceTo(camPos);
      v.model.root.visible = v.isPlayer || dist < 450; // far cars are specks: skip drawing them
      const vol = v.isPlayer ? 1 : 1 / (1 + (dist / 18) ** 1.4);
      for (const e of v.events) {
        if (e.type === 'backfire') { this.effects.backfire(v); if (vol > 0.05) audio.backfire(vol); }
        else if (e.type === 'shift' && e.up && v.isPlayer && v.P.cylinders !== 8) audio.blowOff();
        else if (e.type === 'impact') {
          this.effects.impact(e.point, e.normal, e.strength);
          if (vol > 0.05) audio.crash(e.strength * vol);
          if (v.isPlayer) this.rig.addShake(e.strength / 18);
        } else if (e.type === 'scrape') this.effects.scrape(e.point, e.speed, e);
        else if (e.type === 'kerb') this.effects.kerbStrike(e.point, e.speed);
        else if (e.type === 'nitroStart' && v.isPlayer) audio.nitroStart();
        else if (e.type === 'damage' && v.isPlayer && e.amount > 0.04) ui.hud.toast(`-${Math.round(e.amount * 100)}% HEALTH`, 'red');
        else if (e.type === 'wreck') this._onWreck(v);
      }
      v.events.length = 0;
    }
    for (const e of this.globalEvents) {
      if (e.type === 'carHit') {
        this.effects.impact(e.point, null, e.strength * 0.6);
        const d = e.point.distanceTo(camPos);
        audio.crash(e.strength / (1 + d / 20));
        if (e.a === p || e.b === p) this.rig.addShake(e.strength / 20);
      }
    }
    this.globalEvents.length = 0;

    // ---- wrong way + drift scoring
    if (racing && !p.autopilot) {
      const info = p.routeInfo;
      const along = p.vel.x * info.tx + p.vel.z * info.tz;
      this.wrongWayTimer = along < -3 ? this.wrongWayTimer + dt : 0;
      if (this.offRoute === 0) ui.hud.wrongWay(this.wrongWayTimer > 1.2);
      const d = this.drift;
      if (p.drifting) {
        d.timer = 0.7;
        d.score += p.speed * Math.abs(p.beta) * dt * 12 * d.combo;
        d.combo = Math.min(5, d.combo + dt * 0.25);
        ui.hud.drift(Math.floor(d.score), d.combo);
      } else if (d.timer > 0) {
        d.timer -= dt;
        if (d.timer <= 0) {
          if (d.score > 150) { d.total += Math.floor(d.score); ui.hud.toast('DRIFT  +' + Math.floor(d.score), 'orange'); }
          d.score = 0; d.combo = 1;
          ui.hud.drift(0);
        }
      }
      if (p.scrape > 3 || (p.wheelSpin === 0 && Math.abs(p.yawRate) > 2.5)) { if (d.score > 0) { d.score = 0; d.combo = 1; ui.hud.drift(0, 1, true); } }
    } else ui.hud.wrongWay(false);

    // ---- camera
    if (this.state === 'intro') this.rig.updateOrbit(dt, p, 8.5, 2.2);
    else if ((this.state === 'finished' && (this.finishTimer > 1.5 || p.wrecked)) || this.state === 'busted') this.rig.updateOrbit(dt, p, 10, 3);
    else this.rig.update(dt, p, { lookBack: input.state.lookBack });

    // ---- world / fx
    this.world.update(dt, p.pos, this.t);
    this._hl = (this._hl || p.pos.clone()).copy(p.pos); this._hl.y += 0.8;
    this.route.update(dt, this.allCars(), this.camera.position, this._hl);
    this.route.setFlag(this.state === 'finished' ? 2 : p.wrecked ? 0 : 1); // marshal: green, yellow after a wreck, chequered at the finish
    this.fr.peds.update(dt, p);
    if (this.fr.traffic.enabled) {
      this.fr.traffic.update(dt, p, this.hour, this.police ? this.police.vehicles : []);
      for (const h of this.fr.traffic.hits) {
        this.effects.impact(h.point, h.normal, h.strength);
        audio.crash(h.strength / (h.vehicle === p ? 1 : 1 + h.point.distanceTo(camPos) / 20));
        if (h.vehicle === p) this.rig.addShake(h.strength / 18);
      }
    }
    this.effects.update(dt, all);
    const speedFx = free ? Math.max(0, (p.speed - 30) / 60) : 0;
    const u = this.app.engine.speedPass.uniforms;
    u.strength.value += (Math.min(1, speedFx + (p.nitroActive ? 0.45 : 0)) - u.strength.value) * Math.min(1, dt * 4);
    u.nitro.value += ((p.nitroActive ? 1 : 0) - u.nitro.value) * Math.min(1, dt * 5);

    // ---- audio mix
    if (audio.ctx) {
      this._createEngineSounds();
      const right = new THREE.Vector3().setFromMatrixColumn(this.camera.matrixWorld, 0);
      for (const v of all) {
        if (!v.engineVoice) continue;
        const toCar = v.pos.clone().sub(camPos);
        const dist = toCar.length();
        const vol = v.isPlayer ? 0.85 : (dist > 260 ? 0 : 0.9 / (1 + (dist / 14) ** 1.35));
        const pan = v.isPlayer ? 0 : Math.max(-0.85, Math.min(0.85, toCar.normalize().dot(right)));
        const thr = v.gear === -1 ? v.controls.brake : v.controls.throttle;
        v.engineVoice.update(v.rpm, v.wrecked ? 0 : (v.shiftTimer > 0 ? 0.1 : thr), v.wrecked ? 0 : vol, pan, v.limiter);
      }
      if (!p.autopilot) {
        const slip = Math.max(p.wheelSlip[2], p.wheelSlip[0] * 0.8) * (p.speed > 3 ? 1 : 0);
        audio.updatePlayer({ slip, speed: p.speed, nitro: p.nitroActive, scrape: p.scrape });
      }
      if (this.police) this.police.updateSiren(this.camera);
    }

    // ---- HUD
    const gear = p.gear === -1 ? 'R' : (p.speed < 0.5 && p.controls.throttle < 0.05 ? 'N' : p.gear);
    const cops = this.police ? this.police.dots() : [];
    if (this.police && this.police.status !== 'idle' && this.state !== 'finished') ui.hud.pursuit(this.police.hud());
    if (this.roamHud) {
      const career = this.app.career;
      ui.hud.update({
        speed: Math.abs(p.vF) * 3.6, rpm: p.rpm, redline: p.P.redline, gear, nitro: p.nitro, nitroActive: p.nitroActive, camera: this.rig.mode,
        worldMap: { world: this.world, x: p.pos.x, z: p.pos.z, yaw: p.yaw, waypoint: null, traffic: this.fr.traffic.dots(), police: cops, flash: this.t },
      }, dt);
      ui.world.update({
        money: career.money, hour: career.data.hour, carName: p.spec.name, tier: Career.tier(this.owned), pi: Career.pi(this.owned),
        health: p.health, wrecked: p.wrecked, gps: null,
      });
      return;
    }
    const pos = this.positions.indexOf(p) + 1;
    ui.hud.update({
      speed: Math.abs(p.vF) * 3.6, rpm: p.rpm, redline: p.P.redline, gear,
      nitro: p.nitro, nitroActive: p.nitroActive, lap: Math.max(1, Math.min(this.laps, p.lap)), laps: this.laps,
      pos, count: this.cars.length,
      lapTime: p.lap > 0 && racing ? this.raceTime - p.lapStart : 0,
      best: p.bestLap, total: this.raceTime, health: p.health,
      board: this.positions.map((c) => ({ name: c.name, color: c.model.paint.color.getStyle(), player: c.isPlayer, gap: c.progress })),
      map: { path: this.minimap, cars: this.cars.map((c) => ({ x: c.pos.x, z: c.pos.z, player: c.isPlayer, color: c.model.paint.color.getStyle() })), police: cops, flash: this.t, yaw: p.yaw, x: p.pos.x, z: p.pos.z },
      camera: this.rig.mode,
    }, dt);
  }

  _removeOpponents() {
    for (const v of this.cars) {
      if (v === this.player) continue;
      if (v.engineVoice) v.engineVoice.stop();
      this.effects.flames.get(v)?.material?.dispose?.();
      this.effects.flames.delete(v);
      this.scene.remove(v.model.root);
      v.dispose();
    }
    this.cars = [this.player];
    this.drivers.clear();
    this.positions = [this.player];
  }

  _resetPlayer() {
    const p = this.player;
    if (this.roamHud) { this.fr.resetCar(); return; }
    const s = p.routeInfo.s;
    this._place(p, s - 5, Math.max(-3, Math.min(3, p.routeInfo.lateral * 0.3)));
    p.frozen = false;
    this.offRoute = 0;
    this.app.ui.hud.toast('RESET', 'white');
  }

  pauseAudio(paused) {
    if (!this.app.audio.ctx) return;
    for (const v of this.allCars()) if (v.engineVoice) v.engineVoice.update(v.rpm, 0, paused ? 0 : 0.5, 0);
    if (paused) { this.app.audio.silencePlayer(); this.police?.silence(); }
  }

  dispose() {
    this._removeOpponents();
    this.police?.dispose();
    this.police = null;
    this.route.hide(this.scene);
    this.world.setMarkersVisible(true);
    this.fr.traffic.setEnabled(true);
    this.effects.clear();
    this.app.ui.hud.pursuit(null);
    this.app.audio.silencePlayer();
  }
}

export function fmt(t) {
  if (!isFinite(t) || t <= 0) return '--:--.---';
  const m = Math.floor(t / 60), s = t - m * 60;
  return `${m}:${s < 10 ? '0' : ''}${s.toFixed(3)}`;
}

export function ordinal(n) {
  const s = ['th', 'st', 'nd', 'rd'], v = n % 100;
  return n + (s[(v - 20) % 10] || s[v] || s[0]);
}
