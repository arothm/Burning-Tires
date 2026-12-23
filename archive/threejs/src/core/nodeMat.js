// Helpers for TSL material work (the WebGPU renderer has no onBeforeCompile).
//
// slots(mat, { color, roughness, metalness, normal, emissive, clearcoat, position, opacity, ao })
//   installs node slots on any material (a classic MeshStandardMaterial is turned
//   into its node version by the renderer and keeps them). Each slot is a function
//   (ctx) => node, built lazily per material compile, so it can read the material's
//   maps as they are at that time; ctx = { material, object, geometry }.
//   Defaults to build on: materialColor (color × map), materialRoughness,
//   materialMetalness, materialNormal (with the normal map), materialEmissive.
// U({ name: value }) makes TSL uniforms that keep the `.value` API.
import * as THREE from 'three';
import {
  Fn, uniform, uniformArray, vec2, vec3, vec4, float, fract, sin, cos, dot, floor, attribute, select,
  modelViewMatrix, cameraProjectionMatrix, screenSize, mrt,
} from 'three/tsl';

const SLOT = {
  color: 'colorNode', roughness: 'roughnessNode', metalness: 'metalnessNode', normal: 'normalNode',
  emissive: 'emissiveNode', clearcoat: 'clearcoatNode', position: 'positionNode', opacity: 'opacityNode',
  ao: 'aoNode', mask: 'maskNode', output: 'outputNode', fragment: 'fragmentNode', vertex: 'vertexNode',
};

// The shadow pass builds a material's colorNode inside its own depth material, only for the
// alpha; material references (materialColor, maps...) would then read that material. A colour
// slot is opaque there instead (alpha-tested cut-outs use map / maskShadowNode).
export function slots(mat, parts) {
  for (const [k, fn] of Object.entries(parts)) {
    if (!SLOT[k]) throw new Error('nodeMat.slots: unknown slot ' + k);
    mat[SLOT[k]] = Fn((_, b) => (k === 'color' && b.material.isShadowPassMaterial
      ? vec4(0, 0, 0, 1)
      : fn({ material: b.material, object: b.object, geometry: b.geometry })))();
  }
  mat.needsUpdate = true;
  return mat;
}

export function U(obj) {
  const o = {};
  for (const [k, v] of Object.entries(obj)) o[k] = Array.isArray(v) ? uniformArray(v) : uniform(v);
  return o;
}

// GLSL-style hashes used by the old shader patches (same constants, same look)
export const hash31 = (p) => fract(sin(dot(p, vec3(127.1, 311.7, 74.7))).mul(43758.5453));
export const hash33 = (p) => fract(sin(vec3(
  dot(p, vec3(127.1, 311.7, 74.7)), dot(p, vec3(269.5, 183.3, 246.1)), dot(p, vec3(113.5, 271.9, 124.6)),
)).mul(43758.5453));
export const cell = (p, k) => floor(p.mul(k));

// ---------------------------------------------------------------- point sprites
// WebGPU has no point sizes, so a THREE.Points cloud becomes instanced camera-facing quads.
// spriteGeometry(g) turns the geometry into that in place: every attribute it already has
// (position, colour, size...) steps once per instance, so the code that writes them keeps
// working, and a 'corner' attribute (-0.5..0.5) spans the quad. `count` limits the
// instances drawn (what setDrawRange did for points). Use with new THREE.Mesh(g, mat).
export function spriteGeometry(g, count) {
  const n = g.attributes.position.count;
  for (const a of Object.values(g.attributes)) { a.isInstancedBufferAttribute = true; a.meshPerAttribute = 1; }
  g.setAttribute('corner', new THREE.Float32BufferAttribute([-0.5, -0.5, 0.5, -0.5, 0.5, 0.5, -0.5, 0.5], 2));
  g.setIndex([0, 1, 2, 0, 2, 3]);
  g.isInstancedBufferGeometry = true;
  g.instanceCount = count ?? n;
  g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e7);
  return g;
}
export const spriteCorner = /*@__PURE__*/ attribute('corner', 'vec2');
// gl_PointCoord: 0..1, y down
export const pointCoord = /*@__PURE__*/ vec2(spriteCorner.x.add(0.5), float(0.5).sub(spriteCorner.y));
// clip position of a quad of `size` world units (scalar or vec2) around local point `center`;
// `rotation` (radians) optional; `visible` (bool node) optional, hidden quads leave the view
export function spriteClip(center, size, { rotation = null, visible = null } = {}) {
  let c = spriteCorner;
  if (rotation) { const co = cos(rotation), si = sin(rotation); c = vec2(co.mul(c.x).sub(si.mul(c.y)), si.mul(c.x).add(co.mul(c.y))); }
  const mv = modelViewMatrix.mul(vec4(center, 1));
  const clip = cameraProjectionMatrix.mul(vec4(mv.xy.add(c.mul(size)), mv.z, mv.w));
  return visible ? select(visible, clip, vec4(2, 2, 2, 1)) : clip;
}
// view depth (positive) of a local point
export const viewDepth = (center) => modelViewMatrix.mul(vec4(center, 1)).z.negate();
// world size of a sprite that was `px` pixels at distance `depth` (gl_PointSize conversions)
export const pxToWorld = (px, depth) => float(px).mul(depth).mul(2).div(cameraProjectionMatrix.element(1).y.mul(screenSize.y));

// ---------------------------------------------------------------- effect output
// Effects (glows, smoke, holograms, skies) compute their whole colour themselves. fxOut(m)
// moves a material's fragmentNode to outputNode, so the renderer still feeds the scene pass's
// G-buffer targets, and writes zeros there: under any blending a zero leaves the normals,
// material and velocity of the surface behind untouched (SSR, AO and TRAA ignore the effect).
// Outside the scene pass (probes, reflectors, bakes) the material renders as usual.
let _renderer = null;
export function setFxRenderer(r) { _renderer = r; }
const ZERO = vec4(0);
let _zeroMRT = null;
export function fxOut(m) {
  if (m.fragmentNode) { m.outputNode = m.fragmentNode; m.fragmentNode = null; }
  Object.defineProperty(m, 'mrtNode', {
    configurable: true,
    get() {
      if (!_renderer?.getMRT()) return null;
      return _zeroMRT || (_zeroMRT = mrt({ normal: ZERO, material: ZERO, velocity: ZERO }));
    },
    set() {},
  });
  return m;
}

// a colour node that is opaque in the shadow pass (see slots)
export const shadowOpaque = (node) => Fn((_, b) => (b.material.isShadowPassMaterial ? vec4(0, 0, 0, 1) : node))();
