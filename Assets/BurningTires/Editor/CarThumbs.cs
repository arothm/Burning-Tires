using System.IO;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BurningTires.EditorTools
{
    // Menu pictures of the cars, rendered from the generated prefabs in a small light tent.
    public static class CarThumbs
    {
        const int W = 640, H = 360;

        // keep: only the missing pictures, and those of the cars named in again
        public static void Make(CarRoster roster, bool keep, string[] again = null)
        {
            var root = new GameObject("Thumb Studio"); root.transform.position = new Vector3(0, 5000, 0);
            Vector3 O = root.transform.position;
            var back = new Color(0.0085f, 0.0103f, 0.016f).gamma; // the card's colour
            var camGo = new GameObject("Cam"); camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = back; cam.fieldOfView = 17f; cam.nearClipPlane = 1f; cam.farClipPlane = 60f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            void Lamp(Vector3 at, float i, Color c) { var l = new GameObject("L").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = at; l.transform.LookAt(O + Vector3.up * 0.5f); l.type = LightType.Spot; l.spotAngle = 80f; l.range = 30f; l.intensity = i; l.color = c; l.shadows = LightShadows.None; }
            Lamp(new Vector3(6f, 7f, 7f), 130f, new Color(1f, 0.97f, 0.92f)); Lamp(new Vector3(-8f, 5f, 4f), 90f, new Color(0.85f, 0.92f, 1f)); Lamp(new Vector3(-2f, 6f, -8f), 90f, new Color(1f, 0.8f, 0.62f)); Lamp(new Vector3(0f, 9f, 0f), 60f, Color.white);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            foreach (var spec in roster.cars)
            {
                string path = $"{TextureGen.Dir}/Thumb_{spec.id}.png";
                if (keep && File.Exists(path) && (again == null || System.Array.IndexOf(again, spec.id) < 0)) { spec.thumb = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (spec.thumb) { EditorUtility.SetDirty(spec); continue; } }
                if (!spec.prefab) continue;
                var car = (GameObject)PrefabUtility.InstantiatePrefab(spec.prefab);
                car.transform.SetPositionAndRotation(O, Quaternion.identity);
                foreach (var mb in car.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
                var lg = car.GetComponent<LODGroup>(); if (lg) lg.ForceLOD(0);
                // the paint is a property block at runtime; the prefab's own paint material is the default colour
                var lights = car.GetComponent<CarLights>(); var block = new MaterialPropertyBlock();
                if (lights) foreach (var r in lights.bodies) if (r) { r.GetPropertyBlock(block, 0); block.SetColor("_BaseColor", spec.defaultColor); r.SetPropertyBlock(block, 0); }
                float L = spec.body.length;
                cam.transform.position = O + new Vector3(L * 1.75f, 2.1f, L * 2.35f);
                cam.transform.LookAt(O + new Vector3(0, 0.56f, 0));
                cam.fieldOfView = 2f * Mathf.Atan(L * 0.33f / (cam.transform.position - O).magnitude) * Mathf.Rad2Deg;
                cam.Render(); cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = old;
                Directory.CreateDirectory(TextureGen.Dir);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(car);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.ignoreMipmapLimit = true; imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
                spec.thumb = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                EditorUtility.SetDirty(spec);
            }
            RenderSettings.fog = fog;
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }
    }
}
