using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B01: a mid-engined two-seater: a short low nose, the cabin far forward, a long wide rear deck
        // with the engine under louvred glass. Sharp creases; doors scooped towards a boomerang-shaped
        // intake behind them, which a bright strip from the roof outlines.
        sealed class CarB01 : Coach
        {
            public CarB01(CarSpec s) : base(s)
            {
                Top = new Cv(2.40f, 0.480f, 2.31f, 0.520f, 2.2f, 0.566f, 1.99f, 0.642f, 1.6f, 0.762f, 1.36f, 0.816f, 1.16f, 0.858f, 0.8f, 0.866f, 0.2f, 0.864f, -0.4f, 0.880f, -0.8f, 0.915f, -1.2f, 0.956f, -1.62f, 0.987f, -1.9f, 0.976f, -2.18f, 0.946f, -2.4f, 0.930f);
                Roof = new Cv(0.60f, 1.105f, 0.37f, 1.206f, 0.2f, 1.229f, 0.09f, 1.234f, -0.1f, 1.226f, -0.42f, 1.173f, -0.8f, 1.112f, -1.2f, 1.050f, -1.62f, 0.982f, -1.9f, 0.930f, -2.2f, 0.870f);
                Under = new Cv(2.4f, 0.150f, 1.8f, 0.132f, 1.2f, 0.128f, 0f, 0.126f, -1.2f, 0.130f, -1.8f, 0.190f, -2.3f, 0.255f);
                Plan = new Cv(2.35f, 0.760f, 2.0f, 0.876f, 1.7f, 0.934f, 1.36f, 0.950f, 0.9f, 0.926f, 0.4f, 0.905f, -0.2f, 0.912f, -0.7f, 0.938f, -1.1f, 0.959f, -1.36f, 0.962f, -1.8f, 0.945f, -2.1f, 0.915f, -2.35f, 0.875f);
                Front = new Cv(0.12f, 2.305f, 0.22f, 2.361f, 0.33f, 2.352f, 0.47f, 2.312f, 0.54f, 2.235f, 0.60f, 2.10f, 0.67f, 1.92f);
                Rear = new Cv(0.20f, 2.190f, 0.37f, 2.269f, 0.55f, 2.250f, 0.74f, 2.225f, 0.88f, 2.215f, 0.94f, 2.192f, 1.0f, 2.160f);
                GlassFoot = new Cv(1.1f, 0.675f, 0.5f, 0.742f, 0f, 0.764f, -0.4f, 0.752f, -0.8f, 0.700f, -1.2f, 0.610f, -1.7f, 0.490f, -2.1f, 0.400f); Waist = 0.872f; GlassLean = 0.52f; GlassBulge = 0.010f;
                LineY = 0.752f; LineSlope = -0.040f; LineLean = 0.36f; LineK = 0.010f; SideLean = 0.075f; TuckY = 0.42f; Tuck = 0.30f; ArchSwell = 0.010f; ArchR = 0.372f; NoseBow = 0.270f; TailBow = 0.100f; RoofCrown = 0.090f; BonnetCrown = 0.030f;
                KTop = 0.030f; KNose = 0.030f; KCorner = 0.120f; KTail = 0.022f; KTailCorner = 0.075f; KRoof = 0.060f; KPillar = 0.050f; KScreen = 0.045f; KWaist = 0.022f; KUnder = 0.036f;
                ScreenLow = new Vector2(1.16f, 0.862f); ScreenHigh = new Vector2(0.37f, 1.206f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (56000, 18600, 3800); protected override float InnerDeep => 0.040f;

            // sharp-topped wings over the wheels, two creases that draw together towards the nose
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.75f, 1.15f, z) * (1f - Field.Step(1.65f, 2.10f, z)), rear = (1f - Field.Step(-1.0f, -0.55f, z)) * Field.Step(-2.2f, -1.7f, z);
                float u = (ax - 0.795f) / 0.17f, v = (ax - 0.80f) / 0.20f; d -= 0.046f * front * Mathf.Exp(-u * u) + 0.018f * rear * Mathf.Exp(-v * v);
                float half = Mathf.Lerp(0.500f, 0.235f, (z - 1.15f) / 1.0f), along = Field.Step(1.10f, 1.35f, z) * (1f - Field.Step(2.05f, 2.25f, z)); return d - 0.015f * along * (1f - Field.Step(half - 0.012f, half + (lod == 0 ? 0.035f : 0.070f), ax));
            }
            // the doors are hollowed out towards the intake; the rear wing starts proud behind it
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 1.02f || z > 1.0f || z < -0.95f) return d;
                float deep = (1f - Field.Step(-0.55f, 0.85f, z)) * Field.Step(-0.88f, -0.70f, z); return d + 0.058f * deep * Field.Bell(y - 0.585f, 0.155f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.915f, 0.897f, 0.012f, 0.345f, 1.122f, 0.05f, 0.140f, 1.160f, 0.12f, -0.205f, 1.136f, 0.016f, -0.372f, 0.902f, 0.016f);
            static readonly Outline Door = new Outline(0.915f, 0.262f, 0.05f, 0.985f, 0.60f, 0.4f, 0.945f, 0.889f, 0.016f, 0.350f, 1.131f, 0.05f, 0.140f, 1.170f, 0.12f, -0.222f, 1.144f, 0.008f, -0.392f, 0.900f, 0.1f, -0.500f, 0.660f, 0.2f, -0.430f, 0.262f, 0.05f);
            static readonly Outline Intake = new Outline(-0.428f, 0.915f, 0.008f, -0.464f, 0.921f, 0.008f, -0.610f, 0.800f, 0.10f, -0.800f, 0.650f, 0.045f, -0.690f, 0.440f, 0.10f, -0.560f, 0.318f, 0.012f, -0.500f, 0.318f, 0.012f, -0.605f, 0.500f, 0.10f, -0.632f, 0.655f, 0.05f, -0.535f, 0.800f, 0.10f);
            static readonly Outline Strip = new Outline(-0.232f, 1.146f, 0f, -0.262f, 1.146f, 0f, -0.480f, 0.915f, 0f, -0.436f, 0.900f, 0f);
            static readonly Outline Fuel = new Outline(-0.985f, 0.790f, 0.02f, -1.110f, 0.805f, 0.02f, -1.095f, 0.905f, 0.02f, -0.990f, 0.895f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.560f, 0.548f, 0.010f, 0.860f, 0.640f, 0.03f, 0.885f, 0.735f, 0.02f, 0.830f, 0.735f, 0.03f, 0.545f, 0.590f, 0.010f);
            static readonly Outline Corner = new Outline(0.545f, 0.232f, 0.025f, 0.800f, 0.240f, 0.03f, 0.860f, 0.430f, 0.03f, 0.745f, 0.462f, 0.03f, 0.560f, 0.340f, 0.03f);
            static readonly Outline Middle = new Outline(-0.5f, 0.222f, 0f, 0.440f, 0.222f, 0.015f, 0.470f, 0.262f, 0.015f, 0.380f, 0.300f, 0.02f, -0.5f, 0.306f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.890f, 0f, 0.36f, 0.886f, 1f, 0.655f, 0.876f, 0.025f, 0.512f, 1.140f, 0.045f, 0.28f, 1.176f, 1f, -0.5f, 1.184f, 0f);
            static readonly Outline LampOut = new Outline(0.735f, 0.712f, 0.012f, 0.870f, 0.735f, 0.015f, 0.885f, 0.835f, 0.012f, 0.725f, 0.842f, 0.012f), LampIn = new Outline(0.545f, 0.700f, 0.012f, 0.690f, 0.712f, 0.012f, 0.680f, 0.842f, 0.012f, 0.505f, 0.836f, 0.012f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.840f, 0.10f, 0f, 0.815f, 0.395f, 0.02f, 0.500f, 0.405f, 0.02f, 0.440f, 0.470f, 0.02f, -0.5f, 0.476f, 0f);
            // from above (|x|, z)
            static readonly Outline Glass = new Outline(-0.5f, -0.600f, 0f, 0.400f, -0.630f, 0.05f, 0.425f, -1.05f, 0.7f, 0.345f, -1.560f, 0.05f, -0.5f, -1.600f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.500f, 0f, 0.470f, -0.525f, 0.04f, 0.560f, -1.10f, 0.8f, 0.620f, -1.70f, 0.4f, 0.600f, -2.045f, 0.06f, -0.5f, -2.070f, 0f);
            static readonly Outline Targa = new Outline(-0.5f, 0.225f, 0f, 0.455f, 0.185f, 0.05f, 0.470f, -0.250f, 0.04f, -0.5f, -0.262f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.36f, 0.22f), new Vector2(2.31f, 0.47f), new Vector2(1.99f, 0.64f), new Vector2(1.16f, 0.86f), new Vector2(0.37f, 1.21f), new Vector2(0.09f, 1.23f), new Vector2(-0.42f, 1.17f), new Vector2(-1.62f, 0.99f), new Vector2(-2.18f, 0.94f), new Vector2(-2.27f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.0f, 0.10f, -2.29f), new Vector3(1.0f, 1.26f, 2.38f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.87f, 0.55f, 0.93f) }, { "Door_FR", new Vector3(0.87f, 0.55f, 0.93f) }, { "Hatch", new Vector3(0f, 1.150f, -0.52f) }, { "Bonnet", new Vector3(0f, 0.845f, 1.19f) }, { "Targa", new Vector3(0f, 1.210f, -0.25f) },
            };
            public override Vector3 Eye => new Vector3(-0.37f, 1.010f, 0.05f);
            public override Vector3 HeadLamp => new Vector3(0.70f, 0.630f, 1.98f);
            public override Vector3 TailLamp => new Vector3(0.70f, 0.775f, -2.17f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.735f, 0.335f, -2.225f), new Vector3(-0.600f, 0.335f, -2.240f), new Vector3(0.600f, 0.335f, -2.240f), new Vector3(0.735f, 0.335f, -2.225f) };

            protected override void Cuts()
            {
                Arches(0.022f);
                ClearLamp(FrontLine(Lamp, 1.5f), TRIM, 0.050f, "headlamp");
                foreach (var o in new[] { Corner, Middle }) Area(FrontLine(o, 1.5f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, lod == 2 ? -0.012f : -0.050f));
                Pane(FrontLine(Screen, 0.30f), 0.016f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.90f - p.y)), 0.022f, "backglass", TRIM);
                SidePanes(new[] { DoorGlass }, 0.012f);
                var strip = Sym(p => Mathf.Max(Mathf.Min(Intake.D(p.z, p.y) - 0.021f, Strip.D(p.z, p.y)), 0.4f - p.x)); Area(strip, ACCENT, 0.002f, Plate(strip, 0.003f), Paint, "sidetrim", 0.010f);
                Area(SideLine(Intake), DARK, 0f, Inset(lod == 2 ? 0.020f : 0.065f), Tag("sidetrim"), "sideintake", 0.012f, UNDER);
                foreach (var o in new[] { LampOut, LampIn }) { Area(RearLine(o, -1.9f), TRIM, 0.003f, Inset(0.010f), Paint, "tailframe", 0.010f, TRIM); var lit = RearLine(o, -1.9f); Area(In(lit, 0.009f), TAIL, 0f, Inset(0.001f), Tag("tailframe"), "lamp", 0.008f, TRIM); }
                Area(RearLine(Diffuser, -1.80f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.205f, Mathf.Max(p.z - 0.930f, Mathf.Max(-0.920f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.012f), Paint, "skirt", 0.016f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 1.200f) - 0.014f, Mathf.Max(p.x - 0.60f, 0.76f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.560f + 0.10f * (2.3f - p.z), 1.72f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.655f, p.z + 1.74f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                SquareHoles(0.052f, 0.040f); FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.80f - p.y)), "Hatch", "lamp", "tailframe", "sidetrim", "sideintake");
                if (lod < 2) Shut(Sym(p => Mathf.Max(Targa.D(p.x, p.z), 1.05f - p.y)), "Targa", q => Skin(q) && q.mat == PAINT, 0.004f, 0.016f);
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.640f, 0.440f, (p.z - 1.15f) / 0.95f), Mathf.Max(1.228f - p.z - 0.16f * p.x * p.x, Mathf.Max(p.z + 0.30f * p.x * p.x - 2.110f, 0.45f - p.y))));
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[CLOTH] = m[ACCENT]; m[ACCENT] = Shared("satintrim", () => GenAssets.Lit("Car_TrimSatin", new Color(0.50f, 0.51f, 0.52f), TextureGen.PaintDetail(), 4f, 0.95f, 0.66f, 0.2f)); }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) foreach (int sd in new[] { -1, 1 })
                {
                    // two projectors and a line of light along the lamp's upper edge
                    foreach (var (x, y, r) in new[] { (0.800f, 0.675f, 0.024f), (0.705f, 0.632f, 0.022f) }) { var h = On(sd * x, y, 0.020f); RoundLamp(h, r, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.35f)), 0.026f); }
                    var l = new List<Vector3>(); int n = lod == 0 ? 10 : 4; for (int k = 0; k <= n; k++) { float t = k / (float)n; l.Add(On(sd * Mathf.Lerp(0.565f, 0.838f, t), Mathf.Lerp(0.586f, 0.722f, t), 0.013f)); } In("Body").Tube(HEAD, l, 0.0050f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f));
                    l = new List<Vector3>(); for (int k = 0; k <= 6; k++) l.Add(On(sd * Mathf.Lerp(0.572f, 0.812f, k / 6f), 0.338f, 0.004f)); Slat("Body", TRIM, l, 0.013f, 0.050f, Vector3.forward); // the blade across the corner intake
                    if (lod == 0) for (int i = 0; i < 4; i++) { l = new List<Vector3>(); float y = 0.262f + i * 0.045f + (i > 1 ? 0.020f : 0f); for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.565f + Mathf.Max(0f, y - 0.34f) * 1.4f, 0.800f, k / 5f), y, 0.034f)); Slat("Body", UNDER, l, 0.004f, 0.010f, Vector3.forward); }
                }
                if (lod == 0) foreach (float y in new[] { 0.246f, 0.276f }) { var l = new List<Vector3>(); for (int k = -6; k <= 6; k++) l.Add(On(k / 6f * 0.40f, y, 0.030f)); Slat("Body", UNDER, l, 0.005f, 0.014f, Vector3.forward); }
                { var h = Hit(Whole, new Vector3(0, 0.455f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.115f, 0.050f), 0.35f, Vector3.up); h = Hit(Whole, new Vector3(0, 0.800f, -2.9f), Vector3.forward); Badge("Body", h, Out(h), new Vector2(0.115f, 0.050f), 0.35f, Vector3.up); }
                Lip(0.152f, 0.800f, true, 0.045f, 0.022f, UNDER);
                if (lod < 2) foreach (float x in new[] { -0.30f, -0.10f, 0.10f, 0.30f }) Pad("Body", UNDER, new Vector3(x, 0.300f, -2.225f), new Vector3(0.012f, 0.170f, 0.110f), 0.2f, null, 10, 6);
                NumberPlate(0.605f, 0.42f, 0.115f, 0.006f);
                Lip(0.922f, 0.740f, false, 0.034f, 0.026f, TRIM);
                // louvres across the glass, the engine below it
                if (lod < 2)
                {
                    int bars = lod == 0 ? 6 : 4; for (int i = 0; i < bars; i++) { float z = Mathf.Lerp(-0.72f, -1.46f, i / (bars - 1f)), x = Mathf.Lerp(0.385f, 0.335f, i / (bars - 1f)); foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) l.Add(Hit(new Vector3(sd * Mathf.Lerp(0.185f, x, k / 4f), 1.6f, z), Vector3.down) + Vector3.up * 0.004f); Slat("Hatch", TRIM, l, 0.007f, 0.055f, new Vector3(0, 0.30f, 0.954f)); } }
                    EngineBay(-0.560f, -1.700f, 0.50f, 0.44f, 0.930f, CLOTH);
                }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.875f, -0.52f, 0.022f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "sidetrim"));
                DoorMirrors(new Vector2(0.720f, 0.905f), new Vector3(0.190f, 0.112f, 0.105f), PAINT, 0.055f, 0.50f);
                SquarePipes(0.052f, 0.040f, 0.2f, CHROME, 7f, 0.12f); WiperPair(0.888f, 1.120f, (-0.56f, 0.00f, -0.46f), (0.00f, 0.56f, 0.12f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.800f, df = 0.500f, fl = 0.180f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.370f, seatY = 0.020f, seatZ = 0.115f, half = 0.780f, tall = 0.92f, dashTop = dt, dashFront = df, dashBack = 0.88f, bulkhead = 0.98f, scuttle = 0.850f, sill = 0.858f, doorFront = 0.90f, doorBack = -0.37f, roof = 1.195f, headerZ = 0.30f, bench = false, shelfBack = -0.53f, wheelR = 0.176f, wheelShape = 1, spokes = new[] { 0f, 180f }, winder = false, digital = true, tunnel = 0.27f, lever = 0.030f });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.56f, -0.525f), new Vector3(1.40f, 0.76f, 0.02f)); // the wall to the engine
                    // the ridge of buttons from the dash down between the seats
                    var a = new Vector3(0.150f, dt + 0.010f, df + 0.07f); var b = new Vector3(0.135f, fl + 0.345f, -0.06f); var dir = (b - a).normalized; var q = Quaternion.LookRotation(dir, Vector3.up); RoundBox(mb, INTERIOR, (a + b) * 0.5f + Vector3.down * 0.045f, new Vector3(0.055f, 0.115f, (b - a).magnitude), q, 0.25f, 18, 8);
                    for (int i = 0; i < 16; i++) RoundBox(mb, i % 5 == 2 ? CHROME : TRIM, Vector3.Lerp(a, b, 0.10f + i * 0.052f) + q * new Vector3(0, 0.014f, 0), new Vector3(0.032f, 0.008f, 0.020f), q, 0.35f, 8, 4);
                    RoundBox(mb, TRIM, new Vector3(0.02f, dt + 0.005f, df - 0.020f), new Vector3(0.22f, 0.145f, 0.020f), Quaternion.Euler(10f, -12f, 0), 0.12f, 20, 6); RoundBox(mb, DARK, new Vector3(0.018f, dt + 0.005f, df - 0.028f), new Vector3(0.20f, 0.125f, 0.012f), Quaternion.Euler(10f, -12f, 0), 0.10f, 20, 6);
                }
                else CabinFar(0.80f, 0.37f, 0.87f, -0.16f, 0.95f, -0.50f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // five split spokes
            static Outline Big(float k) => new Outline(0.082f * k, -0.0200f, 0.012f, 0.208f * k, -0.0860f * k, 0.014f, 0.226f * k, 0f, 0.23f, 0.208f * k, 0.0860f * k, 0.014f, 0.082f * k, 0.0200f, 0.012f);
            static Outline Slit(float k) => new Outline(0.092f * k, -0.0050f, 0.004f, 0.212f * k, -0.0270f * k, 0.010f, 0.226f * k, 0f, 0.23f, 0.212f * k, 0.0270f * k, 0.010f, 0.092f * k, 0.0050f, 0.004f);
            static readonly Outline[] Bigs = { Big(1f), Big(1.054f) }, Slits = { Slit(1f), Slit(1.054f) };
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Bigs[front ? 0 : 1], 5, (r, w, r1) => w * 0.76f - 0.034f * Field.Step(0.036f, 0.130f, r) + 0.020f * Field.Step(0.165f, 0.226f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.175f, 0.033f, 0.010f, RIM, 0.009f, true, "", Slits[front ? 0 : 1]);
        }
    }
}
