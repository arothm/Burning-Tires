using System;
using System.Collections.Generic;
using BurningTires.Game;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The second half of the plan: strokes to a road graph, heights, blocks, places and races.
    public partial class WorldPlan
    {
        class Nd { public Vector2 p; public bool dead; }
        class Ed { public int a, b; public List<Vector2> p; public RoadKind kind; public bool keep, dead; public float Len { get { float l = 0; for (int i = 1; i < p.Count; i++) l += (p[i] - p[i - 1]).magnitude; return l; } } }
        readonly List<Nd> N = new List<Nd>(); readonly List<Ed> E = new List<Ed>();

        int NodeAt(Vector2 p, float tol)
        {
            int best = -1; float bd = tol * tol;
            for (int i = 0; i < N.Count; i++) { if (N[i].dead) continue; float d = (N[i].p - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (best >= 0) return best;
            N.Add(new Nd { p = p }); return N.Count - 1;
        }

        static Vector2 On(List<Vector2> p, float t) { int i = Mathf.Clamp((int)t, 0, p.Count - 2); return Vector2.Lerp(p[i], p[i + 1], t - i); }

        void Planarize()
        {
            // majors first: their junctions keep their places
            var order = new List<Stroke>(strokes); order.Sort((x, y) => Rank(y.kind).CompareTo(Rank(x.kind)));
            strokes.Clear(); strokes.AddRange(order);
            // free ends reach the nearest road
            for (int si = 0; si < strokes.Count; si++)
            {
                var s = strokes[si]; if (s.closed) continue;
                for (int end = 0; end < 2; end++)
                {
                    if (!(end == 0 ? s.snapA : s.snapB)) continue;
                    var q = end == 0 ? s.p[0] : s.p[s.p.Count - 1]; float bd = 75f * 75f; int bs = -1; float bt = 0f;
                    for (int k = 0; k < strokes.Count; k++)
                    {
                        if (k == si) continue; var o = strokes[k].p;
                        for (int i = 0; i < o.Count - 1; i++)
                        {
                            var d = o[i + 1] - o[i]; float t = Mathf.Clamp01(Vector2.Dot(q - o[i], d) / Mathf.Max(1e-6f, d.sqrMagnitude)), e = (o[i] + d * t - q).sqrMagnitude - (Rank(strokes[k].kind) > 3 ? 100f : 0f);
                            if (e < bd) { bd = e; bs = k; bt = i + t; }
                        }
                    }
                    if (bs < 0) continue;
                    var at = On(strokes[bs].p, bt); int n = NodeAt(at, 24f);
                    strokes[bs].cuts.Add((bt, n));
                    if (end == 0) { s.p[0] = at; s.cuts.Add((0f, n)); } else { s.p[s.p.Count - 1] = at; s.cuts.Add((s.p.Count - 1, n)); }
                }
            }
            // crossings
            var hash = new Dictionary<long, List<(int s, int i)>>(); const float cell = 40f;
            for (int s = 0; s < strokes.Count; s++)
                for (int i = 0; i < strokes[s].p.Count - 1; i++)
                {
                    var a = strokes[s].p[i]; var b = strokes[s].p[i + 1];
                    for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / cell); x <= Mathf.FloorToInt(Mathf.Max(a.x, b.x) / cell); x++)
                        for (int z = Mathf.FloorToInt(Mathf.Min(a.y, b.y) / cell); z <= Mathf.FloorToInt(Mathf.Max(a.y, b.y) / cell); z++) { long k = ((long)x << 32) ^ (uint)z; if (!hash.TryGetValue(k, out var l)) hash[k] = l = new List<(int, int)>(); l.Add((s, i)); }
                }
            foreach (var l in hash.Values)
                for (int m = 0; m < l.Count; m++)
                    for (int n = m + 1; n < l.Count; n++)
                    {
                        if (l[m].s == l[n].s) continue; var A = strokes[l[m].s]; var B = strokes[l[n].s]; int i = l[m].i, j = l[n].i;
                        if (!SegX(A.p[i], A.p[i + 1], B.p[j], B.p[j + 1], out float t, out float u)) continue;
                        int nd = NodeAt(Vector2.Lerp(A.p[i], A.p[i + 1], t), 20f);
                        A.cuts.Add((i + t, nd)); B.cuts.Add((j + u, nd));
                    }
            // strokes to edges
            foreach (var s in strokes)
            {
                s.cuts.Sort((x, y) => x.t.CompareTo(y.t));
                var c = new List<(float t, int node)>(); foreach (var q in s.cuts) if (c.Count == 0 || c[c.Count - 1].node != q.node) c.Add(q);
                List<Vector2> Slice(float t0, float t1) { var o = new List<Vector2> { On(s.p, t0) }; for (int i = Mathf.FloorToInt(t0) + 1; i <= Mathf.CeilToInt(t1) - 1; i++) o.Add(s.p[i]); o.Add(On(s.p, t1)); return o; }
                void Add(int a, int b, List<Vector2> p) { p[0] = N[a].p; p[p.Count - 1] = N[b].p; var e = new Ed { a = a, b = b, p = p, kind = s.kind, keep = s.keepEnds }; if (a != b) E.Add(e); else if (e.Len > 150f) SplitLoop(e); }
                if (s.closed)
                {
                    if (c.Count == 0) { int a = NodeAt(s.p[0], 1f); Add(a, a, new List<Vector2>(s.p)); continue; }
                    if (c.Count > 1 && c[0].node == c[c.Count - 1].node) c.RemoveAt(c.Count - 1);
                    for (int i = 0; i + 1 < c.Count; i++) Add(c[i].node, c[i + 1].node, Slice(c[i].t, c[i + 1].t));
                    var w = Slice(c[c.Count - 1].t, s.p.Count - 1); w.AddRange(Slice(0f, c[0].t).GetRange(1, Mathf.Max(1, Slice(0f, c[0].t).Count - 1))); Add(c[c.Count - 1].node, c[0].node, w);
                }
                else
                {
                    if (c.Count == 0 || c[0].t > 1.5f) c.Insert(0, (0f, NodeAt(s.p[0], 12f)));
                    if (c[c.Count - 1].t < s.p.Count - 2.5f) c.Add((s.p.Count - 1, NodeAt(s.p[s.p.Count - 1], 12f)));
                    for (int i = 0; i + 1 < c.Count; i++) Add(c[i].node, c[i + 1].node, Slice(c[i].t, c[i + 1].t));
                }
            }
            for (int it = 0; it < 40; it++) { bool ch = Collapse(); ch |= Doubles(); ch |= Acute(); ch |= Hug(); ch |= Prune(); if (!ch) break; }
            Join(); Connect(); Prune(); Join();
            Emit();
        }

        void SplitLoop(Ed e)
        {
            int m = e.p.Count / 2; int n = NodeAt(e.p[m], 1f);
            E.Add(new Ed { a = e.a, b = n, p = e.p.GetRange(0, m + 1), kind = e.kind, keep = true }); E.Add(new Ed { a = n, b = e.a, p = e.p.GetRange(m, e.p.Count - m), kind = e.kind, keep = true });
        }

        List<int>[] Adj() { var o = new List<int>[N.Count]; for (int i = 0; i < o.Length; i++) o[i] = new List<int>(4); for (int i = 0; i < E.Count; i++) if (!E[i].dead) { o[E[i].a].Add(i); o[E[i].b].Add(i); } return o; }
        int NodeRank(int n, List<int>[] adj) { int r = 0; foreach (int e in adj[n]) r = Mathf.Max(r, Rank(E[e].kind) * 10 + 1); return r + adj[n].Count; }

        // moves the end of an edge to a node, easing the last stretch along
        void MoveEnd(Ed e, bool atB, Vector2 to)
        {
            int n = e.p.Count; var d = to - (atB ? e.p[n - 1] : e.p[0]); if (d.sqrMagnitude < 1e-6f) return;
            float run = 0f, reach = Mathf.Min(90f, e.Len * 0.7f);
            for (int k = 0; k < n; k++)
            {
                int i = atB ? n - 1 - k : k; if (k > 0) run += (e.p[i] - e.p[atB ? i + 1 : i - 1]).magnitude;
                float f = 1f - Smooth(0f, reach, run); if (k == n - 1) f = 0f; if (f <= 0f) break; e.p[i] += d * (k == 0 ? 1f : f);
            }
        }

        bool Collapse()
        {
            var adj = Adj(); bool any = false;
            for (int i = 0; i < E.Count; i++)
            {
                var e = E[i]; if (e.dead || e.a == e.b) { if (e.a == e.b && !e.dead) { e.dead = true; any = true; } continue; }
                float need = 30f; foreach (int n in new[] { e.a, e.b }) foreach (int o in adj[n]) if (!E[o].dead) need = Mathf.Max(need, Width(E[o].kind) * 0.5f + (Rank(E[o].kind) >= 5 ? 30f : 22f));
                if (e.keep) need = 18f;
                if (e.Len >= need) continue;
                int keep = NodeRank(e.a, adj) >= NodeRank(e.b, adj) ? e.a : e.b, gone = keep == e.a ? e.b : e.a; e.dead = true; any = true;
                foreach (int o in adj[gone]) { var q = E[o]; if (q.dead) continue; if (q.a == gone) { MoveEnd(q, false, N[keep].p); q.a = keep; } if (q.b == gone) { MoveEnd(q, true, N[keep].p); q.b = keep; } adj[keep].Add(o); }
                N[gone].dead = true; adj[gone].Clear();
            }
            return any;
        }

        bool Doubles()
        {
            var seen = new Dictionary<(int, int), int>(); bool any = false;
            for (int i = 0; i < E.Count; i++)
            {
                var e = E[i]; if (e.dead) continue; var k = e.a < e.b ? (e.a, e.b) : (e.b, e.a);
                if (!seen.TryGetValue(k, out int j)) { seen[k] = i; continue; }
                var o = E[j]; float gap = (On(e.p, (e.p.Count - 1) * 0.5f) - On(o.p, (o.p.Count - 1) * 0.5f)).magnitude; if (gap > 60f) continue;
                bool dropNew = Rank(o.kind) > Rank(e.kind) || Rank(o.kind) == Rank(e.kind) && o.Len <= e.Len; (dropNew ? e : o).dead = true; if (!dropNew) seen[k] = i; any = true;
            }
            return any;
        }

        Vector2 OutDir(Ed e, int node, float reach = 26f)
        {
            bool fwd = e.a == node; int n = e.p.Count; float run = 0f; var o = fwd ? e.p[0] : e.p[n - 1]; var last = o;
            for (int k = 1; k < n; k++) { var q = e.p[fwd ? k : n - 1 - k]; run += (q - last).magnitude; last = q; if (run >= reach) break; }
            return (last - o).normalized;
        }

        bool Acute()
        {
            var adj = Adj(); bool any = false;
            for (int n = 0; n < N.Count; n++)
            {
                if (N[n].dead || adj[n].Count < 2) continue;
                var l = adj[n]; l.Sort((x, y) => { var p = OutDir(E[x], n); var q = OutDir(E[y], n); return Mathf.Atan2(p.y, p.x).CompareTo(Mathf.Atan2(q.y, q.x)); });
                for (int i = 0; i < l.Count; i++)
                {
                    var a = E[l[i]]; var b = E[l[(i + 1) % l.Count]]; if (a == b || a.dead || b.dead) continue;
                    if (Vector2.Angle(OutDir(a, n), OutDir(b, n)) > 33f) continue;
                    var weak = Rank(a.kind) < Rank(b.kind) || Rank(a.kind) == Rank(b.kind) && a.Len < b.Len ? a : b; if (Rank(weak.kind) > 3 || weak.keep) continue;
                    weak.dead = true; any = true;
                }
            }
            return any;
        }

        // a small street that runs right beside another road serves no one
        bool Hug()
        {
            bool any = false; var hash = new Dictionary<long, List<(int e, Vector2 p)>>(); const float cell = 40f; long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
            for (int i = 0; i < E.Count; i++) { if (E[i].dead) continue; foreach (var q in Resample(E[i].p, 10f)) { long k = Key(Mathf.FloorToInt(q.x / cell), Mathf.FloorToInt(q.y / cell)); if (!hash.TryGetValue(k, out var l)) hash[k] = l = new List<(int, Vector2)>(); l.Add((i, q)); } }
            var order = new List<int>(); for (int i = 0; i < E.Count; i++) if (!E[i].dead && !E[i].keep && Rank(E[i].kind) <= 3) order.Add(i); order.Sort((x, y) => Rank(E[x].kind) != Rank(E[y].kind) ? Rank(E[x].kind).CompareTo(Rank(E[y].kind)) : E[x].Len.CompareTo(E[y].Len));
            foreach (int i in order)
            {
                var pts = Resample(E[i].p, 10f); var near = new Dictionary<int, int>(); int inner = 0;
                for (int k = 1; k < pts.Count - 1; k++)
                {
                    inner++; var seen = new HashSet<int>(); int cx = Mathf.FloorToInt(pts[k].x / cell), cz = Mathf.FloorToInt(pts[k].y / cell);
                    for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (hash.TryGetValue(Key(cx + x, cz + z), out var l)) foreach (var (e, q) in l) { if (e == i || E[e].dead || seen.Contains(e)) continue; float lim = (Width(E[e].kind) + Width(E[i].kind)) * 0.5f + 17f; if ((q - pts[k]).sqrMagnitude < lim * lim) seen.Add(e); }
                    foreach (int e in seen) { near.TryGetValue(e, out int c); near[e] = c + 1; }
                }
                foreach (var kv in near) if (kv.Value > inner * 0.62f && inner > 2) { E[i].dead = true; any = true; break; }
            }
            return any;
        }

        bool Prune()
        {
            bool any = false;
            for (int it = 0; it < 30; it++)
            {
                var deg = new int[N.Count]; foreach (var e in E) if (!e.dead) { deg[e.a]++; deg[e.b]++; } bool ch = false;
                foreach (var e in E) if (!e.dead && !e.keep && Rank(e.kind) <= 5 && (deg[e.a] == 1 || deg[e.b] == 1)) { e.dead = true; ch = any = true; }
                if (!ch) break;
            }
            return any;
        }

        // nodes where a road only bends become part of it
        void Join()
        {
            var adj = Adj();
            for (int n = 0; n < N.Count; n++)
            {
                var l = adj[n]; l.RemoveAll(i => E[i].dead); if (l.Count != 2 || l[0] == l[1]) continue;
                var a = E[l[0]]; var b = E[l[1]]; if (a.kind != b.kind) continue;
                if (a.b != n) { a.p.Reverse(); (a.a, a.b) = (a.b, a.a); } if (b.a != n) { b.p.Reverse(); (b.a, b.b) = (b.b, b.a); }
                if (a.a == b.b || a.Len + b.Len > 1600f) continue;
                a.p.AddRange(b.p.GetRange(1, b.p.Count - 1)); a.b = b.b; a.keep |= b.keep; b.dead = true; N[n].dead = true;
                var m = adj[a.b]; m.Remove(l[1]); m.Add(l[0]); l.Clear();
            }
        }

        // every road can be reached: loose parts get a link to the main network, far ones go
        void Connect()
        {
            for (int guard = 0; guard < 60; guard++)
            {
                var adj = Adj(); var comp = new int[N.Count]; int nc = 0; var size = new List<float> { 0f };
                for (int s = 0; s < N.Count; s++)
                {
                    if (N[s].dead || comp[s] != 0 || adj[s].Count == 0) continue; nc++; float sz = 0f; var st = new Stack<int>(); st.Push(s); comp[s] = nc;
                    while (st.Count > 0) { int n = st.Pop(); foreach (int e in adj[n]) { sz += E[e].Len; int m = E[e].a == n ? E[e].b : E[e].a; if (comp[m] == 0) { comp[m] = nc; st.Push(m); } } }
                    size.Add(sz);
                }
                if (nc <= 1) return; int main = 1; for (int i = 2; i <= nc; i++) if (size[i] > size[main]) main = i; int c = main == 1 ? 2 : 1;
                float bd = 420f * 420f; int bn = -1, be = -1; float bt = 0f;
                for (int n = 0; n < N.Count; n++)
                {
                    if (N[n].dead || comp[n] != c) continue;
                    for (int i = 0; i < E.Count; i++)
                    {
                        var e = E[i]; if (e.dead || comp[e.a] != main || e.kind == RoadKind.Runway) continue;
                        for (int k = 0; k < e.p.Count - 1; k++) { var d = e.p[k + 1] - e.p[k]; float t = Mathf.Clamp01(Vector2.Dot(N[n].p - e.p[k], d) / Mathf.Max(1e-6f, d.sqrMagnitude)), q = (e.p[k] + d * t - N[n].p).sqrMagnitude; if (q < bd) { bd = q; bn = n; be = i; bt = k + t; } }
                    }
                }
                if (bn < 0) { foreach (var e in E) if (!e.dead && comp[e.a] == c) e.dead = true; continue; }
                var E0 = E[be]; var at = On(E0.p, bt); int nn; float la = 0f; for (int k = 1; k <= (int)bt; k++) la += (E0.p[k] - E0.p[k - 1]).magnitude;
                if (la < 50f) nn = E0.a; else if (E0.Len - la < 50f) nn = E0.b;
                else
                {
                    N.Add(new Nd { p = at }); nn = N.Count - 1; int k = (int)bt; var tail = new List<Vector2> { at }; tail.AddRange(E0.p.GetRange(k + 1, E0.p.Count - k - 1)); var head = E0.p.GetRange(0, k + 1); head.Add(at);
                    E.Add(new Ed { a = nn, b = E0.b, p = tail, kind = E0.kind, keep = E0.keep }); E0.p = head; E0.b = nn;
                }
                E.Add(new Ed { a = bn, b = nn, p = new List<Vector2> { N[bn].p, (N[bn].p + N[nn].p) * 0.5f, N[nn].p }, kind = RoadKind.Street, keep = true });
            }
        }

        // merging junctions can leave an end folded back on itself: drop the points that make a hairpin
        static List<Vector2> Unfold(List<Vector2> p)
        {
            var o = new List<Vector2>(p); var a = o[0]; var b = o[o.Count - 1]; float all = 0f; for (int i = 1; i < o.Count; i++) all += (o[i] - o[i - 1]).magnitude; float near = Mathf.Min(16f, all * 0.2f);
            o.RemoveAll(q => q != a && q != b && ((q - a).sqrMagnitude < near * near || (q - b).sqrMagnitude < near * near));
            for (bool ch = true; ch;) { ch = false; for (int i = 1; i < o.Count - 1; i++) if (Vector2.Dot((o[i] - o[i - 1]).normalized, (o[i + 1] - o[i]).normalized) < -0.1f) { o.RemoveAt(i); ch = true; break; } }
            return o;
        }

        static List<Vector2> Resample(List<Vector2> p, float step)
        {
            float len = 0f; for (int i = 1; i < p.Count; i++) len += (p[i] - p[i - 1]).magnitude;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / step)); var o = new List<Vector2> { p[0] }; float run = 0f; int k = 1; float want = len / n;
            for (int i = 1; i < p.Count && k < n; i++) { float d = (p[i] - p[i - 1]).magnitude; while (k < n && run + d >= want * k) { o.Add(Vector2.Lerp(p[i - 1], p[i], (want * k - run) / Mathf.Max(1e-6f, d))); k++; } run += d; }
            while (o.Count < n) o.Add(p[p.Count - 1]); o.Add(p[p.Count - 1]); return o;
        }

        void Emit()
        {
            var map = new int[N.Count]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            int Id(int n) { if (map[n] < 0) { map[n] = W.nodes.Count; W.nodes.Add(new CityLayout.Node { id = map[n], p = new Vector3(N[n].p.x, 0, N[n].p.y) }); } return map[n]; }
            foreach (var e in E)
            {
                if (e.dead) continue;
                var p = Resample(Unfold(e.p), 9f); for (int it = 0; it < 3; it++) { var q = new List<Vector2>(p); for (int i = 1; i < p.Count - 1; i++) q[i] = p[i] * 0.5f + (p[i - 1] + p[i + 1]) * 0.25f; p = q; }
                AddEdge(Id(e.a), Id(e.b), p, e.kind);
            }
            // the skyway: over the boulevards from the west side of the outer ring to the east side
            var c = NearNode(Centre); var west = NearNode(Pol(Ring(R3, Ang[4] * Mathf.Deg2Rad), Ang[4])); var east = NearNode(Pol(Ring(R3, Ang[0] * Mathf.Deg2Rad), Ang[0]));
            W.nodes[c].roundabout = true; W.Index();
            var sky = new List<Vector2>();
            foreach (var (from, to) in new[] { (west, c), (c, east) })
            {
                int at = from; foreach (int ei in W.FindPath(from, to, e => e.kind == RoadKind.Boulevard ? e.len : 1e5f)) { var e = W.edges[ei]; bool f = e.a == at; for (int i = 0; i < e.pts.Length; i++) { var q = e.pts[f ? i : e.pts.Length - 1 - i]; if (sky.Count == 0 || (sky[sky.Count - 1] - new Vector2(q.x, q.z)).sqrMagnitude > 4f) sky.Add(new Vector2(q.x, q.z)); } at = e.Other(at); }
            }
            sky = Resample(sky, 9f); for (int it = 0; it < 10; it++) { var q = new List<Vector2>(sky); for (int i = 1; i < sky.Count - 1; i++) q[i] = sky[i] * 0.5f + (sky[i - 1] + sky[i + 1]) * 0.25f; sky = q; }
            AddEdge(west, east, sky, RoadKind.Viaduct);
            Log($"graph: {W.nodes.Count} nodes, {W.edges.Count} edges");
        }

        int NearNode(Vector2 p) { int b = 0; float bd = float.MaxValue; foreach (var n in W.nodes) { float d = (new Vector2(n.p.x, n.p.z) - p).sqrMagnitude; if (d < bd) { bd = d; b = n.id; } } return b; }

        void AddEdge(int a, int b, List<Vector2> p, RoadKind kind)
        {
            var e = new CityLayout.Edge { id = W.edges.Count, a = a, b = b, kind = kind, w = Width(kind), pts = new Vector3[p.Count] }; for (int i = 0; i < p.Count; i++) e.pts[i] = new Vector3(p[i].x, 0, p[i].y);
            e.lanes = kind switch { RoadKind.Boulevard => 3, RoadKind.Motorway => 3, RoadKind.Avenue => 2, _ => 1 };
            var m = p[p.Count / 2]; e.region = RegionOf(m.x, m.y); W.edges.Add(e);
        }

        // ---------------------------------------------------------------- the land
        // 1 where the ground is built flat (y = 0): the city, the harbour, the industrial belt
        public float Flat(float x, float z)
        {
            float f = 0f; float dx = (x - Centre.x) / 1.08f, dz = z - Centre.y; f = Mathf.Max(f, 1f - Smooth(R3 * 1.13f + 40f, R3 * 1.13f + 300f, Mathf.Sqrt(dx * dx + dz * dz)));
            void Oval(float kx, float kz, float rx, float rz, float soft) { var c = K(kx, kz); float d = Mathf.Sqrt((x - c.x) * (x - c.x) / (rx * rx) + (z - c.y) * (z - c.y) / (rz * rz)); f = Mathf.Max(f, 1f - Smooth(1f, 1f + soft, d)); }
            Oval(3.5f, 2.2f, 540f, 470f, 0.45f); Oval(6.95f, 2.55f, 720f, 640f, 0.35f); Oval(8.55f, 3.9f, 1130f, 620f, 0.25f); Oval(5.0f, 1.6f, 1900f, 560f, 0.3f); Oval(3.85f, 2.7f, 900f, 560f, 0.35f); Oval(6.25f, 2.05f, 620f, 520f, 0.3f); Oval(6.65f, 3.2f, 640f, 420f, 0.35f); Oval(4.0f, 1.8f, 900f, 420f, 0.35f); Oval(7.4f, 3.6f, 700f, 420f, 0.4f); Oval(8.95f, 2.95f, 640f, 420f, 0.4f);
            return f;
        }

        public float LandHeight(float x, float z)
        {
            float shore = Shore(x, z);
            if (shore < -150f) return Mathf.Lerp(-14f, -9f, Smooth(-900f, -150f, shore));
            // the regions' own hills, blended
            float n2 = Fbm(x, z, 1300f, 4, 31) * 260f, n3 = Fbm(x, z, 1300f, 4, 57) * 260f, bd = float.MaxValue; var ds = new float[Seats.Length];
            for (int i = 0; i < Seats.Length; i++) { ds[i] = SeatDist(Seats[i], x, z, n2 * 0.4f, n3 * 0.4f); bd = Mathf.Min(bd, ds[i]); }
            float h = 0f, t = 0f;
            for (int i = 0; i < Seats.Length; i++)
            {
                float w = Mathf.Exp(-(ds[i] - bd) * 6.5f); if (w < 0.004f) continue; float v;
                switch (Seats[i].r)
                {
                    case Region.Suburbs: v = 7f + 6f * Fbm(x, z, 520f, 3, 71); break;
                    case Region.Uptown: v = 6f + 74f * Smooth(K(0, 4.05f).y, K(0, 5.0f).y, z) + 5f * Fbm(x, z, 300f, 3, 73); break;
                    case Region.Canyon: { float r = Ridge(x, z, 1150f, 4, 81), q = 52f + 190f * r; float st = 17f, k = q / st, fr = k - Mathf.Floor(k); v = (Mathf.Floor(k) + Smooth(0.45f, 1f, fr)) * st * 0.55f + q * 0.45f; break; } // stepped like layered rock
                    case Region.Highlands: v = 64f + 205f * Ridge(x, z, 1500f, 5, 91) + 8f * Fbm(x, z, 240f, 3, 93); break;
                    case Region.Farmland: v = 7f + 7f * Fbm(x, z, 900f, 3, 75); break;
                    case Region.Airfield: v = 31f; { var c = K(8.9f, 5.5f); float d = Mathf.Sqrt((x - c.x) * (x - c.x) / (1350f * 1350f) + (z - c.y) * (z - c.y) / (850f * 850f)); v += 85f * Smooth(1f, 1.7f, d) * Ridge(x, z, 900f, 4, 77); } break;
                    default: v = 1.5f + 1.5f * Fbm(x, z, 400f, 2, 79); break;
                }
                h += v * w; t += w;
            }
            h /= t;
            // mountains close the map to the west, north and east
            float outX = Mathf.Abs(x) - (CityLayout.HalfX - 260f), outZ = z - (CityLayout.HalfZ - 240f), o = Mathf.Max(outX, outZ);
            if (o > 0f) h += Smooth(0f, 900f, o) * (150f + 260f * Ridge(x, z, 1900f, 5, 95)) + Smooth(0f, 200f, o) * 22f;
            h = Mathf.Lerp(h, 0f, Flat(x, z));
            // the lake basin with its rim, and the river's valley
            float dl = Mathf.Sqrt((x - W.lake.x) * (x - W.lake.x) + (z - W.lake.z) * (z - W.lake.z)) / (W.lakeR * (1f + 0.16f * Fbm(x, z, 420f, 3, 97)));
            if (dl < 2f) { h = Mathf.Lerp(LakeLevel + 5f, h, Smooth(1.05f, 1.75f, dl)); if (dl < 1.05f) h = LakeLevel + 5f - 19f * Smooth(1.05f, 0.72f, dl); }
            float dr = RiverDist(x, z, out float al), rh = RiverHalf(al); float bank = dr - rh;
            if (al > 0.005f || dr < rh) { float lim = -0.2f + Mathf.Max(0f, bank - 9f) * Mathf.Lerp(0.75f, 0.42f, Smooth(0f, 0.2f, al)); if (dl > 1.05f) h = Mathf.Min(h, Mathf.Max(lim, -0.2f)); }
            if (bank < 0f && dl > 1.02f) h = Mathf.Lerp(-0.3f, -6.5f, Smooth(0f, 7f, -bank));
            // the beach: a slope into the sea
            float sea = Mathf.Lerp(-9f, -1.2f, Smooth(-150f, 0f, shore)); h = shore < 0f ? sea : Mathf.Lerp(-1.2f, h, Smooth(0f, Mathf.Lerp(60f, 170f, Smooth(4f, 40f, h)), shore));
            return h;
        }

        void Heights()
        {
            W.Index();
            // points shared by all roads at a node
            var idx = new List<int[]>(); int count = W.nodes.Count; var pos = new List<Vector2>(); foreach (var n in W.nodes) pos.Add(new Vector2(n.p.x, n.p.z));
            foreach (var e in W.edges) { var a = new int[e.pts.Length]; a[0] = e.a; a[a.Length - 1] = e.b; for (int i = 1; i < a.Length - 1; i++) { a[i] = count++; pos.Add(new Vector2(e.pts[i].x, e.pts[i].z)); } idx.Add(a); }
            var y = new float[count]; var land = new float[count]; var pin = new bool[count]; var pull = new float[count]; var wet = new bool[count];
            for (int i = 0; i < count; i++)
            {
                var p = pos[i]; float f = Flat(p.x, p.y); land[i] = LandHeight(p.x, p.y); pull[i] = 0.05f; float dr = RiverDist(p.x, p.y, out float al), rh = RiverHalf(al);
                if (dr < rh + 6f) { wet[i] = true; pull[i] = 0f; land[i] = 1.6f; }
                else if (f > 0.995f) { pin[i] = true; land[i] = 0f; }
                if (!wet[i]) land[i] = Mathf.Max(land[i], f > 0.5f ? 0f : 1.4f); y[i] = land[i];
            }
            // the runway and its circuit are level ground
            foreach (var e in W.edges) if (e.kind == RoadKind.Runway || e.kind == RoadKind.Track) foreach (int i in idx[e.id]) { pin[i] = true; y[i] = land[i] = 31f + (e.kind == RoadKind.Track ? 2.2f * Mathf.Sin(pos[i].x / 260f) * Smooth(K(0, 5.5f).y, K(0, 5.75f).y, pos[i].y) : 0f); }
            // blend: smooth the profiles, then keep the slopes drivable
            for (int it = 0; it < 160; it++)
            {
                var acc = new float[count]; var cnt = new int[count];
                foreach (var e in W.edges) { if (e.Sky) continue; var a = idx[e.id]; for (int i = 0; i < a.Length; i++) { if (i > 0) { acc[a[i]] += y[a[i - 1]]; cnt[a[i]]++; } if (i < a.Length - 1) { acc[a[i]] += y[a[i + 1]]; cnt[a[i]]++; } } }
                for (int i = 0; i < count; i++) if (!pin[i] && cnt[i] > 0) y[i] = Mathf.Lerp(Mathf.Lerp(y[i], acc[i] / cnt[i], 0.75f), land[i], pull[i]);
            }
            for (int it = 0; it < 6000; it++)
            {
                bool ok = true;
                foreach (var e in W.edges)
                {
                    if (e.Sky) continue; float g = e.kind == RoadKind.Motorway ? 0.065f : e.kind == RoadKind.Dirt ? 0.16f : 0.115f; var a = idx[e.id];
                    for (int i = 1; i < a.Length; i++)
                    {
                        float d = (pos[a[i]] - pos[a[i - 1]]).magnitude * g, dy = y[a[i]] - y[a[i - 1]]; if (Mathf.Abs(dy) <= d) continue; ok = false;
                        float over = Mathf.Sign(dy) * (Mathf.Abs(dy) - d); bool pa = pin[a[i - 1]], pb = pin[a[i]]; if (pa && pb) continue; if (pa) y[a[i]] -= over; else if (pb) y[a[i - 1]] += over; else { y[a[i]] -= over * 0.5f; y[a[i - 1]] += over * 0.5f; }
                    }
                }
                if (ok) break;
            }
            foreach (var e in W.edges)
            {
                var a = idx[e.id];
                for (int i = 0; i < a.Length; i++)
                {
                    float v = y[a[i]];
                    if (!e.Sky)
                    {
                        // low arched bridges over the river in town; elsewhere the deck simply spans the valley
                        var p = pos[a[i]]; float dr = RiverDist(p.x, p.y, out float al), rh = RiverHalf(al); bool inner = i > 0 && i < a.Length - 1;
                        if (inner && dr < rh + 8f && Flat(p.x, p.y) > 0.9f) v = 1.7f * Smooth(rh + 8f, 0f, dr); if (dr < rh + 2f) { e.bridge = true; if (Flat(p.x, p.y) <= 0.9f) v = Mathf.Max(v, 1.2f); }
                    }
                    e.pts[i].y = v;
                }
                if (e.Sky) { e.Measure(); const float ramp = 150f, H = 8.8f; for (int i = 0; i < e.pts.Length; i++) { float s = e.cum[i]; e.pts[i].y = H * Smooth(6f, ramp, s) * Smooth(6f, ramp, e.len - s); } e.bridge = true; }
            }
            foreach (var n in W.nodes) n.p.y = y[n.id];
        }

        // ---------------------------------------------------------------- blocks: the faces between the streets
        static float Area(IList<Vector2> p) { float a = 0f; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y; return a * 0.5f; }

        void Blocks()
        {
            var outE = new List<int>[W.nodes.Count]; for (int i = 0; i < outE.Length; i++) outE[i] = new List<int>(); // half-edges: id*2 (a->b), id*2+1 (b->a)
            Vector2 Dir(int h) { var e = W.edges[h >> 1]; var d = (h & 1) == 0 ? e.At(Mathf.Min(20f, e.len * 0.5f)) - e.pts[0] : e.At(Mathf.Max(e.len - 20f, e.len * 0.5f)) - e.pts[e.pts.Length - 1]; return new Vector2(d.x, d.z); }
            foreach (var e in W.edges) { e.Measure(); if (e.Sky) continue; outE[e.a].Add(e.id * 2); outE[e.b].Add(e.id * 2 + 1); }
            foreach (var l in outE) l.Sort((x, y) => { var p = Dir(x); var q = Dir(y); return Mathf.Atan2(p.y, p.x).CompareTo(Mathf.Atan2(q.y, q.x)); });
            var done = new HashSet<int>(); int bad = 0;
            foreach (var e0 in W.edges)
            {
                if (e0.Sky) continue;
                for (int sd = 0; sd < 2; sd++)
                {
                    int h = e0.id * 2 + sd; if (done.Contains(h)) continue; var face = new List<int>();
                    for (int guard = 0; guard < 4000; guard++)
                    {
                        done.Add(h); face.Add(h); var e = W.edges[h >> 1]; int v = (h & 1) == 0 ? e.b : e.a; var l = outE[v]; int i = l.IndexOf(h ^ 1); h = l[(i - 1 + l.Count) % l.Count]; if (h == face[0]) break;
                    }
                    var mid = new List<Vector2>(); foreach (int k in face) { var e = W.edges[k >> 1]; int n = e.pts.Length; for (int i = 0; i < n - 1; i++) { var p = e.pts[(k & 1) == 0 ? i : n - 1 - i]; mid.Add(new Vector2(p.x, p.z)); } }
                    float ar = Area(mid); if (ar < 300f || ar > 420000f) continue;
                    bool flat = true; foreach (var p in mid) if (Flat(p.x, p.y) < 0.985f) { flat = false; break; } if (!flat) continue;
                    var kerb = Inset(face); if (kerb == null) { bad++; Log($"no block at {mid[0]} area {ar:F0} sides {face.Count}"); continue; }
                    float ka = Area(kerb); if (ka < 90f) continue; var c = Vector2.zero; float s = 0f; for (int i = 0, j = kerb.Count - 1; i < kerb.Count; j = i++) { float cr = kerb[j].x * kerb[i].y - kerb[i].x * kerb[j].y; c += (kerb[j] + kerb[i]) * cr; s += cr; } c /= 3f * s;
                    var b = new CityLayout.Block { id = W.blocks.Count, poly = kerb.ToArray(), area = ka, cx = c.x, cz = c.y, region = RegionOf(c.x, c.y) };
                    if (b.region == Region.Sea) b.region = Region.Harbour;
                    float r = (c - Centre).magnitude; b.core = 1f - Smooth(R1 * 0.7f, R3, r);
                    bool water = false; foreach (var q in W.river) if (CityLayout.Inside(b.poly, q.x, q.y)) { water = true; break; }
                    float u = rng.Next();
                    b.use = water ? BlockUse.Water : ka < 420f ? BlockUse.Plaza : b.region == Region.Harbour || b.region == Region.Industrial ? BlockUse.Yard : b.region == Region.Downtown && r > R1 && u < 0.09f || b.region == Region.OldTown && u < 0.07f || b.region == Region.Suburbs ? BlockUse.Park : BlockUse.Built;
                    W.blocks.Add(b); if (!water) { Faces[b.id] = mid; foreach (int k in face) Covered.Add(k); }
                }
            }
            Log($"blocks: {W.blocks.Count}, failed {bad}");
        }

        // the ground of each block out to the middle of its streets, and the half-roads it covers (edge id * 2, + 1 for b -> a)
        public readonly Dictionary<int, List<Vector2>> Faces = new Dictionary<int, List<Vector2>>(); public readonly HashSet<int> Covered = new HashSet<int>();

        // the kerb line inside a face: every road's edge moved in by half its width, joined at rounded corners
        List<Vector2> Inset(List<int> face)
        {
            var sides = new List<List<Vector2>>();
            foreach (int h in face)
            {
                var e = W.edges[h >> 1]; int n = e.pts.Length; bool f = (h & 1) == 0; var o = new List<Vector2>(); float d = e.w * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    int k = f ? i : n - 1 - i, kp = f ? k - 1 : k + 1, kn = f ? k + 1 : k - 1; var p = e.pts[k]; var a = kp >= 0 && kp < n ? e.pts[kp] : p; var b = kn >= 0 && kn < n ? e.pts[kn] : p; var t = new Vector2(b.x - a.x, b.z - a.z).normalized;
                    o.Add(new Vector2(p.x - t.y * d, p.z + t.x * d)); // left of the walk
                }
                sides.Add(o);
            }
            int m = sides.Count; var start = new (int i, float t, Vector2 p)[m]; var end = new (int i, float t, Vector2 p)[m];
            for (int k = 0; k < m; k++) { start[k] = (0, 0f, sides[k][0]); end[k] = (sides[k].Count - 2, 1f, sides[k][sides[k].Count - 1]); }
            var joints = new List<Vector2>[m];
            for (int k = 0; k < m; k++)
            {
                int q = (k + 1) % m; var A = sides[k]; var B = sides[q]; joints[k] = new List<Vector2>(); bool hit = false;
                if (face[k] == (face[q] ^ 1))
                {
                    // the end of a close: round the turning head
                    var e = W.edges[face[k] >> 1]; var tip = (face[k] & 1) == 0 ? e.pts[e.pts.Length - 1] : e.pts[0]; var c = new Vector2(tip.x, tip.z); var a0 = A[A.Count - 1] - c; float r = a0.magnitude;
                    for (int s = 1; s < 8; s++) { float g = -s / 8f * Mathf.PI; joints[k].Add(c + new Vector2(a0.x * Mathf.Cos(g) - a0.y * Mathf.Sin(g), a0.x * Mathf.Sin(g) + a0.y * Mathf.Cos(g))); } continue;
                }
                for (int i = A.Count - 2; i >= Mathf.Max(0, A.Count - 14) && !hit; i--)
                    for (int j = 0; j < Mathf.Min(B.Count - 1, 13); j++)
                        if (SegX(A[i], A[i + 1], B[j], B[j + 1], out float t, out float u)) { end[k] = (i, t, Vector2.Lerp(A[i], A[i + 1], t)); start[q] = (j, u, end[k].p); hit = true; break; }
                if (hit) continue;
                // no crossing: extend both sides to their meeting point, or bridge the gap
                Vector2 a1 = A[A.Count - 1], ad = (a1 - A[A.Count - 2]).normalized, b0 = B[0], bd = (B[1] - b0).normalized; float den = ad.x * bd.y - ad.y * bd.x;
                if (Mathf.Abs(den) > 0.08f) { var w = b0 - a1; float ta = (w.x * bd.y - w.y * bd.x) / den, tb = (w.x * ad.y - w.y * ad.x) / den; if (ta > -30f && ta < 45f && tb < 30f && tb > -45f) joints[k].Add(a1 + ad * ta); }
            }
            var poly = new List<Vector2>();
            for (int k = 0; k < m; k++)
            {
                var A = sides[k]; float s0 = start[k].i + start[k].t, s1 = end[k].i + end[k].t; if (s0 < s1) { poly.Add(start[k].p); for (int i = Mathf.FloorToInt(s0) + 1; i <= Mathf.CeilToInt(s1) - 1; i++) poly.Add(A[i]); poly.Add(end[k].p); } else poly.Add((start[k].p + end[k].p) * 0.5f);
                poly.AddRange(joints[k]);
            }
            poly = Untangle(Clean(poly, 0.6f)); if (poly == null || poly.Count < 3 || Area(poly) < 60f) return null;
            poly = Untangle(Clean(Rounded(Thin(poly, 0.06f), 6.5f), 0.25f)); return poly == null || Area(poly) < 60f ? null : poly;
        }

        public static List<Vector2> Clean(List<Vector2> p, float min)
        {
            var o = new List<Vector2>(); foreach (var q in p) if (o.Count == 0 || (o[o.Count - 1] - q).sqrMagnitude > min * min) o.Add(q);
            while (o.Count > 2 && (o[0] - o[o.Count - 1]).sqrMagnitude < min * min) o.RemoveAt(o.Count - 1); return o;
        }
        // drops points that lie on a straight line
        public static List<Vector2> Thin(List<Vector2> p, float tol)
        {
            var o = new List<Vector2>(p);
            for (int i = 0; i < o.Count && o.Count > 4;) { var a = o[(i - 1 + o.Count) % o.Count]; var b = o[(i + 1) % o.Count]; var d = b - a; float L = d.magnitude; float off = L > 1e-4f ? Mathf.Abs((o[i].x - a.x) * d.y - (o[i].y - a.y) * d.x) / L : 0f; if (off < tol && L < 60f) o.RemoveAt(i); else i++; }
            return o;
        }
        // keeps the largest simple counter-clockwise loop of a polygon that crosses itself
        public static List<Vector2> Untangle(List<Vector2> p)
        {
            for (int guard = 0; guard < 40; guard++)
            {
                int n = p.Count; if (n < 3) return null; bool cut = false;
                for (int i = 0; i < n && !cut; i++)
                    for (int j = i + 2; j < n; j++)
                    {
                        if (i == 0 && j == n - 1) continue; if (!SegX(p[i], p[i + 1], p[j], p[(j + 1) % n], out float t, out _)) continue;
                        var x = Vector2.Lerp(p[i], p[i + 1], t); var a = new List<Vector2> { x }; a.AddRange(p.GetRange(i + 1, j - i)); var b = p.GetRange(0, i + 1); b.Add(x); b.AddRange(p.GetRange(j + 1, n - j - 1));
                        p = Clean(Area(a) > Area(b) ? a : b, 0.05f); cut = true; break;
                    }
                if (!cut) return p;
            }
            return p;
        }
        static List<Vector2> Rounded(List<Vector2> p, float r)
        {
            var o = new List<Vector2>(); int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i - 1 + n) % n], b = p[i], c = p[(i + 1) % n], d1 = b - a, d2 = c - b; float l1 = d1.magnitude, l2 = d2.magnitude, turn = Vector2.Angle(d1, d2);
                if (turn < 16f) { o.Add(b); continue; }
                float t = Mathf.Min(r * Mathf.Tan(Mathf.Min(turn, 150f) * 0.5f * Mathf.Deg2Rad), Mathf.Min(l1, l2) * 0.46f, 16f); if (t < 0.5f) { o.Add(b); continue; }
                Vector2 q0 = b - d1 / l1 * t, q2 = b + d2 / l2 * t; int k = Mathf.Clamp(Mathf.CeilToInt(turn / 14f), 3, 9); for (int s = 0; s <= k; s++) { float u = s / (float)k; o.Add((1 - u) * (1 - u) * q0 + 2 * u * (1 - u) * b + u * u * q2); }
            }
            return o;
        }

        // how far from a junction each road is clear of its neighbours
        // Junctions are level: the main road is flat across them, and the side roads take its height
        // until they are clear of it and only then climb or fall. Otherwise the edges of a sloping
        // road stand as steps across the other one's lanes.
        void Level() { Level(true); Level(false); }
        void Level(bool mains)
        {
            float Flat(CityLayout.Edge e, bool atA) => Mathf.Min(Mathf.Max((atA ? e.trimA : e.trimB) + 9.5f, mains ? e.w * 0.5f + 2f : 0f), e.len * (mains ? 0.35f : 0.45f)); // as far as the paving of the junction reaches
            // a point on the road exactly where the level part ends
            void Split(CityLayout.Edge e, float s) { for (int i = 1; i < e.pts.Length; i++) if (e.cum[i] > s) { if (s - e.cum[i - 1] > 0.6f && e.cum[i] - s > 0.6f) { var l = new List<Vector3>(e.pts); l.Insert(i, e.At(s)); e.pts = l.ToArray(); e.Measure(); } return; } }
            var ends = new List<(CityLayout.Edge e, bool atA, CityLayout.Node n, int m0, int m1)>();
            foreach (var n in W.nodes)
            {
                if (n.edges.FindAll(i => !W.edges[i].Sky).Count < 3) continue; W.MainRoads(n, out int m0, out int m1);
                foreach (int id in n.edges) if (!W.edges[id].Sky && (id == m0 || id == m1) == mains) ends.Add((W.edges[id], W.edges[id].a == n.id, n, m0, m1));
            }
            foreach (var x in ends) { float f = Flat(x.e, x.atA); Split(x.e, x.atA ? f : x.e.len - f); }
            var ys = new Dictionary<int, float[]>(); var hold = new List<(int id, int i, float y)>(); int moved = 0; float steep = 0f;
            foreach (var (e, atA, n, m0, m1) in ends)
            {
                float flat = Flat(e, atA) + 0.01f;
                float Target(Vector3 p)
                {
                    float best = float.MaxValue, y = n.p.y; if (mains) return y;
                    foreach (int mi in new[] { m0, m1 }) { if (mi < 0) continue; var m = W.edges[mi]; bool ma = m.a == n.id; float far = Mathf.Min(m.len, 110f); for (float s = 0f; s <= far; s += 2f) { var q = m.At(ma ? s : m.len - s); float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z); if (d < best) { best = d; y = q.y; } } }
                    return y;
                }
                if (!ys.TryGetValue(e.id, out var ny)) { ny = new float[e.pts.Length]; for (int i = 0; i < ny.Length; i++) ny[i] = e.pts[i].y; ys[e.id] = ny; }
                var end = e.At(atA ? flat : e.len - flat); float delta = Target(end) - end.y, room = Mathf.Max(12f, e.len - flat - Flat(e, !atA)), ease = Mathf.Clamp(Mathf.Abs(delta) * (e.kind == RoadKind.Motorway ? 70f : mains ? 35f : 18f), 12f, room); if (Mathf.Abs(delta) > 0.3f) moved++;
                for (int i = 0; i < ny.Length; i++) { float s = atA ? e.cum[i] : e.len - e.cum[i]; if (s <= flat) hold.Add((e.id, i, Target(e.pts[i]))); else ny[i] += delta * (1f - Smooth(flat, flat + ease, s)); }
            }
            foreach (var h in hold) ys[h.id][h.i] = h.y;
            foreach (var kv in ys) { var e = W.edges[kv.Key]; for (int i = 0; i < e.pts.Length; i++) { e.pts[i].y = kv.Value[i]; if (i > 0) steep = Mathf.Max(steep, Mathf.Abs(e.pts[i].y - e.pts[i - 1].y) / Mathf.Max(1f, e.cum[i] - e.cum[i - 1])); } e.Measure(); }
            Log($"junctions levelled: {ends.Count} {(mains ? "main" : "side")} road ends, {moved} moved by more than 0.3 m, steepest {steep * 100f:F0} %");
        }

        void Trims()
        {
            foreach (var n in W.nodes)
            {
                var l = n.edges.FindAll(i => !W.edges[i].Sky); int m = l.Count; float r = 0f; int major = 0;
                foreach (int i in l)
                {
                    var e = W.edges[i]; bool atA = e.a == n.id; float trim = 0f; var d = atA ? e.Dir(Mathf.Min(12f, e.len * 0.5f)) : -e.Dir(Mathf.Max(e.len - 12f, e.len * 0.5f)); if (e.kind >= RoadKind.Avenue && e.kind <= RoadKind.Motorway) major++;
                    foreach (int j in l)
                    {
                        if (j == i) continue; var o = W.edges[j]; var q = o.a == n.id ? o.Dir(Mathf.Min(12f, o.len * 0.5f)) : -o.Dir(Mathf.Max(o.len - 12f, o.len * 0.5f)); float a = Vector2.Angle(d, q) * Mathf.Deg2Rad;
                        if (a > 2.7f) { if (m == 2) continue; a = 2.7f; } trim = Mathf.Max(trim, (o.w * 0.5f + e.w * 0.5f * Mathf.Cos(a)) / Mathf.Max(0.25f, Mathf.Sin(a)));
                    }
                    trim = m > 1 ? Mathf.Clamp(trim + (m > 2 ? 3f : 0f), 0f, Mathf.Min(70f, e.len * 0.42f)) : 0f; if (n.roundabout) trim = Mathf.Max(trim, 46f); if (atA) e.trimA = trim; else e.trimB = trim; r = Mathf.Max(r, e.w * 0.5f);
                }
                n.r = r; var reg = W.RegionAt(n.p.x, n.p.z); n.signal = !n.roundabout && m >= 3 && major >= 2 && CityLayout.Urban(reg);
            }
        }

        // ---------------------------------------------------------------- garages, dealers, tuning shops
        void Places()
        {
            var taken = new List<Vector2>();
            bool Far(Vector2 p, float d) { foreach (var t in taken) if ((t - p).sqrMagnitude < d * d) return false; return true; }
            void Shop(string type, string id, string name, Region reg, Vector2 near, CareerData.Dealer dealer = null)
            {
                CityLayout.Location best = null; float bd = float.MaxValue;
                foreach (var e in W.edges)
                {
                    if (e.Sky || e.len < 70f || e.kind != RoadKind.Street && e.kind != RoadKind.Avenue && e.kind != RoadKind.Lane) continue;
                    for (float s = e.trimA + 22f; s < e.len - e.trimB - 22f; s += 12f)
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            var p = e.At(s); float d = (new Vector2(p.x, p.z) - near).magnitude; if (d > bd || !Far(new Vector2(p.x, p.z), 160f)) continue;
                            var t = e.Dir(s) * sd; var rt = new Vector2(t.y, -t.x); var o = new Vector2(p.x, p.z) + rt * (e.w * 0.5f + 5.4f); // rt: away from the road
                            var lot = new[] { o + t * 15f, o - t * 15f, o - t * 15f + rt * 25f, o + t * 15f + rt * 25f }; // edge 0 on the road; counter-clockwise below
                            var probe = W.BlockAt((lot[0].x + lot[2].x) * 0.5f, (lot[0].y + lot[2].y) * 0.5f); if (probe == null || probe.use == BlockUse.Water || probe.use == BlockUse.Park || probe.region != reg) continue; bool ok = true; foreach (var q in lot) if (!CityLayout.Inside(probe.poly, q.x, q.y)) { ok = false; break; } if (!ok) continue;
                            if (Area(lot) < 0f) { (lot[0], lot[1]) = (lot[1], lot[0]); (lot[2], lot[3]) = (lot[3], lot[2]); }
                            var at = e.At(s, sd * (e.w * 0.5f - 3f)); bd = d; best = new CityLayout.Location { type = type, id = id, name = name, x = at.x, y = at.y, z = at.z, yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg, edge = e.id, s = s, side = sd, lot = lot, region = reg, dealer = dealer };
                        }
                }
                if (best == null) { Log("no place for " + id); return; }
                best.color = type == "garage" ? CityLayout.GarageColor : type == "dealer" ? CityLayout.DealerColor : CityLayout.TuningColor; taken.Add(new Vector2(best.x, best.z)); W.locations.Add(best);
            }
            var D = CareerData.Dealers;
            Shop("garage", "garage-home", "Downtown Garage", Region.Downtown, Centre + new Vector2(-330f, -420f));
            Shop("tuning", "tune-1", "Torque Lab", Region.Downtown, Centre + new Vector2(-60f, -640f));
            Shop("dealer", "dealer-budget", D[0].name, Region.OldTown, K(3.75f, 2.3f), D[0]);
            Shop("garage", "garage-2", "Eastside Garage", Region.Industrial, K(8.3f, 3.95f));
            Shop("tuning", "tune-2", "Redline Works", Region.Industrial, K(8.9f, 3.75f));
            Shop("dealer", "dealer-velocity", D[1].name, Region.Beachfront, K(4.9f, 1.3f), D[1]);
            Shop("garage", "garage-3", "Harbor Garage", Region.Harbour, K(6.8f, 2.6f));
            Shop("tuning", "tune-3", "Apex Tuning", Region.Downtown, Centre + new Vector2(620f, 620f));
            Shop("dealer", "dealer-apex", D[2].name, Region.Downtown, Centre + new Vector2(420f, -560f), D[2]);
            Races(taken);
        }

        // ---------------------------------------------------------------- race circuits
        struct Want { public string id; public Vector2 at; public float lo, hi; public int mode; } // 0 streets, 1 over the skyway, 2 the circuit
        static Want R(string id, float x, float z, float lo, float hi, int mode = 0) => new Want { id = id, at = K(x, z), lo = lo, hi = hi, mode = mode };
        static readonly Want[] Wants =
        {
            R("e1", 4.75f, 2.6f, 1300, 2100), R("e2", 6.8f, 2.5f, 1500, 2600), R("e3", 3.6f, 2.2f, 1200, 2100), R("d1", 5.2f, 2.98f, 3000, 6500, 1), R("d2", 6.2f, 2.35f, 2300, 3600), R("d3", 8.9f, 5.5f, 1000, 9000, 2),
            R("c1", 5.0f, 1.55f, 2600, 4200), R("c2", 3.9f, 2.5f, 2300, 3800), R("c3", 5.2f, 2.98f, 3000, 7500, 1), R("b1", 8.9f, 5.5f, 1000, 9000, 2), R("b2", 8.4f, 3.9f, 2600, 4600), R("b3", 6.8f, 2.6f, 2400, 5600),
            R("a1", 4.4f, 2.7f, 3600, 5800), R("a2", 5.2f, 2.98f, 3600, 8500, 1), R("a3", 5.2f, 2.98f, 4200, 9500, 1),
            R("m1", 3.2f, 3.8f, 2000, 4200), R("m2", 1.4f, 3.0f, 3600, 8500), R("m3", 1.6f, 5.2f, 3000, 9000), R("m4", 5.6f, 5.6f, 4500, 11000), R("m5", 5.6f, 4.5f, 2000, 5200),
        };

        void Races(List<Vector2> taken)
        {
            int west = -1, east = -1; CityLayout.Edge sky = W.edges.Find(e => e.Sky); west = sky.a; east = sky.b;
            foreach (var w in Wants)
            {
                var ev = Array.Find(CareerData.Events, x => x.id == w.id); if (ev == null) { Log("no event " + w.id); continue; }
                CityLayout.RacePlan best = null; float score = float.MaxValue; int bestStart = -1;
                for (int tries = 0; tries < (w.mode == 2 ? 1 : 420) && (score > 0.12f || tries < 40); tries++)
                {
                    List<int> loop = null; List<bool> fwd = null;
                    if (w.mode == 2) { int a = -1, n0 = -1; foreach (var e in W.edges) if (e.kind == RoadKind.Track) { a = e.id; break; } n0 = W.edges[a].b; var rest = W.FindPath(n0, W.edges[a].a, e => e.kind == RoadKind.Track && e.id != a ? e.len : float.PositiveInfinity); if (rest != null) { loop = new List<int> { a }; loop.AddRange(rest); fwd = Forward(loop, W.edges[a].a); } }
                    else
                    {
                        // a start street near the wanted place, then back to it through two or three far corners
                        float mean = (w.lo + w.hi) * 0.5f, R0 = mean / 7.2f * rng.Range(0.75f, 1.3f), a0 = rng.Next() * 6.283f; var c = w.at + new Vector2(rng.Range(-1f, 1f), rng.Range(-1f, 1f)) * 260f; int np = 3 + rng.Int(3); var stops = new List<int>();
                        if (w.mode == 1) { stops.Add(west); stops.Add(east); float up = rng.Next() < 0.5f ? 1f : -1f; int k2 = 2 + rng.Int(3); for (int i = 0; i < k2; i++) { float an = Mathf.Lerp(0.35f, 2.8f, (i + 0.5f) / k2) * up; stops.Add(W.NearestNode(Centre.x + Mathf.Cos(an) * R3 * rng.Range(0.45f, 1.05f), Centre.y + Mathf.Sin(an) * R3 * rng.Range(0.45f, 1.05f))); } }
                        else for (int i = 0; i < np; i++) { float an = a0 + i * 6.283f / np + rng.Range(-0.3f, 0.3f); stops.Add(W.NearestNode(c.x + Mathf.Cos(an) * R0, c.y + Mathf.Sin(an) * R0)); }
                        loop = Loop(stops, w.mode == 1 ? sky.id : -1); if (loop != null) fwd = Forward(loop, stops[0]);
                    }
                    if (loop == null || fwd == null || loop.Count < 3) continue;
                    float len = 0f, sharp = 0f; foreach (int e in loop) len += W.edges[e].len;
                    for (int i = 0; i < loop.Count; i++) { var e = W.edges[loop[i]]; var f = W.edges[loop[(i + 1) % loop.Count]]; bool fe = fwd[i], ff = fwd[(i + 1) % loop.Count]; var d1 = e.Dir(fe ? e.len : 0f) * (fe ? 1 : -1); var d2 = f.Dir(ff ? 0f : f.len) * (ff ? 1 : -1); sharp = Mathf.Max(sharp, Vector2.Angle(d1, d2)); }
                    if (sharp > 118f && w.mode != 2) continue;
                    // the grid: a straight street of the loop, close to the wanted place
                    int st = -1; float sb = float.MaxValue;
                    for (int i = 0; i < loop.Count; i++) { var e = W.edges[loop[i]]; if (e.Sky || e.kind == RoadKind.Boulevard || e.len < 125f || e.bridge && e.len < 400f) continue; var p = e.At(e.len * 0.5f); if (!FarFrom(taken, p, 150f)) continue; float bend = Vector2.Angle(e.Dir(fwd[i] ? e.len - 20f : 20f), e.Dir(fwd[i] ? Mathf.Max(0, e.len - 110f) : Mathf.Min(e.len, 110f))); float q = (new Vector2(p.x, p.z) - w.at).magnitude + bend * 25f; if (q < sb) { sb = q; st = i; } }
                    if (st < 0) continue;
                    float off = len < w.lo ? (w.lo - len) / w.lo : len > w.hi ? (len - w.hi) / w.hi : 0f, sc = off * 4f + sb / 9000f + (w.mode == 1 ? 0.02f * Mathf.Abs(loop.Count - 14) : 0f); if (sc >= score) continue;
                    score = sc; bestStart = st; best = new CityLayout.RacePlan { edges = loop.ToArray(), fwd = fwd.ToArray(), sky = w.mode == 1 };
                }
                if (best == null) { Log("no circuit for " + w.id); continue; }
                best.start = bestStart; var s0 = W.edges[best.edges[bestStart]]; bool sf = best.fwd[bestStart]; best.startS = s0.len - Mathf.Min((sf ? s0.trimB : s0.trimA) + 14f, s0.len * 0.4f);
                float ds = Mathf.Max(8f, best.startS - 30f), es = sf ? ds : s0.len - ds; int side = sf ? 1 : -1; var at = s0.At(es, side * (s0.w * 0.5f - 3f)); var t = s0.Dir(es) * side; taken.Add(new Vector2(at.x, at.z));
                W.locations.Add(new CityLayout.Location { type = "event", id = ev.id, name = ev.name, ev = ev, plan = best, x = at.x, y = at.y, z = at.z, yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg, edge = s0.id, s = es, side = side, region = W.RegionAt(at.x, at.z), color = ev.Difficulty.color });
                float total = 0f; foreach (int e in best.edges) total += W.edges[e].len; Log($"race {ev.id} {ev.name}: {total:F0} m, {best.edges.Length} streets, {W.RegionAt(at.x, at.z)}");
            }
        }

        static bool FarFrom(List<Vector2> l, Vector3 p, float d) { foreach (var q in l) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.z) * (q.y - p.z) < d * d) return false; return true; }

        List<int> Loop(List<int> stops, int must)
        {
            var used = new HashSet<int>(); var o = new List<int>(); int at = stops[0];
            for (int i = 0; i < stops.Count; i++)
            {
                int to = stops[(i + 1) % stops.Count]; if (to == at) continue; if (i + 1 < stops.Count && used.Contains(to)) continue; bool last = i == stops.Count - 1;
                List<int> leg = i == 0 && must >= 0 ? new List<int> { must } : W.FindPath(at, to, e =>
                {
                    if (e.Sky || e.kind == RoadKind.Dirt || e.kind == RoadKind.Runway || e.kind == RoadKind.Track || W.nodes[e.a].roundabout || W.nodes[e.b].roundabout) return float.PositiveInfinity;
                    foreach (int n in new[] { e.a, e.b }) if (used.Contains(n) && n != at && !(last && n == to)) return float.PositiveInfinity; if (o.Contains(e.id)) return float.PositiveInfinity;
                    return e.len * (0.8f + 0.4f * Hash(e.id, stops[0], 5));
                }, 4000);
                if (leg == null) return null; used.Add(at); foreach (int e in leg) { o.Add(e); at = W.edges[e].Other(at); used.Add(at); }
            }
            return at == stops[0] && o.Count > 2 ? o : null;
        }

        List<bool> Forward(List<int> loop, int from)
        {
            var o = new List<bool>(); int at = from; foreach (int i in loop) { var e = W.edges[i]; if (e.a != at && e.b != at) return null; bool f = e.a == at; o.Add(f); at = e.Other(at); } return at == from ? o : null;
        }
    }
}
