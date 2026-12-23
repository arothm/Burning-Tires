using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C07: a long-nosed fastback with a high waist, wide hips and a short tail: a wide six-sided
        // black grille, slim hooded lamps with three slanting light bars, a low bonnet with two vents,
        // two creases along the side, small windows, and three deep light bars a side on a hollow dark panel.
        sealed class CarC07 : Coach
        {
            public CarC07(CarSpec s) : base(s)
            {
                Top = new Cv(2.35f, 0.690f, 2.24f, 0.752f, 2.13f, 0.802f, 2.02f, 0.838f, 1.6f, 0.896f, 1.1f, 0.948f, 0.59f, 0.988f, 0.3f, 0.984f, -0.4f, 0.985f, -1.0f, 1.004f, -1.5f, 1.030f, -1.90f, 1.045f, -2.38f, 1.044f, -2.6f, 1.036f);
                Roof = new Cv(0.35f, 1.165f, 0.15f, 1.275f, 0.01f, 1.344f, -0.15f, 1.373f, -0.32f, 1.3825f, -0.6f, 1.363f, -0.90f, 1.312f, -1.3f, 1.220f, -1.65f, 1.128f, -1.90f, 1.058f, -2.1f, 0.990f);
                Under = new Cv(2.35f, 0.180f, 1.8f, 0.150f, 1.2f, 0.142f, 0f, 0.140f, -1.2f, 0.144f, -1.9f, 0.205f, -2.5f, 0.280f);
                Plan = new Cv(2.35f, 0.845f, 1.9f, 0.912f, 1.36f, 0.932f, 0.6f, 0.916f, -0.2f, 0.914f, -0.8f, 0.928f, -1.36f, 0.942f, -1.9f, 0.926f, -2.5f, 0.852f);
                Front = new Cv(0.15f, 2.262f, 0.28f, 2.313f, 0.46f, 2.308f, 0.66f, 2.272f, 0.76f, 2.212f, 0.84f, 2.110f, 0.92f, 1.95f);
                Rear = new Cv(0.20f, 2.415f, 0.37f, 2.479f, 0.56f, 2.471f, 0.78f, 2.440f, 0.96f, 2.408f, 1.04f, 2.390f, 1.12f, 2.360f);
                GlassFoot = new Cv(0.65f, 0.735f, 0.2f, 0.765f, -0.5f, 0.768f, -1.0f, 0.735f, -1.5f, 0.655f, -2.0f, 0.560f); Waist = 0.985f; GlassLean = 0.46f; GlassBulge = 0.012f;
                LineY = 0.700f; UpBow = 0.42f; LowBow = 0.16f; ArchSwell = 0.014f; SwellWide = 0.13f; ArchR = 0.385f; NoseBow = 0.140f; TailBow = 0.090f; RoofCrown = 0.095f; BonnetCrown = 0.036f;
                KTop = 0.048f; KNose = 0.045f; KCorner = 0.140f; KTail = 0.030f; KTailCorner = 0.095f; KRoof = 0.068f; KPillar = 0.058f; KScreen = 0.048f; KWaist = 0.030f; KUnder = 0.040f;
                ScreenLow = new Vector2(0.59f, 0.992f); ScreenHigh = new Vector2(0.01f, 1.342f); ScreenBow = 0.17f; ScreenBulge = 0.009f;
            }
            protected override (int near, int mid, int far) Crisp => (56000, 20000, 3700); protected override float InnerDeep => 0.040f;

            // one crease from the front wing through the door, one that climbs over the rear wheel; a soft fold each side of the bonnet
            static readonly Cv First = new Cv(1.9f, 0.786f, 1.2f, 0.802f, 0.5f, 0.806f, -0.4f, 0.796f, -1.0f, 0.780f), Second = new Cv(-0.2f, 0.655f, -0.7f, 0.745f, -1.2f, 0.846f, -1.6f, 0.882f, -2.3f, 0.890f);
            protected override float Deck(float ax, float y, float z) { float along = Field.Step(0.62f, 0.95f, z) * (1f - Field.Step(1.80f, 2.08f, z)), half = Mathf.Lerp(0.44f, 0.36f, (z - 0.6f) / 1.4f); return base.Deck(ax, y, z) - 0.013f * along * (1f - Field.Step(half - 0.01f, half + (lod == 0 ? 0.045f : 0.075f), ax)) + 0.013f * along; }
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.55f || y > 1.02f) return d;
                float Edge(float u) => (lod == 0 ? Field.Step(-0.007f, 0.021f, u) : Field.Step(-0.012f, 0.030f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.080f) * (1f - Field.Step(0.055f, 0.115f, u));
                float a = Field.Step(-0.60f, 0.05f, z) * (1f - Field.Step(1.45f, 1.80f, z)), b = (1f - Field.Step(-0.80f, -0.35f, z)) * Field.Step(-2.30f, -1.95f, z);
                if (a > 0f) d += 0.014f * a * Edge(y - First[z]); if (b > 0f) d += 0.016f * b * Edge(y - Second[z]);
                return d + 0.012f * Field.Bell(y - 0.560f, 0.110f) * (1f - Field.Step(0.45f, 0.85f, Mathf.Abs(z + 0.02f)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.470f, 1.010f, 0.015f, 0.040f, 1.244f, 0.05f, -0.100f, 1.279f, 0.10f, -0.600f, 1.276f, 0.016f, -0.660f, 1.012f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.745f, 1.016f, 0.016f, -0.690f, 1.270f, 0.018f, -0.830f, 1.246f, 0.06f, -1.085f, 1.108f, 0.025f, -1.000f, 1.024f, 0.045f);
            static readonly Outline Pillar = new Outline(-0.649f, 0.999f, 0f, -0.757f, 0.999f, 0f, -0.700f, 1.286f, 0f, -0.590f, 1.288f, 0f);
            static readonly Outline Door = new Outline(0.690f, 0.300f, 0.05f, 0.735f, 0.70f, 0.4f, 0.510f, 1.004f, 0.02f, 0.045f, 1.252f, 0.05f, -0.100f, 1.286f, 0.10f, -0.637f, 1.283f, 0.004f, -0.705f, 1.000f, 0.2f, -0.745f, 0.74f, 0.3f, -0.690f, 0.300f, 0.05f);
            static readonly Outline Handle = new Outline(-0.470f, 0.866f, 0.014f, -0.470f, 0.910f, 0.014f, -0.655f, 0.913f, 0.014f, -0.655f, 0.869f, 0.014f);
            static readonly Outline Fuel = new Outline(-1.640f, 0.800f, 0.055f, -1.770f, 0.800f, 0.055f, -1.770f, 0.915f, 0.055f, -1.640f, 0.915f, 0.055f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.590f, 0.648f, 0.014f, 0.760f, 0.664f, 0.05f, 0.98f, 0.690f, 0f, 0.98f, 0.800f, 0f, 0.800f, 0.752f, 0.06f, 0.575f, 0.716f, 0.014f), LampSide = new Outline(2.55f, 0.45f, 0f, 2.55f, 1.00f, 0f, 1.830f, 0.810f, 0.015f, 1.890f, 0.715f, 0.04f, 2.05f, 0.58f, 0f);
            static readonly Outline Grille = new Outline(-0.5f, 0.500f, 0f, 0.425f, 0.500f, 0.025f, 0.552f, 0.625f, 0.030f, 0.520f, 0.718f, 0.022f, -0.5f, 0.732f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.246f, 0f, 0.660f, 0.246f, 0.022f, 0.705f, 0.355f, 0.030f, 0.560f, 0.402f, 0.030f, -0.5f, 0.408f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 1.014f, 0f, 0.38f, 1.008f, 1f, 0.700f, 0.988f, 0.028f, 0.570f, 1.274f, 0.048f, 0.30f, 1.302f, 1f, -0.5f, 1.309f, 0f);
            static readonly Outline Panel = new Outline(-0.5f, 0.762f, 0f, 0.755f, 0.762f, 0.030f, 0.790f, 0.850f, 0.05f, 0.765f, 0.940f, 0.030f, -0.5f, 0.944f, 0f);
            static readonly Outline[] Bars = { Slant(0.418f), Slant(0.545f), Slant(0.672f) };
            static Outline Slant(float x) => new Outline(x - 0.036f, 0.782f, 0.008f, x + 0.026f, 0.782f, 0.008f, x + 0.040f, 0.924f, 0.008f, x - 0.022f, 0.924f, 0.008f);
            static readonly Outline Boot = new Outline(-0.5f, 0.950f, 0f, 0.700f, 0.950f, 0.03f, 0.700f, 1.50f, 0f, -0.5f, 1.50f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.780f, 0.10f, 0f, 0.725f, 0.360f, 0.035f, 0.440f, 0.372f, 0.03f, 0.400f, 0.410f, 0.03f, -0.5f, 0.414f, 0f);
            // from above (x, z)
            static readonly Outline Vent = new Outline(0.190f, 1.205f, 0.020f, 0.345f, 1.185f, 0.020f, 0.330f, 1.425f, 0.025f, 0.235f, 1.440f, 0.020f), HatchGlass = new Outline(-0.5f, -0.800f, 0f, 0.480f, -0.835f, 0.10f, 0.545f, -1.20f, 0.7f, 0.530f, -1.660f, 0.10f, -0.5f, -1.715f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.31f, 0.28f), new Vector2(2.26f, 0.66f), new Vector2(2.02f, 0.84f), new Vector2(0.59f, 0.99f), new Vector2(0.01f, 1.34f), new Vector2(-0.32f, 1.38f), new Vector2(-0.90f, 1.31f), new Vector2(-1.90f, 1.06f), new Vector2(-2.38f, 1.04f), new Vector2(-2.48f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.99f, 0.11f, -2.50f), new Vector3(0.99f, 1.40f, 2.34f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.88f, 0.60f, 0.70f) }, { "Door_FR", new Vector3(0.88f, 0.60f, 0.70f) }, { "Boot", new Vector3(0f, 1.055f, -1.865f) }, { "Bonnet", new Vector3(0f, 0.975f, 0.68f) },
            };
            public override Vector3 Eye => new Vector3(-0.375f, 1.120f, -0.33f);
            public override Vector3 HeadLamp => new Vector3(0.68f, 0.700f, 2.16f);
            public override Vector3 TailLamp => new Vector3(0.545f, 0.853f, -2.40f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.625f, 0.300f, -2.462f), new Vector3(-0.520f, 0.300f, -2.472f), new Vector3(0.520f, 0.300f, -2.472f), new Vector3(0.625f, 0.300f, -2.462f) };

            protected override void Cuts()
            {
                Arches(0.022f);
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.800f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.838f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.9f), DARK, 0.002f, null, Paint, "grille", 0.016f, UNDER, new Vector3(0, 0, -0.050f)); Area(FrontLine(Intake, 1.9f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, lod == 2 ? -0.012f : -0.050f));
                Area(Sym(p => Mathf.Max(Vent.D(p.x, p.z), 0.7f - p.y)), DARK, 0.002f, null, Paint, "vent", 0.012f, UNDER, new Vector3(0, -0.024f, 0));
                Pane(FrontLine(Screen, -0.1f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(HatchGlass.D(p.x, p.z), 0.95f - p.y)), 0.026f, "backglass", TRIM);
                // the hollow dark panel, with the light bars standing deep in it
                var line = RearLine(Panel, -2.0f); var f = F; Func<Vector3, float> hollow = p => f(p) + 0.026f * Field.Step(0f, 0.085f, -line(p)); Area(line, TRIM, 0.004f, hollow, Paint, "panel", 0.012f, UNDER);
                foreach (var b in Bars) { var bar = RearLine(b, -2.0f); Area(bar, TAIL, 0f, lod == 2 ? hollow : p => hollow(p) - 0.012f, Tag("panel"), "lamp", 0.012f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.98f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.235f, Mathf.Max(Mathf.Abs(p.z) - 0.930f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.018f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.17f * p.x * p.x - 0.626f) - 0.016f, Mathf.Max(p.x - 0.65f, 0.86f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.632f, 1.75f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.640f, p.z + 1.75f), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                PipeHoles(0.048f); FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.850f)), "Boot", "lamp", "panel", "backglass");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.745f, 0.660f, (p.z - 0.66f) / 1.45f), Mathf.Max(0.652f - p.z - 0.17f * p.x * p.x, 0.760f - p.y))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "vent"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdark", () => GenAssets.Lit("Car_RimDark", new Color(0.115f, 0.118f, 0.125f), TextureGen.PaintDetail(), 2f, 0.85f, 0.66f, 0.12f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2)
                {
                    Reflector(new Vector2(0.735f, 0.706f), 0.030f, 0.018f, 0.030f);
                    foreach (int sd in new[] { -1, 1 }) for (int k = 0; k < 3; k++) { float x = 0.606f + k * 0.030f; var a = On(sd * (x - 0.007f), 0.668f, 0.016f); var b = On(sd * (x + 0.012f), 0.708f, 0.016f); In("Body").Tube(HEAD, new List<Vector3> { a, Vector3.Lerp(a, b, 0.5f), b }, 0.0052f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f)); }
                    // six-sided cells in the grille
                    float Half(float y) => y < 0.625f ? Lerp(0.425f, 0.548f, (y - 0.500f) / 0.125f) : Lerp(0.548f, 0.522f, (y - 0.625f) / 0.10f);
                    if (lod == 0) { float s = 0.0235f, dx = s * 1.5f, dy = s * Mathf.Sqrt(3f); var mb = In("Body"); for (int i = -16; i <= 16; i++) for (int j = 0; j < 7; j++) { float cx = i * dx, cy = 0.512f + (j + (i & 1) * 0.5f) * dy; for (int e = 0; e < 3; e++) { float a0 = e * 60f * Mathf.Deg2Rad, a1 = (e + 1) * 60f * Mathf.Deg2Rad; Vector2 p = new Vector2(cx + Mathf.Cos(a0) * s, cy + Mathf.Sin(a0) * s), q = new Vector2(cx + Mathf.Cos(a1) * s, cy + Mathf.Sin(a1) * s); if (Mathf.Min(p.y, q.y) < 0.506f || Mathf.Max(p.y, q.y) > 0.722f || Mathf.Abs(p.x) > Half(p.y) - 0.012f || Mathf.Abs(q.x) > Half(q.y) - 0.012f) continue; mb.Tube(UNDER, new List<Vector3> { On(p.x, p.y, 0.026f), On(q.x, q.y, 0.026f) }, 0.0028f, 3, 1); } } }
                    else foreach (float y in new[] { 0.55f, 0.61f, 0.67f }) { var l = new List<Vector3>(); for (int k = -5; k <= 5; k++) l.Add(On(k / 5f * (Half(y) - 0.03f), y, 0.026f)); Slat("Body", UNDER, l, 0.007f, 0.014f, Vector3.forward); }
                    foreach (float y in lod == 0 ? new[] { 0.290f, 0.328f, 0.366f } : new[] { 0.328f }) { var l = new List<Vector3>(); int n = lod == 0 ? 9 : 5; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * 0.620f, y, 0.030f)); Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                    // slats in the bonnet's vents
                    foreach (int sd in new[] { -1, 1 }) for (int i = 0; i < (lod == 0 ? 5 : 2); i++) { float t = (i + 0.5f) / (lod == 0 ? 5f : 2f), z = Mathf.Lerp(1.215f, 1.425f, t), x0 = Mathf.Lerp(0.203f, 0.242f, t), x1 = Mathf.Lerp(0.335f, 0.322f, t); var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) { var h = Hit(new Vector3(sd * Mathf.Lerp(x0, x1, k / 4f), 1.6f, z), Vector3.down); l.Add(h + Vector3.down * 0.008f); } Slat("Bonnet", UNDER, l, 0.005f, 0.024f, new Vector3(0, 0.42f, -0.90f).normalized); }
                }
                { var h = On(0f, 0.622f, 0.006f); Badge("Body", h, Out(Hit(Whole, new Vector3(0, 0.622f, 2.9f), Vector3.back)), new Vector2(0.130f, 0.062f), 0.35f, Vector3.up); } { var h = Hit(Whole, new Vector3(0, 0.853f, -2.9f), Vector3.forward); RoundBadge("Body", h + Vector3.back * 0.004f, Out(h), 0.058f); }
                Lip(0.196f, 0.800f, true, 0.040f, 0.026f, UNDER);
                if (lod < 2) foreach (float x in new[] { -0.33f, -0.11f, 0.11f, 0.33f }) Pad("Body", UNDER, new Vector3(x, 0.300f, -2.440f), new Vector3(0.012f, 0.130f, 0.100f), 0.2f, null, 10, 6);
                NumberPlate(0.560f, 0.40f, 0.125f, 0.006f);
                Lip(1.040f, 0.690f, false, 0.012f, 0.014f, PAINT, "Boot");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.97f, -1.60f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.022f); DoorMirrors(new Vector2(0.370f, 1.002f), new Vector3(0.190f, 0.125f, 0.110f), PAINT, 0.030f, 0.55f);
                Tailpipes(0.043f, new Vector3(0f, 0.310f, -2.18f), new Vector3(1.20f, 0.15f, 0.30f)); WiperPair(1.022f, 0.578f, (-0.59f, -0.02f, -0.48f), (-0.02f, 0.58f, 0.10f));
                if (lod == 2) SideStrip(TRIM, 0.090f, (-0.702f, 1.014f), (-0.674f, 1.140f), (-0.646f, 1.268f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.935f, df = 0.24f;
                    StandardCabin(new CabinPlan { floor = 0.230f, seatX = 0.375f, seatY = 0.062f, seatZ = -0.17f, half = 0.815f, dashTop = dt, dashFront = df, dashBack = 0.55f, bulkhead = 0.63f, scuttle = 0.975f, sill = 0.970f, doorFront = 0.64f, doorBack = -0.665f, roof = 1.325f, headerZ = -0.05f, benchZ = -1.00f, benchY = 0.19f, shelfY = 0.960f, shelfBack = -1.72f, archZ = -1.36f, benchHalf = 0.60f, rearSill = 0.94f, wheelR = 0.188f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 2, screen = 0f });
                    // a second hood over the passenger's side, three round vents in the middle, a row of toggles below them
                    var mb = In("Body"); RoundBox(mb, INTERIOR, new Vector3(0.375f, dt + 0.020f, 0.340f), new Vector3(0.52f, 0.050f, 0.20f), Quaternion.identity, 0.35f, 26, 8);
                    for (int k = -1; k <= 1; k++) { var c = new Vector3(k * 0.074f, dt - 0.052f, df - 0.010f); mb.Cylinder(CHROME, c + Vector3.forward * 0.03f, c, 0.0335f, 0.0335f, 26, false, false); mb.Disc(DARK, c + Vector3.forward * 0.004f, Vector3.back, 0.031f, 24); mb.Disc(CHROME, c, Vector3.back, 0.0335f, 26, null, 0.0300f); for (int i = -1; i <= 1; i++) RoundBox(mb, TRIM, c + new Vector3(0, i * 0.014f, 0.002f), new Vector3(0.052f - Mathf.Abs(i) * 0.010f, 0.0035f, 0.006f), Quaternion.identity, 0.3f, 8, 4); }
                    for (int k = -2; k <= 2; k++) RoundBox(mb, CHROME, new Vector3(k * 0.036f, dt - 0.330f, df - 0.052f), new Vector3(0.010f, 0.034f, 0.020f), Quaternion.Euler(-22f, 0, 0), 0.4f, 12, 6);
                }
                else CabinFar(0.92f, 0.375f, 0.99f, -0.50f, 0.45f, -1.60f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // nineteen-inch dark alloy: ten straight spokes
            static readonly Outline Window = new Outline(0.076f, -0.0130f, 0.008f, 0.206f, -0.0500f, 0.013f, 0.221f, 0f, 0.22f, 0.206f, 0.0500f, 0.013f, 0.076f, 0.0130f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 10, (r, w, r1) => w * 0.74f - 0.030f * Field.Step(0.036f, 0.130f, r) + 0.018f * Field.Step(0.160f, 0.222f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.172f, 0.035f, 0.010f, RIM, 0.009f, true);
        }
    }
}
