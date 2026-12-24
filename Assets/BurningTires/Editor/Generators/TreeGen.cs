using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Trees and bushes: a trunk with limbs, and a crown of leaf cards cut from the plant textures
    // (FoliageTex). The cards' normals point out of the crown, so the tree takes light as one soft
    // mass; vertex colours carry each card's shade (r), how loosely it hangs (g) and how much
    // light reaches it (b). Submeshes: bark, leaves. LOD 0 is for the street, 1 for the distance.
    public static class TreeGen
    {
        public const int Oak = 0, Poplar = 1, Plane = 2, Pine = 3, Palm = 4, Birch = 5, Shrub = 6;

        static Vector3 Rand(System.Random r) { while (true) { var v = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1); if (v.sqrMagnitude < 1f && v.sqrMagnitude > 0.01f) return v.normalized; } }

        // a leaf card from its stem along dir, drooping a little; n: the crown's normal there
        static void Card(MeshBuilder mb, Vector3 at, Vector3 dir, Vector3 side, float len, float wid, Vector3 n, float shade, float light, float droop, int seg)
        {
            int f = mb.v.Count; side = Vector3.ProjectOnPlane(side, dir).normalized; for (int i = 0; i <= seg; i++) { float t = i / (float)seg; var p = at + dir * len * t + Vector3.down * droop * t * t * len; mb.tint = new Color(shade, 0.25f + 0.75f * t, light, 1f); foreach (float s in new[] { -0.5f, 0.5f }) { var q = p + side * wid * s; mb.Add(q, (n + side * s * 0.5f).normalized, new Vector2(s + 0.5f, t)); } }
            for (int i = 0; i < seg; i++) { int k = f + i * 2; mb.Quad(1, k, k + 2, k + 3, k + 1); }
        }

        static void Trunk(MeshBuilder mb, List<Vector3> p, float r0, float r1, int seg, float root = 1.35f)
        {
            mb.tint = new Color(0.5f, 0f, 0.9f, 1f); for (int i = 0; i < p.Count - 1; i++) { float a = Mathf.Lerp(r0, r1, i / (p.Count - 1f)) * (i == 0 ? root : 1f), b = Mathf.Lerp(r0, r1, (i + 1f) / (p.Count - 1f)); mb.Cylinder(0, p[i], p[i + 1], a, b, seg, false, false); }
        }

        public static Mesh Tree(int species, int lod, int seed)
        {
            var r = new System.Random(seed); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var mb = new MeshBuilder(2) { packColours = true }; bool near = lod == 0;
            if (species == Pine) Conifer(mb, near, r); else if (species == Palm) PalmTree(mb, near, r); else if (species == Shrub) Bush(mb, near, r);
            else
            {
                // height of the crown's middle, its radii, the trunk
                var (h, cy, rx, ry, t0) = species switch { Poplar => (13f, 7.4f, 1.75f, 5.6f, 0.2f), Plane => (9.6f, 6.5f, 4.6f, 2.9f, 0.3f), Birch => (10.5f, 6.8f, 2.4f, 3.7f, 0.15f), _ => (10f, 6.4f, 3.5f, 3.4f, 0.27f) };
                var trunk = new List<Vector3>(); float lean = R(-0.25f, 0.25f), lz = R(-0.2f, 0.2f); int tn = near ? 6 : 2; for (int i = 0; i <= tn; i++) { float t = i / (float)tn; trunk.Add(new Vector3(Mathf.Sin(t * 2.3f) * lean, t * cy * (species == Poplar ? 1.3f : 0.95f), Mathf.Sin(t * 1.8f) * lz)); } Trunk(mb, trunk, t0, t0 * 0.4f, near ? 9 : 4);
                var c = new Vector3(trunk[tn].x * 0.8f, cy, trunk[tn].z * 0.8f); int cards = near ? (species == Plane ? 300 : 230) : 46; float size = near ? 1.55f : 3.1f; if (species == Poplar || species == Birch) size *= 0.82f;
                float ph = R(0, 6f); float Lump(Vector3 d) => 1f + 0.15f * Mathf.Sin(d.x * 3.3f + ph) * Mathf.Cos(d.z * 2.9f + ph) + 0.1f * Mathf.Sin(d.y * 5.1f + ph * 2f + d.x * 2f); int limbs = 0;
                for (int i = 0; i < cards; i++)
                {
                    // points spread evenly over the crown, most near its surface
                    float y = 1f - 2f * (i + 0.5f) / cards, a = i * 2.39996f + R(-0.2f, 0.2f), q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); float depth = near ? (i % 4 == 0 ? R(0.35f, 0.65f) : R(0.72f, 0.98f)) : R(0.66f, 0.86f), lump = Lump(d);
                    var rad = new Vector3(rx, d.y < 0f ? ry * 0.72f : ry, rx) * lump * depth; var p = c + Vector3.Scale(d, rad); var n = (Vector3.Scale(d, new Vector3(1f / rx, 1f / ry, 1f / rx)).normalized + Vector3.up * 0.25f).normalized; var dir = (d * 0.75f + Vector3.up * R(-0.15f, 0.5f) + Rand(r) * 0.55f).normalized; var stem = p - dir * size * 0.45f;
                    float light = Mathf.Clamp01(0.18f + 0.82f * Mathf.Pow(depth, 2.2f) * (0.72f + 0.28f * d.y)); Card(mb, stem, dir, Rand(r), size * R(0.85f, 1.25f), size * R(0.85f, 1.15f), n, (float)r.NextDouble(), light, 0.12f, near ? 2 : 1);
                    if (near && limbs < 13 && i % (cards / 13) == 3) { limbs++; var from = Vector3.Lerp(trunk[2], trunk[tn], Mathf.Clamp01((p.y - trunk[2].y) / cy * 0.8f + 0.1f)); mb.tint = new Color(0.5f, 0.05f, 0.6f, 1f); mb.Tube(0, new[] { from, Vector3.Lerp(from, p, 0.5f) + Vector3.up * 0.25f, p }, t0 * 0.26f, 5, 2); }
                }
            }
            mb.tint = Color.white; return mb.ToMesh($"Tree{species}_LOD{lod}");
        }

        static void Conifer(MeshBuilder mb, bool near, System.Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); const float H = 15.5f; Trunk(mb, new List<Vector3> { Vector3.zero, new Vector3(0.05f, H * 0.5f, 0), new Vector3(0, H * 0.96f, 0) }, 0.3f, 0.04f, near ? 8 : 4);
            int levels = near ? 25 : 9; for (int l = 0; l < levels; l++)
            {
                float t = l / (levels - 1f), y = Mathf.Lerp(1.9f, H - 0.9f, t), reach = Mathf.Lerp(3.7f, 0.75f, Mathf.Pow(t, 0.9f)) * R(0.88f, 1.1f); int n = near ? Mathf.RoundToInt(Mathf.Lerp(9f, 6f, t)) : 5;
                for (int i = 0; i < n; i++) { float a = (i + l * 0.37f) / n * 6.2832f + R(-0.2f, 0.2f); var d = new Vector3(Mathf.Cos(a), Mathf.Lerp(-0.12f, 0.45f, t), Mathf.Sin(a)).normalized; var side = Vector3.Cross(Vector3.up, d); var nn = (d + Vector3.up * 0.9f).normalized; float w = Mathf.Max(near ? 0.9f : 1.2f, reach * (near ? 0.86f : 1.4f)); Card(mb, new Vector3(0, y, 0) + d * 0.1f, d, side, reach, w, nn, (float)r.NextDouble(), Mathf.Lerp(0.55f, 1f, t), 0.2f, near ? 2 : 1); if (near) Card(mb, new Vector3(0, y - 0.12f, 0) + d * reach * 0.3f, d, side + Vector3.up * 0.9f, reach * 0.62f, w * 0.5f, nn, (float)r.NextDouble(), Mathf.Lerp(0.45f, 0.9f, t), 0.22f, 1); }
            }
            foreach (float a in new[] { 0f, 90f }) Card(mb, new Vector3(0, H - 1.7f, 0), Vector3.up, Quaternion.Euler(0, a, 0) * Vector3.right, 2.1f, 1.5f, Vector3.up, 0.6f, 1f, 0f, 1);
        }

        static void PalmTree(MeshBuilder mb, bool near, System.Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var p = new List<Vector3>(); int n = near ? 9 : 3; for (int i = 0; i <= n; i++) { float t = i / (float)n; p.Add(new Vector3(0.75f * t * t, 8.8f * t, 0.2f * Mathf.Sin(t * 3f))); } Trunk(mb, p, 0.21f, 0.14f, near ? 10 : 5, 1.5f); var top = p[n];
            int f = near ? 22 : 10; for (int i = 0; i < f; i++) { float a = i * 2.39996f, up = Mathf.Lerp(1.05f, -0.42f, i / (f - 1f)); var d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized; var side = Vector3.Cross(Vector3.up, d).normalized; float len = R(2.7f, 3.3f); Card(mb, top, d, side, len, 1.7f, (Vector3.up * 1.2f + d * 0.5f).normalized, (float)r.NextDouble(), Mathf.Lerp(1f, 0.6f, i / (float)f), 0.42f, near ? 5 : 2); }
        }

        static void Bush(MeshBuilder mb, bool near, System.Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); int n = near ? 30 : 9; for (int i = 0; i < n; i++) { float y = 1f - (i + 0.5f) / n, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y); var d = new Vector3(Mathf.Cos(a) * q, y * 0.8f + 0.1f, Mathf.Sin(a) * q).normalized; Card(mb, d * 0.12f, (d + Rand(r) * 0.35f).normalized, Rand(r), near ? 0.95f : 1.05f, near ? 0.75f : 1.2f, (d + Vector3.up * 0.4f).normalized, (float)r.NextDouble(), 0.5f + 0.5f * y, 0.1f, 1); }
        }
    }

    // Puts trees into the world, with their materials.
    public static class Trees
    {
        static Material bark, birch, palmBark, broad, broadLight, autumn, pine, palm, dry; static Tiles T;
        static Material Leaf(string name, (Texture2D a, Texture2D n) t, string tint, string tint2, float through, float cut = 0.4f)
        {
            var m = GenAssets.Custom(name, "BurningTires/Foliage", t.a); m.SetTexture("_BumpMap", t.n); ColorUtility.TryParseHtmlString(tint, out var c); ColorUtility.TryParseHtmlString(tint2, out var c2); m.SetColor("_Tint", c); m.SetColor("_Tint2", c2); m.SetFloat("_Through", through); m.SetFloat("_Cutoff", cut); m.SetFloat("_Smoothness", 0.32f); EditorUtility.SetDirty(m); return m;
        }
        public static void Prepare(Tiles t)
        {
            T = t; var bk = TextureGen.Bark(); bark = Leaf("Tree_Bark", (bk.albedo, bk.normal), "#ffffff", "#e8e0d4", 0f, 0f); birch = Leaf("Tree_BarkPale", (bk.albedo, bk.normal), "#fffaf0", "#ffffff", 0f, 0f); birch.SetColor("_Tint", new Color(3.4f, 3.5f, 3.6f)); birch.SetColor("_Tint2", new Color(4f, 4f, 4f)); palmBark = Leaf("Tree_BarkPalm", (bk.albedo, bk.normal), "#ffffff", "#ffffff", 0f, 0f); palmBark.SetColor("_Tint", new Color(1.9f, 1.7f, 1.5f)); palmBark.SetColor("_Tint2", new Color(2.1f, 1.9f, 1.6f)); foreach (var b in new[] { bark, birch, palmBark }) { b.SetTextureScale("_BaseMap", new Vector2(2f, 1.5f)); b.SetFloat("_Smoothness", 0.15f); }
            var br = FoliageTex.Broad(); broad = Leaf("Leaves_Green", br, "#a9c68a", "#d8e6a8", 0.9f); broadLight = Leaf("Leaves_Light", br, "#c9dc93", "#f2f3b4", 1.1f); autumn = Leaf("Leaves_Autumn", br, "#ffb45c", "#ffd97a", 1.2f); autumn.SetColor("_Tint", new Color(1.9f, 0.8f, 0.45f)); autumn.SetColor("_Tint2", new Color(2.1f, 1.25f, 0.5f)); dry = Leaf("Leaves_Dry", br, "#cbb98a", "#e8d9a4", 0.6f); pine = Leaf("Leaves_Pine", FoliageTex.Pine(), "#cfe0c8", "#f4f8dc", 0.35f, 0.34f); palm = Leaf("Leaves_Palm", FoliageTex.Palm(), "#dfe9c0", "#ffffe0", 0.8f, 0.34f);
        }

        public static (Mesh near, Mesh far, Material[] mats) Model(int species, int look)
        {
            Mesh M(int lod) => GenAssets.SaveMesh(TreeGen.Tree(species, lod, 700 + species * 31 + look * 7), $"Tree_{species}_{look}_{lod}");
            var leaf = species switch { TreeGen.Pine => pine, TreeGen.Palm => palm, TreeGen.Shrub => look == 2 ? dry : look == 1 ? broadLight : broad, TreeGen.Birch => look == 1 ? autumn : broadLight, TreeGen.Oak => look == 2 ? autumn : broad, _ => broad };
            return (M(0), M(1), new[] { species == TreeGen.Birch ? birch : species == TreeGen.Palm ? palmBark : bark, leaf });
        }

        public static void Put(int species, int look, Vector3 p, float scale, float yaw, bool solid = true)
        {
            if (!RoadGen.Free(WorldGen.Map, p, 0.1f)) return;
            CityDetailGen.PlaceBig($"Tree{species}_{look}", () => Model(species, look), species == TreeGen.Shrub ? 45f : 85f, p, Quaternion.Euler(0, yaw, 0), Vector3.one * scale, species == TreeGen.Shrub ? 1.2f : 15f); if (solid && species != TreeGen.Shrub) CityDetailGen.Solid(p, 0f, new Vector3(0.4f, 3f, 0.4f));
        }

        // a tree for a street, a park or a square, by district
        public static void City(Vector3 p, Rng r, bool park, Tiles t)
        {
            var reg = WorldGen.Map.RegionAt(p.x, p.z); float u = r.Next(); int sp, look = r.Int(2);
            if (reg == Region.Beachfront) sp = park && u < 0.3f ? TreeGen.Plane : TreeGen.Palm; else if (park) { sp = u < 0.34f ? TreeGen.Plane : u < 0.62f ? TreeGen.Oak : u < 0.8f ? TreeGen.Birch : u < 0.92f ? TreeGen.Poplar : TreeGen.Pine; if (sp == TreeGen.Oak && r.Next() < 0.25f) look = 2; } else { sp = u < 0.55f ? TreeGen.Oak : u < 0.8f ? TreeGen.Poplar : TreeGen.Birch; if (sp == TreeGen.Oak && r.Next() < 0.12f) look = 2; }
            Put(sp, look, p, (park ? 0.85f : 0.72f) + r.Next() * 0.35f, r.Next() * 360f);
        }
        public static void Bush(Vector3 p, Rng r, int look = -1) => Put(TreeGen.Shrub, look >= 0 ? look : r.Int(2), p, 0.75f + r.Next() * 0.7f, r.Next() * 360f, false);
    }
}
