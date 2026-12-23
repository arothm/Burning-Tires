using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.World
{
    // A closed racing line sampled every ~2 m (port of archive/threejs/src/world/Track.js):
    // positions, tangents, right vectors, yaw and smoothed curvature, with projection of a world
    // point to (s, lateral) for race progress and AI.
    public class RaceTrack
    {
        public readonly int N;
        public readonly float length, spacing;
        public float halfWidth = 4.5f;
        public float cornerFactor = 1.05f;
        readonly Vector3[] p;
        readonly Vector2[] t, r;
        readonly float[] yaw, curv;
        readonly Dictionary<long, List<int>> hash = new Dictionary<long, List<int>>();
        const float Cell = 32f;

        // points: closed loop control points (x, y = height, z)
        public RaceTrack(IList<Vector3> points)
        {
            // centripetal Catmull-Rom, densely sampled, then resampled by arc length
            var dense = new List<Vector3>();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = points[(i - 1 + n) % n], p1 = points[i], p2 = points[(i + 1) % n], p3 = points[(i + 2) % n];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.5f));
                for (int s = 0; s < steps; s++) dense.Add(CatmullRom(p0, p1, p2, p3, (float)s / steps));
            }
            var cum = new float[dense.Count + 1];
            for (int i = 0; i < dense.Count; i++) cum[i + 1] = cum[i] + Vector3.Distance(dense[i], dense[(i + 1) % dense.Count]);
            length = cum[dense.Count];
            N = Mathf.Max(8, Mathf.RoundToInt(length / 2f));
            spacing = length / N;
            p = new Vector3[N + 1]; t = new Vector2[N + 1]; r = new Vector2[N + 1]; yaw = new float[N + 1]; curv = new float[N + 1];
            int seg = 0;
            for (int i = 0; i < N; i++)
            {
                float target = i * spacing;
                while (seg < dense.Count - 1 && cum[seg + 1] < target) seg++;
                float span = cum[seg + 1] - cum[seg];
                float u = span > 1e-5f ? (target - cum[seg]) / span : 0f;
                p[i] = Vector3.Lerp(dense[seg], dense[(seg + 1) % dense.Count], u);
            }
            p[N] = p[0];
            for (int i = 0; i <= N; i++)
            {
                int a = (i - 1 + N) % N, b = (i + 1) % N;
                var d = new Vector2(p[b].x - p[a].x, p[b].z - p[a].z).normalized;
                t[i] = d;
                r[i] = new Vector2(d.y, -d.x); // right of the direction of travel
                yaw[i] = Mathf.Atan2(d.x, d.y);
            }
            var raw = new float[N];
            for (int i = 0; i < N; i++) raw[i] = Mathf.DeltaAngle(yaw[(i - 1 + N) % N] * Mathf.Rad2Deg, yaw[(i + 1) % N] * Mathf.Rad2Deg) * Mathf.Deg2Rad / (2f * spacing);
            for (int i = 0; i < N; i++)
            {
                float s = 0f;
                for (int k = -4; k <= 4; k++) s += raw[(i + k + N) % N];
                curv[i] = s / 9f;
            }
            curv[N] = curv[0];
            for (int i = 0; i < N; i++)
            {
                long k = Key(Mathf.FloorToInt(p[i].x / Cell), Mathf.FloorToInt(p[i].z / Cell));
                if (!hash.TryGetValue(k, out var l)) hash[k] = l = new List<int>();
                l.Add(i);
            }
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            // centripetal parameterisation
            float t0 = 0f;
            float t1 = t0 + Mathf.Pow(Mathf.Max(1e-4f, Vector3.Distance(p0, p1)), 0.5f);
            float t2 = t1 + Mathf.Pow(Mathf.Max(1e-4f, Vector3.Distance(p1, p2)), 0.5f);
            float t3 = t2 + Mathf.Pow(Mathf.Max(1e-4f, Vector3.Distance(p2, p3)), 0.5f);
            float tt = Mathf.Lerp(t1, t2, u);
            Vector3 A1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1;
            Vector3 A2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2;
            Vector3 A3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            Vector3 B1 = (t2 - tt) / (t2 - t0) * A1 + (tt - t0) / (t2 - t0) * A2;
            Vector3 B2 = (t3 - tt) / (t3 - t1) * A2 + (tt - t1) / (t3 - t1) * A3;
            return (t2 - tt) / (t2 - t1) * B1 + (tt - t1) / (t2 - t1) * B2;
        }

        static long Key(int cx, int cz) => cx * 100003L + cz;

        public float WrapS(float s) => ((s % length) + length) % length;

        public int NearestIndex(float x, float z, int maxRings = 6)
        {
            int cx = Mathf.FloorToInt(x / Cell), cz = Mathf.FloorToInt(z / Cell);
            int best = -1; float bestD = float.MaxValue;
            for (int ring = 0; ring <= maxRings; ring++)
            {
                for (int ix = -ring; ix <= ring; ix++)
                    for (int iz = -ring; iz <= ring; iz++)
                    {
                        if (Mathf.Max(Mathf.Abs(ix), Mathf.Abs(iz)) != ring) continue;
                        if (!hash.TryGetValue(Key(cx + ix, cz + iz), out var list)) continue;
                        foreach (int i in list)
                        {
                            float d = (p[i].x - x) * (p[i].x - x) + (p[i].z - z) * (p[i].z - z);
                            if (d < bestD) { bestD = d; best = i; }
                        }
                    }
                if (best >= 0 && ring >= 1) break;
            }
            if (best < 0)
                for (int i = 0; i < N; i++)
                {
                    float d = (p[i].x - x) * (p[i].x - x) + (p[i].z - z) * (p[i].z - z);
                    if (d < bestD) { bestD = d; best = i; }
                }
            return best;
        }

        public struct Proj { public int index; public float s, lateral, height, curv; public Vector2 right, tangent; }

        // hint: the last known sample index (or -1)
        public Proj Project(float x, float z, int hint = -1)
        {
            int best;
            if (hint < 0) best = NearestIndex(x, z);
            else
            {
                best = hint; float bestD = float.MaxValue;
                for (int k = -30; k <= 30; k++)
                {
                    int i = ((hint + k) % N + N) % N;
                    float d = (p[i].x - x) * (p[i].x - x) + (p[i].z - z) * (p[i].z - z);
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (bestD > 60f * 60f) best = NearestIndex(x, z);
            }
            int seg = best; float segT = 0f, segD = float.MaxValue;
            foreach (int j in new[] { (best - 1 + N) % N, best })
            {
                float ax = p[j].x, az = p[j].z, abx = p[j + 1].x - ax, abz = p[j + 1].z - az;
                float tt = Mathf.Clamp01(((x - ax) * abx + (z - az) * abz) / Mathf.Max(1e-6f, abx * abx + abz * abz));
                float d = (ax + abx * tt - x) * (ax + abx * tt - x) + (az + abz * tt - z) * (az + abz * tt - z);
                if (d < segD) { segD = d; seg = j; segT = tt; }
            }
            var o = new Proj { index = seg };
            float cx = Mathf.Lerp(p[seg].x, p[seg + 1].x, segT), cz = Mathf.Lerp(p[seg].z, p[seg + 1].z, segT);
            o.right = Vector2.Lerp(r[seg], r[seg + 1], segT).normalized;
            o.tangent = new Vector2(-o.right.y, o.right.x);
            o.s = (seg + segT) * spacing;
            o.lateral = (x - cx) * o.right.x + (z - cz) * o.right.y;
            o.height = Mathf.Lerp(p[seg].y, p[seg + 1].y, segT);
            o.curv = curv[seg];
            return o;
        }

        // position at distance s with a lateral offset (positive = right)
        public Vector3 PointAt(float s, float lateral = 0f)
        {
            s = WrapS(s);
            float f = s / spacing; int i = Mathf.Min(N - 1, Mathf.FloorToInt(f)); float u = f - i;
            var rr = Vector2.Lerp(r[i], r[i + 1], u);
            var c = Vector3.Lerp(p[i], p[i + 1], u);
            return new Vector3(c.x + rr.x * lateral, c.y, c.z + rr.y * lateral);
        }

        public float YawAt(float s) => yaw[Mathf.Min(N - 1, Mathf.FloorToInt(WrapS(s) / spacing))];
        public float CurvatureAt(float s) => curv[Mathf.Min(N - 1, Mathf.FloorToInt(WrapS(s) / spacing))];
        public Vector3 Sample(int i) => p[i];

        public static float GridS(int k) => 10f + k * 9f;
        public static float GridLateral(int k) => k % 2 == 1 ? 3.4f : -3.4f;
    }

    // A race circuit on the road network: the plan's streets joined into one line, with the
    // corners rounded from lane to lane through the junctions.
    public class RaceRoute
    {
        public const float HalfWidth = 4.5f;

        public readonly CityLayout W; public readonly CityLayout.RacePlan plan; public readonly Game.CareerData.RaceEvent ev; public readonly bool sky;
        public List<Vector3> points = new List<Vector3>(); public float length, startWidth; public int laps, corners; public bool bridges;
        // the junctions in driving order: the roads in and out, and how sharply the route turns
        public class Node { public CityLayout.Node node; public Vector2 din, dout; public CityLayout.Edge from, to; public float turn; public bool corner; }
        public List<Node> nodes = new List<Node>(); RaceTrack track;

        public RaceRoute(CityLayout world, CityLayout.RacePlan plan, Game.CareerData.RaceEvent ev) { W = world; this.plan = plan; this.ev = ev; sky = plan.sky; Build(); }
        public RaceTrack Track => track ??= new RaceTrack(points) { halfWidth = HalfWidth };

        void Build()
        {
            int n = plan.edges.Length; var pts = new List<Vector3>(); int startAt = 0;
            for (int q = 0; q < n; q++)
            {
                int k = (plan.start + q) % n; var e = W.edges[plan.edges[k]]; bool f = plan.fwd[k]; int k2 = (k + 1) % n; var o = W.edges[plan.edges[k2]]; bool f2 = plan.fwd[k2]; if (e.bridge) bridges = true;
                float r0 = Cut(e, f ? e.trimA : e.trimB), r1 = Cut(e, f ? e.trimB : e.trimA); // rounding starts at least a little before the junction
                float a = r0, b = e.len - r1; int k0 = (k + n - 1) % n; float side = Side(e, W), easeIn = Ease(k0, k, false), easeOut = Ease(k, k2, true);
                // s metres along the road in the race's direction, `off` metres to the right of its middle
                Vector3 At(CityLayout.Edge x, bool fw, float s, float off) => x.At(fw ? s : x.len - s, fw ? off : -off);
                float Off(float s) => side > 0f ? side : Mathf.Max(easeIn * (1f - Mathf.SmoothStep(0f, 1f, (s - a) / 45f)), easeOut * Mathf.SmoothStep(0f, 1f, 1f - (b - s) / 45f));
                for (float s = a; s < b - 2f; s += 5f) { if (q == 0 && s <= plan.startS) startAt = pts.Count; pts.Add(At(e, f, s, Off(s))); } pts.Add(At(e, f, b, Off(b)));
                // through the junction
                var d0 = e.Dir(f ? b : e.len - b) * (f ? 1 : -1); float c = Cut(o, f2 ? o.trimA : o.trimB); var d1 = o.Dir(f2 ? c : o.len - c) * (f2 ? 1 : -1); Vector3 E = pts[pts.Count - 1], X = At(o, f2, c, Side(o, W) > 0f ? Side(o, W) : Ease(k, k2, false)); float L = Vector3.Distance(E, X) * 0.42f; Vector3 c0 = E + new Vector3(d0.x, 0, d0.y) * L, c1 = X - new Vector3(d1.x, 0, d1.y) * L; int m = Mathf.Max(3, Mathf.RoundToInt(Vector3.Distance(E, X) / 4f)); for (int i = 1; i < m; i++) { float t = i / (float)m, u = 1f - t; pts.Add(u * u * u * E + 3f * u * u * t * c0 + 3f * u * t * t * c1 + t * t * t * X); }
                float turn = Vector2.SignedAngle(d1, d0); nodes.Add(new Node { node = W.nodes[f ? e.b : e.a], din = d0, dout = d1, from = e, to = o, turn = turn, corner = Mathf.Abs(turn) > 38f });
            }
            // the loop starts at the line
            for (int i = 0; i < pts.Count; i++) points.Add(pts[(startAt + i) % pts.Count]);
            var first = W.edges[plan.edges[plan.start]]; startWidth = Side(first, W) > 0f ? first.w * 0.5f : first.w; length = 0f; for (int k = 0; k < points.Count; k++) length += Vector2.Distance(new Vector2(points[k].x, points[k].z), new Vector2(points[(k + 1) % points.Count].x, points[(k + 1) % points.Count].z));
            float target = ev.diff == "hard" ? 7000f : ev.diff == "medium" ? 5600f : 4200f; laps = Mathf.Clamp(Mathf.RoundToInt(target / length), 1, 5); corners = nodes.FindAll(x => x.corner).Count;
        }
        // Motorways have a concrete barrier down the middle and boulevards a kerbed strip: the race
        // keeps to the right-hand carriageway of both.
        static float Side(CityLayout.Edge e, CityLayout W)
        {
            if (e.kind == RoadKind.Motorway) return e.w * 0.25f; if (e.kind != RoadKind.Boulevard) return 0f;
            foreach (int n in new[] { e.a, e.b }) foreach (int q in W.nodes[n].edges) if (W.edges[q].Sky) return e.w * 0.5f - 5.6f; // clear of the skyway ramp, which comes down in the middle
            return 7.5f;
        }
        // Where an undivided road runs nearly straight into (or out of) a divided one, how far to the
        // right the line should be at that end already. i, j: the two roads in driving order; before: the first one's end
        float Ease(int i, int j, bool before)
        {
            var x = W.edges[plan.edges[i]]; var y = W.edges[plan.edges[j]]; var own = before ? x : y; var other = before ? y : x; if (Side(own, W) > 0f || Side(other, W) <= 0f) return 0f;
            var d0 = x.Dir(plan.fwd[i] ? x.len : 0f) * (plan.fwd[i] ? 1 : -1); var d1 = y.Dir(plan.fwd[j] ? 0f : y.len) * (plan.fwd[j] ? 1 : -1);
            return Vector2.Angle(d0, d1) > 38f ? 0f : Mathf.Min(Side(other, W), Mathf.Max(0f, own.w * 0.5f - 5.5f));
        }
        static float Cut(CityLayout.Edge e, float trim) => Mathf.Min(Mathf.Max(trim, 9f), e.len * 0.45f);

        // world position and heading at distance s with a lateral offset (positive = right)
        public Vector3 Placement(float s, float lateral, out float yawDeg) { var T = Track; var p = T.PointAt(s, lateral); yawDeg = T.YawAt(s) * Mathf.Rad2Deg; return p; }
    }
}
