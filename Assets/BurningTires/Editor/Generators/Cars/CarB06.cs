using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B06: a low, wide mid-engined coupe with crisp lines, the cabin far forward and a flat rear deck. A
        // wide six-sided grille of deep honeycomb, slim lamps full of small upright lights, corner intakes
        // with upright fins; a carbon panel behind the door in two parts, split by the shoulder line; slim
        // tail lamps over honeycomb vents, a fixed carbon wing and two large angular outlets.
        sealed class CarB06 : Coach
        {
            public CarB06(CarSpec s) : base(s)
            {
                Top = new Cv(2.35f, 0.455f, 2.25f, 0.512f, 2.15f, 0.572f, 1.94f, 0.671f, 1.6f, 0.768f, 1.325f, 0.820f, 1.05f, 0.872f, 0.7f, 0.876f, 0.2f, 0.874f, -0.4f, 0.886f, -0.8f, 0.910f, -1.2f, 0.932f, -1.56f, 0.937f, -1.8f, 0.920f, -2.05f, 0.896f, -2.3f, 0.876f);
                Roof = new Cv(0.52f, 1.120f, 0.30f, 1.219f, 0.15f, 1.238f, 0.03f, 1.240f, -0.15f, 1.230f, -0.45f, 1.181f, -0.8f, 1.106f, -1.2f, 1.012f, -1.56f, 0.928f, -1.9f, 0.850f, -2.2f, 0.780f);
                Under = new Cv(2.35f, 0.148f, 1.8f, 0.128f, 1.2f, 0.122f, 0f, 0.120f, -1.2f, 0.126f, -1.7f, 0.185f, -2.2f, 0.250f);
                Plan = new Cv(2.30f, 0.770f, 2.0f, 0.868f, 1.7f, 0.932f, 1.325f, 0.948f, 0.9f, 0.922f, 0.4f, 0.904f, -0.2f, 0.912f, -0.7f, 0.938f, -1.1f, 0.957f, -1.325f, 0.960f, -1.75f, 0.944f, -2.0f, 0.918f, -2.25f, 0.880f);
                Front = new Cv(0.12f, 2.235f, 0.22f, 2.290f, 0.34f, 2.283f, 0.50f, 2.248f, 0.58f, 2.165f, 0.64f, 2.035f, 0.70f, 1.87f);
                Rear = new Cv(0.20f, 2.058f, 0.37f, 2.136f, 0.55f, 2.124f, 0.74f, 2.100f, 0.86f, 2.078f, 0.91f, 2.048f, 0.97f, 2.00f);
                GlassFoot = new Cv(1.0f, 0.675f, 0.4f, 0.742f, -0.05f, 0.764f, -0.45f, 0.750f, -0.8f, 0.700f, -1.2f, 0.612f, -1.6f, 0.505f, -2.0f, 0.400f); Waist = 0.874f; GlassLean = 0.52f; GlassBulge = 0.010f;
                LineY = 0.752f; LineSlope = -0.020f; LineLean = 0.34f; LineK = 0.010f; SideLean = 0.070f; TuckY = 0.42f; Tuck = 0.28f; ArchSwell = 0.010f; ArchR = 0.372f; NoseBow = 0.250f; TailBow = 0.095f; RoofCrown = 0.090f; BonnetCrown = 0.030f;
                KTop = 0.030f; KNose = 0.030f; KCorner = 0.120f; KTail = 0.020f; KTailCorner = 0.070f; KRoof = 0.060f; KPillar = 0.050f; KScreen = 0.045f; KWaist = 0.022f; KUnder = 0.036f;
                ScreenLow = new Vector2(1.05f, 0.874f); ScreenHigh = new Vector2(0.30f, 1.219f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (54000, 18300, 3700); protected override float InnerDeep => 0.040f;

            // wings that rise over the wheels, a lid with two creases
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.70f, 1.10f, z) * (1f - Field.Step(1.60f, 2.05f, z)), rear = (1f - Field.Step(-1.0f, -0.55f, z)) * Field.Step(-2.1f, -1.7f, z);
                float u = (ax - 0.790f) / 0.17f, v = (ax - 0.80f) / 0.20f; d -= 0.042f * front * Mathf.Exp(-u * u) + 0.016f * rear * Mathf.Exp(-v * v);
                float half = Mathf.Lerp(0.540f, 0.370f, (z - 1.05f) / 1.0f), along = Field.Step(1.02f, 1.28f, z) * (1f - Field.Step(1.95f, 2.15f, z)); return d + 0.012f * along * (1f - Field.Step(half - 0.012f, half + (lod == 0 ? 0.035f : 0.070f), ax));
            }
            // the shoulder: a crease along the door that hides the handle; the side is hollowed below it
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.95f || y < 0.25f || z > 1.05f || z < -0.75f) return d;
                float u = 0.800f - y, along = (1f - Field.Step(0.55f, 0.98f, z)) * Field.Step(-0.70f, -0.50f, z), step = lod == 0 ? Field.Step(-0.009f, 0.024f, u) : Field.Step(-0.014f, 0.034f, u);
                return d + along * (0.016f * step * Mathf.Exp(-Mathf.Max(0f, u) / 0.110f) * (1f - Field.Step(0.10f, 0.22f, u)) + 0.022f * (1f - Field.Step(-0.35f, 0.70f, z)) * Field.Bell(y - 0.540f, 0.170f));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.800f, 0.906f, 0.012f, 0.270f, 1.130f, 0.05f, 0.075f, 1.166f, 0.12f, -0.225f, 1.142f, 0.016f, -0.392f, 0.910f, 0.016f);
            static readonly Outline Door = new Outline(0.820f, 0.255f, 0.05f, 0.885f, 0.60f, 0.4f, 0.832f, 0.898f, 0.016f, 0.276f, 1.139f, 0.05f, 0.075f, 1.176f, 0.12f, -0.242f, 1.151f, 0.008f, -0.412f, 0.908f, 0.1f, -0.480f, 0.660f, 0.2f, -0.420f, 0.255f, 0.05f);
            static readonly Outline Upper = new Outline(-0.436f, 0.824f, 0.008f, -0.428f, 0.908f, 0.04f, -0.262f, 1.146f, 0.010f, -0.420f, 1.124f, 0.02f, -0.665f, 0.905f, 0.05f, -0.690f, 0.824f, 0.010f);
            static readonly Outline Lower = new Outline(-0.448f, 0.320f, 0.012f, -0.500f, 0.655f, 0.2f, -0.452f, 0.774f, 0.008f, -0.700f, 0.776f, 0.012f, -0.795f, 0.640f, 0.05f, -0.730f, 0.330f, 0.02f), Mouth = new Outline(-0.468f, 0.350f, 0.012f, -0.520f, 0.650f, 0.2f, -0.480f, 0.752f, 0.010f, -0.590f, 0.754f, 0.02f, -0.650f, 0.640f, 0.05f, -0.590f, 0.358f, 0.02f);
            static readonly Outline Slit = new Outline(-0.160f, 0.784f, 0.003f, -0.160f, 0.794f, 0.003f, -0.340f, 0.796f, 0.003f, -0.340f, 0.786f, 0.003f);
            static readonly Outline Fuel = new Outline(-0.905f, 0.795f, 0.02f, -1.030f, 0.805f, 0.02f, -1.020f, 0.895f, 0.02f, -0.910f, 0.888f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.560f, 0.548f, 0.010f, 0.700f, 0.535f, 0.03f, 0.880f, 0.590f, 0.02f, 0.885f, 0.690f, 0.02f, 0.815f, 0.685f, 0.03f, 0.550f, 0.592f, 0.010f);
            static readonly Outline Grille = new Outline(-0.5f, 0.262f, 0f, 0.420f, 0.262f, 0.018f, 0.540f, 0.385f, 0.018f, 0.462f, 0.508f, 0.018f, -0.5f, 0.516f, 0f), Corner = new Outline(0.625f, 0.222f, 0.020f, 0.835f, 0.232f, 0.030f, 0.868f, 0.430f, 0.030f, 0.660f, 0.455f, 0.020f);
            static readonly Outline Screen = new Outline(-0.5f, 0.900f, 0f, 0.36f, 0.896f, 1f, 0.655f, 0.886f, 0.025f, 0.512f, 1.148f, 0.045f, 0.28f, 1.182f, 1f, -0.5f, 1.190f, 0f);
            static readonly Outline Tails = new Outline(0.420f, 0.748f, 0.010f, 0.870f, 0.730f, 0.012f, 0.892f, 0.808f, 0.012f, 0.435f, 0.806f, 0.010f), Honey = new Outline(0.400f, 0.500f, 0.015f, 0.870f, 0.500f, 0.020f, 0.876f, 0.700f, 0.012f, 0.420f, 0.722f, 0.012f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.840f, 0.10f, 0f, 0.815f, 0.405f, 0.02f, 0.360f, 0.420f, 0.02f, 0.330f, 0.385f, 0.02f, -0.5f, 0.380f, 0f);
            // from above (|x|, z)
            static readonly Outline Glass = new Outline(-0.5f, -0.640f, 0f, 0.395f, -0.670f, 0.05f, 0.415f, -1.03f, 0.7f, 0.345f, -1.430f, 0.05f, -0.5f, -1.465f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.545f, 0f, 0.455f, -0.570f, 0.04f, 0.535f, -1.05f, 0.8f, 0.575f, -1.50f, 0.4f, 0.560f, -1.800f, 0.06f, -0.5f, -1.825f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.29f, 0.22f), new Vector2(2.25f, 0.50f), new Vector2(1.94f, 0.67f), new Vector2(1.05f, 0.87f), new Vector2(0.30f, 1.22f), new Vector2(0.03f, 1.24f), new Vector2(-0.45f, 1.18f), new Vector2(-1.56f, 0.94f), new Vector2(-2.05f, 0.89f), new Vector2(-2.14f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.0f, 0.09f, -2.16f), new Vector3(1.0f, 1.26f, 2.32f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.87f, 0.55f, 0.83f) }, { "Door_FR", new Vector3(0.87f, 0.55f, 0.83f) }, { "Hatch", new Vector3(0f, 1.150f, -0.565f) }, { "Bonnet", new Vector3(0f, 0.855f, 1.09f) },
            };
            public override Vector3 Eye => new Vector3(-0.37f, 1.015f, -0.055f);
            public override Vector3 HeadLamp => new Vector3(0.71f, 0.605f, 1.97f);
            public override Vector3 TailLamp => new Vector3(0.68f, 0.775f, -2.05f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.590f, 0.290f, -2.092f), new Vector3(0.590f, 0.290f, -2.092f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.055f;
                ClearLamp(FrontLine(Lamp, 1.45f), TRIM, 0.050f, "headlamp");
                var grille = FrontLine(Grille, 1.6f); Area(grille, TRIM, 0.002f, lod == 2 ? null : Plate(grille, 0.006f), Paint, "grilleframe", 0.012f, UNDER); Area(In(grille, 0.013f), DARK, 0f, null, Tag("grilleframe"), "grille", 0.012f, UNDER, new Vector3(0, 0, far));
                Area(FrontLine(Corner, 1.45f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, 0.22f), 0.016f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.90f - p.y)), 0.022f, "backglass", TRIM);
                SidePanes(new[] { DoorGlass }, 0.012f);
                // the split blade: the upper part up the pillar, the lower one round the engine's intake
                var upper = SideLine(Upper); Area(upper, CARBON, 0.002f, Plate(upper, 0.003f), Paint, "blade", 0.010f); var lower = SideLine(Lower); Area(lower, CARBON, 0.002f, Plate(lower, 0.005f), Paint, "blade", 0.012f);
                Area(SideLine(Mouth), DARK, 0f, Inset(lod == 2 ? 0.018f : 0.060f), Tag("blade"), "sideintake", 0.012f, UNDER);
                if (lod == 0) Area(SideLine(Slit, 0.5f), DARK, 0f, null, Paint, "slit", 0.012f, UNDER);
                Area(RearLine(Tails, -1.80f), TAIL, 0.003f, Inset(0.002f), Paint, "lamp", 0.010f, TRIM); Area(RearLine(Honey, -1.75f), DARK, 0.002f, null, Paint, "honey", 0.014f, UNDER, new Vector3(0, 0, lod == 2 ? 0.012f : 0.050f));
                Area(RearLine(Diffuser, -1.70f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.200f, Mathf.Max(p.z - 0.900f, Mathf.Max(-0.885f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, CARBON, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.016f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 1.090f) - 0.014f, Mathf.Max(p.x - 0.60f, 0.77f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.500f, 1.69f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.615f, p.z + 1.71f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                SquareHoles(0.088f, 0.050f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.80f - p.y)), "Hatch", "lamp", "blade", "sideintake");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.655f, 0.480f, (p.z - 1.05f) / 0.95f), Mathf.Max(1.118f - p.z - 0.16f * p.x * p.x, Mathf.Max(p.z + 0.28f * p.x * p.x - 2.080f, 0.45f - p.y))));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                if (lod == 0)
                {
                    // honeycomb of real cells, in the grille and behind the engine
                    HexMesh("Body", UNDER, Grille, 0.0230f, 0.016f, (x, y) => On(x, y, 0.022f), 0.270f, 0.510f, 0.54f, 0.0034f); HexMesh("Body", UNDER, Honey, 0.0260f, 0.008f, (x, y) => Aft(x, y, 0.022f), 0.506f, 0.716f, 0.88f, 0.0034f);
                }
                else if (lod == 1)
                {
                    foreach (float y in new[] { 0.310f, 0.355f, 0.400f, 0.445f }) { float x1 = Span(Grille, y, 0.020f); var l = new List<Vector3>(); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * x1, y, 0.022f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.forward); }
                    foreach (int sd in new[] { -1, 1 }) foreach (float y in new[] { 0.560f, 0.610f, 0.660f }) { var l = new List<Vector3>(); for (int k = 0; k <= 3; k++) l.Add(Aft(sd * Mathf.Lerp(0.425f, 0.855f, k / 3f), y, 0.022f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.back); }
                }
                if (lod < 2) foreach (int sd in new[] { -1, 1 })
                {
                    // small upright lights side by side along the lamp's lower edge
                    int n = lod == 0 ? 12 : 6; for (int k = 0; k < n; k++) { float t = (k + 0.5f) / n, x = Mathf.Lerp(0.578f, 0.862f, t), y = Mathf.Lerp(0.572f, 0.650f, Mathf.Pow(t, 1.5f)) - 0.006f; var h = On(sd * x, y, 0.012f); RoundBox(In("Body"), HEAD, h, new Vector3(0.0085f, 0.030f + 0.012f * t, 0.008f), Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.4f)), 0.25f, lod == 0 ? 8 : 6, 4, new Vector2(0.5f, 0.95f)); }
                    // upright fins in the corner intakes
                    foreach (float x in lod == 0 ? new[] { 0.690f, 0.745f, 0.800f } : new[] { 0.745f }) { var h = On(sd * x, 0.335f, 0.022f); RoundBox(In("Body"), UNDER, h, new Vector3(0.009f, 0.190f, 0.050f), Quaternion.Euler(0, 0, sd * -8f), 0.2f, 8, 6); }
                }
                { var h = Hit(Whole, new Vector3(0, 0.560f, 2.9f), Vector3.back); Badge("Bonnet", Hit(new Vector3(0, 1.4f, 2.060f), Vector3.down), Out(Hit(new Vector3(0, 1.4f, 2.060f), Vector3.down)), new Vector2(0.140f, 0.045f), 0.35f, Vector3.forward); h = Hit(Whole, new Vector3(0, 0.775f, -2.9f), Vector3.forward); Badge("Body", h, Out(h), new Vector2(0.140f, 0.045f), 0.35f, Vector3.up); }
                Lip(0.148f, 0.800f, true, 0.042f, 0.020f, CARBON);
                // the fixed wing
                Blade("Body", CARBON, 0.800f, 1.046f, -1.985f, 0.235f, 0.028f, 7f, -0.030f, 0.030f, 0.88f);
                foreach (int sd in new[] { -1, 1 }) { Fin("Body", CARBON, sd * 0.500f, 0.018f, new[] { (-1.905f, 1.035f), (-2.045f, 1.046f) }, new[] { (-1.880f, 0.885f), (-2.020f, 0.870f) }); Fin("Body", CARBON, sd * 0.804f, 0.009f, new[] { (-1.905f, 1.045f), (-2.100f, 1.062f) }, new[] { (-1.910f, 0.985f), (-2.100f, 0.995f) }); }
                if (lod < 2) foreach (float x in new[] { -0.26f, -0.09f, 0.09f, 0.26f }) Fin("Body", UNDER, x, 0.012f, new[] { (-1.880f, 0.290f), (-2.120f, 0.355f) }, new[] { (-1.880f, 0.190f), (-2.135f, 0.222f) });
                NumberPlate(0.600f, 0.42f, 0.115f, 0.006f);
                // slats down both sides of the glass, the engine below it
                if (lod < 2)
                {
                    int bars = lod == 0 ? 8 : 4; for (int i = 0; i < bars; i++) { float z = Mathf.Lerp(-0.74f, -1.36f, i / (bars - 1f)), x = Mathf.Lerp(0.385f, 0.335f, i / (bars - 1f)); foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) l.Add(Hit(new Vector3(sd * Mathf.Lerp(0.225f, x, k / 4f), 1.6f, z), Vector3.down) + Vector3.up * 0.004f); Slat("Hatch", TRIM, l, 0.006f, 0.042f, new Vector3(0, 0.30f, 0.954f)); } }
                    EngineBay(-0.600f, -1.550f, 0.50f, 0.44f, 0.915f, CARBON, CHROME);
                }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.880f, -0.56f, 0.022f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "blade"));
                DoorMirrors(new Vector2(0.620f, 0.912f), new Vector3(0.185f, 0.110f, 0.105f), CARBON, 0.055f, 0.50f);
                SquarePipes(0.086f, 0.048f, 0.2f, CHROME, 8f, 0.12f); WiperPair(0.896f, 1.010f, (-0.56f, 0.00f, -0.46f), (0.00f, 0.56f, 0.12f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.808f, df = 0.395f, fl = 0.176f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.370f, seatY = 0.018f, seatZ = 0.010f, half = 0.780f, tall = 0.93f, dashTop = dt, dashFront = df, dashBack = 0.78f, bulkhead = 0.88f, scuttle = 0.860f, sill = 0.866f, doorFront = 0.80f, doorBack = -0.390f, roof = 1.200f, headerZ = 0.22f, bench = false, shelfBack = -0.55f, wheelR = 0.176f, wheelShape = 2, spokes = new[] { 0f, 180f, 270f }, winder = false, digital = true, tunnel = 0.25f, lever = 0.040f });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.56f, -0.545f), new Vector3(1.40f, 0.76f, 0.02f)); // the wall to the engine
                    // the red start button and its three round neighbours on the wheel, thin carbon backs on the seats
                    var wq = Quaternion.Euler(27f, 0, 0); var wc = new Vector3(-0.370f, dt - 0.085f, df - 0.165f); foreach (var (x, y, sub) in new[] { (0.088f, -0.042f, TAIL), (-0.088f, -0.042f, TRIM) }) { var c = wc + wq * new Vector3(x, y, 0.004f); mb.Cylinder(CHROME, c, c + wq * Vector3.back * 0.014f, 0.0165f, 0.0155f, 20, false, true); mb.Cylinder(sub, c, c + wq * Vector3.back * 0.0150f, 0.0130f, 0.0125f, 18, false, true); }
                    foreach (int sd in new[] { -1, 1 }) RoundBox(mb, CARBON, new Vector3(sd * 0.370f, fl + 0.430f, -0.285f), new Vector3(0.46f, 0.62f, 0.030f), Quaternion.Euler(-22f, 0, 0), 0.3f, 22, 8);
                }
                else CabinFar(0.81f, 0.37f, 0.875f, -0.26f, 0.85f, -0.52f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // twenty-inch dark alloys with ten thin spokes
            static readonly Outline Window = new Outline(0.074f, -0.0165f, 0.008f, 0.219f, -0.0585f, 0.012f, 0.235f, 0f, 0.24f, 0.219f, 0.0585f, 0.012f, 0.074f, 0.0165f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 10, (r, w, r1) => w * 0.78f - 0.030f * Field.Step(0.036f, 0.130f, r) + 0.018f * Field.Step(0.165f, 0.234f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.188f, 0.034f, 0.010f, RIM, 0.009f, true);
        }
    }
}
