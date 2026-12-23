using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C04: a compact four-door saloon with a tall cabin and a short boot, plain and slightly soft:
        // large lamps with a drooping lower edge, a grille in three parts, a very large open scoop on
        // the bonnet, round covers in the bumper's side pockets, windows without frames, a tall wing.
        sealed class CarC04 : Coach
        {
            public CarC04(CarSpec s) : base(s)
            {
                Top = new Cv(2.22f, 0.690f, 2.13f, 0.758f, 2.03f, 0.806f, 1.93f, 0.838f, 1.6f, 0.896f, 1.2f, 0.950f, 0.87f, 0.988f, 0.6f, 0.978f, 0f, 0.970f, -0.8f, 0.980f, -1.15f, 1.020f, -1.38f, 1.056f, -1.7f, 1.056f, -2.13f, 1.045f, -2.3f, 1.032f);
                Roof = new Cv(0.55f, 1.215f, 0.25f, 1.405f, 0.08f, 1.432f, -0.14f, 1.4415f, -0.5f, 1.424f, -0.80f, 1.381f, -1.05f, 1.272f, -1.38f, 1.060f, -1.6f, 0.915f);
                Under = new Cv(2.22f, 0.190f, 1.7f, 0.155f, 1.2f, 0.146f, 0f, 0.144f, -1.2f, 0.146f, -1.7f, 0.195f, -2.22f, 0.275f);
                Plan = new Cv(2.22f, 0.755f, 1.8f, 0.818f, 1.26f, 0.836f, 0.6f, 0.830f, -0.6f, 0.831f, -1.26f, 0.837f, -1.8f, 0.824f, -2.24f, 0.765f);
                Front = new Cv(0.15f, 2.155f, 0.29f, 2.200f, 0.48f, 2.194f, 0.69f, 2.160f, 0.78f, 2.108f, 0.86f, 2.000f, 0.95f, 1.83f);
                Rear = new Cv(0.22f, 2.160f, 0.37f, 2.216f, 0.55f, 2.211f, 0.80f, 2.188f, 0.98f, 2.158f, 1.05f, 2.140f, 1.15f, 2.110f);
                GlassFoot = new Cv(0.95f, 0.700f, 0.4f, 0.730f, -0.4f, 0.733f, -1.0f, 0.712f, -1.5f, 0.655f, -1.9f, 0.600f); Waist = 0.985f; GlassLean = 0.36f; GlassBulge = 0.012f;
                LineY = 0.640f; UpBow = 0.40f; LowBow = 0.12f; LowTuck = 0.9f; ArchSwell = 0.034f; SwellWide = 0.110f; ArchR = 0.360f; NoseBow = 0.175f; TailBow = 0.130f; RoofCrown = 0.085f; BonnetCrown = 0.036f;
                KTop = 0.052f; KNose = 0.055f; KCorner = 0.150f; KTail = 0.035f; KTailCorner = 0.110f; KRoof = 0.066f; KPillar = 0.058f; KScreen = 0.046f; KWaist = 0.028f; KUnder = 0.040f;
                ScreenLow = new Vector2(0.87f, 0.992f); ScreenHigh = new Vector2(0.25f, 1.403f); ScreenBow = 0.16f; ScreenBulge = 0.008f;
            }
            protected override (int near, int mid, int far) Crisp => (51500, 19600, 3700); protected override float InnerDeep => 0.040f;

            // the scoop: a hood that stays almost level while the bonnet falls away in front of it
            static readonly Cv ScoopTop = new Cv(1.45f, 1.010f, 1.25f, 1.020f, 1.05f, 1.014f, 0.92f, 0.990f, 0.80f, 0.950f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax > 0.42f || y < 0.80f || y > 1.10f || z < 0.75f || z > 1.6f) return d;
                float side = ax - 0.245f - 0.030f * Mathf.Clamp01((z - 1.0f) / 0.4f) + 0.25f * Mathf.Max(0f, y - 0.93f), top = y - ScoopTop[z] + 0.12f * ax * ax, front = z - 1.420f + 0.30f * (y - 0.93f);
                return Field.Min(d, Field.Max(Field.Max(side, top, 0.045f), front, 0.018f), 0.016f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline FrontGlass = new Outline(0.685f, 1.008f, 0.015f, 0.250f, 1.306f, 0.05f, 0.110f, 1.342f, 0.10f, -0.285f, 1.350f, 0.016f, -0.320f, 1.006f, 0.016f);
            static readonly Outline RearGlass = new Outline(-0.372f, 1.006f, 0.016f, -0.337f, 1.350f, 0.016f, -0.675f, 1.326f, 0.10f, -0.880f, 1.222f, 0.10f, -1.110f, 1.050f, 0.030f, -1.080f, 1.018f, 0.03f);
            static readonly Outline Pillar = new Outline(-0.300f, 0.994f, 0f, -0.392f, 0.994f, 0f, -0.357f, 1.362f, 0f, -0.265f, 1.362f, 0f);
            // the doors end at the black edge of their glass
            static readonly Outline Door = new Outline(0.735f, 0.300f, 0.04f, 0.770f, 0.65f, 0.4f, 0.712f, 1.002f, 0.02f, 0.255f, 1.314f, 0.05f, 0.110f, 1.349f, 0.10f, -0.311f, 1.357f, 0.004f, -0.346f, 1.000f, 0.3f, -0.356f, 0.75f, 0.3f, -0.346f, 0.300f, 0.04f);
            static readonly Outline DoorR = new Outline(-0.346f, 0.300f, 0.04f, -0.356f, 0.75f, 0.3f, -0.346f, 1.000f, 0.3f, -0.311f, 1.357f, 0.004f, -0.678f, 1.333f, 0.10f, -0.886f, 1.228f, 0.10f, -1.122f, 1.046f, 0.03f, -1.165f, 0.940f, 0.05f, -1.155f, 0.820f, 0.08f, -0.980f, 0.660f, 0.16f, -0.850f, 0.430f, 0.14f, -0.815f, 0.300f, 0.04f);
            static readonly Outline Handle = new Outline(-0.130f, 0.818f, 0.016f, -0.130f, 0.864f, 0.016f, -0.305f, 0.868f, 0.016f, -0.305f, 0.822f, 0.016f), HandleR = new Outline(-0.935f, 0.834f, 0.016f, -0.935f, 0.880f, 0.016f, -1.110f, 0.884f, 0.016f, -1.110f, 0.838f, 0.016f);
            static readonly Outline Fuel = new Outline(-1.440f, 0.800f, 0.03f, -1.570f, 0.800f, 0.03f, -1.570f, 0.915f, 0.03f, -1.440f, 0.915f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.462f, 0.660f, 0.035f, 0.560f, 0.600f, 0.08f, 0.700f, 0.606f, 0.09f, 0.98f, 0.700f, 0f, 0.98f, 0.880f, 0f, 0.780f, 0.835f, 0.09f, 0.505f, 0.772f, 0.030f), LampSide = new Outline(2.45f, 0.45f, 0f, 2.45f, 1.02f, 0f, 1.720f, 0.868f, 0.03f, 1.770f, 0.735f, 0.07f, 1.950f, 0.56f, 0f);
            static readonly Outline Mid = new Outline(-0.5f, 0.632f, 0f, 0.118f, 0.632f, 0.016f, 0.140f, 0.765f, 0.018f, -0.5f, 0.775f, 0f), Wing = new Outline(0.160f, 0.650f, 0.014f, 0.395f, 0.655f, 0.030f, 0.440f, 0.735f, 0.030f, 0.180f, 0.752f, 0.014f);
            static readonly Outline Intake = new Outline(-0.5f, 0.268f, 0f, 0.420f, 0.268f, 0.040f, 0.470f, 0.385f, 0.05f, 0.425f, 0.500f, 0.040f, -0.5f, 0.508f, 0f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.942f, 0f, 0.222f, 0.942f, 0.016f, 0.212f, 0.992f, 0.016f, -0.5f, 0.997f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 1.016f, 0f, 0.36f, 1.010f, 1f, 0.672f, 0.988f, 0.028f, 0.555f, 1.342f, 0.045f, 0.30f, 1.364f, 1f, -0.5f, 1.370f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.086f, 0f, 0.600f, 1.086f, 0.040f, 0.530f, 1.338f, 0.050f, -0.5f, 1.356f, 0f);
            static readonly Outline Tails = new Outline(0.470f, 0.790f, 0.030f, 0.640f, 0.768f, 0.05f, 0.98f, 0.768f, 0f, 0.98f, 0.965f, 0f, 0.640f, 0.955f, 0.05f, 0.500f, 0.930f, 0.030f), TailSide = new Outline(-2.45f, 0.60f, 0f, -1.985f, 0.70f, 0f, -1.860f, 0.870f, 0.03f, -1.910f, 0.965f, 0.03f, -2.45f, 1.02f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.655f, 0f, 0.395f, 0.655f, 0.050f, 0.425f, 0.800f, 0.02f, 0.462f, 0.950f, 0.015f, 0.680f, 0.970f, 0.02f, 0.670f, 1.45f, 0f, -0.5f, 1.45f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.20f, 0.29f), new Vector2(2.15f, 0.69f), new Vector2(1.93f, 0.84f), new Vector2(0.87f, 0.99f), new Vector2(0.25f, 1.40f), new Vector2(-0.14f, 1.44f), new Vector2(-0.80f, 1.38f), new Vector2(-1.38f, 1.07f), new Vector2(-2.13f, 1.04f), new Vector2(-2.22f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.90f, 0.12f, -2.24f), new Vector3(0.90f, 1.46f, 2.23f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.81f, 0.60f, 0.74f) }, { "Door_FR", new Vector3(0.81f, 0.60f, 0.74f) }, { "Door_RL", new Vector3(-0.81f, 0.60f, -0.355f) }, { "Door_RR", new Vector3(0.81f, 0.60f, -0.355f) }, { "Boot", new Vector3(0f, 1.048f, -1.450f) }, { "Bonnet", new Vector3(0f, 0.975f, 0.94f) },
            };
            public override Vector3 Eye => new Vector3(-0.35f, 1.160f, -0.18f);
            public override Vector3 HeadLamp => new Vector3(0.62f, 0.705f, 2.02f);
            public override Vector3 TailLamp => new Vector3(0.63f, 0.865f, -2.11f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.480f, 0.292f, -2.222f) };

            protected override void Cuts()
            {
                Arches(0.024f);
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.052f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.750f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.758f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Mid, 1.8f), DARK, 0.002f, null, Paint, "grille", 0.014f, UNDER, new Vector3(0, 0, -0.036f)); Area(FrontLine(Wing, 1.8f), DARK, 0.002f, null, Paint, "grille", 0.014f, UNDER, new Vector3(0, 0, -0.036f));
                Area(FrontLine(Intake, 1.8f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, -0.060f)); Area(Round(new Vector2(0.590f, 0.392f), 0.082f), DARK, 0.002f, null, Paint, "pocket", 0.014f, UNDER, new Vector3(0, 0, -0.034f));
                Area(Sym(p => Mathf.Max(Mouth.D(p.x, p.y), 1.340f - p.z)), DARK, 0.002f, null, Paint, "scoop", 0.018f, PAINT, new Vector3(0, -0.006f, -0.130f));
                var glassline = FrontLine(Screen, 0.05f); Pane(p => Mathf.Max(glassline(p), p.z - 0.98f), 0.018f, "screen", UNDER); Pane(RearLine(BackGlass, -0.86f), 0.020f, "backglass", UNDER);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM);
                if (lod < 2) { Area(Sym(p => p.y - 0.828f), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.605f), REV, 0f, null, Tag("amber"), "white", 0.006f, TRIM); }
                SidePanes(new[] { FrontGlass, RearGlass }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                var skirt = Sym(p => Mathf.Max(p.y - 0.222f, Mathf.Max(Mathf.Abs(p.z) - 0.870f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.013f), Paint, "skirt", 0.017f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 0.904f) - 0.016f, Mathf.Max(p.x - 0.63f, 0.85f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.585f, 1.64f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.625f, p.z + 1.64f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) { Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); Area(SideLine(HandleR, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                PipeHoles(0.056f); FuelFlap(Fuel, 1); DoorPair(Door); DoorPair(DoorR, "R");
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.435f)), "Boot", "lamp", "amber", "white", "backglass");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.710f, 0.535f, (p.z - 0.93f) / 1.08f), Mathf.Max(0.935f - p.z - 0.16f * p.x * p.x, 0.790f - p.y))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "scoop"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[CLOTH] = Shared("suedeblue", () => GenAssets.Lit("Car_SuedeBlue", new Color(0.075f, 0.125f, 0.30f), TextureGen.Fabric(), 9f, 0f, 0.30f, 0.8f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimgold", () => GenAssets.Lit("Car_RimGold", new Color(0.62f, 0.45f, 0.17f), TextureGen.PaintDetail(), 2f, 0.92f, 0.60f, 0.15f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.556f, 0.690f), 0.037f, 0.018f, 0.030f); Reflector(new Vector2(0.672f, 0.728f), 0.044f, 0.018f, 0.032f); }
                if (lod < 2) foreach (float y in lod == 0 ? new[] { 0.655f, 0.677f, 0.699f, 0.721f, 0.743f } : new[] { 0.677f, 0.715f })
                {
                    var l = new List<Vector3>(); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * 0.112f, y, 0.018f)); Slat("Body", UNDER, l, 0.005f, 0.014f, Vector3.forward);
                    if (y > 0.665f && y < 0.735f) foreach (int sd in new[] { -1, 1 }) { l = new List<Vector3>(); for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.180f, 0.400f, k / 5f), y, 0.018f)); Slat("Body", UNDER, l, 0.005f, 0.014f, Vector3.forward); }
                }
                if (lod < 2) foreach (float y in lod == 0 ? new[] { 0.305f, 0.345f, 0.385f, 0.425f, 0.465f } : new[] { 0.345f, 0.425f }) { float half = 0.395f - 0.35f * Mathf.Max(0f, Mathf.Abs(y - 0.385f) - 0.04f); var l = new List<Vector3>(); for (int k = -6; k <= 6; k++) l.Add(On(k / 6f * half, y, 0.030f)); Slat("Body", UNDER, l, 0.006f, 0.018f, Vector3.forward); }
                foreach (int sd in new[] { -1, 1 }) { var h = Hit(new Vector3(sd * 0.590f, 0.392f, 2.9f), Vector3.back); Dish("Body", PAINT, h - Out(h) * 0.020f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.6f)), new[] { (0.062f, -0.004f), (0.061f, 0.004f), (0.052f, 0.010f), (0.030f, 0.014f), (0f, 0.0155f) }, lod == 0 ? 32 : lod == 1 ? 14 : 8, _ => CLEAN); }
                // two webs stand in the scoop's mouth
                if (lod == 0) foreach (float x in new[] { -0.075f, 0.075f }) Pad("Bonnet", UNDER, new Vector3(x, 0.962f, 1.355f), new Vector3(0.007f, 0.062f, 0.060f), 0.2f, null, 10, 6);
                { var h = Hit(Whole, new Vector3(0, 0.702f, 2.9f), Vector3.back); Badge("Body", h + Vector3.back * 0.006f, Out(h), new Vector2(0.092f, 0.052f), 0.9f, Vector3.up); } { var h = Hit(new Vector3(0, 0.930f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.080f, 0.045f), 0.9f, Vector3.up); }
                Lip(0.205f, 0.690f, true, 0.018f, 0.028f, UNDER);
                NumberPlate(0.745f, 0.40f, 0.112f, 0.006f, "Boot");
                // the very tall wing, with the third brake light in the middle of its blade
                foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.520f, 1.195f, -1.990f), new Vector3(0.036f, 0.325f, 0.165f), 0.36f, Quaternion.Euler(-12f, 0, 0), 18, 8);
                Pad("Boot", PAINT, new Vector3(0, 1.358f, -2.030f), new Vector3(1.300f, 0.030f, 0.205f), 0.45f, Quaternion.Euler(-5f, 0, 0), 28, 8); foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.648f, 1.344f, -2.030f), new Vector3(0.018f, 0.085f, 0.215f), 0.4f, Quaternion.Euler(-5f, 0, 0), 16, 6);
                if (lod < 2) Pad("Boot", TAIL, new Vector3(0, 1.349f, -2.131f), new Vector3(0.260f, 0.014f, 0.012f), 0.3f, Quaternion.Euler(-5f, 0, 0), 16, 6);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.975f, -1.34f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.024f); Handles(HandleR, PAINT, "R", 0.024f); DoorMirrors(new Vector2(0.575f, 1.000f), new Vector3(0.185f, 0.125f, 0.100f), PAINT, 0.028f, 0.65f);
                Tailpipes(0.052f, new Vector3(0.40f, 0.285f, -1.92f), new Vector3(0.40f, 0.15f, 0.30f)); WiperPair(1.020f, 0.855f, (-0.56f, -0.02f, -0.46f), (-0.02f, 0.56f, 0.10f));
                if (lod == 2) { stripOut = 0.016f; SideStrip(TRIM, 0.075f, (-0.346f, 1.004f), (-0.329f, 1.180f), (-0.313f, 1.352f)); stripOut = 0.008f; }
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { cloth = CLOTH, floor = 0.250f, seatX = 0.352f, seatY = 0.095f, seatZ = -0.02f, half = 0.752f, tall = 1.05f, dashTop = 0.930f, dashFront = 0.40f, dashBack = 0.73f, bulkhead = 0.82f, scuttle = 0.982f, sill = 0.965f, doorFront = 0.725f, doorBack = -0.335f, roof = 1.386f, headerZ = 0.12f, benchZ = -0.82f, benchY = 0.24f, shelfY = 1.000f, shelfBack = -1.33f, archZ = -1.26f, benchHalf = 0.59f, rearBack = -0.86f, rearSill = 0.945f, wheelR = 0.186f, spokes = new[] { 0f, 180f, 270f }, winder = false });
                else CabinFar(0.92f, 0.352f, 1.01f, -0.36f, 0.70f, -1.26f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // seventeen-inch gold mesh: a ring of diamonds inside a ring of triangles
            static readonly Outline Outer = new Outline(0.144f, -0.0034f, 0.003f, 0.195f, -0.0385f, 0.007f, 0.200f, 0f, 0.20f, 0.195f, 0.0385f, 0.007f, 0.144f, 0.0034f, 0.003f), Inner = new Outline(0.072f, 0f, 0.004f, 0.126f, -0.0235f, 0.007f, 0.178f, 0f, 0.004f, 0.126f, 0.0235f, 0.007f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Outer, 12, (r, w, r1) => w * 0.72f - 0.024f * Field.Step(0.032f, 0.130f, r) + 0.012f * Field.Step(0.150f, 0.200f, r) + 0.006f * Field.Step(r1 - 0.010f, r1, r), 0.150f, 0.032f, 0.010f, RIM, 0.009f, true, "", Inner);
        }
    }
}
