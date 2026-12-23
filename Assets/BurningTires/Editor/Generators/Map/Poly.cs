using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Polygons on the ground (x, z), counter-clockwise: triangles, insets and cuts.
    public static class Poly
    {
        public static float Area(IList<Vector2> p) { float a = 0f; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y; return a * 0.5f; }
        public static Vector2 Centre(IList<Vector2> p)
        {
            var c = Vector2.zero; float s = 0f; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) { float k = p[j].x * p[i].y - p[i].x * p[j].y; c += (p[j] + p[i]) * k; s += k; }
            if (Mathf.Abs(s) > 1e-3f) return c / (3f * s); c = Vector2.zero; foreach (var q in p) c += q; return c / p.Count;
        }
        public static bool Inside(IList<Vector2> p, Vector2 q) { bool o = false; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) if (p[i].y > q.y != p[j].y > q.y && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) o = !o; return o; }
        public static float Dist(IList<Vector2> p, Vector2 q)
        {
            float b = float.MaxValue; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) { var d = p[i] - p[j]; float t = Mathf.Clamp01(Vector2.Dot(q - p[j], d) / Mathf.Max(1e-8f, d.sqrMagnitude)); b = Mathf.Min(b, (p[j] + d * t - q).sqrMagnitude); }
            return Mathf.Sqrt(b);
        }

        // ear clipping; indices into p, counter-clockwise
        public static List<int> Triangles(IList<Vector2> p)
        {
            var o = new List<int>(); var l = new List<int>(); for (int i = 0; i < p.Count; i++) l.Add(i);
            float C(int a, int b, int c) => (p[b].x - p[a].x) * (p[c].y - p[a].y) - (p[b].y - p[a].y) * (p[c].x - p[a].x);
            int guard = p.Count * p.Count + 10, at = 0;
            while (l.Count > 3 && guard-- > 0)
            {
                // the roundest ear of the next few, so long thin triangles stay rare
                int best = -1; float bq = -1f; int tried = 0;
                for (int k = 0; k < l.Count && tried < 6; k++)
                {
                    int i = (at + k) % l.Count, a = l[(i - 1 + l.Count) % l.Count], b = l[i], c = l[(i + 1) % l.Count]; float ar = C(a, b, c); if (ar <= 1e-7f) { if (ar > -1e-7f) { best = i; bq = 9f; break; } continue; }
                    bool ear = true; foreach (int q in l) { if (q == a || q == b || q == c) continue; if (C(a, b, q) >= 0f && C(b, c, q) >= 0f && C(c, a, q) >= 0f && (p[q] - p[a]).sqrMagnitude > 1e-8f && (p[q] - p[c]).sqrMagnitude > 1e-8f) { ear = false; break; } } if (!ear) continue;
                    tried++; float qn = ar / Mathf.Max(1e-6f, (p[a] - p[b]).sqrMagnitude + (p[b] - p[c]).sqrMagnitude + (p[c] - p[a]).sqrMagnitude); if (qn > bq) { bq = qn; best = i; }
                }
                if (best < 0) break;
                if (bq < 8f) { o.Add(l[(best - 1 + l.Count) % l.Count]); o.Add(l[best]); o.Add(l[(best + 1) % l.Count]); }
                l.RemoveAt(best); at = l.Count > 0 ? best % l.Count : 0;
            }
            if (l.Count == 3) o.AddRange(l); return o;
        }

        // moved inwards by d; null when nothing is left
        public static List<Vector2> Inset(IList<Vector2> p, float d)
        {
            var o = new List<Vector2>(); int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i - 1 + n) % n], b = p[i], c = p[(i + 1) % n], u = (b - a).normalized, v = (c - b).normalized; Vector2 n0 = new Vector2(-u.y, u.x), n1 = new Vector2(-v.y, v.x); float k = 1f + Vector2.Dot(n0, n1);
                if (k < 0.25f) { o.Add(b + n0 * d); o.Add(b + n1 * d); } else o.Add(b + (n0 + n1) / k * d);
            }
            // points that would run past each other have no place on the inner line
            float A0 = Area(p); var m = WorldPlan.Untangle(WorldPlan.Clean(o, 0.2f)); if (m == null || m.Count < 3) return null; float A1 = Area(m); if (A1 < 4f || A1 > A0) return null;
            m.RemoveAll(q => !Inside(p, q) || Dist(p, q) < d * 0.8f); m = m.Count < 3 ? null : WorldPlan.Clean(m, 0.2f); return m == null || m.Count < 3 || Area(m) < 4f ? null : m;
        }

        // the part of a polygon on the left of the line through o along d
        public static List<Vector2> Cut(IList<Vector2> p, Vector2 o, Vector2 d)
        {
            var r = new List<Vector2>(); float S(Vector2 q) => d.x * (q.y - o.y) - d.y * (q.x - o.x);
            for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; float sa = S(a), sb = S(b); if (sa >= 0f) r.Add(a); if (sa >= 0f != sb >= 0f) r.Add(Vector2.Lerp(a, b, sa / (sa - sb))); }
            return WorldPlan.Clean(r, 0.15f);
        }

        // splits land into lots of about the wanted area, across the longer side each time
        public static void Split(List<Vector2> p, float area, float minSide, BurningTires.World.Rng r, List<List<Vector2>> o, int depth = 0)
        {
            float a = Area(p); if (p.Count < 3 || a < 20f) return;
            var dir = Vector2.right; float best = 0f; for (int i = 0; i < p.Count; i++) { var e = p[(i + 1) % p.Count] - p[i]; if (e.sqrMagnitude > best) { best = e.sqrMagnitude; dir = e.normalized; } }
            var nor = new Vector2(-dir.y, dir.x); float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f; foreach (var q in p) { float u = Vector2.Dot(q, dir), v = Vector2.Dot(q, nor); u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); v0 = Mathf.Min(v0, v); v1 = Mathf.Max(v1, v); }
            float L = u1 - u0, H = v1 - v0; if (a < area * r.Range(1f, 1.7f) || Mathf.Max(L, H) < minSide * 2f || depth > 9) { o.Add(p); return; }
            float k = r.Range(0.4f, 0.6f); Vector2 at, d2; if (L >= H) { at = dir * Mathf.Lerp(u0, u1, k); d2 = nor; } else { at = nor * Mathf.Lerp(v0, v1, k); d2 = dir; }
            Split(Cut(p, at, d2), area, minSide, r, o, depth + 1); Split(Cut(p, at, -d2), area, minSide, r, o, depth + 1);
        }

        // a flat face; uv in world metres / tile
        public static void Fill(MeshBuilder mb, int sub, IList<Vector2> p, float y, float tile, bool up = true)
        {
            int f = mb.v.Count; var n = up ? Vector3.up : Vector3.down; foreach (var q in p) mb.Add(new Vector3(q.x, y, q.y), n, q / tile);
            var t = Triangles(p); for (int i = 0; i < t.Count; i += 3) mb.TriN(sub, f + t[i], f + t[i + 1], f + t[i + 2]);
        }
        // a vertical band around a polygon, facing out (or in)
        public static void Band(MeshBuilder mb, int sub, IList<Vector2> p, float y0, float y1, float tile = 1f, bool outward = true)
        {
            float run = 0f; int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                var a = p[i]; var b = p[(i + 1) % n]; float len = (b - a).magnitude; if (len < 0.01f) continue; Vector2 N(int k) { var q = p[(k + 1) % n] - p[(k - 1 + n) % n]; return new Vector2(q.y, -q.x).normalized * (outward ? 1f : -1f); }
                var na = N(i); var nb = N((i + 1) % n); int q0 = mb.Add(new Vector3(a.x, y0, a.y), new Vector3(na.x, 0, na.y), new Vector2(run / tile, y0 / tile)); mb.Add(new Vector3(a.x, y1, a.y), new Vector3(na.x, 0, na.y), new Vector2(run / tile, y1 / tile));
                mb.Add(new Vector3(b.x, y1, b.y), new Vector3(nb.x, 0, nb.y), new Vector2((run + len) / tile, y1 / tile)); mb.Add(new Vector3(b.x, y0, b.y), new Vector3(nb.x, 0, nb.y), new Vector2((run + len) / tile, y0 / tile)); mb.QuadN(sub, q0, q0 + 1, q0 + 2, q0 + 3); run += len;
            }
        }
    }
}
