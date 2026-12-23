// IdentityCar: the shared platform (CarModel) plus a per-car identity read
// from spec.features (see identities.js). No car ids are hard-coded: every
// difference between cars is data — atlas cells, lamp layouts, body add-ons,
// aero, doors, engines, wheels, interior, ride, effects and catalog controls.
//
// Cost model: all identity surfaces share one atlas material with the lamp-zone
// emissive shader (+1 draw after the static merge); animated parts sit on
// pivots and are merged per material inside each pivot.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { CarModel, SECTION, mergeStatic, lerp, smooth, PROBE_MATS } from '../CarModel.js';
import { kitRect, kitBadge, kitPlate, setRectUV, hazeTexture, tyreMaps } from '../carTextures.js';
import { identityAtlas, liveryTexture, puddleTexture, meshCardTexture } from './idTextures.js';
import * as P from './idParts.js';
import {
  attribute, positionGeometry, normalGeometry, normalWorld, materialColor, materialRoughness, materialNormal,
  materialEmissive, materialClearcoat, texture, uv, uniformArray, vec2, vec3, vec4, float, int, select, fract, sin, dot,
  floor, abs, mod, mix as tmix, step as tstep, smoothstep as tsmooth, max as tmax, clamp as tclamp, normalize,
} from 'three/tsl';
import { slots, U } from '../../core/nodeMat.js';

const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const { V, FWD, BACK, UP } = P;
const _v = new THREE.Vector3(), _v2 = new THREE.Vector3(), _m = new THREE.Matrix4(), _q = new THREE.Quaternion();
const LAMP_MAP = { headHousing: 'head', tail: 'tail', drl: 'drl', indicator: 'ind', reverse: 'rev', tailBar: 'tailBar', stop: 'tail', projector: 'head' };

// ---- TSL helpers for the identity materials
const idHash = (p) => fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))).mul(43758.5453));
function idNoise(p) {
  const i = floor(p), f0 = fract(p), f = f0.mul(f0).mul(float(3).sub(f0.mul(2)));
  const h = (x, y, z) => idHash(i.add(vec3(x, y, z)));
  return tmix(
    tmix(tmix(h(0, 0, 0), h(1, 0, 0), f.x), tmix(h(0, 1, 0), h(1, 1, 0), f.x), f.y),
    tmix(tmix(h(0, 0, 1), h(1, 0, 1), f.x), tmix(h(0, 1, 1), h(1, 1, 1), f.x), f.y), f.z);
}
let _blank = null;
const BLANK_TEX = () => _blank || (_blank = new THREE.DataTexture(new Uint8Array(4), 1, 1));
// lamp zones: 0 head, 1 tail, 2 brake, 3 reverse, 4 indicator (by side, optional sequence),
// 6 DRL (welcome sweep), 7..11 extra zones, 5 off; aSeq orders the sweeps along a strip
export function idZoneEmissive(Q, geometry) {
  const zone = geometry?.hasAttribute('lampZone') ? attribute('lampZone', 'float') : float(5);
  const seq = geometry?.hasAttribute('aSeq') ? attribute('aSeq', 'float') : float(0);
  const zi = int(zone.add(0.5));
  let zc = select(zi.equal(5).or(zi.lessThan(0)).or(zi.greaterThan(11)), vec3(0), Q.uZ.element(tclamp(zi, 0, 11)));
  const ind = select(positionGeometry.x.greaterThan(0), Q.uInd.x, Q.uInd.y).mul(select(seq.greaterThan(0.001), tstep(seq, Q.uSeq.z), float(1)));
  zc = zc.mul(select(zi.equal(4), ind, float(1)));
  zc = zc.mul(select(zi.equal(6), tstep(seq, Q.uSeq.x), float(1)));
  zc = zc.mul(select(zi.equal(1).or(zi.equal(2)), tstep(seq, Q.uSeq.y), float(1)));
  zc = zc.mul(select(zi.equal(11), tstep(seq, Q.uSeq.w), float(1)));
  return materialEmissive.mul(zc);
}

// apply features.body (proportion tweaks) without touching the shared spec
function withBody(spec) {
  const F = spec.features || {};
  return F.body ? { ...spec, body: { ...spec.body, ...F.body } } : spec;
}

export class IdentityCar extends CarModel {
  constructor(spec, opts = {}) {
    super(withBody(spec), opts);
    this._postBuild(opts);
  }

  // ============================================================ build
  _build(opts) {
    const F = (this.F = this.spec.features || {});
    this.ids = { thrPrev: 0, doors: 0, doorV: 0, wing: 0, wingV: 0, flap: 0, nose: 0, air: 0, welcome: -1, welcomeT: 0, ev: 0, meter: 0, handles: 0, unlock: -9, aero: 0, heatDrive: 0, liftT: -9, pops: [], launchT: -1, lightsPrev: false, startT: -9 };
    this.ctl = { twoTone: false, livery: false, doors: false, threeWheel: false, wingAngle: 6, spoilerUp: false, sport: false, wheels: 'alloy', aero: 'road', ev: false, camber: true };
    this.fxq = [];
    this.isIdentity = true;
    this.V3 = THREE.Vector3;
    this.atlas = identityAtlas(this.spec.id, F.cells || {});
    this._makeIdMaterial();
    this._patchIdPaint();
    super._build(opts);
    this._buildIdentity(opts);
  }

  _makeIdMaterial() {
    const A = this.atlas;
    const m = new THREE.MeshPhysicalMaterial({
      map: A.map, emissiveMap: A.emissive, emissive: 0xffffff, normalMap: A.normal, normalScale: new THREE.Vector2(0.9, 0.9),
      roughnessMap: A.orm, metalnessMap: A.orm, clearcoatMap: A.orm, roughness: 1, metalness: 1, clearcoat: 1, clearcoatRoughness: 0.05, envMapIntensity: 1.2,
    });
    const Z = [];
    for (let i = 0; i < 12; i++) Z.push(new THREE.Vector3());
    // uZ is a uniform array: its Vector3s (uZ.array) are written in place every frame
    this.idU = { uZ: uniformArray(Z), ...U({ uInd: new THREE.Vector2(), uSeq: new THREE.Vector4(2, 2, 2, 0) }) };
    slots(m, { emissive: ({ geometry }) => idZoneEmissive(this.idU, geometry) });
    PROBE_MATS.add(m);
    this.mats.push(m);
    this.idMat = m;
  }

  // paint regions: two-tone / vinyl roof, stripes, exposed carbon, livery decal,
  // sun-faded clearcoat, rust, underglow bounce
  _patchIdPaint() {
    const p = this.paint, F = this.F;
    this.pU = U({
      uRoofCol: new THREE.Color(F.roof?.color || '#111'), uRoofAmt: 0, uRoofY: 99, uRoofZ: new THREE.Vector2(-99, 99), uVinyl: F.roof?.vinyl ? 1 : 0,
      uStripeCol: new THREE.Color(F.stripes?.color || '#fff'), uStripe: new THREE.Vector4(0.06, 0.14, 0, 0),
      uCarb: new THREE.Vector4(), uHoodZ: 99, uLowY: -9, uBeltY: 0.9,
      uLiv: 0, uFade: 0, uRust: 0, uRustY: 0.3, uBounce: new THREE.Color(0),
    });
    this.pU.uLivMap = texture(BLANK_TEX()); // .value takes the livery texture
    const Q = this.pU;
    // the shared platform's paint nodes (flakes, grime, scratches) sit underneath
    const prev = { color: p.colorNode, roughness: p.roughnessNode, normal: p.normalNode, emissive: p.emissiveNode, clearcoat: p.clearcoatNode };
    const P0 = positionGeometry, N = normalize(normalGeometry), up = N.y;
    const roof = tstep(Q.uRoofY, P0.y).mul(tsmooth(0.3, 0.6, up)).mul(tstep(Q.uRoofZ.x, P0.z)).mul(tstep(P0.z, Q.uRoofZ.y));
    const vinylRoof = roof.mul(Q.uVinyl).mul(Q.uRoofAmt);
    const carb = tmax(tmax(
      Q.uCarb.x.mul(tstep(Q.uHoodZ, P0.z)).mul(tsmooth(0.3, 0.55, up)).mul(tstep(Q.uBeltY.sub(0.08), P0.y)),
      Q.uCarb.y.mul(roof)), Q.uCarb.z.mul(tstep(P0.y, Q.uLowY)));
    const nz = idNoise(P0.mul(9)).mul(0.6).add(idNoise(P0.mul(31)).mul(0.4));
    const fade = Q.uFade.mul(tsmooth(0.4, 0.85, up)).mul(tstep(Q.uBeltY.sub(0.05), P0.y)).mul(nz.mul(0.35).add(0.65));
    const rust = Q.uRust.mul(tsmooth(0.62, 0.78, nz.add(Q.uRustY.sub(P0.y).mul(2.2)))).mul(tstep(P0.y, Q.uRustY.add(0.2)));
    slots(p, {
      // two-tone / vinyl roof, stripes, exposed carbon, livery, sun fade, rust
      color: ({ material }) => {
        const base = prev.color ?? materialColor;
        let c = base.rgb;
        c = tmix(c, Q.uRoofCol.mul(float(1).sub(Q.uVinyl.mul(0.12).mul(idNoise(P0.mul(700))))), roof.mul(Q.uRoofAmt));
        const ax = abs(P0.x);
        const st = Q.uStripe.z.mul(tstep(0.25, up)).mul(tstep(Q.uStripe.x, ax)).mul(tstep(ax, Q.uStripe.x.add(Q.uStripe.y))).mul(tstep(Q.uBeltY.sub(0.1), P0.y));
        c = tmix(c, Q.uStripeCol, st);
        const cp = select(abs(N.y).greaterThan(0.6), P0.xz, select(abs(N.x).greaterThan(0.6), P0.zy, P0.xy)).mul(70);
        const tw = mod(floor(cp.x).add(floor(cp.y.mul(0.5))), 2);
        const cf = fract(cp);
        const shd = select(tw.greaterThan(0.5), cf.x, cf.y);
        c = tmix(c, tmix(vec3(0.018), vec3(0.075, 0.075, 0.085), shd.mul(0.8).add(0.1)), carb);
        if (material.aoMap) { const lv = Q.uLivMap.sample(uv(material.aoMap.channel)); c = tmix(c, lv.rgb, lv.a.mul(Q.uLiv)); }
        c = tmix(c, c.mul(0.72).add(0.16), fade.mul(0.85));
        c = tmix(c, vec3(0.26, 0.1, 0.035).mul(idNoise(P0.mul(80)).mul(0.8).add(0.6)), rust);
        return vec4(c, base.a);
      },
      roughness: () => {
        const r = tmix(prev.roughness ?? materialRoughness, 0.9, tmax(rust, fade.mul(0.75)));
        return tmix(r, 0.28, carb.mul(0.6).add(vinylRoof.mul(0.4)));
      },
      normal: () => normalize((prev.normal ?? materialNormal)
        .add(vec3(idNoise(P0.mul(120)), idNoise(P0.mul(121).add(3)), 0).sub(0.5).mul(rust).mul(0.9))
        .add(vec3(idNoise(P0.mul(900)), idNoise(P0.mul(905).add(3)), 0).sub(0.5).mul(vinylRoof).mul(0.12))),
      // underglow bounce on the downward-facing panels
      emissive: () => (prev.emissive ?? materialEmissive).add(Q.uBounce.mul(tsmooth(0.15, -0.75, normalWorld.y))),
      clearcoat: () => (prev.clearcoat ?? materialClearcoat).mul(tmax(0, float(1).sub(tmax(rust, fade.mul(0.9))).sub(vinylRoof.mul(0.8)))),
    });
  }

  // ceramic discs glow orange instead of red-white
  _ceramic(mat) {
    mat.emissiveNode = mat.emissiveNode.mul(vec3(1, 0.62, 0.28).mul(1.25));
    mat.needsUpdate = true;
  }

  // ------------------------------------------------------------ material helpers
  setRectUVId(geo, cell, mode = 'fit') { return setRectUV(geo, this.atlas.rects[cell] || kitRect('trim'), mode); }
  setRectUVKit(geo, cell) { geo.clearGroups(); return setRectUV(geo, kitRect(cell), 'solid'); }
  _zoneAttr(geo, zone, seq) {
    const n = geo.attributes.position.count;
    geo.setAttribute('lampZone', new THREE.Float32BufferAttribute(new Float32Array(n).fill(zone), 1));
    geo.setAttribute('aSeq', new THREE.Float32BufferAttribute(seq || new Float32Array(n), 1));
  }
  idPatch(fn, nu, nv, cell, desired, offset, parent, zone = 5, seq = null) {
    const m = this.patch(fn, nu, nv, this.idMat, desired, offset, parent);
    setRectUV(m.geometry, this.atlas.rects[cell] || kitRect('trim'), 'fit');
    let arr = null;
    if (seq) { arr = new Float32Array((nu + 1) * (nv + 1)); for (let j = 0; j <= nv; j++) for (let i = 0; i <= nu; i++) arr[j * (nu + 1) + i] = seq(i / nu, j / nv); }
    this._zoneAttr(m.geometry, zone, arr);
    return m;
  }
  idMesh(geo, cell, mode = 'fit', parent = this.body, zone = 5) {
    geo.clearGroups();
    setRectUV(geo, this.atlas.rects[cell] || kitRect('trim'), mode);
    this._zoneAttr(geo, zone);
    const m = new THREE.Mesh(geo, this.idMat);
    parent.add(m);
    return m;
  }
  anyPatch(fn, nu, nv, cell, desired, off, parent) {
    return this.atlas.rects[cell] ? this.idPatch(fn, nu, nv, cell, desired, off, parent) : this.kitPatch(fn, nu, nv, cell, desired, off, parent);
  }
  // platform helpers re-routed to identity cells where the car defines them
  kitPatch(fn, nu, nv, cell, desired, offset, parent) {
    const r = typeof cell === 'string' && this.F?.remap?.[cell];
    if (r && this.atlas?.rects[r]) return this.idPatch(fn, nu, nv, r, desired, offset, parent);
    return super.kitPatch(fn, nu, nv, r || cell, desired, offset, parent);
  }
  kitMesh(geo, cell, mode = 'solid', parent = this.body) {
    geo.clearGroups(); // one draw even where the part is never merged (steering wheel, pivots)
    const r = typeof cell === 'string' && this.F?.remap?.[cell];
    if (r && this.atlas?.rects[r]) return this.idMesh(geo, r, mode === 'solid' ? 'fit' : mode, parent, this.F.remapZone?.[cell] ?? 5);
    return super.kitMesh(geo, r || cell, mode, parent);
  }
  lampPatch(fn, nu, nv, cell, zone, desired, offset, parent) {
    const id = LAMP_MAP[cell];
    if (id && this.atlas.rects[id]) return this.idPatch(fn, nu, nv, id, desired, offset, parent, zone);
    this._lampMaterial();
    return super.lampPatch(fn, nu, nv, cell, zone, desired, offset, parent);
  }

  // ------------------------------------------------------------ shape overrides
  _setupProfile() {
    super._setupProfile();
    const kind = this.F.section;
    if (!kind) return;
    const sec = SECTION.map(([nx, ny, c]) => [nx, ny, c]);
    for (const s of sec) {
      const [nx, ny] = s;
      if (kind === 'round') { // softer shoulder, more tumblehome
        s[0] = nx - 0.012 * Math.exp(-(((ny - 0.82) / 0.1) ** 2));
        if (ny > 0.7 && ny < 0.8) s[2] = undefined;
      } else if (kind === 'square') { // fuller, flatter sides
        if (ny > 0.05 && ny < 0.95) s[0] = nx + (1 - nx) * 0.55;
        if (ny > 0.9) s[0] = Math.min(1, nx * 1.03);
      } else if (kind === 'taut') { // a second sharp line at the shoulder
        if (Math.abs(ny - 0.57) < 1e-6) s[2] = 'c';
      } else if (kind === 'faceted') { // flat planes between creases (fewer smooth normals)
        if ([0.06, 0.22, 0.4, 0.57, 0.845, 0.945].some((v) => Math.abs(ny - v) < 1e-6)) s[2] = 'c';
        if (ny > 0.3 && ny < 0.7) s[0] = Math.max(nx, 0.99);
      }
    }
    this.sec = []; this.secRaw = [];
    sec.forEach(([nx, ny, c], i) => { this.sec.push([nx, ny]); this.secRaw.push(i); if (c) { this.sec.push([nx, ny]); this.secRaw.push(i); } });
    const B = this.B, hwm = B.width / 2, hm = B.hoodHeight - B.rideHeight;
    const S = [0];
    for (let k = 1; k < this.sec.length; k++) S.push(S[k - 1] + Math.hypot((this.sec[k][0] - this.sec[k - 1][0]) * hwm, (this.sec[k][1] - this.sec[k - 1][1]) * hm));
    this.secLen = S[S.length - 1];
    this.secS = S.map((s) => s / this.secLen);
    this.sCrease = this.secS[this.sec.findIndex(([, ny], k) => k > 0 && Math.abs(ny - 0.755) < 1e-6)];
  }

  // bonnet bulges / power domes / engine-cover humps
  _rawY(u, nx, ny) {
    let y = super._rawY(u, nx, ny);
    const Bs = this.F?.bulges;
    if (Bs) for (const b of Bs) {
      if (u < b.u0 - 0.03 || u > b.u1 + 0.03) continue;
      const wu = smooth(b.u0 - 0.03, b.u0 + 0.03, u) * (1 - smooth(b.u1 - 0.03, b.u1 + 0.03, u));
      y += b.h * wu * Math.exp(-(((nx - (b.x || 0)) / b.w) ** 2)) * smooth(0.82, 0.98, ny);
    }
    return y;
  }

  // openings in the LOD0 shell (blower hole, glass engine cover)
  _shellGeometry(N, lod, open = true) {
    const g = super._shellGeometry(N, lod, open);
    const H = lod ? null : this._holes();
    if (!H) return g;
    const P = g.attributes.position, idx = g.index.array, keep = [];
    const inHole = (i) => H.some((h) => { const z = P.getZ(i), x = Math.abs(P.getX(i)), y = P.getY(i); return z > h.z0 && z < h.z1 && x < h.x && y > h.y; });
    for (let i = 0; i < idx.length; i += 3) if (!(inHole(idx[i]) && inHole(idx[i + 1]) && inHole(idx[i + 2]))) keep.push(idx[i], idx[i + 1], idx[i + 2]);
    g.setIndex(keep);
    return g;
  }

  // engine region under a cover (mid-engine) or under a blower (front)
  _engineRegion() {
    const E = this.F.engine;
    if (!E) return null;
    if (E.type === 'blower') { const z = this.zOf(this.B.uWB) + (E.dz ?? 0.55); return { z0: z - 0.27, z1: z + 0.27, x: 0.18, y: this.topPoint(0, z).y - 0.05 }; }
    const z = this.zOf(E.u), len = E.len || 0.5;
    return { z0: z - len / 2 - 0.08, z1: z + len / 2 + 0.08, x: E.coverX ?? 0.34, y: this.topPoint(0, z).y - 0.08 };
  }
  _holes() {
    const r = this._engineRegion();
    if (!r || (this.F.engine.type !== 'blower' && !this.F.cover)) return null;
    return [r];
  }

  // extra shut lines / louvres / rivets into the body detail maps
  bodyDetailHook(D) {
    const F = this.F;
    if (F.bootLines) { // separate boot lid: rear vertical shut lines across the tail
      const uB = this.F.bootU ?? this.features.bootU;
      D.groove((sd) => [[D.px(0.004), D.py(D.sOf(0.66), sd)], [D.px(uB), D.py(D.sOf(0.72), sd)]]);
    }
    F.detail?.(D, this);
  }

  // ------------------------------------------------------------ greenhouse / doors
  _buildGreenhouse(parent = this.body, dens = 1) {
    const rings = super._buildGreenhouse(parent, dens);
    if (parent === this.body && dens === 1 && this.F.doorStyle) {
      P.buildDoors(this, this.F.doorStyle);
      const glass = this.body.children.find((o) => o.isMesh && o.material === this.S.glassFrit);
      if (glass) P.splitDoorGlass(this, glass);
    }
    return rings;
  }

  // ------------------------------------------------------------ lights
  _lf(spec, sd) {
    const [t, ...a] = spec, hwm = this.B.width / 2;
    if (t === 'front') return P.frontRect(this, sd, ...a);
    if (t === 'rear') return P.rearRect(this, sd, ...a);
    if (t === 'wrap') return P.wrapFn(this, sd, ...a);
    if (t === 'side') { const [dz0, dz1, ny0, ny1, ref] = a; const z0 = (ref === 'R' ? this.zR : this.zF); return (u, v) => this.sidePoint(z0 + lerp(dz0, dz1, u), lerp(ny0, ny1, v), sd); }
    if (t === 'cRear') return (u, v) => this.rearPoint(lerp(-a[0], a[0], u) * hwm, lerp(a[1], a[2], v));
    if (t === 'cFront') return (u, v) => this.frontPoint(lerp(-a[0], a[0], u) * hwm, lerp(a[1], a[2], v));
    if (t === 'top') { const [x0, x1, dz0, dz1] = a; return (u, v) => this.topPoint(sd * lerp(x0, x1, u) * hwm, this.zOf(this.B.uWB) + lerp(dz0, dz1, v)); }
    throw new Error('lamp fn ' + t);
  }
  _seqFn(kind) {
    if (typeof kind === 'number') return () => kind;
    if (kind === 'a') return (a) => 0.02 + a * 0.98;
    if (kind === 'ia') return (a) => 0.02 + (1 - a) * 0.98;
    if (kind === 'c') return (a) => 0.02 + Math.abs(2 * a - 1) * 0.98;
    return null;
  }
  _headFn(sd) { const L = this.F?.lights; return L?.head ? this._lf(L.head[0].f, sd) : super._headFn(sd); }
  _tailFn(sd) { const L = this.F?.lights; return L?.tail ? this._lf(L.tail[0].f, sd) : super._tailFn(sd); }

  _lampSet(parent, lod) {
    const L = this.F.lights;
    if (!L) return super._lampSet(parent, lod);
    const k = lod ? 0.4 : 1, n = (v) => Math.max(1, Math.round(v * k));
    const dir = { head: FWD, tail: BACK };
    for (const grp of ['head', 'tail', 'center']) for (const e of L[grp] || []) {
      if (lod && e.lod0) continue;
      const d = e.dir ? V(...e.dir) : grp === 'center' ? (e.f[0] === 'cFront' ? FWD : BACK) : dir[grp];
      for (const sd of grp === 'center' ? [1] : [-1, 1]) {
        const fn = this._lf(e.f, sd);
        const dd = e.f[0] === 'side' || e.f[0] === 'wrap' ? V(sd * 0.7, 0, e.f[0] === 'wrap' ? -0.7 : 0) : d;
        this.idPatch(fn, n(e.nu || 10), n(e.nv || 2), e.cell, dd, e.off ?? 0.006, parent, e.zone ?? 5, this._seqFn(e.seq));
      }
    }
    if (!lod && this.F.lensCover !== false) for (const sd of [-1, 1]) this.patch(this._headFn(sd), 12, 4, this.S.lens, FWD, 0.03, parent);
  }

  _buildLights() {
    this._lampSet(this.body, 0);
    this.headPos = []; this.tailPos = [];
    const L = this.F.lights;
    for (const sd of [-1, 1]) {
      const fn = this._headFn(sd), tf = this._tailFn(sd);
      for (const t of L?.beamT || [0.38, 0.68]) this.headPos.push(fn(t, 0.45).add(V(0, 0, 0.02)));
      this.tailPos.push(tf(L?.tailT ?? 0.5, 0.6).add(V(0, 0, -0.02)));
    }
  }

  // ------------------------------------------------------------ details (front, rear, sides)
  _buildDetails() {
    const B = this.B, F = this.F, hwm = B.width / 2;
    const race = B.spoiler === 'wing' || B.spoiler === 'bigwing';
    // grille / intakes
    if (F.grille) P.buildGrille(this, F.grille);
    else {
      const gw = B.noseP > 5 ? 0.62 : 0.42;
      this.kitPatch((a, b) => this.frontPoint(lerp(-gw, gw, a) * hwm, lerp(0.1, B.noseP > 5 ? 0.62 : 0.4, b)), 16, 4, 'grille', FWD, 0.005);
    }
    // badge (or a plain emblem plate)
    if (F.badge !== false) {
      const bp = this.frontPoint(0, F.badgeNy ?? (B.noseP > 5 ? 0.75 : 0.62));
      if (F.badge === 'plate') {
        const pl = this.kitMesh(new THREE.BoxGeometry(0.16, 0.05, 0.01), 'chrome');
        pl.position.copy(bp).add(V(0, 0, 0.012)); pl.rotation.x = -0.2;
      } else {
        const badge = this.kitMesh(new THREE.CircleGeometry(0.045, 16), kitBadge(this.spec.badge), 'fit');
        badge.position.copy(bp).add(V(0, 0, 0.012)); badge.rotation.x = -0.35;
      }
    }
    // splitter lip
    if (F.splitter !== 'none') {
      const deep = F.splitter === 'deep';
      const sp = [];
      for (let i = 0; i <= 14; i++) sp.push(this.frontPoint(lerp(-0.72, 0.72, i / 14) * hwm * (deep ? 1.12 : 1), 0.02));
      const shape = new THREE.Shape();
      shape.moveTo(sp[0].x, sp[0].z + 0.06);
      for (const p of sp) shape.lineTo(p.x, p.z + (deep ? 0.13 : 0.06));
      for (let i = sp.length - 1; i >= 0; i--) shape.lineTo(sp[i].x, sp[i].z - 0.12);
      const g = new THREE.ExtrudeGeometry(shape, { depth: 0.022, bevelEnabled: false });
      g.rotateX(Math.PI / 2);
      normUV(g);
      const s = this.kitMesh(g, F.splitter === 'carbon' || deep || race ? 'carbon' : 'diffuser', 'fit');
      s.position.y = this.bottom(0.98) + 0.012;
    }
    if (F.splitterRods) P.splitterRods(this);
    // side skirts
    if (F.skirts) P.buildSkirts(this, F.skirts);
    else for (const sd of [-1, 1]) this.kitPatch((a, b) => this.sidePoint(lerp(this.zR + this.archR + 0.04, this.zF - this.archR - 0.04, a), lerp(0.0, 0.16, b), sd), 14, 2, race ? 'carbon' : 'diffuser', V(sd, -0.2, 0), 0.006);
    // rear diffuser + strakes
    const D = F.diffuser || {};
    const dc = D.cell || (race ? 'carbon' : 'diffuser');
    this.anyPatch((a, b) => this.rearPoint(lerp(-(D.x ?? 0.8), D.x ?? 0.8, a) * hwm, lerp(0.02, D.y1 ?? 0.32, b)), 14, 3, dc, BACK, 0.012);
    const nf = D.fins ?? 7;
    if (nf) {
      const fins = [];
      for (let k = 0; k < nf; k++) {
        const t = nf > 1 ? k / (nf - 1) - 0.5 : 0;
        const p = this.rearPoint(t * 0.66 * hwm * 1.5 * (D.spread || 1), 0.05);
        const f = new THREE.BoxGeometry(0.012, D.tall ? 0.22 : 0.13, D.tall ? 0.55 : 0.42);
        f.translate(p.x, this.bottom(0.02) + (D.tall ? 0.12 : 0.04), p.z + 0.17);
        fins.push(f.toNonIndexed()); f.dispose();
      }
      this.kitMesh(mergeGeometries(fins), D.finCell || (dc === 'gloss' ? 'gloss' : dc === 'carbon' || race ? 'carbon' : 'diffuser'), 'solid');
      fins.forEach((f) => f.dispose());
    }
    // rear plate (+ recess)
    let hsh = 0; for (const ch of this.spec.id) hsh = (hsh * 31 + ch.charCodeAt(0)) >>> 0;
    const pny = F.plateNy ?? 0.4;
    if (F.plateRecess) this.idPatch((a, b) => this.rearPoint(lerp(0.3, -0.3, a), lerp(pny - 0.03, pny + 0.17, b)), 4, 1, F.plateRecess === true ? 'recess' : F.plateRecess, BACK, 0.004);
    this.kitPatch((a, b) => this.rearPoint(lerp(0.26, -0.26, a), lerp(pny, pny + 0.14, b)), 4, 1, kitPlate(`${this.spec.badge}-${100 + (hsh % 899)}`), BACK, 0.007);
    // door handles
    const hk = F.handles || 'paint';
    this.handleMeshes = [];
    for (const d of this.features.doors) for (const sd of [-1, 1]) {
      const hp = this.sidePoint(d.handleZ, 0.86, sd);
      const par = this.doorPivots ? this.doorPivots[sd].inner : this.body;
      if (hk === 'flush' || hk === 'popout') {
        const g = new THREE.BoxGeometry(0.008, 0.022, 0.16);
        if (hk === 'popout') {
          const pv = P.pivot(this, hp, par);
          const h = this.kitMesh(g, F.handleCell || 'darkChrome', 'solid', pv.inner); h.position.copy(hp).add(V(sd * 0.001, 0, 0));
          mergeStatic(pv.inner);
          this.handleMeshes.push([pv.outer, sd]);
        } else { const h = this.kitMesh(g, F.handleCell || 'darkChrome', 'solid', par); h.position.copy(hp).add(V(sd * 0.002, 0, 0)); }
      } else {
        const g = new RoundedBoxGeometry(0.018, 0.026, 0.15, 1, 0.008);
        const h = hk === 'chrome' ? this.kitMesh(g, 'chrome', 'solid', par) : this.paintMesh(g, par);
        h.position.copy(hp).add(V(sd * 0.006, 0, 0));
      }
    }
    // side intakes
    if (B.sideIntake && F.sideIntake !== false) {
      const SI = F.sideIntakeCfg || {};
      for (const sd of [-1, 1]) this.anyPatch((a, b) => this.sidePoint(lerp(this.zR + this.archR + 0.1, this.zR + this.archR + (SI.len || 0.62) - b * 0.18, a), lerp(SI.ny0 ?? 0.3, SI.ny1 ?? 0.7, b), sd), 6, 4, SI.cell || 'vent', V(sd, 0, 0), 0.004);
    }
    // bonnet vents
    if (B.hoodVents && F.hoodVents !== false) {
      const z0 = this.zOf(B.uWB) + 0.28;
      for (const sd of [-1, 1]) this.anyPatch((a, b) => this.topPoint(sd * lerp(0.22, 0.46, a) * hwm, lerp(z0, z0 + 0.42, b)), 5, 5, F.hoodVentCell || 'vent', UP, 0.004);
    }
    // bonnet scoop (platform box with stripes) unless the car replaces it
    if (B.hoodScoop && F.scoop !== false) {
      const z = this.zOf(B.uWB) + 0.55, tp = this.topPoint(0, z);
      const scoop = this.paintMesh(new RoundedBoxGeometry(0.62, 0.12, 0.85, 2, 0.05));
      scoop.position.set(0, tp.y + 0.02, z); scoop.rotation.x = 0.06;
      const mouth = this.kitMesh(new THREE.PlaneGeometry(0.5, 0.07), 'grille', 'fit');
      mouth.position.set(0, tp.y + 0.05, z + 0.428);
      if (F.kitStripes !== false) for (const sx of [-1, 1]) this.kitPatch((a, b) => this.topPoint(sx * lerp(0.07, 0.2, a) * hwm, lerp(this.zOf(0.985), this.zOf(B.uWB) + 0.02, b)), 2, 20, 'white', UP, 0.003);
    }
    this._buildMirrors(this.body, false);
  }

  // ------------------------------------------------------------ exhaust
  // tips: [{ x (× half width), y (abs) | ny, r, oval, tilt (down), len, kind, up, dz }]
  _buildExhausts() {
    const E = this.F.exhaust;
    if (!E) return super._buildExhausts();
    const B = this.B, hwm = B.width / 2;
    this.exhaustPoints = []; this.exhaustKinds = []; this.exhaustDirs = []; this.exhaustSizes = [];
    const geos = [], grp = new THREE.Group(), hazeAt = [];
    for (const t of E.tips) {
      const r = t.r || 0.05, len = t.len || 0.16, ov = t.oval || 1;
      let pos, dir;
      if (t.up) { // top exit through the engine cover
        const z = this.zOf(t.u ?? 0.2); const tp = this.topPoint(t.x * hwm, z);
        pos = V(t.x * hwm, tp.y + (t.dy ?? 0.02), z); dir = V(0, 1, -0.25).normalize();
      } else {
        const x = t.x * hwm, p = this.rearPoint(x, t.ny ?? 0.2);
        dir = V(0, -Math.sin(t.tilt || 0), -Math.cos(t.tilt || 0));
        // pos = the outlet, t.out metres behind the bumper skin
        pos = V(x, t.y ?? this.bottom(0.02) + (t.dy ?? 0.09), p.z - (t.out ?? 0.06));
      }
      const q = new THREE.Quaternion().setFromUnitVectors(V(0, 1, 0), dir.clone().negate());
      const M = new THREE.Matrix4().compose(pos, q, V(ov, 1, 1));
      const mk = (g, c) => { const cg = g.toNonIndexed(); g.dispose(); cg.applyMatrix4(M); cg.deleteAttribute('uv'); cg.setAttribute('uv', new THREE.Float32BufferAttribute(new Float32Array(cg.attributes.position.count * 2), 2)); cg.setAttribute('color', new THREE.Float32BufferAttribute(new Float32Array(cg.attributes.position.count * 3).fill(c), 3)); geos.push(cg); };
      // tube along local −Y (= −dir), lip at the outlet
      const tube = new THREE.CylinderGeometry(r, r * 0.95, len, 16, 1, true); tube.translate(0, len / 2 - 0.02, 0);
      mk(tube, t.plain ? 0.55 : 1);
      if (t.lip) { const lip = new THREE.TorusGeometry(r, t.lip, 5, 16); lip.rotateX(Math.PI / 2); lip.translate(0, -0.02, 0); mk(lip, 1); }
      const inner = new THREE.CylinderGeometry(r * 0.88, r * 0.88, len * 0.6, 16, 1, true); inner.translate(0, len * 0.3 - 0.02, 0);
      { const ig = inner; const idx = ig.index.array; for (let i = 0; i < idx.length; i += 3) { const tt = idx[i + 1]; idx[i + 1] = idx[i + 2]; idx[i + 2] = tt; } }
      mk(inner, 0.12);
      const bore = new THREE.CircleGeometry(r * 0.88, 16); bore.rotateX(Math.PI / 2); bore.translate(0, len * 0.45, 0); mk(bore, 0.02);
      const out = pos.clone().addScaledVector(dir, 0.012);
      this.exhaustPoints.push(out);
      this.exhaustKinds.push(t.kind || 'main');
      this.exhaustDirs.push(dir.clone());
      this.exhaustSizes.push(t.size || clamp(r / 0.05, 0.6, 1.5));
      if ((t.kind || 'main') === 'main') hazeAt.push([pos, dir]);
    }
    for (const x of E.extraFlames || []) { // flame points without a tip mesh (e.g. blower scoop)
      this.exhaustPoints.push(V(...x.p)); this.exhaustKinds.push(x.kind); this.exhaustDirs.push(V(...(x.dir || [0, 0, -1])).normalize()); this.exhaustSizes.push(x.size || 0.6);
    }
    this.dynamicFlames = !!E.dynamic;
    this.tipMat = new THREE.MeshPhysicalMaterial({ vertexColors: true, color: 0xd8dadc, metalness: 1, roughness: E.rough ?? 0.14, iridescence: 0.0001, iridescenceIOR: 1.9, iridescenceThicknessRange: [220, 520], emissive: 0x000000 });
    this.mats.push(this.tipMat); PROBE_MATS.add(this.tipMat);
    const mesh = new THREE.Mesh(mergeGeometries(geos), this.tipMat);
    geos.forEach((g) => g.dispose());
    mesh.userData.noShadow = true;
    grp.add(mesh);
    this.body.add(grp);
    this.animated.push(grp);
    this.exhaust = grp;
    const hz = [];
    for (const [p, d] of hazeAt) {
      const q = new THREE.PlaneGeometry(0.3, 0.42);
      if (d.y > 0.5) { q.translate(0, 0.21, 0); q.translate(p.x, p.y + 0.02, p.z); } else { q.translate(0, 0.16, 0); q.translate(p.x, p.y, p.z - 0.2); }
      hz.push(q);
    }
    this.hazeMat = new THREE.MeshBasicMaterial({ map: hazeTexture(), transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
    this.mats.push(this.hazeMat);
    this.haze = new THREE.Mesh(mergeGeometries(hz), this.hazeMat);
    hz.forEach((g) => g.dispose());
    this.haze.visible = false; this.haze.userData.noShadow = true; this.haze.renderOrder = 3;
    grp.add(this.haze);
  }

  // ------------------------------------------------------------ aero
  _buildSpoiler(parent = this.body, low = false) {
    const S = this.F.spoiler;
    if (!S) return super._buildSpoiler(parent, low);
    if (low) { // LOD1: a static stand-in
      if (S.kind === 'wing' || S.kind === 'platformWing') return super._buildSpoiler(parent, low);
      if (S.kind === 'ducktail' || S.kind === 'activeDuck') { const B = this.B; const sv = B.spoiler; B.spoiler = 'ducktail'; super._buildSpoiler(parent, low); B.spoiler = sv; }
      if (S.kind === 'roof') super._buildSpoiler(parent, low);
      return;
    }
    if (S.kind === 'none' || S.kind === 'active') return; // active blade is built with the identity parts
    if (S.kind === 'wing') {
      const F = this.F;
      this.wing = P.buildWing(this, { ...S, rises: !!(F.activeWing?.rise || F.aeroModes), tilts: !!(F.activeWing || F.wingSlider || F.aeroModes || S.hinge) });
      return;
    }
    if (S.kind === 'ducktail' || S.kind === 'activeDuck') {
      const B = this.B, sv = B.spoiler; B.spoiler = 'ducktail';
      if (S.kind === 'activeDuck') {
        const z = this.zOf(0.06), pv = P.pivot(this, V(0, this.topPoint(0, z).y, z + 0.05));
        super._buildSpoiler(pv.inner, false); mergeStatic(pv.inner); this.duck = pv.outer;
      } else super._buildSpoiler(parent, low);
      B.spoiler = sv;
      if (S.gurney) P.lipSpoiler(this, { u: 0.03, dz: 0.19, dy: 0.075, h: 0.02, span: 0.8, cell: 'gloss' });
      return;
    }
    if (S.kind === 'lip') {
      const h = S.h || 0.03;
      P.lipSpoiler(this, { u: S.u ?? 0.05, dz: S.dz ?? 0.03, dy: S.dy ?? 0.012, h, span: S.span || 0.74, paint: S.paint !== false, cell: S.cell });
      if (S.gurney) P.lipSpoiler(this, { u: S.u ?? 0.05, dz: (S.dz ?? 0.03) + 0.012, dy: (S.dy ?? 0.012) + h * 0.55, h: 0.016, span: (S.span || 0.74) * 0.98, cell: 'gloss' });
      return;
    }
    if (S.kind === 'roof') {
      super._buildSpoiler(parent, low);
      if (S.winglets) for (const sd of [-1, 1]) {
        const B = this.B, u = B.uRR, w = this.hw(u) * B.roofWidth + 0.03;
        const g = new THREE.BoxGeometry(0.012, 0.07, 0.24); const m = this.kitMesh(g, S.wingletCell || 'gloss');
        m.position.set(sd * w, this.roofY(u) - 0.01, this.zOf(u) - 0.1); m.rotation.x = 0.18;
      }
      if (S.tall) { const B = this.B, u = B.uRR; const m = this.paintMesh(new RoundedBoxGeometry(this.hw(u) * B.roofWidth * 2, 0.02, 0.3, 1, 0.008)); m.position.set(0, this.roofY(u) + 0.07, this.zOf(u) - 0.2); m.rotation.x = 0.28; }
      return;
    }
    super._buildSpoiler(parent, low);
  }

  // ------------------------------------------------------------ interior
  _buildInterior(opts) {
    super._buildInterior(opts);
    const I = this.F.interior || {};
    const { zDash, belt, cabW, seatZ, seatY, dx } = this._cabinFrame();
    if (I.rear === 'bench') {
      const z = seatZ - 0.78;
      if (this.zOf(this.B.uRR) < z) {
        const b = this.kitMesh(new RoundedBoxGeometry(cabW * 0.86, 0.12, 0.42, 1, 0.04), 'seat', 'fit'); b.position.set(0, seatY + 0.02, z);
        const bk = this.kitMesh(new RoundedBoxGeometry(cabW * 0.86, 0.5, 0.12, 1, 0.04), 'seat', 'fit'); bk.position.set(0, seatY + 0.3, z - 0.24); bk.rotation.x = -0.25;
      }
    }
    if (I.boost) { // gauge pod on the driver's A-pillar
      const zp = this.zOf(this.B.uRF) + 0.05, xp = dx + cabW * 0.18;
      const pod = this.kitMesh(new THREE.CylinderGeometry(0.032, 0.03, 0.04, 12), 'blackPlastic'); pod.rotation.x = Math.PI / 2 + 0.6; pod.position.set(xp, belt + 0.2, zp);
      const face = this.idMesh(new THREE.CircleGeometry(0.028, 12), 'boost', 'fit', this.body, 9); face.rotation.y = Math.PI; face.rotation.x = -0.6; face.position.set(xp, belt + 0.2 - 0.012, zp - 0.022);
    }
    if (I.cage) P.buildCage(this);
    if (I.hans) { const t = this.kitMesh(new THREE.TorusGeometry(0.1, 0.035, 5, 12, Math.PI * 1.4), 'blackPlastic'); t.rotation.set(Math.PI / 2 - 0.25, 0, Math.PI * 0.8); t.position.set(dx, Math.min(this.B.roofHeight - 0.2, seatY + 0.86) - 0.2, seatZ - 0.04); }
    if (I.ambient) for (const sd of [-1, 1]) { const s = this.idMesh(new THREE.BoxGeometry(0.008, 0.008, 0.9), 'ambient', 'fit', this.body, 9); s.position.set(sd * (cabW / 2 - 0.05), belt - 0.03, (zDash + seatZ) / 2); }
    if (I.console) { const c = this.kitMesh(new RoundedBoxGeometry(0.2, 0.16, 0.9, 1, 0.03), I.console === true ? 'dash' : I.console, 'fit'); c.position.set(0, seatY + 0.08, seatZ + 0.05); }
    if (I.shifter) { const s = this.kitMesh(new THREE.CylinderGeometry(0.008, 0.008, 0.3, 6), 'chrome'); s.position.set(0, seatY + 0.2, seatZ + 0.25); s.rotation.x = -0.25; const k = this.kitMesh(new THREE.SphereGeometry(0.025, 8, 6), 'gloss'); k.position.set(0, seatY + 0.35, seatZ + 0.29); }
    if (I.stars) { // headliner under the roof (visible through the glass)
      const u0 = this.B.uRR + 0.02, u1 = this.B.uRF - 0.02, B = this.B;
      this.idPatch((a, b) => { const u = lerp(u0, u1, b), w = this.hw(u) * B.roofWidth * 0.95; return V(lerp(-w, w, a), this.roofY(u) - 0.03, this.zOf(u)); }, 4, 6, 'stars', V(0, -1, 0), 0, this.body, 9);
    }
    if (I.meter) { const s = this.idMesh(new THREE.PlaneGeometry(0.14, 0.035), 'meter', 'fit', this.body, 11); s.rotation.order = 'YXZ'; s.rotation.set(-0.6, Math.PI, 0); s.position.set(-dx * 0.2, belt + 0.06, zDash - 0.1); this._meterSeq(s.geometry); }
    if (I.wheelAccent) { const t = this.kitMesh(new THREE.BoxGeometry(0.014, 0.03, 0.04), I.wheelAccent, 'solid', this.steeringWheel); t.position.set(0, 0.17, 0); }
    if (I.wheelDisplay) { const d = this.idMesh(new THREE.PlaneGeometry(0.08, 0.05), 'display', 'fit', this.steeringWheel, 9); d.position.set(0, 0, -0.03); d.rotation.y = Math.PI; }
  }
  _meterSeq(g) { const P2 = g.attributes.position, s = g.attributes.aSeq; for (let i = 0; i < P2.count; i++) s.setX(i, 0.02 + (P2.getX(i) / 0.14 + 0.5) * 0.98); }

  // ------------------------------------------------------------ wheels
  _buildWheels() {
    super._buildWheels();
    const W = this.F.wheels || {};
    if (W.camber) for (const w of this.wheels) w.camber0 = w.front ? W.camber : W.camber * 1.2;
    if (W.whiteLetters) { this.tireMat.map = whiteLetterTyre(); this.tireMat.needsUpdate = true; }
    if (W.finish) { Object.assign(this.rimMat, W.finish); }
    if (W.ceramic) {
      this.discGlow.color.set(0x8a8c90);
      this._ceramic(this.discGlow);
      this.sparkHeat = 0.78;
    }
    if (this.B.spokes === 'meshLite') { // instanced cross-mesh face cards (one draw for four wheels)
      const Rr = this.B.wheelRadius * this.B.rimRatio;
      const g = new THREE.CircleGeometry(Rr * 0.95, 24); g.rotateY(Math.PI / 2);
      this.meshMat = new THREE.MeshStandardMaterial({ map: meshCardTexture(), color: this.rimMat.color, metalness: 0.9, roughness: 0.3, alphaTest: 0.5, side: THREE.DoubleSide });
      this.mats.push(this.meshMat);
      this.meshFace = new THREE.InstancedMesh(g, this.meshMat, 4);
      this.meshFace.userData.noShadow = true; this.meshFace.userData.noDent = true; this.meshFace.frustumCulled = false;
      this.root.add(this.meshFace);
    }
    if (W.lineLock) { // separate front disc material so only the fronts glow at the end of a line-lock
      // a clone keeps no node slots: give it its own heat ramp (and uniform)
      this.discGlowF = this.discGlow.clone(); this.discU = this.discU || U({ uHeat: 0 });
      const keep = this.discU;
      this._patchDisc(this.discGlowF);
      this.discUF = this.discU; this.discU = keep;
      if (W.ceramic) this._ceramic(this.discGlowF);
      this.mats.push(this.discGlowF);
      for (const w of this.wheels.slice(0, 2)) w.lods[0].children[2].material = this.discGlowF;
    }
    if (W.steelAlt) { // alternative steel wheel geometry for the catalog toggle
      const sv = this.B.spokes; this.B.spokes = 'steel';
      this.altRims = this.wheels.map((w) => this._wheelAssembly(w.tw).children[1].geometry);
      this.B.spokes = sv;
      this.baseRims = this.wheels.map((w) => w.lods[0].children[1].geometry);
    }
  }

  // ------------------------------------------------------------ identity parts
  _buildIdentity() {
    const F = this.F, B = this.B, hwm = B.width / 2;
    const pos = {};
    if (F.trim) P.buildTrim(this, F.trim);
    if (F.flares) P.buildFlares(this, F.flares);
    if (F.mudFlaps) P.buildMudFlaps(this, F.mudFlaps);
    if (F.intercooler) pos.ic = P.buildIntercooler(this, F.intercooler);
    if (F.fogs) pos.fogs = P.buildFogs(this, F.fogs);
    if (F.aux) pos.aux = P.buildAuxPod(this, F.aux);
    if (F.tow) P.buildTowStrap(this, F.tow);
    if (F.canards) P.buildCanards(this, F.canards);
    if (F.skid) P.skidPlate(this, F.skid);
    if (F.vortex) P.vortexGens(this, F.vortex);
    for (const v of F.vents || []) {
      if (v.t === 'top') for (const sd of v.mirror === false ? [1] : [-1, 1]) P.topVent(this, sd * v.x0, sd * v.x1, this.zOf(B.uWB) + v.dz0, this.zOf(B.uWB) + v.dz1, v.cell || 'vent');
      else if (v.t === 'side') for (const sd of [-1, 1]) P.sideVent(this, sd, (v.ref === 'R' ? this.zR : this.zF) + v.dz0, (v.ref === 'R' ? this.zR : this.zF) + v.dz1, v.ny0, v.ny1, v.cell || 'vent', v.lean || 0);
      else if (v.t === 'rear') {
        const fn = (a, b) => this.rearPoint(lerp(-v.x, v.x, a) * hwm, lerp(v.ny0, v.ny1, b));
        if (v.zone) this.idPatch(fn, 8, 2, v.cell, BACK, v.off ?? 0.005, this.body, v.zone); else this.anyPatch(fn, 8, 2, v.cell, BACK, v.off ?? 0.005);
      }
      else if (v.t === 'front') for (const sd of v.mirror ? [-1, 1] : [1]) this.anyPatch((a, b) => this.frontPoint((v.mirror ? sd * lerp(v.x0, v.x1, a) : lerp(-v.x, v.x, a)) * hwm, lerp(v.ny0, v.ny1, b)), 8, 2, v.cell, FWD, v.off ?? 0.005);
      else if (v.t === 'deck') this.anyPatch((a, b) => this.topPoint(lerp(-v.x, v.x, a) * hwm, this.zOf(lerp(v.u0, v.u1, b))), 8, 6, v.cell, UP, v.off ?? 0.005);
    }
    for (const L of F.louvres || []) for (const sd of L.mirror === false ? [1] : [-1, 1]) P.louvres(this, sd * L.x0, sd * L.x1, this.zOf(B.uWB) + L.dz0, this.zOf(B.uWB) + L.dz1, L.n || 4);
    if (F.pano) { // panoramic glass roof panel
      const u0 = B.uRR + 0.03, u1 = B.uRF - 0.02;
      this.patch((a, b) => { const u = lerp(u0, u1, b), w = this.hw(u) * B.roofWidth * 0.82; return V(lerp(-w, w, a), this.roofY(u) + 0.002, this.zOf(u)); }, 4, 8, this.S.glass, UP, 0.003);
    }
    if (F.spoiler?.kind === 'active') this.activeSpoiler = P.buildActiveSpoiler(this, F.spoiler);
    if (F.engine?.type === 'blower') {
      this.blower = P.buildBlower(this, F.engine);
      if (F.scoopFlame) { this.exhaustPoints.push(this.blower.scoopPos.clone().add(V(0, 0.02, 0.02))); this.exhaustKinds.push('scoop'); this.exhaustDirs.push(V(0, 1, 0.35).normalize()); this.exhaustSizes.push(0.7); }
    }
    if (F.engine?.type === 'v') this.vEngine = P.buildVEngine(this, { ...F.engine, z: this.zOf(F.engine.u), y: this.topPoint(0, this.zOf(F.engine.u)).y - (F.engine.depth ?? 0.22) });
    if (F.cover) { // glass or louvred engine cover over the hole
      const C = { ...this._engineRegion(), ...F.cover }, u0 = this.uOf(C.z0), u1 = this.uOf(C.z1);
      const fn = (a, b) => this.topPoint(lerp(-C.x - 0.03, C.x + 0.03, a), this.zOf(lerp(u0, u1, b))).add(V(0, 0.004, 0));
      if (C.kind === 'glass') this.patch(fn, 6, 6, this.S.glassFrit, UP, 0.006).userData.noShadow = true; // frit border = the glass's own dotted edge
      else { this.anyPatch(fn, 6, 6, C.cell || 'louvreDeck', UP, 0.006); }
    }
    if (F.coverLouvres) { // real louvre blades over the engine hole: the engine shows between them
      const r = this._engineRegion(), hwm = B.width / 2;
      P.louvres(this, -(r.x + 0.03) / hwm, (r.x + 0.03) / hwm, r.z0, r.z1, F.coverLouvres);
    }
    if (F.frontFlaps) { // flaps hidden in the splitter (open in Handling / airbrake)
      const p0 = this.frontPoint(0, 0.06);
      const pv = P.pivot(this, V(0, p0.y, p0.z - 0.02));
      for (const sd of [-1, 1]) { const f = this.kitMesh(new THREE.BoxGeometry(hwm * 0.42, 0.006, 0.12), 'carbon', 'solid', pv.inner); f.position.set(sd * hwm * 0.42, p0.y, p0.z - 0.06); }
      mergeStatic(pv.inner);
      this.frontFlaps = pv.outer;
    }
    for (const e of F.extras || []) this._extra(e);
    for (const g of Object.values(this.groups || {})) mergeStatic(g);
    if (F.puddle) this._buildPuddles();
    if (F.aux) this._auxPool(pos.aux);
    if (F.shutters) this._buildShutters(F.shutters);
    if (F.haze) this._buildHaze(F.haze, pos);
    if (F.roof) { // region uniforms (two-tone / vinyl / carbon roof)
      const u0 = F.roof.u0 ?? B.uRR - 0.02, u1 = F.roof.u1 ?? B.uRF + 0.02;
      this.pU.uRoofZ.value.set(this.zOf(u0), this.zOf(u1));
      this.pU.uRoofY.value = this.roofY((B.uRR + B.uRF) / 2) - 0.06;
      this.pU.uRoofAmt.value = F.roof.always ? 1 : 0;
      if (F.roof.trim) for (const sd of [-1, 1]) { // chrome edge trim round the vinyl
        const pts = [];
        for (let u = u0; u <= u1 + 1e-6; u += (u1 - u0) / 10) pts.push(V(sd * this.hw(u) * B.roofWidth * 0.98, this.roofY(u) - 0.035, this.zOf(u)));
        P.tube(this, pts, 0.005, 'chrome', this.body, 20);
      }
    }
    this.pU.uBeltY.value = this.surf(0.5, B.cabinWidth, this.nyTop(B.cabinWidth)).y;
    if (F.carbon) {
      const C = F.carbon;
      this.pU.uCarb.value.set(C.bonnet ? 1 : 0, C.roof ? 1 : 0, C.lower ? 1 : 0, 0);
      this.pU.uHoodZ.value = this.zOf(B.uWB) + 0.04;
      this.pU.uLowY.value = C.lower ? B.rideHeight + (B.hoodHeight - B.rideHeight) * C.lower : -9;
      if (C.roof && !F.roof) { this.pU.uRoofZ.value.set(this.zOf(B.uRR - 0.02), this.zOf(B.uRF + 0.02)); this.pU.uRoofY.value = this.roofY((B.uRR + B.uRF) / 2) - 0.06; }
    }
    if (F.stripes) this.pU.uStripe.value.set(F.stripes.gap, F.stripes.width, 1, 0);
    if (F.livery) this.pU.uLivMap.value = liveryTexture(this.spec.id, this, F.livery);
    if (F.wear) this.pU.uRustY.value = B.rideHeight + 0.2;
    this.smokeStyle = F.smoke || null;
    this.frontSmoke = F.drive === 'awd' || F.drive === 'fwd';
    this.ride = F.ride || null;
    this.icPos = pos.ic?.pos;
    // door pivots: merge each door's parts per material (skin, glass, card, mirror, handle)
    if (this.doorPivots) for (const sd of [-1, 1]) mergeStatic(this.doorPivots[sd].inner, this.handleMeshes.map(([o]) => o));
  }

  _extra(e) {
    let par = this.body;
    if (e.group) { // parts that move together (e.g. a rattling bumper)
      this.groups = this.groups || {};
      if (!this.groups[e.group]) { const g = new THREE.Group(); this.body.add(g); this.animated.push(g); this.groups[e.group] = g; this[e.group] = g; }
      par = this.groups[e.group];
    }
    let g;
    if (e.t === 'box') g = new THREE.BoxGeometry(...e.size);
    else if (e.t === 'rbox') g = new RoundedBoxGeometry(...e.size, 1, e.r ?? 0.02);
    else if (e.t === 'cyl') { g = new THREE.CylinderGeometry(e.size[0], e.size[1], e.size[2], e.seg || 12, 1, !!e.open); }
    else if (e.t === 'fin') { // extruded profile in the YZ plane (dorsal fin / snorkel)
      const s = new THREE.Shape(); (typeof e.pts === 'function' ? e.pts(this) : e.pts).forEach(([z, y], i) => (i ? s.lineTo(z, y) : s.moveTo(z, y)));
      g = new THREE.ExtrudeGeometry(s, { depth: e.th || 0.012, bevelEnabled: false }); g.translate(0, 0, -(e.th || 0.012) / 2); g.rotateY(-Math.PI / 2); normUV(g);
    }
    if (!g) return;
    const mirror = e.mirror ? [-1, 1] : [1];
    for (const sd of mirror) {
      const gg = sd > 0 ? g : g.clone();
      const m = e.paint ? this.paintMesh(gg, par) : this.atlas.rects[e.cell] ? this.idMesh(gg, e.cell, e.mode || 'fit', par, e.zone ?? 5) : this.kitMesh(gg, e.cell || 'trim', e.mode || 'solid', par);
      const p = typeof e.pos === 'function' ? e.pos(this, sd) : V(...e.pos);
      if (!(typeof e.pos === 'function')) p.x *= sd;
      m.position.copy(p);
      if (e.rot) m.rotation.set(e.rot[0], e.rot[1] * sd, e.rot[2] * sd);
    }
  }

  _buildPuddles() {
    const geos = [];
    for (const sd of [-1, 1]) { const g = new THREE.PlaneGeometry(0.9, 0.9); g.rotateX(-Math.PI / 2); g.translate(sd * (this.B.width / 2 + 0.45), 0.04, this.zOf(this.B.uWB) - 0.3); geos.push(g); }
    this.puddleMat = new THREE.MeshBasicMaterial({ map: puddleTexture(), color: 0xfff2dc, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -8 });
    this.mats.push(this.puddleMat);
    this.puddles = new THREE.Mesh(mergeGeometries(geos), this.puddleMat);
    geos.forEach((g) => g.dispose());
    this.puddles.visible = false; this.puddles.renderOrder = 2; this.puddles.userData.noShadow = true; this.puddles.userData.keep = true;
    this.root.add(this.puddles);
  }

  _auxPool(p) {
    const g = new THREE.PlaneGeometry(this.B.width * 3, 7); g.rotateX(-Math.PI / 2); g.translate(0, 0.045, this.L / 2 + 3.2);
    this.auxPoolMat = new THREE.MeshBasicMaterial({ map: this.pool ? null : null, color: 0xfff0cc, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -8 });
    this.auxPoolMat.map = puddleTexture();
    this.mats.push(this.auxPoolMat);
    this.auxPool = new THREE.Mesh(g, this.auxPoolMat);
    this.auxPool.visible = false; this.auxPool.renderOrder = 2; this.auxPool.userData.noShadow = true;
    this.root.add(this.auxPool);
    void p;
  }

  _buildShutters(S) {
    const B = this.B, hwm = B.width / 2, n = S.n || 6;
    const p0 = this.frontPoint(0, S.ny0), p1 = this.frontPoint(0, S.ny1);
    const g = new THREE.BoxGeometry(hwm * 2 * S.x, (p1.y - p0.y) / n * 0.95, 0.006);
    g.clearGroups();
    this.setRectUVKit(g, 'gloss');
    this.shutters = new THREE.InstancedMesh(g, this.S.kit, n);
    this.shutters.userData.noShadow = true;
    this.shutterRows = [];
    for (let i = 0; i < n; i++) this.shutterRows.push(V(0, lerp(p0.y, p1.y, (i + 0.5) / n), Math.min(p0.z, p1.z) + (S.dz ?? -0.035)));
    this.body.add(this.shutters);
    this.animated.push(this.shutters);
  }

  // heat shimmer cards at the listed spots (one merged additive mesh)
  _buildHaze(list, pos) {
    const geos = [];
    for (const h of list) {
      let p = h.at === 'ic' && pos.ic ? pos.ic.pos.clone() : h.at === 'blower' && this.blower ? V(0, this.blower.y0 + 0.35, this.blower.z) : V(...(h.p || [0, 1, 0]));
      if (h.top) { const t = this.topPoint(h.top[0] * this.B.width / 2, this.zOf(h.top[1])); p = t.add(V(0, 0.02, 0)); }
      for (const sd of h.mirror ? [-1, 1] : [1]) for (const ry of h.flat ? [h.rotY || 0] : [0, Math.PI / 2]) {
        // two crossed cards so the shimmer reads from the side and from behind
        const g = new THREE.PlaneGeometry(h.w || 0.4, h.h || 0.45);
        g.translate(0, (h.h || 0.45) / 2, 0);
        g.rotateY(ry);
        g.translate(p.x * (h.mirror ? sd : 1), p.y, p.z);
        geos.push(g);
      }
    }
    this.hazeMat2 = new THREE.MeshBasicMaterial({ map: hazeTexture(), transparent: true, opacity: 0, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide });
    this.mats.push(this.hazeMat2);
    this.haze2 = new THREE.Mesh(mergeGeometries(geos), this.hazeMat2);
    geos.forEach((g) => g.dispose());
    this.haze2.visible = false; this.haze2.renderOrder = 3; this.haze2.userData.noShadow = true; this.haze2.userData.keep = true;
    this.body.add(this.haze2);
  }

  // ------------------------------------------------------------ after the platform build
  _postBuild() {
    // LOD1 stand-ins for signature parts
    const F = this.F;
    if (this.lod1 && F.lod1) for (const e of F.lod1) {
      const g = e.t === 'rbox' ? new RoundedBoxGeometry(...e.size, 1, 0.02) : new THREE.BoxGeometry(...e.size);
      const m = this.atlas.rects[e.cell] ? this.idMesh(g, e.cell, 'fit', this.lod1) : this.kitMesh(g, e.cell || 'trim', 'solid', this.lod1);
      m.position.set(...(typeof e.pos === 'function' ? e.pos(this) : e.pos));
      if (e.paint) m.material = this.paint;
    }
  }

  _buildLods(opts) {
    // LOD1 tip stand-ins only for the real tips (not scoop / screamer flame points)
    const all = this.exhaustPoints;
    if (this.exhaustKinds) this.exhaustPoints = all.filter((p, i) => this.exhaustKinds[i] === 'main' && this.exhaustDirs[i].y < 0.5);
    super._buildLods(opts);
    this.exhaustPoints = all;
  }

  setLod(level) {
    super.setLod(level);
    const l0 = this.lodApplied === 0;
    if (this.meshFace) this.meshFace.visible = l0;
    if (this.haze2 && !l0) this.haze2.visible = false;
    if (this.puddles && !l0) this.puddles.visible = false;
  }

  // ============================================================ catalog controls
  idControls() {
    const F = this.F, out = [];
    const t = (id, label, def, desc) => out.push({ kind: 'toggle', id, label, def, desc });
    const a = (id, label, dur, desc) => out.push({ kind: 'action', id, label, dur, desc });
    if (F.wear) out.push({ kind: 'slider', id: 'wear2', label: F.wear.label || 'Wear', min: 0, max: 1, step: 0.05, def: 0, desc: F.wear.desc });
    if (F.roof && !F.roof.always) t('twoTone', F.roof.label || 'Black roof', false, F.roof.desc);
    if (F.livery) t('livery', 'Livery', false, F.liveryDesc || 'Canvas-generated decal set over the paint (body-space texture, same UVs as the shut-line map).');
    if (F.doorStyle) t('doors', `${F.doorStyle[0].toUpperCase()}${F.doorStyle.slice(1)} doors`, false, F.doorDesc || 'Spring-damped door motion: skin, glass and mirror move together on the hinge.');
    if (F.threeWheel) t('threeWheel', 'Three-wheel stance', false, 'Hard cornering lifts the inside rear wheel clear of the ground (also shown in the Cornering action).');
    if (F.wingSlider) out.push({ kind: 'slider', id: 'wingAngle', label: 'Wing angle', min: 0, max: 15, step: 1, def: 6, desc: 'Angle of attack of the GT wing; the blade flexes slightly at speed.' });
    if (F.spoiler?.kind === 'active' || F.spoiler?.kind === 'activeDuck' || F.activeWing) t('spoilerUp', F.spoiler?.kind === 'activeDuck' ? 'Raise ducktail' : 'Raise spoiler', false, 'Rises above ' + (F.activeKmh || 100) + ' km/h by itself; tilts as an airbrake in Hard braking.');
    if (F.handles === 'popout') a('unlock', 'Unlock', 3, 'Flush door handles pop out, the puddle lamps project the pattern on the ground at night.');
    if (F.noseLift) a('noseLift', 'Nose lift', 4, 'Front ride height rises ~40 mm for ramps, holds, then settles.');
    if (F.sport) t('sport', 'Sport exhaust', false, 'Active exhaust: flaps open, small flame pops on lift-off.');
    if (F.wheels?.steelAlt) out.push({ kind: 'choice', id: 'wheels', label: 'Wheels', def: 'alloy', options: [{ value: 'alloy', label: 'Five-spoke' }, { value: 'steel', label: 'Steel + trim rings' }] });
    if (F.aeroModes) out.push({ kind: 'choice', id: 'aero', label: 'Aero mode', def: 'road', options: [{ value: 'road', label: 'Road' }, { value: 'handling', label: 'Handling' }, { value: 'top', label: 'Top speed' }] });
    if (F.ev) t('ev', 'EV mode', false, 'Silent electric running: engine still, blue accents lit. Switching back to hybrid gives a start shudder and a puff from the top exits.');
    if (F.camberToggle) t('camber', 'Static camber', true, 'Negative camber on all four wheels (stance build).');
    if (F.oilSmoke) a('coldstart', 'Cold start', 7, 'The worn engine catches with a blue-grey oil-smoke puff from the tips.');
    if (F.welcome) a('welcome', 'Welcome sequence', 2.5, F.welcome.desc || 'Light signatures switch on one after another.');
    return out;
  }

  idSet(id, v) {
    if (!(id in this.ctl) && id !== 'wear2') return false;
    if (id === 'wear2') {
      const W = this.F.wear || {};
      this.pU.uFade.value = (W.fade ?? 1) * v;
      this.pU.uRust.value = (W.rust ?? 0) * v;
      if (W.grime) this.setGrime(v * W.grime);
      return true;
    }
    this.ctl[id] = v;
    if (id === 'twoTone') this.pU.uRoofAmt.value = v ? 1 : 0;
    if (id === 'livery') this.pU.uLiv.value = v ? 1 : 0;
    if (id === 'wheels' && this.altRims) this.wheels.forEach((w, i) => { w.lods[0].children[1].geometry = v === 'steel' ? this.altRims[i] : this.baseRims[i]; });
    if (id === 'camber') for (const w of this.wheels) w.camber0 = v ? (w.front ? this.F.wheels.camber : this.F.wheels.camber * 1.2) : (w.front ? 0.026 : 0.017);
    if (id === 'ev' && !v) { this.ids.startT = this.t; this._queue(0, 'evStart'); }
    return true;
  }

  idTrigger(id) {
    if (id === 'unlock') this.ids.unlock = this.t;
    else if (id === 'noseLift') this.ids.noseT = this.t;
    else if (id === 'welcome') this._welcome();
    else if (id === 'coldstart') { this._queue(0.9, 'oil', 1.6); this._queue(1.3, 'oil', 1.2); }
    else return false;
    return true;
  }

  _welcome() { this.ids.welcome = 0; this.ids.welcomeT = this.t; }

  extraViews() {
    const F = this.F, out = [];
    if (F.engine?.view) {
      const r = this._engineRegion(), front = F.engine.type === 'blower';
      out.push({ label: 'Engine', target: V(0, r.y + 0.12, (r.z0 + r.z1) / 2), yaw: front ? 0.55 : Math.PI - 0.55, pitch: 0.62, distAbs: 2.1 });
    }
    if (F.doorStyle) out.push({ label: 'Door open', target: V(0.3, 0.8, 0.2), yaw: Math.PI / 2 + 0.55, pitch: 0.2, distAbs: 3.6, idOpen: true });
    return out;
  }

  // ============================================================ runtime
  _queue(dt, type, scale = 1, extra) { this.fxq.push({ t: this.t + dt, type, scale, ...extra }); }

  // lift-off after a rev: pop train, anti-lag, blow-off, screamer
  _liftOff(rpmF) {
    const F = this.F;
    if (F.blowOff) for (let i = 0; i < (F.blowOff.flutter ? 5 : 1); i++) this._queue(0.02 + i * 0.07, 'puff', F.blowOff.flutter ? 0.6 : 1);
    const pops = F.pops;
    if (pops && (!F.sport || this.ctl.sport)) for (let i = 0; i < pops.n; i++) this._queue(0.12 + i * (pops.gap || 0.11) + Math.random() * 0.03, 'pop', Math.max(0.3, 1 - i * (pops.decay || 0.18)) * (pops.scale || 1));
    if (F.antiLag) for (let i = 0; i < 9; i++) this._queue(0.08 + i * 0.1 + Math.random() * 0.06, 'antilag', 0.6 + Math.random() * 0.6);
    if (this.exhaustKinds?.includes('screamer')) this._queue(0.05, 'pop', 0.8, { kinds: ['screamer'] });
    if (F.scoopFlame && rpmF > 0.9) this._queue(0.15, 'pop', 1.3, { kinds: ['main', 'scoop'] });
    if (F.oilSmoke) this._queue(0.3, 'oil', 0.8);
  }

  apply(st) {
    const F = this.F, ids = this.ids;
    const dt = clamp(st.dt ?? 0.016, 0, 0.1);
    // torque steer on a hard launch (front-drive)
    if (F.torqueSteer && (st.longAcc ?? 0) > 6 && (st.speed ?? 0) < 25) st = { ...st, steer: st.steer + Math.sin(this.t * 7.3) * 0.035 + 0.025 };
    // line-lock: fronts held still while the rears spin
    if (F.wheels?.lineLock && st.burnout) { ids.ll = ids.ll || [st.wheelRot[0], st.wheelRot[1]]; st = { ...st, wheelRot: [ids.ll[0], ids.ll[1], st.wheelRot[2], st.wheelRot[3]] }; } else ids.ll = null;
    super.apply(st);
    this._idApply(st, dt);
  }

  _idApply(st, dt) {
    const F = this.F, ids = this.ids, B = this.B;
    const lod = this.lodApplied < 0 ? 0 : this.lodApplied;
    const P2 = this.spec.physics || {};
    const v = st.speed ?? 0, kmh = v * 3.6, rpm = st.rpm ?? P2.idle ?? 800, thr = st.throttle ?? 0;
    const brk = Math.max(st.brakePedal ?? 0, st.brake ?? 0), lat = st.latAcc ?? 0, lon = st.longAcc ?? 0;
    const night = st.night ?? false, rf = rpm / (P2.redline || 7000);
    const ev = F.ev && this.ctl.ev;
    this._thrNow = thr; this._rpmNow = rpm; this._holding = !!st.launchHold; this._lastNight = night;
    // lift-off detection (works in the catalog and in races)
    if (ids.thrPrev > 0.75 && thr < 0.1 && rf > 0.55) this._liftOff(rf);
    ids.thrPrev = thr;
    // ---- lamp zones
    const Z = this.idU.uZ.array;
    const warm = F.warm ? [1, 0.84, 0.62] : [1, 0.97, 0.92];
    Z[0].set(...warm).multiplyScalar(this.headI);
    Z[1].set(1, 0.06, 0.03).multiplyScalar(this.tailI);
    Z[2].set(1, 0.05, 0.02).multiplyScalar(brk > 0.05 ? 8 : (st.lightsOn ? 1.4 : 0.3));
    Z[3].set(1, 1, 1).multiplyScalar(this.revMat.emissiveIntensity);
    Z[4].set(1, 0.42, 0.03);
    const running = rpm > 100 || ev;
    Z[6].set(1, 1, 1).multiplyScalar(running ? (F.drlI ?? 3) : 0);
    Z[7].set(1, 0.96, 0.85).multiplyScalar(st.lightsOn ? 3.5 : 0);
    const regen = F.regen && brk > 0.3 && v > 1;
    const acc = ev ? [0.15, 0.45, 1] : [0.9, 0.95, 1];
    Z[8].set(...acc).multiplyScalar((running ? 2.2 : 0.3) * (regen ? 1.6 + Math.sin(this.t * 18) * 1.2 : 1));
    // cabin glow (clusters, ambient strips, star headliner): fades in with the welcome sequence at night
    const wk = ids.welcome >= 0 ? clamp((this.t - ids.welcomeT) / (F.welcome?.dur || 1.4), 0, 1) : 1;
    Z[9].set(1, 0.95, 0.9).multiplyScalar(night ? 2.2 * wk : 1.0);
    Z[10].set(1, 0.25, 0.04).multiplyScalar((this.hazeHeat || 0) * 3.5 + (this.tipHeat || 0) * 1.5);
    Z[11].set(0.3, 0.7, 1).multiplyScalar(2.5);
    const ind = st.hazard ? 2 : st.indicator || 0;
    const blink = ind && this.blinkT % 0.76 < 0.4 ? 4.5 : 0;
    this.idU.uInd.value.set(ind === 2 || ind === -1 ? blink : 0, ind === 2 || ind === 1 ? blink : 0);
    const S4 = this.idU.uSeq.value;
    S4.z = F.seqInd ? clamp((this.blinkT % 0.76) / 0.3, 0, 1) * 1.02 : 2;
    // welcome / start-up sequences (headlights switching on, or the catalog action)
    if (F.welcome && st.lightsOn && !ids.lightsPrev) this._welcome();
    ids.lightsPrev = !!st.lightsOn;
    if (ids.welcome >= 0) {
      const w = (this.t - ids.welcomeT) / (F.welcome?.dur || 1.4);
      S4.x = clamp(w * 1.6, 0, 1.02);
      S4.y = clamp((w - 0.45) * 2.2, 0, 1.02);
      if (F.welcome?.blink && w > 0.62 && w < 0.72) Z[0].multiplyScalar(0.1);
      if (w > 1.2) { ids.welcome = -1; S4.x = S4.y = 2; }
    } else { S4.x = 2; S4.y = 2; }
    // energy meter: fills while regenerating, drains slowly
    ids.meter = clamp(ids.meter + (regen ? dt * 0.6 : -dt * 0.05), 0, 1);
    S4.w = ids.meter;
    // ---- underglow bounce onto the lower body and rims
    if (F.bounce) {
      const c = this.glow?.material.color;
      if (c) { this.pU.uBounce.value.copy(c).multiplyScalar(0.22); this.rimMat.emissive.copy(c).multiplyScalar(0.1); }
      else { this.pU.uBounce.value.setRGB(0, 0, 0); this.rimMat.emissive.setRGB(0, 0, 0); }
    }
    // ---- ride extras: idle character, air suspension, nose lift, wheel lifts
    const body = this.body;
    if (running && this.lod0 && !ev) {
      const I = F.idle || {};
      const idleF = clamp(1.6 - rpm / ((P2.idle || 800) * 1.6), 0.2, 1) * (v > 1 ? 0.3 : 1);
      if (I.rock) { const ph = this.t * (I.freq || 2.6) * Math.PI * 2; body.rotation.z += (Math.sin(ph) + 0.5 * Math.sin(ph * 0.5 + 0.7) * (I.lumpy ? 1 : 0)) * I.rock * idleF; }
      if (I.offbeat) { const ph = this.t * 25 * Math.PI * 2; body.position.y += (Math.sin(ph) * 0.6 + Math.sin(ph * 0.4 + 1) * 0.8) * 0.0009 * idleF; body.rotation.x += Math.sin(ph * 0.4) * 0.0012 * idleF; }
      if (this.exhaust && I.tip) this.exhaust.position.multiplyScalar(1 + I.tip * idleF);
    }
    if (ev && this.exhaust) this.exhaust.position.set(0, 0, 0);
    if (this.bumper) { const j = (running ? 0.0016 : 0) * (v > 1 ? 0.5 : 1); this.bumper.position.set(Math.sin(this.t * 61) * j * 0.6, Math.sin(this.t * 47 + 0.4) * j, 0); }
    // air suspension / adaptive lowering
    if (F.air) { const tgt = kmh > F.air.kmh ? 1 : kmh < F.air.kmh - 30 ? 0 : ids.air; ids.air += (tgt - ids.air) * clamp(dt * 1.2, 0, 1); body.position.y -= ids.air * F.air.drop; }
    if (F.aeroModes) {
      const lowT = this.ctl.aero === 'handling' ? 1 : this.ctl.aero === 'top' ? 0.5 : 0;
      ids.aero += (lowT - ids.aero) * clamp(dt * 2, 0, 1);
      body.position.y -= ids.aero * 0.03;
    }
    // nose lift (catalog action)
    if (F.noseLift) {
      const tt = ids.noseT != null ? this.t - ids.noseT : 99;
      const tgt = tt < 3.2 ? 1 : 0;
      ids.nose += (tgt - ids.nose) * clamp(dt * 3, 0, 1);
      const h = ids.nose * 0.04;
      body.position.y += h * 0.5; body.rotation.x -= h / B.wheelbase;
      for (const w of this.wheels.slice(0, 2)) w.group.position.y += 0;
    }
    // wheel-stand on an aggressive launch / three-wheeling in hard corners
    const lt = st.launchT ?? -1;
    if (F.wheelStand && lt >= 0 && lt < 1.4) {
      const k = Math.sin(clamp((lt - 0.12) / 1.0, 0, 1) * Math.PI);
      const h = 0.05 * k;
      for (const w of this.wheels.slice(0, 2)) w.group.position.y += h;
      body.rotation.x -= h / B.wheelbase; body.position.y += h * 0.55;
    }
    if (F.threeWheel && (Math.abs(lat) > 6.5 || this.ctl.threeWheel)) {
      const sgn = this.ctl.threeWheel && Math.abs(lat) < 6.5 ? 1 : Math.sign(lat);
      const lift = this.ctl.threeWheel && Math.abs(lat) < 6.5 ? 0.06 : clamp((Math.abs(lat) - 6.5) / 2.5, 0, 1) * 0.07;
      const wi = sgn > 0 ? 3 : 2; // inside rear (roll toward the outside)
      ids.lift = lerp(ids.lift || 0, lift, clamp(dt * 8, 0, 1));
      this.wheels[wi].group.position.y += ids.lift;
      if (this.ctl.threeWheel && Math.abs(lat) < 6.5) body.rotation.z += sgn * -0.03;
    } else ids.lift = 0;
    // ---- doors (spring-damped)
    if (this.doorPivots) {
      const tgt = this.ctl.doors ? 1 : 0;
      ids.doorV += ((tgt - ids.doors) * 38 - ids.doorV * 8.5) * dt;
      ids.doors += ids.doorV * dt;
      const th = ids.doors;
      for (const sd of [-1, 1]) {
        const o = this.doorPivots[sd].outer;
        if (this.doorKind === 'scissor') o.rotation.set(th * 1.25, 0, 0);
        else if (this.doorKind === 'butterfly') o.rotation.set(th * 0.95, 0, -sd * th * 0.55);
        else if (this.doorKind === 'dihedral') o.rotation.set(th * 0.9, sd * th * 0.35, -sd * th * 0.12);
        else if (this.doorKind === 'swan') o.rotation.set(th * 0.12, -sd * th * 1.1, 0);
      }
    }
    // ---- active aero
    const braking = brk > 0.4 && v > 5;
    const W = this.wing;
    if (W) {
      const AW = F.activeWing;
      let rise = 0, tilt = (this.ctl.wingAngle ?? 6) * Math.PI / 180 - 0.1, flap = 0;
      if (AW) rise = this.ctl.spoilerUp || kmh > (F.activeKmh || 100) || braking ? 1 : 0;
      if (F.aeroModes) { rise = this.ctl.aero === 'handling' ? 1 : this.ctl.aero === 'top' ? 0.3 : 0; tilt = this.ctl.aero === 'handling' ? 0.18 : this.ctl.aero === 'top' ? -0.06 : 0; }
      if (braking && (AW?.airbrake || F.aeroModes)) { rise = 1; tilt = 0.9; }
      if (F.flapAirbrake && braking) flap = 0.8;
      if (F.drs) flap = braking || Math.abs(lat) > 3 ? 0 : kmh > (F.drs.kmh || 150) ? -0.45 : 0;
      ids.wing += (rise - ids.wing) * clamp(dt * 3, 0, 1);
      ids.tilt = lerp(ids.tilt ?? tilt, tilt, clamp(dt * 4, 0, 1));
      ids.flap = lerp(ids.flap, flap, clamp(dt * 6, 0, 1));
      if (W.hinge) { // one rigid wing swinging up about the deck
        ids.ab = lerp(ids.ab || 0, braking ? 1 : 0, clamp(dt * 5, 0, 1));
        W.tilt.rotation.x = ids.wing * 0.12 + ids.ab * 0.42;
      } else {
      if (W.y0 === undefined) W.y0 = W.rise.position.y;
      W.rise.position.y = W.y0 + ids.wing * (AW?.rise ?? (F.aeroModes ? 0.16 : 0));
      const flex = F.wingSlider ? Math.min(1, kmh / 250) * 0.03 + Math.sin(this.t * 13) * 0.004 * Math.min(1, kmh / 120) : 0;
      if (W.tilt) W.tilt.rotation.x = ids.tilt + flex;
      if (W.flap) W.flap.rotation.x = ids.flap;
      }
    }
    if (this.activeSpoiler || this.duck) {
      const up = this.ctl.spoilerUp || kmh > (F.activeKmh || 100) || braking;
      ids.spo = lerp(ids.spo || 0, up ? 1 : 0, clamp(dt * 3, 0, 1));
      ids.spoT = lerp(ids.spoT || 0, braking ? 1 : 0, clamp(dt * 5, 0, 1));
      const o = this.activeSpoiler || this.duck;
      o.position.y = ids.spo * (this.duck ? 0.035 : 0.09) + (o === this.duck ? this.topPoint(0, this.zOf(0.06)).y : this.topPoint(0, this.zOf(F.spoiler.u ?? 0.07)).y - 0.01);
      o.rotation.x = -ids.spoT * (this.duck ? 0.2 : 0.7);
    }
    if (this.frontFlaps) {
      const open = braking || this.ctl.aero === 'handling' ? 1 : 0;
      ids.ff = lerp(ids.ff || 0, open, clamp(dt * 4, 0, 1));
      this.frontFlaps.rotation.x = -ids.ff * 0.5;
    }
    // ---- active grille shutters
    if (this.shutters) {
      const open = clamp((this.hazeHeat || 0) * 1.5 + clamp((rf - 0.5) * 2, 0, 1), 0, 1);
      ids.shut = lerp(ids.shut || 0, open, clamp(dt * 3, 0, 1));
      this.shutterRows.forEach((p, i) => { _q.setFromAxisAngle(_v.set(1, 0, 0), ids.shut * 1.3); _m.compose(p, _q, _v2.set(1, 1, 1)); this.shutters.setMatrixAt(i, _m); });
      this.shutters.instanceMatrix.needsUpdate = true;
    }
    // ---- handles / puddle lamps / unlock
    const unlocked = this.t - ids.unlock < 2.6;
    if (this.handleMeshes?.length) {
      const out = unlocked || (st.lightsOn && v < 1) ? 1 : 0;
      ids.handles = lerp(ids.handles, out, clamp(dt * 8, 0, 1));
      for (const [o, sd] of this.handleMeshes) { if (o.userData.x0 === undefined) o.userData.x0 = o.position.x; o.position.x = o.userData.x0 + sd * ids.handles * 0.018; }
    }
    if (this.puddles) {
      const on = night && (unlocked || ids.welcome >= 0) && lod === 0;
      this.puddles.visible = on;
      this.puddleMat.opacity = on ? 0.75 : 0;
    }
    if (this.auxPool) { const on = st.lightsOn && lod <= 1; this.auxPool.visible = on; this.auxPoolMat.opacity = on ? (night ? 0.5 : 0.25) : 0; }
    // ---- mud flaps
    if (this.flapU) { this.flapU.uT.value = this.t; this.flapU.uBend.value = clamp(kmh / 140, 0, 1); this.flapU.uWob.value = clamp(Math.abs(st.susp?.[2] || 0) * 40 + (kmh > 20 ? 0.25 : 0), 0, 1); }
    // ---- blower
    if (this.blower) {
      const Bl = this.blower;
      const spin = rpm / 60 * Math.PI * 2 * dt * 0.8;
      Bl.pulleys[0].rotation.z += spin;
      Bl.beltMat.map.offset.y -= rpm / 60 * dt * 0.5;
      const op = clamp(thr, 0, 1) * 1.35;
      for (let i = 0; i < 2; i++) { _q.setFromAxisAngle(_v.set(1, 0, 0), op); _m.compose(_v2.set(i ? 0.06 : -0.06, Bl.y0 + 0.315, Bl.z + 0.05), _q, _v.set(1, 1, 1)); Bl.butterflies.setMatrixAt(i, _m); }
      Bl.butterflies.instanceMatrix.needsUpdate = true;
      const twist = thr > 0.5 ? (rf - 0.2) * 0.05 : 0;
      ids.bt = lerp(ids.bt || 0, twist, clamp(dt * 6, 0, 1));
      Bl.root.rotation.z = ids.bt + (running ? Math.sin(this.t * 22) * 0.0025 : 0);
    }
    if (this.vEngine) { const tw = thr > 0.5 ? rf * 0.03 : 0; ids.vt = lerp(ids.vt || 0, tw, clamp(dt * 6, 0, 1)); this.vEngine.rotation.z = ids.vt + (running && !ev ? Math.sin(this.t * 25) * 0.003 : 0); }
    // ---- heat: tips glow faintly at night; haze spots after revs / hard driving
    ids.heatDrive = clamp(ids.heatDrive + (kmh > 120 || brk > 0.5 ? dt * 0.15 : -dt * 0.04), 0, 1);
    if (this.tipMat && F.tipGlow) this.tipMat.emissive.setRGB(1, 0.25, 0.05).multiplyScalar(night ? (this.tipHeat || 0) * 1.2 + 0.08 : 0);
    if (this.haze2) {
      const h = Math.max(this.hazeHeat || 0, ids.heatDrive * 0.8);
      this.haze2.visible = h > 0.02 && lod === 0;
      this.hazeMat2.opacity = h * 0.4;
      if (this.haze2.visible) this.hazeMat2.map.offset.y = -this.t * 0.9;
    }
    // ---- dynamic flames (top exits curl backward with speed)
    if (this.dynamicFlames) for (let i = 0; i < this.exhaustDirs.length; i++) if (this.exhaustKinds[i] === 'main') this.exhaustDirs[i].set(0, 1, -0.25 - clamp(v / 25, 0, 2.5)).normalize();
    // ---- mesh-rim face cards follow their wheels
    if (this.meshFace && this.meshFace.visible) {
      const w0 = this.B.tireWidthF;
      this.wheels.forEach((w, i) => {
        w.group.updateMatrix(); w.steer.updateMatrix(); w.spin.updateMatrix(); w.lods[0].updateMatrix();
        _m.multiplyMatrices(w.group.matrix, w.steer.matrix).multiply(w.spin.matrix).multiply(w.lods[0].matrix);
        _m.multiply(new THREE.Matrix4().makeTranslation((w.tw / 2) * 0.42 + 0.004, 0, 0));
        this.meshFace.setMatrixAt(i, _m);
      });
      void w0;
      this.meshFace.instanceMatrix.needsUpdate = true;
      this.meshMat.color.copy(this.rimMat.color);
    }
    // ---- line-lock front disc heat
    if (this.discUF) { ids.llHeat = clamp((ids.llHeat || 0) + (st.burnout ? dt * 0.25 : -dt * 0.1), 0, 1); this.discUF.uHeat.value = Math.max(this.heatVis || 0, ids.llHeat); }
    // ---- bottoming out (skid blocks spark over big bumps at speed)
    if (F.skidBlocks && kmh > 120 && st.susp && Math.max(...st.susp) > 0.03 && this.t - (ids.scrT || 0) > 0.12) { ids.scrT = this.t; this._queue(0, 'scrape'); }
    // ---- EV/hybrid transitions
    this.idleMute = ev;
  }

  // particles: called by Effects.update every frame
  emitFx(fx, dt, v) {
    const F = this.F, now = this.t;
    if (this.lodApplied > 1) { this.fxq.length = 0; return; }
    for (let i = this.fxq.length - 1; i >= 0; i--) {
      const q = this.fxq[i];
      if (q.t > now) continue;
      this.fxq.splice(i, 1);
      if (q.type === 'pop') { fx.backfire(v, { scale: q.scale, kinds: q.kinds }); }
      else if (q.type === 'antilag') {
        fx.backfire(v, { scale: q.scale });
        for (const p of this.exhaustPoints.slice(0, this.exhaustKinds.filter((k) => k === 'main').length)) {
          const w = this.body.localToWorld(_v.copy(p));
          for (let k = 0; k < 5; k++) fx.sparks.spawn(w, _v2.set((Math.random() - 0.5) * 2, Math.random() * 1.5, -2 - Math.random() * 3).applyQuaternion(this.root.quaternion), { life: 0.2 + Math.random() * 0.25, size: 0.05, gravity: 8, drag: 0.5, color: [1, 0.75, 0.4], alpha: 1 });
        }
      } else if (q.type === 'puff') {
        const p = F.blowOff?.pos ? V(...F.blowOff.pos) : this.icPos || this.frontPoint(0.5, 0.3);
        const w = this.body.localToWorld(_v.copy(p));
        for (let k = 0; k < 3; k++) fx.smoke.spawn(w, _v2.set((Math.random() - 0.5) * 0.8, 0.4 + Math.random() * 0.4, 0.6 + Math.random() * 0.6).applyQuaternion(this.root.quaternion), { life: 0.5, size: 0.35 * q.scale, grow: 1.2, color: [0.96, 0.96, 0.98], alpha: 0.3, drag: 3 });
      } else if (q.type === 'oil') {
        for (const p of this.exhaustPoints) {
          const w = this.body.localToWorld(_v.copy(p));
          for (let k = 0; k < 4; k++) fx.smoke.spawn(w, _v2.set((Math.random() - 0.5) * 0.5, 0.25 + Math.random() * 0.3, -0.8 - Math.random() * 0.8).applyQuaternion(this.root.quaternion), { life: 1.8, size: 0.5 * q.scale, grow: 1.6, color: [0.55, 0.6, 0.72], alpha: 0.32, drag: 1.6, gravity: -0.2 });
        }
      } else if (q.type === 'scrape') {
        for (const z of [this.zF - 0.6, this.zR + 0.7]) { const w = this.body.localToWorld(_v.set((Math.random() - 0.5) * 0.6, this.B.rideHeight - 0.02, z)); fx.scrape(w, v.speed); }
      } else if (q.type === 'evStart') {
        fx.backfire(v, { scale: 0.5 });
        for (const p of this.exhaustPoints) { const w = this.body.localToWorld(_v.copy(p)); for (let k = 0; k < 3; k++) fx.smoke.spawn(w, _v2.set((Math.random() - 0.5) * 0.4, 0.8 + Math.random() * 0.4, -0.3), { life: 0.9, size: 0.3, grow: 0.9, color: [0.9, 0.9, 0.92], alpha: 0.25, drag: 2 }); }
      }
    }
    // continuous: night idle condensation wisp from the tips
    const P2 = this.spec.physics || {};
    if (F.wisp && v.speed < 1 && (this._lastNight || this.F.wispAlways)) {
      this.wispAcc = (this.wispAcc || 0) + dt * 6;
      while (this.wispAcc > 1) {
        this.wispAcc -= 1;
        const p = this.exhaustPoints[0], w = this.body.localToWorld(_v.copy(p));
        fx.smoke.spawn(w, _v2.set((Math.random() - 0.5) * 0.15, 0.2 + Math.random() * 0.15, -0.35).applyQuaternion(this.root.quaternion), { life: 1.4, size: 0.2, grow: 0.7, color: [0.92, 0.94, 0.96], alpha: 0.16, drag: 1.2, gravity: -0.15 });
      }
    }
    // hard-throttle oil smoke (worn engine)
    if (F.oilSmoke && (this._thrNow || 0) > 0.8 && (this._rpmNow || 0) > (P2.redline || 6000) * 0.5 && Math.random() < dt * 8) this._queue(0, 'oil', 0.6);
    // two-step / launch-control rhythm while held at the launch rpm
    if (F.launchHold && this._holding && Math.random() < dt * 9) fx.backfire(v, { scale: 0.7 + Math.random() * 0.4 });
    // brake-heat sparks from ceramics
    void P2;
  }

  dispose() {
    super.dispose();
    if (this.blower) this.blower.beltMat.map.dispose();
  }
}

// map a geometry's UV bounding box onto 0..1
function normUV(g) {
  const uv = g.attributes.uv;
  let u0 = Infinity, v0 = Infinity, u1 = -Infinity, v1 = -Infinity;
  for (let i = 0; i < uv.count; i++) { u0 = Math.min(u0, uv.getX(i)); u1 = Math.max(u1, uv.getX(i)); v0 = Math.min(v0, uv.getY(i)); v1 = Math.max(v1, uv.getY(i)); }
  for (let i = 0; i < uv.count; i++) uv.setXY(i, (uv.getX(i) - u0) / Math.max(1e-6, u1 - u0), (uv.getY(i) - v0) / Math.max(1e-6, v1 - v0));
  return g;
}

// tyre maps with raised white lettering on the sidewall
let WL = null;
function whiteLetterTyre() {
  if (WL) return WL;
  const T = tyreMaps();
  const src = T.map.image;
  const c = document.createElement('canvas'); c.width = src.width; c.height = src.height;
  const x = c.getContext('2d'); x.drawImage(src, 0, 0);
  const H = c.height, W = c.width, rows = (v) => (1 - v) * H;
  for (const out of [true, false]) {
    const vv = out ? 0.75 : 0.25;
    for (let k = 0; k < 2; k++) {
      x.save(); x.translate(k * W / 2 + 140, rows(vv)); if (!out) x.scale(1, -1);
      x.textBaseline = 'middle'; x.fillStyle = '#ecebe6'; x.font = 'bold 44px Arial Black, Arial, sans-serif'; x.fillText('BURNING TIRES', 0, 0);
      x.restore();
    }
  }
  WL = new THREE.CanvasTexture(c); WL.colorSpace = THREE.SRGBColorSpace; WL.wrapS = WL.wrapT = THREE.RepeatWrapping; WL.anisotropy = 8;
  WL.userData = { cached: true };
  return WL;
}
