using BurningTires.Core;
using BurningTires.Game;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.World
{
    // The weather: drifting clouds, dull days, showers and storms. It eases from one state to the
    // next, wets the world while it rains and lets it dry again afterwards. DayNight mixes it into
    // the light (Apply), the shaders read _BTWeather, tyres lose a little grip and throw up spray.
    public class Weather : MonoBehaviour
    {
        public static Weather Instance { get; private set; }
        public Material dropMaterial, splashMaterial;
        public enum Kind { Clear, Fair, Cloudy, Overcast, Rain, Storm }
        // cloud cover, darkness of the cloud, rain, haze
        static readonly Vector4[] States = { new Vector4(0.16f, 0f, 0f, 0f), new Vector4(0.42f, 0f, 0f, 0f), new Vector4(0.66f, 0.12f, 0f, 0.1f), new Vector4(0.95f, 0.4f, 0f, 0.35f), new Vector4(1f, 0.65f, 0.6f, 0.6f), new Vector4(1f, 0.95f, 1f, 0.75f) };
        static readonly float[] Chance = { 0.27f, 0.33f, 0.18f, 0.07f, 0.12f, 0.03f };

        public Kind kind = Kind.Fair; public Vector4 now = States[1]; public float wet, flash; Vector2 wind; float left = 90f, nextFlash = 5f, thunder = -1f, cover, coverTimer; bool fixedKind;
        public float Cloud => now.x; public float Rain => now.z; public static float Wet => Instance ? Instance.wet : 0f; public static float RainNow => Instance ? Instance.now.z : 0f;
        public Vector4 Wind => new Vector4(wind.x, wind.y, wind.x * 2.3f + 0.31f, wind.y * 1.9f + 0.17f);
        static readonly int Id = Shader.PropertyToID("_BTWeather");
        ParticleSystem drops, splash; AudioSource sound; AudioLowPassFilter muffle;

        void Awake()
        {
            Instance = this; wind = new Vector2(Random.value, Random.value); var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-bt-weather"); if (i >= 0 && i < a.Length - 1 && System.Enum.TryParse<Kind>(a[i + 1], true, out var k)) { fixedKind = true; kind = k; now = States[(int)k]; wet = now.z > 0f ? 1f : 0f; }
            Shader.SetGlobalVector(Id, new Vector4(wet, now.z, 0, 0));
        }

        // this weather from now on, at once (artwork)
        public void Hold(Kind k) { fixedKind = true; kind = k; now = States[(int)k]; wet = now.z > 0f ? 1f : 0f; }

        void Start()
        {
            drops = Make("Rain", dropMaterial, 5000, ParticleSystemRenderMode.Stretch); var r = drops.GetComponent<ParticleSystemRenderer>(); r.velocityScale = 0.028f; r.lengthScale = 1f; splash = Make("Splashes", splashMaterial, 900, ParticleSystemRenderMode.HorizontalBillboard);
            var s = splash.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.15f), new Keyframe(1, 1f))); var c = splash.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); c.color = g;
            sound = gameObject.AddComponent<AudioSource>(); sound.clip = Noise(); sound.loop = true; sound.spatialBlend = 0f; sound.volume = 0f; sound.playOnAwake = false; muffle = gameObject.AddComponent<AudioLowPassFilter>(); muffle.cutoffFrequency = 9000f;
        }

        ParticleSystem Make(string n, Material m, int max, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var q = p.main; q.simulationSpace = ParticleSystemSimulationSpace.World; q.maxParticles = max; q.playOnAwake = false; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 2f; p.Play(); return p;
        }

        // ten seconds of rain: hiss with single drops in it
        static AudioClip Noise()
        {
            const int sr = 22050, n = sr * 5; var d = new float[n]; var r = new System.Random(4); float lo = 0, b = 0; for (int i = 0; i < n; i++) { float w = (float)r.NextDouble() * 2f - 1f; lo += (w - lo) * 0.45f; b += (lo - b) * 0.03f; d[i] = (lo - b) * 0.42f; }
            for (int k = 0; k < 900; k++) { int at = r.Next(n - 400); float f = 1500f + (float)r.NextDouble() * 3200f, a = 0.05f + 0.16f * (float)r.NextDouble(); for (int i = 0; i < 260; i++) d[at + i] += Mathf.Sin(i * f / sr * 6.2832f) * a * Mathf.Exp(-i / 45f); }
            for (int i = 0; i < 2000; i++) { float t = i / 2000f; d[i] = d[i] * t + d[n - 2000 + i] * (1f - t); } var c = AudioClip.Create("Rain", n - 2000, 1, sr, false); var o = new float[n - 2000]; System.Array.Copy(d, o, n - 2000); c.SetData(o, 0); return c;
        }

        void Pick()
        {
            float u = Random.value; int k = 0; while (k < 5 && u > Chance[k]) u -= Chance[k++]; int level = GraphicsOptions.Settings != null ? GraphicsOptions.Settings.weather : 2; if (level < 0 && k > 3) k = 2;
            // no storm out of a blue sky
            if (k >= 4 && (int)kind < 2) k = 3; kind = (Kind)k; left = Random.Range(110f, 260f) * (k >= 4 ? 0.8f : 1f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; int level = GraphicsOptions.Settings != null ? GraphicsOptions.Settings.weather : 2; if (!fixedKind) { left -= dt; if (left <= 0f || level < 0 && kind >= Kind.Rain) Pick(); }
            var to = States[(int)kind]; float k = dt / 28f; now = new Vector4(Mathf.MoveTowards(now.x, to.x, k), Mathf.MoveTowards(now.y, to.y, k), Mathf.MoveTowards(now.z, to.x > now.x + 0.12f ? 0f : to.z, k), Mathf.MoveTowards(now.w, to.w, k)); wind += new Vector2(0.0011f, 0.0006f) * dt * (1f + now.y * 2f);
            wet = Mathf.MoveTowards(wet, now.z > 0.02f ? 1f : 0f, now.z > 0.02f ? dt * now.z / 40f : dt / 150f); bool indoor = Showroom.Active; Shader.SetGlobalVector(Id, indoor ? Vector4.zero : new Vector4(wet, now.z, 0, 0));
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f); if (now.y > 0.85f && now.z > 0.8f) { nextFlash -= dt; if (nextFlash <= 0f) { flash = Random.Range(0.7f, 1.3f); nextFlash = Random.value < 0.35f ? 0.16f : Random.Range(6f, 20f); thunder = Random.Range(0.6f, 3.5f); } }
            if (thunder > 0f) { thunder -= dt; if (thunder <= 0f) Thunder(); }
            foreach (var v in VehicleController.All) if (v) v.WetGrip = 1f - 0.1f * wet;
            var cam = Camera.main; if (!cam) return; var cp = cam.transform.position; coverTimer -= dt; if (coverTimer <= 0f) { coverTimer = 0.3f; cover = Physics.Raycast(cp + Vector3.up * 0.5f, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore) ? 1f : 0f; }
            float rain = indoor || level < 0 ? 0f : now.z, vol = GraphicsOptions.Settings != null ? GraphicsOptions.Settings.effectsVolume : 0.9f; float aim = rain * 0.5f * vol * (cover > 0.5f ? 0.55f : 1f); sound.volume = Mathf.MoveTowards(sound.volume, aim, dt * 0.6f); muffle.cutoffFrequency = Mathf.MoveTowards(muffle.cutoffFrequency, cover > 0.5f ? 1800f : 9000f, dt * 14000f); if (sound.volume > 0.001f && !sound.isPlaying) sound.Play(); else if (sound.volume <= 0.001f && sound.isPlaying) sound.Stop();
            if (rain < 0.02f) return;
            // drops fall in a box ahead of the camera's own movement; their colour follows the light
            var look = DayNight.Instance ? DayNight.Instance.Current : default; var vel = cam.velocity.sqrMagnitude < 9000f ? cam.velocity : Vector3.zero; float lum = Mathf.Lerp(0.5f, 0.16f, look.nightK); var tint = Color.Lerp(look.fog, Color.white, 0.35f) * lum; tint.a = 0.32f;
            float want = rain * (level switch { 0 => 700f, 1 => 1500f, 2 => 2800f, _ => 4200f }) * (Application.isMobilePlatform ? 0.5f : 1f), life = 0.62f, rate = want / life * dt; int n = Mathf.FloorToInt(rate) + (Random.value < rate % 1f ? 1 : 0); var fall = new Vector3(2.2f, -19f, 1.4f); var ahead = cam.transform.forward * 7f + vel * life * 0.55f;
            for (int i = 0; i < n; i++)
            {
                var p = cp + ahead + new Vector3(Random.Range(-17f, 17f), Random.Range(2f, 12f), Random.Range(-17f, 17f)); if (cover > 0.5f && (p - cp).sqrMagnitude < 90f) continue; drops.Emit(new ParticleSystem.EmitParams { position = p, velocity = fall * Random.Range(0.9f, 1.15f), startLifetime = life * Random.Range(0.8f, 1.1f), startSize = Random.Range(0.011f, 0.02f), startColor = tint }, 1);
            }
            tint.a = 0.5f; int rays = Mathf.CeilToInt((level + 2) * 2.5f * rain); for (int i = 0; i < rays; i++) { var p = cp + ahead * 0.8f + new Vector3(Random.Range(-14f, 14f), 9f, Random.Range(-14f, 14f)); if (!Physics.Raycast(p, Vector3.down, out var h, 30f, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < 0.6f) continue; for (int q = 0; q < 3; q++) { var o = new Vector3(Random.Range(-0.8f, 0.8f), 0.012f, Random.Range(-0.8f, 0.8f)); splash.Emit(new ParticleSystem.EmitParams { position = h.point + (h.rigidbody ? Vector3.up * 0.02f : o), velocity = Vector3.zero, startLifetime = Random.Range(0.16f, 0.3f), startSize = Random.Range(0.06f, 0.16f), startColor = tint }, 1); if (h.rigidbody) break; } }
        }

        AudioClip rumble;
        void Thunder()
        {
            if (!rumble) { const int sr = 22050, n = sr * 5; var d = new float[n]; var r = new System.Random(9); float a = 0, b = 0; for (int i = 0; i < n; i++) { float w = (float)r.NextDouble() * 2f - 1f, t = i / (float)sr; a += (w - a) * 0.035f; b += (a - b) * 0.05f; d[i] = (b * 9f + a * 2.2f * Mathf.Exp(-t * 3f)) * Mathf.Clamp01(t * 12f) * Mathf.Exp(-t * 0.95f) * (0.65f + 0.35f * Mathf.Sin(t * 5.1f + Mathf.Sin(t * 2.3f) * 2f)); } rumble = AudioClip.Create("Thunder", n, 1, sr, false); rumble.SetData(d, 0); }
            if (!Showroom.Active) sound.PlayOneShot(rumble, 1.4f);
        }

        // mixes the weather into the light of the hour
        public DayNight.Look Mix(DayNight.Look l)
        {
            float o = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.95f, now.x)), d = now.y, day = 1f - l.nightK; l.sunIntensity *= 1f - 0.86f * o; l.stars *= 1f - 0.95f * Mathf.InverseLerp(0.3f, 0.8f, now.x); l.hemiIntensity *= 1f + 0.25f * o - 0.22f * d;
            Color Gray(Color c, float k) { float g = c.r * 0.3f + c.g * 0.55f + c.b * 0.15f; return Color.Lerp(c, new Color(g * 0.97f, g, g * 1.04f, c.a), k); } l.hemiSky = Gray(l.hemiSky, 0.7f * o); l.fog = Gray(l.fog, 0.8f * o) * (1f - 0.28f * d); l.zenith = Color.Lerp(l.zenith, Gray(l.horizon, 1f) * 0.55f, 0.85f * o); l.horizon = Gray(l.horizon, 0.85f * o) * (1f - 0.35f * d * o);
            l.fogDensity *= 1f + 1.1f * now.w + 1.5f * now.z; l.exposure *= 1f + 0.12f * o * day; l.lamps = Mathf.Max(l.lamps, 3f * day * d * now.z); l.pools = Mathf.Max(l.pools, 0.25f * d * now.z); l.windows = Mathf.Max(l.windows, 0.55f * d); l.signs = Mathf.Max(l.signs, 0.7f * d); return l;
        }
    }
}
