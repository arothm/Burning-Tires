// Pico GTi hero model. Extends the lofted CarModel with:
//  - a panelised body: hood, doors, tailgate and bumpers are separate panels with
//    real shut-line gaps and sheet thickness (painted inner skin, rubber seals);
//    the static shell is thickened with a dark inner side
//  - opening doors (with glass, mirrors, door cards), bonnet with prop rod,
//    tailgate (with rear glass, spoiler, lights, wiper), fuel flap, folding mirrors
//  - detailed light clusters (projectors, reflectors, LED DRL, indicators, brake,
//    reverse, fog, plate lights), grilles, badges, wipers, antenna
//  - engine bay, underbody, live suspension (PicoMechanics) and a full cabin with
//    working gauges and an IK driver (PicoInterior)
//  - part dynamics and progressive damage with detaching debris (PicoDamage)
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { CarModel, PROBE_MATS, mergeStatic, lerp, CAR_LOD } from '../CarModel.js';
import { kitRect, setRectUV, kitBadge, kitPlate, orangePeel } from '../carTextures.js';
import { crackTexture, reflectorTexture, scriptAtlas, SCRIPT_UV, dropletTexture } from './picoTextures.js';
import { buildMechanics, updateSuspension } from './PicoMechanics.js';
import { buildInterior, updateInterior } from './PicoInterior.js';
import { PicoParts } from './PicoDamage.js';
import {
  positionGeometry, uv, texture, uniformArray, materialColor, materialRoughness, materialMetalness, materialNormal,
  materialClearcoat, vec2, vec3, vec4, float, fract, sin, dot, floor, abs, exp, pow, atan, length, select, normalize,
  dFdx, dFdy, mix as tmix, step as tstep, smoothstep as tsmooth, clamp as tclamp, max as tmax, min as tmin,
} from 'three/tsl';
import { slots, U as Uni } from '../../core/nodeMat.js';

const V = (x, y, z) => new THREE.Vector3(x, y, z);
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const _cw = new THREE.Vector3(), _cp = new THREE.Vector3(), _cv = new THREE.Vector3(), _cv2 = new THREE.Vector3(), _cd = new THREE.Vector3();

// panel ids for the body grid
const SHELL = 0, HOOD = 1, BUMPER_F = 2, BUMPER_R = 3, HATCH = 4, DOOR_R = 5, DOOR_L = 6, VOID = -1;
const GAP = 0.0045;

// Builds panels out of a (station x ring) surface grid. Each quad has a panel id.
class GridPanels {
  constructor(pos, normals, NI, R, wrap, ids, flip, seamEnds) {
    Object.assign(this, { pos, normals, NI, R, wrap, ids, flip, seamEnds });
    this.Q = wrap ? R : R - 1;
  }

  quad(i, r) {
    if (i < 0 || i >= this.NI - 1) return -2;
    if (this.wrap) r = (r + this.R) % this.R;
    else if (r < 0 || r >= this.Q) return -2;
    return this.ids[i * this.Q + r];
  }

  vid(i, r) { return i * this.R + (this.wrap ? (r + this.R) % this.R : r); }

  // opts: gap (inset against other built panels), thick (inner skin offset),
  // innerGroup (material index of the inner skin), wallGroup, uvFn(i, r) -> [u, v]
  geometry(pid, { gap = GAP, thick = 0, innerGroup = 0, wallGroup = 1, insetAgainst = null } = {}) {
    const { pos, normals, NI, Q } = this;
    const local = new Map();
    const P = [], N = [], UV = [];
    const tris = [];
    const vert = (i, r) => {
      const g = this.vid(i, r);
      if (local.has(g)) return local.get(g);
      const id = P.length / 3;
      local.set(g, id);
      P.push(pos[g * 3], pos[g * 3 + 1], pos[g * 3 + 2]);
      N.push(normals[g * 3], normals[g * 3 + 1], normals[g * 3 + 2]);
      UV.push(i / (NI - 1), (this.wrap ? (r + this.R) % this.R : r) / this.R);
      return id;
    };
    const ij = new Map(); // local id -> [i, r]
    for (let i = 0; i < NI - 1; i++) for (let r = 0; r < Q; r++) {
      if (this.ids[i * Q + r] !== pid) continue;
      const a = vert(i, r), b = vert(i, r + 1), c = vert(i + 1, r + 1), d = vert(i + 1, r);
      ij.set(a, [i, r]); ij.set(b, [i, r + 1]); ij.set(c, [i + 1, r + 1]); ij.set(d, [i + 1, r]);
      if (this.flip) tris.push(a, c, b, a, d, c); else tris.push(a, b, c, a, c, d);
    }
    if (!tris.length) return null;
    const nOuter = P.length / 3;
    // inset boundary vertices toward the panel interior (shut-line gap)
    if (gap > 0) {
      const moved = new Float32Array(P);
      const c = new THREE.Vector3(), p = new THREE.Vector3(), n = new THREE.Vector3(), t = new THREE.Vector3();
      for (const [id, [i, r]] of ij) {
        const adj = [[i - 1, r - 1], [i - 1, r], [i, r - 1], [i, r]];
        let border = false, cnt = 0;
        c.set(0, 0, 0);
        for (const [qi, qr] of adj) {
          const q = this.quad(qi, qr);
          if (q === pid) {
            cnt++;
            for (const [di, dr] of [[0, 0], [0, 1], [1, 1], [1, 0]]) {
              const g = this.vid(qi + di, qr + dr);
              c.x += pos[g * 3] / 4; c.y += pos[g * 3 + 1] / 4; c.z += pos[g * 3 + 2] / 4;
            }
          } else if (q >= 0 && (!insetAgainst || insetAgainst.includes(q))) border = true;
        }
        if (!border || !cnt) continue;
        c.multiplyScalar(1 / cnt);
        p.fromArray(P, id * 3);
        n.fromArray(N, id * 3);
        t.subVectors(c, p);
        t.addScaledVector(n, -t.dot(n));
        const l = t.length();
        if (l < 1e-6) continue;
        t.multiplyScalar(Math.min(gap, l * 0.9) / l);
        moved[id * 3] += t.x; moved[id * 3 + 1] += t.y; moved[id * 3 + 2] += t.z;
      }
      for (let k = 0; k < P.length; k++) P[k] = moved[k];
    }
    const groups = [];
    const index = [...tris];
    groups.push([0, tris.length, 0]);
    if (thick > 0) {
      for (let k = 0; k < nOuter; k++) {
        P.push(P[k * 3] - N[k * 3] * thick, P[k * 3 + 1] - N[k * 3 + 1] * thick, P[k * 3 + 2] - N[k * 3 + 2] * thick);
        N.push(-N[k * 3], -N[k * 3 + 1], -N[k * 3 + 2]);
        UV.push(UV[k * 2], UV[k * 2 + 1]);
      }
      const start = index.length;
      for (let k = 0; k < tris.length; k += 3) index.push(tris[k] + nOuter, tris[k + 2] + nOuter, tris[k + 1] + nOuter);
      groups.push([start, index.length - start, innerGroup]);
      // seal walls on the open boundary
      const edges = new Map();
      for (let k = 0; k < tris.length; k += 3) {
        for (let e = 0; e < 3; e++) {
          const a = tris[k + e], b = tris[k + (e + 1) % 3];
          const key = a < b ? a + '_' + b : b + '_' + a;
          const ex = edges.get(key);
          if (ex) ex.n++; else edges.set(key, { a, b, n: 1 });
        }
      }
      const wStart = index.length;
      for (const { a, b, n } of edges.values()) {
        if (n !== 1) continue;
        const [ia] = ij.get(a), [ib] = ij.get(b);
        if (this.seamEnds && ia === ib && (ia === 0 || ia === NI - 1)) continue;
        const base = P.length / 3;
        const push = (k, inner) => {
          P.push(P[k * 3] - (inner ? N[k * 3] * thick : 0), P[k * 3 + 1] - (inner ? N[k * 3 + 1] * thick : 0), P[k * 3 + 2] - (inner ? N[k * 3 + 2] * thick : 0));
          N.push(0, 0, 0); UV.push(0, 0);
        };
        push(a, false); push(b, false); push(b, true); push(a, true);
        // outward-facing wall (see winding note: a, b_in, b and a, a_in, b_in)
        index.push(base, base + 2, base + 1, base, base + 3, base + 2);
      }
      groups.push([wStart, index.length - wStart, wallGroup]);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3));
    g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3));
    g.setAttribute('uv', new THREE.Float32BufferAttribute(UV, 2));
    g.setIndex(index);
    for (const [s, c, m] of groups) if (c) g.addGroup(s, c, m);
    // recompute wall normals only (outer/inner keep the smooth grid normals)
    if (thick > 0) {
      const wallStart = groups[2]?.[0] ?? index.length;
      const pa = new THREE.Vector3(), pb = new THREE.Vector3(), pc = new THREE.Vector3(), cb = new THREE.Vector3(), ab = new THREE.Vector3();
      const Pa = g.attributes.position, Na = g.attributes.normal;
      for (let k = wallStart; k < index.length; k += 3) {
        pa.fromBufferAttribute(Pa, index[k]); pb.fromBufferAttribute(Pa, index[k + 1]); pc.fromBufferAttribute(Pa, index[k + 2]);
        cb.subVectors(pc, pb); ab.subVectors(pa, pb); cb.cross(ab).normalize();
        for (let e = 0; e < 3; e++) Na.setXYZ(index[k + e], cb.x, cb.y, cb.z);
      }
    }
    return g;
  }
}

export class PicoModel extends CarModel {
  get isHero() { return true; }

  _build(opts) {
    this.opts = opts;
    this.time = 0;
    this._wantLods = true; // C1: LOD1 / LOD2 for AI and distant Picos (platform builders)
    this._makeMaterials();
    this._setupProfile();
    this._panelLayout();
    this._buildBody();
    this._buildGreenhouse();
    this._buildDetails();
    this._buildLights();
    this._buildInterior(opts);
    this._buildSpoiler();
    this._buildExhausts();
    this._buildWheels();
    // the Pico has its own arms and track rods (PicoMechanics): drop the platform stubs
    for (const w of this.wheels) { w.stub.removeFromParent(); w.stub = null; }
    buildMechanics(this);
    this._buildShadow(opts);
    this._finishPivots();
    // gated detail groups merge on their own (they are kept out of the body merge)
    const ex = this.animated;
    for (const g of [this.cabDetail, this.bayDetail]) mergeStatic(g, ex.filter((a) => a !== g));
  }

  // platform LOD builders call these with a parent: route them to the base versions
  _buildGreenhouse(parent, dens) {
    if (parent) return CarModel.prototype._buildGreenhouse.call(this, parent, dens);
    return this._picoGreenhouse();
  }
  _buildSpoiler(parent, low) {
    if (parent) {
      // LOD1: the roof wing as one slab
      const B = this.B;
      const w = this.hw(B.uRR) * B.roofWidth * 2 + 0.05;
      const g = new THREE.BoxGeometry(w, 0.035, 0.3).rotateX(0.16);
      setRectUV(g, [0.5, 0.5, 0.5, 0.5], 'solid');
      const m = new THREE.Mesh(g, this.paint);
      m.position.set(0, this.roofY(B.uRR) + 0.006, this.zOf(B.uRR) - 0.06);
      parent.add(m);
      return m;
    }
    return this._picoSpoiler();
  }

  // ------------------------------------------------------------ materials
  _makeMaterials() {
    const own = (m) => { PROBE_MATS.add(m); this.ownMats.push(m); return m; };
    this.ownMats = [];
    // shared tinted glass with the ceramic frit band (planar UVs per pane)
    this.glassMat = this.S.glassFrit;
    this.innerMat = new THREE.MeshStandardMaterial({ color: 0x0c0d0f, roughness: 0.9, side: THREE.FrontSide });
    this.sealMat = new THREE.MeshStandardMaterial({ color: 0x050505, roughness: 0.75 });
    this.brakeMat = new THREE.MeshStandardMaterial({ color: 0x2a0303, emissive: 0xff1a0a, emissiveIntensity: 0, roughness: 0.3 });
    this.fogMat = new THREE.MeshStandardMaterial({ color: 0xdddddd, emissive: 0xfff4e0, emissiveIntensity: 0, roughness: 0.2 });
    this.fogRMat = new THREE.MeshStandardMaterial({ color: 0x2a0303, emissive: 0xff1a0a, emissiveIntensity: 0, roughness: 0.3 });
    this.plateLightMat = new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xffffff, emissiveIntensity: 0, roughness: 0.3 });
    this.indMat = {};
    for (const s of [-1, 1]) this.indMat[s] = new THREE.MeshStandardMaterial({ color: 0x5a3200, emissive: 0xff8a00, emissiveIntensity: 0, roughness: 0.25 });
    this.tailLensMat = own(new THREE.MeshPhysicalMaterial({ color: 0xff2020, metalness: 0, roughness: 0, transparent: true, opacity: 0.32, clearcoat: 1 }));
    this.reflMat = new THREE.MeshStandardMaterial({ map: reflectorTexture(), metalness: 1, roughness: 0.15 });
    this.crackMats = [1, 2].map((seed) => new THREE.MeshStandardMaterial({
      map: crackTexture(seed), transparent: true, depthWrite: false, roughness: 0.25, metalness: 0, polygonOffset: true, polygonOffsetFactor: -3,
    }));
    // lettering: GTi + PICO scripts in one transparent atlas
    this.scriptMat = new THREE.MeshStandardMaterial({ map: scriptAtlas(), alphaTest: 0.35, metalness: 0.6, roughness: 0.3 });
    for (const m of [this.innerMat, this.sealMat, this.brakeMat, this.fogMat, this.fogRMat, this.plateLightMat, this.indMat[1], this.indMat[-1], this.reflMat, this.scriptMat, ...this.crackMats]) this.mats.push(m);
    // orange peel in the clearcoat + procedural road grime / scrapes (no body UV map)
    const peel = orangePeel().clone(); peel.repeat.set(40, 24); peel.wrapS = peel.wrapT = THREE.RepeatWrapping; peel.needsUpdate = true;
    this.mats.push({ dispose: () => peel.dispose() });
    Object.assign(this.paint, { clearcoatNormalMap: peel, clearcoatNormalScale: new THREE.Vector2(0.05, 0.05) });
    this._patchWear(this.paint);
  }

  // kit-atlas helpers (one shared material for trim, plastics, chrome...)
  kp(fn, nu, nv, cell, dir, off, parent) { return this.kitPatch(fn, nu, nv, cell, dir, off, parent || this.body); }
  km(geo, cell, mode = 'solid') { return this.kitMesh(geo, cell, mode, this.body); }

  // ------------------------------------------------------------ paint wear
  // Grime from the body shape (sills, behind the wheels, tailgate) and bare-metal
  // scrapes / cracked bumper plastic around the last dents (uScrape: xyz, strength)
  _patchWear(mat) {
    const B = this.B;
    // uScrape is a uniform array: its Vector4s (uScrape.array) are rewritten in place
    this.wearU = { uScrape: uniformArray(Array.from({ length: 8 }, () => new THREE.Vector4(0, -9, 0, 0))), ...Uni({ uCar: new THREE.Vector4(this.L / 2, B.width / 2, this.zF, this.zR) }) };
    const Q = this.wearU, RH = B.rideHeight, WR = B.wheelRadius, G = this.paintU.uGrime;
    const prev = { color: mat.colorNode, roughness: mat.roughnessNode, metalness: mat.metalnessNode, clearcoat: mat.clearcoatNode };
    const p = positionGeometry;
    const hn = fract(sin(dot(floor(p.mul(60)), vec3(12.9898, 78.233, 37.719))).mul(43758.5453));
    const low = float(1).sub(tsmooth(RH + 0.05, RH + 0.42, p.y));
    const wf = exp(pow(p.z.sub(Q.uCar.z.sub(WR * 1.3)).div(0.45), 2).negate()), wr = exp(pow(p.z.sub(Q.uCar.w.sub(WR * 1.3)).div(0.45), 2).negate());
    const behind = wf.add(wr).mul(float(1).sub(tsmooth(RH + 0.2, RH + 0.75, p.y)));
    const tail = tsmooth(Q.uCar.x.negate().add(0.35), Q.uCar.x.negate().add(0.05), p.z).mul(float(1).sub(tsmooth(0.55, 1.05, p.y)));
    const g = tclamp(low.mul(0.75).add(behind.mul(0.9)).add(tail.mul(0.7)), 0, 1).mul(hn.mul(0.5).add(0.75));
    const gr = tclamp(g.mul(G).mul(1.3), 0, 1);
    // scrapes: streaks along the car around each dent; bumpers crack instead
    let sc = float(0), ck = float(0);
    const bump = tstep(Q.uCar.x.sub(0.42), abs(p.z));
    const streak = tsmooth(0.55, 0.9, fract(sin(floor(p.y.add(p.x.mul(0.3)).mul(140)).mul(91.7)).mul(4375.85)));
    for (let i = 0; i < 8; i++) {
      const d = Q.uScrape.element(i);
      const q = p.sub(d.xyz);
      const rr = d.w.mul(0.35).add(0.18);
      const fall = float(1).sub(tsmooth(rr.mul(0.4), rr, length(q.mul(vec3(1, 1.4, 0.55)))));
      sc = tmax(sc, fall.mul(streak).mul(float(1).sub(bump)).mul(tmin(1, d.w.mul(2))));
      const cr = abs(fract(q.x.mul(7).add(q.y.mul(11)).add(sin(q.z.mul(23).add(q.x.mul(17))).mul(0.35))).sub(0.5));
      ck = tmax(ck, fall.mul(bump).mul(tsmooth(0.04, 0, cr)).mul(tmin(1, d.w.mul(1.6))));
    }
    slots(mat, {
      color: () => {
        const base = prev.color ?? materialColor;
        let c = tmix(base.rgb, vec3(0.13, 0.11, 0.085), gr.mul(0.8));
        c = tmix(c, vec3(0.66, 0.67, 0.69), sc.mul(0.85));
        c = tmix(c, vec3(0.03), ck.mul(0.9));
        return vec4(c, base.a);
      },
      roughness: () => tmix(prev.roughness ?? materialRoughness, 0.92, gr),
      metalness: () => tmix(prev.metalness ?? materialMetalness, 1, sc),
      clearcoat: () => (prev.clearcoat ?? materialClearcoat).mul(float(1).sub(gr.mul(0.85))),
    });
  }

  // ------------------------------------------------------------ panel layout
  _panelLayout() {
    const B = this.B, sec = this.sec;
    const kAtNy = (ny) => {
      for (let k = 1; k < sec.length; k++) {
        if (sec[k][1] >= ny && sec[k - 1][1] < ny) return k - 1 + (ny - sec[k - 1][1]) / (sec[k][1] - sec[k - 1][1]);
      }
      return sec.length - 1;
    };
    const kAtTopNx = (nx) => {
      for (let k = sec.length - 1; k > 0; k--) {
        if (sec[k - 1][0] >= nx && sec[k][0] < nx && sec[k][1] > 0.5) return k - (nx - sec[k][0]) / (sec[k - 1][0] - sec[k][0]);
      }
      return sec.length - 2;
    };
    this.K = {
      sill: kAtNy(0.1),
      bump: kAtNy(0.38),
      top: kAtTopNx(B.cabinWidth),
    };
    this.U = {
      hface: 0.022, htop: B.uRB + 0.004, rb: 0.095, d0: B.uB - 0.012, d1: 0.69,
      hood0: B.uWB + 0.004, fb: 0.935, fbt: 0.958,
    };
  }

  secAt(kf) {
    const s = this.sec, k0 = Math.floor(kf), k1 = Math.min(s.length - 1, k0 + 1), t = kf - k0;
    return [lerp(s[k0][0], s[k1][0], t), lerp(s[k0][1], s[k1][1], t)];
  }

  _classify(um, km, side) {
    const K = this.K, U = this.U, B = this.B;
    const top = km > K.top, under = km < K.sill;
    if (um > (top ? U.fbt : U.fb)) return BUMPER_F;
    if (um < U.rb && km < K.bump) return BUMPER_R;
    if (km > K.bump && (um < U.hface || (top && um < U.htop))) return HATCH;
    if (top && um >= U.htop && um < B.uWB) return VOID; // cabin opening (greenhouse sits here)
    if (top && um >= U.hood0) return HOOD;
    if (!under && !top && um > U.d0 && um < U.d1) return side > 0 ? DOOR_R : DOOR_L;
    return SHELL;
  }

  // ------------------------------------------------------------ body
  _buildBody() {
    const B = this.B, U = this.U, K = this.K, S = this.S;
    // stations: cosine spacing plus every panel boundary
    const bounds = [U.hface, U.htop, U.rb, U.d0, U.d1, B.uWB, U.hood0, U.fb, U.fbt];
    let us = [];
    const NS = 118;
    for (let i = 0; i <= NS; i++) us.push(0.5 - 0.5 * Math.cos((Math.PI * i) / NS));
    us = us.filter((u) => bounds.every((b) => Math.abs(u - b) > 0.0025));
    us.push(...bounds);
    us.sort((a, b) => a - b);
    // ring: section indices plus the boundary ks, around both sides
    const M = this.sec.length;
    let ks = [];
    for (let k = 0; k < M; k++) ks.push(k);
    const kb = [K.sill, K.bump, K.top];
    ks = ks.filter((k) => kb.every((b) => Math.abs(k - b) > 0.18));
    ks.push(...kb);
    ks.sort((a, b) => a - b);
    const ring = [];
    for (const k of ks) ring.push([k, 1]);
    for (let j = ks.length - 2; j >= 1; j--) ring.push([ks[j], -1]);
    const R = ring.length, NI = us.length;
    const pos = new Float32Array(NI * R * 3);
    for (let i = 0; i < NI; i++) {
      for (let r = 0; r < R; r++) {
        const [kf, side] = ring[r];
        const [nx, ny] = this.secAt(kf);
        const p = this.surf(us[i], nx, ny, side);
        pos.set([p.x, p.y, p.z], (i * R + r) * 3);
      }
    }
    // full-grid normals for smooth shading across panel boundaries
    const idx = [];
    for (let i = 0; i < NI - 1; i++) for (let r = 0; r < R; r++) {
      const a = i * R + r, b = i * R + ((r + 1) % R), c = (i + 1) * R + ((r + 1) % R), d = (i + 1) * R + r;
      idx.push(a, b, c, a, c, d);
    }
    const full = new THREE.BufferGeometry();
    full.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    full.setIndex(idx);
    full.computeVertexNormals();
    const midTop = Math.floor(NI / 2) * R + ks.length - 1;
    let flip = false;
    if (full.attributes.normal.getY(midTop) < 0) {
      flip = true;
      const n = full.attributes.normal.array;
      for (let k = 0; k < n.length; k++) n[k] = -n[k];
    }
    const normals = full.attributes.normal.array.slice();
    full.dispose();
    // classify quads
    const ids = new Int8Array((NI - 1) * R);
    for (let i = 0; i < NI - 1; i++) {
      const um = (us[i] + us[i + 1]) / 2;
      for (let r = 0; r < R; r++) {
        const e0 = ring[r], e1 = ring[(r + 1) % R];
        const km = (e0[0] + e1[0]) / 2;
        const side = e0[0] === 0 || e0[0] === M - 1 ? e1[1] : e0[1];
        ids[i * R + r] = this._classify(um, km, side);
      }
    }
    this.grid = new GridPanels(pos, normals, NI, R, true, ids, flip, true);
    this.gridUs = us;

    // static shell: thick, dark inside, sealed edges
    const shellG = this.grid.geometry(SHELL, { gap: 0, thick: 0.012, innerGroup: 1, wallGroup: 2 });
    const shell = new THREE.Mesh(shellG, [this.paint, this.innerMat, this.sealMat]);
    shell.userData.keep = true;
    this.body.add(shell);
    this.shell = shell;

    // pivots
    const P = (this.pv = {});
    const pivot = (name, at) => {
      const g = new THREE.Group();
      g.name = name;
      g.position.copy(at);
      this.body.add(g);
      this.animated.push(g);
      return g;
    };
    const zD1 = this.zOf(U.d1);
    P.door = {};
    for (const s of [-1, 1]) P.door[s] = pivot('door' + s, V(s * (this.hw(U.d1) * 0.985), 0.62, zD1 - 0.012));
    P.hood = pivot('hood', V(0, this.topPoint(0, this.zOf(U.hood0)).y - 0.01, this.zOf(U.hood0) + 0.01));
    P.hatch = pivot('hatch', V(0, this.roofY(B.uRR) - 0.012, this.zOf(B.uRR)));
    P.bumperF = pivot('bumperF', V(0, B.rideHeight + 0.28, this.zOf(0.965)));
    P.bumperR = pivot('bumperR', V(0, B.rideHeight + 0.3, this.zOf(0.04)));
    this.body.updateMatrixWorld(true);

    // moving panels: painted both sides, rubber seal on the edges
    const panel = (id, piv) => {
      const g = this.grid.geometry(id, { gap: GAP, thick: 0.01, innerGroup: 0, wallGroup: 1, insetAgainst: [SHELL, HOOD, BUMPER_F, BUMPER_R, HATCH, DOOR_L, DOOR_R] });
      const m = new THREE.Mesh(g, [this.paint, this.sealMat]);
      m.userData.keep = true;
      m.userData.panel = id;
      this.body.add(m);
      this.into(piv, m);
      return m;
    };
    this.panels = {
      hood: panel(HOOD, P.hood), bumperF: panel(BUMPER_F, P.bumperF), bumperR: panel(BUMPER_R, P.bumperR), hatch: panel(HATCH, P.hatch),
      doorR: panel(DOOR_R, P.door[1]), doorL: panel(DOOR_L, P.door[-1]),
    };
    // bumpers and bonnet crumple along creases rather than as smooth dents
    for (const k of ['hood', 'bumperF', 'bumperR']) this.panels[k].userData.crease = true;

    // underbody tray + wheel-well liners
    void S;
    const tray = this.km(new THREE.BoxGeometry(B.width * 0.78, 0.03, B.length * 0.62), 'under');
    tray.position.set(0, B.rideHeight + 0.03, -0.1);
    for (const zA of [this.zF, this.zR]) {
      for (const s of [-1, 1]) {
        const lg = new THREE.CylinderGeometry(this.archR - 0.004, this.archR - 0.004, 0.32, 18, 1, true, -Math.PI / 2, Math.PI);
        lg.rotateZ(Math.PI / 2);
        const liner = this.km(lg, 'well');
        liner.position.set(s * (B.width / 2 - 0.18), B.wheelRadius, zA);
        liner.userData.noShadow = true;
        // inner wall of the well
        const wall = this.km(new THREE.CircleGeometry(this.archR, 14, 0, Math.PI), 'well');
        wall.rotation.y = Math.PI / 2;
        wall.position.set(s * (B.width / 2 - 0.34), B.wheelRadius, zA);
      }
    }
  }

  // reparent a mesh built in body space into a pivot (keeps its world placement)
  into(pivot, ...objs) {
    this.body.updateMatrixWorld(true);
    for (const o of objs) pivot.attach(o);
  }

  // ------------------------------------------------------------ greenhouse
  _picoGreenhouse() {
    const B = this.B, U = this.U;
    const us = [];
    const span = (a, b, n) => { for (let i = 0; i < n; i++) us.push(a + ((b - a) * i) / n); };
    span(B.uRB, B.uRR, 14);
    span(B.uRR, B.uB - 0.016, 8);
    span(B.uB - 0.016, B.uB + 0.016, 2);
    span(B.uB + 0.016, B.uRF, 8);
    span(B.uRF, U.d1, 10);
    span(U.d1, B.uWB, 3);
    us.push(B.uWB);
    const K = 7, RS = 2 * K - 1;
    const pos = [];
    for (const u of us) {
      const hw = this.hw(u);
      const base = this.surf(u, B.cabinWidth, this.nyTop(B.cabinWidth)).y - 0.004;
      const top = this.roofY(u);
      const h = Math.max(0, top - base);
      const wb = hw * B.cabinWidth, wt = hw * B.roofWidth;
      const side = [
        [wb, base], [lerp(wb, wt, 0.36), base + 0.36 * h], [lerp(wb, wt, 0.7), base + 0.7 * h], [wt, base + 0.9 * h],
        [wt * 0.76, base + 0.985 * h], [wt * 0.4, base + 0.998 * h], [0, base + h],
      ];
      const ring = [];
      for (let k = 0; k < K; k++) ring.push(side[k]);
      for (let k = K - 2; k >= 0; k--) ring.push([-side[k][0], side[k][1]]);
      for (const [x, y] of ring) pos.push(x, y, this.zOf(u));
    }
    const NI = us.length;
    // ids: 0 static paint, 1 windscreen, 2 B-pillar trim, 3 quarter glass, 4 front fixed glass,
    // 5 rear glass (tailgate), 6/7 door glass right/left, 8 rear quarter glass
    const ids = new Int8Array((NI - 1) * (RS - 1));
    for (let i = 0; i < NI - 1; i++) {
      const um = (us[i] + us[i + 1]) / 2;
      for (let j = 0; j < RS - 1; j++) {
        const kSeg = j < K - 1 ? j : RS - 2 - j;
        const sd = j < K - 1 ? 1 : -1;
        let id;
        if (um > B.uRF) {
          if (kSeg >= 3) id = 1;
          else if (kSeg === 2) id = 0;
          else id = um > U.d1 ? 4 : sd > 0 ? 6 : 7;
        } else if (um < B.uRR) {
          id = kSeg >= 3 ? 5 : kSeg >= 1 ? 0 : 8;
        } else if (kSeg >= 3) id = 0;
        else if (Math.abs(um - B.uB) < 0.016) id = 2;
        else id = um > B.uB ? (sd > 0 ? 6 : 7) : 3;
        ids[i * (RS - 1) + j] = id;
      }
    }
    // normals
    const P = new Float32Array(pos);
    const idx = [];
    for (let i = 0; i < NI - 1; i++) for (let j = 0; j < RS - 1; j++) {
      const a = i * RS + j, b = a + 1, c = (i + 1) * RS + j + 1, d = (i + 1) * RS + j;
      idx.push(a, b, c, a, c, d);
    }
    const full = new THREE.BufferGeometry();
    full.setAttribute('position', new THREE.BufferAttribute(P, 3));
    full.setIndex(idx);
    full.computeVertexNormals();
    let flip = false;
    const testI = Math.floor(NI / 2) * RS + (K - 1);
    if (full.attributes.normal.getY(testI) < 0) {
      flip = true;
      const n = full.attributes.normal.array;
      for (let k = 0; k < n.length; k++) n[k] = -n[k];
    }
    const gp = new GridPanels(P, full.attributes.normal.array.slice(), NI, RS, false, ids, flip, false);
    full.dispose();
    const glassUV = (g, axis) => {
      // planar UVs for crack overlays: (x or z, y) over the bounds
      g.computeBoundingBox();
      const bb = g.boundingBox, Pa = g.attributes.position, uv = g.attributes.uv;
      for (let k = 0; k < Pa.count; k++) {
        const a = axis === 'x' ? Pa.getX(k) : Pa.getZ(k);
        const a0 = axis === 'x' ? bb.min.x : bb.min.z, a1 = axis === 'x' ? bb.max.x : bb.max.z;
        uv.setXY(k, (a - a0) / (a1 - a0 || 1), (Pa.getY(k) - bb.min.y) / (bb.max.y - bb.min.y || 1));
      }
    };
    const mk = (id, mat, parent, opts = {}) => {
      const g = gp.geometry(id, { gap: opts.gap ?? 0, thick: 0, insetAgainst: opts.insetAgainst });
      if (!g) return null;
      if (opts.uv) glassUV(g, opts.uv);
      const m = new THREE.Mesh(g, mat);
      if (opts.keep) m.userData.keep = true;
      this.body.add(m);
      if (parent) this.into(parent, m);
      return m;
    };
    const pv = this.pv;
    this.roofMesh = mk(0, this.paint, null, { keep: true });
    const pil = mk(2, this.S.kit);
    if (pil) setRectUV(pil.geometry, kitRect('gloss'), 'solid');
    mk(3, this.glassMat, null, { uv: 'z' });
    mk(4, this.glassMat, null, { uv: 'z' });
    mk(8, this.glassMat, null, { uv: 'z' });
    this.windscreen = mk(1, this.glassMat, null, { uv: 'x', keep: true });
    this.rearGlass = mk(5, this.glassMat, pv.hatch, { gap: 0.004, insetAgainst: [0, 8], uv: 'x', keep: true });
    this.doorGlass = {
      1: mk(6, this.glassMat, pv.door[1], { gap: 0.004, insetAgainst: [0, 2, 4], uv: 'z', keep: true }),
      [-1]: mk(7, this.glassMat, pv.door[-1], { gap: 0.004, insetAgainst: [0, 2, 4], uv: 'z', keep: true }),
    };
    // crack overlays (hidden until damaged)
    const overlay = (src, mat, parent) => {
      const m = new THREE.Mesh(src.geometry, mat);
      m.position.copy(src.position); m.quaternion.copy(src.quaternion);
      m.visible = false;
      m.userData.keep = true;
      m.renderOrder = 3;
      m.userData.noDent = true;
      (parent || this.body).add(m);
      return m;
    };
    this.cracks = {
      windscreen: overlay(this.windscreen, this.crackMats[0]),
      rear: overlay(this.rearGlass, this.crackMats[1], pv.hatch),
      door: { 1: overlay(this.doorGlass[1], this.crackMats[0], pv.door[1]), [-1]: overlay(this.doorGlass[-1], this.crackMats[1], pv.door[-1]) },
    };
    this._wetGlass();

    // beltline seals: door part moves with the door
    for (const s of [-1, 1]) {
      const seal = (u0, u1, parent) => {
        const pts = [];
        for (let u = u0; u <= u1 + 1e-6; u += (u1 - u0) / 24) {
          const hw = this.hw(u);
          const base = this.surf(u, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
          pts.push(V(s * (hw * B.cabinWidth + 0.003), base, this.zOf(u)));
        }
        const m = this.km(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 16, 0.008, 4), 'gloss');
        if (parent) this.into(parent, m);
      };
      seal(B.uRB + 0.03, U.d0 - 0.004, null);
      seal(U.d0 + 0.006, U.d1 - 0.006, pv.door[s]);
    }
  }

  // ------------------------------------------------------------ exterior details
  _buildDetails() {
    const B = this.B, U = this.U, pv = this.pv, hwm = B.width / 2;
    const fwd = V(0, 0, 1), back = V(0, 0, -1), up = V(0, 1, 0);
    const on = (parent, ...m) => { this.into(parent, ...m); return m[0]; };
    const rbx = (w, h, d, seg, r, cell) => this.km(new RoundedBoxGeometry(w, h, d, seg, r), cell);

    // ---- front bumper: grilles, fogs, splitter, plate, badge
    const F = pv.bumperF;
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.56, 0.56, a) * hwm, lerp(0.08, 0.36, b)), 20, 4, 'grille', fwd, 0.005));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.6, 0.6, a) * hwm, lerp(0.065, 0.08, b)), 20, 1, 'gloss', fwd, 0.007));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.6, 0.6, a) * hwm, lerp(0.36, 0.375, b)), 20, 1, 'gloss', fwd, 0.007));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.4, 0.4, a) * hwm, lerp(0.6, 0.78, b)), 14, 3, 'grille', fwd, 0.005));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.4, 0.4, a) * hwm, lerp(0.615, 0.632, b)), 14, 1, 'red', fwd, 0.008));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.75, 0.75, a) * hwm, lerp(0.0, 0.05, b)), 20, 1, 'gloss', fwd, 0.008));
    on(F, this.kp((a, b) => this.frontPoint(lerp(-0.25, 0.25, a), lerp(0.42, 0.53, b)), 4, 1, kitPlate('PICO-GTI'), fwd, 0.01));
    const badgeG = new THREE.CircleGeometry(0.05, 20);
    setRectUV(badgeG, kitBadge('P', '#b01010'), 'fit');
    // CircleGeometry UVs span the disc: fit maps the round emblem onto it
    const badge = new THREE.Mesh(badgeG, this.S.kit);
    badge.position.copy(this.frontPoint(0, 0.69)).add(V(0, 0, 0.016));
    badge.rotation.x = -0.25;
    this.body.add(badge); on(F, badge);
    const script = new THREE.Mesh(setRectUV(new THREE.PlaneGeometry(0.14, 0.052), SCRIPT_UV.gti, 'fit'), this.scriptMat);
    script.position.copy(this.frontPoint(-0.26 * hwm, 0.66)).add(V(0, 0, 0.014));
    script.rotation.x = -0.25;
    this.body.add(script); on(F, script);
    for (const s of [-1, 1]) {
      const p = this.frontPoint(s * 0.68 * hwm, 0.22);
      const ring = this.km(new THREE.TorusGeometry(0.045, 0.008, 6, 16), 'chrome');
      ring.position.copy(p).add(V(0, 0, 0.008));
      const lens = new THREE.Mesh(new THREE.CircleGeometry(0.042, 16), this.fogMat);
      lens.position.copy(p).add(V(0, 0, 0.006));
      const surround = this.km(new THREE.CircleGeometry(0.068, 16), 'blackPlastic');
      surround.position.copy(p).add(V(0, 0, 0.004));
      for (const m of [ring, lens, surround]) m.rotation.y = s * -0.35;
      this.body.add(lens); on(F, surround, lens, ring);
    }
    const hook = this.km(new THREE.CircleGeometry(0.018, 10), 'blackPlastic');
    hook.position.copy(this.frontPoint(0.45 * hwm, 0.12)).add(V(0, 0, 0.012));
    on(F, hook);

    // ---- hood: washer jets
    for (const s of [-1, 1]) {
      const p = this.topPoint(s * 0.28, this.zOf(B.uWB) + 0.1);
      const jet = rbx(0.025, 0.012, 0.03, 1, 0.005, 'gloss');
      jet.position.copy(p).add(V(0, 0.008, 0));
      on(pv.hood, jet);
    }
    // cowl panel (louvres as a kit texture)
    this.kp((a, b) => this.topPoint(lerp(-0.74, 0.74, a) * this.hw(B.uWB) * B.cabinWidth, lerp(this.zOf(B.uWB) - 0.012, this.zOf(B.uWB) + 0.012, b)), 16, 1, 'cowl', up, 0.004);

    // ---- rear bumper: diffuser, reflectors, exhaust cut-outs
    const R = pv.bumperR;
    on(R, this.kp((a, b) => this.rearPoint(lerp(-0.74, 0.74, a) * hwm, lerp(0.02, 0.24, b)), 20, 3, 'diffuser', back, 0.007));
    for (let k = -2; k <= 2; k++) {
      const p = this.rearPoint(k * 0.1 * hwm, 0.06);
      const fin = this.km(new THREE.BoxGeometry(0.01, 0.08, 0.2), 'blackPlastic');
      fin.position.set(p.x, this.bottom(0.02) + 0.03, p.z + 0.1);
      on(R, fin);
    }
    for (const s of [-1, 1]) {
      on(R, this.patch((a, b) => this.rearPoint(s * lerp(0.68, 0.84, a) * hwm, lerp(0.29, 0.33, b)), 4, 1, this.fogRMat, back, 0.007));
    }
    // ---- side skirts (static) and side details
    for (const s of [-1, 1]) {
      this.kp((a, b) => this.sidePoint(lerp(this.zR + this.archR + 0.03, this.zF - this.archR - 0.03, a), lerp(0.0, 0.085, b), s), 16, 2, 'gloss', V(s, -0.2, 0), 0.006);
    }

    // ---- doors: handles, mirrors, door cards
    pv.mirror = {};
    for (const s of [-1, 1]) {
      const D = pv.door[s];
      const zH = this.zOf(U.d0) + 0.17;
      const recess = this.kp((a, b) => this.sidePoint(lerp(zH - 0.08, zH + 0.08, a), lerp(0.84, 0.9, b), s), 4, 1, 'blackPlastic', V(s, 0, 0), 0.0015);
      const hp = this.sidePoint(zH, 0.87, s);
      const handle = new THREE.Mesh(new RoundedBoxGeometry(0.016, 0.026, 0.15, 1, 0.007), this.paint);
      handle.position.copy(hp).add(V(s * 0.006, 0, 0));
      const key = this.km(new THREE.CylinderGeometry(0.008, 0.008, 0.012, 8).rotateZ(Math.PI / 2), 'chrome');
      key.position.copy(this.sidePoint(zH + 0.09, 0.87, s)).add(V(s * 0.004, 0, 0));
      this.body.add(handle);
      on(D, recess, handle, key);
      // mirror on the door's front corner, folding pivot
      const mp = this.sidePoint(this.zOf(U.d1) - 0.08, 0.98, s);
      const fold = new THREE.Group();
      fold.position.copy(mp);
      this.body.add(fold);
      const base = rbx(0.05, 0.05, 0.12, 1, 0.015, 'blackPlastic');
      base.position.set(s * 0.012, 0.0, 0);
      const arm = rbx(0.08, 0.022, 0.05, 1, 0.008, 'blackPlastic');
      arm.position.set(s * 0.05, 0.035, -0.005);
      arm.rotation.z = s * 0.3;
      const housing = new THREE.Mesh(new RoundedBoxGeometry(0.19, 0.1, 0.1, 3, 0.04), this.paint);
      housing.position.set(s * 0.15, 0.075, -0.01);
      housing.rotation.y = s * 0.1;
      const cap = rbx(0.17, 0.09, 0.02, 1, 0.009, 'blackPlastic');
      cap.position.set(s * 0.15, 0.075, -0.058);
      cap.rotation.y = s * 0.1;
      const glass = this.km(new THREE.PlaneGeometry(0.155, 0.075), 'mirror');
      glass.position.set(s * 0.15, 0.075, -0.07);
      glass.rotation.y = Math.PI + s * 0.1;
      const rep = new THREE.Mesh(new RoundedBoxGeometry(0.1, 0.012, 0.03, 1, 0.005), this.indMat[s]);
      rep.position.set(s * 0.17, 0.028, 0.02);
      rep.rotation.y = s * 0.1;
      fold.add(base, arm, housing, cap, glass, rep);
      D.attach(fold);
      pv.mirror[s] = fold;
      // door card inside
      const belt = this.surf((U.d0 + U.d1) / 2, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
      const zc = (this.zOf(U.d0) + this.zOf(U.d1)) / 2, len = this.zOf(U.d1) - this.zOf(U.d0) - 0.06;
      const xin = this.hw(0.55) * B.cabinWidth - 0.035;
      const card = rbx(0.05, belt - B.rideHeight - 0.18, len, 1, 0.02, 'interior');
      card.position.set(s * xin, (belt + B.rideHeight + 0.18) / 2, zc);
      const top = rbx(0.07, 0.03, len, 1, 0.012, 'dash');
      top.position.set(s * (xin - 0.01), belt - 0.02, zc);
      const arm2 = rbx(0.08, 0.04, len * 0.5, 1, 0.015, 'alcantara');
      arm2.position.set(s * (xin - 0.05), belt - 0.22, zc - len * 0.08);
      const pull = rbx(0.02, 0.02, 0.12, 1, 0.008, 'darkChrome');
      pull.position.set(s * (xin - 0.035), belt - 0.12, zc + len * 0.28);
      const spk = this.km(new THREE.CircleGeometry(0.075, 16), 'grille', 'fit');
      spk.position.set(s * (xin - 0.027), B.rideHeight + 0.32, zc + len * 0.25);
      spk.rotation.y = -s * Math.PI / 2;
      const sw = rbx(0.05, 0.02, 0.07, 1, 0.006, 'gloss');
      sw.position.set(s * (xin - 0.075), belt - 0.195, zc - len * 0.05);
      const red = this.km(new THREE.BoxGeometry(0.003, 0.006, len * 0.9), 'red');
      red.position.set(s * (xin - 0.026), belt - 0.08, zc);
      on(D, card, top, arm2, pull, spk, sw, red);
    }

    // ---- fuel flap on the left rear quarter
    const zf0 = this.zR + 0.02, zf1 = this.zR + 0.2, nyf0 = 0.66, nyf1 = 0.8;
    this.kp((a, b) => this.sidePoint(lerp(zf0, zf1, a), lerp(nyf0, nyf1, b), -1), 3, 3, 'soot', V(-1, 0, 0), 0.0008);
    const capP = this.sidePoint((zf0 + zf1) / 2, (nyf0 + nyf1) / 2, -1);
    const fCap = this.km(new THREE.CylinderGeometry(0.028, 0.028, 0.02, 10).rotateZ(Math.PI / 2), 'blackPlastic');
    fCap.position.copy(capP).add(V(0.003, 0, 0));
    const fp = this.sidePoint(zf1, (nyf0 + nyf1) / 2, -1);
    pv.fuel = new THREE.Group();
    pv.fuel.position.copy(fp);
    this.body.add(pv.fuel);
    this.animated.push(pv.fuel);
    on(pv.fuel, this.patch((a, b) => this.sidePoint(lerp(zf0 + 0.004, zf1 - 0.004, a), lerp(nyf0 + 0.01, nyf1 - 0.01, b), -1), 4, 4, this.paint, V(-1, 0, 0), 0.003));

    // ---- roof: shark-fin antenna
    const fin = new THREE.Shape();
    fin.moveTo(0, 0); fin.lineTo(0.17, 0); fin.quadraticCurveTo(0.12, 0.03, 0.03, 0.06); fin.quadraticCurveTo(0.0, 0.05, 0, 0);
    const finG = new THREE.ExtrudeGeometry(fin, { depth: 0.04, bevelEnabled: true, bevelSize: 0.006, bevelThickness: 0.006, bevelSegments: 1, curveSegments: 5 });
    finG.translate(0, 0, -0.02);
    finG.rotateY(-Math.PI / 2);
    const finM = new THREE.Mesh(finG, this.paint);
    const fz = this.zOf(B.uRR + 0.035);
    finM.position.set(0, this.roofY(B.uRR + 0.035) - 0.004, fz);
    this.body.add(finM);

    // ---- wipers
    const wsBot = V(0, this.roofY(B.uWB) + 0.02, this.zOf(B.uWB) - 0.012);
    const wsTop = V(0, B.roofHeight, this.zOf(B.uRF));
    const slope = wsTop.clone().sub(wsBot).normalize();
    const n = V(0, -slope.z, slope.y).normalize();
    pv.wipers = [];
    // tandem pair parking toward -X: the two fans overlap across the screen
    for (const [x, len, dy] of [[0.56, 0.6, -0.028], [0.02, 0.58, 0]]) {
      const piv = this.wiperPivot(V(x, wsBot.y + 0.012 + dy, wsBot.z - 0.03), V(-1, 0, 0), n, len);
      piv.userData.len = len;
      pv.wipers.push(piv);
    }
    // rear wiper on the tailgate glass
    const rgBot = V(0, this.roofY(B.uRB + 0.015), this.zOf(B.uRB + 0.015));
    const rgTop = V(0, this.roofY(B.uRR - 0.01), this.zOf(B.uRR - 0.01));
    const rs = rgTop.clone().sub(rgBot).normalize();
    const rn = V(0, rs.z, -rs.y).normalize();
    pv.rearWiper = this.wiperPivot(rgBot.clone().addScaledVector(rn, 0.012), V(1, 0, 0), rn, 0.36);
    this.body.remove(pv.rearWiper);
    this.animated.splice(this.animated.indexOf(pv.rearWiper), 1);
    this.body.add(pv.rearWiper);
    this.into(pv.hatch, pv.rearWiper);
  }

  // wiper on a pivot whose local Y is the glass normal and local X the parked direction
  wiperPivot(at, parkDir, normal, len) {
    const S = this.S;
    const X = parkDir.clone().addScaledVector(normal, -parkDir.dot(normal)).normalize();
    const Y = normal.clone();
    const Z = new THREE.Vector3().crossVectors(X, Y);
    const g = new THREE.Group();
    g.position.copy(at);
    g.quaternion.setFromRotationMatrix(new THREE.Matrix4().makeBasis(X, Y, Z));
    const sweep = new THREE.Group();
    g.add(sweep);
    void S;
    const kg = (g, cell) => new THREE.Mesh(setRectUV(g, kitRect(cell), 'solid'), this.S.kit);
    const cap = kg(new THREE.CylinderGeometry(0.018, 0.022, 0.025, 10), 'blackPlastic');
    const arm = kg(new RoundedBoxGeometry(len * 0.92, 0.012, 0.018, 1, 0.005), 'blackPlastic');
    arm.position.set(len * 0.46, 0.012, 0);
    const blade = kg(new RoundedBoxGeometry(len * 0.95, 0.014, 0.012, 1, 0.004), 'trim');
    blade.position.set(len * 0.52, 0.004, -0.012);
    sweep.add(cap, arm, blade);
    this.body.add(g);
    this.animated.push(g);
    g.userData.sweep = sweep;
    return g;
  }

  // ------------------------------------------------------------ lights
  _buildLights() {
    const B = this.B, S = this.S, pv = this.pv, hwm = B.width / 2;
    const fwd = V(0, 0, 1), back = V(0, 0, -1);
    this.headPos = [];
    this.tailPos = [];
    this.lightCracks = { head: [], tail: [] };
    const crack = (fn, nu, nv, dir, off, seed, parent) => {
      const m = this.patch(fn, nu, nv, this.crackMats[seed % this.crackMats.length], dir, off);
      m.visible = false;
      m.userData.keep = true;
      m.renderOrder = 3;
      if (parent) this.into(parent, m);
      return m;
    };
    for (const sd of [-1, 1]) {
      // ---- headlight
      const fn = (a, b) => this.frontPoint(sd * (lerp(0.41, 0.86, a) + b * 0.07) * hwm, lerp(0.585, 0.8 - a * 0.06, b));
      this.kp(fn, 10, 4, 'gloss', fwd, 0.004);
      this.patch((a, b) => fn(lerp(0.3, 0.86, a), lerp(0.12, 0.8, b)), 8, 3, this.reflMat, fwd, 0.006);
      this.patch((a, b) => fn(lerp(0.04, 0.98, a), lerp(0.84, 0.94, b)), 18, 1, this.headMat, fwd, 0.011);
      this.patch((a, b) => fn(lerp(0.9, 0.98, a), lerp(0.2, 0.84, b)), 2, 6, this.headMat, fwd, 0.011);
      this.patch((a, b) => fn(lerp(0.05, 0.24, a), lerp(0.12, 0.42, b)), 4, 2, this.indMat[sd], fwd, 0.01);
      for (const t of [0.4, 0.68]) {
        const p = fn(t, 0.45);
        const ring = this.km(new THREE.CylinderGeometry(0.04, 0.046, 0.03, 16, 1, true), 'chrome');
        ring.rotation.x = Math.PI / 2 - 0.4;
        ring.position.copy(p).add(V(0, 0, 0.006));
        const lens = new THREE.Mesh(new THREE.SphereGeometry(0.032, 14, 5, 0, Math.PI * 2, 0, Math.PI / 2), this.headMat);
        lens.rotation.x = Math.PI / 2 - 0.4;
        lens.position.copy(p).add(V(0, 0, 0.016));
        const cut = this.km(new THREE.TorusGeometry(0.034, 0.004, 4, 16), 'darkChrome');
        cut.rotation.x = -0.4;
        cut.position.copy(p).add(V(0, 0, 0.018));
        this.body.add(lens);
        this.headPos.push(p.clone());
      }
      this.patch(fn, 10, 4, S.lens, fwd, 0.032);
      this.lightCracks.head.push(crack(fn, 10, 4, fwd, 0.035, sd + 2));

      // ---- tail light on the tailgate (inner) and the quarter (outer corner)
      const tfn = (a, b) => this.rearPoint(sd * lerp(0.34, 0.84, a) * hwm, lerp(0.66, 0.86 + a * 0.03, b));
      const H = pv.hatch;
      const parts = [
        this.kp(tfn, 10, 3, 'gloss', back, 0.004),
        this.patch((a, b) => tfn(lerp(0.04, 0.97, a), lerp(0.74, 0.86, b)), 16, 1, this.tailMat, back, 0.01),
        this.patch((a, b) => tfn(lerp(0.04, 0.1, a), lerp(0.12, 0.74, b)), 1, 5, this.tailMat, back, 0.01),
        this.patch((a, b) => tfn(lerp(0.5, 0.95, a), lerp(0.16, 0.62, b)), 8, 3, this.brakeMat, back, 0.009),
        this.patch((a, b) => tfn(lerp(0.14, 0.45, a), lerp(0.4, 0.66, b)), 5, 2, this.indMat[sd], back, 0.009),
        this.patch((a, b) => tfn(lerp(0.14, 0.45, a), lerp(0.1, 0.34, b)), 5, 2, sd > 0 ? this.revMat : this.fogRMat, back, 0.009),
        this.patch(tfn, 10, 3, this.tailLensMat, back, 0.03),
      ];
      this.into(H, ...parts);
      this.lightCracks.tail.push(crack(tfn, 10, 3, back, 0.033, sd + 5, H));
      this.tailPos.push(tfn(0.6, 0.6).add(V(0, 0, -0.02)));
      const cfn = (a, b) => this.sidePoint(lerp(this.zOf(0.03), this.zOf(0.085), a), lerp(0.68, 0.88, b), sd);
      this.kp(cfn, 5, 2, 'gloss', V(sd, 0, -0.3), 0.004);
      this.patch((a, b) => cfn(a, lerp(0.55, 0.75, b)), 6, 1, this.tailMat, V(sd, 0, -0.3), 0.009);
      this.patch(cfn, 6, 3, this.tailLensMat, V(sd, 0, -0.3), 0.022);
    }
    // plate + plate lights + badges on the tailgate
    const H = pv.hatch;
    const plate = this.kp((a, b) => this.rearPoint(lerp(0.26, -0.26, a), lerp(0.43, 0.56, b)), 4, 1, kitPlate('P-' + (100 + Math.floor(Math.random() * 899))), back, 0.007);
    const recess = this.kp((a, b) => this.rearPoint(lerp(0.3, -0.3, a), lerp(0.41, 0.585, b)), 4, 1, 'blackPlastic', back, 0.003);
    const pl = [];
    for (const x of [-0.15, 0.15]) {
      const m = new THREE.Mesh(new RoundedBoxGeometry(0.05, 0.008, 0.018, 1, 0.003), this.plateLightMat);
      m.position.copy(this.rearPoint(x, 0.585)).add(V(0, 0, -0.012));
      this.body.add(m); pl.push(m);
    }
    const badge = new THREE.Mesh(setRectUV(new THREE.CircleGeometry(0.055, 20), kitBadge('P', '#b01010'), 'fit'), this.S.kit);
    badge.position.copy(this.rearPoint(0, 0.7)).add(V(0, 0, -0.012));
    badge.rotation.y = Math.PI;
    const script = new THREE.Mesh(setRectUV(new THREE.PlaneGeometry(0.15, 0.055), SCRIPT_UV.gti, 'fit'), this.scriptMat);
    script.position.copy(this.rearPoint(-0.5 * hwm, 0.6)).add(V(0, 0, -0.012));
    script.rotation.y = Math.PI;
    const name = new THREE.Mesh(setRectUV(new THREE.PlaneGeometry(0.2, 0.05), SCRIPT_UV.pico, 'fit'), this.scriptMat);
    name.position.copy(this.rearPoint(0.48 * hwm, 0.6)).add(V(0, 0, -0.012));
    name.rotation.y = Math.PI;
    this.body.add(badge, script, name);
    this.into(H, plate, recess, ...pl, badge, script, name);
  }

  _buildInterior(opts) { buildInterior(this, opts); }

  _picoSpoiler() {
    const B = this.B, pv = this.pv;
    const z = this.zOf(B.uRR) - 0.06;
    const w = this.hw(B.uRR) * B.roofWidth * 2 + 0.05;
    const g = new THREE.Group();
    const wing = new THREE.Mesh(new RoundedBoxGeometry(w, 0.035, 0.3, 2, 0.014), this.paint);
    wing.rotation.x = 0.16;
    const lip = new THREE.Mesh(setRectUV(new RoundedBoxGeometry(w * 0.96, 0.012, 0.06, 1, 0.005), kitRect('gloss'), 'solid'), this.S.kit);
    lip.position.set(0, -0.012, -0.15);
    lip.rotation.x = 0.16;
    const brake = new THREE.Mesh(new RoundedBoxGeometry(0.36, 0.014, 0.02, 1, 0.005), this.brakeMat);
    brake.position.set(0, -0.024, -0.135);
    g.add(wing, lip, brake);
    for (const s of [-1, 1]) {
      const ep = new THREE.Mesh(new RoundedBoxGeometry(0.02, 0.07, 0.3, 1, 0.008), this.paint);
      ep.position.set(s * (w / 2 - 0.01), -0.02, -0.01);
      ep.rotation.x = 0.16;
      g.add(ep);
    }
    g.position.set(0, this.roofY(B.uRR) + 0.006, z);
    this.body.add(g);
    this.into(pv.hatch, g);
  }

  _buildExhausts() {
    const B = this.B, S = this.S, hwm = B.width / 2;
    this.exhaustPoints = [];
    this.exhaustX = 0.5 * hwm;
    for (const s of [-1, 1]) {
      const x = s * 0.5 * hwm;
      const p = this.rearPoint(x, 0.15);
      const g = new THREE.Group();
      void S;
      const kg = (g, cell, mode = 'solid') => new THREE.Mesh(setRectUV(g, kitRect(cell), mode), this.S.kit);
      const tip = kg(new THREE.CylinderGeometry(0.048, 0.044, 0.14, 16, 1, true), 'tip', 'fit');
      tip.rotation.x = Math.PI / 2;
      tip.scale.set(1.25, 1, 1);
      const roll = kg(new THREE.TorusGeometry(0.046, 0.005, 4, 16), 'chrome');
      roll.scale.set(1.25, 1, 1);
      roll.position.z = -0.07;
      const inner = kg(new THREE.CircleGeometry(0.044, 12), 'soot');
      inner.scale.set(1.25, 1, 1);
      inner.rotation.y = Math.PI; inner.position.z = -0.03;
      g.add(tip, roll, inner);
      g.position.set(x, this.bottom(0.02) + 0.1, p.z + 0.04);
      this.body.add(g);
      this.exhaustPoints.push(V(x, g.position.y, g.position.z - 0.09));
      // the bumper cut-out around the tip
      const cut = this.kp((a, b) => this.rearPoint(x + lerp(-0.09, 0.09, a), lerp(0.08, 0.2, b)), 3, 1, 'soot', V(0, 0, -1), 0.006);
      this.into(this.pv.bumperR, cut);
    }
  }

  // merge each pivot's static content (doors, hood...) into a few meshes
  _finishPivots() {
    const pv = this.pv;
    const nested = [pv.mirror[1], pv.mirror[-1], pv.rearWiper];
    for (const g of [pv.door[1], pv.door[-1], pv.hood, pv.hatch, pv.bumperF, pv.bumperR, pv.fuel, pv.mirror[1], pv.mirror[-1]]) {
      mergeStatic(g, nested.filter((n) => n !== g));
    }
    for (const w of [...pv.wipers, pv.rearWiper]) mergeStatic(w.userData.sweep); // merge inside the sweep so the blade still rotates
    this.parts = new PicoParts(this);
  }

  // ------------------------------------------------------------ wet glass
  // droplet overlay on the windscreen: the wipers clear it along their arcs and
  // the droplets build back up while the glass is wet
  _wetGlass() {
    // last time (s) each blade angle was swept: 64 bins per wiper, written on the CPU
    const sweepData = new Float32Array(64 * 2).fill(-1e4);
    const sweepTex = new THREE.DataTexture(sweepData, 64, 2, THREE.RedFormat, THREE.FloatType);
    sweepTex.needsUpdate = true;
    this._sweep = { data: sweepData, tex: sweepTex, prev: [0, 0] };
    // wiper arcs are uniform arrays (their .array elements are set in place)
    this.wetU = {
      ...Uni({ uWet: 0, uNow: 0 }),
      uWP: uniformArray([new THREE.Vector3(), new THREE.Vector3()]), uWX: uniformArray([new THREE.Vector3(), new THREE.Vector3()]),
      uWZ: uniformArray([new THREE.Vector3(), new THREE.Vector3()]), uWA: uniformArray([new THREE.Vector2(1.45, 0.5), new THREE.Vector2(1.3, 0.46)]),
    };
    const U = this.wetU;
    // wipers are built after the greenhouse: fill the arcs lazily
    this._wiperArcs = () => {
      const W = this.pv.wipers;
      for (let k = 0; k < 2; k++) {
        const g = W?.[k];
        if (!g) continue;
        U.uWP.array[k].copy(g.position);
        U.uWX.array[k].set(1, 0, 0).applyQuaternion(g.quaternion);
        U.uWZ.array[k].set(0, 0, 1).applyQuaternion(g.quaternion);
        U.uWA.array[k].y = g.userData.len || U.uWA.array[k].y;
      }
      this._wiperArcs = null;
    };
    const mat = new THREE.MeshStandardMaterial({ color: 0xdfe8f0, transparent: true, depthWrite: false, roughness: 0.03, metalness: 0.1, envMapIntensity: 2.2 });
    // time since each blade last swept this point (from the CPU sweep bins)
    let age = float(99);
    for (let k = 0; k < 2; k++) {
      const d = positionGeometry.sub(U.uWP.element(k));
      const x = dot(d, U.uWX.element(k)), z = dot(d, U.uWZ.element(k));
      const A = U.uWA.element(k);
      const r = length(vec2(x, z)), sw = atan(z.negate(), x).negate().div(A.x);
      const inside = r.greaterThan(A.y.mul(0.06)).and(r.lessThan(A.y)).and(sw.greaterThanEqual(-0.04)).and(sw.lessThanEqual(1));
      const last = texture(sweepTex, vec2(tclamp(sw, 0, 1).mul(0.984).add(0.008), (k + 0.5) * 0.5)).r;
      age = tmin(age, select(inside, U.uNow.sub(last), float(99)));
    }
    const t = texture(dropletTexture(), uv().mul(vec2(3, 2)));
    // drops reappear one by one after the blade passes (~10 s to full)
    const dens = tclamp(age.mul(0.1).sub(0.05), 0, 1).mul(U.uWet);
    const on = tstep(t.b, dens).mul(tsmooth(0.4, 0.9, t.g));
    const gH = t.r.mul(on);
    slots(mat, {
      color: () => vec4(materialColor.rgb.mul(t.r.mul(0.6).add(0.55)), on.mul(float(1).sub(t.r).mul(0.3).add(0.16))),
      normal: () => normalize(materialNormal.add(vec3(dFdx(gH), dFdy(gH), 0).mul(6))),
    });
    this.mats.push(mat);
    const m = new THREE.Mesh(this.windscreen.geometry, mat);
    m.renderOrder = 3;
    m.visible = false;
    m.userData.keep = m.userData.noDent = m.userData.noShadow = true;
    this.body.add(m);
    this.wetMesh = m;
  }

  setWet(v) { this.wet = v ? 1 : 0; }

  // ------------------------------------------------------------ runtime
  setOpen(part, v) { this.parts.setOpen(part, v); }
  getOpen(part) { return this.parts.getOpen(part); }

  // DamageModel hooks
  onDent(d, strength, silent) {
    this.parts.onDent(d, strength, silent);
    // remember the last 8 dents for the scrape / cracked-plastic shader
    const S = this.wearU.uScrape.array;
    S.unshift(S.pop().set(d.x, d.y, d.z, clamp(strength / 22, 0.15, 1)));
  }
  onHealth(h) { this.parts.onHealth(h); }
  onRepair() {
    this.parts.onRepair();
    for (const v of this.wearU.uScrape.array) v.set(0, -9, 0, 0);
  }

  // catalog: crank, fire, high idle (the exhibit drives the rpm curve)
  coldStart() { this.cold = { t: 0, fired: false }; }

  // which detail groups render: cabin (close / door or tailgate open) and bay
  // (bonnet open / camera over the bay); `detailMode` 'on' forces both
  _gateDetail() {
    const lod0 = this.lodApplied <= 0;
    let dCab = 99, dBay = 99;
    const cam = CAR_LOD.camera;
    if (cam && lod0) {
      _cw.setFromMatrixPosition(cam.matrixWorld);
      dCab = _cp.set(0, 0.95, -0.1).applyMatrix4(this.body.matrixWorld).distanceTo(_cw);
      dBay = _cp.set(0, 0.85, this.zF).applyMatrix4(this.body.matrixWorld).distanceTo(_cw);
    }
    const H = this.parts.hinges, force = this.detailMode === 'on';
    this.cabDetail.visible = lod0 && (force || H.doorL.angle > 0.02 || H.doorR.angle > 0.02 || H.hatch.angle > 0.02 || dCab < 2.8);
    this.bayDetail.visible = lod0 && (force || H.hood.angle > 0.01 || dBay < 1.3);
  }

  apply(st) {
    const dt = clamp(st.dt ?? 0.016, 0, 0.1);
    this.time += dt;
    this._st = st;
    const speed = Math.abs(st.speed ?? 0), thr = st.throttle ?? 0, rpm = st.rpm ?? 900;
    const P = this.spec.physics || {};
    // FWD torque steer: the wheel tugs on a hard launch
    const launchK = thr > 0.7 && speed < 14 && (st.gear ?? 1) <= 2 ? thr * (1 - speed / 14) : 0;
    this.torqueK = (this.torqueK || 0) + (launchK - (this.torqueK || 0)) * clamp(dt * 6, 0, 1);
    const tug = this.torqueK * (0.03 + 0.018 * Math.sin(this.time * 6.3) + 0.01 * Math.sin(this.time * 17.1));
    // ABS: hard braking pulses (~14 Hz) through the pedal and the steering
    this.absOn = !!(st.abs ?? ((st.brake ?? 0) > 0.95 && speed > 8)) && speed > 1.5;
    const pulse = this.absOn ? Math.sin(this.time * Math.PI * 2 * 14) : 0;
    const steer0 = st.steer, pedal0 = st.brakePedal;
    st.steer = steer0 + tug + pulse * 0.006;
    if (this.absOn) st.brakePedal = (pedal0 ?? 1) * (0.84 + 0.16 * pulse);
    // cold start: starter crank shake, then the engine catches
    let crank = 0;
    if (this.cold) {
      const c = this.cold;
      c.t += dt;
      if (c.t < 0.9) crank = 1;
      else if (!c.fired) { c.fired = true; this.coldPuff = 1; }
      if (c.t > 8) this.cold = null;
    }
    if (crank) { st.roll = (st.roll || 0) + Math.sin(this.time * Math.PI * 2 * 8.5) * 0.0045; st.heave = (st.heave || 0) + Math.sin(this.time * 47) * 0.0012; }
    super.apply(st);
    st.steer = steer0; st.brakePedal = pedal0;
    const lod = this.lodApplied < 0 ? 0 : this.lodApplied;

    // hard cornering: the inside rear wheel lifts off (roll + twist beam)
    const lat = st.latAcc ?? 0;
    const liftT = clamp((Math.abs(lat) - 6.5) * 0.014, 0, 0.045);
    this.lift = (this.lift || 0) + (liftT - (this.lift || 0)) * clamp(dt * 10, 0, 1);
    if (this.lift > 1e-4) {
      const w = this.wheels.find((x, i) => i >= 2 && x.side === Math.sign(lat));
      if (w) {
        w.group.position.y += this.lift;
        if (this.tyreU) this.tyreU.uLoad.value.setComponent(this.wheels.indexOf(w), 0);
      }
    }

    this.parts.update(dt, st);
    this._gateDetail();
    // linkages + cabin only matter at LOD0
    const show = lod === 0;
    if (show !== this._suspShown) { this._suspShown = show; this.susp.mesh.visible = show; }
    if (show) { updateSuspension(this); updateInterior(this, st, dt); }
    this._lights(st);

    // engine rocks on its mounts; fan spins with revs (blurs when fast)
    if (this.bayDetail.visible) {
      const shake = Math.sin(this.time * rpm / 60 * Math.PI * 2) * 0.0012 * (st.speed > 1 ? 0.4 : 1) + crank * Math.sin(this.time * 53) * 0.004;
      this.engine.rotation.x = -thr * 0.035 + shake;
      this.engine.position.y = this.engineBase.y + shake * 0.6;
      const fanRev = (rpm / 60) * 0.35;
      this.fan.rotation.z += dt * fanRev * Math.PI * 2;
      const blur = clamp((fanRev - 6) / 8, 0, 1);
      this.fanBlur.visible = blur > 0.02;
      this.fanBlurMat.opacity = blur * 0.9;
      this.fanBlades.visible = blur < 0.85;
      // manifold heat shimmer builds with high revs, fades slowly
      const hot = rpm > (P.redline || 7000) * 0.7 ? 1 : 0;
      this.bayHeat = clamp((this.bayHeat || 0) + (hot ? dt * 0.6 : -dt * 0.09), 0, 1);
      this.bayHaze.visible = this.bayHeat > 0.02;
      this.bayHazeMat.opacity = this.bayHeat * 0.4;
      this.bayHazeMat.map.offset.y -= dt * 0.8;
      this._flexHose();
    }

    // wet glass: wiper sweep phase + time since they parked
    if (this._wiperArcs) this._wiperArcs();
    const wet = this.wet || 0;
    this.wetMesh.visible = wet > 0 && lod === 0;
    if (this.wetMesh.visible) {
      const U = this.wetU, S = this._sweep;
      U.uWet.value = wet;
      U.uNow.value = this.time;
      // stamp every angle bin the blade crossed since last frame
      for (let k = 0; k < 2; k++) {
        const f = clamp(Math.abs(this.pv.wipers[k].userData.sweep.rotation.y) / U.uWA.array[k].x, 0, 1);
        const lo = Math.min(S.prev[k], f), hi = Math.max(S.prev[k], f);
        for (let i = Math.max(0, Math.floor(lo * 64) - 1); i <= Math.min(63, Math.ceil(hi * 64)); i++) S.data[k * 64 + i] = this.time;
        S.prev[k] = f;
      }
      S.tex.needsUpdate = true;
    }
  }

  // the intake hose follows the engine rock from the throttle-body end
  _flexHose() {
    const H = this.hose, e = this.engine;
    if (!H) return;
    const P = H.mesh.geometry.attributes.position, a = P.array, r = H.rest, w = H.w;
    const E = this.engineBase, dy = e.position.y - E.y, c = Math.cos(e.rotation.x), sn = Math.sin(e.rotation.x);
    for (let i = 0, n = w.length; i < n; i++) {
      const k = i * 3, y = r[k + 1] - E.y, z = r[k + 2] - E.z;
      const ny = y * c - z * sn + E.y + dy, nz = y * sn + z * c + E.z;
      a[k + 1] = r[k + 1] + (ny - r[k + 1]) * w[i];
      a[k + 2] = r[k + 2] + (nz - r[k + 2]) * w[i];
    }
    P.needsUpdate = true;
  }

  // particles this car emits through the shared effects system (race + catalog)
  emitFx(fx, dt, v) {
    const st = this._st;
    if (!st || this.lodApplied > 0) return;
    this.body.updateMatrixWorld();
    const M = this.body.matrixWorld, vel = v.vel || _cv.set(0, 0, 0);
    const P = this.spec.physics || {};
    const back = _cd.set(0, 0, -1).transformDirection(M);
    // cold-start condensation: one white puff from each tip
    if (this.coldPuff) {
      this.coldPuff = 0;
      for (const ep of this.exhaustPoints) {
        _cp.copy(ep).applyMatrix4(M);
        for (let k = 0; k < 4; k++) {
          fx.smoke.spawn(_cp, _cw.copy(back).multiplyScalar(1.2 + Math.random()).add(_cv2.set((Math.random() - 0.5) * 0.5, 0.25 + Math.random() * 0.3, (Math.random() - 0.5) * 0.5)),
            { life: 1.6 + Math.random() * 0.6, size: 0.16 + Math.random() * 0.1, grow: 0.6, color: [0.95, 0.96, 0.98], alpha: 0.2, drag: 1.6, gravity: -0.35, spin: 0.6 });
        }
      }
    }
    // light steam trail at idle on cold nights
    const idle = Math.abs(st.speed ?? 0) < 1.5 && (st.rpm ?? 0) > 300 && (st.rpm ?? 0) < (P.idle || 900) * 1.9;
    if ((st.night ?? st.lightsOn) && idle && Math.random() < dt * 9) {
      for (const ep of this.exhaustPoints) {
        _cp.copy(ep).applyMatrix4(M);
        fx.smoke.spawn(_cp, _cw.copy(back).multiplyScalar(0.5 + Math.random() * 0.4).add(_cv2.set(vel.x * 0.5, 0.18, vel.z * 0.5)),
          { life: 1.6 + Math.random(), size: 0.1, grow: 0.45, color: [0.9, 0.92, 0.95], alpha: 0.14, drag: 1.2, gravity: -0.25, spin: 0.5 });
      }
    }
    // ABS: short chirp-smoke bursts at the front contact patches
    if (this.absOn) {
      this.absT = (this.absT || 0) + dt;
      if (this.absT > 0.14) {
        this.absT = 0;
        for (let i = 0; i < 2; i++) {
          this.wheels[i].group.getWorldPosition(_cp);
          _cp.y -= this.B.wheelRadius * 0.85;
          for (let k = 0; k < 3; k++) fx.smoke.spawn(_cp, _cw.set(vel.x * 0.3 + (Math.random() - 0.5), 0.4 + Math.random() * 0.4, vel.z * 0.3 + (Math.random() - 0.5)),
            { life: 0.8 + Math.random() * 0.5, size: 0.22, grow: 0.9, color: [0.9, 0.9, 0.92], alpha: 0.18, drag: 1.4, gravity: -0.2, spin: 1 });
        }
      }
    }
    // punctured radiator: steam through the grille and the bonnet shut line
    const steam = this.parts.steam || 0;
    if (steam > 0) {
      let n = dt * 12 * steam;
      while (n > 0) {
        if (Math.random() < n) {
          const hood = Math.random() < 0.45;
          _cp.set((Math.random() - 0.5) * 0.7, hood ? 0.95 : 0.55, this.L / 2 - (hood ? 0.55 : 0.12)).applyMatrix4(M);
          fx.smoke.spawn(_cp, _cw.set(vel.x * 0.5 + (Math.random() - 0.5) * 0.6, 0.9 + Math.random() * 0.8, vel.z * 0.5 + (Math.random() - 0.5) * 0.6),
            { life: 0.9 + Math.random() * 0.6, size: 0.12, grow: 0.5, color: [0.94, 0.95, 0.97], alpha: 0.13, drag: 1.6, gravity: -0.5, spin: 0.8 });
        }
        n -= 1;
      }
    }
  }

  _lights(st) {
    const broken = this.lightsBroken || {};
    const on = !!st.lightsOn;
    const brake = st.brake > 0.05;
    this.tailMat.emissiveIntensity = broken.tail ? 0.05 : on ? 1.8 : 0.7;
    this.brakeMat.emissiveIntensity = broken.tail ? (brake ? 0.6 : 0) : brake ? 6 + st.brake * 3 : 0;
    this.fogMat.emissiveIntensity = broken.head ? 0 : on ? 2.2 : 0;
    this.fogRMat.emissiveIntensity = broken.tail ? 0 : on && this.opts.fog ? 4 : brake ? 0.5 : 0.08;
    this.plateLightMat.emissiveIntensity = on ? 1.5 : 0;
    for (const m of this.lightCracks.head) m.visible = !!broken.head;
    for (const m of this.lightCracks.tail) m.visible = !!broken.tail;
    // indicators: hazards on a wreck or when asked; auto-indicate on slow tight turns
    let left = false, right = false;
    const hazard = this.parts.hazard || st.wrecked;
    const sp = st.speed ?? 0;
    if (hazard) left = right = true;
    else if (sp > 0.5 && sp < 14 && Math.abs(st.steer) > 0.16) { if (st.steer > 0) left = true; else right = true; }
    this.indicating = left ? (right ? 0 : 1) : right ? -1 : null;
    const blink = (this.time % 0.76) < 0.4;
    // steering left (+steer) turns toward +X? the car's +X is its left when facing +Z
    this.indMat[1].emissiveIntensity = left && blink ? 5 : 0;
    this.indMat[-1].emissiveIntensity = right && blink ? 5 : 0;
    this.blinkOn = blink && (left || right);
  }

  dispose() {
    this.parts?.dispose();
    for (const m of this.ownMats) { PROBE_MATS.delete(m); m.dispose(); }
    super.dispose?.();
  }
}
