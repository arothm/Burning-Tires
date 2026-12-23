// Vehicle dynamics: planar rigid body with Pacejka-style tyres, weight transfer,
// downforce, traction circle, automatic gearbox, nitro, wall + car collisions.
import * as THREE from 'three';
import { createCarModel } from './createCarModel.js';
import { HANDLING } from './Assists.js';
import { DamageModel, impactDamage, FATAL_SPEED } from './Damage.js';

const G = 9.81;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;
const wrapAngle = (a) => { while (a > Math.PI) a -= Math.PI * 2; while (a < -Math.PI) a += Math.PI * 2; return a; };
const pac = (alpha, B, C) => Math.sin(C * Math.atan(B * alpha));

export class Vehicle {
  constructor(spec, track, opts = {}) {
    this.spec = spec;
    this.P = spec.physics;
    this.B = spec.body;
    this.track = track;
    this.name = opts.name || spec.name;
    this.isPlayer = !!opts.isPlayer;
    this.model = createCarModel(spec, opts);
    const wb = this.B.wheelbase;
    this.b = wb * this.P.weightFront; // cg -> rear axle
    this.a = wb - this.b; // cg -> front axle
    this.I = this.P.mass * (this.a * this.a + this.b * this.b) * 0.55;
    this.halfW = this.B.width / 2;
    this.halfL = this.B.length / 2;
    this.radius = Math.hypot(this.halfW, this.halfL);

    this.pos = new THREE.Vector3();
    this.vel = new THREE.Vector3();
    this.yaw = 0; this.yawRate = 0;
    this.steer = 0;
    this.controls = { throttle: 0, brake: 0, steer: 0, handbrake: false, nitro: false };
    this.handling = this.isPlayer ? HANDLING.sport : HANDLING.raw;
    this.assist = this.handling.counter;
    this.tcs = this.handling.tcs;
    this.gear = 1; this.rpm = this.P.idle; this.shiftTimer = 0; this.reverseTimer = 0;
    this.nitro = 1; this.nitroActive = false;
    this.longAcc = 0; this.latAcc = 0;
    this.vF = 0; this.vL = 0; this.speed = 0;
    this.wheelRot = [0, 0, 0, 0];
    this.susp = [0, 0, 0, 0];
    this.wheelSlip = [0, 0, 0, 0];
    this.wheelSpin = 0; this.rearSlide = 0; this.frontSlide = 0;
    this.pitch = 0; this.pitchVel = 0; this.roll = 0; this.rollVel = 0; this.heave = 0;
    this.discHeat = 0;
    this.trackInfo = {}; this.hint = -1;
    this.events = [];
    this.lastThrottle = 0;
    this.scrape = 0;
    this.wallTimer = 0;
    this.surfaceGrip = 1;
    this.frozen = true;
    this.lightsOn = false;
    // damage
    this.damage = new DamageModel(this.model);
    this.health = opts.health ?? 1;
    this.damageScale = opts.damageScale ?? 1;
    this.wrecked = false;
    if (opts.dents) this.damage.restore(opts.dents);
    this.damage.setHealth(this.health);
    this.contactWheels = [new THREE.Vector3(), new THREE.Vector3(), new THREE.Vector3(), new THREE.Vector3()];
    this.forward = new THREE.Vector3(0, 0, 1);
    this.left = new THREE.Vector3(1, 0, 0);
  }

  // assists apply only while a human is driving
  get assisted() { return this.isPlayer && !this.autopilot; }

  // Health 0..1. Hard hits dent the body; health 0 or one huge hit wrecks the car.
  takeDamage(strength, point) {
    if (this.wrecked || this.invulnerable) return;
    const loss = impactDamage(strength) * this.damageScale;
    if (loss <= 0) return;
    this.health = Math.max(0, this.health - loss);
    if (point && strength > 4) this.damage.hitWorld(point, strength);
    this.damage.setHealth(this.health);
    this.events.push({ type: 'damage', amount: loss, strength });
    if (this.health <= 0 || (strength > FATAL_SPEED && this.damageScale >= 1)) this.wreck();
  }

  wreck() {
    if (this.wrecked) return;
    this.wrecked = true;
    this.health = 0;
    this.nitroActive = false;
    this.damage.setHealth(0);
    this.events.push({ type: 'wreck' });
  }

  // drop the car somewhere in an open map (no track)
  // layer: 1 = on the open world's skyway deck, -1 = street level
  placeWorld(x, z, yaw, layer = -1) {
    this.pos.set(x, 0, z);
    this.yaw = yaw;
    this.vel.set(0, 0, 0);
    this.yawRate = 0; this.steer = 0;
    this.gear = 1; this.rpm = this.P.idle; this.shiftTimer = 0;
    this.pitch = this.roll = this.pitchVel = this.rollVel = 0;
    this.hint = layer;
    this.track.project(x, z, -1, this.trackInfo);
    this.updateVisual(0);
  }

  placeAt(s, lateral) {
    const t = this.track;
    t.pointAt(s, lateral, this.pos);
    this.yaw = t.yawAt(s);
    this.vel.set(0, 0, 0);
    this.yawRate = 0; this.steer = 0;
    this.gear = 1; this.rpm = this.P.idle; this.shiftTimer = 0;
    this.hint = -1;
    t.project(this.pos.x, this.pos.z, -1, this.trackInfo);
    this.hint = this.trackInfo.index;
    this.pitch = this.roll = this.pitchVel = this.rollVel = 0;
    this.updateVisual(0);
  }

  torqueAt(rpm) {
    const { idle, peakRpm, redline, torque } = this.P;
    let t;
    if (rpm < peakRpm) t = 0.55 + 0.45 * Math.sin(clamp((rpm - idle) / (peakRpm - idle), 0, 1) * Math.PI / 2);
    else t = 1 - 0.28 * Math.pow(clamp((rpm - peakRpm) / (redline - peakRpm), 0, 1.2), 1.5);
    return torque * t;
  }

  get ratio() {
    const P = this.P;
    return (this.gear === -1 ? 3.2 : P.gears[this.gear - 1]) * P.final;
  }

  step(dt) {
    const P = this.P, B = this.B, c = this.controls;
    const m = P.mass, wb = B.wheelbase, R = B.wheelRadius;
    const sin = Math.sin(this.yaw), cos = Math.cos(this.yaw);
    let vF = this.vel.x * sin + this.vel.z * cos;
    let vL = this.vel.x * cos - this.vel.z * sin;
    const speed = Math.hypot(vF, vL);

    if (this.frozen) {
      this.vel.set(0, 0, 0); this.yawRate = 0;
      this.rpm = lerp(this.rpm, P.idle + c.throttle * (P.redline - P.idle) * 0.85, dt * (c.throttle > 0 ? 6 : 3));
      if (this.rpm > P.redline) this.rpm = P.redline - 300;
      this.speed = 0; this.vF = 0; this.vL = 0;
      return;
    }

    if (this.wrecked) { c.throttle = 0; c.brake = 0.3; c.nitro = false; c.handbrake = true; }
    // --- gear selection (auto box with reverse)
    let throttle = c.throttle, brake = c.brake;
    if (this.gear > 0 && vF < 0.6 && c.brake > 0.5 && c.throttle < 0.1) {
      this.reverseTimer += dt;
      if (this.reverseTimer > 0.25) { this.gear = -1; this.reverseTimer = 0; }
    } else if (this.gear === -1 && vF > -0.6 && c.throttle > 0.3) { this.gear = 1; this.reverseTimer = 0; }
    else this.reverseTimer = 0;
    if (this.gear === -1) { throttle = c.brake; brake = c.throttle; }

    // --- steering (speed sensitive + counter-steer assist)
    const beta = speed > 3 ? Math.atan2(vL, Math.abs(vF)) : 0;
    const steerLimit = P.steerMax * lerp(1, 0.2, clamp((speed - 4) / 62, 0, 1));
    let targetSteer = c.steer * steerLimit;
    // counter-steer only when the rear is genuinely sliding (deadzone keeps normal cornering clean)
    const slideB = Math.sign(beta) * Math.max(0, Math.abs(beta) - 0.1);
    if (speed > 6 && vF > 0 && this.isPlayer && !this.autopilot) targetSteer += clamp(slideB * this.assist, -0.35, 0.35);
    targetSteer = clamp(targetSteer, -P.steerMax, P.steerMax);
    const H = this.assisted ? this.handling : HANDLING.raw;
    const sRate = H.steerRate;
    this.steer += clamp(targetSteer - this.steer, -sRate * dt, sRate * dt);
    const d = this.steer;
    const cd = Math.cos(d), sd = Math.sin(d);

    // --- engine / gearbox
    if (this.shiftTimer > 0) this.shiftTimer -= dt;
    const wheelOmega = vF / R;
    const ratio = this.ratio;
    const wheelRpm = Math.abs(wheelOmega) * ratio * 60 / (2 * Math.PI);
    let clutchRpm = P.idle + throttle * 3200 * clamp(1 - speed / 12, 0, 1);
    let targetRpm = Math.max(wheelRpm, clutchRpm, P.idle);
    if (this.wheelSpin > 0.1) targetRpm = Math.max(targetRpm, wheelRpm + this.wheelSpin * 2200);
    this.rpm = lerp(this.rpm, targetRpm, clamp(dt * 14, 0, 1));
    let limiter = false;
    if (this.rpm > P.redline) { this.rpm = P.redline - 150 * Math.random(); limiter = true; }
    this.limiter = limiter;

    if (this.gear > 0 && this.shiftTimer <= 0) {
      if (this.rpm > P.redline * 0.965 && this.gear < P.gears.length && throttle > 0.2 && this.wheelSpin < 0.5) {
        this.gear++; this.shiftTimer = P.shiftTime || 0.17;
        this.events.push({ type: 'shift', up: true });
        if (Math.random() < 0.7) this.events.push({ type: 'backfire' });
      } else if (this.gear > 1) {
        const lower = this.rpm * P.gears[this.gear - 2] / P.gears[this.gear - 1];
        if ((this.rpm < P.redline * 0.48 && lower < P.redline * 0.86) || (brake > 0.3 && lower < P.redline * 0.8)) {
          this.gear--; this.shiftTimer = 0.12;
          this.events.push({ type: 'shift', up: false });
        }
      }
    }
    // lift-off backfire
    if (this.lastThrottle > 0.8 && throttle < 0.1 && this.rpm > P.redline * 0.6 && Math.random() < 0.55) this.events.push({ type: 'backfire' });
    this.lastThrottle = throttle;

    let drive = 0;
    if (this.shiftTimer <= 0 && !limiter) {
      // a badly damaged engine loses up to 35% of its power
      const health = 0.65 + 0.35 * clamp(this.health / 0.5, 0, 1);
      drive = throttle * this.torqueAt(this.rpm) * ratio * 0.86 / R * health;
      if (this.gear === -1) drive = -drive * 0.6;
    }
    // engine braking
    if (throttle < 0.05 && this.gear > 0 && Math.abs(vF) > 1) drive -= Math.sign(vF) * 0.07 * P.torque * ratio / R * clamp(this.rpm / 3000, 0.3, 1);
    // nitro
    const wantNitro = c.nitro && this.nitro > 0 && throttle > 0.1 && this.gear > 0;
    if (wantNitro && !this.nitroActive) this.events.push({ type: 'nitroStart' });
    this.nitroActive = wantNitro;
    if (wantNitro) { drive += P.nitroForce; this.nitro = Math.max(0, this.nitro - dt / (P.nitroTime || 3.6)); }

    // --- loads (with weight transfer + downforce)
    const down = P.downforce * speed * speed;
    const sF = m * G * (this.b / wb), sR = m * G * (this.a / wb);
    const transfer = clamp(this.longAcc * m * P.cgHeight / wb, -0.28 * sR, 0.28 * sF);
    const wF = Math.max(200, sF - transfer + down * 0.45);
    const wR = Math.max(200, sR + transfer + down * 0.55);

    // --- tyre forces
    const vFabs = Math.max(Math.abs(vF), 3);
    const dirS = vF >= 0 ? 1 : -1;
    const alphaF = Math.atan2(vL + this.yawRate * this.a, vFabs) - d * dirS;
    const alphaR = Math.atan2(vL - this.yawRate * this.b, vFabs);
    const mu = P.grip * this.surfaceGrip * H.grip;
    // load-sensitive tyres: peak grip and cornering stiffness grow sub-linearly with load
    const lsF = wF / sF, lsR = wR / sR;
    const muF = mu * (1 - 0.08 * (lsF - 1)), muR = mu * (1 - 0.08 * (lsR - 1));
    let FyF = -muF * wF * pac(alphaF, 10 * Math.pow(lsF, -0.4), 1.45);
    let FyR = -muR * wR * pac(alphaR, 13 * Math.pow(lsR, -0.4), 1.5) * (c.handbrake ? 0.42 : 1);
    if (vF < 0) { FyF *= 0.8; FyR *= 0.8; }

    const brakeF = brake * P.brake;
    let FxF = -dirS * brakeF * 0.68;
    let FxR = drive - dirS * (brakeF * 0.32 + (c.handbrake ? P.brake * 0.45 : 0));
    if (Math.abs(vF) < 0.4 && throttle < 0.05) { FxF = 0; FxR = c.handbrake || brake > 0 ? 0 : FxR; }

    // traction circles (+ traction control that keeps lateral grip in reserve)
    const maxR = muR * wR * 1.05, maxF = muF * wF * 1.05;
    if (FxR > 0 && this.tcs > 0) {
      const avail = Math.sqrt(Math.max(0, maxR * maxR - FyR * FyR)) * 0.97;
      if (FxR > avail) FxR = lerp(FxR, avail, this.tcs);
    }
    const totR = Math.hypot(FxR, FyR);
    this.wheelSpin = 0;
    if (totR > maxR) {
      const k = maxR / totR;
      if (Math.abs(drive) > maxR * 0.9 && throttle > 0.5) this.wheelSpin = clamp((Math.abs(drive) - maxR) / maxR + 0.25, 0, 1);
      FxR *= k; FyR *= k * 0.92;
    }
    const totF = Math.hypot(FxF, FyF);
    if (totF > maxF) { const k = maxF / totF; FxF *= k; FyF *= k; }

    // aero drag + rolling resistance
    const off = this.surfaceGrip < 1 ? 1 : 0;
    const Fdrag = -P.drag * vF * Math.abs(vF) - (35 + off * 600 * H.offroad) * vF;
    // gravity on slopes
    const info = this.trackInfo;
    let slopeF = 0;
    if (this.track.gradeAt) slopeF = -m * G * this.track.gradeAt(this);
    else if (info.index !== undefined) {
      const tr = this.track, j = info.index;
      const slope = (tr.py[j + 1] - tr.py[j]) / tr.spacing;
      slopeF = -m * G * slope * (sin * info.tx + cos * info.tz);
    }

    const Fx = FxR + FxF * cd - FyF * sd + Fdrag + slopeF;
    const Fy = FyR + FyF * cd + FxF * sd - P.drag * 2 * vL * Math.abs(vL);
    const torque = this.a * (FyF * cd + FxF * sd) - this.b * FyR;
    const ax = Fx / m, ay = Fy / m;
    // velocity is stored in world space and re-projected each step, so the
    // rotating-frame (Coriolis) terms are implicit and must not be added here
    vF += ax * dt;
    vL += ay * dt;
    this.yawRate += (torque / this.I) * dt;
    // stability: mild yaw damping (stronger for AI)
    this.yawRate *= 1 - (this.isPlayer && !this.autopilot ? 0.6 : 0.9) * dt * (c.handbrake ? 0.2 : 1);

    // stability assist: steer the yaw rate toward what the driver asks for, capped
    // at what the tyres can hold, and bleed off sideways sliding. Handbrake turns
    // most of it off so drifting still works.
    if (this.wallTimer > 0) this.wallTimer -= dt;
    if (H.stability > 0 && vF > 3 && speed > 4) {
      const hb = (c.handbrake ? 0.15 : 1) * (this.wallTimer > 0 ? 0.25 : 1);
      const rMax = (mu * G * 1.05 + (P.downforce * speed * speed * mu) / m) / speed;
      // full grip is reached at about half steering input; lighter taps turn gently
      const rCap = rMax * Math.max(Math.pow(Math.min(1, Math.abs(c.steer) * 2), 0.8), 0.04);
      const rDes = clamp((vF * Math.tan(d)) / wb, -rCap, rCap);
      this.yawRate += (rDes - this.yawRate) * clamp(H.stability * hb * dt, 0, 1);
      vL *= 1 - clamp(H.slipDamp * hb * dt, 0, 1);
    }

    // low-speed kinematic blend
    if (speed < 4) {
      const k = 1 - speed / 4;
      this.yawRate = lerp(this.yawRate, (vF * Math.tan(d)) / wb, k * 0.6);
      vL *= 1 - k * 0.6;
    }
    if (brake > 0 && Math.abs(vF) < 0.35 && throttle < 0.05) vF = 0;

    this.longAcc = lerp(this.longAcc, ax, clamp(dt * 8, 0, 1));
    this.latAcc = lerp(this.latAcc, ay, clamp(dt * 8, 0, 1));
    this.vF = vF; this.vL = vL; this.speed = Math.hypot(vF, vL);
    this.vel.x = vF * sin + vL * cos;
    this.vel.z = vF * cos - vL * sin;
    this.pos.x += this.vel.x * dt;
    this.pos.z += this.vel.z * dt;
    this.yaw = wrapAngle(this.yaw + this.yawRate * dt);

    // slip metrics for FX/audio
    const slipR = Math.max(0, Math.abs(alphaR) - 0.12) * 3 + (c.handbrake && speed > 3 ? 0.7 : 0);
    const slipF = Math.max(0, Math.abs(alphaF) - 0.16) * 2.5 + (brake > 0.9 && speed > 25 ? 0.25 : 0);
    this.rearSlide = clamp(slipR, 0, 1);
    this.frontSlide = clamp(slipF, 0, 1);
    const slipRear = clamp(Math.max(this.rearSlide, this.wheelSpin) * clamp(speed / 6, 0.3, 1), 0, 1);
    this.wheelSlip[0] = this.wheelSlip[1] = this.frontSlide * clamp(speed / 10, 0, 1);
    this.wheelSlip[2] = this.wheelSlip[3] = slipRear;
    this.drifting = Math.abs(beta) > 0.22 && speed > 12 && vF > 0;
    this.beta = beta;
    if (this.drifting) this.nitro = Math.min(1, this.nitro + dt * 0.07);
    else if (speed > 45) this.nitro = Math.min(1, this.nitro + dt * 0.012);

    // wheel rotation
    const rot = (vF / R) * dt;
    this.wheelRot[0] += rot; this.wheelRot[1] += rot;
    const rearRot = c.handbrake ? 0 : rot + this.wheelSpin * 0.9 * dt * 60 * Math.sign(throttle || 1);
    this.wheelRot[2] += rearRot; this.wheelRot[3] += rearRot;

    this.discHeat = clamp(this.discHeat + brake * speed * dt * 0.006 - this.discHeat * 0.18 * dt, 0, 1);
    this._collideTrack(dt);
  }

  _collideTrack(dt) {
    const T = this.track;
    this.scrape = Math.max(0, this.scrape - dt * 4);
    if (T.collideVehicle) { T.collideVehicle(this, dt); return; }
    const info = T.project(this.pos.x, this.pos.z, this.hint, this.trackInfo);
    this.hint = info.index;
    const lat = info.lateral;
    const offGrip = this.assisted ? 1 - 0.18 * this.handling.offroad : 0.82;
    this.surfaceGrip = Math.abs(lat) > T.halfWidth + 0.3 ? offGrip : 1;
    const tYaw = Math.atan2(info.tx, info.tz);
    const rel = wrapAngle(this.yaw - tYaw);
    const ext = this.halfW * Math.abs(Math.cos(rel)) + this.halfL * Math.abs(Math.sin(rel));
    const limit = T.wallOffset - ext;
    if (Math.abs(lat) > limit) {
      const sgn = Math.sign(lat);
      this.wallContact(info.rx * sgn, info.rz * sgn, Math.abs(lat) - limit, ext, tYaw, dt);
    }
  }

  // Response to touching a wall. (nx, nz): unit normal pointing from the car into
  // the wall; pen: penetration depth; ext: car half-extent along the normal;
  // tYaw: heading of the wall surface.
  wallContact(nx, nz, pen, ext, tYaw, dt) {
    const H = this.assisted ? this.handling : HANDLING.raw;
    this.pos.x -= nx * pen; this.pos.z -= nz * pen;
    const vn = this.vel.x * nx + this.vel.z * nz;
    if (vn > 0) {
      const e = 0.22 * H.wall;
      this.vel.x -= nx * vn * (1 + e);
      this.vel.z -= nz * vn * (1 + e);
      // wall friction
      const fr = clamp(vn * 0.025, 0, 0.35) * H.wall;
      this.vel.x *= 1 - fr; this.vel.z *= 1 - fr;
      // align with wall
      let err = wrapAngle(tYaw - this.yaw);
      if (Math.abs(err) > Math.PI / 2) err = wrapAngle(err + Math.PI);
      this.yawRate += clamp(err * vn * 0.12 * (2 - H.wall), -2.5, 2.5);
      this.yawRate *= 0.6;
      if (vn > 1.5) {
        const p = new THREE.Vector3(this.pos.x + nx * ext, this.pos.y + 0.5, this.pos.z + nz * ext);
        this.events.push({ type: 'impact', strength: vn, point: p, normal: new THREE.Vector3(-nx, 0, -nz) });
        this.takeDamage(vn, p);
        this.rollVel += vn * 0.02 * Math.sign(nx * this.left.x + nz * this.left.z);
        this.pitchVel += (Math.random() - 0.5) * vn * 0.01;
      }
    }
    if (H.wall < 1) {
      let a = wrapAngle(tYaw - this.yaw);
      if (Math.abs(a) > Math.PI / 2) a = wrapAngle(a + Math.PI);
      this.yaw = wrapAngle(this.yaw + clamp(a, -1, 1) * (1 - H.wall) * 4 * dt);
      this.wallTimer = 0.5;
    }
    const sp = Math.hypot(this.vel.x, this.vel.z);
    // continuous scraping slows the car a little and scuffs it
    if (sp > 2) {
      this.scrape = Math.min(20, sp);
      const k = 1 - 0.25 * dt * H.wall;
      this.vel.x *= k; this.vel.z *= k;
      if (sp > 8 && !this.wrecked && !this.invulnerable) { this.health = Math.max(0.02, this.health - dt * 0.004 * this.damageScale); this.damage.setHealth(this.health); }
      if (Math.random() < 0.35) {
        this.events.push({
          type: 'scrape', point: new THREE.Vector3(this.pos.x + nx * ext, this.pos.y + 0.35, this.pos.z + nz * ext), speed: sp,
          normal: new THREE.Vector3(-nx, 0, -nz), dir: new THREE.Vector3(this.vel.x / sp, 0, this.vel.z / sp), color: this.model?.paint?.color, // scuffs + paint transfer on the wall
        });
      }
    }
  }

  // Per-frame: ground following, body dynamics and model sync.
  updateVisual(dt) {
    const T = this.track, B = this.B, model = this.model;
    const sin = Math.sin(this.yaw), cos = Math.cos(this.yaw);
    this.forward.set(sin, 0, cos);
    this.left.set(cos, 0, -sin);
    const hs = [0, 0, 0, 0];
    const tmp = {};
    model.wheels.forEach((w, i) => {
      const wx = this.pos.x + sin * w.z + cos * w.x;
      const wz = this.pos.z + cos * w.z - sin * w.x;
      T.project(wx, wz, this.hint, tmp);
      hs[i] = tmp.height;
      this.contactWheels[i].set(wx, tmp.height, wz);
    });
    const zF = model.zF, zR = model.zR;
    const hF = (hs[0] + hs[1]) / 2, hR = (hs[2] + hs[3]) / 2;
    const hL = (hs[0] + hs[2]) / 2, hRt = (hs[1] + hs[3]) / 2;
    const y0 = hR + ((hF - hR) * (0 - zR)) / (zF - zR);
    this.pos.y = y0;
    const gPitch = -Math.atan2(hF - hR, zF - zR);
    const gRoll = Math.atan2(hL - hRt, B.track);
    model.root.position.set(this.pos.x, y0, this.pos.z);
    model.root.rotation.set(gPitch, this.yaw, gRoll);

    if (dt > 0) {
      const ride = model.ride || {};
      const tp = clamp(-this.longAcc * 0.0075 * (ride.pitch ?? 1), -0.09, 0.09) + (this.nitroActive ? -0.012 : 0);
      const tr = clamp(this.latAcc * 0.0075 * (ride.roll ?? 1), -0.1, 0.1);
      const k = 160 * (ride.k ?? 1), cdmp = 16 * (ride.c ?? 1);
      this.pitchVel += (k * (tp - this.pitch) - cdmp * this.pitchVel) * dt;
      this.rollVel += (k * 0.9 * (tr - this.roll) - cdmp * 0.9 * this.rollVel) * dt;
      this.pitch += this.pitchVel * dt;
      this.roll += this.rollVel * dt;
      // idle shake, kerb rumble and downforce squat
      const idle = this.speed < 1 ? (Math.random() - 0.5) * 0.0025 * (this.rpm / this.P.idle) : 0;
      const kerb = Math.abs(this.trackInfo.lateral || 0) > T.halfWidth - 1.1 && this.speed > 5 && Math.abs(this.trackInfo.curv || 0) > 1 / 140;
      const rumble = kerb ? (Math.random() - 0.5) * 0.025 : 0;
      this.heave = lerp(this.heave, -Math.min(0.035, this.P.downforce * this.speed * this.speed / 3e5) + rumble * 0.4, clamp(dt * 10, 0, 1));
      for (let i = 0; i < 4; i++) this.susp[i] = lerp(this.susp[i], kerb && ((i % 2 === 0) === (this.trackInfo.lateral < 0)) ? rumble : 0, 0.5);
      this.roll += idle;
      if (kerb && !this.kerb && this.speed > 12) { // kerb strike: wheel side toward the kerb
        const sd = Math.sign(this.trackInfo.lateral || 1), w = 0.8;
        const lx = this.left?.x ?? 0, lz = this.left?.z ?? 0;
        this.events.push({ type: 'kerb', point: new THREE.Vector3(this.pos.x - lx * sd * w, this.pos.y + 0.1, this.pos.z - lz * sd * w), speed: this.speed });
      }
      this.kerb = kerb;
    }
    model.apply({
      steer: this.steer,
      wheelRot: this.wheelRot,
      susp: this.susp,
      pitch: this.pitch,
      roll: this.roll,
      heave: this.heave,
      brake: this.gear === -1 ? this.controls.throttle : this.controls.brake,
      reverse: this.gear === -1,
      discHeat: this.discHeat,
      lightsOn: this.lightsOn,
      // extra state for detailed models (gauges, driver, part dynamics)
      dt,
      speed: this.speed,
      rpm: this.rpm,
      gear: this.gear,
      throttle: this.controls.throttle,
      brakePedal: this.controls.brake,
      handbrake: this.controls.handbrake,
      longAcc: this.longAcc,
      latAcc: this.latAcc,
      wrecked: this.wrecked,
      health: this.health,
    });
  }

  worldPoint(local, out = new THREE.Vector3()) {
    return out.copy(local).applyMatrix4(this.model.body.matrixWorld);
  }

  dispose() { this.model.dispose(); }
}

// Car-to-car collisions: each car is approximated by three circles along its length.
export function resolveCarCollisions(cars, events) {
  const circles = (c) => {
    const f = c.forward, r = c.halfW * 0.98, o = c.halfL - r;
    return [
      [c.pos.x + f.x * o, c.pos.z + f.z * o],
      [c.pos.x, c.pos.z],
      [c.pos.x - f.x * o, c.pos.z - f.z * o],
    ].map(([x, z]) => ({ x, z, r }));
  };
  for (let i = 0; i < cars.length; i++) {
    for (let j = i + 1; j < cars.length; j++) {
      const A = cars[i], Bc = cars[j];
      if (Math.abs(A.pos.y - Bc.pos.y) > 2.2) continue; // different road levels
      const dx0 = Bc.pos.x - A.pos.x, dz0 = Bc.pos.z - A.pos.z;
      if (dx0 * dx0 + dz0 * dz0 > (A.radius + Bc.radius) ** 2) continue;
      A.forward.set(Math.sin(A.yaw), 0, Math.cos(A.yaw));
      Bc.forward.set(Math.sin(Bc.yaw), 0, Math.cos(Bc.yaw));
      const ca = circles(A), cb = circles(Bc);
      let best = null;
      for (const p of ca) for (const q of cb) {
        const dx = q.x - p.x, dz = q.z - p.z;
        const dist = Math.hypot(dx, dz);
        const pen = p.r + q.r - dist;
        if (pen > 0 && (!best || pen > best.pen)) best = { pen, nx: dist > 1e-4 ? dx / dist : 1, nz: dist > 1e-4 ? dz / dist : 0, px: (p.x + q.x) / 2, pz: (p.z + q.z) / 2 };
      }
      if (!best) continue;
      const mA = A.P.mass, mB = Bc.P.mass;
      const { nx, nz, pen, px, pz } = best;
      const tot = mA + mB;
      A.pos.x -= nx * pen * (mB / tot); A.pos.z -= nz * pen * (mB / tot);
      Bc.pos.x += nx * pen * (mA / tot); Bc.pos.z += nz * pen * (mA / tot);
      // impulse with angular terms
      const rAx = px - A.pos.x, rAz = pz - A.pos.z, rBx = px - Bc.pos.x, rBz = pz - Bc.pos.z;
      const vAx = A.vel.x + A.yawRate * rAz, vAz = A.vel.z - A.yawRate * rAx;
      const vBx = Bc.vel.x + Bc.yawRate * rBz, vBz = Bc.vel.z - Bc.yawRate * rBx;
      const vn = (vBx - vAx) * nx + (vBz - vAz) * nz;
      if (vn >= 0) continue;
      const crA = rAz * nx - rAx * nz, crB = rBz * nx - rBx * nz;
      const e = 0.3;
      const jImp = (-(1 + e) * vn) / (1 / mA + 1 / mB + (crA * crA) / A.I + (crB * crB) / Bc.I);
      A.vel.x -= (jImp * nx) / mA; A.vel.z -= (jImp * nz) / mA;
      Bc.vel.x += (jImp * nx) / mB; Bc.vel.z += (jImp * nz) / mB;
      A.yawRate -= (jImp * crA) / A.I * 0.6;
      Bc.yawRate += (jImp * crB) / Bc.I * 0.6;
      if (-vn > 1) {
        const p = new THREE.Vector3(px, (A.pos.y + Bc.pos.y) / 2 + 0.5, pz);
        events.push({ type: 'carHit', strength: -vn, point: p, a: A, b: Bc });
        // police rams hurt the player less (a chase should be survivable)
        A.takeDamage(-vn * (A.isPlayer && Bc.isPolice ? 0.4 : 0.8), p);
        Bc.takeDamage(-vn * (Bc.isPlayer && A.isPolice ? 0.4 : 0.8), p);
        A.rollVel += (Math.random() - 0.5) * -vn * 0.02;
        Bc.rollVel += (Math.random() - 0.5) * -vn * 0.02;
      }
    }
  }
}
