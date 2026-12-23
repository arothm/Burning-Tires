using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // Accumulates vertices and per-submesh triangles. Grids and lathes get smooth normals from
    // their own topology (art direction: low-poly silhouettes, never visible facets).
    public class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color> col = new List<Color>();
        readonly List<List<int>> subs = new List<List<int>>();

        public MeshBuilder(int submeshes = 1) { for (int i = 0; i < submeshes; i++) subs.Add(new List<int>()); }

        public Color tint = Color.white;     // colour of the vertices added next
        public bool packColours;             // store colours as 8-bit (city meshes)

        public int Add(Vector3 p, Vector3 normal, Vector2 t) { v.Add(p); n.Add(normal); uv.Add(t); col.Add(tint); return v.Count - 1; }
        public int Add(Vector3 p, Vector3 normal, Vector2 t, Color c) { v.Add(p); n.Add(normal); uv.Add(t); col.Add(c); return v.Count - 1; }

        public void Tri(int sub, int a, int b, int c) { var l = subs[sub]; l.Add(a); l.Add(b); l.Add(c); }
        public void Quad(int sub, int a, int b, int c, int d) { Tri(sub, a, b, c); Tri(sub, a, c, d); }

        // A flat quad with its own vertices (p0..p3 counter-clockwise seen from the front in Unity = clockwise winding)
        public void FlatQuad(int sub, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3)
        {
            Vector3 nn = Vector3.Cross(p1 - p0, p3 - p0).normalized;
            int a = Add(p0, nn, uv0), b = Add(p1, nn, uv1), c = Add(p2, nn, uv2), d = Add(p3, nn, uv3);
            Quad(sub, a, b, c, d);
        }

        // Axis-aligned box (optionally with UVs scaled in metres), outward faces.
        public void Box(int sub, Vector3 center, Vector3 size, float uvScale = 1f, Quaternion? rot = null)
        {
            var r = rot ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + r * new Vector3(x * h.x, y * h.y, z * h.z);
            // corners listed a (0,0), b (0,h), c (w,h), d (w,0); emitted reversed so the face points outward
            void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float w, float hh) =>
                FlatQuad(sub, a, d, c, b, new Vector2(0, 0), new Vector2(w * uvScale, 0), new Vector2(w * uvScale, hh * uvScale), new Vector2(0, hh * uvScale));
            F(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), size.x, size.y);   // +z
            F(P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, -1), size.x, size.y); // -z
            F(P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), P(1, -1, -1), size.z, size.y);   // +x
            F(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), size.z, size.y); // -x
            F(P(-1, 1, 1), P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), size.x, size.z);   // +y
            F(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), size.x, size.z); // -y
        }

        // A grid of rows x cols points (row-major), quads between them, smooth normals from the grid.
        // closedCols wraps the columns (lathes). flip reverses the winding.
        public void Grid(int sub, Vector3[,] pts, Vector2[,] uvs, bool closedCols = false, bool flip = false, int[,] subPerQuad = null)
        {
            int rows = pts.GetLength(0), cols = pts.GetLength(1);
            var normals = GridNormals(pts, closedCols, flip);
            var idx = new int[rows, cols];
            for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) idx[i, j] = -1;
            // per-material vertex sets so seams between materials keep the shared smooth normal
            var cache = new Dictionary<(int, int, int), int>();
            int V(int s, int i, int j)
            {
                if (!cache.TryGetValue((s, i, j), out int k)) { k = Add(pts[i, j], normals[i, j], uvs[i, j]); cache[(s, i, j)] = k; }
                return k;
            }
            int qc = closedCols ? cols : cols - 1;
            for (int i = 0; i < rows - 1; i++)
                for (int j = 0; j < qc; j++)
                {
                    int j1 = (j + 1) % cols;
                    int s = subPerQuad != null ? subPerQuad[i, j] : sub;
                    if (s < 0) continue;
                    int a = V(s, i, j), b = V(s, i + 1, j), c = V(s, i + 1, j1), d = V(s, i, j1);
                    if (flip) Quad(s, a, d, c, b); else Quad(s, a, b, c, d);
                }
        }

        public static Vector3[,] GridNormals(Vector3[,] p, bool closed, bool flip)
        {
            int rows = p.GetLength(0), cols = p.GetLength(1);
            var nn = new Vector3[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(rows - 1, i + 1);
                    int j0 = closed ? (j - 1 + cols) % cols : Mathf.Max(0, j - 1);
                    int j1 = closed ? (j + 1) % cols : Mathf.Min(cols - 1, j + 1);
                    Vector3 du = p[i1, j] - p[i0, j], dv = p[i, j1] - p[i, j0];
                    Vector3 c = Vector3.Cross(du, dv);
                    if (c.sqrMagnitude < 1e-12f) c = Vector3.up;
                    nn[i, j] = (flip ? -c : c).normalized;
                }
            return nn;
        }

        // Surface of revolution around the local X axis (wheels): profile points (radius, x).
        public void Lathe(int sub, Vector2[] profile, int segments, Vector3 center, bool flip = false, float uvAround = 1f, float[] vCoords = null)
        {
            var pts = new Vector3[profile.Length, segments];
            var uvs = new Vector2[profile.Length, segments];
            float len = 0f;
            for (int i = 0; i < profile.Length; i++)
            {
                if (i > 0) len += Vector2.Distance(profile[i], profile[i - 1]);
                for (int j = 0; j < segments; j++)
                {
                    float a = j / (float)segments * Mathf.PI * 2f;
                    pts[i, j] = center + new Vector3(profile[i].y, Mathf.Cos(a) * profile[i].x, Mathf.Sin(a) * profile[i].x);
                    uvs[i, j] = new Vector2(j / (float)segments * uvAround, vCoords != null ? vCoords[i] : len);
                }
            }
            Grid(sub, pts, uvs, true, flip);
        }

        // ---------------------------------------------------------------- shapes for car parts
        // Each helper writes outward normals; TriN orients a triangle to agree with its normals.
        public void TriN(int sub, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) >= 0f) Tri(sub, a, b, c); else Tri(sub, a, c, b);
        }
        public void QuadN(int sub, int a, int b, int c, int d) { TriN(sub, a, b, c); TriN(sub, a, c, d); }

        // A surface patch fn(a, b) for a,b in [0,1] (nu x nv quads), smooth normals turned toward
        // `desired`, pushed out along the normal by `offset` so it sits on the paint.
        // uvRect maps (a, b) into a rectangle of the texture (x0, y0, x1, y1).
        public void Patch(int sub, System.Func<float, float, Vector3> fn, int nu, int nv, Vector3 desired, float offset = 0.004f, Vector4? uvRect = null)
        {
            var r = uvRect ?? new Vector4(0, 0, 1, 1);
            var pts = new Vector3[nv + 1, nu + 1];
            var uvs = new Vector2[nv + 1, nu + 1];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float a = i / (float)nu, b = j / (float)nv;
                    pts[j, i] = fn(a, b);
                    uvs[j, i] = new Vector2(Mathf.Lerp(r.x, r.z, a), Mathf.Lerp(r.y, r.w, b));
                }
            var nn = GridNormals(pts, false, false);
            Vector3 avg = Vector3.zero;
            foreach (var x in nn) avg += x;
            bool flip = Vector3.Dot(avg, desired) < 0f;
            if (offset != 0f)
                for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) pts[j, i] += (flip ? -nn[j, i] : nn[j, i]) * offset;
            Grid(sub, pts, uvs, false, flip);
        }

        // Open tube along a polyline (Catmull-Rom smoothed by `subdiv`), smooth normals.
        public void Tube(int sub, IList<Vector3> path, float radius, int sides, int subdiv = 3, Vector2? uvAt = null)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 p0 = path[Mathf.Max(0, i - 1)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(path.Count - 1, i + 2)];
                for (int s = 0; s < subdiv; s++)
                {
                    float t = s / (float)subdiv, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            pts.Add(path[path.Count - 1]);
            int R = pts.Count;
            var grid = new Vector3[R, sides];
            var uvs = new Vector2[R, sides];
            Vector3 prevN = Vector3.zero;
            for (int i = 0; i < R; i++)
            {
                Vector3 t = (pts[Mathf.Min(R - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                Vector3 nrm = i == 0 ? Vector3.Cross(t, Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                                     : Vector3.ProjectOnPlane(prevN, t).normalized;
                prevN = nrm;
                Vector3 bin = Vector3.Cross(t, nrm);
                for (int k = 0; k < sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2f;
                    grid[i, k] = pts[i] + (nrm * Mathf.Cos(a) + bin * Mathf.Sin(a)) * radius;
                    uvs[i, k] = uvAt ?? new Vector2(i / (float)(R - 1), k / (float)sides);
                }
            }
            int baseIdx = v.Count;
            Grid(sub, grid, uvs, true, false);
            // orient outward: compare the first emitted normal with the radial direction
            if (v.Count > baseIdx && Vector3.Dot(n[baseIdx], v[baseIdx] - pts[0]) < 0f) FlipFrom(baseIdx, sub);
        }

        // Reverse the winding of triangles in `sub` that use vertices added since `from`.
        public void ReverseTrianglesFrom(int sub, int from)
        {
            var l = subs[sub];
            for (int t = 0; t < l.Count; t += 3)
                if (l[t] >= from) { int tmp = l[t + 1]; l[t + 1] = l[t + 2]; l[t + 2] = tmp; }
        }

        // Flip normals of vertices added since `from` and the winding of triangles that use them.
        public void FlipFrom(int from, int sub)
        {
            for (int i = from; i < n.Count; i++) n[i] = -n[i];
            var l = subs[sub];
            for (int t = 0; t < l.Count; t += 3)
                if (l[t] >= from) { int tmp = l[t + 1]; l[t + 1] = l[t + 2]; l[t + 2] = tmp; }
        }

        // Cylinder (or cone) between a and b; caps optional; inward = the inside surface faces out.
        public void Cylinder(int sub, Vector3 a, Vector3 b, float ra, float rb, int segs, bool capA = true, bool capB = true, bool inward = false, Vector2? uvAt = null)
        {
            Vector3 ax = (b - a).normalized;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.9f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(ax, u);
            float slope = (ra - rb) / Mathf.Max(1e-4f, (b - a).magnitude);
            for (int k = 0; k <= segs; k++)
            {
                float t = k / (float)segs * Mathf.PI * 2f;
                Vector3 radial = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                Vector3 nn = (radial + ax * slope).normalized * (inward ? -1f : 1f);
                var uvk = uvAt ?? new Vector2(k / (float)segs, 0);
                Add(a + radial * ra, nn, uvk); Add(b + radial * rb, nn, uvAt ?? new Vector2(k / (float)segs, 1));
            }
            int s0 = v.Count - (segs + 1) * 2;
            for (int k = 0; k < segs; k++) { int i0 = s0 + k * 2; QuadN(sub, i0, i0 + 2, i0 + 3, i0 + 1); }
            if (capA) Disc(sub, a, -ax * (inward ? -1f : 1f), ra, segs, uvAt);
            if (capB) Disc(sub, b, ax * (inward ? -1f : 1f), rb, segs, uvAt);
        }

        public void Disc(int sub, Vector3 c, Vector3 normal, float r, int segs, Vector2? uvAt = null, float rInner = 0f)
        {
            normal = normal.normalized;
            Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(normal, u);
            int ci = rInner > 0f ? -1 : Add(c, normal, uvAt ?? new Vector2(0.5f, 0.5f));
            int first = v.Count;
            for (int k = 0; k <= segs; k++)
            {
                float t = k / (float)segs * Mathf.PI * 2f;
                Vector3 d = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                Add(c + d * r, normal, uvAt ?? new Vector2(0.5f + Mathf.Cos(t) * 0.5f, 0.5f + Mathf.Sin(t) * 0.5f));
                if (rInner > 0f) Add(c + d * rInner, normal, uvAt ?? new Vector2(0.5f + Mathf.Cos(t) * 0.5f * rInner / r, 0.5f + Mathf.Sin(t) * 0.5f * rInner / r));
            }
            for (int k = 0; k < segs; k++)
            {
                if (rInner > 0f) { int i0 = first + k * 2; QuadN(sub, i0, i0 + 2, i0 + 3, i0 + 1); }
                else TriN(sub, ci, first + k, first + k + 1);
            }
        }

        // Extrude a closed 2D outline (x, y) along local z by depth, then transform by m.
        // smoothSides keeps one normal per outline point (airfoils); caps are fans from the centroid.
        public void Extrude(int sub, IList<Vector2> outline, float depth, Matrix4x4 m, bool smoothSides = true, bool capFront = true, bool capBack = true, Vector2? uvAt = null)
        {
            int N = outline.Count;
            Vector2 cen = Vector2.zero; foreach (var p in outline) cen += p; cen /= N;
            float area = 0f; for (int i = 0; i < N; i++) { var p = outline[i]; var q = outline[(i + 1) % N]; area += p.x * q.y - q.x * p.y; }
            float ccw = Mathf.Sign(area);
            Vector3 T(Vector3 p) => m.MultiplyPoint3x4(p);
            Vector3 TN(Vector3 d) => m.MultiplyVector(d).normalized;
            Vector2 OutN(int i)
            {
                Vector2 e = outline[(i + 1) % N] - outline[i];
                return new Vector2(e.y, -e.x).normalized * ccw;
            }
            for (int i = 0; i < N; i++)
            {
                int i1 = (i + 1) % N;
                Vector2 n0 = smoothSides ? (OutN((i - 1 + N) % N) + OutN(i)).normalized : OutN(i);
                Vector2 n1 = smoothSides ? (OutN(i) + OutN(i1)).normalized : OutN(i);
                var p0 = outline[i]; var p1 = outline[i1];
                int a = Add(T(new Vector3(p0.x, p0.y, 0)), TN(new Vector3(n0.x, n0.y, 0)), uvAt ?? new Vector2(i / (float)N, 0));
                int b = Add(T(new Vector3(p1.x, p1.y, 0)), TN(new Vector3(n1.x, n1.y, 0)), uvAt ?? new Vector2((i + 1) / (float)N, 0));
                int c = Add(T(new Vector3(p1.x, p1.y, depth)), TN(new Vector3(n1.x, n1.y, 0)), uvAt ?? new Vector2((i + 1) / (float)N, 1));
                int d = Add(T(new Vector3(p0.x, p0.y, depth)), TN(new Vector3(n0.x, n0.y, 0)), uvAt ?? new Vector2(i / (float)N, 1));
                QuadN(sub, a, b, c, d);
            }
            for (int side = 0; side < 2; side++)
            {
                if (side == 0 && !capBack || side == 1 && !capFront) continue;
                float z = side == 0 ? 0f : depth;
                Vector3 nn = TN(new Vector3(0, 0, side == 0 ? -1 : 1));
                int ci = Add(T(new Vector3(cen.x, cen.y, z)), nn, uvAt ?? new Vector2(0.5f, 0.5f));
                int first = v.Count;
                for (int i = 0; i < N; i++) Add(T(new Vector3(outline[i].x, outline[i].y, z)), nn, uvAt ?? new Vector2(outline[i].x, outline[i].y));
                for (int i = 0; i < N; i++) TriN(sub, ci, first + i, first + (i + 1) % N);
            }
        }

        // Half ellipsoid (dome) at c, opening toward -axis, radii (rx across, ry up, rz along axis).
        public void Dome(int sub, Vector3 c, Quaternion rot, Vector3 radii, int segs, int rings, Vector2? uvAt = null)
        {
            var pts = new Vector3[rings + 1, segs];
            var uvs = new Vector2[rings + 1, segs];
            for (int i = 0; i <= rings; i++)
            {
                float phi = i / (float)rings * Mathf.PI * 0.5f;
                for (int k = 0; k < segs; k++)
                {
                    float t = k / (float)segs * Mathf.PI * 2f;
                    var local = new Vector3(Mathf.Cos(t) * Mathf.Cos(phi) * radii.x, Mathf.Sin(t) * Mathf.Cos(phi) * radii.y, Mathf.Sin(phi) * radii.z);
                    pts[i, k] = c + rot * local;
                    uvs[i, k] = uvAt ?? new Vector2(k / (float)segs, i / (float)rings);
                }
            }
            int from = v.Count;
            Grid(sub, pts, uvs, true, false);
            if (v.Count > from && Vector3.Dot(n[from], v[from] - c) < 0f) FlipFrom(from, sub);
        }

        // Append another builder's geometry (same submesh layout) under a transform.
        public void Append(MeshBuilder o, Matrix4x4 m)
        {
            int baseIdx = v.Count;
            for (int i = 0; i < o.v.Count; i++) Add(m.MultiplyPoint3x4(o.v[i]), m.MultiplyVector(o.n[i]).normalized, o.uv[i], o.col[i]);
            bool mirror = m.determinant < 0f;
            for (int s = 0; s < o.subs.Count && s < subs.Count; s++)
            {
                var src = o.subs[s];
                for (int t = 0; t < src.Count; t += 3)
                    if (mirror) Tri(s, baseIdx + src[t], baseIdx + src[t + 2], baseIdx + src[t + 1]);
                    else Tri(s, baseIdx + src[t], baseIdx + src[t + 1], baseIdx + src[t + 2]);
            }
        }

        public int Triangles { get { int c = 0; foreach (var s in subs) c += s.Count / 3; return c; } }

        // Bends the mesh through a horizontal warp (y kept): first every edge longer than maxEdge
        // (measured across the ground) is split at its midpoint, the same way in every triangle
        // that shares it, so long flat pieces can follow curves; then each vertex moves through
        // warp and its normal through turnNormal. maxEdge <= 0 moves the vertices only.
        // zone: where the warp does anything (edges elsewhere are left whole)
        public void Bend(float maxEdge, Func<Vector3, Vector3> warp, Func<Vector3, Vector3, Vector3> turnNormal, Func<Vector3, bool> zone = null)
        {
            if (maxEdge > 0) for (int pass = 0; pass < 16 && SplitPass(maxEdge, zone); pass++) { }
            for (int i = 0; i < v.Count; i++) { var p = v[i]; n[i] = turnNormal(p, n[i]); v[i] = warp(p); }
        }

        bool SplitPass(float maxEdge, Func<Vector3, bool> zone)
        {
            float m2 = maxEdge * maxEdge;
            var mids = new Dictionary<long, int>();
            bool any = false;
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mids.TryGetValue(key, out int m)) return m;
                var nn = n[a] + n[b];
                m = Add((v[a] + v[b]) * 0.5f, nn.sqrMagnitude > 1e-8f ? nn.normalized : n[a], (uv[a] + uv[b]) * 0.5f, (col[a] + col[b]) * 0.5f);
                mids[key] = m;
                return m;
            }
            bool Long(int a, int b)
            {
                float dx = v[a].x - v[b].x, dz = v[a].z - v[b].z;
                if (dx * dx + dz * dz <= m2) return false;
                return zone == null || zone(v[a]) || zone(v[b]) || zone((v[a] + v[b]) * 0.5f);
            }
            foreach (var s in subs)
            {
                var o = new List<int>(s.Count * 2);
                void T(int x, int y, int z) { o.Add(x); o.Add(y); o.Add(z); }
                for (int t = 0; t < s.Count; t += 3)
                {
                    int a = s[t], b = s[t + 1], c = s[t + 2];
                    bool ab = Long(a, b), bc = Long(b, c), ca = Long(c, a);
                    if (!ab && !bc && !ca) { T(a, b, c); continue; }
                    any = true;
                    if (ab && bc && ca)
                    {
                        int mab = Mid(a, b), mbc = Mid(b, c), mca = Mid(c, a);
                        T(a, mab, mca); T(mab, b, mbc); T(mca, mbc, c); T(mab, mbc, mca);
                    }
                    else if (ab && bc) { int mab = Mid(a, b), mbc = Mid(b, c); T(mab, b, mbc); T(a, mab, mbc); T(a, mbc, c); }
                    else if (bc && ca) { int mbc = Mid(b, c), mca = Mid(c, a); T(mca, mbc, c); T(a, b, mbc); T(a, mbc, mca); }
                    else if (ca && ab) { int mca = Mid(c, a), mab = Mid(a, b); T(a, mab, mca); T(mab, b, c); T(mab, c, mca); }
                    else if (ab) { int m = Mid(a, b); T(a, m, c); T(m, b, c); }
                    else if (bc) { int m = Mid(b, c); T(a, b, m); T(a, m, c); }
                    else { int m = Mid(c, a); T(a, b, m); T(m, b, c); }
                }
                s.Clear(); s.AddRange(o);
            }
            return any;
        }

        // Takes out triangles without area (the poles of rounded boxes, closed ends) and gives
        // vertices without a normal that of their faces.
        public MeshBuilder Tidy()
        {
            foreach (var s in subs)
            {
                int w = 0; for (int i = 0; i < s.Count; i += 3) { if (Vector3.Cross(v[s[i + 1]] - v[s[i]], v[s[i + 2]] - v[s[i]]).magnitude < 1.2e-10f) continue; s[w] = s[i]; s[w + 1] = s[i + 1]; s[w + 2] = s[i + 2]; w += 3; }
                s.RemoveRange(w, s.Count - w);
                for (int i = 0; i < s.Count; i++) { var q = n[s[i]]; if (q.sqrMagnitude > 0.5f && !float.IsNaN(q.x)) continue; int k = i - i % 3; var x = Vector3.Cross(v[s[k + 1]] - v[s[k]], v[s[k + 2]] - v[s[k]]); n[s[i]] = x / x.magnitude; }
                // slivers in tight corners can come out facing away from their normals
                for (int i = 0; i < s.Count; i += 3) if (Vector3.Dot(Vector3.Cross(v[s[i + 1]] - v[s[i]], v[s[i + 2]] - v[s[i]]), n[s[i]] + n[s[i + 1]] + n[s[i + 2]]) < 0f) (s[i + 1], s[i + 2]) = (s[i + 2], s[i + 1]);
            }
            var map = new int[v.Count]; for (int i = 0; i < map.Length; i++) map[i] = -1; int c = 0; foreach (var s in subs) foreach (int i in s) if (map[i] < 0) map[i] = 0;
            for (int i = 0; i < map.Length; i++) if (map[i] == 0) { map[i] = c; v[c] = v[i]; n[c] = n[i]; uv[c] = uv[i]; col[c] = col[i]; c++; }
            foreach (var l in new System.Collections.IList[] { v, n, uv, col }) while (l.Count > c) l.RemoveAt(l.Count - 1);
            foreach (var s in subs) for (int i = 0; i < s.Count; i++) s[i] = map[s[i]];
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            if (packColours) m.SetColors(col.ConvertAll(c => (Color32)c)); else m.SetColors(col);
            int used = 0;
            foreach (var s in subs) if (s.Count > 0) used++;
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
