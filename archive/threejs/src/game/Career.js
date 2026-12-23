// Career mode: money, owned cars (with upgrades, paint and damage), race events
// and the save file. It persists through core/storage.js (a file on PC, localStorage elsewhere).
import { CARS, getCar, performanceIndex, tierOfPI, TIERS, RIMS } from '../vehicles/specs.js';
import { storage } from '../core/storage.js';

const SAVE_KEY = 'burning-tires-career';
export const START_MONEY = 3000;

// ------------------------------------------------------------ tuning parts
// Each part has levels 0 (stock) to 3 (race). Prices scale with the car's value.
export const PART_LEVELS = ['Stock', 'Street', 'Sport', 'Race'];
const LEVEL_COST = [0, 0.06, 0.13, 0.25];
export const PARTS = {
  engine: { label: 'Engine', info: 'Cams, pistons and ECU: more torque', weight: 1.0, apply: (P, l) => { P.torque *= 1 + 0.07 * l; } },
  turbo: { label: 'Forced induction', info: 'Bigger turbo / supercharger: torque and revs', weight: 0.9, apply: (P, l) => { P.torque *= 1 + 0.05 * l; P.peakRpm *= 1 + 0.02 * l; P.redline *= 1 + 0.015 * l; } },
  transmission: { label: 'Transmission', info: 'Quicker shifts, shorter final drive', weight: 0.6, apply: (P, l) => { P.final *= 1 + 0.025 * l; P.shiftTime = 0.17 * (1 - 0.2 * l); } },
  tyres: { label: 'Tyres', info: 'Softer, wider compounds: more grip', weight: 0.5, apply: (P, l) => { P.grip += 0.035 * l; } },
  brakes: { label: 'Brakes', info: 'Bigger discs and calipers', weight: 0.45, apply: (P, l) => { P.brake *= 1 + 0.1 * l; } },
  suspension: { label: 'Suspension & aero', info: 'Lower, stiffer, more downforce', weight: 0.6, apply: (P, l) => { P.downforce += 0.18 * l; P.grip += 0.01 * l; P.cgHeight *= 1 - 0.04 * l; } },
  weight: { label: 'Weight reduction', info: 'Carbon panels, stripped interior', weight: 0.7, apply: (P, l) => { P.mass *= 1 - 0.035 * l; } },
  nitro: { label: 'Nitrous', info: 'More boost and a bigger bottle', weight: 0.5, apply: (P, l) => { P.nitroForce *= 1 + 0.12 * l; P.nitroTime = 3.6 * (1 + 0.2 * l); } },
};
export const PART_IDS = Object.keys(PARTS);

const TIER_MULT = { E: 1, D: 1.5, C: 2.2, B: 3.5, A: 5 };
export const COSMETIC_COST = { paint: 400, rim: 600, caliper: 250, underglow: 800 };

// ------------------------------------------------------------ events
export const DIFFICULTIES = {
  easy: { label: 'Easy', skill: 0.82, opponents: 3, laps: 2, reward: 1, color: '#3fbf6a' },
  medium: { label: 'Medium', skill: 0.93, opponents: 5, laps: 2, reward: 1.6, color: '#ffb000' },
  hard: { label: 'Hard', skill: 1.01, opponents: 7, laps: 3, reward: 2.4, color: '#ff3b30' },
};
const TIER_REWARD = { E: 2500, D: 5000, C: 9000, B: 16000, A: 30000 };
export const PAYOUT = [1, 0.55, 0.35]; // 1st, 2nd, 3rd; everyone else gets 10%

// Every event is a closed circuit on the city streets (planned by the open world);
// skyway events climb onto the elevated expressway and run its full length.
export const EVENTS = [
  { id: 'e1', name: 'Rookie Run', tier: 'E', diff: 'easy' },
  { id: 'e2', name: 'Dockside Dash', tier: 'E', diff: 'medium' },
  { id: 'e3', name: 'Old Town Brawl', tier: 'E', diff: 'hard' },
  { id: 'd1', name: 'Skyline Sprint', tier: 'D', diff: 'easy', skyway: true },
  { id: 'd2', name: 'Harbor Hustle', tier: 'D', diff: 'medium' },
  { id: 'd3', name: 'Runway Rumble', tier: 'D', diff: 'hard' },
  { id: 'c1', name: 'Neon Nights', tier: 'C', diff: 'easy' },
  { id: 'c2', name: 'Cobblestone Cup', tier: 'C', diff: 'medium' },
  { id: 'c3', name: 'Skyline Showdown', tier: 'C', diff: 'hard', skyway: true },
  { id: 'b1', name: 'Terminal Velocity', tier: 'B', diff: 'easy' },
  { id: 'b2', name: 'Container Chaos', tier: 'B', diff: 'medium' },
  { id: 'b3', name: 'Harbor Masters', tier: 'B', diff: 'hard' },
  { id: 'a1', name: 'Old Town Royale', tier: 'A', diff: 'easy' },
  { id: 'a2', name: 'Skyline Legends', tier: 'A', diff: 'medium', skyway: true },
  { id: 'a3', name: 'The Grand Finale', tier: 'A', diff: 'hard', skyway: true },
].map((e) => ({ ...e, reward: Math.round(TIER_REWARD[e.tier] * DIFFICULTIES[e.diff].reward / 100) * 100 }));

export function getEvent(id) { return EVENTS.find((e) => e.id === id); }
export const tierIndex = (t) => TIERS.indexOf(t);

// ------------------------------------------------------------ dealers
export const DEALERS = [
  { id: 'budget', name: 'Budget Autos', tiers: ['E', 'D'] },
  { id: 'velocity', name: 'Velocity Motors', tiers: ['C', 'B'] },
  { id: 'apex', name: 'Apex Exotics', tiers: ['B', 'A'] },
];

let uidCounter = Date.now() % 100000;

export class Career {
  constructor(data) {
    this.data = data;
  }

  static exists() {
    return !!storage.get(SAVE_KEY);
  }

  static load() {
    try {
      const raw = storage.get(SAVE_KEY);
      if (!raw) return null;
      const d = JSON.parse(raw);
      if (!d || !Array.isArray(d.cars) || !d.cars.length) return null;
      return new Career(d);
    } catch (e) { return null; }
  }

  static create(starterId, color) {
    const c = new Career({
      version: 1, money: START_MONEY, cars: [], current: null,
      wins: {}, stats: { races: 0, wins: 0, earnings: 0, wrecks: 0 },
      world: null, hour: 9.5, created: Date.now(),
    });
    const owned = c._newCar(starterId, color);
    c.data.current = owned.uid;
    c.save();
    return c;
  }

  save() {
    storage.set(SAVE_KEY, JSON.stringify(this.data));
  }

  static erase() { storage.remove(SAVE_KEY); }

  get money() { return this.data.money; }
  addMoney(n) { this.data.money = Math.max(0, Math.round(this.data.money + n)); }

  _newCar(id, color) {
    const spec = getCar(id);
    const owned = {
      uid: 'c' + (uidCounter++), id, color: color || spec.defaultColor, rim: 'Silver', caliper: '#d01818', underglow: null,
      parts: Object.fromEntries(PART_IDS.map((p) => [p, 0])), spent: 0, health: 1, dents: [],
    };
    this.data.cars.push(owned);
    return owned;
  }

  get current() { return this.data.cars.find((c) => c.uid === this.data.current) || this.data.cars[0]; }
  setCurrent(uid) { if (this.data.cars.some((c) => c.uid === uid)) { this.data.current = uid; this.save(); } }
  owns(id) { return this.data.cars.some((c) => c.id === id); }

  // ---------------------------------------------------------------- derived car data
  // The car's spec with upgrades applied to its physics.
  static specFor(owned) {
    const base = getCar(owned.id);
    const P = { ...base.physics, gears: [...base.physics.gears] };
    for (const id of PART_IDS) { const l = owned.parts?.[id] || 0; if (l) PARTS[id].apply(P, l); }
    return { ...base, physics: P };
  }
  static pi(owned) { const s = Career.specFor(owned); return performanceIndex(s.physics, s.body.wheelRadius); }
  static tier(owned) { return tierOfPI(Career.pi(owned)); }
  static displayOpts(owned) {
    return { color: owned.color, rimColor: RIMS[owned.rim] || owned.rim, caliperColor: owned.caliper, underglow: owned.underglow, helmet: '#ff4d1a' };
  }

  // ---------------------------------------------------------------- dealer
  buyCar(id) {
    const spec = getCar(id);
    if (this.money < spec.price) return null;
    this.addMoney(-spec.price);
    const owned = this._newCar(id);
    this.data.current = owned.uid;
    this.save();
    return owned;
  }

  sellValue(owned) { return Math.round((getCar(owned.id).price * 0.6 + owned.spent * 0.4) * (0.6 + 0.4 * owned.health) / 100) * 100; }

  sellCar(uid) {
    if (this.data.cars.length <= 1) return false;
    const owned = this.data.cars.find((c) => c.uid === uid);
    if (!owned) return false;
    this.addMoney(this.sellValue(owned));
    this.data.cars = this.data.cars.filter((c) => c.uid !== uid);
    if (this.data.current === uid) this.data.current = this.data.cars[0].uid;
    this.save();
    return true;
  }

  // ---------------------------------------------------------------- tuning shop
  partCost(owned, part, level) {
    const price = getCar(owned.id).price;
    return Math.max(300, Math.round(price * PARTS[part].weight * LEVEL_COST[level] / 50) * 50);
  }

  // buying a level installs it (levels can be swapped back down for free once owned)
  buyPart(owned, part, level) {
    owned.bought ||= {};
    const key = part + level;
    if (!owned.bought[key] && level > 0) {
      const cost = this.partCost(owned, part, level);
      if (this.money < cost) return false;
      this.addMoney(-cost);
      owned.spent += cost;
      owned.bought[key] = true;
    }
    owned.parts[part] = level;
    this.save();
    return true;
  }

  partOwned(owned, part, level) { return level === 0 || !!owned.bought?.[part + level]; }

  cosmeticCost(owned, kind) { return Math.round(COSMETIC_COST[kind] * TIER_MULT[getCar(owned.id).tier] / 50) * 50; }

  buyCosmetic(owned, kind, value) {
    const cost = this.cosmeticCost(owned, kind);
    if (owned[kind === 'paint' ? 'color' : kind] === value) return true;
    if (this.money < cost) return false;
    this.addMoney(-cost);
    owned.spent += cost * 0.3;
    owned[kind === 'paint' ? 'color' : kind] = value;
    this.save();
    return true;
  }

  // full repair price of a car (what a wreck costs you)
  fullRepairCost(owned) { return Math.round((getCar(owned.id).price * 0.1 + 400) / 50) * 50; }
  repairCost(owned) { return Math.round(this.fullRepairCost(owned) * (1 - owned.health) / 10) * 10; }

  repair(owned) {
    const cost = this.repairCost(owned);
    if (cost <= 0) return true;
    if (this.money < cost) return false;
    this.addMoney(-cost);
    owned.health = 1; owned.dents = [];
    this.save();
    return true;
  }

  // wrecked: pay the full repair bill (as much as you have) and get the car back fixed
  wreckCar(owned) {
    const cost = this.fullRepairCost(owned);
    const paid = Math.min(this.money, cost);
    this.addMoney(-paid);
    owned.health = 1; owned.dents = [];
    this.data.stats.wrecks++;
    this.save();
    return { cost, paid };
  }

  // ---------------------------------------------------------------- races
  canEnter(event, owned = this.current) { return tierIndex(Career.tier(owned)) <= tierIndex(event.tier); }

  // position: 1-based finishing place, or 0 for DNF/wreck
  awardRace(event, position) {
    const st = this.data.stats;
    st.races++;
    let prize = 0;
    if (position > 0) {
      prize = Math.round(event.reward * (PAYOUT[position - 1] ?? 0.1) / 10) * 10;
      if (position === 1) {
        st.wins++;
        if (!this.data.wins[event.id]) prize += Math.round(event.reward * 0.5 / 10) * 10; // first-win bonus
        this.data.wins[event.id] = (this.data.wins[event.id] || 0) + 1;
      }
    }
    this.addMoney(prize);
    st.earnings += prize;
    this.save();
    return prize;
  }

  isFirstWin(event) { return !this.data.wins[event.id]; }

  // night races: caught by the police -> no prize and a fine (as much as you have)
  bustFine(event) {
    const st = this.data.stats;
    st.races++;
    st.busts = (st.busts || 0) + 1;
    const cost = Math.round((event.reward * 0.25 + 250) / 50) * 50;
    const paid = Math.min(this.money, cost);
    this.addMoney(-paid);
    this.save();
    return { cost, paid };
  }

  // night races: got away -> bonus on top of the prize
  escapeBonus(event, disabled = 0) {
    const st = this.data.stats;
    st.escapes = (st.escapes || 0) + 1;
    const bonus = Math.round((event.reward * 0.25 + disabled * 250) / 10) * 10;
    this.addMoney(bonus);
    st.earnings += bonus;
    this.save();
    return bonus;
  }
}

export function money(n) { return '$' + Math.round(n).toLocaleString('en-US'); }

export { CARS };
