using System.IO;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Saving generated meshes and materials as assets.
    public static class GenAssets
    {
        public const string Root = "Assets/BurningTires/Generated";
        public const string MeshDir = Root + "/Meshes", MatDir = Root + "/Materials", PrefabDir = Root + "/Prefabs";

        // CopySerialized leaves the old vertices under the new triangles, so the data is set piece by piece
        static void Copy(Mesh m, Mesh to)
        {
            to.Clear(false); to.indexFormat = m.indexFormat; to.vertices = m.vertices; to.normals = m.normals; to.tangents = m.tangents;
            for (int c = 0; c < 8; c++) { var at = UnityEngine.Rendering.VertexAttribute.TexCoord0 + c; if (!m.HasVertexAttribute(at)) continue; int d = m.GetVertexAttributeDimension(at); var l = new System.Collections.Generic.List<Vector4>(); m.GetUVs(c, l); if (d == 2) to.SetUVs(c, l.ConvertAll(x => (Vector2)x)); else if (d == 3) to.SetUVs(c, l.ConvertAll(x => (Vector3)x)); else to.SetUVs(c, l); }
            if (m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) { if (m.GetVertexAttributeFormat(UnityEngine.Rendering.VertexAttribute.Color) == UnityEngine.Rendering.VertexAttributeFormat.UNorm8) to.colors32 = m.colors32; else to.colors = m.colors; }
            if (m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight)) to.boneWeights = m.boneWeights; to.bindposes = m.bindposes;
            to.subMeshCount = m.subMeshCount; for (int i = 0; i < m.subMeshCount; i++) to.SetIndices(m.GetIndices(i), m.GetTopology(i), i, false); to.bounds = m.bounds; to.UploadMeshData(false);
        }

        public static Mesh SaveMesh(Mesh m, string name)
        {
            Directory.CreateDirectory(MeshDir);
            string path = $"{MeshDir}/{name}.asset";
            m.name = name;
            // overwrite an existing mesh in place: deleting and re-creating it would break every
            // prefab that still references it (a car regenerated alone kept a dangling wheel mesh)
            var have = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (have != null)
            {
                Copy(m, have); have.name = name;
                EditorUtility.SetDirty(have);
                Object.DestroyImmediate(m);
                return have;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // Many small meshes in one asset file, rewritten as a whole
        public class Pack
        {
            readonly string path; readonly System.Collections.Generic.List<Mesh> list = new System.Collections.Generic.List<Mesh>();
            public Pack(string name) { Directory.CreateDirectory(MeshDir); path = $"{MeshDir}/{name}.asset"; }
            public Mesh Add(Mesh m) { list.Add(m); return m; }
            public void Save()
            {
                AssetDatabase.DeleteAsset(path); if (list.Count == 0) return;
                var main = ScriptableObject.CreateInstance<BurningTires.World.MeshPackAsset>(); AssetDatabase.CreateAsset(main, path); foreach (var m in list)
                {
                    // not readable: the game then uploads them in the background instead of in one blocking step
                    var so = new SerializedObject(m); so.FindProperty("m_IsReadable").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.AddObjectToAsset(m, main);
                }
                EditorUtility.SetDirty(main); // written with the next SaveAssets
            }
        }
        public static Pack MeshPack(string name) => new Pack(name);

        // Meshes shared by several cars (wheels, corners): saved once per generation run.
        static readonly System.Collections.Generic.Dictionary<string, Mesh> sharedMeshes = new System.Collections.Generic.Dictionary<string, Mesh>();
        public static void ResetSession() => sharedMeshes.Clear();
        public static Mesh SaveMeshShared(Mesh m)
        {
            string key = m.name;
            if (sharedMeshes.TryGetValue(key, out var have) && have != null) { Object.DestroyImmediate(m); return have; }
            var saved = SaveMesh(m, key);
            sharedMeshes[key] = saved;
            return saved;
        }

        static Material Get(string name, string shader)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var sh = Shader.Find(shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            return m;
        }

        // URP Particles Unlit (vertex colour): alpha-blended (smoke, skid marks) or additive (sparks, flames)
        public static Material Particle(string name, Texture tex, bool additive)
        {
            var m = Get(name, "Universal Render Pipeline/Particles/Unlit");
            foreach (var k in m.shaderKeywords) m.DisableKeyword(k);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", additive ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        // roads, pavements, paint, stone: Lit's maps with wear and rain (Shaders/Ground.hlsl)
        public static Material Ground(string name, Color color, TextureGen.Set? maps, float bump = 1f, float wear = 0.5f, float paint = 0f, float porous = 0.55f, float puddles = 1f, float tiling = 1f)
        {
            var m = Get(name, "BurningTires/Ground"); foreach (var k in m.shaderKeywords) m.DisableKeyword(k); if (maps.HasValue) { m.SetTexture("_BaseMap", maps.Value.albedo); m.SetTexture("_BumpMap", maps.Value.normal); m.SetTexture("_MetallicGlossMap", maps.Value.mask); } else { m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetTexture("_MetallicGlossMap", null); }
            m.SetTextureScale("_BaseMap", Vector2.one * tiling); m.SetTexture("_Noise", TextureGen.WearNoise().albedo); m.SetColor("_BaseColor", color); m.SetFloat("_BumpScale", bump); m.SetFloat("_GlossMapScale", 1f); m.SetFloat("_Wear", wear); m.SetFloat("_Paint", paint); m.SetFloat("_Porous", porous); m.SetFloat("_Puddles", puddles); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        // the river and the sea: colours of their own, so they never turn black without reflections
        public static Material Water(string name, bool sea)
        {
            var m = Get(name, "BurningTires/Water"); foreach (var k in m.shaderKeywords) m.DisableKeyword(k); m.SetTexture("_BumpMap", TextureGen.Ripples().normal); m.SetTextureScale("_BumpMap", Vector2.one);
            m.SetColor("_BaseColor", sea ? new Color(0.09f, 0.27f, 0.31f) : new Color(0.17f, 0.25f, 0.23f)); m.SetColor("_Far", sea ? new Color(0.07f, 0.19f, 0.25f) : new Color(0.12f, 0.18f, 0.19f));
            m.SetFloat("_BumpScale", sea ? 0.8f : 0.6f); m.SetFloat("_Smoothness", 0.93f); m.SetVector("_Flow", sea ? new Vector4(0.006f, 0.011f, -0.009f, 0.007f) : new Vector4(0.03f, 0.003f, 0.012f, -0.008f)); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        public static Material Custom(string name, string shader, Texture tex)
        {
            var m = Get(name, shader);
            m.SetTexture("_BaseMap", tex);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // URP Unlit, transparent: additive glow (beams, rings, light pools) or alpha-blended (icons)
        public static Material Unlit(string name, Color color, Texture tex = null, bool additive = true, bool twoSided = true)
        {
            var m = Get(name, "Universal Render Pipeline/Unlit");
            foreach (var k in m.shaderKeywords) m.DisableKeyword(k);
            m.SetColor("_BaseColor", color);
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", additive ? 1f : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // URP Lit (or Complex Lit with a clear coat) with the generated maps.
        // Makes a material glow and keeps it that way. Unity 6.7 re-derives the _EMISSION keyword from
        // the lighting flags whenever a material is imported again (a platform switch does that), and
        // drops it when the flags are None or the colour is pure black.
        public static void Glow(Material m, Color emission)
        {
            if (emission.maxColorComponent <= 0f) emission = new Color(0.0005f, 0.0005f, 0.0005f); // lamps that code switches on
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.EnableKeyword("_EMISSION");
        }

        // repairs the materials on disk without regenerating anything
        [MenuItem("Burning Tires/Repair Glowing Materials")]
        public static void RepairGlow()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!m || !m.HasProperty("_EmissionColor")) continue;
                var c = m.GetColor("_EmissionColor");
                bool lamp = m.name.StartsWith("Car_Lamp") && m.name != "Car_LampLens" || m.name.StartsWith("Prop_Lens");
                if (c.maxColorComponent <= 0f && !lamp && !(m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap"))) continue;
                Glow(m, c); EditorUtility.SetDirty(m); n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BurningTires] {n} glowing materials repaired");
        }

        public static Material Lit(string name, Color color, TextureGen.Set? maps = null, float tiling = 1f, float metallic = 0f,
                                   float smoothness = 0.5f, float bump = 1f, Color? emission = null, float clearCoat = 0f, float clearCoatSmoothness = 0.95f)
        {
            var m = Get(name, clearCoat > 0f ? "Universal Render Pipeline/Complex Lit" : "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_WorkflowMode", 1f);
            foreach (var k in m.shaderKeywords) m.DisableKeyword(k);
            if (maps.HasValue)
            {
                var s = maps.Value;
                m.SetTexture("_BaseMap", s.albedo);
                m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                m.SetTexture("_BumpMap", s.normal);
                m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
                // mask: R metallic, G occlusion, A smoothness; Smoothness then scales the map
                m.SetTexture("_MetallicGlossMap", s.mask);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.SetFloat("_GlossMapScale", smoothness);
                m.SetTexture("_OcclusionMap", s.mask);
                m.SetFloat("_OcclusionStrength", 1f);
                m.EnableKeyword("_OCCLUSIONMAP");
                if (metallic > 0f) m.SetFloat("_Metallic", metallic);
            }
            if (emission.HasValue)
            {
                Glow(m, emission.Value);
            }
            if (clearCoat > 0f)
            {
                m.SetFloat("_ClearCoat", 1f);
                m.SetFloat("_ClearCoatMask", clearCoat);
                m.SetFloat("_ClearCoatSmoothness", clearCoatSmoothness);
                m.EnableKeyword("_CLEARCOAT");
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
