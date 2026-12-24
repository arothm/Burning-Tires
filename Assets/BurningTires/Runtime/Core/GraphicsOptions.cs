using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BurningTires.Core
{
    public enum GraphicsPreset { Low, Medium, High, Ultra, Mobile, Custom }

    // One graphics option as the settings screen shows it: Low / Medium / High / Ultra pills,
    // plus Off for effects that can be switched off (stored as -1).
    public class GraphicsOption
    {
        public string name, help;
        public bool canBeOff, pcOnly;
        public Func<GameSettings, int> get;
        public Action<GameSettings, int> set;
        public Func<int, string> detail; // what a level means, shown beside the pills
        public static readonly string[] Levels = { "Low", "Medium", "High", "Ultra" };
    }

    // Every setting the player can change, saved as JSON next to the career. Presets fill the
    // graphics fields; changing one field makes the preset Custom.
    [Serializable]
    public class GameSettings
    {
        public const int CurrentVersion = 3;
        public int version; // 0 in files written before versions existed (JsonUtility keeps the initializer for missing fields)
        public GraphicsPreset preset = GraphicsPreset.High;
        // display
        public int resolution = 1;            // 0 720p, 1 1080p, 2 1440p, 3 4K
        public int displayMode = 1;           // 0 windowed, 1 borderless, 2 fullscreen
        public int renderScale = 100;         // 50..100 %, upscaled with FSR 1 below 100
        public bool vsync;
        // graphics: 0 Low .. 3 Ultra, -1 Off where allowed
        public int textures = 2;
        public int anisotropy = 2;
        public int antiAliasing = 2;
        public int shadows = 2;
        public int shadowDistance = 2;
        public int ambientOcclusion = 2;
        public int lightBounce = 2;
        public int frameRate = 3;
        public int motionBlur = 0;
        public int bloom = 2;
        public int lod = 2;
        public int lodDistance = 2;
        public int water = 2;
        public int waterReflections = 2;
        public int weather = 2;               // rain: off, or how dense
        // gameplay and sound
        public int cityLife = 2;              // traffic and people: 0 low .. 3 ultra
        public float masterVolume = 0.8f, musicVolume = 0.5f, effectsVolume = 0.9f;
        public int cameraMode;
        public bool showFps;

        public static readonly string[] Resolutions = { "1280 × 720", "1920 × 1080", "2560 × 1440", "3840 × 2160" };
        public static readonly Vector2Int[] ResolutionSizes = { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3840, 2160) };
        public static readonly int[] FrameRates = { 30, 60, 120, -1 };
        public static readonly int[] ShadowDistances = { 80, 150, 250, 400 };
        public static readonly int[] LodDistances = { 250, 500, 1000, 2000 };

        // the settings screen's graphics list, in the order the player asked for
        public static readonly GraphicsOption[] Options =
        {
            new GraphicsOption { name = "Texture Quality", help = "Texture resolution. High and Ultra use the full maps; Ultra also keeps the finest detail maps at a distance.",
                get = s => s.textures, set = (s, v) => s.textures = v, detail = v => new[] { "Quarter resolution", "Half resolution", "Full resolution", "Full + far detail" }[v] },
            new GraphicsOption { name = "Anisotropic Filtering", help = "Keeps roads and pavements sharp at grazing angles.",
                get = s => s.anisotropy, set = (s, v) => s.anisotropy = v, detail = v => new[] { "2x", "4x", "8x", "16x" }[v] },
            new GraphicsOption { name = "Anti-Aliasing", help = "Smooths jagged edges. TAA is the smoothest; Ultra adds a higher-quality TAA.", canBeOff = true,
                get = s => s.antiAliasing, set = (s, v) => s.antiAliasing = v, detail = v => new[] { "FXAA", "SMAA", "TAA", "TAA (very high)" }[v] },
            new GraphicsOption { name = "Shadows Quality", help = "Sun shadow-map resolution, cascades and soft filtering.", canBeOff = true,
                get = s => s.shadows, set = (s, v) => s.shadows = v, detail = v => new[] { "1K, 2 cascades", "2K, 3 cascades, soft", "4K, 4 cascades, soft", "4K, 4 cascades, softest" }[v] },
            new GraphicsOption { name = "Shadows Draw Distance", help = "How far away shadows are drawn.",
                get = s => s.shadowDistance, set = (s, v) => s.shadowDistance = v, detail = v => ShadowDistances[v] + " m" },
            new GraphicsOption { name = "Ambient Occlusion", help = "Contact shadows in corners, under cars and between buildings.", canBeOff = true,
                get = s => s.ambientOcclusion, set = (s, v) => s.ambientOcclusion = v, detail = v => new[] { "SSAO, half resolution", "SSAO", "SSAO, more samples", "SSAO, wide radius" }[v] },
            new GraphicsOption { name = "Light Bouncing", help = "Light that bounces off roads, walls and cars onto whatever is near: lamps light the street around them and bright colours tint their surroundings.", canBeOff = true,
                get = s => s.lightBounce, set = (s, v) => s.lightBounce = v, detail = v => Application.isMobilePlatform
                    ? new[] { "3 street lamps", "5 street lamps", "8 street lamps", "8 street lamps, brighter" }[v]
                    : new[] { "Short range", "Medium range", "Long range", "Longest range, finest" }[v] },
            new GraphicsOption { name = "Frame Rates", help = "Frame-rate cap (ignored with VSync on).",
                get = s => s.frameRate, set = (s, v) => s.frameRate = v, detail = v => FrameRates[v] < 0 ? "Unlimited" : FrameRates[v] + " FPS" },
            new GraphicsOption { name = "Motion Blur", help = "Camera and object motion blur at speed.", canBeOff = true,
                get = s => s.motionBlur, set = (s, v) => s.motionBlur = v, detail = v => new[] { "Subtle", "Moderate", "Strong", "Strong, high quality" }[v] },
            new GraphicsOption { name = "Bloom", help = "Glow around lamps, neon and the sun.", canBeOff = true,
                get = s => s.bloom, set = (s, v) => s.bloom = v, detail = v => new[] { "Soft", "Normal", "Bright", "Bright, high quality" }[v] },
            new GraphicsOption { name = "Level of Details", help = "How soon cars, trees and lamps switch to simpler models, and how far people animate.",
                get = s => s.lod, set = (s, v) => s.lod = v, detail = v => new[] { "Early switch", "Balanced", "Late switch", "Latest switch" }[v] },
            new GraphicsOption { name = "Level of Details Render Distance", help = "How far the camera draws the city.",
                get = s => s.lodDistance, set = (s, v) => s.lodDistance = v, detail = v => LodDistances[v] + " m" },
            new GraphicsOption { name = "Water Quality", help = "River ripples, flow and gloss.",
                get = s => s.water, set = (s, v) => s.water = v, detail = v => new[] { "Flat", "Ripples", "Detailed ripples", "Detailed, glossiest" }[v] },
            new GraphicsOption { name = "Water Reflections Quality", help = "The reflection probe that follows the camera: how sharp it is and how often it refreshes. Reflections on water, paint and glass.",
                get = s => s.waterReflections, set = (s, v) => s.waterReflections = v, detail = v => new[] { "Sky only", "128 px, every 4 s", "256 px + screen reflections", "512 px + full-res screen reflections" }[v] },
            new GraphicsOption { name = "Weather Effects", help = "Rain, splashes and spray. Off keeps the weather dry; clouds still come and go.", canBeOff = true,
                get = s => s.weather, set = (s, v) => s.weather = v, detail = v => new[] { "Light rain", "Medium rain", "Dense rain", "Densest rain" }[v] },
        };

        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "settings.json");

        public static GameSettings Load()
        {
            try
            {
                if (File.Exists(Path))
                {
                    var s = JsonUtility.FromJson<GameSettings>(File.ReadAllText(Path));
                    // older files used other meanings for the levels: keep the display and sound, re-apply the preset
                    if (s != null && s.version == 2)
                    {
                        // 3: Light Bouncing took over from Ray-Tracing; a custom set-up keeps its other choices
                        s.version = CurrentVersion;
                        if (s.preset != GraphicsPreset.Custom) s.ApplyPreset(s.preset);
                    }
                    else if (s != null && s.version < CurrentVersion)
                    {
                        var p = s.preset is GraphicsPreset.Custom ? GraphicsPreset.High : s.preset;
                        s.version = CurrentVersion;
                        s.ApplyPreset(p);
                    }
                    if (s != null) { s.Sanitize(); return s; }
                }
            }
            catch (Exception e) { Debug.LogWarning("[BurningTires] settings unreadable: " + e.Message); }
            var d = new GameSettings { version = CurrentVersion };
            d.ApplyPreset(Application.isMobilePlatform ? GraphicsPreset.Mobile : GraphicsPreset.High);
            if (!Application.isMobilePlatform)
            {
                // start at the largest listed resolution that fits the desktop
                int h = Screen.currentResolution.height;
                d.resolution = h >= 2160 ? 3 : h >= 1440 ? 2 : h >= 1080 ? 1 : 0;
            }
            return d;
        }

        // every graphics level inside its pills (Off where allowed .. Ultra)
        void Sanitize()
        {
            foreach (var o in Options) o.set(this, Mathf.Clamp(o.get(this), o.canBeOff ? -1 : 0, 3));
        }

        public void Save()
        {
            version = CurrentVersion;
            try { File.WriteAllText(Path, JsonUtility.ToJson(this, true)); }
            catch (Exception e) { Debug.LogWarning("[BurningTires] settings not saved: " + e.Message); }
        }

        public void ApplyPreset(GraphicsPreset p)
        {
            preset = p;
            switch (p)
            {
                //                       tex an  aa  sh shD  ao  lb fps  mb  bl lod lodD wat wR life scale
                case GraphicsPreset.Low:    Set(0, 0, 0, 0, 0, -1, -1, 1, -1, 0, 0, 0, 0, 0, 0, 100); break;
                case GraphicsPreset.Medium: Set(1, 1, 1, 1, 1, 0, 0, 2, -1, 1, 1, 1, 1, 1, 1, 100); break;
                case GraphicsPreset.High:   Set(2, 2, 2, 2, 2, 2, 2, 3, 0, 2, 2, 2, 2, 2, 2, 100); break;
                case GraphicsPreset.Ultra:  Set(3, 3, 3, 3, 3, 3, 3, 3, 1, 3, 3, 3, 3, 3, 3, 100); break;
                case GraphicsPreset.Mobile: Set(1, 1, 0, 0, 0, -1, 0, 1, -1, 0, 0, 0, 0, 0, 0, 80); break;
            }
        }

        void Set(int tex, int aniso, int aa, int sh, int shDist, int ao, int bounce, int fps, int mb, int bl, int lodQ, int lodD, int wat, int watRefl, int life, int scale)
        {
            textures = tex; anisotropy = aniso; antiAliasing = aa; shadows = sh; shadowDistance = shDist; ambientOcclusion = ao;
            lightBounce = bounce; frameRate = fps; motionBlur = mb; bloom = bl; lod = lodQ; lodDistance = lodD; water = wat;
            waterReflections = watRefl; weather = life; cityLife = life; renderScale = scale;
        }
    }

    // Applies GameSettings to URP: the pipeline asset (render scale, upscaling, MSAA, shadows),
    // renderer features (SSAO), the camera (AA, far plane), the volume (bloom, motion blur),
    // quality settings (LOD, textures, anisotropy, frame rate) and the city systems.
    public class GraphicsOptions : MonoBehaviour
    {
        public UniversalRendererData pcRenderer;
        public Volume volume;
        public Camera cam;

        public static GameSettings Settings { get; private set; }
        public GraphicsPreset Current => Settings != null ? Settings.preset : GraphicsPreset.High;
        public static event Action<GameSettings> Changed;

        static readonly FieldInfo shadowRes = typeof(UniversalRenderPipelineAsset).GetField("m_MainLightShadowmapResolution", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo softShadows = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo mainShadows = typeof(UniversalRenderPipelineAsset).GetField("m_MainLightShadowsSupported", BindingFlags.NonPublic | BindingFlags.Instance);
        bool resolutionApplied;

        public static GameSettings EnsureLoaded() => Settings ??= GameSettings.Load();

        public void Apply(GraphicsPreset p)
        {
            EnsureLoaded();
            if (p != GraphicsPreset.Custom) Settings.ApplyPreset(p);
            Apply(Settings);
        }

        // lamps near the camera that also get a bounce light, and how bright those are
        public static int BounceLamps => Settings == null ? 6 : Application.isMobilePlatform ? Settings.lightBounce switch { < 0 => 0, 0 => 3, 1 => 5, _ => 8 } : Settings.lightBounce < 0 ? 0 : 64;
        public static float BounceLampGain => Settings == null || Settings.lightBounce < 3 ? 1f : 1.35f;
        // metres: how far trees are drawn and shadows are cast
        public static float TreeReach = 1600f, ShadowReach = 150f;
        public static float BloomBase => Settings == null ? 0.9f : Settings.bloom switch { < 0 => 0f, 0 => 0.4f, 1 => 0.6f, 2 => 0.9f, _ => 1f };

        public void Apply(GameSettings s)
        {
            Settings = s;
            bool mobile = s.preset == GraphicsPreset.Mobile || Application.isMobilePlatform;
            int level = FindQualityLevel(mobile ? "Mobile" : "PC");
            if (level >= 0 && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
            var asset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            int L(int v) => Mathf.Clamp(v, 0, 3);

            // display
            if (!Application.isMobilePlatform && !Application.isEditor)
            {
                // a test run sized on the command line keeps its window
                bool skip = !resolutionApplied && HasArg("-screen-width");
                resolutionApplied = true;
                var size = GameSettings.ResolutionSizes[L(s.resolution)];
                var mode = s.displayMode == 0 ? FullScreenMode.Windowed : s.displayMode == 2 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
                if (!skip && (Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != mode)) Screen.SetResolution(size.x, size.y, mode);
            }
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            int fps = GameSettings.FrameRates[L(s.frameRate)];
            Application.targetFrameRate = s.vsync ? -1 : mobile ? Mathf.Min(fps < 0 ? 60 : fps, 60) : fps;

            // pipeline asset: render scale, MSAA, sun shadows
            bool shadowsOn = s.shadows >= 0;
            int sh = L(s.shadows);
            if (asset)
            {
                float scale = Mathf.Clamp(s.renderScale, 50, 100) / 100f;
                asset.renderScale = scale;
                asset.upscalingFilter = scale < 0.99f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
                asset.msaaSampleCount = 1;
                asset.shadowDistance = ShadowReach = shadowsOn ? GameSettings.ShadowDistances[L(s.shadowDistance)] : 0f;
                asset.shadowCascadeCount = mobile ? 1 : sh switch { 0 => 2, 1 => 3, _ => 4 };
                shadowRes?.SetValue(asset, sh switch { 0 => 1024, 1 => 2048, _ => 4096 });
                mainShadows?.SetValue(asset, shadowsOn);
                if (softShadows != null && softShadows.FieldType.IsEnum)
                    softShadows.SetValue(asset, Enum.ToObject(softShadows.FieldType, sh switch { 0 => 1, 1 => 1, 2 => 2, _ => 3 }));
            }

            // renderer features: SSAO, bounce light, screen-space reflections (with the water reflections)
            bool ssrOn = s.waterReflections >= 2 && !mobile;
            int wq = L(s.waterReflections);
            if (pcRenderer)
                foreach (var f in pcRenderer.rendererFeatures)
                {
                    if (!f) continue;
                    string n = f.GetType().Name;
                    if (n.Contains("AmbientOcclusion"))
                    {
                        f.SetActive(s.ambientOcclusion >= 0);
                        var st = f.GetType().GetField("m_Settings", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(f);
                        if (st != null)
                        {
                            int ao = L(s.ambientOcclusion);
                            SetField(st, "Downsample", ao == 0);
                            SetField(st, "Radius", ao switch { 0 => 0.3f, 1 => 0.35f, 2 => 0.45f, _ => 0.7f });
                            SetField(st, "Intensity", ao >= 3 ? 1.1f : 0.9f);
                            SetEnum(st, "Samples", ao switch { 0 => 0, 1 => 1, _ => 2 });
                            SetEnum(st, "BlurQuality", ao >= 2 ? 0 : 1);
                        }
                    }
                    else if (n.Contains("ScreenSpaceReflection")) f.SetActive(ssrOn);
                    else if (f is LightBounceFeature lb) { lb.quality = L(s.lightBounce); f.SetActive(s.lightBounce >= 0 && !mobile); }
                }
            if (cam)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.antialiasing = s.antiAliasing switch
                {
                    0 => AntialiasingMode.FastApproximateAntialiasing,
                    1 => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                    2 or 3 => AntialiasingMode.TemporalAntiAliasing,
                    _ => AntialiasingMode.None,
                };
                data.antialiasingQuality = s.antiAliasing >= 3 ? AntialiasingQuality.High : AntialiasingQuality.Medium;
                data.taaSettings.quality = s.antiAliasing >= 3 ? TemporalAAQuality.VeryHigh : TemporalAAQuality.High;
                data.renderPostProcessing = true;
                data.renderShadows = shadowsOn;
                cam.allowMSAA = false;
                // far enough for the hills around the city (objects cull by their own LODs)
                cam.farClipPlane = L(s.lodDistance) switch { 0 => 2200f, 1 => 3600f, 2 => 5500f, _ => 7000f };
            }
            if (volume && volume.profile)
            {
                if (volume.profile.TryGet(out Bloom b))
                {
                    b.active = s.bloom >= 0;
                    b.intensity.Override(BloomBase);
                    b.highQualityFiltering.Override(s.bloom >= 3);
                }
                if (volume.profile.TryGet(out MotionBlur mb))
                {
                    mb.active = false; // it smears the car over the road: SpeedBlurFeature does this now
                }
                if (volume.profile.TryGet(out ScreenSpaceReflectionVolumeSettings ssr))
                {
                    ssr.active = ssrOn;
                    ssr.resolution.Override(wq >= 3 ? ScreenSpaceReflectionVolumeSettings.Resolution.Full : ScreenSpaceReflectionVolumeSettings.Resolution.Half);
                    ssr.marchingMethod.Override(ScreenSpaceReflectionVolumeSettings.MarchingMethod.Hierarchical);
                    ssr.upscalingMethod.Override(ScreenSpaceReflectionVolumeSettings.UpscalingMethod.Bilateral);
                    ssr.maxRaySteps.Override(wq >= 3 ? 64 : 40);
                    ssr.maxRayLength.Override(wq >= 3 ? 60f : 35f);
                }
            }
            SpeedBlurFeature.Level = s.motionBlur < 0 || HasArg("-bt-noblur") ? -1 : L(s.motionBlur);
            AudioListener.volume = Mathf.Clamp01(s.masterVolume);
            QualitySettings.lodBias = L(s.lod) switch { 0 => 0.7f, 1 => 1.1f, 2 => 1.6f, _ => 2.4f };
            // the land around the city: terrain detail and forest distance follow the LOD options
            var land = Terrain.activeTerrain;
            if (land)
            {
                land.heightmapPixelError = L(s.lod) switch { 0 => 12f, 1 => 7f, 2 => 4f, _ => 3f };
                land.basemapDistance = L(s.lod) switch { 0 => 300f, 1 => 500f, 2 => 700f, _ => 1000f };
                bool phone = Application.isMobilePlatform; TreeReach = L(s.lodDistance) switch { 0 => 600f, 1 => 1000f, 2 => 1600f, _ => 2400f } * (phone ? 0.55f : 1f); // the trees are drawn by Forest
                // grass: thicker and further with the option
                land.detailObjectDistance = (phone ? 32f : 55f) + L(s.lod) * (phone ? 10f : 25f); land.detailObjectDensity = phone ? 0.25f + 0.12f * L(s.lod) : 0.4f + 0.2f * L(s.lod);
            }
            QualitySettings.globalTextureMipmapLimit = L(s.textures) switch { 0 => 2, 1 => 1, _ => 0 };
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            int aniso = L(s.anisotropy) switch { 0 => 2, 1 => 4, 2 => 8, _ => 16 };
            Texture.SetGlobalAnisotropicFilteringLimits(aniso, aniso);

            // reflections: the following probe's refresh rate and resolution
            var probe = FindAnyObjectByType<ProbeFollow>();
            if (probe)
            {
                var rp = probe.GetComponent<ReflectionProbe>();
                int wr = L(s.waterReflections);
                // "Sky only" still needs the sky: without it water, windows and paint reflect black
                probe.interval = wr switch { 0 => 12f, 1 => 4f, 2 => 1.5f, _ => 0.5f };
                rp.resolution = wr >= 3 ? 512 : wr == 2 ? 256 : wr == 1 ? 128 : 64;
                probe.SkyOnly = wr == 0; rp.enabled = true; Shader.SetGlobalFloat("_BTSkyWater", wr == 0 ? 1f : 0f);
                rp.size = new Vector3(40000f, 6000f, 40000f); // the river's one mesh crosses the whole map
            }
            // city life
            var traffic = World.Traffic.Instance;
            if (traffic) traffic.count = mobile ? 14 : L(s.cityLife) switch { 0 => 18, 1 => 26, 2 => 34, _ => 44 };
            var peds = World.Pedestrians.Instance;
            if (peds) { peds.count = mobile ? 30 : L(s.cityLife) switch { 0 => 60, 1 => 100, 2 => 140, _ => 190 }; peds.animateDistance = L(s.lod) switch { 0 => 40f, 1 => 60f, 2 => 80f, _ => 120f }; }
            // water: ripple normal strength and gloss
            var world = World.CityWorld.Instance;
            if (world && world.water)
            {
                int w = L(s.water);
                world.water.SetFloat("_BumpScale", w switch { 0 => 0.25f, 1 => 0.5f, 2 => 0.8f, _ => 1f });
                world.water.SetFloat("_Smoothness", w switch { 0 => 0.8f, 1 => 0.88f, 2 => 0.93f, _ => 0.96f });
            }
            Changed?.Invoke(s);
        }

        static void SetEnum(object o, string name, int value)
        {
            var f = o.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType.IsEnum) f.SetValue(o, Enum.ToObject(f.FieldType, value));
        }

        static void SetField(object o, string name, object value)
        {
            var f = o.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType == value.GetType()) f.SetValue(o, value);
        }

        static bool HasArg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;

        static int FindQualityLevel(string name)
        {
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
            return -1;
        }
    }
}
