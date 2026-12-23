import * as THREE from 'three';

const lerpAngle = (a, b, t) => {
  let d = b - a;
  while (d > Math.PI) d -= Math.PI * 2;
  while (d < -Math.PI) d += Math.PI * 2;
  return a + d * t;
};

export const CAMERA_MODES = ['Chase', 'Far chase', 'Hood', 'Bumper'];

export class CameraRig {
  constructor(camera) {
    this.camera = camera;
    this.mode = 0;
    this.camYaw = 0;
    this.pos = new THREE.Vector3();
    this.look = new THREE.Vector3();
    this.fov = 62;
    this.shake = 0;
    this.noise = new THREE.Vector3();
    this.orbit = 0;
    this.tmp = new THREE.Vector3();
  }

  cycle() { this.mode = (this.mode + 1) % CAMERA_MODES.length; }

  addShake(a) { this.shake = Math.min(1.2, this.shake + a); }

  snap(v) {
    this.camYaw = v.yaw;
    this._chaseTarget(v, 1, this.pos, this.look);
    this.camera.position.copy(this.pos);
    this.camera.lookAt(this.look);
  }

  _chaseTarget(v, far, outPos, outLook, back = false) {
    const dist = (far > 1 ? 8.6 : 5.7) + v.speed * 0.018;
    const h = (far > 1 ? 2.7 : 1.8) + v.speed * 0.003;
    const yaw = this.camYaw + (back ? Math.PI : 0);
    outPos.set(v.pos.x - Math.sin(yaw) * dist, v.pos.y + h, v.pos.z - Math.cos(yaw) * dist);
    outLook.set(v.pos.x + Math.sin(yaw) * 3, v.pos.y + 0.95, v.pos.z + Math.cos(yaw) * 3);
  }

  // cinematic orbit used for intro/finish
  updateOrbit(dt, v, radius = 9, height = 2.4) {
    this.orbit += dt * 0.35;
    const a = v.yaw + Math.PI * 0.8 + this.orbit;
    this.camera.position.set(v.pos.x + Math.sin(a) * radius, v.pos.y + height, v.pos.z + Math.cos(a) * radius);
    this.camera.lookAt(v.pos.x, v.pos.y + 0.8, v.pos.z);
    this.fov += (55 - this.fov) * Math.min(1, dt * 3);
    this.camera.fov = this.fov;
    this.camera.updateProjectionMatrix();
    this.camYaw = v.yaw;
    this._chaseTarget(v, 1, this.pos, this.look);
  }

  update(dt, v, { lookBack = false } = {}) {
    const cam = this.camera;
    const mode = CAMERA_MODES[this.mode];
    // yaw lag: swing out during drifts
    const velYaw = v.speed > 4 && v.vF > 0 ? Math.atan2(v.vel.x, v.vel.z) : v.yaw;
    const targetYaw = lerpAngle(v.yaw, velYaw, 0.35);
    this.camYaw = lerpAngle(this.camYaw, targetYaw, Math.min(1, dt * (mode === 'Far chase' ? 3.2 : 4.2)));

    const speedK = Math.min(1, v.speed / 85);
    this.shake = Math.max(0, this.shake - dt * 2.5);
    const amp = speedK * speedK * 0.025 + this.shake * 0.12 + (v.nitroActive ? 0.012 : 0) + (v.kerb ? 0.02 : 0);
    this.noise.set((Math.random() - 0.5) * amp, (Math.random() - 0.5) * amp, (Math.random() - 0.5) * amp);

    if (mode === 'Chase' || mode === 'Far chase') {
      this._chaseTarget(v, mode === 'Far chase' ? 2 : 1, this.tmp, this.look, lookBack);
      if (lookBack) this.pos.copy(this.tmp);
      else this.pos.lerp(this.tmp, Math.min(1, dt * 12));
      // keep above the road
      this.pos.y = Math.max(this.pos.y, v.pos.y + 0.6);
      cam.position.copy(this.pos).add(this.noise);
      cam.lookAt(this.look);
    } else {
      const m = v.model;
      v.model.body.updateMatrixWorld();
      const B = v.B;
      const local = mode === 'Hood'
        ? new THREE.Vector3(0, m.roofY(B.uWB) + 0.24, m.zOf(B.uWB) - 0.05)
        : new THREE.Vector3(0, 0.5, m.L / 2 + 0.05);
      const p = local.clone().applyMatrix4(m.body.matrixWorld);
      const fwd = local.clone().add(new THREE.Vector3(0, -0.02, lookBack ? -10 : 10)).applyMatrix4(m.body.matrixWorld);
      cam.position.copy(p).addScaledVector(this.noise, 0.5);
      cam.lookAt(fwd);
      this.pos.copy(p);
    }
    const targetFov = (mode === 'Hood' || mode === 'Bumper' ? 66 : 60) + speedK * 26 + (v.nitroActive ? 8 : 0);
    this.fov += (targetFov - this.fov) * Math.min(1, dt * 3);
    cam.fov = this.fov;
    cam.updateProjectionMatrix();
  }
}
