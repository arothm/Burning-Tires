using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A04: skin shrunk over the parts: a very low nose, a teardrop of black glass that runs on over the
        // roof, deep hollows with sharp edges where air passes. Lamps in the shape of a hook, two large
        // outlets in the bonnet, an S-shaped channel through each door into the intake behind it. The tail
        // is an open mesh; its lamps are a hair-thin line along the edge of the body. A big wing on two rams.
        sealed class CarA04 : Coach
        {
            public CarA04(CarSpec s) : base(s)
            {
                Top = new Cv(2.46f, 0.375f, 2.37f, 0.415f, 2.2f, 0.522f, 2.0f, 0.622f, 1.65f, 0.736f, 1.335f, 0.802f, 1.13f, 0.842f, 0.8f, 0.860f, 0.2f, 0.862f, -0.4f, 0.868f, -0.9f, 0.880f, -1.2f, 0.888f, -1.53f, 0.880f, -1.8f, 0.850f, -2.04f, 0.816f, -2.3f, 0.775f);
                Roof = new Cv(0.54f, 1.075f, 0.35f, 1.158f, 0.2f, 1.182f, 0.08f, 1.189f, -0.12f, 1.180f, -0.48f, 1.120f, -0.9f, 1.022f, -1.25f, 0.940f, -1.53f, 0.872f, -1.85f, 0.795f, -2.1f, 0.735f);
                Under = new Cv(2.46f, 0.135f, 1.9f, 0.118f, 1.2f, 0.110f, 0f, 0.108f, -1.2f, 0.114f, -1.7f, 0.190f, -2.2f, 0.300f);
                Plan = new Cv(2.40f, 0.730f, 2.05f, 0.868f, 1.7f, 0.932f, 1.335f, 0.953f, 0.9f, 0.930f, 0.4f, 0.912f, -0.2f, 0.918f, -0.7f, 0.942f, -1.1f, 0.960f, -1.335f, 0.963f, -1.7f, 0.948f, -2.0f, 0.910f, -2.25f, 0.860f);
                Front = new Cv(0.10f, 2.345f, 0.19f, 2.415f, 0.30f, 2.408f, 0.40f, 2.372f, 0.48f, 2.270f, 0.56f, 2.125f, 0.64f, 1.94f);
                Rear = new Cv(0.25f, 2.090f, 0.43f, 2.173f, 0.60f, 2.140f, 0.74f, 2.095f, 0.81f, 2.062f, 0.87f, 2.010f, 0.93f, 1.92f);
                GlassFoot = new Cv(1.15f, 0.620f, 0.6f, 0.712f, 0.1f, 0.738f, -0.3f, 0.716f, -0.7f, 0.640f, -1.1f, 0.530f, -1.5f, 0.405f, -1.9f, 0.300f); Waist = 0.862f; GlassLean = 0.46f; GlassBulge = 0.018f;
                LineY = 0.670f; UpBow = 0.42f; LowBow = 0.12f; ArchSwell = 0.012f; SwellWide = 0.13f; ArchR = 0.368f; NoseBow = 0.300f; TailBow = 0.125f; RoofCrown = 0.135f; BonnetCrown = 0.030f;
                KTop = 0.050f; KNose = 0.055f; KCorner = 0.150f; KTail = 0.018f; KTailCorner = 0.060f; KRoof = 0.100f; KPillar = 0.070f; KScreen = 0.050f; KWaist = 0.035f; KUnder = 0.040f;
                ScreenLow = new Vector2(1.13f, 0.842f); ScreenHigh = new Vector2(0.35f, 1.158f); ScreenBow = 0.24f; ScreenBulge = 0.018f;
            }
            protected override (int near, int mid, int far) Crisp => (51500, 18000, 3650); protected override float InnerDeep => 0.040f;

            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.66f, 1.10f, z) * (1f - Field.Step(1.65f, 2.20f, z)), rear = (1f - Field.Step(-0.95f, -0.45f, z)) * Field.Step(-2.05f, -1.55f, z);
                float u = (ax - 0.785f) / 0.170f, v = (ax - 0.790f) / 0.190f; return d - 0.060f * front * Mathf.Exp(-u * u) - 0.034f * rear * Mathf.Exp(-v * v) + 0.022f * rear * Field.Bell(ax - 0.47f, 0.14f);
            }
            // the S through the door: in behind the front wheel, down over the sill, up into the intake; sharp above, soft below
            static readonly Cv Channel = new Cv(0.98f, 0.660f, 0.75f, 0.640f, 0.45f, 0.560f, 0.1f, 0.475f, -0.25f, 0.480f, -0.55f, 0.590f, -0.8f, 0.665f, -1.0f, 0.690f), Depth = new Cv(1.00f, 0f, 0.80f, 0.022f, 0.45f, 0.052f, 0f, 0.072f, -0.45f, 0.080f, -0.70f, 0.064f, -0.92f, 0f, -1.1f, 0f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.95f || y < 0.13f || z > 0.99f || z < -0.95f) return d;
                float u = y - Channel[z], edge = 1f - Field.Step(0.105f, lod == 0 ? 0.155f : lod == 1 ? 0.180f : 0.230f, u), low = Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, -u) / 0.165f, 2f)); return d + Depth[z] * edge * low;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.850f, 0.892f, 0.020f, 0.330f, 1.072f, 0.08f, 0.110f, 1.118f, 0.16f, -0.250f, 1.090f, 0.050f, -0.560f, 0.912f, 0.060f);
            static readonly Outline Door = new Outline(0.840f, 0.250f, 0.07f, 0.925f, 0.60f, 0.4f, 0.900f, 0.860f, 0.06f, 0.338f, 1.082f, 0.08f, 0.110f, 1.129f, 0.16f, -0.264f, 1.100f, 0.040f, -0.586f, 0.905f, 0.060f, -0.560f, 0.720f, 0.14f, -0.470f, 0.560f, 0.2f, -0.430f, 0.250f, 0.07f);
            static readonly Outline Intake = new Outline(-0.600f, 0.450f, 0.040f, -0.585f, 0.640f, 0.12f, -0.655f, 0.752f, 0.040f, -0.880f, 0.738f, 0.050f, -0.900f, 0.670f, 0.05f, -0.760f, 0.480f, 0.10f);
            static readonly Outline Fuel = new Outline(-1.050f, 0.810f, 0.050f, -1.165f, 0.810f, 0.050f, -1.165f, 0.905f, 0.050f, -1.050f, 0.905f, 0.050f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.500f, 0.452f, 0.010f, 0.660f, 0.436f, 0.080f, 0.800f, 0.482f, 0.090f, 0.880f, 0.600f, 0.060f, 0.872f, 0.688f, 0.008f, 0.812f, 0.610f, 0.060f, 0.735f, 0.545f, 0.080f, 0.620f, 0.505f, 0.080f);
            static readonly Outline Lower = new Outline(-0.5f, 0.172f, 0f, 0.300f, 0.172f, 0.020f, 0.350f, 0.262f, 0.040f, 0.220f, 0.312f, 0.060f, -0.5f, 0.318f, 0f), Corner = new Outline(0.415f, 0.172f, 0.025f, 0.790f, 0.182f, 0.040f, 0.862f, 0.330f, 0.050f, 0.780f, 0.372f, 0.050f, 0.480f, 0.318f, 0.050f);
            static readonly Outline Screen = new Outline(-0.5f, 0.876f, 0f, 0.36f, 0.872f, 1f, 0.605f, 0.866f, 0.045f, 0.480f, 1.080f, 0.080f, 0.25f, 1.120f, 0.8f, -0.5f, 1.130f, 0f);
            static readonly Outline Net = new Outline(-0.5f, 0.452f, 0f, 0.560f, 0.452f, 0.10f, 0.840f, 0.500f, 0.060f, 0.880f, 0.640f, 0.080f, 0.820f, 0.755f, 0.050f, 0.560f, 0.772f, 0.20f, -0.5f, 0.782f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.900f, 0.10f, 0f, 0.860f, 0.400f, 0.06f, 0.640f, 0.428f, 0.10f, -0.5f, 0.428f, 0f);
            // from above (|x|, z)
            static readonly Outline Vent = new Outline(0.150f, 1.560f, 0.030f, 0.170f, 1.400f, 0.030f, 0.430f, 1.270f, 0.040f, 0.500f, 1.330f, 0.040f, 0.470f, 1.560f, 0.08f, 0.300f, 1.690f, 0.060f);
            static readonly Outline Glass = new Outline(-0.5f, -0.930f, 0f, 0.250f, -0.945f, 0.06f, 0.270f, -1.12f, 0.6f, 0.190f, -1.470f, 0.08f, -0.5f, -1.500f, 0f), Black = new Outline(-0.5f, 0.620f, 0f, 0.400f, 0.560f, 0.02f, 0.545f, 0.180f, 0.10f, 0.480f, -0.300f, 0.5f, 0.330f, -0.840f, 0.12f, -0.5f, -0.880f, 0f), Snorkel = new Outline(-0.5f, -0.330f, 0f, 0.120f, -0.335f, 0.025f, 0.150f, -0.470f, 0.025f, -0.5f, -0.475f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.900f, 0f, 0.420f, -0.915f, 0.08f, 0.560f, -1.20f, 0.6f, 0.520f, -1.700f, 0.10f, 0.420f, -1.785f, 0.06f, -0.5f, -1.800f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.42f, 0.19f), new Vector2(2.37f, 0.40f), new Vector2(2.00f, 0.62f), new Vector2(1.13f, 0.84f), new Vector2(0.35f, 1.16f), new Vector2(0.08f, 1.19f), new Vector2(-0.48f, 1.12f), new Vector2(-1.53f, 0.88f), new Vector2(-2.04f, 0.81f), new Vector2(-2.17f, 0.43f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.0f, 0.08f, -2.20f), new Vector3(1.0f, 1.21f, 2.44f));
            public override Vector3 DoorTurn => new Vector3(52f, 34f, -16f); // butterfly doors: up and forwards
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.780f, 0.780f, 0.88f) }, { "Door_FR", new Vector3(0.780f, 0.780f, 0.88f) }, { "Hatch", new Vector3(0f, 1.005f, -0.92f) }, { "Bonnet", new Vector3(0f, 0.815f, 1.20f) }, { "Rise_Wing", new Vector3(0f, 0.830f, -1.950f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.300f, -0.060f), -10f); public override float RiseHalf => 0.4f; // 120 mm on the road, 300 mm flat out
            public override Vector3 Eye => new Vector3(-0.355f, 0.985f, -0.030f);
            public override Vector3 HeadLamp => new Vector3(0.74f, 0.530f, 2.04f);
            public override Vector3 TailLamp => new Vector3(0.80f, 0.740f, -2.03f);
            public override Vector3[] Exhausts => new[] { new Vector3(0f, 0.545f, -2.158f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.060f, aft = lod == 2 ? 0.012f : 0.055f;
                ClearLamp(FrontLine(Lamp, 1.45f), TRIM, 0.042f, "headlamp"); foreach (var o in new[] { Lower, Corner }) Area(FrontLine(o, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, far));
                Area(TopLine(Vent, 0.6f), DARK, 0.002f, null, Paint, "vent", 0.014f, UNDER, new Vector3(0, lod == 2 ? -0.010f : -0.055f, 0));
                Pane(FrontLine(Screen, 0.22f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.88f - p.y)), 0.020f, "backglass", TRIM); SidePanes(new[] { DoorGlass }, 0.012f);
                // the roof: black like the glass, with an intake at its back
                Area(TopLine(Black, 0.95f), ACCENT, 0f, null, Paint, "roof", 0.010f, UNDER); if (lod < 2) Area(TopLine(Snorkel, 0.95f), DARK, 0f, null, Tag("roof"), "snorkel", 0.010f, UNDER, new Vector3(0, -0.035f, 0));
                Area(SideLine(Intake, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.065f), Paint, "sideintake", 0.016f, UNDER);
                Area(RearLine(Net, -1.75f), DARK, 0.002f, null, Paint, "net", 0.014f, UNDER, new Vector3(0, 0, aft)); Area(RearLine(Diffuser, -1.68f), CARBON, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.185f, Mathf.Max(p.z - 0.945f, Mathf.Max(-0.925f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, CARBON, 0.002f, Plate(skirt, 0.016f), Paint, "skirt", 0.020f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.24f * p.x * p.x - 1.155f) - 0.014f, Mathf.Max(p.x - 0.54f, 0.72f - p.y))), DARK, 0f, null, Paint, "cowl");
                FuelFlap(Fuel, -1); DoorPair(Door, "F", 0.0042f, null, 0.30f); Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.80f - p.y)), "Hatch", "sideintake", "net");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.610f, 0.400f, (p.z - 1.10f) / 0.85f), Mathf.Max(1.200f - p.z - 0.24f * p.x * p.x, Mathf.Max(p.z + 0.30f * p.x * p.x - 1.980f, 0.45f - p.y)))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("glossblack", () => GenAssets.Lit("Car_GlossBlack", new Color(0.022f, 0.022f, 0.024f), TextureGen.PaintDetail(), 2f, 0f, 0.90f, 0.10f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            // a ribbon of light on the nose or tail along points (x, y), rounded, just off the skin
            void Line(int sub, bool front, float r, float off, int steps, params (float x, float y)[] at)
            {
                foreach (int sd in new[] { -1, 1 })
                {
                    var l = new List<Vector3>(); int n = lod == 0 ? steps : lod == 1 ? steps / 2 : at.Length * 2; for (int i = 0; i <= n; i++) { float u = i / (float)n * (at.Length - 1); int k = Mathf.Min((int)u, at.Length - 2); float f = u - k; Vector2 P(int j) { var (x, y) = at[Mathf.Clamp(j, 0, at.Length - 1)]; return new Vector2(x, y); } Vector2 a = P(k - 1), b = P(k), c = P(k + 1), e = P(k + 2), q = 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - e) * (f * f) + (3f * b - a - 3f * c + e) * (f * f * f)); var h = Hit(Whole, new Vector3(sd * q.x, q.y, front ? 2.9f : -2.9f), front ? Vector3.back : Vector3.forward); l.Add(h + Out(h) * off); }
                    In("Body").Tube(sub, l, r, lod == 0 ? 8 : lod == 1 ? 5 : 3, 1, sub == HEAD ? new Vector2(0.5f, 0.95f) : (Vector2?)null);
                }
            }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                if (lod < 2)
                {
                    Line(HEAD, true, 0.0052f, -0.012f, 26, (0.545f, 0.474f), (0.650f, 0.486f), (0.755f, 0.530f), (0.830f, 0.598f), (0.862f, 0.655f)); foreach (var (x, y) in new[] { (0.690f, 0.470f), (0.765f, 0.500f), (0.824f, 0.553f) }) Reflector(new Vector2(x, y), 0.0185f, 0.018f, 0.020f, false, TRIM);
                    foreach (int sd in new[] { -1, 1 })
                    {
                        // blades in the openings ahead of the wheels, and guides in the bonnet's outlets
                        foreach (float x in lod == 0 ? new[] { 0.560f, 0.660f, 0.760f } : new[] { 0.62f, 0.74f }) { var h = On(sd * x, 0.260f, 0.044f); RoundBox(In("Body"), CARBON, h, new Vector3(0.008f, 0.130f, 0.070f), Quaternion.Euler(0, sd * 14f, sd * -10f), 0.15f, 8, 6); }
                        { var a = On(sd * 0.440f, 0.196f, 0.034f); var b = On(sd * 0.660f, 0.200f, 0.034f); var c = On(sd * 0.815f, 0.250f, 0.036f); Slat("Body", CARBON, new List<Vector3> { a, Vector3.Lerp(a, b, 0.5f) + Vector3.forward * 0.006f, b, Vector3.Lerp(b, c, 0.5f) + Vector3.forward * 0.004f, c }, 0.010f, 0.055f, Vector3.forward); }
                        for (int i = 0; i < (lod == 0 ? 3 : 1); i++) { float z = lod == 0 ? 1.420f + i * 0.075f : 1.48f; var l = new List<Vector3>(); for (int k = 0; k <= 5; k++) { float x = Mathf.Lerp(0.185f, 0.468f, k / 5f); l.Add(Hit(new Vector3(sd * x, 1.6f, z - 0.24f * (x - 0.30f)), Vector3.down) + Vector3.down * 0.016f); } Slat("Bonnet", CARBON, l, 0.006f, 0.050f, new Vector3(0, 0.55f, 0.835f)); }
                    }
                    // the hood over the roof's intake: a low arch, open ahead, that runs out into the roof
                    var g = new Vector3[13, 17]; var t = new Vector2[13, 17]; for (int i = 0; i < 13; i++) for (int k = 0; k < 17; k++) { float u = i / 12f, a = k / 16f * Mathf.PI, w = Mathf.Lerp(0.158f, 0.105f, u), hgt = 0.034f * (1f - Field.Step(0.35f, 1f, u)) + 0.002f, x = Mathf.Cos(a) * w, z = Mathf.Lerp(-0.440f, -0.860f, u) - 0.25f * x * x; var h = Hit(new Vector3(x, 1.6f, z), Vector3.down); g[i, k] = h + Vector3.up * (hgt * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.6f) - (k == 0 || k == 16 ? 0.004f : 0f)); t[i, k] = new Vector2(x, z); } var mb = In("Body"); int from = mb.v.Count; mb.Grid(ACCENT, g, t); if (mb.n[from + 6 * 17 + 8].y < 0f) mb.FlipFrom(from, ACCENT); var lip = new List<Vector3>(); for (int k = 0; k < 17; k++) lip.Add(g[0, k]); mb.Tube(ACCENT, lip, 0.0045f, 6, 1); { int f0 = mb.v.Count; for (int k = 0; k < 17; k++) mb.Add(g[1, k], Vector3.forward, t[1, k]); for (int k = 1; k < 16; k++) mb.TriN(DARK, f0, f0 + k, f0 + k + 1); }
                }
                // the tail lamp: one thin line along the edge of the body
                Line(TAIL, false, lod == 2 ? 0.0085f : 0.0058f, 0.002f, 34, (0.330f, 0.796f), (0.600f, 0.790f), (0.800f, 0.782f), (0.880f, 0.725f), (0.908f, 0.620f), (0.888f, 0.500f), (0.852f, 0.446f));
                if (lod == 0) HexMesh("Body", UNDER, Net, 0.0250f, 0.006f, (x, y) => Aft(x, y, 0.022f), 0.458f, 0.780f, 0.90f, 0.0034f); else if (lod == 1) foreach (float y in new[] { 0.50f, 0.55f, 0.60f, 0.65f, 0.70f, 0.75f }) { var l = new List<Vector3>(); float x1 = Span(Net, y, 0.012f); for (int k = -4; k <= 4; k++) l.Add(Aft(k / 4f * x1, y, 0.022f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.back); }
                { var h = Hit(new Vector3(0, 1.4f, 2.160f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.110f, 0.024f), 0.4f, Vector3.forward); }
                Lip(0.136f, 0.780f, true, 0.050f, 0.018f, CARBON);
                // the exhaust: one wide pipe in the middle of the mesh
                { var e = Exhausts[0]; int seg = lod == 0 ? 40 : lod == 1 ? 18 : 10; var mb = In("Body"); mb.Cylinder(CHROME, e + Vector3.forward * 0.12f, e, 0.070f, 0.070f, seg, false, false); if (lod < 2) { mb.Tube(CHROME, Circle(e, 0.068f, Quaternion.identity, seg), 0.0045f, lod == 0 ? 8 : 4, 1); mb.Cylinder(UNDER, e + Vector3.forward * 0.12f, e, 0.064f, 0.064f, seg, false, false, true); } mb.Disc(DARK, e + Vector3.forward * (lod < 2 ? 0.018f : 0.002f), Vector3.back, lod < 2 ? 0.065f : 0.070f, seg); }
                // the wing on its rams
                Blade("Rise_Wing", PAINT, 0.730f, 0.8480f, -1.945f, 0.250f, 0.028f, 1f, -0.110f, 0.022f, 0.84f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) { In("Rise_Wing").Cylinder(CHROME, new Vector3(sd * 0.300f, 0.845f, -1.930f), new Vector3(sd * 0.300f, 0.520f, -1.880f), 0.017f, 0.017f, lod == 0 ? 20 : 8, false, false); foreach (float z in new[] { -1.895f, -1.975f }) RoundBox(In("Rise_Wing"), CARBON, new Vector3(sd * 0.300f, 0.828f, z), new Vector3(0.050f, 0.020f, 0.050f), Quaternion.identity, 0.3f, 10, 6); }
                if (lod < 2) foreach (float x in new[] { -0.70f, -0.50f, -0.30f, -0.10f, 0.10f, 0.30f, 0.50f, 0.70f }) Fin("Body", CARBON, x, 0.011f, new[] { (-1.830f, 0.330f), (-2.120f, 0.418f) }, new[] { (-1.830f, 0.200f), (-2.160f, 0.230f) });
                NumberPlate(0.365f, 0.36f, 0.100f, 0.012f);
                if (lod < 2) EngineBay(-0.880f, -1.540f, 0.32f, 0.42f, 0.840f, UNDER, CHROME, 0.17f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.870f, -0.86f, 0.020f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "roof"));
                DoorMirrors(new Vector2(0.690f, 0.886f), new Vector3(0.185f, 0.098f, 0.105f), CARBON, 0.070f, 0.55f); WiperPair(0.870f, 1.120f, (-0.42f, 0.12f, -0.30f));
                var cabin = Here();
                if (lod == 0)
                {
                    // a bare tub: carbon floor, cards, dash and tunnel, thin buckets, a small suede wheel
                    float dt = 0.800f, df = 0.405f, fl = 0.164f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.355f, seatY = 0.010f, seatZ = 0.030f, half = 0.775f, tall = 0.86f, dashTop = dt, dashFront = df, dashBack = 0.80f, bulkhead = 0.94f, scuttle = 0.842f, sill = 0.850f, doorFront = 0.86f, doorBack = -0.500f, roof = 1.150f, headerZ = 0.24f, bench = false, shelfBack = -0.62f, wheelR = 0.164f, wheelShape = 2, spokes = new[] { 0f, 180f }, spokeSub = CARBON, winder = false, digital = true, carpet = CARBON, card = CARBON, panel = true, panelSub = CARBON, stack = false, screen = 0f, tunnel = 0.19f, lever = 0.030f, vents = true });
                    var mb = In("Body"); mb.Box(CARBON, new Vector3(0, 0.55f, -0.600f), new Vector3(1.40f, 0.76f, 0.02f)); RoundBox(mb, CARBON, new Vector3(0, fl + 0.105f, 0.00f), new Vector3(0.215f, 0.215f, 0.86f), Quaternion.identity, 0.2f, 18, 8); foreach (int sd in new[] { -1, 1 }) { RoundBox(mb, CARBON, new Vector3(sd * 0.355f, fl + 0.420f, -0.258f), new Vector3(0.45f, 0.62f, 0.026f), Quaternion.Euler(-22f, 0, 0), 0.3f, 22, 8); mb.Box(CARBON, new Vector3(sd * 0.690f, fl + 0.060f, 0.05f), new Vector3(0.120f, 0.130f, 1.30f)); }
                    var sq = Quaternion.Euler(12f, 0, 0); var sc = new Vector3(0, dt - 0.165f, df - 0.045f); RoundBox(mb, TRIM, sc, new Vector3(0.112f, 0.180f, 0.016f), sq, 0.12f, 16, 6); RoundBox(mb, DARK, sc + sq * new Vector3(0, 0, -0.006f), new Vector3(0.098f, 0.158f, 0.008f), sq, 0.08f, 16, 6); // an upright screen
                }
                else CabinFar(0.79f, 0.355f, 0.852f, -0.24f, 0.90f, -0.86f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // dark alloys with ten thin spokes
            static readonly Outline Window = new Outline(0.072f, -0.0160f, 0.008f, 0.206f, -0.0560f, 0.011f, 0.221f, 0f, 0.22f, 0.206f, 0.0560f, 0.011f, 0.072f, 0.0160f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 10, (r, w, r1) => w * 0.76f - 0.030f * Field.Step(0.034f, 0.125f, r) + 0.018f * Field.Step(0.155f, 0.222f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.180f, 0.034f, 0.010f, RIM, 0.009f, true);
        }
    }
}
