using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // Collects the world's geometry by tile (512 m, a scene of its own that the game loads around
    // the player) and by layer. Within a tile the meshes are cut into quarters so the camera only
    // draws what it sees. The far layers stay in the main scene: plain versions of the buildings,
    // shown where the real tile is not loaded.
    public class Tiles
    {
        public const float Size = CityLayout.Tile, Sub = 256f;
        public class Layer { public Material[] mats; public bool collider, draw = true, shadows = true, pack, far; }
        readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        readonly Dictionary<(string l, int x, int z), MeshBuilder> parts = new Dictionary<(string, int, int), MeshBuilder>();
        public readonly SortedDictionary<(int x, int z), GameObject> roots = new SortedDictionary<(int x, int z), GameObject>();
        public readonly Dictionary<(int x, int z), GameObject> fars = new Dictionary<(int x, int z), GameObject>();

        public static (int x, int z) TileAt(float x, float z) => (Mathf.FloorToInt(x / Size), Mathf.FloorToInt(z / Size));
        public void Define(string name, Material[] mats, bool collider = false, bool draw = true, bool shadows = true, bool pack = false, bool far = false) => layers[name] = new Layer { mats = mats, collider = collider, draw = draw, shadows = shadows, pack = pack, far = far };

        public MeshBuilder At(string layer, float x, float z)
        {
            var l = layers[layer]; float s = l.far ? Size : Sub; var k = (layer, Mathf.FloorToInt(x / s), Mathf.FloorToInt(z / s));
            if (!parts.TryGetValue(k, out var mb)) parts[k] = mb = new MeshBuilder(l.mats == null ? 1 : l.mats.Length) { packColours = l.pack }; return mb;
        }

        public Transform Root(float x, float z) => Root(TileAt(x, z));
        public Transform Root((int x, int z) t) { if (!roots.TryGetValue(t, out var go) || !go) roots[t] = go = new GameObject($"Tile {t.x} {t.z}"); return go.transform; }

        // meshes to assets and objects; one asset file per tile (thousands of files import slowly)
        public void Emit(Transform farRoot)
        {
            var packs = new Dictionary<string, GenAssets.Pack>(); GenAssets.Pack PackOf(string n) { if (!packs.TryGetValue(n, out var p)) packs[n] = p = GenAssets.MeshPack(n); return p; }
            foreach (var kv in parts)
            {
                var (name, x, z) = kv.Key; var l = layers[name]; if (kv.Value.Triangles == 0) continue;
                var t = l.far ? (x, z) : (Mathf.FloorToInt(x * Sub / Size + 0.001f), Mathf.FloorToInt(z * Sub / Size + 0.001f)); string id = $"{name}_{x}_{z}"; var mesh = PackOf(l.far ? "Far" : $"Tile_{t.Item1}_{t.Item2}").Add(kv.Value.ToMesh(id));
                Transform parent; if (l.far) { if (!fars.TryGetValue(t, out var fg)) { fars[t] = fg = new GameObject($"Far {t.Item1} {t.Item2}"); fg.transform.SetParent(farRoot, false); } parent = fg.transform; } else parent = Root(t);
                if (l.draw)
                {
                    var go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent, false); go.GetComponent<MeshFilter>().sharedMesh = mesh; var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = l.mats; mr.shadowCastingMode = l.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    if (l.collider) go.AddComponent<MeshCollider>().sharedMesh = mesh; GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
                }
                else { var go = new GameObject(id); go.transform.SetParent(parent, false); go.AddComponent<MeshCollider>().sharedMesh = mesh; }
            }
            foreach (var p in packs.Values) p.Save(); parts.Clear();
        }
    }
}
