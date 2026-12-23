import * as THREE from 'three';

// shared between the effects system and the engine: the quality preset (particle caps) and up to
// four heat-haze sources (exhaust plumes, fires) that the speed pass distorts the screen around.
export const FX_CFG = {
  quality: 'high',
  hazeOn: true,
  hazeN: 0,
  haze: Array.from({ length: 4 }, () => ({ p: new THREE.Vector3(), d: new THREE.Vector3(0, 1, 0), len: 1, r: 0.3, s: 0 })),
};

export function pushHaze(p, d, len, r, s) {
  if (!FX_CFG.hazeOn || FX_CFG.hazeN >= FX_CFG.haze.length) return;
  const h = FX_CFG.haze[FX_CFG.hazeN++];
  h.p.copy(p); h.d.copy(d); h.len = len; h.r = r; h.s = s;
}
