// Pico GTi cabin: dashboard with working analogue gauges and a digital gear
// readout, infotainment screen, vents, switchgear, 3-spoke wheel with paddles and
// stalks, pedals, H-pattern gear lever, handbrake, sport seats with belts, rear
// bench, boot, headliner, mirrors, visors, airbags, and a driver whose arms and
// legs follow the wheel and pedals with two-bone IK.
//
// C1 budget: almost every part maps onto the shared kit atlas (one material,
// merged per pivot); the cabin is split into an always-visible core (seats,
// driver, wheel, dash top, rear bench, mirror) and `m.cabDetail`, which only
// renders when the camera is close, a door or the tailgate is open, or a view
// asks for it (PicoModel._gateDetail).
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { solveTwoBone } from '../ik.js';
import { kitRect, setRectUV } from '../carTextures.js';
import { dialTexture, gearReadout, screenTexture, DIAL_START, DIAL_SWEEP } from './picoTextures.js';
import { radialSprite } from '../../core/textures.js';
import { mergeStatic } from '../CarModel.js';

const V = (x, y, z) => new THREE.Vector3(x, y, z);
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
// kit cells drawn as textures (UVs fit into the cell) rather than solid swatches
const FIT = new Set(['seat', 'dash', 'grille', 'vent', 'gauge', 'suit', 'carbon']);

// a mesh on the kit atlas (`mat` is a cell name) or on its own material
export function kitOr(m, geo, mat) {
  if (typeof mat !== 'string') return new THREE.Mesh(geo, mat);
  setRectUV(geo, kitRect(mat), FIT.has(mat) ? 'fit' : 'solid');
  return new THREE.Mesh(geo, m.S.kit);
}
// rounded box; small parts get fewer bevel segments (C1 triangle diet)
function rbox(m, w, h, d, mat, r = 0.02, seg) {
  seg ??= Math.max(w, h, d) > 0.3 ? 2 : 1;
  return kitOr(m, new RoundedBoxGeometry(w, h, d, seg, Math.min(r, w / 2.05, h / 2.05, d / 2.05)), mat);
}

// unit-length limb along +Y (scaled to the bone length every frame)
function limbGeometry(r0, r1) {
  const g = new THREE.CylinderGeometry(r1, r0, 1, 8, 1);
  g.translate(0, 0.5, 0);
  return g;
}

const GATE = { 1: [0.035, 0.05], 2: [0.035, -0.05], 3: [0, 0.05], 4: [0, -0.05], 5: [-0.035, 0.05], 6: [-0.035, -0.05], [-1]: [-0.07, -0.05], 0: [0, 0] };

export function buildInterior(m, opts) {
  const B = m.B, body = m.body;
  const rb = (w, h, d, mat, r, seg) => rbox(m, w, h, d, mat, r, seg);
  const mk = (geo, mat) => kitOr(m, geo, mat);
  // own materials: only what animates or glows on its own
  const M = {
    dash: 'dash', soft: 'alcantara', trim: 'interior', gloss: 'gloss', alu: 'steel', seat: 'seat', bolster: 'blackPlastic',
    carpet: 'carpet', headliner: 'headliner', rubber: 'rubber', belt: 'belt', red: 'red',
    headlinerIn: new THREE.MeshStandardMaterial({ color: 0x55575c, roughness: 0.95, side: THREE.BackSide }),
    screen: new THREE.MeshBasicMaterial({ map: screenTexture(), toneMapped: false }),
    hazard: new THREE.MeshStandardMaterial({ color: 0x400808, emissive: 0xff2010, emissiveIntensity: 0, roughness: 0.3 }),
    dome: new THREE.MeshStandardMaterial({ color: 0xcfcfc8, emissive: 0xfff2d8, emissiveIntensity: 0, roughness: 0.4 }),
    airbag: new THREE.MeshStandardMaterial({ color: 0xe8e6e0, roughness: 0.95 }),
    // needles glow at night (bloom picks up the emissive)
    needle: new THREE.MeshStandardMaterial({ color: 0x300804, emissive: 0xff3b22, emissiveIntensity: 1, roughness: 0.4 }),
  };
  m.cabMats = M;
  for (const v of Object.values(M)) if (typeof v !== 'string') m.mats.push(v);
  const I = (m.cab = {});
  // detail group: hidden unless the camera is close / something is open
  const D = (m.cabDetail = new THREE.Group());
  D.name = 'cabDetail';
  body.add(D);
  m.animated.push(D);
  const belt = m.surf(B.uB, B.cabinWidth, m.nyTop(B.cabinWidth)).y;
  const zFw = m.zOf(B.uWB) - 0.02; // windscreen base
  const zDash = zFw - 0.3;
  const floorY = B.rideHeight + 0.07;
  const dx = 0.35; // driver (+X, left-hand drive)
  const hipZ = 0.0, hipY = floorY + 0.24;
  I.dx = dx; I.floorY = floorY;

  // ---------------------------------------------------------------- floor & shell trim
  const floor = mk(new THREE.PlaneGeometry(1.5, 2.0), M.carpet);
  floor.rotation.x = -Math.PI / 2;
  floor.position.set(0, floorY, -0.15);
  body.add(floor);
  const tunnel = rb(0.24, 0.16, 1.2, M.carpet, 0.06, 1);
  tunnel.position.set(0, floorY + 0.07, 0.1);
  const footwell = mk(new THREE.PlaneGeometry(1.4, 0.45), M.carpet);
  footwell.position.set(0, floorY + 0.16, zDash + 0.32);
  footwell.rotation.x = -0.9;
  D.add(tunnel, footwell);
  for (const s of [-1, 1]) {
    const sill = rb(0.12, 0.1, 1.4, M.trim, 0.02, 1);
    sill.position.set(s * 0.72, floorY + 0.03, -0.05);
    const kick = rb(0.04, 0.3, 0.4, M.trim, 0.015, 1);
    kick.position.set(s * 0.73, floorY + 0.2, zDash + 0.18);
    const bp = rb(0.06, belt - floorY + 0.4, 0.1, M.trim, 0.02, 1);
    bp.position.set(s * 0.73, (belt + floorY + 0.4) / 2, m.zOf(B.uB) - 0.02);
    const side = rb(0.05, belt - floorY - 0.05, 0.9, M.trim, 0.02, 1);
    side.position.set(s * 0.7, (belt + floorY - 0.05) / 2 + 0.02, -0.95);
    body.add(bp, side); // seen through the side glass
    D.add(sill, kick);
  }
  // headliner and inner side of roof/pillars
  const zR0 = m.zOf(B.uRR) + 0.02, zR1 = m.zOf(B.uRF) - 0.02;
  const hl = mk(new THREE.PlaneGeometry(m.hw(0.4) * B.roofWidth * 1.9, zR1 - zR0, 4, 1), M.headliner);
  hl.rotation.x = Math.PI / 2;
  hl.position.set(0, B.roofHeight - 0.035, (zR0 + zR1) / 2);
  body.add(hl);
  // the static greenhouse paint (roof + pillars) gets a fabric inner face
  if (m.roofMesh) {
    const inner = new THREE.Mesh(m.roofMesh.geometry, M.headlinerIn);
    inner.userData.keep = inner.userData.noDent = true;
    body.add(inner);
  }
  const dome = rb(0.14, 0.012, 0.08, M.dome, 0.005, 1);
  dome.position.set(0, B.roofHeight - 0.042, zR1 - 0.18);
  D.add(dome);
  for (const s of [-1, 1]) {
    const visor = rb(0.36, 0.012, 0.16, M.headliner, 0.006, 1);
    visor.position.set(s * 0.33, B.roofHeight - 0.05, zR1 - 0.06);
    visor.rotation.x = -0.12;
    const grab = mk(new THREE.TorusGeometry(0.06, 0.008, 4, 8, Math.PI), M.trim);
    grab.position.set(s * 0.62, B.roofHeight - 0.08, -0.4);
    grab.rotation.set(0, Math.PI / 2, Math.PI);
    body.add(visor);
    D.add(grab);
  }
  // rear-view mirror (visible through the windscreen)
  const rvm = rb(0.24, 0.065, 0.03, M.trim, 0.012, 1);
  rvm.position.set(0, B.roofHeight - 0.12, zR1 - 0.02);
  rvm.rotation.x = 0.15;
  const rvmG = mk(new THREE.PlaneGeometry(0.22, 0.05), 'mirror');
  rvmG.position.set(0, B.roofHeight - 0.12, zR1 - 0.037);
  rvmG.rotation.set(-0.15, Math.PI, 0);
  const rvmS = mk(new THREE.CylinderGeometry(0.008, 0.008, 0.06, 6), M.trim);
  rvmS.position.set(0, B.roofHeight - 0.075, zR1 - 0.01);
  body.add(rvm, rvmG, rvmS);

  // ---------------------------------------------------------------- dashboard
  const dashW = 1.46;
  const dash = rb(dashW, 0.2, 0.36, M.dash, 0.06, 2);
  dash.position.set(0, belt - 0.07, zDash + 0.12);
  const pad = rb(dashW - 0.02, 0.05, 0.42, M.soft, 0.025, 1);
  pad.position.set(0, belt + 0.04, zDash + 0.16);
  pad.rotation.x = -0.08;
  const lower = rb(dashW - 0.08, 0.2, 0.24, M.trim, 0.05, 1);
  lower.position.set(0, belt - 0.25, zDash + 0.16);
  const accent = rb(dashW - 0.1, 0.012, 0.02, M.red, 0.004, 1);
  accent.position.set(0, belt - 0.05, zDash - 0.07);
  const glove = mk(new THREE.PlaneGeometry(0.42, 0.003), M.rubber);
  glove.position.set(-0.36, belt - 0.2, zDash + 0.035);
  body.add(dash, pad);
  D.add(lower, accent, glove);
  // passenger airbag seam
  const seam = mk(new THREE.PlaneGeometry(0.3, 0.12), M.soft);
  seam.rotation.x = -Math.PI / 2 + 0.08;
  seam.position.set(-dx, belt + 0.068, zDash + 0.06);
  D.add(seam);
  // instrument binnacle + cluster
  const binn = rb(0.36, 0.1, 0.16, M.dash, 0.04, 1);
  binn.position.set(dx, belt + 0.07, zDash + 0.02);
  body.add(binn);
  const cl = new THREE.Group();
  cl.position.set(dx, belt + 0.035, zDash - 0.045);
  cl.rotation.order = 'YXZ';
  cl.rotation.set(-0.25, Math.PI, 0);
  D.add(cl);
  const back = mk(new THREE.PlaneGeometry(0.33, 0.11), 'soot');
  back.position.z = -0.004;
  cl.add(back);
  m.animated.push(cl);
  cl.userData.noDent = true;
  I.needles = {};
  I.dials = [];
  for (const [kind, x] of [['speed', -0.085], ['tach', 0.085]]) {
    // face is mirrored by the group's PI yaw: driver's left (+X) is the group's -X
    // backlit dial: the emissive map brightens with the lights (night mode)
    const dm = new THREE.MeshStandardMaterial({ map: dialTexture(kind), emissiveMap: dialTexture(kind), emissive: 0xffffff, emissiveIntensity: 0.25, roughness: 0.35 });
    m.mats.push(dm);
    I.dials.push(dm);
    const face = new THREE.Mesh(new THREE.CircleGeometry(0.05, 28), dm);
    face.position.set(x, 0, 0);
    const bezel = mk(new THREE.TorusGeometry(0.051, 0.004, 4, 24), M.alu);
    bezel.position.set(x, 0, 0.003);
    const piv = new THREE.Group();
    piv.position.set(x, 0, 0.004);
    const needle = new THREE.Mesh(new THREE.BoxGeometry(0.0035, 0.04, 0.002), M.needle);
    needle.position.y = 0.016;
    const hub = mk(new THREE.CylinderGeometry(0.007, 0.007, 0.004, 8).rotateX(Math.PI / 2), M.trim);
    piv.add(needle, hub);
    cl.add(face, bezel, piv);
    I.needles[kind] = piv;
  }
  I.readout = gearReadout();
  const roM = new THREE.MeshBasicMaterial({ map: I.readout });
  m.mats.push(roM);
  const ro = new THREE.Mesh(new THREE.PlaneGeometry(0.05, 0.025), roM);
  ro.position.set(0, -0.012, 0.002);
  cl.add(ro);
  mergeStatic(cl, Object.values(I.needles));
  // centre stack: screen, vents (slats as a kit texture), climate, hazard
  const screen = new THREE.Mesh(new THREE.PlaneGeometry(0.2, 0.125), M.screen);
  screen.position.set(0, belt + 0.035, zDash - 0.06);
  screen.rotation.set(-0.2, Math.PI, 0);
  screen.rotation.order = 'YXZ';
  const sFrame = rb(0.215, 0.14, 0.015, M.gloss, 0.008, 1);
  sFrame.position.set(0, belt + 0.035, zDash - 0.05);
  sFrame.rotation.x = 0.2;
  body.add(screen, sFrame); // the lit screen reads through the windscreen from afar
  I.screen = M.screen;
  const vent = (x, y, z, w, h, ry = 0) => {
    const g = new THREE.Group();
    g.position.set(x, y, z);
    g.rotation.y = ry;
    const frame = rb(w, h, 0.03, M.gloss, 0.01, 1);
    const slats = mk(new THREE.PlaneGeometry(w * 0.86, h * 0.8), 'vent');
    slats.position.z = -0.0155; slats.rotation.y = Math.PI;
    const ring = mk(new THREE.TorusGeometry(Math.min(w, h) * 0.12, 0.003, 4, 12), M.red);
    ring.position.set(0, 0, -0.017);
    g.add(frame, slats, ring);
    D.add(g);
  };
  vent(0.135, belt - 0.07, zDash - 0.065, 0.08, 0.06);
  vent(-0.135, belt - 0.07, zDash - 0.065, 0.08, 0.06);
  vent(0.62, belt - 0.03, zDash - 0.05, 0.1, 0.07, -0.2);
  vent(-0.62, belt - 0.03, zDash - 0.05, 0.1, 0.07, 0.2);
  const hazard = new THREE.Mesh(new THREE.CylinderGeometry(0.014, 0.014, 0.012, 3).rotateX(Math.PI / 2), M.hazard);
  hazard.position.set(0, belt - 0.07, zDash - 0.072);
  D.add(hazard);
  for (const x of [-0.08, 0, 0.08]) {
    const knob = mk(new THREE.CylinderGeometry(0.022, 0.024, 0.025, 14).rotateX(Math.PI / 2), M.alu);
    knob.position.set(x, belt - 0.15, zDash - 0.07);
    const ring = mk(new THREE.TorusGeometry(0.024, 0.002, 4, 14), M.red);
    ring.position.set(x, belt - 0.15, zDash - 0.083);
    D.add(knob, ring);
  }
  const panel = rb(0.28, 0.2, 0.03, M.gloss, 0.012, 1);
  panel.position.set(0, belt - 0.12, zDash - 0.055);
  D.add(panel);

  // ---------------------------------------------------------------- centre console
  const cons = rb(0.22, 0.18, 0.6, M.trim, 0.04, 1);
  cons.position.set(0, floorY + 0.2, -0.0);
  const armrest = rb(0.2, 0.06, 0.28, M.soft, 0.025, 1);
  armrest.position.set(0, floorY + 0.32, -0.28);
  D.add(cons, armrest);
  for (const z of [-0.06, 0.04]) {
    const cup = mk(new THREE.CylinderGeometry(0.035, 0.035, 0.005, 12), M.rubber);
    cup.position.set(0, floorY + 0.292, z);
    D.add(cup);
  }
  // gear lever (H pattern) with a leather boot
  const gl = new THREE.Group();
  gl.position.set(0, floorY + 0.31, 0.2);
  const boot = mk(new THREE.ConeGeometry(0.06, 0.09, 10, 1, true), M.bolster);
  boot.position.y = 0.04;
  const lever = mk(new THREE.CylinderGeometry(0.009, 0.011, 0.2, 6), M.alu);
  lever.position.y = 0.1;
  const knob = mk(new THREE.SphereGeometry(0.03, 12, 8), M.gloss);
  knob.scale.set(1, 1.1, 1);
  knob.position.y = 0.21;
  const knobTop = mk(new THREE.CircleGeometry(0.02, 12), M.red);
  knobTop.rotation.x = -Math.PI / 2;
  knobTop.position.y = 0.243;
  const leverG = new THREE.Group();
  leverG.add(lever, knob, knobTop);
  mergeStatic(leverG);
  gl.add(boot, leverG);
  const surround = rb(0.16, 0.012, 0.16, M.gloss, 0.005, 1);
  surround.position.set(0, floorY + 0.296, 0.2);
  D.add(surround, gl);
  m.animated.push(gl);
  gl.userData.noDent = true;
  I.lever = leverG;
  I.leverPos = { x: GATE[1][0], z: GATE[1][1] };
  I.knobLocal = V(0, 0.21, 0);
  // handbrake
  const hb = new THREE.Group();
  hb.position.set(0, floorY + 0.3, -0.05);
  const hbl = rb(0.035, 0.03, 0.26, M.trim, 0.012, 1);
  hbl.position.set(0, 0.0, -0.12);
  const hbg = rb(0.04, 0.035, 0.1, M.bolster, 0.015, 1);
  hbg.position.set(0, 0.004, -0.2);
  const hbb = mk(new THREE.CylinderGeometry(0.008, 0.008, 0.012, 8), M.red);
  hbb.rotation.x = Math.PI / 2;
  hbb.position.set(0, 0.004, -0.255);
  hb.add(hbl, hbg, hbb);
  mergeStatic(hb);
  D.add(hb);
  m.animated.push(hb);
  hb.userData.noDent = true;
  I.handbrake = hb;

  // ---------------------------------------------------------------- column, wheel, stalks, pedals
  const wheelPos = V(dx, belt - 0.07, zDash - 0.3);
  const sw = new THREE.Group();
  sw.position.copy(wheelPos);
  sw.rotation.x = 0.42;
  body.add(sw);
  const shroud = rb(0.09, 0.08, 0.26, M.trim, 0.03, 1);
  shroud.position.set(0, -0.0, 0.17);
  sw.add(shroud);
  const steer = new THREE.Group();
  sw.add(steer);
  const rimR = 0.18;
  const rim = mk(new THREE.TorusGeometry(rimR, 0.017, 8, 32), M.bolster);
  const top = mk(new THREE.TorusGeometry(rimR, 0.0175, 8, 4, 0.12), M.red);
  top.rotation.z = Math.PI / 2 - 0.06;
  steer.add(rim, top);
  for (const ang of [0, Math.PI, -Math.PI / 2]) {
    const pivot = new THREE.Group();
    pivot.rotation.z = ang;
    const spoke = rb(0.13, 0.034, 0.016, M.trim, 0.008, 1);
    spoke.position.x = 0.1;
    const insert = rb(0.06, 0.008, 0.004, M.alu, 0.002, 1);
    insert.position.set(0.1, 0, -0.01);
    pivot.add(spoke, insert);
    steer.add(pivot);
  }
  const hubM = rb(0.13, 0.1, 0.05, M.trim, 0.025, 1);
  hubM.position.z = -0.01;
  const emblem = mk(new THREE.CircleGeometry(0.018, 14), 'chrome');
  emblem.position.z = -0.036;
  emblem.rotation.y = Math.PI;
  steer.add(hubM, emblem);
  for (const s of [-1, 1]) {
    const paddle = rb(0.05, 0.08, 0.006, M.alu, 0.003, 1);
    paddle.position.set(s * 0.13, 0.03, 0.04);
    steer.add(paddle);
  }
  // wheel airbag (hidden until a big frontal hit)
  const bagW = new THREE.Mesh(new THREE.SphereGeometry(0.2, 14, 9), M.airbag);
  bagW.scale.set(1, 0.9, 0.55);
  bagW.position.set(0, 0, -0.1);
  bagW.visible = false;
  bagW.userData.keep = true;
  steer.add(bagW);
  m.steeringWheel = steer;
  I.sw = sw;
  // stalks: indicator (driver's left, +X) and wipers (right)
  I.stalk = new THREE.Group();
  I.stalk.position.set(0.04, 0.0, 0.08);
  const st1 = mk(new THREE.CylinderGeometry(0.006, 0.008, 0.13, 6).rotateZ(Math.PI / 2), M.trim);
  st1.position.x = 0.065;
  I.stalk.add(st1);
  sw.add(I.stalk);
  const st2 = mk(new THREE.CylinderGeometry(0.006, 0.008, 0.13, 6).rotateZ(Math.PI / 2), M.trim);
  st2.position.set(-0.105, 0, 0.08);
  sw.add(st2);
  m.animated.push(sw);
  sw.userData.noDent = true;
  // one draw per material for the rim/spokes/hub and for the column shroud
  mergeStatic(steer);
  mergeStatic(sw, [steer, I.stalk]);
  // pedals (pivot at the top, pad hanging down and back)
  I.pedals = {};
  for (const [name, x, w] of [['clutch', dx + 0.13, 0.07], ['brake', dx - 0.005, 0.08], ['throttle', dx - 0.13, 0.05]]) {
    const p = new THREE.Group();
    p.position.set(x, floorY + 0.36, zDash + 0.27);
    const arm = mk(new THREE.BoxGeometry(0.012, 0.3, 0.012), M.trim);
    arm.position.set(0, -0.15, -0.03);
    arm.rotation.x = 0.2;
    const padM = rb(w, name === 'throttle' ? 0.14 : 0.07, 0.012, M.alu, 0.004, 1);
    padM.position.set(0, -0.28, -0.06);
    padM.rotation.x = 0.35;
    p.add(arm, padM);
    mergeStatic(p);
    D.add(p);
    m.animated.push(p);
    p.userData.noDent = true;
    I.pedals[name] = p;
  }
  const rest = rb(0.07, 0.16, 0.012, M.alu, 0.004, 1);
  rest.position.set(dx + 0.25, floorY + 0.1, zDash + 0.24);
  rest.rotation.x = 0.6;
  D.add(rest);

  // ---------------------------------------------------------------- seats
  const seat = (x, driver) => {
    const g = new THREE.Group();
    g.position.set(x, floorY, hipZ);
    const rail = rb(0.42, 0.04, 0.5, M.trim, 0.01, 1);
    rail.position.set(0, 0.04, 0.02);
    const cushion = rb(0.32, 0.09, 0.46, M.seat, 0.03, 1);
    cushion.position.set(0, 0.15, 0.06);
    cushion.rotation.x = -0.08;
    g.add(rail, cushion);
    for (const s of [-1, 1]) {
      const b = rb(0.09, 0.13, 0.46, M.bolster, 0.04, 2);
      b.position.set(s * 0.2, 0.18, 0.06);
      b.rotation.set(-0.08, 0, s * -0.18);
      g.add(b);
    }
    const backG = new THREE.Group();
    backG.position.set(0, 0.17, -0.18);
    backG.rotation.x = -0.24;
    const backC = rb(0.32, 0.56, 0.1, M.seat, 0.035, 1);
    backC.position.set(0, 0.3, 0);
    backG.add(backC);
    for (const s of [-1, 1]) {
      const b = rb(0.1, 0.5, 0.16, M.bolster, 0.045, 2);
      b.position.set(s * 0.2, 0.28, 0.02);
      b.rotation.y = s * 0.3;
      backG.add(b);
    }
    const head = rb(0.26, 0.2, 0.1, M.bolster, 0.04, 2);
    head.position.set(0, 0.68, -0.005);
    const stitch = rb(0.28, 0.006, 0.105, M.red, 0.002, 1);
    stitch.position.set(0, 0.57, -0.005);
    const slot = rb(0.05, 0.08, 0.104, M.rubber, 0.01, 1);
    slot.position.set(0.085, 0.64, 0);
    const slot2 = slot.clone(); slot2.position.x = -0.085;
    backG.add(head, stitch, slot, slot2);
    g.add(backG);
    body.add(g);
    // seat belt: B-pillar → shoulder → hip
    const sd = Math.sign(x);
    const anchor = V(sd * 0.71, belt + 0.25, m.zOf(B.uB) - 0.06);
    const pts = driver
      ? [anchor, V(x + sd * 0.15, hipY + 0.58, hipZ - 0.18), V(x - sd * 0.02, hipY + 0.3, hipZ - 0.04), V(x - sd * 0.17, hipY + 0.02, hipZ - 0.02)]
      : [anchor, V(sd * 0.69, belt - 0.1, m.zOf(B.uB) - 0.08), V(sd * 0.66, floorY + 0.1, m.zOf(B.uB) - 0.1)];
    const beltM = mk(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 12, 0.012, 3), M.belt);
    const buckle = rb(0.03, 0.05, 0.02, M.alu, 0.006, 1);
    buckle.position.set(x - sd * 0.19, floorY + 0.22, hipZ + 0.02);
    D.add(beltM, buckle);
  };
  seat(dx, true);
  seat(-dx, false);
  // rear bench
  const rc = rb(1.2, 0.12, 0.42, M.seat, 0.04, 1);
  rc.position.set(0, floorY + 0.21, -0.9);
  const rbk = rb(1.2, 0.5, 0.1, M.seat, 0.04, 1);
  rbk.position.set(0, floorY + 0.52, -1.14);
  rbk.rotation.x = -0.18;
  body.add(rc, rbk);
  for (const x of [-0.35, 0.35]) {
    const h = rb(0.22, 0.14, 0.08, M.bolster, 0.03, 1);
    h.position.set(x, floorY + 0.87, -1.2);
    body.add(h);
  }
  // boot: floor, sides, parcel shelf (the shelf is seen through the rear glass)
  const bf = rb(1.16, 0.02, 0.62, M.carpet, 0.005, 1);
  bf.position.set(0, 0.5, -1.52);
  const bwall = rb(1.2, 0.3, 0.02, M.trim, 0.005, 1);
  bwall.position.set(0, 0.36, -1.82);
  D.add(bf, bwall);
  for (const s of [-1, 1]) {
    const bs = rb(0.03, 0.42, 0.6, M.trim, 0.01, 1);
    bs.position.set(s * 0.64, 0.72, -1.52);
    D.add(bs);
  }
  const shelf = rb(1.18, 0.012, 0.56, M.trim, 0.004, 1);
  shelf.position.set(0, 0.96, -1.5);
  body.add(shelf);

  // passenger airbag (hidden)
  const bagP = new THREE.Mesh(new THREE.SphereGeometry(0.26, 14, 9), M.airbag);
  bagP.scale.set(1.1, 0.8, 0.8);
  bagP.position.set(-dx, belt + 0.08, zDash - 0.12);
  bagP.visible = false;
  bagP.userData.keep = true;
  body.add(bagP);
  I.airbags = [bagW, bagP];
  I.hazard = M.hazard;
  I.dome = M.dome;
  I.wheelM = new THREE.Matrix4(); // updated after build
  I.sw.updateMatrix();
  I.wheelM.copy(I.sw.matrix);

  // ---------------------------------------------------------------- night mode
  // screen reflection on the inside of the windscreen + red footwell glow
  const refl = new THREE.MeshBasicMaterial({ map: M.screen.map, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false });
  const ws = new THREE.Mesh(new THREE.PlaneGeometry(0.26, 0.16), refl);
  const wsBot = V(0, m.roofY(B.uWB) + 0.02, m.zOf(B.uWB) - 0.012), wsTop = V(0, B.roofHeight, m.zOf(B.uRF));
  {
    // lies on the inner face of the glass, facing the cabin (-outward normal)
    const sl = wsTop.clone().sub(wsBot).normalize(), out = V(0, -sl.z, sl.y).normalize();
    ws.position.copy(wsBot).lerp(wsTop, 0.24).addScaledVector(out, -0.018);
    ws.quaternion.setFromUnitVectors(V(0, 0, 1), out.clone().negate());
  }
  ws.renderOrder = 4;
  ws.userData.noShadow = ws.userData.noDent = true;
  const foot = new THREE.MeshBasicMaterial({ map: radialSprite('footwell', [[0, 'rgba(255,70,50,0.9)'], [0.5, 'rgba(255,40,30,0.35)'], [1, 'rgba(255,0,0,0)']]), transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false });
  const fwG = new THREE.PlaneGeometry(0.5, 0.42).rotateX(-Math.PI / 2);
  const fw = [dx, -dx].map((x) => { const f = new THREE.Mesh(fwG, foot); f.position.set(x, floorY + 0.012, zDash + 0.12); f.userData.noShadow = f.userData.noDent = true; return f; });
  const nightG = new THREE.Group();
  nightG.add(ws, ...fw);
  body.add(nightG);
  m.animated.push(nightG);
  nightG.visible = false;
  m.mats.push(refl, foot);
  I.night = { group: nightG, refl, foot, k: 0 };

  buildDriver(m, opts, { dx, hipY, hipZ, rimR });
}

// ------------------------------------------------------------------ driver
function buildDriver(m, opts, { dx, hipY, hipZ, rimR }) {
  const S = m.S, I = m.cab;
  const rig = new THREE.Group();
  m.body.add(rig);
  m.animated.push(rig);
  rig.userData.noDent = true;
  const suit = S.suit;
  const glove = 'glove', shoe = 'trim';
  // helmet: nearest kit helmet colour (shares the atlas material)
  const helmetColors = ['#f4f4f4', '#ffcc00', '#e01010', '#1050e0', '#20c040', '#ff6a00'];
  const want = new THREE.Color(opts.helmet || helmetColors[Math.floor(Math.random() * helmetColors.length)]);
  let hi = 0, best = 9;
  helmetColors.forEach((c, i) => { const d = new THREE.Color(c).sub(want); const e = d.r * d.r + d.g * d.g + d.b * d.b; if (e < best) { best = e; hi = i; } });
  const helmetMat = 'helmet' + hi;
  const kmesh = (g, mat) => kitOr(m, g, mat);
  // torso, pelvis, neck, head
  const pelvis = new THREE.Mesh(new THREE.CapsuleGeometry(0.13, 0.14, 3, 10).rotateZ(Math.PI / 2), suit);
  pelvis.position.set(dx, hipY + 0.02, hipZ - 0.02);
  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.15, 0.3, 4, 12), suit);
  torso.scale.set(1.15, 1, 0.8);
  const chest = new THREE.Group();
  chest.position.set(dx, hipY + 0.06, hipZ - 0.06);
  chest.rotation.x = -0.24;
  torso.position.y = 0.27;
  chest.add(torso);
  const stripe = kmesh(new THREE.BoxGeometry(0.05, 0.36, 0.01), 'red');
  stripe.position.set(0.08, 0.28, 0.122);
  chest.add(stripe);
  const neckPivot = new THREE.Group();
  neckPivot.position.set(0, 0.55, 0.0);
  chest.add(neckPivot);
  const neck = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.055, 0.1, 8), suit);
  neck.position.y = 0.04;
  const headG = new THREE.Group();
  headG.position.y = 0.1;
  headG.rotation.x = 0.24; // keep the head level while the torso leans back
  const helmet = kmesh(new THREE.SphereGeometry(0.135, 18, 12), helmetMat);
  helmet.position.y = 0.09;
  helmet.scale.set(0.95, 1, 1.08);
  const visor = new THREE.Mesh(new THREE.SphereGeometry(0.138, 14, 5, Math.PI / 2 - 0.95, 1.9, 1.15, 0.7), S.visor);
  visor.position.copy(helmet.position);
  visor.scale.copy(helmet.scale);
  const chin = kmesh(new THREE.TorusGeometry(0.1, 0.03, 6, 12, Math.PI), helmetMat);
  chin.rotation.set(Math.PI / 2, 0, 0);
  chin.position.set(0, 0.0, 0.03);
  const hstripe = kmesh(new THREE.TorusGeometry(0.136, 0.012, 4, 20, Math.PI), 'red');
  hstripe.rotation.set(0, Math.PI / 2, 0);
  hstripe.position.y = 0.09;
  headG.add(helmet, visor, chin, hstripe);
  mergeStatic(headG);
  neckPivot.add(neck, headG);
  rig.add(pelvis, chest);
  I.chest = chest;
  I.head = neckPivot;
  // limbs
  const upperG = limbGeometry(0.05, 0.042), foreG = limbGeometry(0.042, 0.034);
  const thighG = limbGeometry(0.075, 0.058), shinG = limbGeometry(0.052, 0.042);
  const jointG = new THREE.SphereGeometry(1, 8, 6);
  const mk = (g, mat) => { const x = new THREE.Mesh(g, mat); rig.add(x); return x; };
  const joint = (r, mat) => { const x = mk(jointG, mat); x.scale.setScalar(r); return x; };
  I.arms = [1, -1].map((s) => ({
    s,
    shoulderL: V(s * 0.19, 0.48, 0.02), // in chest space
    upper: mk(upperG, suit), fore: mk(foreG, suit), elbow: joint(0.044, suit), shoulderJ: joint(0.06, suit),
    hand: (() => { const h = rbox(m, 0.05, 0.09, 0.035, glove, 0.017, 1); rig.add(h); return h; })(),
    a: 0.29, b: 0.27,
  }));
  I.legs = [1, -1].map((s) => ({
    s,
    hip: V(dx + s * 0.1, hipY + 0.02, hipZ + 0.02),
    thigh: mk(thighG, suit), shin: mk(shinG, suit), knee: joint(0.058, suit),
    foot: (() => { const f = rbox(m, 0.09, 0.07, 0.24, shoe, 0.03, 1); rig.add(f); return f; })(),
    a: 0.44, b: 0.43,
  }));
  I.rimR = rimR;
  I.shiftT = 0;
  I.lastGear = 1;
}

// ------------------------------------------------------------------ per-frame
const _s = new THREE.Vector3(), _t = new THREE.Vector3(), _e = new THREE.Vector3(), _d = new THREE.Vector3(), _p = new THREE.Vector3(), _q = new THREE.Vector3();
const _up = new THREE.Vector3(0, 1, 0);
const _m = new THREE.Matrix4();

function place(mesh, a, b) {
  _d.subVectors(b, a);
  const len = _d.length();
  mesh.position.copy(a);
  if (len > 1e-5) mesh.quaternion.setFromUnitVectors(_up, _d.multiplyScalar(1 / len));
  mesh.scale.set(1, len, 1);
}

const solve = solveTwoBone; // shared with the platform driver (../ik.js)

export function updateInterior(m, st, dt) {
  const I = m.cab;
  if (!I) return;
  const speed = Math.abs(st.speed ?? 0), rpm = st.rpm ?? 900;
  // gauges
  const tachF = clamp(rpm / 8000, 0, 1.02), spdF = clamp(speed * 3.6 / 260, 0, 1.02);
  I.tachA = (I.tachA ?? 0) + (tachF - (I.tachA ?? 0)) * clamp(dt * 18, 0, 1);
  I.spdA = (I.spdA ?? 0) + (spdF - (I.spdA ?? 0)) * clamp(dt * 10, 0, 1);
  const ang = (f) => -((DIAL_START + f * DIAL_SWEEP) * Math.PI) / 180;
  I.needles.tach.rotation.z = ang(I.tachA);
  I.needles.speed.rotation.z = ang(I.spdA);
  const gear = st.gear ?? 0;
  I.readout.draw(gear === -1 ? 'R' : gear === 0 ? 'N' : gear, Math.round(speed * 3.6));
  I.hazard.emissiveIntensity = (m.parts?.hazard || st.wrecked) && m.blinkOn ? 4 : 0;
  // night mode: gauge backlight + needle glow, screen glow reflected in the
  // windscreen, footwell ambient light (eases in with the lights)
  const N = I.night;
  N.k += ((st.night ?? st.lightsOn ? 1 : 0) - N.k) * clamp(dt * 3, 0, 1);
  for (const d of I.dials) d.emissiveIntensity = 0.25 + N.k * 1.1;
  m.cabMats.needle.emissiveIntensity = 1 + N.k * 4;
  m.cabMats.screen.color.setScalar(1 + N.k * 0.6);
  N.group.visible = N.k > 0.02;
  N.refl.opacity = N.k * 0.16;
  N.foot.opacity = N.k * 0.55;
  I.dome.emissiveIntensity = m.parts?.domeOnAny ? 3 : 0;
  // indicator stalk
  const stalkT = m.indicating === 1 ? 0.14 : m.indicating === -1 ? -0.14 : 0;
  I.stalk.rotation.z += (stalkT - I.stalk.rotation.z) * clamp(dt * 12, 0, 1);
  // gear lever through the gate (via neutral)
  if (gear !== I.lastGear) { I.shiftT = 0.45; I.lastGear = gear; }
  I.shiftT = Math.max(0, I.shiftT - dt);
  const [tx, tz] = GATE[gear] || GATE[0];
  const L = I.leverPos, sp = dt * 0.9;
  if (Math.abs(L.x - tx) > 0.002) {
    if (Math.abs(L.z) > 0.004) L.z -= Math.sign(L.z) * Math.min(sp, Math.abs(L.z));
    else L.x += Math.sign(tx - L.x) * Math.min(sp, Math.abs(tx - L.x));
  } else L.z += Math.sign(tz - L.z) * Math.min(sp, Math.abs(tz - L.z));
  I.lever.rotation.x = L.z / 0.21;
  I.lever.rotation.z = -L.x / 0.21;
  // handbrake
  const hbT = st.handbrake ? 0.32 : 0;
  I.handbrake.rotation.x += (hbT - I.handbrake.rotation.x) * clamp(dt * 14, 0, 1);
  // pedals
  const thr = st.throttle ?? 0, brk = st.brakePedal ?? (st.reverse ? 0 : st.brake ?? 0);
  const clutch = I.shiftT > 0.1 ? 1 : 0;
  const ped = I.pedals;
  for (const [k, v] of [['throttle', thr], ['brake', brk], ['clutch', clutch]]) {
    ped[k].rotation.x += (-v * 0.32 - ped[k].rotation.x) * clamp(dt * 20, 0, 1);
  }
  // airbags inflate fast, then sag a little
  if (m.parts?.airbagT !== undefined) {
    const t = m.parts.airbagT;
    const s = t < 0.05 ? t / 0.05 : 1 - Math.min(0.3, (t - 0.05) * 0.25);
    for (const b of I.airbags) { b.visible = true; b.scale.setScalar(Math.max(0.01, s)); }
    I.airbags[0].scale.z *= 0.55;
  }
  // ------------------------------------------------ driver
  const steer = st.steer ?? 0;
  const lat = clamp((st.latAcc ?? 0) / 12, -1, 1), lon = clamp((st.longAcc ?? 0) / 10, -1, 1);
  // body sways against g-forces; head looks into the turn
  I.chest.rotation.z += (-lat * 0.08 - I.chest.rotation.z) * clamp(dt * 6, 0, 1);
  I.chest.rotation.x += ((-0.24 + lon * 0.06) - I.chest.rotation.x) * clamp(dt * 6, 0, 1);
  const look = clamp(steer * 1.6, -0.6, 0.6);
  I.head.rotation.y += (look - I.head.rotation.y) * clamp(dt * 5, 0, 1);
  I.chest.updateMatrix();
  // hands on the rim at 9 and 3, turning with the wheel; right hand shifts
  const wa = m.steeringWheel.rotation.z;
  m.body.updateMatrix();
  for (const A of I.arms) {
    _s.copy(A.shoulderL).applyMatrix4(I.chest.matrix);
    if (A.s < 0 && I.shiftT > 0) {
      _t.copy(I.knobLocal).applyMatrix4(_m.compose(I.lever.parent.position, I.lever.parent.quaternion, I.lever.parent.scale).multiply(I.lever.matrix.compose(I.lever.position, I.lever.quaternion, I.lever.scale)));
      _t.y += 0.03;
    } else {
      const a0 = A.s > 0 ? 0 : Math.PI;
      const a = a0 + wa;
      _t.set(Math.cos(a) * I.rimR, Math.sin(a) * I.rimR, -0.02).applyMatrix4(I.wheelM);
    }
    _p.set(A.s * 0.8, -1, -0.25).normalize();
    solve(_s, _t, A.a, A.b, _p, _e);
    place(A.upper, _s, _e);
    place(A.fore, _e, _t);
    A.elbow.position.copy(_e);
    A.shoulderJ.position.copy(_s);
    A.hand.position.copy(_t);
    A.hand.quaternion.copy(A.fore.quaternion);
  }
  // feet on the pedals
  for (const G of I.legs) {
    const pedal = G.s < 0 ? (brk > thr + 0.05 ? ped.brake : ped.throttle) : clutch ? ped.clutch : null;
    if (pedal) {
      _t.set(0, -0.26, -0.11).applyEuler(pedal.rotation).add(pedal.position);
    } else _t.set(G.hip.x + 0.12, I.floorY + 0.1, G.hip.z + 0.7);
    _s.copy(G.hip);
    _p.set(G.s * 0.15, 1, 0.3).normalize();
    solve(_s, _t, G.a, G.b, _p, _e);
    place(G.thigh, _s, _e);
    place(G.shin, _e, _t);
    G.knee.position.copy(_e);
    G.foot.position.copy(_t).add(_d.set(0, 0.03, -0.04));
    G.foot.rotation.set(-0.7, 0, 0);
  }
}
