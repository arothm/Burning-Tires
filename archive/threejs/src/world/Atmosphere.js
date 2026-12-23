// Sky, sun/moon, ambient light, fog, exposure, bloom and reflections, plus a
// continuous 24-hour time of day that blends between lighting keyframes.
import * as THREE from 'three';
import { PMREMGenerator } from 'three/webgpu';
import { SkyMesh } from 'three/addons/objects/SkyMesh.js';
import { NodeMaterial } from 'three/webgpu';
import {
  Fn, vec3, vec4, float, normalize, positionWorld, cameraPosition, cameraProjectionMatrix, modelViewMatrix, positionGeometry,
  max as tmax, mix, pow, exp, floor, fract, step, smoothstep, dot, select,
} from 'three/tsl';
import { U, fxOut } from '../core/nodeMat.js';
import { mulberry32 } from '../core/textures.js';
import { SHADOW_LAYER } from '../vehicles/CarModel.js';

export const TIMES = {
  day: {
    label: 'Day', sky: 'sky', elevation: 48, azimuth: 150, turbidity: 5, rayleigh: 1.1, mie: 0.004, mieG: 0.8,
    sunColor: 0xfff2e0, sunIntensity: 3.2, hemiSky: 0xbcd4ff, hemiGround: 0x4a4436, hemiIntensity: 0.7,
    exposure: 0.55, fog: 0xb6c6d8, fogNear: 250, fogFar: 2600, windows: 0.0, lamps: 0.0, pools: 0, headlights: 0.0,
    signs: 0.25, bloom: [0.12, 2.0], roadRough: 1.0, env: 0.9, clouds: 0.35,
  },
  sunset: {
    label: 'Sunset', sky: 'sky', elevation: 3.5, azimuth: 245, turbidity: 9, rayleigh: 2.6, mie: 0.007, mieG: 0.88,
    sunColor: 0xff9a55, sunIntensity: 2.8, hemiSky: 0x8fa0d0, hemiGround: 0x3d2a20, hemiIntensity: 0.55,
    exposure: 0.62, fog: 0xc99a7c, fogNear: 200, fogFar: 2200, windows: 0.9, lamps: 3.0, pools: 0.3, headlights: 0.7,
    signs: 0.8, bloom: [0.42, 0.93], roadRough: 0.9, env: 1.0, clouds: 0.45,
  },
  night: {
    label: 'Night', sky: 'night', elevation: 38, azimuth: 70,
    sunColor: 0x9db4ff, sunIntensity: 0.55, hemiSky: 0x2a3a60, hemiGround: 0x120e0a, hemiIntensity: 0.45,
    exposure: 1.05, fog: 0x0b1120, fogNear: 120, fogFar: 1500, windows: 2.4, lamps: 7.0, pools: 1.0, headlights: 1.0,
    signs: 1.8, bloom: [0.7, 0.86], roadRough: 0.55, env: 0.8, clouds: 0,
  },
  dawn: {
    label: 'Dawn', sky: 'sky', elevation: 4, azimuth: 95, turbidity: 7, rayleigh: 2.2, mie: 0.006, mieG: 0.86,
    sunColor: 0xffb48a, sunIntensity: 2.2, hemiSky: 0x9aa8d8, hemiGround: 0x2e2620, hemiIntensity: 0.5,
    exposure: 0.66, fog: 0xb8a6a8, fogNear: 180, fogFar: 2100, windows: 0.7, lamps: 2.0, pools: 0.25, headlights: 0.6,
    signs: 0.7, bloom: [0.36, 1.0], roadRough: 0.85, env: 0.9, clouds: 0.4,
  },
};

// [hour, preset, overrides]
const KEYS = [
  [0, 'night'],
  [5.2, 'night', { exposure: 1.0 }],
  [5.9, 'dawn', { elevation: -1.5, sunIntensity: 0.6, exposure: 0.9, windows: 1.6, lamps: 5, pools: 0.8, headlights: 1 }],
  [6.6, 'dawn'],
  [8.5, 'day', { elevation: 22, azimuth: 115, exposure: 0.58, sunColor: 0xfff0d8 }],
  [12.5, 'day', { elevation: 55, azimuth: 175 }],
  [16.5, 'day', { elevation: 26, azimuth: 225, sunColor: 0xffe8c8 }],
  [18.4, 'sunset'],
  [19.1, 'sunset', { elevation: -1.5, sunIntensity: 0.7, exposure: 0.9, windows: 1.8, lamps: 5.5, pools: 0.8, headlights: 1, signs: 1.4 }],
  [19.8, 'night', { exposure: 1.1 }],
  [24, 'night'],
];

const NUM = ['elevation', 'azimuth', 'turbidity', 'rayleigh', 'mie', 'mieG', 'sunIntensity', 'hemiIntensity', 'exposure',
  'fogNear', 'fogFar', 'windows', 'lamps', 'pools', 'headlights', 'signs', 'roadRough', 'env', 'clouds'];
const COL = ['sunColor', 'hemiSky', 'hemiGround', 'fog'];

const key = (i) => ({ ...TIMES[KEYS[i][1]], ...(KEYS[i][2] || {}) });
const ca = new THREE.Color(), cb = new THREE.Color();

// Lighting for a time of day (0-24h), blended between keyframes.
export function lightingAt(hour) {
  const h = ((hour % 24) + 24) % 24;
  let i = 0;
  while (i < KEYS.length - 2 && h >= KEYS[i + 1][0]) i++;
  const A = key(i), B = key(i + 1);
  const t = (h - KEYS[i][0]) / (KEYS[i + 1][0] - KEYS[i][0]);
  const out = { ...A, hour: h };
  for (const k of NUM) if (A[k] !== undefined && B[k] !== undefined) out[k] = A[k] + (B[k] - A[k]) * t;
  for (const k of COL) out[k] = ca.setHex(A[k]).lerp(cb.setHex(B[k]), t).getHex();
  out.bloom = [A.bloom[0] + (B.bloom[0] - A.bloom[0]) * t, A.bloom[1] + (B.bloom[1] - A.bloom[1]) * t];
  // sky model switches between the sun sky and the night sky
  if (A.sky !== B.sky) {
    const night = A.sky === 'night' ? t < 0.5 : t >= 0.5;
    const src = night ? (A.sky === 'night' ? A : B) : (A.sky === 'night' ? B : A);
    out.sky = src.sky; out.elevation = src.elevation; out.azimuth = src.azimuth;
    for (const k of ['turbidity', 'rayleigh', 'mie', 'mieG', 'clouds']) out[k] = src[k];
  }
  out.envKey = h < 5.6 || h >= 19.5 ? 'night' : h < 7.2 ? 'dawn' : h < 17.6 ? 'day' : 'sunset';
  out.label = out.envKey[0].toUpperCase() + out.envKey.slice(1);
  return out;
}

export function resolveTime(t) {
  if (typeof t === 'number') return lightingAt(t);
  if (typeof t === 'object' && t) return t;
  return { ...(TIMES[t] || TIMES.sunset), envKey: TIMES[t] ? t : 'sunset' };
}

export function clockText(hour) {
  const h = Math.floor(((hour % 24) + 24) % 24), m = Math.floor((hour - Math.floor(hour)) * 60);
  return `${h < 10 ? '0' : ''}${h}:${m < 10 ? '0' : ''}${m}`;
}

// the sun sky (SkyMesh) keeps the old Sky's `material.uniforms.*` API
function makeSky() {
  const sky = new SkyMesh();
  sky.material.uniforms = {
    turbidity: sky.turbidity, rayleigh: sky.rayleigh, mieCoefficient: sky.mieCoefficient,
    mieDirectionalG: sky.mieDirectionalG, sunPosition: sky.sunPosition, cloudCoverage: sky.cloudCoverage,
  };
  return sky;
}

// night sky: dark gradient, warm city glow at the horizon, stars and the moon (TSL)
function nightSkyMaterial(moonDir) {
  const u = U({ moonDir: moonDir.clone() });
  const m = new NodeMaterial();
  m.name = 'nightSky';
  m.side = THREE.BackSide; m.depthWrite = false;
  // at the far plane, whatever the dome's radius
  m.vertexNode = Fn(() => { const p = cameraProjectionMatrix.mul(modelViewMatrix.mul(vec4(positionGeometry, 1))); return vec4(p.xy, p.w, p.w); })();
  const hash = (p0) => { const p = fract(p0.mul(0.3183099).add(0.1)).mul(17); return fract(p.x.mul(p.y).mul(p.z).mul(p.x.add(p.y).add(p.z))); };
  m.fragmentNode = Fn(() => {
    const d = normalize(positionWorld.sub(cameraPosition));
    const h = tmax(d.y, 0);
    const col = mix(vec3(0.06, 0.07, 0.11), vec3(0.008, 0.012, 0.03), pow(h, 0.45)).toVar();
    col.addAssign(vec3(0.16, 0.09, 0.05).mul(exp(h.mul(-9))).mul(0.8));
    const sp = floor(d.mul(380));
    const st = hash(sp);
    col.addAssign(vec3(step(0.9975, st).mul(hash(sp.add(1)).mul(0.5).add(0.5))).mul(smoothstep(0.02, 0.25, h)).mul(1.5));
    const mm = dot(d, normalize(u.moonDir));
    col.addAssign(vec3(1, 0.97, 0.9).mul(smoothstep(0.9994, 0.9996, mm)).mul(6));
    col.addAssign(vec3(0.4, 0.5, 0.8).mul(pow(tmax(mm, 0), 300)).mul(0.5));
    return vec4(select(d.y.lessThan(0), vec3(0.02, 0.022, 0.03), col), 1);
  })();
  m.uniforms = u;
  return fxOut(m);
}

export class Atmosphere {
  constructor(engine, scene) {
    this.engine = engine;
    this.scene = scene;
    this.sunDir = new THREE.Vector3();
    this.sky = makeSky();
    this.sky.scale.setScalar(5000);
    scene.add(this.sky);
    this.nightSky = new THREE.Mesh(new THREE.SphereGeometry(4000, 32, 16), nightSkyMaterial(new THREE.Vector3(0, 1, 0)));
    scene.add(this.nightSky);

    this.sun = new THREE.DirectionalLight(0xffffff, 3);
    this.sun.castShadow = true;
    const sc = this.sun.shadow.camera;
    sc.left = -80; sc.right = 80; sc.top = 80; sc.bottom = -80; sc.near = 1; sc.far = 600;
    this.sun.shadow.mapSize.set(2048, 2048);
    this.sun.shadow.bias = -0.0003;
    this.sun.shadow.normalBias = 0.03;
    this.sun.shadow.camera.layers.enable(SHADOW_LAYER); // car LOD1 shadow proxies
    scene.add(this.sun, this.sun.target);
    this.hemi = new THREE.HemisphereLight(0xffffff, 0x444444, 0.6);
    scene.add(this.hemi);
    scene.fog = new THREE.Fog(0xcccccc, 200, 2000);
    this.envCache = new Map();
  }

  // Shadows Draw Distance (m): the sun's shadow box around the camera
  setShadowDistance(d) {
    const half = { 50: 40, 100: 60, 200: 80, 400: 140 }[d] || 80;
    this.shadowHalf = half;
    const sc = this.sun.shadow.camera;
    sc.left = -half; sc.right = half; sc.top = half; sc.bottom = -half;
    sc.updateProjectionMatrix();
  }

  setShadowMapSize(size) {
    this.sun.shadow.mapSize.set(size, size);
    if (this.sun.shadow.map) { this.sun.shadow.map.dispose(); this.sun.shadow.map = null; }
  }

  // T: lighting object (from resolveTime). Cheap enough to call every frame,
  // except that a new reflection map is only built the first time a key is seen.
  apply(T) {
    this.T = T;
    const phi = THREE.MathUtils.degToRad(90 - T.elevation), theta = THREE.MathUtils.degToRad(T.azimuth);
    this.sunDir.setFromSphericalCoords(1, phi, theta);
    const night = T.sky === 'night';
    this.sky.visible = !night;
    this.nightSky.visible = night;
    if (!night) {
      const u = this.sky.material.uniforms;
      u.turbidity.value = T.turbidity; u.rayleigh.value = T.rayleigh;
      u.mieCoefficient.value = T.mie; u.mieDirectionalG.value = T.mieG;
      u.sunPosition.value.copy(this.sunDir);
      if (u.cloudCoverage) u.cloudCoverage.value = T.clouds;
    } else this.nightSky.material.uniforms.moonDir.value.copy(this.sunDir);
    // keep the shadow-casting light above the horizon
    if (this.sunDir.y < 0.08) this.sunDir.y = 0.08;
    this.sun.color.setHex(T.sunColor);
    this.sun.intensity = T.sunIntensity;
    this.hemi.color.setHex(T.hemiSky);
    this.hemi.groundColor.setHex(T.hemiGround);
    this.hemi.intensity = T.hemiIntensity;
    this.scene.fog.color.setHex(T.fog);
    this.scene.fog.near = T.fogNear; this.scene.fog.far = T.fogFar;
    this.engine.renderer.toneMappingExposure = T.exposure;
    this.engine.setBloom(T.bloom[0], T.bloom[1]);
    this._useEnv(T.envKey || 'sunset');
    this.scene.environmentIntensity = T.env;
  }

  _useEnv(k) {
    if (this.envKey === k) return;
    this.envKey = k;
    if (!this.envCache.has(k)) this.envCache.set(k, this._buildEnvMap(resolveTime(k)));
    this.scene.environment = this.envCache.get(k).texture;
  }

  // reflection map: sky + a ring of city blocks (+ lamp strips at night)
  _buildEnvMap(T) {
    const renderer = this.engine.renderer;
    const pmrem = new PMREMGenerator(renderer);
    const envScene = new THREE.Scene();
    const night = T.sky === 'night';
    const sunDir = new THREE.Vector3().setFromSphericalCoords(1, THREE.MathUtils.degToRad(90 - T.elevation), THREE.MathUtils.degToRad(T.azimuth));
    if (!night) {
      const sky = makeSky();
      sky.scale.setScalar(1500);
      const u = sky.material.uniforms;
      u.turbidity.value = T.turbidity; u.rayleigh.value = T.rayleigh;
      u.mieCoefficient.value = T.mie; u.mieDirectionalG.value = T.mieG;
      u.sunPosition.value.copy(sunDir);
      envScene.add(sky);
    } else {
      const ns = new THREE.Mesh(new THREE.SphereGeometry(1400, 32, 16), nightSkyMaterial(sunDir));
      envScene.add(ns);
    }
    const r = mulberry32(99);
    const ringMat = new THREE.MeshBasicMaterial({ color: new THREE.Color(T.fog).multiplyScalar(night ? 0.25 : 0.35) });
    const winMat = new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 0.75, 0.45).multiplyScalar(night ? 2.5 : T.windows * 0.8 + 0.01) });
    for (let k = 0; k < 70; k++) {
      const a = (k / 70) * Math.PI * 2, rad = 160 + r() * 140;
      const w = 30 + r() * 40, h = 20 + r() * 110;
      const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, w), ringMat);
      b.position.set(Math.cos(a) * rad, h / 2 - 5, Math.sin(a) * rad);
      b.lookAt(0, h / 2 - 5, 0);
      envScene.add(b);
      if (T.windows > 0.1) {
        for (let j = 0; j < 5; j++) {
          const strip = new THREE.Mesh(new THREE.PlaneGeometry(w * 0.8, 1.2), winMat);
          strip.position.set(Math.cos(a) * (rad - w / 2 - 0.2), 8 + r() * (h - 12), Math.sin(a) * (rad - w / 2 - 0.2));
          strip.lookAt(0, strip.position.y, 0);
          envScene.add(strip);
        }
      }
    }
    if (T.lamps > 0) {
      const lm = new THREE.MeshBasicMaterial({ color: new THREE.Color(1, 0.85, 0.6).multiplyScalar(night ? 8 : 3) });
      for (let k = 0; k < 16; k++) {
        const a = (k / 16) * Math.PI * 2;
        const l = new THREE.Mesh(new THREE.BoxGeometry(2, 0.4, 6), lm);
        l.position.set(Math.cos(a) * 25, 9, Math.sin(a) * 25);
        envScene.add(l);
      }
    }
    const ground = new THREE.Mesh(new THREE.CircleGeometry(800, 32), new THREE.MeshBasicMaterial({ color: new THREE.Color(T.fog).multiplyScalar(night ? 0.05 : 0.18) }));
    ground.rotation.x = -Math.PI / 2; ground.position.y = -2;
    envScene.add(ground);
    const rt = pmrem.fromScene(envScene, 0.02, 0.1, 4000);
    pmrem.dispose();
    envScene.traverse((o) => { if (o.geometry) o.geometry.dispose(); if (o.material) o.material.dispose(); });
    return rt;
  }

  // keep sky domes and the shadow frustum centred on the focus point
  update(focus, time) {
    this.sun.target.position.copy(focus);
    const tex = this.sun.shadow.mapSize.x;
    const unit = (2 * (this.shadowHalf || 80)) / tex;
    this.sun.target.position.x = Math.round(this.sun.target.position.x / unit) * unit;
    this.sun.target.position.z = Math.round(this.sun.target.position.z / unit) * unit;
    this.sun.position.copy(this.sun.target.position).addScaledVector(this.sunDir, 250);
    if (this.sky.visible && this.sky.material.uniforms.time) this.sky.material.uniforms.time.value = time;
    this.sky.position.copy(focus); this.nightSky.position.copy(focus);
  }

  dispose() {
    for (const rt of this.envCache.values()) rt.dispose();
    this.envCache.clear();
  }
}
