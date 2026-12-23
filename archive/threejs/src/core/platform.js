// Which shell the game runs in.
//   'electron' : the PC app (window.native comes from electron/preload.cjs)
//   'android'  : the Capacitor APK (or ?platform=android for testing in a browser)
//   'web'      : a plain browser (development)
const params = new URLSearchParams(location.search);
const forced = params.get('platform');

function detect() {
  if (forced === 'android' || forced === 'electron' || forced === 'web') return forced;
  if (window.native?.platform === 'electron') return 'electron';
  const cap = window.Capacitor;
  if (cap?.isNativePlatform?.() && cap.getPlatform?.() === 'android') return 'android';
  return 'web';
}

export const PLATFORM = detect();
export const IS_ELECTRON = PLATFORM === 'electron' && !!window.native;
export const IS_ANDROID = PLATFORM === 'android';
// touch-first layout: Android, or any touch-only device in the browser when asked for
export const IS_TOUCH = IS_ANDROID || params.get('touch') === '1';
// PC screens are locked to 16:9 (letterboxed); phones use their full, wider screen
export const LOCK_16_9 = !IS_ANDROID;

document.documentElement.dataset.platform = PLATFORM;
if (IS_TOUCH) document.documentElement.classList.add('touch');
