// Car definitions: body shape parameters + drivetrain/handling physics.
// 20 cars in five tiers (E slowest -> A fastest). All cars and names are
// original to this game.

import { IDENTITIES } from './identity/identities.js';

// ------------------------------------------------------------ body archetypes
const HATCH = {
  length: 3.98, width: 1.76, wheelbase: 2.46, axleShift: 0.02, track: 1.52,
  wheelRadius: 0.31, tireWidthF: 0.21, tireWidthR: 0.21, rimRatio: 0.66,
  rideHeight: 0.15, noseHeight: 0.66, hoodHeight: 0.9, deckHeight: 1.04, tailHeight: 1.02, roofHeight: 1.44,
  uWB: 0.7, uRF: 0.58, uRR: 0.16, uRB: 0.08, uB: 0.42,
  cabinWidth: 0.9, roofWidth: 0.76, noseP: 4, tailP: 10, fender: 0.035,
  spoiler: 'roof', exhaust: 1, spokes: 'five',
};
const SEDAN = {
  length: 4.7, width: 1.85, wheelbase: 2.78, axleShift: 0.02, track: 1.58,
  wheelRadius: 0.33, tireWidthF: 0.23, tireWidthR: 0.24, rimRatio: 0.68,
  rideHeight: 0.15, noseHeight: 0.66, hoodHeight: 0.9, deckHeight: 1.02, tailHeight: 1.0, roofHeight: 1.42,
  uWB: 0.62, uRF: 0.52, uRR: 0.3, uRB: 0.2, uB: 0.42,
  cabinWidth: 0.88, roofWidth: 0.72, noseP: 5, tailP: 7, fender: 0.03,
  spoiler: 'ducktail', exhaust: 2, spokes: 'five',
};
const COMPACT = {
  length: 4.25, width: 1.84, wheelbase: 2.58, axleShift: 0.0, track: 1.58,
  wheelRadius: 0.33, tireWidthF: 0.25, tireWidthR: 0.26, rimRatio: 0.72,
  rideHeight: 0.14, noseHeight: 0.62, hoodHeight: 0.88, deckHeight: 1.0, tailHeight: 0.98, roofHeight: 1.36,
  uWB: 0.66, uRF: 0.56, uRR: 0.2, uRB: 0.08, uB: 0.44,
  cabinWidth: 0.88, roofWidth: 0.72, noseP: 4, tailP: 9, fender: 0.05,
  spoiler: 'roof', exhaust: 1, spokes: 'mesh',
};
const MUSCLE = {
  length: 4.82, width: 1.96, wheelbase: 2.82, axleShift: 0.05, track: 1.66,
  wheelRadius: 0.36, tireWidthF: 0.28, tireWidthR: 0.33, rimRatio: 0.72,
  rideHeight: 0.15, noseHeight: 0.72, hoodHeight: 0.93, deckHeight: 0.98, tailHeight: 0.95, roofHeight: 1.33,
  uWB: 0.56, uRF: 0.47, uRR: 0.3, uRB: 0.2, uB: 0.4,
  cabinWidth: 0.87, roofWidth: 0.7, noseP: 7, tailP: 8, fender: 0.03,
  spoiler: 'ducktail', hoodScoop: true, exhaust: 4, spokes: 'five',
};
const GT = {
  length: 4.7, width: 1.95, wheelbase: 2.75, axleShift: 0.06, track: 1.66,
  wheelRadius: 0.35, tireWidthF: 0.27, tireWidthR: 0.31, rimRatio: 0.74,
  rideHeight: 0.12, noseHeight: 0.55, hoodHeight: 0.82, deckHeight: 0.98, tailHeight: 0.96, roofHeight: 1.24,
  uWB: 0.58, uRF: 0.45, uRR: 0.25, uRB: 0.14, uB: 0.38,
  cabinWidth: 0.84, roofWidth: 0.64, noseP: 3.6, tailP: 5.5, fender: 0.05,
  spoiler: 'ducktail', hoodVents: true, exhaust: 4, spokes: 'split5',
};
const SUPER = {
  length: 4.52, width: 1.98, wheelbase: 2.68, axleShift: -0.04, track: 1.7,
  wheelRadius: 0.35, tireWidthF: 0.27, tireWidthR: 0.32, rimRatio: 0.73,
  rideHeight: 0.13, noseHeight: 0.5, hoodHeight: 0.8, deckHeight: 0.98, tailHeight: 0.94, roofHeight: 1.17,
  uWB: 0.665, uRF: 0.535, uRR: 0.37, uRB: 0.13, uB: 0.47,
  cabinWidth: 0.86, roofWidth: 0.62, noseP: 3.2, tailP: 5, fender: 0.045,
  spoiler: 'wing', wingHeight: 0.24, hoodVents: true, sideIntake: true, exhaust: 2, spokes: 'split5',
};
const HYPER = {
  length: 4.68, width: 2.05, wheelbase: 2.74, axleShift: -0.06, track: 1.76,
  wheelRadius: 0.36, tireWidthF: 0.28, tireWidthR: 0.35, rimRatio: 0.75,
  rideHeight: 0.11, noseHeight: 0.44, hoodHeight: 0.72, deckHeight: 0.93, tailHeight: 0.97, roofHeight: 1.12,
  uWB: 0.67, uRF: 0.55, uRR: 0.4, uRB: 0.12, uB: 0.5,
  cabinWidth: 0.8, roofWidth: 0.56, noseP: 2.8, tailP: 4.5, fender: 0.06,
  spoiler: 'bigwing', wingHeight: 0.34, hoodVents: true, sideIntake: true, exhaust: 2, spokes: 'turbine',
};

const G = (gears, final) => ({ gears, final });
// per-car identity (look, parts, animations) lives in identity/identities.js
const car = (id, name, tier, price, cls, badge, color, body, physics) => ({
  id, name, tier, price, class: cls, badge, defaultColor: color, body, physics, features: IDENTITIES[id],
});

export const TIERS = ['E', 'D', 'C', 'B', 'A'];
export const TIER_COLORS = { E: '#9aa3ad', D: '#3fbf6a', C: '#2f8cff', B: '#b45cff', A: '#ff8a1f' };

export const CARS = [
  // ---------------------------------------------------------------- Tier E
  car('pico', 'Pico GTi', 'E', 12500, 'Hatchback · 1.6 I4', 'P', '#e8e8ea', { ...HATCH }, {
    mass: 1050, cgHeight: 0.5, weightFront: 0.6, torque: 175, peakRpm: 5800, redline: 7200, idle: 850,
    ...G([3.6, 2.1, 1.45, 1.1, 0.89, 0.76], 4.06),
    grip: 1.0, downforce: 0.3, drag: 0.38, brake: 10500, steerMax: 0.62, nitroForce: 2800, cylinders: 4, soundCharacter: 1.5,
  }),
  car('breeze', 'Breeze SE', 'E', 11000, 'Sedan · 3.0 V6', 'B', '#3d5a80', { ...SEDAN, spoiler: null, exhaust: 1 }, {
    mass: 1380, cgHeight: 0.52, weightFront: 0.58, torque: 260, peakRpm: 5200, redline: 6600, idle: 750,
    ...G([3.3, 1.95, 1.35, 1.0, 0.8], 3.7),
    grip: 0.98, downforce: 0.3, drag: 0.42, brake: 11500, steerMax: 0.6, nitroForce: 3400, cylinders: 6, soundCharacter: 1.1,
  }),
  car('mako', 'Mako Turbo', 'E', 14000, 'Coupe · 1.8 Turbo I4', 'M', '#2fbf4a', { ...COMPACT, length: 4.1, wheelbase: 2.5, wheelRadius: 0.32, spokes: 'five', spoiler: 'ducktail' }, {
    mass: 1150, cgHeight: 0.49, weightFront: 0.57, torque: 230, peakRpm: 5400, redline: 7000, idle: 900,
    ...G([3.5, 2.3, 1.7, 1.32, 1.07, 0.88], 4.2),
    grip: 1.02, downforce: 0.35, drag: 0.39, brake: 11000, steerMax: 0.62, nitroForce: 3000, cylinders: 4, soundCharacter: 1.6,
  }),
  car('ranger', 'Ranger V6', 'E', 9000, 'Coupe · 3.8 V6', 'R', '#8c5a2b', { ...MUSCLE, length: 4.6, wheelbase: 2.7, wheelRadius: 0.34, hoodScoop: false, exhaust: 2, spoiler: null }, {
    mass: 1450, cgHeight: 0.52, weightFront: 0.55, torque: 300, peakRpm: 4800, redline: 6200, idle: 750,
    ...G([3.0, 1.9, 1.3, 1.0, 0.78], 3.55),
    grip: 0.97, downforce: 0.3, drag: 0.45, brake: 11800, steerMax: 0.6, nitroForce: 3800, cylinders: 6, soundCharacter: 0.95,
  }),
  // ---------------------------------------------------------------- Tier D
  car('vector', 'Vector RS', 'D', 30000, 'Hot hatch · 2.0 Turbo I4', 'V', '#ff6a00', { ...HATCH, wheelRadius: 0.32, tireWidthF: 0.23, tireWidthR: 0.23, rideHeight: 0.13, fender: 0.05, exhaust: 2, spokes: 'mesh' }, {
    mass: 1200, cgHeight: 0.48, weightFront: 0.6, torque: 330, peakRpm: 5500, redline: 7000, idle: 900,
    ...G([3.4, 2.2, 1.6, 1.25, 1.0, 0.82], 4.0),
    grip: 1.08, downforce: 0.45, drag: 0.38, brake: 12500, steerMax: 0.62, nitroForce: 3600, cylinders: 4, soundCharacter: 1.55,
  }),
  car('cobalt', 'Cobalt GT', 'D', 34000, 'Coupe · 2.5 Turbo I5', 'C', '#1d4ed8', { ...COMPACT, spoiler: 'wing', wingHeight: 0.16, spokes: 'split5' }, {
    mass: 1280, cgHeight: 0.47, weightFront: 0.56, torque: 340, peakRpm: 6000, redline: 7800, idle: 900,
    ...G([3.5, 2.3, 1.7, 1.32, 1.07, 0.88], 4.0),
    grip: 1.1, downforce: 0.6, drag: 0.4, brake: 13000, steerMax: 0.61, nitroForce: 3700, cylinders: 4, soundCharacter: 1.35,
  }),
  car('saber', 'Saber 350', 'D', 26000, 'Sports sedan · 3.5 V6', 'S', '#16171a', { ...SEDAN, rideHeight: 0.13, wheelRadius: 0.34, tireWidthF: 0.25, tireWidthR: 0.27, exhaust: 4, spokes: 'split5', hoodVents: true }, {
    mass: 1520, cgHeight: 0.5, weightFront: 0.55, torque: 420, peakRpm: 5200, redline: 6800, idle: 800,
    ...G([3.4, 2.1, 1.5, 1.15, 0.92, 0.76], 3.6),
    grip: 1.05, downforce: 0.5, drag: 0.42, brake: 13500, steerMax: 0.6, nitroForce: 4200, cylinders: 6, soundCharacter: 1.05,
  }),
  car('bandit', 'Bandit V8', 'D', 22000, 'Muscle · 5.0 V8', 'B', '#7c1010', { ...MUSCLE, spoiler: null, exhaust: 2, wheelRadius: 0.35 }, {
    mass: 1600, cgHeight: 0.53, weightFront: 0.55, torque: 520, peakRpm: 4400, redline: 6000, idle: 750,
    ...G([2.9, 1.95, 1.35, 1.0, 0.8], 3.45),
    grip: 0.99, downforce: 0.4, drag: 0.46, brake: 13000, steerMax: 0.6, nitroForce: 5000, cylinders: 8, soundCharacter: 0.8,
  }),
  // ---------------------------------------------------------------- Tier C
  car('hornet', 'Hornet S', 'C', 74000, 'Sport compact · Turbo I4', 'H', '#f5c400', { ...COMPACT }, {
    mass: 1180, cgHeight: 0.48, weightFront: 0.56, torque: 470, peakRpm: 5600, redline: 7600, idle: 900,
    ...G([3.5, 2.3, 1.7, 1.32, 1.07, 0.88], 4.1),
    grip: 1.16, downforce: 0.7, drag: 0.4, brake: 13000, steerMax: 0.62, nitroForce: 4300, cylinders: 4, soundCharacter: 1.45,
  }),
  car('tempest', 'Tempest GT', 'C', 58000, 'Grand tourer · 4.0 V8', 'T', '#00b7c7', { ...GT, spoiler: null, exhaust: 2, spokes: 'five' }, {
    mass: 1500, cgHeight: 0.47, weightFront: 0.52, torque: 520, peakRpm: 5800, redline: 7400, idle: 850,
    ...G([3.2, 2.15, 1.6, 1.28, 1.04, 0.85, 0.72], 3.5),
    grip: 1.12, downforce: 0.9, drag: 0.43, brake: 14500, steerMax: 0.58, nitroForce: 4600, cylinders: 8, soundCharacter: 1.0,
  }),
  car('ronin', 'Ronin R', 'C', 66000, 'Coupe · 3.0 Twin-turbo I6', 'R', '#e8e8ea', { ...COMPACT, length: 4.4, wheelbase: 2.62, roofHeight: 1.3, rideHeight: 0.12, spoiler: 'wing', wingHeight: 0.22, hoodVents: true, exhaust: 2, spokes: 'turbine', wheelRadius: 0.34, tireWidthR: 0.29 }, {
    mass: 1400, cgHeight: 0.46, weightFront: 0.53, torque: 480, peakRpm: 6000, redline: 7600, idle: 900,
    ...G([3.4, 2.25, 1.68, 1.31, 1.06, 0.86], 3.9),
    grip: 1.14, downforce: 1.0, drag: 0.41, brake: 14500, steerMax: 0.6, nitroForce: 4500, cylinders: 6, soundCharacter: 1.25,
  }),
  car('stallion', 'Stallion 5.0', 'C', 48000, 'Muscle · 5.0 V8', 'S', '#ff6a00', { ...MUSCLE, spoiler: 'wing', wingHeight: 0.14 }, {
    mass: 1650, cgHeight: 0.51, weightFront: 0.54, torque: 640, peakRpm: 5000, redline: 6800, idle: 800,
    ...G([2.97, 2.07, 1.43, 1.12, 0.89, 0.71], 3.6),
    grip: 1.03, downforce: 0.6, drag: 0.46, brake: 14200, steerMax: 0.6, nitroForce: 5600, cylinders: 8, soundCharacter: 0.85,
  }),
  // ---------------------------------------------------------------- Tier B
  car('nomad', 'Nomad RS', 'B', 112000, 'Muscle · Front-engine V8', 'N', '#1d4ed8', { ...MUSCLE }, {
    mass: 1720, cgHeight: 0.5, weightFront: 0.53, torque: 920, peakRpm: 4700, redline: 6900, idle: 800,
    ...G([2.97, 2.07, 1.43, 1.12, 0.89, 0.71], 3.73),
    grip: 1.06, downforce: 0.8, drag: 0.47, brake: 14800, steerMax: 0.6, nitroForce: 6400, cylinders: 8, soundCharacter: 0.82,
  }),
  car('valkyr', 'Valkyr GTS', 'B', 128000, 'Grand tourer · 4.4 Twin-turbo V8', 'V', '#2fbf4a', { ...GT, rideHeight: 0.11, spoiler: 'wing', wingHeight: 0.18, sideIntake: true }, {
    mass: 1520, cgHeight: 0.45, weightFront: 0.5, torque: 700, peakRpm: 5800, redline: 7400, idle: 850,
    ...G([3.2, 2.15, 1.6, 1.28, 1.04, 0.85, 0.72], 3.5),
    grip: 1.17, downforce: 1.5, drag: 0.44, brake: 16000, steerMax: 0.57, nitroForce: 5200, cylinders: 8, soundCharacter: 0.95,
  }),
  car('kestrel', 'Kestrel GT', 'B', 150000, 'Supercar · Mid-engine V8', 'K', '#c81414', { ...SUPER }, {
    mass: 1450, cgHeight: 0.44, weightFront: 0.43, torque: 680, peakRpm: 6300, redline: 8300, idle: 950,
    ...G([3.15, 2.18, 1.66, 1.33, 1.1, 0.9, 0.76], 3.55),
    grip: 1.2, downforce: 1.9, drag: 0.43, brake: 16500, steerMax: 0.56, nitroForce: 5200, cylinders: 8, soundCharacter: 1.0,
  }),
  car('raptor', 'Raptor R', 'B', 178000, 'Supercar · 4.0 Twin-turbo V8', 'R', '#f5c400', { ...SUPER, noseHeight: 0.46, roofHeight: 1.14, spoiler: 'bigwing', wingHeight: 0.28, spokes: 'turbine', fender: 0.055 }, {
    mass: 1420, cgHeight: 0.43, weightFront: 0.42, torque: 690, peakRpm: 6500, redline: 8400, idle: 950,
    ...G([3.15, 2.18, 1.66, 1.33, 1.1, 0.9, 0.76], 3.6),
    grip: 1.22, downforce: 2.0, drag: 0.44, brake: 17000, steerMax: 0.56, nitroForce: 5300, cylinders: 8, soundCharacter: 1.08,
  }),
  // ---------------------------------------------------------------- Tier A
  car('phantom', 'Phantom V12', 'A', 290000, 'Grand tourer · 6.5 V12', 'P', '#16171a', { ...GT, length: 4.85, wheelbase: 2.85, wheelRadius: 0.36, exhaust: 4, spoiler: 'ducktail', spokes: 'turbine' }, {
    mass: 1650, cgHeight: 0.46, weightFront: 0.5, torque: 900, peakRpm: 6200, redline: 8000, idle: 900,
    ...G([3.2, 2.2, 1.65, 1.32, 1.08, 0.88, 0.74], 3.3),
    grip: 1.22, downforce: 1.8, drag: 0.44, brake: 17500, steerMax: 0.56, nitroForce: 5800, cylinders: 12, soundCharacter: 1.12,
  }),
  car('aurora', 'Aurora S', 'A', 360000, 'Supercar · 5.2 V10', 'A', '#7c3aed', { ...SUPER, width: 2.02, noseHeight: 0.46, roofHeight: 1.13, spoiler: 'wing', wingHeight: 0.3, spokes: 'mesh', exhaust: 4 }, {
    mass: 1400, cgHeight: 0.42, weightFront: 0.42, torque: 860, peakRpm: 7000, redline: 8800, idle: 1000,
    ...G([3.3, 2.3, 1.75, 1.4, 1.15, 0.94, 0.78], 3.4),
    grip: 1.28, downforce: 2.4, drag: 0.45, brake: 18000, steerMax: 0.55, nitroForce: 5400, cylinders: 10, soundCharacter: 1.25,
  }),
  car('spectre', 'Spectre X', 'A', 420000, 'Hypercar · Twin-turbo V12', 'S', '#e8e8ea', { ...HYPER }, {
    mass: 1360, cgHeight: 0.4, weightFront: 0.42, torque: 900, peakRpm: 6900, redline: 9200, idle: 1000,
    ...G([3.4, 2.36, 1.8, 1.43, 1.17, 0.96, 0.8], 3.38),
    grip: 1.3, downforce: 2.7, drag: 0.46, brake: 18500, steerMax: 0.55, nitroForce: 5400, cylinders: 12, soundCharacter: 1.18,
  }),
  car('zenith', 'Zenith RR', 'A', 520000, 'Hypercar · Hybrid V8', 'Z', '#ff3b30', { ...HYPER, width: 2.08, noseHeight: 0.42, roofHeight: 1.1, wingHeight: 0.38, fender: 0.07, spokes: 'split5' }, {
    mass: 1320, cgHeight: 0.39, weightFront: 0.42, torque: 1000, peakRpm: 7000, redline: 9500, idle: 1000,
    ...G([3.4, 2.36, 1.8, 1.43, 1.17, 0.96, 0.8], 3.3),
    grip: 1.33, downforce: 2.9, drag: 0.46, brake: 19000, steerMax: 0.55, nitroForce: 5600, cylinders: 8, soundCharacter: 1.3,
  }),
];

export const PAINTS = ['#c81414', '#ff6a00', '#f5c400', '#2fbf4a', '#1d4ed8', '#7c3aed', '#e8e8ea', '#16171a', '#8a9099', '#00b7c7', '#ff3fa4', '#7c1010'];
export const RIMS = { Silver: '#c9ccd1', Gunmetal: '#3b3f45', Black: '#121314', Gold: '#c7a046', Bronze: '#8c5a2b' };
export const CALIPERS = ['#d01818', '#f2c200', '#1d4ed8', '#e8e8e8', '#2fbf4a'];
export const UNDERGLOWS = [null, '#00e5ff', '#ff00d4', '#39ff14', '#ff3b30', '#ffffff'];

export const AI_NAMES = ['Viper', 'Ghost', 'Blaze', 'Nova', 'Razor', 'Kaida', 'Torque', 'Shade', 'Rook', 'Juno', 'Flint', 'Siren'];

export function getCar(id) { return CARS.find((c) => c.id === id) || CARS[0]; }
export function carsInTier(t) { return CARS.filter((c) => c.tier === t); }

// ------------------------------------------------------------ derived numbers
export function horsepower(P) { return Math.round((P.torque * P.peakRpm) / 9549 * 1.36); }

// Estimated top speed (km/h): power-limited and gearing-limited, whichever is lower.
export function topSpeed(P, R = 0.34) {
  const power = P.torque * 0.95 * (P.peakRpm * 2 * Math.PI / 60) * 0.86;
  let v = 10;
  for (let i = 0; i < 60; i++) {
    const need = (P.drag * v * v + 35 * v) * v;
    v += (power - need) / (P.mass * 40 + 1);
    v = Math.max(5, v);
  }
  const gearV = (P.redline * 2 * Math.PI / 60) / (P.gears[P.gears.length - 1] * P.final) * R;
  return Math.round(Math.min(v, gearV) * 3.6);
}

// Performance Index (100-999). Decides which tier a car (with its upgrades) races in.
export function performanceIndex(P, R = 0.34) {
  const kwPerTon = (P.torque * P.peakRpm / 9549) / (P.mass / 1000);
  const pi = 120 + kwPerTon * 1.35 + (P.grip - 1) * 300 + P.downforce * 12 + topSpeed(P, R) * 0.3 + (P.brake / P.mass) * 2;
  return Math.max(100, Math.min(999, Math.round(pi)));
}

export const TIER_LIMITS = { E: 370, D: 480, C: 590, B: 780, A: 999 };
export function tierOfPI(pi) {
  for (const t of TIERS) if (pi <= TIER_LIMITS[t]) return t;
  return 'A';
}

// 0..1 bars for the UI
export function carStats(P, R = 0.34) {
  const kwPerTon = (P.torque * P.peakRpm / 9549) / (P.mass / 1000);
  return {
    speed: Math.min(1, (topSpeed(P, R) - 120) / 260),
    accel: Math.min(1, kwPerTon / 520),
    handling: Math.min(1, (P.grip - 0.9) / 0.48 * 0.75 + P.downforce / 3 * 0.25),
    nitro: Math.min(1, P.nitroForce / P.mass / 4.6),
  };
}
