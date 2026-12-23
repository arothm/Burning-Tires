// Settings schema: every option, its values, the graphics presets, load/save and
// migration from the old { quality, traced } format. The engine reads the
// resolved values through app.settings; the settings screen is built from OPTIONS.
import { storage } from './storage.js';
import { IS_ANDROID } from './platform.js';

export const SETTINGS_KEY = 'burning-tires-settings';
export const SETTINGS_VERSION = 2;

const lv = (...v) => v.map((x) => ({ value: x, label: x[0].toUpperCase() + x.slice(1) }));

// tab: 'display' | 'graphics' | 'audio' | 'controls'
// restart: the PC app must restart for the change to take effect
export const OPTIONS = [
  // ---- display
  {
    id: 'resolution', tab: 'display', label: 'Resolution',
    values: [
      { value: '1280x720', label: '1280 × 720 (720p)' },
      { value: '1920x1080', label: '1920 × 1080 (1080p)' },
      { value: '2560x1440', label: '2560 × 1440 (1440p)' },
      { value: '3840x2160', label: '3840 × 2160 (4K)' },
    ],
    desktopOnly: true,
    help: 'The 3D view renders at this resolution (16:9). In windowed mode the window takes this size.',
  },
  {
    id: 'displayMode', tab: 'display', label: 'Display mode',
    values: [{ value: 'windowed', label: 'Windowed' }, { value: 'fullscreen', label: 'Fullscreen' }],
    desktopOnly: true,
    help: 'Fullscreen covers the whole monitor; a screen that is not 16:9 gets black bars. Alt+Enter toggles it.',
  },
  {
    id: 'renderScale', tab: 'display', label: 'Render scale',
    values: [50, 67, 75, 85, 100].map((v) => ({ value: v, label: v + '%' })),
    help: 'Renders fewer pixels and upscales them; lower is faster.',
  },
  {
    id: 'frameRate', tab: 'display', label: 'Frame rate limit',
    values: [30, 60, 120, 144, 165, 240, 0].map((v) => ({ value: v, label: v ? String(v) : 'Unlimited' })),
    help: 'Caps the frame rate. Above your monitor’s refresh rate needs VSync off (PC app, applies after a restart).',
  },
  {
    id: 'vsync', tab: 'display', label: 'VSync',
    values: [{ value: true, label: 'On' }, { value: false, label: 'Off' }],
    desktopOnly: true, restart: true,
    help: 'Off lets the frame rate go past the monitor’s refresh rate (may tear).',
  },
  // ---- graphics (preset first)
  {
    id: 'preset', tab: 'graphics', label: 'Graphics preset',
    values: [...lv('low', 'medium', 'high', 'ultra'), { value: 'custom', label: 'Custom' }],
    help: 'Sets every option below. Changing any of them switches to Custom.',
  },
  {
    id: 'backend', tab: 'graphics', label: 'Renderer',
    values: [{ value: 'auto', label: 'WebGPU (auto)' }, { value: 'webgl', label: 'WebGL2' }],
    restart: true,
    help: 'WebGPU where the GPU and driver support it, otherwise WebGL2. Applies after a restart.',
  },
  { id: 'textures', tab: 'graphics', label: 'Textures quality', values: lv('low', 'medium', 'high', 'ultra'), restart: true, help: 'Resolution of the generated textures.' },
  { id: 'anisotropy', tab: 'graphics', label: 'Anisotropic filtering', values: [0, 2, 4, 8, 16].map((v) => ({ value: v, label: v ? v + '×' : 'Off' })), restart: true, help: 'Keeps roads and ground sharp at grazing angles.' },
  {
    id: 'antiAliasing', tab: 'graphics', label: 'Anti-aliasing',
    values: [{ value: 'off', label: 'Off' }, { value: 'fxaa', label: 'FXAA' }, { value: 'smaa', label: 'SMAA' }, { value: 'traa', label: 'TRAA' }, { value: 'msaa', label: 'MSAA 4×' }],
    help: 'Smooths jagged edges. TRAA is the smoothest, MSAA the sharpest.',
  },
  { id: 'shadows', tab: 'graphics', label: 'Shadows quality', values: lv('off', 'low', 'medium', 'high', 'ultra'), help: 'Shadow map resolution and softness.' },
  { id: 'shadowDistance', tab: 'graphics', label: 'Shadows draw distance', values: [50, 100, 200, 400].map((v) => ({ value: v, label: v + ' m' })), help: 'How far from the camera objects cast shadows.' },
  {
    id: 'ambientOcclusion', tab: 'graphics', label: 'Ambient occlusion',
    values: [{ value: 'off', label: 'Off' }, { value: 'ssao', label: 'SSAO' }, { value: 'gtao', label: 'GTAO' }, { value: 'gtao-high', label: 'GTAO High' }],
    help: 'Contact shadows in corners and under cars.',
  },
  { id: 'rayTracing', tab: 'graphics', label: 'Ray-tracing', values: lv('off', 'low', 'medium', 'high', 'ultra'), help: 'Screen-space ray-traced reflections (Low and up) and global illumination (High and up).' },
  { id: 'motionBlur', tab: 'graphics', label: 'Motion blur', values: lv('off', 'low', 'high') },
  { id: 'bloom', tab: 'graphics', label: 'Bloom', values: lv('off', 'low', 'high'), help: 'Glow around lights.' },
  { id: 'lod', tab: 'graphics', label: 'Level of detail', values: lv('low', 'medium', 'high', 'ultra'), help: 'How far detailed models are kept before simpler ones take over.' },
  { id: 'lodDistance', tab: 'graphics', label: 'LOD render distance', values: [250, 500, 1000, 2000].map((v) => ({ value: v, label: v + ' m' })), help: 'How far props, traffic and people are drawn.' },
  { id: 'water', tab: 'graphics', label: 'Water quality', values: lv('low', 'medium', 'high') },
  {
    id: 'waterReflections', tab: 'graphics', label: 'Water reflections quality',
    values: [{ value: 'off', label: 'Off' }, { value: 'probe', label: 'Probe' }, { value: 'ssr', label: 'Screen-space' }, { value: 'planar-half', label: 'Planar (half)' }, { value: 'planar-full', label: 'Planar (full)' }],
  },
  // ---- audio / controls
  { id: 'volume', tab: 'audio', label: 'Master volume', range: [0, 1, 0.01] },
  { id: 'cameraMode', tab: 'controls', label: 'Camera', values: null }, // filled by the UI (camera names)
];

export const GRAPHICS_KEYS = ['textures', 'anisotropy', 'antiAliasing', 'shadows', 'shadowDistance', 'ambientOcclusion', 'rayTracing', 'motionBlur', 'bloom', 'lod', 'lodDistance', 'water', 'waterReflections'];

export const PRESETS = {
  low: { textures: 'low', anisotropy: 2, antiAliasing: 'fxaa', shadows: 'low', shadowDistance: 50, ambientOcclusion: 'off', rayTracing: 'off', motionBlur: 'off', bloom: 'low', lod: 'low', lodDistance: 250, water: 'low', waterReflections: 'off' },
  medium: { textures: 'medium', anisotropy: 4, antiAliasing: 'smaa', shadows: 'medium', shadowDistance: 100, ambientOcclusion: 'ssao', rayTracing: 'off', motionBlur: 'low', bloom: 'low', lod: 'medium', lodDistance: 500, water: 'medium', waterReflections: 'probe' },
  high: { textures: 'high', anisotropy: 8, antiAliasing: 'traa', shadows: 'high', shadowDistance: 200, ambientOcclusion: 'gtao', rayTracing: 'medium', motionBlur: 'low', bloom: 'high', lod: 'high', lodDistance: 1000, water: 'high', waterReflections: 'ssr' },
  ultra: { textures: 'ultra', anisotropy: 16, antiAliasing: 'traa', shadows: 'ultra', shadowDistance: 400, ambientOcclusion: 'gtao-high', rayTracing: 'ultra', motionBlur: 'high', bloom: 'high', lod: 'ultra', lodDistance: 2000, water: 'high', waterReflections: 'planar-full' },
  // the phone preset (Android default); not offered on PC
  mobile: { textures: 'low', anisotropy: 2, antiAliasing: 'fxaa', shadows: 'off', shadowDistance: 50, ambientOcclusion: 'off', rayTracing: 'off', motionBlur: 'off', bloom: 'off', lod: 'low', lodDistance: 250, water: 'low', waterReflections: 'off' },
};

export function defaultSettings() {
  const preset = IS_ANDROID ? 'mobile' : 'high';
  return {
    version: SETTINGS_VERSION,
    resolution: '1920x1080', displayMode: 'windowed', renderScale: IS_ANDROID ? 67 : 100, frameRate: 60, vsync: true, backend: 'auto',
    preset, ...PRESETS[preset],
    volume: 0.7, cameraMode: 0,
  };
}

// old (v1) settings: { quality: low|medium|high|ultra, traced: off|balanced|full, cameraMode, volume }
function migrate(old) {
  const s = defaultSettings();
  if (old.quality && PRESETS[old.quality]) Object.assign(s, PRESETS[old.quality], { preset: old.quality });
  if (old.traced === 'off') { s.rayTracing = 'off'; s.ambientOcclusion = 'off'; s.preset = 'custom'; }
  if (typeof old.volume === 'number') s.volume = old.volume;
  if (typeof old.cameraMode === 'number') s.cameraMode = old.cameraMode;
  return s;
}

export function loadSettings() {
  const raw = storage.getJSON(SETTINGS_KEY, null);
  let s = !raw ? defaultSettings() : raw.version === SETTINGS_VERSION ? { ...defaultSettings(), ...raw } : migrate(raw);
  // drop values that are no longer offered
  for (const o of OPTIONS) {
    if (!o.values || s[o.id] === undefined) continue;
    if (!o.values.some((v) => v.value === s[o.id])) s[o.id] = defaultSettings()[o.id];
  }
  if (s.preset !== 'custom' && !PRESETS[s.preset]) s.preset = 'custom';
  return s;
}

export function saveSettings(s) { storage.setJSON(SETTINGS_KEY, { ...s, version: SETTINGS_VERSION }); }

export function applyPreset(s, name) {
  if (PRESETS[name]) Object.assign(s, PRESETS[name]);
  s.preset = name;
}

// a single graphics option changed: does it still match a preset?
export function matchPreset(s) {
  for (const [name, p] of Object.entries(PRESETS)) {
    if (name === 'mobile' && !IS_ANDROID) continue;
    if (GRAPHICS_KEYS.every((k) => p[k] === s[k])) return name;
  }
  return 'custom';
}

export function parseResolution(r) {
  const [w, h] = String(r).split('x').map(Number);
  return { w: w || 1920, h: h || 1080 };
}

// the closest legacy quality level, for systems that still think in 4 steps
// (particle caps, heat haze, the old composer)
export function legacyQuality(s) {
  const score = { low: 0, medium: 1, high: 2, ultra: 3 }[s.textures] ?? 2;
  return ['low', 'medium', 'high', 'ultra'][score];
}
