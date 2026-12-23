using System.Linq;
using System.IO;
using BurningTires.CameraRig;
using BurningTires.Core;
using BurningTires.UI;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BurningTires.EditorTools
{
    // Generates every asset and the Free Roam scene from scratch. Menu: Burning Tires > Generate.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/BurningTires/Scenes/FreeRoam.unity";
        const string DataDir = "Assets/BurningTires/Data";

        [MenuItem("Burning Tires/Generate Assets and Scene")]
        public static void Generate()
        {
            ProjectSetup.Apply();
            RenderSetup.Apply();
            Directory.CreateDirectory(DataDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- cars: specs from Data/cars.json, one prefab each
            TextureGen.ResetCache(); GenAssets.ResetSession();
            var roster = CarCatalog.Sync();
            // -bt-keepcars: reuse the car prefabs from the last generation (they take minutes)
            bool keep = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bt-keepcars") >= 0 && roster.cars.All(c => c && c.prefab);
            if (!keep) CarCatalog.GeneratePrefabs(roster);
            else { CarGen.AddContacts(roster); Debug.Log("[BurningTires] kept the existing car prefabs"); }

            var sun = Lighting();
            var volume = PostProcessing();
            CarThumbs.Make(roster, keep);

            // ---- city
            var cityMats = WorldGen.MakeMaterials();
            var city = WorldGen.Build(cityMats, null, out var tiles);
            TerrainGen.Build(city.transform, WorldGen.Plan, cityMats);
            ShowroomGen.Build(city.transform, roster, cityMats.city.prop);

            // a realtime reflection probe that follows the camera (ProbeFollow re-renders it time-sliced)
            var probeGo = new GameObject("City Reflections");
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(5000f, 800f, 5000f);
            probe.boxProjection = false;
            probe.resolution = 256;
            probe.hdr = true;
            probe.nearClipPlane = 0.5f;
            probe.farClipPlane = 1500f;
            probeGo.AddComponent<BurningTires.Core.ProbeFollow>();

            // ---- the player's car is spawned by the GameManager from the career save
            var spawn = WorldGen.SpawnPoint(out float yaw);
            var props = PropGen.Make();

            // ---- traffic: everyday cars from the roster's body shapes, plus a taxi
            var trafficGo = new GameObject("Traffic");
            var traffic = trafficGo.AddComponent<BurningTires.World.Traffic>();
            var tp = new System.Collections.Generic.List<GameObject>();
            foreach (var id in new[] { "breeze", "pico", "saber", "ranger" })
                tp.Add(CarGen.Prefab(roster.Get(id), true));
            var taxiSpec = Object.Instantiate(roster.Get("breeze"));
            taxiSpec.id = "taxi"; taxiSpec.displayName = "Taxi";
            tp.Add(CarGen.Prefab(taxiSpec, true));
            traffic.prefabs = tp.ToArray();
            traffic.taxiPrefab = tp.Count - 1;
            traffic.colors = new[] { "#e8e8ea", "#16171a", "#8a9099", "#1d4ed8", "#7c1010", "#2b4a2f", "#c9b28a", "#3d5a80", "#c81414", "#5b5e63", "#d9d4c7", "#2a2c30" }
                .Select(h => { ColorUtility.TryParseHtmlString(h, out var c); return c; }).ToArray();

            var pedGo = new GameObject("Pedestrians");
            pedGo.AddComponent<BurningTires.World.Pedestrians>().prefabs = PedestrianGen.Prefabs();

            // ---- camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2500f;
            cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var chase = camGo.AddComponent<ChaseCamera>();
            camGo.transform.SetPositionAndRotation(spawn - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 6f + Vector3.up * 2f, Quaternion.Euler(10, yaw, 0));

            // ---- HUD and bootstrap
            var hudGo = new GameObject("HUD");
            UiSetup.Document(hudGo, UiSetup.Panel(), 0); // first, so the document exists when the HUD wakes
            var hud = hudGo.AddComponent<Hud>();
            var mapPx = System.Array.ConvertAll(Minimap.Pixels(BurningTires.World.CityLayout.Get()), c => (Color)c);
            hud.minimap = TextureGen.WriteRect("Minimap", mapPx, Minimap.Size, Minimap.Size, true, true);
            // the map is shown magnified: full size whatever the texture-quality option, no mips
            var mapImp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(hud.minimap));
            mapImp.ignoreMipmapLimit = true;
            mapImp.mipmapEnabled = false;
            mapImp.SaveAndReimport();
            hud.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>(mapImp.assetPath);
            var panel = UiSetup.Panel();
            var sheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>("Assets/BurningTires/UI/Game.uss");
            hud.panelSettings = panel; hud.styleSheet = sheet;
            UiSetup.Document(hudGo, panel, 0);
            var menusGo = new GameObject("Menus");
            UiSetup.Document(menusGo, panel, 20);
            var menus = menusGo.AddComponent<Menus>();
            menus.panelSettings = panel; menus.styleSheet = sheet; menus.art = System.Array.FindAll(new[] { Art(0), Art(1), Art(2), Art(3), Art(4) }, a => a);
            var dot = TextureGen.SoftDot();
            var tod = new GameObject("Time of Day").AddComponent<BurningTires.World.DayNight>();
            var weather = tod.gameObject.AddComponent<BurningTires.World.Weather>(); weather.dropMaterial = GenAssets.Particle("RainDrop", TextureGen.RainDrop(), false); weather.splashMaterial = GenAssets.Particle("RainSplash", TextureGen.RainRing(), false);
            tod.sun = RenderSettings.sun;
            tod.volume = volume;
            tod.starMaterial = GenAssets.Custom("Stars", "BurningTires/Stars", dot);
            var fxGo = new GameObject("Car Effects");
            fxGo.SetActive(false);
            var fx = fxGo.AddComponent<CarFx>();
            fx.smokeMaterial = GenAssets.Particle("Fx_Smoke", TextureGen.SmokePuff(), false);
            fx.sparkMaterial = GenAssets.Particle("Fx_Spark", dot, true);
            fx.flameMaterial = GenAssets.Particle("Fx_Flame", dot, true);
            fx.skidMaterial = GenAssets.Particle("Fx_Skid", TextureGen.SkidTread(), false);
            fxGo.SetActive(true);
            var boot = new GameObject("Game");
            var gfx = boot.AddComponent<GraphicsOptions>();
            gfx.pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            gfx.volume = volume;
            gfx.cam = cam;
            var gb = boot.AddComponent<GameBootstrap>();
            gb.graphics = gfx;
            gb.hud = hud;
            var gm = boot.AddComponent<BurningTires.Game.GameManager>();
            gm.roster = roster;
            gm.barrierPrefab = props.barrier; gm.gantryPrefab = props.gantry; gm.arrowPrefab = props.arrow; gm.lightBarPrefab = props.lightBar;
            gm.cam = cam; gm.chase = chase; gm.hud = hud; gm.menus = menus; gm.graphics = gfx;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath); // a new scene can only be added beside a saved one
            var list = TileScenes(scene, tiles);
            EditorSceneManager.SaveScene(scene, ScenePath);
            BootScene(panel, sheet);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); list.Insert(0, new EditorBuildSettingsScene(BootPath, true)); EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[BurningTires] Generated assets and " + ScenePath);
        }

        // every tile of the world becomes a scene the game loads around the player (WorldStream)
        static System.Collections.Generic.List<EditorBuildSettingsScene> TileScenes(UnityEngine.SceneManagement.Scene main, Tiles tiles)
        {
            const string dir = "Assets/BurningTires/Scenes/Tiles"; AssetDatabase.DeleteAsset(dir); Directory.CreateDirectory(dir); var o = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var kv in tiles.roots)
            {
                var own = new System.Collections.Generic.HashSet<Mesh>(); foreach (var f in kv.Value.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && !PrefabUtility.IsPartOfPrefabInstance(f)) own.Add(f.sharedMesh); foreach (var c in kv.Value.GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh) own.Add(c.sharedMesh); own.RemoveWhere(m => m.name == "Quad"); kv.Value.AddComponent<BurningTires.World.TileInfo>().own = own.ToArray();
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); EditorSceneManager.MoveGameObjectToScene(kv.Value, s); string path = $"{dir}/Tile_{kv.Key.x}_{kv.Key.z}.unity"; EditorSceneManager.SaveScene(s, path); EditorSceneManager.CloseScene(s, true); o.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorSceneManager.SetActiveScene(main); return o;
        }

        public const string BootPath = "Assets/BurningTires/Scenes/Boot.unity";

        // just the Boot scene again (new artwork)
        public static void RebuildBoot() => BootScene(null, null);

        // a painting made by KeyArt, as a picture for the interface
        static Texture2D Art(int i)
        {
            string path = $"Assets/BurningTires/UI/Art/menu_{i}.jpg";
            if (AssetImporter.GetAtPath(path) is TextureImporter imp && (imp.mipmapEnabled || !imp.ignoreMipmapLimit))
            {
                imp.mipmapEnabled = false; imp.ignoreMipmapLimit = true; imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // the first scene: only a camera, the overlay with its artwork and the loader
        static void BootScene(UnityEngine.UIElements.PanelSettings panel, UnityEngine.UIElements.StyleSheet sheet)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // a new scene unloads assets nothing refers to: fetch them again
            panel = UiSetup.Panel(); sheet = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>("Assets/BurningTires/UI/Game.uss");
            var cam = new GameObject("Boot Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.022f, 0.03f); cam.cullingMask = 0;
            var over = new GameObject("Overlay");
            UiSetup.Document(over, panel, 100);
            var o = over.AddComponent<Overlay>();
            o.panelSettings = panel; o.styleSheet = sheet;
            var art = new System.Collections.Generic.List<Texture2D>();
            foreach (int i in new[] { 0, 1, 3 }) // the start, free roam, races
            {
                var t = Art(i); if (t) art.Add(t);
            }
            o.art = art.ToArray();
            new GameObject("Pipeline States").AddComponent<PsoWarmup>();
            var b = new GameObject("Boot").AddComponent<Boot>();
            b.overlay = o;
            EditorSceneManager.SaveScene(scene, BootPath);
        }

        // sun, procedural sky, trilight ambient, fog
        public static Light Lighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.87f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sunGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            sunGo.AddComponent<UniversalAdditionalLightData>();

            var sky = new Material(Shader.Find("BurningTires/Sky")); sky.SetTexture("_CloudTex", TextureGen.Clouds().albedo);
            AssetDatabase.DeleteAsset(GenAssets.MatDir + "/Sky.mat");
            AssetDatabase.CreateAsset(sky, GenAssets.MatDir + "/Sky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            // sky/horizon/ground ambient: skybox ambient needs baked lighting data, which this scene doesn't have
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.9f, 1.05f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.7f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.3f, 0.28f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0022f;
            RenderSettings.fogColor = new Color(0.6f, 0.66f, 0.74f);

            return sun;
        }

        // ACES, bloom, colour grade, vignette, motion blur
        public static Volume PostProcessing()
        {
            Directory.CreateDirectory(DataDir);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.68f);
            var colour = profile.Add<ColorAdjustments>(true); colour.postExposure.Override(0.35f); colour.contrast.Override(10f); colour.saturation.Override(6f);
            var wb = profile.Add<WhiteBalance>(true); wb.temperature.Override(4f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.2f); vig.smoothness.Override(0.45f);
            var mblur = profile.Add<MotionBlur>(true); mblur.intensity.Override(0.22f); mblur.quality.Override(MotionBlurQuality.High);
            // screen-space reflections (PC; GraphicsOptions tunes them)
            var ssr = profile.Add<ScreenSpaceReflectionVolumeSettings>(true); ssr.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly);
            ssr.minimumSmoothness.Override(0.35f); ssr.smoothnessFadeStart.Override(0.5f); ssr.screenEdgeFadeDistance.Override(0.15f);
            AssetDatabase.DeleteAsset(DataDir + "/FreeRoamProfile.asset");
            AssetDatabase.CreateAsset(profile, DataDir + "/FreeRoamProfile.asset");
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            var volGo = new GameObject("Post Processing");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }
    }
}
