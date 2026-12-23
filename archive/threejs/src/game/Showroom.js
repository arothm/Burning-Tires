import * as THREE from 'three';
import { PMREMGenerator, MeshStandardNodeMaterial } from 'three/webgpu';
import { reflector, positionWorld, mx_noise_float, vec3, float, mix } from 'three/tsl';
import { viewport } from '../core/viewport.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import { createCarModel } from '../vehicles/createCarModel.js';
import { SHADOW_LAYER } from '../vehicles/CarModel.js';
import { RIMS, getCar } from '../vehicles/specs.js';
import { DamageModel } from '../vehicles/Damage.js';
import { radialSprite } from '../core/textures.js';

// Garage / showroom scene used behind the main menu.
export class Showroom {
  constructor(engine) {
    this.engine = engine;
    const scene = (this.scene = new THREE.Scene());
    scene.background = new THREE.Color(0x050506);
    scene.fog = new THREE.Fog(0x050506, 14, 40);
    this.camera = new THREE.PerspectiveCamera(38, viewport.aspect, 0.1, 200);

    const pmrem = new PMREMGenerator(engine.renderer);
    this.env = pmrem.fromScene(new RoomEnvironment(), 0.03).texture;
    pmrem.dispose();
    scene.environment = this.env;
    scene.environmentIntensity = 0.75;

    // polished floor: a dark lacquered surface with a planar mirror reflection
    // (TSL reflector node, half resolution), roughness broken up by fine polish swirls
    const refl = reflector({ resolutionScale: 0.5 });
    refl.target.rotateX(-Math.PI / 2);
    scene.add(refl.target);
    const floorMat = new MeshStandardNodeMaterial({ color: 0x0b0b0d, roughness: 0.55, metalness: 0.2 });
    const p = positionWorld.xz;
    const swirl = mx_noise_float(vec3(p.mul(1.7), 0)).mul(0.5).add(0.5);
    floorMat.roughnessNode = mix(float(0.42), float(0.62), swirl);
    // the mirror shows through the lacquer (≈ the old 14% overlay over a 0x8a8a8a mirror), fainter where rougher
    floorMat.emissiveNode = refl.rgb.mul(float(0.085).mul(float(1.2).sub(swirl.mul(0.4))));
    const floor = new THREE.Mesh(new THREE.CircleGeometry(30, 64), floorMat);
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    scene.add(floor);

    // turntable
    const tt = new THREE.Mesh(new THREE.CylinderGeometry(3.4, 3.5, 0.08, 96), new THREE.MeshStandardMaterial({ color: 0x1a1a1d, metalness: 0.15, roughness: 0.75 }));
    tt.position.y = 0.04; tt.receiveShadow = true;
    scene.add(tt);
    this.turntable = new THREE.Group();
    this.turntable.position.y = 0.08;
    scene.add(this.turntable);
    const ring = new THREE.Mesh(new THREE.TorusGeometry(3.45, 0.025, 8, 128), new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 0.35, 0.08).multiplyScalar(1.6) }));
    ring.rotation.x = Math.PI / 2; ring.position.y = 0.08;
    scene.add(ring);

    // light strips overhead (visible highlights on paint)
    const stripMat = new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 1, 1).multiplyScalar(4) });
    for (let k = -1; k <= 1; k++) {
      const s = new THREE.Mesh(new THREE.BoxGeometry(0.25, 0.05, 9), stripMat);
      s.position.set(k * 2.2, 6, 0);
      scene.add(s);
    }
    // back wall panels
    const wallMat = new THREE.MeshStandardMaterial({ color: 0x0c0c0e, roughness: 0.8 });
    for (let k = 0; k < 14; k++) {
      const a = (k / 14) * Math.PI * 2;
      const panel = new THREE.Mesh(new THREE.BoxGeometry(5.6, 9, 0.3), wallMat);
      panel.position.set(Math.cos(a) * 18, 4.5, Math.sin(a) * 18);
      panel.lookAt(0, 4.5, 0);
      scene.add(panel);
      const led = new THREE.Mesh(new THREE.BoxGeometry(0.06, 7, 0.06), new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 0.4, 0.1).multiplyScalar(2.5) }));
      led.position.set(Math.cos(a + 0.2) * 17.7, 4.5, Math.sin(a + 0.2) * 17.7);
      scene.add(led);
    }

    const key = new THREE.SpotLight(0xffffff, 45, 30, 0.55, 0.6, 1.4);
    key.position.set(4, 8, 5);
    key.castShadow = true;
    key.shadow.mapSize.set(2048, 2048);
    key.shadow.bias = -0.0002;
    key.shadow.camera.layers.enable(SHADOW_LAYER); // car LOD1 shadow proxies
    scene.add(key, key.target);
    const rim = new THREE.SpotLight(0xffb070, 50, 30, 0.6, 0.7, 1.4);
    rim.position.set(-6, 5, -6);
    scene.add(rim, rim.target);
    const fill = new THREE.SpotLight(0x88aaff, 25, 30, 0.7, 0.8, 1.4);
    fill.position.set(-5, 3, 6);
    scene.add(fill, fill.target);
    scene.add(new THREE.HemisphereLight(0x8899aa, 0x111111, 0.3));

    // floor glow under the car
    const glow = new THREE.Mesh(new THREE.PlaneGeometry(9, 9), new THREE.MeshBasicMaterial({
      map: radialSprite('studio', [[0, 'rgba(255,120,40,0.12)'], [1, 'rgba(255,80,0,0)']]),
      transparent: true, depthWrite: false, blending: THREE.AdditiveBlending,
    }));
    glow.rotation.x = -Math.PI / 2; glow.position.y = 0.085;
    scene.add(glow);

    this.yaw = 0.7; this.pitch = 0.16; this.dist = 8.2;
    this.autoRotate = true;
    this.t = 0;
    this._bindMouse();
  }

  _bindMouse() {
    const el = this.engine.renderer.domElement;
    let drag = false, lx = 0, ly = 0;
    el.addEventListener('pointerdown', (e) => { if (!this.active) return; drag = true; lx = e.clientX; ly = e.clientY; this.autoRotate = false; });
    window.addEventListener('pointerup', () => { drag = false; clearTimeout(this.rt); this.rt = setTimeout(() => (this.autoRotate = true), 4000); });
    window.addEventListener('pointermove', (e) => {
      if (!drag || !this.active) return;
      this.yaw -= (e.clientX - lx) * 0.006;
      this.pitch = Math.max(0.02, Math.min(0.7, this.pitch + (e.clientY - ly) * 0.004));
      lx = e.clientX; ly = e.clientY;
    });
    el.addEventListener('wheel', (e) => { if (!this.active) return; this.dist = Math.max(5, Math.min(13, this.dist + e.deltaY * 0.004)); }, { passive: true });
  }

  setCar(spec, s) {
    if (this.model) { this.turntable.remove(this.model.root); this.model.dispose(); }
    this.model = createCarModel(spec, {
      color: s.color, rimColor: RIMS[s.rim] || s.rim, caliperColor: s.caliper, underglow: s.underglow, helmet: '#ff4d1a',
    });
    this.damage = new DamageModel(this.model);
    if (s.dents?.length) this.damage.restore(s.dents);
    this.damage.setHealth(s.health ?? 1);
    this.turntable.add(this.model.root);
    this.spec = spec;
  }

  // a career car, with its paint, wheels and damage
  setOwned(owned) { this.setCar(getCar(owned.id), owned); }

  setPaint(c) {
    if (!this.model) return;
    this.damage.setPaintColor(c);
    this.damage.setHealth(this.damage.health ?? 1);
  }

  update(dt) {
    this.t += dt;
    if (this.autoRotate) this.yaw += dt * 0.18;
    const c = this.camera;
    const target = new THREE.Vector3(0, 0.55, 0);
    c.position.set(Math.sin(this.yaw) * Math.cos(this.pitch) * this.dist, 0.55 + Math.sin(this.pitch) * this.dist, Math.cos(this.yaw) * Math.cos(this.pitch) * this.dist);
    c.lookAt(target);
    if (this.model) {
      // idle animation: slow steering sweep, engine shake, lights on
      const steer = Math.sin(this.t * 0.6) * 0.35;
      this.model.apply({
        steer, wheelRot: [0, 0, 0, 0], susp: [0, 0, 0, 0],
        pitch: 0, roll: Math.sin(this.t * 31) * 0.0008, heave: 0, brake: 0.0, reverse: false, discHeat: 0, lightsOn: false,
      });
    }
  }
}
