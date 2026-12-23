// Fully synthesized audio (WebAudio): engines, turbo, tyres, wind, impacts, UI.
export class AudioSystem {
  constructor() {
    this.ctx = null;
    this.muted = false;
    this.volume = 0.7;
  }

  init() {
    if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
    const AC = window.AudioContext || window.webkitAudioContext;
    if (!AC) return;
    const ctx = new AC();
    this.ctx = ctx;
    this.master = ctx.createGain();
    this.master.gain.value = this.muted ? 0 : this.volume;
    const comp = ctx.createDynamicsCompressor();
    comp.threshold.value = -12; comp.ratio.value = 5; comp.attack.value = 0.005; comp.release.value = 0.2;
    this.master.connect(comp); comp.connect(ctx.destination);

    const len = ctx.sampleRate * 2;
    this.noiseBuffer = ctx.createBuffer(1, len, ctx.sampleRate);
    const d = this.noiseBuffer.getChannelData(0);
    for (let i = 0; i < len; i++) d[i] = Math.random() * 2 - 1;

    // distortion curve shared by engines
    const n = 1024; this.distCurve = new Float32Array(n);
    for (let i = 0; i < n; i++) { const x = (i / n) * 2 - 1; this.distCurve[i] = Math.tanh(x * 2.6); }

    // continuous player loops
    this.tire = this._noiseLoop('bandpass', 1500, 4);
    this.tire2 = this._noiseLoop('bandpass', 2600, 6);
    this.wind = this._noiseLoop('lowpass', 700, 0.7);
    this.nitroLoop = this._noiseLoop('bandpass', 900, 1.2);
    this.scrape = this._noiseLoop('bandpass', 3200, 2);
  }

  _noiseLoop(type, freq, q) {
    const ctx = this.ctx;
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer; src.loop = true;
    const f = ctx.createBiquadFilter(); f.type = type; f.frequency.value = freq; f.Q.value = q;
    const g = ctx.createGain(); g.gain.value = 0;
    src.connect(f); f.connect(g); g.connect(this.master);
    src.start();
    return { src, filter: f, gain: g };
  }

  setMuted(m) {
    this.muted = m;
    if (this.master) this.master.gain.setTargetAtTime(m ? 0 : this.volume, this.ctx.currentTime, 0.05);
  }

  // police siren: a wailing tone that switches to a fast yelp up close
  createSiren() {
    if (!this.ctx) return null;
    const ctx = this.ctx;
    const osc = ctx.createOscillator(); osc.type = 'sawtooth'; osc.frequency.value = 950;
    const osc2 = ctx.createOscillator(); osc2.type = 'square'; osc2.frequency.value = 952;
    const lfo = ctx.createOscillator(); lfo.type = 'sine'; lfo.frequency.value = 0.3;
    const depth = ctx.createGain(); depth.gain.value = 330;
    lfo.connect(depth); depth.connect(osc.frequency); depth.connect(osc2.frequency);
    const f = ctx.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 1150; f.Q.value = 0.9;
    const mix = ctx.createGain(); mix.gain.value = 0.5;
    const g = ctx.createGain(); g.gain.value = 0;
    osc.connect(f); osc2.connect(mix); mix.connect(f); f.connect(g);
    const pan = ctx.createStereoPanner ? ctx.createStereoPanner() : null;
    if (pan) { g.connect(pan); pan.connect(this.master); } else g.connect(this.master);
    osc.start(); osc2.start(); lfo.start();
    let yelp = false;
    return {
      update(vol, p = 0, close = false) {
        const t = ctx.currentTime;
        g.gain.setTargetAtTime(vol * 0.11, t, 0.12);
        if (pan) pan.pan.setTargetAtTime(p, t, 0.1);
        if (close !== yelp) {
          yelp = close;
          lfo.frequency.setTargetAtTime(close ? 4 : 0.3, t, 0.2);
          depth.gain.setTargetAtTime(close ? 260 : 330, t, 0.2);
        }
      },
      stop() {
        g.gain.setTargetAtTime(0, ctx.currentTime, 0.05);
        setTimeout(() => { try { osc.stop(); osc2.stop(); lfo.stop(); } catch (e) { /* already stopped */ } }, 300);
      },
    };
  }

  createEngine(spec) {
    if (!this.ctx) return null;
    return new EngineVoice(this, spec);
  }

  // player car environmental loops
  updatePlayer({ slip, speed, nitro, scrape }) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const s = Math.min(1, Math.max(0, slip));
    this.tire.gain.gain.setTargetAtTime(s * 0.32, t, 0.05);
    this.tire.filter.frequency.setTargetAtTime(1100 + s * 700 + Math.sin(t * 23) * 120, t, 0.05);
    this.tire2.gain.gain.setTargetAtTime(s * s * 0.14, t, 0.05);
    const w = Math.min(1, speed / 90);
    this.wind.gain.gain.setTargetAtTime(w * w * 0.28, t, 0.1);
    this.wind.filter.frequency.setTargetAtTime(400 + w * 1600, t, 0.1);
    this.nitroLoop.gain.gain.setTargetAtTime(nitro ? 0.22 : 0, t, nitro ? 0.04 : 0.15);
    this.nitroLoop.filter.frequency.setTargetAtTime(nitro ? 700 + Math.random() * 300 : 500, t, 0.05);
    this.scrape.gain.gain.setTargetAtTime(scrape ? Math.min(0.3, scrape * 0.02) : 0, t, 0.03);
  }

  silencePlayer() {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    for (const l of [this.tire, this.tire2, this.wind, this.nitroLoop, this.scrape]) l.gain.gain.setTargetAtTime(0, t, 0.05);
  }

  _burst({ dur = 0.3, type = 'lowpass', freq = 800, q = 1, vol = 0.5, sweepTo = null, delay = 0 }) {
    if (!this.ctx) return;
    const ctx = this.ctx, t = ctx.currentTime + delay;
    const src = ctx.createBufferSource(); src.buffer = this.noiseBuffer;
    const f = ctx.createBiquadFilter(); f.type = type; f.frequency.setValueAtTime(freq, t); f.Q.value = q;
    if (sweepTo) f.frequency.exponentialRampToValueAtTime(sweepTo, t + dur);
    const g = ctx.createGain();
    g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(0.001, t + dur);
    src.connect(f); f.connect(g); g.connect(this.master);
    src.start(t, Math.random()); src.stop(t + dur + 0.05);
  }

  _tone({ freq = 440, dur = 0.2, type = 'sine', vol = 0.3, sweepTo = null, delay = 0 }) {
    if (!this.ctx) return;
    const ctx = this.ctx, t = ctx.currentTime + delay;
    const o = ctx.createOscillator(); o.type = type; o.frequency.setValueAtTime(freq, t);
    if (sweepTo) o.frequency.exponentialRampToValueAtTime(sweepTo, t + dur);
    const g = ctx.createGain();
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol, t + 0.01);
    g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    o.connect(g); g.connect(this.master); o.start(t); o.stop(t + dur + 0.05);
  }

  blowOff() { this._burst({ dur: 0.35, type: 'highpass', freq: 2500, sweepTo: 5000, q: 0.7, vol: 0.18 }); }
  backfire(vol = 1) {
    this._burst({ dur: 0.12, type: 'lowpass', freq: 900, q: 1, vol: 0.55 * vol });
    this._tone({ freq: 90, dur: 0.12, type: 'square', vol: 0.18 * vol, sweepTo: 40 });
    if (Math.random() < 0.6) this._burst({ dur: 0.08, type: 'lowpass', freq: 1200, vol: 0.4 * vol, delay: 0.07 + Math.random() * 0.06 });
  }
  crash(strength) {
    const s = Math.min(1, strength / 25);
    this._burst({ dur: 0.25 + s * 0.4, type: 'lowpass', freq: 500 + s * 1500, vol: 0.25 + s * 0.6 });
    this._tone({ freq: 70, dur: 0.3, type: 'sine', vol: 0.3 + s * 0.4, sweepTo: 35 });
    if (s > 0.35) this._burst({ dur: 0.5, type: 'bandpass', freq: 3500, q: 3, vol: 0.15 * s, delay: 0.03 });
  }
  nitroStart() { this._burst({ dur: 0.6, type: 'bandpass', freq: 400, sweepTo: 2400, q: 1.5, vol: 0.35 }); }
  beep(high) { this._tone({ freq: high ? 880 : 440, dur: high ? 0.7 : 0.3, type: 'square', vol: 0.12 }); this._tone({ freq: high ? 1760 : 880, dur: high ? 0.7 : 0.3, type: 'sine', vol: 0.08 }); }
  uiClick() { this._tone({ freq: 1200, dur: 0.06, type: 'triangle', vol: 0.12, sweepTo: 800 }); }
  uiMove() { this._tone({ freq: 700, dur: 0.05, type: 'sine', vol: 0.08 }); }
}

class EngineVoice {
  constructor(audio, spec) {
    const ctx = audio.ctx;
    this.ctx = ctx;
    this.cyl = spec.cylinders || 8;
    this.char = spec.soundCharacter || 1;
    this.out = ctx.createGain(); this.out.gain.value = 0;
    this.pan = ctx.createStereoPanner ? ctx.createStereoPanner() : null;

    this.mix = ctx.createGain(); this.mix.gain.value = 0.5;
    const mk = (type, gain) => {
      const o = ctx.createOscillator(); o.type = type;
      const g = ctx.createGain(); g.gain.value = gain;
      o.connect(g); g.connect(this.mix); o.start();
      return { o, g };
    };
    this.o1 = mk('sawtooth', 0.5);
    this.o2 = mk('square', 0.28);
    this.o3 = mk('sawtooth', 0.16);
    this.o4 = mk('triangle', 0.4); // sub
    // firing pulse amplitude modulation (lumpy V8 burble)
    this.am = ctx.createOscillator(); this.am.type = 'square';
    this.amDepth = ctx.createGain(); this.amDepth.gain.value = 0.25;
    this.am.connect(this.amDepth); this.amDepth.connect(this.mix.gain); this.am.start();
    // rumble noise
    const ns = ctx.createBufferSource(); ns.buffer = audio.noiseBuffer; ns.loop = true;
    this.nf = ctx.createBiquadFilter(); this.nf.type = 'bandpass'; this.nf.Q.value = 2;
    this.ng = ctx.createGain(); this.ng.gain.value = 0.12;
    ns.connect(this.nf); this.nf.connect(this.ng); this.ng.connect(this.mix); ns.start();
    this.noiseSrc = ns;

    this.shaper = ctx.createWaveShaper(); this.shaper.curve = audio.distCurve; this.shaper.oversample = '2x';
    this.lp = ctx.createBiquadFilter(); this.lp.type = 'lowpass'; this.lp.Q.value = 3;
    this.mix.connect(this.shaper); this.shaper.connect(this.lp); this.lp.connect(this.out);

    // turbo whistle
    this.turbo = ctx.createOscillator(); this.turbo.type = 'sine';
    this.turboG = ctx.createGain(); this.turboG.gain.value = 0;
    this.turbo.connect(this.turboG); this.turboG.connect(this.out); this.turbo.start();

    if (this.pan) { this.out.connect(this.pan); this.pan.connect(audio.master); } else this.out.connect(audio.master);
    this.nodes = [this.o1.o, this.o2.o, this.o3.o, this.o4.o, this.am, this.turbo, ns];
  }

  update(rpm, throttle, volume, pan = 0, limiter = false) {
    const t = this.ctx.currentTime;
    const f = (rpm / 60) * (this.cyl / 2) * 0.5 * this.char;
    const k = 0.03;
    this.o1.o.frequency.setTargetAtTime(f, t, k);
    this.o2.o.frequency.setTargetAtTime(f * 1.5, t, k);
    this.o3.o.frequency.setTargetAtTime(f * 2.01, t, k);
    this.o4.o.frequency.setTargetAtTime(f * 0.5, t, k);
    this.am.frequency.setTargetAtTime(f * 0.5, t, k);
    this.nf.frequency.setTargetAtTime(f * 3, t, k);
    this.amDepth.gain.setTargetAtTime(0.32 - Math.min(0.25, rpm / 30000) + (1 - throttle) * 0.08, t, 0.05);
    this.lp.frequency.setTargetAtTime(350 + throttle * 2600 + rpm * 0.22, t, 0.05);
    this.turbo.frequency.setTargetAtTime(1800 + rpm * 0.5, t, 0.1);
    this.turboG.gain.setTargetAtTime(throttle * Math.min(1, rpm / 7000) * 0.025 * volume, t, 0.15);
    let g = volume * (0.28 + throttle * 0.52);
    if (limiter) g *= 0.6 + Math.random() * 0.4;
    this.out.gain.setTargetAtTime(g, t, 0.04);
    if (this.pan) this.pan.pan.setTargetAtTime(pan, t, 0.05);
  }

  stop() {
    const t = this.ctx.currentTime;
    this.out.gain.setTargetAtTime(0, t, 0.05);
    for (const n of this.nodes) { try { n.stop(t + 0.3); } catch (e) { /* already stopped */ } }
    setTimeout(() => { try { this.out.disconnect(); } catch (e) { /* noop */ } }, 500);
  }
}
