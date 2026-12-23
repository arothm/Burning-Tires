using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C02: a square-edged two-door coupe with a tall cabin and a short nose: flares with a flattened
        // upper edge round flat doors, frowning lamps, a huge lower opening with the intercooler in it,
        // a dark splitter, four round tail lamps and a tall wing with an adjustable dark blade.
        sealed class CarC02 : Coach
        {
            public CarC02(CarSpec s) : base(s)
            {
                Top = new Cv(2.25f, 0.640f, 2.17f, 0.700f, 2.08f, 0.756f, 1.98f, 0.790f, 1.6f, 0.848f, 1.1f, 0.906f, 0.69f, 0.948f, 0.4f, 0.940f, 0f, 0.936f, -0.8f, 0.948f, -1.2f, 0.985f, -1.47f, 1.018f, -1.8f, 1.024f, -2.3f, 1.014f, -2.45f, 1.000f);
                Roof = new Cv(0.4f, 1.150f, 0.10f, 1.325f, -0.08f, 1.352f, -0.27f, 1.3615f, -0.6f, 1.347f, -0.87f, 1.312f, -1.1f, 1.216f, -1.47f, 1.022f, -1.7f, 0.890f);
                Under = new Cv(2.25f, 0.172f, 1.7f, 0.142f, 1.2f, 0.134f, 0f, 0.132f, -1.2f, 0.136f, -1.8f, 0.190f, -2.4f, 0.285f);
                Plan = new Cv(2.25f, 0.795f, 1.8f, 0.842f, 1.33f, 0.852f, 0.6f, 0.848f, -0.6f, 0.850f, -1.33f, 0.856f, -1.9f, 0.842f, -2.4f, 0.800f);
                Front = new Cv(0.15f, 2.175f, 0.27f, 2.213f, 0.45f, 2.207f, 0.63f, 2.176f, 0.73f, 2.120f, 0.80f, 2.020f, 0.88f, 1.880f);
                Rear = new Cv(0.22f, 2.330f, 0.38f, 2.389f, 0.55f, 2.382f, 0.75f, 2.358f, 0.92f, 2.330f, 1.01f, 2.312f, 1.10f, 2.290f);
                GlassFoot = new Cv(0.75f, 0.700f, 0.3f, 0.728f, -0.5f, 0.730f, -1.0f, 0.706f, -1.5f, 0.655f, -1.9f, 0.600f); Waist = 0.945f; GlassLean = 0.38f; GlassBulge = 0.010f;
                LineY = 0.790f; LineLean = 0.27f; LineK = 0.012f; SideLean = 0.030f; TuckY = 0.45f; Tuck = 0.18f; ArchR = 0.372f; NoseBow = 0.115f; TailBow = 0.095f; RoofCrown = 0.085f; BonnetCrown = 0.030f;
                KTop = 0.040f; KNose = 0.040f; KCorner = 0.105f; KTail = 0.030f; KTailCorner = 0.080f; KRoof = 0.060f; KPillar = 0.050f; KScreen = 0.042f; KWaist = 0.022f; KUnder = 0.035f;
                ScreenLow = new Vector2(0.69f, 0.950f); ScreenHigh = new Vector2(0.10f, 1.322f); ScreenBow = 0.15f; ScreenBulge = 0.007f;
            }
            protected override (int near, int mid, int far) Crisp => (62000, 20000, 3560); protected override float InnerDeep => 0.040f;

            // flares (z from the wheel, y): firm edges, flat on top, running out into the panels
            static readonly Outline Flare = new Outline(-0.575f, 0.05f, 0f, -0.505f, 0.480f, 0.07f, -0.350f, 0.748f, 0.06f, 0.350f, 0.748f, 0.06f, 0.505f, 0.480f, 0.07f, 0.575f, 0.05f, 0f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.6f || y > 0.88f) return d;
                float box = 9f; foreach (float za in new[] { ZF, ZR }) if (Mathf.Abs(z - za) < 0.72f) { float wide = 0.8925f + (za > 0f ? -0.10f * Mathf.Max(0f, z - za - 0.05f) : 0f); box = Mathf.Min(box, Field.Max(ax - wide + 0.10f * Mathf.Max(0f, y - 0.55f), Flare.D(z - za, y), 0.035f)); }
                return Field.Min(d, Mathf.Max(box, Under[z] - y + 0.004f), 0.022f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.575f, 0.968f, 0.015f, 0.080f, 1.250f, 0.05f, -0.030f, 1.278f, 0.09f, -0.530f, 1.284f, 0.016f, -0.580f, 0.966f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.658f, 0.966f, 0.016f, -0.608f, 1.282f, 0.018f, -0.800f, 1.264f, 0.05f, -0.985f, 1.105f, 0.045f, -0.930f, 0.972f, 0.035f);
            static readonly Outline Pillar = new Outline(-0.570f, 0.955f, 0f, -0.668f, 0.955f, 0f, -0.618f, 1.296f, 0f, -0.520f, 1.296f, 0f);
            static readonly Outline Door = new Outline(0.745f, 0.290f, 0.03f, 0.755f, 0.78f, 0.4f, 0.668f, 0.950f, 0.03f, 0.095f, 1.274f, 0.05f, -0.030f, 1.300f, 0.09f, -0.555f, 1.306f, 0.015f, -0.612f, 0.95f, 0.3f, -0.625f, 0.72f, 0.3f, -0.612f, 0.290f, 0.03f);
            static readonly Outline Handle = new Outline(-0.390f, 0.832f, 0.012f, -0.390f, 0.876f, 0.012f, -0.560f, 0.878f, 0.012f, -0.560f, 0.834f, 0.012f);
            static readonly Outline Fuel = new Outline(-1.52f, 0.800f, 0.02f, -1.65f, 0.800f, 0.02f, -1.65f, 0.915f, 0.02f, -1.52f, 0.915f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.452f, 0.596f, 0.014f, 0.98f, 0.612f, 0f, 0.98f, 0.790f, 0f, 0.770f, 0.752f, 0.05f, 0.462f, 0.672f, 0.014f), LampSide = new Outline(2.45f, 0.45f, 0f, 2.45f, 0.95f, 0f, 1.890f, 0.775f, 0.015f, 1.880f, 0.622f, 0.03f, 1.94f, 0.45f, 0f);
            static readonly Outline Slot = new Outline(-0.5f, 0.606f, 0f, 0.395f, 0.602f, 0.012f, 0.408f, 0.656f, 0.012f, -0.5f, 0.664f, 0f);
            static readonly Outline Opening = new Outline(-0.5f, 0.226f, 0f, 0.512f, 0.226f, 0.022f, 0.492f, 0.478f, 0.028f, -0.5f, 0.486f, 0f);
            static readonly Outline Duct = new Outline(0.592f, 0.290f, 0.016f, 0.735f, 0.300f, 0.016f, 0.728f, 0.400f, 0.018f, 0.578f, 0.394f, 0.016f);
            static readonly Outline Screen = new Outline(-0.5f, 0.970f, 0f, 0.36f, 0.965f, 1f, 0.670f, 0.948f, 0.026f, 0.548f, 1.274f, 0.040f, 0.28f, 1.293f, 1f, -0.5f, 1.298f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.046f, 0f, 0.610f, 1.046f, 0.035f, 0.535f, 1.276f, 0.040f, -0.5f, 1.292f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.632f, 0f, 0.345f, 0.632f, 0.030f, 0.375f, 0.905f, 0.020f, 0.700f, 0.926f, 0.02f, 0.690f, 1.40f, 0f, -0.5f, 1.40f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.700f, 0.10f, 0f, 0.655f, 0.352f, 0.03f, -0.5f, 0.360f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.21f, 0.27f), new Vector2(2.17f, 0.63f), new Vector2(1.98f, 0.79f), new Vector2(0.69f, 0.95f), new Vector2(0.10f, 1.32f), new Vector2(-0.27f, 1.36f), new Vector2(-0.87f, 1.31f), new Vector2(-1.47f, 1.03f), new Vector2(-2.30f, 1.01f), new Vector2(-2.39f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.92f, 0.11f, -2.41f), new Vector3(0.92f, 1.38f, 2.24f));
            static readonly Vector3 BladeAxis = new Vector3(0f, 1.262f, -2.245f);
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.83f, 0.55f, 0.74f) }, { "Door_FR", new Vector3(0.83f, 0.55f, 0.74f) }, { "Boot", new Vector3(0f, 1.015f, -1.535f) }, { "Bonnet", new Vector3(0f, 0.935f, 0.77f) }, { "WingBlade", BladeAxis },
            };
            public override Vector3 Eye => new Vector3(0.36f, 1.105f, -0.22f);
            public override Vector3 HeadLamp => new Vector3(0.63f, 0.655f, 2.09f);
            public override Vector3 TailLamp => new Vector3(0.58f, 0.812f, -2.31f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.500f, 0.292f, -2.400f) };
            const float LampY = 0.812f;

            protected override void Cuts()
            {
                Arches(0.022f);
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.745f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.785f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Slot, 1.8f), DARK, 0.002f, null, Paint, "slot", 0.012f, UNDER, new Vector3(0, 0, -0.030f));
                Area(FrontLine(Opening, 1.8f), DARK, 0.002f, null, Paint, "opening", 0.016f, UNDER, new Vector3(0, 0, -0.075f)); Area(FrontLine(Duct, 1.7f), DARK, 0.002f, null, Paint, "duct", 0.012f, UNDER, new Vector3(0, 0, -0.045f));
                Fold(); Pane(FrontLine(Screen, -0.1f), 0.017f, "screen", UNDER); Pane(RearLine(BackGlass, -0.88f), 0.019f, "backglass", UNDER);
                foreach (var (x, r) in new[] { (0.640f, 0.069f), (0.472f, 0.061f) })
                {
                    var ring = Round(new Vector2(x, LampY), r, true); Area(ring, TRIM, 0.002f, Inset(0.001f), Paint, "ring", 0.010f, TRIM); Area(In(ring, lod == 2 ? 0f : -0.009f), TAIL, 0f, Inset(-0.003f), Tag("ring"), "lamp", 0.006f, TRIM);
                    if (lod < 2) Area(Round(new Vector2(x, LampY), 0.024f, true), x > 0.55f ? IND : REV, 0f, null, Tag("lamp"), "eye", 0.004f, TRIM);
                }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.90f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.15f * p.x * p.x - 0.722f) - 0.016f, Mathf.Max(p.x - 0.63f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.588f, 1.72f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.612f, p.z + 1.72f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                // deep skirts with a small dark extension at their rear ends
                var skirt = Sym(p => Mathf.Max(p.y - 0.262f, Mathf.Max(Mathf.Abs(p.z) - 0.765f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.026f), Paint, "skirt", 0.030f);
                Area(Sym(p => Mathf.Max(p.y - 0.196f, Mathf.Max(p.z + 0.32f, 0.5f - p.x))), UNDER, 0f, null, lod < 2 ? Tag("skirt") : Paint, "extension");
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                PipeHoles(0.066f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.520f)), "Boot", "lamp", "ring", "eye", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.725f, 0.650f, (p.z - 0.75f) / 1.25f), Mathf.Max(0.750f - p.z - 0.15f * p.x * p.x, 0.700f - p.y)));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("intercooler", () => GenAssets.Lit("Car_Intercooler", new Color(0.62f, 0.63f, 0.645f), TextureGen.PaintDetail(), 4f, 0.92f, 0.52f, 0.25f));
                m[CLOTH] = Shared("clothgrey", () => GenAssets.Lit("Car_ClothGrey", new Color(0.24f, 0.245f, 0.255f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.75f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimgunmetal", () => GenAssets.Lit("Car_RimDarkSilver", new Color(0.33f, 0.335f, 0.35f), TextureGen.PaintDetail(), 2f, 0.97f, 0.64f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.535f, 0.640f), 0.032f, 0.018f, 0.030f); Reflector(new Vector2(0.655f, 0.662f), 0.036f, 0.018f, 0.030f); }
                // the intercooler: a silver block of thin fins between its end tanks, behind two bars
                {
                    var mb = In("Body"); float zi = 2.148f + (lod == 2 ? 0.022f : 0f); mb.Box(ACCENT, new Vector3(0, 0.350f, zi), new Vector3(0.90f, 0.205f, 0.03f), 3f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Pad("Body", ACCENT, new Vector3(sd * 0.440f, 0.350f, zi + 0.012f), new Vector3(0.060f, 0.210f, 0.050f), 0.4f);
                    int rows = lod == 0 ? 7 : lod == 1 ? 4 : 0; for (int i = 0; i < rows; i++) mb.Box(DARK, new Vector3(0, Mathf.Lerp(0.268f, 0.432f, i / (rows - 1f)), zi + 0.016f), new Vector3(0.80f, 0.009f, 0.006f), 1f);
                    if (lod == 0) for (int i = -22; i <= 22; i++) mb.Box(ACCENT, new Vector3(i * 0.0178f, 0.350f, zi + 0.0165f), new Vector3(0.0022f, 0.185f, 0.005f), 1f);
                }
                if (lod < 2) { var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * 0.380f, 0.634f, 0.016f)); Slat("Body", UNDER, l, 0.007f, 0.018f, Vector3.forward); }
                { var h = Hit(Whole, new Vector3(0, 0.634f, 2.9f), Vector3.back); Badge("Body", h + Vector3.back * 0.004f, Out(h), new Vector2(0.092f, 0.040f), 0.35f, Vector3.up); } { var h = Hit(new Vector3(0, 0.945f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.080f, 0.034f), 0.35f, Vector3.up); }
                Lip(0.186f, 0.760f, true, 0.048f, 0.026f, UNDER);
                if (lod < 2) foreach (float x in new[] { -0.36f, -0.18f, 0f, 0.18f, 0.34f }) Pad("Body", UNDER, new Vector3(x, 0.292f, -2.345f), new Vector3(0.011f, 0.110f, 0.100f), 0.2f, null, 10, 6);
                NumberPlate(0.505f, 0.36f, 0.125f, 0.006f);
                // the wing: a painted beam on two uprights, the dark blade above it turns on its own axis
                foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.520f, 1.118f, -2.215f), new Vector3(0.036f, 0.235f, 0.150f), 0.32f, Quaternion.Euler(-9f, 0, 0), 18, 8);
                Pad("Boot", PAINT, new Vector3(0, 1.150f, -2.205f), new Vector3(1.060f, 0.022f, 0.110f), 0.42f, Quaternion.Euler(-4f, 0, 0), 24, 8); string blade = lod == 0 ? "WingBlade" : "Boot";
                Pad(blade, CARBON, BladeAxis, new Vector3(1.380f, 0.022f, 0.175f), 0.42f, Quaternion.Euler(-7f, 0, 0), 28, 8); foreach (int sd in new[] { -1, 1 }) Pad(blade, CARBON, BladeAxis + new Vector3(sd * 0.692f, -0.012f, -0.005f), new Vector3(0.014f, 0.085f, 0.200f), 0.3f, Quaternion.Euler(-7f, 0, 0), 16, 6);
                if (lod == 0) foreach (int sd in new[] { -1, 1 }) In("Boot").Cylinder(CHROME, new Vector3(sd * 0.500f, 1.222f, -2.232f), new Vector3(sd * 0.544f, 1.222f, -2.232f), 0.009f, 0.009f, 12, true, true);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.93f, -1.44f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.022f); DoorMirrors(new Vector2(0.475f, 0.955f), new Vector3(0.185f, 0.115f, 0.090f), PAINT, 0.028f, 0.42f);
                Tailpipes(0.060f, new Vector3(0.42f, 0.290f, -2.08f), new Vector3(0.40f, 0.15f, 0.32f)); WiperPair(0.980f, 0.68f, (-0.02f, -0.56f, -0.10f), (0.56f, 0.02f, 0.44f));
                if (lod == 2) SideStrip(TRIM, 0.090f, (-0.618f, 0.965f), (-0.592f, 1.125f), (-0.568f, 1.285f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, floor = 0.215f, seatX = 0.360f, seatY = 0.060f, seatZ = -0.06f, half = 0.765f, dashTop = 0.895f, dashFront = 0.36f, dashBack = 0.65f, bulkhead = 0.72f, scuttle = 0.935f, sill = 0.930f, doorFront = 0.71f, doorBack = -0.59f, roof = 1.305f, headerZ = 0.03f, benchZ = -0.90f, benchY = 0.20f, shelfY = 0.950f, shelfBack = -1.44f, archZ = -1.33f, benchHalf = 0.58f, rearSill = 0.90f, wheelR = 0.186f, spokes = new[] { 0f, 180f, 270f }, winder = false, screen = 0.175f });
                else CabinFar(0.88f, 0.360f, 0.96f, -0.40f, 0.56f, -1.34f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // eighteen-inch forged alloy: six straight spokes that open towards the rim
            static readonly Outline Window = new Outline(0.068f, -0.022f, 0.012f, 0.190f, -0.082f, 0.020f, 0.209f, 0f, 0.21f, 0.190f, 0.082f, 0.020f, 0.068f, 0.022f, 0.012f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 6, (r, w, r1) => w * 0.70f - 0.030f * Field.Step(0.034f, 0.130f, r) + 0.018f * Field.Step(0.155f, 0.209f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.162f, 0.032f, 0.010f, RIM, 0.009f, true);
        }
    }
}
