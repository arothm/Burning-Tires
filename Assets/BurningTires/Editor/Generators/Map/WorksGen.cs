using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;
using E = BurningTires.World.CityLayout.Edge;

namespace BurningTires.EditorTools
{
    // Civil works: tunnels where a road runs deep below the natural hill (a vault in the cutting
    // with the hill put back over it), and the freight railway between the motorway and the
    // Industrial Belt with its sidings, parked wagons and a level crossing.
    public static class WorksGen
    {
        static Tiles T; static WorldPlan P; static CityLayout W;
        struct Tunnel { public E e; public float a, b; }
        static readonly List<Tunnel> tunnels = new List<Tunnel>();
        const float Wall = 4.4f, Rise = 2.4f, Shell = 8.2f; // walls, vault above them, top of the portal
        static float Smooth(float a, float b, float x) => WorldPlan.Smooth(a, b, x);

        static float Depth(E e, float s) { var p = e.At(s); return P.LandHeight(p.x, p.z) - p.y; }

        // before the roads are drawn: lamps stay out of tunnels
        public static void Plan(WorldPlan p)
        {
            P = p; W = p.W; tunnels.Clear(); float total = 0f;
            foreach (var e in W.edges)
            {
                if (e.Sky || e.kind == RoadKind.Runway || e.kind == RoadKind.Track || e.len < 90f) continue; float on = -1f, end = e.len - e.trimB - 14f;
                for (float s = e.trimA + 14f; ; s += 4f)
                {
                    bool ok = s < end && Depth(e, s) > 10.2f && Vector2.Dot(e.Dir(s), e.Dir(Mathf.Min(e.len, s + 12f))) > 0.985f; if (ok) { var q = e.At(s); ok = !W.Nearest(q.x, q.z, out var o, 62f, float.NaN, x => x != e) ; }
                    if (ok && on < 0f) on = s; if (!ok && on >= 0f) { if (s - 4f - on >= 56f) { tunnels.Add(new Tunnel { e = e, a = on, b = s - 4f }); total += s - 4f - on; } on = -1f; } if (s >= end) break;
                }
            }
            Debug.Log($"[BurningTires] tunnels: {tunnels.Count}, {total:F0} m"); foreach (var t in tunnels) { var m = t.e.At(t.a); Debug.Log($"[BurningTires] tunnel on {t.e.kind} in {t.e.region}, {t.b - t.a:F0} m, from {m.x:F0},{m.z:F0}"); }
        }
        public static bool Inside(E e, float s, float pad = 0f) { foreach (var t in tunnels) if (t.e == e && s > t.a - pad && s < t.b + pad) return true; return false; }

        static Material[] hill; static Material light;
        public static void Build(Tiles t, WorldPlan p, Action<Vector2, float> take)
        {
            T = t; P = p; W = p.W;
            hill = new[] { GenAssets.Lit("Hill_Forest", Color.white, TextureGen.ForestFloor(), 1f, 0f, 1f), GenAssets.Lit("Hill_Dry", Color.white, TextureGen.DryEarth(), 1f, 0f, 1f), GenAssets.Lit("Hill_Grass", Color.white, TextureGen.Ground(), 1f, 0f, 1f) };
            light = GenAssets.Lit("Tunnel_Light", new Color(0.9f, 0.85f, 0.7f), null, 1f, 0f, 0.5f, 1f, new Color(2.6f, 2.1f, 1.3f)); T.Define("Hill", hill, true);
            foreach (var x in tunnels) Vault(x, take); Railway(take);
        }

        // ---------------------------------------------------------------- tunnels
        static float Arch(float u, float hw) => Wall + Rise * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u / (hw * hw)));

        static void Vault(Tunnel t, Action<Vector2, float> take)
        {
            var e = t.e; float hw = e.w * 0.5f + 1.7f; const int N = 16; var prof = new List<Vector2> { new Vector2(-hw, -0.5f), new Vector2(-hw, 1.1f) }; for (int i = 0; i <= N; i++) { float u = -hw * Mathf.Cos(Mathf.PI * i / N); prof.Add(new Vector2(u, Arch(u, hw))); } prof.Add(new Vector2(hw, 1.1f)); prof.Add(new Vector2(hw, -0.5f));
            int steps = Mathf.CeilToInt((t.b - t.a) / 6f); float ds = (t.b - t.a) / steps; var axis = Vector3.up * (Wall * 0.6f);
            for (int k = 0; k < steps; k++)
            {
                float s0 = t.a + k * ds, s1 = s0 + ds; var m = e.At((s0 + s1) * 0.5f); var mb = T.At("Road", m.x, m.z); int f = mb.v.Count; float run = 0f;
                for (int i = 0; i < prof.Count; i++)
                {
                    if (i > 0) run += (prof[i] - prof[i - 1]).magnitude; foreach (float s in new[] { s0, s1 })
                    {
                        var d = e.Dir(s); var right = new Vector3(d.y, 0, -d.x); var q = prof[i]; bool wall = i < 3 || i > prof.Count - 4; var n = wall ? right * -Mathf.Sign(q.x) : -(right * (q.x / (hw * hw)) + Vector3.up * ((q.y - Wall) / (Rise * Rise))).normalized; mb.Add(e.At(s, q.x) + Vector3.up * q.y, n, new Vector2(s, run) / 4f);
                    }
                }
                for (int i = 0; i < prof.Count - 1; i++) { int q = f + i * 2; mb.QuadN(RoadGen.Concrete, q, q + 1, q + 3, q + 2); }
                // a rib every other section, lamps in two rows
                if (k % 2 == 0 && k > 0) { var rib = new List<Vector3>(); for (int i = 1; i < prof.Count - 1; i++) rib.Add(e.At(s0, prof[i].x) + Vector3.up * prof[i].y); mb.Tube(RoadGen.Concrete, rib, 0.17f, 6, 1); }
                var dir = e.Dir(s0 + ds * 0.5f); var rot = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)); foreach (float sd in new[] { -0.5f, 0.5f }) { var at = e.At(s0 + ds * 0.5f, hw * sd) + Vector3.up * (Arch(hw * sd, hw) - 0.16f); CityDetailGen.PlaceBig("TunnelLight", LightMesh, 200f, at, rot, Vector3.one, 0.3f); if (k % 3 == 1) RoadGen.Lamps.Add(new Vector4(at.x, at.y - 0.4f, at.z, 0f)); }
            }
            Portal(t, prof, hw, false); Portal(t, prof, hw, true); Hill(t, hw, take);
        }

        static (Mesh, Mesh, Material[]) LightMesh()
        {
            Mesh One(bool near) { var mb = new MeshBuilder(2); mb.Box(0, new Vector3(0, 0.05f, 0), new Vector3(0.42f, 0.1f, 2.5f)); mb.Box(1, new Vector3(0, -0.012f, 0), new Vector3(0.3f, 0.03f, 2.35f)); return GenAssets.SaveMesh(mb.ToMesh("TunnelLight" + near), "World_TunnelLight" + (near ? "" : "Far")); }
            return (One(true), One(false), new[] { WorldGen.M.lampMetal, light });
        }

        // the wall round the mouth, as wide as the cutting is open at its height
        static void Portal(Tunnel t, List<Vector2> prof, float hw, bool far)
        {
            var e = t.e; float s = far ? t.b : t.a; var o = e.At(s); var d2 = e.Dir(s) * (far ? 1f : -1f); var face = new Vector3(d2.x, 0, d2.y); float top = Shell + 0.9f; var us = new List<float>(); for (int i = 2; i < prof.Count - 2; i++) us.Add(prof[i].x);
            for (int sd = -1; sd <= 1; sd += 2) for (float u = hw + 1.5f; u < 70f; u += 1.5f) { us.Add(u * sd); var q = e.At(s, u * sd); if (TerrainGen.HeightAt(P, q.x, q.z) > o.y + top + 0.4f) break; } us.Sort();
            var mb = T.At("Road", o.x, o.z); const float th = 0.9f;
            for (int i = 0; i < us.Count - 1; i++)
            {
                float a = us[i], b = us[i + 1]; float Low(float u) { if (Mathf.Abs(u) <= hw + 0.01f) return Arch(Mathf.Clamp(u, -hw, hw), hw); return -1f; } // beside the vault the wall stands in the ground
                float la = Low(a), lb = Low(b); if (Mathf.Abs(a) > hw + 0.01f) lb = -1f; if (Mathf.Abs(b) > hw + 0.01f) la = -1f; Vector3 V(float u, float y, float back) => e.At(s, u) + Vector3.up * y - face * back;
                int f = mb.v.Count; foreach (var (u, l) in new[] { (a, la), (b, lb) }) { mb.Add(V(u, l, 0f), face, new Vector2(u, l) / 4f); mb.Add(V(u, top, 0f), face, new Vector2(u, top) / 4f); } mb.QuadN(RoadGen.Concrete, f, f + 1, f + 3, f + 2);
                f = mb.v.Count; foreach (float u in new[] { a, b }) { mb.Add(V(u, top, 0f), Vector3.up, new Vector2(u, 0) / 4f); mb.Add(V(u, top, th), Vector3.up, new Vector2(u, th) / 4f); } mb.QuadN(RoadGen.Concrete, f, f + 1, f + 3, f + 2);
                f = mb.v.Count; foreach (float u in new[] { a, b }) { mb.Add(V(u, Shell - 1.5f, th), -face, new Vector2(u, 0) / 4f); mb.Add(V(u, top, th), -face, new Vector2(u, 2) / 4f); } mb.QuadN(RoadGen.Concrete, f, f + 1, f + 3, f + 2);
            }
            // a heavy frame round the opening, a coping along the top
            var ring = new List<Vector3>(); for (int i = 0; i < prof.Count; i++) ring.Add(e.At(s, prof[i].x * 1.015f) + Vector3.up * (prof[i].y + 0.05f)); mb.Tube(RoadGen.Concrete, ring, 0.42f, 10, 1); var cope = new List<Vector3>(); foreach (float u in us) cope.Add(e.At(s, u) + Vector3.up * top - face * (th * 0.5f)); if (cope.Count > 1) mb.Tube(RoadGen.Concrete, cope, 0.55f, 8, 1);
        }

        // the hill over the vault: the natural land, sloping down to the portals
        static void Hill(Tunnel t, float hw, Action<Vector2, float> take)
        {
            var e = t.e; float deep = 0f; for (float s = t.a; s <= t.b; s += 4f) deep = Mathf.Max(deep, Depth(e, s)); float half = Mathf.Min(68f, hw + 9f + deep * 1.75f); int nu = Mathf.CeilToInt(half * 2f / 4f), ns = Mathf.CeilToInt((t.b - t.a) / 4f); int sub = e.region == Region.Canyon ? 1 : e.region == Region.Highlands ? 0 : 2; float tile = sub == 0 ? 6f : sub == 1 ? 11f : 9f;
            Vector3 At(int i, int j)
            {
                float s = Mathf.Lerp(t.a + 0.3f, t.b - 0.3f, Mathf.Clamp01(j / (float)ns)), u = Mathf.Lerp(-half, half, i / (float)nu); var p = e.At(s, u); float y = e.At(s).y + Shell + 0.7f * Mathf.Min(s - t.a, t.b - s); float ground = Mathf.Min(P.LandHeight(p.x, p.z) + 0.12f, y), cover = e.At(s).y + Shell - 0.5f - 1.1f * Mathf.Max(0f, Mathf.Abs(u) - hw - 1f); // beside a cliff the land can lie below the vault: a bank covers it, so it never cuts through the road
                return new Vector3(p.x, Mathf.Max(ground, cover) - 1.6f * Smooth(half - 7f, half, Mathf.Abs(u)), p.z);
            }
            var g = new Vector3[nu + 1, ns + 1]; for (int i = 0; i <= nu; i++) for (int j = 0; j <= ns; j++) g[i, j] = At(i, j);
            for (int j = 0; j < ns; j += 12)
            {
                int j1 = Mathf.Min(ns, j + 12); var m = g[nu / 2, (j + j1) / 2]; var mb = T.At("Hill", m.x, m.z); int f = mb.v.Count, w = j1 - j + 1;
                for (int i = 0; i <= nu; i++) for (int k = j; k <= j1; k++) { var n = Vector3.Cross(g[i, Mathf.Min(ns, k + 1)] - g[i, Mathf.Max(0, k - 1)], g[Mathf.Min(nu, i + 1), k] - g[Mathf.Max(0, i - 1), k]).normalized; if (n.y < 0) n = -n; mb.Add(g[i, k], n, new Vector2(g[i, k].x, g[i, k].z) / tile); }
                for (int i = 0; i < nu; i++) for (int k = 0; k < w - 1; k++) { int q = f + i * w + k; mb.QuadN(sub, q, q + 1, q + w + 1, q + w); }
            }
            // no terrain trees below it; its own trees and scrub on top
            var r = new Rng((uint)(900 + e.id)); for (float s = t.a - 6f; s < t.b + 6f; s += 9f) for (float u = -half + 4f; u < half - 3f; u += 9f) { var p = e.At(s, u); take(new Vector2(p.x, p.z), 6f); }
            for (float s = t.a + 7f; s < t.b - 6f; s += 8f) for (float u = -half + 9f; u < half - 8f; u += 9f) { var p = e.At(s + r.Range(-3f, 3f), u + r.Range(-3f, 3f)); float y = Mathf.Min(P.LandHeight(p.x, p.z), e.At(s).y + Shell + 0.7f * Mathf.Min(s - t.a, t.b - s)) - 0.15f; if (TerrainGen.HeightAt(P, p.x, p.z) > y) continue; var at = new Vector3(p.x, y, p.z); if (e.region == Region.Highlands && r.Next() < 0.5f) Trees.Put(TreeGen.Pine, r.Int(2), at, r.Range(0.55f, 1f), r.Next() * 360f); else if (r.Next() < 0.45f) Trees.Bush(at, r, e.region == Region.Canyon ? 2 : 0); }
        }

        // ---------------------------------------------------------------- the railway
        const float X0 = 2520f, X1 = 4040f; static Vector3[] line; static float[] cum;
        static float Zof(float x) => 9f + 11f * Mathf.Sin((x - X0) / 240f);
        static Vector3 On(float s, float off) { int lo = 0, hi = line.Length - 2; while (lo < hi) { int m = (lo + hi + 1) >> 1; if (cum[m] <= s) lo = m; else hi = m - 1; } var a = line[lo]; var b = line[lo + 1]; var d = (b - a); d.y = 0; d.Normalize(); var c = Vector3.LerpUnclamped(a, b, (s - cum[lo]) / (cum[lo + 1] - cum[lo])); return c + new Vector3(d.z, 0, -d.x) * off; }

        static void Railway(Action<Vector2, float> take)
        {
            const float st = 5f; int n = Mathf.RoundToInt((X1 - X0) / st); line = new Vector3[n + 1]; cum = new float[n + 1]; var ground = new float[n + 1]; float cross = -1f; E road = null; float roadY = 0f, roadS = 0f;
            for (int i = 0; i <= n; i++)
            {
                float x = X0 + i * st, z = Zof(x); ground[i] = TerrainGen.HeightAt(P, x, z); line[i] = new Vector3(x, 0, z); if (i > 0) cum[i] = cum[i - 1] + (line[i] - line[i - 1]).magnitude;
                if (W.Nearest(x, z, out var h, 40f, float.NaN, e => !e.Sky) && h.dist < h.edge.w * 0.5f + 1f) { if (road == null || Mathf.Abs(h.dist) < 3f) { cross = cum[i]; road = h.edge; roadY = h.p.y; roadS = h.s; } }
            }
            for (int i = 0; i <= n; i++) { float sum = 0f; int c = 0; for (int k = -8; k <= 8; k++) { int q = Mathf.Clamp(i + k, 0, n); if (road != null && Mathf.Abs(cum[q] - cross) < 14f) continue; sum += ground[q]; c++; } float y = Mathf.Max(sum / Mathf.Max(1, c), ground[i] - 0.1f) + 0.4f; if (road != null) y = Mathf.Lerp(roadY - 0.17f, y, Smooth(road.w * 0.5f + 2f, 70f, Mathf.Abs(cum[i] - cross))); line[i].y = y; }
            float L = cum[n]; for (float s = 0f; s < L; s += 7f) { var p = On(s, 0f); take(new Vector2(p.x, p.z), s > 60f && s < 640f ? 11f : 6f); }
            Track(0f, L, _ => 0f, cross, road); foreach (float sd in new[] { -1f, 1f }) Track(70f, 640f, s => sd * 5.2f * Smooth(70f, 130f, s) * Smooth(640f, 580f, s), -1f, null);
            // wagons on the sidings, a train standing on the main line, buffers at both ends
            var r = new Rng(4242); foreach (float o in new[] { -5.2f, 5.2f }) for (float s = 150f + r.Next() * 40f; s < 560f; s += 14.6f) { if (r.Next() < 0.16f) { s += 20f; continue; } Wagon(r.Int(3), s, o, r); }
            float from = Mathf.Min(L - 60f, cross + 120f); Wagon(3, from, 0f, r); for (int i = 1; i < 12; i++) if (from + i * 14.6f < L - 25f) Wagon(i % 5 == 4 ? 1 : i % 3 == 2 ? 2 : 0, from + i * 14.6f, 0f, r);
            foreach (float s in new[] { 1.5f, L - 1.5f }) { var p = On(s, 0f); var q = On(s < 5f ? s + 2f : s - 2f, 0f); CityDetailGen.Place("Buffer", Buffer, p, Quaternion.LookRotation(new Vector3(q.x - p.x, 0, q.z - p.z)), Vector3.one, false); }
            if (road != null) Crossing(road, roadS, roadY); Debug.Log($"[BurningTires] railway: {L:F0} m, crossing {(road != null ? road.kind + " at " + On(cross, 0f) : "none")}");
        }

        static void Track(float s0, float s1, Func<float, float> off, float cross, E road)
        {
            void Strip(int sub, float a, float ya, float b, float yb) // between two lines beside the track
            {
                for (float c = s0; c < s1 - 0.1f; c += 60f)
                {
                    float e1 = Mathf.Min(s1, c + 60f); var m = On((c + e1) * 0.5f, 0f); var mb = T.At("Road", m.x, m.z); int f = mb.v.Count, k = Mathf.CeilToInt((e1 - c) / 5f);
                    for (int i = 0; i <= k; i++) { float s = Mathf.Lerp(c, e1, i / (float)k), o = off(s); var p = On(s, o + a) + Vector3.up * ya; var q = On(s, o + b) + Vector3.up * yb; var t = On(s + 0.5f, 0f) - On(s - 0.5f, 0f); var nn = Vector3.Cross(t, q - p).normalized; if (nn.y < -0.01f || Mathf.Abs(nn.y) <= 0.01f && Vector3.Dot(nn, p - On(s, o + (a > 0 ? 0.7175f : -0.7175f))) < 0) nn = -nn; mb.Add(p, nn, new Vector2(a, s) / 2.5f); mb.Add(q, nn, new Vector2(b + (yb - ya), s) / 2.5f); }
                    for (int i = 0; i < k; i++) { int q = f + i * 2; mb.QuadN(sub, q, q + 1, q + 3, q + 2); }
                }
            }
            Strip(RoadGen.Gravel, -1.75f, 0f, 1.75f, 0f); Strip(RoadGen.Gravel, -3.1f, -1.1f, -1.75f, 0f); Strip(RoadGen.Gravel, 1.75f, 0f, 3.1f, -1.1f);
            foreach (float g in new[] { -0.7175f, 0.7175f }) { Strip(RoadGen.Steel, g - 0.035f, 0.19f, g + 0.035f, 0.19f); Strip(RoadGen.Dark, g - 0.035f, 0.02f, g - 0.035f, 0.19f); Strip(RoadGen.Dark, g + 0.035f, 0.02f, g + 0.035f, 0.19f); }
            for (float s = s0 + 1.6f; s < s1 - 1.6f; s += 3.25f) { if (road != null && Mathf.Abs(s - cross) < road.w * 0.5f + 1.7f) continue; var p = On(s, off(s)); var q = On(s + 1f, off(s + 1f)); CityDetailGen.Place("Sleepers", Sleepers, p, Quaternion.LookRotation(q - p), Vector3.one, true); }
        }

        static Color Pa(string h, float s = 0.35f) => BuildingGen.Paint(h, s); static Color Me(string h, float s = 0.5f) => BuildingGen.Metal(h, s);
        static MeshBuilder Sleepers() { var m = CityDetailGen.New(); for (int i = 0; i < 5; i++) { float z = -1.3f + i * 0.65f; m.tint = Pa("#8b8781", 0.15f); m.Box(0, new Vector3(0, 0f, z), new Vector3(2.5f, 0.13f, 0.25f)); m.tint = Me("#5b4a3c", 0.3f); foreach (float g in new[] { -0.7175f, 0.7175f }) m.Box(0, new Vector3(g, 0.075f, z), new Vector3(0.26f, 0.03f, 0.12f)); } return m; }
        static MeshBuilder Buffer() { var m = CityDetailGen.New(); m.tint = Pa("#b8261c"); m.Box(0, new Vector3(0, 1.0f, 0), new Vector3(2.7f, 0.42f, 0.24f)); m.tint = Pa("#e8e6df"); foreach (float x in new[] { -0.9f, 0f, 0.9f }) m.Box(0, new Vector3(x, 1.0f, 0.125f), new Vector3(0.4f, 0.3f, 0.01f)); m.tint = Me("#4a4d50", 0.35f); foreach (float g in new[] { -0.7175f, 0.7175f }) { m.Box(0, new Vector3(g, 0.6f, 0), new Vector3(0.14f, 1.2f, 0.16f)); m.Box(0, new Vector3(g, 0.55f, -0.75f), new Vector3(0.1f, 0.12f, 1.75f), 1f, Quaternion.Euler(33f, 0, 0)); } return m; }

        // 0 container flat, 1 tank, 2 open hopper, 3 the locomotive: 13.6 m between buffers
        static void Wagon(int kind, float s, float off, Rng r)
        {
            var p = On(s, off); var q = On(s + 1f, off); float yaw = Mathf.Atan2(q.x - p.x, q.z - p.z) * Mathf.Rad2Deg; p.y += 0.19f; int look = kind == 0 ? 0 : r.Int(2); if (kind == 0 && r.Next() < 0.8f) Models.Container(r.Int(Models.Boxes), p + Vector3.up * 1.12f, yaw, false);
            float top = kind == 0 ? 1.15f : kind == 3 ? 4.1f : kind == 1 ? 3.9f : 3.4f;
            Models.Stand($"Wagon{kind}{look}", b =>
            {
                var dark = Pa("#22252a", 0.25f); var steel = Me("#6b6257", 0.4f); foreach (float z in new[] { -4.6f, 4.6f }) { foreach (float a in new[] { -0.9f, 0.9f }) foreach (float g in new[] { -0.76f, 0.76f }) b.Cyl(steel, new Vector3(g - 0.06f, 0.46f, z + a), new Vector3(g + 0.06f, 0.46f, z + a), 0.46f, 0.46f, 20); foreach (float g in new[] { -0.98f, 0.98f }) { b.Box(dark, g, 0.55f, z, 0.16f, 0.32f, 2.5f); if (b.near) foreach (float a in new[] { -0.9f, 0.9f }) b.Box(dark, g * 1.06f, 0.48f, z + a, 0.16f, 0.24f, 0.26f); } }
                b.Box(dark, 0, 0.95f, 0, 2.5f, 0.3f, 12.9f); foreach (float z in new[] { -6.55f, 6.55f }) { b.Box(dark, 0, 0.98f, z, 2.5f, 0.42f, 0.2f); foreach (float g in new[] { -0.87f, 0.87f }) { b.Cyl(steel, new Vector3(g, 1f, z), new Vector3(g, 1f, z + Mathf.Sign(z) * 0.42f), 0.1f, 0.1f, 10); b.Cyl(steel, new Vector3(g, 1f, z + Mathf.Sign(z) * 0.4f), new Vector3(g, 1f, z + Mathf.Sign(z) * 0.46f), 0.24f, 0.24f, 14); } }
                if (kind == 1) { var c = Pa(look == 0 ? "#d7d8d4" : "#2d3a34", 0.45f); b.Cyl(c, new Vector3(0, 2.45f, -5.9f), new Vector3(0, 2.45f, 5.9f), 1.36f, 1.36f, 28); foreach (float z in new[] { -5.9f, 5.9f }) b.Cyl(c, new Vector3(0, 2.45f, z), new Vector3(0, 2.45f, z + Mathf.Sign(z) * 0.4f), 1.36f, 0.85f, 28); b.Cyl(c, new Vector3(0, 3.75f, 0), new Vector3(0, 4.05f, 0), 0.4f, 0.4f, 14); if (b.near) { foreach (float z in new[] { -4f, 0f, 4f }) b.Cyl(steel, new Vector3(0, 2.45f, z - 0.05f), new Vector3(0, 2.45f, z + 0.05f), 1.385f, 1.385f, 28, false); b.Box(steel, 0, 3.86f, 0, 0.7f, 0.05f, 8f); foreach (float x in new[] { 1.4f, 1.62f }) b.Box(steel, x, 2.3f, 0.3f, 0.04f, 3.1f, 0.05f); } }
                if (kind == 2) { var c = Pa(look == 0 ? "#6d3a2a" : "#4b545b", 0.25f); foreach (float x in new[] { -1.3f, 1.3f }) b.Box(c, x, 2.2f, 0, 0.1f, 2.3f, 12.6f); foreach (float z in new[] { -6.25f, 6.25f }) b.Box(c, 0, 2.2f, z, 2.6f, 2.3f, 0.1f); b.Box(Pa("#2c2a28", 0.1f), 0, 2.9f, 0, 2.5f, 0.3f, 12.4f); if (b.near) for (int i = 0; i < 12; i++) foreach (float x in new[] { -1.4f, 1.4f }) b.Box(c, x, 2.2f, -5.8f + i * 1.055f, 0.12f, 2.3f, 0.1f); foreach (float x in new[] { -1.36f, 1.36f }) b.Box(c, x, 3.36f, 0, 0.2f, 0.12f, 12.8f); }
                if (kind == 3)
                {
                    var c = Pa("#d08a1e", 0.5f); var k = Pa("#1d2126", 0.5f); b.Box(c, 0, 2.2f, 1.6f, 1.9f, 2.1f, 9.4f); b.Box(c, 0, 1.45f, 0, 2.7f, 0.5f, 13f); b.Box(k, 0, 2.6f, -4.7f, 2.8f, 3f, 2.9f); b.Box(c, 0, 4.12f, -4.7f, 2.95f, 0.16f, 3.2f); b.Box(k, 0, 3.32f, 1.6f, 1.7f, 0.14f, 9f);
                    var glass = Pa("#0d1419", 0.95f); foreach (float x in new[] { -1.41f, 1.41f }) b.Box(glass, x, 3.2f, -4.7f, 0.03f, 0.95f, 2.1f); foreach (float z in new[] { -6.16f, -3.24f }) foreach (float x in new[] { -0.85f, 0.85f }) b.Box(glass, x, 3.35f, z, 0.85f, 0.8f, 0.03f);
                    if (b.near) { for (int i = 0; i < 7; i++) foreach (float x in new[] { -0.96f, 0.96f }) { b.Box(k, x, 2.3f, -1.9f + i * 1.25f, 0.04f, 1.3f, 0.85f); for (int j = 0; j < 6; j++) b.Box(c, x * 1.02f, 1.8f + j * 0.2f, -1.9f + i * 1.25f, 0.04f, 0.04f, 0.8f); } foreach (float x in new[] { -1.3f, 1.3f }) { b.Box(steel, x, 2.65f, 1.6f, 0.05f, 0.05f, 9.6f); for (int i = 0; i < 7; i++) b.Box(steel, x, 2.15f, -3f + i * 1.55f, 0.04f, 1f, 0.04f); } b.Cyl(k, new Vector3(0, 3.3f, 3f), new Vector3(0, 3.75f, 3f), 0.24f, 0.2f, 14); foreach (float x in new[] { -0.7f, 0.7f }) b.Cyl(Pa("#e9e7dc", 0.8f), new Vector3(x, 2.6f, 6.3f), new Vector3(x, 2.6f, 6.36f), 0.15f, 0.15f, 14); }
                }
            }, p, yaw, new Vector3(2.7f, top, 13.2f), kind == 3 ? "#d08a1e" : kind == 0 ? null : "#4b545b");
        }

        // stop lines, crossbucks with lamps, half barriers standing open
        static void Crossing(E e, float s, float y)
        {
            float h = e.w * 0.5f; foreach (int d in new[] { 1, -1 })
            {
                float at = s - d * 7.5f; var m = e.At(at); RoadGen.Ribbon(T.At("Marks", m.x, m.z), 0, e, d > 0 ? 0.25f : -h + 0.35f, d > 0 ? h - 0.35f : -0.25f, at - 0.25f, at + 0.25f, 0.03f, 1f);
                var p = e.At(s - d * 5.2f, d * (h + 1.3f)); p.y = Mathf.Max(TerrainGen.HeightAt(P, p.x, p.z), m.y - 0.25f); var dir = e.Dir(at) * -d; CityDetailGen.Place("CrossingPost", Post, p, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)), Vector3.one, false); T.At("Solid", p.x, p.z).Box(0, p + Vector3.up * 1.6f, new Vector3(0.4f, 3.2f, 0.4f));
            }
            // timber panels between and beside the rails, level with the road
            var c = T.At("Road", line[0].x, line[0].z); var o = e.At(s); c = T.At("Road", o.x, o.z); foreach (float a in new[] { -1.15f, 0f, 1.15f }) { float w = a == 0f ? 1.3f : 0.75f; RoadGen.Ribbon(c, RoadGen.Dark, e, -h - 0.3f, h + 0.3f, s + a - w * 0.5f, s + a + w * 0.5f, 0.028f, 1f); }
            foreach (float a in new[] { -0.7175f, 0.7175f }) RoadGen.Ribbon(c, RoadGen.Steel, e, -h - 0.3f, h + 0.3f, s + a - 0.04f, s + a + 0.04f, 0.036f, 1f);
        }
        // faces +z, toward the oncoming driver
        static MeshBuilder Post()
        {
            var m = CityDetailGen.New(); m.tint = Me("#a7abad", 0.5f); m.Cylinder(0, new Vector3(0, -0.4f, 0), new Vector3(0, 3.7f, 0), 0.06f, 0.055f, 12); foreach (float a in new[] { -38f, 38f }) { m.tint = Pa("#ecebe6", 0.5f); m.Box(0, new Vector3(0, 3.3f, 0.09f), new Vector3(1.35f, 0.2f, 0.03f), 1f, Quaternion.Euler(0, 0, a)); m.tint = Pa("#b8261c", 0.5f); foreach (float x in new[] { -0.55f, 0.55f }) m.Box(0, new Vector3(0, 3.3f, 0.095f) + Quaternion.Euler(0, 0, a) * new Vector3(x, 0, 0), new Vector3(0.24f, 0.2f, 0.03f), 1f, Quaternion.Euler(0, 0, a)); }
            m.tint = Pa("#17191b", 0.35f); m.Box(0, new Vector3(0, 2.35f, 0.07f), new Vector3(0.95f, 0.1f, 0.06f)); foreach (float x in new[] { -0.33f, 0.33f }) { m.Cylinder(0, new Vector3(x, 2.35f, 0.08f), new Vector3(x, 2.35f, 0.13f), 0.2f, 0.2f, 18); m.tint = Pa("#5a0d0a", 0.85f); m.Cylinder(0, new Vector3(x, 2.35f, 0.13f), new Vector3(x, 2.35f, 0.15f), 0.11f, 0.1f, 16); m.tint = Pa("#17191b", 0.35f); }
            // the barrier's machine and its raised arm
            m.tint = Pa("#c9cbc8", 0.4f); m.Box(0, new Vector3(0, 0.55f, -0.55f), new Vector3(0.45f, 1.15f, 0.5f)); var up = Quaternion.Euler(0, 0, 8f); for (int i = 0; i < 9; i++) { m.tint = Pa(i % 2 == 0 ? "#ecebe6" : "#b8261c", 0.5f); m.Box(0, new Vector3(0, 1.0f, -0.55f) + up * new Vector3(0, 0.3f + i * 0.6f, 0.3f), new Vector3(0.12f, 0.6f, 0.05f), 1f, up); } return m;
        }
    }
}
