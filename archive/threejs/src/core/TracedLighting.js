// Screen-space "traced" lighting support. The tracing itself lives in the
// engine's render pipeline (GTAO / SSAO, SSR and SSGI nodes); this module holds
// what materials and the probe need:
// - markReflective(material, amount): kept for the call sites; SSR now traces
//   dielectrics too, weighted by Fresnel and roughness (physically, instead of a
//   per-material amount), so it only records the old hint in userData
// - ReflectionProbe: a live cube probe (one face per frame, PMREM-filtered by
//   three) giving the hero car's paint, glass and chrome true reflections of
//   its surroundings.
import * as THREE from 'three/webgpu';
import { PROBE_MATS } from '../vehicles/CarModel.js';

// legacy name, kept for the settings code: which parts of the old pass ran
export const TRACED_MODES = {
  off: null,
  balanced: { ao: 1, gi: 0.8, ssr: 0, probe: false },
  full: { ao: 1, gi: 1, ssr: 1, probe: true },
};

export function markReflective(material, amount) {
  if (material) material.userData.reflect = amount;
  return material;
}

// ------------------------------------------------------------------ reflection probe
export class ReflectionProbe {
  constructor(size = 128) {
    this.rt = new THREE.CubeRenderTarget(size, { type: THREE.HalfFloatType, generateMipmaps: false });
    this.camera = new THREE.CubeCamera(0.3, 400, this.rt);
    this.face = 0;
    this.target = null;
    this.applied = new Set();
    this.ready = false;
  }

  setTarget(obj) { this.target = obj; }

  // render one cube face (six frames refresh the whole probe)
  update(renderer, scene, every = 1) {
    if (!this.target || !this.target.parent) return;
    this.tick = (this.tick || 0) + 1;
    if (this.tick % every) return;
    const cc = this.camera;
    if (cc.coordinateSystem !== renderer.coordinateSystem) { cc.coordinateSystem = renderer.coordinateSystem; cc.updateCoordinateSystem(); }
    this.target.getWorldPosition(cc.position);
    cc.position.y += 0.9;
    cc.updateMatrixWorld(true);
    const prevTarget = renderer.getRenderTarget();
    const prevFace = renderer.getActiveCubeFace?.() ?? 0;
    const prevAuto = renderer.shadowMap.autoUpdate;
    renderer.shadowMap.autoUpdate = false;
    const vis = this.target.visible;
    this.target.visible = false;
    renderer.setRenderTarget(this.rt, this.face);
    renderer.render(scene, cc.children[this.face]);
    this.target.visible = vis;
    renderer.shadowMap.autoUpdate = prevAuto;
    renderer.setRenderTarget(prevTarget, prevFace);
    this.face = (this.face + 1) % 6;
    if (this.face === 0) {
      this.rt.texture.needsPMREMUpdate = true;
      if (!this.ready) { this.ready = true; this.apply(); }
    }
    // materials created since (a new car) pick it up too
    if (this.ready && this.tick % 30 === 0) this.apply();
  }

  apply() {
    for (const m of PROBE_MATS) {
      if (m.envMap === this.rt.texture) continue;
      m.envMap = this.rt.texture;
      m.needsUpdate = true;
      this.applied.add(m);
    }
  }

  release() {
    for (const m of this.applied) if (m.envMap === this.rt.texture) { m.envMap = null; m.needsUpdate = true; }
    this.applied.clear();
    this.ready = false;
    this.face = 0;
  }

  dispose() { this.release(); this.rt.dispose(); }
}
