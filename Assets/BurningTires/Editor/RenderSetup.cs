using BurningTires.Core;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BurningTires.EditorTools
{
    // PC renderer features beyond SSAO: Light Bouncing (our own screen-space bounce light) and
    // screen-space reflections. The ray-traced Surface Cache GI that came before is removed.
    public static class RenderSetup
    {
        const string PcRenderer = "Assets/Settings/PC_Renderer.asset";

        public static void Apply()
        {
            EditorGraphicsSettings.defaultMeshBufferTarget = default; // raw buffers were only for ray tracing
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, false); // the city is merged per chunk already
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRenderer);
            if (!data) { Debug.LogWarning("[BurningTires] PC renderer not found"); return; }
            Remove<SurfaceCacheGIRendererFeature>(data);
            var bounce = Ensure<LightBounceFeature>(data, "Light Bouncing");
            bounce.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BurningTires/Shaders/LightBounce.shader");
            EditorUtility.SetDirty(bounce);
            Blur(data);
            var ssr = Ensure<ScreenSpaceReflectionRendererFeature>(data, "Screen Space Reflection");
            // active in the asset, so the build keeps their shaders and resources (inactive features
            // are stripped); GraphicsOptions switches them at runtime
            bounce.SetActive(true);
            ssr.SetActive(true);
            EditorUtility.SetDirty(data);
            var phone = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset"); if (phone) { Blur(phone); EditorUtility.SetDirty(phone); }
            AssetDatabase.SaveAssets();
        }

        static void Blur(UniversalRendererData data) { var f = Ensure<SpeedBlurFeature>(data, "Speed Blur"); f.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BurningTires/Shaders/SpeedBlur.shader"); f.SetActive(true); EditorUtility.SetDirty(f); }

        static void Remove<T>(UniversalRendererData data) where T : ScriptableRendererFeature
        {
            for (int i = data.rendererFeatures.Count - 1; i >= 0; i--)
            {
                if (!(data.rendererFeatures[i] is T f)) continue;
                var so = new SerializedObject(data);
                var list = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                list.GetArrayElementAtIndex(i).objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(i);
                if (i < map.arraySize) map.DeleteArrayElementAtIndex(i);
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.RemoveObjectFromAsset(f);
                Object.DestroyImmediate(f, true);
            }
        }

        static T Ensure<T>(UniversalRendererData data, string name) where T : ScriptableRendererFeature
        {
            foreach (var f in data.rendererFeatures) if (f is T t) return t;
            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = name;
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            feature.Create();
            return feature;
        }
    }
}
