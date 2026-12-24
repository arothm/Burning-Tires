using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // What stands along the roads outside the city blocks: suburban houses with gardens, villas on
    // the slope, farms and fences, cabins in the woods, rocks in the canyon, the airfield and the
    // circuit, tank farms on the shore, cranes on the quay, and the beach.
    public static class SceneryGen
    {
        static Tiles T; static CityLayout W; static WorldPlan P; static Rng r;
        static readonly Dictionary<Vector2Int, List<(Vector2 p, float r)>> taken = new Dictionary<Vector2Int, List<(Vector2, float)>>();

        static bool Free(Vector2 p, float rad, float road = 1.5f)
        {
            if (P.Shore(p.x, p.y) < 25f || P.RiverDist(p.x, p.y, out float al) < P.RiverHalf(al) + rad + 8f) return false; if ((p - new Vector2(W.lake.x, W.lake.z)).magnitude < W.lakeR * 1.25f + rad) return false; if (W.BlockAt(p.x, p.y) != null) return false;
            if (W.Nearest(p.x, p.y, out var h, 80f) && h.dist < h.edge.w * 0.5f + rad + road) return false; var k = new Vector2Int(Mathf.FloorToInt(p.x / 40f), Mathf.FloorToInt(p.y / 40f)); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (taken.TryGetValue(k + new Vector2Int(i, j), out var l)) foreach (var (q, s) in l) if ((q - p).sqrMagnitude < (s + rad) * (s + rad)) return false; return true;
        }
        static void Take(Vector2 p, float rad) { var k = new Vector2Int(Mathf.FloorToInt(p.x / 40f), Mathf.FloorToInt(p.y / 40f)); if (!taken.TryGetValue(k, out var l)) taken[k] = l = new List<(Vector2, float)>(); l.Add((p, rad)); }
        public static bool Occupied(float x, float z, float rad) { var k = new Vector2Int(Mathf.FloorToInt(x / 40f), Mathf.FloorToInt(z / 40f)); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (taken.TryGetValue(k + new Vector2Int(i, j), out var l)) foreach (var (q, s) in l) if ((q - new Vector2(x, z)).sqrMagnitude < (s + rad) * (s + rad)) return true; return false; }
        static float Ground(Vector2 p) => TerrainGen.HeightAt(P, p.x, p.y);
        static bool Site(Vector2 p, float half, out float y, float maxFall = 2.6f) { float lo = 1e9f, hi = -1e9f; foreach (float a in new[] { -half, 0f, half }) foreach (float b in new[] { -half, 0f, half }) { float h = Ground(p + new Vector2(a, b)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } y = Mathf.Max(hi - 0.35f, (lo + hi) * 0.5f); return hi - lo < maxFall; }
        static Vector3 V3(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        public static void Build(Tiles t, WorldPlan p)
        {
            T = t; P = p; W = p.W; r = new Rng(808); taken.Clear(); WorksGen.Build(t, p, Take);
            foreach (var e in W.edges) { if (e.Sky) continue; if (e.region == Region.Suburbs && e.kind <= RoadKind.Avenue) Street(e, 17f, 24f, false); else if (e.region == Region.Uptown && e.kind == RoadKind.Street) Street(e, 21f, 38f, true); else if (e.region == Region.Farmland && e.kind == RoadKind.Country) Farm(e); else if ((e.region == Region.Highlands || e.region == Region.Canyon) && e.kind == RoadKind.Country) Wild(e); if (e.kind == RoadKind.Track) Circuit(e); }
            Airfield(); Shoreline(); Edges();
        }

        // houses down both sides of a street
        static void Street(CityLayout.Edge e, float setback, float gap, bool villa)
        {
            for (int sd = -1; sd <= 1; sd += 2)
                for (float s = e.trimA + 14f + r.Next() * 6f; s < e.len - e.trimB - 10f; s += gap * r.Range(0.95f, 1.25f))
                {
                    if (r.Next() < 0.08f) continue; var c = e.At(s, sd * (e.w * 0.5f + setback)); var p = new Vector2(c.x, c.z); float rad = villa ? 13.5f : 8.6f; if (!Free(p, rad)) continue; if (!Site(p, villa ? 7f : 5f, out float y, villa ? 5f : 3.2f)) continue; var d = e.Dir(s) * sd; float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; Take(p, rad); var pos = V3(p, y);
                    var toRoad = new Vector2(-d.y, d.x); var along = d; // the front faces the road
                    if (villa) Models.Villa(r.Int(Models.Villas), pos, yaw); else Models.House(r.Int(Models.Houses), pos, yaw);
                    // the drive, a hedge or a fence at the front, trees behind
                    Vector2 F(float u, float v) => p + along * u + toRoad * v; float front = setback - 2.6f; var kerb = e.At(s, sd * e.w * 0.5f); int g = r.Int(3); float half = gap * 0.5f - 1f;
                    for (float u = -half; u <= half; u += 3f) { if (Mathf.Abs(u) < 3.4f) continue; var q = F(u, front - 0.8f); if (!Free(q, 0.5f, 2.4f)) continue; float a = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg; var at = V3(q, Ground(q)); if (villa || g == 0) CityDetailGen.Place("Hedge", Models.Hedge, at, Quaternion.Euler(0, a, 0), Vector3.one, false); else if (g == 1) CityDetailGen.Place("Picket", Models.Picket, at, Quaternion.Euler(0, a, 0), Vector3.one, false); }
                    int trees = villa ? 5 : 3; for (int i = 0; i < trees; i++) { var q = F(r.Range(-half, half), r.Next() < 0.7f ? -r.Range(rad, rad + 12f) : front - r.Range(3f, 6f)); if (!Free(q, 1.2f, 2.6f)) continue; Take(q, 1.4f); Trees.Put(villa && r.Next() < 0.4f ? TreeGen.Poplar : r.Next() < 0.55f ? TreeGen.Oak : r.Next() < 0.6f ? TreeGen.Birch : TreeGen.Pine, r.Int(2), V3(q, Ground(q) - 0.1f), r.Range(0.6f, 0.95f), r.Next() * 360f); }
                    for (int i = 0; i < 4; i++) { var q = F(r.Range(-half, half), rad - 2.8f + r.Next() * 1.5f); if (Free(q, 0.5f, 2.2f) || true) Trees.Bush(V3(q, Ground(q) - 0.05f), r); }
                    var dm = T.At("Road", p.x, p.y); { float w = villa ? 2.6f : 1.7f, u0 = villa ? -5f : r.Next() < 0.5f ? -3.4f : 3.4f; int f = dm.v.Count; const int n = 6; for (int i = 0; i <= n; i++) { float v = Mathf.Lerp(rad * 0.5f, setback - 2f, i / (float)n); foreach (float o in new[] { -w, w }) { var q = F(u0 + o, v); dm.Add(V3(q, Mathf.Max(Ground(q) + 0.06f, Mathf.Lerp(y + 0.05f, kerb.y + 0.12f, i / (float)n))), Vector3.up, q / 4f); } } for (int i = 0; i < n; i++) dm.QuadN(RoadGen.Concrete, f + i * 2, f + i * 2 + 1, f + i * 2 + 3, f + i * 2 + 2); }
                }
        }

        static void Farm(CityLayout.Edge e)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                for (float s = 90f + r.Next() * 160f; s < e.len - 80f; s += 330f + r.Next() * 260f)
                {
                    var c = e.At(s, sd * 62f); var p = new Vector2(c.x, c.z); if (!Free(p, 26f) || !Site(p, 14f, out float y, 5f)) continue; Take(p, 27f); var d = e.Dir(s) * sd; float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; var n = new Vector2(-d.y, d.x); Models.Barn(r.Int(2), V3(p, y), yaw + 90f);
                    var h = p + d * 30f + n * 14f; if (Site(h, 5f, out float hy, 3f)) { Models.House(r.Int(3) * 3 + 1, V3(h, hy), yaw); Take(h, 9f); } foreach (float o in new[] { 0f, 6f }) { var q = p - d * (17f + o) - n * 4f; Models.Silo(V3(q, Ground(q))); Take(q, 3.5f); } for (int i = 0; i < 9; i++) { var q = p + d * r.Range(-55f, 55f) - n * r.Range(24f, 80f); if (!Free(q, 1.4f)) continue; Take(q, 1.4f); Models.Bale(V3(q, Ground(q) - 0.05f), r.Next() * 360f); }
                    for (int i = 0; i < 6; i++) { var q = p + d * r.Range(-32f, 45f) + n * r.Range(18f, 34f); if (!Free(q, 2f)) continue; Take(q, 2f); Trees.Put(r.Next() < 0.6f ? TreeGen.Oak : TreeGen.Poplar, r.Int(3), V3(q, Ground(q) - 0.1f), r.Range(0.8f, 1.15f), r.Next() * 360f); }
                }
                // fences along the fields
                float o1 = e.w * 0.5f + 5.5f; bool on = false; for (float s = e.trimA + 12f; s < e.len - e.trimB - 12f; s += 3f) { if (((int)(s / 96f)) % 3 == 0) { on = false; continue; } var a = e.At(s, sd * o1); var b = e.At(s + 3f, sd * o1); var pa = new Vector2(a.x, a.z); if (!Free(pa, 0.4f, 1f)) { on = false; continue; } on = true; a.y = Ground(pa); b.y = Ground(new Vector2(b.x, b.z)); var d = b - a; if (Mathf.Abs(d.y) > 1.2f) continue; CityDetailGen.Place("Fence", Models.Fence, (a + b) * 0.5f, Quaternion.LookRotation(d) * Quaternion.Euler(0, 90f, 0), new Vector3(d.magnitude / 3f, 1, 1), false); }
                if (on) { }
            }
        }

        static void Wild(CityLayout.Edge e)
        {
            bool canyon = e.region == Region.Canyon;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                for (float s = 20f + r.Next() * 20f; s < e.len - 15f; s += canyon ? r.Range(9f, 26f) : r.Range(24f, 70f)) { var c = e.At(s, sd * (e.w * 0.5f + r.Range(6f, 30f))); var p = new Vector2(c.x, c.z); float k = r.Range(0.6f, canyon ? 3.4f : 2f); if (!Free(p, k * 1.1f, 2.6f)) continue; Take(p, k * 1.2f); Models.Rock(r.Int(5), V3(p, Ground(p) - 0.2f * k), r.Next() * 360f, k, true); }
                if (!canyon) for (float s = 120f + r.Next() * 200f; s < e.len - 80f; s += r.Range(260f, 620f)) { var c = e.At(s, sd * 24f); var p = new Vector2(c.x, c.z); if (!Free(p, 7f) || !Site(p, 4.5f, out float y, 3f)) continue; Take(p, 9f); var d = e.Dir(s) * sd; Models.Cabin(r.Int(2), V3(p, y), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg); }
                if (canyon) for (float s = 10f; s < e.len - 10f; s += r.Range(10f, 22f)) { var c = e.At(s, sd * (e.w * 0.5f + r.Range(3.5f, 22f))); var p = new Vector2(c.x, c.z); if (Free(p, 0.8f, 1.8f)) Trees.Bush(V3(p, Ground(p) - 0.05f), r, 2); }
            }
        }

        static void Circuit(CityLayout.Edge e)
        {
            float Turn(float s) => Vector2.SignedAngle(e.Dir(Mathf.Max(0, s - 24f)), e.Dir(Mathf.Min(e.len, s + 24f)));
            for (float s = 10f; s < e.len - 8f; s += 5f) { float t = Turn(s); if (Mathf.Abs(t) < 12f) continue; int sd = t > 0f ? 1 : -1; var c = e.At(s, sd * (e.w * 0.5f + 13f)); var p = new Vector2(c.x, c.z); if (!Free(p, 1f, 6f)) continue; var d = e.Dir(s); Models.TyreWall(V3(p, Ground(p) - 0.02f), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg); }
        }

        static void Airfield()
        {
            CityLayout.Edge rw = W.edges.Find(e => e.kind == RoadKind.Runway); if (rw == null) return; void Put(float s, float off, float rad, Action<Vector3, float> f, float turn = 0f) { var c = rw.At(Mathf.Clamp(s, 0f, rw.len), off); var p = new Vector2(c.x, c.z); if (!Free(p, rad)) return; Take(p, rad); var d = rw.Dir(s) * Mathf.Sign(off); f(V3(p, Ground(p)), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg + turn); }
            // hangars and the tower face the runway from the north
            float side = rw.Dir(10f).x > 0f ? -1f : 1f; foreach (float s in new[] { 0.2f, 0.34f, 0.48f }) Put(rw.len * s, side * 92f, 20f, Models.Hangar); Put(rw.len * 0.63f, side * 84f, 12f, Models.Tower);
            foreach (var e in W.edges) if (e.kind == RoadKind.Track && e.len > 300f) { int n = 0; for (float s = 60f; s < e.len - 60f && n < 3; s += 62f) { if (Vector2.Angle(e.Dir(s - 40f), e.Dir(s + 40f)) > 9f) continue; foreach (int sd in new[] { -1, 1 }) { var c = e.At(s, sd * (e.w * 0.5f + 17f)); var p = new Vector2(c.x, c.z); if (!Free(p, 12f, 2f) || !Free(p + e.Dir(s) * 16f, 9f, 2f) || !Free(p - e.Dir(s) * 16f, 9f, 2f)) continue; Take(p, 16f); Take(p + e.Dir(s) * 16f, 9f); Take(p - e.Dir(s) * 16f, 9f); var d = e.Dir(s) * sd; Models.Stands(V3(p, Ground(p) - 0.1f), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg); n++; break; } } }
        }

        // cranes on the quay, tank farms east of the river, palms on the beach
        static void Shoreline()
        {
            foreach (var (x, z) in new[] { (7.42f, 2.2f), (7.3f, 2.08f), (7.16f, 2.0f) }) { var p = WorldPlan.K(x, z); if (W.Nearest(p.x, p.y, out var h, 300f)) { var d = h.edge.Dir(h.s); for (float o = 26f; o < 200f; o += 6f) { var q3 = h.edge.At(h.s, Mathf.Sign(h.off == 0 ? 1 : h.off) * o); var q = new Vector2(q3.x, q3.z); if (P.Shore(q.x, q.y) > 45f) continue; if (Occupied(q.x, q.y, 14f)) break; Take(q, 14f); var n = q - new Vector2(h.p.x, h.p.z); Models.Gantry(V3(q, Mathf.Max(Ground(q), 0f)), Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg); break; } } }
            for (int i = 0; i < 260; i++) { var p = WorldPlan.K(r.Range(8.5f, 9.4f), r.Range(2.66f, 3.24f)); float s = r.Range(0.6f, 1f); if (!Free(p, 9.5f * s, 6f) || W.RegionAt(p.x, p.y) != Region.Industrial) continue; Take(p, 11f * s); Models.Tank(V3(p, Ground(p)), s); }
            for (int i = 0; i < 1500; i++) { float kx = r.Range(3.5f, 6.4f); float x = (kx - 5.2f) * 1000f, z = -CityLayout.HalfZ; while (z < 0f && P.Shore(x, z) < 0f) z += 8f; var p = new Vector2(x + r.Range(-10f, 10f), z + r.Range(48f, 96f)); if (P.Shore(p.x, p.y) < 40f || !Free(p, 2.2f, 2f) || W.RegionAt(p.x, p.y) != Region.Beachfront) continue; if (r.Next() < 0.35f) { Take(p, 3.4f); Trees.Put(TreeGen.Palm, r.Int(2), V3(p, Ground(p) - 0.1f), r.Range(0.85f, 1.2f), r.Next() * 360f); } }
            for (int i = 0; i < 700; i++) { float kx = r.Range(3.7f, 6.3f); float x = (kx - 5.2f) * 1000f, z = -CityLayout.HalfZ; while (z < 0f && P.Shore(x, z) < 0f) z += 6f; var p = new Vector2(x, z + r.Range(14f, 42f)); float y = Ground(p); if (y < -1.7f || Occupied(p.x, p.y, 1.8f) || !RoadGen.Free(W, V3(p, y), 1.5f)) continue; Take(p, 2.2f); int c = r.Int(4); CityDetailGen.Place("Parasol" + c, () => Parasol(c), V3(p, y), Quaternion.Euler(0, r.Next() * 360f, 0), Vector3.one, false); }
        }

        static MeshBuilder Parasol(int c)
        {
            var m = CityDetailGen.New(); string[] col = { "#d9432f", "#2f7fb5", "#e5b63a", "#3f9a6a" }; m.tint = BuildingGen.Paint("#e9e4d6", 0.3f); m.Cylinder(0, Vector3.down * 0.3f, new Vector3(0, 2.3f, 0), 0.03f, 0.025f, 6, false, true); const int n = 12; for (int i = 0; i < n; i++) { m.tint = i % 2 == 0 ? BuildingGen.Paint(col[c], 0.25f) : BuildingGen.Paint("#f1ede2", 0.25f); float a = i / (float)n * 6.2832f, b = (i + 1) / (float)n * 6.2832f; var t = new Vector3(0, 2.35f, 0); var p = new Vector3(Mathf.Cos(a) * 1.35f, 1.9f, Mathf.Sin(a) * 1.35f); var q = new Vector3(Mathf.Cos(b) * 1.35f, 1.9f, Mathf.Sin(b) * 1.35f); foreach (float s in new[] { 1f, -1f }) { var nn = Vector3.Cross(q - t, p - t).normalized * s; int k = m.Add(t, nn, Vector2.zero); m.Add(p, nn, Vector2.right); m.Add(q, nn, Vector2.up); m.TriN(0, k, k + 1, k + 2); } }
            m.tint = BuildingGen.Paint(col[(c + 1) % 4], 0.2f); m.Box(0, new Vector3(1.1f, 0.05f, 0.5f), new Vector3(0.75f, 0.03f, 1.7f), 1f, Quaternion.Euler(0, 18f, 0)); m.tint = BuildingGen.Paint("#ece7da", 0.3f); m.Box(0, new Vector3(-1.1f, 0.22f, 0.2f), new Vector3(0.62f, 0.05f, 1.9f), 1f, Quaternion.Euler(0, -12f, 0)); foreach (float z in new[] { -0.6f, 0.9f }) m.Box(0, new Vector3(-1.1f, 0.1f, z), new Vector3(0.55f, 0.2f, 0.05f)); return m;
        }

        // the end of the world: walls nobody sees, out where the mountains and the sea begin
        static void Edges()
        {
            float X = CityLayout.HalfX - 30f, Z = CityLayout.HalfZ - 30f; var go = new GameObject("World Edge"); go.transform.SetParent(WorldGen.Root, false); void Wall(Vector3 c, Vector3 s) { var b = go.AddComponent<BoxCollider>(); b.center = c; b.size = s; } Wall(new Vector3(X, 100, 0), new Vector3(4, 900, Z * 2)); Wall(new Vector3(-X, 100, 0), new Vector3(4, 900, Z * 2)); Wall(new Vector3(0, 100, Z), new Vector3(X * 2, 900, 4)); Wall(new Vector3(0, 100, -Z), new Vector3(X * 2, 900, 4));
        }
    }
}
