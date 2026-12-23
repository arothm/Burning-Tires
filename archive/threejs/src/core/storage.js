// Key/value persistence for saves and settings.
// On the PC app the values are JSON files in the app's data folder (through the
// preload bridge, synchronous so the game can read its save at start-up); in a
// browser and on Android they live in localStorage.
import { IS_ELECTRON } from './platform.js';

const bridge = IS_ELECTRON ? window.native.store : null;

export const storage = {
  get(key) {
    try {
      if (bridge) {
        let v = bridge.get(key);
        // first run of the app against the dev server: adopt the browser's save
        if (v == null && typeof localStorage !== 'undefined' && localStorage.getItem(key) != null) {
          v = localStorage.getItem(key);
          bridge.set(key, v);
        }
        return v;
      }
      return localStorage.getItem(key);
    } catch (e) { return null; }
  },
  set(key, value) {
    try {
      if (bridge) bridge.set(key, value);
      else localStorage.setItem(key, value);
      return true;
    } catch (e) { return false; }
  },
  remove(key) {
    try {
      if (bridge) bridge.remove(key);
      else localStorage.removeItem(key);
    } catch (e) { /* ignore */ }
  },
  getJSON(key, fallback = null) {
    const raw = this.get(key);
    if (raw == null) return fallback;
    try { return JSON.parse(raw); } catch (e) { return fallback; }
  },
  setJSON(key, value) { return this.set(key, JSON.stringify(value)); },
};
