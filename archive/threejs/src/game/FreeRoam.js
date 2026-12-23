// Free roam in the open-world city: drive around, visit garages, dealers and
// tuning shops, and start race events. Handles damage, wrecks, the day/night
// clock and autosaving.
import * as THREE from 'three';
import { viewport } from '../core/viewport.js';
import { OpenWorld, LOCATION_STYLE } from '../world/OpenWorld.js';
import { Effects } from '../fx/Effects.js';
import { Vehicle } from '../vehicles/Vehicle.js';
import { Career, DIFFICULTIES, money } from './Career.js';
import { CameraRig } from './CameraRig.js';
import { Traffic } from '../world/Traffic.js';
import { Pedestrians } from '../world/Pedestrians.js';

const STEP = 1 / 120;
export const HOURS_PER_SECOND = 1 / 30; // one in-game hour every 30 s (a full day in 12 minutes)
const INTERACT_RADIUS = 7.5;

export class FreeRoam {
  constructor(app) {
    this.app = app;
    const career = app.career;
    this.world = new OpenWorld(app.engine);
    this.world.build(career.data.hour);
    this.world.atmosphere.setShadowMapSize(app.engine.quality?.shadowSize || 2048);
    this.world.atmosphere.setShadowDistance(app.settings.shadowDistance);
    this.scene = this.world.scene;
    this.effects = new Effects(this.scene);
    // city life
    const q = app.settings.lod; // Level of Details: how much city life is simulated and drawn
    this.traffic = new Traffic(this.world, q === 'low' ? 18 : q === 'medium' ? 26 : 34);
    this.peds = new Pedestrians(this.world, q === 'low' ? 80 : q === 'medium' ? 120 : 170);
    this.scene.add(this.traffic.group, this.peds.group);
    this.camera = new THREE.PerspectiveCamera(62, viewport.aspect, 0.1, 6000);
    this.rig = new CameraRig(this.camera);
    this.rig.mode = app.settings.cameraMode || 0;
    this.t = 0;
    this.saveTimer = 0;
    this.wreckTimer = 0;
    this.nearby = null;
    this.waypoint = null;
    const w = career.data.world;
    if (w && Number.isFinite(w.x)) this.spawn(career.current, { x: w.x, z: w.z, yaw: w.yaw, layer: w.layer });
    else this.spawn(career.current, this.world.spawnAt(this.world.locations[0]));
  }

  // (re)create the player's car
  spawn(owned, at) {
    if (this.player) this._removePlayer();
    const spec = Career.specFor(owned);
    const v = new Vehicle(spec, this.world, {
      isPlayer: true, name: 'YOU', ...Career.displayOpts(owned), health: owned.health, dents: owned.dents,
    });
    v.frozen = false;
    this.scene.add(v.model.root);
    this.effects.register(v);
    v.placeWorld(at.x, at.z, at.yaw, at.layer ?? -1);
    this.player = v;
    this.owned = owned;
    this.rig.snap(v);
    this._lights(true);
  }

  _removePlayer() {
    const v = this.player;
    if (v.engineVoice) v.engineVoice.stop();
    this.effects.flames.get(v)?.material.dispose();
    this.effects.flames.delete(v);
    this.scene.remove(v.model.root);
    v.dispose();
    this.player = null;
  }

  // write the car's condition and position into the save
  persist() {
    const c = this.app.career, v = this.player;
    if (!v) return;
    if (!v.wrecked) {
      this.owned.health = +v.health.toFixed(3);
      this.owned.dents = v.damage.serialize();
    }
    c.data.world = { x: +v.pos.x.toFixed(1), z: +v.pos.z.toFixed(1), yaw: +v.yaw.toFixed(3), layer: v.hint === 1 ? 1 : -1 };
    c.save();
  }

  _lights(force) {
    const T = this.world.time, v = this.player;
    const on = T.headlights > 0.3;
    if (force || on !== v.lightsOn) {
      v.lightsOn = on;
      v.model.enableHeadlights(on ? 160 * T.headlights : 0);
    }
  }

  // location the player is parked on (slow enough to interact)
  _findNearby() {
    const v = this.player;
    let best = null, bd = INTERACT_RADIUS;
    for (const l of this.world.locations) {
      const d = Math.hypot(l.x - v.pos.x, l.z - v.pos.z);
      if (d < bd) { bd = d; best = l; }
    }
    return best;
  }

  promptFor(loc) {
    if (loc.type === 'event') {
      const e = loc.event, d = DIFFICULTIES[e.diff];
      const ok = this.app.career.canEnter(e);
      return {
        title: e.name, color: loc.color,
        sub: `Tier ${e.tier} race · ${d.label} · ${money(e.reward)}${ok ? '' : ' · your car is too fast for this tier'}`,
        action: ok ? 'Press ENTER to race' : 'Too fast: Tier ' + Career.tier(this.owned), disabled: !ok,
      };
    }
    const st = LOCATION_STYLE[loc.type];
    const sub = loc.type === 'dealer' ? `Sells Tier ${loc.dealer.tiers.join(' & ')} cars` : loc.type === 'tuning' ? 'Upgrades · paint · repairs' : 'Switch between your cars';
    return { title: loc.name, color: loc.color, sub: `${st.label} · ${sub}`, action: 'Press ENTER to go in' };
  }

  resetCar() {
    const v = this.player;
    if (v.hint === 1) {
      // on the skyway: straighten up on the deck
      const yaw = Math.sin(v.yaw) >= 0 ? Math.PI / 2 : -Math.PI / 2;
      v.placeWorld(v.pos.x, this.world.sky.z + (yaw > 0 ? 3 : -3), yaw, 1);
      this.app.ui.hud.toast('RESET', 'white');
      return;
    }
    const p = this.world.nearestRoad(v.pos.x, v.pos.z);
    const yaw = p.axis === 'z' ? (Math.cos(v.yaw) >= 0 ? 0 : Math.PI) : (Math.sin(v.yaw) >= 0 ? Math.PI / 2 : -Math.PI / 2);
    v.placeWorld(p.x, p.z, yaw);
    this.app.ui.hud.toast('RESET', 'white');
  }

  update(dt, { locked = false } = {}) {
    const app = this.app, input = app.input, audio = app.audio, ui = app.ui, career = app.career;
    const v = this.player;
    this.t += dt;
    // clock
    career.data.hour = (career.data.hour + dt * HOURS_PER_SECOND) % 24;
    this.world.setHour(career.data.hour);
    this._lights(false);

    // controls
    if (!locked && !v.wrecked) {
      const s = input.state;
      Object.assign(v.controls, { throttle: s.throttle, brake: s.brake, steer: s.steer, handbrake: s.handbrake, nitro: s.nitro });
      if (input.wasPressed('reset')) this.resetCar();
      if (input.wasPressed('camera')) this.rig.cycle();
    } else if (locked) Object.assign(v.controls, { throttle: 0, brake: 1, steer: 0, handbrake: false, nitro: false });

    // physics
    this.acc = Math.min(0.1, (this.acc || 0) + dt);
    while (this.acc >= STEP) { v.step(STEP); this.acc -= STEP; }
    v.updateVisual(dt);
    // nitro refills slowly while cruising
    if (!v.nitroActive) v.nitro = Math.min(1, v.nitro + dt * 0.03);

    // events
    for (const e of v.events) {
      if (e.type === 'backfire') { this.effects.backfire(v); audio.backfire(1); }
      else if (e.type === 'shift' && e.up && v.P.cylinders !== 8) audio.blowOff();
      else if (e.type === 'impact') { this.effects.impact(e.point, e.normal, e.strength); audio.crash(e.strength); this.rig.addShake(e.strength / 18); }
      else if (e.type === 'scrape') this.effects.scrape(e.point, e.speed, e);
      else if (e.type === 'kerb') this.effects.kerbStrike(e.point, e.speed);
      else if (e.type === 'nitroStart') audio.nitroStart();
      else if (e.type === 'damage' && e.amount > 0.04) ui.hud.toast(`-${Math.round(e.amount * 100)}% HEALTH`, 'red');
      else if (e.type === 'wreck') this._onWreck();
    }
    v.events.length = 0;

    // wreck sequence: burn for a moment, then tow to the nearest garage
    if (v.wrecked) {
      this.wreckTimer += dt;
      if (this.wreckTimer > 3.2 && !this.towed) { this.towed = true; this._tow(); }
    }

    // locations
    this.nearby = !locked && !v.wrecked && v.speed < 9 ? this._findNearby() : null;
    ui.world.prompt(this.nearby ? this.promptFor(this.nearby) : null);
    if (this.nearby && !locked && input.wasPressed('enter')) {
      const p = this.promptFor(this.nearby);
      if (!p.disabled) app.enterLocation(this.nearby);
      else { audio.uiMove(); ui.hud.toast('TOO FAST FOR THIS TIER', 'red'); }
    }

    // camera / world / fx
    if (v.wrecked) this.rig.updateOrbit(dt, v, 9, 3);
    else this.rig.update(dt, v, { lookBack: input.state.lookBack });
    this.world.update(dt, v.pos, this.t);
    this.traffic.update(dt, v, career.data.hour);
    for (const h of this.traffic.hits) {
      this.effects.impact(h.point, h.normal, h.strength, { concrete: false });
      audio.crash(h.strength);
      this.rig.addShake(h.strength / 18);
    }
    this.peds.update(dt, v);
    this.effects.update(dt, [v]);
    const eng = app.engine, u = eng.speedPass.uniforms;
    const speedFx = Math.max(0, (v.speed - 30) / 60);
    u.strength.value += (Math.min(1, speedFx + (v.nitroActive ? 0.45 : 0)) - u.strength.value) * Math.min(1, dt * 4);
    u.nitro.value += ((v.nitroActive ? 1 : 0) - u.nitro.value) * Math.min(1, dt * 5);

    // audio
    if (audio.ctx) {
      if (!v.engineVoice) v.engineVoice = audio.createEngine(v.P);
      const thr = v.gear === -1 ? v.controls.brake : v.controls.throttle;
      v.engineVoice.update(v.rpm, v.wrecked ? 0 : (v.shiftTimer > 0 ? 0.1 : thr), v.wrecked ? 0 : 0.85, 0, v.limiter);
      const slip = Math.max(v.wheelSlip[2], v.wheelSlip[0] * 0.8) * (v.speed > 3 ? 1 : 0);
      audio.updatePlayer({ slip, speed: v.speed, nitro: v.nitroActive, scrape: v.scrape });
    }

    // HUD
    ui.hud.update({
      speed: Math.abs(v.vF) * 3.6, rpm: v.rpm, redline: v.P.redline, gear: v.gear === -1 ? 'R' : (v.speed < 0.5 && v.controls.throttle < 0.05 ? 'N' : v.gear),
      nitro: v.nitro, nitroActive: v.nitroActive, camera: this.rig.mode, worldMap: this._mapData(),
    }, dt);
    ui.world.update({
      money: career.money, hour: career.data.hour, carName: v.spec.name, tier: Career.tier(this.owned), pi: Career.pi(this.owned),
      health: v.health, wrecked: v.wrecked, gps: this._gps(),
    });

    // autosave
    this.saveTimer += dt;
    if (this.saveTimer > 15 && !v.wrecked) { this.saveTimer = 0; this.persist(); }
  }

  _gps() {
    const w = this.waypoint, v = this.player;
    if (!w) return null;
    const dist = Math.hypot(w.x - v.pos.x, w.z - v.pos.z);
    if (dist < INTERACT_RADIUS) { this.waypoint = null; return null; }
    return { name: w.name, dist, color: w.color };
  }

  _mapData() {
    const v = this.player;
    return { world: this.world, x: v.pos.x, z: v.pos.z, yaw: v.yaw, waypoint: this.waypoint, traffic: this.traffic.dots() };
  }

  _onWreck() {
    this.wreckTimer = 0;
    this.towed = false;
    const cost = this.app.career.fullRepairCost(this.owned);
    this.app.ui.world.wrecked(true, cost);
    this.app.audio.crash(30);
  }

  _tow() {
    const career = this.app.career;
    const v = this.player;
    const garage = this.world.nearestOf('garage', v.pos.x, v.pos.z);
    const { cost, paid } = career.wreckCar(this.owned);
    this.spawn(this.owned, this.world.spawnAt(garage));
    this.persist();
    this.app.ui.world.wrecked(false);
    this.app.ui.hud.toast(`TOWED TO ${garage.name.toUpperCase()} · -${money(paid)}${paid < cost ? ' (all you had)' : ''}`, 'red');
  }

  // after a shop or race: put the car back in the world
  respawnAt(loc, owned = this.app.career.current) {
    const v = this.player;
    this.spawn(owned, loc ? this.world.spawnAt(loc) : { x: v.pos.x, z: v.pos.z, yaw: v.yaw, layer: v.hint });
    this.persist();
  }

  // a race in the city ended with the car still driving: hand it back to free roam
  resumeAfterRace() {
    const v = this.player;
    v.autopilot = null;
    v.frozen = false;
    this.rig.snap(v);
    this._lights(true);
    this.persist();
  }

  pauseAudio() {
    if (this.player?.engineVoice) this.player.engineVoice.update(this.player.rpm, 0, 0, 0);
    this.app.audio.silencePlayer();
  }

  setWaypoint(loc) { this.waypoint = loc; }
}
