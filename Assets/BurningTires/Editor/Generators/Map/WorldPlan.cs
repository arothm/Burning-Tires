using System;
using System.Collections.Generic;
using BurningTires.Game;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Plans the 54 km2 world: coast and regions, the height of the land, and the road network
    // (docs/map-plan.md). Roads start as strokes, curves drawn freely over the map; where strokes
    // cross they become junctions, short leftovers are tidied away, and the city blocks are the
    // faces between the streets. Plan coordinates are kilometres as in docs/map-plan.png
    // (x 0..10.4, z 0..6.8); K() turns them into world metres.
    public partial class WorldPlan
    {
        public readonly CityLayout W = new CityLayout();
        readonly Rng rng = new Rng(2024);
        public static Vector2 K(float x, float z) => new Vector2((x - 5.2f) * 1000f, (z - 3.4f) * 1000f);
        public static readonly Vector2 Centre = K(5.2f, 2.98f);
        public Action<string> Log = _ => { };

        public WorldPlan Run()
        {
            Coast(); RiverAndLake(); Strokes(); Planarize(); Heights(); Blocks(); Raster(); W.Index(); Trims(); Level(); W.Index(); Places();
            return this;
        }

        // ---------------------------------------------------------------- noise
        static float Hash(int x, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + z * 668265263 + s * 974711); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
        static float Value(float x, float z, int s)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z); float u = x - i, v = z - j; u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, s), Hash(i + 1, j, s), u), Mathf.Lerp(Hash(i, j + 1, s), Hash(i + 1, j + 1, s), u), v);
        }
        // -1 .. 1
        public static float Fbm(float x, float z, float scale, int oct, int s)
        {
            float o = 0, a = 1, t = 0, f = 1f / scale;
            for (int i = 0; i < oct; i++) { o += (Value(x * f + i * 17.3f, z * f - i * 9.1f, s + i) * 2f - 1f) * a; t += a; a *= 0.5f; f *= 2.03f; }
            return o / t * 1.35f;
        }
        public static float Ridge(float x, float z, float scale, int oct, int s)
        {
            float o = 0, a = 1, t = 0, f = 1f / scale, w = 1f;
            for (int i = 0; i < oct; i++) { float n = 1f - Mathf.Abs(Value(x * f + i * 7.7f, z * f + i * 3.3f, s + i) * 2f - 1f); n *= n; o += n * a * w; w = Mathf.Clamp01(n * 1.6f); t += a; a *= 0.5f; f *= 2.07f; }
            return o / t;
        }
        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // ---------------------------------------------------------------- coast and regions
        float seaShift;
        // metres inland from the shore (negative: at sea), roughly
        float RawShore(float x, float z)
        {
            float kx = x / 1000f + 5.2f, kz = z / 1000f + 3.4f, n = Fbm(x, z, 1500f, 5, 11);
            float shore = kz - (0.55f + 0.35f * Mathf.Sin(kx * 0.9f + 0.6f) + n * 0.16f);
            float bay = Mathf.Sqrt((kx - 8.1f) * (kx - 8.1f) / 1.82f + (kz - 1.1f) * (kz - 1.1f)) - 1f + n * 0.12f;
            return Mathf.Min(shore, bay * 1.1f) * 1000f;
        }
        // the quays stand on made ground
        static float Fill(float x, float z) { float O(float kx, float kz, float rx, float rz) { var c = K(kx, kz); return (1f - Mathf.Sqrt((x - c.x) * (x - c.x) / (rx * rx) + (z - c.y) * (z - c.y) / (rz * rz))) * Mathf.Min(rx, rz); } return Mathf.Max(O(6.95f, 2.42f, 700f, 560f), O(6.25f, 1.8f, 620f, 330f)); }
        public float Shore(float x, float z) => Mathf.Max(RawShore(x, z) - seaShift, Fill(x, z));

        void Coast()
        {
            // the sea level line that leaves exactly 54 km2 of land inside the bounds
            var v = new List<float>(); int made = 0;
            for (float x = -CityLayout.HalfX + 20f; x < CityLayout.HalfX; x += 40f) for (float z = -CityLayout.HalfZ + 20f; z < CityLayout.HalfZ; z += 40f) if (Fill(x, z) > 0f) made++; else v.Add(RawShore(x, z));
            v.Sort((a, b) => b.CompareTo(a));
            seaShift = v[(int)(54e6f / 1600f) - made];
        }

        struct Seat { public Region r; public Vector2 c; public float w; }
        static readonly Seat[] Seats =
        {
            S(Region.Downtown, 5.2f, 3.0f, 0.95f), S(Region.OldTown, 3.75f, 2.25f, 0.62f), S(Region.Beachfront, 4.7f, 1.0f, 0.75f), S(Region.Harbour, 7.25f, 2.35f, 0.7f), S(Region.Industrial, 8.6f, 3.5f, 0.85f),
            S(Region.Suburbs, 3.2f, 3.75f, 0.85f), S(Region.Uptown, 5.6f, 4.35f, 0.62f), S(Region.Canyon, 2.0f, 5.6f, 1.1f), S(Region.Highlands, 5.5f, 6.0f, 1.15f), S(Region.Farmland, 1.3f, 2.7f, 1.1f), S(Region.Airfield, 8.8f, 5.5f, 1.05f),
        };
        static Seat S(Region r, float x, float z, float w) => new Seat { r = r, c = K(x, z), w = w * 1000f };

        static float SeatDist(in Seat s, float x, float z, float n2, float n3) => Mathf.Sqrt((x + n2 - s.c.x) * (x + n2 - s.c.x) + (z + n3 - s.c.y) * (z + n3 - s.c.y)) / s.w;

        public Region RegionOf(float x, float z)
        {
            if (Shore(x, z) < 0f) return Region.Sea;
            float dx = (x - Centre.x) / 1.08f, dz = z - Centre.y; if (dx * dx + dz * dz < Ring(R3, Mathf.Atan2(dz, dx)) * Ring(R3, Mathf.Atan2(dz, dx))) return Region.Downtown;
            float n2 = Fbm(x, z, 1300f, 4, 31) * 260f, n3 = Fbm(x, z, 1300f, 4, 57) * 260f; float bd = float.MaxValue; var br = Region.Downtown;
            foreach (var s in Seats) { float d = SeatDist(s, x, z, n2, n3); if (d < bd) { bd = d; br = s.r; } }
            return br;
        }

        void Raster()
        {
            W.rw = Mathf.CeilToInt(CityLayout.HalfX * 2 / CityLayout.Raster); W.rh = Mathf.CeilToInt(CityLayout.HalfZ * 2 / CityLayout.Raster); W.raster = new byte[W.rw * W.rh];
            for (int j = 0; j < W.rh; j++) for (int i = 0; i < W.rw; i++) W.raster[j * W.rw + i] = (byte)RegionOf(-CityLayout.HalfX + (i + 0.5f) * CityLayout.Raster, -CityLayout.HalfZ + (j + 0.5f) * CityLayout.Raster);
        }

        // ---------------------------------------------------------------- river and lake
        public const float LakeLevel = 62f;
        void RiverAndLake()
        {
            var L = K(2.0f, 4.9f); W.lake = new Vector3(L.x, LakeLevel, L.y); W.lakeR = 330f;
            var p = new List<Vector2> { K(2.38f, 4.72f), K(2.75f, 4.5f), K(3.0f, 4.25f), K(3.35f, 4.02f), K(3.75f, 3.72f) };
            for (float x = 4.0f; x < 6.9f; x += 0.3f) p.Add(K(x, 3.6f + 0.12f * Mathf.Sin(x * 2.6f + 0.4f)));
            p.Add(K(7.25f, 3.42f)); p.Add(K(7.62f, 3.05f)); p.Add(K(7.85f, 2.6f)); p.Add(K(8.0f, 1.9f)); p.Add(K(8.05f, 1.2f));
            W.river = Curve(p, false, 14f).ToArray();
        }

        // distance to the river's middle, and how far along it (0..1)
        int[] riverNear; const float RCell = 100f; const int RN = 140;
        public float RiverDist(float x, float z, out float along)
        {
            var r = W.river; if (riverNear == null) { var a = new int[RN * RN]; for (int j = 0; j < RN; j++) for (int i = 0; i < RN; i++) { var c = new Vector2((i + 0.5f - RN / 2) * RCell, (j + 0.5f - RN / 2) * RCell); int b = 0; float bd = float.MaxValue; for (int k = 0; k < r.Length; k++) { float d = (r[k] - c).sqrMagnitude; if (d < bd) { bd = d; b = k; } } a[j * RN + i] = b; } riverNear = a; }
            int ci = Mathf.Clamp(Mathf.FloorToInt(x / RCell) + RN / 2, 0, RN - 1), cj = Mathf.Clamp(Mathf.FloorToInt(z / RCell) + RN / 2, 0, RN - 1), mid = riverNear[cj * RN + ci]; float best = float.MaxValue; along = 0f; var q = new Vector2(x, z);
            for (int i = Mathf.Max(0, mid - 14); i < Mathf.Min(r.Length - 1, mid + 14); i++)
            {
                var a = r[i]; var d = r[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude), e = (a + d * t - q).sqrMagnitude;
                if (e < best) { best = e; along = (i + t) / (r.Length - 1); }
            }
            return Mathf.Sqrt(best);
        }
        public float RiverHalf(float along) => Mathf.Lerp(9f, W.riverHalf, Smooth(0.02f, 0.28f, along)) + 30f * Smooth(0.88f, 1f, along);

        // ---------------------------------------------------------------- strokes
        public static float Width(RoadKind k) => k switch { RoadKind.Avenue => 21f, RoadKind.Boulevard => 34f, RoadKind.Motorway => 27f, RoadKind.Country => 10.5f, RoadKind.Lane => 8.5f, RoadKind.Dirt => 6.5f, RoadKind.Track => 14f, RoadKind.Runway => 46f, RoadKind.Viaduct => 13.2f, _ => 13.5f };
        static int Rank(RoadKind k) => k switch { RoadKind.Runway => 9, RoadKind.Track => 8, RoadKind.Motorway => 7, RoadKind.Boulevard => 6, RoadKind.Avenue => 5, RoadKind.Country => 4, RoadKind.Street => 3, RoadKind.Lane => 2, _ => 1 };

        class Stroke { public List<Vector2> p; public RoadKind kind; public bool closed, snapA = true, snapB = true, keepEnds; public List<(float t, int node)> cuts = new List<(float, int)>(); }
        readonly List<Stroke> strokes = new List<Stroke>();

        // Catmull-Rom through the points, sampled every step metres
        public static List<Vector2> Curve(IList<Vector2> p, bool closed, float step)
        {
            var o = new List<Vector2>(); int m = p.Count;
            for (int i = 0; i < (closed ? m : m - 1); i++)
            {
                Vector2 G(int k) => closed ? p[(k + m) % m] : p[Mathf.Clamp(k, 0, m - 1)];
                Vector2 a = G(i - 1), b = G(i), c = G(i + 1), d = G(i + 2);
                if (!closed && i == 0) a = b * 2 - c; if (!closed && i == m - 2) d = c * 2 - b;
                int n = Mathf.Max(1, Mathf.RoundToInt((c - b).magnitude / step));
                for (int k = 0; k < n; k++) { float t = k / (float)n; o.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
            }
            o.Add(closed ? o[0] : p[m - 1]); return o;
        }

        Stroke Road(RoadKind kind, bool closed, params float[] xz)
        {
            var p = new List<Vector2>(); for (int i = 0; i < xz.Length; i += 2) p.Add(K(xz[i], xz[i + 1]));
            var s = new Stroke { p = Curve(p, closed, 14f), kind = kind, closed = closed }; strokes.Add(s); return s;
        }
        Stroke Path(RoadKind kind, List<Vector2> p) { var s = new Stroke { p = p, kind = kind }; strokes.Add(s); return s; }

        public const float R0 = 178f, R1 = 330f, R2 = 720f, R3 = 1100f;
        static readonly float[] Ang = { 8, 52, 97, 131, 178, 214, 263, 318 }; // the boulevards leave the centre at uneven angles
        public static float Ring(float r, float t) => r * (1f + 0.08f * Mathf.Sin(2f * t + 0.7f) + 0.05f * Mathf.Sin(3f * t + 2f));
        static Vector2 Pol(float r, float deg) { float t = deg * Mathf.Deg2Rad; return Centre + new Vector2(1.08f * r * Mathf.Cos(t), r * Mathf.Sin(t)); }
        static float Wob(int i) => i % 2 == 1 ? 6f : -5f;

        // the shoreline height at x, moved inland
        Vector2 ShoreAt(float kx, float off)
        {
            float x = (kx - 5.2f) * 1000f, sum = 0f, top = -1e9f; const int n = 9;
            for (int i = 0; i < n; i++) { float u = x + (i - 4) * 55f, z = -CityLayout.HalfZ; while (z < 0f && Shore(u, z) < 0f) z += 10f; sum += z; top = Mathf.Max(top, z); }
            return new Vector2(x, sum / n * 0.45f + top * 0.55f + off);
        }

        // Streets of a neighbourhood: two families of lines at an angle, with their own spacing and
        // curve, cut to the inside of a boundary. The boundary streets exist already.
        void Pocket(List<Vector2> bound, float deg, float s1, float s2, float bend, RoadKind kind, float jitter = 0.16f, Func<Vector2, bool> keep = null, float wob = 11f)
        {
            Vector2 c = Vector2.zero; foreach (var q in bound) c += q; c /= bound.Count; float rad = 0f; foreach (var q in bound) rad = Mathf.Max(rad, (q - c).magnitude);
            var arr = bound.ToArray(); float a = deg * Mathf.Deg2Rad; var X = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var Y = new Vector2(-X.y, X.x);
            for (int fam = 0; fam < 2; fam++)
            {
                float sp = fam == 0 ? s1 : s2; int n = Mathf.CeilToInt(rad / sp);
                for (int i = -n; i <= n; i++)
                {
                    float o = (i + 0.5f) * sp + (rng.Next() - 0.5f) * sp * jitter * 2f, ph = rng.Next() * 6.28f; List<Vector2> run = null;
                    void Close(Vector2? end) { if (run != null) { if (end.HasValue) run.Add(end.Value); float len = 0; for (int k = 1; k < run.Count; k++) len += (run[k] - run[k - 1]).magnitude; if (len > 45f && run.Count > 1) Path(kind, run); run = null; } }
                    Vector2 At(float t) { float b = bend * Mathf.Sin(t / 260f + i * 0.35f + ph * 0.15f); var q = fam == 0 ? c + X * t + Y * (o + b) : c + X * (o + b) + Y * t; return q + new Vector2(Fbm(q.x, q.y, 230f, 2, 201), Fbm(q.x, q.y, 230f, 2, 207)) * wob; }
                    bool was = false; var prev = Vector2.zero;
                    for (float t = -rad; t <= rad; t += 11f)
                    {
                        var p = At(t); bool ok = CityLayout.Inside(arr, p.x, p.y) && Shore(p.x, p.y) > 55f && (keep == null || keep(p));
                        if (ok) { if (!was) { run = new List<Vector2>(); if (t > -rad) run.Add(Cross(prev, p, arr) ?? p); } if (run.Count == 0 || (run[run.Count - 1] - p).sqrMagnitude > 9f) run.Add(p); }
                        else if (was) Close(Cross(prev, p, arr));
                        was = ok; prev = p;
                    }
                    Close(null);
                }
            }
        }

        static bool SegX(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float t, out float u)
        {
            var r = b - a; var s = d - c; float den = r.x * s.y - r.y * s.x; t = u = 0f; if (Mathf.Abs(den) < 1e-9f) return false;
            var q = c - a; t = (q.x * s.y - q.y * s.x) / den; u = (q.x * r.y - q.y * r.x) / den; return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }
        static Vector2? Cross(Vector2 a, Vector2 b, Vector2[] poly)
        {
            float best = 2f; for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++) if (SegX(a, b, poly[j], poly[i], out float t, out _) && t < best) best = t;
            return best <= 1f ? Vector2.Lerp(a, b, best) : (Vector2?)null;
        }

        void Strokes()
        {
            // ---- Downtown: three rings, eight boulevards, and neighbourhoods each with their own angle
            List<Vector2> RingPts(float r, float a0, float a1) { var o = new List<Vector2>(); int n = Mathf.Max(2, Mathf.RoundToInt((a1 - a0) / 360f * 6.28f * r / 14f)); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n); o.Add(Pol(Ring(r, a * Mathf.Deg2Rad), a)); } return o; }
            strokes.Add(new Stroke { p = RingPts(R0, 0, 360), kind = RoadKind.Street, closed = true });
            foreach (float r in new[] { R1, R2, R3 }) strokes.Add(new Stroke { p = RingPts(r, 0, 360), kind = r == R1 ? RoadKind.Avenue : r == R2 ? RoadKind.Boulevard : RoadKind.Avenue, closed = true });
            var spoke = new List<Vector2>[8];
            for (int i = 0; i < 8; i++)
            {
                float a = Ang[i]; var key = new List<Vector2> { Pol(0f, a), Pol(R1 * 0.55f, a + Wob(i) * 0.7f), Pol(R1 * 1.2f, a + Wob(i)), Pol(R2, a + (i % 3 != 0 ? 3f : -6f)), Pol(Ring(R3, a * Mathf.Deg2Rad), a) };
                spoke[i] = Curve(key, false, 14f); strokes.Add(new Stroke { p = spoke[i], kind = i == 0 || i == 4 || i == 2 || i == 6 ? RoadKind.Boulevard : RoadKind.Avenue });
            }
            // the streets on both banks of the river
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var bank = new List<Vector2>(); var r = W.river;
                for (int i = 1; i < r.Length - 1; i++)
                {
                    var d = (r[i + 1] - r[i - 1]).normalized; var q = r[i] + new Vector2(-d.y, d.x) * sd * (W.riverHalf + 17f);
                    if (InRing(q, R3 + 6f)) bank.Add(q);
                }
                Path(RoadKind.Street, bank).keepEnds = true;
            }
            bool Dry(Vector2 p) => RiverDist(p.x, p.y, out _) > W.riverHalf + 17f;
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8; float a0 = Ang[i], a1 = j == 0 ? Ang[0] + 360f : Ang[j];
                foreach (var (rin, rout, s1, s2) in new[] { (0f, R1, 92f, 118f), (R1, R2, 104f, 158f), (R2, R3, 122f, 196f) })
                {
                    var b = new List<Vector2>();
                    foreach (var q in spoke[i]) if (InRing(q, rout) && !InRing(q, rin)) b.Add(q);
                    b.AddRange(RingPts(rout, a0, a1));
                    var back = new List<Vector2>(); foreach (var q in spoke[j]) if (InRing(q, rout) && !InRing(q, rin)) back.Add(q); back.Reverse(); b.AddRange(back);
                    if (rin > 0f) { var inner = RingPts(rin, a0, a1); inner.Reverse(); b.AddRange(inner); }
                    if (rin == 0f) continue; // the innermost blocks stay whole: squares and towers around the central roundabout
                    float deg = (a0 + a1) * 0.5f + new[] { -24f, -10f, 0f, 14f, 31f }[rng.Int(5)];
                    Pocket(b, deg, s1 * rng.Range(0.92f, 1.25f), s2 * rng.Range(0.92f, 1.3f), rng.Range(0f, 26f), RoadKind.Street, 0.16f, Dry);
                }
            }

            // ---- the motorway ring, its links into the city, the coast road
            Road(RoadKind.Motorway, true, 0.7f, 4.3f, 0.62f, 3.4f, 0.75f, 2.6f, 1.5f, 2.38f, 2.5f, 2.05f, 3.2f, 1.72f, 4.0f, 1.6f, 5.2f, 1.6f, 6.35f, 1.85f, 7.05f, 2.45f, 7.55f, 3.2f, 8.4f, 3.32f, 9.3f, 3.3f, 9.75f, 3.8f, 9.3f, 4.45f, 7.4f, 4.6f, 6.6f, 4.75f, 4.9f, 5.05f, 3.2f, 4.85f, 1.9f, 4.35f);
            var w = Pol(Ring(R3, Ang[4] * Mathf.Deg2Rad), Ang[4]); var e = Pol(Ring(R3, Ang[0] * Mathf.Deg2Rad), Ang[0]);
            Path(RoadKind.Avenue, Curve(new List<Vector2> { K(0.63f, 3.2f), K(1.4f, 3.08f), K(2.4f, 2.98f), K(3.3f, 3.0f), w }, false, 14f));
            Path(RoadKind.Avenue, Curve(new List<Vector2> { e, K(6.75f, 3.12f), K(7.15f, 3.1f), K(7.52f, 3.18f) }, false, 14f));
            var coast = new List<Vector2>(); foreach (float x in new[] { 0.75f, 1.3f, 1.9f, 2.5f, 3.1f, 3.7f, 4.3f, 4.9f, 5.5f, 6.1f, 6.6f }) coast.Add(ShoreAt(x, 115f));
            coast.Insert(0, K(0.72f, 2.7f)); coast.Add(K(6.95f, 2.12f)); coast.Add(K(7.3f, 2.5f)); coast.Add(K(7.62f, 2.86f)); coast.Add(K(7.78f, 3.22f));
            Path(RoadKind.Avenue, Curve(coast, false, 14f));
            // Beachfront: a back street and cross streets
            var backSt = new List<Vector2>(); for (float x = 3.75f; x <= 6.3f; x += 0.3f) { var q = ShoreAt(x, 235f); backSt.Add(new Vector2(q.x, Mathf.Min(q.y, K(0, 1.6f).y - 95f))); }
            Path(RoadKind.Street, Curve(backSt, false, 14f));
            for (float x = 3.6f; x < 6.35f; x += 0.21f) { var q = ShoreAt(x, 115f); float up = x > 4.05f && x < 6.1f ? 2.05f : 1.66f; bool link = Mathf.RoundToInt((x - 3.6f) / 0.21f) % 3 == 1; Path(RoadKind.Street, new List<Vector2> { q, Vector2.Lerp(q, K(x, 1.62f), 0.5f), K(x + 0.02f, link ? 1.62f : 1.42f) }); if (link) Path(RoadKind.Avenue, new List<Vector2> { K(x + 0.02f, 1.6f), K(x + 0.03f, 1.78f), K(x + 0.02f, up) }); }

            {
                var bf = new List<Vector2>(); for (float x = 3.8f; x <= 6.2f; x += 0.2f) bf.Add(ShoreAt(x, 245f)); for (float x = 6.2f; x >= 3.8f; x -= 0.2f) bf.Add(K(x, 1.585f)); Pocket(bf, 4f, 105f, 150f, 0f, RoadKind.Street, 0.16f);
            }

            // ---- Old Town: small, crooked, with a ring lane
            var oc = K(3.5f, 2.2f); var old = new List<Vector2>(); for (int i = 0; i < 14; i++) { float a = i / 14f * 6.283f; old.Add(oc + new Vector2(Mathf.Cos(a) * 430f, Mathf.Sin(a) * 350f) * (1f + 0.1f * Mathf.Sin(a * 3f + 1f))); }
            var oldC = Curve(old, true, 12f); strokes.Add(new Stroke { p = oldC, kind = RoadKind.Street, closed = true });
            Pocket(oldC, 33f, 74f, 92f, 24f, RoadKind.Lane, 0.36f, null, 34f);
            Road(RoadKind.Street, false, 3.35f, 1.7f, 3.4f, 1.8f, 3.45f, 1.9f); Road(RoadKind.Street, false, 3.9f, 2.25f, 4.02f, 2.32f, 4.15f, 2.4f); Road(RoadKind.Street, false, 3.35f, 2.52f, 3.3f, 2.75f, 3.35f, 3.0f); Road(RoadKind.Country, false, 3.08f, 2.2f, 2.8f, 2.2f, 2.55f, 2.05f);

            // ---- the city's edge: streets between Downtown, Old Town and the motorway
            bool Outside(Vector2 p) => !InRing(p, R3 + 42f) && ((p - oc).x * (p - oc).x / (480f * 480f) + (p - oc).y * (p - oc).y / (400f * 400f)) > 1.12f && RiverDist(p.x, p.y, out _) > W.riverHalf + 26f;
            var south = new[] { K(3.75f, 1.69f), K(4.6f, 1.66f), K(5.3f, 1.66f), K(6.3f, 1.9f), K(6.62f, 2.12f), K(6.42f, 2.4f), K(6.4f, 2.7f), K(6.15f, 2.6f), K(5.3f, 2.3f), K(4.4f, 2.3f), K(4.0f, 2.1f) };
            Pocket(new List<Vector2>(south), 11f, 112f, 168f, 10f, RoadKind.Street, 0.2f, Outside);
            Pocket(new List<Vector2> { K(3.3f, 2.5f), K(3.9f, 2.4f), K(4.3f, 2.3f), K(4.25f, 2.96f), K(3.32f, 2.97f) }, -16f, 118f, 170f, 14f, RoadKind.Street, 0.2f, Outside);
            Pocket(new List<Vector2> { K(6.25f, 3.16f), K(6.75f, 3.17f), K(7.1f, 3.14f), K(7.15f, 3.35f), K(6.2f, 3.5f) }, 22f, 110f, 160f, 0f, RoadKind.Street, 0.1f, Outside);

            // ---- Suburbs: collectors, loops and closes
            Road(RoadKind.Street, false, 2.35f, 3.0f, 2.5f, 3.4f, 2.6f, 4.1f, 2.75f, 4.62f); Road(RoadKind.Street, false, 2.5f, 3.4f, 3.1f, 3.42f, 3.6f, 3.3f, 4.12f, 3.36f); Road(RoadKind.Street, false, 3.1f, 3.0f, 3.02f, 3.4f, 3.05f, 3.8f, 3.4f, 4.3f, 3.45f, 4.85f);
            Road(RoadKind.Street, false, 3.4f, 4.3f, 3.85f, 4.25f, 4.2f, 4.0f, 4.45f, 3.82f);
            foreach (var (x, z, r0, t0) in new[] { (2.3f, 3.72f, 0.15f, 0f), (2.78f, 3.72f, 0.16f, 60f), (2.92f, 3.2f, 0.12f, 200f), (3.42f, 3.6f, 0.14f, 120f), (3.75f, 4.42f, 0.17f, 20f), (2.25f, 4.25f, 0.13f, 90f), (3.72f, 3.12f, 0.1f, 0f), (3.12f, 4.55f, 0.13f, 40f), (3.95f, 4.12f, 0.1f, 70f) })
            {
                var l = new List<Vector2>(); for (int i = 0; i < 10; i++) { float a = i / 10f * 6.283f; l.Add(K(x, z) + new Vector2(Mathf.Cos(a), 0.8f * Mathf.Sin(a)) * r0 * 1000f * (1f + 0.18f * Mathf.Sin(2f * a + t0))); }
                strokes.Add(new Stroke { p = Curve(l, true, 12f), kind = RoadKind.Street, closed = true });
                for (int q = 0; q < 3; q++) { float a = t0 + q * 2.1f; var d = new Vector2(Mathf.Cos(a), 0.85f * Mathf.Sin(a)); var p0 = K(x, z) + d * r0 * 1000f; Path(RoadKind.Street, new List<Vector2> { p0, p0 + d * 45f, p0 + d * 60f + new Vector2(-d.y, d.x) * 14f, p0 + d * 105f + new Vector2(-d.y, d.x) * 30f }).keepEnds = true; strokes[strokes.Count - 1].snapB = false; }
            }

            // ---- Uptown: one road winding up the slope, with a terrace
            Road(RoadKind.Street, false, 5.3f, 4.02f, 5.36f, 4.2f, 5.06f, 4.33f, 5.1f, 4.45f, 5.42f, 4.5f, 5.38f, 4.62f, 5.1f, 4.68f, 5.12f, 4.8f, 5.5f, 4.78f, 5.75f, 4.62f, 6.05f, 4.68f, 6.22f, 4.5f, 6.1f, 4.3f, 5.85f, 4.2f, 5.72f, 3.98f);
            Road(RoadKind.Street, false, 5.42f, 4.5f, 5.7f, 4.42f, 5.9f, 4.45f, 6.22f, 4.5f); Road(RoadKind.Street, false, 6.05f, 4.68f, 6.1f, 4.84f);

            // ---- Harbour and Industrial Belt
            var hb = new List<Vector2> { K(6.42f, 2.72f), K(6.45f, 2.35f), K(6.62f, 2.12f), K(6.9f, 2.34f), K(7.2f, 2.68f), K(7.4f, 2.98f), K(6.95f, 2.98f) };
            var hc = Curve(hb, true, 14f); strokes.Add(new Stroke { p = hc, kind = RoadKind.Street, closed = true }); Pocket(hc, 38f, 190f, 260f, 0f, RoadKind.Street, 0.08f);
            Road(RoadKind.Street, false, 7.35f, 2.55f, 7.45f, 2.3f, 7.3f, 2.12f, 7.05f, 2.14f); // the quay road
            var ib = new List<Vector2> { K(7.95f, 3.55f), K(8.6f, 3.5f), K(9.2f, 3.52f), K(9.48f, 3.8f), K(9.1f, 4.22f), K(8.3f, 4.34f), K(7.7f, 4.32f), K(7.62f, 3.9f) };
            var ic = Curve(ib, true, 14f); strokes.Add(new Stroke { p = ic, kind = RoadKind.Avenue, closed = true }); Pocket(ic, 9f, 250f, 330f, 12f, RoadKind.Street, 0.1f);
            Road(RoadKind.Avenue, false, 8.5f, 3.3f, 8.5f, 3.42f, 8.52f, 3.52f); Road(RoadKind.Avenue, false, 8.3f, 4.34f, 8.28f, 4.44f, 8.3f, 4.54f); Road(RoadKind.Street, false, 6.35f, 3.4f, 6.8f, 3.72f, 7.25f, 3.9f, 7.62f, 3.92f); Road(RoadKind.Street, false, 6.25f, 3.75f, 6.6f, 4.1f, 6.85f, 4.4f, 6.9f, 4.68f);
            // the shore east of the river mouth: tank farms
            Road(RoadKind.Street, false, 8.4f, 3.32f, 8.42f, 3.0f, 8.6f, 2.72f, 9.0f, 2.62f, 9.4f, 2.7f, 9.5f, 3.05f, 9.3f, 3.3f);

            // ---- the country: farm roads, the mountain pass, forest and lake roads
            Road(RoadKind.Country, false, 1.2f, 2.44f, 1.12f, 2.8f, 1.1f, 3.2f, 1.6f, 3.7f, 2.1f, 3.62f, 2.52f, 3.45f); Road(RoadKind.Country, false, 2.0f, 2.22f, 1.95f, 2.6f, 2.02f, 3.02f, 2.52f, 3.45f); Road(RoadKind.Country, false, 0.63f, 3.7f, 0.95f, 3.78f, 1.25f, 3.98f, 1.4f, 4.28f); Road(RoadKind.Country, false, 1.3f, 3.45f, 1.15f, 3.65f, 0.95f, 3.78f);
            Road(RoadKind.Dirt, false, 1.12f, 2.8f, 1.5f, 2.72f, 1.95f, 2.7f); Road(RoadKind.Dirt, false, 1.6f, 3.7f, 1.62f, 3.95f, 1.72f, 4.28f); Road(RoadKind.Dirt, false, 1.98f, 2.45f, 2.35f, 2.5f, 2.42f, 2.98f);
            Road(RoadKind.Country, false, 0.7f, 4.3f, 1.0f, 4.75f, 0.78f, 5.35f, 1.3f, 5.3f, 1.3f, 5.95f, 1.85f, 5.65f, 2.1f, 6.2f, 2.7f, 5.75f, 3.2f, 6.1f, 3.6f, 5.55f, 4.3f, 5.95f, 4.8f, 5.45f, 5.4f, 6.0f, 6.1f, 5.65f, 6.8f, 6.1f, 7.4f, 5.55f, 7.9f, 5.55f);
            Road(RoadKind.Country, false, 1.3f, 5.3f, 1.42f, 4.95f, 1.6f, 4.6f, 1.75f, 4.33f); Road(RoadKind.Country, false, 2.42f, 4.6f, 2.45f, 4.95f, 2.3f, 5.35f, 1.85f, 5.65f); Road(RoadKind.Country, false, 2.7f, 5.75f, 2.85f, 5.3f, 3.15f, 4.86f);
            Road(RoadKind.Country, false, 4.9f, 5.05f, 4.95f, 5.25f, 4.8f, 5.45f); Road(RoadKind.Country, false, 6.6f, 4.75f, 6.75f, 5.2f, 6.45f, 5.45f, 6.1f, 5.65f); Road(RoadKind.Dirt, false, 5.4f, 6.0f, 5.55f, 6.42f, 6.3f, 6.5f, 6.8f, 6.1f); Road(RoadKind.Dirt, false, 3.2f, 6.1f, 3.4f, 6.45f, 4.1f, 6.4f, 4.3f, 5.95f); Road(RoadKind.Dirt, false, 3.6f, 5.55f, 3.75f, 5.25f, 4.2f, 5.15f, 4.4f, 5.0f);
            // ---- Airfield & Speedway
            Road(RoadKind.Track, true, 8.0f, 5.1f, 8.7f, 5.06f, 9.4f, 5.08f, 9.78f, 5.2f, 9.9f, 5.55f, 9.6f, 5.86f, 9.25f, 5.72f, 8.95f, 5.9f, 8.6f, 6.05f, 8.25f, 5.92f, 7.98f, 5.62f, 7.88f, 5.32f);
            Road(RoadKind.Runway, false, 8.3f, 5.42f, 9.0f, 5.44f, 9.62f, 5.46f).keepEnds = true; { var rw = strokes[strokes.Count - 1]; rw.snapA = rw.snapB = false; }
            Road(RoadKind.Street, false, 8.45f, 5.07f, 8.47f, 5.24f, 8.48f, 5.42f); Road(RoadKind.Street, false, 9.5f, 5.1f, 9.45f, 5.28f, 9.45f, 5.45f);
            Road(RoadKind.Avenue, false, 8.3f, 4.54f, 8.26f, 4.8f, 8.3f, 5.08f); Road(RoadKind.Country, false, 9.35f, 4.4f, 9.95f, 4.75f, 10.1f, 5.4f, 9.8f, 6.15f, 9.1f, 6.35f, 8.2f, 6.3f, 7.6f, 6.0f, 7.4f, 5.55f);
        }

        static bool InRing(Vector2 p, float r)
        {
            if (r <= 0f) return false;
            float dx = (p.x - Centre.x) / 1.08f, dz = p.y - Centre.y, R = Ring(r, Mathf.Atan2(dz, dx)); return dx * dx + dz * dz < R * R;
        }
    }
}
