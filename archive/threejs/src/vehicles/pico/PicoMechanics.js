// Pico GTi mechanicals: engine bay (transverse 1.6 four with gearbox, intake,
// exhaust manifold, radiator and fan, battery, fluid reservoirs, strut towers),
// the underbody (exhaust line, muffler, fuel tank) and live suspension linkages
// (control arms, MacPherson struts with coil springs, drive shafts, twist-beam
// rear axle) that follow the wheels every frame.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { kitRect, setRectUV } from '../carTextures.js';
import { engineCoverTexture, radiatorTexture } from './picoTextures.js';
import { kitOr } from './PicoInterior.js';
import { mergeStatic } from '../CarModel.js';
import { hazeTexture } from '../carTextures.js';
import { radialSprite } from '../../core/textures.js';

// C1: every solid colour lives on the shared kit atlas; the bay contents sit in
// `m.bayDetail`, rendered only with the bonnet open or the camera close.
let KM = null; // the model being built (kit lookups need its shared materials)

const V = (x, y, z) => new THREE.Vector3(x, y, z);

function tube(points, r, mat, seg = 24, radial = 8) {
  const curve = new THREE.CatmullRomCurve3(points.map((p) => (p.isVector3 ? p : V(...p))));
  return kitOr(KM, new THREE.TubeGeometry(curve, Math.ceil(seg * 0.6), r, Math.max(4, radial - 2), false), mat);
}

function box(w, h, d, mat, r = 0.015) {
  return kitOr(KM, new RoundedBoxGeometry(w, h, d, 1, Math.min(r, w / 2.1, h / 2.1, d / 2.1)), mat);
}
const mesh = (g, mat) => kitOr(KM, g, mat);

// a coil spring of unit length along +Y (scaled in Y as the suspension moves)
function springGeometry(radius, wire, turns) {
  const pts = [];
  const n = turns * 12;
  for (let i = 0; i <= n; i++) {
    const t = i / n, a = t * turns * Math.PI * 2;
    pts.push(V(Math.cos(a) * radius, t, Math.sin(a) * radius));
  }
  return new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), n, wire, 4, false);
}

// unit-length link along +Y from 0 to 1
function linkGeometry(r0, r1 = r0, seg = 8) {
  const g = new THREE.CylinderGeometry(r1, r0, 1, seg, 1);
  g.translate(0, 0.5, 0);
  return g;
}

export function buildMechanics(m) {
  const B = m.B;
  KM = m;
  const M = {
    block: 'block', alu: 'steel', black: 'trim', rubber: 'rubber', exhaust: 'exhaustPipe', heat: 'chrome',
    yellow: 'amber', red: 'red', blue: 'helmet3', spring: 'red', strut: 'darkChrome', chromeRod: 'chrome', arm: 'trim',
    cover: new THREE.MeshStandardMaterial({ map: engineCoverTexture(), roughness: 0.55, metalness: 0.2 }),
    // translucent plastic (no transmission: that would add a full extra scene pass)
    tank: new THREE.MeshStandardMaterial({ color: 0xe8e6dc, roughness: 0.35, transparent: true, opacity: 0.8, depthWrite: false }),
    coolant: new THREE.MeshStandardMaterial({ color: 0xff3fa4, emissive: 0x401028, roughness: 0.3 }),
    radiator: new THREE.MeshStandardMaterial({ map: radiatorTexture(), metalness: 0.6, roughness: 0.6 }),
    bay: new THREE.MeshStandardMaterial({ color: 0x17181a, roughness: 0.8, side: THREE.DoubleSide }),
  };
  m.mechMats = M;
  for (const v of Object.values(M)) if (typeof v !== 'string') m.mats.push(v);
  const root = m.body;
  // bay contents: only drawn with the bonnet open / camera close
  const body = (m.bayDetail = new THREE.Group());
  body.name = 'bayDetail';
  root.add(body);
  m.animated.push(body);
  const zW = m.zF, zFw = m.zOf(B.uWB) + 0.05;
  const bayZ0 = zFw + 0.02, bayZ1 = m.zOf(0.95);
  // underside of the bonnet at z: every bay part keeps its top below this
  const hy = (z, x = 0) => m.topPoint(x, z).y - 0.035;

  // ---------------------------------------------------------------- bay shell
  for (const sd of [-1, 1]) {
    // inner wing apron: follows the bonnet line and stays inside the narrowing nose
    const ap = [], N = 16;
    for (let k = 0; k <= N; k++) {
      const z = bayZ0 + (bayZ1 - bayZ0) * (k / N);
      const x = sd * Math.min(0.6, m.hw(m.uOf(z)) * 0.86);
      ap.push(x, hy(z, x) - 0.012, z, x, B.rideHeight + 0.12, z);
    }
    const apIdx = [];
    for (let k = 0; k < N; k++) { const i = k * 2; apIdx.push(i, i + 1, i + 3, i, i + 3, i + 2); }
    const apG = new THREE.BufferGeometry();
    apG.setAttribute('position', new THREE.Float32BufferAttribute(ap, 3));
    apG.setIndex(apIdx);
    apG.computeVertexNormals();
    root.add(new THREE.Mesh(apG, M.bay));
    // strut tower
    const tTop = hy(zW - 0.04, sd * 0.55) - 0.03;
    const tower = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.13, 0.22, 12), M.bay);
    tower.position.set(sd * 0.55, tTop - 0.13, zW - 0.04);
    const top = mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.03, 12), M.alu);
    top.position.set(sd * 0.55, tTop - 0.015, zW - 0.04);
    const nut = mesh(new THREE.CylinderGeometry(0.018, 0.018, 0.03, 6), M.chromeRod);
    nut.position.set(sd * 0.55, tTop + 0.005, zW - 0.04);
    m.strutTop = m.strutTop || {};
    m.strutTop[sd] = tTop;
    root.add(tower); body.add(top, nut);
  }
  const fwTop = hy(bayZ0 + 0.02) - 0.01;
  const firewall = new THREE.Mesh(new THREE.PlaneGeometry(1.2, fwTop - B.rideHeight - 0.08), M.bay);
  firewall.position.set(0, (fwTop + B.rideHeight + 0.08) / 2, bayZ0);
  root.add(firewall);
  const bayFloor = new THREE.Mesh(new THREE.PlaneGeometry(1.2, bayZ1 - bayZ0), M.bay);
  bayFloor.rotation.x = -Math.PI / 2;
  bayFloor.position.set(0, B.rideHeight + 0.06, (bayZ0 + bayZ1) / 2);
  root.add(bayFloor);
  // radiator support + bonnet latch
  const supY = hy(bayZ1 - 0.06) - 0.04;
  const support = box(1.2, 0.05, 0.08, M.black);
  support.position.set(0, supY, bayZ1 - 0.06);
  const latch = box(0.08, 0.04, 0.04, M.alu, 0.008);
  latch.position.set(0, supY + 0.03, bayZ1 - 0.05);
  body.add(support, latch);

  // ---------------------------------------------------------------- radiator + fan
  const radY = supY - 0.22;
  const rad = new THREE.Mesh(new THREE.BoxGeometry(1.0, 0.38, 0.04), M.radiator);
  rad.position.set(0, radY, bayZ1 - 0.11);
  body.add(rad);
  const shroud = mesh(new THREE.TorusGeometry(0.17, 0.025, 6, 20), M.black);
  shroud.position.set(-0.2, radY, bayZ1 - 0.15);
  body.add(shroud);
  const fan = new THREE.Group();
  fan.position.set(-0.2, radY, bayZ1 - 0.15);
  const bladeG = new THREE.BoxGeometry(0.05, 0.15, 0.008);
  bladeG.translate(0, 0.085, 0);
  const blades = new THREE.Group();
  setRectUV(bladeG, kitRect('trim'), 'solid');
  for (let k = 0; k < 7; k++) {
    const b = new THREE.Mesh(bladeG, m.S.kit);
    b.rotation.z = (k / 7) * Math.PI * 2;
    b.rotation.y = 0.35;
    blades.add(b);
  }
  fan.add(blades, mesh(new THREE.CylinderGeometry(0.035, 0.035, 0.05, 10).rotateX(Math.PI / 2), M.block));
  mergeStatic(blades);
  // motion blur disc: fades in as the blades get too fast to see
  const fanBlurM = new THREE.MeshBasicMaterial({ map: radialSprite('fanBlur', [[0, 'rgba(30,30,32,0.95)'], [0.25, 'rgba(14,14,15,0.7)'], [0.9, 'rgba(10,10,11,0.55)'], [1, 'rgba(0,0,0,0)']]), transparent: true, opacity: 0, depthWrite: false });
  m.mats.push(fanBlurM);
  const fanBlur = new THREE.Mesh(new THREE.CircleGeometry(0.17, 20), fanBlurM);
  fanBlur.position.z = -0.012; fanBlur.rotation.y = Math.PI;
  fanBlur.visible = false;
  fanBlur.userData.keep = true;
  body.add(fan);
  fan.parent.add(fanBlur); fanBlur.position.add(fan.position);
  m.animated.push(fan, fanBlur);
  m.fan = fan; m.fanBlades = blades; m.fanBlur = fanBlur; m.fanBlurMat = fanBlurM;

  // ---------------------------------------------------------------- engine (rocks on its mounts)
  const eng = new THREE.Group();
  eng.position.set(0.02, Math.min(hy(zW + 0.08), hy(zW + 0.2)) - 0.38, zW + 0.08);
  const block = box(0.6, 0.36, 0.34, M.block, 0.03);
  const head = box(0.58, 0.12, 0.3, M.alu, 0.03);
  head.position.y = 0.24;
  const cover = box(0.52, 0.06, 0.26, M.black, 0.025);
  cover.position.y = 0.33;
  const coverTop = new THREE.Mesh(new THREE.PlaneGeometry(0.5, 0.24), M.cover);
  coverTop.rotation.x = -Math.PI / 2;
  coverTop.position.y = 0.362;
  const oilCap = mesh(new THREE.CylinderGeometry(0.03, 0.03, 0.025, 10), M.yellow);
  oilCap.position.set(-0.2, 0.375, -0.06);
  const dip = mesh(new THREE.TorusGeometry(0.018, 0.005, 4, 10), M.yellow);
  dip.position.set(0.18, 0.31, 0.17);
  // intake runners toward the firewall into a plenum
  const plenum = mesh(new THREE.CapsuleGeometry(0.05, 0.42, 3, 8).rotateZ(Math.PI / 2), M.black);
  plenum.position.set(0, 0.22, -0.3);
  eng.add(block, head, cover, coverTop, oilCap, dip, plenum);
  for (let k = 0; k < 4; k++) {
    const x = -0.21 + k * 0.14;
    eng.add(tube([[x, 0.22, -0.13], [x, 0.3, -0.2], [x, 0.26, -0.3]], 0.024, M.black, 10, 8));
  }
  // exhaust manifold + heat shield on the radiator side
  for (let k = 0; k < 4; k++) {
    const x = -0.21 + k * 0.14;
    eng.add(tube([[x, 0.18, 0.15], [x * 0.6, 0.08, 0.24], [0.0, -0.12, 0.26]], 0.02, M.exhaust, 10, 8));
  }
  const shield = mesh(new THREE.PlaneGeometry(0.56, 0.24), M.heat);
  shield.position.set(0, 0.08, 0.29);
  shield.rotation.x = -0.25;
  eng.add(shield);
  // gearbox on the left end, alternator + belt on the right
  const gb = box(0.3, 0.3, 0.3, M.alu, 0.04);
  gb.position.set(0.44, -0.04, -0.02);
  eng.add(gb);
  const alt = mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.1, 10).rotateZ(Math.PI / 2), M.alu);
  alt.position.set(-0.35, 0.05, 0.12);
  const pulley = mesh(new THREE.TorusGeometry(0.075, 0.01, 4, 14).rotateY(Math.PI / 2), M.rubber);
  pulley.position.set(-0.33, -0.05, 0.05);
  eng.add(alt, pulley);
  mergeStatic(eng);
  body.add(eng);
  m.animated.push(eng);
  m.engine = eng;
  m.engineBase = eng.position.clone();
  // heat shimmer above the exhaust manifold (rises after revs)
  const hzM = new THREE.MeshBasicMaterial({ map: hazeTexture().clone(), transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
  hzM.map.needsUpdate = true;
  m.mats.push(hzM);
  const hz = new THREE.Mesh(new THREE.PlaneGeometry(0.5, 0.3), hzM);
  hz.position.set(eng.position.x, eng.position.y + 0.3, eng.position.z + 0.27);
  hz.rotation.x = -0.2;
  hz.visible = false;
  hz.userData.keep = hz.userData.noShadow = true;
  body.add(hz);
  m.animated.push(hz);
  m.bayHaze = hz;
  m.bayHazeMat = hzM;

  // airbox and intake hose to the throttle body
  const abY = hy(bayZ1 - 0.17, -0.36) - 0.1;
  const airbox = box(0.3, 0.15, 0.26, M.black, 0.03);
  airbox.position.set(-0.36, abY, bayZ1 - 0.3);
  body.add(airbox);
  const engTop = eng.position.y + 0.22;
  const hose = tube([V(-0.36, abY, bayZ1 - 0.44), V(-0.25, Math.min(abY, engTop), zW - 0.1), V(-0.05, engTop - 0.02, zW - 0.2)], 0.04, M.rubber, 16, 10);
  hose.userData.keep = true;
  body.add(hose);
  m.animated.push(hose);
  {
    // weight 0 at the airbox → 1 at the throttle body (TubeGeometry: rings of radial+1)
    const P = hose.geometry.attributes.position, n = P.count, rs = hose.geometry.parameters.radialSegments + 1;
    const rings = n / rs;
    m.hose = { mesh: hose, rest: P.array.slice(), w: Float32Array.from({ length: n }, (_, i) => Math.floor(i / rs) / (rings - 1)) };
  }
  // battery
  const bY = hy(zFw + 0.3, 0.4) - 0.13;
  const batt = box(0.24, 0.18, 0.17, M.black, 0.012);
  batt.position.set(0.4, bY, zFw + 0.22);
  const tp = mesh(new THREE.CylinderGeometry(0.012, 0.012, 0.03, 8), M.red);
  tp.position.set(0.48, bY + 0.1, zFw + 0.22);
  const tn = mesh(new THREE.CylinderGeometry(0.012, 0.012, 0.03, 8), M.black);
  tn.position.set(0.32, bY + 0.1, zFw + 0.22);
  body.add(batt, tp, tn);
  // fluid reservoirs
  const res = (x, z, w, h, d, cap) => {
    const y = hy(z + d / 2, x) - h / 2 - 0.04;
    const t = box(w, h, d, M.tank, 0.02);
    t.position.set(x, y, z);
    const c = mesh(new THREE.CylinderGeometry(0.028, 0.028, 0.03, 10), cap);
    c.position.set(x, y + h / 2 + 0.012, z);
    body.add(t, c);
    return t;
  };
  const cool = res(-0.46, zFw + 0.25, 0.12, 0.14, 0.16, M.black);
  const fluid = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.07, 0.15), M.coolant);
  fluid.position.set(-0.46, cool.position.y - 0.03, zFw + 0.25);
  body.add(fluid);
  res(-0.48, bayZ1 - 0.2, 0.1, 0.12, 0.14, M.blue);
  res(0.2, zFw + 0.12, 0.08, 0.08, 0.06, M.yellow);
  // wiring loom
  const lY = hy(zFw + 0.05) - 0.06;
  body.add(tube([V(0.4, bY + 0.05, zFw + 0.12), V(0.25, lY, zFw + 0.05), V(-0.3, lY, zFw + 0.05), V(-0.5, lY - 0.04, zFw + 0.4)], 0.012, M.rubber, 20, 6));
  // bonnet prop rod (raised when the bonnet opens)
  const prop = new THREE.Group();
  prop.position.set(-0.52, supY, bayZ1 - 0.08);
  const rod = mesh(linkGeometry(0.006, 0.006, 6), M.alu);
  rod.scale.y = 0.62;
  prop.add(rod);
  prop.rotation.x = -Math.PI / 2;
  body.add(prop);
  m.animated.push(prop);
  m.propRod = prop;

  // ---------------------------------------------------------------- underbody
  const tipX = m.exhaustX;
  const ex = tube([V(0.0, 0.3, zW + 0.3), V(0.05, 0.2, zW - 0.2), V(0.1, B.rideHeight + 0.05, 0.2), V(0.1, B.rideHeight + 0.05, -0.9),
    V(tipX * 0.8, B.rideHeight + 0.07, -1.45)], 0.03, M.exhaust, 34, 8);
  root.add(ex);
  const cat = mesh(new THREE.CapsuleGeometry(0.06, 0.25, 3, 8).rotateX(Math.PI / 2), M.heat);
  cat.position.set(0.08, B.rideHeight + 0.08, 0.45);
  const muffler = mesh(new THREE.CapsuleGeometry(0.1, 0.36, 3, 10).rotateZ(Math.PI / 2), M.exhaust);
  muffler.scale.set(1, 0.7, 1);
  muffler.position.set(tipX * 0.7, B.rideHeight + 0.1, -1.55);
  const tank = box(0.8, 0.2, 0.5, M.black, 0.05);
  tank.position.set(-0.1, B.rideHeight + 0.12, -0.75);
  root.add(cat, muffler, tank);

  // ---------------------------------------------------------------- suspension links (root space)
  const S = { links: [] };
  const add = (geo, mat, a, b) => {
    // each link keeps its own (non-rendered) transform holder and a private
    // copy of the unit geometry with its kit cell baked into the UVs
    const g = geo.clone();
    const mesh = kitOr(m, g, mat);
    S.links.push({ mesh, a, b });
    return mesh;
  };
  const armG = linkGeometry(0.018, 0.022, 6);
  const strutG = linkGeometry(0.032, 0.026, 8);
  const rodG = linkGeometry(0.012, 0.012, 6);
  const shaftG = linkGeometry(0.022, 0.022, 8);
  const springG = springGeometry(0.06, 0.009, 6);
  const rideH = B.rideHeight;
  for (const w of m.wheels) {
    const sd = w.side, i = m.wheels.indexOf(w);
    // a: point fixed to the body (body space); b: point on the wheel carrier (offset from the hub, root space)
    if (w.front) {
      add(armG, M.arm, V(sd * 0.36, rideH + 0.08, w.z + 0.16), { wheel: i, off: V(-sd * 0.1, -0.12, 0) });
      add(armG, M.arm, V(sd * 0.36, rideH + 0.08, w.z - 0.16), { wheel: i, off: V(-sd * 0.1, -0.12, 0) });
      add(strutG, M.strut, { wheel: i, off: V(-sd * 0.13, 0.08, -0.03) }, V(sd * 0.55, m.strutTop[sd] - 0.04, w.z - 0.04));
      add(rodG, M.chromeRod, V(sd * 0.55, m.strutTop[sd] - 0.04, w.z - 0.04), { wheel: i, off: V(-sd * 0.13, 0.08, -0.03), frac: 0.45 });
      add(springG, M.spring, { wheel: i, off: V(-sd * 0.13, 0.08, -0.03), frac: 0.35 }, V(sd * 0.55, m.strutTop[sd] - 0.08, w.z - 0.04));
      add(shaftG, M.black, V(sd * 0.14, 0.3, w.z + 0.04), { wheel: i, off: V(-sd * 0.1, 0, 0) });
      add(rodG, M.arm, V(sd * 0.3, rideH + 0.2, w.z - 0.22), { wheel: i, off: V(-sd * 0.1, 0.0, -0.15) }); // track rod
    } else {
      add(armG, M.arm, V(sd * 0.55, rideH + 0.18, w.z + 0.48), { wheel: i, off: V(-sd * 0.1, 0, 0) });
      add(strutG, M.strut, { wheel: i, off: V(-sd * 0.14, -0.04, -0.08) }, V(sd * 0.5, 0.64, w.z - 0.14));
      add(springG, M.spring, { wheel: i, off: V(-sd * 0.26, -0.02, 0.08) }, V(sd * 0.46, 0.52, w.z + 0.08));
    }
  }
  // rear twist beam between the two trailing arms
  add(linkGeometry(0.035, 0.035, 8), M.arm, { wheel: 2, off: V(-0.12, 0, 0.2) }, { wheel: 3, off: V(0.12, 0, 0.2) });
  // front anti-roll bar
  add(linkGeometry(0.012, 0.012, 6), M.arm, V(0.42, rideH + 0.14, m.zF - 0.25), V(-0.42, rideH + 0.14, m.zF - 0.25));
  // concatenate every link into one dynamic geometry
  let nv = 0, ni = 0;
  for (const L of S.links) { L.v0 = nv; nv += L.mesh.geometry.attributes.position.count; ni += L.mesh.geometry.index ? L.mesh.geometry.index.count : L.mesh.geometry.attributes.position.count; }
  const pos = new Float32Array(nv * 3), nor = new Float32Array(nv * 3), uv = new Float32Array(nv * 2), idx = new Uint32Array(ni);
  let ii = 0;
  for (const L of S.links) {
    const g = L.mesh.geometry;
    uv.set(g.attributes.uv.array, L.v0 * 2);
    if (g.index) for (const k of g.index.array) idx[ii++] = k + L.v0;
    else for (let k = 0; k < g.attributes.position.count; k++) idx[ii++] = k + L.v0;
  }
  const mg = new THREE.BufferGeometry();
  mg.setAttribute('position', new THREE.BufferAttribute(pos, 3).setUsage(THREE.DynamicDrawUsage));
  mg.setAttribute('normal', new THREE.BufferAttribute(nor, 3).setUsage(THREE.DynamicDrawUsage));
  mg.setAttribute('uv', new THREE.BufferAttribute(uv, 2));
  mg.setIndex(new THREE.BufferAttribute(idx, 1));
  mg.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 0.4, 0), B.length * 0.7);
  const linksMesh = new THREE.Mesh(mg, m.S.kit);
  linksMesh.castShadow = true;
  linksMesh.frustumCulled = false;
  m.root.add(linksMesh);
  S.mesh = linksMesh;
  m.susp = S;
  KM = null;
}

const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _d = new THREE.Vector3(), _up = new THREE.Vector3(0, 1, 0);

// resolve an endpoint into root space
function point(m, p, out) {
  if (p.isVector3) return out.copy(p).applyMatrix4(m.body.matrix);
  const w = m.wheels[p.wheel];
  out.set(w.group.position.x + p.off.x, w.group.position.y + p.off.y, w.group.position.z + p.off.z);
  return out;
}

const _n = new THREE.Vector3();
export function updateSuspension(m) {
  if (!m.susp) return;
  m.body.updateMatrix();
  const dp = m.susp.mesh.geometry.attributes.position.array, dn = m.susp.mesh.geometry.attributes.normal.array;
  for (const L of m.susp.links) {
    point(m, L.a, _a);
    point(m, L.b, _b);
    // a fraction moves that end part of the way toward the other one (spring seats, damper rod)
    if (L.a.frac !== undefined) _a.lerp(_b, L.a.frac);
    else if (L.b.frac !== undefined) _b.lerp(_a, L.b.frac);
    _d.subVectors(_b, _a);
    const len = _d.length();
    if (len < 1e-4) continue;
    L.mesh.position.copy(_a);
    L.mesh.quaternion.setFromUnitVectors(_up, _d.multiplyScalar(1 / len));
    L.mesh.scale.set(1, len, 1);
    // bake into the shared buffer (normals: rotation only, the links are thin)
    L.mesh.updateMatrix();
    const src = L.mesh.geometry.attributes, e = L.mesh.matrix.elements, q = L.mesh.quaternion;
    const P = src.position.array, N = src.normal.array, o = L.v0 * 3;
    for (let k = 0, n = src.position.count * 3; k < n; k += 3) {
      const x = P[k], y = P[k + 1], z = P[k + 2];
      dp[o + k] = e[0] * x + e[4] * y + e[8] * z + e[12];
      dp[o + k + 1] = e[1] * x + e[5] * y + e[9] * z + e[13];
      dp[o + k + 2] = e[2] * x + e[6] * y + e[10] * z + e[14];
      _n.set(N[k], N[k + 1], N[k + 2]).applyQuaternion(q);
      dn[o + k] = _n.x; dn[o + k + 1] = _n.y; dn[o + k + 2] = _n.z;
    }
  }
  m.susp.mesh.geometry.attributes.position.needsUpdate = true;
  m.susp.mesh.geometry.attributes.normal.needsUpdate = true;
}
