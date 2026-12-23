// The stage: everything (3D canvas and UI) is laid out on a logical 1920×1080
// canvas and scaled to the window. On PC the stage stays 16:9 and any other
// window shape gets black bars; on phones the stage takes the full (wider)
// screen at a logical height of 1080. The 3D view renders at the chosen
// resolution × render scale, independent of the window size.
import { LOCK_16_9, IS_ANDROID } from './platform.js';

export const BASE_H = 1080;
const listeners = new Set();

export const viewport = {
  width: 1920, height: BASE_H, // logical stage size (CSS px of the layout)
  scale: 1, left: 0, top: 0, // stage → window transform
  renderW: 1920, renderH: 1080, // drawing-buffer size of the 3D canvas
  resolution: { w: 1920, h: 1080 }, renderScale: 1,
  get aspect() { return this.width / this.height; },
  onChange(fn) { listeners.add(fn); return () => listeners.delete(fn); },

  // window (client) coordinates → stage coordinates
  toStage(x, y) { return [(x - this.left) / this.scale, (y - this.top) / this.scale]; },
  rectToStage(r) {
    const [l, t] = this.toStage(r.left, r.top);
    return { left: l, top: t, right: l + r.width / this.scale, bottom: t + r.height / this.scale, width: r.width / this.scale, height: r.height / this.scale };
  },

  setRender(resolution, renderScale) {
    this.resolution = resolution;
    this.renderScale = renderScale;
    this.update();
  },

  update() {
    const ww = window.innerWidth, wh = window.innerHeight;
    if (LOCK_16_9) {
      const s = Math.min(ww / 1920, wh / BASE_H);
      this.scale = s; this.width = 1920; this.height = BASE_H;
      this.left = Math.round((ww - 1920 * s) / 2); this.top = Math.round((wh - BASE_H * s) / 2);
    } else {
      const s = wh / BASE_H;
      this.scale = s; this.height = BASE_H; this.width = Math.round(ww / s);
      this.left = 0; this.top = 0;
    }
    if (IS_ANDROID) {
      // phones: device pixels of the screen × render scale
      const dpr = Math.min(window.devicePixelRatio || 1, 3);
      this.renderW = Math.max(320, Math.round(ww * dpr * this.renderScale));
      this.renderH = Math.max(180, Math.round(wh * dpr * this.renderScale));
    } else {
      this.renderW = Math.max(320, Math.round(this.resolution.w * this.renderScale));
      this.renderH = Math.max(180, Math.round(this.resolution.h * this.renderScale));
    }
    const st = document.getElementById('stage');
    if (st) {
      st.style.width = this.width + 'px';
      st.style.height = this.height + 'px';
      // CSS zoom (not transform: scale) so backdrop blurs and hit-testing see the real layout;
      // the element's own offsets are zoomed too, hence the division
      st.style.zoom = this.scale;
      st.style.left = this.left / this.scale + 'px';
      st.style.top = this.top / this.scale + 'px';
    }
    document.documentElement.style.setProperty('--stage-scale', this.scale);
    for (const fn of listeners) fn(this);
  },
};

window.addEventListener('resize', () => viewport.update());
viewport.update();
