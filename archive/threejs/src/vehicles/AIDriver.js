// AI racer: pure-pursuit steering on a dynamic racing line, curvature-based
// speed planning, overtaking, nitro usage, rubber-banding and stuck recovery.
const G = 9.81;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;

export class AIDriver {
  // place(v, s, lateral): optional custom reset used by stuck recovery
  constructor(vehicle, track, { skill = 1, aggression = 0.5, laneBias = 0, place = null } = {}) {
    this.v = vehicle;
    this.track = track;
    this.place = place;
    this.skill = skill;
    this.baseSkill = skill;
    this.aggression = aggression;
    this.laneBias = laneBias;
    this.targetLat = 0;
    this.stuckTimer = 0;
    this.reverseTimer = 0;
    this.overtakeSide = 0;
    this.mistakeTimer = 3 + Math.random() * 10;
    this.wobble = 0;
  }

  update(dt, cars, ctx) {
    const v = this.v, T = this.track, info = v.routeInfo || v.trackInfo, c = v.controls;
    if (info.s === undefined) return;
    const s = info.s, speed = v.speed, L = T.length;

    // rubber banding relative to the player
    if (ctx.player && ctx.player !== v) {
      let gap = (v.progress || 0) - (ctx.player.progress || 0);
      const band = clamp(-gap / 400, -1, 1);
      this.skill = this.baseSkill * (1 + band * (band > 0 ? 0.07 : 0.05));
    }

    // occasional small mistakes for humanity
    this.mistakeTimer -= dt;
    if (this.mistakeTimer < 0) { this.wobble = (Math.random() - 0.5) * 0.25 * (1.1 - this.skill); this.mistakeTimer = 6 + Math.random() * 14; }
    this.wobble *= 1 - dt * 1.5;

    const look = 9 + speed * 0.5;
    const curvAhead = T.curvatureAt(s + look * 1.6) * 0.6 + T.curvatureAt(s + look * 0.8) * 0.4;
    let ideal = clamp(-curvAhead * 650, -1, 1) * (T.halfWidth - 2.3) + this.laneBias;

    // traffic: overtake slower cars ahead, hold line otherwise
    let blocked = false;
    for (const o of cars) {
      const oi = o.routeInfo || o.trackInfo;
      if (o === v || oi.s === undefined) continue;
      let ds = oi.s - s;
      if (ds > L / 2) ds -= L; else if (ds < -L / 2) ds += L;
      if (ds > 0 && ds < 22 + speed * 0.3) {
        const dl = oi.lateral - this.targetLat;
        if (Math.abs(dl) < 3.4 && o.speed < speed + 3) {
          if (!this.overtakeSide) this.overtakeSide = oi.lateral > 0 ? -1 : 1;
          ideal = clamp(oi.lateral + this.overtakeSide * 4.2, -(T.halfWidth - 1.5), T.halfWidth - 1.5);
          if (ds < 9 && Math.abs(dl) < 2.4) blocked = true;
        }
      }
    }
    if (!blocked && Math.random() < dt * 0.3) this.overtakeSide = 0;
    this.targetLat = lerp(this.targetLat, clamp(ideal, -(T.halfWidth - 1.4), T.halfWidth - 1.4), clamp(dt * 1.3, 0, 1));

    // Stanley-style lateral control: heading error + cross-track error + curvature
    // feed-forward + yaw-rate damping. Body heading gives natural counter-steer in slides.
    const preview = s + 2 + speed * 0.28;
    let headErr = T.yawAt(preview) - v.yaw;
    while (headErr > Math.PI) headErr -= Math.PI * 2;
    while (headErr < -Math.PI) headErr += Math.PI * 2;
    const kPath = T.curvatureAt(preview);
    const e = info.lateral - this.targetLat; // >0: car is right of its line -> steer left
    const vs = Math.max(speed, 1);
    let delta = headErr + Math.atan((1.4 * e) / (vs + 3)) + Math.atan(v.B.wheelbase * kPath) - 0.06 * (v.yawRate - vs * kPath);
    if (v.vF < -0.5) delta = -delta;
    const limit = v.P.steerMax * lerp(1, 0.2, clamp((speed - 4) / 62, 0, 1));
    const steer = clamp(delta / limit, -1, 1) + this.wobble;

    // speed planning
    const decel = 8.5 * this.skill;
    const mu = v.P.grip * 0.94 * this.skill;
    const kd = (mu * v.P.downforce) / v.P.mass;
    let targetSpeed = 120;
    const brakeDist = (speed * speed) / (2 * decel) + 35;
    for (let d = 0; d < brakeDist; d += 4) {
      const k = Math.abs(T.curvatureAt(s + d)) * (T.cornerFactor ?? 0.82);
      const denom = k - kd;
      const vmax = denom <= 1e-5 ? 120 : Math.sqrt((mu * G) / denom);
      const allowed = Math.sqrt(vmax * vmax + 2 * decel * Math.max(0, d - 6));
      if (allowed < targetSpeed) targetSpeed = allowed;
    }
    if (blocked) targetSpeed = Math.min(targetSpeed, speed - 2);

    let throttle = 0, brake = 0;
    if (speed < targetSpeed - 1) throttle = 1;
    else if (speed > targetSpeed + 1.5) brake = clamp((speed - targetSpeed) / 6, 0.2, 1);
    else throttle = 0.45;
    // traction management out of slow corners
    if (Math.abs(v.beta || 0) > 0.2) throttle *= 0.6;

    // nitro on straights
    let straight = true;
    for (let d = 0; d < 160; d += 20) if (Math.abs(T.curvatureAt(s + d)) > 1 / 260) { straight = false; break; }
    const nitro = straight && speed > 22 && v.nitro > 0.25 && throttle > 0.9 && Math.random() < 0.6 + this.aggression * 0.4;

    // stuck recovery
    if (ctx.racing && speed < 1.5 && this.reverseTimer <= 0) this.stuckTimer += dt; else this.stuckTimer = Math.max(0, this.stuckTimer - dt);
    if (this.stuckTimer > 2.2) { this.reverseTimer = 1.3; this.stuckTimer = 0; this.stuckCount = (this.stuckCount || 0) + 1; }
    if (this.stuckCount > 2) { this.stuckCount = 0; if (this.place) this.place(v, s, this.targetLat); else v.placeAt(s, this.targetLat); return; }
    if (this.reverseTimer > 0) {
      this.reverseTimer -= dt;
      c.throttle = 0; c.brake = 1; c.steer = -Math.sign(steer) || 1; c.handbrake = false; c.nitro = false;
      return;
    }
    if (speed > 6) this.stuckCount = 0;

    c.throttle = throttle; c.brake = brake; c.steer = clamp(steer, -1, 1); c.handbrake = false; c.nitro = nitro;
  }
}
