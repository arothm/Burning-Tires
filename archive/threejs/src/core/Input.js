// Keyboard, gamepad and touch (TouchControls) input with analog smoothing.
export class Input {
  constructor() {
    this.keys = new Set();
    this.pressed = new Set();
    this.gamepadIndex = null;
    this.touchSteer = null; // set by TouchControls
    this.prevPadButtons = [];
    window.addEventListener('keydown', (e) => {
      if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Space', 'Tab'].includes(e.code) && !e.target.closest?.('input, select, textarea')) e.preventDefault();
      if (!this.keys.has(e.code)) this.pressed.add(e.code);
      this.keys.add(e.code);
    });
    window.addEventListener('keyup', (e) => this.keys.delete(e.code));
    window.addEventListener('blur', () => this.keys.clear());
    window.addEventListener('gamepadconnected', (e) => (this.gamepadIndex = e.gamepad.index));
    window.addEventListener('gamepaddisconnected', () => (this.gamepadIndex = null));
    this.state = { throttle: 0, brake: 0, steer: 0, handbrake: false, nitro: false, lookBack: false };
  }

  down(...codes) { return codes.some((c) => this.keys.has(c)); }

  // Edge-triggered actions; call once per frame after update().
  wasPressed(action) {
    const map = {
      camera: ['KeyC'], reset: ['KeyR'], pause: ['Escape', 'KeyP'], mute: ['KeyM'],
      shiftUp: ['KeyE'], shiftDown: ['KeyQ'], enter: ['Enter', 'NumpadEnter'], map: ['Tab'],
    };
    const codes = map[action] || [];
    if (codes.some((c) => this.pressed.has(c))) return true;
    const padMap = { camera: 3, reset: 8, pause: 9, shiftUp: 5, shiftDown: 4 };
    if (padMap[action] !== undefined && this._padPressed(padMap[action])) return true;
    return false;
  }

  _padPressed(i) {
    const pad = this._pad();
    if (!pad || !pad.buttons[i]) return false;
    return pad.buttons[i].pressed && !this.prevPadButtons[i];
  }

  _pad() {
    if (this.gamepadIndex === null || !navigator.getGamepads) return null;
    return navigator.getGamepads()[this.gamepadIndex];
  }

  update(dt) {
    const s = this.state;
    let throttle = this.down('KeyW', 'ArrowUp') ? 1 : 0;
    let brake = this.down('KeyS', 'ArrowDown') ? 1 : 0;
    let steerTarget = (this.down('KeyA', 'ArrowLeft') ? 1 : 0) - (this.down('KeyD', 'ArrowRight') ? 1 : 0);
    let handbrake = this.down('Space');
    let nitro = this.down('ShiftLeft', 'ShiftRight', 'KeyN');
    let lookBack = this.down('KeyB');
    let analog = false;

    const pad = this._pad();
    if (pad) {
      const ax = pad.axes[0] || 0;
      if (Math.abs(ax) > 0.12) { steerTarget = -Math.sign(ax) * ((Math.abs(ax) - 0.12) / 0.88) ** 1.4; analog = true; }
      const rt = pad.buttons[7]?.value || 0, lt = pad.buttons[6]?.value || 0;
      if (rt > 0.05) throttle = Math.max(throttle, rt);
      if (lt > 0.05) brake = Math.max(brake, lt);
      if (pad.buttons[0]?.pressed) handbrake = true;
      if (pad.buttons[1]?.pressed || pad.buttons[2]?.pressed) nitro = true;
      if (pad.buttons[10]?.pressed) lookBack = true;
    }

    // touch steering pad (Android): analog, like a stick
    if (this.touchSteer != null) { steerTarget = this.touchSteer; analog = true; }

    // keyboard steering is ramped for smooth inputs; gamepad is direct
    if (analog) s.steer = steerTarget;
    else {
      const rate = steerTarget === 0 ? 6 : (Math.sign(steerTarget) !== Math.sign(s.steer) && s.steer !== 0 ? 9 : 3.6);
      const d = steerTarget - s.steer;
      s.steer += Math.sign(d) * Math.min(Math.abs(d), rate * dt);
    }
    s.throttle = throttle; s.brake = brake; s.handbrake = handbrake; s.nitro = nitro; s.lookBack = lookBack;
  }

  endFrame() {
    this.pressed.clear();
    const pad = this._pad();
    if (pad) this.prevPadButtons = pad.buttons.map((b) => b.pressed);
  }
}
