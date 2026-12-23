// Run the PC app against the Vite dev server (hot reload): npm run electron:dev
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const electron = require('electron');
const url = process.env.BT_DEV_URL || 'http://localhost:5180';
const vite = spawn(process.execPath, ['node_modules/vite/bin/vite.js', '--port', '5180', '--strictPort'], { stdio: 'inherit' });
const wait = async () => { for (;;) { try { await fetch(url); return; } catch { await new Promise((r) => setTimeout(r, 300)); } } };
await wait();
const app = spawn(electron, ['.'], { stdio: 'inherit', env: { ...process.env, BT_DEV_URL: url } });
app.on('exit', (code) => { vite.kill(); process.exit(code ?? 0); });
