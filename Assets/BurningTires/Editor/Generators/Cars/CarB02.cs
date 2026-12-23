using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B02: one arc from the bonnet over the roof to a sloping tail, upright oval lamps on high front
        // wings, hips much wider than the doors, a light bar across the tail, and a wing that hangs
        // from two swan-neck arms over a fixed ducktail.
        sealed class CarB02 : Coach
        {
            public CarB02(CarSpec s) : base(s)
            {
                Top = new Cv(2.35f, 0.430f, 2.18f, 0.530f, 2.05f, 0.612f, 1.86f, 0.702f, 1.5f, 0.790f, 1.2f, 0.848f, 0.81f, 0.906f, 0.5f, 0.910f, 0f, 0.898f, -0.6f, 0.898f, -1.2f, 0.908f, -1.6f, 0.902f, -1.8f, 0.884f, -2.0f, 0.858f, -2.21f, 0.808f, -2.4f, 0.745f);
                Roof = new Cv(0.4f, 1.118f, 0.12f, 1.248f, 0f, 1.272f, -0.10f, 1.279f, -0.4f, 1.267f, -0.70f, 1.222f, -1.1f, 1.127f, -1.5f, 1.004f, -1.8f, 0.900f, -2.1f, 0.780f);
                Under = new Cv(2.35f, 0.150f, 1.8f, 0.130f, 1.2f, 0.122f, 0f, 0.120f, -1.2f, 0.126f, -1.8f, 0.190f, -2.4f, 0.250f);
                Plan = new Cv(2.25f, 0.690f, 2.0f, 0.785f, 1.7f, 0.874f, 1.35f, 0.910f, 1.1f, 0.908f, 0.75f, 0.882f, 0.3f, 0.868f, -0.2f, 0.870f, -0.6f, 0.890f, -0.95f, 0.907f, -1.3f, 0.915f, -1.7f, 0.905f, -2.0f, 0.875f, -2.4f, 0.780f);
                Front = new Cv(0.12f, 2.165f, 0.23f, 2.228f, 0.36f, 2.223f, 0.51f, 2.180f, 0.60f, 2.080f, 0.70f, 1.880f, 0.82f, 1.64f);
                Rear = new Cv(0.18f, 2.240f, 0.36f, 2.345f, 0.50f, 2.334f, 0.62f, 2.303f, 0.70f, 2.284f, 0.79f, 2.236f, 0.86f, 2.08f, 0.95f, 1.90f);
                GlassFoot = new Cv(0.9f, 0.600f, 0.5f, 0.690f, 0f, 0.728f, -0.4f, 0.722f, -0.8f, 0.672f, -1.2f, 0.580f, -1.7f, 0.440f, -2.1f, 0.320f); Waist = 0.905f; GlassLean = 0.44f; GlassBulge = 0.018f;
                LineY = 0.640f; UpBow = 0.52f; LowBow = 0.14f; ArchSwell = 0.012f; SwellWide = 0.15f; ArchR = 0.386f; NoseBow = 0.270f; TailBow = 0.210f; RoofCrown = 0.110f; BonnetCrown = 0.020f;
                KTop = 0.075f; KNose = 0.060f; KCorner = 0.190f; KTail = 0.040f; KTailCorner = 0.150f; KRoof = 0.090f; KPillar = 0.072f; KScreen = 0.055f; KWaist = 0.055f; KUnder = 0.044f;
                ScreenLow = new Vector2(0.81f, 0.908f); ScreenHigh = new Vector2(0.12f, 1.250f); ScreenBow = 0.19f; ScreenBulge = 0.012f;
            }
            protected override (int near, int mid, int far) Crisp => (54000, 19000, 3700); protected override float InnerDeep => 0.036f;

            // the front wings run forward, above the bonnet, to the upright lamps; the hips stand out over the engine
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.45f, 1.10f, z) * (1f - Field.Step(1.90f, 2.15f, z)), hip = (1f - Field.Step(-1.0f, -0.45f, z)) * Field.Step(-2.25f, -1.75f, z);
                float u = (ax - 0.690f) / 0.165f, v = (ax - 0.690f) / 0.19f; return d - 0.062f * front * Mathf.Exp(-u * u) - 0.024f * hip * Mathf.Exp(-v * v);
            }
            protected override float NoseD(float ax, float y, float z) { float u = (ax - 0.690f) / 0.150f; return base.NoseD(ax, y, z) - 0.150f * Mathf.Exp(-u * u) * Field.Step(0.50f, 0.64f, y); }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.560f, 0.934f, 0.016f, 0.155f, 1.158f, 0.07f, -0.060f, 1.214f, 0.14f, -0.440f, 1.200f, 0.016f, -0.500f, 0.932f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.580f, 0.934f, 0.018f, -0.520f, 1.194f, 0.020f, -0.740f, 1.146f, 0.12f, -1.095f, 0.992f, 0.025f, -1.000f, 0.944f, 0.050f);
            static readonly Outline Pillar = new Outline(-0.488f, 0.920f, 0f, -0.592f, 0.920f, 0f, -0.530f, 1.206f, 0f, -0.428f, 1.212f, 0f);
            static readonly Outline Door = new Outline(0.650f, 0.262f, 0.06f, 0.730f, 0.60f, 0.4f, 0.605f, 0.925f, 0.03f, 0.160f, 1.167f, 0.07f, -0.060f, 1.223f, 0.14f, -0.482f, 1.208f, 0.006f, -0.550f, 0.920f, 0.2f, -0.610f, 0.66f, 0.3f, -0.530f, 0.262f, 0.07f);
            static readonly Outline Handle = new Outline(-0.270f, 0.780f, 0.016f, -0.270f, 0.812f, 0.016f, -0.460f, 0.820f, 0.016f, -0.460f, 0.788f, 0.016f);
            static readonly Outline Fuel = new Outline(1.180f, 0.775f, 0.03f, 1.040f, 0.775f, 0.03f, 1.040f, 0.850f, 0.03f, 1.180f, 0.850f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Intake = new Outline(-0.5f, 0.226f, 0f, 0.690f, 0.226f, 0.030f, 0.755f, 0.345f, 0.035f, 0.690f, 0.408f, 0.030f, 0.420f, 0.386f, 0.05f, -0.5f, 0.378f, 0f);
            static readonly Outline Nostril = new Outline(0.090f, 0.585f, 0.012f, 0.345f, 0.578f, 0.020f, 0.395f, 0.622f, 0.016f, 0.100f, 0.640f, 0.012f);
            static readonly Outline Screen = new Outline(-0.5f, 0.932f, 0f, 0.34f, 0.928f, 1f, 0.606f, 0.938f, 0.030f, 0.498f, 1.166f, 0.060f, 0.27f, 1.208f, 1f, -0.5f, 1.219f, 0f);
            static readonly Outline Bar = new Outline(-0.5f, 0.690f, 0f, 0.700f, 0.690f, 0.010f, 0.98f, 0.680f, 0f, 0.98f, 0.728f, 0f, 0.700f, 0.722f, 0.010f, -0.5f, 0.718f, 0f), BarSide = new Outline(-2.6f, 0.5f, 0f, -1.985f, 0.5f, 0f, -1.985f, 0.9f, 0f, -2.6f, 0.9f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.700f, 0.10f, 0f, 0.640f, 0.345f, 0.03f, 0.260f, 0.370f, 0.03f, 0.225f, 0.435f, 0.03f, -0.5f, 0.440f, 0f), Vents = new Outline(0.690f, 0.350f, 0.010f, 0.760f, 0.350f, 0.010f, 0.770f, 0.560f, 0.010f, 0.715f, 0.560f, 0.010f);
            // from above (|x|, z)
            static readonly Outline BackGlass = new Outline(-0.5f, -0.735f, 0f, 0.420f, -0.765f, 0.10f, 0.455f, -1.10f, 0.6f, 0.390f, -1.470f, 0.10f, -0.5f, -1.520f, 0f), Louvre = new Outline(-0.5f, -1.590f, 0f, 0.340f, -1.565f, 0.03f, 0.300f, -1.800f, 0.03f, -0.5f, -1.825f, 0f);
            static readonly Outline EngineLid = new Outline(-0.5f, -1.545f, 0f, 0.440f, -1.505f, 0.06f, 0.560f, -1.75f, 0.3f, 0.600f, -2.070f, 0.06f, -0.5f, -2.150f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.23f, 0.23f), new Vector2(2.18f, 0.51f), new Vector2(1.86f, 0.70f), new Vector2(0.81f, 0.91f), new Vector2(0.12f, 1.25f), new Vector2(-0.10f, 1.28f), new Vector2(-0.70f, 1.22f), new Vector2(-1.80f, 0.90f), new Vector2(-2.21f, 0.79f), new Vector2(-2.34f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.96f, 0.09f, -2.37f), new Vector3(0.96f, 1.31f, 2.26f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.84f, 0.58f, 0.68f) }, { "Door_FR", new Vector3(0.84f, 0.58f, 0.68f) }, { "Boot", new Vector3(0f, 1.000f, -1.530f) }, { "Bonnet", new Vector3(0f, 0.890f, 0.92f) }, { "Handle_L", new Vector3(-0.870f, 0.80f, -0.280f) }, { "Handle_R", new Vector3(0.870f, 0.80f, -0.280f) },
            };
            public override Vector3 Eye => new Vector3(-0.36f, 1.070f, -0.27f);
            public override Vector3 HeadLamp => new Vector3(0.690f, 0.655f, 1.98f);
            public override Vector3 TailLamp => new Vector3(0.62f, 0.705f, -2.22f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.075f, 0.330f, -2.352f), new Vector3(0.075f, 0.330f, -2.352f) };
            public override bool CentreNut => true;

            static float Oval(Vector3 p) { float u = (p.x - 0.692f) / 0.100f, v = (p.y - 0.660f) / 0.108f, w = 0.18f * u * v; return (Mathf.Sqrt(u * u + v * v - w) - 1f) * 0.100f; }
            protected override void Cuts()
            {
                Arches(0.022f);
                ClearLamp(Sym(p => Mathf.Max(Oval(p), 1.3f - p.z)), TRIM, 0.045f, "headlamp");
                Area(FrontLine(Intake, 1.5f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, lod == 2 ? -0.012f : -0.050f)); Area(FrontLine(Nostril, 1.5f), DARK, 0.002f, null, Paint, "nostril", 0.012f, UNDER, new Vector3(0, -0.014f, -0.026f));
                Pane(FrontLine(Screen, 0.0f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(BackGlass.D(p.x, p.z), 0.90f - p.y)), 0.022f, "backglass", TRIM);
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(Sym(p => Mathf.Max(Louvre.D(p.x, p.z), 0.75f - p.y)), DARK, 0.002f, null, Paint, "louvre", 0.012f, UNDER, new Vector3(0, -0.022f, 0));
                if (lod < 2) Area(CornerLine(Bar, BarSide), TAIL, 0.003f, Inset(0.003f), Paint, "lamp", 0.010f, TRIM);
                Area(RearLine(Diffuser, -1.90f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f); if (lod < 2) Area(RearLine(Vents, -1.75f), DARK, 0.002f, null, Paint, "vents", 0.012f, UNDER, new Vector3(0, 0, 0.030f));
                var skirt = Sym(p => Mathf.Max(p.y - 0.200f, Mathf.Max(Mathf.Abs(p.z) - 0.800f, 0.5f - p.x))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.020f), Paint, "skirt", 0.022f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.19f * p.x * p.x - 0.850f) - 0.014f, Mathf.Max(p.x - 0.56f, 0.82f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.535f, 1.60f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.640f, p.z + 1.62f), null, q => Skin(q) && q.mat == PAINT, 0.003f); foreach (int sd in new[] { -1, 1 }) { int s = sd; Shut(p => p.x * s > 0f ? Mathf.Max(Handle.D(p.z, p.y), 0.5f - p.x * s) : 0.5f, s < 0 ? "Handle_L" : "Handle_R", q => Skin(q) && q.mat == PAINT, 0.003f, 0.010f); } }
                PipeHoles(0.056f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(EngineLid.D(p.x, p.z), 0.72f - p.y)), "Boot", "lamp", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.560f, 0.430f, (p.z - 0.9f) / 1.0f), Mathf.Max(0.876f - p.z - 0.19f * p.x * p.x, Mathf.Max(p.z + 0.27f * p.x * p.x - 1.985f, 0.55f - p.y))));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) foreach (int sd in new[] { -1, 1 })
                {
                    // a projector with four points of light round it
                    var c = On(sd * 0.692f, 0.655f, 0.022f); RoundLamp(c, 0.036f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(c), 0.3f)), 0.026f);
                    foreach (var (x, y) in new[] { (-0.052f, -0.044f), (0.052f, -0.044f), (-0.052f, 0.046f), (0.052f, 0.046f) }) { var h = On(sd * (0.692f + x), 0.657f + y, 0.014f); var o = Vector3.Slerp(Vector3.forward, Out(h), 0.4f); RoundBox(In("Body"), HEAD, h, new Vector3(0.034f, 0.016f, 0.010f), Quaternion.LookRotation(o) * Quaternion.Euler(0, 0, sd * x * y > 0f ? 28f : -28f), 0.4f, lod == 0 ? 14 : 8, lod == 0 ? 6 : 4, new Vector2(0.5f, 0.95f)); }
                    // vertical dividers in the intake, slats beside them
                    Fin("Body", UNDER, sd * 0.430f, 0.012f, new[] { (2.135f, 0.236f), (2.140f, 0.376f) }, new[] { (2.060f, 0.236f), (2.060f, 0.376f) });
                    if (lod == 0) for (int i = 0; i < 4; i++) { var l = new List<Vector3>(); float y = 0.252f + i * 0.036f; for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.445f, 0.700f, k / 5f), y, 0.032f)); Slat("Body", UNDER, l, 0.005f, 0.012f, Vector3.forward); }
                    // the seams of light at the bumper's corners
                    { var l = new List<Vector3>(); for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.540f, 0.745f, k / 5f), Mathf.Lerp(0.452f, 0.462f, k / 5f), -0.001f)); In("Body").Tube(HEAD, l, 0.0060f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f)); }
                    for (int i = 0; i < (lod == 0 ? 3 : 1); i++) { var l = new List<Vector3>(); float y = 0.596f + i * 0.014f; for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.110f, 0.365f, k / 5f), y, 0.010f)); Slat("Body", UNDER, l, 0.004f, 0.016f, Vector3.forward); }
                }
                if (lod < 2) for (int i = 0; i < (lod == 0 ? 5 : 3); i++) { float y = 0.248f + i * (lod == 0 ? 0.028f : 0.055f); var l = new List<Vector3>(); for (int k = -6; k <= 6; k++) l.Add(On(k / 6f * 0.415f, y, 0.032f)); Slat("Body", UNDER, l, 0.005f, 0.012f, Vector3.forward); }
                if (lod < 2) for (int i = 0; i < (lod == 0 ? 9 : 4); i++) { float z = Mathf.Lerp(-1.605f, -1.795f, i / (lod == 0 ? 8f : 3f)), half = Mathf.Lerp(0.320f, 0.288f, i / (lod == 0 ? 8f : 3f)); var l = new List<Vector3>(); for (int k = -5; k <= 5; k++) l.Add(Hit(new Vector3(k / 5f * half, 1.6f, z), Vector3.down) + Vector3.down * 0.005f); Slat("Boot", TRIM, l, 0.005f, 0.022f, new Vector3(0, 0.45f, -0.89f)); }
                { var h = Hit(new Vector3(0, 1.4f, 1.905f), Vector3.down); Badge("Bonnet", h, Out(h), new Vector2(0.046f, 0.058f), 0.35f, Vector3.forward); }
                Lip(0.150f, 0.720f, true, 0.050f, 0.018f, UNDER);
                // the ducktail, and the wing on its two curved arms, which hold the blade from above
                RoofSpoiler(-1.900f, -2.225f, 0.880f, 0.560f, 0.030f, PAINT, "Boot", 0.05f, 0.10f);
                Blade("Boot", CARBON, 0.800f, 1.150f, -2.165f, 0.235f, 0.030f, 9f, 0.02f, 0.02f, 0.86f);
                foreach (int sd in new[] { -1, 1 })
                {
                    var up = new List<(float, float)>(); var low = new List<(float, float)>(); int n = lod == 0 ? 18 : lod == 1 ? 9 : 5;
                    for (int i = 0; i <= n; i++) { float t = i / (float)n, a = t * t * (3f - 2f * t); Vector2 P(float k) { Vector2 A = new Vector2(-1.840f, 0.850f), M = new Vector2(-1.890f, 1.135f), N = new Vector2(-1.980f, 1.240f), D = new Vector2(-2.170f, 1.163f); float u = 1f - k; return A * u * u * u + M * 3f * u * u * k + N * 3f * u * k * k + D * k * k * k; } var c = P(t); var e = (P(Mathf.Min(1f, t + 0.02f)) - P(Mathf.Max(0f, t - 0.02f))).normalized; var o = new Vector2(-e.y, e.x) * Mathf.Lerp(0.052f, 0.017f, a); up.Add((c.x + o.x, c.y + o.y)); low.Add((c.x - o.x, c.y - o.y)); }
                    Fin("Boot", UNDER, sd * 0.385f, 0.010f, up.ToArray(), low.ToArray()); Fin("Boot", CARBON, sd * 0.806f, 0.009f, new[] { (-2.045f, 1.165f), (-2.290f, 1.185f) }, new[] { (-2.055f, 1.085f), (-2.290f, 1.095f) });
                }
                if (lod < 2) foreach (float x in new[] { -0.52f, -0.38f, -0.24f, 0.24f, 0.38f, 0.52f }) Fin("Body", UNDER, x, 0.010f, new[] { (-2.120f, 0.290f), (-2.255f, 0.330f) }, new[] { (-2.120f, 0.190f), (-2.275f, 0.220f) });
                if (lod == 2) EndStrip(TAIL, 0.036f, false, true, (0f, 0.704f), (0.40f, 0.704f), (0.66f, 0.704f), (0.80f, 0.704f));
                NumberPlate(0.540f, 0.42f, 0.115f, 0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.905f, -1.42f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                DoorMirrors(new Vector2(0.455f, 0.940f), new Vector3(0.185f, 0.118f, 0.110f), PAINT, 0.050f, 0.55f);
                Tailpipes(0.050f, new Vector3(0f, 0.330f, -2.10f), new Vector3(0.62f, 0.15f, 0.26f)); WiperPair(0.930f, 0.780f, (-0.53f, 0.00f, -0.43f), (0.00f, 0.53f, 0.12f));
                if (lod == 2) SideStrip(TRIM, 0.096f, (-0.542f, 0.930f), (-0.510f, 1.070f), (-0.475f, 1.218f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.850f, df = 0.240f, fl = 0.185f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.360f, seatY = 0.030f, seatZ = -0.175f, half = 0.752f, tall = 1.0f, cloth = CLOTH, dashTop = dt, dashFront = df, dashBack = 0.56f, bulkhead = 0.64f, scuttle = 0.895f, sill = 0.888f, doorFront = 0.60f, doorBack = -0.50f, roof = 1.235f, headerZ = 0.06f, bench = false, shelfBack = -1.12f, wheelR = 0.176f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 5, screen = 0f, tunnel = 0.23f, lever = 0.060f });
                    var mb = In("Body"); RoundBox(mb, INTERIOR, new Vector3(0, 0.560f, -0.98f), new Vector3(1.16f, 0.66f, 0.30f), Quaternion.Euler(-14f, 0, 0), 0.12f, 20, 6); mb.Box(INTERIOR, new Vector3(0, 0.885f, -1.24f), new Vector3(1.10f, 0.02f, 0.42f));
                    foreach (int sd in new[] { -1, 1 }) { mb.Box(INTERIOR, new Vector3(sd * 0.735f, 0.54f, -0.84f), new Vector3(0.03f, 0.72f, 0.66f)); RoundBox(mb, CARBON, new Vector3(sd * 0.360f, 0.640f, -0.462f), new Vector3(0.47f, 0.70f, 0.035f), Quaternion.Euler(-22f, 0, 0), 0.3f, 22, 8); } // the seats' carbon backs
                    // half a roll cage: a hoop behind the seats, stays to the back, a cross
                    var hoop = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI, x = Mathf.Cos(a), y = Mathf.Max(0f, Mathf.Sin(a)); hoop.Add(new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.55f) * Mathf.Lerp(0.665f, 0.530f, y), 0.30f + 0.845f * Mathf.Pow(y, 0.55f), -0.660f)); } mb.Tube(TRIM, hoop, 0.019f, 10, 1);
                    foreach (int sd in new[] { -1, 1 }) { mb.Cylinder(TRIM, new Vector3(sd * 0.44f, 1.130f, -0.665f), new Vector3(sd * 0.46f, 0.86f, -1.16f), 0.017f, 0.017f, 10, false, false); mb.Cylinder(TRIM, new Vector3(sd * 0.62f, 0.84f, -0.665f), new Vector3(sd * -0.55f, 0.46f, -0.672f), 0.016f, 0.016f, 10, false, false); }
                }
                else CabinFar(0.84f, 0.36f, 0.92f, -0.50f, 0.55f, -1.30f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // forged, with ten slim spokes that meet at one large nut
            static Outline Slot(float k) => new Outline(0.070f * k, -0.0135f, 0.008f, 0.218f * k, -0.0560f * k, 0.013f, 0.234f * k, 0f, 0.24f, 0.218f * k, 0.0560f * k, 0.013f, 0.070f * k, 0.0135f, 0.008f);
            static readonly Outline[] Slots = { Slot(1f), Slot(1.051f) };
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Slots[front ? 0 : 1], 10, (r, w, r1) => w * 0.70f - 0.036f * Field.Step(0.040f, 0.140f, r) + 0.030f * Field.Step(0.170f, 0.236f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.185f, 0.037f, 0.026f, DISC, 0.009f, true);
        }
    }
}
