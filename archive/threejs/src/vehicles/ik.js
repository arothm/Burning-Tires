// Two-bone IK shared by the hero interior and the platform driver.
import * as THREE from 'three';

const _d = new THREE.Vector3(), _q = new THREE.Vector3();
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

// start s, target t (clamped in place when out of reach), bone lengths a/b,
// pole hint (which way the joint bends) → joint position e
export function solveTwoBone(s, t, a, b, pole, e) {
  _d.subVectors(t, s);
  let d = _d.length();
  const maxD = a + b - 1e-3;
  if (d > maxD) { t.copy(s).addScaledVector(_d, maxD / d); d = maxD; _d.subVectors(t, s); }
  d = Math.max(d, Math.abs(a - b) + 1e-3);
  const dir = _d.normalize();
  const cosA = clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1);
  const sinA = Math.sqrt(1 - cosA * cosA);
  _q.copy(pole).addScaledVector(dir, -pole.dot(dir)).normalize();
  e.copy(s).addScaledVector(dir, a * cosA).addScaledVector(_q, a * sinA);
  return e;
}
