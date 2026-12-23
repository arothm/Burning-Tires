// Handling constants. The player always drives with the "sport" assists:
// some stability help and a little extra grip, but you do your own braking.
// AI cars use the raw physics model.
export const HANDLING = {
  sport: { grip: 1.07, stability: 2.6, slipDamp: 0.8, steerRate: 3.8, tcs: 0.9, wall: 0.7, counter: 0.65, offroad: 0.5 },
  raw: { grip: 1, stability: 0, slipDamp: 0, steerRate: 3.2, tcs: 1, wall: 1, counter: 0.35, offroad: 1 },
};
