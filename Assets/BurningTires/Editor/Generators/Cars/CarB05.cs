using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // B05: a big, tall coupe of flat planes and hard edges; a level roof that drops with a sharp bend at
        // the rear pillar; a black mesh opening framed by a V of satin metal, tall lamps with a zigzag of
        // light that climb up the wings, a blade edge with a vent behind the front wheel, four ring-shaped
        // tail lamps, a fixed wing and four large round exhausts.
        sealed class CarB05 : Coach
        {
            public CarB05(CarSpec s) : base(s)
            {
                Top = new Cv(2.42f, 0.610f, 2.30f, 0.690f, 2.19f, 0.744f, 2.07f, 0.790f, 1.6f, 0.876f, 1.2f, 0.924f, 0.80f, 0.962f, 0.3f, 0.965f, -0.4f, 0.970f, -1.0f, 0.990f, -1.4f, 1.018f, -1.54f, 1.024f, -1.9f, 1.022f, -2.25f, 1.013f, -2.5f, 1.004f);
                Roof = new Cv(0.5f, 1.135f, 0.32f, 1.240f, 0.15f, 1.330f, 0.02f, 1.358f, -0.14f, 1.370f, -0.45f, 1.358f, -0.75f, 1.320f, -0.90f, 1.284f, -1.1f, 1.218f, -1.35f, 1.128f, -1.54f, 1.055f, -1.75f, 0.975f);
                Under = new Cv(2.40f, 0.165f, 1.8f, 0.145f, 1.2f, 0.135f, 0f, 0.132f, -1.2f, 0.138f, -1.8f, 0.190f, -2.4f, 0.260f);
                Plan = new Cv(2.40f, 0.845f, 2.0f, 0.908f, 1.39f, 0.932f, 0.6f, 0.910f, -0.2f, 0.908f, -0.8f, 0.924f, -1.39f, 0.934f, -1.9f, 0.922f, -2.4f, 0.876f);
                Front = new Cv(0.15f, 2.310f, 0.28f, 2.350f, 0.46f, 2.343f, 0.64f, 2.302f, 0.72f, 2.232f, 0.80f, 2.080f, 0.88f, 1.88f);
                Rear = new Cv(0.20f, 2.268f, 0.38f, 2.340f, 0.56f, 2.334f, 0.80f, 2.302f, 0.96f, 2.272f, 1.02f, 2.252f, 1.10f, 2.21f);
                GlassFoot = new Cv(0.85f, 0.710f, 0.3f, 0.750f, -0.45f, 0.754f, -0.72f, 0.744f, -0.95f, 0.700f, -1.25f, 0.622f, -1.7f, 0.505f); Waist = 0.965f; GlassLean = 0.42f; GlassBulge = 0.007f;
                LineY = 0.730f; UpBow = 0.36f; LowBow = 0.14f; ArchSwell = 0.014f; SwellWide = 0.12f; ArchR = 0.400f; NoseBow = 0.135f; TailBow = 0.075f; RoofCrown = 0.072f; BonnetCrown = 0.030f;
                KTop = 0.034f; KNose = 0.036f; KCorner = 0.115f; KTail = 0.024f; KTailCorner = 0.075f; KRoof = 0.050f; KPillar = 0.044f; KScreen = 0.042f; KWaist = 0.022f; KUnder = 0.036f;
                ScreenLow = new Vector2(0.80f, 0.962f); ScreenHigh = new Vector2(0.15f, 1.332f); ScreenBow = 0.15f; ScreenBulge = 0.008f;
            }
            protected override (int near, int mid, int far) Crisp => (51500, 18000, 3300); protected override float InnerDeep => 0.040f;

            // the bonnet's flat middle lies between two firm folds; the wings rise beside it to the lamps
            protected override float Deck(float ax, float y, float z)
            {
                float along = Field.Step(0.85f, 1.20f, z) * (1f - Field.Step(1.90f, 2.18f, z)), half = Mathf.Lerp(0.430f, 0.330f, (z - 0.9f) / 1.2f), u = (ax - 0.740f) / 0.115f;
                return base.Deck(ax, y, z) - 0.014f * along * (1f - Field.Step(half - 0.01f, half + (lod == 0 ? 0.040f : 0.070f), ax)) + 0.014f * along - 0.024f * Mathf.Exp(-u * u) * Field.Step(0.95f, 1.35f, z) * (1f - Field.Step(1.95f, 2.20f, z));
            }
            // the wing stands out as a blade behind the wheel and steps in to the vent; a thick shoulder over the rear wheel
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.25f || y > 1.02f) return d;
                float blade = (lod == 0 ? Field.Step(0.858f, 0.880f, z) : Field.Step(0.850f, 0.890f, z)) * (1f - Field.Step(1.00f, 1.32f, z)) * Field.Step(0.28f, 0.40f, y) * (1f - Field.Step(0.80f, 0.90f, y));
                float u = y - 0.868f, edge = (lod == 0 ? Field.Step(-0.007f, 0.019f, u) : Field.Step(-0.012f, 0.030f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.075f) * (1f - Field.Step(0.055f, 0.115f, u)), back = (1f - Field.Step(-0.75f, -0.30f, z)) * Field.Step(-2.32f, -2.05f, z);
                return d - 0.012f * blade + 0.017f * edge * back + 0.012f * Field.Bell(y - 0.520f, 0.120f) * (1f - Field.Step(0.42f, 0.78f, Mathf.Abs(z)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.655f, 0.988f, 0.014f, 0.215f, 1.222f, 0.04f, 0.050f, 1.266f, 0.08f, -0.500f, 1.262f, 0.015f, -0.560f, 0.990f, 0.015f);
            static readonly Outline Quarter = new Outline(-0.645f, 0.993f, 0.015f, -0.590f, 1.258f, 0.016f, -0.780f, 1.230f, 0.04f, -1.165f, 1.092f, 0.016f, -1.010f, 1.070f, 0.018f, -0.925f, 0.998f, 0.018f);
            static readonly Outline Pillar = new Outline(-0.549f, 0.978f, 0f, -0.657f, 0.978f, 0f, -0.601f, 1.272f, 0f, -0.489f, 1.274f, 0f);
            static readonly Outline Door = new Outline(0.700f, 0.290f, 0.05f, 0.735f, 0.66f, 0.4f, 0.695f, 0.980f, 0.02f, 0.222f, 1.230f, 0.04f, 0.050f, 1.274f, 0.08f, -0.542f, 1.270f, 0.004f, -0.604f, 0.978f, 0.2f, -0.640f, 0.72f, 0.3f, -0.590f, 0.290f, 0.05f);
            static readonly Outline Handle = new Outline(-0.345f, 0.800f, 0.012f, -0.345f, 0.840f, 0.012f, -0.560f, 0.843f, 0.012f, -0.560f, 0.803f, 0.012f);
            static readonly Outline Gill = new Outline(0.780f, 0.430f, 0.008f, 0.852f, 0.424f, 0.006f, 0.858f, 0.790f, 0.006f, 0.795f, 0.800f, 0.010f);
            static readonly Outline Fuel = new Outline(-1.600f, 0.880f, 0.022f, -1.740f, 0.880f, 0.022f, -1.740f, 0.985f, 0.022f, -1.600f, 0.985f, 0.022f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.585f, 0.612f, 0.014f, 0.760f, 0.592f, 0.03f, 0.98f, 0.600f, 0f, 0.98f, 0.930f, 0f, 0.740f, 0.830f, 0.05f, 0.600f, 0.690f, 0.020f), LampSide = new Outline(2.55f, 0.45f, 0f, 2.55f, 1.05f, 0f, 1.660f, 0.905f, 0.012f, 1.880f, 0.690f, 0.03f, 2.05f, 0.56f, 0f);
            static readonly Outline Grille = new Outline(-0.5f, 0.278f, 0f, 0.440f, 0.278f, 0.025f, 0.520f, 0.420f, 0.030f, 0.470f, 0.655f, 0.022f, -0.5f, 0.668f, 0f), Corner = new Outline(0.620f, 0.290f, 0.018f, 0.830f, 0.300f, 0.025f, 0.815f, 0.480f, 0.025f, 0.635f, 0.455f, 0.018f);
            static readonly Outline Screen = new Outline(-0.5f, 0.988f, 0f, 0.38f, 0.982f, 1f, 0.690f, 0.965f, 0.024f, 0.575f, 1.262f, 0.040f, 0.30f, 1.290f, 1f, -0.5f, 1.296f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.700f, 0f, 0.300f, 0.700f, 0.035f, 0.345f, 0.900f, 0.02f, 0.352f, 0.948f, 0.02f, 0.735f, 0.952f, 0.02f, 0.735f, 1.50f, 0f, -0.5f, 1.50f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.820f, 0.10f, 0f, 0.775f, 0.392f, 0.030f, 0.310f, 0.402f, 0.03f, 0.270f, 0.440f, 0.03f, -0.5f, 0.444f, 0f);
            // from above (|x|, z)
            static readonly Outline Duct = new Outline(0.235f, 1.395f, 0.012f, 0.360f, 1.375f, 0.014f, 0.350f, 1.455f, 0.014f, 0.245f, 1.470f, 0.012f), BackGlass = new Outline(-0.5f, -0.860f, 0f, 0.480f, -0.895f, 0.08f, 0.535f, -1.12f, 0.6f, 0.505f, -1.400f, 0.08f, -0.5f, -1.450f, 0f);
            static readonly (float x, float y, float r)[] Rings = { (0.700f, 0.838f, 0.082f), (0.485f, 0.838f, 0.072f) };

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.35f, 0.27f), new Vector2(2.30f, 0.64f), new Vector2(2.07f, 0.79f), new Vector2(0.80f, 0.96f), new Vector2(0.15f, 1.33f), new Vector2(-0.14f, 1.37f), new Vector2(-0.75f, 1.32f), new Vector2(-1.54f, 1.05f), new Vector2(-2.25f, 1.01f), new Vector2(-2.34f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.98f, 0.10f, -2.37f), new Vector3(0.98f, 1.39f, 2.38f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.87f, 0.60f, 0.71f) }, { "Door_FR", new Vector3(0.87f, 0.60f, 0.71f) }, { "Boot", new Vector3(0f, 1.020f, -1.600f) }, { "Bonnet", new Vector3(0f, 0.945f, 0.88f) }, { "Handle_L", new Vector3(-0.900f, 0.822f, -0.355f) }, { "Handle_R", new Vector3(0.900f, 0.822f, -0.355f) },
            };
            public override Vector3 Eye => new Vector3(-0.370f, 1.110f, -0.18f);
            public override Vector3 HeadLamp => new Vector3(0.72f, 0.690f, 2.15f);
            public override Vector3 TailLamp => new Vector3(0.700f, 0.838f, -2.28f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.620f, 0.285f, -2.318f), new Vector3(-0.470f, 0.285f, -2.330f), new Vector3(0.470f, 0.285f, -2.330f), new Vector3(0.620f, 0.285f, -2.318f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.050f;
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp");
                Area(FrontLine(Grille, 1.9f), DARK, 0.002f, null, Paint, "grille", 0.016f, UNDER, new Vector3(0, 0, far)); Area(FrontLine(Corner, 1.8f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, far));
                if (lod < 2) Area(Sym(p => Mathf.Max(Duct.D(p.x, p.z), 0.7f - p.y)), DARK, 0.002f, null, Paint, "duct", 0.012f, UNDER, new Vector3(0, -0.022f, 0));
                Pane(FrontLine(Screen, 0.0f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(BackGlass.D(p.x, p.z), 1.02f - p.y)), 0.024f, "backglass", TRIM);
                // rings of light, with a body-coloured middle
                foreach (var (x, y, r) in Rings) { var ring = Round(new Vector2(x, y), r, true); if (lod < 2) Area(In(ring, -0.007f), TRIM, 0.002f, null, Paint, "bezel", 0.008f, UNDER); Area(ring, TAIL, 0f, Inset(-0.004f), q => q.tag == "bezel" || Paint(q), "lamp", 0.008f, TRIM); Area(In(ring, 0.034f), lod == 2 ? PAINT : TRIM, 0f, null, Tag("lamp"), "eye", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(SideLine(Gill, 0.5f), DARK, 0.002f, null, Paint, "gill", 0.012f, UNDER, new Vector3(lod == 2 ? -0.006f : -0.022f, 0, 0));
                Area(RearLine(Diffuser, -1.90f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.225f, Mathf.Max(Mathf.Abs(p.z) - 0.935f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.018f), Paint, "skirt", 0.020f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.15f * p.x * p.x - 0.838f) - 0.016f, Mathf.Max(p.x - 0.65f, 0.84f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.560f, 1.80f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.680f, p.z + 1.80f), null, q => Skin(q) && q.mat == PAINT, 0.003f); foreach (int sd in new[] { -1, 1 }) { int s = sd; Shut(p => p.x * s > 0f ? Mathf.Max(Handle.D(p.z, p.y), 0.5f - p.x * s) : 0.5f, s < 0 ? "Handle_L" : "Handle_R", q => Skin(q) && q.mat == PAINT, 0.003f, 0.010f); } }
                PipeHoles(0.066f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.590f)), "Boot", "lamp", "bezel", "eye", "backglass");
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.720f, 0.570f, (p.z - 0.87f) / 1.25f), Mathf.Max(0.866f - p.z - 0.15f * p.x * p.x, 0.700f - p.y))), "Bonnet", q => Skin(q) && (q.mat == PAINT || q.tag == "duct"), 0.004f, 0.02f);
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("satintrim", () => GenAssets.Lit("Car_TrimSatin", new Color(0.50f, 0.51f, 0.52f), TextureGen.PaintDetail(), 4f, 0.95f, 0.66f, 0.2f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimgrey", () => GenAssets.Lit("Car_RimGrey", new Color(0.27f, 0.275f, 0.285f), TextureGen.PaintDetail(), 2f, 0.92f, 0.62f, 0.14f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod == 0) HexMesh("Body", UNDER, Grille, 0.0225f, 0.010f, (x, y) => On(x, y, 0.030f), 0.284f, 0.664f, 0.53f, 0.0026f);
                else if (lod == 1) foreach (float y in new[] { 0.32f, 0.38f, 0.44f, 0.50f, 0.56f, 0.62f }) { var l = new List<Vector3>(); float x1 = Span(Grille, y, 0.014f); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * x1, y, 0.026f)); Slat("Body", UNDER, l, 0.007f, 0.014f, Vector3.forward); }
                // the V of satin metal: down the sides of the opening, then across its middle
                {
                    var l = new List<Vector3>(); var pts = new[] { (0.478f, 0.664f), (0.395f, 0.585f), (0.312f, 0.506f), (0.272f, 0.472f), (0.215f, 0.456f), (0.110f, 0.452f), (0f, 0.451f) };
                    foreach (var (x, y) in pts) l.Add(On(-x, y, lod == 2 ? -0.004f : 0.004f)); for (int i = pts.Length - 2; i >= 0; i--) l.Add(On(pts[i].Item1, pts[i].Item2, lod == 2 ? -0.004f : 0.004f)); Slat("Body", ACCENT, l, 0.027f, 0.030f, Vector3.forward);
                    var h = Hit(Whole, new Vector3(0, 0.560f, 2.9f), Vector3.back); Badge("Body", h, Vector3.forward, new Vector2(0.120f, 0.056f), 0.35f, Vector3.up);
                }
                if (lod < 2) foreach (int sd in new[] { -1, 1 })
                {
                    // the zigzag of light, and three projectors up the lamp
                    var l = new List<Vector3>(); foreach (var (x, y) in new[] { (0.622f, 0.640f), (0.700f, 0.628f), (0.690f, 0.690f), (0.778f, 0.680f), (0.772f, 0.750f), (0.842f, 0.746f) }) l.Add(On(sd * x, y, 0.014f)); for (int i = 0; i < l.Count - 1; i++) In("Body").Tube(HEAD, new List<Vector3> { l[i], (l[i] + l[i + 1]) * 0.5f - Vector3.forward * 0.001f, l[i + 1] }, 0.0054f, lod == 0 ? 8 : 4, 1, new Vector2(0.5f, 0.95f));
                    foreach (var (x, y, r) in new[] { (0.655f, 0.668f, 0.021f), (0.738f, 0.720f, 0.021f), (0.806f, 0.782f, 0.018f) }) { var h = On(sd * x, y, 0.022f); RoundLamp(h, r, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.35f)), 0.024f); }
                    foreach (float y in lod == 0 ? new[] { 0.330f, 0.370f, 0.410f } : new[] { 0.370f }) { l = new List<Vector3>(); for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(0.645f, 0.805f, k / 5f), y, 0.026f)); Slat("Body", UNDER, l, 0.006f, 0.018f, Vector3.forward); }
                }
                Lip(0.172f, 0.780f, true, 0.040f, 0.026f, PAINT);
                // the fixed wing: a blade in body colour on two broad feet, a red light in its rear edge
                Blade("Boot", PAINT, 0.760f, 1.128f, -2.120f, 0.225f, 0.028f, 6f, -0.035f, 0.045f, 0.90f); if (lod < 2) Pad("Boot", TAIL, new Vector3(0, 1.134f, -2.231f), new Vector3(0.260f, 0.010f, 0.012f), 0.3f, null, 14, 6);
                foreach (int sd in new[] { -1, 1 }) Fin("Boot", PAINT, sd * 0.560f, 0.034f, new[] { (-2.040f, 1.108f), (-2.205f, 1.122f) }, new[] { (-1.985f, 0.985f), (-2.215f, 0.975f) }, sd * 0.25f);
                if (lod < 2) foreach (float x in new[] { -0.30f, -0.15f, 0f, 0.15f, 0.30f }) Fin("Body", UNDER, x, 0.012f, new[] { (-2.060f, 0.310f), (-2.325f, 0.375f) }, new[] { (-2.060f, 0.190f), (-2.335f, 0.222f) });
                NumberPlate(0.800f, 0.42f, 0.115f, 0.006f, "Boot"); { var h = Hit(new Vector3(0, 0.915f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.085f, 0.040f), 0.35f, Vector3.up); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.61f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.60f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.950f, -1.38f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                DoorMirrors(new Vector2(0.545f, 0.985f), new Vector3(0.195f, 0.128f, 0.110f), PAINT, 0.035f, 0.42f);
                Tailpipes(0.061f, new Vector3(0f, 0.300f, -2.05f), new Vector3(1.24f, 0.15f, 0.30f)); WiperPair(0.998f, 0.790f, (-0.58f, -0.02f, -0.47f), (-0.02f, 0.57f, 0.10f));
                if (lod == 2) SideStrip(TRIM, 0.090f, (-0.604f, 0.992f), (-0.576f, 1.125f), (-0.545f, 1.260f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.910f, df = 0.45f;
                    StandardCabin(new CabinPlan { floor = 0.225f, seatX = 0.370f, seatY = 0.066f, seatZ = 0.00f, half = 0.800f, dashTop = dt, dashFront = df, dashBack = 0.76f, bulkhead = 0.84f, scuttle = 0.950f, sill = 0.950f, doorFront = 0.80f, doorBack = -0.570f, roof = 1.310f, headerZ = 0.11f, benchZ = -0.84f, benchY = 0.20f, shelfY = 0.950f, shelfBack = -1.45f, archZ = -1.39f, benchHalf = 0.59f, rearSill = 0.92f, wheelR = 0.184f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 3, tunnel = 0.23f, lever = 0.060f });
                    // the display in the middle, turned towards the driver, with a row of round vents below it
                    var mb = In("Body"); var q = Quaternion.Euler(9f, -13f, 0); var c = new Vector3(0.010f, dt - 0.010f, df - 0.030f); RoundBox(mb, INTERIOR, c + q * new Vector3(0, 0, 0.045f), new Vector3(0.30f, 0.175f, 0.090f), q, 0.22f, 24, 8); RoundBox(mb, TRIM, c, new Vector3(0.262f, 0.142f, 0.014f), q, 0.12f, 20, 6); RoundBox(mb, DARK, c + q * new Vector3(0, 0, -0.005f), new Vector3(0.226f, 0.118f, 0.010f), q, 0.08f, 20, 6);
                    foreach (var (x, y, w) in new[] { (-0.075f, 0.030f, 0.050f), (-0.075f, -0.005f, 0.050f), (0.040f, 0.030f, 0.075f), (0.040f, 0.005f, 0.055f), (0.040f, -0.020f, 0.085f) }) RoundBox(mb, REV, c + q * new Vector3(x, y, -0.0105f), new Vector3(w, 0.006f, 0.001f), q, 0.3f, 8, 4);
                }
                else CabinFar(0.90f, 0.370f, 0.975f, -0.33f, 0.66f, -1.38f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // twenty-inch forged alloys with fifteen spokes
            static readonly Outline Window = new Outline(0.092f, -0.0090f, 0.006f, 0.218f, -0.0345f, 0.009f, 0.234f, 0f, 0.24f, 0.218f, 0.0345f, 0.009f, 0.092f, 0.0090f, 0.006f);
            static readonly Outline Far = new Outline(0.092f, -0.0150f, 0.006f, 0.218f, -0.0550f, 0.009f, 0.234f, 0f, 0.24f, 0.218f, 0.0550f, 0.009f, 0.092f, 0.0150f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, lod == 0 ? Window : Far, lod == 0 ? 15 : 10, (r, w, r1) => w * 0.74f - 0.028f * Field.Step(0.040f, 0.135f, r) + 0.018f * Field.Step(0.170f, 0.236f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.035f, 0.010f, RIM, 0.009f, true);
        }
    }
}
