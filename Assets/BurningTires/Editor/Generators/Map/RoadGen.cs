using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;
using E = BurningTires.World.CityLayout.Edge;

namespace BurningTires.EditorTools
{
    // Builds the roads of the plan: surfaces, junctions, kerbs and pavements outside the city
    // blocks, markings, the motorway's barrier, guard rails, bridges with their decks and piers,
    // the skyway, the race circuit's kerbs, and street lamps. Inside the city the asphalt between
    // the blocks is drawn with the blocks (BlockGen).
    public static class RoadGen
    {
        // submeshes of the surface layer
        public const int Asphalt = 0, Dirt = 1, Concrete = 2, Barrier = 3, Gravel = 4, Steel = 5, Dark = 6, Runway = 7, Paving = 8, Kerb = 9;
        const float Lift = 0.022f;
        static Tiles T; static CityLayout W; static WorldPlan P;
        public static readonly List<Vector4> Lamps = new List<Vector4>();

        static bool Suburban(E e) => (e.region == Region.Suburbs || e.region == Region.Uptown || CityLayout.Urban(e.region)) && (e.kind == RoadKind.Street || e.kind == RoadKind.Avenue);
        static int Surface(E e) => e.kind == RoadKind.Dirt ? Dirt : e.kind == RoadKind.Runway ? Runway : Asphalt;

        // ---------------------------------------------------------------- ribbons
        static float LaneWidth(E e) => e.w * 0.5f / Mathf.Max(1, e.lanes / 2);
        // the stations between two distances: the road's own points and the ends
        static List<float> Stations(E e, float s0, float s1, float max = 9.5f)
        {
            var o = new List<float> { s0 }; foreach (float c in e.cum) if (c > s0 + 0.4f && c < s1 - 0.4f) o.Add(c); o.Add(s1);
            for (int i = 0; i < o.Count - 1; i++) if (o[i + 1] - o[i] > max) { o.Insert(i + 1, (o[i] + o[i + 1]) * 0.5f); i--; } return o;
        }

        // a strip along a road from offset a to b (a < b, right of the direction is positive), facing up.
        // world: textures lie on the ground; otherwise u runs across and v along
        public static void Ribbon(MeshBuilder mb, int sub, E e, float a, float b, float s0, float s1, float lift, float tile, bool world = true, float drop = 0f, float max = 9.5f, float lane = 0f)
        {
            if (s1 - s0 < 0.05f) return; var st = Stations(e, s0, s1, max); int f = mb.v.Count;
            foreach (float s in st)
            {
                var l = e.At(s, a); var r = e.At(s, b); l.y += lift; r.y += lift - drop; var p0 = e.At(Mathf.Max(0f, s - 2f)); var p1 = e.At(Mathf.Min(e.len, s + 2f)); var n = Vector3.Cross(p1 - p0, r - l).normalized;
                // a road tells its shader how far from the middle a point is and how wide a lane is (Ground.hlsl)
                Color cl = lane > 0f ? new Color(a / 32f + 0.5f, lane / 8f, 0f) : mb.tint, cr = lane > 0f ? new Color(b / 32f + 0.5f, lane / 8f, 0f) : mb.tint;
                mb.Add(l, n, world ? new Vector2(l.x, l.z) / tile : new Vector2(0f, s / tile), cl); mb.Add(r, n, world ? new Vector2(r.x, r.z) / tile : new Vector2(1f, s / tile), cr);
            }
            for (int i = 0; i < st.Count - 1; i++) { int k = f + i * 2; mb.Quad(sub, k, k + 2, k + 3, k + 1); }
        }

        // an upright strip at offset a between two heights above the road; right: faces right of the direction
        public static void Wall(MeshBuilder mb, int sub, E e, float a, float s0, float s1, Func<float, float> y0, Func<float, float> y1, bool right, float tile = 4f)
        {
            if (s1 - s0 < 0.05f) return; var st = Stations(e, s0, s1); int f = mb.v.Count;
            foreach (float s in st) { var p = e.At(s, a); var d = e.Dir(s); var n = new Vector3(d.y, 0, -d.x) * (right ? 1f : -1f); float lo = y0(s), hi = y1(s); mb.Add(new Vector3(p.x, p.y + lo, p.z), n, new Vector2(s, lo) / tile); mb.Add(new Vector3(p.x, p.y + hi, p.z), n, new Vector2(s, hi) / tile); }
            for (int i = 0; i < st.Count - 1; i++) { int k = f + i * 2; if (right) mb.QuadN(sub, k, k + 1, k + 3, k + 2); else mb.QuadN(sub, k, k + 2, k + 3, k + 1); }
        }

        // ribbons are cut at the tile parts they run through
        static void Cuts(E e, float s0, float s1, Action<float, float, Vector3> fn, float step = 60f)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / step)); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(s0, s1, i / (float)n), b = Mathf.Lerp(s0, s1, (i + 1f) / n); fn(a, b, e.At((a + b) * 0.5f)); }
        }

        // ---------------------------------------------------------------- everything
        public static void Build(Tiles t, WorldPlan p)
        {
            T = t; P = p; W = p.W; Lamps.Clear(); WorksGen.Plan(p); railEnds.Clear();
            foreach (var e in W.edges) { Surfaces(e); Markings(e); if (e.bridge) Bridge(e); Sides(e); LampRow(e); }
            foreach (var n in W.nodes) Junction(n);
            foreach (var n in W.nodes) OuterRail(n);
            Roundabout();
        }

        static bool Covered(E e, bool right) => P.Covered.Contains(e.id * 2 + (right ? 1 : 0)); // the block on the left of a -> b belongs to half-edge 0

        static void Surfaces(E e)
        {
            if (e.Sky) return; float h = e.w * 0.5f; int sub = Surface(e);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (Covered(e, sd > 0)) continue;
                bool walk = Suburban(e);
                Cuts(e, 0f, e.len, (s0, s1, m) =>
                {
                    var mb = T.At("Road", m.x, m.z); if (sd > 0) Ribbon(mb, sub, e, 0f, h, s0, s1, 0f, 4f, lane: LaneWidth(e)); else Ribbon(mb, sub, e, -h, 0f, s0, s1, 0f, 4f, lane: LaneWidth(e));
                });
                float t0 = e.trimA, t1 = e.len - e.trimB; if (t1 - t0 < 1f) continue;
                Cuts(e, t0, t1, (s0, s1, m) =>
                {
                    if (Over(e, (s0 + s1) * 0.5f)) return; var mb = T.At("Road", m.x, m.z); float o = h;
                    if (walk)
                    {
                        // a low kerb and a footpath
                        var pv = T.At("Walk", m.x, m.z); float a = sd > 0 ? h : -h - 2.2f; Ribbon(pv, 0, e, a, a + 2.2f, s0, s1, 0.13f, 2f); Wall(pv, 1, e, sd * h, s0, s1, _ => -0.05f, _ => 0.13f, sd < 0, 1f);
                        var c = T.At("Solid", m.x, m.z); if (sd > 0) { Ribbon(c, 0, e, h + 0.3f, h + 2.2f, s0, s1, 0.13f, 4f); Ribbon(c, 0, e, h, h + 0.3f, s0, s1, 0f, 4f, true, -0.13f); } else { Ribbon(c, 0, e, -h - 2.2f, -h - 0.3f, s0, s1, 0.13f, 4f); Ribbon(c, 0, e, -h - 0.3f, -h, s0, s1, 0.13f, 4f, true, 0.13f); }
                        o = h + 2.2f;
                    }
                    // the shoulder slopes down into the ground
                    float w = e.kind == RoadKind.Dirt ? 0.8f : 1.5f, lift = walk ? 0.13f : 0f; int gs = e.kind == RoadKind.Dirt ? Dirt : Gravel;
                    if (sd > 0) { Ribbon(mb, gs, e, o, o + w, s0, s1, lift, 3f, true, 0.18f + lift); Ribbon(mb, gs, e, o + w, o + w + 1.6f, s0, s1, -0.18f, 3f, true, 1.3f); }
                    else { Ribbon(mb, gs, e, -o - w, -o, s0, s1, -0.18f, 3f, true, -0.18f - lift); Ribbon(mb, gs, e, -o - w - 1.6f, -o - w, s0, s1, -1.48f, 3f, true, -1.3f); }
                });
            }
        }

        // is the road here clear of the ground (over water or a dip)?
        static bool Over(E e, float s) { var p = e.At(s); return e.bridge && (P.RiverDist(p.x, p.z, out float al) < P.RiverHalf(al) + 5f || P.LandHeight(p.x, p.z) < p.y - 2.2f); }

        // ---------------------------------------------------------------- junctions
        // the paved outline of one corner of a junction, from the middle of road a to the middle of road b (the next one round)
        static List<Vector3> Corner(CityLayout.Node n, E a, E b, Vector2 outA, Vector2 outB)
        {
            bool ao = a.a == n.id, bo = b.a == n.id;
            float ta = Mathf.Min((ao ? a.trimA : a.trimB) + 9f, a.len * 0.48f), tb = Mathf.Min((bo ? b.trimA : b.trimB) + 9f, b.len * 0.48f);
            Vector3 Pt(E e, bool o, float t, float left) => e.At(o ? t : e.len - t, o ? -left : left);
            Vector3 A0 = Pt(a, ao, ta, 0f), A1 = Pt(a, ao, ta, a.w * 0.5f), B0 = Pt(b, bo, tb, 0f), B1 = Pt(b, bo, tb, -b.w * 0.5f); float ang = Vector2.SignedAngle(outA, outB); if (ang < 0f) ang += 360f;
            var pts = new List<Vector3> { A0, A1 };
            if (ang < 172f)
            {
                // where the two edges would meet, softened
                Vector2 da = outA, db = outB, pa = new Vector2(A1.x, A1.z), pb = new Vector2(B1.x, B1.z); float den = da.x * db.y - da.y * db.x; var w = pb - pa; float u = Mathf.Abs(den) > 0.05f ? (w.x * db.y - w.y * db.x) / den : -ta * 0.5f; var c = pa + da * Mathf.Clamp(u, -ta * 1.2f, 0f); float cy = (A1.y + B1.y) * 0.5f;
                for (int k = 1; k < 8; k++) { float t = k / 8f; var q = (1 - t) * (1 - t) * pa + 2 * t * (1 - t) * c + t * t * pb; pts.Add(new Vector3(q.x, Mathf.Lerp(A1.y, B1.y, t) * 0.7f + cy * 0.3f, q.y)); }
            }
            else if (ang > 200f)
            {
                // the outside of a bend
                float g0a = Mathf.Atan2(A1.z - n.p.z, A1.x - n.p.x), g1a = Mathf.Atan2(B1.z - n.p.z, B1.x - n.p.x); if (g1a < g0a) g1a += 6.2832f; float r = Mathf.Max(a.w, b.w) * 0.5f; Vector2 oa = outA, ob = outB; float m0 = Mathf.Atan2(oa.x, -oa.y), m1 = Mathf.Atan2(-ob.x, ob.y); if (m1 < m0) m1 += 6.2832f; // from a's left normal round to b's right normal
                for (int k = 0; k <= 6; k++) { float t = Mathf.Lerp(m0, m1, k / 6f); pts.Add(new Vector3(n.p.x + Mathf.Cos(t) * r, n.p.y, n.p.z + Mathf.Sin(t) * r)); }
            }
            pts.Add(B1); pts.Add(B0); return pts;
        }

        // the whole paved outline of a junction, for the ground under it
        // Where something may stand: not on (or within `beside` metres of) any road's lanes, nor on the paving of a junction,
        // nor where a race cuts the corner.
        // Every pole, tree and piece of furniture asks this: beside its own road there can be another one.
        public static bool Free(CityLayout w, Vector3 p, float beside = 0.2f) => !w.OnLanes(p, -beside, out _) && !OnJunction(w, p, out _) && RaceLine(w, p) > 4f;

        // metres to the nearest line of any race (up to 8)
        static CityLayout linesOf; static Dictionary<Vector2Int, List<(Vector3 a, Vector3 b)>> lines; static readonly List<Vector3> turns = new List<Vector3>();
        // near a junction where a race turns: cars run wide there, over the kerb
        public static bool RaceTurn(CityLayout w, Vector3 p) { RaceLine(w, p); foreach (var t in turns) if ((t - p).sqrMagnitude < 45f * 45f) return true; return false; }
        public static float RaceLine(CityLayout w, Vector3 p)
        {
            const float size = 16f, reach = 8f;
            if (linesOf != w)
            {
                linesOf = w; lines = new Dictionary<Vector2Int, List<(Vector3, Vector3)>>(); turns.Clear();
                foreach (var l in w.locations)
                {
                    if (l.plan == null || l.ev == null) continue; var route = new RaceRoute(w, l.plan, l.ev); var pts = route.points; foreach (var n in route.nodes) if (n.corner && !turns.Contains(n.node.p)) turns.Add(n.node.p);
                    for (int i = 0; i < pts.Count; i++)
                    {
                        Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
                        for (int x = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / size); x <= Mathf.FloorToInt((Mathf.Max(a.x, b.x) + reach) / size); x++) for (int z = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - reach) / size); z <= Mathf.FloorToInt((Mathf.Max(a.z, b.z) + reach) / size); z++) { var k = new Vector2Int(x, z); if (!lines.TryGetValue(k, out var c)) lines[k] = c = new List<(Vector3, Vector3)>(); c.Add((a, b)); }
                    }
                }
            }
            float best = reach; if (!lines.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size)), out var near)) return best;
            foreach (var (a, b) in near) { Vector2 d = new Vector2(b.x - a.x, b.z - a.z), o = new Vector2(p.x - a.x, p.z - a.z); float t = Mathf.Clamp01(Vector2.Dot(o, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); if (Mathf.Abs(Mathf.Lerp(a.y, b.y, t) - p.y) < 2.5f) best = Mathf.Min(best, (o - d * t).magnitude); }
            return best;
        }

        static CityLayout ringsOf; static Dictionary<Vector2Int, List<(CityLayout.Node n, Vector2[] ring)>> rings;
        public static bool OnJunction(CityLayout w, Vector3 p, out CityLayout.Node node, float inside = 0f) // inside: at least this far from the edge of the paving
        {
            const float size = 64f; node = null;
            if (ringsOf != w)
            {
                ringsOf = w; rings = new Dictionary<Vector2Int, List<(CityLayout.Node, Vector2[])>>();
                foreach (var n in w.nodes)
                {
                    var ring = Outline(w, n).ToArray(); if (ring.Length < 3) continue; Vector2 lo = ring[0], hi = ring[0]; foreach (var q in ring) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                    for (int i = Mathf.FloorToInt(lo.x / size); i <= Mathf.FloorToInt(hi.x / size); i++) for (int j = Mathf.FloorToInt(lo.y / size); j <= Mathf.FloorToInt(hi.y / size); j++) { var k = new Vector2Int(i, j); if (!rings.TryGetValue(k, out var l)) rings[k] = l = new List<(CityLayout.Node, Vector2[])>(); l.Add((n, ring)); }
                }
            }
            float Edge(Vector2[] ring) { float d = float.MaxValue; var c = new Vector2(p.x, p.z); for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++) { Vector2 u = ring[j], v = ring[i] - u; d = Mathf.Min(d, (u + v * Mathf.Clamp01(Vector2.Dot(c - u, v) / Mathf.Max(1e-6f, v.sqrMagnitude)) - c).magnitude); } return d; }
            if (!rings.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size)), out var near)) return false;
            foreach (var (n, ring) in near) if (Mathf.Abs(n.p.y - p.y) < 2.5f && CityLayout.Inside(ring, p.x, p.z) && w.BlockAt(p.x, p.z) == null && (inside <= 0f || Edge(ring) > inside)) { node = n; return true; }
            return false;
        }

        public static List<Vector2> Outline(CityLayout w, CityLayout.Node n)
        {
            var l = n.edges.FindAll(i => !w.edges[i].Sky); var r = new List<Vector2>(); if (l.Count < 2) return r;
            Vector2 Out(E e) => e.a == n.id ? e.Dir(Mathf.Min(12f, e.len * 0.5f)) : -e.Dir(Mathf.Max(e.len - 12f, e.len * 0.5f));
            l.Sort((x, y) => { var p = Out(w.edges[x]); var q = Out(w.edges[y]); return Mathf.Atan2(p.y, p.x).CompareTo(Mathf.Atan2(q.y, q.x)); });
            for (int i = 0; i < l.Count; i++) { var a = w.edges[l[i]]; var b = w.edges[l[(i + 1) % l.Count]]; foreach (var q in Corner(n, a, b, Out(a), Out(b))) r.Add(new Vector2(q.x, q.z)); }
            return r;
        }

        static void Junction(CityLayout.Node n)
        {
            var l = n.edges.FindAll(i => !W.edges[i].Sky); if (l.Count == 0) return;
            Vector2 Out(E e) => e.a == n.id ? e.Dir(Mathf.Min(12f, e.len * 0.5f)) : -e.Dir(Mathf.Max(e.len - 12f, e.len * 0.5f));
            l.Sort((x, y) => { var p = Out(W.edges[x]); var q = Out(W.edges[y]); return Mathf.Atan2(p.y, p.x).CompareTo(Mathf.Atan2(q.y, q.x)); });
            if (l.Count == 1)
            {
                // the end of a close: a turning head
                var e = W.edges[l[0]]; if (Covered(e, true) || Covered(e, false)) return; var mb = T.At("Road", n.p.x, n.p.z); int c = mb.Add(n.p, Vector3.up, new Vector2(n.p.x, n.p.z) / 4f), k = 20; float r = e.w * 0.5f + 2.6f;
                for (int i = 0; i <= k; i++) { float a = i / (float)k * 6.2832f; var q = n.p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); mb.Add(q, Vector3.up, new Vector2(q.x, q.z) / 4f); } for (int i = 0; i < k; i++) mb.TriN(Surface(e), c, c + 2 + i, c + 1 + i);
                int f = mb.v.Count; for (int i = 0; i <= k; i++) { float a = i / (float)k * 6.2832f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); mb.Add(n.p + d * r, Vector3.up, new Vector2(i, 0)); mb.Add(n.p + d * (r + 2.6f) + Vector3.down * 1.3f, (Vector3.up + d).normalized, new Vector2(i, 1)); } for (int i = 0; i < k; i++) mb.QuadN(Gravel, f + i * 2, f + i * 2 + 2, f + i * 2 + 3, f + i * 2 + 1);
                return;
            }
            for (int i = 0; i < l.Count; i++)
            {
                var a = W.edges[l[i]]; var b = W.edges[l[(i + 1) % l.Count]]; bool ao = a.a == n.id, bo = b.a == n.id;
                // the corner between a and the next road counter-clockwise: a's left side, b's right side (looking out)
                if (Covered(a, !ao)) continue;
                var mb = T.At("Road", n.p.x, n.p.z); int sub = Mathf.Min(Surface(a), Surface(b)) == Dirt ? Dirt : Asphalt; if (a.kind == RoadKind.Runway || b.kind == RoadKind.Runway) sub = Runway; var pts = Corner(n, a, b, Out(a), Out(b));
                int f = mb.v.Count; mb.Add(n.p, Vector3.up, new Vector2(n.p.x, n.p.z) / 4f); foreach (var q in pts) mb.Add(q, Vector3.up, new Vector2(q.x, q.z) / 4f); for (int k = 0; k < pts.Count - 1; k++) mb.TriN(sub, f, f + 1 + k, f + 2 + k);
                // its edge drops into the ground
                int g0 = mb.v.Count; for (int k = 1; k < pts.Count - 1; k++) { var d = pts[k] - n.p; d.y = 0; d = d.normalized; mb.Add(pts[k], Vector3.up, new Vector2(pts[k].x, pts[k].z) / 3f); var q = pts[k] + d * 2.6f + Vector3.down * 1.1f; mb.Add(q, (Vector3.up * 2f + d).normalized, new Vector2(q.x, q.z) / 3f); }
                for (int k = 0; k < pts.Count - 3; k++) mb.QuadN(Gravel, g0 + k * 2, g0 + k * 2 + 1, g0 + k * 2 + 3, g0 + k * 2 + 2);
            }
        }

        // the island in the middle of the central roundabout
        static void Roundabout()
        {
            foreach (var n in W.nodes)
            {
                if (!n.roundabout) continue; const float R = 17f; var pv = T.At("Walk", n.p.x, n.p.z); var ring = new List<Vector2>(); for (int i = 0; i < 48; i++) { float a = i / 48f * 6.2832f; ring.Add(new Vector2(n.p.x + Mathf.Cos(a) * R, n.p.z + Mathf.Sin(a) * R)); }
                Poly.Band(pv, 1, ring, 0f, CityLayout.Curb); Poly.Fill(pv, 0, ring, CityLayout.Curb, 2f); var lawn = ring.ConvertAll(q => new Vector2(n.p.x, n.p.z) + (q - new Vector2(n.p.x, n.p.z)) * 0.8f); Poly.Fill(pv, 2, lawn, CityLayout.Curb + 0.012f, 6f);
                var c = T.At("Solid", n.p.x, n.p.z); Poly.Fill(c, 0, ring, CityLayout.Curb, 4f);
                var mk = T.At("Marks", n.p.x, n.p.z); int f = mk.v.Count; for (int i = 0; i <= 64; i++) { float a = i / 64f * 6.2832f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); mk.Add(n.p + d * 27.4f + Vector3.up * Lift, Vector3.up, Vector2.zero); mk.Add(n.p + d * 27.55f + Vector3.up * Lift, Vector3.up, Vector2.zero); } for (int i = 0; i < 64; i += 2) mk.QuadN(0, f + i * 2, f + i * 2 + 1, f + i * 2 + 3, f + i * 2 + 2);
            }
        }

        // ---------------------------------------------------------------- paint
        static void Markings(E e)
        {
            if (e.kind == RoadKind.Dirt || e.kind == RoadKind.Lane) return; float h = e.w * 0.5f, s0 = e.trimA + 0.5f, s1 = e.len - e.trimB - 0.5f; if (s1 - s0 < 5f) return;
            bool city = CityLayout.Urban(e.region) && e.kind <= RoadKind.Boulevard && !e.Sky; var na = W.nodes[e.a]; var nb = W.nodes[e.b]; bool za = city && na.edges.Count > 2 && !na.roundabout, zb = city && nb.edges.Count > 2 && !nb.roundabout;
            float a0 = s0 + (za ? 5f : 0f), a1 = s1 - (zb ? 5f : 0f);
            void Line(int sub, float off, float x0, float x1, float w) => Cuts(e, x0, x1, (p, q, m) => Ribbon(T.At("Marks", m.x, m.z), sub, e, off - w / 2, off + w / 2, p, q, Lift, 4f));
            void Dash(int sub, float off, float on, float gap, float w) { for (float s = a0 + 2f; s + on < a1; s += on + gap) { var m = e.At(s); Ribbon(T.At("Marks", m.x, m.z), sub, e, off - w / 2, off + w / 2, s, s + on, Lift, 4f); } }
            switch (e.kind)
            {
                case RoadKind.Street: Dash(1, 0f, 3f, 5f, 0.12f); break;
                case RoadKind.Country: { bool twisty = Bend(e, (a0 + a1) * 0.5f, 60f) > 14f; if (twisty) { Line(1, -0.13f, a0, a1, 0.1f); Line(1, 0.13f, a0, a1, 0.1f); } else Dash(1, 0f, 3f, 9f, 0.12f); Line(0, -h + 0.3f, a0, a1, 0.12f); Line(0, h - 0.3f, a0, a1, 0.12f); break; }
                case RoadKind.Avenue: Line(1, -0.14f, a0, a1, 0.11f); Line(1, 0.14f, a0, a1, 0.11f); for (int sd = -1; sd <= 1; sd += 2) { Dash(0, sd * (h * 0.5f - 0.15f), 3f, 9f, 0.12f); Line(0, sd * (h - 0.35f), a0, a1, 0.12f); } break;
                case RoadKind.Boulevard: for (int sd = -1; sd <= 1; sd += 2) { Line(1, sd * 3.1f, a0, a1, 0.14f); float lw = (h - 3.4f) / 3f; Dash(0, sd * (3.2f + lw), 3f, 9f, 0.13f); Dash(0, sd * (3.2f + lw * 2f), 3f, 9f, 0.13f); Line(0, sd * (h - 0.35f), a0, a1, 0.13f); } break;
                case RoadKind.Motorway: for (int sd = -1; sd <= 1; sd += 2) { Line(1, sd * 0.95f, a0, a1, 0.16f); float lw = (h - 2.2f - 0.9f) / 3f; Dash(0, sd * (1f + lw), 4f, 9f, 0.14f); Dash(0, sd * (1f + lw * 2f), 4f, 9f, 0.14f); Line(0, sd * (h - 2f), a0, a1, 0.18f); } break;
                case RoadKind.Viaduct: Line(1, -0.14f, s0, s1, 0.11f); Line(1, 0.14f, s0, s1, 0.11f); Line(0, -5.6f, s0, s1, 0.14f); Line(0, 5.6f, s0, s1, 0.14f); break;
                case RoadKind.Track: Line(0, -h + 0.25f, 0f, e.len, 0.18f); Line(0, h - 0.25f, 0f, e.len, 0.18f); break;
                case RoadKind.Runway: Line(0, -h + 1f, 2f, e.len - 2f, 0.6f); Line(0, h - 1f, 2f, e.len - 2f, 0.6f); for (float s = 90f; s + 30f < e.len - 60f; s += 50f) { var m = e.At(s); Ribbon(T.At("Marks", m.x, m.z), 0, e, -0.45f, 0.45f, s, s + 30f, Lift, 4f); } for (int k = 0; k < 8; k++) { float o = -h + 5f + k * (e.w - 10f) / 7f; foreach (float s in new[] { 12f, e.len - 42f }) { var m = e.At(s); Ribbon(T.At("Marks", m.x, m.z), 0, e, o - 0.9f, o + 0.9f, s, s + 30f, Lift, 4f); } } break;
            }
            if (!city) return;
            // stop lines and zebra crossings; traffic keeps right, so b-bound lanes are at positive offsets
            float med = e.kind == RoadKind.Boulevard ? 3f : 0f;
            void Zebra(float s, bool atB)
            {
                var m = e.At(s); var mk = T.At("Marks", m.x, m.z); float lo = atB ? s - 3f : s, hi = lo + 3f; for (float x = -h + 0.9f; x < h - 0.7f; x += 1.1f) if (Mathf.Abs(x) >= med) Ribbon(mk, 0, e, x - 0.27f, x + 0.27f, lo, hi, Lift, 4f);
                float ls = atB ? s - 4.4f : s + 4.0f; if (atB) Ribbon(mk, 0, e, med + 0.3f, h - 0.4f, ls, ls + 0.4f, Lift, 4f); else Ribbon(mk, 0, e, -h + 0.4f, -med - 0.3f, ls, ls + 0.4f, Lift, 4f);
            }
            if (za) Zebra(s0 + 0.4f, false); if (zb) Zebra(s1 - 0.4f, true);
        }

        // degrees the road turns within d metres either side
        static float Bend(E e, float s, float d) => Vector2.Angle(e.Dir(Mathf.Max(0, s - d)), e.Dir(Mathf.Min(e.len, s + d)));

        // ---------------------------------------------------------------- medians, barriers, rails, race kerbs
        static void Sides(E e)
        {
            float h = e.w * 0.5f, s0 = e.trimA + 1f, s1 = e.len - e.trimB - 1f; if (s1 - s0 < 8f) return;
            if (e.kind == RoadKind.Boulevard)
                Cuts(e, s0 + 3f, s1 - 3f, (a, b, m) => { if (Over(e, (a + b) * 0.5f)) return; var pv = T.At("Walk", m.x, m.z); Ribbon(pv, 2, e, -2.2f, 2.2f, a, b, CityLayout.Curb + 0.01f, 6f); for (int sd = -1; sd <= 1; sd += 2) { Ribbon(pv, 1, e, sd > 0 ? 2.2f : -2.6f, sd > 0 ? 2.6f : -2.2f, a, b, CityLayout.Curb, 1f); Wall(pv, 1, e, sd * 2.6f, a, b, _ => 0f, _ => CityLayout.Curb, sd > 0, 1f); } var c = T.At("Solid", m.x, m.z); Ribbon(c, 0, e, -2.4f, 2.4f, a, b, CityLayout.Curb, 4f); });
            if (e.kind == RoadKind.Motorway)
                Cuts(e, s0 + 4f, s1 - 4f, (a, b, m) => Rail3(T.At("Road", m.x, m.z), Barrier, e, 0f, a, b, 0.62f, 0.3f, 0.95f));
            if (e.kind == RoadKind.Track)
                Cuts(e, 0f, e.len, (a, b, m) => { float t = Bend(e, (a + b) * 0.5f, 26f); if (t < 9f) return; var mk = T.At("Prop", m.x, m.z); for (int sd = -1; sd <= 1; sd += 2) for (float s = a; s < b - 0.1f; s += 1.5f) { mk.tint = ((int)(s / 1.5f) & 1) == 0 ? BuildingGen.Paint("#c4231c", 0.45f) : BuildingGen.Paint("#e9e7e0", 0.45f); if (sd > 0) Ribbon(mk, 0, e, h - 0.1f, h + 1f, s, Mathf.Min(b, s + 1.5f), 0.04f, 4f, false, -0.05f); else Ribbon(mk, 0, e, -h - 1f, -h + 0.1f, s, Mathf.Min(b, s + 1.5f), 0.09f, 4f, false, 0.05f); } mk.tint = Color.white; }, 12f);
            // guard rails where the land falls away beside a country road, and along the motorway
            if (e.kind != RoadKind.Country && e.kind != RoadKind.Motorway || e.bridge && e.len < 30f) return;
            // another road joins there; along the edge of the paving the rail goes on, or cars catch its open end
            for (int sd = -1; sd <= 1; sd += 2)
                for (float s = s0 + 2f; s + 4f < s1; s += 4f)
                {
                    if (Over(e, s + 2f)) continue; float o = h + (e.kind == RoadKind.Motorway ? 0.5f : 0.9f); var p = e.At(s + 2f, sd * o); var q = e.At(s + 2f, sd * (o + 9f)); var q2 = e.At(s + 2f, sd * (o + 20f)); bool steep = P.LandHeight(q.x, q.z) < p.y - 2.4f || P.LandHeight(q2.x, q2.z) < p.y - 6f; bool curve = e.kind == RoadKind.Country && Bend(e, s, 30f) > 24f; if (!(e.kind == RoadKind.Motorway || steep || curve && P.LandHeight(q2.x, q2.z) < p.y - 2f)) continue; if (Blocks(p) || Blocks(e.At(s, sd * o)) || Blocks(e.At(s + 4f, sd * o))) continue;
                    Beam(e.At(s, sd * o), e.At(s + 4f, sd * o), sd > 0); if (s < e.trimA + 9f) railEnds.Add((e.id, sd, true)); if (s + 4f > e.len - e.trimB - 9f) railEnds.Add((e.id, sd, false));
                }
        }

        static bool Blocks(Vector3 p) => W.OnLanes(p, -0.2f, out _) || OnJunction(W, p, out _, 0.9f);

        // one length of guard rail; right: it stands to the right of a -> b
        static void Beam(Vector3 a, Vector3 b, bool right)
        {
            a.y -= 0.12f; b.y -= 0.12f; var d = b - a; var m = (a + b) * 0.5f; CityDetailGen.Place("GuardRail", GuardRail, m, Quaternion.LookRotation(d) * Quaternion.Euler(0, right ? -90f : 90f, 0), new Vector3(d.magnitude / 4f, 1, 1), false);
            T.At("Solid", m.x, m.z).Box(0, m + Vector3.up * 0.5f, new Vector3(0.12f, 0.9f, d.magnitude + 0.05f), 1f, Quaternion.LookRotation(d));
        }

        // Where two roads with rails meet and no third one leaves between them, the rail goes on round the
        // outside of the junction: a car that runs wide would catch the open end and stay in the gap.
        static readonly HashSet<(int edge, int side, bool atA)> railEnds = new HashSet<(int, int, bool)>();
        static void OuterRail(CityLayout.Node n)
        {
            var l = n.edges.FindAll(i => !W.edges[i].Sky); if (l.Count < 2) return;
            Vector2 Out(E e) => e.a == n.id ? e.Dir(Mathf.Min(12f, e.len * 0.5f)) : -e.Dir(Mathf.Max(e.len - 12f, e.len * 0.5f));
            l.Sort((x, y) => { var p = Out(W.edges[x]); var q = Out(W.edges[y]); return Mathf.Atan2(p.y, p.x).CompareTo(Mathf.Atan2(q.y, q.x)); });
            for (int i = 0; i < l.Count; i++)
            {
                var a = W.edges[l[i]]; var b = W.edges[l[(i + 1) % l.Count]]; bool ao = a.a == n.id, bo = b.a == n.id; float ang = Vector2.SignedAngle(Out(a), Out(b)); if (ang < 0f) ang += 360f;
                if (ang < 140f || !railEnds.Contains((a.id, ao ? -1 : 1, ao)) || !railEnds.Contains((b.id, bo ? 1 : -1, bo))) continue;
                // the edge of the paving, moved outwards, without the ends where the roads' own rails stand
                var c = Corner(n, a, b, Out(a), Out(b)); c.RemoveAt(0); c.RemoveAt(c.Count - 1); float total = 0f; for (int k = 1; k < c.Count; k++) total += (c[k] - c[k - 1]).magnitude; if (total < 10f) continue;
                Vector3 On(float s) { int k = 1; while (k < c.Count - 1 && s > (c[k] - c[k - 1]).magnitude) { s -= (c[k] - c[k - 1]).magnitude; k++; } var d = c[k] - c[k - 1]; return c[k - 1] + d * (s / Mathf.Max(1e-4f, d.magnitude)); }
                Vector3 Rail(float s) { var d = On(Mathf.Min(total, s + 1.5f)) - On(Mathf.Max(0f, s - 1.5f)); var r = new Vector3(d.z, 0f, -d.x).normalized; if (Vector3.Dot(r, On(s) - n.p) < 0f) r = -r; return On(s) + r * Mathf.Lerp(a.kind == RoadKind.Motorway ? 0.5f : 0.9f, b.kind == RoadKind.Motorway ? 0.5f : 0.9f, s / total); }
                int pieces = Mathf.Max(1, Mathf.RoundToInt((total - 8f) / 4f)); for (int k = 0; k < pieces; k++)
                {
                    var u = Rail(4f + (total - 8f) * k / pieces); var v = Rail(4f + (total - 8f) * (k + 1) / pieces); if (Blocks(u) || Blocks(v) || (v - u).sqrMagnitude < 0.04f) continue; Beam(u, v, Vector3.Dot(new Vector3(v.z - u.z, 0f, u.x - v.x), (u + v) * 0.5f - n.p) > 0f); outer++;
                }
            }
            if (n.id == W.nodes.Count - 1) Debug.Log($"[BurningTires] guard rail round the outside of junctions: {outer} lengths");
        }
        static int outer;

        // a steel beam on posts, 4 m long, its face toward +z
        static MeshBuilder GuardRail()
        {
            var m = CityDetailGen.New(); m.tint = BuildingGen.Metal("#9a9ea1", 0.45f); var prof = new[] { new Vector2(0.03f, 0.42f), new Vector2(0.09f, 0.48f), new Vector2(0.03f, 0.555f), new Vector2(0.03f, 0.6f), new Vector2(0.09f, 0.67f), new Vector2(0.03f, 0.74f) };
            for (int side = 0; side < 2; side++) for (int i = 0; i < prof.Length - 1; i++) { var a = prof[i]; var b = prof[i + 1]; var n = new Vector3(0, -(b.x - a.x), b.y - a.y).normalized * (side == 0 ? 1f : -1f); int k = m.Add(new Vector3(-2f, a.y, a.x), n, new Vector2(0, a.y)); m.Add(new Vector3(-2f, b.y, b.x), n, new Vector2(0, b.y)); m.Add(new Vector3(2f, b.y, b.x), n, new Vector2(4, b.y)); m.Add(new Vector3(2f, a.y, a.x), n, new Vector2(4, a.y)); m.QuadN(0, k, k + 1, k + 2, k + 3); }
            m.tint = BuildingGen.Metal("#6f7376", 0.4f); foreach (float x in new[] { -1f, 1f }) m.Box(0, new Vector3(x, 0.3f, -0.03f), new Vector3(0.07f, 0.95f, 0.1f)); return m;
        }

        // a solid concrete rail: two faces and a top
        static void Rail3(MeshBuilder mb, int sub, E e, float off, float s0, float s1, float foot, float top, float height)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var st = Stations(e, s0, s1); int f = mb.v.Count; foreach (float s in st) { var a = e.At(s, off + sd * foot * 0.5f); var b = e.At(s, off + sd * top * 0.5f); var d = e.Dir(s); var n = new Vector3(d.y * sd, 0.25f, -d.x * sd).normalized; mb.Add(a, n, new Vector2(s / 4f, 0)); mb.Add(b + Vector3.up * height, n, new Vector2(s / 4f, height)); }
                for (int i = 0; i < st.Count - 1; i++) { int k = f + i * 2; mb.QuadN(sub, k, k + 1, k + 3, k + 2); }
            }
            Ribbon(mb, Concrete, e, off - top * 0.5f, off + top * 0.5f, s0, s1, height, 4f);
        }

        // ---------------------------------------------------------------- bridges and the skyway
        static void Bridge(E e)
        {
            float h = e.w * 0.5f; bool sky = e.Sky; const float parapet = 1f; if (sky) h = 6.1f;
            // the stretch that stands clear
            float step = 3f, on = -1f; var runs = new List<(float a, float b)>();
            for (float s = 0f; ; s += step) { bool end = s >= e.len; bool o = !end && (sky ? e.At(s).y > 0.03f : Over(e, s)); /* the ramps leave the ground without a step */ if (o && on < 0f) on = s; if (!o && on >= 0f) { runs.Add((Mathf.Max(0f, on - (sky ? 0f : step)), Mathf.Min(e.len, s))); on = -1f; } if (end) break; }
            foreach (var (r0, r1) in runs)
            {
                if (r1 - r0 < 4f) continue; float thick = sky ? 1.3f : e.kind == RoadKind.Boulevard || e.kind == RoadKind.Motorway ? 1.3f : 0.9f;
                float Clear(float s) { var p = e.At(s); return p.y - thick - (sky ? 0f : Mathf.Max(P.LandHeight(p.x, p.z), -20f)); }
                float Bot(float s) => sky && Clear(s) < 3.2f ? -e.At(s).y - 0.1f : -thick; // the ramps are solid until there is head room
                float w0 = r0, w1 = r1; if (sky) { while (w0 < r1 && e.At(w0).y < 0.5f) w0 += 1f; while (w1 > r0 && e.At(w1).y < 0.5f) w1 -= 1f; } // the side walls start a little higher up
                else { w0 = Mathf.Max(r0, e.trimA + 0.5f); w1 = Mathf.Min(r1, e.len - e.trimB - 0.5f); } // no walls or arches across a junction at the bridge's end
                Cuts(e, r0, r1, (a, b, m) =>
                {
                    float wa = Mathf.Max(a, w0), wb = Mathf.Min(b, w1); var mb = T.At("Road", m.x, m.z); if (sky) { Ribbon(mb, Asphalt, e, -h, 0f, a, b, 0.01f, 4f, lane: LaneWidth(e)); Ribbon(mb, Asphalt, e, 0f, h, a, b, 0.01f, 4f, lane: LaneWidth(e)); }
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float i = sd * (h + 0.05f), o = sd * (h + 0.45f); if (wa > a + 0.05f) Low(a, Mathf.Min(b, wa)); if (wb < b - 0.05f) Low(Mathf.Max(a, wb), b); if (wb - wa < 0.05f) continue;
                        void Low(float f, float t) { if (!sky) return; Wall(mb, Concrete, e, o, f, t, Bot, _ => 0f, sd > 0); Ribbon(mb, Concrete, e, Mathf.Min(i, o), Mathf.Max(i, o), f, t, 0f, 4f); }
                        Wall(mb, Barrier, e, i, wa, wb, _ => 0f, _ => parapet, sd < 0); Wall(mb, Concrete, e, o, wa, wb, Bot, _ => parapet, sd > 0); Ribbon(mb, Concrete, e, Mathf.Min(i, o), Mathf.Max(i, o), wa, wb, parapet, 4f);
                    }
                    int f = mb.v.Count; Ribbon(mb, Concrete, e, -h - 0.45f, h + 0.45f, a, b, 0f, 4f); for (int k = f; k < mb.v.Count; k++) mb.v[k] += Vector3.up * Bot(Mathf.Clamp(0.5f * (a + b), a, b)); mb.FlipFrom(f, Concrete);
                }, sky ? 24f : 18f);
                // piers
                float gap = sky ? 34f : 26f; for (float s = r0 + gap * 0.5f; s < r1 - 6f; s += gap)
                {
                    float at = s; if (sky) { if (Clear(at) < 3.2f) continue; bool free = false; for (int k = 0; k < 7 && !free; k++) { at = s + (k % 2 == 0 ? 1 : -1) * k * 4f; var q = e.At(at); free = true; foreach (var n in W.nodes) if (n.edges.Count > 2 && (new Vector2(n.p.x - q.x, n.p.z - q.z)).magnitude < n.r + 9f) { free = false; break; } if (free && W.Nearest(q.x, q.z, out var hit, 60f, 0f, x => !x.Sky && x.kind != RoadKind.Boulevard) && hit.dist < hit.edge.w * 0.5f + 2f) free = false;
                        // on a boulevard only its middle is free
                        if (free && (!Free(W, new Vector3(q.x, 0f, q.z), 0.5f) || W.Nearest(q.x, q.z, out var bl, 60f, 0f, x => !x.Sky) && bl.edge.kind == RoadKind.Boulevard && bl.dist > 1.7f && bl.dist < bl.edge.w * 0.5f + 2f)) free = false; } if (!free) continue; }
                    var p = e.At(at); var d = e.Dir(at); var rot = Quaternion.LookRotation(new Vector3(d.x, 0, d.y)); float top = p.y - thick, bot = sky ? 0f : P.LandHeight(p.x, p.z) - 1.5f; if (top - bot < 1.2f) continue; var mb = T.At("Road", p.x, p.z);
                    if (sky || e.w < 15f) { mb.Box(Concrete, new Vector3(p.x, (top + bot) * 0.5f - 0.4f, p.z), new Vector3(3.0f, top - bot - 0.8f, 1.7f), 0.25f, rot); mb.Box(Concrete, new Vector3(p.x, top - 0.45f, p.z), new Vector3(h * 2f - 0.6f, 0.9f, 2.1f), 0.25f, rot); }
                    else { foreach (float o in new[] { -h * 0.6f, h * 0.6f }) { var q = e.At(at, o); mb.Box(Concrete, new Vector3(q.x, (top + bot) * 0.5f - 0.4f, q.z), new Vector3(1.8f, top - bot - 0.8f, 1.8f), 0.25f, rot); } mb.Box(Concrete, new Vector3(p.x, top - 0.45f, p.z), new Vector3(h * 2f, 0.9f, 2.2f), 0.25f, rot); }
                }
                // the boulevards cross the river under steel arches
                if (e.kind == RoadKind.Boulevard && w1 - w0 > 35f)
                    foreach (int sd in new[] { -1, 1 })
                    {
                        float L = w1 - w0 - 4f; float Rise(float t) => 13f * Mathf.Sin(Mathf.PI * t); var pts = new List<Vector3>(); for (int k = 0; k <= 22; k++) { float t = k / 22f; pts.Add(e.At(w0 + 2f + L * t, sd * (h + 0.9f)) + Vector3.up * Rise(t)); } var mid = pts[11]; var mb = T.At("Road", mid.x, mid.z); mb.Tube(Steel, pts, 0.5f, 10, 2);
                        for (float s = 5f; s < L - 4f; s += 5f) { float t = s / L; var a = e.At(w0 + 2f + s, sd * (h + 0.9f)); if (Rise(t) > 1.6f) mb.Cylinder(Dark, a + Vector3.up, a + Vector3.up * (Rise(t) - 0.3f), 0.04f, 0.04f, 5, false, false); }
                        if (sd > 0) foreach (float t in new[] { 0.32f, 0.5f, 0.68f }) { var a = e.At(w0 + 2f + L * t); var d = e.Dir(w0 + 2f + L * t); mb.Box(Steel, a + Vector3.up * Rise(t), new Vector3(e.w + 1.8f, 0.55f, 0.55f), 0.25f, Quaternion.LookRotation(new Vector3(d.x, 0, d.y))); }
                    }
            }
        }

        // ---------------------------------------------------------------- lamps
        static void LampRow(E e)
        {
            if (e.kind == RoadKind.Dirt || e.kind == RoadKind.Country || e.kind == RoadKind.Runway) return; bool city = CityLayout.Urban(e.region), burb = e.region == Region.Suburbs || e.region == Region.Uptown; if (!city && !burb && e.kind != RoadKind.Motorway && e.kind != RoadKind.Track) return;
            float gap = e.kind == RoadKind.Lane ? 30f : e.kind == RoadKind.Motorway ? 58f : burb ? 52f : 46f, s0 = e.trimA + 9f, s1 = e.len - e.trimB - 6f; float h = e.Sky ? 6.1f : e.w * 0.5f; int k = 0;
            for (float s2 = s0; s2 < s1; s2 += gap, k++)
                foreach (int sd in new[] { -1, 1 })
                {
                    float s = s2;
                    if ((burb || e.kind == RoadKind.Lane || e.kind == RoadKind.Track) && (k & 1) == (sd > 0 ? 1 : 0)) continue; if (e.Sky && e.At(s).y < 2f || WorksGen.Inside(e, s, 6f)) continue; bool over = !e.Sky && Over(e, s);
                    float off = e.Sky || over ? h + 0.25f : e.kind == RoadKind.Motorway || e.kind == RoadKind.Track ? h + 1.5f : h + 0.9f;
                    // where another road runs into this one, the lamp moves along the kerb, or there is none
                    bool free = false; foreach (float m in new[] { 0f, 3f, -3f, 6f, -6f, 9f, -9f, 12f, -12f }) { float t = s2 + m; if (t < s0 || t > s1 || m != 0f && (WorksGen.Inside(e, t, 6f) || !e.Sky && Over(e, t) != over)) continue; if (Free(W, e.At(t, sd * off))) { s = t; free = true; break; } } if (!free) continue;
                    var p = e.At(s, sd * off); p.y += e.Sky || over ? 1f : e.kind == RoadKind.Motorway || e.kind == RoadKind.Track ? -0.15f : CityLayout.Urban(e.region) ? CityLayout.Curb : 0.13f; var d = e.Dir(s) * sd; float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; // the arm points at the road
                    bool old = e.region == Region.OldTown || burb; WorldGen.Lamp(p, yaw, old ? 1 : 0, e.At(s, sd * (off - 3.8f)), T);
                }
        }
    }
}
