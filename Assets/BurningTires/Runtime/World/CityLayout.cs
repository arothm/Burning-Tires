using System;
using System.Collections.Generic;
using System.IO;
using BurningTires.Game;
using UnityEngine;

namespace BurningTires.World
{
    // Deterministic PRNG (mulberry32), as in the three.js game.
    public class Rng
    {
        uint a;
        public Rng(uint seed) { a = seed; }
        public float Next()
        {
            unchecked
            {
                a += 0x6d2b79f5;
                uint t = a;
                t = (t ^ (t >> 15)) * (1 | t);
                t = (t + ((t ^ (t >> 7)) * (61 | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296f;
            }
        }
        public float Range(float lo, float hi) => lo + (hi - lo) * Next();
        public int Int(int n) => Mathf.Min(n - 1, (int)(Next() * n));
    }

    public enum Region : byte { Sea, Downtown, OldTown, Beachfront, Harbour, Industrial, Suburbs, Uptown, Canyon, Highlands, Farmland, Airfield }
    public enum RoadKind : byte { Street, Avenue, Boulevard, Motorway, Country, Lane, Dirt, Track, Runway, Viaduct }
    public enum BlockUse : byte { Built, Park, Plaza, Yard, Water }

    // The world: a network of roads (nodes joined by curved edges with heights), the city blocks
    // between them, the places to visit and the race circuits. The editor plans it once
    // (WorldPlan) and stores it in Resources/World/map.bytes; the game only reads it. Everything
    // is in world metres: +x east, +z north, y up.
    public class CityLayout
    {
        // the land the player can reach
        public const float HalfX = 5200f, HalfZ = 3400f;
        // bumped when the world changes shape: older saved positions are dropped
        public const int WorldVersion = 3;
        public const float Curb = 0.16f, Sidewalk = 4.5f, WaterY = -2.4f, Tile = 512f;

        public class Node { public int id; public Vector3 p; public float r; public bool roundabout, signal; public List<int> edges = new List<int>(); }

        public class Edge
        {
            public int id, a, b, lanes; public Vector3[] pts; public float w, len; public RoadKind kind; public Region region;
            public bool bridge;         // some of it stands over water or another road
            public float trimA, trimB;  // where the junctions at its ends stop
            public float[] cum;
            public bool Sky => kind == RoadKind.Viaduct;
            // the middle of the lane for traffic, to the right of the centre line
            public float LaneOff => kind == RoadKind.Boulevard ? w * 0.5f - 6.2f : kind == RoadKind.Lane || kind == RoadKind.Dirt ? w * 0.22f : w * 0.25f - 0.1f;
            public void Measure()
            {
                cum = new float[pts.Length];
                for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + new Vector2(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z).magnitude;
                len = cum[pts.Length - 1];
            }
            public int Seg(float s)
            {
                int lo = 0, hi = pts.Length - 2;
                while (lo < hi) { int m = (lo + hi + 1) >> 1; if (cum[m] <= s) lo = m; else hi = m - 1; }
                return lo;
            }
            public Vector3 At(float s) { s = Mathf.Clamp(s, 0f, len); int i = Seg(s); return Vector3.Lerp(pts[i], pts[i + 1], (s - cum[i]) / Mathf.Max(1e-4f, cum[i + 1] - cum[i])); }
            // direction of travel a -> b, smoothed over the bends
            public Vector2 Dir(float s)
            {
                var p = At(Mathf.Max(0f, s - 1.5f)); var q = At(Mathf.Min(len, s + 1.5f));
                var d = new Vector2(q.x - p.x, q.z - p.z); return d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.up;
            }
            // off: metres to the right of the centre line when looking from a to b
            public Vector3 At(float s, float off) { var p = At(s); var d = Dir(s); return new Vector3(p.x + d.y * off, p.y, p.z - d.x * off); }
            public int Other(int node) => node == a ? b : a;
        }

        public class Block
        {
            public int id; public Vector2[] poly; // kerb line, counter-clockwise
            public float cx, cz, area, x0, x1, z0, z1, y; public Region region; public BlockUse use; public float core; // 1 in the city centre .. 0 at its edge
            public bool Solid => use == BlockUse.Built;
        }

        public class RacePlan
        {
            public int[] edges; public bool[] fwd; // a closed loop, in driving order
            public int start; public float startS; // the edge with the grid, and the line's distance along it in driving direction
            public bool sky;
        }

        public class Location
        {
            public string type, id, name; // type: garage, dealer, tuning, event
            public float x, y, z, yaw;    // the marker, on the road (degrees)
            public int edge; public float s; public int side; // +1 right of a -> b
            public Vector2[] lot;         // the shop's ground, counter-clockwise; edge 0 faces the road
            public Region region;
            public CareerData.RaceEvent ev; public CareerData.Dealer dealer;
            public RacePlan plan;
            public Color color;
        }

        public List<Node> nodes = new List<Node>();
        public List<Edge> edges = new List<Edge>();
        public List<Block> blocks = new List<Block>();
        public List<Location> locations = new List<Location>();
        public Vector2[] river = new Vector2[0]; public float riverHalf = 27f;
        public Vector3 lake; public float lakeR; // centre (y: water level) and radius
        // regions and land on a 40 m raster, for the map and for ambience
        public const float Raster = 40f; public int rw, rh; public byte[] raster = new byte[0];

        public static readonly Color GarageColor = new Color32(0x26, 0xc6, 0xff, 255), DealerColor = new Color32(0xb4, 0x5c, 0xff, 255), TuningColor = new Color32(0xff, 0x8a, 0x1f, 255);
        public static string Name(Region r) => r switch { Region.OldTown => "Old Town", Region.Industrial => "Industrial Belt", Region.Canyon => "Canyon Hills", Region.Highlands => "Pine Highlands", Region.Airfield => "Airfield & Speedway", _ => r.ToString() };
        public static bool Urban(Region r) => r >= Region.Downtown && r <= Region.Industrial;

        static CityLayout cached;
        public static CityLayout Get()
        {
            if (cached != null) return cached;
            var t = Resources.Load<TextAsset>("World/map");
            cached = new CityLayout(); cached.Load(t.bytes); return cached;
        }
        public static void Use(CityLayout w) => cached = w; // the generator hands over a fresh plan

        // ---------------------------------------------------------------- lookups
        const float Cell = 64f;
        Dictionary<long, List<int>> segs, cells;
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        static long KeyAt(float x, float z) => Key(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));

        public void Index()
        {
            segs = new Dictionary<long, List<int>>(); cells = new Dictionary<long, List<int>>();
            void Put(Dictionary<long, List<int>> d, float x0, float z0, float x1, float z1, int v)
            {
                for (int i = Mathf.FloorToInt(x0 / Cell); i <= Mathf.FloorToInt(x1 / Cell); i++)
                    for (int j = Mathf.FloorToInt(z0 / Cell); j <= Mathf.FloorToInt(z1 / Cell); j++) { long k = Key(i, j); if (!d.TryGetValue(k, out var l)) d[k] = l = new List<int>(); l.Add(v); }
            }
            foreach (var n in nodes) n.edges.Clear();
            foreach (var e in edges)
            {
                e.Measure(); nodes[e.a].edges.Add(e.id); nodes[e.b].edges.Add(e.id);
                float m = e.w * 0.5f;
                for (int i = 0; i < e.pts.Length - 1; i++)
                {
                    var p = e.pts[i]; var q = e.pts[i + 1];
                    Put(segs, Mathf.Min(p.x, q.x) - m, Mathf.Min(p.z, q.z) - m, Mathf.Max(p.x, q.x) + m, Mathf.Max(p.z, q.z) + m, e.id << 12 | i);
                }
            }
            foreach (var b in blocks)
            {
                b.x0 = b.z0 = float.MaxValue; b.x1 = b.z1 = float.MinValue;
                foreach (var p in b.poly) { b.x0 = Mathf.Min(b.x0, p.x); b.x1 = Mathf.Max(b.x1, p.x); b.z0 = Mathf.Min(b.z0, p.y); b.z1 = Mathf.Max(b.z1, p.y); }
                Put(cells, b.x0, b.z0, b.x1, b.z1, b.id);
            }
        }

        public struct Hit { public Edge edge; public float s, off, dist; public Vector3 p; } // off: signed, right of a -> b

        // the road nearest a point. y: prefer the level nearest this height (viaduct or street)
        public bool Nearest(float x, float z, out Hit hit, float maxDist = 400f, float y = float.NaN, Func<Edge, bool> ok = null)
        {
            hit = default; float best = float.MaxValue; int rings = Mathf.CeilToInt(maxDist / Cell) + 1;
            int cx = Mathf.FloorToInt(x / Cell), cz = Mathf.FloorToInt(z / Cell);
            for (int r = 0; r <= rings; r++)
            {
                if (best < float.MaxValue && (r - 1) * Cell > Mathf.Sqrt(best)) break;
                for (int i = -r; i <= r; i++)
                    for (int j = -r; j <= r; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r || !segs.TryGetValue(Key(cx + i, cz + j), out var l)) continue;
                        foreach (int v in l)
                        {
                            var e = edges[v >> 12]; int k = v & 4095;
                            if (ok != null && !ok(e)) continue;
                            Vector3 a = e.pts[k], b = e.pts[k + 1]; float dx = b.x - a.x, dz = b.z - a.z;
                            float t = Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / Mathf.Max(1e-6f, dx * dx + dz * dz));
                            float px = a.x + dx * t, pz = a.z + dz * t, d = (px - x) * (px - x) + (pz - z) * (pz - z), py = Mathf.Lerp(a.y, b.y, t);
                            if (!float.IsNaN(y)) { float dy = py - y; d += dy * dy * 16f; }
                            if (d >= best) continue;
                            best = d;
                            float len = Mathf.Sqrt(dx * dx + dz * dz), off = len > 1e-5f ? ((x - a.x) * dz - (z - a.z) * dx) / len : 0f;
                            hit = new Hit { edge = e, s = e.cum[k] + (e.cum[k + 1] - e.cum[k]) * t, off = off, p = new Vector3(px, py, pz), dist = Mathf.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z)) };
                        }
                    }
            }
            return hit.edge != null && hit.dist <= maxDist;
        }

        // on the lanes of any road at about this height, at least `inside` metres from its edge (less than 0: beside it); medians do not count,
        // and neither does a pavement that rounds the corner at a road's end
        public bool OnLanes(Vector3 p, float inside, out Hit hit)
        {
            hit = default; float deepest = inside; bool pavement = BlockAt(p.x, p.z) != null; var near = new Dictionary<int, Hit>(); // the nearest place on each road
            int cx = Mathf.FloorToInt(p.x / Cell), cz = Mathf.FloorToInt(p.z / Cell), r = inside < 0f ? 1 : 0;
            for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++)
            {
                if (!segs.TryGetValue(Key(cx + i, cz + j), out var l)) continue;
                foreach (int v in l)
                {
                    var e = edges[v >> 12]; int k = v & 4095; Vector3 a = e.pts[k], b = e.pts[k + 1]; float dx = b.x - a.x, dz = b.z - a.z;
                    float t = Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / Mathf.Max(1e-6f, dx * dx + dz * dz)); var q = Vector3.Lerp(a, b, t);
                    float d = Mathf.Sqrt((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z)); if (Mathf.Abs(q.y - p.y) > 2.5f || near.TryGetValue(e.id, out var had) && had.dist <= d) continue;
                    near[e.id] = new Hit { edge = e, s = e.cum[k] + (e.cum[k + 1] - e.cum[k]) * t, p = q, dist = d };
                }
            }
            foreach (var h in near.Values)
            {
                var e = h.edge; float depth = (e.Sky ? Mathf.Min(6.1f, e.w * 0.5f) : e.w * 0.5f) - h.dist, middle = e.kind == RoadKind.Boulevard ? 2.7f : e.kind == RoadKind.Motorway ? 0.8f : 0f; if (depth <= deepest) continue;
                if (h.dist < middle && h.s > e.trimA + 4f && h.s < e.len - e.trimB - 4f) continue;
                if (pavement && (h.s < e.trimA + 2f || h.s > e.len - e.trimB - 2f)) continue;
                deepest = depth; hit = h;
            }
            return hit.edge != null;
        }

        public static bool Inside(Vector2[] p, float x, float z)
        {
            bool o = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (p[i].y > z != p[j].y > z && x < (p[j].x - p[i].x) * (z - p[i].y) / (p[j].y - p[i].y) + p[i].x) o = !o;
            return o;
        }

        public Block BlockAt(float x, float z)
        {
            if (cells.TryGetValue(KeyAt(x, z), out var l)) foreach (int i in l) { var b = blocks[i]; if (x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1 && Inside(b.poly, x, z)) return b; }
            return null;
        }

        public Region RegionAt(float x, float z)
        {
            int i = Mathf.Clamp((int)((x + HalfX) / Raster), 0, rw - 1), j = Mathf.Clamp((int)((z + HalfZ) / Raster), 0, rh - 1);
            return raster.Length == 0 ? Region.Sea : (Region)raster[j * rw + i];
        }

        // the ground a wheel or a foot stands on: the road surface, a pavement or the land
        public float GroundAt(float x, float z, float y = 0f)
        {
            if (Nearest(x, z, out var h, 40f, y) && h.dist < h.edge.w * 0.5f + 0.3f) return h.p.y;
            var b = BlockAt(x, z); if (b != null && b.use != BlockUse.Water) return b.y + Curb;
            var t = Terrain.activeTerrain; return t ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f;
        }

        // solid buildings block the view; everything standing near the camera has a collider
        public static bool LineOfSight(Vector3 a, Vector3 b)
        {
            a.y += 1.2f; b.y += 1.2f; var d = b - a; float len = d.magnitude;
            return len < 1f || !Physics.Raycast(a, d / len, out var hit, len - 1f, ~0, QueryTriggerInteraction.Ignore) || hit.rigidbody;
        }

        public int NearestNode(float x, float z)
        {
            if (Nearest(x, z, out var h, 2000f, float.NaN, e => !e.Sky)) return h.s < h.edge.len * 0.5f ? h.edge.a : h.edge.b;
            int best = 0; float bd = float.MaxValue;
            foreach (var n in nodes) { float d = (n.p.x - x) * (n.p.x - x) + (n.p.z - z) * (n.p.z - z); if (d < bd) { bd = d; best = n.id; } }
            return best;
        }

        static float Speed(Edge e) => e.kind switch { RoadKind.Motorway => 1.7f, RoadKind.Boulevard => 1.3f, RoadKind.Avenue => 1.2f, RoadKind.Viaduct => 1.4f, RoadKind.Lane => 0.75f, RoadKind.Dirt => 0.55f, _ => 1f };

        // shortest way between two nodes, as edge ids (A*); cost can veto (infinity) or weigh an edge
        public List<int> FindPath(int from, int to, Func<Edge, float> cost = null, int limit = 60000)
        {
            var open = new Heap(); var g = new Dictionary<int, float> { [from] = 0f }; var came = new Dictionary<int, (int node, int edge)>(); var done = new HashSet<int>();
            var T = nodes[to].p; float H(int n) { var p = nodes[n].p; return new Vector2(p.x - T.x, p.z - T.z).magnitude / 1.7f; }
            open.Push(from, H(from));
            while (open.Count > 0 && limit-- > 0)
            {
                int n = open.Pop(); if (!done.Add(n)) continue;
                if (n == to)
                {
                    var o = new List<int>();
                    while (n != from) { var c = came[n]; o.Add(c.edge); n = c.node; }
                    o.Reverse(); return o;
                }
                foreach (int ei in nodes[n].edges)
                {
                    var e = edges[ei]; int m = e.Other(n); if (m == n || done.Contains(m)) continue;
                    float c = cost != null ? cost(e) : e.len / Speed(e); if (float.IsInfinity(c)) continue;
                    float ng = g[n] + c; if (g.TryGetValue(m, out float old) && old <= ng) continue;
                    g[m] = ng; came[m] = (n, ei); open.Push(m, ng + H(m));
                }
            }
            return null;
        }

        class Heap
        {
            readonly List<(float k, int v)> h = new List<(float, int)>();
            public int Count => h.Count;
            public void Push(int v, float k) { h.Add((k, v)); int i = h.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (h[p].k <= h[i].k) break; (h[p], h[i]) = (h[i], h[p]); i = p; } }
            public int Pop()
            {
                int o = h[0].v; int n = h.Count - 1; h[0] = h[n]; h.RemoveAt(n);
                for (int i = 0; ;) { int l = i * 2 + 1; if (l >= n) break; if (l + 1 < n && h[l + 1].k < h[l].k) l++; if (h[i].k <= h[l].k) break; (h[i], h[l]) = (h[l], h[i]); i = l; }
                return o;
            }
        }

        // ---------------------------------------------------------------- places
        public Location GetLocation(string id) => locations.Find(l => l.id == id);
        public Location NearestOf(string type, float x, float z)
        {
            Location best = null; float bd = float.MaxValue;
            foreach (var l in locations) { if (l.type != type) continue; float d = (l.x - x) * (l.x - x) + (l.z - z) * (l.z - z); if (d < bd) { bd = d; best = l; } }
            return best;
        }

        // beside a location, pointing along the road with the traffic
        public Vector3 SpawnAt(Location loc, out float yawDeg)
        {
            var e = edges[loc.edge]; int dir = loc.side; float s = Mathf.Clamp(loc.s - dir * 12f, 4f, e.len - 4f);
            return Lane(e, s, dir, e.w * 0.5f - 3.2f, out yawDeg);
        }

        // a point in the lane of an edge when driving in direction dir (+1: a -> b)
        public static Vector3 Lane(Edge e, float s, int dir, float off, out float yawDeg)
        {
            var d = e.Dir(s) * dir; yawDeg = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            return e.At(s, off * dir);
        }

        // the road that runs through a junction: the widest pair that goes nearly straight on (m1 = -1: just the widest)
        public void MainRoads(Node n, out int m0, out int m1)
        {
            m0 = m1 = -1; float best = 0f; Vector2 Out(Edge e) => e.a == n.id ? e.Dir(Mathf.Min(12f, e.len * 0.5f)) : -e.Dir(Mathf.Max(e.len - 12f, e.len * 0.5f));
            foreach (int i in n.edges) foreach (int j in n.edges)
            {
                if (j <= i || edges[i].Sky || edges[j].Sky) continue; float ang = Vector2.Angle(Out(edges[i]), Out(edges[j])); if (ang < 130f) continue;
                float score = Mathf.Min(edges[i].w, edges[j].w) * 10f + edges[i].w + edges[j].w + ang * 0.1f; if (score > best) { best = score; m0 = i; m1 = j; }
            }
            if (m0 < 0) foreach (int i in n.edges) if (!edges[i].Sky && edges[i].w > best) { best = edges[i].w; m0 = i; }
        }

        // where to put a car back on the road: the nearest lane, facing about the same way
        public Vector3 Recover(Vector3 p, Vector3 fwd, out float yawDeg)
        {
            if (!Nearest(p.x, p.z, out var h, 3000f, p.y, e => e.kind != RoadKind.Runway)) { yawDeg = 0f; return p; }
            var d = h.edge.Dir(h.s); int dir = d.x * fwd.x + d.y * fwd.z >= 0f ? 1 : -1;
            return Lane(h.edge, Mathf.Clamp(h.s, 3f, h.edge.len - 3f), dir, h.edge.LaneOff, out yawDeg);
        }

        // ---------------------------------------------------------------- storage
        const int Format = 1;
        public byte[] Save()
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            void V2(Vector2 v) { w.Write(v.x); w.Write(v.y); }
            void V3(Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
            void P2(Vector2[] a) { w.Write(a == null ? 0 : a.Length); if (a != null) foreach (var v in a) V2(v); }
            w.Write(Format);
            w.Write(nodes.Count); foreach (var n in nodes) { V3(n.p); w.Write(n.r); w.Write(n.roundabout); w.Write(n.signal); }
            w.Write(edges.Count);
            foreach (var e in edges) { w.Write(e.a); w.Write(e.b); w.Write(e.lanes); w.Write(e.w); w.Write((byte)e.kind); w.Write((byte)e.region); w.Write(e.bridge); w.Write(e.trimA); w.Write(e.trimB); w.Write(e.pts.Length); foreach (var p in e.pts) V3(p); }
            w.Write(blocks.Count); foreach (var b in blocks) { P2(b.poly); w.Write(b.cx); w.Write(b.cz); w.Write(b.area); w.Write(b.y); w.Write((byte)b.region); w.Write((byte)b.use); w.Write(b.core); }
            w.Write(locations.Count);
            foreach (var l in locations)
            {
                w.Write(l.type); w.Write(l.id); w.Write(l.name); w.Write(l.x); w.Write(l.y); w.Write(l.z); w.Write(l.yaw); w.Write(l.edge); w.Write(l.s); w.Write(l.side); P2(l.lot); w.Write((byte)l.region);
                w.Write(l.color.r); w.Write(l.color.g); w.Write(l.color.b); w.Write(l.plan != null);
                if (l.plan != null) { w.Write(l.plan.edges.Length); for (int i = 0; i < l.plan.edges.Length; i++) { w.Write(l.plan.edges[i]); w.Write(l.plan.fwd[i]); } w.Write(l.plan.start); w.Write(l.plan.startS); w.Write(l.plan.sky); }
            }
            P2(river); w.Write(riverHalf); V3(lake); w.Write(lakeR); w.Write(rw); w.Write(rh); w.Write(raster.Length); w.Write(raster);
            return ms.ToArray();
        }

        public void Load(byte[] data)
        {
            var r = new BinaryReader(new MemoryStream(data));
            Vector2 V2() => new Vector2(r.ReadSingle(), r.ReadSingle());
            Vector3 V3() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Vector2[] P2() { var a = new Vector2[r.ReadInt32()]; for (int i = 0; i < a.Length; i++) a[i] = V2(); return a; }
            if (r.ReadInt32() != Format) throw new InvalidDataException("map.bytes: generate the world again");
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) nodes.Add(new Node { id = i, p = V3(), r = r.ReadSingle(), roundabout = r.ReadBoolean(), signal = r.ReadBoolean() });
            n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                var e = new Edge { id = i, a = r.ReadInt32(), b = r.ReadInt32(), lanes = r.ReadInt32(), w = r.ReadSingle(), kind = (RoadKind)r.ReadByte(), region = (Region)r.ReadByte(), bridge = r.ReadBoolean(), trimA = r.ReadSingle(), trimB = r.ReadSingle() };
                e.pts = new Vector3[r.ReadInt32()]; for (int k = 0; k < e.pts.Length; k++) e.pts[k] = V3(); edges.Add(e);
            }
            n = r.ReadInt32(); for (int i = 0; i < n; i++) blocks.Add(new Block { id = i, poly = P2(), cx = r.ReadSingle(), cz = r.ReadSingle(), area = r.ReadSingle(), y = r.ReadSingle(), region = (Region)r.ReadByte(), use = (BlockUse)r.ReadByte(), core = r.ReadSingle() });
            n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                var l = new Location { type = r.ReadString(), id = r.ReadString(), name = r.ReadString(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), edge = r.ReadInt32(), s = r.ReadSingle(), side = r.ReadInt32(), lot = P2(), region = (Region)r.ReadByte() };
                l.color = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                if (r.ReadBoolean())
                {
                    var p = l.plan = new RacePlan(); int m = r.ReadInt32(); p.edges = new int[m]; p.fwd = new bool[m];
                    for (int k = 0; k < m; k++) { p.edges[k] = r.ReadInt32(); p.fwd[k] = r.ReadBoolean(); }
                    p.start = r.ReadInt32(); p.startS = r.ReadSingle(); p.sky = r.ReadBoolean();
                }
                if (l.type == "event") l.ev = Array.Find(CareerData.Events, x => x.id == l.id);
                if (l.type == "dealer") l.dealer = Array.Find(CareerData.Dealers, x => x.name == l.name);
                locations.Add(l);
            }
            river = P2(); riverHalf = r.ReadSingle(); lake = V3(); lakeR = r.ReadSingle(); rw = r.ReadInt32(); rh = r.ReadInt32(); raster = r.ReadBytes(r.ReadInt32());
            Index();
        }
    }
}
