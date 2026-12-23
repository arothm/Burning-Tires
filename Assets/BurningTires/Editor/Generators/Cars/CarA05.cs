using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A05: a drooping nose between tall front wings, a small cabin under a black roof, and a body that
        // narrows sharply behind the doors. Tall narrow lamps climb the wings; one wide opening below, parted
        // by a small support like a race car's. A deep channel runs from the front wheel through the door to
        // the intake. One round lamp a side in a black tail, two pipes a side, flaps in the diffuser. The
        // doors swing up and forwards and take a piece of the roof and of the sill with them.
        sealed class CarA05 : Coach
        {
            public CarA05(CarSpec s) : base(s)
            {
                Top = new Cv(2.47f, 0.300f, 2.38f, 0.348f, 2.2f, 0.470f, 2.0f, 0.582f, 1.65f, 0.694f, 1.325f, 0.762f, 1.06f, 0.802f, 0.75f, 0.822f, 0.2f, 0.826f, -0.4f, 0.834f, -0.9f, 0.850f, -1.3f, 0.858f, -1.62f, 0.850f, -1.9f, 0.822f, -2.18f, 0.786f, -2.4f, 0.752f);
                Roof = new Cv(0.50f, 1.004f, 0.31f, 1.088f, 0.17f, 1.110f, 0.07f, 1.117f, -0.12f, 1.108f, -0.44f, 1.060f, -0.85f, 0.972f, -1.25f, 0.905f, -1.62f, 0.835f, -1.95f, 0.765f, -2.2f, 0.705f);
                Under = new Cv(2.47f, 0.120f, 1.9f, 0.108f, 1.2f, 0.102f, 0f, 0.100f, -1.2f, 0.106f, -1.75f, 0.180f, -2.3f, 0.300f);
                Plan = new Cv(2.41f, 0.745f, 2.05f, 0.890f, 1.7f, 0.956f, 1.325f, 0.984f, 0.9f, 0.960f, 0.4f, 0.945f, -0.1f, 0.950f, -0.55f, 0.962f, -0.95f, 0.980f, -1.325f, 0.984f, -1.7f, 0.962f, -2.05f, 0.910f, -2.32f, 0.850f);
                Front = new Cv(0.09f, 2.350f, 0.17f, 2.425f, 0.27f, 2.415f, 0.34f, 2.376f, 0.42f, 2.275f, 0.50f, 2.145f, 0.60f, 1.96f);
                Rear = new Cv(0.22f, 2.190f, 0.38f, 2.277f, 0.56f, 2.255f, 0.70f, 2.215f, 0.78f, 2.185f, 0.84f, 2.120f, 0.90f, 2.03f);
                GlassFoot = new Cv(1.08f, 0.625f, 0.5f, 0.722f, 0.05f, 0.738f, -0.35f, 0.708f, -0.7f, 0.620f, -1.1f, 0.495f, -1.5f, 0.375f, -2.0f, 0.280f); Waist = 0.830f; GlassLean = 0.48f; GlassBulge = 0.016f;
                LineY = 0.630f; UpBow = 0.42f; LowBow = 0.13f; ArchSwell = 0.012f; SwellWide = 0.13f; ArchR = 0.374f; NoseBow = 0.290f; TailBow = 0.135f; RoofCrown = 0.120f; BonnetCrown = 0.026f;
                KTop = 0.050f; KNose = 0.050f; KCorner = 0.150f; KTail = 0.022f; KTailCorner = 0.080f; KRoof = 0.090f; KPillar = 0.060f; KScreen = 0.046f; KWaist = 0.035f; KUnder = 0.040f;
                ScreenLow = new Vector2(1.06f, 0.802f); ScreenHigh = new Vector2(0.31f, 1.088f); ScreenBow = 0.22f; ScreenBulge = 0.016f;
            }
            protected override (int near, int mid, int far) Crisp => (50800, 17800, 3600); protected override float InnerDeep => 0.040f;

            // tall front wings with the nose hanging between them; hips behind, and a waist between hip and engine
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.70f, 1.15f, z) * (1f - Field.Step(1.70f, 2.28f, z)), rear = (1f - Field.Step(-0.95f, -0.45f, z)) * Field.Step(-2.15f, -1.65f, z);
                float u = (ax - 0.800f) / 0.175f, v = (ax - 0.800f) / 0.185f; return d - 0.092f * front * Mathf.Exp(-u * u) - 0.046f * rear * Mathf.Exp(-v * v) + 0.030f * rear * Field.Bell(ax - 0.50f, 0.15f);
            }
            // the channel: open at the front wheel, over the lower door, into the intake
            static readonly Cv Channel = new Cv(1.05f, 0.500f, 0.7f, 0.500f, 0.3f, 0.470f, -0.1f, 0.470f, -0.5f, 0.515f, -0.85f, 0.560f, -1.0f, 0.570f), Depth = new Cv(1.00f, 0.020f, 0.75f, 0.046f, 0.35f, 0.064f, -0.1f, 0.080f, -0.50f, 0.090f, -0.72f, 0.074f, -0.93f, 0f, -1.1f, 0f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.93f || y < 0.12f || z > 0.99f || z < -0.95f) return d;
                float u = y - Channel[z], edge = 1f - Field.Step(0.125f, lod == 0 ? 0.180f : lod == 1 ? 0.200f : 0.250f, u), low = Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, -u) / 0.150f, 2f)); return d + Depth[z] * edge * low;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.780f, 0.856f, 0.020f, 0.290f, 1.004f, 0.08f, 0.095f, 1.046f, 0.16f, -0.230f, 1.024f, 0.040f, -0.480f, 0.870f, 0.050f);
            // the door reaches over the roof's edge and down round the sill
            static readonly Outline Door = new Outline(0.800f, 0.02f, 0f, 0.850f, 0.40f, 0.3f, 0.865f, 0.800f, 0.07f, 0.310f, 1.024f, 0.06f, 0.255f, 1.30f, 0f, -0.250f, 1.30f, 0f, -0.275f, 1.044f, 0.05f, -0.512f, 0.862f, 0.060f, -0.490f, 0.600f, 0.2f, -0.420f, 0.02f, 0f);
            static readonly Outline Intake = new Outline(-0.590f, 0.370f, 0.040f, -0.555f, 0.560f, 0.12f, -0.625f, 0.655f, 0.040f, -0.865f, 0.645f, 0.050f, -0.880f, 0.570f, 0.05f, -0.745f, 0.385f, 0.08f);
            static readonly Outline Fuel = new Outline(-1.060f, 0.790f, 0.050f, -1.170f, 0.790f, 0.050f, -1.170f, 0.880f, 0.050f, -1.060f, 0.880f, 0.050f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.655f, 0.405f, 0.035f, 0.770f, 0.412f, 0.060f, 0.872f, 0.560f, 0.10f, 0.888f, 0.700f, 0.016f, 0.815f, 0.640f, 0.10f, 0.700f, 0.500f, 0.08f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.160f, 0f, 0.700f, 0.166f, 0.040f, 0.800f, 0.290f, 0.050f, 0.620f, 0.316f, 0.12f, -0.5f, 0.300f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.842f, 0f, 0.38f, 0.838f, 1f, 0.610f, 0.832f, 0.045f, 0.480f, 1.014f, 0.070f, 0.25f, 1.050f, 0.8f, -0.5f, 1.058f, 0f);
            static readonly Outline Tail = new Outline(-0.5f, 0.438f, 0f, 0.560f, 0.438f, 0.10f, 0.840f, 0.500f, 0.060f, 0.870f, 0.660f, 0.080f, 0.790f, 0.730f, 0.050f, -0.5f, 0.738f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.09f, 0f, 0.900f, 0.09f, 0f, 0.850f, 0.380f, 0.06f, 0.560f, 0.405f, 0.10f, -0.5f, 0.405f, 0f);
            static readonly Vector2 Round = new Vector2(0.690f, 0.612f); const float RoundR = 0.066f;
            // from above (|x|, z)
            static readonly Outline Vent = new Outline(-0.5f, 1.700f, 0f, 0.250f, 1.690f, 0.06f, 0.430f, 1.480f, 0.050f, 0.390f, 1.420f, 0.040f, -0.5f, 1.440f, 0f);
            static readonly Outline Black = new Outline(-0.5f, 0.980f, 0f, 0.560f, 0.960f, 0.02f, 0.690f, 0.700f, 0.05f, 0.730f, 0.300f, 0.10f, 0.690f, -0.200f, 0.10f, 0.480f, -0.420f, 0.10f, -0.5f, -0.520f, 0f), Glass = new Outline(-0.5f, -0.620f, 0f, 0.320f, -0.640f, 0.06f, 0.330f, -0.90f, 0.6f, 0.210f, -1.420f, 0.08f, -0.5f, -1.450f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.575f, 0f, 0.420f, -0.590f, 0.08f, 0.590f, -0.95f, 0.5f, 0.560f, -1.700f, 0.10f, 0.450f, -1.800f, 0.06f, -0.5f, -1.815f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.42f, 0.17f), new Vector2(2.38f, 0.33f), new Vector2(2.00f, 0.58f), new Vector2(1.06f, 0.80f), new Vector2(0.31f, 1.09f), new Vector2(0.07f, 1.12f), new Vector2(-0.44f, 1.06f), new Vector2(-1.62f, 0.85f), new Vector2(-2.18f, 0.78f), new Vector2(-2.28f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.03f, 0.07f, -2.30f), new Vector3(1.03f, 1.14f, 2.45f));
            public override Vector3 DoorTurn => new Vector3(50f, 30f, -20f);
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.800f, 0.760f, 0.84f) }, { "Door_FR", new Vector3(0.800f, 0.760f, 0.84f) }, { "Hatch", new Vector3(0f, 1.030f, -0.60f) }, { "Bonnet", new Vector3(0f, 0.775f, 1.14f) }, { "Rise_Wing", new Vector3(0f, 0.800f, -2.040f) }, { "Flap_RL", new Vector3(-0.520f, 0.243f, -2.022f) }, { "Flap_RR", new Vector3(0.520f, 0.243f, -2.022f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.110f, -0.020f), -8f);
            public override float FlapTurn => -26f; const float WheelTop = 0.1496f;
            public override Vector3 Eye => new Vector3(-0.355f, 0.925f, -0.030f);
            public override Vector3 HeadLamp => new Vector3(0.78f, 0.540f, 2.02f);
            public override Vector3 TailLamp => new Vector3(0.69f, 0.612f, -2.22f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.440f, 0.338f, -2.262f), new Vector3(-0.330f, 0.338f, -2.268f), new Vector3(0.330f, 0.338f, -2.268f), new Vector3(0.440f, 0.338f, -2.262f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.065f; Func<Vector3, float> disc = Sym(p => Mathf.Max(Mathf.Sqrt((p.x - Round.x) * (p.x - Round.x) + (p.y - Round.y) * (p.y - Round.y)) - RoundR, p.z + 1.8f));
                ClearLamp(FrontLine(Lamp, 1.40f), TRIM, 0.042f, "headlamp"); Area(FrontLine(Mouth, 1.65f), DARK, 0.002f, null, Paint, "intake", 0.018f, UNDER, new Vector3(0, 0, far));
                Area(TopLine(Vent, 0.5f), DARK, 0.002f, null, Paint, "vent", 0.016f, UNDER, new Vector3(0, lod == 2 ? -0.010f : -0.055f, 0));
                Pane(FrontLine(Screen, 0.20f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.84f - p.y)), 0.020f, "backglass", TRIM); SidePanes(new[] { DoorGlass }, 0.012f);
                Area(TopLine(Black, 0.862f), ACCENT, 0f, null, Paint, "roof", 0.010f, UNDER);
                Area(SideLine(Intake, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.065f), Paint, "sideintake", 0.016f, UNDER);
                Area(RearLine(Tail, -1.85f), DARK, 0.002f, null, Paint, "tailblack", 0.014f, UNDER, new Vector3(0, 0, lod == 2 ? 0.010f : 0.030f)); if (lod == 2) Area(disc, TAIL, 0f, null, Tag("tailblack"), "lamp");
                Area(RearLine(Diffuser, -1.70f), CARBON, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.190f, Mathf.Max(p.z - 0.945f, Mathf.Max(-0.925f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, UNDER, 0.002f, null, Paint, "skirt", 0.012f); else Area(skirt, UNDER, 0f, null, Paint, "skirt");
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.22f * p.x * p.x - 1.090f) - 0.014f, Mathf.Max(p.x - 0.54f, 0.70f - p.y))), DARK, 0f, null, Paint, "cowl");
                FuelFlap(Fuel, -1); DoorPair(Door, "F", 0.0042f, null, 0.300f); Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.76f - p.y)), "Hatch", "sideintake", "tailblack");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.620f, 0.420f, (p.z - 1.10f) / 0.85f), Mathf.Max(1.140f - p.z - 0.22f * p.x * p.x, Mathf.Max(p.z + 0.28f * p.x * p.x - 1.960f, 0.42f - p.y)))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("glossblack", () => GenAssets.Lit("Car_GlossBlack", new Color(0.022f, 0.022f, 0.024f), TextureGen.PaintDetail(), 2f, 0f, 0.90f, 0.10f)); }

            // a slim shell mirror on a long thin arm that grows out of the wing's top
            void ArmMirror(int sd)
            {
                var foot = Hit(new Vector3(sd * 0.800f, 1.6f, 1.000f), Vector3.down) - Vector3.up * 0.012f; var hub = new Vector3(sd * 0.930f, 0.985f, 0.760f); var path = new List<Vector3>(); int n = lod == 0 ? 14 : lod == 1 ? 6 : 3; var mid = foot + new Vector3(sd * 0.050f, 0.125f, -0.020f);
                for (int i = 0; i <= n; i++) { float t = i / (float)n; path.Add(Vector3.Lerp(Vector3.Lerp(foot, mid, t), Vector3.Lerp(mid, hub, t), t)); } var mb = In("Body"); mb.Tube(ACCENT, path, 0.0085f, lod == 0 ? 12 : 5, 1);
                var q = Quaternion.Euler(0, sd * -9f, sd * 4f); var c = hub + new Vector3(sd * 0.040f, 0.004f, 0.010f); RoundBox(mb, PAINT, c, new Vector3(0.190f, 0.098f, 0.090f), q, 0.75f, lod == 0 ? 30 : lod == 1 ? 14 : 8, lod == 0 ? 14 : lod == 1 ? 6 : 4); RoundBox(mb, CHROME, c - q * new Vector3(0, 0, 0.0405f), new Vector3(0.158f, 0.074f, 0.012f), q, 0.45f, lod == 0 ? 20 : 8, lod == 0 ? 6 : 4);
            }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 })
                {
                    ArmMirror(sd);
                    if (lod < 2)
                    {
                        // three lights climb the lamp, a line of light beside them
                        if (sd > 0) foreach (var (x, y, r) in new[] { (0.722f, 0.448f, 0.0260f), (0.778f, 0.520f, 0.0240f), (0.828f, 0.595f, 0.0200f) }) Reflector(new Vector2(x, y), r, r * 0.9f, 0.022f, false, CHROME);
                        { var l = new List<Vector3>(); int n = lod == 0 ? 16 : 6; for (int i = 0; i <= n; i++) { float t = i / (float)n; var a = new Vector2(0.798f, 0.448f); var b = new Vector2(0.850f, 0.560f); var c = new Vector2(0.872f, 0.672f); var q = Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t); l.Add(On(sd * q.x, q.y, 0.012f)); } In("Body").Tube(HEAD, l, 0.0042f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f)); }
                        // the one round lamp in the black tail
                        var h = Aft(sd * Round.x, Round.y, 0.018f); var fq = Quaternion.LookRotation(Vector3.Slerp(Vector3.back, Out(h), 0.4f), Vector3.up); int seg = lod == 0 ? 44 : 18; In("Body").Cylinder(TRIM, h - fq * Vector3.forward * 0.030f, h, RoundR + 0.004f, RoundR + 0.004f, seg, false, false); In("Body").Tube(TRIM, Circle(h, RoundR + 0.002f, fq, seg), 0.0045f, lod == 0 ? 8 : 4, 1);
                        Dish("Body", TAIL, h, fq, new[] { (RoundR, -0.001f), (RoundR * 0.88f, 0.0080f), (RoundR * 0.60f, 0.0125f), (RoundR * 0.30f, 0.0145f), (0f, 0.0150f) }, seg);
                    }
                    // the support in the middle of the mouth, like the pylon under a race car's nose; a splitter bar across
                    if (lod < 2)
                    {
                        // flaps in the diffuser: flat blades that tip down
                        string g = sd < 0 ? "Flap_RL" : "Flap_RR"; RoundBox(In(g), CARBON, new Vector3(sd * 0.520f, 0.262f, -2.110f), new Vector3(0.420f, 0.012f, 0.180f), Quaternion.Euler(12f, 0, 0), 0.25f, lod == 0 ? 18 : 8, lod == 0 ? 6 : 4);
                    }
                }
                if (lod < 2)
                {
                    { var a = On(0f, 0.178f, 0.030f); var b = On(0f, 0.292f, 0.030f); var mb = In("Body"); foreach (int sd in new[] { -1, 1 }) RoundBox(mb, PAINT, Vector3.Lerp(a, b, 0.5f) + new Vector3(sd * 0.050f, 0, -0.030f), new Vector3(0.018f, 0.165f, 0.110f), Quaternion.Euler(0, 0, sd * 9f), 0.45f, lod == 0 ? 18 : 8, lod == 0 ? 10 : 4); }
                    foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 8; k++) { float x = Mathf.Lerp(0.085f, 0.700f, k / 8f); l.Add(On(sd * x, 0.212f + 0.020f * x, 0.036f)); } Slat("Body", CARBON, l, 0.010f, 0.055f, Vector3.forward); }
                    // the outlet in the bonnet: a deep slot with a blade across it
                    for (int i = 0; i < (lod == 0 ? 2 : 1); i++) { float z = 1.540f + i * 0.080f; var l = new List<Vector3>(); for (int k = -5; k <= 5; k++) { float x = k / 5f * (0.360f - i * 0.055f); l.Add(Hit(new Vector3(x, 1.6f, z), Vector3.down) + Vector3.down * 0.014f); } Slat("Bonnet", CARBON, l, 0.007f, 0.060f, new Vector3(0, 0.5f, 0.866f)); }
                    foreach (float x in new[] { -0.80f, -0.215f, 0f, 0.215f, 0.80f }) Fin("Body", CARBON, x, 0.012f, new[] { (-1.880f, 0.310f), (-2.225f, 0.395f) }, new[] { (-1.880f, 0.180f), (-2.265f, 0.200f) });
                }
                Tailpipes(0.0440f, null, null, CHROME);
                { var h = Hit(new Vector3(0, 1.4f, 2.170f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.040f, 0.054f), 0.35f, Vector3.forward); h = Aft(0, 0.680f, 0.004f); Badge("Body", h, Out(h), new Vector2(0.060f, 0.044f), 0.5f, Vector3.up); }
                Lip(0.128f, 0.800f, true, 0.050f, 0.018f, CARBON); NumberPlate(0.530f, 0.40f, 0.105f, 0.012f);
                // the spoiler hidden in the tail's edge
                Blade("Rise_Wing", PAINT, 0.600f, 0.8160f, -2.030f, 0.180f, 0.022f, 0f, -0.140f, 0.022f, 0.86f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Fin("Rise_Wing", UNDER, sd * 0.280f, 0.018f, new[] { (-1.990f, 0.812f), (-2.055f, 0.806f) }, new[] { (-1.970f, 0.660f), (-2.035f, 0.650f) });
                if (lod < 2) EngineBay(-0.620f, -1.480f, 0.34f, 0.40f, 0.820f, ACCENT, TRIM, 0.18f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.838f, -0.55f, 0.020f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "roof"));
                WiperPair(0.832f, 1.055f, (-0.42f, 0.12f, -0.30f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.752f, df = 0.375f, fl = 0.156f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.355f, seatY = 0f, seatZ = 0.010f, half = 0.775f, tall = 0.83f, dashTop = dt, dashFront = df, dashBack = 0.76f, bulkhead = 0.90f, scuttle = 0.800f, sill = 0.812f, doorFront = 0.80f, doorBack = -0.440f, roof = 1.085f, headerZ = 0.20f, bench = false, shelfBack = -0.55f, wheelR = 0.170f, wheelShape = 1, spokes = new[] { 0f, 180f, 270f }, spokeSub = CARBON, winder = false, digital = true, carpet = INTERIOR, panel = true, panelSub = CARBON, stack = false, tunnel = 0.18f, lever = 0.026f });
                    var mb = In("Body"); mb.Box(CARBON, new Vector3(0, 0.52f, -0.540f), new Vector3(1.40f, 0.70f, 0.02f));
                    // the seats are part of the tub: carbon shells that run down into the floor and out to the sill
                    foreach (int sd in new[] { -1, 1 }) { RoundBox(mb, CARBON, new Vector3(sd * 0.355f, fl + 0.075f, 0.05f), new Vector3(0.56f, 0.120f, 0.62f), Quaternion.identity, 0.2f, 18, 8); RoundBox(mb, CARBON, new Vector3(sd * 0.355f, fl + 0.400f, -0.275f), new Vector3(0.52f, 0.60f, 0.040f), Quaternion.Euler(-22f, 0, 0), 0.3f, 22, 8); }
                    // the bridge: a slim beam from the dash to the back wall that touches nothing below, three buttons on it
                    var path = new List<Vector3> { new Vector3(0, dt - 0.170f, df + 0.030f), new Vector3(0, dt - 0.205f, df - 0.130f), new Vector3(0, dt - 0.255f, df - 0.300f), new Vector3(0, dt - 0.275f, df - 0.480f) }; for (int i = 0; i + 1 < path.Count; i++) { var d = path[i + 1] - path[i]; RoundBox(mb, CARBON, (path[i] + path[i + 1]) * 0.5f, new Vector3(0.092f, 0.026f, d.magnitude + 0.024f), Quaternion.LookRotation(d, Vector3.up), 0.5f, 18, 8); } for (int i = 0; i < 3; i++) { var c = Vector3.Lerp(path[1], path[2], 0.2f + i * 0.3f) + Vector3.up * 0.014f; RoundBox(mb, i == 0 ? TAIL : CHROME, c, new Vector3(0.030f, 0.008f, 0.024f), Quaternion.LookRotation(path[2] - path[1], Vector3.up), 0.5f, 12, 6); }
                    // the row of shift lights on top of the wheel
                    var wq = Quaternion.Euler(27f, 0, 0); var w = new Vector3(-0.355f, dt - 0.085f, df - 0.165f); for (int i = -3; i <= 3; i++) RoundBox(mb, Mathf.Abs(i) > 1 ? TAIL : HEAD, w + wq * new Vector3(i * 0.0165f, WheelTop - 0.0005f * i * i, -0.0125f), new Vector3(0.010f, 0.0065f, 0.006f), wq, 0.6f, 8, 4);
                }
                else CabinFar(0.75f, 0.355f, 0.812f, -0.26f, 0.86f, -0.56f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // five thin spokes, each forked like a Y
            static readonly Outline Wide = new Outline(0.070f, -0.0240f, 0.010f, 0.206f, -0.1040f, 0.014f, 0.222f, 0f, 0.23f, 0.206f, 0.1040f, 0.014f, 0.070f, 0.0240f, 0.010f), Fork = new Outline(0.128f, 0f, 0.005f, 0.212f, -0.0230f, 0.008f, 0.222f, 0f, 0.23f, 0.212f, 0.0230f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 5, (r, w, r1) => w * 0.76f - 0.030f * Field.Step(0.034f, 0.125f, r) + 0.018f * Field.Step(0.155f, 0.222f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.180f, 0.038f, 0.012f, RIM, 0.009f, true, "", Fork);
        }
    }
}
