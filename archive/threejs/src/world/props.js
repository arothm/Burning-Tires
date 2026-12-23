import * as THREE from 'three';
import { mulberry32 } from '../core/textures.js';
import { uniform, vec3, sin, cos, positionLocal, positionGeometry, modelWorldMatrix, instancedBufferAttribute } from 'three/tsl';
import { slots } from '../core/nodeMat.js';

// Standalone builders for track-side props. The race track and the model
// catalog both build from these, so the catalog shows exactly what is in-game.

// Shared animation clock for prop shaders (tree sway). Updated by World / Catalog.
// A TSL uniform: `.value` as before, and usable directly in node graphs.
export const PROP_TIME = uniform(0);

// column k (0..3) of the current instance's matrix; reads the InstancedMesh's own matrix buffer
const instanceColumn = (object, k) => instancedBufferAttribute(new THREE.InterleavedBufferAttribute(object.instanceMatrix, 4, k * 4)).xyz;

// ------------------------------------------------------------ start gantry: see gantry.js
export { createStartGantry } from './gantry.js';

// street lamps: see lamps.js (LampField)

// ------------------------------------------------------------ billboard: see billboard.js
export { createBillboard } from './billboard.js';

// ------------------------------------------------------------ trees
let TREE_GEO = null;
export function treeGeometries() {
  if (TREE_GEO) return TREE_GEO;
  const trunk = new THREE.CylinderGeometry(0.16, 0.26, 3.4, 7); trunk.translate(0, 1.7, 0);
  const leaf = new THREE.IcosahedronGeometry(1, 1);
  const lp = leaf.attributes.position;
  const nr = mulberry32(4);
  for (let i = 0; i < lp.count; i++) {
    const v = new THREE.Vector3().fromBufferAttribute(lp, i);
    v.multiplyScalar(0.8 + nr() * 0.35);
    lp.setXYZ(i, v.x, v.y * 0.85, v.z);
  }
  leaf.computeVertexNormals();
  TREE_GEO = { trunk, leaf };
  return TREE_GEO;
}

// Leaf material whose vertices sway in the wind (works instanced or not).
export function leafMaterial(color = 0xffffff, wind = 1) {
  const m = new THREE.MeshStandardMaterial({ color, roughness: 0.85, flatShading: true });
  const uWind = uniform(wind);
  // userData.wind keeps the `.value` API; non-enumerable so material.clone() (JSON) skips the node
  Object.defineProperty(m.userData, 'wind', { value: uWind, enumerable: false, configurable: true });
  // sway offset in the leaf's own space, phased by the tree's position (travelling gusts)
  slots(m, {
    position: ({ object }) => {
      const inst = object?.isInstancedMesh;
      const origin = inst ? instanceColumn(object, 3) : modelWorldMatrix.element(3).xyz;
      const p = positionGeometry;
      const ph = PROP_TIME.mul(1.6).add(origin.x.mul(0.31)).add(origin.z.mul(0.23));
      const h = p.y.add(1);
      const off = vec3(
        sin(ph).mul(0.06).add(sin(ph.mul(2.7).add(p.z.mul(3))).mul(0.025)).mul(h).mul(uWind),
        sin(ph.mul(3.7).add(p.x.mul(4)).add(p.z.mul(4))).mul(0.018).mul(uWind),
        cos(ph.mul(0.8)).mul(0.045).add(sin(ph.mul(3.1).add(p.x.mul(3))).mul(0.02)).mul(h).mul(uWind),
      );
      // positionLocal is already instanced: rotate/scale the offset by the instance matrix
      if (!inst) return positionLocal.add(off);
      return positionLocal.add(instanceColumn(object, 0).mul(off.x)).add(instanceColumn(object, 1).mul(off.y)).add(instanceColumn(object, 2).mul(off.z));
    },
  });
  return m;
}

// ------------------------------------------------------------ grandstand crowd
let CROWD = null;
export function crowdTexture() {
  if (CROWD) return CROWD;
  const c = document.createElement('canvas'); c.width = 512; c.height = 128;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#2b2f36'; ctx.fillRect(0, 0, 512, 128);
  const r = mulberry32(9);
  const cols = ['#d32f2f', '#1976d2', '#fbc02d', '#eeeeee', '#388e3c', '#f57c00', '#7b1fa2', '#222'];
  for (let i = 0; i < 1400; i++) {
    ctx.fillStyle = cols[Math.floor(r() * cols.length)];
    const x = r() * 512, y = r() * 128;
    ctx.fillRect(x, y, 4, 6);
    ctx.fillStyle = '#e0b090'; ctx.fillRect(x + 0.5, y - 3, 3, 3);
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.wrapS = t.wrapT = THREE.RepeatWrapping;
  CROWD = t;
  return t;
}

// Crowd "bounce": jump the texture a couple of pixels on a beat (excitement 0..1).
export function animateCrowd(tex, time, excitement = 0.4) {
  if (!tex) return;
  if (tex.isCrowd) { tex.update(time, excitement); return; } // instanced spectators (grandstand.js)
  const beat = Math.sin(time * (6 + excitement * 6)) > 1 - excitement * 1.4;
  tex.offset.y = beat ? 2 / 128 : 0;
  tex.offset.x = excitement > 0.7 ? Math.sin(time * 3) * 0.002 : 0;
}
