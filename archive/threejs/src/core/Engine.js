// Rendering core: WebGPURenderer (WebGPU, with an automatic WebGL2 fallback) and
// a TSL render pipeline:
//   scene pass (MRT: colour, normals, material, velocity)
//   → ambient occlusion (SSAO / GTAO) and screen-space ray tracing
//     (SSR reflections, SSGI bounce light)
//   → TRAA (HDR) → bloom → speed effect (radial blur, aberration, heat haze,
//     vignette, grain) → per-pixel motion blur → tone mapping and colour space
//   → FXAA / SMAA (display-referred).
// Engine.create() is async: the WebGPU device is requested first.
import * as THREE from 'three/webgpu';
import { setFxRenderer } from './nodeMat.js';
import {
  pass, mrt, output, normalView, packNormalToRGB, unpackRGBToNormal, sample, metalness, roughness, velocity,
  vec2, vec3, vec4, float, int, uniform, uniformArray, Fn, If, Loop, screenUV, sin, fract, dot, mix, smoothstep,
  length, clamp, max, min, convertToTexture, renderOutput,
} from 'three/tsl';
import { ao } from 'three/addons/tsl/display/GTAONode.js';
import { ssao } from 'three/addons/tsl/display/SSAONode.js';
import { ssr } from 'three/addons/tsl/display/SSRNode.js';
import { ssgi } from 'three/addons/tsl/display/SSGINode.js';
import { bloom } from 'three/addons/tsl/display/BloomNode.js';
import { traa } from 'three/addons/tsl/display/TRAANode.js';
import { fxaa } from 'three/addons/tsl/display/FXAANode.js';
import { smaa } from 'three/addons/tsl/display/SMAANode.js';
import { motionBlur } from 'three/addons/tsl/display/MotionBlur.js';
import { setMaxAnisotropy } from './textures.js';
import { ReflectionProbe } from './TracedLighting.js';
import { CAR_LOD } from '../vehicles/CarModel.js';
import { FX_CFG } from '../fx/fxShared.js';
import { viewport } from './viewport.js';

export const QUALITY = {
  low: { shadows: false, shadowSize: 1024, bloom: false },
  medium: { shadows: true, shadowSize: 1024, bloom: true },
  high: { shadows: true, shadowSize: 2048, bloom: true },
  ultra: { shadows: true, shadowSize: 4096, bloom: true },
};

// what each Ray-Tracing step turns on (SSR resolution scale, SSGI on/quality)
const RT = {
  off: { ssr: 0, ssgi: 0 },
  low: { ssr: 0.5, ssgi: 0 },
  medium: { ssr: 0.75, ssgi: 0 },
  high: { ssr: 1, ssgi: 0.5 },
  ultra: { ssr: 1, ssgi: 1 },
};

// The speed effect: radial blur with chromatic aberration (strength, nitro),
// heat haze over hot asphalt and local plumes, nitro edge tint, vignette, grain.
// Works in screen UV (y down); the engine flips every y-up input.
function speedEffect(input, U) {
  const tex = convertToTexture(input);
  return Fn(() => {
    const vUv = screenUV;
    const uv0 = vUv.toVar();
    // horizon band shimmer (hot asphalt in the distance), just below the horizon line
    If(U.haze.greaterThan(0), () => {
      const below = vUv.y.sub(U.hazeY);
      const b = smoothstep(0, 0.012, below).mul(smoothstep(0.09, 0.01, below));
      uv0.x.addAssign(sin(vUv.y.mul(420).add(U.time.mul(7))).mul(sin(vUv.x.mul(37).sub(U.time.mul(1.3)))).mul(0.0011).mul(b).mul(U.haze));
      uv0.y.addAssign(sin(vUv.x.mul(160).add(U.time.mul(5))).mul(0.0007).mul(b).mul(U.haze));
    });
    // local heat shimmer above fires and behind hot exhausts: a tapered plume along d
    Loop(4, ({ i }) => {
      If(int(i).lessThan(U.uHzN), () => {
        const h = U.uHz.element(i), hd = U.uHzD.element(i);
        const q = vUv.sub(h.xy).mul(vec2(U.aspect, 1));
        const d = hd.xy;
        const L = max(hd.z, 1e-4);
        const t = clamp(dot(q, d).div(L), 0, 1);
        const e = length(q.sub(d.mul(L).mul(t))).div(max(h.z.mul(t.mul(0.9).add(0.5)), 1e-4));
        const m = float(1).sub(smoothstep(0.3, 1, e)).mul(smoothstep(0, 0.08, t)).mul(t.mul(-0.7).add(1)).mul(h.w);
        const fi = float(i);
        uv0.addAssign(vec2(
          sin(vUv.y.mul(310).sub(U.time.mul(21)).add(fi.mul(1.7))).mul(sin(vUv.x.mul(90).add(U.time.mul(4)))),
          sin(vUv.x.mul(270).add(U.time.mul(17))),
        ).mul(0.0032).mul(m));
      });
    });
    const center = vec2(0.5, 0.45);
    const dir = uv0.sub(center);
    const dist = length(dir);
    const amt = U.strength.mul(U.blurScale).mul(smoothstep(0.12, 0.75, dist)).mul(0.06);
    const ca = U.nitro.mul(0.006).add(0.004).mul(U.strength).mul(min(1, U.blurScale.mul(1.5))).mul(dist);
    const col = vec3(0).toVar();
    // ten taps along the ray to the centre; one tap when there is no speed blur
    If(amt.greaterThan(0.0001), () => {
      Loop(10, ({ i }) => {
        const off = dir.mul(amt).mul(float(i).div(9));
        col.r.addAssign(tex.sample(uv0.sub(off).sub(dir.mul(ca))).r);
        col.g.addAssign(tex.sample(uv0.sub(off)).g);
        col.b.addAssign(tex.sample(uv0.sub(off).add(dir.mul(ca))).b);
      });
      col.divAssign(10);
    }).Else(() => { col.assign(tex.sample(uv0).rgb); });
    // nitro tint at the edges
    col.addAssign(vec3(0.05, 0.25, 0.6).mul(U.nitro).mul(smoothstep(0.35, 0.8, dist)).mul(0.35));
    const v = smoothstep(0.95, 0.25, dist.mul(U.vignette.mul(0.6).add(1)));
    col.mulAssign(mix(1, v, U.vignette.add(U.strength.mul(0.25))));
    const n = fract(sin(dot(vUv.mul(1000).add(U.time), vec2(12.9898, 78.233))).mul(43758.5453));
    col.addAssign(n.sub(0.5).mul(0.012));
    return vec4(col, 1);
  })();
}

export class Engine {
  // backend: 'auto' (WebGPU where available) | 'webgl' (WebGL2 backend)
  static async create(container, { backend = 'auto' } = {}) {
    const forceWebGL = backend === 'webgl' || !navigator.gpu;
    const renderer = new THREE.WebGPURenderer({ antialias: false, powerPreference: 'high-performance', forceWebGL });
    await renderer.init();
    return new Engine(container, renderer);
  }

  constructor(container, renderer) {
    this.container = container;
    renderer.setPixelRatio(1);
    renderer.setSize(viewport.renderW, viewport.renderH, false);
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.0;
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFShadowMap;
    container.appendChild(renderer.domElement);
    this.renderer = renderer;
    setFxRenderer(renderer);
    this.backendName = renderer.backend.isWebGPUBackend ? 'WebGPU' : 'WebGL2';
    this.maxAnisotropy = renderer.getMaxAnisotropy?.() || 16;
    setMaxAnisotropy(Math.min(16, this.maxAnisotropy));

    this.scene = new THREE.Scene();
    this.camera = new THREE.PerspectiveCamera(60, viewport.aspect, 0.1, 6000);
    this.qualityName = 'high';
    this.quality = QUALITY.high;
    this.haze = 0; // 0..1, set by the circuit world on bright days
    this.tracedMode = 'full';
    this.aa = 'traa';
    this.ao = 'gtao';
    this.rt = 'medium';
    this.motion = 'low';
    this.bloomScale = 1;
    this.speedPassScale = 1;
    this._bloomArgs = [0.55, 0.92, 0.55];
    this.probe = new ReflectionProbe(128);
    this.probeSource = null; // () => Object3D whose surroundings the probe captures

    // speed effect uniforms, shaped like the old ShaderPass so game code keeps writing .value
    const U = {
      strength: uniform(0), nitro: uniform(0), time: uniform(0), vignette: uniform(0.35),
      haze: uniform(0), hazeY: uniform(0.5), aspect: uniform(1), blurScale: uniform(1),
      uHz: uniformArray([0, 1, 2, 3].map(() => new THREE.Vector4())),
      uHzD: uniformArray([0, 1, 2, 3].map(() => new THREE.Vector4())),
      uHzN: uniform(0, 'int'),
    };
    this.speedPass = { uniforms: U };
    this.bloomU = { strength: uniform(0.55), threshold: uniform(0.92), radius: uniform(0.55) };
    this.pipeline = new THREE.RenderPipeline(renderer);
    this._buildPipeline();
    viewport.onChange(() => this.resize());
  }

  _key() {
    return [this.scene.uuid, this.camera.uuid, this.aa, this.ao, this.rt, this.motion, this.quality.bloom].join('|');
  }

  // (re)build the post-processing graph for the current scene, camera and options
  _buildPipeline() {
    const scene = this.scene, camera = this.camera;
    this._pipeKey = this._key();
    this.pipeline.outputNode?.dispose?.();
    const rt = RT[this.rt] || RT.off;
    const scenePass = pass(scene, camera, { samples: this.aa === 'msaa' ? 4 : 0 });
    const needNormals = this.ao !== 'off' || rt.ssr > 0 || rt.ssgi > 0;
    const needVel = this.aa === 'traa' || this.motion === 'high';
    const outputs = { output };
    if (needNormals) {
      outputs.normal = packNormalToRGB(normalView);
      // metalness, roughness
      outputs.material = vec4(metalness, roughness, 0, 0);
    }
    if (needVel) outputs.velocity = velocity;
    // the G-buffer targets blend like the material's colour (opaque: replace), so a transparent
    // effect writing zeros there (nodeMat.fxOut) leaves the surface behind it intact
    const sceneMRT = mrt(outputs);
    for (const k of ['normal', 'material', 'velocity']) if (outputs[k]) sceneMRT.setBlendMode(k, new THREE.BlendMode(THREE.MaterialBlending));
    scenePass.setMRT(sceneMRT);
    if (needNormals) {
      scenePass.getTexture('normal').type = THREE.UnsignedByteType;
      scenePass.getTexture('material').type = THREE.UnsignedByteType;
    }
    this.scenePass = scenePass;
    const color = scenePass.getTextureNode('output');
    const depth = scenePass.getTextureNode('depth');
    let normal = null;
    if (needNormals) {
      const nTex = scenePass.getTextureNode('normal');
      normal = sample((u) => unpackRGBToNormal(nTex.sample(u)));
    }
    let lit = color;
    this.aoNode = this.ssrNode = this.giNode = null;
    // ambient occlusion and bounce light
    if (rt.ssgi) {
      const gi = ssgi(color, depth, normal, camera);
      gi.sliceCount.value = this.rt === 'ultra' ? 2 : 1;
      gi.stepCount.value = this.rt === 'ultra' ? 12 : 8;
      gi.resolutionScale = this.rt === 'ultra' ? 1 : 0.5;
      this.giNode = gi;
      // rgb: indirect light, a: ambient occlusion
      lit = vec4(color.rgb.mul(gi.a).add(color.rgb.mul(gi.rgb)), color.a);
    } else if (this.ao !== 'off') {
      const aoN = this.ao === 'ssao' ? ssao(depth, normal, camera) : ao(depth, normal, camera);
      if (this.ao !== 'ssao') aoN.resolutionScale = this.ao === 'gtao-high' ? 1 : 0.5;
      this.aoNode = aoN;
      lit = vec4(color.rgb.mul(aoN.getTextureNode().r), color.a);
    }
    // screen-space ray-traced reflections: metals, and dielectrics by Fresnel (Medium and up)
    if (rt.ssr) {
      const mTex = scenePass.getTextureNode('material');
      const s = ssr(convertToTexture(lit), depth, normal, { metalnessNode: mTex.r, roughnessNode: mTex.g, reflectNonMetals: rt.ssr >= 0.75, camera });
      s.resolutionScale = rt.ssr;
      s.maxDistance.value = 40;
      s.thickness.value = 0.03;
      this.ssrNode = s;
      // weighted by glossiness: the blurred reflection of rough surfaces (asphalt) would bleed
      // across silhouettes; wet roads, paint and glass keep theirs
      const gloss = float(1).sub(mTex.g).pow(2);
      lit = vec4(lit.rgb.add(s.rgb.mul(s.a).mul(gloss)), lit.a);
    }
    let hdr = lit;
    if (this.aa === 'traa') hdr = traa(hdr, depth, scenePass.getTextureNode('velocity'), camera);
    // bloom (fireflies and NaN/Inf are clamped out before blurring)
    if (this.quality.bloom) {
      const b = bloom(clamp(hdr, 0, 64), 1, 0.55, 0.92);
      b.strength = this.bloomU.strength;
      b.radius = this.bloomU.radius;
      b.threshold = this.bloomU.threshold;
      this.bloomNode = b;
      hdr = hdr.add(b);
    } else this.bloomNode = null;
    hdr = speedEffect(hdr, this.speedPass.uniforms);
    if (this.motion === 'high') hdr = motionBlur(convertToTexture(hdr), scenePass.getTextureNode('velocity').mul(0.5), int(12));
    let out = hdr;
    // display-referred anti-aliasing runs after tone mapping
    if (this.aa === 'fxaa' || this.aa === 'smaa') {
      this.pipeline.outputColorTransform = false;
      out = renderOutput(hdr);
      out = this.aa === 'fxaa' ? fxaa(out) : smaa(out);
    } else this.pipeline.outputColorTransform = true;
    this.pipeline.outputNode = out;
    this.pipeline.needsUpdate = true;
    this._applyBloom();
  }

  _rebuildIfNeeded() {
    if (this._key() !== this._pipeKey) this._buildPipeline();
  }

  // Apply the settings schema (src/core/settings.js).
  applySettings(s, legacy) {
    this.settings = s;
    this.aa = s.antiAliasing;
    this.ao = s.ambientOcclusion;
    this.rt = s.rayTracing;
    this.motion = s.motionBlur;
    const shadowSize = { off: 1024, low: 1024, medium: 2048, high: 2048, ultra: 4096 }[s.shadows] || 2048;
    const q = { ...QUALITY[legacy], shadows: s.shadows !== 'off', shadowSize, bloom: s.bloom !== 'off' };
    this.bloomScale = { off: 0, low: 0.6, high: 1 }[s.bloom] ?? 1;
    this.speedPassScale = { off: 0, low: 0.6, high: 1 }[s.motionBlur] ?? 1;
    // the WebGPU renderer has no PCFSoft: every level filters with PCF; quality comes from the map size and distance
    this.renderer.shadowMap.type = THREE.PCFShadowMap;
    setMaxAnisotropy(Math.max(1, Math.min(this.maxAnisotropy, s.anisotropy || 1)));
    CAR_LOD.bias = { low: 0.6, medium: 0.85, high: 1, ultra: 1.4 }[s.lod] ?? 1;
    this.setTraced(s.rayTracing !== 'off' ? 'full' : s.ambientOcclusion !== 'off' ? 'balanced' : 'off');
    viewport.setRender(viewport.resolution, (s.renderScale || 100) / 100);
    this.setQuality(legacy, q);
  }

  setQuality(name, override) {
    const q = override || QUALITY[name] || QUALITY.high;
    this.qualityName = name;
    this.quality = q;
    FX_CFG.quality = QUALITY[name] ? name : 'high';
    this.renderer.shadowMap.enabled = q.shadows;
    this.renderer.setSize(viewport.renderW, viewport.renderH, false);
    this._buildPipeline();
    this.setView(this.scene, this.camera);
    this.scene.traverse((o) => { if (o.material) [].concat(o.material).forEach((m) => (m.needsUpdate = true)); });
  }

  // 'off' | 'balanced' | 'full' (the live reflection probe runs in 'full')
  setTraced(name) {
    this.tracedMode = name;
    if (name !== 'full') this.probe.release();
  }

  setView(scene, camera) {
    this.scene = scene;
    this.camera = camera;
    this._rebuildIfNeeded();
    this.resize();
  }

  setBloom(strength, threshold = 0.92, radius = 0.55) {
    this._bloomArgs = [strength, threshold, radius];
    this._applyBloom();
  }

  _applyBloom() {
    const [s, t, r] = this._bloomArgs;
    this.bloomU.strength.value = s * this.bloomScale;
    this.bloomU.threshold.value = t;
    this.bloomU.radius.value = r;
  }

  resize() {
    const w = viewport.renderW, h = viewport.renderH;
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h, false);
    this.onResize?.();
  }

  // Precompile a scene behind the loading screen. Pipelines depend on the render target and MRT,
  // so the scene pass compiles in its own context; everything compiles, not only what the camera
  // sees now; one hidden render then builds the shadow-map and post-processing pipelines, which
  // would otherwise stall the first frames (seconds per large node shader on D3D12).
  async compile(scene, camera) {
    const r = this.renderer;
    const culled = [];
    scene.traverse((o) => { if (o.frustumCulled) { culled.push(o); o.frustumCulled = false; } });
    // the loop keeps running: no frame may render while the scene pass's MRT is bound
    this._compiling = true;
    try {
      this.setView(scene, camera);
      await r.compileAsync(scene, camera).catch(() => {});
      await this.scenePass?.compileAsync(r).catch(() => {});
      // the car's reflection probe renders the scene into a cube target: a third context
      const probe = this.tracedMode === 'full' && this.probeSource?.();
      if (probe) {
        const prev = r.getRenderTarget();
        r.setRenderTarget(this.probe.rt, 0);
        await r.compileAsync(scene, this.probe.camera.children[0]).catch(() => {});
        r.setRenderTarget(prev);
      }
      this._compiling = false;
      // probe: two frames per face, then one more so the car materials build with its envMap
      const frames = probe ? 13 : 1;
      try { for (let i = 0; i < frames; i++) this.render(0); } catch (e) { console.warn('warm-up render', e); }
      await new Promise((res) => setTimeout(res, 0));
    } finally {
      this._compiling = false;
      for (const o of culled) o.frustumCulled = true;
    }
  }

  // project the effects' heat-haze plumes to the screen (quality high and up)
  _haze() {
    const u = this.speedPass.uniforms;
    const on = FX_CFG.hazeOn && (this.qualityName === 'high' || this.qualityName === 'ultra');
    let n = 0;
    if (on) {
      const c = this.camera, a = this._hzA || (this._hzA = new THREE.Vector3()), b = this._hzB || (this._hzB = new THREE.Vector3());
      const asp = c.aspect || 1, k = 1 / (2 * Math.tan((c.fov * Math.PI) / 360));
      for (let i = 0; i < FX_CFG.hazeN && n < 4; i++) {
        const h = FX_CFG.haze[i];
        const dist = h.p.distanceTo(c.position);
        if (dist > 60) continue;
        a.copy(h.p).project(c);
        if (a.z > 1 || Math.abs(a.x) > 1.4 || Math.abs(a.y) > 1.4) continue;
        b.copy(h.d).multiplyScalar(h.len).add(h.p).project(c);
        // screen UV is y-down
        const ax = a.x * 0.5 + 0.5, ay = 0.5 - a.y * 0.5;
        let dx = (b.x - a.x) * 0.5 * asp, dy = -(b.y - a.y) * 0.5;
        const L = Math.hypot(dx, dy);
        if (L > 1e-5) { dx /= L; dy /= L; } else { dx = 0; dy = -1; }
        u.uHz.array[n].set(ax, ay, (h.r / Math.max(0.5, dist)) * k, h.s * Math.min(1, 25 / dist));
        u.uHzD.array[n].set(dx, dy, Math.max(L, 0.01), 0);
        n++;
      }
    }
    u.uHzN.value = n;
    FX_CFG.hazeN = 0; // the effects refill it every frame
    u.aspect.value = this.camera.aspect || 1;
  }

  render(dt) {
    if (this._compiling) return;
    CAR_LOD.camera = this.camera; // car LOD selection reads the active camera
    const u = this.speedPass.uniforms;
    u.time.value += dt;
    u.blurScale.value = this.speedPassScale ?? 1;
    // heat haze (bright days on the circuit, quality high and up): find the horizon on screen
    const hz = this.haze > 0 && (this.qualityName === 'high' || this.qualityName === 'ultra') ? this.haze : 0;
    u.haze.value = hz;
    if (hz) {
      const c = this.camera, f = this._hzV || (this._hzV = new THREE.Vector3());
      c.getWorldDirection(f); f.y = 0;
      if (f.lengthSq() > 1e-6) { f.normalize().multiplyScalar(2000).add(c.position); f.y = c.position.y; f.project(c); u.hazeY.value = 0.5 - f.y * 0.5; }
    }
    this._haze();
    if (this.tracedMode === 'full') {
      const t = this.probeSource?.();
      if (t) {
        this.probe.setTarget(t);
        this.probe.update(this.renderer, this.scene, this.qualityName === 'ultra' ? 1 : 2);
      } else if (this.probe.ready) this.probe.release();
    }
    this._rebuildIfNeeded();
    this.pipeline.render();
  }
}
