// People walking around the sidewalks: instanced figures animated from baked clips
// (see people.js). Each person runs a small state machine (walk, stop to idle or look at a
// phone, and when a car comes close: jump away, then run a few steps) and blends clips.
import * as THREE from 'three';
import { Crowd, randomLook, CLIP, STRIDE, DUR, MASK, SHIRTS, SKINS } from './people.js';

export { SHIRTS, SKINS };
export { figureGeometries, walkMaterial } from './people.js';

// clip phase speed (cycles per second); walking/running follow the ground speed so feet stay planted
export function clipRate(clip, speed, scale = 1) {
  if (clip === CLIP.walk) return speed / (STRIDE.walk * scale);
  if (clip === CLIP.run) return speed / (STRIDE.run * scale);
  if (clip === CLIP.idle) return 1 / DUR.idle;
  if (clip === CLIP.phone) return 1 / DUR.phone;
  return 1 / DUR.jump;
}

// animation state for one person: two clips (previous → current) and a blend weight
export function animState(clip = CLIP.walk) { return { prev: clip, cur: clip, phPrev: Math.random(), phCur: Math.random(), w: 1 }; }
export function animStep(a, target, dt, speed, scale) {
  if (target !== a.cur) {
    const gait = (c) => c === CLIP.walk || c === CLIP.run;
    a.prev = a.cur; a.phPrev = a.phCur; a.cur = target; a.w = 0;
    // keep the stride phase when switching between walking and running
    a.phCur = target === CLIP.jump ? 0 : gait(target) && gait(a.prev) ? a.phPrev : Math.random();
  }
  a.w = Math.min(1, a.w + dt / (a.cur === CLIP.jump ? 0.08 : 0.3));
  a.phPrev += clipRate(a.prev, Math.max(speed, 0.6), scale) * dt;
  a.phCur += clipRate(a.cur, speed, scale) * dt;
  if (a.cur === CLIP.jump) a.phCur = Math.min(a.phCur, 1);
  if (a.prev === CLIP.jump) a.phPrev = Math.min(a.phPrev, 1);
}

export class Pedestrians {
  constructor(world, count = 160) {
    this.world = world;
    this.count = count;
    this.time = { value: 0 };
    this.crowd = new Crowd(count, this.time);
    this.group = this.crowd.group;
    this.peds = [];
  }

  // sidewalk loop of a block (rectangle inset from the curb)
  _loop(b) {
    const inset = b.park ? 1.5 : 3.3;
    const x0 = b.x0 + inset, x1 = b.x1 - inset, z0 = b.z0 + inset, z1 = b.z1 - inset;
    return { x0, x1, z0, z1, len: 2 * (x1 - x0) + 2 * (z1 - z0) };
  }

  _pos(p) {
    const L = p.loop, w = L.x1 - L.x0, d = L.z1 - L.z0;
    let t = ((p.t % L.len) + L.len) % L.len;
    if (t < w) return [L.x0 + t, L.z0, Math.PI / 2];
    t -= w; if (t < d) return [L.x1, L.z0 + t, 0];
    t -= d; if (t < w) return [L.x1 - t, L.z1, -Math.PI / 2];
    t -= w; return [L.x0, L.z1 - t, Math.PI];
  }

  _spawn(p, near, min, max) {
    const blocks = this.landBlocks || (this.landBlocks = this.world.blocks.filter((b) => !b.water));
    for (let k = 0; k < 30; k++) {
      const b = blocks[Math.floor(Math.random() * blocks.length)];
      const d = Math.hypot(b.cx - near.x, b.cz - near.z);
      if (d < min || d > max) continue;
      p.block = b; p.loop = this._loop(b);
      p.t = Math.random() * p.loop.len;
      p.dir = Math.random() < 0.5 ? 1 : -1;
      p.look = randomLook();
      p.base = (1.1 + Math.random() * 0.6) * (p.look.scale < 0.8 ? 0.85 : 1);
      p.speed = p.base;
      p.lane = (Math.random() - 0.5) * 1.2;         // spread across the sidewalk width
      p.pause = 0; p.pauseClip = CLIP.idle;
      p.react = 0; p.run = 0; p.cool = 0; p.offX = 0; p.offZ = 0; p.jumpYaw = 0; p.jx = 0; p.jz = 0;
      p.anim = animState(CLIP.walk);
      p.active = true;
      return;
    }
    p.active = false;
  }

  // reaction hook: a car close by and moving: leap away from it, then run off along the sidewalk
  react(p, fromX, fromZ) {
    let ax = p.x - fromX, az = p.z - fromZ;
    const l = Math.hypot(ax, az) || 1; ax /= l; az /= l;
    p.react = DUR.jump; p.pause = 0; p.speed *= 0.3;
    p.jumpYaw = Math.atan2(-az, ax); // the jump clip leaps toward local +X
    p.jx = ax; p.jz = az;
  }

  update(dt, player) {
    this.time.value += dt;
    const P = player.pos, carSpeed = Math.abs(player.speed || 0);
    while (this.peds.length < this.count) { const p = {}; this.peds.push(p); this._spawn(p, P, 0, 260); }
    const C = this.crowd;
    C.begin(P);
    for (let i = 0; i < this.peds.length; i++) {
      const p = this.peds[i];
      if (!p.active || Math.hypot(p.block.cx - P.x, p.block.cz - P.z) > 330) this._spawn(p, P, 160, 300);
      if (!p.active) continue;
      const [lx, lz, yaw0] = this._pos(p);
      const nx = Math.cos(yaw0), nz = -Math.sin(yaw0);
      p.x = lx + nx * p.lane + p.offX; p.z = lz + nz * p.lane + p.offZ;
      p.cool = Math.max(0, p.cool - dt);
      if (!p.react && !p.cool && carSpeed > 3 && Math.hypot(p.x - P.x, p.z - P.z) < 5 + carSpeed * 0.18) this.react(p, P.x, P.z);
      let target, speedNow;
      if (p.react > 0) {
        p.react -= dt; target = CLIP.jump; speedNow = 0;
        if (p.react <= 0) { // landed: move the person to where the leap ended, then run
          const s = 0.85 * p.look.scale;
          p.offX += p.jx * s; p.offZ += p.jz * s;
          p.react = 0; p.run = 2.5 + Math.random(); p.cool = 6;
          p.dir = Math.sin(yaw0) * p.jx + Math.cos(yaw0) * p.jz >= 0 ? 1 : -1;
          p.anim.prev = p.anim.cur = target = CLIP.run; p.anim.w = 1; // the jump's offset is now in the position
          speedNow = 3.6;
        }
      } else if (p.run > 0) { p.run -= dt; target = CLIP.run; speedNow = 3.6; }
      else {
        // occasional stops: stand and look around, or check a phone
        if (p.pause > 0) p.pause -= dt;
        else if (Math.random() < dt * 0.02) { p.pause = 3 + Math.random() * 5; p.pauseClip = p.look.mask & MASK.phone ? CLIP.phone : CLIP.idle; }
        target = p.pause > 0 ? p.pauseClip : CLIP.walk;
        speedNow = p.pause > 0 ? 0 : p.base;
      }
      // drift back onto the sidewalk line after a leap
      const k = 1 - Math.min(1, dt * 0.3); p.offX *= k; p.offZ *= k;
      p.speed += (speedNow - p.speed) * Math.min(1, dt * (target === CLIP.run ? 5 : 3));
      p.t += p.speed * p.dir * dt;
      animStep(p.anim, target, dt, p.speed, p.look.scale);
      const yaw = target === CLIP.jump ? p.jumpYaw : yaw0 + (p.dir < 0 ? Math.PI : 0);
      const A = p.anim;
      C.add({ x: p.x, y: 0.16, z: p.z, yaw, look: p.look, clipA: A.prev, phA: A.phPrev, clipB: A.cur, phB: A.phCur, w: A.w });
    }
    C.end();
  }

  dispose() { this.crowd.dispose(); }
}
