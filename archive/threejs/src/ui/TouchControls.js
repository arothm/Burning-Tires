// Touch controls (Android skeleton): an on-screen steering pad, pedals, nitro,
// handbrake and the edge-triggered actions, all fed into Input so the game
// code sees the same actions as from a keyboard or gamepad. It lives inside
// #hud, so it shows exactly when the driving HUD does.
//
// Left half: drag sideways anywhere to steer (analog, relative to where the
// finger landed). Right side: throttle, brake, handbrake, nitro. Top row:
// pause, camera, map, enter location, reset.

const BUTTONS = [
  // id, label, kind: 'hold' sets a held key, 'tap' fires the action once
  { id: 'throttle', label: 'GAS', kind: 'hold', code: 'KeyW', cls: 'tc-gas' },
  { id: 'brake', label: 'BRAKE', kind: 'hold', code: 'KeyS', cls: 'tc-brake' },
  { id: 'handbrake', label: 'E-BRAKE', kind: 'hold', code: 'Space', cls: 'tc-hb' },
  { id: 'nitro', label: 'NOS', kind: 'hold', code: 'ShiftLeft', cls: 'tc-nos' },
  { id: 'pause', label: 'II', kind: 'tap', code: 'Escape', cls: 'tc-top tc-pause' },
  { id: 'camera', label: 'CAM', kind: 'tap', code: 'KeyC', cls: 'tc-top tc-cam' },
  { id: 'map', label: 'MAP', kind: 'tap', code: 'Tab', cls: 'tc-top tc-map' },
  { id: 'reset', label: 'RESET', kind: 'tap', code: 'KeyR', cls: 'tc-top tc-reset' },
  { id: 'enter', label: 'ENTER', kind: 'tap', code: 'Enter', cls: 'tc-enter' },
];

// keep receiving a finger's events after it slides off the control (never fatal)
function capture(el, id) {
  try { el.setPointerCapture(id); } catch (e) { /* pointer already gone */ }
}

export class TouchControls {
  constructor(input) {
    this.input = input;
    this.steerId = null;
    this.steerX0 = 0;
    const root = document.createElement('div');
    root.id = 'touch';
    const pad = document.createElement('div');
    pad.className = 'tc-steer';
    pad.innerHTML = '<div class="tc-knob"></div><span>STEER</span>';
    root.appendChild(pad);
    this.pad = pad;
    this.knob = pad.firstChild;
    for (const b of BUTTONS) {
      const el = document.createElement('button');
      el.className = 'tc-btn ' + b.cls;
      el.textContent = b.label;
      el.addEventListener('pointerdown', (e) => {
        e.preventDefault();
        capture(el, e.pointerId);
        el.classList.add('on');
        if (b.kind === 'hold') input.keys.add(b.code);
        else input.pressed.add(b.code);
      });
      const up = () => { el.classList.remove('on'); if (b.kind === 'hold') input.keys.delete(b.code); };
      el.addEventListener('pointerup', up);
      el.addEventListener('pointercancel', up);
      el.addEventListener('lostpointercapture', up);
      root.appendChild(el);
    }
    // steering: horizontal drag on the left pad, ±110 stage px = full lock
    pad.addEventListener('pointerdown', (e) => {
      e.preventDefault();
      this.steerId = e.pointerId;
      this.steerX0 = e.clientX;
      capture(pad, e.pointerId);
      this._steer(0);
    });
    pad.addEventListener('pointermove', (e) => {
      if (e.pointerId !== this.steerId) return;
      const scale = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--stage-scale')) || 1;
      this._steer((e.clientX - this.steerX0) / scale / 110);
    });
    const end = (e) => { if (e.pointerId === this.steerId) { this.steerId = null; this._steer(null); } };
    pad.addEventListener('pointerup', end);
    pad.addEventListener('pointercancel', end);
    (document.getElementById('hud') || document.body).appendChild(root);
    this.root = root;
  }

  // v: -1 (left) .. 1 (right), null = released
  _steer(v) {
    if (v === null) {
      this.input.touchSteer = null;
      this.knob.style.transform = '';
      return;
    }
    v = Math.max(-1, Math.min(1, v));
    // Input's steer is positive to the left
    this.input.touchSteer = -Math.sign(v) * Math.abs(v) ** 1.3;
    this.knob.style.transform = `translateX(${v * 90}px)`;
  }
}
