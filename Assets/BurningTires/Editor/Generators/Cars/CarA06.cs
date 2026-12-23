using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A06: a short nose, a long tail deck and a cabin like the visor of a helmet: windscreen, pillars and
        // side glass are one dark band. Slim dark lamps well back in the wings, a very deep splitter with
        // winglets, two outlets in the bonnet, large round intakes behind the doors, deep skirts with a fin
        // ahead of the rear wheel. A huge wing like a boomerang hangs from two arms; its angle changes.
        sealed class CarA06 : Coach
        {
            public CarA06(CarSpec s) : base(s)
            {
                Top = new Cv(2.40f, 0.370f, 2.30f, 0.420f, 2.12f, 0.535f, 1.92f, 0.632f, 1.6f, 0.735f, 1.35f, 0.796f, 1.06f, 0.862f, 0.75f, 0.884f, 0.2f, 0.888f, -0.4f, 0.896f, -0.9f, 0.912f, -1.35f, 0.922f, -1.74f, 0.920f, -2.05f, 0.898f, -2.27f, 0.874f, -2.5f, 0.840f);
                Roof = new Cv(0.50f, 1.105f, 0.30f, 1.188f, 0.12f, 1.206f, -0.03f, 1.211f, -0.25f, 1.200f, -0.55f, 1.150f, -0.95f, 1.066f, -1.35f, 0.980f, -1.74f, 0.900f, -2.05f, 0.830f, -2.3f, 0.770f);
                Under = new Cv(2.40f, 0.140f, 1.9f, 0.122f, 1.2f, 0.115f, 0f, 0.112f, -1.2f, 0.118f, -1.8f, 0.200f, -2.45f, 0.350f);
                Plan = new Cv(2.34f, 0.735f, 2.0f, 0.915f, 1.7f, 0.994f, 1.35f, 1.006f, 0.9f, 0.978f, 0.4f, 0.955f, -0.2f, 0.962f, -0.7f, 0.985f, -1.1f, 1.004f, -1.35f, 1.006f, -1.8f, 0.985f, -2.15f, 0.935f, -2.45f, 0.870f);
                Front = new Cv(0.10f, 2.200f, 0.145f, 2.262f, 0.19f, 2.338f, 0.30f, 2.346f, 0.41f, 2.302f, 0.49f, 2.195f, 0.57f, 2.080f, 0.65f, 1.96f);
                Rear = new Cv(0.25f, 2.320f, 0.41f, 2.410f, 0.60f, 2.385f, 0.76f, 2.335f, 0.87f, 2.275f, 0.93f, 2.200f, 1.0f, 2.08f);
                GlassFoot = new Cv(1.10f, 0.690f, 0.5f, 0.775f, 0.05f, 0.790f, -0.35f, 0.760f, -0.75f, 0.680f, -1.15f, 0.565f, -1.6f, 0.430f, -2.1f, 0.320f); Waist = 0.890f; GlassLean = 0.50f; GlassBulge = 0.024f;
                LineY = 0.680f; UpBow = 0.40f; LowBow = 0.12f; ArchSwell = 0.012f; SwellWide = 0.13f; ArchR = 0.390f; NoseBow = 0.265f; TailBow = 0.130f; RoofCrown = 0.135f; BonnetCrown = 0.030f;
                KTop = 0.060f; KNose = 0.050f; KCorner = 0.160f; KTail = 0.024f; KTailCorner = 0.090f; KRoof = 0.105f; KPillar = 0.080f; KScreen = 0.046f; KWaist = 0.032f; KUnder = 0.040f;
                ScreenLow = new Vector2(1.06f, 0.862f); ScreenHigh = new Vector2(0.30f, 1.188f); ScreenBow = 0.27f; ScreenBulge = 0.024f;
            }
            protected override (int near, int mid, int far) Crisp => (50500, 17600, 3500); protected override float InnerDeep => 0.040f;

            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.72f, 1.12f, z) * (1f - Field.Step(1.74f, 2.25f, z)), rear = (1f - Field.Step(-1.0f, -0.5f, z)) * Field.Step(-2.3f, -1.8f, z);
                float u = (ax - 0.820f) / 0.175f, v = (ax - 0.825f) / 0.190f; return d - 0.066f * front * Mathf.Exp(-u * u) - 0.026f * rear * Mathf.Exp(-v * v);
            }
            // round flanks, drawn in low between the wheels, a hollow that runs into the intake
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.86f || y < 0.12f || z > 0.95f || z < -0.92f) return d; float along = (1f - Field.Step(0.45f, 0.95f, z)) * Field.Step(-0.92f, -0.66f, z), u = y - (0.560f - 0.10f * z), low = y - 0.330f;
                return d + along * (0.044f * Mathf.Lerp(1f, 0.35f, Field.Step(-0.2f, 0.7f, z)) * Mathf.Exp(-u * u / 0.0196f) + 0.026f * Mathf.Exp(-low * low / 0.0100f));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.780f, 0.918f, 0.020f, 0.300f, 1.096f, 0.10f, 0.050f, 1.138f, 0.18f, -0.250f, 1.108f, 0.060f, -0.500f, 0.930f, 0.070f);
            static readonly Outline Door = new Outline(0.800f, 0.262f, 0.07f, 0.880f, 0.62f, 0.4f, 0.840f, 0.885f, 0.06f, 0.306f, 1.106f, 0.10f, 0.050f, 1.149f, 0.18f, -0.262f, 1.118f, 0.050f, -0.526f, 0.922f, 0.06f, -0.500f, 0.660f, 0.2f, -0.420f, 0.262f, 0.08f);
            static readonly Outline Intake = new Outline(-0.590f, 0.440f, 0.08f, -0.560f, 0.640f, 0.14f, -0.660f, 0.798f, 0.08f, -0.860f, 0.770f, 0.09f, -0.895f, 0.620f, 0.10f, -0.780f, 0.450f, 0.10f);
            static readonly Outline Fuel = new Outline(-1.060f, 0.830f, 0.050f, -1.170f, 0.830f, 0.050f, -1.170f, 0.920f, 0.050f, -1.060f, 0.920f, 0.050f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.560f, 0.560f, 0.016f, 0.710f, 0.556f, 0.10f, 0.838f, 0.630f, 0.05f, 0.866f, 0.718f, 0.016f, 0.795f, 0.678f, 0.10f, 0.690f, 0.616f, 0.12f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.186f, 0f, 0.640f, 0.190f, 0.035f, 0.760f, 0.320f, 0.045f, 0.560f, 0.352f, 0.10f, 0.300f, 0.318f, 0.10f, -0.5f, 0.312f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.898f, 0f, 0.38f, 0.894f, 1f, 0.680f, 0.888f, 0.050f, 0.560f, 1.095f, 0.090f, 0.30f, 1.145f, 0.8f, -0.5f, 1.156f, 0f);
            static readonly Outline Net = new Outline(-0.5f, 0.560f, 0f, 0.560f, 0.560f, 0.10f, 0.770f, 0.600f, 0.050f, 0.790f, 0.760f, 0.050f, 0.600f, 0.800f, 0.10f, -0.5f, 0.808f, 0f);
            static readonly Outline Tails = new Outline(0.822f, 0.610f, 0.010f, 0.866f, 0.600f, 0.012f, 0.915f, 0.730f, 0.06f, 0.880f, 0.838f, 0.012f, 0.660f, 0.850f, 0.008f, 0.670f, 0.830f, 0.008f, 0.840f, 0.800f, 0.04f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.12f, 0f, 0.930f, 0.12f, 0f, 0.900f, 0.440f, 0.06f, 0.780f, 0.545f, 0.08f, 0.520f, 0.500f, 0.10f, -0.5f, 0.500f, 0f);
            // from above (|x|, z)
            static readonly Outline Vent = new Outline(0.140f, 1.600f, 0.030f, 0.170f, 1.420f, 0.030f, 0.420f, 1.300f, 0.040f, 0.510f, 1.370f, 0.040f, 0.470f, 1.600f, 0.08f, 0.290f, 1.710f, 0.060f);
            static readonly Outline Visor = new Outline(-0.5f, 1.160f, 0f, 0.480f, 1.050f, 0.4f, 0.700f, 0.780f, 0.10f, 0.860f, 0.450f, 0.10f, 0.860f, -0.360f, 0.02f, 0.480f, -0.560f, 0.06f, 0.560f, -0.050f, 0.5f, 0.440f, 0.270f, 0.06f, -0.5f, 0.330f, 0f);
            static readonly Outline Roof2 = new Outline(-0.5f, 0.270f, 0f, 0.385f, 0.225f, 0.05f, 0.470f, -0.050f, 0.5f, 0.420f, -0.330f, 0.06f, -0.5f, -0.360f, 0f), Glass = new Outline(-0.5f, -0.640f, 0f, 0.250f, -0.660f, 0.06f, 0.290f, -0.90f, 0.6f, 0.200f, -1.480f, 0.08f, -0.5f, -1.510f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.590f, 0f, 0.400f, -0.605f, 0.08f, 0.590f, -1.00f, 0.6f, 0.620f, -1.900f, 0.10f, 0.520f, -2.010f, 0.06f, -0.5f, -2.030f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.35f, 0.19f), new Vector2(2.30f, 0.41f), new Vector2(1.92f, 0.63f), new Vector2(1.06f, 0.86f), new Vector2(0.30f, 1.19f), new Vector2(-0.03f, 1.21f), new Vector2(-0.55f, 1.15f), new Vector2(-1.74f, 0.92f), new Vector2(-2.27f, 0.87f), new Vector2(-2.41f, 0.41f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.05f, 0.08f, -2.43f), new Vector3(1.05f, 1.23f, 2.37f));
            public override Vector3 DoorTurn => new Vector3(78f, 10f, 0f); // out from the body and up round the hinge in one motion
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.900f, 0.600f, 0.82f) }, { "Door_FR", new Vector3(0.900f, 0.600f, 0.82f) }, { "Hatch", new Vector3(0f, 1.130f, -0.60f) }, { "Bonnet", new Vector3(0f, 0.835f, 1.13f) }, { "Targa", new Vector3(0f, 1.200f, -0.05f) }, { "Rise_Wing", new Vector3(0f, 1.140f, -2.060f) },
                { "Flap_FL", new Vector3(-0.420f, 0.245f, 2.235f) }, { "Flap_FR", new Vector3(0.420f, 0.245f, 2.235f) },
            };
            public override (Vector3 by, float turn) Rise => (Vector3.zero, 11f); // the wing stays where it is and leans into the wind
            public override Vector3 Eye => new Vector3(-0.370f, 0.995f, -0.020f);
            public override Vector3 HeadLamp => new Vector3(0.74f, 0.625f, 1.85f);
            public override Vector3 TailLamp => new Vector3(0.84f, 0.740f, -2.26f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.085f, 0.420f, -2.418f), new Vector3(0.085f, 0.420f, -2.418f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.065f, aft = lod == 2 ? 0.012f : 0.055f;
                ClearLamp(FrontLine(Lamp, 1.20f), UNDER, 0.044f, "headlamp"); Area(FrontLine(Mouth, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.018f, UNDER, new Vector3(0, 0, far));
                Area(TopLine(Vent, 0.6f), DARK, 0.002f, null, Paint, "vent", 0.016f, UNDER, new Vector3(0, lod == 2 ? -0.010f : -0.055f, 0));
                Pane(FrontLine(Screen, 0.16f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.90f - p.y)), 0.020f, "backglass", TRIM); SidePanes(new[] { DoorGlass }, 0.012f);
                Area(TopLine(Visor, 0.900f), ACCENT, 0f, null, Paint, "visor", 0.010f, UNDER); // pillars as dark as the glass
                Area(SideLine(Intake, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.075f), Paint, "sideintake", 0.026f, UNDER);
                Area(RearLine(Net, -1.95f), DARK, 0.002f, null, Paint, "net", 0.014f, UNDER, new Vector3(0, 0, aft)); Area(RearLine(Tails, -1.90f), TAIL, 0.002f, Inset(0.003f), Paint, "lamp", 0.007f, TRIM);
                Area(RearLine(Diffuser, -1.72f), CARBON, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.225f - 0.035f * Mathf.Clamp01(-p.z), Mathf.Max(p.z - 0.945f, Mathf.Max(-0.935f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, CARBON, 0.002f, Plate(skirt, 0.020f), Paint, "skirt", 0.024f); else Area(skirt, CARBON, 0f, null, Paint, "skirt");
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.27f * p.x * p.x - 1.090f) - 0.014f, Mathf.Max(p.x - 0.58f, 0.76f - p.y))), DARK, 0f, null, Paint, "cowl");
                FuelFlap(Fuel, 1); DoorPair(Door, "F", 0.0042f, null, 0.36f); if (lod < 2) Shut(TopLine(Roof2, 1.08f), "Targa", q => Skin(q) && q.mat == PAINT, 0.004f, 0.016f); Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.82f - p.y)), "Hatch", "sideintake", "net");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.640f, 0.420f, (p.z - 1.05f) / 0.85f), Mathf.Max(1.135f - p.z - 0.27f * p.x * p.x, Mathf.Max(p.z + 0.30f * p.x * p.x - 1.930f, 0.45f - p.y)))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("glossblack", () => GenAssets.Lit("Car_GlossBlack", new Color(0.022f, 0.022f, 0.024f), TextureGen.PaintDetail(), 2f, 0f, 0.90f, 0.10f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimcarbon", () => GenAssets.Lit("Car_RimCarbon", Color.white, TextureGen.Carbon(), 9f, 0f, 1f, 0.4f, clearCoat: 1f, clearCoatSmoothness: 0.92f));
            public override bool CentreNut => true;

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                // the splitter, with an upright winglet at each end
                Lip(0.145f, 0.850f, true, 0.150f, 0.022f, CARBON);
                foreach (int sd in new[] { -1, 1 })
                {
                    if (lod < 2)
                    {
                        Fin("Body", CARBON, sd * 0.872f, 0.012f, new[] { (2.080f, 0.200f), (1.965f, 0.262f), (1.830f, 0.300f) }, new[] { (2.080f, 0.140f), (1.965f, 0.138f), (1.830f, 0.138f) }); // winglet
                        foreach (var (x, y, r) in new[] { (0.664f, 0.590f, 0.0200f), (0.728f, 0.613f, 0.0200f), (0.786f, 0.648f, 0.0185f) }) if (sd > 0) Reflector(new Vector2(x, y), r, 0.018f, 0.022f, false, TRIM);
                        { var l = new List<Vector3>(); int n = lod == 0 ? 14 : 6; for (int i = 0; i <= n; i++) { float t = i / (float)n; Vector2 a = new Vector2(0.602f, 0.571f), b = new Vector2(0.750f, 0.574f), c = new Vector2(0.840f, 0.662f); var q = Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t); l.Add(On(sd * q.x, q.y, 0.012f)); } In("Body").Tube(HEAD, l, 0.0036f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f)); }
                        // the flap in the mouth
                        { string g = sd < 0 ? "Flap_FL" : "Flap_FR"; int n = lod == 0 ? 8 : 3; var l = new List<Vector3>(); for (int i = 0; i <= n; i++) l.Add(On(sd * Mathf.Lerp(0.190f, 0.640f, i / (float)n), 0.246f, 0.034f)); Slat(g, CARBON, l, 0.012f, 0.050f, Vector3.forward); }
                        for (int i = 0; i < (lod == 0 ? 3 : 1); i++) { float z = lod == 0 ? 1.445f + i * 0.075f : 1.50f; var l = new List<Vector3>(); for (int k = 0; k <= 5; k++) { float x = Mathf.Lerp(0.182f, 0.468f, k / 5f); l.Add(Hit(new Vector3(sd * x, 1.6f, z - 0.24f * (x - 0.30f)), Vector3.down) + Vector3.down * 0.016f); } Slat("Bonnet", CARBON, l, 0.006f, 0.050f, new Vector3(0, 0.55f, 0.835f)); }
                        // the fin on the skirt ahead of the rear wheel
                        Fin("Body", CARBON, sd * 0.985f, 0.012f, new[] { (-0.600f, 0.262f), (-0.760f, 0.330f), (-0.925f, 0.440f) }, new[] { (-0.600f, 0.140f), (-0.760f, 0.140f), (-0.925f, 0.140f) });
                    }
                    // the arms: up from the deck, over the wing, down onto its top
                    var up = new List<(float, float)>(); var low = new List<(float, float)>(); int m = lod == 0 ? 18 : lod == 1 ? 9 : 5;
                    for (int i = 0; i <= m; i++) { float t = i / (float)m, a = t * t * (3f - 2f * t); Vector2 P(float k) { Vector2 A = new Vector2(-1.660f, 0.880f), M = new Vector2(-1.680f, 1.150f), N = new Vector2(-1.830f, 1.232f), D = new Vector2(-2.045f, 1.146f); float u = 1f - k; return A * u * u * u + M * 3f * u * u * k + N * 3f * u * k * k + D * k * k * k; } var c = P(t); var e = (P(Mathf.Min(1f, t + 0.02f)) - P(Mathf.Max(0f, t - 0.02f))).normalized; var o = new Vector2(-e.y, e.x) * Mathf.Lerp(0.056f, 0.018f, a); up.Add((c.x + o.x, c.y + o.y)); low.Add((c.x - o.x, c.y - o.y)); }
                    Fin("Body", CARBON, sd * 0.400f, 0.014f, up.ToArray(), low.ToArray());
                }
                Blade("Rise_Wing", CARBON, 0.930f, 1.140f, -2.060f, 0.320f, 0.036f, 5f, 0.250f, 0.140f, 0.62f);
                if (lod == 0) HexMesh("Body", UNDER, Net, 0.0250f, 0.006f, (x, y) => Aft(x, y, 0.022f), 0.566f, 0.804f, 0.80f, 0.0034f); else if (lod == 1) foreach (float y in new[] { 0.60f, 0.65f, 0.70f, 0.75f }) { var l = new List<Vector3>(); float x1 = Span(Net, y, 0.012f); for (int k = -4; k <= 4; k++) l.Add(Aft(k / 4f * x1, y, 0.022f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.back); }
                if (lod < 2) foreach (float x in new[] { -0.74f, -0.52f, -0.30f, 0.30f, 0.52f, 0.74f }) Fin("Body", CARBON, x, 0.012f, new[] { (-1.950f, 0.380f), (-2.345f, 0.495f) }, new[] { (-1.950f, 0.190f), (-2.390f, 0.205f) });
                Tailpipes(0.062f, null, null, CHROME);
                { var h = Hit(new Vector3(0, 1.4f, 2.080f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.044f, 0.058f), 0.35f, Vector3.forward); }
                NumberPlate(0.672f, 0.40f, 0.105f, 0.012f);
                if (lod < 2) EngineBay(-0.660f, -1.540f, 0.32f, 0.44f, 0.890f, ACCENT, TRIM, 0.18f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.900f, -0.56f, 0.020f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "visor"));
                DoorMirrors(new Vector2(0.640f, 0.918f), new Vector3(0.185f, 0.100f, 0.105f), CARBON, 0.070f, 0.55f); WiperPair(0.890f, 1.055f, (-0.44f, 0.12f, -0.30f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.822f, df = 0.385f, fl = 0.168f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.370f, seatY = 0.012f, seatZ = 0.020f, half = 0.800f, tall = 0.86f, dashTop = dt, dashFront = df, dashBack = 0.78f, bulkhead = 0.90f, scuttle = 0.860f, sill = 0.872f, doorFront = 0.82f, doorBack = -0.440f, roof = 1.170f, headerZ = 0.19f, bench = false, shelfBack = -0.57f, wheelR = 0.166f, wheelShape = 2, spokes = new[] { 0f, 180f }, spokeSub = CARBON, winder = false, dials = 0, carpet = CARBON, card = CARBON, panel = true, panelSub = CARBON, stack = false, tunnel = 0.20f, lever = 0.030f });
                    var mb = In("Body"); mb.Box(CARBON, new Vector3(0, 0.56f, -0.560f), new Vector3(1.44f, 0.78f, 0.02f)); RoundBox(mb, CARBON, new Vector3(0, fl + 0.110f, 0.00f), new Vector3(0.225f, 0.225f, 0.86f), Quaternion.identity, 0.2f, 18, 8);
                    foreach (int sd in new[] { -1, 1 }) { RoundBox(mb, CARBON, new Vector3(sd * 0.370f, fl + 0.425f, -0.268f), new Vector3(0.45f, 0.62f, 0.026f), Quaternion.Euler(-22f, 0, 0), 0.3f, 22, 8); mb.Box(CARBON, new Vector3(sd * 0.710f, fl + 0.060f, 0.04f), new Vector3(0.120f, 0.130f, 1.24f)); }
                    // the little screen in the middle of the wheel, which turns with the spokes: rev arc, gear and two bars
                    var wq = Quaternion.Euler(27f, 0, 0); var wc = new Vector3(-0.370f, dt - 0.085f, df - 0.165f) + wq * new Vector3(0, -0.006f, -0.006f); RoundBox(mb, TRIM, wc, new Vector3(0.132f, 0.082f, 0.014f), wq, 0.20f, 18, 6); RoundBox(mb, DARK, wc + wq * new Vector3(0, 0, -0.0060f), new Vector3(0.120f, 0.070f, 0.006f), wq, 0.14f, 18, 6);
                    var arc = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = Mathf.Lerp(205f, -25f, i / 14f) * Mathf.Deg2Rad; arc.Add(wc + wq * new Vector3(Mathf.Cos(a) * 0.026f, Mathf.Sin(a) * 0.026f - 0.004f, -0.0095f)); } mb.Tube(HEAD, arc.GetRange(0, 11), 0.0014f, 5, 1, new Vector2(0.5f, 0.95f)); mb.Tube(TAIL, arc.GetRange(10, 5), 0.0014f, 5, 1); mb.Box(HEAD, wc + wq * new Vector3(0, -0.004f, -0.0095f), new Vector3(0.008f, 0.016f, 0.0015f)); foreach (float s in new[] { -1f, 1f }) RoundBox(mb, HEAD, wc + wq * new Vector3(s * 0.044f, -0.004f, -0.0095f), new Vector3(0.014f, 0.003f, 0.0016f), wq, 0.2f, 8, 4);
                    var sq = Quaternion.Euler(14f, 0, 0); var sc = new Vector3(0, dt - 0.150f, df - 0.040f); RoundBox(mb, TRIM, sc, new Vector3(0.200f, 0.125f, 0.016f), sq, 0.12f, 18, 6); RoundBox(mb, DARK, sc + sq * new Vector3(0, 0, -0.006f), new Vector3(0.186f, 0.110f, 0.008f), sq, 0.08f, 18, 6);
                }
                else CabinFar(0.81f, 0.370f, 0.872f, -0.25f, 0.88f, -0.58f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // carbon wheels: seven pairs of thin spokes, a nut in the middle
            static readonly Outline Wide = new Outline(0.082f, -0.0130f, 0.007f, 0.218f, -0.0420f, 0.010f, 0.236f, 0f, 0.236f, 0.218f, 0.0420f, 0.010f, 0.082f, 0.0130f, 0.007f), Slit = new Outline(0.112f, 0f, 0.004f, 0.224f, -0.0260f, 0.008f, 0.236f, 0f, 0.236f, 0.224f, 0.0260f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 7, (r, w, r1) => w * 0.72f - 0.026f * Field.Step(0.036f, 0.135f, r) + 0.016f * Field.Step(0.165f, 0.236f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.040f, 0.012f, RIM, 0.009f, true, "", Slit);
        }
    }
}
