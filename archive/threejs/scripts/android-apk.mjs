// Builds the debug APK after `vite build && cap sync android` and copies it to release/.
// Needs JDK 17 (JAVA_HOME) and the Android SDK (android/local.properties or ANDROID_HOME).
// Gradle's daemon needs a short temp path on some Windows setups, so the Java temp dirs
// go to <drive>:/gtmp unless JAVA_TOOL_OPTIONS is already set.
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readFileSync } from 'node:fs';
import { dirname, join, parse, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const android = join(root, 'android');
const win = process.platform === 'win32';
const env = { ...process.env };

if (!env.JAVA_TOOL_OPTIONS && win) {
  const tmp = join(parse(root).root, 'gtmp').replace(/\\/g, '/');
  mkdirSync(tmp, { recursive: true });
  env.JAVA_TOOL_OPTIONS = `-Djdk.net.unixdomain.tmpdir=${tmp} -Djava.io.tmpdir=${tmp}`;
}

// full path: cmd skips the current directory when NoDefaultCurrentDirectoryInExePath is set
const gradle = win ? `"${join(android, 'gradlew.bat')}"` : './gradlew';
const r = spawnSync(gradle, ['assembleDebug', '--no-daemon'], { cwd: android, env, stdio: 'inherit', shell: win });
if (r.status !== 0) process.exit(r.status ?? 1);

const apk = join(android, 'app/build/outputs/apk/debug/app-debug.apk');
if (!existsSync(apk)) { console.error('APK not found: ' + apk); process.exit(1); }
const { version } = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8'));
mkdirSync(join(root, 'release'), { recursive: true });
const out = join(root, 'release', `BurningTires-${version}-debug.apk`);
copyFileSync(apk, out);
console.log('APK: ' + out);
