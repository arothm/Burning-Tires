using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // A smooth curve y(x) through points (natural cubic spline: its curvature is continuous, so
    // reflections run over it without kinks). Straight on beyond both ends.
    public sealed class Cv
    {
        readonly float[] x, y, m; // m: second derivatives
        public Cv(params float[] xy)
        {
            int n = xy.Length / 2; x = new float[n]; y = new float[n]; m = new float[n];
            bool down = xy[0] > xy[(n - 1) * 2];
            for (int i = 0; i < n; i++) { int k = down ? n - 1 - i : i; x[i] = xy[k * 2]; y[i] = xy[k * 2 + 1]; }
            var c = new float[n]; var d = new float[n];
            for (int i = 1; i < n - 1; i++)
            {
                float h0 = x[i] - x[i - 1], h1 = x[i + 1] - x[i], r = 6f * ((y[i + 1] - y[i]) / h1 - (y[i] - y[i - 1]) / h0);
                float q = 2f * (h0 + h1) - h0 * c[i - 1];
                c[i] = h1 / q; d[i] = (r - h0 * d[i - 1]) / q;
            }
            for (int i = n - 2; i > 0; i--) m[i] = d[i] - c[i] * m[i + 1];
        }
        public float this[float t]
        {
            get
            {
                int n = x.Length;
                if (t <= x[0]) { float h = x[1] - x[0]; return y[0] + (t - x[0]) * ((y[1] - y[0]) / h - h / 6f * m[1]); }
                if (t >= x[n - 1]) { float h = x[n - 1] - x[n - 2]; return y[n - 1] + (t - x[n - 1]) * ((y[n - 1] - y[n - 2]) / h + h / 6f * m[n - 2]); }
                int lo = 0, hi = n - 1;
                while (hi - lo > 1) { int k = (lo + hi) >> 1; if (x[k] > t) hi = k; else lo = k; }
                float w = x[hi] - x[lo], a = (x[hi] - t) / w, b = 1f - a;
                return a * y[lo] + b * y[hi] + ((a * a * a - a) * m[lo] + (b * b * b - b) * m[hi]) * w * w / 6f;
            }
        }
    }

    // A closed outline in 2D with a radius at every corner, given as x, y, r triples. D is the
    // signed distance to it: negative inside.
    public sealed class Outline
    {
        readonly List<Vector2> p = new List<Vector2>(); readonly float[] px, py, ex, ey, inv; // the edges, ready for D
        Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
        public IReadOnlyList<Vector2> Points => p;
        public Outline(params float[] xyr)
        {
            int n = xyr.Length / 3;
            Vector2 At(int i) { i = (i + n) % n; return new Vector2(xyr[i * 3], xyr[i * 3 + 1]); }
            for (int i = 0; i < n; i++)
            {
                Vector2 c = At(i), a = (At(i - 1) - c), b = (At(i + 1) - c); float la = a.magnitude, lb = b.magnitude; a /= la; b /= lb;
                float ang = Mathf.Acos(Mathf.Clamp(Vector2.Dot(a, b), -1f, 1f)), tan = Mathf.Tan(ang * 0.5f);
                float cut = Mathf.Min(xyr[i * 3 + 2] / Mathf.Max(1e-4f, tan), Mathf.Min(la, lb) * 0.499f), r = cut * tan;
                if (r < 1e-4f || ang > 3.13f) { p.Add(c); continue; }
                Vector2 o = c + (a + b).normalized * (r / Mathf.Sin(ang * 0.5f)), s = c + a * cut - o, e = c + b * cut - o;
                float turn = Mathf.Deg2Rad * Vector2.SignedAngle(s, e); int k = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(turn) / 0.12f));
                for (int j = 0; j <= k; j++) { float t = turn * j / k, cs = Mathf.Cos(t), sn = Mathf.Sin(t); p.Add(o + new Vector2(s.x * cs - s.y * sn, s.x * sn + s.y * cs)); }
            }
            for (int i = p.Count - 1; i >= 0 && p.Count > 3; i--) if ((p[i] - p[(i + 1) % p.Count]).sqrMagnitude < 1e-9f) p.RemoveAt(i);
            foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            int m = p.Count; px = new float[m]; py = new float[m]; ex = new float[m]; ey = new float[m]; inv = new float[m];
            for (int i = 0; i < m; i++) { var a = p[i]; var b = p[(i + m - 1) % m]; px[i] = a.x; py[i] = a.y; ex[i] = b.x - a.x; ey[i] = b.y - a.y; inv[i] = 1f / Mathf.Max(1e-12f, ex[i] * ex[i] + ey[i] * ey[i]); }
        }
        public float D(float x, float y)
        {
            float bx = Mathf.Max(lo.x - x, x - hi.x), by = Mathf.Max(lo.y - y, y - hi.y);
            if (bx > 0.06f || by > 0.06f) { bx = Mathf.Max(bx, 0f); by = Mathf.Max(by, 0f); return Mathf.Sqrt(bx * bx + by * by); } // far away: the box is near enough
            float d = float.MaxValue; bool inside = false; float[] X = px, Y = py, U = ex, V = ey, I = inv;
            for (int i = 0; i < X.Length; i++)
            {
                float wx = x - X[i], wy = y - Y[i], u = U[i], v = V[i], t = (wx * u + wy * v) * I[i]; if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
                float dx = wx - u * t, dy = wy - v * t, q = dx * dx + dy * dy; if (q < d) d = q;
                if (wy < 0f != v > wy && wx < u * wy / v) inside = !inside;
            }
            return inside ? -Mathf.Sqrt(d) : Mathf.Sqrt(d);
        }
    }

    // Smooth set operations on fields (negative = inside). The blend's curvature is continuous;
    // two square faces joined with k get a rounding of about 0.57 k.
    public static class Field
    {
        public static float Max(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Max(a, b) + h * h * h * k / 6f; }
        public static float Min(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Min(a, b) - h * h * h * k / 6f; }
        public static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * t * (t * (t * 6f - 15f) + 10f); }
        public static float Bell(float x, float w) => Mathf.Exp(-(x * x) / (w * w));

        const float E = 0.0015f;
        public static Vector3 Grad(Func<Vector3, float> f, Vector3 p) => new Vector3(
            f(new Vector3(p.x + E, p.y, p.z)) - f(new Vector3(p.x - E, p.y, p.z)),
            f(new Vector3(p.x, p.y + E, p.z)) - f(new Vector3(p.x, p.y - E, p.z)),
            f(new Vector3(p.x, p.y, p.z + E)) - f(new Vector3(p.x, p.y, p.z - E))) / (2f * E);
        // moves a point onto the surface f = 0
        public static Vector3 Snap(Func<Vector3, float> f, Vector3 p, float maxStep = 0.03f)
        {
            for (int i = 0; i < 4; i++)
            {
                float d = f(p); if (Mathf.Abs(d) < 2e-6f) break;
                var g = Grad(f, p); float l = g.sqrMagnitude; if (l < 1e-6f) break;
                p -= Vector3.ClampMagnitude(g * (d / l), maxStep);
            }
            return p;
        }
    }

    // A piece of surface: triangles whose vertices lie on a field. It can be refined, cut along
    // other fields (panel gaps, glass, lamps) and given folded edges. `cut` holds one bit per cut
    // whose line the vertex lies on.
    public sealed class Soup
    {
        public readonly List<Vector3> p = new List<Vector3>();
        public readonly List<ulong> cut = new List<ulong>();
        public List<int> t = new List<int>();
        public Func<Vector3, float> field;

        public int Triangles => t.Count / 3;
        public float Area() { float a = 0f; for (int i = 0; i < t.Count; i += 3) a += Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]).magnitude * 0.5f; return a; }
        public Vector3 Normal(int i) => Field.Grad(field, p[i]).normalized;
        // an edge as a dictionary key; (a << 32 | b) would hash to a ^ b, nearly the same for all neighbours
        static long Key(int a, int b) => a * 16777259L + b;
        int Add(Vector3 q, ulong c) { p.Add(q); cut.Add(c); return p.Count - 1; }

        // ---------------------------------------------------------------- the first mesh (surface nets)
        // One vertex in every cell the surface passes through, one quad across every grid edge it
        // crosses; then the vertices are spread evenly and put exactly on the surface.
        public static Soup Mesh(Func<Vector3, float> f, Vector3 lo, Vector3 hi, float cell, int relax = 5)
        {
            var s = new Soup { field = f };
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            var v = new float[nx * ny * nz];
            int I(int x, int y, int z) => (z * ny + y) * nx + x;
            Vector3 P(int x, int y, int z) => new Vector3(lo.x + x * cell, lo.y + y * cell, lo.z + z * cell);
            System.Threading.Tasks.Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) v[I(x, y, z)] = f(P(x, y, z)); });
            var id = new int[v.Length];
            var corner = new (int x, int y, int z)[8]; for (int i = 0; i < 8; i++) corner[i] = (i & 1, i >> 1 & 1, i >> 2 & 1);
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
                    {
                        Vector3 sum = Vector3.zero; int c = 0;
                        for (int a = 0; a < 8; a++)
                            for (int k = 0; k < 3; k++)
                            {
                                if ((a >> k & 1) != 0) continue; int b = a | 1 << k; var (ax, ay, az) = corner[a]; var (bx, by, bz) = corner[b];
                                float va = v[I(x + ax, y + ay, z + az)], vb = v[I(x + bx, y + by, z + bz)];
                                if (va < 0f == vb < 0f) continue;
                                sum += Vector3.Lerp(P(x + ax, y + ay, z + az), P(x + bx, y + by, z + bz), va / (va - vb)); c++;
                            }
                        id[I(x, y, z)] = c > 0 ? s.Add(sum / c, 0) : -1;
                    }
            void Quad(int a, int b, int c, int d, bool flip)
            {
                if (flip) (b, d) = (d, b);
                if ((s.p[a] - s.p[c]).sqrMagnitude < (s.p[b] - s.p[d]).sqrMagnitude) s.t.AddRange(new[] { a, b, c, a, c, d }); else s.t.AddRange(new[] { a, b, d, b, c, d });
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                    {
                        bool a = v[I(x, y, z)] < 0f;
                        if (a != v[I(x + 1, y, z)] < 0f) Quad(id[I(x, y - 1, z - 1)], id[I(x, y, z - 1)], id[I(x, y, z)], id[I(x, y - 1, z)], !a);
                        if (a != v[I(x, y + 1, z)] < 0f) Quad(id[I(x - 1, y, z - 1)], id[I(x - 1, y, z)], id[I(x, y, z)], id[I(x, y, z - 1)], !a);
                        if (a != v[I(x, y, z + 1)] < 0f) Quad(id[I(x - 1, y - 1, z)], id[I(x, y - 1, z)], id[I(x, y, z)], id[I(x - 1, y, z)], !a);
                    }
            s.Orient();
            for (int i = 0; i < relax; i++) s.Relax(cell);
            return s;
        }

        // front faces the way the field grows
        public void Orient()
        {
            int good = 0, bad = 0;
            for (int i = 0; i < t.Count; i += 97 * 3) { var c = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]); if (Vector3.Dot(c, Field.Grad(field, p[t[i]])) > 0f) good++; else bad++; }
            if (bad > good) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        }

        public void SnapAll() { var q = p.ToArray(); var f = field; System.Threading.Tasks.Parallel.For(0, q.Length, i => q[i] = Field.Snap(f, q[i])); for (int i = 0; i < q.Length; i++) p[i] = q[i]; }

        void Relax(float cell)
        {
            var sum = new Vector3[p.Count]; var c = new int[p.Count];
            for (int i = 0; i < t.Count; i++) { int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1]; sum[a] += p[b]; sum[b] += p[a]; c[a]++; c[b]++; }
            for (int i = 0; i < p.Count; i++) if (c[i] > 0 && cut[i] == 0) p[i] = Vector3.Lerp(p[i], sum[i] / c[i], 0.6f);
            SnapAll();
        }

        // ---------------------------------------------------------------- refinement
        // Splits every edge `need` asks for, the same way in both triangles that share it.
        public void Refine(Func<Vector3, Vector3, Vector3, Vector3, bool> need, int passes)
        {
            var known = new Vector3[0]; // normals of the passes before
            for (int pass = 0; pass < passes; pass++)
            {
                var nn = new Vector3[p.Count]; var f = field; var pp = p.ToArray(); int have = known.Length; Array.Copy(known, nn, have); known = nn;
                System.Threading.Tasks.Parallel.For(have, pp.Length, i => nn[i] = Field.Grad(f, pp[i]).normalized);
                // which edges to split: asked for all of them at once, on all cores
                var ask = new Dictionary<long, int>(); var ends = new List<(int a, int b)>();
                for (int i = 0; i < t.Count; i++) { int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1]; if (a > b) (a, b) = (b, a); long key = Key(a, b); if (!ask.ContainsKey(key)) { ask[key] = ends.Count; ends.Add((a, b)); } }
                var yes = new bool[ends.Count]; System.Threading.Tasks.Parallel.For(0, yes.Length, i => { var (a, b) = ends[i]; yes[i] = need(pp[a], pp[b], nn[a], nn[b]); });
                var mid = new Dictionary<long, int>(); int before = p.Count; var o = new List<int>(t.Count * 2);
                int M(int a, int b)
                {
                    long key = a < b ? Key(a, b) : Key(b, a);
                    if (mid.TryGetValue(key, out int m)) return m;
                    m = yes[ask[key]] ? Add((pp[a] + pp[b]) * 0.5f, cut[a] & cut[b]) : -1;
                    return mid[key] = m;
                }
                void T(int a, int b, int c) { o.Add(a); o.Add(b); o.Add(c); }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], x = M(a, b), y = M(b, c), z = M(c, a);
                    int k = (x >= 0 ? 1 : 0) + (y >= 0 ? 1 : 0) + (z >= 0 ? 1 : 0);
                    if (k == 0) { T(a, b, c); continue; }
                    if (k == 3) { T(a, x, z); T(x, b, y); T(z, y, c); T(x, y, z); continue; }
                    while (k == 1 ? x < 0 : z >= 0) { (a, b, c) = (b, c, a); (x, y, z) = (y, z, x); } // one: on ab; two: on ab and bc
                    if (k == 1) { T(a, x, c); T(x, b, c); }
                    else { T(x, b, y); if ((p[x] - p[c]).sqrMagnitude < (p[a] - p[y]).sqrMagnitude) { T(x, y, c); T(a, x, c); } else { T(a, x, y); T(a, y, c); } }
                }
                if (p.Count == before) break;
                t = o;
                var q = new Vector3[p.Count - before]; for (int i = 0; i < q.Length; i++) q[i] = p[before + i];
                System.Threading.Tasks.Parallel.For(0, q.Length, i => q[i] = Field.Snap(f, q[i])); for (int i = 0; i < q.Length; i++) p[before + i] = q[i];
            }
        }

        // ---------------------------------------------------------------- cutting
        // The part of the surface where f < level (or > level). New vertices lie on the cut line and
        // on the surface, and carry the cut's bit.
        public Soup Part(Func<Vector3, float> f, float level, bool below, int bit, bool needles = false)
        {
            var o = new Soup { field = field }; ulong mark = bit >= 0 ? 1UL << bit : 0;
            var pp = p.ToArray(); var v = new float[pp.Length]; float sg = below ? 1f : -1f;
            float F(Vector3 q) => (f(q) - level) * sg;
            System.Threading.Tasks.Parallel.For(0, pp.Length, i => v[i] = F(pp[i]));
            bool any = false, all = true; for (int i = 0; i < t.Count; i++) if (v[t[i]] < 0f) any = true; else all = false;
            if (!any) return o;
            var cc = cut.ToArray();
            if (!all)
            {
                // vertices very near the line move onto it: no needle-thin triangles
                var shortest = new float[pp.Length]; for (int i = 0; i < pp.Length; i++) shortest[i] = float.MaxValue;
                for (int i = 0; i < t.Count; i++) { int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1]; float l = (pp[a] - pp[b]).magnitude; shortest[a] = Mathf.Min(shortest[a], l); shortest[b] = Mathf.Min(shortest[b], l); }
                for (int i = 0; i < pp.Length; i++)
                {
                    if (cc[i] != 0 || Mathf.Abs(v[i]) > shortest[i] * 0.22f) continue;
                    var q = pp[i]; for (int k = 0; k < 3; k++) { var g = Field.Grad(f, q) * sg; var n = Field.Grad(field, q).normalized; g -= n * Vector3.Dot(g, n); float l = g.sqrMagnitude; if (l < 0.05f) break; q -= Vector3.ClampMagnitude(g * (F(q) / l), shortest[i] * 0.3f); q = Field.Snap(field, q); }
                    if (Mathf.Abs(F(q)) < 2e-5f && (q - pp[i]).magnitude < shortest[i] * 0.4f) { pp[i] = q; v[i] = 0f; cc[i] |= mark; }
                }
            }
            var map = new int[pp.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            int V(int i) => map[i] >= 0 ? map[i] : map[i] = o.Add(pp[i], cc[i]);
            var edge = new Dictionary<long, int>();
            int X(int a, int b)
            {
                long key = a < b ? Key(a, b) : Key(b, a);
                if (edge.TryGetValue(key, out int m)) return m;
                if (a > b) (a, b) = (b, a);
                float lo = 0f, hi = 1f, vl = v[a], vh = v[b]; Vector3 q = pp[a];
                for (int k = 0; k < 6; k++)
                {
                    float s = Mathf.Clamp(vl / (vl - vh), 0.03f, 0.97f), at = Mathf.Lerp(lo, hi, s); q = Field.Snap(field, Vector3.Lerp(pp[a], pp[b], at)); float w = F(q);
                    if (Mathf.Abs(w) < 1e-5f) break;
                    if (w < 0f == vl < 0f) { lo = at; vl = w; } else { hi = at; vh = w; }
                }
                return edge[key] = o.Add(q, cc[a] & cc[b] | mark);
            }
            void T(int a, int b, int c) { if (a == b || b == c || a == c) return; if (!needles && Vector3.Cross(o.p[b] - o.p[a], o.p[c] - o.p[a]).sqrMagnitude < 1e-16f) return; o.t.Add(a); o.t.Add(b); o.t.Add(c); }
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                int S(int k) => v[k] < 0f ? -1 : v[k] > 0f ? 1 : 0;
                int sa = S(a), sb = S(b), sc = S(c);
                if (sa == 0 && sb == 0 && sc == 0) { if (below) T(V(a), V(b), V(c)); continue; } // on the line: to one side, or both would leave a slit
                if (sa >= 0 && sb >= 0 && sc >= 0) continue;
                if (sa <= 0 && sb <= 0 && sc <= 0) { T(V(a), V(b), V(c)); continue; }
                for (int k = 0; k < 2 && sa <= 0; k++) { (a, b, c) = (b, c, a); (sa, sb, sc) = (sb, sc, sa); } // a is outside
                if (sa <= 0) continue;
                if (sb < 0 && sc < 0) { int x = X(a, b), y = X(a, c); T(x, V(b), V(c)); T(x, V(c), y); }
                else if (sb < 0) { int x = X(a, b), y = sc == 0 ? V(c) : X(b, c); T(x, V(b), y); }
                else if (sc < 0) { int x = X(a, c), y = sb == 0 ? V(b) : X(b, c); T(y, V(c), x); }
            }
            return o;
        }

        // two parts of one cut joined again, so the cut's line stays as an edge inside the piece
        public static Soup Join(Soup a, Soup b)
        {
            var o = new Soup { field = a.field }; var at = new Dictionary<Vector3, int>(); foreach (var s in new[] { a, b }) { var map = new int[s.p.Count]; for (int i = 0; i < map.Length; i++) if (!at.TryGetValue(s.p[i], out map[i])) at[s.p[i]] = map[i] = o.Add(s.p[i], s.cut[i]); foreach (int i in s.t) o.t.Add(map[i]); } return o;
        }

        public Soup Where(Func<Vector3, bool> keep) // whole triangles by their middle
        {
            var o = new Soup { field = field }; var map = new Dictionary<int, int>();
            for (int i = 0; i < t.Count; i += 3)
                if (keep((p[t[i]] + p[t[i + 1]] + p[t[i + 2]]) / 3f))
                    for (int k = 0; k < 3; k++) { int a = t[i + k]; if (!map.TryGetValue(a, out int b)) map[a] = b = o.Add(p[a], cut[a]); o.t.Add(b); }
            return o;
        }

        // the same piece on another surface (raised, sunk, inset)
        public Soup On(Func<Vector3, float> f) { var o = new Soup { field = f }; o.p.AddRange(p); o.cut.AddRange(cut); o.t.AddRange(t); o.SnapAll(); return o; }

        static Vector3 Slant(Vector3 d, Vector3 p) { d.x *= Mathf.Sign(p.x); return d; } // sideways: mirrored on the other half
        // the same piece moved straight into the car
        public Soup Moved(Vector3 d) { var f = field; var o = new Soup { field = d.x == 0f ? q => f(q - d) : q => f(q - Slant(d, q)) }; foreach (var q in p) o.p.Add(q + Slant(d, q)); o.cut.AddRange(cut); o.t.AddRange(t); return o; }

        // open edges: from, to, the way out of the piece
        public List<(int a, int b)> Border()
        {
            var seen = new HashSet<long>(); var o = new List<(int, int)>();
            for (int i = 0; i < t.Count; i++) seen.Add(Key(t[i], t[i % 3 == 2 ? i - 2 : i + 1]));
            for (int i = 0; i < t.Count; i++) { int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1]; if (!seen.Contains(Key(b, a))) o.Add((a, b)); }
            return o;
        }

        public void EmitBack(MeshBuilder mb, int sub, float depth)
        {
            if (t.Count == 0) return;
            var ix = new int[p.Count]; for (int i = 0; i < ix.Length; i++) { var n = Normal(i); var q = p[i] - n * depth; ix[i] = mb.Add(q, -n, new Vector2(q.x + q.z, q.y + q.z)); }
            for (int i = 0; i < t.Count; i += 3) mb.Tri(sub, ix[t[i]], ix[t[i + 2]], ix[t[i + 1]]);
        }

        // ---------------------------------------------------------------- thinning
        // Takes out vertices the shape does not need: the surface may move by `tol`, neighbouring
        // normals may differ by `bend` degrees. Cut edges keep their line; the ones in `keep` (shared
        // with a neighbouring piece without a gap) stay as they are, so no cracks open.
        public void Thin(float tol, float bend, float longest, ulong keep, float lineTol = 0.00015f)
        {
            int N = p.Count; if (t.Count == 0) return;
            var nn = new Vector3[N]; var f = field; var pp = p.ToArray(); System.Threading.Tasks.Parallel.For(0, N, i => nn[i] = Field.Grad(f, pp[i]).normalized);
            float cos = Mathf.Cos(bend * Mathf.Deg2Rad), cosFace = Mathf.Cos(Mathf.Min(70f, bend * 1.6f) * Mathf.Deg2Rad);
            var tri = t.ToArray(); var dead = new bool[tri.Length / 3]; var at = new List<int>[N]; for (int i = 0; i < N; i++) at[i] = new List<int>(8);
            for (int i = 0; i < tri.Length; i++) at[tri[i]].Add(i / 3);
            var ring = new List<int>(); var count = new List<int>();
            void Ring(int i) { ring.Clear(); count.Clear(); foreach (int k in at[i]) for (int c = 0; c < 3; c++) { int q = tri[k * 3 + c]; if (q == i) continue; int w = ring.IndexOf(q); if (w < 0) { ring.Add(q); count.Add(1); } else count[w]++; } }
            var order = new List<(float d, int j)>(); var near = new HashSet<int>();
            bool Try(int i, int j, bool border)
            {
                if ((pp[i] - pp[j]).sqrMagnitude < 1e-14f) { } else if (Vector3.Dot(nn[i], nn[j]) < cos) return false;
                int shared = 0; near.Clear(); foreach (int k in at[j]) for (int c = 0; c < 3; c++) near.Add(tri[k * 3 + c]); foreach (int q in ring) if (q != j && near.Contains(q)) shared++;
                if (shared != (border ? 1 : 2)) return false;
                foreach (int k in at[i])
                {
                    int a = tri[k * 3], b = tri[k * 3 + 1], c = tri[k * 3 + 2]; if (a == j || b == j || c == j) continue;
                    if (a == i) a = j; else if (b == i) b = j; else c = j;
                    Vector3 A = pp[a], B = pp[b], C = pp[c], x = Vector3.Cross(B - A, C - A); float l = Mathf.Max((B - A).sqrMagnitude, Mathf.Max((C - B).sqrMagnitude, (A - C).sqrMagnitude)), m = x.magnitude;
                    if (l > longest * longest || m < l * 0.07f) return false; x /= m;
                    if (Vector3.Dot(x, nn[a]) < cosFace || Vector3.Dot(x, nn[b]) < cosFace || Vector3.Dot(x, nn[c]) < cosFace) return false;
                    if (Vector3.Dot(nn[a], nn[b]) < cos || Vector3.Dot(nn[b], nn[c]) < cos || Vector3.Dot(nn[c], nn[a]) < cos) return false;
                    if (Mathf.Abs(Vector3.Dot(nn[a] - nn[b], A - B)) > tol * 8f || Mathf.Abs(Vector3.Dot(nn[b] - nn[c], B - C)) > tol * 8f || Mathf.Abs(Vector3.Dot(nn[c] - nn[a], C - A)) > tol * 8f) return false;
                    if (Mathf.Abs(Vector3.Dot(pp[i] - A, x)) > tol * 2f) return false;
                }
                return true;
            }
            for (int pass = 0; pass < 14; pass++)
            {
                int gone = 0; var hold = new bool[N];
                for (int i = 0; i < N; i++)
                {
                    if (at[i].Count == 0 || hold[i]) continue; Ring(i); int edges = 0; for (int k = 0; k < count.Count; k++) if (count[k] == 1) edges++;
                    bool border = edges > 0, line = !border && (cut[i] & keep) != 0; order.Clear();
                    if (border)
                    {
                        if (edges != 2 || (cut[i] & keep) != 0 || cut[i] == 0 || (cut[i] & cut[i] - 1) != 0) continue;
                        int a = -1, b = -1; for (int k = 0; k < count.Count; k++) if (count[k] == 1) { if (a < 0) a = ring[k]; else b = ring[k]; }
                        if ((cut[a] & cut[b] & cut[i]) == 0) continue; var e = pp[b] - pp[a]; float el = e.magnitude; if (el < 1e-7f || Vector3.Cross(e, pp[i] - pp[a]).magnitude > lineTol * el) continue;
                        order.Add(((pp[a] - pp[i]).sqrMagnitude, a)); order.Add(((pp[b] - pp[i]).sqrMagnitude, b));
                    }
                    else if (line)
                    {
                        // on a fold: along it only, and only where it runs straight
                        int a = -1, b = -1, c = 0; foreach (int q in ring) if ((cut[q] & cut[i] & keep) != 0) { c++; if (a < 0) a = q; else b = q; }
                        if (c != 2) continue; var e = pp[b] - pp[a]; float el = e.magnitude; if (el < 1e-7f || Vector3.Cross(e, pp[i] - pp[a]).magnitude > lineTol * 2f * el) continue;
                        order.Add(((pp[a] - pp[i]).sqrMagnitude, a)); order.Add(((pp[b] - pp[i]).sqrMagnitude, b));
                    }
                    else foreach (int q in ring) order.Add(((pp[q] - pp[i]).sqrMagnitude, q));
                    order.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.j.CompareTo(b.j));
                    foreach (var (_, j) in order)
                    {
                        if (!Try(i, j, border)) continue;
                        foreach (int k in at[i])
                        {
                            int o = k * 3; if (tri[o] == j || tri[o + 1] == j || tri[o + 2] == j) { dead[k] = true; for (int c = 0; c < 3; c++) if (tri[o + c] != i) at[tri[o + c]].Remove(k); continue; }
                            for (int c = 0; c < 3; c++) if (tri[o + c] == i) tri[o + c] = j; at[j].Add(k);
                        }
                        at[i].Clear(); foreach (int q in ring) hold[q] = true; gone++; break;
                    }
                }
                if (gone < N / 400 + 1) break;
            }
            // only what is still used
            var map = new int[N]; for (int i = 0; i < N; i++) map[i] = -1; var cc = cut.ToArray(); p.Clear(); cut.Clear(); t = new List<int>();
            for (int k = 0; k < dead.Length; k++) if (!dead[k]) for (int c = 0; c < 3; c++) { int a = tri[k * 3 + c]; if (map[a] < 0) map[a] = Add(pp[a], cc[a]); t.Add(map[a]); }
        }

        // All pieces of a body down to a number of triangles together, for bodies with crisp folds:
        // edges go in the order in which they matter least, measured by the planes that met there
        // (quadric error), so flat panels empty first and folds keep their line. Pieces that touch
        // are one mesh here, so the lines between them move for both sides and nothing opens.
        // `weight`: how much a piece matters; `most`: how far a face may move; `off`: how far a line may.
        // `folds`: cuts whose lines hold like borders do, so that the bevel of a hard fold stays.
        public static void Reduce(IReadOnlyList<Soup> pieces, IReadOnlyList<float> weight, int target, float most, float off, ulong folds = 0)
        {
            var pp = new List<Vector3>(); var tl = new List<int>(); var of = new List<int>(); var weld = new Dictionary<(int, int, int), int>(); var own = new Dictionary<(int, int), ulong>(); const float grid = 20000f;
            for (int s = 0; s < pieces.Count; s++)
            {
                var q = pieces[s]; var ix = new int[q.p.Count];
                for (int i = 0; i < ix.Length; i++) { var v = q.p[i]; var key = (Mathf.RoundToInt(v.x * grid), Mathf.RoundToInt(v.y * grid), Mathf.RoundToInt(v.z * grid)); if (!weld.TryGetValue(key, out ix[i])) { weld[key] = ix[i] = pp.Count; pp.Add(v); } own.TryGetValue((s, ix[i]), out var had); own[(s, ix[i])] = had | q.cut[i]; }
                for (int i = 0; i < q.t.Count; i += 3) { int a = ix[q.t[i]], b = ix[q.t[i + 1]], c = ix[q.t[i + 2]]; if (a == b || b == c || c == a) continue; tl.Add(a); tl.Add(b); tl.Add(c); of.Add(s); }
            }
            int N = pp.Count, T = of.Count, alive = T; var tri = tl.ToArray(); var dead = new bool[T]; var left = new int[pieces.Count]; var at = new List<int>[N]; for (int i = 0; i < N; i++) at[i] = new List<int>(8); for (int k = 0; k < T; k++) { left[of[k]]++; for (int c = 0; c < 3; c++) at[tri[k * 3 + c]].Add(k); }
            var Q = new double[N][]; for (int i = 0; i < N; i++) Q[i] = new double[10];
            void Plane(int i, Vector3 n, float d, double w) { var q = Q[i]; double a = n.x, b = n.y, c = n.z, e = d; q[0] += w * a * a; q[1] += w * a * b; q[2] += w * a * c; q[3] += w * a * e; q[4] += w * b * b; q[5] += w * b * c; q[6] += w * b * e; q[7] += w * c * c; q[8] += w * c * e; q[9] += w * e * e; }
            Vector3 Face(int k) => Vector3.Cross(pp[tri[k * 3 + 1]] - pp[tri[k * 3]], pp[tri[k * 3 + 2]] - pp[tri[k * 3]]);
            // an edge is a line where the mesh ends or another piece begins
            bool Line(int i, int j) { int n = 0, a = -1, b = -1; foreach (int k in at[i]) { int o = k * 3; if (tri[o] != j && tri[o + 1] != j && tri[o + 2] != j) continue; n++; if (a < 0) a = of[k]; else b = of[k]; } return n != 2 || a != b; }
            var ends = new List<int>(); void Ends(int i, HashSet<int> r) { ends.Clear(); foreach (int q in r) if (Line(i, q)) ends.Add(q); }
            for (int k = 0; k < T; k++)
            {
                var n = Face(k); float a = n.magnitude; if (a < 1e-12f) continue; n /= a; float w = weight[of[k]], d = -Vector3.Dot(n, pp[tri[k * 3]]); for (int c = 0; c < 3; c++) Plane(tri[k * 3 + c], n, d, a * w);
                for (int c = 0; c < 3; c++) { int i = tri[k * 3 + c], j = tri[k * 3 + (c + 1) % 3]; bool line = Line(i, j), fold = !line && folds != 0 && (own[(of[k], i)] & own[(of[k], j)] & folds) != 0; if (!line && !fold) continue; var e = pp[j] - pp[i]; var m = Vector3.Cross(n, e).normalized; float g = -Vector3.Dot(m, pp[i]); double u = e.sqrMagnitude * (fold ? 0.6 : 2.0) * w; Plane(i, m, g, u); Plane(j, m, g, u); }
            }
            double Err(double[] q, double[] r, Vector3 v) { double x = v.x, y = v.y, z = v.z, e = 0; for (int s = 0; s < 2; s++) { var h = s == 0 ? q : r; e += h[0] * x * x + 2 * h[1] * x * y + 2 * h[2] * x * z + 2 * h[3] * x + h[4] * y * y + 2 * h[5] * y * z + 2 * h[6] * y + h[7] * z * z + 2 * h[8] * z + h[9]; } return e; }
            var stamp = new int[N]; var heap = new SortedSet<(double e, int i, int j, int si, int sj)>(); var ring = new HashSet<int>(); var other = new HashSet<int>(); var third = new HashSet<int>();
            void Ring(int i, HashSet<int> r) { r.Clear(); foreach (int k in at[i]) for (int c = 0; c < 3; c++) if (tri[k * 3 + c] != i) r.Add(tri[k * 3 + c]); }
            void Offer(int i, int j) => heap.Add((Err(Q[i], Q[j], pp[j]) + 1e-7 * (pp[i] - pp[j]).sqrMagnitude, i, j, stamp[i], stamp[j]));
            for (int i = 0; i < N; i++) { Ring(i, ring); foreach (int j in ring) Offer(i, j); }
            while (alive > target && heap.Count > 0)
            {
                var h = heap.Min; heap.Remove(h); int i = h.i, j = h.j; if (stamp[i] != h.si || stamp[j] != h.sj || at[i].Count == 0) continue;
                Ring(i, ring); if (!ring.Contains(j)) continue; Ends(i, ring); int on = 0; foreach (int k in at[i]) { int o = k * 3; if (tri[o] == j || tri[o + 1] == j || tri[o + 2] == j) on++; }
                if (ends.Count > 0) { if (ends.Count != 2 || (ends[0] != j && ends[1] != j)) continue; Vector3 a = pp[ends[0]], e = pp[ends[1]] - a; float l = e.magnitude; if (l < 1e-7f || Vector3.Cross(e, pp[i] - a).magnitude > off * l) continue; }
                Ring(j, other); int shared = 0; foreach (int q in ring) if (other.Contains(q)) shared++; if (shared != on || on > 2) continue; bool ok = true;
                foreach (int k in at[i])
                {
                    int a = tri[k * 3], b = tri[k * 3 + 1], c = tri[k * 3 + 2]; if (!own.ContainsKey((of[k], j))) { ok = false; break; } if (a == j || b == j || c == j) { if (left[of[k]] <= 2) { ok = false; break; } continue; } var was = Face(k); if (a == i) a = j; else if (b == i) b = j; else c = j;
                    var now = Vector3.Cross(pp[b] - pp[a], pp[c] - pp[a]); float m = now.magnitude, l = Mathf.Max((pp[b] - pp[a]).sqrMagnitude, Mathf.Max((pp[c] - pp[b]).sqrMagnitude, (pp[a] - pp[c]).sqrMagnitude));
                    if (m < l * 0.02f || Vector3.Dot(now, was) < 0.35f * m * was.magnitude || Mathf.Abs(Vector3.Dot(pp[i] - pp[a], now)) > most * m) { ok = false; break; }
                }
                if (!ok) continue;
                foreach (int k in at[i])
                {
                    int o = k * 3; if (tri[o] == j || tri[o + 1] == j || tri[o + 2] == j) { dead[k] = true; alive--; left[of[k]]--; for (int c = 0; c < 3; c++) if (tri[o + c] != i) at[tri[o + c]].Remove(k); continue; }
                    for (int c = 0; c < 3; c++) if (tri[o + c] == i) tri[o + c] = j; at[j].Add(k);
                }
                at[i].Clear(); for (int c = 0; c < 10; c++) Q[j][c] += Q[i][c]; stamp[i]++; stamp[j]++; Ring(j, ring); foreach (int q in ring) { Offer(j, q); Offer(q, j); if (Line(j, q)) { Ring(q, third); foreach (int r in third) if (r != j) Offer(q, r); } }
            }
            for (int s = 0; s < pieces.Count; s++) { var q = pieces[s]; q.p.Clear(); q.cut.Clear(); q.t = new List<int>(); }
            var maps = new Dictionary<(int, int), int>(); for (int k = 0; k < T; k++) if (!dead[k]) for (int c = 0; c < 3; c++) { int a = tri[k * 3 + c], s = of[k]; if (!maps.TryGetValue((s, a), out int v)) maps[(s, a)] = v = pieces[s].Add(pp[a], own[(s, a)]); pieces[s].t.Add(v); }
        }
        // Writes a coarse piece with crisp folds: a corner takes the normal of the surface where that
        // suits its face, and the mean of the faces that lie the same way where it does not.
        public void EmitCrisp(MeshBuilder mb, int sub, Func<Vector3, Vector3, Vector2> uv, float angle)
        {
            if (t.Count == 0) return; var f = field; var pp = p.ToArray(); var nn = new Vector3[pp.Length]; System.Threading.Tasks.Parallel.For(0, pp.Length, i => nn[i] = Field.Grad(f, pp[i]).normalized);
            var face = new Vector3[t.Count / 3]; var at = new List<int>[pp.Length]; for (int i = 0; i < pp.Length; i++) at[i] = new List<int>(6); for (int k = 0; k < face.Length; k++) { face[k] = Vector3.Cross(pp[t[k * 3 + 1]] - pp[t[k * 3]], pp[t[k * 3 + 2]] - pp[t[k * 3]]); for (int c = 0; c < 3; c++) at[t[k * 3 + c]].Add(k); }
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad), join = Mathf.Cos(angle * 1.5f * Mathf.Deg2Rad); var made = new Dictionary<(int, int, int, int), int>();
            int Corner(int i, int k)
            {
                var n = face[k].normalized; if (Vector3.Dot(n, nn[i]) >= cos) n = nn[i]; else { var s = Vector3.zero; foreach (int q in at[i]) if (Vector3.Dot(face[q].normalized, n) > join) s += face[q]; n = s.normalized; }
                var key = (i, Mathf.RoundToInt(n.x * 40f), Mathf.RoundToInt(n.y * 40f), Mathf.RoundToInt(n.z * 40f)); if (!made.TryGetValue(key, out int v)) made[key] = v = mb.Add(pp[i], n, uv(pp[i], nn[i])); return v;
            }
            for (int k = 0; k < face.Length; k++) mb.Tri(sub, Corner(t[k * 3], k), Corner(t[k * 3 + 1], k), Corner(t[k * 3 + 2], k));
        }

        // ---------------------------------------------------------------- into a mesh
        // Writes the piece. edge > 0 folds its cut edges inward by that depth over a small rounding.
        public void Emit(MeshBuilder mb, int sub, Func<Vector3, Vector3, Vector2> uv, float edge = 0f, float round = 0.0014f, int steps = 2, ulong noFold = 0, Matrix4x4? at = null, int edgeSub = -1, Func<ulong, Vector3> sink = null, Func<ulong, int> wallSub = null, float inside = 0f)
        {
            if (t.Count == 0) return;
            var m = at ?? Matrix4x4.identity; var nn = new Vector3[p.Count]; var f = field; var pp = p.ToArray();
            System.Threading.Tasks.Parallel.For(0, pp.Length, i => nn[i] = Field.Grad(f, pp[i]).normalized);
            int A(Vector3 q, Vector3 n, Vector2 u) => mb.Add(m.MultiplyPoint3x4(q), n, u);
            var ix = new int[pp.Length]; for (int i = 0; i < pp.Length; i++) ix[i] = A(pp[i], nn[i], uv(pp[i], nn[i]));
            if (inside <= 0f) for (int i = 0; i < t.Count; i += 3) mb.Tri(sub, ix[t[i]], ix[t[i + 1]], ix[t[i + 2]]);
            else
            {
                // hard folds: each corner of a face takes the normal a little way inside that face, unless the surface is smooth there
                var made = new Dictionary<(int, int, int, int), int>(); var cn = new Vector3[t.Count]; System.Threading.Tasks.Parallel.For(0, t.Count, c => { int k = c / 3 * 3; var q = pp[t[c]]; var d = (pp[t[k]] + pp[t[k + 1]] + pp[t[k + 2]]) / 3f - q; float l = d.magnitude; cn[c] = l < 1e-6f ? nn[t[c]] : Field.Grad(f, q + d * (Mathf.Min(inside, l * 0.6f) / l)).normalized; });
                int At(int c) { int i = t[c]; if (Vector3.Dot(cn[c], nn[i]) > 0.9962f) return ix[i]; var key = (i, Mathf.RoundToInt(cn[c].x * 50f), Mathf.RoundToInt(cn[c].y * 50f), Mathf.RoundToInt(cn[c].z * 50f)); if (!made.TryGetValue(key, out int v)) made[key] = v = A(pp[i], cn[c], uv(pp[i], cn[c])); return v; }
                for (int i = 0; i < t.Count; i += 3) mb.Tri(sub, At(i), At(i + 1), At(i + 2));
            }
            if (edge <= 0f) return;
            var side = new Dictionary<int, Vector3>(); var list = new List<(int a, int b)>();
            foreach (var (a, b) in Border())
            {
                if ((cut[a] & cut[b] & ~noFold) == 0) continue;
                var d = Vector3.Cross((nn[a] + nn[b]) * 0.5f, pp[b] - pp[a]).normalized * -1f; // away from the piece
                side.TryGetValue(a, out var sa); side[a] = sa + d; side.TryGetValue(b, out var sb); side[b] = sb + d; list.Add((a, b));
            }
            int es = edgeSub >= 0 ? edgeSub : sub; var rows = new Dictionary<int, int[]>();
            int[] Row(int i)
            {
                if (rows.TryGetValue(i, out var r)) return r;
                Vector3 n = nn[i], o = side[i]; o = (o - n * Vector3.Dot(o, n)).normalized; var u = uv(pp[i], n); r = new int[steps + 2];
                for (int k = 0; k <= steps; k++) { float th = steps == 0 ? Mathf.PI / 2 : k / (float)steps * Mathf.PI / 2, s = Mathf.Sin(th), c = Mathf.Cos(th); r[k] = A(pp[i] + o * (round * s) - n * (round * (1f - c)), n * c + o * s, u); }
                var into = sink != null ? sink(cut[i]) : default; if (into != default) into = Slant(into, pp[i]) * 1.02f; else into = n * -edge; r[steps + 1] = A(pp[i] + o * round + into, o, u);
                return rows[i] = r;
            }
            foreach (var (a, b) in list) { int[] ra = Row(a), rb = Row(b); int ws = wallSub != null ? wallSub(cut[a] & cut[b]) : -1; if (ws < 0) ws = es; for (int k = 0; k <= steps; k++) { int u = k == steps ? ws : es; mb.Tri(u, ra[k], ra[k + 1], rb[k + 1]); mb.Tri(u, ra[k], rb[k + 1], rb[k]); } }
        }
    }
}
