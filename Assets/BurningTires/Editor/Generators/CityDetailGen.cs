using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = BurningTires.World.CityLayout;

namespace BurningTires.EditorTools
{
    // Street furniture, and the cells that hold all small geometry. A thing that repeats is a
    // piece: one mesh, drawn with GPU instancing wherever Place put it. Only what is unique to a
    // building is merged, per 75 m cell. CityDetail draws the cells near the camera; bins,
    // benches, news boxes and the like are separate objects a car can knock over (StreetProp).
    public static class CityDetailGen
    {
        public const float Cell = 64f; // eight to a tile
        public const int Prop = 0, Signs = 1, Bulb = 2, Amber = 3, Subs = 4;
        public const int Street = 0, Wall = 1, Big = 2; // the distance bands
        static Dictionary<Vector2Int, MeshBuilder> trims;
        static Tiles tiles;

        // ---------------------------------------------------------------- pieces and places
        class Kind { public string name; public Mesh mesh, far; public float farAt; public Material[] mats; }
        static List<Kind> kinds; static Dictionary<string, int> index;
        static Dictionary<(Vector2Int cell, int band), Dictionary<int, List<Matrix4x4>>> places;
        static Dictionary<(Vector2Int cell, int band), Vector2> tops; // lowest ground, highest point
        static Dictionary<Vector2Int, List<(Knock k, Vector3 p, float yaw)>> loose;
        static Knock[] knocks;
        public static int Placed;

        public static void Begin(Tiles t)
        {
            tiles = t; trims = new Dictionary<Vector2Int, MeshBuilder>(); Placed = 0;
            kinds = new List<Kind>(); index = new Dictionary<string, int>();
            places = new Dictionary<(Vector2Int, int), Dictionary<int, List<Matrix4x4>>>(); tops = new Dictionary<(Vector2Int, int), Vector2>(); loose = new Dictionary<Vector2Int, List<(Knock k, Vector3 p, float yaw)>>();
        }

        static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        // the merged builder of a cell, for shapes that occur once
        public static MeshBuilder At(float x, float z)
        {
            var k = Key(x, z);
            if (!trims.TryGetValue(k, out var mb)) trims[k] = mb = new MeshBuilder(Subs) { packColours = true };
            return mb;
        }

        // Puts a piece somewhere. The mesh is made the first time a name is used.
        // near: street furniture, which switches off earlier than details on buildings.
        public static void Place(string name, Func<MeshBuilder> make, Vector3 p, Quaternion rot, Vector3 scale, bool near)
        {
            if (!index.TryGetValue(name, out int id)) { id = index[name] = kinds.Count; kinds.Add(new Kind { name = name, mesh = GenAssets.SaveMesh(make().ToMesh(name), "Piece_" + name) }); }
            Put(id, p, rot, scale, near ? Street : Wall, p.y + 12f * scale.y);
        }

        // Large things (trees, houses): their own materials and a simpler mesh for the distance
        public static void PlaceBig(string name, Func<(Mesh near, Mesh far, Material[] mats)> make, float farAt, Vector3 p, Quaternion rot, Vector3 scale, float height)
        {
            if (!index.TryGetValue(name, out int id)) { id = index[name] = kinds.Count; var m = make(); kinds.Add(new Kind { name = name, mesh = m.near, far = m.far, farAt = farAt, mats = m.mats }); }
            Put(id, p, rot, scale, Big, p.y + height * scale.y);
        }

        static void Put(int id, Vector3 p, Quaternion rot, Vector3 scale, int band, float top)
        {
            var key = (Key(p.x, p.z), band); Placed++;
            if (!places.TryGetValue(key, out var d)) places[key] = d = new Dictionary<int, List<Matrix4x4>>();
            if (!d.TryGetValue(id, out var l)) d[id] = l = new List<Matrix4x4>();
            l.Add(Matrix4x4.TRS(p, rot, scale));
            if (!tops.TryGetValue(key, out var t)) t = new Vector2(p.y, top); tops[key] = new Vector2(Mathf.Min(t.x, p.y), Mathf.Max(t.y, top));
        }

        // ---------------------------------------------------------------- the furniture, facing +z
        static Color Paint(string h, float s = 0.4f) => BuildingGen.Paint(h, s);
        static Color Paint(Color c, float s = 0.4f) => BuildingGen.Paint(c, s);
        static Color Metal(string h, float s = 0.6f) => BuildingGen.Metal(h, s);
        public static MeshBuilder New() => new MeshBuilder(Subs) { packColours = true };
        static readonly Vector2 O = Vector2.zero;

        // a solid of revolution standing at (x, z): profile of (radius, height)
        public static void Turn(MeshBuilder m, Vector3 at, int seg, params Vector2[] prof)
        {
            var pts = new Vector3[prof.Length, seg]; var uvs = new Vector2[prof.Length, seg]; float len = 0f;
            for (int i = 0; i < prof.Length; i++)
            {
                if (i > 0) len += Vector2.Distance(prof[i], prof[i - 1]);
                for (int j = 0; j < seg; j++)
                {
                    float a = j / (float)seg * Mathf.PI * 2;
                    pts[i, j] = at + new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x);
                    uvs[i, j] = new Vector2(j / (float)seg * Mathf.Max(0.3f, prof[i].x * 6f), len);
                }
            }
            int from = m.v.Count;
            m.Grid(0, pts, uvs, true);
            // outward
            int mid = from + seg * (prof.Length / 2);
            var c = m.v[mid] - at; c.y = 0;
            if (Vector3.Dot(m.n[mid], c) < 0f) m.FlipFrom(from, 0);
        }
        static Vector2 P(float r, float y) => new Vector2(r, y);

        static MeshBuilder Hydrant()
        {
            var m = New(); m.tint = Paint("#c22218", 0.55f);
            Turn(m, Vector3.zero, 16, P(0.17f, 0f), P(0.17f, 0.05f), P(0.115f, 0.07f), P(0.11f, 0.45f), P(0.135f, 0.47f), P(0.135f, 0.51f), P(0.115f, 0.53f), P(0.1f, 0.6f), P(0.05f, 0.66f), P(0.035f, 0.68f), P(0.035f, 0.72f), P(0.001f, 0.725f));
            foreach (int s in new[] { -1, 1 }) { m.Cylinder(0, new Vector3(s * 0.08f, 0.4f, 0), new Vector3(s * 0.19f, 0.4f, 0), 0.05f, 0.05f, 10); m.tint = Metal("#b9b4a4", 0.5f); m.Cylinder(0, new Vector3(s * 0.19f, 0.4f, 0), new Vector3(s * 0.215f, 0.4f, 0), 0.058f, 0.058f, 6); m.tint = Paint("#c22218", 0.55f); }
            m.Cylinder(0, new Vector3(0, 0.36f, 0.08f), new Vector3(0, 0.36f, 0.2f), 0.065f, 0.065f, 10); m.tint = Metal("#b9b4a4", 0.5f); m.Cylinder(0, new Vector3(0, 0.36f, 0.2f), new Vector3(0, 0.36f, 0.23f), 0.075f, 0.075f, 6);
            return m;
        }

        static MeshBuilder Bench(bool back = true)
        {
            var m = New();
            m.tint = Paint("#8a5a34", 0.42f);
            for (int i = 0; i < 5; i++) m.Box(0, new Vector3(0, 0.455f, -0.2f + i * 0.1f), new Vector3(1.8f, 0.035f, 0.08f));
            if (back) for (int i = 0; i < 3; i++) m.Box(0, new Vector3(0, 0.6f + i * 0.12f, -0.27f - i * 0.03f), new Vector3(1.8f, 0.09f, 0.03f), 1f, Quaternion.Euler(-14f, 0, 0));
            m.tint = Metal("#1d2022", 0.5f);
            foreach (float x in new[] { -0.72f, 0f, 0.72f })
            {
                m.Box(0, new Vector3(x, 0.425f, 0f), new Vector3(0.05f, 0.03f, 0.5f));
                m.Box(0, new Vector3(x, 0.21f, 0.19f), new Vector3(0.05f, 0.42f, 0.045f)); m.Box(0, new Vector3(x, 0.21f, -0.2f), new Vector3(0.05f, 0.42f, 0.045f));
                if (back) m.Box(0, new Vector3(x, 0.66f, -0.3f), new Vector3(0.045f, 0.48f, 0.03f), 1f, Quaternion.Euler(-14f, 0, 0));
            }
            foreach (float x in new[] { -0.86f, 0.86f }) { m.Box(0, new Vector3(x, 0.64f, 0f), new Vector3(0.05f, 0.03f, 0.46f)); m.Box(0, new Vector3(x, 0.54f, 0.2f), new Vector3(0.04f, 0.2f, 0.04f)); }
            return m;
        }

        static MeshBuilder Bin()
        {
            var m = New(); m.tint = Paint("#24332c", 0.45f);
            Turn(m, Vector3.zero, 18, P(0.24f, 0.05f), P(0.26f, 0.08f), P(0.265f, 0.8f), P(0.285f, 0.82f), P(0.285f, 0.86f), P(0.2f, 0.87f));
            // slats around the body
            m.tint = Metal("#3b4640", 0.45f);
            for (int i = 0; i < 18; i++) { float a = i / 18f * Mathf.PI * 2; m.Box(0, new Vector3(Mathf.Cos(a) * 0.272f, 0.44f, Mathf.Sin(a) * 0.272f), new Vector3(0.05f, 0.68f, 0.012f), 1f, Quaternion.Euler(0, 90f - a * Mathf.Rad2Deg, 0)); }
            m.tint = Paint("#0b0c0c", 0.1f); m.Disc(0, new Vector3(0, 0.84f, 0), Vector3.up, 0.21f, 16);
            // hood
            m.tint = Paint("#24332c", 0.5f);
            foreach (float s in new[] { -1f, 1f }) m.Box(0, new Vector3(s * 0.24f, 0.98f, 0), new Vector3(0.03f, 0.26f, 0.05f));
            Turn(m, new Vector3(0, 1.08f, 0), 18, P(0.29f, 0f), P(0.29f, 0.03f), P(0.2f, 0.09f), P(0.001f, 0.12f));
            m.tint = Metal("#2a2d2c", 0.4f); m.Cylinder(0, Vector3.zero, Vector3.up * 0.05f, 0.2f, 0.2f, 12);
            return m;
        }

        static MeshBuilder NewsBox(string colour)
        {
            var m = New(); m.tint = Paint(colour, 0.5f);
            m.Box(0, new Vector3(0, 0.62f, 0), new Vector3(0.48f, 0.72f, 0.4f));
            m.Box(0, new Vector3(0, 1.0f, -0.02f), new Vector3(0.5f, 0.06f, 0.44f), 1f, Quaternion.Euler(8f, 0, 0));
            m.tint = Paint("#101214", 0.95f); m.Box(0, new Vector3(0, 0.72f, 0.202f), new Vector3(0.38f, 0.38f, 0.01f));
            m.tint = Metal("#a9acae", 0.6f); m.Box(0, new Vector3(0, 0.49f, 0.21f), new Vector3(0.2f, 0.035f, 0.03f));
            m.tint = Metal("#1d1f21", 0.4f); m.Box(0, new Vector3(0, 0.14f, 0), new Vector3(0.1f, 0.26f, 0.1f)); m.Box(0, new Vector3(0, 0.015f, 0), new Vector3(0.42f, 0.03f, 0.36f));
            return m;
        }

        static MeshBuilder Planter()
        {
            var m = New(); m.tint = Paint("#8f8b83", 0.25f);
            const float w = 1.5f, d = 0.62f, h = 0.52f;
            m.Box(0, new Vector3(0, h / 2, d / 2 - 0.04f), new Vector3(w, h, 0.08f)); m.Box(0, new Vector3(0, h / 2, -d / 2 + 0.04f), new Vector3(w, h, 0.08f));
            m.Box(0, new Vector3(w / 2 - 0.04f, h / 2, 0), new Vector3(0.08f, h, d)); m.Box(0, new Vector3(-w / 2 + 0.04f, h / 2, 0), new Vector3(0.08f, h, d));
            m.tint = Paint("#2a1d14", 0.05f); m.Box(0, new Vector3(0, h - 0.08f, 0), new Vector3(w - 0.1f, 0.04f, d - 0.1f));
            // a clipped shrub: overlapping leafy lumps
            var r = new Rng(77);
            for (int i = 0; i < 9; i++)
            {
                float g = 0.8f + 0.4f * r.Next(); m.tint = Paint(new Color(0.19f * g, 0.33f * g, 0.12f * g), 0.2f);
                m.Dome(0, new Vector3((i / 8f - 0.5f) * (w - 0.36f), h - 0.06f, (r.Next() - 0.5f) * 0.2f), Quaternion.Euler(-90f, r.Next() * 360f, 0), new Vector3(0.2f + r.Next() * 0.06f, 0.2f + r.Next() * 0.06f, 0.24f + r.Next() * 0.16f), 9, 4);
            }
            for (int i = 0; i < 12; i++) { m.tint = Paint(i % 3 == 0 ? "#e0453a" : i % 3 == 1 ? "#f2c23a" : "#e9e3ee", 0.3f); m.Dome(0, new Vector3((r.Next() - 0.5f) * 1.2f, h + 0.2f + r.Next() * 0.1f, 0.12f + r.Next() * 0.1f), Quaternion.Euler(-60f, 0, 0), Vector3.one * 0.035f, 6, 2); }
            return m;
        }

        static MeshBuilder Bollard()
        {
            var m = New();
            m.tint = Metal("#2c2f31", 0.55f); Turn(m, Vector3.zero, 14, P(0.09f, 0f), P(0.09f, 0.04f), P(0.058f, 0.06f), P(0.055f, 0.86f), P(0.068f, 0.88f), P(0.068f, 0.92f), P(0.04f, 0.97f), P(0.001f, 0.98f));
            m.tint = Paint("#e8e8e4", 0.8f); m.Cylinder(0, Vector3.up * 0.72f, Vector3.up * 0.79f, 0.0585f, 0.0585f, 14, false, false);
            return m;
        }

        static MeshBuilder BikeRack(Rng r)
        {
            var m = New(); m.tint = Metal("#a3a7a9", 0.65f);
            for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * 0.75f; m.Tube(0, new[] { new Vector3(x, 0, -0.35f), new Vector3(x, 0.72f, -0.35f), new Vector3(x, 0.86f, -0.2f), new Vector3(x, 0.86f, 0.2f), new Vector3(x, 0.72f, 0.35f), new Vector3(x, 0, 0.35f) }, 0.024f, 8, 3, O); }
            // a couple of parked bicycles
            for (int b = 0; b < 2; b++) Bicycle(m, new Vector3((b * 2 - 1) * 0.75f + 0.12f, 0, 0), b == 0 ? "#2b6ea3" : "#b8342c");
            return m;
        }

        static void Bicycle(MeshBuilder m, Vector3 o, string colour)
        {
            foreach (float z in new[] { -0.52f, 0.52f })
            {
                var c = o + new Vector3(0, 0.34f, z);
                m.tint = Paint("#141414", 0.2f);
                var ring = new List<Vector3>(); for (int k = 0; k <= 20; k++) { float a = k / 20f * Mathf.PI * 2; ring.Add(c + new Vector3(0, Mathf.Cos(a) * 0.325f, Mathf.Sin(a) * 0.325f)); }
                m.Tube(0, ring, 0.018f, 5, 1, O);
                m.tint = Metal("#c4c7c9", 0.7f);
                for (int k = 0; k < 8; k++) { float a = k / 8f * Mathf.PI * 2; m.Cylinder(0, c, c + new Vector3(0, Mathf.Cos(a) * 0.31f, Mathf.Sin(a) * 0.31f), 0.003f, 0.003f, 3, false, false); }
            }
            m.tint = Paint(colour, 0.75f);
            Vector3 bb = o + new Vector3(0, 0.3f, -0.08f), st = o + new Vector3(0, 0.78f, -0.2f), hd = o + new Vector3(0, 0.76f, 0.36f), hl = o + new Vector3(0, 0.62f, 0.4f), rw = o + new Vector3(0, 0.34f, -0.52f), fw = o + new Vector3(0, 0.34f, 0.52f);
            foreach (var (a, b) in new[] { (bb, st), (st, hd), (bb, hl), (bb, rw), (st, rw), (hd, hl), (hl, fw) }) m.Cylinder(0, a, b, 0.017f, 0.017f, 6, false, false);
            m.tint = Paint("#17181a", 0.3f); m.Box(0, st + new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.05f, 0.26f)); m.Cylinder(0, hd + new Vector3(-0.24f, 0.16f, 0.02f), hd + new Vector3(0.24f, 0.16f, 0.02f), 0.014f, 0.014f, 6);
            m.Cylinder(0, hd, hd + new Vector3(0, 0.16f, 0.02f), 0.014f, 0.014f, 6);
        }

        static MeshBuilder Cabinet()
        {
            var m = New(); m.tint = Paint("#6d7a70", 0.35f);
            m.Box(0, new Vector3(0, 0.72f, 0), new Vector3(1.2f, 1.28f, 0.42f)); m.Box(0, new Vector3(0, 1.38f, 0), new Vector3(1.28f, 0.06f, 0.5f));
            m.tint = Paint("#8b8a86", 0.2f); m.Box(0, new Vector3(0, 0.05f, 0), new Vector3(1.3f, 0.1f, 0.5f));
            m.tint = Paint("#4e5a52", 0.35f);
            foreach (float x in new[] { -0.3f, 0.3f }) { m.Box(0, new Vector3(x, 0.72f, 0.212f), new Vector3(0.56f, 1.16f, 0.012f)); for (int i = 0; i < 6; i++) m.Box(0, new Vector3(x, 1.02f + i * 0.04f, 0.222f), new Vector3(0.36f, 0.014f, 0.014f)); }
            m.tint = Metal("#c2c4c4", 0.6f); m.Box(0, new Vector3(0.06f, 0.75f, 0.226f), new Vector3(0.025f, 0.14f, 0.025f));
            return m;
        }

        static MeshBuilder Meter()
        {
            var m = New(); m.tint = Metal("#6c7074", 0.5f);
            m.Cylinder(0, Vector3.zero, Vector3.up * 1.05f, 0.032f, 0.032f, 8, false, false); m.Cylinder(0, Vector3.zero, Vector3.up * 0.03f, 0.08f, 0.08f, 10);
            m.tint = Paint("#33383d", 0.5f); m.Box(0, new Vector3(0, 1.16f, 0), new Vector3(0.17f, 0.24f, 0.13f)); m.Dome(0, new Vector3(0, 1.28f, 0), Quaternion.Euler(-90, 0, 0), new Vector3(0.085f, 0.065f, 0.07f), 10, 4);
            m.tint = Paint("#0f1a16", 0.95f); m.Box(0, new Vector3(0, 1.2f, 0.067f), new Vector3(0.11f, 0.07f, 0.006f));
            return m;
        }

        static MeshBuilder PostBox()
        {
            var m = New(); m.tint = Paint("#1f5c4a", 0.55f);
            m.Box(0, new Vector3(0, 0.72f, 0), new Vector3(0.5f, 0.9f, 0.46f));
            // barrel top
            m.Cylinder(0, new Vector3(-0.25f, 1.17f, 0), new Vector3(0.25f, 1.17f, 0), 0.23f, 0.23f, 18);
            foreach (float x in new[] { -0.2f, 0.2f }) foreach (float z in new[] { -0.18f, 0.18f }) m.Box(0, new Vector3(x, 0.14f, z), new Vector3(0.05f, 0.28f, 0.05f));
            m.tint = Metal("#c9ccc9", 0.6f); m.Box(0, new Vector3(0, 1.17f, 0.232f), new Vector3(0.36f, 0.05f, 0.02f));
            m.tint = Paint("#f0ede2", 0.4f); m.Box(0, new Vector3(0, 0.8f, 0.232f), new Vector3(0.24f, 0.16f, 0.006f));
            return m;
        }

        static MeshBuilder Bags(Rng r)
        {
            var m = New();
            for (int i = 0; i < 4; i++)
            {
                float k = 0.24f + r.Next() * 0.08f; var at = new Vector3((i - 1.5f) * 0.42f, 0, (r.Next() - 0.5f) * 0.3f);
                m.tint = Paint(i == 2 ? "#3c3f42" : "#101112", 0.75f);
                Turn(m, at, 9, P(k * 0.7f, 0f), P(k * 1.08f, k * 0.35f), P(k, k * 0.95f), P(k * 0.55f, k * 1.45f), P(k * 0.14f, k * 1.7f), P(k * 0.2f, k * 1.95f), P(0.001f, k * 1.9f));
            }
            m.tint = Paint("#a07a4c", 0.12f); m.Box(0, new Vector3(0.95f, 0.2f, 0.02f), new Vector3(0.5f, 0.4f, 0.36f), 1f, Quaternion.Euler(0, 24, 0));
            return m;
        }

        static MeshBuilder Board(Rng r)
        {
            var m = New(); m.tint = Paint("#5b3c22", 0.4f);
            foreach (int s in new[] { -1, 1 })
            {
                var q = Quaternion.Euler(s * 14f, 0, 0);
                m.tint = Paint("#5b3c22", 0.4f); m.Box(0, new Vector3(0, 0.5f, -s * 0.13f), new Vector3(0.6f, 1f, 0.03f), 1f, q);
                m.tint = Paint("#16211d", 0.15f); m.Box(0, new Vector3(0, 0.52f, -s * 0.13f) + q * new Vector3(0, 0, -s * 0.017f), new Vector3(0.5f, 0.84f, 0.006f), 1f, q);
                m.tint = Paint("#e9e6da", 0.1f);
                for (int i = 0; i < 4; i++) m.Box(0, new Vector3(0, 0.52f, -s * 0.13f) + q * new Vector3((r.Next() - 0.5f) * 0.05f, 0.28f - i * 0.15f, -s * 0.022f), new Vector3(0.2f + r.Next() * 0.2f, 0.022f, 0.002f), 1f, q);
            }
            return m;
        }

        static MeshBuilder Cone()
        {
            var m = New(); m.tint = Paint("#e2541a", 0.4f); m.Box(0, new Vector3(0, 0.015f, 0), new Vector3(0.4f, 0.03f, 0.4f));
            Turn(m, Vector3.zero, 16, P(0.15f, 0.03f), P(0.115f, 0.24f)); m.tint = Paint("#f3f3ee", 0.7f); Turn(m, Vector3.zero, 16, P(0.115f, 0.24f), P(0.085f, 0.42f)); m.tint = Paint("#e2541a", 0.4f); Turn(m, Vector3.zero, 16, P(0.085f, 0.42f), P(0.035f, 0.7f), P(0.001f, 0.71f));
            return m;
        }

        // glass shelter with a bench and a lit poster panel, 4 m wide, open toward +z
        static MeshBuilder Shelter(int poster)
        {
            var m = New();
            m.tint = Metal("#3a3e42", 0.55f);
            foreach (float x in new[] { -1.95f, -0.65f, 0.65f, 1.95f }) m.Box(0, new Vector3(x, 1.2f, -0.65f), new Vector3(0.07f, 2.4f, 0.07f));
            m.Box(0, new Vector3(1.95f, 1.2f, 0.6f), new Vector3(0.07f, 2.4f, 0.07f));
            m.Box(0, new Vector3(0, 2.46f, 0.05f), new Vector3(4.2f, 0.12f, 1.75f)); m.tint = Paint("#d8dcdc", 0.6f); m.Box(0, new Vector3(0, 2.39f, 0.05f), new Vector3(4f, 0.03f, 1.6f));
            m.tint = Color.white; m.Box(Bulb, new Vector3(0, 2.365f, 0.1f), new Vector3(2.6f, 0.02f, 0.08f));
            // panes: frames with a frosted band (kept opaque and thin, so they cost nothing to draw)
            m.tint = Metal("#5a5f63", 0.6f);
            for (int i = 0; i < 3; i++) { float x = (i - 1) * 1.3f; m.Box(0, new Vector3(x, 0.3f, -0.65f), new Vector3(1.24f, 0.04f, 0.03f)); m.Box(0, new Vector3(x, 2.2f, -0.65f), new Vector3(1.24f, 0.04f, 0.03f)); m.tint = Paint("#b9c8ca", 0.9f); m.Box(0, new Vector3(x, 1.05f, -0.65f), new Vector3(1.23f, 0.1f, 0.012f)); m.Box(0, new Vector3(x, 1.25f, -0.65f), new Vector3(1.23f, 0.03f, 0.012f)); m.tint = Metal("#5a5f63", 0.6f); }
            m.tint = Paint("#9a6a3e", 0.4f); for (int i = 0; i < 3; i++) m.Box(0, new Vector3(-0.3f, 0.47f, -0.48f + i * 0.13f), new Vector3(2.2f, 0.04f, 0.11f));
            m.tint = Metal("#3a3e42", 0.5f); foreach (float x in new[] { -1.2f, 0.6f }) m.Box(0, new Vector3(x, 0.23f, -0.36f), new Vector3(0.06f, 0.46f, 0.3f));
            // the poster case at the end
            m.Box(0, new Vector3(1.95f, 1.2f, 0f), new Vector3(0.14f, 1.9f, 1.2f));
            foreach (int s in new[] { -1, 1 })
            {
                float x = 1.95f + s * 0.075f; int id = (poster + (s > 0 ? 5 : 0)) % TextureGen.ShopNames.Length; float cx = id % 4 / 4f, cy = id / 4 / 6f; m.tint = Color.white;
                // the printed cell turned on its side would be unreadable: show it twice, one above the other
                for (int k = 0; k < 3; k++)
                {
                    float y0 = 0.34f + k * 0.58f, y1 = y0 + 0.55f; var nn = new Vector3(s, 0, 0);
                    int q = m.Add(new Vector3(x, y0, s * 0.54f), nn, new Vector2(cx, cy)); m.Add(new Vector3(x, y1, s * 0.54f), nn, new Vector2(cx, cy + 1f / 6f)); m.Add(new Vector3(x, y1, -s * 0.54f), nn, new Vector2(cx + 0.25f, cy + 1f / 6f)); m.Add(new Vector3(x, y0, -s * 0.54f), nn, new Vector2(cx + 0.25f, cy));
                    m.QuadN(Signs, q, q + 1, q + 2, q + 3);
                }
            }
            return m;
        }

        // a signal on a mast arm reaching out over the road along +z, with a street-name blade
        static MeshBuilder Signal()
        {
            var m = New(); m.tint = Metal("#2b2f31", 0.45f);
            Turn(m, Vector3.zero, 14, P(0.2f, 0f), P(0.2f, 0.06f), P(0.13f, 0.12f), P(0.11f, 0.9f), P(0.085f, 5.9f), P(0.05f, 5.95f), P(0.001f, 5.96f));
            m.Cylinder(0, new Vector3(0, 5.55f, 0), new Vector3(0, 5.85f, 5.6f), 0.065f, 0.04f, 8);
            m.Cylinder(0, new Vector3(0, 4.7f, 0), new Vector3(0, 5.64f, 1.7f), 0.025f, 0.025f, 6, false, false);
            void Head(Vector3 at, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                m.tint = Paint("#141618", 0.4f); m.Box(0, at, new Vector3(0.34f, 1.02f, 0.22f), 1f, q); m.Box(0, at - q * new Vector3(0, 0, 0.1f), new Vector3(0.58f, 1.24f, 0.02f), 1f, q);
                for (int i = 0; i < 3; i++)
                {
                    var c = at + q * new Vector3(0, 0.32f - i * 0.32f, 0.112f);
                    m.tint = i == 1 ? Color.white : i == 0 ? Paint("#3a0c0a", 0.9f) : Paint("#0a2a18", 0.9f);
                    m.Disc(i == 1 ? Amber : 0, c, q * Vector3.forward, 0.115f, 14, new Vector2(0.5f, 0.5f));
                    m.tint = Paint("#141618", 0.35f);
                    // the visor: the top half of a short tube
                    for (int k = 0; k < 7; k++) { float a = (k + 0.5f) / 7f * Mathf.PI; m.Box(0, c + q * new Vector3(Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.13f, 0.08f), new Vector3(0.062f, 0.012f, 0.18f), 1f, q * Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f)); }
                }
            }
            Head(new Vector3(0, 5.25f, 5.2f), 90f); Head(new Vector3(0, 5.25f, 5.2f) - Vector3.right * 0.26f, -90f);
            Head(new Vector3(0, 2.9f, 0) + new Vector3(0.26f, 0, 0), 90f); Head(new Vector3(0, 2.9f, 0) - new Vector3(0.26f, 0, 0), -90f);
            m.tint = Paint("#1d5a40", 0.5f); m.Box(0, new Vector3(0, 5.2f, 2.6f), new Vector3(0.025f, 0.3f, 1.5f)); m.tint = Paint("#eef2ee", 0.5f);
            foreach (int s in new[] { -1, 1 }) { m.Box(0, new Vector3(s * 0.015f, 5.33f, 2.6f), new Vector3(0.004f, 0.012f, 1.44f)); m.Box(0, new Vector3(s * 0.015f, 5.07f, 2.6f), new Vector3(0.004f, 0.012f, 1.44f)); }
            // a street lamp on the same pole, reaching over the junction
            m.tint = Metal("#2b2f31", 0.45f); m.Cylinder(0, new Vector3(0, 5.9f, 0), new Vector3(0, 8.3f, 0), 0.055f, 0.045f, 8, false, true);
            m.Cylinder(0, new Vector3(0, 8.15f, 0), new Vector3(0, 8.4f, 2.6f), 0.035f, 0.03f, 8); m.Box(0, new Vector3(0, 8.4f, 2.85f), new Vector3(0.34f, 0.09f, 0.75f));
            m.tint = Color.white; m.Box(Bulb, new Vector3(0, 8.345f, 2.85f), new Vector3(0.28f, 0.02f, 0.62f));
            // push-button box
            m.tint = Paint("#d9a514", 0.45f); m.Box(0, new Vector3(0, 1.1f, 0.15f), new Vector3(0.12f, 0.24f, 0.09f)); m.tint = Metal("#c7c9ca", 0.7f); m.Disc(0, new Vector3(0, 1.06f, 0.197f), Vector3.forward, 0.03f, 10);
            return m;
        }

        static MeshBuilder Manhole()
        {
            var m = New(); m.tint = Metal("#3b3936", 0.4f);
            m.Disc(0, new Vector3(0, 0.002f, 0), Vector3.up, 0.36f, 24, null, 0.32f);
            m.tint = Metal("#2a2927", 0.35f); m.Disc(0, Vector3.zero, Vector3.up, 0.325f, 24);
            m.tint = Metal("#565350", 0.45f);
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (a * a + b * b < 6) m.Box(0, new Vector3(a * 0.11f, 0.003f, b * 0.11f), new Vector3(0.07f, 0.006f, 0.03f), 1f, Quaternion.Euler(0, ((a + b) & 1) * 90f, 0));
            return m;
        }

        static MeshBuilder Drain()
        {
            var m = New(); m.tint = Paint("#050505", 0.1f); m.Box(0, new Vector3(0, 0.0005f, 0), new Vector3(0.72f, 0.002f, 0.42f));
            m.tint = Metal("#45423e", 0.4f); m.Box(0, new Vector3(0, 0.003f, 0.2f), new Vector3(0.76f, 0.006f, 0.05f)); m.Box(0, new Vector3(0, 0.003f, -0.2f), new Vector3(0.76f, 0.006f, 0.05f));
            for (int i = 0; i <= 9; i++) m.Box(0, new Vector3(-0.36f + i * 0.08f, 0.003f, 0), new Vector3(0.035f, 0.006f, 0.4f));
            return m;
        }

        static MeshBuilder PlazaRing()
        {
            var m = New(); var r = new Rng(88);
            m.tint = Paint("#a39c8e", 0.3f); Turn(m, Vector3.zero, 40, P(2.7f, 0f), P(2.7f, 0.42f), P(2.75f, 0.45f), P(2.75f, 0.52f), P(2.2f, 0.52f), P(2.2f, 0.36f));
            m.tint = Paint("#33241a", 0.05f); m.Disc(0, Vector3.up * 0.38f, Vector3.up, 2.22f, 32);
            for (int k = 0; k < 30; k++) { float a = r.Next() * 6.283f, q = Mathf.Sqrt(r.Next()) * 1.9f, g = 0.8f + r.Next() * 0.4f; m.tint = Paint(new Color(0.2f * g, 0.35f * g, 0.13f * g), 0.2f); m.Dome(0, new Vector3(Mathf.Cos(a) * q, 0.34f, Mathf.Sin(a) * q), Quaternion.Euler(-90, a * 57f, 0), new Vector3(0.3f, 0.3f, 0.3f + r.Next() * 0.4f), 9, 4); }
            return m;
        }

        // two metres of promenade railing along x
        static MeshBuilder Railing()
        {
            var m = New(); m.tint = Metal("#23282b", 0.5f);
            m.Box(0, new Vector3(-1f, 0.52f, 0), new Vector3(0.07f, 1.04f, 0.07f));
            foreach (float h in new[] { 1.05f, 0.16f }) m.Box(0, new Vector3(0, h, 0), new Vector3(2f, h > 1f ? 0.06f : 0.035f, h > 1f ? 0.08f : 0.035f));
            for (int i = 1; i < 8; i++) m.Box(0, new Vector3(-1f + i * 0.25f, 0.6f, 0), new Vector3(0.018f, 0.88f, 0.018f));
            return m;
        }

        // ---------------------------------------------------------------- things a car can knock over
        class Knock { public string name; public MeshBuilder mesh; public Vector3 centre, size; public float mass; public GameObject prefab; }
        static void Knocks(Material[] mats)
        {
            var r = new Rng(4711);
            knocks = new[]
            {
                new Knock { name = "Bin", mesh = Bin(), centre = new Vector3(0, 0.6f, 0), size = new Vector3(0.56f, 1.2f, 0.56f), mass = 28 },
                new Knock { name = "Bench", mesh = Bench(), centre = new Vector3(0, 0.45f, -0.05f), size = new Vector3(1.8f, 0.9f, 0.6f), mass = 55 },
                new Knock { name = "NewsBoxRed", mesh = NewsBox("#b3261e"), centre = new Vector3(0, 0.52f, 0), size = new Vector3(0.5f, 1.04f, 0.42f), mass = 30 },
                new Knock { name = "NewsBoxBlue", mesh = NewsBox("#1f4f8f"), centre = new Vector3(0, 0.52f, 0), size = new Vector3(0.5f, 1.04f, 0.42f), mass = 30 },
                new Knock { name = "Bags", mesh = Bags(r), centre = new Vector3(0.1f, 0.28f, 0), size = new Vector3(2f, 0.56f, 0.6f), mass = 14 },
                new Knock { name = "Board", mesh = Board(r), centre = new Vector3(0, 0.5f, 0), size = new Vector3(0.62f, 1f, 0.5f), mass = 9 },
                new Knock { name = "Bollard", mesh = Bollard(), centre = new Vector3(0, 0.49f, 0), size = new Vector3(0.2f, 0.98f, 0.2f), mass = 35 },
                new Knock { name = "Hydrant", mesh = Hydrant(), centre = new Vector3(0, 0.36f, 0), size = new Vector3(0.34f, 0.72f, 0.34f), mass = 60 },
                new Knock { name = "Cone", mesh = Cone(), centre = new Vector3(0, 0.35f, 0), size = new Vector3(0.36f, 0.7f, 0.36f), mass = 4 },
            };
            foreach (var k in knocks)
            {
                var go = new GameObject("Street_" + k.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider), typeof(StreetProp));
                go.GetComponent<MeshFilter>().sharedMesh = GenAssets.SaveMesh(k.mesh.ToMesh(k.name), "Street_" + k.name);
                go.GetComponent<MeshRenderer>().sharedMaterials = mats;
                var bc = go.GetComponent<BoxCollider>(); bc.center = k.centre; bc.size = k.size; bc.isTrigger = true;
                go.GetComponent<StreetProp>().mass = k.mass;
                System.IO.Directory.CreateDirectory(GenAssets.PrefabDir);
                k.prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{GenAssets.PrefabDir}/Street_{k.name}.prefab");
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
        // 0 bin, 1 bench, 2 and 3 news boxes, 4 bags, 5 board, 6 bollard, 7 hydrant, 8 cone
        public static void Loose(int i, Vector3 p, float yaw) { var k = Key(p.x, p.z); if (!loose.TryGetValue(k, out var l)) loose[k] = l = new List<(Knock, Vector3, float)>(); l.Add((knocks[i], p, yaw)); }
        static void Near(string name, Func<MeshBuilder> make, Vector3 p, float yaw) => Place(name, make, p, Quaternion.Euler(0, yaw, 0), Vector3.one, true);
        public static void Solid(Vector3 p, float yaw, Vector3 size) => tiles.At("Solid", p.x, p.z).Box(0, p + Vector3.up * size.y / 2, size, 1f, Quaternion.Euler(0, yaw, 0));
        public static void Rail(Vector3 p, float yaw, float length) => Place("Railing", Railing, p, Quaternion.Euler(0, yaw, 0), new Vector3(length, 1, 1), true);

        // a planted ring with benches
        public static void Plaza(Vector3 c, Tiles t)
        {
            Near("PlazaRing", PlazaRing, c, 0f); Solid(c, 0, new Vector3(3.9f, 0.6f, 3.9f)); Solid(c, 45, new Vector3(3.9f, 0.6f, 3.9f));
            for (int k = 0; k < 6; k++) { float a = (k + 0.5f) / 6f * 360f; Loose(1, c + Quaternion.Euler(0, a, 0) * Vector3.forward * 6.6f, a + 180f); }
        }

        // Furniture along the pavements of the city blocks, signals at the junctions
        public static void Furnish(L W)
        {
            var r = new Rng(4711); float cy = L.Curb;
            // nothing stands where another road crosses the pavement
            bool Free(Vector3 p) => RoadGen.Free(W, p, 0.1f);
            void Near(string name, Func<MeshBuilder> make, Vector3 p, float yaw, Vector3 solid = default, float back = 0f) { if (!Free(p) || solid.y > 0f && RoadGen.RaceTurn(W, p)) return; CityDetailGen.Near(name, make, p, yaw); if (solid.y > 0f) Solid(p - Quaternion.Euler(0, yaw, 0) * Vector3.forward * back, yaw, solid); }
            void Loose(int i, Vector3 p, float yaw) { if (Free(p)) CityDetailGen.Loose(i, p, yaw); }
            foreach (var b in W.blocks)
            {
                if (b.use == BlockUse.Water || b.use == BlockUse.Yard) continue;
                bool centre = b.core > 0.45f, outer = b.region == Region.OldTown, park = b.use == BlockUse.Park; int n = b.poly.Length;
                // walk round the kerb; corners stay free
                float per = 0f; for (int i = 0; i < n; i++) per += (b.poly[(i + 1) % n] - b.poly[i]).magnitude;
                Vector3 At(float a, float o, out float face, out float bend)
                {
                    a = Mathf.Repeat(a, per); int i = 0; float run = 0f, len; while ((len = (b.poly[(i + 1) % n] - b.poly[i]).magnitude) + run < a && i < n - 1) { run += len; i++; }
                    var p = b.poly[i]; var d = (b.poly[(i + 1) % n] - p) / Mathf.Max(1e-4f, len); var q = p + d * (a - run) + new Vector2(-d.y, d.x) * o; face = Mathf.Atan2(d.y, -d.x) * Mathf.Rad2Deg; // looking at the street
                    var d0 = (p - b.poly[(i - 1 + n) % n]).normalized; var d1 = (b.poly[(i + 2) % n] - b.poly[(i + 1) % n]).normalized; bend = Mathf.Max(a - run < 6f ? Vector2.Angle(d0, d) : 0f, run + len - a < 6f ? Vector2.Angle(d, d1) : 0f); return new Vector3(q.x, cy, q.y);
                }
                for (float a = 7f + r.Next() * 3f; a < per - 4f; a += 5f + r.Next() * 6f)
                {
                    var p0 = At(a, 1f, out float face, out float bend); if (bend > 8f) continue; if (NearLamp(p0)) continue; float u = r.Next(); Vector3 P(float o) => At(a, o, out _, out _); Vector3 Q(float da, float o) => At(a + da, o, out _, out _);
                    if (park) { if (u < 0.2f) Loose(1, P(3.4f), face); else if (u < 0.28f) Loose(0, P(0.8f), face); continue; }
                    if (outer) { if (u < 0.08f) Loose(0, P(0.7f), face); else if (u < 0.16f) Loose(6, P(0.4f), face); else if (u < 0.2f) Loose(5, P(1.9f), face + 90f); else if (u < 0.24f) Loose(4, P(1.5f), face); continue; }
                    if (u < 0.025f) { int poster = r.Int(3) * 7; Near("Shelter" + poster, () => Shelter(poster), P(1.25f), face, new Vector3(4f, 2.4f, 0.12f), 0.65f); a += 5f; }
                    else if (u < 0.11f) Loose(0, P(0.95f), face);
                    else if (u < 0.17f) { Loose(2 + r.Int(2), P(0.95f), face + 180f); if (r.Next() < 0.6f) Loose(2 + r.Int(2), Q(0.62f, 0.95f), face + 180f); }
                    else if (u < 0.25f) Loose(1, P(1.35f), face + 180f);
                    else if (u < 0.29f) Loose(7, P(0.6f), face);
                    else if (u < 0.40f) Near("Planter", Planter, P(1f), face, new Vector3(1.5f, 0.6f, 0.62f));
                    else if (u < (centre ? 0.48f : 0.42f)) { for (int k = 0; k < 4; k++) Loose(6, Q((k - 1.5f) * 1.5f, 0.45f), face); a += 3f; }
                    else if (u < 0.53f) Near("BikeRack", () => BikeRack(new Rng(77)), P(1.2f), face);
                    else if (u < 0.57f) Near("Cabinet", Cabinet, P(0.85f), face + 180f, new Vector3(1.2f, 1.4f, 0.45f));
                    else if (u < 0.61f) Near("PostBox", PostBox, P(0.9f), face + 180f, new Vector3(0.5f, 1.4f, 0.46f));
                    else if (u < 0.78f) { for (int k = 0; k < 3; k++) { var m = At(a + k * 5.5f, 0.5f, out float f2, out float b2); if (b2 < 8f && !NearLamp(m)) Near("Meter", Meter, m, f2 + 180f); } }
                    else if (u < 0.83f) Loose(4, P(1f), face);
                    else if (u < 0.9f) Loose(5, P(4.1f), face + 90f);
                    else if (b.core < 0.8f && r.Next() < 0.6f) Trees.City(P(1.5f), r, false, tiles);
                }
                for (float a = 9f + r.Next() * 8f; a < per - 5f; a += 26f + r.Next() * 12f) { var p = At(a, -0.3f, out float f, out float bend); p.y = 0.013f; if (bend < 5f) CityDetailGen.Near("Drain", Drain, p, f); }
            }
            foreach (var e in W.edges)
            {
                if (e.Sky || !L.Urban(e.region)) continue;
                for (float s = e.trimA + 8f + r.Next() * 20f; s < e.len - e.trimB - 6f; s += 30f + r.Next() * 34f) { if (e.bridge) break; var p = e.At(s, (r.Next() < 0.5f ? -1 : 1) * e.w * (0.16f + 0.1f * r.Next())); if (Mathf.Abs(p.y) < 0.01f) CityDetailGen.Near("Manhole", Manhole, p + Vector3.up * 0.013f, 0f); }
                // signals: on the far right corner of each approach
                foreach (bool atB in new[] { false, true })
                {
                    var n = W.nodes[atB ? e.b : e.a]; if (!n.signal || e.kind < RoadKind.Street || e.kind > RoadKind.Motorway) continue; float s = atB ? e.len - e.trimB + 1f : e.trimA - 1f; int dir = atB ? 1 : -1; s = Mathf.Clamp(s - dir * 2.4f, 1f, e.len - 1f);
                    // where another road's paving is there, it moves back along the approach, else to the left side, else there is none
                    int side = 0; float from = s; foreach (int sd in new[] { 1, -1 }) { for (float m = 0f; m <= 24f && side == 0; m += 2f) { float t = from - dir * m; if (t < 1f || t > e.len - 1f) break; var q = e.At(t, sd * dir * (e.w * 0.5f + 0.95f)); if (RoadGen.Free(W, q) && (m == 0f && sd > 0 || !NearLamp(q))) { s = t; side = sd; } } if (side != 0) break; } if (side == 0) continue;
                    var p = e.At(s, side * dir * (e.w * 0.5f + 0.95f)); p.y += L.Curb; var d = e.Dir(s) * dir * side; float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; // the arm reaches over the road, to the left of the traffic
                    CityDetailGen.Near("Signal", Signal, p, yaw); Solid(p, 0, new Vector3(0.26f, 5f, 0.26f)); var h = p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 8.3f, 2.85f); RoadGen.Lamps.Add(new Vector4(h.x, h.y, h.z, yaw));
                }
            }
            // small roadworks: a few cones at the kerb
            for (int k = 0; k < 60; k++)
            {
                var e = W.edges[r.Int(W.edges.Count)]; if (e.Sky || e.bridge || !L.Urban(e.region) || e.len < 60f || e.kind == RoadKind.Lane) continue; float s = e.len * r.Range(0.35f, 0.55f);
                for (int i = 0; i < 5; i++) CityDetailGen.Loose(8, e.At(s + i * 1.4f, e.w * 0.5f - 0.7f - (i == 0 || i == 4 ? 0f : 1f)) + Vector3.up * 0.012f, r.Next() * 90f);
            }
        }

        static HashSet<Vector2Int> lampCells;
        static bool NearLamp(Vector3 p)
        {
            if (lampCells == null) { lampCells = new HashSet<Vector2Int>(); foreach (var l in WorldGen.LampFeet) for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) lampCells.Add(new Vector2Int(Mathf.RoundToInt(l.x / 1.1f) + i, Mathf.RoundToInt(l.z / 1.1f) + j)); }
            return lampCells.Contains(new Vector2Int(Mathf.RoundToInt(p.x / 1.1f), Mathf.RoundToInt(p.z / 1.1f)));
        }

        public static void Prepare(BuildingGen.Mats m, Material amber) { lampCells = null; Knocks(new[] { m.prop, m.signs, m.bulb, amber }); }

        // one CityDetail per tile
        public static void Emit(BuildingGen.Mats m, Material amber)
        {
            var mats = new[] { m.prop, m.signs, m.bulb, amber }; const int per = 8;
            (int, int) TileOf(Vector2Int c) => (Mathf.FloorToInt(c.x / (float)per), Mathf.FloorToInt(c.y / (float)per));
            var byTile = new Dictionary<(int, int), HashSet<(Vector2Int cell, int band)>>(); void Need(Vector2Int c, int band) { var t = TileOf(c); if (!byTile.TryGetValue(t, out var h)) byTile[t] = h = new HashSet<(Vector2Int, int)>(); h.Add((c, band)); }
            foreach (var k in places.Keys) Need(k.cell, k.band); foreach (var k in trims.Keys) Need(k, Wall); foreach (var k in loose.Keys) Need(k, Street); long trimV = 0; int cellsN = 0;
            foreach (var kv in byTile)
            {
                var root = tiles.Root(kv.Key); var go = new GameObject("Detail"); go.transform.SetParent(root, false); var cd = go.AddComponent<CityDetail>(); cd.materials = mats; cd.amber = amber; var pack = GenAssets.MeshPack($"Trims_{kv.Key.Item1}_{kv.Key.Item2}");
                var local = new Dictionary<int, int>(); var pieces = new List<CityDetail.Piece>(); var cells = new List<CityDetail.Cell>();
                int Local(int id) { if (!local.TryGetValue(id, out int i)) { i = local[id] = pieces.Count; var k = kinds[id]; pieces.Add(new CityDetail.Piece { mesh = k.mesh, far = k.far, farAt = k.farAt, mats = k.mats, shadows = k.name != "Manhole" && k.name != "Drain" }); } return i; }
                foreach (var (key, band) in kv.Value)
                {
                    var cell = new CityDetail.Cell { band = band, centre = new Vector3((key.x + 0.5f) * Cell, 0, (key.y + 0.5f) * Cell), top = 8f, groups = new CityDetail.Group[0] };
                    if (places.TryGetValue((key, band), out var d)) { var g = new List<CityDetail.Group>(); foreach (var q in d) g.Add(new CityDetail.Group { piece = Local(q.Key), at = q.Value.ToArray() }); cell.groups = g.ToArray(); var t = tops[(key, band)]; cell.centre.y = t.x; cell.top = t.y - t.x; }
                    if (band == Wall && trims.TryGetValue(key, out var mb) && mb.Triangles > 0) { string id = $"Trim_{key.x}_{key.y}"; cell.go = WorldGen.Static(go.transform, id, pack.Add(mb.ToMesh(id)), mats, false); trimV += mb.v.Count; }
                    if (band == Street && loose.TryGetValue(key, out var list)) { cell.go = new GameObject($"Street_{key.x}_{key.y}"); cell.go.transform.SetParent(go.transform, false); foreach (var (k, p, yaw) in list) { var o = (GameObject)PrefabUtility.InstantiatePrefab(k.prefab, cell.go.transform); o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); } }
                    cells.Add(cell); cellsN++;
                }
                pack.Save(); cd.pieces = pieces.ToArray(); cd.cells = cells.ToArray();
            }
            Debug.Log($"[BurningTires] Detail: {kinds.Count} pieces, {Placed} placed, {cellsN} cells in {byTile.Count} tiles, {trimV} merged trim vertices");
            trims = null; places = null; tops = null; kinds = null; index = null; loose = null;
        }
    }
}
