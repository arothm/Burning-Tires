using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The parts of a car that are seen up close: the cabin with real pillars and framed glass,
    // lamps with projectors and light guides under a clear cover, wheels with lofted spokes, and a
    // cabin of rounded, padded shapes. CarGen builds the shell and puts the car together.
    public static partial class CarGen
    {
        static readonly Vector2 HEAD_BRIGHT = new Vector2(0.3f, 0.45f), HEAD_STRIP = new Vector2(0.5f, 0.89f), TAIL_BRIGHT = new Vector2(0.5f, 0.5f);

        // ---------------------------------------------------------------- surface helpers
        static float[] Steps(float a, float b, int n) { var o = new float[n + 1]; for (int i = 0; i <= n; i++) o[i] = Lerp(a, b, i / (float)n); return o; }
        static float[] Join(params float[][] parts)
        {
            var o = new List<float>();
            foreach (var p in parts) foreach (float x in p) if (o.Count == 0 || x > o[o.Count - 1] + 1e-4f) o.Add(x);
            return o.ToArray();
        }

        // A patch over listed parameters, with a material per cell (-1 leaves a hole). dir: roughly
        // where it faces. lining > 0 also builds the inside of every opaque cell that far in, so
        // pillars and the roof exist when seen through the glass.
        static void Panel(MeshBuilder mb, Func<float, float, Vector3> fn, float[] us, float[] vs, Func<float, float, int> sub, Vector3 dir, float lining = 0f, Func<float, float, Vector2> uv = null)
        {
            int nu = us.Length, nv = vs.Length;
            var p = new Vector3[nv, nu]; var t = new Vector2[nv, nu]; var c = new int[nv, nu];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    p[j, i] = fn(us[i], vs[j]);
                    t[j, i] = uv != null ? uv(us[i], vs[j]) : CLEAN;
                    c[j, i] = i < nu - 1 && j < nv - 1 ? sub((us[i] + us[i + 1]) / 2, (vs[j] + vs[j + 1]) / 2) : -1;
                }
            var n = MeshBuilder.GridNormals(p, false, false);
            Vector3 avg = Vector3.zero; foreach (var x in n) avg += x;
            bool flip = Vector3.Dot(avg, dir) < 0f;
            mb.Grid(0, p, t, false, flip, c);
            if (lining <= 0f) return;
            var q = new Vector3[nv, nu]; var d = new int[nv, nu];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    q[j, i] = p[j, i] - (flip ? -n[j, i] : n[j, i]) * lining;
                    d[j, i] = c[j, i] >= 0 && c[j, i] != GLASS ? INTERIOR : -1;
                    t[j, i] = new Vector2(q[j, i].x + q[j, i].z, q[j, i].y + q[j, i].z);
                }
            mb.Grid(0, q, t, false, !flip, d);
        }

        // the rounded edge where two panels meet: a curve from P0 to P3 that is pulled to the corner R
        static void Fillet(MeshBuilder mb, int sub, Func<float, (Vector3 p0, Vector3 r, Vector3 p3)> at, float[] ts, int seg, Vector3 dir, float lining = 0f)
        {
            Vector3 F(float v, float t)
            {
                var (p0, r, p3) = at(t);
                Vector3 a = Vector3.Lerp(p0, r, 0.62f), b = Vector3.Lerp(p3, r, 0.62f); float m = 1f - v;
                return p0 * (m * m * m) + a * (3f * m * m * v) + b * (3f * m * v * v) + p3 * (v * v * v);
            }
            Panel(mb, F, Steps(0, 1, seg), ts, (_, _) => sub, dir, lining);
        }

        // a box with rounded edges and softly crowned faces (a superellipsoid): cushions, housings
        static float boxDetail = 1f; // mesh density of the rounded boxes
        static void RoundBox(MeshBuilder mb, int sub, Vector3 c, Vector3 size, Quaternion rot, float edge = 0.3f, int seg = 20, int rings = 10, Vector2? uvAt = null)
        {
            if (boxDetail < 1f) { seg = Mathf.Max(8, Mathf.RoundToInt(seg * boxDetail)); rings = Mathf.Max(4, Mathf.RoundToInt(rings * boxDetail)); }
            float Pw(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), edge);
            var p = new Vector3[rings + 1, seg]; var t = new Vector2[rings + 1, seg];
            for (int i = 0; i <= rings; i++)
            {
                float la = Lerp(Mathf.PI / 2, -Mathf.PI / 2, i / (float)rings);
                for (int j = 0; j < seg; j++)
                {
                    float lo = (j + 0.5f) / seg * Mathf.PI * 2f;
                    var q = new Vector3(Pw(Mathf.Cos(la)) * Pw(Mathf.Cos(lo)), Pw(Mathf.Sin(la)), Pw(Mathf.Cos(la)) * Pw(Mathf.Sin(lo)));
                    if (i == 0 || i == rings) q = new Vector3(0, i == 0 ? 1f : -1f, 0);
                    q = Vector3.Scale(q, size * 0.5f);
                    p[i, j] = c + rot * q;
                    t[i, j] = uvAt ?? new Vector2(q.x + q.z, q.y + q.z);
                }
            }
            int from = mb.v.Count;
            mb.Grid(sub, p, t, true);
            int mid = from + seg * (rings / 2);
            if (Vector3.Dot(mb.n[mid], mb.v[mid] - c) < 0f) mb.FlipFrom(from, sub);
            // the two poles are single points: give them the axis as their normal
            var inv = Quaternion.Inverse(rot);
            for (int i = from; i < mb.v.Count; i++) { var l = inv * (mb.v[i] - c); if (l.x * l.x + l.z * l.z < 1e-10f) mb.n[i] = rot * (l.y > 0f ? Vector3.up : Vector3.down); }
        }

        // rounds the corners of a (0..1, 0..1) patch: k 0 = rectangle, 1 = ellipse
        static Func<float, float, Vector3> Round(Func<float, float, Vector3> fn, float k) => (a, b) =>
        {
            float x = a * 2f - 1f, y = b * 2f - 1f;
            float X = x * Mathf.Sqrt(1f - 0.5f * k * y * y * x * x), Y = y * Mathf.Sqrt(1f - 0.5f * k * x * x * y * y);
            return fn(X * 0.5f + 0.5f, Y * 0.5f + 0.5f);
        };

        // an air opening: mesh in a thick rounded frame, with slats in front of it
        static void Vent(MeshBuilder mb, Func<float, float, Vector3> fn, Vector3 dir, int nu, int nv, int lod, int slats, float frame = 0.009f, int frameSub = TRIM, float round = 0.55f)
        {
            var g = Round(fn, round);
            mb.Patch(DARK, g, nu, nv, dir, lod == 0 ? 0.004f : 0.014f, new Vector4(0, 0, 6, 1.5f));
            if (lod > 0) return;
            for (int i = 1; i <= slats; i++)
            {
                float v = i / (slats + 1f); var p = new List<Vector3>();
                for (int j = 0; j <= 18; j++) { float u = Lerp(0.015f, 0.985f, j / 18f); p.Add(g(u, v) + NormalOf(g, u, v, dir) * 0.007f); }
                mb.Tube(TRIM, p, 0.0055f, 6, 1);
            }
            var e = new List<Vector3>();
            void Edge(float u0, float v0, float u1, float v1) { for (int i = 0; i < 14; i++) { float u = Lerp(u0, u1, i / 14f), v = Lerp(v0, v1, i / 14f); e.Add(g(u, v) + NormalOf(g, u, v, dir) * 0.005f); } }
            Edge(0, 0, 1, 0); Edge(1, 0, 1, 1); Edge(1, 1, 0, 1); Edge(0, 1, 0, 0); e.Add(e[0]);
            mb.Tube(frameSub, e, frame, 8, 1, frameSub == PAINT ? CLEAN : (Vector2?)null);
        }

        static Vector3 NormalOf(Func<float, float, Vector3> f, float u, float v, Vector3 dir)
        {
            const float e = 0.02f;
            var n = Vector3.Cross(f(Mathf.Min(1, u + e), v) - f(Mathf.Max(0, u - e), v), f(u, Mathf.Min(1, v + e)) - f(u, Mathf.Max(0, v - e))).normalized;
            return Vector3.Dot(n, dir) < 0f ? -n : n;
        }

        // ---------------------------------------------------------------- the cabin
        // Key lines per side: A the windscreen's foot, B the front corner of the roof, C its rear
        // corner, D the foot of the rear window. The belt runs D-A along the body, the rail C-B
        // along the roof. Glass, pillars and roof are panels between these lines with rounded edges.
        public class Cabin
        {
            readonly CarShape S; readonly CarBody B;
            public readonly float zA, zB, zC, zD, half;
            public readonly bool midEngine;
            public float BowA = 0.17f, BowB = 0.06f, BowC = 0.05f, BowD = 0.07f, Crown = 0.045f;

            public Cabin(CarShape s)
            {
                S = s; B = s.B; half = B.width / 2;
                zA = S.ZOf(B.uWB); zB = S.ZOf(B.uRF); zC = S.ZOf(B.uRR); zD = S.ZOf(B.uRB);
                midEngine = B.uRR > 0.34f && B.roofHeight < 1.2f;
                if (B.roofHeight < 1.2f) { Crown = 0.035f; BowA = 0.24f; }
            }

            public Vector3 Belt(float z)
            {
                float u = S.UOf(z);
                // measured without the wheel flares, so the glass line stays a clean curve
                float t = Mathf.InverseLerp(zD, zA, z), w = half * B.cabinWidth * (0.965f - 0.05f * (1f - t) * (1f - t) - 0.015f * t * t);
                float nx = Mathf.Min(0.97f, w / S.Hw(u));
                var p = S.Surf(u, nx, S.NyTop(nx));
                p.z = z; p.y -= 0.004f;
                return p;
            }
            public Vector3 Rail(float z)
            {
                float t = Mathf.InverseLerp(zC, zB, z);
                return new Vector3(half * B.roofWidth * Lerp(0.93f, 0.975f, t), B.roofHeight - Crown + 0.012f * Mathf.Sin(Mathf.PI * t) - 0.012f * (1f - t), z);
            }
            static float Barrel(float b) => 0.028f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(b));
            float Dome(float a) => Crown * (1f - Mathf.Pow(Mathf.Abs(a), 2.3f));

            // a: 0 rear .. 1 front, b: 0 belt .. 1 rail
            public Vector3 Side(float a, float b, float side)
            {
                var p = Vector3.Lerp(Belt(Lerp(zD, zA, a)), Rail(Lerp(zC, zB, a)), b);
                p.x = (p.x + Barrel(b)) * side;
                return p;
            }
            public Vector3 Corner(bool front, float b, float side) => Side(front ? 1f : 0f, b, side);

            Vector3 Screen(float a, float b, float zLow, float zHigh, float bowLow, float bowHigh, float bulge)
            {
                var lo = Belt(zLow); var hi = Rail(zHigh);
                float sq = 1f - a * a;
                var p = new Vector3(a * lo.x, 0, zLow + bowLow * sq);
                // between the corners the foot follows the bonnet or the boot
                p.y = Lerp(S.TopPoint(p.x, p.z).y - 0.012f, lo.y, Mathf.Pow(Mathf.Abs(a), 6f));
                var q = new Vector3(a * hi.x, hi.y + Dome(a), zHigh + bowHigh * sq);
                var r = Vector3.Lerp(p, q, b);
                r.x += a * Mathf.Abs(a) * Barrel(b);
                var s = q - p; var n = new Vector3(0, Mathf.Abs(s.z), Mathf.Sign(bowLow) * s.y).normalized;
                return r + n * (bulge * Mathf.Sin(Mathf.PI * Mathf.Clamp01(b)) * (1f - Mathf.Pow(Mathf.Abs(a), 5f)));
            }
            public Vector3 Front(float a, float b) => Screen(a, b, zA, zB, BowA, BowB, 0.034f);
            public Vector3 Rear(float a, float b) => Screen(a, b, zD, zC, -BowD, -BowC, 0.022f);
            // t: 0 windscreen .. 1 rear window
            public Vector3 Roof(float a, float t)
            {
                float sq = 1f - a * a, z = Lerp(zB + BowB * sq, zC - BowC * sq, t);
                var r = Rail(Lerp(zB, zC, t));
                return new Vector3(a * r.x, r.y + Dome(a) + 0.006f * Mathf.Sin(Mathf.PI * t) * sq, z);
            }
        }

        static void Greenhouse(MeshBuilder mb, CarShape S, int lod)
        {
            var B = S.B; var C = new Cabin(S);
            int D(int a, int b, int c) => lod == 0 ? a : lod == 1 ? b : c;
            float lin = lod == 0 ? 0.022f : 0f;
            const float wa = 0.94f, wb = 0.95f, ra = 0.9f, sa = 0.968f, sb = 0.925f, roofA = 0.92f, t0 = 0.045f, t1 = 0.955f, sr = 0.03f;

            // windscreen: clear glass inside a black printed border
            var fa = Join(Steps(-wa, -wa + 0.05f, 1), Steps(-wa + 0.05f, wa - 0.05f, D(20, 8, 4)), Steps(wa - 0.05f, wa, 1));
            Panel(mb, C.Front, fa, Join(new[] { 0f, 0.075f }, Steps(0.075f, wb - 0.055f, D(9, 4, 2)), new[] { wb }),
                (a, b) => Mathf.Abs(a) > wa - 0.05f || b < 0.075f || b > wb - 0.055f ? TRIM : GLASS, new Vector3(0, 0.6f, 1f), lin);

            // rear window; on mid-engined cars a glazed upper part over a louvred engine cover
            var ba = Join(Steps(-ra, -ra + 0.055f, 1), Steps(-ra + 0.055f, ra - 0.055f, D(16, 6, 4)), Steps(ra - 0.055f, ra, 1));
            if (C.midEngine)
                Panel(mb, C.Rear, ba, Join(Steps(0f, 0.6f, D(16, 6, 2)), new[] { 0.6f, 0.66f }, Steps(0.66f, wb - 0.06f, D(4, 2, 1)), new[] { wb }),
                    (a, b) => Mathf.Abs(a) > ra - 0.055f ? PAINT : b < 0.6f ? (lod == 0 && Mathf.FloorToInt(b / 0.6f * 16f) % 2 == 0 ? DARK : lod == 0 ? PAINT : DARK) : b < 0.66f || b > wb - 0.06f ? TRIM : GLASS, new Vector3(0, 1f, -0.5f), lin);
            else
                Panel(mb, C.Rear, ba, Join(new[] { 0f, 0.08f }, Steps(0.08f, wb - 0.06f, D(8, 3, 2)), new[] { wb }),
                    (a, b) => Mathf.Abs(a) > ra - 0.055f || b < 0.08f || b > wb - 0.06f ? TRIM : GLASS, new Vector3(0, 0.6f, -1f), lin);

            // roof
            Panel(mb, C.Roof, Steps(-roofA, roofA, D(20, 8, 4)), Steps(t0, t1, D(12, 5, 2)), (_, _) => PAINT, Vector3.up, lin);
            // front and rear edges of the roof
            var ea = Steps(-wa, wa, D(20, 8, 4)); var er = Steps(-ra, ra, D(16, 6, 4));
            Fillet(mb, PAINT, a => (C.Front(a, wb), C.Roof(a / wa, 0f), C.Roof(a / wa * roofA, t0)), ea, D(4, 2, 1), new Vector3(0, 1f, 0.6f), lin);
            Fillet(mb, PAINT, a => (C.Rear(a, wb), C.Roof(a / ra, 1f), C.Roof(a / ra * roofA, t1)), er, D(4, 2, 1), new Vector3(0, 1f, -0.6f), lin);

            // where the B-pillar and the rear pillar stand, as shares of the belt
            float len = C.zA - C.zD, aB = Mathf.Clamp((S.ZOf(B.uB) - C.zD) / len, 0.3f, 0.75f), bp = 0.042f / len;
            float aC = C.midEngine ? aB - bp * 2f : Mathf.Clamp(0.15f / len, 0.05f, 0.14f);
            const float rim = 0.045f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                int side = sd; var outw = new Vector3(sd, 0.25f, 0);
                float ed = 0.018f / len;
                var us = Join(Steps(0.03f, aC, D(3, 2, 1)), new[] { aC + ed }, Steps(aC + ed, Mathf.Max(aC + ed, aB - bp), D(8, 3, 1)), new[] { aB + bp }, Steps(aB + bp, sa - ed, D(8, 3, 1)), new[] { sa });
                Panel(mb, (a, b) => C.Side(a, b, side), us, Join(new[] { 0f, rim }, Steps(rim, sb - rim, D(7, 3, 1)), new[] { sb }), (a, b) =>
                {
                    if (a < aC) return PAINT;
                    if (Mathf.Abs(a - aB) < bp || a < aC + ed || a > sa - ed || b < rim || b > sb - rim) return TRIM;
                    return GLASS;
                }, outw, lin);
                // A-pillar, rear pillar and the long edge over the doors
                Fillet(mb, PAINT, b => (C.Front(wa * side, b * wb), C.Corner(true, b, side), C.Side(sa, b * sb, side)), Steps(0f, 1f, D(10, 4, 2)), D(6, 3, 1), outw + new Vector3(0, 0.3f, 0.8f), lin);
                Fillet(mb, PAINT, b => (C.Rear(ra * side, b * wb), C.Corner(false, b, side), C.Side(sr, b * sb, side)), Steps(0f, 1f, D(10, 4, 2)), D(6, 3, 1), outw + new Vector3(0, 0.3f, -0.8f), lin);
                Fillet(mb, PAINT, t => (C.Roof(roofA * side, Lerp(t0, t1, t)), Vector3.Scale(C.Rail(Lerp(C.zB, C.zC, t)), new Vector3(side, 1, 1)), C.Side(Lerp(sa, sr, t), sb, side)), Steps(0f, 1f, D(16, 6, 2)), D(6, 3, 1), outw + Vector3.up, lin);

                // the three edges meet in a rounded corner at each end of the roof
                Vector3 Bz(Vector3 p0, Vector3 k, Vector3 p3, float v) { Vector3 a = Vector3.Lerp(p0, k, 0.62f), b = Vector3.Lerp(p3, k, 0.62f); float m = 1f - v; return p0 * (m * m * m) + a * (3f * m * m * v) + b * (3f * m * v * v) + p3 * (v * v * v); }
                foreach (bool front in new[] { true, false })
                {
                    Vector3 K = C.Corner(front, 1f, side), P = front ? C.Front(wa * side, wb) : C.Rear(ra * side, wb), T = C.Roof(roofA * side, front ? t0 : t1), Q = C.Side(front ? sa : sr, sb, side);
                    Panel(mb, (x, v) => Bz(Bz(P, K, T, x), K, Q, v), Steps(0, 1, D(6, 3, 1)), Steps(0, 0.999f, D(6, 3, 1)), (_, _) => PAINT, outw + new Vector3(0, 1f, front ? 0.7f : -0.7f));
                }

                if (lod > 0) continue;
                // bright strip and rubber along the belt
                var belt = new List<Vector3>(); var rubber = new List<Vector3>();
                for (int i = 0; i <= 40; i++) { var q = C.Side(Lerp(0.02f, 0.995f, i / 40f), 0f, side); belt.Add(q + new Vector3(sd * 0.007f, 0.004f, 0)); rubber.Add(q + new Vector3(sd * 0.002f, 0.014f, 0)); }
                mb.Tube(CHROME, belt, 0.0065f, 6, 1); mb.Tube(UNDER, rubber, 0.007f, 6, 1);
            }
            if (lod > 0)
            {
                // no cabin at this distance: a dark floor keeps the paint below the glass out of sight
                Panel(mb, (a, b) => { float z = Lerp(C.zD + 0.03f, C.zA - 0.02f, b); var e = C.Belt(z); var q = S.TopPoint(a * e.x * 0.97f, z); q.y += 0.012f; return q; }, Steps(-1f, 1f, D(8, 6, 4)), Steps(0f, 1f, D(8, 6, 3)), (_, _) => INTERIOR, Vector3.up);
                return;
            }

            // cowl panel at the foot of the windscreen, wipers parked on the glass
            mb.Patch(DARK, (a, b) => { float k = Lerp(-0.88f, 0.88f, a); var foot = C.Front(k, 0f); return S.TopPoint(foot.x, foot.z + Lerp(-0.02f, 0.055f, b)); }, 20, 2, Vector3.up, 0.004f, new Vector4(0, 0, 10, 0.6f));
            foreach (var (a0, a1) in new[] { (-0.66f, -0.04f), (0.0f, 0.62f) })
            {
                var arm = new List<Vector3>(); var blade = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f; var q = C.Front(Lerp(a0, a1, t), Lerp(0.035f, 0.1f, t));
                    var n = NormalOf((x, y) => C.Front(x * 2f - 1f, y), Lerp(a0, a1, t) * 0.5f + 0.5f, Lerp(0.035f, 0.1f, t), new Vector3(0, 1, 1));
                    blade.Add(q + n * 0.012f); if (i <= 5) arm.Add(q + n * 0.028f);
                }
                mb.Tube(TRIM, blade, 0.007f, 5, 1); mb.Tube(TRIM, arm, 0.006f, 5, 1);
            }
            // shark-fin antenna
            float zFin = Lerp(C.zB, C.zC, 0.88f); var top = C.Roof(0f, 0.88f);
            var fin = new[] { new Vector2(0, 0), new Vector2(0.16f, 0), new Vector2(0.06f, 0.035f), new Vector2(0.02f, 0.055f), new Vector2(0, 0.05f) };
            mb.Extrude(TRIM, fin, 0.035f, Matrix4x4.TRS(new Vector3(0.0175f, top.y - 0.004f, zFin), Quaternion.Euler(0, -90, 0), Vector3.one), true, true, true, CLEAN);
        }

        // ---------------------------------------------------------------- contact shadow
        // The soft dark patch under a parked car: lamps indoors cast it only in part, and phones
        // have no lamp shadows at all. Off by default; the game shows it on standing cars.
        // the soft shadow under a parked car: its picture and material
        static Material ContactShadow(CarBody B)
        {
            const int N = 128;
            var px = new Color[N * N];
            float rx = (B.track + 0.2f) / (B.width * 1.3f), rz = B.wheelbase / (B.length * 1.16f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float body = (1f - CarShape.Smooth(0.68f, 1f, Mathf.Abs(u))) * (1f - CarShape.Smooth(0.78f, 1f, Mathf.Abs(v))), tyre = 0f;
                    foreach (float a in new[] { -rx, rx }) foreach (float b in new[] { -rz, rz }) tyre = Mathf.Max(tyre, 1f - CarShape.Smooth(0.03f, 0.2f, new Vector2((u - a) * 0.75f, (v - b) * 1.35f).magnitude));
                    px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(body * 0.8f + tyre * 0.45f * Mathf.Clamp01(body * 4f + 0.2f)));
                }
            return Shared("contact", () => { var c = GenAssets.Unlit("Car_Contact", new Color(0f, 0f, 0f, 0.92f), TextureGen.WriteRect("Car_Contact", px, N, N, true, true), false); c.renderQueue = 2990; return c; });
        }

        public static void AddContact(GameObject car, CarBody B)
        {
            if (car.transform.Find("Contact")) return;
            var m = ContactShadow(B);
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); go.name = "Contact";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(car.transform, false);
            go.transform.localPosition = new Vector3(0, 0.004f, B.axleShift * 0.5f); go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = new Vector3(B.width * 1.3f, B.length * 1.16f, 1f);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            go.SetActive(false);
        }

        [MenuItem("Burning Tires/Add Contact Shadows")]
        public static void AddContactsNow() { AddContacts(CarCatalog.Sync()); AssetDatabase.SaveAssets(); GenAssets.RepairGlow(); Debug.Log("[BurningTires] contact shadows added"); }

        // adds it to the prefabs on disk without rebuilding the cars
        public static void AddContacts(CarRoster roster)
        {
            foreach (var c in roster.cars) if (c) { ContactShadow(c.body); break; } // kept cars still need its picture
            foreach (var c in roster.cars)
            {
                if (!c || !c.prefab || c.prefab.transform.Find("Contact")) continue;
                string path = AssetDatabase.GetAssetPath(c.prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                AddContact(root, c.body);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- lamps
        // a raised clear cover whose edge comes down to the body all round
        static void Cover(MeshBuilder mb, int sub, Func<float, float, Vector3> fn, Vector3 dir, float height, int nu, int nv)
        {
            Vector3 F(float u, float v)
            {
                float k = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.PI * u)) * Mathf.Clamp01(Mathf.Sin(Mathf.PI * v)), 0.3f);
                return fn(u, v) + NormalOf(fn, u, v, dir) * (0.004f + height * k);
            }
            mb.Patch(sub, F, nu, nv, dir, 0f);
        }

        // a line of light laid on a lamp: (u, v) points on the lamp's surface
        static void Guide(MeshBuilder mb, int sub, Func<float, float, Vector3> fn, Vector3 dir, float u0, float v0, float u1, float v1, float r, float lift, Vector2 uv, int n = 14)
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= n; i++) { float u = Lerp(u0, u1, i / (float)n), v = Lerp(v0, v1, i / (float)n); p.Add(fn(u, v) + NormalOf(fn, u, v, dir) * lift); }
            mb.Tube(sub, p, r, 6, 1, uv);
        }

        static void Bezel(MeshBuilder mb, Func<float, float, Vector3> fn, Vector3 dir)
        {
            var p = new List<Vector3>();
            void Edge(float u0, float v0, float u1, float v1) { for (int i = 0; i < 10; i++) { float u = Lerp(u0, u1, i / 10f), v = Lerp(v0, v1, i / 10f); p.Add(fn(u, v) + NormalOf(fn, u, v, dir) * 0.004f); } }
            Edge(0, 0, 1, 0); Edge(1, 0, 1, 1); Edge(1, 1, 0, 1); Edge(0, 1, 0, 0); p.Add(p[0]);
            mb.Tube(TRIM, p, 0.0045f, 5, 1);
        }

        // height measured square to the lamp's length (slanted lamps are thinner than their edge)
        static float HeightOf(Func<float, float, Vector3> fn)
        {
            Vector3 l = (fn(0.8f, 0.5f) - fn(0.2f, 0.5f)).normalized, d = fn(0.5f, 1f) - fn(0.5f, 0f);
            return (d - l * Vector3.Dot(d, l)).magnitude;
        }

        static void HeadUnit(MeshBuilder mb, Func<float, float, Vector3> fn, bool led)
        {
            var dir = Vector3.forward;
            float w = Vector3.Distance(fn(0, 0.5f), fn(1, 0.5f)), h = HeightOf(fn);
            mb.Patch(TRIM, fn, 28, 10, dir, 0.006f);
            Bezel(mb, fn, dir);
            int n = Mathf.Clamp(Mathf.RoundToInt(w / Mathf.Max(0.07f, h * 1.15f)), 1, led ? 4 : 2);
            float r = Mathf.Min(h * 0.34f, w / n * 0.4f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.62f) / (n + 0.24f), v = 0.52f;
                var c = fn(u, v); var nn = NormalOf(fn, u, v, dir); var ax = Vector3.Slerp(nn, dir, 0.6f).normalized; var q = Quaternion.LookRotation(ax);
                c += nn * 0.006f;
                // bowl ring, dark throat, glass ball
                var ring = new List<Vector3>(); for (int k = 0; k <= 20; k++) { float a = k / 20f * Mathf.PI * 2; ring.Add(c + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.006f)); }
                mb.Tube(CHROME, ring, r * 0.13f, 6, 1);
                mb.Disc(TRIM, c + ax * 0.003f, ax, r, 18);
                int from = mb.v.Count;
                mb.Dome(HEAD, c + ax * 0.002f, q, new Vector3(r * 0.74f, r * 0.74f, r * 0.42f), 16, 5, HEAD_BRIGHT);
            }
            // daytime light: a line under the units that turns up at the outer end
            float g = Mathf.Clamp(h * 0.05f, 0.0035f, 0.007f);
            Guide(mb, HEAD, fn, dir, 0.05f, 0.1f, 0.94f, 0.12f, g, 0.01f, HEAD_STRIP); Guide(mb, HEAD, fn, dir, 0.94f, 0.12f, 0.965f, 0.84f, g, 0.01f, HEAD_STRIP, 6);
            Cover(mb, LENS, fn, dir, Mathf.Clamp(h * 0.16f, 0.008f, 0.016f), 16, 8);
        }

        // the same lamp seen from further away: dark housing, bright units, the light line
        static void HeadFar(MeshBuilder mb, Func<float, float, Vector3> fn, bool led, int lod)
        {
            var dir = Vector3.forward; int n = led ? 3 : 2;
            mb.Patch(TRIM, fn, lod == 1 ? 16 : 6, 3, dir, 0.012f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.62f) / (n + 0.24f), hu = led ? 0.07f : 0.11f;
                mb.Patch(HEAD, Round((a, b) => fn(Lerp(u - hu, u + hu, a), Lerp(0.32f, 0.76f, b)), 1f), 3, 3, dir, 0.016f, new Vector4(HEAD_BRIGHT.x, HEAD_BRIGHT.y, HEAD_BRIGHT.x, HEAD_BRIGHT.y));
            }
            mb.Patch(HEAD, (a, b) => fn(Lerp(0.05f, 0.95f, a), Lerp(0.07f, 0.15f, b)), 8, 1, dir, 0.016f, new Vector4(HEAD_STRIP.x, HEAD_STRIP.y, HEAD_STRIP.x, HEAD_STRIP.y));
        }

        static void TailUnit(MeshBuilder mb, Func<float, float, Vector3> fn, Vector3 dir)
        {
            float h = HeightOf(fn);
            mb.Patch(TAIL, fn, 28, 10, dir, 0.006f);
            Bezel(mb, fn, dir);
            float g = Mathf.Clamp(h * 0.07f, 0.004f, 0.009f);
            if (h > 0.035f)
            {
                Guide(mb, TAIL, fn, dir, 0.05f, 0.2f, 0.95f, 0.2f, g, 0.008f, TAIL_BRIGHT); Guide(mb, TAIL, fn, dir, 0.95f, 0.2f, 0.95f, 0.8f, g, 0.008f, TAIL_BRIGHT, 6); Guide(mb, TAIL, fn, dir, 0.95f, 0.8f, 0.05f, 0.8f, g, 0.008f, TAIL_BRIGHT);
            }
            else Guide(mb, TAIL, fn, dir, 0.03f, 0.5f, 0.97f, 0.5f, g, 0.007f, TAIL_BRIGHT);
            Cover(mb, LENS, fn, dir, 0.012f, 14, 6);
        }

        static LampAnchors Lamps(MeshBuilder mb, CarShape S, int lod)
        {
            var B = S.B; float hwm = B.width / 2;
            var an = new LampAnchors();
            float kk = lod == 0 ? 1f : 0.4f;
            int Nn(float v) => Mathf.Max(1, Mathf.RoundToInt(v * kk));
            var lamps = S.F.lamps;
            if (lamps != null && lamps.Length > 0)
            {
                bool headSet = false, tailSet = false;
                foreach (var e in lamps)
                {
                    bool centre = e.t == "cRear" || e.t == "cFront";
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        if (centre && sd < 0) continue;
                        var fn = LampFn(S, e, sd);
                        if (fn == null) continue;
                        if (e.t == "cRear" && e.a[1] > 0.3f && e.a[2] < 0.56f) { float drop = e.a[2] - 0.37f; fn = (u, v) => S.RearPoint(Lerp(-e.a[0], e.a[0], u) * hwm, Lerp(e.a[1], e.a[2], v) - drop); } // below the number plate, not across it
                        fn = Round(fn, 0.5f);
                        Vector3 dir = e.group == "head" ? Vector3.forward : e.group == "tail" ? Vector3.back : (e.t == "cFront" ? Vector3.forward : Vector3.back);
                        if (e.t == "side" || e.t == "wrap") dir = new Vector3(sd * 0.7f, 0, e.t == "wrap" ? -0.7f : 0);
                        int sub = ZoneSub(e.zone);
                        if (lod == 0 && e.zone == 0) HeadUnit(mb, fn, S.F.lampsLed);
                        else if (lod == 0 && e.zone == 1) TailUnit(mb, fn, dir);
                        else if (e.zone == 0) HeadFar(mb, fn, S.F.lampsLed, lod);
                        else
                        {
                            mb.Patch(sub, fn, lod == 2 ? 5 : 14, Nn(3), dir, lod == 0 ? 0.007f : 0.012f);
                            if (lod == 0) Cover(mb, LENS, fn, dir, 0.008f, 10, 4);
                        }
                        var c = fn(0.5f, 0.5f);
                        if (e.zone == 0 && !headSet) { if (sd < 0) an.headL = c; else an.headR = c; }
                        if (e.zone == 1 && !tailSet) { if (sd < 0) an.tailL = c; else an.tailR = c; }
                    }
                    if (e.zone == 0 && an.headR != Vector3.zero) headSet = true;
                    if (e.zone == 1 && an.tailR != Vector3.zero) tailSet = true;
                }
                if (an.headR == Vector3.zero) { an.headR = S.FrontPoint(0.6f * hwm, 0.65f); an.headL = Vector3.Scale(an.headR, new Vector3(-1, 1, 1)); }
                if (an.tailR == Vector3.zero) { an.tailR = S.RearPoint(0.6f * hwm, 0.75f); an.tailL = Vector3.Scale(an.tailR, new Vector3(-1, 1, 1)); }
                if (an.headL == Vector3.zero) an.headL = Vector3.Scale(an.headR, new Vector3(-1, 1, 1));
                if (an.tailL == Vector3.zero) an.tailL = Vector3.Scale(an.tailR, new Vector3(-1, 1, 1));
                return an;
            }
            // default platform layout
            bool muscle = B.noseP > 5;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                int side = sd;
                float x0 = muscle ? 0.5f : 0.46f, x1 = 0.93f, y0 = muscle ? 0.66f : 0.57f, y1 = muscle ? 0.86f : 0.79f, slant = muscle ? 0f : 0.05f;
                Func<float, float, Vector3> head = (a, b) => S.FrontPoint(side * (Lerp(x0, x1, a) + b * slant) * hwm, Lerp(y0 + (muscle ? 0f : 0.035f * a), y1 + (muscle ? 0f : 0.02f * a), b));
                Func<float, float, Vector3> tail = (a, b) => S.RearPoint(side * Lerp(0.42f, 0.97f, a) * hwm, Lerp(0.68f, 0.86f + a * 0.03f, b));
                head = Round(head, 0.5f); tail = Round(tail, 0.45f);
                if (lod == 0)
                {
                    HeadUnit(mb, head, S.F.lampsLed);
                    mb.Patch(IND, (a, b) => head(Lerp(0.955f, 0.995f, a), Lerp(0.2f, 0.8f, b)), 2, 3, Vector3.forward, 0.009f);
                    TailUnit(mb, (a, b) => tail(a, Lerp(0.38f, 1f, b)), Vector3.back);
                    mb.Patch(REV, (a, b) => tail(Lerp(0.02f, 0.34f, a), Lerp(0.04f, 0.32f, b)), 5, 2, Vector3.back, 0.008f);
                    mb.Patch(IND, (a, b) => tail(Lerp(0.37f, 0.98f, a), Lerp(0.04f, 0.32f, b)), 8, 2, Vector3.back, 0.008f);
                    Cover(mb, LENS, (a, b) => tail(a, Lerp(0f, 0.36f, b)), Vector3.back, 0.008f, 12, 4);
                    Bezel(mb, (a, b) => tail(a, Lerp(0f, 0.36f, b)), Vector3.back);
                }
                else
                {
                    HeadFar(mb, head, S.F.lampsLed, lod);
                    mb.Patch(TAIL, (a, b) => tail(a, Lerp(0.38f, 1f, b)), Nn(12), Nn(3), Vector3.back, 0.012f);
                    mb.Patch(IND, (a, b) => tail(Lerp(0.37f, 0.98f, a), Lerp(0.04f, 0.32f, b)), 2, 1, Vector3.back, 0.007f);
                    mb.Patch(REV, (a, b) => tail(Lerp(0.02f, 0.34f, a), Lerp(0.04f, 0.32f, b)), 2, 1, Vector3.back, 0.007f);
                }
                var hc = head(0.5f, 0.5f); var tc = tail(0.6f, 0.74f);
                if (sd < 0) { an.headL = hc; an.tailL = tc; } else { an.headR = hc; an.tailR = tc; }
            }
            // a thin red line joining the tail lamps
            mb.Patch(TRIM, (a, b) => S.RearPoint(Lerp(-0.42f, 0.42f, a) * hwm, Lerp(0.765f, 0.815f, b)), Nn(16), 1, Vector3.back, 0.005f);
            mb.Patch(TAIL, (a, b) => S.RearPoint(Lerp(-0.42f, 0.42f, a) * hwm, Lerp(0.78f, 0.8f, b)), Nn(16), 1, Vector3.back, 0.008f);
            return an;
        }

        // ---------------------------------------------------------------- roof spoiler
        // a lip that carries the roof line on past the rear window
        static void RoofLip(MeshBuilder mb, CarShape S, int lod)
        {
            var C = new Cabin(S);
            var sec = new[] { new Vector2(-0.05f, 0.004f), new Vector2(0.05f, 0.012f), new Vector2(0.15f, 0.006f), new Vector2(0.2f, -0.002f), new Vector2(0.208f, -0.01f), new Vector2(0.2f, -0.017f), new Vector2(0.1f, -0.024f), new Vector2(0f, -0.04f), new Vector2(-0.05f, -0.03f) };
            int n = lod == 0 ? 24 : 8; var p = new Vector3[n + 1, sec.Length]; var t = new Vector2[n + 1, sec.Length];
            for (int i = 0; i <= n; i++)
            {
                float a = Lerp(-1f, 1f, i / (float)n), e = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(a), 9f)), 0.5f);
                var o = C.Roof(a * 0.9f, 0.95f);
                for (int j = 0; j < sec.Length; j++) { p[i, j] = o + new Vector3(0, (sec[j].y + 0.012f) * e - 0.012f - sec[j].x * 0.1f, -sec[j].x * Lerp(0.35f, 1f, e)); t[i, j] = CLEAN; }
            }
            int from = mb.v.Count; mb.Grid(PAINT, p, t, true);
            Vector3 mid = C.Roof(0f, 0.95f) + new Vector3(0, -0.02f, -0.1f); float outward = 0f;
            for (int i = from; i < mb.v.Count; i++) outward += mb.n[i].y * (mb.v[i].y - mid.y);
            if (outward < 0f) mb.FlipFrom(from, PAINT);
            // high brake lamp under the lip
            if (lod == 0) RoundBox(mb, TAIL, C.Roof(0f, 0.95f) + new Vector3(0, -0.035f, -0.2f), new Vector3(0.3f, 0.012f, 0.014f), Quaternion.identity, 0.3f, 12, 6, TAIL_BRIGHT);
        }

        // ---------------------------------------------------------------- mirrors and handles
        static void Mirrors(MeshBuilder mb, CarShape S, int lod)
        {
            var C = new Cabin(S); int seg = lod == 0 ? 18 : 10, rings = lod == 0 ? 9 : 5;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var foot = C.Side(0.93f, 0.02f, sd);
                var hc = foot + new Vector3(sd * 0.145f, 0.075f, -0.015f);
                RoundBox(mb, TRIM, foot + new Vector3(sd * 0.055f, 0.022f, 0), new Vector3(0.13f, 0.026f, 0.055f), Quaternion.Euler(0, 0, sd * 24f), 0.4f, seg, rings);
                var q = Quaternion.Euler(0, sd * -8f, 0);
                RoundBox(mb, PAINT, hc + Vector3.up * 0.008f, new Vector3(0.205f, 0.125f, 0.105f), q, 0.52f, seg, rings, CLEAN);
                RoundBox(mb, TRIM, hc - Vector3.up * 0.022f, new Vector3(0.198f, 0.085f, 0.112f), q, 0.5f, seg, rings);
                if (lod > 0) continue;
                // the glass, set in the back of the housing, and a repeater lamp in its front edge
                RoundBox(mb, CHROME, hc + q * new Vector3(0, 0.0f, -0.05f), new Vector3(0.168f, 0.095f, 0.012f), q, 0.36f, 18, 6);
                RoundBox(mb, IND, hc + q * new Vector3(sd * 0.045f, -0.004f, 0.05f), new Vector3(0.1f, 0.01f, 0.016f), q * Quaternion.Euler(0, sd * 14f, 0), 0.4f, 12, 6);
            }
        }

        static void Handle(MeshBuilder mb, Vector3 p, float sd)
        {
            RoundBox(mb, PAINT, p + new Vector3(sd * 0.017f, 0, 0), new Vector3(0.016f, 0.024f, 0.185f), Quaternion.identity, 0.45f, 14, 8, CLEAN);
            foreach (float z in new[] { -0.075f, 0.075f }) RoundBox(mb, PAINT, p + new Vector3(sd * 0.007f, 0, z), new Vector3(0.028f, 0.02f, 0.022f), Quaternion.identity, 0.5f, 8, 6, CLEAN);
        }

        // ---------------------------------------------------------------- interior
        static void Interior(MeshBuilder mb, CarShape S)
        {
            var B = S.B; var C = new Cabin(S);
            float belt = C.Belt(S.ZOf(B.uB)).y, cabW = C.Belt(S.ZOf(B.uB)).x * 2f - 0.07f;
            float seatZ = (C.zB + S.ZOf(B.uB)) / 2 - (C.midEngine ? 0.18f : 0.3f);
            float floorY = B.rideHeight + 0.13f, dx = cabW * 0.235f;
            float z0 = (C.midEngine ? S.ZOf(B.uB) - 0.25f : C.zD) + 0.05f, z1 = C.zA + 0.05f;
            // seats scale to the headroom (low supercars get low-slung buckets)
            float k = Mathf.Clamp((B.roofHeight - 0.06f - floorY) / 1.12f, 0.7f, 1f), lean = -16f - (1f - k) * 34f;
            var I = Quaternion.identity;
            mb.Box(INTERIOR, new Vector3(0, floorY, (z0 + z1) / 2), new Vector3(cabW, 0.04f, z1 - z0));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // door cards with an armrest and a grab handle
                mb.Box(INTERIOR, new Vector3(sd * cabW / 2, (floorY + belt) / 2, (z0 + z1) / 2), new Vector3(0.04f, belt - floorY, z1 - z0));
                RoundBox(mb, INTERIOR, new Vector3(sd * (cabW / 2 - 0.05f), belt - 0.2f, seatZ + 0.22f), new Vector3(0.09f, 0.07f, 0.62f), I, 0.4f, 14, 8);
                RoundBox(mb, TRIM, new Vector3(sd * (cabW / 2 - 0.035f), belt - 0.055f, seatZ + 0.32f), new Vector3(0.05f, 0.03f, 0.5f), I, 0.4f, 12, 6);
                Seat(mb, new Vector3(sd * dx, floorY, seatZ), k, lean);
            }
            if (!C.midEngine)
            {
                float rearZ = seatZ - 0.82f;
                if (rearZ > z0 + 0.28f && k > 0.85f)
                {
                    RoundBox(mb, INTERIOR, new Vector3(0, floorY + 0.24f, rearZ), new Vector3(cabW * 0.86f, 0.18f, 0.5f), I, 0.3f, 22, 8);
                    RoundBox(mb, INTERIOR, new Vector3(0, floorY + 0.52f, rearZ - 0.24f), new Vector3(cabW * 0.86f, 0.58f, 0.16f), Quaternion.Euler(-16f, 0, 0), 0.3f, 22, 8);
                    foreach (float x in new[] { -0.32f, 0.32f }) RoundBox(mb, INTERIOR, new Vector3(x, floorY + 0.86f, rearZ - 0.34f), new Vector3(0.24f, 0.15f, 0.09f), Quaternion.Euler(-12f, 0, 0), 0.45f, 14, 8);
                }
                float shelfTop = belt - 0.05f, front = Mathf.Min(rearZ - 0.2f, C.zC);
                if (front > z0 + 0.1f) mb.Box(INTERIOR, new Vector3(0, shelfTop, (z0 + front) / 2), new Vector3(cabW, 0.03f, front - z0));
            }
            else
            {
                // bulkhead, with a narrower part under the roof
                mb.Box(INTERIOR, new Vector3(0, (floorY + belt) / 2 - 0.02f, z0), new Vector3(cabW * 0.9f, belt - floorY - 0.04f, 0.04f));
                mb.Box(INTERIOR, new Vector3(0, belt, z0), new Vector3(C.Rail(z0).x * 1.6f, 0.14f, 0.04f));
            }
            // dashboard: a padded top, a lower roll, a cluster hood and a centre screen
            float dz = Mathf.Min(C.zA - 0.1f, seatZ + 0.98f);
            RoundBox(mb, INTERIOR, new Vector3(0, belt - 0.045f, dz - 0.1f), new Vector3(cabW * 0.95f, 0.15f, 0.32f), I, 0.32f, 26, 10);
            RoundBox(mb, INTERIOR, new Vector3(0, belt - 0.05f, dz + 0.04f), new Vector3(cabW * 0.74f, 0.13f, 0.44f), I, 0.4f, 22, 8); // follows the bowed glass
            RoundBox(mb, INTERIOR, new Vector3(0, belt - 0.2f, dz - 0.04f), new Vector3(cabW * 0.95f, 0.22f, 0.38f), I, 0.35f, 22, 8);
            RoundBox(mb, TRIM, new Vector3(0, belt - 0.12f, dz - 0.215f), new Vector3(cabW * 0.92f, 0.018f, 0.06f), I, 0.4f, 18, 6);
            RoundBox(mb, INTERIOR, new Vector3(-dx, belt + 0.035f, dz - 0.14f), new Vector3(0.36f, 0.09f, 0.2f), I, 0.45f, 16, 8);
            RoundBox(mb, TRIM, new Vector3(0, belt + 0.035f, dz - 0.2f), new Vector3(0.27f, 0.15f, 0.016f), Quaternion.Euler(-14f, 0, 0), 0.2f, 18, 6);
            RoundBox(mb, INTERIOR, new Vector3(0, floorY + 0.2f, seatZ + 0.32f), new Vector3(0.23f, 0.3f, 0.95f), I, 0.3f, 16, 8);
            mb.Cylinder(CHROME, new Vector3(0, floorY + 0.34f, seatZ + 0.42f), new Vector3(0, floorY + 0.45f, seatZ + 0.4f), 0.008f, 0.008f, 8); RoundBox(mb, TRIM, new Vector3(0, floorY + 0.47f, seatZ + 0.395f), new Vector3(0.05f, 0.06f, 0.05f), I, 0.7f, 12, 8);
            // steering wheel: a flat-bottomed rim, three spokes, a padded hub, stalks
            var wc = new Vector3(-dx, belt - 0.015f, dz - 0.33f); var wr = Quaternion.Euler(-24f, 0, 0);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 28; i++) { float a = i / 28f * Mathf.PI * 2f; ring.Add(wc + wr * new Vector3(Mathf.Cos(a) * 0.178f, Mathf.Max(-0.142f, Mathf.Sin(a) * 0.178f), 0)); }
            mb.Tube(INTERIOR, ring, 0.016f, 8, 1);
            RoundBox(mb, INTERIOR, wc + wr * new Vector3(0, -0.01f, 0.012f), new Vector3(0.13f, 0.11f, 0.05f), wr, 0.5f, 16, 8);
            foreach (float a in new[] { 0f, 180f, 270f }) RoundBox(mb, TRIM, wc + wr * (Quaternion.Euler(0, 0, a) * new Vector3(0.115f, -0.008f, 0.01f)), new Vector3(0.12f, 0.03f, 0.014f), wr * Quaternion.Euler(0, 0, a), 0.4f, 10, 6);
            mb.Cylinder(TRIM, wc + wr * new Vector3(0, 0, 0.02f), wc + wr * new Vector3(0, 0, 0.24f), 0.035f, 0.045f, 12);
            // rear-view mirror
            var rv = C.Front(0f, 0.86f); RoundBox(mb, TRIM, rv + new Vector3(0, -0.06f, -0.07f), new Vector3(0.22f, 0.06f, 0.025f), Quaternion.Euler(8f, 0, 0), 0.4f, 16, 6);
        }

        static void Seat(MeshBuilder mb, Vector3 at, float k, float lean)
        {
            var q = Quaternion.Euler(lean, 0, 0);
            Vector3 hip = at + new Vector3(0, 0.27f * k, -0.17f);
            RoundBox(mb, INTERIOR, at + new Vector3(0, 0.2f * k, 0.08f), new Vector3(0.36f, 0.15f, 0.52f), Quaternion.Euler(-6f, 0, 0), 0.32f, 18, 8);
            RoundBox(mb, INTERIOR, hip + q * new Vector3(0, 0.29f * k, 0), new Vector3(0.36f, 0.62f * k, 0.13f), q, 0.32f, 18, 10);
            foreach (float s in new[] { -1f, 1f })
            {
                RoundBox(mb, INTERIOR, at + new Vector3(s * 0.21f, 0.235f * k, 0.08f), new Vector3(0.1f, 0.17f, 0.5f), Quaternion.Euler(-6f, 0, s * -10f), 0.5f, 12, 8);
                RoundBox(mb, INTERIOR, hip + q * new Vector3(s * 0.21f, 0.27f * k, 0.045f), new Vector3(0.1f, 0.52f * k, 0.16f), q * Quaternion.Euler(0, s * -16f, 0), 0.5f, 12, 8);
                mb.Cylinder(CHROME, hip + q * new Vector3(s * 0.05f, 0.58f * k, 0), hip + q * new Vector3(s * 0.05f, 0.68f * k, 0), 0.006f, 0.006f, 6, false, false);
            }
            RoundBox(mb, INTERIOR, hip + q * new Vector3(0, 0.725f * k, 0.012f), new Vector3(0.26f, 0.17f, 0.1f), q, 0.45f, 16, 8);
        }

        // ---------------------------------------------------------------- wheels (axis = local X, outer face +X)
        static float RimRadius(CarBody B, bool front = true) => B.RadiusAt(front) * Mathf.Clamp(B.RimAt(front) + 0.055f, 0.68f, 0.8f);

        // a spoke lofted along the radius: a crowned face, rounded shoulders, sides that go in
        static void Spoke(MeshBuilder mb, (float r, float ang, float x, float half)[] st, float depth, bool fine)
        {
            var sec = fine ? new[] { (-1f, -1f), (-1f, -0.28f), (-0.8f, -0.05f), (-0.4f, 0f), (0f, 0.03f), (0.4f, 0f), (0.8f, -0.05f), (1f, -0.28f), (1f, -1f) } : new[] { (-1f, -1f), (-0.8f, 0f), (0.8f, 0f), (1f, -1f) };
            int nv = fine ? 9 : 3;
            var p = new Vector3[nv, sec.Length]; var t = new Vector2[nv, sec.Length];
            for (int i = 0; i < nv; i++)
            {
                float f = i / (float)(nv - 1) * (st.Length - 1); int a = Mathf.Min(st.Length - 2, (int)f); float k = f - a;
                k = Mathf.Lerp(k, k * k * (3 - 2 * k), 0.5f);
                float r = Lerp(st[a].r, st[a + 1].r, k), an = Lerp(st[a].ang, st[a + 1].ang, k), x = Lerp(st[a].x, st[a + 1].x, k), h = Lerp(st[a].half, st[a + 1].half, k);
                Vector3 rad = new Vector3(0, Mathf.Cos(an), Mathf.Sin(an)), tan = new Vector3(0, -Mathf.Sin(an), Mathf.Cos(an));
                for (int j = 0; j < sec.Length; j++) { p[i, j] = rad * r + tan * (sec[j].Item1 * h) + Vector3.right * (x + sec[j].Item2 * depth); t[i, j] = new Vector2(sec[j].Item1 * h * 4f, r * 4f); }
            }
            int from = mb.v.Count;
            mb.Grid(RIM, p, t);
            int mid = from + sec.Length * (nv / 2) + sec.Length / 2;
            Vector3 sum = Vector3.zero; for (int i = from; i < mb.v.Count; i++) sum += mb.n[i];
            if (sum.x < 0f) mb.FlipFrom(from, RIM);
        }

        static void Spokes(MeshBuilder mb, string style, float Rr, float w, bool fine)
        {
            float r0 = 0.05f, r1 = Rr * 0.52f, r2 = Rr - 0.006f, xh = w * 0.52f, xm = w * 0.46f, xt = w * 0.8f;
            void One(float a, float hub, float mid, float tip, float h0, float h1, float h2, float depth) => Spoke(mb, new[] { (r0, a + hub, xh, h0), (r1, a + mid, xm, h1), (r2, a + tip, xt, h2) }, depth, fine);
            const float T = Mathf.PI * 2f;
            switch (style)
            {
                case "split5": for (int k = 0; k < 5; k++) { float a = k / 5f * T; One(a, -0.16f, -0.11f, -0.2f, 0.02f, 0.013f, 0.016f, 0.026f); One(a, 0.16f, 0.11f, 0.2f, 0.02f, 0.013f, 0.016f, 0.026f); } break;
                case "turbine": for (int k = 0; k < 12; k++) One(k / 12f * T, -0.1f, 0.06f, 0.3f, 0.014f, 0.013f, 0.022f, 0.022f); break;
                case "mesh": for (int k = 0; k < 10; k++) { float a = k / 10f * T; One(a, 0f, 0.05f, 0.31f, 0.012f, 0.0095f, 0.011f, 0.022f); One(a, 0f, -0.05f, -0.31f, 0.012f, 0.0095f, 0.011f, 0.022f); } break;
                default: for (int k = 0; k < 5; k++) { float a = k / 5f * T; One(a, 0f, 0f, 0f, 0.036f, 0.026f, 0.043f, 0.03f); } break;
            }
        }

        public static Mesh Wheel(CarSpec spec, float tw, int lod)
        {
            var B = spec.body;
            float R = B.wheelRadius, Rr = RimRadius(B), w = tw / 2;
            bool fine = lod == 0;
            var mb = new MeshBuilder(WHEEL_SUBS);
            mb.Lathe(TYRE, TyreProfile(R, Rr, w), fine ? 56 : 22, Vector3.zero, true, 1f, TYRE_V);
            // barrel (seen through the spokes), the stepped lip and a bead behind it
            mb.Cylinder(RIM, new Vector3(-tw * 0.43f, 0, 0), new Vector3(tw * 0.43f, 0, 0), Rr - 0.004f, Rr - 0.004f, fine ? 44 : 16, false, false, true);
            void RingAt(int sub, float x, float r, float thick, int sides) { var l = new List<Vector3>(); int n = fine ? 48 : 20; for (int k = 0; k <= n; k++) { float a = k / (float)n * Mathf.PI * 2; l.Add(new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r)); } mb.Tube(sub, l, thick, sides, 1); }
            RingAt(RIM, w * 0.86f, Rr - 0.003f, 0.0095f, fine ? 8 : 4);
            if (fine) RingAt(RIM, w * 0.74f, Rr - 0.012f, 0.006f, 6);
            Spokes(mb, string.IsNullOrEmpty(B.spokes) ? "five" : B.spokes, Rr, w, fine);
            float hx = w * 0.52f;
            mb.Cylinder(RIM, new Vector3(hx - 0.035f, 0, 0), new Vector3(hx + 0.004f, 0, 0), 0.074f, 0.066f, fine ? 28 : 12, false, true);
            if (fine)
            {
                for (int k = 0; k < 5; k++)
                {
                    float a = (k + 0.5f) / 5f * Mathf.PI * 2; var c = new Vector3(hx + 0.004f, Mathf.Cos(a) * 0.049f, Mathf.Sin(a) * 0.049f);
                    mb.Disc(WDARK, c + Vector3.right * 0.0004f, Vector3.right, 0.0135f, 14); mb.Cylinder(RIM, c, c + Vector3.right * 0.009f, 0.0092f, 0.0085f, 6, false, true);
                }
                mb.Dome(WDARK, new Vector3(hx + 0.002f, 0, 0), Quaternion.Euler(0, 90, 0), new Vector3(0.03f, 0.03f, 0.011f), 22, 5);
                mb.Cylinder(WDARK, new Vector3(w * 0.62f, Rr - 0.03f, 0), new Vector3(w * 0.62f + 0.03f, Rr - 0.014f, 0), 0.0045f, 0.003f, 6, false, true);
                // ventilated, drilled disc with a hat
                float Rd = Rr * 0.82f, xd = -w * 0.25f, th = 0.03f, hat = Rd * 0.46f;
                foreach (float s in new[] { -1f, 1f }) { mb.Cylinder(DISC, new Vector3(xd + s * th / 2, 0, 0), new Vector3(xd + s * th / 6, 0, 0), Rd, Rd, 48, false, false); mb.Disc(DISC, new Vector3(xd + s * th / 2, 0, 0), new Vector3(s, 0, 0), Rd, 48, null, hat); }
                mb.Cylinder(WDARK, new Vector3(xd - th / 6, 0, 0), new Vector3(xd + th / 6, 0, 0), Rd - 0.006f, Rd - 0.006f, 36, false, false);
                for (int k = 0; k < 14; k++) for (int j = 0; j < 3; j++) { float a = (k + j * 0.33f) / 14f * Mathf.PI * 2, rr = Lerp(hat + 0.02f, Rd - 0.014f, j / 2f); mb.Disc(WDARK, new Vector3(xd + th / 2 + 0.0004f, Mathf.Cos(a) * rr, Mathf.Sin(a) * rr), Vector3.right, 0.0042f, 7); }
                mb.Cylinder(WDARK, new Vector3(xd + th / 2, 0, 0), new Vector3(hx - 0.034f, 0, 0), hat, hat * 0.92f, 28, false, true);
            }
            // dark backplate so the inside of the wheel never shows the sky
            mb.Disc(WDARK, new Vector3(-w * 0.7f, 0, 0), Vector3.right, Rr - 0.01f, fine ? 24 : 12);
            return mb.ToMesh($"wheel_{R:0.00}_{tw:0.00}_{B.rimRatio:0.00}_{B.spokes}_{lod}");
        }
    }
}
