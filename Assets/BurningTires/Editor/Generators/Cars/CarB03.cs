using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B03: a large coupe with a long bonnet, a gently sloping roof with a shallow channel, a straight
        // shoulder line, and two very tall, narrow kidneys with horizontal bars that reach almost to the
        // bottom of the nose; slim L-shaped tail lamps, a black lip, dark slots at the bumper's corners.
        sealed class CarB03 : Coach
        {
            public CarB03(CarSpec s) : base(s)
            {
                Top = new Cv(2.35f, 0.690f, 2.25f, 0.745f, 2.13f, 0.800f, 2.01f, 0.840f, 1.6f, 0.900f, 1.1f, 0.950f, 0.71f, 0.984f, 0.3f, 0.984f, -0.4f, 0.985f, -1.0f, 1.008f, -1.5f, 1.036f, -1.78f, 1.049f, -2.1f, 1.050f, -2.40f, 1.038f, -2.6f, 1.022f);
                Roof = new Cv(0.35f, 1.175f, 0.17f, 1.278f, 0.04f, 1.350f, -0.12f, 1.382f, -0.30f, 1.396f, -0.6f, 1.380f, -0.97f, 1.324f, -1.3f, 1.238f, -1.6f, 1.128f, -1.78f, 1.052f, -2.0f, 0.950f);
                Under = new Cv(2.35f, 0.172f, 1.8f, 0.145f, 1.2f, 0.135f, 0f, 0.132f, -1.2f, 0.138f, -1.9f, 0.200f, -2.5f, 0.270f);
                Plan = new Cv(2.35f, 0.830f, 1.9f, 0.900f, 1.43f, 0.930f, 0.6f, 0.902f, -0.2f, 0.898f, -0.8f, 0.915f, -1.43f, 0.930f, -1.9f, 0.912f, -2.5f, 0.835f);
                Front = new Cv(0.15f, 2.245f, 0.27f, 2.290f, 0.46f, 2.286f, 0.70f, 2.256f, 0.78f, 2.185f, 0.86f, 2.02f, 0.94f, 1.82f);
                Rear = new Cv(0.20f, 2.430f, 0.36f, 2.500f, 0.56f, 2.492f, 0.80f, 2.462f, 0.96f, 2.428f, 1.04f, 2.404f, 1.12f, 2.36f);
                GlassFoot = new Cv(0.75f, 0.715f, 0.3f, 0.748f, -0.5f, 0.752f, -1.0f, 0.722f, -1.5f, 0.645f, -2.0f, 0.550f); Waist = 0.985f; GlassLean = 0.43f; GlassBulge = 0.012f;
                LineY = 0.720f; UpBow = 0.40f; LowBow = 0.15f; ArchSwell = 0.013f; SwellWide = 0.13f; ArchR = 0.382f; NoseBow = 0.170f; TailBow = 0.105f; RoofCrown = 0.090f; BonnetCrown = 0.036f;
                KTop = 0.045f; KNose = 0.042f; KCorner = 0.140f; KTail = 0.030f; KTailCorner = 0.100f; KRoof = 0.066f; KPillar = 0.055f; KScreen = 0.046f; KWaist = 0.028f; KUnder = 0.040f;
                ScreenLow = new Vector2(0.71f, 0.985f); ScreenHigh = new Vector2(0.04f, 1.350f); ScreenBow = 0.17f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (56000, 19500, 3600); protected override float InnerDeep => 0.040f;

            // two ridges run from the screen's corners down to the kidneys
            protected override float Deck(float ax, float y, float z)
            {
                float along = Field.Step(0.78f, 1.10f, z) * (1f - Field.Step(2.00f, 2.22f, z)), u = (ax - Mathf.Lerp(0.470f, 0.200f, (z - 0.9f) / 1.2f)) / 0.062f;
                return base.Deck(ax, y, z) - 0.015f * along * Mathf.Exp(-u * u);
            }
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z;
                if (y > 1.15f) return d + 0.009f * (1f - Field.Step(0.170f, 0.290f, ax)) * (1f - Field.Step(-0.24f, -0.10f, z)) * Field.Step(-1.10f, -0.84f, z); // the roof's channel
                if (ax < 0.5f || y < 0.50f || y > 1.00f) return d; float line = 0.852f - 0.012f * z, u = y - line;
                float edge = (lod == 0 ? Field.Step(-0.010f, 0.026f, u) : Field.Step(-0.014f, 0.034f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.080f) * (1f - Field.Step(0.040f, 0.125f, u));
                return d + 0.010f * edge * Field.Step(-2.30f, -1.90f, z) * (1f - Field.Step(1.35f, 1.70f, z)) + 0.012f * Field.Bell(y - 0.540f, 0.110f) * (1f - Field.Step(0.50f, 0.90f, Mathf.Abs(z)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.528f, 1.008f, 0.015f, 0.066f, 1.240f, 0.05f, -0.050f, 1.282f, 0.10f, -0.565f, 1.288f, 0.016f, -0.620f, 1.010f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.705f, 1.013f, 0.016f, -0.655f, 1.286f, 0.018f, -0.870f, 1.254f, 0.08f, -1.165f, 1.130f, 0.035f, -1.180f, 1.086f, 0.028f, -1.095f, 1.062f, 0.05f, -1.045f, 1.015f, 0.030f);
            static readonly Outline Pillar = new Outline(-0.609f, 0.998f, 0f, -0.717f, 0.998f, 0f, -0.666f, 1.300f, 0f, -0.554f, 1.300f, 0f);
            static readonly Outline Door = new Outline(0.800f, 0.290f, 0.05f, 0.835f, 0.70f, 0.4f, 0.568f, 1.002f, 0.02f, 0.071f, 1.248f, 0.05f, -0.050f, 1.290f, 0.10f, -0.606f, 1.296f, 0.004f, -0.664f, 0.998f, 0.2f, -0.700f, 0.74f, 0.3f, -0.650f, 0.290f, 0.05f);
            static readonly Outline Handle = new Outline(-0.420f, 0.792f, 0.014f, -0.420f, 0.830f, 0.014f, -0.620f, 0.833f, 0.014f, -0.620f, 0.795f, 0.014f);
            static readonly Outline Gill = new Outline(0.905f, 0.600f, 0.008f, 0.955f, 0.592f, 0.010f, 1.075f, 0.735f, 0.010f, 0.900f, 0.752f, 0.010f), Fin1 = new Outline(0.892f, 0.676f, 0.004f, 1.050f, 0.664f, 0.004f, 1.060f, 0.682f, 0.004f, 0.892f, 0.696f, 0.004f);
            static readonly Outline Fuel = new Outline(-1.650f, 0.885f, 0.03f, -1.790f, 0.885f, 0.03f, -1.790f, 0.990f, 0.03f, -1.650f, 0.990f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Kidney = new Outline(0.024f, 0.300f, 0.030f, 0.150f, 0.282f, 0.030f, 0.205f, 0.345f, 0.05f, 0.240f, 0.600f, 0.12f, 0.214f, 0.744f, 0.035f, 0.024f, 0.756f, 0.018f);
            static readonly Outline Lamp = new Outline(0.480f, 0.672f, 0.014f, 0.700f, 0.642f, 0.05f, 0.98f, 0.668f, 0f, 0.98f, 0.790f, 0f, 0.790f, 0.752f, 0.06f, 0.470f, 0.734f, 0.014f), LampSide = new Outline(2.55f, 0.45f, 0f, 2.55f, 1.00f, 0f, 1.800f, 0.780f, 0.015f, 1.860f, 0.695f, 0.04f, 2.05f, 0.58f, 0f);
            static readonly Outline Side = new Outline(0.500f, 0.248f, 0.020f, 0.800f, 0.262f, 0.030f, 0.775f, 0.525f, 0.025f), Slot = new Outline(-0.5f, 0.205f, 0f, 0.425f, 0.205f, 0.014f, 0.400f, 0.250f, 0.014f, -0.5f, 0.250f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 1.010f, 0f, 0.38f, 1.004f, 1f, 0.690f, 0.985f, 0.028f, 0.570f, 1.284f, 0.048f, 0.30f, 1.312f, 1f, -0.5f, 1.318f, 0f);
            static readonly Outline Tails = new Outline(0.415f, 0.908f, 0.012f, 0.690f, 0.886f, 0.030f, 0.735f, 0.795f, 0.025f, 0.98f, 0.775f, 0f, 0.98f, 0.965f, 0f, 0.700f, 0.957f, 0.04f, 0.430f, 0.952f, 0.012f), TailSide = new Outline(-2.70f, 0.50f, 0f, -2.250f, 0.755f, 0.02f, -2.120f, 0.900f, 0.03f, -2.140f, 0.970f, 0.02f, -2.70f, 1.10f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.705f, 0f, 0.360f, 0.705f, 0.040f, 0.395f, 0.880f, 0.02f, 0.404f, 0.962f, 0.02f, 0.700f, 0.968f, 0.02f, 0.700f, 1.50f, 0f, -0.5f, 1.50f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.720f, 0.10f, 0f, 0.650f, 0.385f, 0.035f, 0.220f, 0.400f, 0.03f, 0.180f, 0.440f, 0.03f, -0.5f, 0.444f, 0f), Vents = new Outline(0.735f, 0.360f, 0.010f, 0.792f, 0.360f, 0.010f, 0.806f, 0.625f, 0.010f, 0.762f, 0.625f, 0.010f);
            // from above (|x|, z)
            static readonly Outline BackGlass = new Outline(-0.5f, -0.985f, 0f, 0.480f, -1.020f, 0.10f, 0.545f, -1.32f, 0.7f, 0.530f, -1.610f, 0.10f, -0.5f, -1.665f, 0f), Panel = new Outline(-0.5f, -0.060f, 0f, 0.90f, -0.115f, 0f, 0.90f, -0.945f, 0f, -0.5f, -0.905f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.29f, 0.25f), new Vector2(2.25f, 0.70f), new Vector2(2.01f, 0.84f), new Vector2(0.71f, 0.98f), new Vector2(0.04f, 1.35f), new Vector2(-0.30f, 1.39f), new Vector2(-0.97f, 1.32f), new Vector2(-1.78f, 1.06f), new Vector2(-2.40f, 1.03f), new Vector2(-2.50f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.98f, 0.10f, -2.53f), new Vector3(0.98f, 1.41f, 2.32f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.87f, 0.60f, 0.80f) }, { "Door_FR", new Vector3(0.87f, 0.60f, 0.80f) }, { "Boot", new Vector3(0f, 1.055f, -1.800f) }, { "Bonnet", new Vector3(0f, 0.970f, 0.80f) }, { "Handle_L", new Vector3(-0.890f, 0.812f, -0.430f) }, { "Handle_R", new Vector3(0.890f, 0.812f, -0.430f) },
            };
            public override Vector3 Eye => new Vector3(-0.370f, 1.130f, -0.27f);
            public override Vector3 HeadLamp => new Vector3(0.66f, 0.700f, 2.13f);
            public override Vector3 TailLamp => new Vector3(0.66f, 0.920f, -2.39f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.500f, 0.290f, -2.484f), new Vector3(-0.375f, 0.290f, -2.494f), new Vector3(0.375f, 0.290f, -2.494f), new Vector3(0.500f, 0.290f, -2.484f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.045f;
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp");
                var kidney = FrontLine(Kidney, 1.9f); Area(kidney, TRIM, 0.003f, lod == 2 ? null : Plate(kidney, 0.010f), Paint, "kidney", 0.014f, UNDER); Area(In(kidney, 0.017f), DARK, 0f, null, Tag("kidney"), "grille", 0.012f, UNDER, new Vector3(0, 0, far));
                Area(FrontLine(Side, 1.7f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, far)); Area(FrontLine(Slot, 1.9f), DARK, 0.002f, null, Paint, "slot", 0.012f, UNDER, new Vector3(0, 0, lod == 2 ? -0.010f : -0.035f));
                Pane(FrontLine(Screen, -0.1f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(BackGlass.D(p.x, p.z), 1.02f - p.y)), 0.024f, "backglass", TRIM);
                Area(CornerLine(Tails, TailSide), TAIL, 0.003f, Inset(0.001f), Paint, "lamp", 0.014f, TRIM);
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(Sym(p => Mathf.Max(Panel.D(p.x, p.z), Mathf.Max(1.27f - p.y, p.x - 0.545f))), CARBON, 0.002f, null, Paint, "roof", 0.006f);
                if (lod < 2) Area(SideLine(Gill, 0.5f), DARK, 0.002f, null, Paint, "gill", 0.012f, UNDER, new Vector3(-0.020f, 0, 0));
                Area(RearLine(Diffuser, -2.0f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f); if (lod < 2) Area(RearLine(Vents, -1.9f), DARK, 0.002f, null, Paint, "vents", 0.012f, UNDER, new Vector3(0, 0, 0.030f));
                var skirt = Sym(p => Mathf.Max(p.y - 0.212f, Mathf.Max(Mathf.Abs(p.z) - 0.990f, 0.5f - p.x))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.022f), Paint, "skirt", 0.024f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.17f * p.x * p.x - 0.748f) - 0.016f, Mathf.Max(p.x - 0.65f, 0.86f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.600f, 1.82f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.690f, p.z + 1.82f), null, q => Skin(q) && q.mat == PAINT, 0.003f); foreach (int sd in new[] { -1, 1 }) { int s = sd; Shut(p => p.x * s > 0f ? Mathf.Max(Handle.D(p.z, p.y), 0.5f - p.x * s) : 0.5f, s < 0 ? "Handle_L" : "Handle_R", q => Skin(q) && q.mat == PAINT, 0.003f, 0.010f); } }
                PipeHoles(0.054f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.790f)), "Boot", "lamp", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.735f, 0.640f, (p.z - 0.78f) / 1.35f), Mathf.Max(0.776f - p.z - 0.17f * p.x * p.x, 0.778f - p.y)));
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[CLOTH] = Shared("leatherblue", () => GenAssets.Lit("Car_LeatherBlue", new Color(0.10f, 0.42f, 0.62f), TextureGen.Fabric(), 9f, 0f, 0.45f, 0.4f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                void Bars(Outline o, float y, float margin, float from, float under, float h, float d, int n) { float x1 = Span(o, y, margin, from); foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= n; k++) l.Add(On(sd * Mathf.Lerp(from, x1, k / (float)n), y, under)); Slat("Body", UNDER, l, h, d, Vector3.forward); } }
                if (lod < 2)
                {
                    // the kidneys' bars, all of them horizontal
                    int bars = lod == 0 ? 9 : 5; for (int i = 0; i < bars; i++) Bars(Kidney, Mathf.Lerp(0.335f, 0.712f, i / (bars - 1f)), 0.016f, 0.044f, 0.014f, lod == 0 ? 0.010f : 0.014f, 0.022f, lod == 0 ? 5 : 2);
                    foreach (float y in lod == 0 ? new[] { 0.290f, 0.340f, 0.390f } : new[] { 0.32f }) { float x0 = Mathf.Lerp(0.555f, 0.735f, (y - 0.27f) / 0.20f); Bars(Side, y, 0.012f, x0, 0.030f, 0.006f, 0.016f, 4); }
                    foreach (int sd in new[] { -1, 1 })
                    {
                        // two hooks of light in each lamp
                        foreach (float x in new[] { 0.585f, 0.735f }) { var l = new List<Vector3>(); foreach (var (u, v) in new[] { (-0.052f, 0.730f), (-0.030f, 0.676f), (0.010f, 0.668f), (0.052f, 0.671f) }) l.Add(On(sd * (x + u * 1.05f), v + (x > 0.7f ? 0.004f : 0.006f), 0.014f)); In("Body").Tube(HEAD, l, 0.0052f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f)); var h = On(sd * (x + 0.012f), 0.704f, 0.022f); RoundLamp(h, 0.0190f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.35f)), 0.022f); }
                    }
                    for (int sd = -1; sd <= 1; sd += 2) SidePatch(In("Body"), TRIM, Fin1, sd, 0.004f);
                }
                { var h = Hit(new Vector3(0, 1.4f, 2.125f), Vector3.down); RoundBadge("Bonnet", h, Out(h), 0.036f); } { var h = Hit(new Vector3(0, 0.930f, -2.9f), Vector3.forward); RoundBadge("Boot", h, Out(h), 0.036f); }
                Lip(0.176f, 0.790f, true, 0.045f, 0.020f, CARBON);
                Lip(0.996f, 0.640f, false, 0.026f, 0.022f, UNDER, "Boot");
                if (lod < 2) foreach (float x in new[] { -0.24f, -0.09f, 0.09f, 0.24f }) Fin("Body", UNDER, x, 0.012f, new[] { (-2.180f, 0.300f), (-2.490f, 0.365f) }, new[] { (-2.180f, 0.200f), (-2.500f, 0.232f) });
                NumberPlate(0.800f, 0.42f, 0.108f, 0.006f, "Boot");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.970f, -1.60f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "roof" || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                DoorMirrors(new Vector2(0.435f, 1.000f), new Vector3(0.190f, 0.118f, 0.110f), PAINT, 0.045f, 0.45f);
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { var foot = Hit(new Vector3(sd * 1.3f, 1.000f, 0.435f), Vector3.left * sd); foreach (float dy in new[] { -0.012f, 0.042f }) Pad(sd < 0 ? "Door_FL" : "Door_FR", PAINT, foot + new Vector3(sd * 0.032f, dy, 0.020f), new Vector3(0.120f, 0.016f, 0.058f), 0.5f, Quaternion.Euler(0, 0, sd * 5f), 14, 6); }
                Tailpipes(0.049f, new Vector3(0f, 0.300f, -2.20f), new Vector3(1.10f, 0.15f, 0.30f), TRIM); WiperPair(1.020f, 0.700f, (-0.58f, -0.02f, -0.47f), (-0.02f, 0.57f, 0.10f));
                if (lod == 2) SideStrip(TRIM, 0.090f, (-0.664f, 1.010f), (-0.638f, 1.150f), (-0.610f, 1.286f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.930f, df = 0.36f, sx = 0.370f;
                    StandardCabin(new CabinPlan { floor = 0.222f, seatX = sx, seatY = 0.064f, seatZ = -0.09f, half = 0.795f, dashTop = dt, dashFront = df, dashBack = 0.67f, bulkhead = 0.76f, scuttle = 0.972f, sill = 0.970f, doorFront = 0.75f, doorBack = -0.630f, roof = 1.335f, headerZ = 0.00f, benchZ = -0.98f, benchY = 0.20f, shelfY = 0.975f, shelfBack = -1.66f, archZ = -1.43f, benchHalf = 0.59f, rearSill = 0.945f, wheelR = 0.184f, wheelShape = 2, spokes = new[] { 0f, 180f, 270f }, winder = false, digital = true, screen = 0.36f, cloth = CLOTH, tunnel = 0.24f, lever = 0.055f });
                    // two red buttons on the wheel's upper spokes
                    var wq = Quaternion.Euler(27f, 0, 0); var wc = new Vector3(-sx, dt - 0.085f, df - 0.165f); foreach (int sd in new[] { -1, 1 }) RoundBox(In("Body"), TAIL, wc + wq * new Vector3(sd * 0.088f, 0.026f, -0.012f), new Vector3(0.030f, 0.020f, 0.018f), wq * Quaternion.Euler(0, 0, sd * 18f), 0.4f, 12, 6);
                }
                else CabinFar(0.92f, 0.370f, 0.99f, -0.42f, 0.57f, -1.55f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // dark alloys: five pairs of spokes, an inch larger at the back
            static Outline Wide(float k) => new Outline(0.076f * k, -0.0230f, 0.010f, 0.206f * k, -0.0680f * k, 0.013f, 0.221f * k, 0f, 0.22f, 0.206f * k, 0.0680f * k, 0.013f, 0.076f * k, 0.0230f, 0.010f);
            static Outline Slit(float k) => new Outline(0.088f * k, -0.0050f, 0.004f, 0.207f * k, -0.0360f * k, 0.008f, 0.218f * k, 0f, 0.22f, 0.207f * k, 0.0360f * k, 0.008f, 0.088f * k, 0.0050f, 0.004f);
            static readonly Outline[] Wides = { Wide(1f), Wide(1.054f) }, Slits = { Slit(1f), Slit(1.054f) };
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wides[front ? 0 : 1], 5, (r, w, r1) => w * 0.74f - 0.032f * Field.Step(0.036f, 0.130f, r) + 0.020f * Field.Step(0.160f, 0.222f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.176f, 0.034f, 0.010f, RIM, 0.009f, true, "", Slits[front ? 0 : 1]);
        }
    }
}
