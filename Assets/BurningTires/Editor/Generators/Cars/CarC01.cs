using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C01: a very low, liquid coupe without one straight line: an hourglass from above, widest at the
        // rear wheels; wing tops higher than the bonnet; pop-up lamps under curved lids; a small bubble
        // of a cabin that runs into a curved glass hatch; round tail lamps in a dark panel.
        sealed class CarC01 : Coach
        {
            public CarC01(CarSpec s) : base(s)
            {
                Top = new Cv(2.20f, 0.425f, 2.05f, 0.516f, 1.9f, 0.588f, 1.73f, 0.650f, 1.4f, 0.717f, 1.0f, 0.778f, 0.6f, 0.832f, 0.44f, 0.850f, 0.2f, 0.850f, -0.4f, 0.850f, -1.0f, 0.858f, -1.5f, 0.858f, -1.74f, 0.852f, -1.95f, 0.838f, -2.09f, 0.818f, -2.25f, 0.775f);
                Roof = new Cv(0.3f, 1.085f, 0.1f, 1.165f, -0.07f, 1.212f, -0.29f, 1.232f, -0.5f, 1.213f, -0.72f, 1.170f, -1.05f, 1.082f, -1.4f, 0.974f, -1.74f, 0.845f, -1.95f, 0.755f);
                Under = new Cv(2.2f, 0.175f, 1.7f, 0.138f, 1.2f, 0.126f, 0f, 0.124f, -1.2f, 0.128f, -1.8f, 0.180f, -2.25f, 0.245f);
                Plan = new Cv(2.2f, 0.690f, 1.9f, 0.785f, 1.6f, 0.852f, 1.21f, 0.863f, 0.8f, 0.846f, 0.3f, 0.824f, -0.1f, 0.822f, -0.6f, 0.840f, -1.21f, 0.870f, -1.6f, 0.858f, -1.9f, 0.806f, -2.2f, 0.720f);
                Front = new Cv(0.13f, 2.060f, 0.20f, 2.098f, 0.27f, 2.113f, 0.38f, 2.102f, 0.48f, 2.066f, 0.58f, 2.000f, 0.68f, 1.890f);
                Rear = new Cv(0.20f, 2.120f, 0.34f, 2.173f, 0.50f, 2.168f, 0.65f, 2.150f, 0.79f, 2.130f, 0.90f, 2.100f);
                GlassFoot = new Cv(0.6f, 0.625f, 0.2f, 0.682f, -0.3f, 0.698f, -0.8f, 0.660f, -1.2f, 0.592f, -1.7f, 0.480f, -2.0f, 0.400f); Waist = 0.88f; GlassLean = 0.48f; GlassBulge = 0.024f;
                LineY = 0.560f; UpBow = 0.62f; LowBow = 0.16f; ArchSwell = 0.014f; SwellWide = 0.16f; ArchR = 0.359f; NoseBow = 0.30f; TailBow = 0.22f; RoofCrown = 0.13f; BonnetCrown = 0.030f;
                KTop = 0.090f; KNose = 0.080f; KCorner = 0.22f; KTail = 0.040f; KTailCorner = 0.17f; KRoof = 0.095f; KPillar = 0.080f; KScreen = 0.060f; KWaist = 0.055f; KUnder = 0.05f;
                ScreenLow = new Vector2(0.44f, 0.866f); ScreenHigh = new Vector2(-0.07f, 1.210f); ScreenBow = 0.20f; ScreenBulge = 0.014f;
            }
            protected override (int near, int mid, int far) Crisp => (60000, 20000, 3700);

            // the wing tops: soft ridges over the front wheels, higher than the bonnet between them, and hips at the rear
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.35f, 0.95f, z) * (1f - Field.Step(1.62f, 2.02f, z)), hip = (1f - Field.Step(-0.95f, -0.45f, z)) * Field.Step(-2.10f, -1.65f, z);
                float u = (ax - 0.650f) / 0.21f, v = (ax - 0.700f) / 0.20f; return d - 0.050f * front * Mathf.Exp(-u * u) - 0.016f * hip * Mathf.Exp(-v * v);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.225f, 0.892f, 0.018f, -0.030f, 1.066f, 0.07f, -0.205f, 1.118f, 0.14f, -0.590f, 1.098f, 0.030f, -0.690f, 0.896f, 0.020f);
            static readonly Outline Quarter = new Outline(-0.775f, 0.905f, 0.018f, -0.682f, 1.078f, 0.025f, -0.860f, 1.030f, 0.09f, -1.085f, 0.946f, 0.025f, -1.050f, 0.918f, 0.025f);
            static readonly Outline Pillar = new Outline(-0.675f, 0.884f, 0f, -0.790f, 0.890f, 0f, -0.690f, 1.090f, 0f, -0.575f, 1.108f, 0f);
            static readonly Outline Door = new Outline(0.415f, 0.235f, 0.07f, 0.500f, 0.56f, 0.4f, 0.335f, 0.874f, 0.04f, -0.015f, 1.088f, 0.07f, -0.205f, 1.142f, 0.14f, -0.640f, 1.118f, 0.020f, -0.745f, 0.885f, 0.2f, -0.800f, 0.66f, 0.4f, -0.690f, 0.235f, 0.08f);
            static readonly Outline Fuel = new Outline(-1.275f, 0.690f, 0.035f, -1.390f, 0.690f, 0.035f, -1.390f, 0.765f, 0.035f, -1.275f, 0.762f, 0.035f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Mouth = new Outline(-0.5f, 0.218f, 0f, 0.270f, 0.222f, 0.045f, 0.345f, 0.300f, 0.06f, 0.290f, 0.372f, 0.045f, -0.5f, 0.384f, 0f);
            static readonly Outline Corner = new Outline(0.500f, 0.345f, 0.042f, 0.735f, 0.352f, 0.044f, 0.735f, 0.442f, 0.044f, 0.500f, 0.432f, 0.042f);
            static readonly Outline Screen = new Outline(-0.5f, 0.888f, 0f, 0.32f, 0.884f, 1f, 0.630f, 0.866f, 0.035f, 0.505f, 1.112f, 0.075f, 0.27f, 1.160f, 1f, -0.5f, 1.172f, 0f);
            static readonly Outline Dark = new Outline(-0.5f, 0.606f, 0f, 0.90f, 0.606f, 0.03f, 0.90f, 0.736f, 0.03f, -0.5f, 0.736f, 0f), DarkSide = new Outline(-2.45f, 0.50f, 0f, -1.905f, 0.50f, 0f, -1.880f, 0.67f, 0.05f, -1.905f, 0.85f, 0f, -2.45f, 0.85f, 0f);
            // from above (|x|, z)
            static readonly Outline LidUp = new Outline(0.395f, 1.590f, 0.035f, 0.660f, 1.570f, 0.045f, 0.672f, 1.745f, 0.07f, 0.585f, 1.862f, 0.06f, 0.405f, 1.890f, 0.040f);
            static readonly Outline HatchGlass = new Outline(-0.5f, -0.640f, 0f, 0.440f, -0.672f, 0.10f, 0.510f, -1.12f, 0.7f, 0.462f, -1.640f, 0.13f, -0.5f, -1.720f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.585f, 0f, 0.480f, -0.622f, 0.09f, 0.560f, -1.12f, 0.6f, 0.605f, -1.720f, 0.20f, 0.660f, -2.6f, 0f, -0.5f, -2.6f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.11f, 0.27f), new Vector2(2.05f, 0.49f), new Vector2(1.73f, 0.65f), new Vector2(0.44f, 0.86f), new Vector2(-0.07f, 1.21f), new Vector2(-0.29f, 1.23f), new Vector2(-0.72f, 1.17f), new Vector2(-1.74f, 0.86f), new Vector2(-2.09f, 0.79f), new Vector2(-2.17f, 0.34f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.91f, 0.10f, -2.20f), new Vector3(0.91f, 1.26f, 2.14f));
            static readonly Vector3 Hinge = new Vector3(0.532f, 0.688f, 1.600f);
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.80f, 0.55f, 0.46f) }, { "Door_FR", new Vector3(0.80f, 0.55f, 0.46f) }, { "Hatch", new Vector3(0f, 1.195f, -0.62f) }, { "Bonnet", new Vector3(0f, 0.86f, 0.53f) }, { "Pop_L", new Vector3(-Hinge.x, Hinge.y, Hinge.z) }, { "Pop_R", Hinge },
            };
            public override float PopUp => -45f;
            public override Vector3 Eye => new Vector3(0.345f, 0.985f, -0.40f);
            public override Vector3 HeadLamp => new Vector3(0.532f, 0.775f, 1.99f);
            public override Vector3 TailLamp => new Vector3(0.58f, 0.672f, -2.09f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.470f, 0.262f, -2.165f) };

            protected override void Cuts()
            {
                Arches();
                Area(FrontLine(Mouth, 1.7f), DARK, 0.002f, null, Paint, "mouth", 0.016f, UNDER, new Vector3(0, 0, -0.055f));
                Area(FrontLine(Corner, 1.45f), IND, 0.002f, Inset(0.001f), Paint, "corner", 0.012f, TRIM); if (lod < 2) Area(Sym(p => p.x - 0.600f), REV, 0f, null, Tag("corner"), "parking", 0.006f, TRIM);
                Pane(FrontLine(Screen, -0.2f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(HatchGlass.D(p.x, p.z), 0.80f - p.y)), 0.026f, "hatchglass", TRIM);
                Area(CornerLine(Dark, DarkSide), TRIM, 0.004f, Inset(0.001f), Paint, "dark", 0.012f, UNDER);
                foreach (var (x, r) in new[] { (0.640f, 0.052f), (0.505f, 0.052f) }) { var ring = Round(new Vector2(x, 0.671f), r, true); if (lod < 2) Area(In(ring, -0.006f), CHROME, 0f, null, Tag("dark"), "ring", 0.004f, TRIM); Area(ring, TAIL, 0f, Inset(-0.003f), q => q.tag == "dark" || q.tag == "ring", "lamp", 0.006f, TRIM); }
                if (lod < 2) { Area(Round(new Vector2(0.385f, 0.671f), 0.042f, true), IND, 0f, null, Tag("dark"), "amber", 0.006f, TRIM); Area(Round(new Vector2(0.385f, 0.671f), 0.020f, true), REV, 0f, null, Tag("amber"), "white", 0.004f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                PopLids(LidUp, 0.45f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.20f * p.x * p.x - 0.478f) - 0.014f, Mathf.Max(p.x - 0.55f, 0.75f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.500f, 1.60f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.560f, p.z + 1.60f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                PipeHoles(0.056f); FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.755f - p.y)), "Hatch", "dark", "lamp", "ring", "amber", "white");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.590f, 0.352f, (p.z - 0.5f) / 1.02f), Mathf.Max(0.500f - p.z - 0.20f * p.x * p.x, Mathf.Max(p.z + 0.30f * p.x * p.x - 1.930f, 0.50f - p.y))));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                PopLamps(Hinge, new Vector2(0.200f, 0.098f), 0.112f, 0.215f, 0.232f); Well(0.412f, 0.648f, 1.605f, 1.850f, 0.500f);
                if (lod < 2) { var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) { var h = Hit(Whole, new Vector3(k / (float)n * 0.300f, 0.300f, 2.9f), Vector3.back); l.Add(h - Out(h) * 0.036f); } Slat("Body", UNDER, l, 0.008f, 0.022f, Vector3.forward); }
                { var h = Hit(new Vector3(0, 0.455f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.072f, 0.048f), 0.6f, Vector3.up); } { var h = Hit(new Vector3(0, 0.671f, -2.9f), Vector3.forward); Badge("Body", h, Out(h), new Vector2(0.066f, 0.044f), 0.6f, Vector3.up); }
                Lip(0.168f, 0.600f, true, 0.014f, 0.026f, PAINT);
                NumberPlate(0.480f, 0.40f, 0.112f, 0.006f);
                // the low wing on the hatch: a blade that bends down into the corners
                { var mb = In("Hatch"); int nx = lod == 0 ? 32 : lod == 1 ? 14 : 8; var sec = lod == 2 ? new[] { (0f, 0.4f), (0.55f, 1f), (1f, 0.1f), (0.5f, -0.6f) } : new[] { (0f, 0f), (0.03f, 0.45f), (0.18f, 0.92f), (0.42f, 1f), (0.75f, 0.62f), (1f, 0.12f), (1f, -0.10f), (0.6f, -0.45f), (0.2f, -0.62f), (0.03f, -0.42f) }; var g = new Vector3[nx + 1, sec.Length + 1]; var uv = new Vector2[nx + 1, sec.Length + 1];
                  for (int i = 0; i <= nx; i++) { float a = Mathf.Sin((i / (float)nx - 0.5f) * Mathf.PI), x = a * 0.590f, e = Field.Step(0.80f, 1f, Mathf.Abs(a)), chord = 0.150f, zf = -1.895f + 0.16f * a * a; float skin = Hit(new Vector3(x, 1.5f, zf - 0.075f), Vector3.down).y, yy = Mathf.Lerp(0.918f, skin - 0.012f, e); for (int k = 0; k <= sec.Length; k++) { var (u, v) = sec[k % sec.Length]; g[i, k] = new Vector3(x, yy + v * 0.015f + u * 0.012f * (1f - e), zf - u * chord); uv[i, k] = CLEAN; } }
                  int from = mb.v.Count; mb.Grid(PAINT, g, uv); if (mb.n[from + (nx / 2) * (sec.Length + 1) + (lod == 2 ? 1 : 3)].y < 0f) mb.FlipFrom(from, PAINT); }
                // the hidden handles: a black lever beside the window, at the rear edge of the door
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { var c = Hit(new Vector3(sd * 1.4f, 0.955f, -0.690f), Vector3.left * sd); var n = Out(c); Pad(sd < 0 ? "Door_FL" : "Door_FR", UNDER, c + n * 0.004f, new Vector3(0.012f, 0.105f, 0.026f), 0.45f, Quaternion.FromToRotation(Vector3.right * sd, n) * Quaternion.Euler(24f, 0, 0), 18, 8); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.88f, -1.55f, 0.022f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                DoorMirrors(new Vector2(0.130f, 0.888f), new Vector3(0.180f, 0.108f, 0.100f), PAINT, 0.028f, 0.75f);
                Tailpipes(0.052f, new Vector3(-0.40f, 0.265f, -1.88f), new Vector3(0.40f, 0.13f, 0.30f)); WiperPair(0.895f, 0.43f, (-0.02f, -0.52f, -0.10f), (0.52f, 0.02f, 0.40f));
                if (lod == 2) SideStrip(TRIM, 0.085f, (-0.730f, 0.900f), (-0.700f, 0.965f), (-0.672f, 1.020f), (-0.652f, 1.060f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, floor = 0.185f, seatX = 0.345f, seatY = 0.030f, seatZ = -0.30f, half = 0.730f, rearSill = 0.80f, dashTop = 0.822f, dashFront = 0.03f, dashBack = 0.34f, bulkhead = 0.42f, scuttle = 0.850f, sill = 0.868f, doorFront = 0.36f, doorBack = -0.70f, roof = 1.160f, headerZ = -0.15f, bench = false, tunnel = 0.27f, lever = 0.09f, shelfBack = -1.62f, archZ = -1.21f, wheelR = 0.182f, spokes = new[] { 0f, 180f, 270f }, winder = false, dials = 5, tall = 0.94f });
                if (lod == 0) { var mb = In("Body"); RoundBox(mb, INTERIOR, new Vector3(0, 0.655f, -1.18f), new Vector3(1.04f, 0.05f, 0.88f), Quaternion.identity, 0.2f, 20, 6); RoundBox(mb, INTERIOR, new Vector3(0, 0.45f, -0.74f), new Vector3(1.10f, 0.42f, 0.05f), Quaternion.Euler(-10f, 0, 0), 0.2f, 18, 6); RoundBox(mb, INTERIOR, new Vector3(0.115f, 0.700f, 0.02f), new Vector3(0.050f, 0.24f, 0.26f), Quaternion.Euler(-8f, 14f, 0), 0.35f, 16, 8); } // the luggage floor, and the side of the dash that wraps round the driver
                else CabinFar(0.82f, 0.345f, 0.87f, -0.56f, 0.30f, -1.40f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // sixteen-inch alloy: five thin spokes that curve in and out again
            static readonly Outline Window = new Outline(0.060f, -0.027f, 0.012f, 0.150f, -0.089f, 0.024f, 0.182f, 0f, 0.19f, 0.150f, 0.089f, 0.024f, 0.060f, 0.027f, 0.012f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.66f - 0.024f * Field.Step(0.030f, 0.105f, r) + 0.020f * Field.Step(0.115f, 0.182f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.147f, 0.030f, 0.010f, RIM, 0.010f, true);
        }
    }
}
