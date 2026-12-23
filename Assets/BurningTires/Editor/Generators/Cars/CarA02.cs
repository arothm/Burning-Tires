using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A02: an extreme flat wedge of folded panels: one line from the nose over the windscreen to the
        // roof, hexagons everywhere, no soft corner. The section across the car is a line of straight edges;
        // each fold is a bevel of a few millimetres. Lamps with a Y of light, fangs in the outer intakes, a
        // slanted rear arch, three small Ys on each side of a dark tail panel, one exhaust with three outlets.
        sealed class CarA02 : Coach
        {
            // the section's corners from the middle of the bonnet round to the underside: x and y along the car
            static readonly (Cv x, Cv y)[] Fold2 =
            {
                (new Cv(2.6f, 0f, -2.5f, 0f), new Cv(2.60f, 0.268f, 2.43f, 0.348f, 2.0f, 0.552f, 1.14f, 0.802f, 0.8f, 0.826f, 0f, 0.834f, -0.6f, 0.850f, -1.1f, 0.880f, -1.58f, 0.889f, -2.2f, 0.846f, -2.5f, 0.824f)),
                (new Cv(2.6f, 0.260f, 2.0f, 0.330f, 1.14f, 0.460f, 0.3f, 0.520f, -0.6f, 0.560f, -1.35f, 0.560f, -2.5f, 0.540f), new Cv(2.60f, 0.268f, 2.43f, 0.348f, 2.0f, 0.548f, 1.14f, 0.794f, 0.8f, 0.820f, 0f, 0.828f, -0.6f, 0.846f, -1.1f, 0.872f, -1.58f, 0.880f, -2.2f, 0.842f, -2.5f, 0.820f)),
                (new Cv(2.6f, 0.690f, 2.0f, 0.725f, 1.35f, 0.785f, 0.8f, 0.775f, 0f, 0.775f, -0.55f, 0.800f, -1.35f, 0.810f, -2.5f, 0.770f), new Cv(2.60f, 0.262f, 2.43f, 0.346f, 2.0f, 0.572f, 1.6f, 0.738f, 1.35f, 0.804f, 0.95f, 0.834f, 0.3f, 0.826f, -0.3f, 0.842f, -0.8f, 0.884f, -1.35f, 0.914f, -1.9f, 0.884f, -2.5f, 0.836f)),
                (new Cv(2.6f, 0.760f, 2.0f, 0.905f, 1.6f, 0.972f, 1.35f, 0.988f, 1.05f, 0.965f, 0.8f, 0.922f, 0.2f, 0.898f, -0.55f, 0.952f, -1.0f, 0.985f, -1.35f, 0.998f, -1.9f, 0.984f, -2.5f, 0.940f), new Cv(2.60f, 0.240f, 2.43f, 0.312f, 2.0f, 0.492f, 1.6f, 0.655f, 1.35f, 0.722f, 0.8f, 0.716f, 0.2f, 0.716f, -0.55f, 0.768f, -1.0f, 0.800f, -1.35f, 0.812f, -1.9f, 0.800f, -2.5f, 0.770f)),
                (new Cv(2.6f, 0.815f, 2.0f, 0.960f, 1.6f, 1.002f, 1.35f, 1.011f, 1.05f, 0.995f, 0.8f, 0.968f, 0.2f, 0.946f, -0.55f, 0.985f, -1.0f, 1.011f, -1.35f, 1.0170f, -1.9f, 1.003f, -2.5f, 0.952f), new Cv(2.60f, 0.205f, 2.43f, 0.262f, 2.0f, 0.410f, 1.35f, 0.545f, 0.8f, 0.520f, 0.2f, 0.500f, -0.55f, 0.540f, -1.0f, 0.590f, -1.35f, 0.620f, -2.5f, 0.560f)),
                (new Cv(2.6f, 0.815f, 2.0f, 0.952f, 1.35f, 1.006f, 0.9f, 0.944f, 0.3f, 0.868f, -0.3f, 0.876f, -0.8f, 0.968f, -1.35f, 1.008f, -1.9f, 0.988f, -2.5f, 0.935f), new Cv(2.60f, 0.180f, 2.0f, 0.255f, 1.35f, 0.330f, 0.9f, 0.310f, 0.3f, 0.305f, -0.3f, 0.310f, -0.9f, 0.340f, -1.35f, 0.370f, -2.5f, 0.380f)),
                (new Cv(2.6f, 0.780f, 2.0f, 0.905f, 1.35f, 0.955f, 0.9f, 0.950f, 0.3f, 0.940f, -0.6f, 0.955f, -1.35f, 0.980f, -1.9f, 0.950f, -2.5f, 0.880f), new Cv(2.60f, 0.110f, 2.0f, 0.112f, 1.35f, 0.112f, 0f, 0.112f, -1.35f, 0.150f, -1.9f, 0.210f, -2.5f, 0.300f)),
                (new Cv(2.6f, 0f, -2.5f, 0f), new Cv(2.60f, 0.108f, 0f, 0.108f, -1.35f, 0.140f, -1.9f, 0.200f, -2.5f, 0.290f)),
            };
            const float Z0 = -2.6f, DZ = 0.01f; const int NZ = 530; readonly Vector2[,] at = new Vector2[NZ, 8]; readonly Vector2[,] by = new Vector2[NZ, 8];

            public CarA02(CarSpec s) : base(s)
            {
                for (int i = 0; i < NZ; i++) for (int k = 0; k < 8; k++) { float z = Z0 + i * DZ; at[i, k] = new Vector2(Fold2[k].x[z], Fold2[k].y[z]); by[i, k] = new Vector2(Fold2[k].x[z + 0.01f] - Fold2[k].x[z - 0.01f], Fold2[k].y[z + 0.01f] - Fold2[k].y[z - 0.01f]) / 0.02f; }
                Top = Fold2[0].y; Plan = Fold2[4].x; Under = new Cv(2.60f, 0.110f, 0f, 0.110f, -1.35f, 0.142f, -1.9f, 0.202f, -2.5f, 0.292f);
                Roof = new Cv(0.48f, 1.048f, 0.28f, 1.112f, 0.12f, 1.133f, 0.04f, 1.136f, -0.18f, 1.124f, -0.48f, 1.072f, -0.9f, 0.998f, -1.3f, 0.930f, -1.58f, 0.882f, -1.9f, 0.826f, -2.3f, 0.756f);
                Nose = new Planes(true, 2.20f, 0.620f, 0f, 2.435f, 0.340f, 0.006f, 2.480f, 0.180f, 0.006f, 2.430f, 0.08f, 0f); Tail = new Planes(false, -2.130f, 0.950f, 0f, -2.205f, 0.836f, 0.006f, -2.300f, 0.400f, 0.006f, -2.235f, 0.10f, 0f);
                GlassFoot = new Cv(1.1f, 0.665f, 0.5f, 0.722f, 0f, 0.742f, -0.4f, 0.726f, -0.8f, 0.655f, -1.3f, 0.520f, -1.8f, 0.390f); Waist = 0.845f; GlassLean = 0.62f; GlassBulge = 0.004f; ArchR = 0.388f; RoofCrown = 0.050f;
                KRoof = 0.016f; KPillar = 0.014f; KScreen = 0.016f; KWaist = 0.010f; KUnder = 0.010f; ScreenLow = new Vector2(1.14f, 0.802f); ScreenHigh = new Vector2(0.28f, 1.112f); ScreenBow = 0.16f; ScreenBulge = 0.004f;
            }
            protected override (int near, int mid, int far) Crisp => (56000, 18500, 3640); protected override float InnerDeep => 0.040f; protected override bool HardFolds => true;

            // ---------------------------------------------------------------- the folded section
            float Bevel => lod == 0 ? 0.0045f : lod == 1 ? 0.008f : 0.014f; // half its width along the surface
            // distances to the edges next to (ax, y): the nearest edge e, its own, and across its nearer corner c the other one
            float Edges(float ax, float y, float z, out int c, out float across)
            {
                float u = Mathf.Clamp((z - Z0) / DZ, 0f, NZ - 1.001f); int i = (int)u; float f = u - i; Span<Vector2> p = stackalloc Vector2[8], v = stackalloc Vector2[8]; for (int k = 0; k < 8; k++) { p[k] = at[i, k] + (at[i + 1, k] - at[i, k]) * f; v[k] = by[i, k] + (by[i + 1, k] - by[i, k]) * f; }
                var q = new Vector2(ax, y); int e = 0; float best = 1e9f, te = 0f;
                for (int k = 0; k < 7; k++) { var d = p[k + 1] - p[k]; float t = Mathf.Clamp01(Vector2.Dot(q - p[k], d) / d.sqrMagnitude), m = (q - p[k] - d * t).sqrMagnitude; if (m < best - 1e-12f) { best = m; e = k; te = t; } }
                float D(int k, Span<Vector2> a, Span<Vector2> b) { var d = (a[k + 1] - a[k]).normalized; var n = new Vector2(-d.y, d.x); float t = Mathf.Clamp01(Vector2.Dot(q - a[k], d) / (a[k + 1] - a[k]).magnitude), s = Vector2.Dot(n, Vector2.Lerp(b[k], b[k + 1], t)); return Vector2.Dot(q - a[k], n) / Mathf.Sqrt(1f + s * s); }
                c = te > 0.5f ? e + 1 : e; float own = D(e, p, v); across = 0f; if (c == 0 || c == 7) { c = 0; return own; }
                int o = c == e ? e - 1 : e + 1; float other = D(o, p, v); Vector2 a0 = (p[c] - p[c - 1]).normalized, a1 = (p[c + 1] - p[c]).normalized; float turn = a0.x * a1.y - a0.y * a1.x, k2 = Bevel * Mathf.Abs(turn) + 1e-5f;
                across = (c == e ? other - own : own - other) * (turn < 0f ? -1f : 1f) / k2; return turn < 0f ? Field.Max(own, other, k2) : Field.Min(own, other, k2); // across: -1 to 1 over the bevel, from the inner edge to the outer one
            }
            // the nose is folded in plan too, and so is the tail
            protected override float NoseBowAt(float ax) => 0.090f * ax + 0.480f * Bend(ax - 0.520f); protected override float TailBowAt(float ax) => 0.020f * ax + 0.260f * Bend(ax - 0.560f);
            float Bend(float u) { float b = Bevel; return u < -b ? 0f : u > b ? u : (u + b) * (u + b) / (4f * b); }
            protected override float Shape(Vector3 p)
            {
                float ax = Mathf.Abs(p.x), y = p.y, z = p.z, low = Edges(ax, y, z, out _, out _); low = Field.Max(low, NoseD(ax, y, z), lod == 0 ? 0.008f : 0.016f); low = Field.Max(low, Under[z] - y, KUnder);
                float all = y < Waist - 0.12f ? low : Field.Min(low, Mathf.Max(House(ax, y, z), Waist - 0.05f - y), KWaist); return Field.Max(all, TailD(ax, y, z), lod == 0 ? 0.008f : 0.016f);
            }
            // the mesh gets corners along both sides of each fold, or the light would run ragged along it
            void Folds()
            {
                for (int i = 1; i <= 6; i++) foreach (float s in lod == 0 ? new[] { -1f, 1f } : new[] { 0f })
                {
                    int c0 = i; float s0 = s; Crease(p => { if (p.y > Waist && House(Mathf.Abs(p.x), p.y, p.z) < 0.01f) return 0.05f; Edges(Mathf.Abs(p.x), p.y, p.z, out int c, out float a); return c == c0 ? Mathf.Clamp((a - s0) * 0.0045f, -0.05f, 0.05f) : c > c0 || c == 0 && p.y < 0.3f ? 0.05f : -0.05f; }, 1);
                }
                if (lod > 0) return; foreach (float s in new[] { -1f, 1f }) { float o = s * Bevel; Crease(Sym(p => p.z > 1.9f && p.y < 0.6f ? p.x - 0.520f - o : p.z < -2.1f ? p.x - 0.560f - o : 0.05f)); }
            }
            // the rear arch is a polygon with a slanted top
            const float ArchFar = 0.436f;
            protected override float ArchD(Vector3 p, float za)
            {
                if (za > 0f) return base.ArchD(p, za); float dz = p.z - za, dy = p.y - WheelR(za), d = -9f; if (dy < 0f) return Mathf.Max(Mathf.Abs(dz) - 0.405f, 0.45f - p.x);
                foreach (var (a, r) in new[] { (0f, 0.405f), (52f, 0.394f), (99f, 0.394f), (141f, 0.396f), (180f, 0.405f) }) d = Mathf.Max(d, dz * Mathf.Cos(a * Mathf.Deg2Rad) + dy * Mathf.Sin(a * Mathf.Deg2Rad) - r); return Mathf.Max(d, 0.45f - p.x);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.730f, 0.884f, 0.008f, 0.220f, 1.052f, 0.02f, 0.030f, 1.080f, 0.04f, -0.190f, 1.062f, 0.008f, -0.365f, 0.905f, 0.008f);
            static readonly Outline Door = new Outline(0.930f, 0.235f, 0.02f, 0.968f, 0.640f, 0.04f, 0.800f, 0.872f, 0.02f, 0.225f, 1.060f, 0.02f, 0.030f, 1.089f, 0.04f, -0.206f, 1.070f, 0.008f, -0.384f, 0.900f, 0.02f, -0.440f, 0.700f, 0.03f, -0.395f, 0.235f, 0.02f);
            static readonly Outline Intake = new Outline(-0.470f, 0.430f, 0.006f, -0.505f, 0.720f, 0.006f, -0.610f, 0.838f, 0.006f, -0.850f, 0.838f, 0.006f, -0.905f, 0.770f, 0.006f, -0.760f, 0.560f, 0.006f, -0.650f, 0.430f, 0.006f);
            static readonly Outline Low = new Outline(-0.300f, 0.135f, 0.006f, -0.450f, 0.290f, 0.006f, -0.760f, 0.312f, 0.006f, -0.865f, 0.170f, 0.006f, -0.800f, 0.145f, 0.006f);
            static readonly Outline Fuel = new Outline(-1.180f, 0.838f, 0.004f, -1.215f, 0.880f, 0.004f, -1.310f, 0.884f, 0.004f, -1.350f, 0.846f, 0.004f, -1.315f, 0.828f, 0.004f, -1.215f, 0.824f, 0.004f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.500f, 0.436f, 0.004f, 0.680f, 0.408f, 0.004f, 0.872f, 0.452f, 0.004f, 0.855f, 0.530f, 0.004f, 0.735f, 0.548f, 0.004f, 0.640f, 0.482f, 0.004f);
            static readonly Outline Outer = new Outline(0.330f, 0.150f, 0.005f, 0.770f, 0.150f, 0.005f, 0.835f, 0.292f, 0.005f, 0.700f, 0.352f, 0.005f, 0.445f, 0.318f, 0.005f), Fang = new Outline(0.468f, 0.360f, 0f, 0.590f, 0.360f, 0f, 0.560f, 0.262f, 0f, 0.510f, 0.168f, 0f, 0.505f, 0.262f, 0f);
            static readonly Outline Middle = new Outline(-0.5f, 0.150f, 0f, 0.270f, 0.150f, 0.005f, 0.330f, 0.225f, 0.005f, 0.230f, 0.282f, 0.005f, -0.5f, 0.284f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.840f, 0f, 0.36f, 0.838f, 1f, 0.655f, 0.830f, 0.010f, 0.480f, 1.048f, 0.015f, 0.26f, 1.080f, 1f, -0.5f, 1.088f, 0f);
            static readonly Outline Panel = new Outline(-0.5f, 0.655f, 0f, 0.360f, 0.655f, 0.006f, 0.420f, 0.625f, 0.006f, 0.900f, 0.640f, 0.006f, 0.932f, 0.715f, 0.006f, 0.880f, 0.774f, 0.006f, -0.5f, 0.782f, 0f), Net = new Outline(-0.5f, 0.490f, 0f, 0.240f, 0.490f, 0.006f, 0.330f, 0.452f, 0.006f, 0.820f, 0.460f, 0.006f, 0.885f, 0.548f, 0.006f, 0.840f, 0.605f, 0.006f, -0.5f, 0.628f, 0f);
            static readonly Outline Unit = new Outline(-0.5f, 0.312f, 0f, 0.130f, 0.312f, 0.006f, 0.176f, 0.386f, 0.006f, 0.120f, 0.466f, 0.006f, -0.5f, 0.466f, 0f), Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.920f, 0.10f, 0f, 0.860f, 0.345f, 0.006f, 0.640f, 0.395f, 0.006f, 0.240f, 0.418f, 0.006f, -0.5f, 0.418f, 0f);
            // from above (|x|, z)
            static readonly Outline Glass = new Outline(-0.5f, -0.620f, 0f, 0.330f, -0.640f, 0.008f, 0.420f, -0.920f, 0.008f, 0.290f, -1.500f, 0.008f, -0.5f, -1.540f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.545f, 0f, 0.380f, -0.560f, 0.01f, 0.520f, -0.930f, 0.02f, 0.560f, -1.500f, 0.02f, 0.440f, -1.960f, 0.01f, -0.5f, -1.990f, 0f);
            static readonly (float x, float y)[] Ys = { (0.520f, 0.703f), (0.665f, 0.703f), (0.810f, 0.703f) };

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.48f, 0.18f), new Vector2(2.43f, 0.34f), new Vector2(2.00f, 0.55f), new Vector2(1.14f, 0.80f), new Vector2(0.28f, 1.11f), new Vector2(0.04f, 1.14f), new Vector2(-0.48f, 1.07f), new Vector2(-1.58f, 0.89f), new Vector2(-2.20f, 0.84f), new Vector2(-2.30f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.04f, 0.08f, -2.32f), new Vector3(1.04f, 1.16f, 2.50f));
            public override Vector3 DoorTurn => new Vector3(74f, 0f, 0f); // straight up about the front hinge
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.90f, 0.640f, 0.90f) }, { "Door_FR", new Vector3(0.90f, 0.640f, 0.90f) }, { "Hatch", new Vector3(0f, 1.055f, -0.555f) }, { "Bonnet", new Vector3(0f, 0.780f, 1.20f) }, { "Rise_Wing", new Vector3(0f, 0.862f, -2.120f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.120f, -0.020f), -9f); public override float RiseHalf => 0.5f;
            public override Vector3 Eye => new Vector3(-0.365f, 0.955f, -0.055f);
            public override Vector3 HeadLamp => new Vector3(0.70f, 0.470f, 2.12f);
            public override Vector3 TailLamp => new Vector3(0.665f, 0.703f, -2.22f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.082f, 0.365f, -2.298f), new Vector3(0f, 0.415f, -2.290f), new Vector3(0.082f, 0.365f, -2.298f) };

            protected override void Cuts()
            {
                Arches(0.022f); Folds(); float far = lod == 2 ? -0.012f : -0.060f, aft = lod == 2 ? 0.012f : 0.050f;
                ClearLamp(FrontLine(Lamp, 1.6f), TRIM, 0.045f, "headlamp");
                Area(FrontOnly(p => Mathf.Max(Outer.D(p.x, p.y), -Fang.D(p.x, p.y))), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, far)); Area(FrontLine(Middle, 1.9f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, 0.17f), 0.016f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.86f - p.y)), 0.020f, "backglass", TRIM); SidePanes(new[] { DoorGlass }, 0.012f);
                Area(SideLine(Intake, 0.62f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.075f), Paint, "sideintake", 0.014f, UNDER); if (lod < 2) Area(SideLine(Low, 0.62f), DARK, 0.002f, Inset(0.045f), Paint, "lowintake", 0.012f, UNDER);
                Area(RearLine(Panel, -1.9f), TRIM, 0.002f, Inset(lod == 2 ? 0.002f : 0.012f), Paint, "panel", 0.012f, UNDER); Area(RearLine(Net, -1.9f), DARK, 0.002f, null, Paint, "net", 0.012f, UNDER, new Vector3(0, 0, aft));
                Area(RearLine(Unit, -1.9f), DARK, 0.002f, null, q => q.mat == PAINT || q.mat == UNDER && q.tag == "diffuser", "unit", 0.012f, UNDER, new Vector3(0, 0, aft)); Area(RearLine(Diffuser, -1.75f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 1.165f) - 0.013f, Mathf.Max(p.x - 0.58f, 0.70f - p.y))), DARK, 0f, null, Paint, "cowl");
                FuelFlap(Fuel, 1); DoorPair(Door); Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.78f - p.y)), "Hatch", "sideintake");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.600f, 0.370f, (p.z - 1.10f) / 1.0f), Mathf.Max(1.200f - p.z - 0.16f * p.x * p.x, Mathf.Max(p.z + 0.12f * p.x - 2.090f, 0.40f - p.y))));
            }
            static Func<Vector3, float> FrontOnly(Func<Vector3, float> f) => Sym(p => Mathf.Max(f(p), 1.8f - p.z));

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));
            public override bool CentreNut => true;

            // three bars of light that meet: two arms at `open` degrees and a stem, on the plane facing n
            void Why(int sub, Vector3 c, Vector3 n, float arm, float stem, float wide, float roll, float open, float deep = 0.010f)
            {
                var q = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0, 0, roll); foreach (var (a, l) in new[] { (180f, stem), (open, arm), (-open, arm) }) { var r = q * Quaternion.Euler(0, 0, a); RoundBox(In("Body"), sub, c + r * new Vector3(l * 0.5f, 0, 0), new Vector3(l + wide * 0.5f, wide, deep), r, 0.16f, lod == 0 ? 10 : 6, 4, sub == HEAD ? new Vector2(0.5f, 0.95f) : (Vector2?)null); }
            }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 })
                {
                    if (lod < 2)
                    {
                        var h = On(sd * 0.690f, 0.470f, 0.016f); Why(HEAD, h, Vector3.Slerp(Vector3.forward, Out(On(sd * 0.690f, 0.470f, 0f)), 0.75f), 0.108f, 0.120f, 0.0095f, sd > 0 ? 12f : 168f, 22f); // the lying Y
                        Reflector(new Vector2(0.612f, 0.446f), 0.022f, 0.020f, 0.022f, false, TRIM); Reflector(new Vector2(0.800f, 0.500f), 0.022f, 0.020f, 0.022f, false, TRIM);
                        for (int i = 0; i < 2; i++) { var l = new List<Vector3>(); for (int k = 0; k <= 3; k++) l.Add(On(sd * Mathf.Lerp(0.600f, 0.790f - 0.03f * (1 - i), k / 3f), 0.205f + i * 0.060f, 0.026f)); Slat("Body", UNDER, l, 0.007f, 0.030f, Vector3.forward); }
                    }
                    foreach (var (x, y) in Ys) { var h = Aft(sd * x, y, lod == 2 ? -0.002f : 0.007f); Why(TAIL, h, Out(Aft(sd * x, y, 0f)), 0.052f, 0.052f, 0.0135f, sd > 0 ? 180f : 0f, 38f, lod == 2 ? 0.004f : 0.010f); }
                }
                if (lod == 0) { HexMesh("Body", UNDER, Net, 0.0240f, 0.006f, (x, y) => Aft(x, y, 0.024f), 0.460f, 0.628f, 0.90f, 0.0034f); HexMesh("Body", UNDER, Middle, 0.0210f, 0.006f, (x, y) => On(x, y, 0.024f), 0.156f, 0.284f, 0.34f, 0.0030f); }
                else if (lod == 1) foreach (float y in new[] { 0.500f, 0.540f, 0.580f }) { var l = new List<Vector3>(); float x1 = Span(Net, y, 0.012f); for (int k = -4; k <= 4; k++) l.Add(Aft(k / 4f * x1, y, 0.022f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.back); }
                { var h = On(0, 0.368f, 0f); h = Hit(new Vector3(0, 1.4f, 2.270f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.052f, 0.062f), 0.25f, Vector3.forward); }
                // splitter: a flat blade in three straight pieces
                if (lod < 2 || true) { var g = new Vector3[7, 4]; var t = new Vector2[7, 4]; var xs = new[] { -0.800f, -0.795f, -0.520f, 0f, 0.520f, 0.795f, 0.800f }; for (int i = 0; i < 7; i++) { float ax = Mathf.Abs(xs[i]), z = 2.470f - 0.090f * ax - 0.480f * Mathf.Max(0f, ax - 0.520f); bool end = i == 0 || i == 6; for (int k = 0; k < 4; k++) { g[i, k] = new Vector3(xs[i], k == 0 || k == 3 ? (k == 0 ? 0.128f : 0.110f) : k == 1 ? 0.122f : 0.114f, k == 0 || k == 3 ? z - 0.16f : z + (end ? 0f : 0.045f)); t[i, k] = new Vector2(xs[i], g[i, k].z); } } var mb = In("Body"); int from = mb.v.Count; mb.Grid(CARBON, g, t); if (mb.n[from + 12].y < 0f) mb.FlipFrom(from, CARBON); }
                // the wing in the tail, and its two arms
                Blade("Rise_Wing", PAINT, 0.660f, 0.8635f, -2.115f, 0.170f, 0.018f, -6f, -0.020f, 0.004f, 0.94f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Fin("Rise_Wing", UNDER, sd * 0.330f, 0.014f, new[] { (-2.070f, 0.856f), (-2.130f, 0.850f) }, new[] { (-2.050f, 0.715f), (-2.110f, 0.710f) });
                // tall fins in the diffuser, the exhaust's three outlets in one block
                if (lod < 2) foreach (float x in new[] { -0.72f, -0.54f, -0.36f, 0.36f, 0.54f, 0.72f }) Fin("Body", CARBON, x, 0.011f, new[] { (-1.980f, 0.330f), (-2.245f, 0.375f) }, new[] { (-1.980f, 0.180f), (-2.285f, 0.165f) }); Tailpipes(0.0385f, null, null, CHROME);
                NumberPlate(0.555f, 0.42f, 0.115f, 0.010f);
                if (lod < 2)
                {
                    int n = lod == 0 ? 4 : 2; for (int i = 0; i < n; i++) { float z = Mathf.Lerp(-0.84f, -1.40f, i / (n - 1f)), w = Mathf.Lerp(0.390f, 0.310f, i / (n - 1f)); foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) { float x = w * k / 4f; l.Add(Hit(new Vector3(sd * x, 1.6f, z - 0.10f * k / 4f), Vector3.down) + Vector3.up * 0.005f); } Slat("Hatch", TRIM, l, 0.008f, 0.060f, new Vector3(0, 0.26f, 0.966f)); } } // V-shaped slats over the engine
                    EngineBay(-0.600f, -1.560f, 0.46f, 0.42f, 0.880f, UNDER, ACCENT, 0.18f);
                }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchFar - (WheelR(ZR) - B.wheelRadius) + LinerRoom, 0.56f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.852f, -0.57f, 0.020f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen"));
                DoorMirrors(new Vector2(0.560f, 0.885f), new Vector3(0.205f, 0.092f, 0.110f), PAINT, 0.075f, 0.24f); WiperPair(0.842f, 1.120f, (-0.46f, 0.10f, -0.34f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.775f, df = 0.395f, fl = 0.164f, tn = 0.33f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.365f, seatY = 0.012f, seatZ = 0.010f, half = 0.785f, tall = 0.87f, dashTop = dt, dashFront = df, dashBack = 0.80f, bulkhead = 0.92f, scuttle = 0.826f, sill = 0.838f, doorFront = 0.84f, doorBack = -0.350f, roof = 1.105f, headerZ = 0.19f, bench = false, shelfBack = -0.55f, wheelR = 0.174f, wheelShape = 2, spokes = new[] { 0f, 180f, 270f }, winder = false, digital = true, vents = false, stack = false, tunnel = tn, lever = 0.030f });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.52f, -0.560f), new Vector3(1.44f, 0.70f, 0.02f)); float ty = fl + tn;
                    // a console like a cockpit's: a sloping ramp from the dash down between the seats, a screen, a row of switches
                    var pq = Quaternion.Euler(52f, 0, 0); var pc = new Vector3(0, dt - 0.135f, df - 0.085f); RoundBox(mb, INTERIOR, pc + pq * new Vector3(0, -0.015f, 0.141f), new Vector3(0.270f, 0.250f, 0.270f), pq, 0.10f, 20, 6); RoundBox(mb, TRIM, pc, new Vector3(0.236f, 0.190f, 0.012f), pq, 0.08f, 18, 6); RoundBox(mb, DARK, pc + pq * new Vector3(0, 0.040f, -0.005f), new Vector3(0.170f, 0.086f, 0.008f), pq, 0.06f, 18, 6);
                    for (int i = 0; i < 7; i++) RoundBox(mb, CHROME, pc + pq * new Vector3((i - 3f) * 0.029f, -0.030f, -0.012f), new Vector3(0.013f, 0.026f, 0.016f), pq, 0.25f, 8, 6);
                    // the red flip cover, half open over the start button
                    var sc = pc + pq * new Vector3(0, -0.070f, -0.008f); mb.Cylinder(CHROME, sc, sc + pq * Vector3.back * 0.008f, 0.0155f, 0.0145f, 20, false, true); mb.Cylinder(TRIM, sc, sc + pq * Vector3.back * 0.0095f, 0.0115f, 0.0110f, 18, false, true); var cq = pq * Quaternion.Euler(-38f, 0, 0); RoundBox(mb, ACCENT, sc + pq * new Vector3(0, 0.022f, -0.008f) + cq * new Vector3(0, -0.020f, -0.010f), new Vector3(0.044f, 0.044f, 0.009f), cq, 0.2f, 14, 6); foreach (int sd in new[] { -1, 1 }) RoundBox(mb, ACCENT, sc + pq * new Vector3(sd * 0.024f, 0.002f, -0.006f), new Vector3(0.005f, 0.046f, 0.014f), pq, 0.2f, 8, 4);
                    // six-sided vents
                    foreach (float x in new[] { -0.665f, -0.125f, 0.125f, 0.665f }) { var c = new Vector3(x, dt - 0.050f, df - 0.002f); var vq = Quaternion.Euler(6f, 0, 0); mb.Cylinder(TRIM, c + vq * Vector3.forward * 0.02f, c + vq * Vector3.back * 0.012f, 0.046f, 0.043f, 6, false, false); mb.Cylinder(CHROME, c, c + vq * Vector3.back * 0.013f, 0.0385f, 0.0385f, 6, false, false); mb.Cylinder(DARK, c, c + vq * Vector3.back * 0.006f, 0.040f, 0.040f, 6, false, true); for (int i = -1; i <= 1; i++) RoundBox(mb, TRIM, c + vq * new Vector3(0, i * 0.018f, -0.010f), new Vector3(0.066f - Mathf.Abs(i) * 0.012f, 0.0040f, 0.008f), vq, 0.3f, 8, 4); }
                }
                else CabinFar(0.77f, 0.365f, 0.825f, -0.26f, 0.88f, -0.54f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // dark alloys with five pairs of sharp spokes
            static readonly Outline Wide = new Outline(0.074f, -0.0150f, 0.004f, 0.222f, -0.0800f, 0.006f, 0.236f, 0f, 0.24f, 0.222f, 0.0800f, 0.006f, 0.074f, 0.0150f, 0.004f), Slit = new Outline(0.112f, 0f, 0.003f, 0.226f, -0.0300f, 0.005f, 0.236f, 0f, 0.24f, 0.226f, 0.0300f, 0.005f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 5, (r, w, r1) => w * 0.72f - 0.030f * Field.Step(0.036f, 0.140f, r) + 0.014f * Field.Step(0.175f, 0.236f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.040f, 0.014f, RIM, 0.009f, true, "", Slit);
        }
    }
}
