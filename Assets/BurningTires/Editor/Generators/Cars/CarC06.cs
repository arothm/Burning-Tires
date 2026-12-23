using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C06: a balanced three-box coupe on a long wheelbase: arches that swell out of the body without
        // an edge, lamps with a curved lower edge, a small chrome pair of kidneys, a long raised bulge
        // on the bonnet, a vent with a chrome bar behind the front wheel, L-shaped tail lamps.
        sealed class CarC06 : Coach
        {
            public CarC06(CarSpec s) : base(s)
            {
                Top = new Cv(2.18f, 0.630f, 2.07f, 0.692f, 1.97f, 0.742f, 1.87f, 0.779f, 1.5f, 0.842f, 1.1f, 0.898f, 0.70f, 0.949f, 0.4f, 0.944f, 0f, 0.940f, -0.8f, 0.952f, -1.2f, 0.985f, -1.55f, 1.016f, -1.8f, 1.012f, -2.27f, 0.997f, -2.45f, 0.985f);
                Roof = new Cv(0.4f, 1.155f, 0.07f, 1.334f, -0.1f, 1.361f, -0.29f, 1.3735f, -0.6f, 1.360f, -0.92f, 1.321f, -1.15f, 1.225f, -1.55f, 1.015f, -1.75f, 0.890f);
                Under = new Cv(2.18f, 0.175f, 1.7f, 0.145f, 1.2f, 0.137f, 0f, 0.135f, -1.2f, 0.138f, -1.8f, 0.192f, -2.4f, 0.262f);
                Plan = new Cv(2.18f, 0.770f, 1.85f, 0.835f, 1.365f, 0.864f, 0.7f, 0.858f, -0.6f, 0.858f, -1.365f, 0.864f, -1.9f, 0.846f, -2.38f, 0.790f);
                Front = new Cv(0.15f, 2.095f, 0.27f, 2.139f, 0.45f, 2.133f, 0.63f, 2.098f, 0.72f, 2.040f, 0.79f, 1.940f, 0.87f, 1.800f);
                Rear = new Cv(0.20f, 2.300f, 0.36f, 2.357f, 0.55f, 2.351f, 0.78f, 2.328f, 0.92f, 2.298f, 0.99f, 2.280f, 1.08f, 2.255f);
                GlassFoot = new Cv(0.75f, 0.700f, 0.3f, 0.728f, -0.5f, 0.732f, -1.0f, 0.712f, -1.5f, 0.655f, -1.9f, 0.600f); Waist = 0.945f; GlassLean = 0.40f; GlassBulge = 0.012f;
                LineY = 0.805f; LineLean = 0.34f; LineK = 0.030f; SideLean = 0.035f; TuckY = 0.48f; Tuck = 0.20f; ArchSwell = 0.024f; ArchR = 0.374f; NoseBow = 0.150f; TailBow = 0.115f; RoofCrown = 0.090f; BonnetCrown = 0.036f;
                KTop = 0.050f; KNose = 0.050f; KCorner = 0.135f; KTail = 0.032f; KTailCorner = 0.100f; KRoof = 0.066f; KPillar = 0.056f; KScreen = 0.045f; KWaist = 0.024f; KUnder = 0.040f;
                ScreenLow = new Vector2(0.70f, 0.952f); ScreenHigh = new Vector2(0.07f, 1.332f); ScreenBow = 0.16f; ScreenBulge = 0.008f;
            }
            protected override (int near, int mid, int far) Crisp => (58000, 20000, 3700); protected override float InnerDeep => 0.040f;

            // the bulge: a raised field down the middle of the bonnet, with flanks firm enough to catch the light
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), half = Mathf.Lerp(0.150f, 0.235f, (z - 0.8f) / 1.0f), along = Field.Step(0.74f, 1.00f, z) * (1f - Field.Step(1.72f, 1.90f, z));
                return d - 0.019f * along * (1f - Field.Step(half - 0.012f, half + (lod == 0 ? 0.040f : 0.070f), ax));
            }
            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.575f, 0.968f, 0.015f, 0.080f, 1.248f, 0.05f, -0.040f, 1.281f, 0.10f, -0.560f, 1.290f, 0.016f, -0.605f, 0.966f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.680f, 0.966f, 0.016f, -0.635f, 1.290f, 0.018f, -0.850f, 1.268f, 0.09f, -1.165f, 1.098f, 0.040f, -1.185f, 1.045f, 0.030f, -1.100f, 1.018f, 0.05f, -1.055f, 0.968f, 0.030f);
            static readonly Outline Pillar = new Outline(-0.594f, 0.955f, 0f, -0.692f, 0.955f, 0f, -0.647f, 1.302f, 0f, -0.549f, 1.302f, 0f);
            static readonly Outline Door = new Outline(0.755f, 0.290f, 0.04f, 0.770f, 0.74f, 0.4f, 0.600f, 0.962f, 0.02f, 0.085f, 1.256f, 0.05f, -0.040f, 1.288f, 0.10f, -0.590f, 1.297f, 0.004f, -0.637f, 0.955f, 0.3f, -0.655f, 0.72f, 0.3f, -0.630f, 0.290f, 0.04f);
            static readonly Outline Handle = new Outline(-0.405f, 0.822f, 0.018f, -0.405f, 0.868f, 0.018f, -0.585f, 0.870f, 0.018f, -0.585f, 0.824f, 0.018f);
            static readonly Outline Gill = new Outline(0.812f, 0.630f, 0.012f, 0.962f, 0.622f, 0.012f, 0.972f, 0.690f, 0.012f, 0.818f, 0.702f, 0.012f), GillBar = new Outline(0.800f, 0.658f, 0.004f, 0.975f, 0.650f, 0.004f, 0.977f, 0.664f, 0.004f, 0.801f, 0.673f, 0.004f);
            static readonly Outline Fuel = new Outline(-1.560f, 0.790f, 0.035f, -1.690f, 0.790f, 0.035f, -1.690f, 0.900f, 0.035f, -1.560f, 0.900f, 0.035f);
            // ---------------------------------------------------------------- front and rear view (|x|, y): the lower edge hangs under each round lamp
            static readonly Outline Lamp = new Outline(0.300f, 0.592f, 0.030f, 0.420f, 0.556f, 0.06f, 0.525f, 0.574f, 0.05f, 0.560f, 0.590f, 0.03f, 0.640f, 0.560f, 0.06f, 0.770f, 0.588f, 0.06f, 0.98f, 0.650f, 0f, 0.98f, 0.780f, 0f, 0.720f, 0.722f, 0.10f, 0.325f, 0.672f, 0.020f), LampSide = new Outline(2.45f, 0.40f, 0f, 2.45f, 0.95f, 0f, 1.700f, 0.780f, 0.02f, 1.745f, 0.670f, 0.05f, 1.900f, 0.50f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.248f, 0f, 0.545f, 0.248f, 0.030f, 0.610f, 0.330f, 0.05f, 0.540f, 0.405f, 0.030f, -0.5f, 0.418f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.972f, 0f, 0.36f, 0.966f, 1f, 0.672f, 0.948f, 0.028f, 0.545f, 1.276f, 0.045f, 0.28f, 1.297f, 1f, -0.5f, 1.303f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.046f, 0f, 0.598f, 1.046f, 0.038f, 0.530f, 1.284f, 0.048f, -0.5f, 1.300f, 0f);
            static readonly Outline Tails = new Outline(0.395f, 0.752f, 0.020f, 0.98f, 0.745f, 0f, 0.98f, 0.945f, 0f, 0.600f, 0.932f, 0.030f, 0.575f, 0.850f, 0.035f, 0.415f, 0.835f, 0.018f), TailSide = new Outline(-2.55f, 0.60f, 0f, -2.075f, 0.70f, 0f, -1.990f, 0.850f, 0.03f, -2.030f, 0.940f, 0.03f, -2.55f, 1.00f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.632f, 0f, 0.340f, 0.632f, 0.040f, 0.378f, 0.800f, 0.02f, 0.560f, 0.945f, 0.04f, 0.680f, 0.955f, 0.02f, 0.670f, 1.40f, 0f, -0.5f, 1.40f, 0f);
            static readonly Outline CutOut = new Outline(-0.5f, 0.10f, 0f, 0.330f, 0.10f, 0f, 0.270f, 0.345f, 0.045f, -0.5f, 0.352f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.14f, 0.27f), new Vector2(2.09f, 0.63f), new Vector2(1.87f, 0.78f), new Vector2(0.70f, 0.95f), new Vector2(0.07f, 1.33f), new Vector2(-0.29f, 1.37f), new Vector2(-0.92f, 1.32f), new Vector2(-1.55f, 1.02f), new Vector2(-2.27f, 0.99f), new Vector2(-2.36f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.92f, 0.11f, -2.38f), new Vector3(0.92f, 1.39f, 2.16f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.83f, 0.56f, 0.76f) }, { "Door_FR", new Vector3(0.83f, 0.56f, 0.76f) }, { "Boot", new Vector3(0f, 1.012f, -1.605f) }, { "Bonnet", new Vector3(0f, 0.935f, 0.78f) },
            };
            public override Vector3 Eye => new Vector3(-0.36f, 1.110f, -0.24f);
            public override Vector3 HeadLamp => new Vector3(0.55f, 0.635f, 2.03f);
            public override Vector3 TailLamp => new Vector3(0.64f, 0.850f, -2.27f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.475f, 0.276f, -2.350f), new Vector3(-0.385f, 0.276f, -2.356f), new Vector3(0.385f, 0.276f, -2.356f), new Vector3(0.475f, 0.276f, -2.350f) };

            protected override void Cuts()
            {
                Arches(0.022f);
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.720f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.738f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Intake, 1.7f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, lod == 2 ? -0.012f : -0.055f));
                Pane(FrontLine(Screen, -0.1f), 0.017f, "screen", UNDER); Pane(RearLine(BackGlass, -0.94f), 0.019f, "backglass", UNDER);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM);
                if (lod < 2) { Area(Sym(p => Mathf.Max(0.888f - p.y, 0.560f - p.x)), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.545f), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(SideLine(Gill, 0.5f), DARK, 0.002f, null, Paint, "gill", 0.010f, UNDER, new Vector3(-0.022f, 0, 0));
                Area(RearLine(CutOut, -1.90f), UNDER, 0.002f, null, Paint, "cutout", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.222f, Mathf.Max(Mathf.Abs(p.z) - 0.960f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.018f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 0.734f) - 0.015f, Mathf.Max(p.x - 0.62f, 0.82f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.540f, 1.74f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.612f, p.z + 1.74f), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                PipeHoles(0.041f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.590f)), "Boot", "lamp", "amber", "white", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.715f, 0.545f, (p.z - 0.76f) / 1.2f), Mathf.Max(0.762f - p.z - 0.16f * p.x * p.x, 0.578f - p.y + 0.0f)));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.424f, 0.620f), 0.044f, 0.018f, 0.032f); Reflector(new Vector2(0.612f, 0.640f), 0.050f, 0.018f, 0.034f); }
                // the pair of kidneys at the bonnet's front edge
                foreach (int sd in new[] { -1, 1 })
                {
                    var h = Hit(new Vector3(sd * 0.079f, 0.628f, 2.9f), Vector3.back); var n = Vector3.Slerp(Out(h), Vector3.forward, 0.5f); var q = Quaternion.LookRotation(n) * Quaternion.Euler(0, 0, sd * -6f); string on = lod == 0 ? "Bonnet" : "Body";
                    RoundBox(In(on), CHROME, h - n * 0.006f, new Vector3(0.146f, 0.088f, 0.028f), q, 0.42f, lod == 0 ? 48 : lod == 1 ? 14 : 10, lod == 0 ? 8 : 4); RoundBox(In(on), DARK, h - n * (lod == 2 ? -0.001f : 0.002f), new Vector3(0.128f, 0.070f, 0.024f), q, 0.42f, lod == 0 ? 48 : lod == 1 ? 14 : 10, lod == 0 ? 8 : 4);
                    if (lod == 0) for (int i = -4; i <= 4; i++) RoundBox(In(on), UNDER, h + n * 0.007f + q * new Vector3(i * 0.0128f, 0, 0), new Vector3(0.0040f, 0.064f - Mathf.Abs(i) * 0.002f, 0.010f), q, 0.3f, 8, 4);
                }
                if (lod < 2) foreach (float y in lod == 0 ? new[] { 0.282f, 0.314f, 0.346f, 0.378f } : new[] { 0.314f, 0.360f }) { var l = new List<Vector3>(); int n = lod == 0 ? 9 : 5; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * (0.555f - 0.6f * Mathf.Max(0f, Mathf.Abs(y - 0.33f) - 0.02f)), y, 0.032f)); Slat("Body", UNDER, l, 0.006f, 0.020f, Vector3.forward); }
                { var h = Hit(new Vector3(0, 0.735f, 2.9f), Vector3.back); RoundBadge("Bonnet", h, Out(h), 0.034f); } { var h = Hit(new Vector3(0, 0.900f, -2.9f), Vector3.forward); RoundBadge("Boot", h, Out(h), 0.034f); }
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) SidePatch(In("Body"), CHROME, GillBar, sd, 0.004f);
                Lip(0.190f, 0.700f, true, 0.020f, 0.026f, UNDER);
                NumberPlate(0.722f, 0.42f, 0.108f, 0.006f, "Boot"); Lip(0.990f, 0.660f, false, 0.012f, 0.016f, PAINT, "Boot");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.93f, -1.51f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.022f); DoorMirrors(new Vector2(0.480f, 0.955f), new Vector3(0.180f, 0.110f, 0.100f), PAINT, 0.040f, 0.62f);
                // aerodynamic mirrors stand on two arms
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { var foot = Hit(new Vector3(sd * 1.3f, 0.955f, 0.480f), Vector3.left * sd); foreach (float dy in new[] { -0.012f, 0.042f }) Pad(sd < 0 ? "Door_FL" : "Door_FR", PAINT, foot + new Vector3(sd * 0.030f, dy, 0.020f), new Vector3(0.120f, 0.016f, 0.058f), 0.5f, Quaternion.Euler(0, 0, sd * 5f), 14, 6); }
                Tailpipes(0.036f, new Vector3(0f, 0.280f, -2.08f), new Vector3(1.00f, 0.15f, 0.30f)); WiperPair(0.982f, 0.685f, (-0.57f, -0.02f, -0.46f), (-0.02f, 0.56f, 0.10f));
                if (lod == 2) SideStrip(TRIM, 0.080f, (-0.642f, 0.965f), (-0.620f, 1.125f), (-0.598f, 1.290f));
                var cabin = Here();
                if (lod == 0)
                {
                    StandardCabin(new CabinPlan { floor = 0.220f, seatX = 0.358f, seatY = 0.062f, seatZ = -0.08f, half = 0.765f, dashTop = 0.895f, dashFront = 0.34f, dashBack = 0.64f, bulkhead = 0.73f, scuttle = 0.935f, sill = 0.930f, doorFront = 0.72f, doorBack = -0.615f, roof = 1.318f, headerZ = 0.02f, benchZ = -0.94f, benchY = 0.20f, shelfY = 0.955f, shelfBack = -1.52f, archZ = -1.365f, benchHalf = 0.58f, rearSill = 0.90f, wheelR = 0.184f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 2 });
                    // warm-up lights: a row of small lamps round the rev counter
                    var tq = Quaternion.Euler(-14f, 0, 0); var c = new Vector3(-0.358f + 0.075f, 0.850f, 0.326f); for (int k = 0; k < 7; k++) { float a = Mathf.Lerp(70f, -40f, k / 6f) * Mathf.Deg2Rad; Pad("Body", k < 5 ? IND : TAIL, c + tq * new Vector3(Mathf.Cos(a) * 0.050f, Mathf.Sin(a) * 0.050f, -0.004f), new Vector3(0.0045f, 0.0045f, 0.003f), 0.5f, tq, 8, 4); }
                }
                else CabinFar(0.88f, 0.358f, 0.96f, -0.42f, 0.56f, -1.42f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // eighteen-inch alloy: five pairs of spokes. Second set: a size larger, ten slim spokes in pairs that meet at the rim
            static readonly Outline Wide = new Outline(0.072f, -0.024f, 0.010f, 0.196f, -0.080f, 0.016f, 0.211f, 0f, 0.21f, 0.196f, 0.080f, 0.016f, 0.072f, 0.024f, 0.010f), Slit = new Outline(0.088f, -0.0030f, 0.003f, 0.200f, -0.0150f, 0.006f, 0.206f, 0f, 0.21f, 0.200f, 0.0150f, 0.006f, 0.088f, 0.0030f, 0.003f);
            static readonly Outline Wide2 = new Outline(0.070f, -0.026f, 0.010f, 0.210f, -0.078f, 0.014f, 0.226f, 0f, 0.22f, 0.210f, 0.078f, 0.014f, 0.070f, 0.026f, 0.010f), Slit2 = new Outline(0.082f, -0.0030f, 0.003f, 0.212f, -0.0270f, 0.006f, 0.220f, 0f, 0.22f, 0.212f, 0.0270f, 0.006f, 0.082f, 0.0030f, 0.003f);
            static float Face6(float r, float w, float r1) => w * 0.72f - 0.026f * Field.Step(0.034f, 0.130f, r) + 0.016f * Field.Step(0.155f, 0.212f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 5, Face6, 0.165f, 0.033f, 0.010f, RIM, 0.009f, true, "", Slit);
            public override string SecondWheels => "19-inch double-spoke"; public override Color SecondWheelsColour => new Color(0.50f, 0.51f, 0.53f);
            public override Mesh SecondWheel(int lod, bool front) => SlottedWheel(lod, front, Wide2, 5, Face6, 0.165f, 0.033f, 0.010f, RIM, 0.009f, true, "b", Slit2, 0.731f);
        }
    }
}
