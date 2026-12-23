using BurningTires.Core;
using BurningTires.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BurningTires.World
{
    // A 24-hour time of day (port of Atmosphere.js): blends lighting keyframes for the sun and
    // moon, the procedural sky, trilight ambient, fog, exposure and bloom, and drives the city's
    // lights from it: lit windows, street-lamp heads, light pools, real spot lights on the lamps
    // nearest the camera (Forward+), signs, stars and wet-looking roads at night.
    public class DayNight : MonoBehaviour
    {
        public static DayNight Instance { get; private set; }

        public Light sun;
        public Volume volume;
        public Material starMaterial;
        [Tooltip("Real lamp lights placed on the lamps nearest the camera.")]
        public int maxLampLights = 24;

        public struct Look
        {
            public float elevation, azimuth, turbidity, sunIntensity, hemiIntensity, exposure, fogDensity;
            public float windows, lamps, pools, signs, roadWet, stars;
            public Color sunColor, hemiSky, hemiGround, fog, skyTint, zenith, horizon;
            public float bloomStrength, bloomThreshold;
            public bool night;
            public float nightK; // 0 day .. 1 night, blended (everything that differs by night fades with it)

            public static Look Lerp(Look a, Look b, float t)
            {
                Look o = a;
                o.elevation = Mathf.Lerp(a.elevation, b.elevation, t);
                o.azimuth = Mathf.LerpAngle(a.azimuth, b.azimuth, t);
                o.turbidity = Mathf.Lerp(a.turbidity, b.turbidity, t);
                o.sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
                o.hemiIntensity = Mathf.Lerp(a.hemiIntensity, b.hemiIntensity, t);
                o.exposure = Mathf.Lerp(a.exposure, b.exposure, t);
                o.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t);
                o.windows = Mathf.Lerp(a.windows, b.windows, t);
                o.lamps = Mathf.Lerp(a.lamps, b.lamps, t);
                o.pools = Mathf.Lerp(a.pools, b.pools, t);
                o.signs = Mathf.Lerp(a.signs, b.signs, t);
                o.roadWet = Mathf.Lerp(a.roadWet, b.roadWet, t);
                o.stars = Mathf.Lerp(a.stars, b.stars, t);
                o.sunColor = Color.Lerp(a.sunColor, b.sunColor, t);
                o.hemiSky = Color.Lerp(a.hemiSky, b.hemiSky, t);
                o.hemiGround = Color.Lerp(a.hemiGround, b.hemiGround, t);
                o.fog = Color.Lerp(a.fog, b.fog, t);
                o.skyTint = Color.Lerp(a.skyTint, b.skyTint, t); o.zenith = Color.Lerp(a.zenith, b.zenith, t); o.horizon = Color.Lerp(a.horizon, b.horizon, t);
                o.bloomStrength = Mathf.Lerp(a.bloomStrength, b.bloomStrength, t);
                o.bloomThreshold = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, t);
                o.night = t < 0.5f ? a.night : b.night;
                o.nightK = Mathf.Lerp(a.night ? 1f : 0f, b.night ? 1f : 0f, t);
                return o;
            }
        }

        static Color Hex(uint h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        static Color Lin(float r, float g, float b) => new Color(r, g, b);

        static Look Day => new Look
        {
            elevation = 48, azimuth = 150, turbidity = 5, sunColor = Hex(0xfff2e0), sunIntensity = 3.2f, hemiSky = Hex(0xbcd4ff), hemiGround = Hex(0x4a4436),
            hemiIntensity = 0.7f, exposure = 0.55f, fog = Hex(0xb6c6d8), fogDensity = 0.0011f, windows = 0, lamps = 0, pools = 0, signs = 0.25f,
            bloomStrength = 0.12f, bloomThreshold = 2f, roadWet = 0, stars = 0, skyTint = new Color(0.46f, 0.52f, 0.62f), zenith = Lin(0.085f, 0.215f, 0.52f), horizon = Lin(0.5f, 0.66f, 0.86f),
        };
        static Look Sunset => new Look
        {
            elevation = 3.5f, azimuth = 245, turbidity = 9, sunColor = Hex(0xff9a55), sunIntensity = 2.8f, hemiSky = Hex(0x8fa0d0), hemiGround = Hex(0x3d2a20),
            hemiIntensity = 0.55f, exposure = 0.62f, fog = Hex(0xc99a7c), fogDensity = 0.0014f, windows = 0.9f, lamps = 3, pools = 0.3f, signs = 0.8f,
            bloomStrength = 0.42f, bloomThreshold = 0.93f, roadWet = 0.1f, stars = 0, skyTint = new Color(0.55f, 0.45f, 0.42f), zenith = Lin(0.1f, 0.13f, 0.29f), horizon = Lin(0.86f, 0.43f, 0.2f),
        };
        static Look Night => new Look
        {
            // a moonlit sky over a lit city: the sky glows with the city's light, so streets and
            // cars stay readable (night is dark, not black)
            elevation = 38, azimuth = 70, turbidity = 2, sunColor = Hex(0xa8bcff), sunIntensity = 0.9f, hemiSky = Hex(0x4a5d8c), hemiGround = Hex(0x33281c),
            hemiIntensity = 0.78f, exposure = 1.22f, fog = Hex(0x18203a), fogDensity = 0.0017f, windows = 1.15f, lamps = 7, pools = 1, signs = 1.8f,
            bloomStrength = 0.7f, bloomThreshold = 0.86f, roadWet = 0.45f, stars = 1, night = true, skyTint = new Color(0.25f, 0.3f, 0.45f), zenith = Lin(0.004f, 0.0065f, 0.016f), horizon = Lin(0.017f, 0.022f, 0.045f),
        };
        static Look Dawn => new Look
        {
            elevation = 4, azimuth = 95, turbidity = 7, sunColor = Hex(0xffb48a), sunIntensity = 2.2f, hemiSky = Hex(0x9aa8d8), hemiGround = Hex(0x2e2620),
            hemiIntensity = 0.5f, exposure = 0.66f, fog = Hex(0xb8a6a8), fogDensity = 0.0015f, windows = 0.7f, lamps = 2, pools = 0.25f, signs = 0.7f,
            bloomStrength = 0.36f, bloomThreshold = 1f, roadWet = 0.15f, stars = 0, skyTint = new Color(0.5f, 0.48f, 0.55f), zenith = Lin(0.11f, 0.15f, 0.33f), horizon = Lin(0.72f, 0.44f, 0.32f),
        };

        static Look With(Look l, System.Func<Look, Look> f) => f(l);

        // [hour, look]
        static readonly (float h, Look l)[] Keys =
        {
            (0f, Night),
            (5.2f, With(Night, l => { l.exposure = 1.15f; return l; })),
            (5.9f, With(Dawn, l => { l.elevation = -1.5f; l.sunIntensity = 0.6f; l.exposure = 0.9f; l.windows = 1.0f; l.lamps = 5; l.pools = 0.8f; l.stars = 0.3f; return l; })),
            (6.6f, Dawn),
            (8.5f, With(Day, l => { l.elevation = 22; l.azimuth = 115; l.exposure = 0.58f; l.sunColor = Hex(0xfff0d8); return l; })),
            (12.5f, With(Day, l => { l.elevation = 55; l.azimuth = 175; return l; })),
            (16.5f, With(Day, l => { l.elevation = 26; l.azimuth = 225; l.sunColor = Hex(0xffe8c8); return l; })),
            (18.4f, Sunset),
            (19.1f, With(Sunset, l => { l.elevation = -1.5f; l.sunIntensity = 0.7f; l.exposure = 0.9f; l.windows = 1.2f; l.lamps = 5.5f; l.pools = 0.8f; l.signs = 1.4f; l.stars = 0.3f; return l; })),
            (19.8f, With(Night, l => { l.exposure = 1.25f; return l; })),
            (24f, Night),
        };

        public static Look At(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            int i = 0;
            while (i < Keys.Length - 2 && h >= Keys[i + 1].h) i++;
            float t = Mathf.InverseLerp(Keys[i].h, Keys[i + 1].h, h);
            var a = Keys[i].l; var b = Keys[i + 1].l;
            var o = Look.Lerp(a, b, t);
            o.nightK = Mathf.Lerp(a.night ? 1f : 0f, b.night ? 1f : 0f, Mathf.SmoothStep(0f, 1f, t));
            // the sun and the moon do not slide into each other: one fades out, the light swaps at
            // the midpoint while it is dark, and the other fades in
            if (a.night != b.night)
            {
                var src = (t < 0.5f) ? a : b;
                o.elevation = src.elevation; o.azimuth = src.azimuth; o.night = src.night;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Abs(t - 0.5f) * 2f);
                o.sunIntensity = src.sunIntensity * w;
                o.sunColor = src.sunColor;
            }
            else o.nightK = a.night ? 1f : 0f;
            return o;
        }

        Material sky;
        CityWorld world;
        ColorAdjustments colour; Bloom bloom; float baseExposure = 0.35f;
        Color[] facadeBase; Color lampGlowBase, poolBase; Color[] signBase;
        float asphaltSmooth;
        Light[] lampLights, bounceLights;
        Renderer stars;
        MaterialPropertyBlock starBlock;
        float lampTimer, envHour = -100f, envCloud;
        public Look Current { get; private set; }
        public float Hour { get; private set; } = 14f;

        void Awake() => Instance = this;

        void Start()
        {
            world = CityWorld.Instance;
            sky = RenderSettings.skybox ? new Material(RenderSettings.skybox) : null;
            if (sky) RenderSettings.skybox = sky;
            if (volume && volume.profile)
            {
                volume.profile.TryGet(out colour);
                volume.profile.TryGet(out bloom);
                if (colour) baseExposure = colour.postExposure.value;
            }
            if (world)
            {
                if (world.facades != null) { facadeBase = new Color[world.facades.Length]; for (int i = 0; i < facadeBase.Length; i++) facadeBase[i] = world.facades[i] && world.facades[i].HasProperty("_EmissionColor") ? world.facades[i].GetColor("_EmissionColor") : Color.white; }
                if (world.lampGlow) lampGlowBase = world.lampGlow.GetColor("_EmissionColor");
                if (world.lampPool) poolBase = new Color(1f, 0.82f, 0.58f, 1f);
                if (world.signs != null) { signBase = new Color[world.signs.Length]; for (int i = 0; i < signBase.Length; i++) signBase[i] = world.signs[i].GetColor("_EmissionColor"); }
                if (world.asphalt) asphaltSmooth = world.asphalt.GetFloat("_GlossMapScale");
            }
            // pooled spot lights for the nearest lamps
            int n = Application.isMobilePlatform ? Mathf.Min(maxLampLights, 8) : maxLampLights;
            lampLights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Lamp Light " + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 136f; l.innerSpotAngle = 70f;
                l.range = 32f;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                go.SetActive(false);
                lampLights[i] = l;
            }
            // fake bounce: light from each lamp's pool reflected off the road lights the sides of
            // cars, kerbs and walls (part of the Light Bouncing option)
            bounceLights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Lamp Bounce " + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 15f;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                go.SetActive(false);
                bounceLights[i] = l;
            }
            BuildStars();
            Apply(GameManager.Instance ? GameManager.Instance.Hour : Hour, true);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            Apply(gm ? gm.Hour : Hour, false);
        }

        public void Apply(float hour, bool force)
        {
            Hour = hour;
            var T = At(hour); var we = Weather.Instance; if (we) T = we.Mix(T);
            Current = T;
            // sun or moon; the shadow-casting light stays above the horizon
            float el = Mathf.Max(T.elevation, 4.5f);
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(el, T.azimuth + 180f, 0f);
                sun.color = T.sunColor;
                // fade the light as the sun or moon reaches the horizon
                float horizon = Mathf.Clamp01((T.elevation + 2f) / 6f);
                sun.intensity = T.sunIntensity * 0.66f * (T.night ? 1f : horizon);
                sun.shadowStrength = Mathf.Lerp(0.92f, 0.6f, T.nightK) * (we ? 1f - 0.45f * Mathf.InverseLerp(0.6f, 1f, we.Cloud) : 1f);
            }
            if (sky)
            {
                // the sky keeps its own colours (linear); the sun's glow dies away below the horizon
                float dusk = Mathf.Clamp01((T.elevation + 3f) / 6f), hid = we ? Mathf.InverseLerp(0.55f, 1f, we.Cloud) : 0f; var sc = T.sunColor.linear; var amb0 = Color.Lerp(T.horizon, T.zenith, 0.35f); float sunUp = T.night ? 0.05f : Mathf.Lerp(0.12f, 1.05f, Mathf.Clamp01((T.elevation + 2f) / 24f));
                sky.SetVector("_Zenith", T.zenith); sky.SetVector("_Horizon", T.horizon); sky.SetVector("_Ground", Color.Lerp(T.horizon, T.hemiGround.linear * 0.8f, 0.5f) * 0.8f); sky.SetVector("_SunColor", sc);
                float a = T.azimuth * Mathf.Deg2Rad, e = Mathf.Max(T.elevation, T.night ? 4.5f : -4f) * Mathf.Deg2Rad; sky.SetVector("_SunDir", new Vector4(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e), 0));
                sky.SetVector("_Disc", T.night ? new Vector4(0.016f, 0.55f, 0.1f * (1f - hid), 1) : new Vector4(0.0135f, 22f * dusk, dusk * (1f - hid), 0)); sky.SetVector("_CloudLit", Color.Lerp(amb0, sc, 0.55f) * (T.night ? 0.06f : 1f) * sunUp * (T.night ? 1f : 1f) + amb0 * 0.55f); sky.SetVector("_CloudShade", amb0 * (T.night ? 1.3f : 0.72f));
                // for water on settings without reflections: it works the sky's out by itself
                Shader.SetGlobalVector("_BTSkyLow", T.horizon); Shader.SetGlobalVector("_BTSkyHigh", Color.Lerp(T.zenith, sky.GetVector("_CloudLit"), we ? we.Cloud * 0.55f : 0.2f));
                if (we) { sky.SetVector("_Cover", new Vector4(we.Cloud, we.now.y, we.flash, we.now.w)); sky.SetVector("_Wind", we.Wind); }
            }
            var indoor = Showroom.Active;
            if (sun) sun.enabled = !indoor;
            RenderSettings.fog = !indoor;
            if (indoor) { ApplyIndoor(indoor, force); return; }
            float amb = T.hemiIntensity * Mathf.Lerp(1.75f, 1.35f, T.nightK);
            RenderSettings.ambientSkyColor = T.hemiSky * amb;
            RenderSettings.ambientEquatorColor = Color.Lerp(T.hemiSky, T.fog, 0.5f) * amb * 0.85f;
            RenderSettings.ambientGroundColor = T.hemiGround * amb;
            // the sky's share of reflections (outside the following probe, and "Sky only"): re-made
            // from the current sky now and then, and dimmed at night
            float dayRefl = T.night ? 0.425f : Mathf.Lerp(0.3f, 1f, Mathf.Clamp01((T.elevation + 4f) / 14f));
            RenderSettings.reflectionIntensity = Mathf.Lerp(dayRefl, 0.12f, T.nightK);
            // small, frequent steps (about every 1.5 s) so the ambient light never visibly jumps
            float cloud = Weather.Instance ? Weather.Instance.Cloud : 0f;
            if (force || Mathf.Abs(Mathf.DeltaAngle(hour * 15f, envHour * 15f)) > 0.05f * 15f || Mathf.Abs(cloud - envCloud) > 0.05f)
            {
                envCloud = cloud;
                envHour = hour;
                DynamicGI.UpdateEnvironment();
            }
            RenderSettings.fogColor = T.fog;
            // exponential fog (the hills around the city stay visible as haze); the looks' values
            // were tuned for exponential-squared at city distances
            RenderSettings.fogDensity = T.fogDensity * 0.19f;
            if (colour) colour.postExposure.Override(baseExposure + Mathf.Log(T.exposure / 0.55f, 2f) * 0.9f);
            if (bloom)
            {
                float baseI = GraphicsOptions.BloomBase;
                bloom.intensity.Override(baseI * (0.4f + T.bloomStrength));
                bloom.threshold.Override(0.55f + 0.275f * T.bloomThreshold);
            }
            // city lights
            if (world)
            {
                if (world.facades != null && facadeBase != null)
                    for (int i = 0; i < world.facades.Length; i++) if (world.facades[i]) world.facades[i].SetColor("_EmissionColor", facadeBase[i] * T.windows);
                if (world.lampGlow) world.lampGlow.SetColor("_EmissionColor", lampGlowBase * (0.15f + T.lamps * 1.6f));
                if (world.lampPool) world.lampPool.SetColor("_BaseColor", poolBase * (T.pools * 0.55f));
                if (world.signs != null && signBase != null)
                    for (int i = 0; i < world.signs.Length; i++) world.signs[i].SetColor("_EmissionColor", signBase[i] * T.signs);
                if (world.asphalt) world.asphalt.SetFloat("_GlossMapScale", Mathf.Min(1f, asphaltSmooth * (1f + T.roadWet * 0.9f)));
            }
            if (stars)
            {
                stars.enabled = T.stars > 0.01f;
                if (stars.enabled)
                {
                    starBlock.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1f) * T.stars);
                    stars.SetPropertyBlock(starBlock);
                    var cam = Camera.main;
                    if (cam)
                    {
                        // just inside the far plane, so the city in front hides them
                        stars.transform.position = cam.transform.position;
                        stars.transform.localScale = Vector3.one * (cam.farClipPlane * 0.9f / 3000f);
                    }
                }
            }
            lampTimer -= Time.deltaTime;
            if (force || lampTimer <= 0f) { lampTimer = 0.25f; PlaceLampLights(T); }
            else UpdateLampIntensity(T);
        }

        // inside a showroom the time of day stops mattering: the room's own light and exposure
        void ApplyIndoor(Showroom r, bool force)
        {
            RenderSettings.ambientSkyColor = r.ambient;
            RenderSettings.ambientEquatorColor = r.ambient * 0.8f;
            RenderSettings.ambientGroundColor = r.ambient * 0.5f;
            RenderSettings.reflectionIntensity = 1f;
            if (colour) colour.postExposure.Override(baseExposure + r.exposure);
            if (bloom) { bloom.intensity.Override(GraphicsOptions.BloomBase * 0.5f); bloom.threshold.Override(1f); }
            if (stars) stars.enabled = false;
            foreach (var l in lampLights) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
            foreach (var l in bounceLights) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
            if (world && world.signs != null && signBase != null)
                for (int i = 0; i < world.signs.Length; i++) world.signs[i].SetColor("_EmissionColor", signBase[i] * 1.4f);
            lampTimer = 0f;
        }

        // the real lights go on the lamps nearest the camera; the rest glow with their pools
        readonly System.Collections.Generic.List<(float d, int i)> near = new System.Collections.Generic.List<(float, int)>();
        void PlaceLampLights(Look T)
        {
            if (lampLights == null) return;
            bool on = T.lamps > 0.02f && world && world.lampSpots != null;
            if (!on)
            {
                foreach (var l in lampLights) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
                foreach (var l in bounceLights) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
                return;
            }
            var cam = Camera.main;
            if (!cam) return;
            Vector3 c = cam.transform.position + cam.transform.forward * 30f;
            near.Clear();
            var spots = world.lampSpots;
            for (int i = 0; i < spots.Length; i++)
            {
                float dx = spots[i].x - c.x, dz = spots[i].z - c.z;
                float d = dx * dx + dz * dz;
                if (d < 160f * 160f) near.Add((d, i));
            }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            for (int k = 0; k < lampLights.Length; k++)
            {
                var l = lampLights[k]; var bl = bounceLights[k];
                bool bounce = k < near.Count && k < GraphicsOptions.BounceLamps;
                if (bl.gameObject.activeSelf != bounce) bl.gameObject.SetActive(bounce);
                if (k >= near.Count) { if (l.gameObject.activeSelf) l.gameObject.SetActive(false); continue; }
                var s = spots[near[k].i];
                l.transform.SetPositionAndRotation(new Vector3(s.x, s.y - 0.25f, s.z), Quaternion.Euler(90f, 0f, 0f));
                bl.transform.position = new Vector3(s.x, s.y - 7.2f, s.z);
                if (!l.gameObject.activeSelf) l.gameObject.SetActive(true);
            }
            UpdateLampIntensity(T);
        }

        void UpdateLampIntensity(Look T)
        {
            if (lampLights == null) return;
            var col = new Color(1f, 0.82f, 0.6f);
            foreach (var l in lampLights)
            {
                if (!l.gameObject.activeSelf) continue;
                l.color = col;
                l.intensity = T.lamps * 10f;
            }
            // the road's warm, dimmer reflection of the lamp
            var bounceCol = new Color(1f, 0.78f, 0.55f);
            foreach (var l in bounceLights)
            {
                if (!l.gameObject.activeSelf) continue;
                l.color = bounceCol;
                l.intensity = T.lamps * 0.85f * GraphicsOptions.BounceLampGain;
            }
        }

        // a dome of point stars and the moon, drawn behind everything (additive, no depth write)
        void BuildStars()
        {
            if (!starMaterial) return;
            var rnd = new System.Random(7);
            const int N = 1400;
            var v = new Vector3[N * 4 + 4]; var uv = new Vector2[v.Length]; var col = new Color[v.Length]; var tri = new int[(N + 1) * 6];
            void Quad(int q, Vector3 dir, float size, float bright)
            {
                var p = dir * 3000f;
                var right = Vector3.Cross(dir, Vector3.up).normalized; if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(right, dir).normalized;
                int b = q * 4;
                v[b] = p + (-right - up) * size; v[b + 1] = p + (-right + up) * size; v[b + 2] = p + (right + up) * size; v[b + 3] = p + (right - up) * size;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(0, 1); uv[b + 2] = new Vector2(1, 1); uv[b + 3] = new Vector2(1, 0);
                var c = new Color(bright, bright, bright * (0.9f + 0.2f * (float)rnd.NextDouble()), 1f);
                for (int k = 0; k < 4; k++) col[b + k] = c;
                int t = q * 6;
                tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 2; tri[t + 3] = b; tri[t + 4] = b + 2; tri[t + 5] = b + 3;
            }
            for (int i = 0; i < N; i++)
            {
                // upper hemisphere, denser towards the zenith
                float y = Mathf.Pow((float)rnd.NextDouble(), 0.7f) * 0.95f + 0.05f;
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - y * y);
                float b = Mathf.Pow((float)rnd.NextDouble(), 3f);
                Quad(i, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 3.5f + b * 6f, 0.25f + b * 1.6f);
            }
            // the moon, opposite the night key light's azimuth
            Quad(N, Quaternion.Euler(-38f, 70f, 0f) * Vector3.forward, 60f, 3f);
            var mesh = new Mesh { name = "Stars", vertices = v, uv = uv, colors = col, triangles = tri };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 7000f);
            var go = new GameObject("Stars");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            stars = go.AddComponent<MeshRenderer>();
            stars.sharedMaterial = starMaterial;
            stars.shadowCastingMode = ShadowCastingMode.Off;
            stars.receiveShadows = false;
            starBlock = new MaterialPropertyBlock();
        }
    }
}
