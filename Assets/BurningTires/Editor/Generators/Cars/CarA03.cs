using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A03: a low, calm two-seater with full wings higher than its nose, rounded lamps of four points set
        // in the wing tops, and two roof panels that come off. Two dark humps run back from the headrests;
        // between them two round pipes point up out of the engine deck. No pipes in the tail: slim lamps in
        // dark rims, a very large black diffuser and a wing with three heights.
        sealed class CarA03 : Coach
        {
            public CarA03(CarSpec s) : base(s)
            {
                Top = new Cv(2.42f, 0.400f, 2.32f, 0.434f, 2.15f, 0.546f, 1.95f, 0.643f, 1.6f, 0.738f, 1.365f, 0.785f, 0.97f, 0.844f, 0.6f, 0.858f, 0f, 0.860f, -0.5f, 0.868f, -1.0f, 0.890f, -1.58f, 0.908f, -1.9f, 0.880f, -2.19f, 0.832f, -2.4f, 0.790f);
                Roof = new Cv(0.46f, 1.045f, 0.28f, 1.138f, 0.14f, 1.163f, 0.04f, 1.168f, -0.15f, 1.158f, -0.42f, 1.112f, -0.8f, 1.040f, -1.2f, 0.970f, -1.58f, 0.900f, -1.9f, 0.830f, -2.2f, 0.760f);
                Under = new Cv(2.42f, 0.140f, 1.9f, 0.122f, 1.2f, 0.115f, 0f, 0.112f, -1.2f, 0.118f, -1.8f, 0.190f, -2.35f, 0.280f);
                Plan = new Cv(2.36f, 0.740f, 2.0f, 0.868f, 1.7f, 0.942f, 1.365f, 0.965f, 0.9f, 0.928f, 0.4f, 0.902f, -0.2f, 0.908f, -0.7f, 0.934f, -1.1f, 0.955f, -1.365f, 0.960f, -1.8f, 0.940f, -2.1f, 0.900f, -2.35f, 0.845f);
                Front = new Cv(0.10f, 2.290f, 0.20f, 2.365f, 0.32f, 2.358f, 0.42f, 2.324f, 0.50f, 2.230f, 0.58f, 2.095f, 0.66f, 1.90f);
                Rear = new Cv(0.20f, 2.190f, 0.35f, 2.278f, 0.55f, 2.262f, 0.72f, 2.225f, 0.82f, 2.200f, 0.88f, 2.150f, 0.94f, 2.05f);
                GlassFoot = new Cv(1.0f, 0.655f, 0.4f, 0.728f, -0.05f, 0.748f, -0.45f, 0.735f, -0.8f, 0.690f, -1.2f, 0.600f, -1.6f, 0.480f, -2.0f, 0.370f); Waist = 0.862f; GlassLean = 0.50f; GlassBulge = 0.012f;
                LineY = 0.660f; UpBow = 0.40f; LowBow = 0.13f; ArchSwell = 0.010f; SwellWide = 0.14f; ArchR = 0.390f; NoseBow = 0.260f; TailBow = 0.120f; RoofCrown = 0.110f; BonnetCrown = 0.030f;
                KTop = 0.060f; KNose = 0.060f; KCorner = 0.150f; KTail = 0.030f; KTailCorner = 0.110f; KRoof = 0.080f; KPillar = 0.060f; KScreen = 0.046f; KWaist = 0.045f; KUnder = 0.044f;
                ScreenLow = new Vector2(0.97f, 0.844f); ScreenHigh = new Vector2(0.28f, 1.138f); ScreenBow = 0.19f; ScreenBulge = 0.013f;
            }
            protected override (int near, int mid, int far) Crisp => (53000, 18200, 3700); protected override float InnerDeep => 0.040f;

            // full wings, the front ones well above the nose
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.66f, 1.10f, z) * (1f - Field.Step(1.62f, 2.15f, z)), rear = (1f - Field.Step(-1.0f, -0.5f, z)) * Field.Step(-2.2f, -1.7f, z);
                float u = (ax - 0.775f) / 0.185f, v = (ax - 0.790f) / 0.210f; return d - 0.070f * front * Mathf.Exp(-u * u) - 0.028f * rear * Mathf.Exp(-v * v);
            }
            // a hump behind each headrest, a valley between them
            protected override float House(float ax, float y, float z) { float back = (1f - Field.Step(-0.62f, -0.36f, z)) * Field.Step(-1.62f, -1.0f, z), u = (ax - 0.355f) / 0.150f, v = ax / 0.190f; return base.House(ax, y, z) + back * (0.018f * Mathf.Exp(-v * v * v * v) - 0.040f * Mathf.Exp(-u * u)); }
            // one soft crease low on the door
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.72f || y < 0.14f || z > 1.0f || z < -0.95f) return d; float u = y - (0.400f - 0.060f * z), along = (1f - Field.Step(0.55f, 0.95f, z)) * Field.Step(-0.90f, -0.55f, z);
                return d + 0.026f * along * Field.Step(-0.030f, 0.055f, u) * (1f - Field.Step(0.06f, 0.28f, u));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.680f, 0.888f, 0.015f, 0.235f, 1.052f, 0.06f, 0.050f, 1.092f, 0.14f, -0.205f, 1.076f, 0.025f, -0.370f, 0.896f, 0.030f);
            static readonly Outline Door = new Outline(0.760f, 0.262f, 0.06f, 0.825f, 0.60f, 0.4f, 0.720f, 0.872f, 0.04f, 0.244f, 1.061f, 0.06f, 0.050f, 1.102f, 0.14f, -0.222f, 1.085f, 0.015f, -0.392f, 0.892f, 0.05f, -0.450f, 0.640f, 0.2f, -0.390f, 0.262f, 0.06f);
            static readonly Outline Intake = new Outline(-0.580f, 0.370f, 0.040f, -0.545f, 0.620f, 0.14f, -0.655f, 0.788f, 0.045f, -0.880f, 0.762f, 0.060f, -0.835f, 0.580f, 0.16f, -0.720f, 0.375f, 0.040f);
            static readonly Outline Handle = new Outline(-0.170f, 0.700f, 0.014f, -0.170f, 0.738f, 0.014f, -0.340f, 0.742f, 0.014f, -0.340f, 0.704f, 0.014f);
            static readonly Outline Fuel = new Outline(0.985f, 0.700f, 0.050f, 0.870f, 0.700f, 0.050f, 0.870f, 0.810f, 0.050f, 0.985f, 0.810f, 0.050f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.560f, 0.540f, 0.055f, 0.720f, 0.500f, 0.070f, 0.868f, 0.560f, 0.060f, 0.862f, 0.670f, 0.050f, 0.740f, 0.692f, 0.080f, 0.590f, 0.640f, 0.060f);
            static readonly Outline Corner = new Outline(0.455f, 0.188f, 0.025f, 0.780f, 0.198f, 0.040f, 0.850f, 0.345f, 0.045f, 0.760f, 0.405f, 0.040f, 0.500f, 0.330f, 0.040f), Middle = new Outline(-0.5f, 0.196f, 0f, 0.335f, 0.196f, 0.020f, 0.370f, 0.248f, 0.025f, -0.5f, 0.262f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.876f, 0f, 0.36f, 0.872f, 1f, 0.640f, 0.862f, 0.030f, 0.500f, 1.062f, 0.060f, 0.26f, 1.100f, 0.9f, -0.5f, 1.108f, 0f);
            static readonly Outline Tails = new Outline(0.400f, 0.648f, 0.016f, 0.840f, 0.628f, 0.022f, 0.892f, 0.690f, 0.026f, 0.850f, 0.728f, 0.022f, 0.415f, 0.712f, 0.016f), Lit = new Outline(0.420f, 0.668f, 0.008f, 0.835f, 0.650f, 0.014f, 0.868f, 0.690f, 0.016f, 0.842f, 0.708f, 0.012f, 0.430f, 0.692f, 0.008f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.880f, 0.10f, 0f, 0.850f, 0.420f, 0.06f, 0.700f, 0.500f, 0.06f, 0.300f, 0.460f, 0.08f, -0.5f, 0.455f, 0f);
            // from above (|x|, z)
            static readonly Outline Panel = new Outline(0.024f, 0.225f, 0.008f, 0.418f, 0.188f, 0.035f, 0.446f, -0.200f, 0.030f, 0.024f, -0.222f, 0.008f);
            static readonly Outline Hump = new Outline(0.205f, -0.420f, 0.04f, 0.500f, -0.400f, 0.05f, 0.530f, -0.70f, 0.4f, 0.455f, -1.380f, 0.10f, 0.300f, -1.560f, 0.10f, 0.245f, -1.250f, 0.4f), Well = new Outline(-0.5f, -0.520f, 0f, 0.175f, -0.530f, 0.030f, 0.190f, -1.00f, 0.5f, 0.170f, -1.480f, 0.050f, -0.5f, -1.500f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.37f, 0.20f), new Vector2(2.32f, 0.42f), new Vector2(1.95f, 0.64f), new Vector2(0.97f, 0.84f), new Vector2(0.28f, 1.14f), new Vector2(0.04f, 1.17f), new Vector2(-0.42f, 1.11f), new Vector2(-1.58f, 0.91f), new Vector2(-2.19f, 0.82f), new Vector2(-2.28f, 0.35f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.0f, 0.08f, -2.30f), new Vector3(1.0f, 1.20f, 2.39f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.87f, 0.56f, 0.77f) }, { "Door_FR", new Vector3(0.87f, 0.56f, 0.77f) }, { "Bonnet", new Vector3(0f, 0.830f, 1.03f) }, { "Panel_L", new Vector3(-0.235f, 1.150f, 0f) }, { "Panel_R", new Vector3(0.235f, 1.150f, 0f) }, { "Rise_Wing", new Vector3(0f, 0.850f, -2.060f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.130f, -0.020f), -8f); public override float RiseHalf => 0.45f; public override Vector3 ExhaustWay => new Vector3(0f, 0.95f, -0.31f);
            public override Vector3 Eye => new Vector3(-0.36f, 0.965f, -0.055f);
            public override Vector3 HeadLamp => new Vector3(0.72f, 0.610f, 1.95f);
            public override Vector3 TailLamp => new Vector3(0.66f, 0.680f, -2.18f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.092f, 1.084f, -0.810f), new Vector3(0.092f, 1.084f, -0.810f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.055f;
                ClearLamp(FrontLine(Lamp, 1.45f), TRIM, 0.052f, "headlamp"); foreach (var o in new[] { Corner, Middle }) Area(FrontLine(o, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.016f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, 0.17f), 0.017f, "screen", UNDER); SidePanes(new[] { DoorGlass }, 0.012f);
                Area(SideLine(Intake, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.070f), Paint, "sideintake", 0.016f, UNDER);
                Area(TopLine(Hump, 0.88f), ACCENT, 0.003f, null, Paint, "hump", 0.010f, UNDER); Area(TopLine(Well, 0.86f), DARK, 0.002f, null, Paint, "well", 0.014f, UNDER, new Vector3(0, lod == 2 ? -0.010f : -0.050f, 0));
                if (lod < 2) Area(Sym(p => Mathf.Max(Panel.D(p.x, p.z), 1.04f - p.y)), CARBON, 0f, null, Paint, "roofpanel", 0.010f);
                Area(RearLine(Tails, -1.85f), TRIM, 0.003f, Inset(0.004f), Paint, "tailframe", 0.012f, UNDER); Area(RearLine(Lit, -1.85f), TAIL, 0f, Inset(0.001f), Tag("tailframe"), "lamp", 0.008f, TRIM);
                Area(RearLine(Diffuser, -1.75f), UNDER, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.190f - 0.020f * Mathf.Clamp01(-p.z), Mathf.Max(p.z - 0.945f, Mathf.Max(-0.925f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.016f), Paint, "skirt", 0.020f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.19f * p.x * p.x - 1.000f) - 0.014f, Mathf.Max(p.x - 0.58f, 0.76f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.455f, 1.755f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                FuelFlap(Fuel, 1); if (lod < 2) { Shut(Sym(p => Mathf.Max(Panel.D(p.x, p.z), 1.04f - p.y)), "Panel_", q => q.tag == "roofpanel", 0.004f, 0.016f); Pair("Panel_"); } DoorPair(Door);
                // the engine's cover: a line round the humps; it stays shut
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.600f, 0.660f, (-0.5f - p.z) / 1.4f), Mathf.Max(p.z + 0.445f, Mathf.Max(-1.930f - p.z, 0.82f - p.y)))), null, q => Skin(q) && q.mat == PAINT, 0.004f);
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.640f, 0.420f, (p.z - 1.0f) / 0.9f), Mathf.Max(1.038f - p.z - 0.19f * p.x * p.x, Mathf.Max(p.z + 0.25f * p.x * p.x - 1.960f, 0.45f - p.y))));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("glossblack", () => GenAssets.Lit("Car_GlossBlack", new Color(0.022f, 0.022f, 0.024f), TextureGen.PaintDetail(), 2f, 0f, 0.90f, 0.10f)); m[CLOTH] = Shared("stitchgreen", () => GenAssets.Lit("Car_StitchGreen", new Color(0.45f, 0.72f, 0.07f), TextureGen.Fabric(), 9f, 0f, 0.35f, 0.3f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimgrey", () => GenAssets.Lit("Car_RimGrey", new Color(0.27f, 0.275f, 0.285f), TextureGen.PaintDetail(), 2f, 0.92f, 0.62f, 0.14f));
            public override bool CentreNut => true;

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 })
                {
                    if (lod < 2)
                    {
                        // four points of light round a middle, on a dark plate
                        foreach (var (x, y) in new[] { (0.668f, 0.572f), (0.782f, 0.566f), (0.674f, 0.640f), (0.788f, 0.640f) }) Reflector(new Vector2(x, y), 0.0235f, 0.020f, 0.024f, false, CHROME); if (sd > 0) { }
                        foreach (float y in lod == 0 ? new[] { 0.240f, 0.285f, 0.330f } : new[] { 0.26f, 0.32f }) { float x0 = Mathf.Lerp(0.470f, 0.515f, (y - 0.19f) / 0.14f), x1 = Span(Corner, y, 0.012f, 0.6f); var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) l.Add(On(sd * Mathf.Lerp(x0, x1, k / 4f), y, 0.026f)); Slat("Body", UNDER, l, 0.007f, 0.024f, Vector3.forward); }
                    }
                    // the pipes: wide round mouths out of the deck, leaning a little back
                    var way = ExhaustWay.normalized; var e = new Vector3(sd * 0.092f, 1.084f, -0.810f); int seg = lod == 0 ? 36 : lod == 1 ? 16 : 10; var mb = In("Body"); const float r = 0.0560f;
                    mb.Cylinder(CHROME, e - way * (lod == 2 ? 0.06f : 0.16f), e, r, r, seg, false, false); if (lod < 2) { mb.Tube(CHROME, Circle(e, r - 0.0015f, Quaternion.LookRotation(way), seg), 0.0040f, lod == 0 ? 8 : 4, 1); mb.Cylinder(UNDER, e - way * 0.12f, e, r - 0.005f, r - 0.005f, seg, false, false, true); mb.Disc(DARK, e - way * 0.085f, way, r - 0.004f, seg); } else mb.Disc(DARK, e - way * 0.002f, way, r, seg);
                }
                // ribs over the engine, behind the pipes
                if (lod < 2) { int n = lod == 0 ? 7 : 4; for (int i = 0; i < n; i++) { float z = Mathf.Lerp(-0.960f, -1.430f, i / (n - 1f)); var l = new List<Vector3>(); for (int k = -3; k <= 3; k++) l.Add(Hit(new Vector3(k / 3f * 0.160f, 1.6f, z), Vector3.down) + Vector3.down * 0.008f); Slat("Body", UNDER, l, 0.007f, 0.034f, new Vector3(0, 0.35f, 0.937f)); } foreach (float z in new[] { -0.590f, -0.640f }) { var l = new List<Vector3>(); for (int k = -3; k <= 3; k++) l.Add(Hit(new Vector3(k / 3f * 0.155f, 1.6f, z), Vector3.down) + Vector3.down * 0.008f); Slat("Body", UNDER, l, 0.007f, 0.030f, new Vector3(0, 0.35f, 0.937f)); } }
                { var h = Hit(new Vector3(0, 1.4f, 2.085f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.046f, 0.060f), 0.35f, Vector3.forward); h = Aft(0, 0.690f, 0f); Badge("Body", h, Out(h), new Vector2(0.200f, 0.026f), 0.3f, Vector3.up); }
                Lip(0.142f, 0.780f, true, 0.040f, 0.018f, UNDER);
                // the wing lies in the tail until it rises; its feet
                Blade("Rise_Wing", ACCENT, 0.640f, 0.8750f, -2.070f, 0.200f, 0.024f, 0f, -0.120f, 0.026f, 0.86f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Fin("Rise_Wing", UNDER, sd * 0.340f, 0.016f, new[] { (-2.010f, 0.868f), (-2.085f, 0.862f) }, new[] { (-1.985f, 0.700f), (-2.060f, 0.690f) });
                if (lod < 2) foreach (float x in new[] { -0.66f, -0.47f, -0.28f, -0.09f, 0.09f, 0.28f, 0.47f, 0.66f }) Fin("Body", UNDER, x, 0.012f, new[] { (-1.950f, 0.330f), (-2.225f, 0.435f) }, new[] { (-1.950f, 0.200f), (-2.250f, 0.210f) });
                NumberPlate(0.550f, 0.42f, 0.115f, 0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.870f, -0.50f, 0.020f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "roofpanel" || q.tag == "hump"));
                Handles(Handle, PAINT, "F", 0.013f); DoorMirrors(new Vector2(0.515f, 0.890f), new Vector3(0.190f, 0.112f, 0.110f), PAINT, 0.050f, 0.55f); WiperPair(0.874f, 0.960f, (-0.54f, 0.00f, -0.44f), (0.00f, 0.54f, 0.12f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.790f, df = 0.345f, fl = 0.168f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.360f, seatY = 0.012f, seatZ = -0.010f, half = 0.768f, tall = 0.88f, dashTop = dt, dashFront = df, dashBack = 0.72f, bulkhead = 0.82f, scuttle = 0.842f, sill = 0.850f, doorFront = 0.72f, doorBack = -0.365f, roof = 1.130f, headerZ = 0.19f, bench = false, shelfBack = -0.55f, wheelR = 0.174f, wheelShape = 0, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 3, stack = false, tunnel = 0.20f, lever = 0.030f, stitch = CLOTH });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.54f, -0.520f), new Vector3(1.38f, 0.74f, 0.02f)); mb.Box(INTERIOR, new Vector3(0, 0.970f, -0.520f), new Vector3(0.92f, 0.150f, 0.02f));
                    // the centre console: one bent slab that hangs clear of the floor, from the dash down between the seats, all glass on top
                    var side = new List<Vector3> { new Vector3(0, dt - 0.060f, df + 0.030f), new Vector3(0, dt - 0.110f, df - 0.055f), new Vector3(0, dt - 0.200f, df - 0.130f), new Vector3(0, dt - 0.275f, df - 0.230f), new Vector3(0, dt - 0.310f, df - 0.370f), new Vector3(0, dt - 0.318f, df - 0.560f) };
                    void Slab(int sub, float half, float lift, float thick) { var g = new Vector3[21, 6]; var t = new Vector2[21, 6]; for (int i = 0; i <= 20; i++) { float u = i / 20f * (side.Count - 1); int k = Mathf.Min((int)u, side.Count - 2); float f = u - k; Vector3 a = side[Mathf.Max(0, k - 1)], b = side[k], c = side[k + 1], e = side[Mathf.Min(side.Count - 1, k + 2)]; Vector3 At(float w) => 0.5f * (2f * b + (c - a) * w + (2f * a - 5f * b + 4f * c - e) * (w * w) + (3f * b - a - 3f * c + e) * (w * w * w)); var p = At(f); var d = (At(Mathf.Min(1f, f + 0.02f)) - At(Mathf.Max(0f, f - 0.02f))).normalized; var up = Vector3.Cross(Vector3.right, d); if (up.y < 0f) up = -up; for (int j = 0; j < 6; j++) { var (x, h) = new[] { (-1f, -1f), (-1f, 0f), (-0.94f, 1f), (0.94f, 1f), (1f, 0f), (1f, -1f) }[j]; g[i, j] = p + Vector3.right * (x * half) + up * (lift + (h > 0f ? 0f : h < 0f ? -thick : -0.006f)); t[i, j] = new Vector2(x * half, i * 0.03f); } } int from = mb.v.Count; mb.Grid(sub, g, t); if (mb.n[from + 10 * 6 + 2].y < 0f) mb.FlipFrom(from, sub); }
                    Slab(INTERIOR, 0.128f, 0f, 0.060f); Slab(ACCENT, 0.108f, 0.0035f, 0.004f); mb.Tube(CLOTH, new List<Vector3> { side[1] + new Vector3(-0.121f, 0.004f, -0.004f), side[2] + new Vector3(-0.121f, 0.005f, 0f), side[3] + new Vector3(-0.121f, 0.006f, 0f), side[4] + new Vector3(-0.121f, 0.004f, 0f), side[5] + new Vector3(-0.121f, 0.002f, 0f) }, 0.0020f, 4, 4); mb.Tube(CLOTH, new List<Vector3> { side[1] + new Vector3(0.121f, 0.004f, -0.004f), side[2] + new Vector3(0.121f, 0.005f, 0f), side[3] + new Vector3(0.121f, 0.006f, 0f), side[4] + new Vector3(0.121f, 0.004f, 0f), side[5] + new Vector3(0.121f, 0.002f, 0f) }, 0.0020f, 4, 4);
                    mb.Tube(CLOTH, new List<Vector3> { new Vector3(-0.72f, dt - 0.012f, df + 0.004f), new Vector3(0f, dt - 0.012f, df + 0.004f), new Vector3(0.72f, dt - 0.012f, df + 0.004f) }, 0.0020f, 4, 1);
                }
                else CabinFar(0.79f, 0.360f, 0.850f, -0.28f, 0.76f, -0.50f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // ten slim spokes in five open pairs, a nut in the middle
            static readonly Outline Wide = new Outline(0.076f, -0.0170f, 0.007f, 0.216f, -0.0760f, 0.012f, 0.234f, 0f, 0.24f, 0.216f, 0.0760f, 0.012f, 0.076f, 0.0170f, 0.007f), Slit = new Outline(0.102f, 0f, 0.005f, 0.220f, -0.0300f, 0.010f, 0.234f, 0f, 0.24f, 0.220f, 0.0300f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 5, (r, w, r1) => w * 0.72f - 0.026f * Field.Step(0.036f, 0.135f, r) + 0.016f * Field.Step(0.165f, 0.234f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.040f, 0.014f, RIM, 0.009f, true, "", Slit);
        }
    }
}
