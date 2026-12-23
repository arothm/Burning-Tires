using System;
using System.Collections.Generic;
using System.IO;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BurningTires.EditorTools
{
    // Renders cars (and other prefabs) to PNG from batch mode, for art checks without a player build:
    //   Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.ShotRenderer.Cars
    //             -btCars pico,kestrel -btOut D:/shots [-btGen] [-btSize 1280x720] -quit
    // Each car gets a sheet: front 3/4, rear 3/4, side, front, a lamp, the cabin and a wheel.
    public static class ShotRenderer
    {
        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
        static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        // the people: two rows walking and standing, then close views (-btGen makes them again)
        static void DestroyImmediate2(UnityEngine.Object o) => UnityEngine.Object.DestroyImmediate(o);
        public static void People()
        {
            string outDir = Arg("-btOut") ?? "D:/Work/Coding/bt-unity-logs/shots"; Directory.CreateDirectory(outDir); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); TextureGen.ResetCache(); GenAssets.ResetSession(); if (Has("-btGen")) { PedestrianGen.Prefabs(); AssetDatabase.SaveAssets(); }
            SceneBuilder.Lighting(); SceneBuilder.PostProcessing(); var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(6, 1, 6); ground.GetComponent<Renderer>().sharedMaterial = GenAssets.Lit("Shot_Ground", Color.white, TextureGen.Asphalt(), 6f, 0f, 1f, 1f);
            var cam = new GameObject("Shot Camera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f; var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            UnityEngine.Random.InitState(5); var clips = new[] { BurningTires.World.Person.Clip.Walk, BurningTires.World.Person.Clip.Idle, BurningTires.World.Person.Clip.Run, BurningTires.World.Person.Clip.Phone };
            for (int i = 0; i < 12; i++) { var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{GenAssets.PrefabDir}/Pedestrian_{i}.prefab")); go.transform.SetPositionAndRotation(new Vector3((i % 6 - 2.5f) * 0.95f, 0, i < 6 ? 0f : -1.6f), Quaternion.Euler(0, i % 3 == 2 ? 145f : i % 3 == 1 ? 0f : 28f, 0)); var p = go.GetComponent<BurningTires.World.Person>(); p.Dress(); var c = clips[(i + i / 6) % 4]; p.Step(c, 0.001f, 1.4f, 1f, true); p.Step(c, 0.5f + i * 0.13f, c == BurningTires.World.Person.Clip.Run ? 3.5f : 1.4f, 1f, true); if (Has("-btForce")) go.GetComponent<LODGroup>().ForceLOD(Has("-btLod1") ? 1 : 0); else { DestroyImmediate2(go.GetComponent<LODGroup>()); p.bodies[Has("-btLod1") ? 0 : 1].gameObject.SetActive(false); } }
            var views = new (Vector3 pos, Vector3 look, float fov)[] { (new Vector3(0, 1.5f, 6.4f), new Vector3(0, 0.95f, 0), 38f), (new Vector3(-2.2f, 1.62f, 1.5f), new Vector3(-2.35f, 1.5f, 0), 26f), (new Vector3(-1.0f, 1.6f, 1.35f), new Vector3(-1.2f, 1.45f, 0), 30f), (new Vector3(0.4f, 1.6f, -0.35f), new Vector3(0.1f, 1.4f, -1.6f), 60f), (new Vector3(0.6f, 0.6f, 1.6f), new Vector3(0.5f, 0.35f, 0), 40f), (new Vector3(0, 1.7f, -6.2f), new Vector3(0, 0.95f, -1f), 38f) };
            cam.Render(); int k = 0; foreach (var v in views) { cam.transform.position = v.pos; cam.transform.LookAt(v.look); cam.fieldOfView = v.fov; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); File.WriteAllBytes($"{outDir}/people_{k++}.png", t.EncodeToPNG()); } Debug.Log("[BurningTires] people drawn");
        }

        public static void Cars()
        {
            string outDir = Arg("-btOut") ?? "D:/Work/Coding/bt-unity-logs/shots";
            Directory.CreateDirectory(outDir);
            // a new scene unloads assets nothing in the scene references: open it before loading the specs
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TextureGen.ResetCache(); GenAssets.ResetSession();
            var roster = CarCatalog.Sync();
            var ids = new List<string>((Arg("-btCars") ?? "pico").Split(','));
            if (ids.Count == 1 && ids[0] == "all") { ids.Clear(); foreach (var c in roster.cars) ids.Add(c.id); }
            if (Has("-btGen")) CarCatalog.GeneratePrefabs(roster, ids);

            int w = 1280, h = 720;
            var size = Arg("-btSize");
            if (size != null) { var p = size.Split('x'); w = int.Parse(p[0]); h = int.Parse(p[1]); }

            var sun = SceneBuilder.Lighting();
            var vol = SceneBuilder.PostProcessing();
            // ground: asphalt disc
            var groundMat = GenAssets.Lit("Shot_Ground", Color.white, TextureGen.Asphalt(), 6f, 0f, 1f, 1f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(6, 1, 6);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            // a reflection probe so paint and glass reflect the sky and ground
            var probe = new GameObject("Probe").AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(80, 40, 80); probe.transform.position = new Vector3(0, 2, 0); probe.resolution = 256; probe.hdr = true;

            var camGo = new GameObject("Shot Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            foreach (var id in ids)
            {
                var spec = roster.Get(id);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GenAssets.PrefabDir}/{id}.prefab");
                if (spec == null || prefab == null) { Debug.LogWarning($"[BurningTires] no prefab for {id} (spec {spec != null})"); continue; }
                var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                car.transform.position = Vector3.zero;
                foreach (var mb in car.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
                var lg = car.GetComponent<LODGroup>(); if (lg) lg.ForceLOD(Has("-btLod1") ? 1 : Has("-btLod2") ? 2 : 0);
                var rbody = car.GetComponent<Rigidbody>(); if (rbody) rbody.isKinematic = true;
                // put the wheels at their rest height (the mounts sit at full droop)
                probe.RenderProbe();
                cam.Render(); // the first render after a probe update can catch it half-done
                var B = spec.body;
                float L = B.length;
                var views = new (Vector3 pos, Vector3 look, float fov)[]
                {
                    (new Vector3(L * 0.75f, 1.35f, L * 0.95f), new Vector3(0, 0.62f, 0.1f), 30f),
                    (new Vector3(-L * 0.8f, 1.5f, -L * 0.9f), new Vector3(0, 0.62f, -0.1f), 30f),
                    (new Vector3(L * 1.45f, 0.75f, 0f), new Vector3(0, 0.6f, 0f), 30f),
                    (new Vector3(0.35f, 0.95f, L * 1.35f), new Vector3(0, 0.58f, 0f), 27f),
                    (new Vector3(L * 0.36f, 1.0f, L * 0.72f), new Vector3(B.width * 0.33f, 0.62f, L * 0.4f), 34f), // lamp close-up
                    (new Vector3(-L * 0.55f, 1.55f, L * 0.1f), new Vector3(0, 1.0f, 0f), 34f), // into the cabin
                    (new Vector3(B.track * 0.5f + 1.1f, 0.55f, B.wheelbase * 0.5f + B.axleShift + 0.9f), new Vector3(B.track * 0.5f, B.wheelRadius, B.wheelbase * 0.5f + B.axleShift), 30f),
                };
                var sheet = new Texture2D(w * 2, h * 4, TextureFormat.RGB24, false);
                for (int v = 0; v < views.Length; v++)
                {
                    cam.fieldOfView = views[v].fov;
                    cam.transform.position = views[v].pos;
                    cam.transform.LookAt(views[v].look);
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    int ox = (v % 2) * w, oy = (3 - v / 2) * h;
                    sheet.SetPixels(ox, oy, w, h, tex.GetPixels());
                    UnityEngine.Object.DestroyImmediate(tex);
                }
                sheet.Apply();
                string file = Path.Combine(outDir, id + ".png");
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(sheet);
                UnityEngine.Object.DestroyImmediate(car);
                Debug.Log("[BurningTires] shot " + file);
            }
        }
    }
}
