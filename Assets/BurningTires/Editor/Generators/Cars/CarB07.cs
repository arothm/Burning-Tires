using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B07: a huge retro coupe: a long flat bonnet with a scoop and two outlets, short windows, a thick
        // rear pillar and a long boot. Four ring lamps in a deeply recessed band, the inner one on the car's
        // left hollow; a straight crease that kicks up over the rear wheel; a dark panel across the tail
        // with an outline of light on each half.
        sealed class CarB07 : Coach
        {
            public CarB07(CarSpec s) : base(s)
            {
                Top = new Cv(2.50f, 0.810f, 2.38f, 0.848f, 2.18f, 0.902f, 1.8f, 0.948f, 1.2f, 0.998f, 0.68f, 1.040f, 0.3f, 1.040f, -0.4f, 1.044f, -1.0f, 1.068f, -1.4f, 1.095f, -1.58f, 1.104f, -2.0f, 1.110f, -2.48f, 1.096f, -2.7f, 1.082f);
                Roof = new Cv(0.42f, 1.205f, 0.22f, 1.325f, 0.08f, 1.406f, -0.08f, 1.438f, -0.27f, 1.449f, -0.6f, 1.438f, -0.93f, 1.391f, -1.22f, 1.286f, -1.42f, 1.200f, -1.58f, 1.128f, -1.8f, 1.020f);
                Under = new Cv(2.50f, 0.190f, 1.9f, 0.165f, 1.2f, 0.152f, 0f, 0.150f, -1.2f, 0.154f, -1.95f, 0.215f, -2.6f, 0.290f);
                Plan = new Cv(2.45f, 0.872f, 2.0f, 0.925f, 1.475f, 0.946f, 0.6f, 0.926f, -0.2f, 0.922f, -0.9f, 0.937f, -1.475f, 0.949f, -2.0f, 0.936f, -2.6f, 0.876f);
                Front = new Cv(0.18f, 2.395f, 0.30f, 2.435f, 0.50f, 2.428f, 0.72f, 2.386f, 0.81f, 2.335f, 0.88f, 2.235f, 0.95f, 2.05f);
                Rear = new Cv(0.22f, 2.520f, 0.41f, 2.582f, 0.60f, 2.576f, 0.85f, 2.548f, 1.02f, 2.518f, 1.09f, 2.494f, 1.17f, 2.45f);
                GlassFoot = new Cv(0.75f, 0.735f, 0.2f, 0.768f, -0.5f, 0.774f, -1.0f, 0.750f, -1.4f, 0.695f, -1.9f, 0.600f); Waist = 1.035f; GlassLean = 0.44f; GlassBulge = 0.010f;
                LineY = 0.780f; UpBow = 0.36f; LowBow = 0.15f; ArchSwell = 0.013f; SwellWide = 0.13f; ArchR = 0.408f; NoseBow = 0.100f; TailBow = 0.075f; RoofCrown = 0.085f; BonnetCrown = 0.028f;
                KTop = 0.050f; KNose = 0.048f; KCorner = 0.120f; KTail = 0.036f; KTailCorner = 0.095f; KRoof = 0.068f; KPillar = 0.058f; KScreen = 0.046f; KWaist = 0.030f; KUnder = 0.042f;
                ScreenLow = new Vector2(0.68f, 1.042f); ScreenHigh = new Vector2(0.08f, 1.405f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (55000, 18800, 3350); protected override float InnerDeep => 0.040f;

            // the scoop stands in the middle of a wide, flat, raised field
            protected override float Deck(float ax, float y, float z)
            {
                float along = Field.Step(0.75f, 1.05f, z) * (1f - Field.Step(1.95f, 2.25f, z)), half = Mathf.Lerp(0.470f, 0.400f, (z - 0.8f) / 1.3f), wide = lod == 0 ? 0.045f : 0.075f, d = base.Deck(ax, y, z) - 0.014f * along * (1f - Field.Step(half - 0.01f, half + wide, ax));
                float scoop = Field.Step(1.02f, 1.35f, z) * (1f - Field.Step(1.700f, 1.760f, z)) * (1f - Field.Step(0.165f, 0.215f, ax)); return d - 0.030f * scoop;
            }
            static readonly Cv Line = new Cv(2.3f, 0.862f, 1.2f, 0.876f, 0f, 0.886f, -0.55f, 0.894f, -0.80f, 0.920f, -1.05f, 0.968f, -1.30f, 0.990f, -2.5f, 0.994f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.40f || y > 1.16f) return d; float u = y - Line[z];
                float edge = (lod == 0 ? Field.Step(-0.009f, 0.024f, u) : Field.Step(-0.014f, 0.034f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.080f) * (1f - Field.Step(0.040f, 0.125f, u));
                return d + 0.014f * edge * Field.Step(-2.45f, -2.10f, z) * (1f - Field.Step(1.75f, 2.10f, z)) + 0.010f * Field.Bell(y - 0.600f, 0.140f) * (1f - Field.Step(0.50f, 0.95f, Mathf.Abs(z)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.500f, 1.074f, 0.015f, 0.070f, 1.300f, 0.05f, -0.070f, 1.340f, 0.10f, -0.640f, 1.342f, 0.016f, -0.700f, 1.076f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.788f, 1.080f, 0.016f, -0.735f, 1.340f, 0.018f, -0.875f, 1.318f, 0.05f, -1.075f, 1.195f, 0.045f, -1.010f, 1.088f, 0.040f);
            static readonly Outline Pillar = new Outline(-0.689f, 1.062f, 0f, -0.800f, 1.062f, 0f, -0.746f, 1.354f, 0f, -0.629f, 1.354f, 0f);
            static readonly Outline Door = new Outline(0.750f, 0.310f, 0.05f, 0.790f, 0.72f, 0.4f, 0.540f, 1.066f, 0.02f, 0.076f, 1.308f, 0.05f, -0.070f, 1.348f, 0.10f, -0.680f, 1.350f, 0.004f, -0.745f, 1.062f, 0.2f, -0.790f, 0.78f, 0.3f, -0.730f, 0.310f, 0.05f);
            static readonly Outline Handle = new Outline(-0.500f, 0.818f, 0.014f, -0.500f, 0.862f, 0.014f, -0.690f, 0.865f, 0.014f, -0.690f, 0.821f, 0.014f);
            static readonly Outline Fuel = new Outline(-1.760f, 0.850f, 0.065f, -1.895f, 0.850f, 0.065f, -1.895f, 0.975f, 0.065f, -1.760f, 0.975f, 0.065f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Band = new Outline(-0.5f, 0.608f, 0f, 0.815f, 0.608f, 0.040f, 0.842f, 0.700f, 0.06f, 0.815f, 0.780f, 0.040f, -0.5f, 0.784f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.278f, 0f, 0.560f, 0.278f, 0.020f, 0.620f, 0.390f, 0.030f, 0.555f, 0.480f, 0.030f, -0.5f, 0.486f, 0f), Corner = new Outline(0.715f, 0.300f, 0.020f, 0.845f, 0.306f, 0.025f, 0.840f, 0.440f, 0.025f, 0.700f, 0.430f, 0.020f);
            static readonly Outline Screen = new Outline(-0.5f, 1.066f, 0f, 0.38f, 1.060f, 1f, 0.700f, 1.044f, 0.028f, 0.575f, 1.336f, 0.048f, 0.30f, 1.366f, 1f, -0.5f, 1.372f, 0f);
            static readonly Outline Panel = new Outline(-0.5f, 0.796f, 0f, 0.800f, 0.796f, 0.035f, 0.832f, 0.885f, 0.06f, 0.805f, 0.972f, 0.035f, -0.5f, 0.976f, 0f), Half = new Outline(0.040f, 0.818f, 0.016f, 0.780f, 0.818f, 0.030f, 0.806f, 0.885f, 0.05f, 0.784f, 0.950f, 0.030f, 0.040f, 0.954f, 0.016f);
            static readonly Outline Boot = new Outline(-0.5f, 0.984f, 0f, 0.715f, 0.984f, 0.03f, 0.715f, 1.50f, 0f, -0.5f, 1.50f, 0f), Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.770f, 0.10f, 0f, 0.720f, 0.400f, 0.035f, 0.380f, 0.412f, 0.03f, 0.345f, 0.375f, 0.03f, -0.5f, 0.370f, 0f);
            // from above (|x|, z)
            static readonly Outline Scoop = new Outline(-0.5f, 1.690f, 0f, 0.135f, 1.686f, 0.012f, 0.150f, 1.775f, 0.012f, -0.5f, 1.782f, 0f), Vent = new Outline(0.265f, 1.180f, 0.014f, 0.395f, 1.165f, 0.018f, 0.385f, 1.345f, 0.018f, 0.280f, 1.355f, 0.014f);
            static readonly Outline BackGlass = new Outline(-0.5f, -1.000f, 0f, 0.480f, -1.030f, 0.08f, 0.540f, -1.25f, 0.6f, 0.530f, -1.480f, 0.08f, -0.5f, -1.525f, 0f);
            static readonly (float x, float y, float r)[] Rings = { (0.690f, 0.694f, 0.071f), (0.505f, 0.694f, 0.071f) };

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.44f, 0.29f), new Vector2(2.38f, 0.72f), new Vector2(2.18f, 0.90f), new Vector2(0.68f, 1.04f), new Vector2(0.08f, 1.41f), new Vector2(-0.27f, 1.45f), new Vector2(-0.93f, 1.39f), new Vector2(-1.58f, 1.13f), new Vector2(-2.48f, 1.09f), new Vector2(-2.58f, 0.41f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.0f, 0.12f, -2.61f), new Vector3(1.0f, 1.47f, 2.46f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.89f, 0.64f, 0.76f) }, { "Door_FR", new Vector3(0.89f, 0.64f, 0.76f) }, { "Boot", new Vector3(0f, 1.105f, -1.650f) }, { "Bonnet", new Vector3(0f, 1.025f, 0.78f) },
            };
            public override Vector3 Eye => new Vector3(-0.385f, 1.180f, -0.29f);
            public override Vector3 HeadLamp => new Vector3(0.690f, 0.694f, 2.34f);
            public override Vector3 TailLamp => new Vector3(0.55f, 0.885f, -2.50f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.560f, 0.300f, -2.546f), new Vector3(0.560f, 0.300f, -2.546f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.055f;
                Area(FrontLine(Band, 2.0f), DARK, 0.003f, null, Paint, "grille", 0.022f, UNDER, new Vector3(0, 0, lod == 2 ? -0.020f : -0.070f));
                foreach (var o in new[] { Intake, Corner }) Area(FrontLine(o, 1.9f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, far));
                if (lod < 2) { Area(Sym(p => Mathf.Max(Scoop.D(p.x, p.z), 0.8f - p.y)), DARK, 0f, null, Paint, "scoop", 0.012f, UNDER, new Vector3(0, -0.004f, -0.050f)); Area(Sym(p => Mathf.Max(Vent.D(p.x, p.z), 0.8f - p.y)), DARK, 0.002f, null, Paint, "vent", 0.012f, UNDER, new Vector3(0, -0.022f, 0)); }
                Pane(FrontLine(Screen, -0.05f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(BackGlass.D(p.x, p.z), 1.08f - p.y)), 0.024f, "backglass", TRIM);
                // the dark panel is hollow; a thin line of light runs round each half of it
                var line = RearLine(Panel, -2.1f); var f = F; Func<Vector3, float> hollow = p => f(p) + 0.018f * Field.Step(0f, 0.060f, -line(p)); Area(line, TRIM, 0.004f, hollow, Paint, "panel", 0.012f, UNDER);
                var half = RearLine(Half, -2.1f); Area(half, TAIL, 0f, lod == 2 ? hollow : p => hollow(p) - 0.006f, Tag("panel"), "lamp", 0.010f, TRIM); Area(In(half, lod == 2 ? 0.028f : 0.017f), TRIM, 0f, hollow, Tag("lamp"), "smoke", 0.010f, TRIM);
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -2.0f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.245f, Mathf.Max(Mathf.Abs(p.z) - 1.010f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.018f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 0.718f) - 0.016f, Mathf.Max(p.x - 0.66f, 0.92f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.570f, 1.90f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.700f, p.z + 1.90f), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                SquareHoles(0.100f, 0.044f); FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.640f)), "Boot", "lamp", "panel", "smoke", "backglass");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.755f, 0.700f, (p.z - 0.76f) / 1.5f), Mathf.Max(0.748f - p.z - 0.16f * p.x * p.x, 0.815f - p.y))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent" || q.tag == "scoop"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimmatt", () => GenAssets.Lit("Car_RimMattBlack", new Color(0.045f, 0.045f, 0.047f), TextureGen.PaintDetail(), 2f, 0.4f, 0.42f, 0.15f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 }) foreach (var (x, y, r) in Rings)
                {
                    var c = On(sd * x, y, 0.040f); bool hollow = sd < 0 && x < 0.6f; var mb = In("Body"); // the inner one on the car's left feeds the engine
                    if (lod == 2) { var s = Hit(Whole, new Vector3(sd * x, y, 2.9f), Vector3.back); mb.Disc(hollow ? TRIM : HEAD, s + Out(s) * 0.004f, Out(s), r, 10); continue; }
                    mb.Cylinder(TRIM, c + Vector3.back * 0.030f, c + Vector3.forward * 0.026f, r + 0.006f, r + 0.004f, lod == 0 ? 36 : 16, false, false); mb.Tube(HEAD, Circle(c + Vector3.forward * 0.024f, r - 0.003f, Quaternion.identity, lod == 0 ? 40 : 16), 0.0060f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f));
                    if (hollow) { mb.Cylinder(UNDER, c + Vector3.forward * 0.022f, c + Vector3.back * 0.060f, r - 0.008f, r * 0.62f, lod == 0 ? 32 : 14, false, false, true); mb.Disc(DARK, c + Vector3.back * 0.028f, Vector3.forward, r * 0.80f, 24); }
                    else { mb.Disc(TRIM, c + Vector3.forward * 0.006f, Vector3.forward, r - 0.006f, lod == 0 ? 32 : 14); RoundLamp(c + Vector3.forward * 0.020f, 0.036f, Quaternion.identity, 0.024f); }
                }
                if (lod == 0) { HexMesh("Body", UNDER, new Outline(-0.5f, 0.608f, 0f, 0.415f, 0.608f, 0.01f, 0.415f, 0.780f, 0.01f, -0.5f, 0.784f, 0f), 0.0215f, 0.006f, (x, y) => On(x, y, 0.052f), 0.612f, 0.780f, 0.42f); }
                else if (lod == 1) foreach (float y in new[] { 0.65f, 0.694f, 0.738f }) { var l = new List<Vector3>(); for (int k = -3; k <= 3; k++) l.Add(On(k / 3f * 0.41f, y, 0.050f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.forward); }
                if (lod < 2)
                {
                    foreach (float y in lod == 0 ? new[] { 0.315f, 0.355f, 0.395f, 0.435f } : new[] { 0.34f, 0.41f }) { var l = new List<Vector3>(); float x1 = Span(Intake, y, 0.012f); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * x1, y, 0.030f)); Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                    foreach (int sd in new[] { -1, 1 })
                    {
                        for (int i = 0; i < (lod == 0 ? 5 : 2); i++) { float t = (i + 0.5f) / (lod == 0 ? 5f : 2f), z = Mathf.Lerp(1.180f, 1.345f, t); var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) l.Add(Hit(new Vector3(sd * Mathf.Lerp(0.283f, 0.382f, k / 4f), 1.6f, z), Vector3.down) + Vector3.down * 0.006f); Slat("Bonnet", TRIM, l, 0.005f, 0.026f, new Vector3(0, 0.45f, 0.89f)); }
                        var h = Hit(new Vector3(sd * 1.4f, 0.800f, 0.905f), Vector3.left * sd); Badge("Body", h, Out(h), new Vector2(0.115f, 0.052f), 0.30f, Vector3.up); // badge space on the wing
                    }
                }
                { var h = On(0.250f, 0.694f, 0.044f); if (lod < 2) Pad("Body", CHROME, h, new Vector3(0.085f, 0.026f, 0.012f), 0.3f, null, 14, 6); } { var h = Hit(Whole, new Vector3(0, 0.886f, -2.9f), Vector3.forward); Badge("Body", h, Out(h), new Vector2(0.050f, 0.090f), 0.3f, Vector3.up); }
                Lip(0.205f, 0.840f, true, 0.060f, 0.022f, UNDER);
                RoofSpoiler(-2.270f, -2.545f, 1.142f, 0.790f, 0.034f, TRIM, "Boot", 0.05f, 0.075f);
                if (lod < 2) foreach (float x in new[] { -0.20f, 0.20f }) Fin("Body", UNDER, x, 0.012f, new[] { (-2.300f, 0.300f), (-2.570f, 0.350f) }, new[] { (-2.300f, 0.215f), (-2.580f, 0.250f) });
                NumberPlate(0.610f, 0.40f, 0.125f, 0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(1.020f, -1.46f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.022f); DoorMirrors(new Vector2(0.405f, 1.068f), new Vector3(0.200f, 0.130f, 0.115f), PAINT, 0.030f, 0.45f);
                SquarePipes(0.096f, 0.040f, 0.2f, CHROME, 5f, 0.05f); WiperPair(1.074f, 0.668f, (-0.59f, -0.02f, -0.48f), (-0.02f, 0.58f, 0.10f));
                if (lod == 2) SideStrip(TRIM, 0.095f, (-0.745f, 1.078f), (-0.718f, 1.205f), (-0.688f, 1.340f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.990f, df = 0.34f;
                    StandardCabin(new CabinPlan { floor = 0.245f, seatX = 0.385f, seatY = 0.088f, seatZ = -0.12f, half = 0.820f, dashTop = dt, dashFront = df, dashBack = 0.64f, bulkhead = 0.74f, scuttle = 1.028f, sill = 1.030f, doorFront = 0.74f, doorBack = -0.705f, roof = 1.390f, headerZ = 0.03f, benchZ = -1.02f, benchY = 0.22f, shelfY = 1.030f, shelfBack = -1.52f, archZ = -1.475f, benchHalf = 0.62f, rearSill = 1.000f, wheelR = 0.188f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 2, screen = 0f, tunnel = 0.22f, lever = 0.11f });
                    // the middle of the dash turns towards the driver, with a display in it
                    var mb = In("Body"); var q = Quaternion.Euler(9f, -16f, 0); var c = new Vector3(0.020f, dt - 0.075f, df - 0.040f); RoundBox(mb, INTERIOR, c + q * new Vector3(0, -0.02f, 0.055f), new Vector3(0.31f, 0.26f, 0.110f), q, 0.22f, 24, 8); RoundBox(mb, TRIM, c, new Vector3(0.250f, 0.150f, 0.014f), q, 0.12f, 20, 6); RoundBox(mb, DARK, c + q * new Vector3(0, 0, -0.005f), new Vector3(0.216f, 0.122f, 0.010f), q, 0.08f, 20, 6);
                    // wide leather cushions
                    foreach (int sd in new[] { -1, 1 }) for (int k = -1; k <= 1; k++) RoundBox(mb, INTERIOR, new Vector3(sd * 0.385f + k * 0.105f, 0.470f, -0.08f), new Vector3(0.098f, 0.060f, 0.40f), Quaternion.Euler(-7f, 0, 0), 0.5f, 16, 6);
                }
                else CabinFar(0.98f, 0.385f, 1.045f, -0.45f, 0.55f, -1.44f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // twenty-inch matt black alloys with five broad spokes, each with a groove down its middle
            static readonly Outline Window = new Outline(0.082f, -0.0230f, 0.014f, 0.214f, -0.0920f, 0.018f, 0.234f, 0f, 0.24f, 0.214f, 0.0920f, 0.018f, 0.082f, 0.0230f, 0.014f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.72f - 0.022f * Field.Step(0.040f, 0.140f, r) + 0.016f * Field.Step(0.175f, 0.234f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.038f, 0.012f, RIM, 0.012f, true);
        }
    }
}
