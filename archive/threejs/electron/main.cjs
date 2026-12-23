// Burning Tires: Electron main process (the PC app).
// - serves the built game from dist/ over a privileged app:// scheme
//   (dev: BT_DEV_URL=http://localhost:5180 loads the Vite dev server instead)
// - window size follows the Resolution option; windowed or fullscreen
// - VSync off / Unlimited frame rate need Chromium switches set before start-up,
//   so the settings file is read here first
// - saves and settings are JSON files in the user's data folder, reached
//   synchronously from the page through preload.cjs
const { app, BrowserWindow, protocol, net, ipcMain, Menu, screen, shell } = require('electron');
const path = require('path');
const fs = require('fs');
const { pathToFileURL } = require('url');

const DEV_URL = process.env.BT_DEV_URL || '';
const DIST = path.join(__dirname, '..', 'dist');

app.setName('Burning Tires');
// keep saves in a stable folder name, independent of the package name
// a smoke test keeps its own profile so it never touches the player's saves
app.setPath('userData', process.env.BT_SMOKE ? path.resolve(process.env.BT_SMOKE, 'profile') : path.join(app.getPath('appData'), 'Burning Tires'));
const STORE = path.join(app.getPath('userData'), 'saves');
fs.mkdirSync(STORE, { recursive: true });

const keyFile = (key) => path.join(STORE, String(key).replace(/[^a-z0-9_.-]/gi, '_') + '.json');
function storeGet(key) {
  try { return fs.readFileSync(keyFile(key), 'utf8'); } catch (e) { return null; }
}
function storeSet(key, value) {
  // write to a temp file and rename, so a crash never leaves half a save
  const f = keyFile(key), tmp = f + '.tmp';
  fs.writeFileSync(tmp, String(value), 'utf8');
  try { if (fs.existsSync(f)) fs.copyFileSync(f, f + '.bak'); } catch (e) { /* backup is best effort */ }
  fs.renameSync(tmp, f);
}
function storeRemove(key) {
  try { fs.rmSync(keyFile(key)); } catch (e) { /* not there */ }
}

// ---- start-up switches from the saved settings
let settings = {};
try { settings = JSON.parse(storeGet('burning-tires-settings') || '{}'); } catch (e) { settings = {}; }
if (settings.vsync === false) {
  app.commandLine.appendSwitch('disable-gpu-vsync');
  app.commandLine.appendSwitch('disable-frame-rate-limit');
}
// prefer the discrete GPU on laptops; WebGPU on every desktop OS
app.commandLine.appendSwitch('force_high_performance_gpu');
app.commandLine.appendSwitch('ignore-gpu-blocklist');
app.commandLine.appendSwitch('enable-unsafe-webgpu');
// smoke tests run behind other windows: don't throttle an occluded window to 1 fps
if (process.env.BT_SMOKE) { app.commandLine.appendSwitch('disable-features', 'CalculateNativeWinOcclusion'); app.commandLine.appendSwitch('disable-backgrounding-occluded-windows'); }
// D3D12: compile shaders with DXC (FXC takes seconds per large node shader); BT_DXC=0 to compare
if (process.platform === 'win32' && process.env.BT_DXC !== '0') app.commandLine.appendSwitch('enable-dawn-features', 'use_dxc');
if (process.platform === 'linux') app.commandLine.appendSwitch('enable-features', 'Vulkan,VulkanFromANGLE,DefaultANGLEVulkan');
// audio may start before the first click (title music, engine idle)
app.commandLine.appendSwitch('autoplay-policy', 'no-user-gesture-required');

protocol.registerSchemesAsPrivileged([
  { scheme: 'app', privileges: { standard: true, secure: true, supportFetchAPI: true, corsEnabled: true, stream: true } },
]);

if (!app.requestSingleInstanceLock()) app.quit();

let win = null;

function parseRes(r) {
  const [w, h] = String(r || '1920x1080').split('x').map(Number);
  return { w: w || 1920, h: h || 1080 };
}

// windowed: the window's content takes the chosen resolution, shrunk (still 16:9)
// if the monitor's work area is smaller; fullscreen: borderless over the monitor
function applyDisplay(opts) {
  if (!win) return;
  const full = opts.displayMode === 'fullscreen';
  if (full) { if (!win.isFullScreen()) win.setFullScreen(true); return; }
  if (win.isFullScreen()) win.setFullScreen(false);
  const { w, h } = parseRes(opts.resolution);
  const area = screen.getDisplayMatching(win.getBounds()).workAreaSize;
  // leave room for the title bar
  const k = Math.min(1, (area.width - 16) / w, (area.height - 48) / h);
  win.setContentSize(Math.round(w * k), Math.round(h * k));
  win.center();
}

function createWindow() {
  const { w, h } = parseRes(settings.resolution);
  const area = screen.getPrimaryDisplay().workAreaSize;
  const k = Math.min(1, (area.width - 16) / w, (area.height - 48) / h);
  win = new BrowserWindow({
    width: Math.round(w * k), height: Math.round(h * k), useContentSize: true,
    minWidth: 640, minHeight: 360,
    backgroundColor: '#000000',
    title: 'Burning Tires',
    fullscreen: settings.displayMode === 'fullscreen',
    autoHideMenuBar: true,
    show: false,
    icon: path.join(__dirname, 'icon.png'),
    webPreferences: {
      preload: path.join(__dirname, 'preload.cjs'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
      backgroundThrottling: false,
      spellcheck: false,
    },
  });
  Menu.setApplicationMenu(null);
  win.once('ready-to-show', () => win.show());
  // links open in the system browser, never inside the game window
  win.webContents.setWindowOpenHandler(({ url }) => { if (/^https?:/.test(url)) shell.openExternal(url); return { action: 'deny' }; });
  win.webContents.on('will-navigate', (e, url) => { if (!url.startsWith('app://') && !(DEV_URL && url.startsWith(DEV_URL))) e.preventDefault(); });
  // F11 fullscreen; F12 dev tools only in development
  win.webContents.on('before-input-event', (e, input) => {
    if (input.type !== 'keyDown') return;
    if (input.key === 'F11') { win.setFullScreen(!win.isFullScreen()); e.preventDefault(); }
    if (input.key === 'F12' && (DEV_URL || process.env.BT_DEVTOOLS)) { win.webContents.toggleDevTools(); e.preventDefault(); }
  });
  win.loadURL(DEV_URL || 'app://game/index.html');
  win.on('closed', () => { win = null; });
  if (process.env.BT_SMOKE) smokeTest(process.env.BT_SMOKE);
}

// BT_SMOKE=<folder>: load, log the console and GPU info, capture the window, quit (CI / build check).
// BT_SMOKE_STEPS=<file.json>: then run [{ js, wait, shot }] in order: evaluate js in the page,
// wait (ms), capture <shot>.png into the folder.
function smokeTest(dir) {
  fs.mkdirSync(dir, { recursive: true });
  const log = [];
  win.webContents.on('console-message', (e) => log.push(`[${e.level}] ${e.message}`));
  win.webContents.on('render-process-gone', (e, d) => log.push('[gone] ' + JSON.stringify(d)));
  win.webContents.once('did-finish-load', () => setTimeout(async () => {
    try {
      const info = await win.webContents.executeJavaScript(`(async () => ({
        state: window.app?.state, backend: window.app?.engine?.backendName, platform: document.documentElement.dataset.platform,
        native: !!window.native, webgpu: !!navigator.gpu,
        adapter: navigator.gpu ? (await navigator.gpu.requestAdapter())?.info?.description || 'none' : 'n/a',
        canvas: [document.querySelector('#app canvas')?.width, document.querySelector('#app canvas')?.height],
        settingsFile: !!window.native?.store.get('burning-tires-settings'),
      }))()`);
      log.push('[info] ' + JSON.stringify(info));
      const gpu = await app.getGPUInfo('basic');
      log.push('[gpu] ' + JSON.stringify(gpu.gpuDevice?.map((d) => d.deviceString || d.vendorId)));
      fs.writeFileSync(path.join(dir, 'smoke.png'), (await win.webContents.capturePage()).toPNG());
      const steps = process.env.BT_SMOKE_STEPS ? JSON.parse(fs.readFileSync(process.env.BT_SMOKE_STEPS, 'utf8')) : [];
      for (const st of steps) {
        log.push('[step] ' + (st.shot || st.js));
        try { if (st.js) log.push('[result] ' + JSON.stringify(await win.webContents.executeJavaScript(st.js))); } catch (err) { log.push('[step-error] ' + err.message); }
        await new Promise((r) => setTimeout(r, st.wait || 0));
        if (st.shot) fs.writeFileSync(path.join(dir, st.shot + '.png'), (await win.webContents.capturePage()).toPNG());
        fs.writeFileSync(path.join(dir, 'smoke.log'), log.join('\n')); // so a hang still leaves a log
      }
    } catch (err) { log.push('[error] ' + err.stack); }
    fs.writeFileSync(path.join(dir, 'smoke.log'), log.join('\n'));
    app.quit();
  }, Number(process.env.BT_SMOKE_WAIT || 9000)));
}

// ---- IPC (synchronous where the page needs the value at start-up)
ipcMain.on('store:get', (e, key) => { e.returnValue = storeGet(key); });
ipcMain.on('store:set', (e, key, value) => {
  try { storeSet(key, value); e.returnValue = true; } catch (err) { e.returnValue = false; }
});
ipcMain.on('store:remove', (e, key) => { storeRemove(key); e.returnValue = true; });
ipcMain.on('app:info', (e) => {
  e.returnValue = { version: app.getVersion(), userData: app.getPath('userData'), electron: process.versions.electron, chrome: process.versions.chrome };
});
ipcMain.handle('display:set', (e, opts) => applyDisplay(opts || {}));
ipcMain.handle('app:quit', () => app.quit());
ipcMain.handle('app:restart', () => { app.relaunch(); app.exit(0); });

app.whenReady().then(() => {
  protocol.handle('app', (req) => {
    const { pathname } = new URL(req.url);
    const rel = decodeURIComponent(pathname).replace(/^\/+/, '') || 'index.html';
    const file = path.normalize(path.join(DIST, rel));
    if (!file.startsWith(DIST)) return new Response('Forbidden', { status: 403 });
    return net.fetch(pathToFileURL(file).toString());
  });
  createWindow();
  app.on('second-instance', () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });
});

app.on('window-all-closed', () => app.quit());
