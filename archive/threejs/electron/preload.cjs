// The page's only door to the PC app: storage, display mode and quit/restart.
const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('native', {
  platform: 'electron',
  os: process.platform,
  info: () => ipcRenderer.sendSync('app:info'),
  store: {
    get: (key) => ipcRenderer.sendSync('store:get', String(key)),
    set: (key, value) => ipcRenderer.sendSync('store:set', String(key), String(value)),
    remove: (key) => ipcRenderer.sendSync('store:remove', String(key)),
  },
  setDisplay: (opts) => ipcRenderer.invoke('display:set', opts),
  quit: () => ipcRenderer.invoke('app:quit'),
  restart: () => ipcRenderer.invoke('app:restart'),
});
