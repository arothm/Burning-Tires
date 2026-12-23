using System.Collections.Generic;
using BurningTires.Core;
using UnityEngine;

namespace BurningTires.Vehicles
{
    // Synthesized car audio (port of AudioSystem.js): an engine voice per car (sawtooth, square
    // and sub oscillators at the firing frequency, a lumpy firing-pulse modulation, rumble noise,
    // tanh drive and a throttle-opened low-pass, plus a turbo whistle). The player's car also
    // carries tyre squeal, wind and nitro hiss. The DSP runs in OnAudioFilterRead on a looping
    // DC clip, so Unity's 3D attenuation and panning still apply. One-shots (crashes, backfires,
    // the countdown) are short generated clips.
    [RequireComponent(typeof(AudioSource))]
    public class CarAudio : MonoBehaviour
    {
        VehicleController car;
        AudioSource src;
        int sr = 48000;
        // parameters written by the main thread, read by the audio thread
        volatile float tRpm = 900, tThrottle, tVolume, tSlip, tWind, tNitro, tLimiter, tHorn;
        int cylinders = 4; float character = 1f;
        bool player;
        // DSP state (audio thread)
        float rpm = 900, thr, vol, slip, wind, nitro;
        double p1, p2, p3, p4, pam, pturbo, ph1, ph2;
        float horn;
        float lpLow, lpBand, nLow, nBand, tLow, tBand, wLow, nzLow, nzBand;
        uint seed = 22222;

        public static readonly List<CarAudio> Active = new List<CarAudio>();
        public static int MaxVoices = 6;

        void Awake()
        {
            car = GetComponent<VehicleController>();
            src = GetComponent<AudioSource>();
            sr = AudioSettings.outputSampleRate;
            src.clip = Dc();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.dopplerLevel = 0.4f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 6f;
            src.maxDistance = 400f;
            src.priority = 64;
            if (car && car.spec) { var ph = car.spec.physics; cylinders = Mathf.Max(2, ph.cylinders); character = ph.soundCharacter <= 0f ? 1f : ph.soundCharacter; }
            seed = (uint)Random.Range(1, int.MaxValue);
        }

        static AudioClip dc;
        static AudioClip Dc()
        {
            if (dc) return dc;
            int n = AudioSettings.outputSampleRate;
            dc = AudioClip.Create("dc", n, 1, n, false);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = 1f;
            dc.SetData(d, 0);
            return dc;
        }

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() { Active.Remove(this); if (src) src.Stop(); }

        void Update()
        {
            if (!car) return;
            player = car.isPlayer;
            var s = GraphicsOptions.Settings;
            float fx = s != null ? s.effectsVolume : 0.9f;
            var cam = Camera.main;
            float dist = cam ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
            // only the nearest voices play (the player always does)
            bool audible = player || (dist < 180f && Rank() < MaxVoices);
            if (Time.timeScale == 0f || !car.isActiveAndEnabled) audible = false;
            if (audible && !src.isPlaying) src.Play();
            else if (!audible && src.isPlaying) { src.Stop(); return; }
            if (!audible) return;
            src.spatialBlend = player ? 0.35f : 1f;
            var P = car.Physics ?? car.spec.physics;
            tRpm = car.Rpm;
            tThrottle = Mathf.Clamp01(car.controls.throttle);
            tVolume = fx * (player ? 0.55f : 0.45f) * (car.Wrecked ? 0f : 1f);
            tLimiter = car.Limiter ? 1f : 0f;
            tHorn = car.controls.horn ? fx : 0f;
            if (player)
            {
                float sl = Mathf.Max(car.RearSlide, car.FrontSlide * 0.8f, car.WheelSpin);
                tSlip = car.GroundedWheels > 0 && car.SpeedMs > 3f ? Mathf.Clamp01((sl - 0.25f) / 0.6f) : 0f;
                tWind = Mathf.Clamp01(car.SpeedMs / 90f);
                tNitro = car.NitroActive ? 1f : 0f;
            }
            else { tSlip = 0; tWind = 0; tNitro = 0; }
        }

        int Rank()
        {
            var cam = Camera.main;
            if (!cam) return 0;
            float d = (cam.transform.position - transform.position).sqrMagnitude;
            int r = 0;
            foreach (var a in Active) if (a != this && a && !a.player && (cam.transform.position - a.transform.position).sqrMagnitude < d) r++;
            return r;
        }

        float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed / 4294967296f) * 2f - 1f; }

        // Chamberlin state-variable filter step; returns (low, band)
        static void Svf(float x, float f, float q, ref float low, ref float band)
        {
            low += f * band;
            float high = x - low - q * band;
            band += f * high;
        }

        static float Saw(double p) => (float)(2.0 * (p - System.Math.Floor(p)) - 1.0);
        static float Sq(double p) => (p - System.Math.Floor(p)) < 0.5 ? 1f : -1f;
        static float Tri(double p) { float f = (float)(p - System.Math.Floor(p)); return 4f * Mathf.Abs(f - 0.5f) - 1f; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float rate = sr;
            float kp = 1f - Mathf.Exp(-1f / (0.03f * rate)), kv = 1f - Mathf.Exp(-1f / (0.05f * rate));
            float trpm = tRpm, tthr = tThrottle, tvol = tVolume, tsl = tSlip, twi = tWind, tni = tNitro; bool lim = tLimiter > 0.5f;
            for (int i = 0; i < data.Length; i += channels)
            {
                rpm += (trpm - rpm) * kp; thr += (tthr - thr) * kv; vol += (tvol - vol) * kv;
                slip += (tsl - slip) * kv; wind += (twi - wind) * kv * 0.5f; nitro += (tni - nitro) * kv;
                float f = rpm / 60f * (cylinders / 2f) * 0.5f * character;
                double inc = f / rate;
                p1 += inc; p2 += inc * 1.5; p3 += inc * 2.01; p4 += inc * 0.5; pam += inc * 0.5;
                float n = Noise();
                Svf(n, 2f * Mathf.Sin(Mathf.PI * Mathf.Min(f * 3f, 5000f) / rate), 0.5f, ref nLow, ref nBand);
                float mix = 0.5f * Saw(p1) + 0.28f * Sq(p2) + 0.16f * Saw(p3) + 0.4f * Tri(p4) + 0.12f * nBand;
                float amDepth = 0.32f - Mathf.Min(0.25f, rpm / 30000f) + (1f - thr) * 0.08f;
                float g = 0.5f + amDepth * Sq(pam);
                float x = (float)System.Math.Tanh(mix * g * 2.6f);
                float cutoff = Mathf.Min(5500f, 350f + thr * 2600f + rpm * 0.22f);
                Svf(x, 2f * Mathf.Sin(Mathf.PI * cutoff / rate), 0.35f, ref lpLow, ref lpBand);
                float engine = lpLow;
                pturbo += (1800.0 + rpm * 0.5) / rate;
                float turbo = Mathf.Sin((float)(pturbo * 2.0 * System.Math.PI)) * thr * Mathf.Min(1f, rpm / 7000f) * 0.025f;
                float og = 0.28f + thr * 0.52f;
                if (lim) og *= 0.6f + 0.4f * (0.5f + 0.5f * Noise());
                float o = (engine * og + turbo) * vol;
                // horn: a two-tone electric pair (major third), driven through a soft clip
                horn += (tHorn - horn) * kv * 4f;
                if (horn > 0.001f)
                {
                    ph1 += 415.0 / rate; ph2 += 523.0 / rate;
                    o += (float)System.Math.Tanh((Saw(ph1) + Saw(ph2) + 0.4f * Sq(ph1)) * 1.4f) * 0.3f * horn;
                }
                if (player)
                {
                    // tyres: band-passed noise that wobbles; wind: low-passed noise; nitro hiss
                    float tf = 1100f + slip * 700f;
                    Svf(Noise(), 2f * Mathf.Sin(Mathf.PI * tf / rate), 0.25f, ref tLow, ref tBand);
                    wLow += (Noise() - wLow) * (2f * Mathf.PI * (400f + wind * 1600f) / rate);
                    Svf(Noise(), 2f * Mathf.Sin(Mathf.PI * 900f / rate), 0.8f, ref nzLow, ref nzBand);
                    o += (tBand * slip * 0.5f + wLow * wind * wind * 0.5f + nzBand * nitro * 0.25f) * (tvol / 0.55f) * 0.9f;
                }
                for (int c = 0; c < channels; c++) data[i + c] *= o;
            }
        }

        // ---------------------------------------------------------------- one-shots
        public enum Sfx { Crash, Backfire, Nitro, Beep, BeepHigh, Click }
        static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();

        public static void PlayOneShot(Sfx kind, Vector3 at, float volume = 1f, bool flat = false)
        {
            var s = GraphicsOptions.Settings;
            float fx = s != null ? s.effectsVolume : 0.9f;
            var clip = Clip(kind);
            var go = new GameObject("Sfx " + kind);
            go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.volume = volume * fx; a.spatialBlend = flat ? 0f : 1f;
            a.minDistance = 5f; a.maxDistance = 300f; a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.ignoreListenerPause = flat;
            a.Play();
            Destroy(go, clip.length + 0.1f);
        }

        static AudioClip Clip(Sfx kind)
        {
            if (clips.TryGetValue(kind, out var c) && c) return c;
            int rate = AudioSettings.outputSampleRate;
            float dur = kind switch { Sfx.Crash => 0.9f, Sfx.Backfire => 0.25f, Sfx.Nitro => 0.6f, Sfx.BeepHigh => 0.7f, Sfx.Beep => 0.3f, _ => 0.06f };
            int n = Mathf.CeilToInt(dur * rate);
            var d = new float[n];
            var rnd = new System.Random((int)kind + 5);
            float low = 0, band = 0, low2 = 0, band2 = 0; double ph = 0, ph2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate, u = t / dur;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                float v = 0f;
                switch (kind)
                {
                    case Sfx.Crash:
                        Svf(noise, 2f * Mathf.Sin(Mathf.PI * 1400f / rate), 0.6f, ref low, ref band);
                        ph += (70.0 - 35.0 * u) / rate;
                        Svf(noise, 2f * Mathf.Sin(Mathf.PI * 3500f / rate), 0.25f, ref low2, ref band2);
                        v = low * Mathf.Exp(-t * 6f) * 0.9f + Mathf.Sin((float)(ph * 6.2832)) * Mathf.Exp(-t * 9f) * 0.6f + band2 * Mathf.Exp(-t * 5f) * 0.25f;
                        break;
                    case Sfx.Backfire:
                        Svf(noise, 2f * Mathf.Sin(Mathf.PI * 900f / rate), 0.7f, ref low, ref band);
                        ph += (90.0 - 50.0 * u) / rate;
                        v = low * Mathf.Exp(-t * 30f) * 1.2f + Sq(ph) * Mathf.Exp(-t * 25f) * 0.25f;
                        if (t > 0.1f) v += low * Mathf.Exp(-(t - 0.1f) * 40f) * 0.7f;
                        break;
                    case Sfx.Nitro:
                        Svf(noise, 2f * Mathf.Sin(Mathf.PI * Mathf.Lerp(400f, 2400f, u) / rate), 0.5f, ref low, ref band);
                        v = band * Mathf.Exp(-t * 4f) * 0.8f;
                        break;
                    case Sfx.Beep: case Sfx.BeepHigh:
                        float f = kind == Sfx.BeepHigh ? 880f : 440f;
                        ph += f / rate;
                        v = (Sq(ph) * 0.12f + Mathf.Sin((float)(ph * 2.0 * 6.2832)) * 0.08f) * Mathf.Min(1f, t * 100f) * Mathf.Exp(-u * 3f) * 2.5f;
                        break;
                    default:
                        ph += Mathf.Lerp(1200f, 800f, u) / rate;
                        v = Tri(ph) * (1f - u) * 0.3f;
                        break;
                }
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            c = AudioClip.Create(kind.ToString(), n, 1, rate, false);
            c.SetData(d, 0);
            clips[kind] = c;
            return c;
        }
    }
}
