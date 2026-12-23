import * as THREE from 'three';
import { PMREMGenerator, MeshBasicNodeMaterial } from 'three/webgpu';
import { mix, clamp as tclamp, normalize, positionLocal } from 'three/tsl';
import { U } from '../../core/nodeMat.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import { markReflective } from '../../core/TracedLighting.js';
import { CARS } from '../../vehicles/specs.js';
import { SHADOW_LAYER } from '../../vehicles/CarModel.js';
import { Effects } from '../../fx/Effects.js';
import { PROP_TIME } from '../../world/props.js';
import { CarExhibit } from './CarExhibit.js';
import { viewport } from '../../core/viewport.js';
import {
  WheelExhibit, GantryExhibit, LampExhibit, BillboardExhibit, TreeExhibit,
  TrackSectionExhibit, GrandstandExhibit, BuildingExhibit,
} from './PropExhibits.js';
import {
  TrafficCarExhibit, PoliceExhibit, PedestrianExhibit, EffectsExhibit, RiverExhibit, SkywayExhibit,
  ParkExhibit, MarkerExhibit, RaceFurnitureExhibit,
} from './WorldExhibits.js';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// Every model in the game, grouped for the catalog list.
export const ENTRIES = [
  ...CARS.map((c) => ({ id: `car-${c.id}`, group: `Cars · Tier ${c.tier}`, name: c.name, sub: c.class, make: (ctx) => new CarExhibit(ctx, c) })),
  {
    id: 'wheel', group: 'Car parts', name: 'Wheel & brake assembly', sub: 'Tyre · rim · disc · caliper',
    variants: ['pico', 'saber', 'ronin', 'kestrel', 'spectre'].map((id) => CARS.find((c) => c.id === id)).map((c) => ({ label: c.name, make: (ctx) => new WheelExhibit(ctx, c) })),
  },
  { id: 'gantry', group: 'Track & city', name: 'Start gantry', sub: 'Start lights · banners', make: (ctx) => new GantryExhibit(ctx) },
  { id: 'section', group: 'Track & city', name: 'Track section', sub: 'Road · kerbs · barriers · fence', make: (ctx) => new TrackSectionExhibit(ctx) },
  { id: 'grandstand', group: 'Track & city', name: 'Grandstand', sub: 'Seating · roof · crowd', make: (ctx) => new GrandstandExhibit(ctx) },
  { id: 'lamp', group: 'Track & city', name: 'Street lamp', sub: 'Pole · lantern · light pool', make: (ctx) => new LampExhibit(ctx) },
  { id: 'billboard', group: 'Track & city', name: 'Billboard', sub: 'Backlit advert hoarding', make: (ctx) => new BillboardExhibit(ctx) },
  {
    id: 'tree', group: 'Terrain & nature', name: 'Street tree', sub: 'Trunk · leaf clumps',
    variants: [1, 2, 3].map((s) => ({ label: `Tree ${String.fromCharCode(64 + s)}`, make: (ctx) => new TreeExhibit(ctx, s) })),
  },
  {
    id: 'building', group: 'Track & city', name: 'City building', sub: 'Procedural facades',
    variants: ['Glass tower', 'Office block', 'Brick walk-up', 'Modern'].map((label, i) => ({ label, make: (ctx) => new BuildingExhibit(ctx, i) })),
  },
  { id: 'river', group: 'Track & city', name: 'River & bridges', sub: 'Arch bridge · girder bridge · quays · water', make: (ctx) => new RiverExhibit(ctx) },
  { id: 'skyway', group: 'Track & city', name: 'Skyway', sub: 'Ramps · deck · piers · signs', make: (ctx) => new SkywayExhibit(ctx) },
  { id: 'furniture', group: 'Track & city', name: 'Race furniture', sub: 'Barriers · chevrons · start line · grid', make: (ctx) => new RaceFurnitureExhibit(ctx) },
  {
    id: 'marker', group: 'Track & city', name: 'Map markers', sub: 'Ring · light beam · icon',
    variants: [
      { label: 'Garage', make: (ctx) => new MarkerExhibit(ctx, 'garage') },
      { label: 'Dealer', make: (ctx) => new MarkerExhibit(ctx, 'dealer') },
      { label: 'Tuning', make: (ctx) => new MarkerExhibit(ctx, 'tuning') },
      ...['easy', 'medium', 'hard'].map((d) => ({ label: `Race (${d})`, make: (ctx) => new MarkerExhibit(ctx, 'event', d) })),
    ],
  },
  {
    id: 'traffic', group: 'City life', name: 'Traffic car', sub: 'Instanced city traffic',
    variants: ['sedan', 'hatch', 'van', 'pickup', 'taxi'].map((v) => ({ label: v[0].toUpperCase() + v.slice(1), make: (ctx) => new TrafficCarExhibit(ctx, v) })),
  },
  {
    id: 'police', group: 'City life', name: 'Police pursuit unit', sub: 'Light bar · siren',
    variants: ['E', 'D', 'C', 'B', 'A'].map((t) => ({ label: `Tier ${t}`, make: (ctx) => new PoliceExhibit(ctx, t) })),
  },
  {
    id: 'people', group: 'City life', name: 'Pedestrians', sub: 'Baked clips · outfits · LODs',
    variants: [{ label: 'Crowd', make: (ctx) => new PedestrianExhibit(ctx, true) }, { label: 'Single', make: (ctx) => new PedestrianExhibit(ctx, false) }],
  },
  { id: 'effects', group: 'Effects', name: 'Effects lab', sub: 'Smoke · skids · sparks · fire · flames', make: (ctx) => new EffectsExhibit(ctx) },
  { id: 'park', group: 'Terrain & nature', name: 'Park block', sub: 'Grass · trees · sidewalk · street', make: (ctx) => new ParkExhibit(ctx) },
];

const LIGHTING = {
  studio: { hemi: 0.6, key: 2.6, rim: 1.4, env: 0.7, exposure: 1.0, bloom: [0.14, 1.8, 0.4], top: '#2a303b', bottom: '#0c0d10', floor: 0x2b2e34, tint: 0xffffff },
  night: { hemi: 0.12, key: 0.35, rim: 0.0, env: 0.09, exposure: 1.15, bloom: [0.7, 0.86, 0.5], top: '#060912', bottom: '#010102', floor: 0x15171b, tint: 0x70757f },
};

function gridTexture() {
  const c = document.createElement('canvas'); c.width = c.height = 512;
  const g = c.getContext('2d');
  g.fillStyle = '#808080'; g.fillRect(0, 0, 512, 512);
  g.strokeStyle = 'rgba(255,255,255,0.2)'; g.lineWidth = 2;
  for (let i = 0; i <= 10; i++) { const p = i * 51.2; g.beginPath(); g.moveTo(p, 0); g.lineTo(p, 512); g.moveTo(0, p); g.lineTo(512, p); g.stroke(); }
  g.strokeStyle = 'rgba(255,255,255,0.45)'; g.lineWidth = 4;
  g.strokeRect(0, 0, 512, 512);
  const t = new THREE.CanvasTexture(c);
  t.wrapS = t.wrapT = THREE.RepeatWrapping; t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  return t;
}

export class Catalog {
  constructor(app) {
    this.app = app;
    this.engine = app.engine;
    const scene = (this.scene = new THREE.Scene());
    this.camera = new THREE.PerspectiveCamera(40, viewport.aspect, 0.05, 6000);

    const pmrem = new PMREMGenerator(this.engine.renderer);
    this.envRT = pmrem.fromScene(new RoomEnvironment(), 0.04);
    pmrem.dispose();
    scene.environment = this.envRT.texture;

    // gradient backdrop
    // backdrop: vertical gradient on a big inverted sphere (TSL)
    const skyU = U({ top: new THREE.Color(), bottom: new THREE.Color() });
    this.skyMat = new MeshBasicNodeMaterial({ side: THREE.BackSide, depthWrite: false, fog: false });
    this.skyMat.colorNode = mix(skyU.bottom, skyU.top, tclamp(normalize(positionLocal).y.mul(1.6).add(0.15), 0, 1));
    this.skyMat.uniforms = skyU;
    this.sky = new THREE.Mesh(new THREE.SphereGeometry(4000, 32, 16), this.skyMat);
    scene.add(this.sky);

    // infinite-looking floor with a metre grid
    this.grid = gridTexture();
    this.grid.repeat.set(400, 400);
    this.floorMat = new THREE.MeshStandardMaterial({ map: this.grid, roughness: 0.85, metalness: 0.05 });
    markReflective(this.floorMat, 0.2);
    const floor = new THREE.Mesh(new THREE.CircleGeometry(2000, 64), this.floorMat);
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    scene.add(floor);
    scene.fog = new THREE.Fog(0x0c0d10, 100, 600);

    this.hemi = new THREE.HemisphereLight(0xc8d8ff, 0x1a1712, 0.6);
    this.key = new THREE.DirectionalLight(0xffffff, 2.6);
    this.key.castShadow = true;
    this.key.shadow.mapSize.set(2048, 2048);
    this.key.shadow.bias = -0.0004;
    this.key.shadow.normalBias = 0.02;
    this.key.shadow.camera.layers.enable(SHADOW_LAYER); // car LOD1 shadow proxies
    this.rim = new THREE.DirectionalLight(0xffc89a, 1.4);
    scene.add(this.hemi, this.key, this.key.target, this.rim, this.rim.target);

    this.effects = new Effects(scene);
    this.ctx = { effects: this.effects, audio: app.audio, engine: app.engine, camera: this.camera, lighting: 'studio', muted: false, refreshStats: () => this.refreshStats() };
    this.statsVersion = 0;

    // orbit camera state (current values chase the desired ones)
    this.orbit = { yaw: 0.7, pitch: 0.18, dist: 8, target: new THREE.Vector3(0, 0.6, 0) };
    this.cur = { yaw: 0.7, pitch: 0.18, dist: 8, target: new THREE.Vector3(0, 0.6, 0) };
    this.autoRotate = true;
    this.timeScale = 1;
    this.wireframe = false;
    this.radius = 3;
    this.entry = null; this.variant = 0; this.exhibit = null;
    this._bindMouse();
    this.setLighting('studio');
  }

  _bindMouse() {
    const el = this.engine.renderer.domElement;
    let mode = null, lx = 0, ly = 0;
    el.addEventListener('contextmenu', (e) => { if (this.active) e.preventDefault(); });
    el.addEventListener('pointerdown', (e) => {
      if (!this.active) return;
      mode = e.button === 2 || e.shiftKey ? 'pan' : 'orbit';
      lx = e.clientX; ly = e.clientY;
      this.userTouched = true;
    });
    window.addEventListener('pointerup', () => { mode = null; });
    window.addEventListener('pointermove', (e) => {
      if (!mode || !this.active) return;
      const dx = e.clientX - lx, dy = e.clientY - ly;
      lx = e.clientX; ly = e.clientY;
      const o = this.orbit;
      if (mode === 'orbit') {
        o.yaw -= dx * 0.006;
        o.pitch = clamp(o.pitch + dy * 0.004, -0.35, 1.5);
      } else {
        const s = o.dist * 0.0016;
        const right = new THREE.Vector3(Math.cos(o.yaw), 0, -Math.sin(o.yaw));
        o.target.addScaledVector(right, -dx * s);
        o.target.y = Math.max(0.05, o.target.y + dy * s);
      }
    });
    el.addEventListener('wheel', (e) => {
      if (!this.active) return;
      const o = this.orbit;
      o.dist = clamp(o.dist * Math.exp(e.deltaY * 0.0012), this.radius * 0.15, this.radius * 9);
    }, { passive: true });
  }

  open() {
    this.active = true;
    this._applyViewOffset();
    this.engine.setView(this.scene, this.camera);
    this.setLighting(this.ctx.lighting);
    if (!this.entry) this.select(ENTRIES[0].id);
  }

  close() {
    this.active = false;
    this.camera.clearViewOffset();
    this._disposeExhibit();
    this.entry = null;
    this.app.audio.silencePlayer();
  }

  _disposeExhibit() {
    if (!this.exhibit) return;
    this.setWireframe(false, true);
    this.scene.remove(this.exhibit.object);
    this.exhibit.dispose();
    this.exhibit = null;
    this.effects.clear();
  }

  select(id, variant = 0) {
    const entry = ENTRIES.find((e) => e.id === id);
    if (!entry) return;
    this._disposeExhibit();
    this.entry = entry;
    this.variant = variant;
    const make = entry.variants ? entry.variants[variant].make : entry.make;
    const ex = (this.exhibit = make(this.ctx));
    ex.object.traverse((o) => {
      if (o.isMesh && !o.material?.transparent && !o.userData.noShadow && !o.userData.noCast) { o.castShadow = true; o.receiveShadow = true; }
    });
    this.scene.add(ex.object);
    ex.object.updateMatrixWorld(true);
    this._frame();
    this.setLighting(ex.lighting || 'studio');
    if (this.wireframe) this.setWireframe(true);
    this.stats = this._stats(ex.object);
    this.view = 0;
    this.setView(0, true);
  }

  // fit camera, shadows and fog to the exhibit's size
  _frame() {
    const box = new THREE.Box3();
    this.exhibit.object.traverse((o) => {
      if (o.isMesh && o.visible && o.geometry && !o.userData.noFrame && o.material?.blending !== THREE.AdditiveBlending) {
        o.geometry.computeBoundingBox();
        const b = o.geometry.boundingBox.clone().applyMatrix4(o.matrixWorld);
        if (o.isInstancedMesh) return;
        box.union(b);
      }
    });
    if (this.exhibit.bounds) box.union(this.exhibit.bounds); // exhibits drawn with instanced meshes give their own
    const size = box.getSize(new THREE.Vector3());
    this.center = box.getCenter(new THREE.Vector3());
    this.radius = Math.max(0.4, size.length() / 2);
    this.baseDist = this._fitDistance(this.radius);
    const r = this.radius;
    const sc = this.key.shadow.camera;
    sc.left = sc.bottom = -r * 1.3; sc.right = sc.top = r * 1.3;
    sc.near = 0.1; sc.far = r * 8 + 20;
    sc.updateProjectionMatrix();
    this.key.position.copy(this.center).add(new THREE.Vector3(0.55, 0.9, 0.45).normalize().multiplyScalar(r * 3 + 5));
    this.key.target.position.copy(this.center);
    this.rim.position.copy(this.center).add(new THREE.Vector3(-0.6, 0.5, -0.8).multiplyScalar(r * 3 + 5));
    this.rim.target.position.copy(this.center);
    this.camera.near = clamp(r * 0.004, 0.01, 0.5);
    this.camera.updateProjectionMatrix();
    this.scene.fog.near = Math.max(30, r * 6);
    this.scene.fog.far = Math.max(140, r * 22);
  }

  // Free screen area between the UI panels (pixels from each edge).
  setSafeArea(a) {
    this.safe = a;
    this._applyViewOffset();
  }

  _applyViewOffset() {
    const w = viewport.width, h = viewport.height, a = this.safe;
    const cam = this.camera;
    if (!a || !this.active) { cam.clearViewOffset(); return; }
    // shift the projection so the screen-space centre sits in the middle of the free area
    const cx = (a.left + (w - a.right)) / 2, cy = (a.top + (h - a.bottom)) / 2;
    cam.setViewOffset(w, h, w / 2 - cx, h / 2 - cy, w, h);
  }

  _fitDistance(r) {
    const w = viewport.width, h = viewport.height, a = this.safe || { left: 0, right: 0, top: 0, bottom: 0 };
    const tv = Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2));
    const fw = Math.max(0.25, (w - a.left - a.right) / w), fh = Math.max(0.3, (h - a.top - a.bottom) / h);
    const t = Math.min(tv * (w / h) * fw, tv * fh);
    return (r / t) * 1.2;
  }

  setView(i, snap = false) {
    const ex = this.exhibit;
    const v = ex.views[i] || { label: 'Overview' };
    this.view = i;
    ex.onView?.(v);
    const o = this.orbit;
    o.yaw = v.yaw ?? 0.75;
    o.pitch = v.pitch ?? 0.2;
    o.dist = v.distAbs ?? this.baseDist * (v.dist ?? 1);
    o.target.copy(v.target || this.center);
    if (!v.target) o.target.y = Math.max(this.center.y, 0.05);
    this.autoRotate = i === 0 && this.autoRotateEnabled !== false;
    if (snap) { Object.assign(this.cur, { yaw: o.yaw, pitch: o.pitch, dist: o.dist }); this.cur.target.copy(o.target); }
  }

  setAutoRotate(v) { this.autoRotateEnabled = v; this.autoRotate = v; }

  setLighting(name) {
    const L = LIGHTING[name];
    this.ctx.lighting = name;
    this.hemi.intensity = L.hemi;
    this.key.intensity = L.key;
    this.key.color.set(name === 'night' ? 0x9db4ff : 0xffffff);
    this.rim.intensity = L.rim;
    this.scene.environmentIntensity = L.env;
    this.skyMat.uniforms.top.value.set(L.top);
    this.skyMat.uniforms.bottom.value.set(L.bottom);
    this.scene.fog.color.set(L.bottom);
    this.floorMat.color.setHex(L.floor);
    this.effects.setTint(L.tint);
    if (this.active) {
      this.engine.renderer.toneMappingExposure = L.exposure;
      this.engine.setBloom(...L.bloom);
      this.engine.speedPass.uniforms.strength.value = 0;
      this.engine.speedPass.uniforms.nitro.value = 0;
    }
  }

  // Wireframe view: swap every mesh to one unlit line material (material
  // wireframe on lit/bump-mapped materials produces NaN normals that bloom smears).
  setWireframe(v, restoreOnly = false) {
    if (!restoreOnly) this.wireframe = v;
    if (!this.exhibit) return;
    if (!this.wireMat) {
      this.wireMat = new THREE.MeshBasicMaterial({ color: 0x5cc8ff, wireframe: true, transparent: true, opacity: 0.5, depthWrite: false });
      this.wireBase = new THREE.MeshBasicMaterial({ color: 0x0b1016, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 });
    }
    const list = [];
    this.exhibit.object.traverse((o) => { if (o.isMesh && !o.userData.isWire) list.push(o); });
    for (const o of list) {
      if (o.isInstancedMesh) { // instanced: swap to the wire material (it instances too)
        if (v && !o.userData.wireSaved) { o.userData.wireSaved = o.material; o.material = o.userData.wireMat || this.wireMat; } // own wire material: keeps vertex animation
        else if (!v && o.userData.wireSaved) { o.material = o.userData.wireSaved; delete o.userData.wireSaved; }
        continue;
      }
      if (v && !o.userData.wireSaved) {
        o.userData.wireSaved = o.material;
        o.material = this.wireBase;
        const w = new THREE.Mesh(o.geometry, this.wireMat);
        w.userData.isWire = true;
        w.renderOrder = 10;
        o.add(w);
        o.userData.wireChild = w;
      } else if (!v && o.userData.wireSaved) {
        o.material = o.userData.wireSaved;
        o.remove(o.userData.wireChild);
        delete o.userData.wireSaved; delete o.userData.wireChild;
      }
    }
  }

  // stats of what is actually shown (hidden LOD levels are not counted)
  refreshStats() {
    if (!this.exhibit) return;
    this.stats = this._stats(this.exhibit.object);
    this.statsVersion++;
  }

  _stats(obj) {
    let tris = 0, meshes = 0;
    const mats = new Set(), texs = new Set();
    const camMask = this.camera.layers.mask;
    obj.traverseVisible((o) => {
      if (o.isMesh && !(o.layers.mask & camMask)) return; // shadow-only proxies are never drawn by the camera
      if (!o.isMesh || !o.geometry || o.userData.isWire) return;
      meshes++;
      const g = o.geometry;
      const n = g.index ? g.index.count : g.attributes.position.count;
      tris += (n / 3) * (o.isInstancedMesh ? o.count : 1);
      for (const m of [].concat(o.userData.wireSaved || o.material)) {
        mats.add(m);
        for (const k of ['map', 'normalMap', 'roughnessMap', 'metalnessMap', 'emissiveMap', 'bumpMap', 'aoMap', 'alphaMap', 'clearcoatNormalMap', 'clearcoatMap']) if (m[k]) texs.add(m[k]);
        if (m.uniforms?.map?.value) texs.add(m.uniforms.map.value);
      }
    });
    return { tris: Math.round(tris), meshes, materials: mats.size, textures: texs.size };
  }

  update(dt) {
    const ex = this.exhibit;
    if (!ex) return;
    const sdt = dt * this.timeScale;
    this.ctx.muted = this.app.audio.muted;
    PROP_TIME.value += sdt;
    ex.tick(sdt);
    const fxv = ex.fx ? [ex.fx] : [];
    this.effects.update(sdt, fxv);
    // scroll the floor under a "driving" exhibit
    if (ex.groundSpeed) this.grid.offset.y -= (ex.groundSpeed * sdt) / 10;

    // camera
    const o = this.orbit, c = this.cur;
    if (this.autoRotate) o.yaw += dt * 0.12;
    const k = clamp(dt * 7, 0, 1);
    let dy = o.yaw - c.yaw;
    c.yaw += dy * k;
    c.pitch += (o.pitch - c.pitch) * k;
    c.dist += (o.dist - c.dist) * k;
    c.target.lerp(o.target, k);
    const cam = this.camera;
    cam.position.set(
      c.target.x + Math.sin(c.yaw) * Math.cos(c.pitch) * c.dist,
      c.target.y + Math.sin(c.pitch) * c.dist,
      c.target.z + Math.cos(c.yaw) * Math.cos(c.pitch) * c.dist,
    );
    if (cam.position.y < 0.05) cam.position.y = 0.05;
    cam.lookAt(c.target);
  }
}
