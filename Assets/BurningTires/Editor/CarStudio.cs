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
    // Pictures and measurements of a modelled car:
    //   Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.CarStudio.Run -btCars pico -btOut D:/shots [-btGen] [-btLod 1] [-btViews side,front] -quit
    // Six views on grey (front, side, rear, top, two three-quarter views) and close views, one
    // picture each; then the checks: size, wheel places, triangles, holes and flipped faces.
    public static class CarStudio
    {
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i < a.Length - 1 ? a[i + 1] : null; }
        static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        public static void Run()
        {
            string dir = Arg("-btOut") ?? "D:/Work/Coding/bt-unity-logs/studio"; Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); TextureGen.ResetCache(); GenAssets.ResetSession();
            var roster = CarCatalog.Sync(); var ids = (Arg("-btCars") ?? "pico").Split(',');
            if (Has("-btGen")) CarCatalog.GeneratePrefabs(roster, ids);
            if (Has("-btGen") || Has("-btThumb") || Has("-btAllThumbs")) { SceneBuilder.Lighting(); SceneBuilder.PostProcessing(); CarThumbs.Make(roster, !Has("-btAllThumbs"), ids); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
            foreach (string id in ids) { Check(roster.Get(id)); Shots(roster.Get(id), dir); }
        }

        // ---------------------------------------------------------------- pictures
        static void Shots(CarSpec spec, string dir)
        {
            SceneBuilder.Lighting(); SceneBuilder.PostProcessing(); RenderSettings.fog = false;
            var grey = GameObject.CreatePrimitive(PrimitiveType.Plane); grey.transform.localScale = new Vector3(8, 1, 8); grey.GetComponent<Renderer>().sharedMaterial = GenAssets.Lit("Studio_Floor", new Color(0.46f, 0.46f, 0.47f), null, 1f, 0f, 0.25f);
            var probe = new GameObject("Probe").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.size = new Vector3(80, 40, 80); probe.transform.position = new Vector3(0, 1.5f, 0); probe.resolution = 256; probe.hdr = true; probe.RenderProbe();
            var car = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{GenAssets.PrefabDir}/{spec.id}.prefab"));
            foreach (var mb in car.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
            int lod = int.Parse(Arg("-btLod") ?? "0"); car.GetComponent<LODGroup>().ForceLOD(lod);
            if (Has("-btPaint")) { ColorUtility.TryParseHtmlString(Arg("-btPaint"), out var pc); var bl = new MaterialPropertyBlock(); foreach (var r in car.GetComponent<CarLights>().bodies) { r.GetPropertyBlock(bl, 0); bl.SetColor("_BaseColor", pc); r.SetPropertyBlock(bl, 0); } }
            const int W = 1600, H = 900; var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.62f, 0.63f);
            var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render();
            var B = spec.body; float mid = B.roofHeight * 0.48f;
            var views = new Dictionary<string, (Vector3 at, Vector3 look, float fov)>
            {
                { "front", (new Vector3(0, 0.95f, 13f), new Vector3(0, mid, 0), 7.2f) }, { "side", (new Vector3(19f, 1.0f, 0), new Vector3(0, mid, 0), 7.2f) },
                { "rear", (new Vector3(0, 0.95f, -13f), new Vector3(0, mid, 0), 7.2f) }, { "top", (new Vector3(0, 21f, 0.01f), new Vector3(0, 0, 0), 6.4f) },
                { "frontq", (new Vector3(4.6f, 2.0f, 6.0f), new Vector3(0, 0.55f, 0.05f), 18.5f) }, { "rearq", (new Vector3(-4.2f, 2.0f, -6.0f), new Vector3(0, 0.6f, -0.05f), 18.5f) },
                { "nose", (new Vector3(1.6f, 1.0f, 3.6f), new Vector3(0.25f, 0.5f, 1.55f), 30f) }, { "lamp", (new Vector3(1.15f, 0.85f, 2.75f), new Vector3(0.6f, 0.56f, 1.7f), 26f) }, { "tail", (new Vector3(-1.5f, 1.35f, -3.6f), new Vector3(-0.1f, 0.68f, -1.6f), 32f) },
                { "wheel", (new Vector3(2.0f, 0.55f, 1.75f), new Vector3(0.7f, 0.32f, 1.15f), 28f) }, { "cabin", (new Vector3(-0.30f, 1.10f, -0.62f), new Vector3(-0.12f, 0.80f, 0.6f), 72f) }, { "door", (new Vector3(3.2f, 1.15f, 0.9f), new Vector3(0.7f, 0.72f, 0.05f), 28f) },
                { "seats", (new Vector3(-2.3f, 1.35f, 0.5f), new Vector3(-0.1f, 0.62f, 0.1f), 34f) }, { "scuttle", (new Vector3(1.9f, 1.4f, 1.3f), new Vector3(0.7f, 0.85f, 0.65f), 18f) }, { "quarter", (new Vector3(2.6f, 1.2f, -2.4f), new Vector3(0.7f, 0.8f, -1.45f), 20f) }, { "low", (new Vector3(3.4f, 0.45f, 3.6f), new Vector3(0.1f, 0.55f, 0.5f), 34f) }, { "chase", (new Vector3(0f, 1.9f, -5.0f), new Vector3(0, 0.7f, 0), 40f) }, { "open", (new Vector3(-4.2f, 2.3f, -3.6f), new Vector3(0, 0.7f, -0.1f), 34f) }, { "photo", (new Vector3(10.4f, 1.05f, 0.05f), new Vector3(0, 0.62f, 0.02f), 21f) },
            };
            var only = Arg("-btViews"); var list = only != null ? only.Split(',') : new List<string>(views.Keys).ToArray();
            foreach (string name in list)
            {
                if (!views.TryGetValue(name, out var v)) continue;
                if (name == "open" || name == "seats") foreach (var t in car.GetComponentsInChildren<Transform>()) { if (t.name == "Door_FL") t.localRotation = Quaternion.Euler(0, 62f, 0); if (t.name == "Door_FR") t.localRotation = Quaternion.Euler(0, -62f, 0); if (t.name == "Hatch") t.localRotation = Quaternion.Euler(55f, 0, 0); if (t.name == "Sunroof") t.localRotation = Quaternion.Euler(-8f, 0, 0); }
                cam.fieldOfView = v.fov; cam.transform.position = v.at; if (name == "top") cam.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left); else cam.transform.LookAt(v.look);
                cam.Render(); cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
                File.WriteAllBytes($"{dir}/{spec.id}_{name}.png", tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
            }
            Debug.Log($"[BurningTires] studio {spec.id} done");
        }

        // ---------------------------------------------------------------- checks
        static void Check(CarSpec spec)
        {
            var M = CarGen.Model.For(spec); if (M == null) return; var B = spec.body; var bad = new List<string>(); var info = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GenAssets.PrefabDir}/{spec.id}.prefab"); var lods = prefab.GetComponent<LODGroup>().GetLODs();
            int[] budget = { 130000, 35000, 8000 };
            for (int l = 0; l < 3; l++) { int c = 0; var each = new List<string>(); foreach (var r in lods[l].renderers) { var m = r.GetComponent<MeshFilter>().sharedMesh; int o = 0; for (int s = 0; s < m.subMeshCount; s++) o += (int)m.GetIndexCount(s) / 3; c += o; each.Add($"{r.name} {o}"); } if (l > 0) info.Add(string.Join(" ", each)); info.Add($"LOD{l} {c:N0} triangles"); if (c > budget[l]) bad.Add($"LOD{l} has {c:N0} triangles, the budget is {budget[l]:N0}"); }
            // size: painted panels, lamps and trim of the shell; mirrors and wipers do not count
            var F = M.Bounds(); void Size(string n, float have, float want) { info.Add($"{n} {have:0.000}"); if (Mathf.Abs(have - want) > want * 0.01f) bad.Add($"{n} is {have:0.000} m, should be {want:0.000}"); }
            Size("length", F.size.z, B.length); Size("width", F.size.x, B.width); Size("height", F.max.y, B.roofHeight); info.Add($"widest {M.WidestTag} {M.Widest:0.000}, rearmost {M.RearTag} {M.Rearmost:0.000}"); Debug.Log($"[BurningTires] car check {spec.id} triangles: {M.Made}");
            foreach (var q in M.OutlinePoints) { float e = M.OutlineError(q); info.Add($"({q.x:0.00},{q.y:0.00}) {e * 1000f:0} mm"); if (Mathf.Abs(e) > 0.012f) bad.Add($"the side outline is {e * 1000f:0} mm off at ({q.x:0.00}, {q.y:0.00})"); }
            info.Add($"nose {F.max.z:0.000} tail {F.min.z:0.000}");
            foreach (string w in new[] { "FL", "FR", "RL", "RR" }) { var t = prefab.transform.Find("Wheel " + w).localPosition; info.Add($"{w} {t.x:0.000},{t.y:0.000},{t.z:0.000}"); }
            foreach (var r in lods[0].renderers)
            {
                var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var n = m.normals; var where = new Dictionary<string, int>(); int thin = 0, flip = 0, none = 0, all = 0; for (int i = 0; i < n.Length; i++) if (n[i].sqrMagnitude < 0.5f || float.IsNaN(n[i].x)) none++;
                for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { all++; var c = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); if (c.magnitude < 1e-10f) thin++; else if (Vector3.Dot(c / c.magnitude, (n[t[i]] + n[t[i + 1]] + n[t[i + 2]]).normalized) < -0.3f) { flip++; var w = r.transform.localPosition + v[t[i]]; string k = $"m{s} ({w.x:0.0},{w.y:0.0},{w.z:0.0})"; where.TryGetValue(k, out int c0); where[k] = c0 + 1; } } }
                if (none > 0 || flip > 0 || thin > 0) bad.Add($"{r.name}: {flip} flipped, {thin} empty, {none} without normal of {all}; flipped: {string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(where, k => k.Value), 12), k => k.Key + "x" + k.Value))}"); else info.Add($"{r.name} {all:N0} ({flip} flipped, {thin} empty)");
            }
            var P = spec.physics; info.Add($"mass {P.mass:0} kg, {P.torque * P.peakRpm / 7121f:0} hp, {P.gears.Length} gears, redline {P.redline:0}, top speed {spec.TopSpeed} km/h, PI {spec.PI}");
            // full lock and 60 mm of travel: the tyre against the arch
            float reach = M.TyreClearance(spec.physics.steerMax, 0.06f); info.Add($"tyre clearance {reach * 1000f:0} mm"); if (reach < 0f) bad.Add($"the tyre goes {-reach * 1000f:0} mm through the arch");
            Debug.Log($"[BurningTires] car check {spec.id}: {string.Join("; ", info)}"); foreach (var b in bad) Debug.Log($"[BurningTires] car check {spec.id} FAILED: {b}"); if (bad.Count == 0) Debug.Log($"[BurningTires] car check {spec.id}: all passed");
        }
    }
}
