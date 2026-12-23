using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B04: the bonnet takes nearly half the length; a small rounded cabin sits almost over the rear
        // wheels and the tail curves down in one smooth surface. A wide rounded grille with one thick bar,
        // oval lamps with a curved brow, a tall vent with two fins, thin wide tail lamps, a spoiler that
        // lies flush in the tail and rises at speed, and two wide flat-sided outlets.
        sealed class CarB04 : Coach
        {
            public CarB04(CarSpec s) : base(s)
            {
                Top = new Cv(2.35f, 0.520f, 2.18f, 0.625f, 2.05f, 0.712f, 1.87f, 0.800f, 1.5f, 0.868f, 1.1f, 0.912f, 0.6f, 0.944f, 0.23f, 0.955f, -0.4f, 0.950f, -1.0f, 0.955f, -1.5f, 0.966f, -1.77f, 0.958f, -2.0f, 0.934f, -2.18f, 0.902f, -2.4f, 0.845f);
                Roof = new Cv(0.0f, 1.105f, -0.17f, 1.190f, -0.32f, 1.258f, -0.43f, 1.281f, -0.54f, 1.289f, -0.72f, 1.279f, -0.95f, 1.241f, -1.3f, 1.150f, -1.6f, 1.050f, -1.77f, 0.985f, -2.0f, 0.890f);
                Under = new Cv(2.30f, 0.150f, 1.8f, 0.130f, 1.2f, 0.122f, 0f, 0.120f, -1.2f, 0.126f, -1.75f, 0.185f, -2.4f, 0.250f);
                Plan = new Cv(2.25f, 0.790f, 2.0f, 0.868f, 1.7f, 0.930f, 1.315f, 0.952f, 0.7f, 0.918f, 0.1f, 0.904f, -0.4f, 0.914f, -0.9f, 0.945f, -1.315f, 0.957f, -1.75f, 0.938f, -2.1f, 0.878f, -2.4f, 0.790f);
                Front = new Cv(0.12f, 2.175f, 0.23f, 2.230f, 0.40f, 2.224f, 0.58f, 2.182f, 0.68f, 2.100f, 0.78f, 1.940f, 0.88f, 1.70f);
                Rear = new Cv(0.20f, 2.225f, 0.36f, 2.316f, 0.52f, 2.304f, 0.68f, 2.272f, 0.80f, 2.236f, 0.88f, 2.206f, 0.96f, 2.13f);
                GlassFoot = new Cv(0.35f, 0.680f, -0.05f, 0.738f, -0.6f, 0.750f, -1.0f, 0.705f, -1.4f, 0.612f, -1.8f, 0.480f, -2.1f, 0.360f); Waist = 0.945f; GlassLean = 0.46f; GlassBulge = 0.016f;
                LineY = 0.670f; UpBow = 0.50f; LowBow = 0.15f; ArchSwell = 0.012f; SwellWide = 0.14f; ArchR = 0.378f; NoseBow = 0.220f; TailBow = 0.190f; RoofCrown = 0.105f; BonnetCrown = 0.034f;
                KTop = 0.066f; KNose = 0.060f; KCorner = 0.170f; KTail = 0.046f; KTailCorner = 0.160f; KRoof = 0.082f; KPillar = 0.066f; KScreen = 0.050f; KWaist = 0.045f; KUnder = 0.042f;
                ScreenLow = new Vector2(0.23f, 0.954f); ScreenHigh = new Vector2(-0.32f, 1.260f); ScreenBow = 0.19f; ScreenBulge = 0.012f;
            }
            protected override (int near, int mid, int far) Crisp => (54000, 19000, 3700); protected override float InnerDeep => 0.038f;

            // a low, wide bulge along the bonnet, and softly raised front wings
            protected override float Deck(float ax, float y, float z)
            {
                float along = Field.Step(0.30f, 0.75f, z) * (1f - Field.Step(1.70f, 2.05f, z)), half = Mathf.Lerp(0.360f, 0.300f, (z - 0.4f) / 1.5f), u = (ax - 0.720f) / 0.150f;
                return base.Deck(ax, y, z) - 0.013f * along * (1f - Field.Step(half - 0.02f, half + 0.070f, ax)) + 0.013f * along - 0.026f * Mathf.Exp(-u * u) * Field.Step(0.75f, 1.25f, z) * (1f - Field.Step(1.85f, 2.10f, z));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.045f, 0.976f, 0.016f, -0.275f, 1.158f, 0.05f, -0.455f, 1.200f, 0.12f, -0.835f, 1.182f, 0.016f, -0.905f, 0.974f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.988f, 0.976f, 0.016f, -0.925f, 1.166f, 0.018f, -1.090f, 1.122f, 0.08f, -1.330f, 1.022f, 0.025f, -1.250f, 0.984f, 0.040f);
            static readonly Outline Pillar = new Outline(-0.894f, 0.962f, 0f, -0.999f, 0.962f, 0f, -0.935f, 1.178f, 0f, -0.825f, 1.194f, 0f);
            static readonly Outline Door = new Outline(0.470f, 0.262f, 0.05f, 0.520f, 0.60f, 0.4f, 0.360f, 0.920f, 0.10f, 0.085f, 0.968f, 0.03f, -0.270f, 1.166f, 0.05f, -0.455f, 1.208f, 0.12f, -0.880f, 1.189f, 0.004f, -0.952f, 0.962f, 0.2f, -0.960f, 0.74f, 0.2f, -0.835f, 0.46f, 0.2f, -0.830f, 0.262f, 0.05f);
            static readonly Outline Handle = new Outline(-0.600f, 0.782f, 0.015f, -0.600f, 0.820f, 0.015f, -0.800f, 0.828f, 0.015f, -0.800f, 0.790f, 0.015f);
            static readonly Outline Gill = new Outline(0.610f, 0.430f, 0.012f, 0.700f, 0.425f, 0.018f, 0.785f, 0.705f, 0.020f, 0.655f, 0.725f, 0.012f);
            static readonly Outline Fuel = new Outline(-1.560f, 0.800f, 0.05f, -1.680f, 0.800f, 0.05f, -1.680f, 0.905f, 0.05f, -1.560f, 0.905f, 0.05f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Grille = new Outline(-0.5f, 0.385f, 0f, 0.480f, 0.385f, 0.080f, 0.598f, 0.480f, 0.080f, 0.520f, 0.618f, 0.090f, -0.5f, 0.642f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.205f, 0f, 0.470f, 0.205f, 0.020f, 0.370f, 0.322f, 0.030f, -0.5f, 0.330f, 0f), Corner = new Outline(0.545f, 0.215f, 0.020f, 0.830f, 0.232f, 0.030f, 0.790f, 0.365f, 0.030f, 0.470f, 0.320f, 0.030f);
            static readonly Outline Screen = new Outline(-0.5f, 0.978f, 0f, 0.36f, 0.974f, 1f, 0.636f, 0.976f, 0.030f, 0.520f, 1.176f, 0.055f, 0.28f, 1.210f, 1f, -0.5f, 1.220f, 0f);
            static readonly Outline Tails = new Outline(0.360f, 0.782f, 0.012f, 0.640f, 0.768f, 0.05f, 0.98f, 0.748f, 0f, 0.98f, 0.812f, 0f, 0.700f, 0.834f, 0.05f, 0.375f, 0.826f, 0.012f), TailSide = new Outline(-2.60f, 0.50f, 0f, -1.960f, 0.60f, 0f, -1.925f, 0.795f, 0.02f, -2.000f, 0.90f, 0f, -2.60f, 1.00f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.720f, 0.10f, 0f, 0.665f, 0.385f, 0.045f, 0.330f, 0.400f, 0.05f, 0.260f, 0.345f, 0.05f, -0.5f, 0.340f, 0f);
            // from above (|x|, z)
            static readonly Outline BackGlass = new Outline(-0.5f, -1.040f, 0f, 0.430f, -1.070f, 0.10f, 0.480f, -1.36f, 0.5f, 0.420f, -1.640f, 0.10f, -0.5f, -1.690f, 0f), Hatch = new Outline(-0.5f, -0.995f, 0f, 0.480f, -1.025f, 0.08f, 0.585f, -1.45f, 0.5f, 0.655f, -1.85f, 0.20f, 0.640f, -2.055f, 0.05f, -0.5f, -2.140f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.23f, 0.23f), new Vector2(2.18f, 0.58f), new Vector2(1.87f, 0.80f), new Vector2(0.23f, 0.95f), new Vector2(-0.32f, 1.26f), new Vector2(-0.54f, 1.29f), new Vector2(-0.95f, 1.24f), new Vector2(-1.77f, 0.98f), new Vector2(-2.18f, 0.88f), new Vector2(-2.32f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.00f, 0.09f, -2.34f), new Vector3(1.00f, 1.31f, 2.26f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.88f, 0.58f, 0.48f) }, { "Door_FR", new Vector3(0.88f, 0.58f, 0.48f) }, { "Hatch", new Vector3(0f, 1.215f, -1.010f) }, { "Bonnet", new Vector3(0f, 0.690f, 2.02f) }, { "Handle_L", new Vector3(-0.900f, 0.80f, -0.610f) }, { "Handle_R", new Vector3(0.900f, 0.80f, -0.610f) }, { "Rise_Wing", new Vector3(0f, 0.920f, -1.990f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.085f, -0.030f), -14f);
            public override Vector3 Eye => new Vector3(-0.375f, 1.050f, -0.68f);
            public override Vector3 HeadLamp => new Vector3(0.70f, 0.615f, 2.03f);
            public override Vector3 TailLamp => new Vector3(0.62f, 0.800f, -2.15f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.500f, 0.300f, -2.262f), new Vector3(0.500f, 0.300f, -2.262f) };

            static float Oval(Vector3 p) { float dx = p.x - 0.722f, dy = p.y - 0.612f, u = (dx + 0.35f * dy) / 0.118f, v = (dy - 0.22f * dx) / 0.076f; return (Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 2.3f) + Mathf.Pow(Mathf.Abs(v), 2.3f), 1f / 2.3f) - 1f) * 0.078f; }
            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.050f;
                ClearLamp(Sym(p => Mathf.Max(Oval(p), 1.4f - p.z)), TRIM, 0.045f, "headlamp");
                Area(FrontLine(Grille, 1.7f), DARK, 0.002f, null, Paint, "grille", 0.018f, UNDER, new Vector3(0, 0, far)); foreach (var o in new[] { Intake, Corner }) Area(FrontLine(o, 1.5f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, -0.5f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(BackGlass.D(p.x, p.z), 0.94f - p.y)), 0.024f, "backglass", TRIM);
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(CornerLine(Tails, TailSide), TAIL, 0.003f, Inset(0.002f), Paint, "lamp", 0.012f, TRIM);
                Area(SideLine(Gill, 0.5f), DARK, 0.002f, null, Paint, "gill", 0.014f, UNDER, new Vector3(lod == 2 ? -0.008f : -0.030f, 0, 0));
                Area(RearLine(Diffuser, -1.80f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.196f, Mathf.Max(Mathf.Abs(p.z) - 0.880f, 0.5f - p.x))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.018f), Paint, "skirt", 0.020f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.19f * p.x * p.x - 0.268f) - 0.015f, Mathf.Max(p.x - 0.58f, 0.84f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.520f, 1.68f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.610f, p.z + 1.69f), null, q => Skin(q) && q.mat == PAINT, 0.003f); foreach (int sd in new[] { -1, 1 }) { int s = sd; Shut(p => p.x * s > 0f ? Mathf.Max(Handle.D(p.z, p.y), 0.5f - p.x * s) : 0.5f, s < 0 ? "Handle_L" : "Handle_R", q => Skin(q) && q.mat == PAINT, 0.003f, 0.010f); } }
                SquareHoles(0.098f, 0.040f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.845f - p.y)), "Hatch", "lamp");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.700f, 0.545f, (p.z - 0.3f) / 1.7f), Mathf.Max(0.296f - p.z - 0.19f * p.x * p.x, 0.672f - p.y)));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                List<Vector3> Row(float x0, float x1, float y, float under, int n) { var l = new List<Vector3>(); for (int k = 0; k <= n; k++) l.Add(On(Mathf.Lerp(x0, x1, k / (float)n), y, under)); return l; }
                if (lod == 0) HexMesh("Body", UNDER, Grille, 0.0165f, 0.010f, (x, y) => On(x, y, 0.038f), 0.390f, 0.640f, 0.60f, 0.0024f);
                // one thick bar across the grille, and the large round badge on it
                { float x1 = Span(Grille, 0.512f, 0.012f); Slat("Body", CHROME, Row(-x1, x1, 0.512f, 0.002f, lod == 0 ? 18 : lod == 1 ? 8 : 6), 0.026f, 0.034f, Vector3.forward); var h = Hit(Whole, new Vector3(0, 0.512f, 2.9f), Vector3.back); RoundBadge("Body", h + Vector3.forward * 0.004f, Vector3.forward, 0.076f); }
                if (lod < 2)
                {
                    foreach (float y in lod == 0 ? new[] { 0.232f, 0.262f, 0.292f } : new[] { 0.262f }) { float x1 = Span(Intake, y, 0.012f); Slat("Body", UNDER, Row(-x1, x1, y, 0.028f, lod == 0 ? 10 : 6), 0.005f, 0.016f, Vector3.forward); }
                    foreach (int sd in new[] { -1, 1 })
                    {
                        foreach (float y in lod == 0 ? new[] { 0.262f, 0.300f } : new[] { 0.280f }) { float x0 = Mathf.Lerp(0.555f, 0.500f, (y - 0.22f) / 0.09f); Slat("Body", UNDER, Row(sd * (x0 + 0.02f), sd * Span(Corner, y, 0.012f, x0 + 0.03f), y, 0.026f, 5), 0.006f, 0.022f, Vector3.forward); }
                        // the curved brow of light over a projector
                        var l = new List<Vector3>(); int n = lod == 0 ? 14 : 6; for (int k = 0; k <= n; k++) { float a = Mathf.Lerp(200f, 22f, k / (float)n) * Mathf.Deg2Rad, u = 0.090f * Mathf.Cos(a), v = 0.054f * Mathf.Sin(a); l.Add(On(sd * (0.722f + u - 0.30f * v), 0.612f + v + 0.20f * u, 0.013f)); } In("Body").Tube(HEAD, l, 0.0056f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f));
                        var c = On(sd * 0.728f, 0.600f, 0.022f); RoundLamp(c, 0.027f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(c), 0.35f)), 0.026f);
                        // two fins in the vent behind the front wheel
                        foreach (var (y, z) in new[] { (0.630f, 0.705f), (0.530f, 0.675f) }) { var h = Hit(new Vector3(sd * 1.4f, y, z), Vector3.left * sd); Pad("Body", CHROME, h + new Vector3(sd * -0.006f, 0, 0), new Vector3(0.022f, 0.014f, 0.112f), 0.35f, Quaternion.Euler(-4f, 0, 0), 14, 6); }
                        Fin("Body", UNDER, sd * 0.150f, 0.012f, new[] { (-2.060f, 0.270f), (-2.290f, 0.320f) }, new[] { (-2.060f, 0.175f), (-2.300f, 0.205f) });
                    }
                }
                { var h = Hit(Whole, new Vector3(0, 0.800f, -2.9f), Vector3.forward); RoundBadge("Body", h, Out(h), 0.042f); }
                Lip(0.150f, 0.760f, true, 0.035f, 0.020f, UNDER);
                // the spoiler: at rest it lies on the tail like a part of it; two arms carry it up
                Blade("Rise_Wing", PAINT, 0.600f, 0.9215f, -2.075f, 0.150f, 0.018f, -15f, -0.150f, 0.050f, 0.92f);
                if (lod < 2) foreach (int sd in new[] { -1, 1 }) Fin("Rise_Wing", UNDER, sd * 0.300f, 0.016f, new[] { (-2.030f, 0.905f), (-2.090f, 0.890f) }, new[] { (-2.010f, 0.800f), (-2.070f, 0.785f) });
                NumberPlate(0.620f, 0.42f, 0.115f, 0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.935f, -1.62f, 0.022f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen"));
                DoorMirrors(new Vector2(-0.055f, 0.985f), new Vector3(0.185f, 0.116f, 0.110f), PAINT, 0.055f, 0.65f);
                SquarePipes(0.094f, 0.036f, 0.2f, CHROME, 5f, 0.06f); WiperPair(0.976f, 0.205f, (-0.54f, 0.00f, -0.44f), (0.00f, 0.54f, 0.12f));
                if (lod == 2) SideStrip(TRIM, 0.090f, (-0.950f, 0.974f), (-0.916f, 1.080f), (-0.880f, 1.176f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.890f, df = -0.070f, fl = 0.180f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.375f, seatY = 0.030f, seatZ = -0.52f, half = 0.785f, tall = 0.96f, dashTop = dt, dashFront = df, dashBack = 0.18f, bulkhead = 0.26f, scuttle = 0.935f, sill = 0.935f, doorFront = 0.26f, doorBack = -0.900f, roof = 1.235f, headerZ = -0.38f, bench = false, shelfBack = -1.62f, wheelR = 0.180f, wheelShape = 2, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 2, screen = 0.22f, vents = false, tunnel = 0.30f, lever = 0.035f });
                    var mb = In("Body"); var I = Quaternion.identity;
                    // the very wide tunnel, its controls in two rows like the banks of a V8
                    RoundBox(mb, INTERIOR, new Vector3(0, fl + 0.215f, -0.39f), new Vector3(0.36f, 0.25f, 0.78f), Quaternion.Euler(-5f, 0, 0), 0.25f, 26, 10); RoundBox(mb, TRIM, new Vector3(0, fl + 0.338f, -0.30f), new Vector3(0.24f, 0.012f, 0.46f), Quaternion.Euler(-5f, 0, 0), 0.3f, 22, 6);
                    for (int k = 0; k < 4; k++) foreach (int sd in new[] { -1, 1 }) { var c = new Vector3(sd * (0.060f + k * 0.0075f), fl + 0.350f + (k - 1.5f) * 0.0072f, -0.30f + (k - 1.5f) * -0.082f + 0.05f); mb.Cylinder(CHROME, c - Vector3.up * 0.014f, c + Vector3.up * 0.010f, 0.0235f, 0.0215f, 20, false, true); mb.Cylinder(TRIM, c, c + Vector3.up * 0.0108f, 0.0165f, 0.0165f, 18, false, true); }
                    // four round vents in a row
                    foreach (float x in new[] { -0.129f, -0.043f, 0.043f, 0.129f }) { var c = new Vector3(x, dt - 0.058f, df - 0.012f); mb.Cylinder(CHROME, c + Vector3.forward * 0.03f, c, 0.037f, 0.037f, 26, false, false); mb.Disc(DARK, c + Vector3.forward * 0.004f, Vector3.back, 0.034f, 24); mb.Disc(CHROME, c, Vector3.back, 0.037f, 26, null, 0.0325f); RoundBox(mb, TRIM, c + Vector3.forward * 0.001f, new Vector3(0.012f, 0.012f, 0.006f), I, 0.5f, 10, 4); foreach (float a in new[] { 0f, 60f, 120f }) RoundBox(mb, TRIM, c + Vector3.forward * 0.003f, new Vector3(0.066f, 0.0045f, 0.005f), Quaternion.Euler(0, 0, a), 0.3f, 8, 4); }
                    // the load floor behind the seats, a brace across it
                    RoundBox(mb, INTERIOR, new Vector3(0, 0.560f, -1.31f), new Vector3(1.10f, 0.06f, 0.66f), I, 0.2f, 20, 6); RoundBox(mb, INTERIOR, new Vector3(0, 0.470f, -0.99f), new Vector3(1.24f, 0.56f, 0.06f), I, 0.2f, 20, 6); mb.Cylinder(CHROME, new Vector3(-0.54f, 0.720f, -1.10f), new Vector3(0.54f, 0.720f, -1.10f), 0.016f, 0.016f, 10, false, false); foreach (int sd in new[] { -1, 1 }) mb.Box(INTERIOR, new Vector3(sd * 0.600f, 0.70f, -1.29f), new Vector3(0.03f, 0.42f, 0.66f));
                }
                else CabinFar(0.88f, 0.375f, 0.935f, -0.82f, 0.10f, -1.45f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // dark alloys with ten spokes, an inch larger at the back
            static Outline Slot(float k) => new Outline(0.074f * k, -0.0130f, 0.008f, 0.207f * k, -0.0510f * k, 0.012f, 0.221f * k, 0f, 0.22f, 0.207f * k, 0.0510f * k, 0.012f, 0.074f * k, 0.0130f, 0.008f);
            static readonly Outline[] Slots = { Slot(1f), Slot(1.054f) };
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Slots[front ? 0 : 1], 10, (r, w, r1) => w * 0.76f - 0.026f * Field.Step(0.036f, 0.130f, r) + 0.014f * Field.Step(0.160f, 0.222f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.176f, 0.034f, 0.010f, RIM, 0.009f, true);
        }
    }
}
