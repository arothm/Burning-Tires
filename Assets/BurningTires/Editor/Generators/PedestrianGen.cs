using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // People for the sidewalks: a 13-bone skeleton under one skinned body with a sculpted head, eyes,
    // hair, hands, shoes and clothes with folds. Everything is one mesh and one material: the vertex
    // colour's alpha says what a surface is (Slot) and the Person shader tints it, so each walker is
    // one draw call. Women and men come in a handful of outfits; colours and patterns vary per walker.
    public static class PedestrianGen
    {
        public static readonly string[] BoneNames = { "Hips", "Spine", "Head", "ArmR", "ForearmR", "ArmL", "ForearmL", "ThighR", "ShinR", "FootR", "ThighL", "ShinL", "FootL" };
        static readonly int[] Parents = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 8, 0, 10, 11 };
        public const int Face = 0, Skin = 1, Top = 2, Bottom = 3, Hair = 4, Shoe = 5, Eye = 6, Accent = 7;

        enum Upper { Tee, Hoodie, Jacket, Shirt, Coat, Dress, Blouse }
        enum Lower { Jeans, Chinos, Shorts, Skirt, Slim, None }
        enum Cut { Short, Cropped, Cap, Swept, Long, Bun, Tail, Bald }
        struct Look { public bool woman; public Upper up; public Lower low; public Cut hair; public int bag; }
        static Look L(bool woman, Upper up, Lower low, Cut hair, int bag = 0) => new Look { woman = woman, up = up, low = low, hair = hair, bag = bag };
        static readonly Look[] Looks =
        {
            L(false, Upper.Tee, Lower.Jeans, Cut.Short), L(false, Upper.Hoodie, Lower.Jeans, Cut.Cap, 1), L(false, Upper.Jacket, Lower.Chinos, Cut.Swept), L(false, Upper.Shirt, Lower.Chinos, Cut.Cropped), L(false, Upper.Tee, Lower.Shorts, Cut.Swept, 1), L(false, Upper.Coat, Lower.Chinos, Cut.Short),
            L(true, Upper.Blouse, Lower.Slim, Cut.Long), L(true, Upper.Dress, Lower.None, Cut.Bun), L(true, Upper.Jacket, Lower.Slim, Cut.Tail), L(true, Upper.Coat, Lower.Slim, Cut.Long, 2), L(true, Upper.Tee, Lower.Skirt, Cut.Tail, 2), L(true, Upper.Hoodie, Lower.Slim, Cut.Bun),
        };

        public static Material Mat()
        {
            var m = null as Material; var f = TextureGen.FaceMap(); var c = TextureGen.Cloth(); m = GenAssets.Custom("Person", "BurningTires/Person", f.albedo);
            m.SetTexture("_FaceMap", f.albedo); m.SetTexture("_FaceNormal", f.normal); m.SetTexture("_FaceMask", f.mask); m.SetTexture("_ClothMap", c.albedo); m.SetTexture("_ClothNormal", c.normal); EditorUtility.SetDirty(m); return m;
        }

        public static GameObject[] Prefabs()
        {
            var mat = Mat(); var list = new List<GameObject>();
            for (int i = 0; i < Looks.Length; i++) list.Add(Prefab($"Pedestrian_{i}", Looks[i], mat));
            return list.ToArray();
        }

        // ---------------------------------------------------------------- building blocks
        struct Ring { public Vector3 c; public float rx, rf, rb, sq; }
        static Ring R(float x, float y, float z, float rx, float rf, float rb, float sq = 2.2f) => new Ring { c = new Vector3(x, y, z), rx = rx, rf = rf, rb = rb, sq = sq };
        struct Bind { public int a, b; public float w; } // w: weight of b
        static Bind On(int a) => new Bind { a = a, b = a };
        static Bind Mix(int a, int b, float from, float to, float at) => new Bind { a = a, b = b, w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, at)) };
        static float G(float d, float s) => Mathf.Exp(-d * d / (s * s));

        class Body
        {
            public readonly MeshBuilder mb = new MeshBuilder { packColours = true }; public readonly List<BoneWeight> w = new List<BoneWeight>(); public int lod;

            // a closed or open sheet of rows x cols points with smooth normals facing away from the row centres
            public void Sheet(Func<int, int, int> slot, Vector3[,] p, bool closed, Func<int, int, Vector2> uv, Func<Vector3, Bind> bind, Func<Vector3, Vector2> shade = null, bool inward = false, Vector3? from = null)
            {
                int rows = p.GetLength(0), cols = p.GetLength(1); var n = new Vector3[rows, cols]; float sign = 0f;
                for (int i = 0; i < rows; i++)
                {
                    var mid = Vector3.zero; for (int j = 0; j < cols; j++) mid += p[i, j] / cols; if (from.HasValue) mid = from.Value;
                    for (int j = 0; j < cols; j++)
                    {
                        int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(rows - 1, i + 1), j0 = closed ? (j - 1 + cols) % cols : Mathf.Max(0, j - 1), j1 = closed ? (j + 1) % cols : Mathf.Min(cols - 1, j + 1);
                        var c = Vector3.Cross(p[i1, j] - p[i0, j], p[i, j1] - p[i, j0]); n[i, j] = c.normalized; sign += Vector3.Dot(c.normalized, p[i, j] - mid) * c.magnitude;
                    }
                    // rows drawn together to a point share one normal
                    float r = 0; for (int j = 0; j < cols; j++) r = Mathf.Max(r, (p[i, j] - p[i, 0]).magnitude); if (r < 1e-4f) { var s = Vector3.zero; int k = i == 0 ? 1 : i - 1; for (int j = 0; j < cols; j++) s += Vector3.Cross(p[Mathf.Min(rows - 1, k + 1), j] - p[Mathf.Max(0, k - 1), j], p[k, (j + 1) % cols] - p[k, (j - 1 + cols) % cols]); for (int j = 0; j < cols; j++) n[i, j] = s.normalized; }
                }
                bool flip = sign < 0f != inward; if (flip) for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) n[i, j] = -n[i, j];
                var cache = new Dictionary<(int, int, int), int>(); int qc = closed ? cols : cols - 1;
                int V(int s, int i, int jj)
                {
                    if (cache.TryGetValue((s, i, jj), out int k)) return k; int j = jj % cols; var sh = shade != null ? shade(p[i, j]) : new Vector2(1, 0);
                    k = mb.Add(p[i, j], n[i, j], uv(i, jj), new Color(sh.x, sh.y, 0, s / 7f)); var b = bind(p[i, j]); w.Add(new BoneWeight { boneIndex0 = b.w > 0.5f ? b.b : b.a, boneIndex1 = b.w > 0.5f ? b.a : b.b, weight0 = b.a == b.b ? 1f : Mathf.Max(b.w, 1f - b.w), weight1 = b.a == b.b ? 0f : Mathf.Min(b.w, 1f - b.w) }); return cache[(s, i, jj)] = k;
                }
                for (int i = 0; i < rows - 1; i++) for (int j = 0; j < qc; j++)
                {
                    int s = slot(i, j); if (s < 0) continue; int a = V(s, i, j), b = V(s, i + 1, j), c = V(s, i + 1, j + 1), d = V(s, i, j + 1); if (flip) mb.Quad(0, a, d, c, b); else mb.Quad(0, a, b, c, d);
                }
            }

            static float Cr(float a, float b, float c, float d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

            // a tube through key rings. Angle 0 is +axis1 (right), 90 degrees +axis2 (front). capA/capB: how far the closed end bulges (negative: open)
            public void Tube(int slot, Ring[] k, float step, int segs, float capA, float capB, Func<Vector3, Bind> bind, Func<float, Vector3, float> bump = null, Vector3? front = null, Func<Vector3, Vector2> shade = null, float u0 = 0f, Func<float, Vector3, int> slotAt = null, bool inside = false)
            {
                if (lod > 0) { step *= 2.6f; segs = Mathf.Max(5, segs * 5 / 9); }
                var axF = front ?? Vector3.forward; var rows = new List<Ring>();
                for (int i = 0; i < k.Length - 1; i++)
                {
                    var a = k[Mathf.Max(0, i - 1)]; var b = k[i]; var c = k[i + 1]; var d = k[Mathf.Min(k.Length - 1, i + 2)]; int m = Mathf.Max(1, Mathf.RoundToInt((c.c - b.c).magnitude / step));
                    for (int q = i == 0 ? 0 : 1; q <= m; q++) { float t = q / (float)m; rows.Add(new Ring { c = new Vector3(Cr(a.c.x, b.c.x, c.c.x, d.c.x, t), Cr(a.c.y, b.c.y, c.c.y, d.c.y, t), Cr(a.c.z, b.c.z, c.c.z, d.c.z, t)), rx = Mathf.Max(1e-4f, Cr(a.rx, b.rx, c.rx, d.rx, t)), rf = Mathf.Max(1e-4f, Cr(a.rf, b.rf, c.rf, d.rf, t)), rb = Mathf.Max(1e-4f, Cr(a.rb, b.rb, c.rb, d.rb, t)), sq = Mathf.Lerp(b.sq, c.sq, t) }); }
                }
                void Cap(bool first, float h)
                {
                    if (h < 0f) return; int m = lod > 0 ? 2 : 4; var e = first ? rows[0] : rows[rows.Count - 1]; var dir = (first ? k[0].c - k[1].c : k[k.Length - 1].c - k[k.Length - 2].c).normalized;
                    for (int q = 1; q <= m; q++) { float a = q / (float)m * Mathf.PI * 0.5f, s = q == m ? 0f : Mathf.Cos(a); var r = e; r.c += dir * (h * Mathf.Sin(a)); r.rx *= s; r.rf *= s; r.rb *= s; if (first) rows.Insert(0, r); else rows.Add(r); }
                }
                Cap(true, capA); Cap(false, capB);
                var p = new Vector3[rows.Count, segs]; var len = new float[rows.Count]; float around = 0f; foreach (var r in k) around = Mathf.Max(around, (r.rx + (r.rf + r.rb) * 0.5f) * Mathf.PI);
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i]; if (i > 0) len[i] = len[i - 1] + (r.c - rows[i - 1].c).magnitude;
                    for (int j = 0; j < segs; j++)
                    {
                        // the seam (angle -90 degrees) is at the back
                        float a = (j / (float)segs - 0.25f) * Mathf.PI * 2f, ca = Mathf.Cos(a), sa = Mathf.Sin(a), e = 2f / r.sq; float x = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), e), z = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), e); var o = Vector3.right * (x * r.rx) + axF * (z * (z > 0 ? r.rf : r.rb)); var q = r.c + o;
                        if (bump != null && r.rx > 0.012f) q += o.normalized * bump(a, q); p[i, j] = q;
                    }
                }
                Sheet(slotAt == null ? (Func<int, int, int>)((i, j) => slot) : (i, j) => slotAt(((j + 0.5f) / segs - 0.25f) * Mathf.PI * 2f, (p[i, j] + p[i + 1, j]) * 0.5f), p, true, (i, j) => new Vector2(u0 + (j / (float)segs - 0.5f) * around, front.HasValue ? len[i] : rows[i].c.y), bind, shade);
                if (inside && lod == 0) { var pi = new Vector3[rows.Count, segs]; for (int i = 0; i < rows.Count; i++) for (int j = 0; j < segs; j++) pi[i, j] = Vector3.Lerp(p[i, j], rows[i].c, 0.03f); Sheet((i, j) => slot, pi, true, (i, j) => new Vector2(u0 + j / (float)segs, rows[i].c.y), bind, _ => new Vector2(0.45f, 0), true); }
            }

            public void Ball(int slot, Vector3 c, Vector3 r, Quaternion q, int segs, int rows, Bind b, Func<Vector3, Vector2> uv = null)
            {
                if (lod > 0) { segs = Mathf.Max(5, segs / 2); rows = Mathf.Max(3, rows / 2); }
                var p = new Vector3[rows + 1, segs]; var t = new Vector2[rows + 1, segs + 1]; for (int i = 0; i <= rows; i++) for (int j = 0; j <= segs; j++) { float la = (i / (float)rows - 0.5f) * Mathf.PI, lo = j / (float)segs * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(la) * Mathf.Cos(lo), Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la)); if (i == 0 || i == rows) d = new Vector3(0, 0, Mathf.Sign(la)); if (j < segs) p[i, j] = c + q * Vector3.Scale(d, r); t[i, j] = uv != null ? uv(d) : new Vector2(j / (float)segs * (r.x + r.y) * 3f, la * r.z); }
                Sheet((i, j) => slot, p, true, (i, j) => t[i, j], _ => b, null, false, c);
            }
        }

        // ---------------------------------------------------------------- the head
        const float EyeY = 1.652f;
        // a point on the head: longitude 0 is the face, latitude -90..90 degrees (radians)
        static Vector3 HeadPoint(float lon, float lat, bool woman)
        {
            float f = Mathf.Cos(lon), k = woman ? 0.95f : 1f, cl = Mathf.Max(0f, Mathf.Cos(lat)), sl = Mathf.Sin(lat);
            float x = Mathf.Sin(lon) * Mathf.Pow(cl, 0.86f) * 0.0765f, y = sl * 0.119f, z = f * Mathf.Pow(cl, 0.8f) * (f > 0 ? 0.0925f : 0.1f);
            float low = Mathf.Clamp01(-y / 0.119f), lw = Mathf.SmoothStep(0, 1, low);
            // the jaw narrows to the chin; behind it the head tucks into the neck
            x *= 1f - (woman ? 0.4f : 0.3f) * lw; if (f > 0) z = z * (1f - 0.1f * lw) + 0.008f * lw * f; else z *= 1f - 0.42f * lw; if (y > 0.05f) z -= 0.006f * (y - 0.05f) / 0.07f;
            var p = new Vector3(x, 1.648f + y, z + 0.008f);
            if (f > 0.1f)
            {
                float X = Mathf.Abs(p.x), Y = p.y - EyeY, m = Mathf.SmoothStep(0, 1, (f - 0.1f) / 0.4f), d = 0f;
                d -= 0.0095f * G(X - 0.031f, 0.0165f) * G(Y + 0.001f, 0.0125f);                                   // eye sockets
                d += (woman ? 0.0015f : 0.004f) * G(Y - 0.021f, 0.009f) * G(X - 0.026f, 0.026f);                   // brow
                float t = Mathf.Clamp01((0.012f - Y) / 0.046f), under = Mathf.Clamp01((Y + 0.047f) / 0.012f); d += Mathf.Lerp(0.003f, woman ? 0.0195f : 0.023f, t) * G(X, Mathf.Lerp(0.0075f, 0.0125f, t * t)) * (Y < 0.02f ? 1f : G(Y - 0.02f, 0.012f)) * Mathf.SmoothStep(0, 1, under); // nose
                d += 0.0065f * G(X - 0.0135f, 0.0065f) * G(Y + 0.036f, 0.0075f);                                    // nostrils
                d += 0.0035f * G(X - 0.047f, 0.02f) * G(Y + 0.022f, 0.018f);                                      // cheekbones
                d += (woman ? 0.0065f : 0.005f) * G(X, 0.024f) * (G(Y + 0.0605f, 0.0065f) + G(Y + 0.0725f, 0.0065f)) - 0.004f * G(X, 0.026f) * G(Y + 0.0665f, 0.0028f); // lips
                d -= 0.003f * G(X, 0.02f) * G(Y + 0.084f, 0.006f); d += 0.0055f * G(X, 0.02f) * G(Y + 0.1f, 0.011f); // chin
                p += new Vector3(Mathf.Sin(lon) * 0.35f, 0, 1f).normalized * (d * m);
            }
            p.x *= k; p.z *= k; p.y = EyeY + (p.y - EyeY) * (woman ? 0.97f : 1f); return p;
        }
        static float Lon(float s) => Mathf.PI * (0.5f * s + 0.5f * s * s * s);

        // the hair's edge above or below the eyes, by longitude in degrees
        static float Hairline(float deg, bool woman, Cut c)
        {
            float d = Mathf.Abs(deg); var k = new[] { (0f, 0.069f), (28f, 0.071f), (50f, 0.058f), (66f, 0.034f), (78f, woman ? 0.005f : -0.012f), (90f, woman ? -0.005f : -0.018f), (101f, 0.024f), (113f, -0.012f), (135f, -0.05f), (180f, -0.066f) };
            if (c == Cut.Cap) return Mathf.Lerp(0.036f, 0.012f, d / 180f);
            for (int i = 0; i < k.Length - 1; i++) if (d <= k[i + 1].Item1) return Mathf.Lerp(k[i].Item2, k[i + 1].Item2, (d - k[i].Item1) / (k[i + 1].Item1 - k[i].Item1)); return -0.066f;
        }

        static void Head(Body b, Look l)
        {
            bool w = l.woman; int cols = b.lod > 0 ? 18 : 46, rows = b.lod > 0 ? 15 : 42; var on = On(2);
            float Lat(int i) { float s = i / (float)rows * 2f - 1f; return (0.72f * s + 0.28f * s * s * s) * Mathf.PI * 0.5f; }
            var p = new Vector3[rows + 1, cols]; for (int i = 0; i <= rows; i++) for (int j = 0; j < cols; j++) p[i, j] = HeadPoint(Lon(j / (float)cols * 2f - 1f), Lat(i), w);
            b.Sheet((i, j) => Face, p, true, (i, j) => new Vector2(0.5f + Lon(j / (float)cols * 2f - 1f) / (Mathf.PI * 2f), (p[i, j % cols].y - EyeY + 0.13f) / 0.26f), _ => on, q => new Vector2(q.y < 1.56f && q.z < 0.05f ? 0.75f : 1f, 0), false, new Vector3(0, 1.648f, 0));
            float k = w ? 0.95f : 1f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                b.Ball(Skin, new Vector3(0.0785f * k * sd, 1.641f, -0.006f), new Vector3(0.0075f, 0.031f, 0.018f), Quaternion.Euler(-12f, 18f * sd, 6f * sd), 10, 8, on); if (b.lod > 0) continue;
                b.Ball(Skin, new Vector3(0.083f * k * sd, 1.646f, -0.012f), new Vector3(0.0055f, 0.024f, 0.0075f), Quaternion.Euler(-12f, 25f * sd, 6f * sd), 8, 6, on);
                // the eye, looking ahead, and its lids
                var at = HeadPoint(0.42f, 0.03f, w); var c = new Vector3(0.031f * k * sd, EyeY - 0.001f, at.z - 0.0105f);
                b.Ball(Eye, c, Vector3.one * 0.0122f, Quaternion.Euler(0, 3f * sd, 0), 14, 12, on, d => d.z > 0 ? new Vector2(d.x, d.y) : new Vector2(1, 1));
                for (int up = 0; up < 2; up++) { var q = new Vector3[5, 9]; for (int i = 0; i < 5; i++) for (int j = 0; j < 9; j++) { float a = Mathf.Lerp(-1.35f, 1.35f, j / 8f), e = up == 0 ? Mathf.Lerp(0.36f - 0.14f * Mathf.Abs(a), 1.35f, i / 4f) : Mathf.Lerp(-0.42f + 0.2f * Mathf.Abs(a), -1.3f, i / 4f); q[i, j] = c + new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)) * 0.0134f; } b.Sheet((i, j) => Skin, q, false, (i, j) => new Vector2(j, i) * 0.003f, _ => on, null, false, c); }
            }
            // neck
            float nk = w ? 0.046f : 0.057f; b.Tube(Skin, new[] { R(0, 1.44f, -0.012f, nk * 1.35f, nk * 1.1f, nk * 1.2f), R(0, 1.485f, -0.008f, nk * 1.08f, nk, nk * 1.1f), R(0, 1.53f, 0, nk, nk * 0.95f, nk * 1.05f), R(0, 1.585f, 0.006f, nk * 0.98f, nk, nk) }, 0.02f, 18, -1, 0.01f, q => Mix(1, 2, 1.47f, 1.555f, q.y), (a, q) => 0.0035f * G(Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) - 38f, 10f) * Mathf.InverseLerp(1.57f, 1.48f, q.y), null, q => new Vector2(Mathf.Lerp(0.95f, 0.72f, Mathf.InverseLerp(1.5f, 1.56f, q.y)), 0));
            if (l.hair != Cut.Bald) HairOn(b, l, on);
        }

        static void HairOn(Body b, Look l, Bind on, bool under = false)
        {
            bool w = l.woman, cap = l.hair == Cut.Cap; int cols = b.lod > 0 ? 16 : 40, rows = b.lod > 0 ? 9 : 26; var c0 = new Vector3(0, 1.655f, 0); float thick = l.hair switch { Cut.Cropped => 0.006f, Cut.Short => 0.018f, Cut.Swept => 0.026f, Cut.Cap => 0.011f, Cut.Long => 0.019f, _ => 0.014f };
            var p = new Vector3[rows + 1, cols];
            for (int i = 0; i <= rows; i++) for (int j = 0; j < cols; j++)
            {
                float lon = (j / (float)cols * 2f - 1f) * Mathf.PI, lat = Mathf.Lerp(-0.72f, Mathf.PI * 0.5f, Mathf.Pow(i / (float)rows, 0.9f)); var q = HeadPoint(lon, lat, w); float edge = q.y - EyeY - Hairline(lon * Mathf.Rad2Deg, w, l.hair), t = Mathf.Clamp01(edge / (cap ? 0.006f : 0.028f)); t = Mathf.Sqrt(t); float h = edge < 0f ? -0.007f : thick * t, f = Mathf.Cos(lon);
                if (!cap) { if (l.hair == Cut.Swept) h *= 0.55f + 0.8f * Mathf.Clamp01((q.y - EyeY - 0.04f) / 0.06f) * (1f + 0.35f * f); if (l.hair == Cut.Short) h *= 0.6f + 0.6f * Mathf.Clamp01((q.y - EyeY - 0.02f) / 0.08f); float lock_ = Mathf.Sin(lon * 13f + Mathf.Sin(lat * 7f) * 1.6f + (l.hair == Cut.Swept ? lat * 5f : 0f)) + 0.6f * Mathf.Sin(lon * 29f + lat * 9f); h += edge > 0f ? 0.17f * thick * lock_ * t * Mathf.Max(0f, Mathf.Cos(lat)) : 0f; if (w && l.hair != Cut.Long) h *= 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(lon * 0.5f)); }
                else if (edge > 0f) { h += 0.012f * Mathf.Clamp01(f) * Mathf.Clamp01(edge / 0.05f) * Mathf.Clamp01(Mathf.Cos(lat) * 1.6f); float over = Mathf.Max(0f, q.y - EyeY - 0.07f); q.y -= over * 0.3f; }
                p[i, j] = q + (q - c0).normalized * h;
            }
            b.Sheet((i, j) => under && p[i, j].y > EyeY + 0.045f ? -1 : cap ? Accent : Hair, p, true, (i, j) => new Vector2(j / (float)cols * 0.5f, i / (float)rows * 0.2f), _ => on, null, false, c0);
            if (cap)
            {
                // the peak, and the hair below the cap
                var q = new Vector3[2 * 5, 13]; for (int i = 0; i < 10; i++) for (int j = 0; j < 13; j++) { float a = Mathf.Lerp(-1.02f, 1.02f, j / 12f), r = i < 5 ? i / 4f : (9 - i) / 4f; float reach = 0.068f * Mathf.Pow(Mathf.Cos(a * 1.45f), 0.6f); if (float.IsNaN(reach)) reach = 0f; float d = 0.1f + reach * r; q[i, j] = new Vector3(Mathf.Sin(a) * Mathf.Lerp(0.081f, 0.074f, r), EyeY + 0.039f - 0.012f * r * r - 0.02f * a * a * 0.6f - (i < 5 ? 0f : 0.003f), 0.012f + Mathf.Cos(a) * 0.088f + reach * r); }
                b.Sheet((i, j) => Accent, q, false, (i, j) => new Vector2(j, i) * 0.01f, _ => on, null, false, new Vector3(0, EyeY + 0.03f, 0.12f));
                var s = l; s.hair = Cut.Cropped; HairOn(b, s, on, true);
            }
            if (l.hair == Cut.Bun) { b.Ball(Hair, new Vector3(0, 1.712f, -0.105f), new Vector3(0.036f, 0.034f, 0.032f), Quaternion.identity, 14, 10, on); b.Ball(Accent, new Vector3(0, 1.704f, -0.086f), new Vector3(0.022f, 0.022f, 0.008f), Quaternion.Euler(20, 0, 0), 12, 6, on); }
            if (l.hair == Cut.Tail) b.Tube(Hair, new[] { R(0, 1.7f, -0.095f, 0.014f, 0.014f, 0.014f), R(0, 1.695f, -0.125f, 0.024f, 0.018f, 0.018f), R(0, 1.64f, -0.142f, 0.029f, 0.021f, 0.02f), R(0, 1.56f, -0.137f, 0.026f, 0.018f, 0.018f), R(0, 1.47f, -0.128f, 0.011f, 0.009f, 0.009f) }, 0.014f, 14, 0.002f, 0.02f, q => Mix(2, 1, 1.6f, 1.42f, q.y), (a, q) => 0.0022f * Mathf.Sin(a * 6f + q.y * 40f));
            if (l.hair == Cut.Long)
            {
                // a curtain from the crown down the back and over the shoulders
                int rc = b.lod > 0 ? 7 : 20, cc = b.lod > 0 ? 11 : 29;
                for (int side = 0; side < 2; side++)
                {
                    var q = new Vector3[rc + 1, cc]; for (int i = 0; i <= rc; i++) for (int j = 0; j < cc; j++)
                    {
                        float u = j / (cc - 1f) * 2f - 1f, a = Mathf.PI + u * 1.92f, v = i / (float)rc, y = Mathf.Lerp(1.70f, 1.405f + 0.03f * u * u, v), e = Mathf.Abs(u); var hd = HeadPoint(a > Mathf.PI ? a - Mathf.PI * 2f : a, Mathf.Asin(Mathf.Clamp((Mathf.Max(y, 1.63f) - 1.648f) / 0.119f, -0.9f, 0.9f)), true); float flare = 0.018f + 0.012f * v + 0.0035f * Mathf.Sin(u * 24f + v * 5f) * v; float r = new Vector2(hd.x, hd.z).magnitude + flare - side * 0.006f; float z = Mathf.Cos(a) * r, x = Mathf.Sin(a) * r * (1f + 0.12f * v * e); if (y < 1.52f) z = Mathf.Min(z, z - (1.52f - y) * (e < 0.7f ? 0.12f : -0.25f)); q[i, j] = new Vector3(x, y, z);
                    }
                    b.Sheet((i, j) => Hair, q, false, (i, j) => new Vector2(j / (cc - 1f) * 0.4f, i / (float)rc * 0.3f), g => Mix(2, 1, 1.58f, 1.42f, g.y), g => new Vector2(side == 0 ? 1f : 0.5f, 0), side == 1, new Vector3(0, 1.55f, 0)); if (b.lod > 0) break;
                }
            }
        }

        // ---------------------------------------------------------------- body and clothes
        static float Folds(float a, float y, float seed) => Mathf.Sin(y * 95f + Mathf.Sin(a * 2f + seed) * 2.2f + seed * 3f) * 0.6f + Mathf.Sin(y * 58f - Mathf.Sin(a + seed * 2f) * 3f + seed) * 0.4f;

        static void Build(Body b, Look l)
        {
            bool w = l.woman; float W = w ? 0.87f : 1f; bool jacket = l.up == Upper.Jacket || l.up == Upper.Coat, loose = l.up == Upper.Hoodie || jacket; float ex = loose ? 0.012f : l.up == Upper.Shirt ? 0.005f : 0.002f;
            Head(b, l);
            Bind Trunk(Vector3 q) { float s = Mathf.Abs(q.x); if (q.y > 1.34f && s > 0.12f * W) return new Bind { a = 1, b = q.x > 0 ? 3 : 5, w = 0.45f * Mathf.InverseLerp(0.12f * W, 0.21f * W, s) * Mathf.InverseLerp(1.34f, 1.42f, q.y) }; return Mix(0, 1, 1.0f, 1.17f, q.y); }
            Vector2 Pit(Vector3 q) => new Vector2(1f - 0.3f * Mathf.InverseLerp(0.13f, 0.18f, Mathf.Abs(q.x) / W) * Mathf.InverseLerp(1.0f, 1.3f, q.y) * Mathf.InverseLerp(1.44f, 1.36f, q.y), 0);
            // the trunk: from the hem to the collar
            float hem = l.up == Upper.Shirt ? 0.87f : l.up == Upper.Dress ? 1.0f : l.up == Upper.Blouse ? 0.95f : 0.89f; var t = new List<Ring>();
            if (!w) { t.Add(R(0, hem, -0.004f, 0.177f + ex, 0.112f + ex, 0.131f + ex, 2.5f)); if (hem < 0.94f) t.Add(R(0, 0.97f, -0.002f, 0.171f + ex, 0.109f + ex, 0.121f + ex, 2.4f)); t.Add(R(0, 1.09f, 0, 0.16f + ex, 0.108f + ex, 0.096f + ex, 2.4f)); t.Add(R(0, 1.21f, 0, 0.166f + ex, 0.112f + ex, 0.1f + ex, 2.4f)); t.Add(R(0, 1.32f, -0.002f, 0.178f + ex, 0.119f + ex, 0.112f + ex, 2.5f)); t.Add(R(0, 1.39f, -0.006f, 0.18f + ex, 0.108f + ex, 0.11f + ex, 2.5f)); t.Add(R(0, 1.432f, -0.01f, 0.156f + ex, 0.088f + ex, 0.098f + ex, 2.2f)); t.Add(R(0, 1.466f, -0.013f, 0.112f + ex * 0.6f, 0.072f + ex * 0.5f, 0.086f, 2f)); t.Add(R(0, 1.492f, -0.012f, 0.075f, 0.062f, 0.074f, 2f)); }
            else { t.Add(R(0, hem, -0.006f, 0.171f + ex, 0.106f + ex, 0.13f + ex, 2.3f)); if (hem < 0.94f) t.Add(R(0, 0.96f, -0.006f, 0.169f + ex, 0.104f + ex, 0.126f + ex, 2.3f)); t.Add(R(0, 1.1f, 0, 0.127f + ex * 1.6f, 0.09f + ex, 0.082f + ex, 2.2f)); t.Add(R(0, 1.2f, 0, 0.134f + ex, 0.1f + ex, 0.084f + ex, 2.2f)); t.Add(R(0, 1.3f, 0, 0.147f + ex, 0.108f + ex, 0.095f + ex, 2.3f)); t.Add(R(0, 1.385f, -0.006f, 0.153f + ex, 0.092f + ex, 0.096f + ex, 2.4f)); t.Add(R(0, 1.428f, -0.01f, 0.13f + ex, 0.073f + ex, 0.084f + ex, 2.2f)); t.Add(R(0, 1.462f, -0.012f, 0.09f + ex * 0.6f, 0.06f + ex * 0.5f, 0.072f, 2f)); t.Add(R(0, 1.484f, -0.011f, 0.063f, 0.053f, 0.062f, 2f)); }
            float Shape(float a, Vector3 q)
            {
                float d = 0f, s = Mathf.Sin(a), X = Mathf.Abs(q.x);
                if (w && s > 0) d += (loose ? 0.018f : 0.027f) * G(X - 0.062f, 0.045f) * G(q.y - 1.295f, 0.052f); if (!w && s > 0) d += 0.006f * G(X - 0.07f, 0.05f) * G(q.y - 1.335f, 0.05f); if (s < 0) d -= 0.006f * G(X, 0.025f) * G(q.y - 1.25f, 0.16f) - 0.004f * G(X - 0.075f, 0.04f) * G(q.y - 1.36f, 0.06f);
                float fold = (loose ? 0.0045f : 0.003f) * (0.35f + G(q.y - 1.06f, 0.09f) + 0.5f * G(q.y - hem - 0.03f, 0.05f)); d += fold * Folds(a, q.y, 1.3f); if (loose && q.y < hem + 0.045f && l.up == Upper.Hoodie) d -= 0.012f; if (jacket && s > 0) d += 0.004f * G(X - 0.048f, 0.006f); return d;
            }
            // open jackets show the shirt between their edges
            Func<float, Vector3, int> open = !jacket ? null : (a, q) => Mathf.Sin(a) > 0 && Mathf.Abs(q.x) < Mathf.Lerp(0.022f, 0.055f, Mathf.InverseLerp(1.0f, 1.42f, q.y)) ? Accent : Top;
            b.Tube(Top, t.ToArray(), 0.022f, jacket ? 48 : 40, l.up == Upper.Dress ? -1 : 0.0f, -1, Trunk, Shape, null, Pit, 0, open);
            if (l.up == Upper.Hoodie) { var q = new Vector3[17, 9]; for (int i = 0; i < 17; i++) for (int j = 0; j < 9; j++) { float a = i / 16f * Mathf.PI * 2f, c = j / 9f * Mathf.PI * 2f, bk = Mathf.Clamp01(-Mathf.Sin(a)), r = 0.017f + 0.022f * bk; var o = new Vector3(Mathf.Cos(a) * 0.083f * W, 0, Mathf.Sin(a) * 0.075f * W); q[i, j] = new Vector3(0, 1.483f - 0.012f * Mathf.Sin(a) - 0.012f * bk, -0.015f) + o + o.normalized * (Mathf.Cos(c) * r) + Vector3.up * (Mathf.Sin(c) * r * 1.1f); } b.Sheet((i, j) => Top, q, true, (i, j) => new Vector2(i, j) * 0.02f, _ => On(1)); }
            if (jacket || l.up == Upper.Shirt) { float cr = W * 0.069f; b.Tube(jacket ? Top : Top, new[] { R(0, 1.476f, -0.011f, cr * 1.22f, cr * 1.0f, cr * 1.16f), R(0, 1.5f, -0.012f, cr * 1.08f, cr * 0.96f, cr * 1.08f), R(0, 1.522f, -0.016f, cr * 1.0f, cr * 0.9f, cr * 1.02f), R(0, 1.505f, -0.014f, cr * 1.18f, cr * 1.05f, cr * 1.2f), R(0, 1.482f, -0.012f, cr * 1.3f, cr * 1.16f, cr * 1.3f) }, 0.012f, 26, -1, -1, _ => On(1), null, null, null, 5f, (a, q) => Mathf.Sin(a) > 0.0f && Mathf.Abs(q.x) < 0.014f ? -1 : Top); }

            // hips below the hem, and what hangs from the waist
            float hip = w ? 0.158f : 0.16f, leg = l.low == Lower.Slim ? 0f : 1f; int legSlot = l.low == Lower.Skirt || l.low == Lower.None || l.low == Lower.Shorts ? Skin : Bottom; bool skirt = l.low == Lower.Skirt || l.up == Upper.Dress; int skirtSlot = l.up == Upper.Dress ? Top : Bottom;
            b.Tube(skirt ? skirtSlot : Bottom, new[] { R(0, 1.03f, 0, w ? 0.138f : 0.158f, 0.098f, 0.1f, 2.3f), R(0, 0.95f, -0.004f, hip, 0.1f, 0.115f, 2.4f), R(0, 0.87f, -0.004f, hip * 0.97f, 0.092f, 0.116f, 2.4f), R(0, 0.825f, -0.002f, hip * 0.8f, 0.07f, 0.085f, 2.2f) }, 0.03f, 28, -1, 0.02f, q => q.y > 0.9f ? On(0) : new Bind { a = 0, b = q.x > 0 ? 7 : 10, w = Mathf.InverseLerp(0.02f, 0.13f, Mathf.Abs(q.x)) * 0.5f * Mathf.InverseLerp(0.9f, 0.84f, q.y) });
            if (skirt || l.up == Upper.Coat)
            {
                bool coat = l.up == Upper.Coat; float y1 = coat ? 0.6f : l.up == Upper.Dress ? 0.55f : 0.5f, fl = coat ? 0.02f : 0.05f; var k = new[] { R(0, coat ? 0.9f : 1.03f, -0.002f, (w ? (coat ? 0.176f : 0.134f) : 0.182f), coat ? 0.118f : 0.099f, coat ? 0.128f : 0.099f, 2.4f), R(0, coat ? 0.84f : 0.92f, -0.004f, hip + 0.026f, 0.118f, 0.134f, 2.3f), R(0, (coat ? 0.84f : 0.92f) * 0.5f + y1 * 0.5f, 0, hip + 0.026f + fl * 0.6f, 0.125f + fl * 0.6f, 0.142f + fl * 0.6f), R(0, y1, 0, hip + 0.026f + fl * 1.3f, 0.128f + fl * 1.3f, 0.146f + fl * 1.3f) };
                b.Tube(coat ? Top : skirtSlot, k, 0.03f, 44, -1, -1, q => new Bind { a = 0, b = q.x > 0 ? 7 : 10, w = Mathf.InverseLerp(0.93f, 0.6f, q.y) * 0.62f * Mathf.SmoothStep(0.12f, 1f, Mathf.Abs(q.x) / 0.12f) }, (a, q) => (coat ? 0.004f : 0.014f) * Mathf.Sin(a * (coat ? 6f : 11f) + 0.6f * Mathf.Sin(a * 3f)) * Mathf.InverseLerp(0.95f, y1, q.y), null, null, 0, coat ? (a, q) => Mathf.Sin(a) > 0 && Mathf.Abs(q.x) < 0.02f + 0.03f * Mathf.InverseLerp(0.9f, 0.6f, q.y) ? -1 : Top : (Func<float, Vector3, int>)null, true);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                int arm = s > 0 ? 3 : 5, fore = arm + 1, th = s > 0 ? 7 : 10, shin = th + 1, foot = th + 2; float ax = 0.182f * W, ex2 = ax + 0.014f, wx = ax + 0.022f, m = w ? 0.8f : 1f;
                Bind Arm(Vector3 q) => q.y > 1.3f ? new Bind { a = arm, b = 1, w = 0.4f * Mathf.InverseLerp(1.4f, 1.47f, q.y) * Mathf.InverseLerp(0.03f, -0.03f, Mathf.Abs(q.x) - ax) } : Mix(arm, fore, 1.2f, 1.1f, q.y);
                bool shortSleeve = l.up == Upper.Tee || l.up == Upper.Dress; float sl = loose ? 0.0085f : 0.004f;
                Ring A(float x, float y, float z, float r, float f = 1f) => R(x * s, y, z, r * m, r * m * f, r * m * f);
                if (shortSleeve || l.up == Upper.Blouse && false)
                {
                    b.Tube(Top, new[] { A(ax - 0.034f, 1.424f, -0.006f, 0.024f, 1.2f), A(ax - 0.018f, 1.408f, -0.004f, 0.041f, 1.12f), A(ax - 0.006f, 1.372f, -0.002f, 0.052f, 1.08f), A(ax + 0.002f, 1.32f, 0, 0.056f, 1.08f), A(ax + 0.008f, 1.262f, 0, 0.0625f, 1.1f) }, 0.016f, 22, 0.01f, -1, Arm, (a, q) => 0.0028f * Folds(a, q.y, 2.1f * s), null, null, 10f, null, true);
                    b.Tube(Skin, new[] { A(ax - 0.002f, 1.36f, 0, 0.042f), A(ax + 0.004f, 1.29f, 0.002f, 0.046f, 1.05f), A(ex2, 1.16f, 0, 0.04f), A(ex2 + 0.003f, 1.09f, 0.002f, 0.0425f, 1.02f), A(wx, 0.96f, 0.01f, 0.031f), A(wx, 0.905f, 0.012f, 0.0265f, 1.12f) }, 0.024f, 16, -1, -1, Arm);
                }
                else b.Tube(Top, new[] { A(ax - 0.034f, 1.424f, -0.006f, 0.024f + sl, 1.2f), A(ax - 0.018f, 1.408f, -0.004f, 0.041f + sl, 1.12f), A(ax - 0.006f, 1.372f, -0.002f, 0.05f + sl, 1.08f), A(ax + 0.004f, 1.29f, 0.001f, 0.049f + sl, 1.05f), A(ex2, 1.16f, -0.002f, 0.045f + sl), A(ex2 + 0.003f, 1.08f, 0.002f, 0.045f + sl), A(wx, 0.96f, 0.009f, 0.036f + sl), A(wx, 0.91f, 0.012f, l.up == Upper.Hoodie ? 0.031f : 0.034f + sl) }, 0.017f, 24, 0.01f, -1, Arm, (a, q) => (loose ? 0.0052f : 0.0036f) * (0.25f + G(q.y - 1.15f, 0.07f) + 0.7f * G(q.y - 0.94f, 0.04f)) * Folds(a, q.y, 2.1f * s), null, null, 10f, null, true);
                Hand(b, s, wx, m, fore);

                // legs
                Bind Leg(Vector3 q) => q.y > 0.75f ? Mix(th, 0, 0.86f, 0.99f, q.y) : q.y > 0.3f ? Mix(th, shin, 0.57f, 0.45f, q.y) : On(shin);
                float lx = 0.095f * W, kx = 0.1f * W; Ring K(float x, float y, float z, float r, float bk = 1f, float fr = 1f) => R(x * s, y, z, r, r * fr, r * bk);
                Vector2 Fade(Vector3 q) => new Vector2(1f - 0.35f * Mathf.InverseLerp(0.05f, 0.0f, Mathf.Abs(q.x)) * Mathf.InverseLerp(0.6f, 0.85f, q.y), Mathf.Clamp01((q.z - 0.02f) * 22f) * (G(q.y - 0.72f, 0.12f) + 0.7f * G(q.y - 0.51f, 0.06f)));
                if (legSlot == Skin || b.lod == 0 && false) b.Tube(Skin, new[] { K(lx, 0.9f, 0, 0.074f, 1.05f), K(lx + 0.003f, 0.72f, 0.004f, 0.066f, 1.02f), K(kx, 0.52f, 0.006f, 0.05f, 0.95f), K(kx, 0.47f, 0.004f, 0.047f), K(kx, 0.36f, -0.006f, 0.05f, 1.22f, 0.92f), K(kx, 0.2f, -0.008f, 0.037f, 1.06f), K(kx, 0.08f, -0.01f, 0.034f, 1.1f) }, 0.03f, 18, -1, -1, Leg, (a, q) => Mathf.Sin(a) > 0 ? 0.004f * G(q.y - 0.51f, 0.03f) * G(q.x - kx * s, 0.025f) : 0f);
                if (l.low == Lower.Shorts) b.Tube(Bottom, new[] { K(lx, 0.93f, -0.002f, 0.09f, 1.12f), K(lx, 0.8f, 0, 0.09f, 1.05f), K(lx + 0.004f, 0.66f, 0.002f, 0.086f), K(lx + 0.006f, 0.545f, 0.004f, 0.084f) }, 0.024f, 26, -1, -1, Leg, (a, q) => 0.004f * Folds(a, q.y, s), null, Fade, 0, null, true);
                if (legSlot == Bottom)
                {
                    bool jeans = l.low == Lower.Jeans; var k = l.low == Lower.Slim ? new[] { K(lx, 0.94f, -0.003f, 0.082f, 1.18f), K(lx, 0.82f, 0, 0.082f, 1.06f), K(lx + 0.003f, 0.68f, 0.004f, 0.069f), K(kx, 0.52f, 0.006f, 0.0535f), K(kx, 0.46f, 0.002f, 0.051f), K(kx, 0.36f, -0.005f, 0.0525f, 1.2f, 0.95f), K(kx, 0.2f, -0.008f, 0.041f, 1.05f), K(kx, 0.105f, -0.009f, 0.0385f, 1.05f) }
                        : new[] { K(lx, 0.94f, -0.003f, 0.088f, 1.18f), K(lx, 0.82f, 0, 0.089f, 1.05f), K(lx + 0.003f, 0.68f, 0.003f, 0.079f), K(kx, 0.52f, 0.004f, 0.066f), K(kx, 0.4f, -0.002f, 0.063f, 1.1f), K(kx, 0.22f, -0.004f, 0.058f, 1.05f), K(kx, 0.1f, 0f, 0.058f, 1.1f, 1.12f), K(kx, 0.062f, 0.002f, 0.0585f, 1.12f, 1.2f) };
                    b.Tube(Bottom, k, 0.02f, 26, -1, -1, Leg, (a, q) => (0.0009f + (jeans ? 0.0055f : 0.004f) * leg * G(q.y - 0.12f, 0.06f) + 0.0042f * G(q.y - 0.5f, 0.06f) * (Mathf.Sin(a) < 0.2f ? 1f : 0.4f) + 0.0032f * G(q.y - 0.86f, 0.05f)) * Folds(a, q.y, 1.7f * s), null, Fade, 0, null, true);
                }
                Foot(b, s, kx, l, foot, shin);
            }
            // bags: 1 a rucksack, 2 a shoulder bag
            if (l.bag == 1)
            {
                b.Tube(Accent, new[] { R(0, 1.02f, -0.185f, 0.125f, 0.05f, 0.06f, 4f), R(0, 1.12f, -0.19f, 0.135f, 0.058f, 0.082f, 3.6f), R(0, 1.28f, -0.185f, 0.132f, 0.058f, 0.07f, 3.4f), R(0, 1.41f, -0.17f, 0.105f, 0.045f, 0.045f, 3f) }, 0.03f, 28, 0.02f, 0.03f, _ => On(1), (a, q) => Mathf.Sin(a) < -0.4f ? 0.012f * G(q.y - 1.12f, 0.05f) : 0f);
                for (int s = -1; s <= 1; s += 2) Strap(b, new[] { new Vector3(0.075f * s, 1.42f, -0.14f), new Vector3(0.082f * s, 1.487f, -0.03f), new Vector3(0.088f * s, 1.455f, 0.075f + ex), new Vector3(0.095f * s, 1.35f, 0.128f + ex), new Vector3(0.115f * s, 1.2f, 0.115f + ex), new Vector3(0.165f * s, 1.1f, 0.02f), new Vector3(0.12f * s, 1.07f, -0.14f) }, 0.02f);
            }
            if (l.bag == 2)
            {
                float hx = 0.215f; b.Tube(Shoe, new[] { R(hx, 0.80f, -0.03f, 0.03f, 0.13f, 0.13f, 4f), R(hx, 0.9f, -0.03f, 0.04f, 0.125f, 0.125f, 4f), R(hx, 1.0f, -0.03f, 0.018f, 0.115f, 0.115f, 4f) }, 0.03f, 24, 0.008f, 0.004f, _ => On(0));
                Strap(b, new[] { new Vector3(hx, 0.99f, 0.07f), new Vector3(0.15f, 1.2f, 0.125f + ex), new Vector3(-0.02f, 1.38f, 0.115f + ex), new Vector3(-0.092f, 1.468f, 0.035f), new Vector3(-0.095f, 1.476f, -0.03f), new Vector3(-0.04f, 1.4f, -0.12f - ex), new Vector3(0.1f, 1.2f, -0.12f - ex), new Vector3(hx, 0.99f, -0.13f) }, 0.011f, Shoe);
            }
        }

        static void Strap(Body b, Vector3[] k, float half, int slot = Accent)
        {
            int n = b.lod > 0 ? 9 : 24; var c = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float f = i / (float)n * (k.Length - 1); int a = Mathf.Min(k.Length - 2, (int)f); float t = f - a; Vector3 P(int q) => k[Mathf.Clamp(q, 0, k.Length - 1)]; c[i] = 0.5f * (2f * P(a) + (P(a + 1) - P(a - 1)) * t + (2f * P(a - 1) - 5f * P(a) + 4f * P(a + 1) - P(a + 2)) * t * t + (3f * P(a) - P(a - 1) - 3f * P(a + 1) + P(a + 2)) * t * t * t); }
            var p = new Vector3[n + 1, 4]; for (int i = 0; i <= n; i++) { var d = (c[Mathf.Min(n, i + 1)] - c[Mathf.Max(0, i - 1)]).normalized; var o = Vector3.ProjectOnPlane(c[i] - new Vector3(0, c[i].y > 1.4f ? 1.36f : c[i].y, -0.01f), d).normalized; var s = Vector3.Cross(d, o); p[i, 0] = c[i] - s * half; p[i, 1] = c[i] - s * half * 0.8f + o * 0.005f; p[i, 2] = c[i] + s * half * 0.8f + o * 0.005f; p[i, 3] = c[i] + s * half; }
            b.Sheet((i, j) => slot, p, false, (i, j) => new Vector2(j * 0.01f, i * 0.02f), q => Mix(0, 1, 1.0f, 1.12f, q.y), null, false, new Vector3(0, 1.25f, 0));
        }

        static void Hand(Body b, int s, float x, float m, int bone)
        {
            var on = On(bone); float k = Mathf.Lerp(0.8f, 1f, (m - 0.8f) / 0.2f) * 0.98f; Ring H(float dx, float y, float z, float r, float wd) => R((x + dx) * s, y, 0.012f + z, r * k, wd * k, wd * k, 2.4f);
            b.Tube(Skin, new[] { H(0, 0.925f, 0, 0.022f, 0.027f), H(0, 0.895f, 0.001f, 0.0185f, 0.029f), H(0, 0.86f, 0.002f, 0.0175f, 0.038f), H(-0.002f, 0.825f, 0.002f, 0.0145f, 0.0405f), H(-0.004f, 0.805f, 0.001f, 0.011f, 0.037f) }, 0.014f, 14, -1, 0.004f, _ => on);
            if (b.lod > 0) { b.Tube(Skin, new[] { H(-0.004f, 0.81f, 0, 0.011f, 0.034f), H(-0.022f, 0.74f, -0.002f, 0.008f, 0.026f) }, 0.05f, 9, -1, 0.004f, _ => on); return; }
            float[] fz = { 0.028f, 0.0095f, -0.009f, -0.026f }, fl = { 0.07f, 0.078f, 0.072f, 0.056f };
            for (int f = 0; f < 4; f++) { float z = fz[f] * k, L = fl[f] * k, r = f == 3 ? 0.0072f : 0.0085f, cu = 0.018f + 0.006f * f; b.Tube(Skin, new[] { H(-0.004f, 0.822f, z / k, r, r), H(-0.006f, 0.812f - L * 0.3f, z / k * 1.02f, r, r), H(-0.006f - cu * 0.45f, 0.812f - L * 0.68f, z / k, r * 0.93f, r * 0.93f), H(-0.006f - cu, 0.812f - L, z / k * 0.97f, r * 0.75f, r * 0.75f) }, 0.016f, 7, -1, 0.005f, _ => on); }
            b.Tube(Skin, new[] { H(-0.004f, 0.88f, 0.024f, 0.012f, 0.013f), H(-0.01f, 0.85f, 0.043f, 0.011f, 0.011f), H(-0.017f, 0.822f, 0.052f, 0.0095f, 0.0095f), H(-0.022f, 0.797f, 0.054f, 0.007f, 0.007f) }, 0.016f, 8, -1, 0.005f, _ => on);
        }

        static void Foot(Body b, int s, float x, Look l, int foot, int shin)
        {
            bool flat = l.woman && (l.up == Upper.Dress || l.up == Upper.Blouse), boot = l.up == Upper.Coat || l.up == Upper.Jacket; float g = l.woman ? 0.9f : 1f; var up = Vector3.up; float sole = flat ? 0.008f : boot ? 0.024f : 0.026f;
            Ring F(float z, float rx, float top, float dx = 0f, float sq = 2.6f) => new Ring { c = new Vector3((x + dx * g) * s, sole + 0.004f, z * g - 0.012f), rx = rx * g, rf = Mathf.Max(0.004f, top * (flat ? 0.8f : 1f)), rb = 0.006f, sq = sq };
            Bind Ankle(Vector3 q) => Mix(foot, shin, 0.07f, 0.13f, q.y);
            b.Tube(Shoe, new[] { F(-0.072f, 0.024f, 0.04f), F(-0.055f, 0.036f, flat ? 0.05f : 0.066f), F(-0.02f, 0.04f, flat ? 0.05f : 0.074f), F(0.03f, 0.0405f, flat ? 0.03f : 0.07f), F(0.075f, 0.0435f, flat ? 0.028f : 0.05f, 0.002f), F(0.125f, 0.048f, 0.036f, 0.003f), F(0.165f, 0.0425f, 0.03f, 0.001f), F(0.192f, 0.026f, 0.02f, -0.003f) }, 0.016f, 20, 0.01f, 0.012f, Ankle, null, up);
            Ring S(float z, float rx, float dx = 0f) => new Ring { c = new Vector3((x + dx * g) * s, sole * 0.5f, z * g - 0.012f), rx = rx * g + 0.0035f, rf = sole * 0.5f + 0.002f, rb = sole * 0.5f, sq = 6f };
            b.Tube(boot || flat ? Shoe : Accent, new[] { S(-0.077f, 0.024f), S(-0.055f, 0.036f), S(-0.01f, 0.036f), S(0.05f, 0.036f), S(0.12f, 0.048f, 0.003f), S(0.168f, 0.0425f, 0.001f), S(0.198f, 0.024f, -0.003f) }, 0.03f, 16, 0.004f, 0.006f, _ => On(foot), null, up);
            if (flat) b.Tube(Skin, new[] { R(x * s, 0.115f, -0.01f, 0.033f, 0.037f, 0.036f), R(x * s, 0.075f, -0.002f, 0.034f, 0.05f, 0.036f), R(x * s, 0.045f, 0.01f, 0.036f, 0.085f, 0.045f) }, 0.02f, 16, -1, 0.004f, Ankle);
            else b.Tube(Shoe, new[] { R(x * s, 0.07f, -0.008f, 0.041f * g, 0.05f, 0.046f), R(x * s, boot ? 0.14f : 0.1f, -0.01f, 0.041f * g, 0.043f, 0.044f) }, 0.02f, 18, -1, 0.0f, Ankle);
            if (!flat && !boot && b.lod == 0) for (int i = 0; i < 4; i++) { float z = 0.03f + i * 0.0175f, y = sole + 0.004f + Mathf.Lerp(0.0705f, 0.049f, i / 3f) + 0.001f; b.Tube(Accent, new[] { new Ring { c = new Vector3((x - 0.018f) * s, y - 0.0055f, z * g - 0.012f), rx = 0.003f, rf = 0.003f, rb = 0.003f, sq = 2 }, new Ring { c = new Vector3(x * s, y, z * g - 0.012f), rx = 0.003f, rf = 0.003f, rb = 0.003f, sq = 2 }, new Ring { c = new Vector3((x + 0.018f) * s, y - 0.0055f, z * g - 0.012f), rx = 0.003f, rf = 0.003f, rb = 0.003f, sq = 2 } }, 0.02f, 5, 0.001f, 0.001f, _ => On(foot), null, up); }
        }

        // ---------------------------------------------------------------- prefab
        static GameObject Prefab(string name, Look l, Material mat)
        {
            float W = l.woman ? 0.87f : 1f; var pos = new[] { new Vector3(0, 0.96f, 0), new Vector3(0, 1.1f, 0), new Vector3(0, 1.52f, 0), new Vector3(0.176f * W, 1.41f, 0), new Vector3(0.2f * W, 1.15f, 0), new Vector3(-0.176f * W, 1.41f, 0), new Vector3(-0.2f * W, 1.15f, 0), new Vector3(0.095f * W, 0.93f, 0), new Vector3(0.1f * W, 0.51f, 0), new Vector3(0.1f * W, 0.09f, 0), new Vector3(-0.095f * W, 0.93f, 0), new Vector3(-0.1f * W, 0.51f, 0), new Vector3(-0.1f * W, 0.09f, 0) };
            var root = new GameObject(name); var bones = new Transform[13]; for (int i = 0; i < 13; i++) { bones[i] = new GameObject(BoneNames[i]).transform; bones[i].SetParent(Parents[i] < 0 ? root.transform : bones[Parents[i]], false); bones[i].position = pos[i]; }
            var bind = new Matrix4x4[13]; for (int i = 0; i < 13; i++) bind[i] = bones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
            var rs = new SkinnedMeshRenderer[2];
            for (int lod = 0; lod < 2; lod++)
            {
                var b = new Body { lod = lod }; Build(b, l); var mesh = b.mb.ToMesh(name); mesh.boneWeights = b.w.ToArray(); mesh.bindposes = bind; mesh.RecalculateBounds(); Debug.Log($"[BurningTires] person {name} lod{lod}: {b.mb.Triangles} triangles"); mesh = GenAssets.SaveMesh(mesh, $"Ped_{name}_{lod}");
                var go = new GameObject("Body" + lod, typeof(SkinnedMeshRenderer)); go.transform.SetParent(root.transform, false); var r = rs[lod] = go.GetComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = bones; r.rootBone = bones[0]; r.sharedMaterial = mat; r.updateWhenOffscreen = false; r.localBounds = new Bounds(new Vector3(0, -0.1f, 0), new Vector3(1.4f, 2.2f, 1.4f)); r.quality = SkinQuality.Bone2; r.shadowCastingMode = ShadowCastingMode.On;
            }
            var g = root.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(0.28f, new Renderer[] { rs[0] }), new LOD(0.008f, new Renderer[] { rs[1] }) }); g.RecalculateBounds();
            var person = root.AddComponent<Person>(); person.bones = bones; person.hipsBase = bones[0].localPosition; person.bodies = rs; person.woman = l.woman; person.jeans = l.low == Lower.Jeans || l.low == Lower.Slim;
            System.IO.Directory.CreateDirectory(GenAssets.PrefabDir); var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{GenAssets.PrefabDir}/{name}.prefab"); UnityEngine.Object.DestroyImmediate(root); return prefab;
        }

        public static void Ellipsoid(MeshBuilder mb, int sub, Vector3 c, Vector3 r, int segs, int rings)
        {
            var pts = new Vector3[rings + 1, segs]; var uvs = new Vector2[rings + 1, segs];
            for (int i = 0; i <= rings; i++) { float lat = Mathf.Lerp(Mathf.PI / 2, -Mathf.PI / 2, i / (float)rings) * 0.985f; for (int j = 0; j < segs; j++) { float lon = j / (float)segs * Mathf.PI * 2f; pts[i, j] = c + Vector3.Scale(new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)), r); uvs[i, j] = new Vector2(j / (float)segs, i / (float)rings); } }
            int from = mb.v.Count; mb.Grid(sub, pts, uvs, true); int mid = from + (mb.v.Count - from) / 2; if (mb.v.Count > from && Vector3.Dot(mb.n[mid], mb.v[mid] - c) < 0f) mb.FlipFrom(from, sub);
        }
    }
}
