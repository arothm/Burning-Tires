using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C03: an upright four-door saloon with plain doors between swollen arches: slanted lamps with
        // dark insides, a mesh grille without a bar, a wide opening with the intercooler and an oval
        // duct on each side, a vented bonnet, a flat blade on two uprights near the edges of the boot.
        sealed class CarC03 : Coach
        {
            public CarC03(CarSpec s) : base(s)
            {
                Top = new Cv(2.25f, 0.690f, 2.17f, 0.756f, 2.08f, 0.808f, 2.01f, 0.836f, 1.6f, 0.905f, 1.2f, 0.956f, 0.89f, 0.988f, 0.6f, 0.976f, 0f, 0.968f, -0.8f, 0.978f, -1.2f, 1.020f, -1.40f, 1.054f, -1.7f, 1.056f, -2.17f, 1.044f, -2.32f, 1.032f);
                Roof = new Cv(0.6f, 1.212f, 0.26f, 1.415f, 0.08f, 1.442f, -0.15f, 1.4515f, -0.5f, 1.436f, -0.87f, 1.391f, -1.1f, 1.275f, -1.40f, 1.062f, -1.65f, 0.900f);
                Under = new Cv(2.25f, 0.195f, 1.7f, 0.155f, 1.2f, 0.146f, 0f, 0.144f, -1.2f, 0.146f, -1.7f, 0.195f, -2.26f, 0.275f);
                Plan = new Cv(2.25f, 0.775f, 1.8f, 0.838f, 1.31f, 0.852f, 0.6f, 0.842f, -0.6f, 0.843f, -1.31f, 0.852f, -1.8f, 0.840f, -2.27f, 0.785f);
                Front = new Cv(0.15f, 2.185f, 0.29f, 2.233f, 0.48f, 2.228f, 0.68f, 2.198f, 0.78f, 2.140f, 0.86f, 2.030f, 0.95f, 1.86f);
                Rear = new Cv(0.22f, 2.200f, 0.38f, 2.258f, 0.55f, 2.252f, 0.80f, 2.228f, 0.98f, 2.198f, 1.05f, 2.180f, 1.15f, 2.150f);
                GlassFoot = new Cv(0.95f, 0.712f, 0.4f, 0.742f, -0.4f, 0.745f, -1.0f, 0.724f, -1.5f, 0.672f, -1.9f, 0.615f); Waist = 0.985f; GlassLean = 0.34f; GlassBulge = 0.012f;
                LineY = 0.640f; UpBow = 0.36f; LowBow = 0.10f; LowTuck = 0.9f; ArchSwell = 0.033f; SwellWide = 0.105f; ArchR = 0.367f; NoseBow = 0.155f; TailBow = 0.120f; RoofCrown = 0.080f; BonnetCrown = 0.034f;
                KTop = 0.045f; KNose = 0.050f; KCorner = 0.140f; KTail = 0.032f; KTailCorner = 0.100f; KRoof = 0.062f; KPillar = 0.055f; KScreen = 0.045f; KWaist = 0.024f; KUnder = 0.040f;
                ScreenLow = new Vector2(0.89f, 0.992f); ScreenHigh = new Vector2(0.26f, 1.413f); ScreenBow = 0.15f; ScreenBulge = 0.008f;
            }
            protected override (int near, int mid, int far) Crisp => (56000, 20000, 3800); protected override float InnerDeep => 0.040f;
            // the small fins at the end of the roof belong to another version: an optional part, off
            static readonly bool RoofFins = false;

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline FrontGlass = new Outline(0.700f, 1.008f, 0.015f, 0.262f, 1.314f, 0.05f, 0.120f, 1.348f, 0.10f, -0.290f, 1.356f, 0.016f, -0.325f, 1.006f, 0.016f);
            static readonly Outline RearGlass = new Outline(-0.410f, 1.006f, 0.016f, -0.375f, 1.356f, 0.016f, -0.725f, 1.332f, 0.10f, -0.935f, 1.225f, 0.10f, -1.165f, 1.048f, 0.030f, -1.130f, 1.016f, 0.03f);
            static readonly Outline Pillar = new Outline(-0.313f, 0.994f, 0f, -0.422f, 0.994f, 0f, -0.387f, 1.368f, 0f, -0.278f, 1.368f, 0f);
            static readonly Outline Door = new Outline(0.755f, 0.300f, 0.04f, 0.790f, 0.65f, 0.4f, 0.745f, 0.990f, 0.03f, 0.275f, 1.336f, 0.06f, 0.120f, 1.370f, 0.10f, -0.315f, 1.378f, 0.015f, -0.367f, 0.990f, 0.3f, -0.377f, 0.75f, 0.3f, -0.367f, 0.300f, 0.04f);
            static readonly Outline DoorR = new Outline(-0.367f, 0.300f, 0.04f, -0.377f, 0.75f, 0.3f, -0.367f, 0.990f, 0.3f, -0.315f, 1.378f, 0.015f, -0.732f, 1.354f, 0.10f, -0.955f, 1.244f, 0.10f, -1.215f, 1.030f, 0.06f, -1.222f, 0.840f, 0.08f, -1.030f, 0.675f, 0.16f, -0.890f, 0.430f, 0.14f, -0.852f, 0.300f, 0.04f);
            static readonly Outline Handle = new Outline(-0.145f, 0.812f, 0.014f, -0.145f, 0.858f, 0.014f, -0.325f, 0.862f, 0.014f, -0.325f, 0.816f, 0.014f), HandleR = new Outline(-0.985f, 0.828f, 0.014f, -0.985f, 0.874f, 0.014f, -1.165f, 0.878f, 0.014f, -1.165f, 0.832f, 0.014f);
            static readonly Outline Fuel = new Outline(-1.500f, 0.800f, 0.025f, -1.630f, 0.800f, 0.025f, -1.630f, 0.915f, 0.025f, -1.500f, 0.915f, 0.025f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.478f, 0.640f, 0.014f, 0.780f, 0.664f, 0.05f, 0.98f, 0.720f, 0f, 0.98f, 0.880f, 0f, 0.780f, 0.822f, 0.07f, 0.520f, 0.742f, 0.018f), LampSide = new Outline(2.45f, 0.45f, 0f, 2.45f, 1.02f, 0f, 1.690f, 0.872f, 0.014f, 1.760f, 0.745f, 0.05f, 1.960f, 0.58f, 0f);
            static readonly Outline Grille = new Outline(-0.5f, 0.622f, 0f, 0.385f, 0.622f, 0.022f, 0.432f, 0.690f, 0.025f, 0.418f, 0.742f, 0.018f, -0.5f, 0.752f, 0f);
            static readonly Outline Opening = new Outline(-0.5f, 0.262f, 0f, 0.430f, 0.262f, 0.030f, 0.482f, 0.390f, 0.05f, 0.440f, 0.512f, 0.030f, -0.5f, 0.520f, 0f);
            static readonly Outline Duct = new Outline(0.555f, 0.372f, 0.036f, 0.672f, 0.380f, 0.036f, 0.672f, 0.462f, 0.036f, 0.555f, 0.452f, 0.036f);
            static readonly Outline Screen = new Outline(-0.5f, 1.016f, 0f, 0.36f, 1.010f, 1f, 0.684f, 0.988f, 0.028f, 0.572f, 1.352f, 0.042f, 0.30f, 1.374f, 1f, -0.5f, 1.380f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.084f, 0f, 0.615f, 1.084f, 0.035f, 0.548f, 1.350f, 0.045f, -0.5f, 1.368f, 0f);
            static readonly Outline Tails = new Outline(0.452f, 0.802f, 0.014f, 0.620f, 0.775f, 0.05f, 0.98f, 0.775f, 0f, 0.98f, 0.962f, 0f, 0.620f, 0.952f, 0.05f, 0.482f, 0.930f, 0.014f), TailSide = new Outline(-2.45f, 0.60f, 0f, -2.020f, 0.70f, 0f, -1.905f, 0.860f, 0.02f, -1.950f, 0.965f, 0.02f, -2.45f, 1.02f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.640f, 0f, 0.400f, 0.640f, 0.040f, 0.425f, 0.800f, 0.02f, 0.455f, 0.948f, 0.015f, 0.700f, 0.970f, 0.02f, 0.690f, 1.45f, 0f, -0.5f, 1.45f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.400f, 0.10f, 0f, 0.360f, 0.385f, 0.03f, -0.5f, 0.392f, 0f);
            // from above (x, z)
            static readonly Outline Vent = new Outline(-0.225f, 1.300f, 0.030f, 0.225f, 1.300f, 0.030f, 0.255f, 1.455f, 0.030f, -0.255f, 1.455f, 0.030f), Scoop = new Outline(0.300f, 1.560f, 0.016f, 0.415f, 1.560f, 0.016f, 0.385f, 1.690f, 0.016f, 0.325f, 1.690f, 0.016f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.23f, 0.29f), new Vector2(2.19f, 0.68f), new Vector2(2.01f, 0.84f), new Vector2(0.89f, 0.99f), new Vector2(0.26f, 1.41f), new Vector2(-0.15f, 1.45f), new Vector2(-0.87f, 1.39f), new Vector2(-1.40f, 1.07f), new Vector2(-2.17f, 1.04f), new Vector2(-2.26f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.91f, 0.12f, -2.28f), new Vector3(0.91f, 1.47f, 2.26f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.83f, 0.60f, 0.76f) }, { "Door_FR", new Vector3(0.83f, 0.60f, 0.76f) }, { "Door_RL", new Vector3(-0.83f, 0.60f, -0.375f) }, { "Door_RR", new Vector3(0.83f, 0.60f, -0.375f) }, { "Boot", new Vector3(0f, 1.048f, -1.475f) }, { "Bonnet", new Vector3(0f, 0.975f, 0.96f) },
            };
            public override Vector3 Eye => new Vector3(0.36f, 1.165f, -0.18f);
            public override Vector3 HeadLamp => new Vector3(0.66f, 0.715f, 2.05f);
            public override Vector3 TailLamp => new Vector3(0.64f, 0.868f, -2.15f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.505f, 0.292f, -2.262f) };

            protected override void Cuts()
            {
                Arches(0.024f);
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.052f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.765f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.772f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.8f), DARK, 0.002f, null, Paint, "grille", 0.014f, UNDER, new Vector3(0, 0, -0.040f)); Area(FrontLine(Opening, 1.8f), DARK, 0.002f, null, Paint, "opening", 0.016f, UNDER, new Vector3(0, 0, -0.075f)); Area(FrontLine(Duct, 1.7f), DARK, 0.002f, null, Paint, "duct", 0.012f, UNDER, new Vector3(0, 0, -0.040f));
                Func<Vector3, float> vent = p => Mathf.Max(Vent.D(p.x, p.z), 0.7f - p.y), scoop = p => Mathf.Max(Scoop.D(p.x, p.z), 0.7f - p.y); Area(vent, DARK, 0.002f, null, Paint, "vent", 0.012f, UNDER, new Vector3(0, -0.028f, 0)); if (lod < 2) Area(scoop, DARK, 0.002f, null, Paint, "vent", 0.008f, UNDER, new Vector3(0, -0.020f, 0));
                Pane(FrontLine(Screen, 0.05f), 0.018f, "screen", UNDER); Pane(RearLine(BackGlass, -0.90f), 0.020f, "backglass", UNDER);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM);
                if (lod < 2)
                {
                    Area(Sym(p => Mathf.Max(0.735f - p.x, p.y - 0.832f)), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM);
                    foreach (var (x, y, r, sub) in new[] { (0.688f, 0.872f, 0.058f, TAIL), (0.550f, 0.866f, 0.046f, REV) }) { var ring = Round(new Vector2(x, y), r, true); Area(ring, CHROME, 0f, null, q => q.tag == "lamp" || q.tag == "amber", "ring", 0.004f, TRIM); Area(In(ring, 0.007f), sub, 0f, null, Tag("ring"), "eye", 0.004f, TRIM); }
                }
                SidePanes(new[] { FrontGlass, RearGlass }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.85f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.228f, Mathf.Max(Mathf.Abs(p.z) - 0.905f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.018f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.15f * p.x * p.x - 0.924f) - 0.016f, Mathf.Max(p.x - 0.64f, 0.85f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.610f, 1.69f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.622f, p.z + 1.69f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) { Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); Area(SideLine(HandleR, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                PipeHoles(0.060f); FuelFlap(Fuel, -1); DoorPair(Door); DoorPair(DoorR, "R");
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.460f)), "Boot", "lamp", "amber", "ring", "eye", "backglass");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.725f, 0.560f, (p.z - 0.95f) / 1.10f), Mathf.Max(0.955f - p.z - 0.15f * p.x * p.x, 0.768f - p.y))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("intercooler", () => GenAssets.Lit("Car_Intercooler", new Color(0.62f, 0.63f, 0.645f), TextureGen.PaintDetail(), 4f, 0.92f, 0.52f, 0.25f));
                m[CLOTH] = Shared("clothdark", () => GenAssets.Lit("Car_ClothDark", new Color(0.075f, 0.078f, 0.085f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.75f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.578f, 0.692f), 0.031f, 0.018f, 0.030f); Reflector(new Vector2(0.692f, 0.738f), 0.036f, 0.018f, 0.030f); }
                // mesh in the upper grille
                if (lod == 0)
                {
                    var mb = In("Body"); float Half(float y) => y < 0.690f ? Lerp(0.385f, 0.430f, (y - 0.622f) / 0.068f) : 0.418f;
                    for (int dir = -1; dir <= 1; dir += 2) for (float x0 = -0.56f; x0 <= 0.56f; x0 += 0.028f) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) { float y = Mathf.Lerp(0.628f, 0.744f, k / 4f), x = x0 + dir * (y - 0.686f) * 1.1f; if (Mathf.Abs(x) < Half(y) - 0.006f) l.Add(On(x, y, 0.026f)); } if (l.Count > 1) mb.Tube(UNDER, l, 0.0026f, 3, 1); }
                }
                else if (lod == 1) foreach (float y in new[] { 0.655f, 0.687f, 0.718f }) { var l = new List<Vector3>(); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * 0.385f, y, 0.022f)); Slat("Body", UNDER, l, 0.006f, 0.012f, Vector3.forward); }
                // the intercooler behind the lower opening
                {
                    var mb = In("Body"); float zi = 2.166f + (lod == 2 ? 0.022f : 0f); mb.Box(ACCENT, new Vector3(0, 0.385f, zi), new Vector3(0.80f, 0.190f, 0.03f), 3f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Pad("Body", ACCENT, new Vector3(sd * 0.395f, 0.385f, zi + 0.012f), new Vector3(0.055f, 0.195f, 0.050f), 0.4f);
                    int rows = lod == 0 ? 7 : lod == 1 ? 4 : 0; for (int i = 0; i < rows; i++) mb.Box(DARK, new Vector3(0, Mathf.Lerp(0.308f, 0.462f, i / (rows - 1f)), zi + 0.016f), new Vector3(0.71f, 0.009f, 0.006f), 1f);
                    if (lod == 0) for (int i = -20; i <= 20; i++) mb.Box(ACCENT, new Vector3(i * 0.0174f, 0.385f, zi + 0.0165f), new Vector3(0.0022f, 0.170f, 0.005f), 1f);
                }
                // slats over the bonnet's vent, open to the back
                if (lod < 2) for (int i = 0; i < (lod == 0 ? 5 : 3); i++) { float z = Mathf.Lerp(1.325f, 1.430f, i / (lod == 0 ? 4f : 2f)), half = Lerp(0.218f, 0.238f, (z - 1.3f) / 0.155f); var l = new List<Vector3>(); for (int k = -3; k <= 3; k++) { var h = Hit(new Vector3(k / 3f * half, 1.6f, z), Vector3.down); l.Add(h + Vector3.down * 0.006f); } Slat("Bonnet", PAINT, l, 0.005f, 0.026f, new Vector3(0, 0.42f, -0.90f).normalized); }
                { var h = Hit(Whole, new Vector3(0, 0.688f, 2.9f), Vector3.back); Badge("Body", h + Vector3.back * 0.006f, Out(h), new Vector2(0.075f, 0.062f), 0.6f, Vector3.up); } { var h = Hit(new Vector3(0, 0.930f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.066f, 0.054f), 0.6f, Vector3.up); }
                Lip(0.208f, 0.720f, true, 0.022f, 0.030f, UNDER);
                if (lod < 2) foreach (float x in new[] { -0.27f, -0.09f, 0.09f, 0.27f }) Pad("Body", UNDER, new Vector3(x, 0.310f, -2.215f), new Vector3(0.012f, 0.130f, 0.105f), 0.2f, null, 10, 6);
                NumberPlate(0.735f, 0.40f, 0.112f, 0.006f, "Boot");
                // the tall wing: a flat blade on uprights near the edges of the boot
                foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.600f, 1.175f, -2.030f), new Vector3(0.034f, 0.285f, 0.165f), 0.32f, Quaternion.Euler(-10f, 0, 0), 18, 8);
                Pad("Boot", PAINT, new Vector3(0, 1.318f, -2.060f), new Vector3(1.340f, 0.026f, 0.210f), 0.42f, Quaternion.Euler(-5f, 0, 0), 28, 8); foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.670f, 1.304f, -2.062f), new Vector3(0.016f, 0.095f, 0.225f), 0.3f, Quaternion.Euler(-5f, 0, 0), 16, 6);
                if (RoofFins) foreach (float x in new[] { -0.42f, -0.25f, -0.085f, 0.085f, 0.25f, 0.42f }) { var h = Hit(new Vector3(x, 1.8f, -0.80f), Vector3.down); Pad("Body", PAINT, h + new Vector3(0, 0.018f, 0), new Vector3(0.010f, 0.050f, 0.110f), 0.4f, null, 12, 6); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.975f, -1.36f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.024f); Handles(HandleR, PAINT, "R", 0.024f); DoorMirrors(new Vector2(0.590f, 1.000f), new Vector3(0.190f, 0.125f, 0.095f), PAINT, 0.028f, 0.50f);
                Tailpipes(0.055f, new Vector3(0.42f, 0.285f, -1.95f), new Vector3(0.42f, 0.15f, 0.30f)); WiperPair(1.020f, 0.875f, (-0.02f, -0.58f, -0.10f), (0.58f, 0.02f, 0.46f));
                if (lod == 2) { stripOut = 0.016f; SideStrip(TRIM, 0.090f, (-0.367f, 1.004f), (-0.350f, 1.180f), (-0.333f, 1.358f)); stripOut = 0.008f; }
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, floor = 0.250f, seatX = 0.360f, seatY = 0.095f, seatZ = -0.02f, half = 0.770f, tall = 1.05f, dashTop = 0.930f, dashFront = 0.40f, dashBack = 0.74f, bulkhead = 0.84f, scuttle = 0.982f, sill = 0.965f, doorFront = 0.745f, doorBack = -0.355f, roof = 1.395f, headerZ = 0.13f, benchZ = -0.86f, benchY = 0.24f, shelfY = 1.000f, shelfBack = -1.36f, archZ = -1.31f, benchHalf = 0.60f, rearBack = -0.90f, rearSill = 0.945f, wheelR = 0.186f, spokes = new[] { 0f, 180f, 270f }, winder = false });
                else CabinFar(0.92f, 0.360f, 1.01f, -0.36f, 0.72f, -1.30f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // seventeen-inch multi-spoke alloy: twelve slim straight spokes
            static readonly Outline Window = new Outline(0.070f, -0.0110f, 0.007f, 0.186f, -0.0385f, 0.012f, 0.197f, 0f, 0.20f, 0.186f, 0.0385f, 0.012f, 0.070f, 0.0110f, 0.007f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 12, (r, w, r1) => w * 0.72f - 0.024f * Field.Step(0.034f, 0.120f, r) + 0.014f * Field.Step(0.150f, 0.198f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.150f, 0.032f, 0.010f, RIM, 0.009f, true);
        }
    }
}
