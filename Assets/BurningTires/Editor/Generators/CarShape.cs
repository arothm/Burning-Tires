using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The car body surface, ported from the three.js CarModel: one cross-section profile (nx, ny)
    // with creases, swept along the car (u: 0 = rear bumper, 1 = front bumper). Height comes from
    // a shoulder spline (deck, hood, nose) and a bottom spline; width from a superellipse plan with
    // fender flares that always cover the tyres; the wheel arches are cut out of the side, and the
    // nose and tail lean back toward the top as real bumpers do. Car space: +Z forward, +X right.
    public class CarShape
    {
        public readonly CarBody B;
        public readonly CarLook F;
        public readonly float L, zF, zR, archR;
        public readonly List<Vector2> sec = new List<Vector2>();   // expanded section (creases duplicated)
        public readonly List<int> secRaw = new List<int>();         // index in the base section
        public readonly List<float> secS = new List<float>();       // arc parameter 0..1
        public float secLen, sCrease;
        readonly Func<float, float> shoulder, bottom;
        public readonly float zDoorF, zDoorR, handleZ, hoodZ, bootU, fuelZ;
        public readonly Bulge[] bulges;

        // one side of the section, bottom centre -> roof centre; true marks a crease (split normals)
        static readonly (float nx, float ny, bool c)[] SECTION =
        {
            (0f, 0f, false), (0.45f, 0f, false), (0.8f, 0f, false), (0.9f, 0.02f, false), (0.94f, 0.06f, false), (0.955f, 0.13f, false),
            (0.962f, 0.22f, false), (0.966f, 0.28f, true), (0.99f, 0.325f, false), (0.998f, 0.4f, false), (1f, 0.48f, false), (0.998f, 0.57f, false),
            (0.994f, 0.65f, false), (0.991f, 0.71f, false), (0.99f, 0.755f, true), (0.978f, 0.79f, false), (0.957f, 0.845f, false), (0.918f, 0.9f, false),
            (0.848f, 0.945f, false), (0.725f, 0.979f, false), (0.55f, 1.001f, false), (0.35f, 1.015f, false), (0.16f, 1.023f, false), (0f, 1.025f, false),
        };

        // doubles the section above the sill (Catmull-Rom that stops at creases)
        static List<(float nx, float ny, bool c)> Refine(List<(float nx, float ny, bool c)> a)
        {
            var o = new List<(float, float, bool)>();
            for (int i = 0; i < a.Count; i++)
            {
                o.Add(a[i]);
                if (i >= a.Count - 1 || a[i].ny < 0.05f) continue;
                var p1 = a[i]; var p2 = a[i + 1];
                var p0 = p1.c || i == 0 ? p1 : a[i - 1]; var p3 = p2.c || i + 2 >= a.Count ? p2 : a[i + 2];
                float M(float q0, float q1, float q2, float q3) => (-q0 + 9f * q1 + 9f * q2 - q3) / 16f;
                float ny = Mathf.Clamp(M(p0.ny, p1.ny, p2.ny, p3.ny), Mathf.Min(p1.ny, p2.ny), Mathf.Max(p1.ny, p2.ny));
                o.Add((M(p0.nx, p1.nx, p2.nx, p3.nx), ny, false));
            }
            return o;
        }

        // which section points a level of detail keeps: the creases, the ends and every n-th
        public List<int> Pick(int lod)
        {
            var o = new List<int>(); int step = lod == 0 ? 1 : lod == 1 ? 2 : 6, last = secRaw[secRaw.Count - 1];
            for (int k = 0; k < sec.Count; k++)
            {
                bool crease = k > 0 && secRaw[k - 1] == secRaw[k] || k < sec.Count - 1 && secRaw[k + 1] == secRaw[k];
                if (lod == 0 || crease && (lod == 1 || k < sec.Count - 1 && secRaw[k + 1] == secRaw[k]) || secRaw[k] % step == 0 && !crease || secRaw[k] == last) o.Add(k);
            }
            return o;
        }

        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static Func<float, float> Spline(params Vector2[] k)
        {
            int n = k.Length;
            return u =>
            {
                if (u <= k[0].x) return k[0].y;
                if (u >= k[n - 1].x) return k[n - 1].y;
                int i = 0;
                while (u > k[i + 1].x) i++;
                Vector2 p0 = k[Mathf.Max(0, i - 1)], p1 = k[i], p2 = k[i + 1], p3 = k[Mathf.Min(n - 1, i + 2)];
                float h = p2.x - p1.x, t = (u - p1.x) / h;
                float m1 = (p2.y - p0.y) / (p2.x - p0.x) * h, m2 = (p3.y - p1.y) / (p3.x - p1.x) * h;
                float t2 = t * t, t3 = t2 * t;
                return (2 * t3 - 3 * t2 + 1) * p1.y + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2.y + (t3 - t2) * m2;
            };
        }

        public CarShape(CarSpec spec)
        {
            B = spec.body; F = spec.look ?? new CarLook();
            L = B.length;
            zF = B.wheelbase / 2 + B.axleShift;
            zR = -B.wheelbase / 2 + B.axleShift;
            archR = B.wheelRadius + 0.045f;
            float mid = (B.uRB + B.uWB) / 2;
            float nose = Mathf.Lerp(B.noseHeight, B.hoodHeight, 0.4f); // the leading edge of the bonnet, above an upright front
            shoulder = Spline(new Vector2(0, B.tailHeight * 0.982f), new Vector2(0.01f, B.tailHeight * 0.986f), new Vector2(0.03f, B.tailHeight * 0.996f), new Vector2(0.06f, B.tailHeight), new Vector2(B.uRB, B.deckHeight),
                new Vector2(mid, (B.deckHeight + B.hoodHeight) / 2 + 0.02f), new Vector2(B.uWB, B.hoodHeight),
                new Vector2(0.9f, Mathf.Lerp(nose, B.hoodHeight, 0.62f)), new Vector2(0.972f, nose + 0.01f), new Vector2(0.99f, nose - 0.001f), new Vector2(1f, nose - 0.008f));
            float rh = B.rideHeight;
            bottom = Spline(new Vector2(0, rh + 0.13f), new Vector2(0.07f, rh + 0.03f), new Vector2(0.16f, rh), new Vector2(0.86f, rh), new Vector2(0.95f, rh + 0.04f), new Vector2(1f, rh + 0.1f));

            // section variants per identity
            var s = new List<(float nx, float ny, bool c)>(SECTION);
            for (int i = 0; i < s.Count; i++)
            {
                var (nx, ny, c) = s[i];
                switch (F.section)
                {
                    case "round": nx -= 0.012f * Mathf.Exp(-Mathf.Pow((ny - 0.82f) / 0.1f, 2)); if (ny > 0.7f && ny < 0.8f) c = false; break;
                    case "square": if (ny > 0.05f && ny < 0.95f) nx += (1 - nx) * 0.55f; if (ny > 0.9f) nx = Mathf.Min(1f, nx * 1.03f); break;
                    case "taut": if (Mathf.Abs(ny - 0.57f) < 1e-5f) c = true; break;
                    case "faceted":
                        foreach (float v in new[] { 0.06f, 0.22f, 0.4f, 0.57f, 0.845f, 0.945f }) if (Mathf.Abs(ny - v) < 1e-5f) c = true;
                        if (ny > 0.3f && ny < 0.7f) nx = Mathf.Max(nx, 0.99f);
                        break;
                }
                s[i] = (nx, ny, c);
            }
            // above the crease the section only ever closes in: a step outward would fold the shoulder
            for (int i = 1; i < s.Count; i++) if (s[i].ny > 0.76f) s[i] = (Mathf.Min(s[i].nx, s[i - 1].nx - 0.004f), s[i].ny, s[i].c);
            s = Refine(s);
            for (int i = 0; i < s.Count; i++)
            {
                sec.Add(new Vector2(s[i].nx, s[i].ny)); secRaw.Add(i);
                if (s[i].c) { sec.Add(new Vector2(s[i].nx, s[i].ny)); secRaw.Add(i); }
            }
            float hwm = B.width / 2, hm = B.hoodHeight - rh;
            secS.Add(0);
            for (int k = 1; k < sec.Count; k++)
                secS.Add(secS[k - 1] + Mathf.Sqrt(Mathf.Pow((sec[k].x - sec[k - 1].x) * hwm, 2) + Mathf.Pow((sec[k].y - sec[k - 1].y) * hm, 2)));
            secLen = secS[secS.Count - 1];
            for (int k = 0; k < secS.Count; k++) secS[k] /= secLen;
            for (int k = 1; k < sec.Count; k++) if (Mathf.Abs(sec[k].y - 0.755f) < 1e-5f) { sCrease = secS[k]; break; }

            // a hood scoop is a raised dome on the bonnet (its intake mouth is added by the generator)
            if (B.hoodScoop)
            {
                var list = new List<Bulge>(F.bulges ?? new Bulge[0]);
                list.Add(new Bulge { u0 = B.uWB + 0.05f, u1 = B.uWB + (1f - B.uWB) * 0.62f, h = 0.062f, w = 0.2f });
                bulges = list.ToArray();
            }
            else bulges = F.bulges ?? new Bulge[0];
            zDoorF = ZOf(B.uWB) - 0.08f; zDoorR = ZOf(B.uB) - 0.22f;
            handleZ = zDoorR + 0.16f;
            hoodZ = ZOf(B.uWB) + 0.02f;
            bootU = Mathf.Max(0.04f, B.uRB - 0.012f);
            fuelZ = zR + 0.02f;
        }

        public float ZOf(float u) => -L / 2 + u * L;
        public float UOf(float z) => (z + L / 2) / L;
        public float Shoulder(float u) => shoulder(u);
        public float Bottom(float u) => bottom(u);

        // half width. The plan is a superellipse with full corners (a nose that tapers like a spoon
        // leaves the front wheels outside the body), a waist between the axles, and flares that
        // reach past the tyres.
        public float Hw(float u)
        {
            float e = Mathf.Min(1f, u < 0.5f ? (0.5f - u) / 0.5f : (u - 0.5f) / 0.5f);
            float p = u < 0.5f ? 1.8f + 0.95f * B.tailP : 2.7f + B.noseP;
            float s = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(e, p)), 1f / p);
            float z = ZOf(u), mid = (zF + zR) * 0.5f, half = (zF - zR) * 0.5f;
            float waist = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow((z - mid) / (half * 0.92f), 2)), 1.5f);
            float w = B.width / 2 * s * (1f - 0.012f - (B.fender + 0.008f) * waist);
            // the tyre's outer face plus a finger's width, full over the arch and eased out beyond it
            float Need(float zA, float tw)
            {
                float d = Mathf.Abs(z - zA), k = (1f - Smooth(archR + 0.02f, archR + 0.42f, d)) * Mathf.Clamp01((1f - e) / 0.1f); // the ends must close
                return Mathf.Lerp(w, Mathf.Max(w, B.track / 2 + tw / 2 + 0.024f), k);
            }
            return Mathf.Max(Need(zF, B.tireWidthF), Need(zR, B.tireWidthR));
        }

        float FenderLift(float u)
        {
            float z = ZOf(u);
            float Need(float zA) => Mathf.Max(0f, B.wheelRadius + archR + 0.075f - shoulder(u)) * Mathf.Exp(-Mathf.Pow((z - zA) / 0.5f, 2));
            return Mathf.Max(Need(zF), Need(zR));
        }

        public float NxAt(float ny)
        {
            for (int i = 0; i < sec.Count - 1; i++)
            {
                if (sec[i + 1].y <= 0.0001f) continue;
                if (ny >= sec[i].y && ny <= sec[i + 1].y)
                {
                    float t = (ny - sec[i].y) / Mathf.Max(1e-6f, sec[i + 1].y - sec[i].y);
                    return Mathf.Lerp(sec[i].x, sec[i + 1].x, t);
                }
            }
            return 0f;
        }

        public float NyTop(float nx)
        {
            for (int i = sec.Count - 1; i > 0; i--)
            {
                if (nx >= sec[i].x && nx <= sec[i - 1].x)
                {
                    float t = (nx - sec[i].x) / Mathf.Max(1e-6f, sec[i - 1].x - sec[i].x);
                    return Mathf.Lerp(sec[i].y, sec[i - 1].y, t);
                }
                if (sec[i - 1].y < 0.4f) break;
            }
            return 0.5f;
        }

        public float SOfNy(float ny)
        {
            if (ny <= 0f) { int k = 0; while (sec[k + 1].y <= 0f) k++; return secS[k]; }
            for (int i = 0; i < sec.Count - 1; i++)
                if (ny >= sec[i].y && ny <= sec[i + 1].y && sec[i + 1].y > sec[i].y)
                    return Mathf.Lerp(secS[i], secS[i + 1], (ny - sec[i].y) / (sec[i + 1].y - sec[i].y));
            return 1f;
        }

        // height of the surface without the arch cut; bonnet bulges from the identity
        public float RawY(float u, float nx, float ny)
        {
            float bot = bottom(u), sh = shoulder(u);
            float y = bot + ny * (sh - bot) + FenderLift(u) * Smooth(0.5f, 0.95f, nx) * Smooth(0.3f, 0.92f, ny);
            if (bulges != null)
                foreach (var b in bulges)
                {
                    if (u < b.u0 - 0.03f || u > b.u1 + 0.03f) continue;
                    float wu = Smooth(b.u0 - 0.03f, b.u0 + 0.03f, u) * (1 - Smooth(b.u1 - 0.012f, b.u1 + 0.014f, u));
                    y += b.h * wu * Mathf.Exp(-Mathf.Pow(Mathf.Abs(nx - b.x) / (b.w * 1.25f), 4)) * Smooth(0.82f, 0.98f, ny);
                }
            return y;
        }

        // section ny where the outer side reaches height y (or NaN above the shoulder)
        public float NyAtY(float u, float y)
        {
            // the flare over a wheel peaks at the shoulder, not on the centre line
            float lo = 0f, hi = RawY(u, NxAt(0.93f), 0.93f) > RawY(u, 0f, 1f) ? 0.93f : 1f;
            if (RawY(u, NxAt(hi), hi) < y) return float.NaN;
            for (int k = 0; k < 22; k++) { float m = (lo + hi) / 2; if (RawY(u, NxAt(m), m) < y) lo = m; else hi = m; }
            return (lo + hi) / 2;
        }

        // how far a point near the ends moves back from the bumper line: the top of the nose and the
        // chin sit behind the bumper; the diffuser rises forward under the tail
        public float Lean(float u, float ny)
        {
            float f = Smooth(0.86f, 1f, u), r = 1f - Smooth(0f, 0.1f, u);
            float top = Smooth(0.42f, 1f, ny), chin = 1f - Smooth(0.02f, 0.26f, ny);
            return -f * (0.13f * top + 0.05f * chin) + r * (0.05f * top + 0.11f * chin);
        }

        public Vector3 Surf(float u, float nx, float ny, float side = 1f)
        {
            float hw = Hw(u), y = RawY(u, nx, ny), x = nx * hw, z = ZOf(u) + Lean(u, ny);
            float innerX = B.track / 2 - Mathf.Max(B.tireWidthF, B.tireWidthR) / 2 - 0.05f;
            if (x > innerX)
                foreach (float zA in new[] { zF, zR })
                {
                    float dz = z - zA;
                    if (Mathf.Abs(dz) < archR)
                    {
                        float ay = B.wheelRadius + Mathf.Sqrt(archR * archR - dz * dz);
                        if (y < ay) y = ay;
                    }
                }
            return new Vector3(x * side, y, z);
        }

        // A point on the nose at lateral offset x. Offsets beyond the corner wrap round onto the
        // side: the excess becomes distance back along the flank (lamps that sweep into the fender).
        public Vector3 FrontPoint(float x, float ny)
        {
            float nx = Mathf.Max(0.05f, NxAt(ny)), ax = Mathf.Abs(x), sg = x < 0 ? -1f : 1f;
            float lo = 0.7f, hi = 1f;
            float edge = Hw(0.86f) * nx * 0.985f;
            float excess = Mathf.Max(0f, ax - edge);
            ax = Mathf.Min(ax, edge);
            for (int k = 0; k < 24; k++) { float m = (lo + hi) / 2; if (Hw(m) * nx > ax) lo = m; else hi = m; }
            float u = (lo + hi) / 2;
            if (excess > 0f) return Surf(Mathf.Max(0.5f, u - excess / L), nx, ny, sg);
            var p = Surf(u, nx, ny); p.x = ax * sg;
            return p;
        }

        public Vector3 RearPoint(float x, float ny)
        {
            float nx = Mathf.Max(0.05f, NxAt(ny)), ax = Mathf.Abs(x), sg = x < 0 ? -1f : 1f;
            float lo = 0f, hi = 0.3f;
            float edge = Hw(0.14f) * nx * 0.985f;
            float excess = Mathf.Max(0f, ax - edge);
            ax = Mathf.Min(ax, edge);
            for (int k = 0; k < 24; k++) { float m = (lo + hi) / 2; if (Hw(m) * nx > ax) hi = m; else lo = m; }
            float u = (lo + hi) / 2;
            if (excess > 0f) return Surf(Mathf.Min(0.5f, u + excess / L), nx, ny, sg);
            var p = Surf(u, nx, ny); p.x = ax * sg;
            return p;
        }

        public Vector3 SidePoint(float z, float ny, float side) => Surf(UOf(z), NxAt(ny), ny, side);

        public Vector3 TopPoint(float x, float z)
        {
            float u = UOf(z), nx = Mathf.Min(0.99f, Mathf.Abs(x) / Hw(u));
            return Surf(u, nx, NyTop(nx), Mathf.Sign(x) == 0 ? 1 : Mathf.Sign(x));
        }

        public float RoofY(float u)
        {
            float bse = Surf(u, B.cabinWidth, NyTop(B.cabinWidth)).y, y;
            if (u >= B.uRF) { float t = (u - B.uRF) / (B.uWB - B.uRF); y = B.roofHeight - (B.roofHeight - bse) * Mathf.Pow(Mathf.Min(1, t), 1.45f); }
            else if (u <= B.uRR) { float t = (B.uRR - u) / (B.uRR - B.uRB); y = B.roofHeight - (B.roofHeight - bse) * Mathf.Pow(Mathf.Min(1, t), 1.3f); }
            else { float t = (u - B.uRR) / (B.uRF - B.uRR); y = B.roofHeight + Mathf.Sin(t * Mathf.PI) * 0.012f; }
            return Mathf.Max(bse, y);
        }

        // adaptive stations: dense at nose, tail and arches
        public float[] Stations(int N)
        {
            const int M = 2000;
            var cum = new float[M + 1];
            float aw = archR * 1.15f / L, uF = UOf(zF), uR = UOf(zR);
            float Dens(float u) => 1 + 2.4f * Mathf.Exp(-Mathf.Pow((1 - u) / 0.08f, 2)) + 2.4f * Mathf.Exp(-Mathf.Pow(u / 0.08f, 2))
                + 1.8f * (Mathf.Exp(-Mathf.Pow((u - uF) / aw, 2)) + Mathf.Exp(-Mathf.Pow((u - uR) / aw, 2)));
            for (int i = 1; i <= M; i++) cum[i] = cum[i - 1] + Dens((i - 0.5f) / M);
            var outp = new float[N + 1];
            int j = 0;
            for (int k = 1; k < N; k++)
            {
                float target = k / (float)N * cum[M];
                while (cum[j + 1] < target) j++;
                outp[k] = (j + (target - cum[j]) / (cum[j + 1] - cum[j])) / M;
            }
            outp[N] = 1f;
            // the arch edge needs its own stations, or it steps
            var l = new List<float>(outp); int arc = N > 100 ? 26 : N > 40 ? 14 : 8;
            foreach (float zA in new[] { zF, zR })
                for (int k = 0; k <= arc; k++) l.Add(UOf(zA + archR * Mathf.Cos(k / (float)arc * Mathf.PI) * (k == 0 || k == arc ? 0.9995f : 1f)));
            // the blunt ends turn almost square to the car: stations by width there, not by length
            foreach (float w in N > 40 ? new[] { 0.25f, 0.42f, 0.56f, 0.68f, 0.78f, 0.86f, 0.92f } : new[] { 0.3f, 0.7f, 0.9f })
            {
                float pf = 2.7f + B.noseP, pr = 1.8f + 0.95f * B.tailP;
                l.Add(0.5f + 0.5f * Mathf.Pow(1f - Mathf.Pow(w, pf), 1f / pf)); l.Add(0.5f - 0.5f * Mathf.Pow(1f - Mathf.Pow(w, pr), 1f / pr));
            }
            l.Sort();
            for (int k = l.Count - 2; k > 0; k--) if (l[k + 1] - l[k] < (l[k] < 0.03f || l[k] > 0.97f ? 0.0000002f : 0.0006f)) l.RemoveAt(k);
            return l.ToArray();
        }

        // body-detail texture coordinates: u along the car, v = section arc (right side 0..0.5, left 1..0.5)
        public Vector2 DetailUV(float u, float s, float side) => new Vector2(u, side > 0 ? 0.5f * s : 1f - 0.5f * s);
    }
}
