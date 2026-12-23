using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Fills the city blocks: asphalt out to the middle of the streets, pavements with kerbs a
    // wheel can climb, lots with buildings that suit the district, parks, small squares, the
    // working yards of the harbour and the industrial belt, and the river's quays.
    public static class BlockGen
    {
        static Tiles T; static CityLayout W; static WorldPlan P; static Rng r;
        const float Curb = CityLayout.Curb;

        public static void Build(Tiles t, WorldPlan p, BuildingGen.Mats m)
        {
            T = t; P = p; W = p.W; r = new Rng(311);
            foreach (var b in W.blocks)
            {
                if (b.use == BlockUse.Water) continue; var road = T.At("Road", b.cx, b.cz); Poly.Fill(road, RoadGen.Asphalt, P.Faces[b.id], 0f, 4f);
                var kerb = new List<Vector2>(b.poly); var walk = T.At("Walk", b.cx, b.cz); Poly.Band(walk, 1, kerb, 0f, Curb); Poly.Fill(walk, b.use == BlockUse.Yard ? 3 : 0, kerb, Curb, b.use == BlockUse.Yard ? 5f : 2f); Ground(b, kerb);
                switch (b.use)
                {
                    case BlockUse.Built: Lots(b, kerb); break;
                    case BlockUse.Park: Park(b, kerb); break;
                    case BlockUse.Plaza: Square(b, kerb); break;
                    case BlockUse.Yard: YardGen.Fill(T, b, kerb, r); break;
                }
            }
            Quays();
        }

        // what wheels touch: the pavement with a sloped edge
        static void Ground(CityLayout.Block b, List<Vector2> kerb)
        {
            var c = T.At("Solid", b.cx, b.cz); int n = kerb.Count; var inner = new List<Vector2>(); for (int i = 0; i < n; i++) { var d = kerb[(i + 1) % n] - kerb[(i - 1 + n) % n]; inner.Add(kerb[i] + new Vector2(-d.y, d.x).normalized * 0.35f); }
            Poly.Fill(c, 0, inner, Curb, 4f);
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; int f = c.Add(new Vector3(kerb[i].x, 0, kerb[i].y), Vector3.up, Vector2.zero); c.Add(new Vector3(inner[i].x, Curb, inner[i].y), Vector3.up, Vector2.zero); c.Add(new Vector3(inner[j].x, Curb, inner[j].y), Vector3.up, Vector2.zero); c.Add(new Vector3(kerb[j].x, 0, kerb[j].y), Vector3.up, Vector2.zero); c.QuadN(0, f, f + 1, f + 2, f + 3); }
        }

        // ---------------------------------------------------------------- buildings
        static bool Taken(List<Vector2> lot, CityLayout.Block b)
        {
            foreach (var l in W.locations) { if (l.lot == null || l.lot.Length == 0) continue; var c = Poly.Centre(l.lot); if (c.x < b.x0 || c.x > b.x1 || c.y < b.z0 || c.y > b.z1) continue; if (Poly.Inside(lot, c)) return true; foreach (var q in l.lot) if (Poly.Inside(lot, q) && Poly.Dist(lot, q) > 0.6f) return true; foreach (var q in lot) if (Poly.Inside(l.lot, q) && Poly.Dist(l.lot, q) > 0.6f) return true; }
            return false;
        }

        static void Lots(CityLayout.Block b, List<Vector2> kerb)
        {
            float walkW = b.region == Region.OldTown ? 2.6f : 5f; var line = Poly.Inset(kerb, walkW); if (line == null) { Square(b, kerb); return; }
            var clean = WorldPlan.Thin(line, 0.12f); var lots = new List<List<Vector2>>(); float area, side;
            switch (b.region) { case Region.OldTown: area = 210f; side = 11f; break; case Region.Beachfront: area = 760f; side = 19f; break; case Region.Downtown: area = Mathf.Lerp(330f, 1500f, b.core); side = Mathf.Lerp(13f, 28f, b.core); break; default: area = 380f; side = 14f; break; }
            Poly.Split(clean, area, side, r, lots);
            // shops keep their ground: the lot they stand on is cut back
            foreach (var lot in lots)
            {
                if (Taken(lot, b)) continue; var p = lot; float a = Poly.Area(p); if (a < 55f || p.Count < 3) continue; var st = new bool[p.Count]; int street = 0; float front = 0f;
                for (int i = 0; i < p.Count; i++) { var q = (p[i] + p[(i + 1) % p.Count]) * 0.5f; st[i] = Poly.Dist(clean, q) < 0.35f; if (st[i]) { street++; front += (p[(i + 1) % p.Count] - p[i]).magnitude; } }
                if (street == 0 || front < 5f) { Yard(p); continue; }
                float u = r.Next(), h; int style = -1; string d;
                if (b.region == Region.Downtown && b.core > 0.45f) { d = "downtown"; h = Mathf.Lerp(34f, 78f, b.core) + r.Next() * Mathf.Lerp(26f, 105f, b.core) + (r.Next() < 0.25f * b.core ? r.Next() * 95f : 0f); if (a < 420f) h = Mathf.Min(h, 48f); }
                else if (b.region == Region.OldTown) { d = "oldtown"; h = 8.5f + r.Next() * 9f; style = u < 0.36f ? 5 : u < 0.66f ? 1 : u < 0.86f ? 4 : 6; }
                else if (b.region == Region.Beachfront) { d = "beach"; h = 14f + r.Next() * 24f + (r.Next() < 0.3f ? 26f : 0f); style = u < 0.4f ? 5 : u < 0.7f ? 3 : u < 0.88f ? 2 : 0; }
                else { d = b.core > 0.15f ? "midtown" : "outskirts"; h = Mathf.Lerp(10f, 30f, b.core) + r.Next() * Mathf.Lerp(16f, 38f, b.core); }
                var site = new BuildingGen.Site { plan = p, street = st, height = Mathf.Max(7.4f, h), district = d, style = style };
                var c = Poly.Centre(p); BuildingGen.Build(new BuildingGen.Sink { walls = (x, z) => T.At("Walls", x, z), detail = CityDetailGen.At, solid = T.At("Solid", c.x, c.y) }, site, r);
                BuildingGen.Far(T.At("Far Walls", c.x, c.y), site, r);
            }
        }

        // the ground behind the houses: grass, a tree or two
        static void Yard(List<Vector2> p)
        {
            var q = Poly.Inset(p, 0.8f); if (q == null) return; var c = Poly.Centre(q); Poly.Fill(T.At("Walk", c.x, c.y), 2, q, Curb + 0.02f, 6f); int n = Mathf.Min(5, (int)(Poly.Area(q) / 90f)); for (int i = 0; i < n; i++) if (Random(q, 2f, out var at)) Trees.City(new Vector3(at.x, Curb, at.y), r, true, T);
        }

        static bool Random(List<Vector2> p, float clear, out Vector2 at)
        {
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var q in p) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.y); z1 = Mathf.Max(z1, q.y); }
            for (int k = 0; k < 24; k++) { at = new Vector2(r.Range(x0, x1), r.Range(z0, z1)); if (Poly.Inside(p, at) && Poly.Dist(p, at) > clear) return true; } at = default; return false;
        }

        // ---------------------------------------------------------------- parks and squares
        static void Park(CityLayout.Block b, List<Vector2> kerb)
        {
            var g = Poly.Inset(kerb, 3f); if (g == null) return; var mb = T.At("Walk", b.cx, b.cz); Poly.Fill(mb, 2, g, Curb + 0.012f, 6f); var c = new Vector2(b.cx, b.cz); bool mid = Poly.Inside(g, c) && Poly.Dist(g, c) > 14f; var paths = new List<(Vector2 a, Vector2 b)>();
            if (mid)
            {
                // paths from the middle to the corners
                int n = g.Count, made = 0; for (int i = 0; i < n && made < 6; i++) { Vector2 u = (g[i] - g[(i - 1 + n) % n]).normalized, v = (g[(i + 1) % n] - g[i]).normalized; if (Vector2.Dot(u, v) > 0.985f) continue; bool near = false; foreach (var q in paths) if ((q.b - g[i]).magnitude < 28f) near = true; if (near) continue; paths.Add((c, g[i])); made++; }
                foreach (var (a, e) in paths) { var d = (e - a).normalized; var o = new Vector2(-d.y, d.x) * 1.5f; int f = mb.v.Count; foreach (var q in new[] { a - o, e - o, e + o, a + o }) mb.Add(new Vector3(q.x, Curb + 0.024f, q.y), Vector3.up, q / 2f); mb.QuadN(0, f, f + 1, f + 2, f + 3); }
                mb.Disc(0, new Vector3(c.x, Curb + 0.03f, c.y), Vector3.up, 8.5f, 32); CityDetailGen.Plaza(new Vector3(c.x, Curb + 0.03f, c.y), T);
            }
            float Path(Vector2 q) { float m = 99f; foreach (var (a, e) in paths) { var d = e - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude); m = Mathf.Min(m, (a + d * t - q).magnitude); } return m; }
            int count = Mathf.Min(46, (int)(b.area / 230f)); for (int i = 0; i < count; i++) if (Random(g, 1.6f, out var at) && Path(at) > 3f && (!mid || (at - c).magnitude > 12.5f)) Trees.City(new Vector3(at.x, Curb, at.y), r, true, T);
            for (int i = 0; i < count / 2; i++) if (Random(g, 1.2f, out var at) && Path(at) > 2.4f && (!mid || (at - c).magnitude > 11f)) Trees.Bush(new Vector3(at.x, Curb, at.y), r);
        }

        static void Square(CityLayout.Block b, List<Vector2> kerb)
        {
            int n = Mathf.Clamp((int)(b.area / 110f), 1, 5); for (int i = 0; i < n; i++) if (Random(kerb, 2.4f, out var at)) Trees.City(new Vector3(at.x, Curb, at.y), r, false, T);
        }

        // ---------------------------------------------------------------- the river in town: a promenade, a wall and a railing on each bank
        static void Quays()
        {
            var q = W.river; bool Town(Vector2 p) { foreach (var b in W.blocks) if (b.use == BlockUse.Water && p.x > b.x0 && p.x < b.x1 && p.y > b.z0 && p.y < b.z1 && CityLayout.Inside(b.poly, p.x, p.y)) return true; return false; }
            float run = 0f;
            for (int i = 0; i < q.Length - 1; i++)
            {
                Vector2 D(int k) => (q[Mathf.Min(q.Length - 1, k + 1)] - q[Mathf.Max(0, k - 1)]).normalized; var d0 = D(i); var d1 = D(i + 1); float len = (q[i + 1] - q[i]).magnitude; int cut = Mathf.Max(1, Mathf.RoundToInt(len / 4.6f));
                for (int k = 0; k < cut; k++)
                {
                    float t0 = k / (float)cut, t1 = (k + 1f) / cut; Vector2 p0 = Vector2.Lerp(q[i], q[i + 1], t0), p1 = Vector2.Lerp(q[i], q[i + 1], t1), e0 = Vector2.Lerp(d0, d1, t0).normalized, e1 = Vector2.Lerp(d0, d1, t1).normalized; float L = len / cut;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector2 A(float off) => p0 + new Vector2(e0.y, -e0.x) * sd * off; Vector2 B(float off) => p1 + new Vector2(e1.y, -e1.x) * sd * off; float rh = W.riverHalf; if (!Town((A(rh + 3f) + B(rh + 3f)) * 0.5f)) continue;
                        // bridges pass over the promenade's line
                        var m = (A(rh + 4f) + B(rh + 4f)) * 0.5f; if (W.Nearest(m.x, m.y, out var hit, 40f, 0f, x => x.bridge && !x.Sky) && hit.dist < hit.edge.w * 0.5f + 2.6f) continue;
                        var mb = T.At("Walk", m.x, m.y); float outer = rh + 10.3f; int f = mb.v.Count; foreach (var v in new[] { A(rh), B(rh), B(outer), A(outer) }) mb.Add(new Vector3(v.x, Curb, v.y), Vector3.up, v / 2f); mb.QuadN(0, f, f + 1, f + 2, f + 3);
                        var c = T.At("Solid", m.x, m.y); f = c.v.Count; foreach (var v in new[] { A(rh - 0.2f), B(rh - 0.2f), B(outer), A(outer) }) c.Add(new Vector3(v.x, Curb, v.y), Vector3.up, Vector2.zero); c.QuadN(0, f, f + 1, f + 2, f + 3);
                        foreach (var (off, y0, y1, face, sub) in new[] { (rh, -7f, Curb, -1f, 3), (outer, 0f, Curb, 1f, 1) }) { var n = new Vector3(e0.y, 0, -e0.x) * sd * face; f = mb.v.Count; mb.Add(new Vector3(A(off).x, y0, A(off).y), n, new Vector2(run, y0) / 3f); mb.Add(new Vector3(A(off).x, y1, A(off).y), n, new Vector2(run, y1) / 3f); mb.Add(new Vector3(B(off).x, y1, B(off).y), n, new Vector2(run + L, y1) / 3f); mb.Add(new Vector3(B(off).x, y0, B(off).y), n, new Vector2(run + L, y0) / 3f); mb.QuadN(sub, f, f + 1, f + 2, f + 3); }
                        // the railing, solid enough to stop a car
                        var ra = A(rh + 0.3f); var rb = B(rh + 0.3f); var rd = rb - ra; int nr = Mathf.Max(1, Mathf.RoundToInt(rd.magnitude / 2f)); for (int j = 0; j < nr; j++) { var c0 = Vector2.Lerp(ra, rb, (j + 0.5f) / nr); CityDetailGen.Rail(new Vector3(c0.x, Curb, c0.y), Mathf.Atan2(-rd.y, rd.x) * Mathf.Rad2Deg, rd.magnitude / nr / 2f); }
                        var mid = (ra + rb) * 0.5f; c.Box(0, new Vector3(mid.x, Curb + 0.55f, mid.y), new Vector3(0.14f, 1.1f, rd.magnitude + 0.1f), 1f, Quaternion.LookRotation(new Vector3(rd.x, 0, rd.y)));
                        run += L * 0.5f; if (k == 0 && (i % 2) == 0) Trees.City(new Vector3(A(rh + 7f).x, Curb, A(rh + 7f).y), r, false, T);
                    }
                }
            }
        }
    }
}
