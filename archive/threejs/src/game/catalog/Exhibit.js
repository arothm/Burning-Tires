// Base class for a catalog exhibit: one model plus its animation controls.
// Controls are plain objects so the UI can render them generically:
//   toggle  - looping animation on/off          action - one-shot animation with progress
//   slider  - numeric parameter                  choice - pick one option
//   swatch  - colour picker
export class Exhibit {
  constructor(ctx) {
    this.ctx = ctx;
    this.controls = [];
    this.running = new Map();
    this.caption = null;
    this.views = [];
    this.t = 0;
    this.lighting = 'studio';
    this.info = '';
    this.demoSteps = null;
  }

  // ---- control declarations
  _add(c) { this.controls.push(c); return c; }
  toggle(id, label, value, desc = '') { return this._add({ kind: 'toggle', id, label, value, desc }); }
  action(id, label, duration, desc = '') { return this._add({ kind: 'action', id, label, duration, desc }); }
  slider(id, label, min, max, step, value, unit = '') { return this._add({ kind: 'slider', id, label, min, max, step, value, unit }); }
  choice(id, label, options, value) { return this._add({ kind: 'choice', id, label, options, value }); }
  swatch(id, label, colors, value) { return this._add({ kind: 'swatch', id, label, colors, value }); }

  control(id) { return this.controls.find((c) => c.id === id); }
  get(id) { return this.control(id)?.value; }

  // user input (manual changes stop the auto-play demo)
  userSet(id, v) { if (id !== 'demo') this.stopDemo(); this.set(id, v); }
  userTrigger(id) { this.stopDemo(); this.trigger(id); }

  set(id, v) {
    const c = this.control(id);
    if (!c) return;
    c.value = v;
    if (c.kind === 'toggle' && v && c.desc) this.say(c.label, c.desc);
    if (id === 'demo') { if (v) this.startDemo(); else this.stopDemo(); }
    this.onSet(id, v);
  }

  trigger(id) {
    const c = this.control(id);
    if (!c) return;
    this.running.set(id, { t: 0, dur: c.duration, fired: new Set() });
    if (c.desc) this.say(c.label, c.desc);
    this.onTrigger(id);
  }

  // progress of a running action (0..1) or null
  progress(id) {
    const r = this.running.get(id);
    return r ? Math.min(1, r.t / r.dur) : null;
  }

  // fire a callback once when a running action passes time `at` (seconds)
  once(id, at, fn) {
    const r = this.running.get(id);
    if (r && r.t >= at && !r.fired.has(at)) { r.fired.add(at); fn(); }
  }

  say(title, text, dur = 4) { this.caption = { title, text, t: dur }; }

  onSet() {}
  onTrigger() {}

  // ---- auto-play demo: a list of { dur, start(), stop() } steps that loops
  startDemo() {
    if (!this.demoSteps) return;
    this.demo = { i: -1, t: 0 };
    this._nextDemoStep();
  }

  stopDemo() {
    if (!this.demo) return;
    const s = this.demoSteps[this.demo.i];
    s?.stop?.();
    this.demo = null;
    const c = this.control('demo');
    if (c) c.value = false;
  }

  _nextDemoStep() {
    const d = this.demo;
    this.demoSteps[d.i]?.stop?.();
    d.i = (d.i + 1) % this.demoSteps.length;
    d.t = 0;
    this.demoSteps[d.i].start?.();
  }

  tick(dt) {
    this.t += dt;
    for (const [id, r] of this.running) {
      r.t += dt;
      if (r.t >= r.dur) this.running.delete(id);
    }
    if (this.caption) { this.caption.t -= dt; if (this.caption.t <= 0) this.caption = null; }
    if (this.demo) {
      this.demo.t += dt;
      if (this.demo.t >= this.demoSteps[this.demo.i].dur) this._nextDemoStep();
    }
    this.update(dt);
  }

  update() {}
  dispose() {}
}
