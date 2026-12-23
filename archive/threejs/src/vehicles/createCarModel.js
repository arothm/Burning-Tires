// Picks the model class for a car: hero cars get their own detailed build;
// cars with an identity (spec.features.cells) get the data-driven IdentityCar.
import { CarModel } from './CarModel.js';
import { PicoModel } from './pico/PicoModel.js';
import { IdentityCar } from './identity/IdentityCar.js';

const HERO = { pico: PicoModel };

export function createCarModel(spec, opts = {}) {
  const C = HERO[spec.id] || (spec.features?.cells ? IdentityCar : CarModel);
  return new C(spec, opts);
}
