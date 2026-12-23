using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // The rooms behind the shops, each around a stand at its local origin with the camera at -z:
    //   dealer  a bright hall: polished porcelain, timber slats, a ring light over a turntable
    //   garage  a brick workshop: lift, tool chests, bench with a tool wall, tyre racks
    //   tuning  a dark studio: honeycomb lights, a wall of rims, an engine on a stand
    // They sit far below the city and are switched on only while the player is inside.
    public static class ShowroomGen
    {
        const int Floor = 0, WallA = 1, WallB = 2, Ceil = 3, Prop = 4, Glow = 5, Accent = 6, Glass = 7, Subs = 8;

        public static void Build(Transform root, CarRoster roster, Material prop)
        {
            var parent = new GameObject("Showrooms").transform; parent.SetParent(root, false);
            Dealer(parent, prop, new Vector3(0, -300, 0));
            Garage(parent, prop, roster, new Vector3(120, -300, 0));
            Tuning(parent, prop, roster, new Vector3(240, -300, 0));
        }

        static Color Paint(string h, float s = 0.4f) => BuildingGen.Paint(h, s);
        static Color Paint(Color c, float s = 0.4f) => BuildingGen.Paint(c, s);
        static Color Metal(string h, float s = 0.6f) => BuildingGen.Metal(h, s);
        static Material Emit(string name, Color c, float k) => GenAssets.Lit(name, c * 0.6f, null, 1f, 0f, 0.5f, 1f, c * k);

        // ---------------------------------------------------------------- shell
        class Room
        {
            public MeshBuilder m = new MeshBuilder(Subs) { packColours = true };
            public float w, d0, d1, h; // half width, back (-z), front (+z), height

            void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float tile, bool wall)
            {
                Vector2 T(Vector3 p) => wall ? new Vector2((Mathf.Abs(n.x) > 0.5f ? p.z : p.x) / tile, p.y / tile) : new Vector2(p.x / tile, p.z / tile);
                int i = m.Add(a, n, T(a)); m.Add(b, n, T(b)); m.Add(c, n, T(c)); m.Add(d, n, T(d));
                m.QuadN(sub, i, i + 1, i + 2, i + 3);
            }
            // subdivided so a phone's per-object lights and fog behave
            public void Shell(float floorTile, float wallTile, int side = WallA, int back = WallB)
            {
                m.tint = Color.white;
                Quad(Floor, new Vector3(-w, 0, d0), new Vector3(-w, 0, d1), new Vector3(w, 0, d1), new Vector3(w, 0, d0), Vector3.up, floorTile, false);
                Quad(Ceil, new Vector3(-w, h, d0), new Vector3(-w, h, d1), new Vector3(w, h, d1), new Vector3(w, h, d0), Vector3.down, 2f, false);
                Quad(back, new Vector3(-w, 0, d1), new Vector3(-w, h, d1), new Vector3(w, h, d1), new Vector3(w, 0, d1), Vector3.back, wallTile, true);
                Quad(side, new Vector3(-w, 0, d0), new Vector3(-w, h, d0), new Vector3(-w, h, d1), new Vector3(-w, 0, d1), Vector3.right, wallTile, true);
                Quad(side, new Vector3(w, 0, d0), new Vector3(w, h, d0), new Vector3(w, h, d1), new Vector3(w, 0, d1), Vector3.left, wallTile, true);
                Quad(side, new Vector3(-w, 0, d0), new Vector3(-w, h, d0), new Vector3(w, h, d0), new Vector3(w, 0, d0), Vector3.forward, wallTile, true);
            }
            public void Box(int sub, float x, float y, float z, float sx, float sy, float sz, float yaw = 0f) => m.Box(sub, new Vector3(x, y, z), new Vector3(sx, sy, sz), 1f, Quaternion.Euler(0, yaw, 0));
        }

        static GameObject Finish(Room r, Transform parent, Vector3 at, string type, Material[] mats, Color ambient, float exposure)
        {
            var go = new GameObject("Showroom " + type);
            go.transform.SetParent(parent, false); go.transform.position = at;
            var mesh = GenAssets.SaveMesh(r.m.ToMesh("Room_" + type), "Room_" + type);
            var g = WorldGen.Static(go.transform, "Room", mesh, mats, false);
            g.transform.localPosition = Vector3.zero;
            var s = go.AddComponent<Showroom>();
            s.type = type; s.ambient = ambient; s.exposure = exposure;
            var stand = new GameObject("Stand").transform; stand.SetParent(go.transform, false);
            s.stand = stand;
            var p = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            p.transform.SetParent(go.transform, false); p.transform.localPosition = new Vector3(0, 1.8f, -1.5f);
            p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.ViaScripting; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            p.size = new Vector3(r.w * 2f, 20f, (r.d1 - r.d0) * 1.2f); p.resolution = 256; p.hdr = true; p.importance = 50; p.nearClipPlane = 0.2f; p.farClipPlane = 60f;
            s.probe = p;
            return go;
        }

        static Transform Slot(GameObject room, float x, float z, float yaw)
        {
            var t = new GameObject("Slot").transform; t.SetParent(room.transform, false);
            t.localPosition = new Vector3(x, 0, z); t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static Light Spot(GameObject room, Vector3 at, Vector3 to, float angle, float range, float intensity, Color c, bool shadows = false)
        {
            var l = new GameObject("Spot").AddComponent<Light>();
            l.transform.SetParent(room.transform, false); l.transform.localPosition = at; l.transform.localRotation = Quaternion.LookRotation(to - at);
            l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.5f; l.range = range; l.intensity = intensity; l.color = c;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.85f; l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }
        static Light Fill(GameObject room, Vector3 at, float range, float intensity, Color c)
        {
            var l = new GameObject("Fill").AddComponent<Light>();
            l.transform.SetParent(room.transform, false); l.transform.localPosition = at;
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = c; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        static void Ring(MeshBuilder m, int sub, Vector3 c, float r, float thick, int seg = 64)
        {
            var pts = new List<Vector3>(); for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; pts.Add(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            m.Tube(sub, pts, thick, 8, 1, new Vector2(0.5f, 0.5f));
        }

        static void Turntable(Room r, float radius, int glow)
        {
            var m = r.m;
            m.tint = Metal("#26282b", 0.7f); m.Cylinder(Prop, Vector3.zero, Vector3.up * 0.05f, radius, radius - 0.02f, 64, false, false);
            int from = m.v.Count;
            m.tint = Paint("#1b1c1f", 0.86f); m.Disc(Prop, Vector3.up * 0.05f, Vector3.up, radius - 0.12f, 64);
            for (int i = from; i < m.v.Count; i++) m.uv[i] = new Vector2(m.v[i].x, m.v[i].z) * 0.8f; // metres, not one tile across the disc
            m.tint = Metal("#b9bcbf", 0.8f); m.Disc(Prop, Vector3.up * 0.051f, Vector3.up, radius - 0.02f, 64, null, radius - 0.1f);
            m.tint = Color.white; m.Disc(glow, Vector3.up * 0.006f, Vector3.up, radius + 0.1f, 64, null, radius + 0.04f);
        }

        static void Plant(Room r, float x, float z, float h, Rng q)
        {
            var m = r.m; m.tint = Paint("#d9d7d1", 0.5f); m.Cylinder(Prop, new Vector3(x, 0, z), new Vector3(x, 0.55f, z), 0.24f, 0.33f, 20, true, false);
            m.tint = Paint("#241a12", 0.05f); m.Disc(Prop, new Vector3(x, 0.5f, z), Vector3.up, 0.32f, 16);
            // arching blade leaves
            for (int i = 0; i < 26; i++)
            {
                float a = q.Next() * 360f, len = h * (0.6f + q.Next() * 0.5f), g = 0.75f + q.Next() * 0.5f;
                m.tint = Paint(new Color(0.16f * g, 0.34f * g, 0.13f * g), 0.55f);
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, dir);
                float lean = 0.25f + q.Next() * 0.55f;
                Vector3 P(float t) => new Vector3(x, 0.5f, z) + dir * (len * lean * t * t * 1.1f) + Vector3.up * (len * (t - 0.42f * t * t * lean * 1.4f));
                m.Patch(Prop, (u, v) => P(v) + side * ((u - 0.5f) * 0.11f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(v * 0.92f + 0.08f))), 1, 6, Vector3.up, 0.001f);
                m.Patch(Prop, (u, v) => P(v) + side * ((u - 0.5f) * 0.11f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(v * 0.92f + 0.08f))), 1, 6, Vector3.down, 0.001f);
            }
        }

        // ---------------------------------------------------------------- dealer
        static void Dealer(Transform parent, Material prop, Vector3 at)
        {
            var r = new Room { w = 15f, d0 = -11f, d1 = 12f, h = 5.6f };
            var m = r.m; var q = new Rng(5);
            r.Shell(2.4f, 1f, WallA, WallA);
            Turntable(r, 3.1f, Accent);
            // slatted timber on the back wall, a smooth dark field with the name between
            m.tint = Color.white;
            void Panel(int sub, float x0, float x1, float z, float tile) { var n = Vector3.back; int i = m.Add(new Vector3(x0, 0, z), n, new Vector2(x0 / tile, 0)); m.Add(new Vector3(x0, 5.6f, z), n, new Vector2(x0 / tile, 5.6f / tile)); m.Add(new Vector3(x1, 5.6f, z), n, new Vector2(x1 / tile, 5.6f / tile)); m.Add(new Vector3(x1, 0, z), n, new Vector2(x1 / tile, 0)); m.QuadN(sub, i, i + 1, i + 2, i + 3); }
            Panel(WallB, -15f, -4.6f, 11.8f, 1f); Panel(WallB, 4.6f, 15f, 11.8f, 1f);
            m.tint = Paint("#17181b", 0.62f); r.Box(Prop, 0, 2.8f, 11.86f, 9.2f, 5.6f, 0.2f);
            m.tint = Color.white; r.Box(Glow, 0, 0.05f, 11.7f, 30f, 0.04f, 0.04f);
            foreach (float x in new[] { -4.62f, 4.62f }) r.Box(Glow, x, 2.8f, 11.72f, 0.05f, 5.4f, 0.05f);
            // tall frosted light panels along both sides, between columns
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 5; i++)
                {
                    float z = -8.6f + i * 4.4f;
                    m.tint = Paint("#e9e9e6", 0.35f); r.Box(Prop, s * 14.75f, 2.8f, z - 2.2f, 0.5f, 5.6f, 0.7f);
                    m.tint = Color.white; r.Box(Glass, s * 14.92f, 2.5f, z, 0.06f, 4.2f, 3.2f);
                    m.tint = Metal("#1c1d20", 0.5f); foreach (float e in new[] { -1.63f, 1.63f }) r.Box(Prop, s * 14.88f, 2.5f, z + e, 0.12f, 4.3f, 0.06f);
                    r.Box(Prop, s * 14.88f, 4.65f, z, 0.12f, 0.08f, 3.3f); r.Box(Prop, s * 14.88f, 0.36f, z, 0.12f, 0.08f, 3.3f); r.Box(Prop, s * 14.88f, 2.5f, z, 0.1f, 4.2f, 0.04f);
                }
            // ceiling: softboxes in two rows and a ring over the turntable
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 })
            {
                m.tint = Metal("#1a1b1d", 0.4f); r.Box(Prop, s * 7.2f, 5.5f, -7f + i * 5.4f, 1.7f, 0.12f, 4.2f);
                m.tint = Color.white; r.Box(Glow, s * 7.2f, 5.43f, -7f + i * 5.4f, 1.5f, 0.03f, 4f);
            }
            m.tint = Color.white; Ring(m, Glow, new Vector3(0, 4.6f, 0), 2.7f, 0.05f);
            m.tint = Metal("#2a2b2e", 0.5f); Ring(m, Prop, new Vector3(0, 4.68f, 0), 2.7f, 0.075f);
            for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; m.Cylinder(Prop, new Vector3(Mathf.Cos(a) * 2.7f, 4.7f, Mathf.Sin(a) * 2.7f), new Vector3(Mathf.Cos(a) * 2.7f, 5.6f, Mathf.Sin(a) * 2.7f), 0.008f, 0.008f, 4, false, false); }
            // reception desk
            m.tint = Paint("#e8e6e1", 0.75f); r.Box(Prop, 11.4f, 0.55f, 9.6f, 3.6f, 1.1f, 0.8f, -18f); m.tint = Paint("#1d1e21", 0.8f); r.Box(Prop, 11.4f, 1.12f, 9.6f, 3.8f, 0.05f, 0.95f, -18f);
            m.tint = Color.white; r.Box(Accent, 11.28f, 0.12f, 9.2f, 3.4f, 0.03f, 0.03f, -18f);
            m.tint = Paint("#101113", 0.7f); r.Box(Prop, 11.1f, 1.38f, 9.7f, 0.56f, 0.36f, 0.03f, 160f); r.Box(Prop, 11.1f, 1.2f, 9.72f, 0.05f, 0.14f, 0.05f, 160f);
            // lounge: sofas around a low table
            void Sofa(float x, float z, float yaw)
            {
                var rot = Quaternion.Euler(0, yaw, 0); void B(float ox, float oy, float oz, float sx, float sy, float sz, Color c) { m.tint = c; m.Box(Prop, new Vector3(x, 0, z) + rot * new Vector3(ox, oy, oz), new Vector3(sx, sy, sz), 1f, rot); }
                var leather = Paint("#6b3b24", 0.5f);
                B(0, 0.28f, 0, 2.1f, 0.26f, 0.85f, leather); B(0, 0.6f, -0.36f, 2.1f, 0.5f, 0.2f, leather); B(-1f, 0.46f, 0, 0.18f, 0.42f, 0.85f, leather); B(1f, 0.46f, 0, 0.18f, 0.42f, 0.85f, leather);
                B(-0.45f, 0.45f, 0.04f, 0.86f, 0.12f, 0.7f, Paint("#7a4630", 0.5f)); B(0.45f, 0.45f, 0.04f, 0.86f, 0.12f, 0.7f, Paint("#7a4630", 0.5f));
                foreach (float sx in new[] { -0.95f, 0.95f }) foreach (float sz in new[] { -0.35f, 0.35f }) B(sx, 0.08f, sz, 0.05f, 0.16f, 0.05f, Metal("#b2b4b6", 0.75f));
            }
            Sofa(-12.2f, 9.7f, 160f); Sofa(-13.3f, 6.4f, 95f);
            m.tint = Paint("#2a2b2e", 0.9f); m.Cylinder(Prop, new Vector3(-11.3f, 0.36f, 7.6f), new Vector3(-11.3f, 0.4f, 7.6f), 0.55f, 0.55f, 28); m.tint = Metal("#c0c2c4", 0.8f); m.Cylinder(Prop, new Vector3(-11.3f, 0, 7.6f), new Vector3(-11.3f, 0.36f, 7.6f), 0.03f, 0.03f, 8); m.Cylinder(Prop, new Vector3(-11.3f, 0, 7.6f), new Vector3(-11.3f, 0.02f, 7.6f), 0.3f, 0.3f, 24);
            Plant(r, -14f, 11.1f, 1.7f, q); Plant(r, 14f, 11f, 1.9f, q); Plant(r, -5.4f, 11.2f, 1.4f, q); Plant(r, 5.4f, 11.2f, 1.4f, q);

            var mats = new[]
            {
                GenAssets.Lit("Room_Porcelain", new Color(0.62f, 0.62f, 0.64f), TextureGen.Porcelain(), 1f, 0f, 1f, 0.4f),
                GenAssets.Lit("Room_White", new Color(0.78f, 0.77f, 0.75f), TextureGen.Concrete(), 0.25f, 0f, 1.3f, 0.15f),
                GenAssets.Lit("Room_Slats", Color.white, TextureGen.Slats(), 1f, 0f, 1f, 1f),
                GenAssets.Lit("Room_CeilDark", new Color(0.1f, 0.1f, 0.11f), TextureGen.Concrete(), 1f, 0f, 1f, 0.3f),
                prop, Emit("Room_Glow", new Color(1f, 0.96f, 0.9f), 5f), Emit("Room_AccentOrange", new Color(1f, 0.32f, 0.07f), 6f), Emit("Room_Frost", new Color(0.72f, 0.84f, 1f), 0.9f),
            };
            var go = Finish(r, parent, at, "dealer", mats, new Color(0.4f, 0.41f, 0.45f), 0.75f);
            var hall = go.GetComponent<Showroom>();
            hall.stand.localPosition = Vector3.up * 0.05f;
            hall.slots = new[] { Slot(go, -7.4f, 5.4f, 148f), Slot(go, 7.6f, 6.2f, 214f), Slot(go, 0.8f, 8.6f, 100f), Slot(go, -10.6f, -0.6f, 118f) };
            Spot(go, new Vector3(-4.6f, 5.2f, -5.4f), new Vector3(0, 0.5f, 0), 62f, 16f, 70f, new Color(1f, 0.95f, 0.88f), true);
            Spot(go, new Vector3(4.8f, 5.2f, 3.6f), new Vector3(0, 0.7f, 0), 66f, 14f, 46f, new Color(0.84f, 0.92f, 1f));
            Fill(go, new Vector3(0, 4.4f, 6.8f), 16f, 9f, new Color(1f, 0.95f, 0.88f));
            Fill(go, new Vector3(3.4f, 3.6f, -7.2f), 15f, 7f, new Color(0.95f, 0.97f, 1f));
            hall.extraLights = new[] { Fill(go, new Vector3(-10f, 4.4f, 4f), 13f, 7f, new Color(1f, 0.94f, 0.86f)), Fill(go, new Vector3(10f, 4.4f, 4f), 13f, 7f, new Color(1f, 0.94f, 0.86f)) };
            go.SetActive(false);
        }

        // ---------------------------------------------------------------- workshop furniture
        static void ToolChest(Room r, float x, float z, float yaw, string colour)
        {
            var m = r.m; var o = new Vector3(x, 0, z); var q = Quaternion.Euler(0, yaw, 0);
            void B(float ox, float oy, float oz, float sx, float sy, float sz, Color c) { m.tint = c; m.Box(Prop, o + q * new Vector3(ox, oy, oz), new Vector3(sx, sy, sz), 1f, q); }
            B(0, 0.55f, 0, 1.1f, 0.86f, 0.52f, Paint(colour, 0.72f)); B(0, 1.02f, 0, 1.16f, 0.05f, 0.56f, Paint("#1b1c1e", 0.35f)); B(0, 1.24f, -0.02f, 1.02f, 0.38f, 0.44f, Paint(colour, 0.72f));
            for (int i = 0; i < 5; i++) { float y = 0.22f + i * 0.165f; B(0, y, 0.262f, 1.02f, 0.15f, 0.012f, Paint(colour, 0.78f)); B(0, y + 0.045f, 0.275f, 0.94f, 0.018f, 0.018f, Metal("#c9cbcd", 0.75f)); }
            for (int i = 0; i < 3; i++) { float y = 1.12f + i * 0.115f; B(0, y, 0.202f, 0.96f, 0.1f, 0.01f, Paint(colour, 0.78f)); B(0, y + 0.03f, 0.213f, 0.88f, 0.014f, 0.014f, Metal("#c9cbcd", 0.75f)); }
            m.tint = Paint("#17181a", 0.3f); foreach (float sx in new[] { -0.45f, 0.45f }) foreach (float sz in new[] { -0.18f, 0.18f }) m.Cylinder(Prop, o + q * new Vector3(sx - 0.02f, 0.06f, sz), o + q * new Vector3(sx + 0.02f, 0.06f, sz), 0.06f, 0.06f, 12);
        }

        static void Tyre(MeshBuilder m, Vector3 c, Quaternion q, float rad = 0.32f, float w = 0.22f)
        {
            m.tint = Paint("#141414", 0.22f);
            var prof = new[] { new Vector2(rad * 0.62f, -w * 0.42f), new Vector2(rad * 0.86f, -w * 0.5f), new Vector2(rad * 0.97f, -w * 0.42f), new Vector2(rad, -w * 0.28f), new Vector2(rad, w * 0.28f), new Vector2(rad * 0.97f, w * 0.42f), new Vector2(rad * 0.86f, w * 0.5f), new Vector2(rad * 0.62f, w * 0.42f) };
            const int seg = 28; var pts = new Vector3[prof.Length, seg]; var uv = new Vector2[prof.Length, seg];
            for (int i = 0; i < prof.Length; i++) for (int j = 0; j < seg; j++) { float a = j / (float)seg * Mathf.PI * 2; pts[i, j] = c + q * new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x); uv[i, j] = new Vector2(j / 14f, i * 0.05f); }
            int from = m.v.Count; m.Grid(Prop, pts, uv, true);
            int mid = from + seg * 3; if (Vector3.Dot(m.n[mid], m.v[mid] - c) < 0f) m.FlipFrom(from, Prop);
        }

        static void TyreStack(Room r, float x, float z, int n, Rng q) { for (int i = 0; i < n; i++) Tyre(r.m, new Vector3(x + (q.Next() - 0.5f) * 0.05f, 0.12f + i * 0.225f, z + (q.Next() - 0.5f) * 0.05f), Quaternion.Euler(0, q.Next() * 90f, 0)); }

        static void Drum(Room r, float x, float z, string colour)
        {
            var m = r.m; m.tint = Paint(colour, 0.55f); var o = new Vector3(x, 0, z);
            m.Cylinder(Prop, o, o + Vector3.up * 0.88f, 0.29f, 0.29f, 24, false, false);
            foreach (float y in new[] { 0.02f, 0.3f, 0.58f, 0.87f }) m.Cylinder(Prop, o + Vector3.up * (y - 0.015f), o + Vector3.up * (y + 0.015f), 0.302f, 0.302f, 24);
            m.Disc(Prop, o + Vector3.up * 0.86f, Vector3.up, 0.285f, 24); m.tint = Metal("#b9bbbd", 0.6f); m.Cylinder(Prop, o + new Vector3(0.16f, 0.86f, 0), o + new Vector3(0.16f, 0.89f, 0), 0.035f, 0.035f, 10);
        }

        // car wheels taken from the roster's own prefabs, hung or stood as objects
        static List<(Mesh mesh, Material[] mats)> Wheels(CarRoster roster)
        {
            var l = new List<(Mesh, Material[])>(); var seen = new HashSet<Mesh>();
            foreach (var c in roster.cars)
            {
                if (!c || !c.prefab) continue;
                foreach (var mr in c.prefab.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.name == "Wheel LOD0") { var mesh = mr.GetComponent<MeshFilter>().sharedMesh; if (mesh && seen.Add(mesh)) l.Add((mesh, mr.sharedMaterials)); break; }
            }
            return l;
        }
        static void Wheel(GameObject room, (Mesh mesh, Material[] mats) w, Vector3 at, Quaternion rot)
        {
            var go = new GameObject("Display Wheel", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(room.transform, false); go.transform.localPosition = at; go.transform.localRotation = rot;
            go.GetComponent<MeshFilter>().sharedMesh = w.mesh; go.GetComponent<MeshRenderer>().sharedMaterials = w.mats;
        }

        // ---------------------------------------------------------------- garage
        static void Garage(Transform parent, Material prop, CarRoster roster, Vector3 at)
        {
            var r = new Room { w = 12f, d0 = -10f, d1 = 10f, h = 5f };
            var m = r.m; var q = new Rng(9);
            r.Shell(6f, 3f);
            // painted band along the walls, bay lines on the floor
            m.tint = Paint("#8b2f1c", 0.45f); r.Box(Prop, 0, 1.18f, 9.985f, 24f, 0.1f, 0.03f); r.Box(Prop, -11.985f, 1.18f, 0, 0.03f, 0.1f, 20f); r.Box(Prop, 11.985f, 1.18f, 0, 0.03f, 0.1f, 20f);
            m.tint = Paint("#d9a21c", 0.5f);
            foreach (float x in new[] { -2.7f, 2.7f }) r.Box(Prop, x, 0.003f, 0f, 0.1f, 0.006f, 6.4f); foreach (float z in new[] { -3.2f, 3.2f }) r.Box(Prop, 0, 0.003f, z, 5.5f, 0.006f, 0.1f);
            // steel beams and tube lights
            m.tint = Metal("#454a4d", 0.4f);
            for (int i = 0; i < 4; i++) { float z = -7.5f + i * 5f; r.Box(Prop, 0, 4.78f, z, 24f, 0.05f, 0.26f); r.Box(Prop, 0, 4.92f, z, 24f, 0.26f, 0.05f); r.Box(Prop, 0, 4.97f, z, 24f, 0.05f, 0.26f); foreach (int s in new[] { -1, 1 }) { r.Box(Prop, s * 11.85f, 2.4f, z, 0.05f, 4.8f, 0.24f); r.Box(Prop, s * 11.74f, 2.4f, z, 0.2f, 4.8f, 0.05f); } }
            for (int i = 0; i < 3; i++) foreach (float x in new[] { -5.2f, 0f, 5.2f }) { float z = -5f + i * 5f; m.tint = Paint("#d3d5d4", 0.5f); r.Box(Prop, x, 4.5f, z, 2.5f, 0.07f, 0.3f); m.tint = Color.white; foreach (float o in new[] { -0.08f, 0.08f }) m.Cylinder(Glow, new Vector3(x - 1.2f, 4.44f, z + o), new Vector3(x + 1.2f, 4.44f, z + o), 0.02f, 0.02f, 8); m.tint = Metal("#55595c", 0.5f); foreach (float o in new[] { -1f, 1f }) m.Cylinder(Prop, new Vector3(x + o, 4.5f, z), new Vector3(x + o, 4.8f, z), 0.006f, 0.006f, 4, false, false); }
            // roller door on the left
            m.tint = Metal("#8f9598", 0.45f); for (int i = 0; i < 30; i++) r.Box(Prop, -11.93f, 0.06f + i * 0.125f, 3.6f, 0.06f, 0.115f, 4.2f);
            m.tint = Paint("#d9a21c", 0.45f); foreach (float z in new[] { 1.4f, 5.8f }) r.Box(Prop, -11.9f, 1.9f, z, 0.16f, 3.8f, 0.16f); r.Box(Prop, -11.85f, 3.95f, 3.6f, 0.34f, 0.4f, 4.6f);
            // workbench with a tool wall along the back
            m.tint = Paint("#9c7448", 0.38f); r.Box(Prop, 1.4f, 0.92f, 9.45f, 6.4f, 0.08f, 0.8f);
            m.tint = Metal("#383c3f", 0.4f); foreach (float x in new[] { -1.65f, 0.4f, 2.4f, 4.45f }) { r.Box(Prop, x, 0.44f, 9.15f, 0.07f, 0.88f, 0.07f); r.Box(Prop, x, 0.44f, 9.75f, 0.07f, 0.88f, 0.07f); } r.Box(Prop, 1.4f, 0.25f, 9.45f, 6.2f, 0.04f, 0.7f);
            m.tint = Paint("#2f4a52", 0.3f); r.Box(Prop, 1.4f, 2.05f, 9.95f, 6.4f, 1.7f, 0.04f);
            for (int i = 0; i < 26; i++)
            {
                // spanners, hammers, pliers: a shaft and a head
                float x = -1.5f + i * 0.235f, y = 2.55f - (i % 2) * 0.72f, len = 0.22f + (i * 7 % 5) * 0.05f; bool ham = i % 5 == 0;
                m.tint = ham ? Paint("#a4722f", 0.35f) : i % 3 == 0 ? Paint("#b3261e", 0.5f) : Metal("#c6c9cb", 0.8f); r.Box(Prop, x, y - len / 2, 9.915f, 0.026f, len, 0.02f);
                m.tint = Metal("#b0b3b5", 0.75f); if (ham) r.Box(Prop, x, y, 9.9f, 0.13f, 0.045f, 0.045f); else m.Cylinder(Prop, new Vector3(x, y, 9.925f), new Vector3(x, y, 9.9f), 0.034f, 0.034f, 10);
            }
            m.tint = Metal("#2f6a8f", 0.5f); r.Box(Prop, -0.9f, 1.06f, 9.25f, 0.18f, 0.2f, 0.34f); r.Box(Prop, -0.9f, 1.13f, 9.02f, 0.2f, 0.12f, 0.06f); // vice
            m.tint = Paint("#c33d1f", 0.5f); r.Box(Prop, 0.3f, 1.05f, 9.5f, 0.5f, 0.2f, 0.24f); m.tint = Paint("#f0c02a", 0.5f); r.Box(Prop, 3.6f, 1.09f, 9.5f, 0.36f, 0.28f, 0.26f); m.tint = Paint("#1f1f20", 0.6f); r.Box(Prop, 2.4f, 1.12f, 9.55f, 0.3f, 0.32f, 0.24f);
            for (int i = 0; i < 7; i++) { m.tint = i % 2 == 0 ? Paint("#1c3f77", 0.65f) : Paint("#c9c9c4", 0.6f); m.Cylinder(Prop, new Vector3(4.2f + i * 0.05f - (i % 3) * 0.14f, 0.96f, 9.3f + (i % 3) * 0.13f), new Vector3(4.2f + i * 0.05f - (i % 3) * 0.14f, 1.2f, 9.3f + (i % 3) * 0.13f), 0.045f, 0.045f, 10); }
            ToolChest(r, -3.6f, 9.3f, 180f, "#b01f17"); ToolChest(r, -5f, 9.3f, 180f, "#b01f17"); ToolChest(r, 4.4f, -1.2f, 285f, "#1c1d20");
            // two-post lift on the right
            m.tint = Paint("#1f5f9e", 0.6f);
            foreach (float z in new[] { 2.2f, 5.4f }) { r.Box(Prop, 8.2f, 1.7f, z, 0.34f, 3.4f, 0.3f); r.Box(Prop, 8.2f, 0.03f, z, 0.9f, 0.06f, 0.6f); r.Box(Prop, 8.2f, 0.42f, z, 0.42f, 0.5f, 0.42f); float s = z > 3f ? -1f : 1f; m.Box(Prop, new Vector3(7.6f, 0.2f, z + s * 0.45f), new Vector3(1.3f, 0.09f, 0.12f), 1f, Quaternion.Euler(0, s * 28f, 0)); m.Box(Prop, new Vector3(8.8f, 0.2f, z + s * 0.45f), new Vector3(1.3f, 0.09f, 0.12f), 1f, Quaternion.Euler(0, -s * 28f, 0)); }
            r.Box(Prop, 8.2f, 3.45f, 3.8f, 0.24f, 0.14f, 3.5f);
            // tyres, drums, shelves, compressor, jack
            TyreStack(r, 10.9f, 9f, 5, q); TyreStack(r, 10.1f, 9.1f, 4, q); TyreStack(r, 10.7f, 8.15f, 3, q);
            Drum(r, -11.2f, 9.3f, "#1d4f8a"); Drum(r, -10.5f, 9.4f, "#8a1f1a"); Drum(r, -11.2f, 8.6f, "#2c2e30");
            m.tint = Metal("#5a5f62", 0.45f); foreach (float x in new[] { 6.2f, 8.8f }) foreach (float z in new[] { 9.35f, 9.85f }) r.Box(Prop, x, 1.2f, z, 0.05f, 2.4f, 0.05f);
            for (int i = 0; i < 4; i++) { float y = 0.3f + i * 0.65f; m.tint = Metal("#6a6f72", 0.45f); r.Box(Prop, 7.5f, y, 9.6f, 2.65f, 0.035f, 0.56f); for (int k = 0; k < 4; k++) { string[] cs = { "#a07a4c", "#8c6a42", "#30506a", "#b08a55", "#6a2620" }; float h = 0.22f + q.Next() * 0.24f, w = 0.36f + q.Next() * 0.2f; m.tint = Paint(cs[q.Int(5)], 0.2f); r.Box(Prop, 6.6f + k * 0.62f, y + 0.02f + h / 2, 9.6f, w, h, 0.42f); } }
            m.tint = Paint("#b01f17", 0.6f); m.Cylinder(Prop, new Vector3(-7.7f, 0.45f, 9.4f), new Vector3(-6.4f, 0.45f, 9.4f), 0.26f, 0.26f, 22); m.tint = Paint("#1b1c1e", 0.4f); r.Box(Prop, -7.05f, 0.86f, 9.4f, 0.7f, 0.32f, 0.36f); foreach (float x in new[] { -7.4f, -6.7f }) m.Cylinder(Prop, new Vector3(x, 0.1f, 9.1f), new Vector3(x, 0.1f, 9.16f), 0.1f, 0.1f, 14);
            m.tint = Paint("#c33d1f", 0.6f); r.Box(Prop, -4.6f, 0.12f, -0.8f, 0.34f, 0.12f, 1.1f, 32f); m.tint = Metal("#c4c6c8", 0.7f); m.Cylinder(Prop, new Vector3(-4.86f, 0.16f, -1.24f), new Vector3(-5.3f, 0.95f, -1.95f), 0.018f, 0.018f, 8);
            // wall clock
            m.tint = Paint("#ece9e0", 0.6f); m.Cylinder(Prop, new Vector3(-3.4f, 3.4f, 9.98f), new Vector3(-3.4f, 3.4f, 9.93f), 0.32f, 0.32f, 28); m.tint = Paint("#111214", 0.5f); r.Box(Prop, -3.4f, 3.5f, 9.92f, 0.022f, 0.22f, 0.006f); r.Box(Prop, -3.33f, 3.4f, 9.918f, 0.15f, 0.022f, 0.006f);

            var mats = new[]
            {
                GenAssets.Lit("Room_Epoxy", Color.white, TextureGen.Epoxy(), 1f, 0f, 1f, 0.6f),
                GenAssets.Lit("Room_Brick", Color.white, TextureGen.RoomBrick(), 1f, 0f, 1f, 1f),
                GenAssets.Lit("Room_BrickPainted", new Color(1.1f, 1.08f, 1.02f), TextureGen.RoomBrick(), 1f, 0f, 1f, 1f),
                GenAssets.Lit("Room_CeilConcrete", new Color(0.42f, 0.41f, 0.4f), TextureGen.Concrete(), 1f, 0f, 1f, 1f),
                prop, Emit("Room_Tube", new Color(0.95f, 0.98f, 1f), 8f), Emit("Room_AccentOrange", new Color(1f, 0.32f, 0.07f), 6f), Emit("Room_Frost", new Color(0.72f, 0.84f, 1f), 0.9f),
            };
            var go = Finish(r, parent, at, "garage", mats, new Color(0.34f, 0.34f, 0.36f), 1.1f);
            var s2 = go.GetComponent<Showroom>();
            s2.slots = new[] { Slot(go, -7.2f, 5.2f, 148f), Slot(go, 8.2f, 3.8f, 90f), Slot(go, -8.3f, -1.2f, 118f) };
            var wheels = Wheels(roster);
            for (int i = 0; i < 4 && wheels.Count > 0; i++) Wheel(go, wheels[i % wheels.Count], new Vector3(3.2f + i * 0.72f, 0.33f, 8.55f), Quaternion.Euler(0, 82f, 12f));
            Spot(go, new Vector3(-3.8f, 4.7f, -5.2f), new Vector3(0, 0.5f, 0), 68f, 15f, 58f, new Color(1f, 0.93f, 0.82f), true);
            Spot(go, new Vector3(3.8f, 4.6f, 3.4f), new Vector3(0, 0.7f, 0), 70f, 13f, 34f, new Color(0.88f, 0.95f, 1f));
            Fill(go, new Vector3(0.5f, 4f, 7f), 13f, 9f, new Color(0.95f, 0.98f, 1f));
            Fill(go, new Vector3(3f, 3.4f, -7f), 13f, 5f, new Color(1f, 0.95f, 0.88f));
            s2.extraLights = new[] { Fill(go, new Vector3(-8f, 4f, 4f), 11f, 7f, new Color(0.95f, 0.98f, 1f)), Fill(go, new Vector3(8.4f, 4f, 5f), 11f, 7f, new Color(0.95f, 0.98f, 1f)) };
            go.SetActive(false);
        }

        // ---------------------------------------------------------------- tuning shop
        static void Tuning(Transform parent, Material prop, CarRoster roster, Vector3 at)
        {
            var r = new Room { w = 12f, d0 = -10f, d1 = 9.5f, h = 4.8f };
            var m = r.m; var q = new Rng(13);
            r.Shell(6f, 2f, WallA, WallA);
            Turntable(r, 2.9f, Accent);
            // honeycomb ceiling lights
            m.tint = Color.white;
            const float hr = 1.15f; float dx = hr * 1.7320508f, dz = hr * 1.5f;
            for (int row = -4; row <= 4; row++)
                for (int col = -4; col <= 4; col++)
                {
                    var c = new Vector3((col + (row & 1) * 0.5f) * dx, 4.55f, row * dz + 0.4f);
                    if (new Vector2(c.x / 7.2f, (c.z - 0.4f) / 6.4f).sqrMagnitude > 1f) continue;
                    // each cell draws three of its six sides, its neighbours draw the rest
                    for (int e = 0; e < 3; e++)
                    {
                        float a0 = (30f + e * 60f) * Mathf.Deg2Rad, a1 = (90f + e * 60f) * Mathf.Deg2Rad;
                        var p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * hr; var p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * hr;
                        m.Box(Glow, (p0 + p1) / 2, new Vector3(0.045f, 0.03f, (p1 - p0).magnitude - 0.05f), 1f, Quaternion.LookRotation(p1 - p0));
                    }
                }
            // back wall: backlit niches full of rims
            m.tint = Paint("#121315", 0.5f); r.Box(Prop, 0, 2.4f, 9.4f, 24f, 4.8f, 0.2f);
            m.tint = Paint("#24262a", 0.4f);
            for (int i = 0; i <= 8; i++) r.Box(Prop, -5.6f + i * 1.4f, 2.35f, 9.05f, 0.05f, 2.7f, 0.55f); for (int i = 0; i <= 3; i++) r.Box(Prop, 0, 1f + i * 0.9f, 9.05f, 11.25f, 0.05f, 0.55f);
            m.tint = Color.white; for (int i = 0; i <= 2; i++) r.Box(Accent, 0, 1.86f + i * 0.9f, 9.24f, 11.1f, 0.025f, 0.025f);
            // accent lines round the walls
            foreach (int s in new[] { -1, 1 }) { r.Box(Accent, s * 11.95f, 0.12f, 0, 0.03f, 0.04f, 19f); r.Box(Accent, s * 11.95f, 3.9f, 0, 0.03f, 0.03f, 19f); }
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { m.tint = Paint("#1c1e21", 0.55f); r.Box(Prop, s * 11.9f, 2f, -7f + i * 4.6f, 0.1f, 3.4f, 4.3f); m.tint = Color.white; }
            ToolChest(r, -8.8f, 8.5f, 172f, "#17181b"); ToolChest(r, -10.1f, 8.4f, 172f, "#d2541a"); ToolChest(r, 8.7f, 8.5f, 188f, "#17181b"); ToolChest(r, 9.95f, 8.4f, 188f, "#17181b");
            TyreStack(r, 7.6f, 6.4f, 4, q); TyreStack(r, 8.4f, 6.9f, 3, q); TyreStack(r, -7.7f, 6.2f, 4, q);
            Engine(r, new Vector3(5.4f, 0, 4.3f), 210f);
            // air bottles and a parts trolley
            foreach (float x in new[] { -5.5f, -5.15f }) { m.tint = Paint(x < -5.3f ? "#1f5fb0" : "#d8d8d4", 0.7f); m.Cylinder(Prop, new Vector3(x, 0.02f, 6.9f), new Vector3(x, 0.86f, 6.9f), 0.12f, 0.12f, 18, true, false); m.Dome(Prop, new Vector3(x, 0.86f, 6.9f), Quaternion.Euler(-90, 0, 0), new Vector3(0.12f, 0.12f, 0.1f), 16, 5); m.tint = Metal("#cfa94a", 0.75f); m.Cylinder(Prop, new Vector3(x, 0.95f, 6.9f), new Vector3(x, 1.04f, 6.9f), 0.025f, 0.025f, 8); }
            m.tint = Metal("#8a8f92", 0.6f); foreach (float y in new[] { 0.3f, 0.86f }) r.Box(Prop, -5.6f, y, 4.2f, 0.95f, 0.03f, 0.55f, 20f); foreach (float sx in new[] { -0.44f, 0.44f }) foreach (float sz in new[] { -0.24f, 0.24f }) { var o = Quaternion.Euler(0, 20, 0) * new Vector3(sx, 0, sz); r.Box(Prop, -5.6f + o.x, 0.46f, 4.2f + o.z, 0.03f, 0.84f, 0.03f, 20f); }
            // a turbocharger on the trolley
            m.tint = Metal("#a9adb0", 0.7f); m.Cylinder(Prop, new Vector3(-5.8f, 1.02f, 4.2f), new Vector3(-5.6f, 1.02f, 4.27f), 0.14f, 0.14f, 20); m.tint = Metal("#6b4a35", 0.45f); m.Cylinder(Prop, new Vector3(-5.5f, 1.02f, 4.3f), new Vector3(-5.35f, 1.02f, 4.36f), 0.12f, 0.12f, 20); m.tint = Metal("#caa35a", 0.6f); m.Cylinder(Prop, new Vector3(-5.62f, 1.02f, 4.26f), new Vector3(-5.48f, 1.02f, 4.31f), 0.06f, 0.06f, 14);

            var mats = new[]
            {
                GenAssets.Lit("Room_EpoxyDark", new Color(0.42f, 0.43f, 0.46f), TextureGen.Epoxy(), 1f, 0f, 1.12f, 0.5f),
                GenAssets.Lit("Room_Charcoal", new Color(0.13f, 0.135f, 0.15f), TextureGen.Concrete(), 1f, 0f, 1.4f, 0.6f),
                GenAssets.Lit("Room_Charcoal", new Color(0.13f, 0.135f, 0.15f), TextureGen.Concrete(), 1f, 0f, 1.4f, 0.6f),
                GenAssets.Lit("Room_CeilBlack", new Color(0.035f, 0.035f, 0.04f), TextureGen.Concrete(), 1f, 0f, 1f, 0.4f),
                prop, Emit("Room_Hex", new Color(0.93f, 0.97f, 1f), 7f), Emit("Room_AccentOrange", new Color(1f, 0.32f, 0.07f), 6f), Emit("Room_Frost", new Color(0.72f, 0.84f, 1f), 0.9f),
            };
            var go = Finish(r, parent, at, "tuning", mats, new Color(0.17f, 0.175f, 0.21f), 0.65f);
            var s2 = go.GetComponent<Showroom>(); s2.stand.localPosition = Vector3.up * 0.05f; s2.slots = new Transform[0];
            var wheels = Wheels(roster);
            for (int i = 0; i < 8 && wheels.Count > 0; i++) for (int k = 0; k < 3; k++) Wheel(go, wheels[(i * 3 + k * 5) % wheels.Count], new Vector3(-4.9f + i * 1.4f, 1.36f + k * 0.9f, 8.98f), Quaternion.Euler(0, i % 2 == 0 ? 90f : 84f, 0));
            Spot(go, new Vector3(-3.6f, 4.4f, -5f), new Vector3(0, 0.5f, 0), 68f, 15f, 52f, new Color(0.96f, 0.98f, 1f), true);
            Spot(go, new Vector3(3.4f, 4.4f, 3.4f), new Vector3(0, 0.7f, 0), 72f, 13f, 44f, new Color(1f, 0.62f, 0.36f));
            Fill(go, new Vector3(0, 4f, 0.4f), 11f, 8f, new Color(0.93f, 0.97f, 1f));
            Fill(go, new Vector3(0, 2.6f, 7.6f), 9f, 6f, new Color(1f, 0.8f, 0.62f));
            s2.extraLights = new[] { Fill(go, new Vector3(-8f, 3.6f, 4f), 9f, 4f, new Color(1f, 0.55f, 0.3f)), Fill(go, new Vector3(8f, 3.6f, 4f), 9f, 4f, new Color(1f, 0.55f, 0.3f)) };
            go.SetActive(false);
        }

        // an inline engine on a rolling stand: block, head, cam cover, intake runners, pulleys, exhaust
        static void Engine(Room r, Vector3 at, float yaw)
        {
            var m = r.m; var rot = Quaternion.Euler(0, yaw, 0);
            void B(float x, float y, float z, float sx, float sy, float sz, Color c) { m.tint = c; m.Box(Prop, at + rot * new Vector3(x, y, z), new Vector3(sx, sy, sz), 1f, rot); }
            void C(Vector3 a, Vector3 b, float rad, Color c, int seg = 18) { m.tint = c; m.Cylinder(Prop, at + rot * a, at + rot * b, rad, rad, seg); }
            var frame = Paint("#c33d1f", 0.55f);
            B(0, 0.12f, 0.3f, 0.08f, 0.08f, 1f, frame); B(-0.38f, 0.12f, -0.25f, 0.08f, 0.08f, 0.9f, frame); B(0.38f, 0.12f, -0.25f, 0.08f, 0.08f, 0.9f, frame); B(0, 0.12f, 0.1f, 0.84f, 0.08f, 0.08f, frame); B(0, 0.55f, 0.62f, 0.1f, 0.9f, 0.1f, frame);
            B(0, 0.86f, 0f, 0.42f, 0.46f, 0.66f, Metal("#7d8285", 0.45f)); B(0, 0.58f, 0f, 0.34f, 0.12f, 0.62f, Metal("#3a3d40", 0.4f));
            B(0, 1.16f, 0f, 0.4f, 0.16f, 0.64f, Metal("#a7abae", 0.6f)); B(0, 1.29f, 0f, 0.34f, 0.1f, 0.6f, Paint("#a31d16", 0.6f)); for (int i = 0; i < 5; i++) B(0, 1.345f, -0.24f + i * 0.12f, 0.26f, 0.015f, 0.03f, Paint("#8a1712", 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float z = -0.24f + i * 0.16f;
                m.tint = Metal("#c9cccf", 0.8f); m.Tube(Prop, new[] { at + rot * new Vector3(0.2f, 1.14f, z), at + rot * new Vector3(0.34f, 1.18f, z), at + rot * new Vector3(0.44f, 1.3f, z), at + rot * new Vector3(0.44f, 1.42f, z) }, 0.036f, 10, 3, Vector2.zero);
                m.tint = Metal("#8a6a50", 0.5f); m.Tube(Prop, new[] { at + rot * new Vector3(-0.2f, 1.12f, z), at + rot * new Vector3(-0.34f, 1.08f, z), at + rot * new Vector3(-0.38f, 0.92f, z * 0.6f), at + rot * new Vector3(-0.36f, 0.72f, z * 0.2f) }, 0.028f, 10, 3, Vector2.zero);
            }
            C(new Vector3(0.44f, 1.45f, -0.34f), new Vector3(0.44f, 1.45f, 0.34f), 0.075f, Metal("#c9cccf", 0.8f));
            var pul = Metal("#2c2e30", 0.5f); C(new Vector3(0, 0.76f, -0.34f), new Vector3(0, 0.76f, -0.4f), 0.11f, pul); C(new Vector3(0.18f, 1.0f, -0.34f), new Vector3(0.18f, 1.0f, -0.4f), 0.06f, pul); C(new Vector3(-0.17f, 1.02f, -0.34f), new Vector3(-0.17f, 1.02f, -0.4f), 0.07f, pul); C(new Vector3(0, 1.2f, -0.34f), new Vector3(0, 1.2f, -0.38f), 0.09f, Metal("#b9bcbe", 0.7f));
            C(new Vector3(0.24f, 0.8f, -0.12f), new Vector3(0.36f, 0.76f, -0.12f), 0.05f, Paint("#e8e4d8", 0.6f)); C(new Vector3(-0.28f, 0.98f, -0.25f), new Vector3(-0.28f, 0.98f, -0.05f), 0.075f, Metal("#9a9ea1", 0.6f));
        }
    }
}
