using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D04: a wedge of an open two-seater: very long bonnet, cabin behind the middle of the car, a
        // short high tail. One strong crease climbs from behind the front wheel to the tail lamp; narrow
        // pointed lamps, no grille above the bumper, two hoops behind the seats.
        sealed class CarD04 : Roadster
        {
            public CarD04(CarSpec s) : base(s)
            {
                Top = new Cv(2.00f, 0.500f, 1.93f, 0.560f, 1.80f, 0.640f, 1.62f, 0.712f, 1.3f, 0.776f, 0.9f, 0.836f, 0.5f, 0.888f, 0.29f, 0.912f, 0f, 0.896f, -0.4f, 0.890f, -0.9f, 0.906f, -1.15f, 0.922f, -1.5f, 0.926f, -1.98f, 0.905f, -2.2f, 0.885f);
                Roof = new Cv(0f, 1.190f, -0.16f, 1.261f, -0.37f, 1.2845f, -0.55f, 1.270f, -0.74f, 1.220f, -0.90f, 1.130f, -1.15f, 0.938f, -1.35f, 0.775f);
                Under = new Cv(2.0f, 0.180f, 1.6f, 0.142f, 1.1f, 0.132f, 0f, 0.130f, -1.1f, 0.132f, -1.6f, 0.175f, -2.15f, 0.240f);
                Plan = new Cv(2.0f, 0.770f, 1.6f, 0.832f, 1.2f, 0.852f, 0.6f, 0.853f, 0f, 0.855f, -0.6f, 0.859f, -1.2f, 0.864f, -1.7f, 0.846f, -2.15f, 0.785f);
                Front = new Cv(0.13f, 1.960f, 0.20f, 1.992f, 0.28f, 1.997f, 0.42f, 1.978f, 0.55f, 1.930f, 0.65f, 1.850f, 0.75f, 1.690f);
                Rear = new Cv(0.20f, 2.090f, 0.36f, 2.148f, 0.50f, 2.138f, 0.65f, 2.112f, 0.80f, 2.090f, 0.90f, 2.060f, 1.0f, 2.00f);
                GlassFoot = new Cv(0.4f, 0.675f, 0.1f, 0.706f, -0.5f, 0.706f, -0.9f, 0.672f, -1.25f, 0.600f); Waist = 0.87f; GlassLean = 0.42f; GlassBulge = 0.012f;
                LineY = 0.60f; UpBow = 0.50f; LowBow = 0.14f; ArchSwell = 0.012f; SwellWide = 0.12f; ArchR = 0.359f; NoseBow = 0.21f; TailBow = 0.13f; RoofCrown = 0.11f; BonnetCrown = 0.030f;
                KTop = 0.045f; KNose = 0.050f; KCorner = 0.15f; KTail = 0.035f; KTailCorner = 0.10f; KRoof = 0.08f; KPillar = 0.045f; KScreen = 0.045f; KWaist = 0.010f; KUnder = 0.04f;
                ScreenLow = new Vector2(0.29f, 0.914f); ScreenHigh = new Vector2(-0.16f, 1.262f); ScreenBow = 0.14f; ScreenBulge = 0.006f;
            }
            protected override (int near, int mid, int far) Crisp => (60000, 19500, 3600);

            // the crease, climbing to the tail lamp
            static readonly Cv Line = new Cv(1.0f, 0.590f, 0.5f, 0.634f, 0f, 0.676f, -0.6f, 0.722f, -1.2f, 0.764f, -1.8f, 0.798f, -2.2f, 0.815f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z;
                if (ax > 0.5f && y > 0.5f && y < 1.0f && z < 1.0f) { float u = y - Line[z], w = 1f - Field.Step(0.55f, 0.92f, z); d += 0.013f * w * (lod == 0 ? Field.Step(-0.003f, 0.012f, u) : Field.Step(-0.012f, 0.030f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.085f) * (1f - Field.Step(0.055f, 0.120f, u)); d += 0.006f * w * Field.Bell(u + 0.10f, 0.07f) * (1f - Field.Step(-0.75f, -0.45f, -z)); }
                return d;
            }

            // side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.175f, 0.925f, 0.015f, -0.165f, 1.150f, 0.04f, -0.235f, 1.170f, 0.08f, -0.620f, 1.168f, 0.04f, -0.735f, 0.925f, 0.025f);
            static readonly Outline Door = new Outline(0.320f, 0.250f, 0.05f, 0.395f, 0.60f, 0.3f, 0.340f, 0.900f, 0.03f, 0.300f, 1.03f, 0f, -0.600f, 1.03f, 0f, -0.640f, 0.80f, 0.3f, -0.600f, 0.250f, 0.06f);
            static readonly Outline Fuel = new Outline(-1.160f, 0.782f, 0.02f, -1.290f, 0.790f, 0.02f, -1.290f, 0.880f, 0.02f, -1.160f, 0.874f, 0.02f);
            static readonly Outline Handle = new Outline(-0.360f, 0.738f, 0.018f, -0.360f, 0.782f, 0.018f, -0.530f, 0.794f, 0.018f, -0.530f, 0.750f, 0.018f);
            // front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.452f, 0.560f, 0.014f, 0.95f, 0.606f, 0.04f, 0.95f, 0.735f, 0.05f, 0.760f, 0.722f, 0.15f, 0.560f, 0.634f, 0.050f), LampSide = new Outline(2.15f, 0.40f, 0f, 2.15f, 0.90f, 0f, 1.400f, 0.762f, 0.02f, 1.560f, 0.655f, 0.05f, 1.78f, 0.45f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.198f, 0f, 0.462f, 0.198f, 0.018f, 0.395f, 0.372f, 0.026f, -0.5f, 0.380f, 0f);
            static readonly Outline Pocket = new Outline(0.560f, 0.218f, 0.014f, 0.690f, 0.236f, 0.016f, 0.672f, 0.350f, 0.018f, 0.520f, 0.334f, 0.016f);
            static readonly Outline Screen = new Outline(-0.5f, 0.938f, 0f, 0.34f, 0.934f, 1f, 0.655f, 0.914f, 0.030f, 0.535f, 1.196f, 0.040f, 0.28f, 1.214f, 1f, -0.5f, 1.218f, 0f);
            static readonly Outline Plastic = new Outline(-0.5f, 0.972f, 0f, 0.425f, 0.972f, 0.05f, 0.370f, 1.142f, 0.05f, -0.5f, 1.154f, 0f);
            static readonly Outline Tails = new Outline(0.405f, 0.682f, 0.026f, 0.95f, 0.682f, 0f, 0.95f, 0.808f, 0f, 0.430f, 0.802f, 0.040f), TailSide = new Outline(-2.35f, 0.60f, 0f, -1.960f, 0.62f, 0f, -1.880f, 0.752f, 0.03f, -1.945f, 0.860f, 0.03f, -2.35f, 0.90f, 0f);
            static readonly Outline Recess = new Outline(-0.5f, 0.420f, 0f, 0.300f, 0.420f, 0.03f, 0.275f, 0.572f, 0.03f, -0.5f, 0.572f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.99f, 0.28f), new Vector2(1.93f, 0.55f), new Vector2(1.62f, 0.71f), new Vector2(0.29f, 0.91f), new Vector2(-0.16f, 1.26f), new Vector2(-0.37f, 1.28f), new Vector2(-0.74f, 1.22f), new Vector2(-1.15f, 0.94f), new Vector2(-1.98f, 0.90f), new Vector2(-2.14f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.90f, 0.11f, -2.17f), new Vector3(0.90f, 1.30f, 2.01f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.83f, 0.55f, 0.36f) }, { "Door_FR", new Vector3(0.83f, 0.55f, 0.36f) }, { "Boot", new Vector3(0f, 0.92f, -1.30f) }, { "Bonnet", new Vector3(0f, 0.895f, 0.36f) },
            };
            public override Vector3 Eye => new Vector3(-0.35f, 1.080f, -0.46f);
            static readonly Vector2[] Rounds = { new Vector2(0.488f, 0.742f), new Vector2(0.605f, 0.744f), new Vector2(0.706f, 0.746f) };
            public override Vector3 HeadLamp => new Vector3(0.62f, 0.635f, 1.80f);
            public override Vector3 TailLamp => new Vector3(0.60f, 0.744f, -2.06f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.520f, 0.292f, -2.140f), new Vector3(0.520f, 0.292f, -2.140f) };

            protected override void Cuts()
            {
                Arches(); if (lod == 0) Mark(Sym(p => p.x < 0.6f || p.z > 0.95f ? 0.05f : p.y - Line[p.z] - 0.004f));
                SoftTop(DoorGlass, Plastic, 0.045f);
                Pane(FrontLine(Screen, -0.45f), 0.014f, "screen", UNDER);
                ClearLamp(CornerLine(Lamp, LampSide), DARK, 0.045f, "headlamp"); if (lod == 2) Area(Sym(p => Mathf.Max(p.x - 0.74f, 0.500f - p.x)), HEAD, 0f, null, Tag("headlamp"), "lit");
                if (lod < 2) Area(Sym(p => 0.735f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Intake, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.055f)); Area(FrontLine(Pocket, 1.6f), DARK, 0.002f, null, Paint, "pocket", 0.012f, UNDER, new Vector3(0, 0, -0.035f));
                if (lod < 2) ClearLamp(CornerLine(Tails, TailSide), CHROME, 0.030f, "lamp"); else Area(CornerLine(Tails, TailSide), TAIL, 0f, null, Paint, "lamp");
                if (lod < 2) { var dip = RearLine(Recess, -1.9f); Area(dip, PAINT, 0f, Raised(dip, -0.014f, 0.022f), Paint, "recess"); }
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.520f, 1.50f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.625f, p.z + 1.58f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                PipeHoles(0.040f); FuelFlap(Fuel, -1); DoorPair(Door, "F", 0.004f, q => q.tag != "wframe" && q.tag != "screen" && q.tag != "glass");
                Lid(Sym(p => Field.Max(Mathf.Max(p.x - 0.62f - 0.04f * (p.z + 1.3f), 0.640f - p.y), p.z + 1.310f - 0.10f * p.x * p.x, 0.06f)), "Boot", "lamp", "cover", "wframe", "recess");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.705f, 0.590f, (p.z - 0.4f) / 1.3f), Mathf.Max(0.372f - p.z - 0.14f * p.x * p.x, 0.600f - p.y)));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[CLOTH] = Shared("canvas", () => GenAssets.Lit("Car_Canvas", new Color(0.055f, 0.055f, 0.058f), TextureGen.Fabric(), 9f, 0f, 0.35f, 0.8f));
                m[ACCENT] = Shared("leatherred", () => GenAssets.Lit("Car_LeatherRed", new Color(0.45f, 0.028f, 0.032f), TextureGen.Fabric(), 5f, 0f, 0.55f, 0.35f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                if (lod < 2)
                {
                    Reflector(new Vector2(0.610f, 0.630f), 0.030f, 0.014f, 0.026f); Reflector(new Vector2(0.690f, 0.655f), 0.026f, 0.013f, 0.022f);
                    // round lamps inside the slim ones: two red, one amber and white
                    for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < 3; i++) { var h = Hit(Whole, new Vector3(sd * Rounds[i].x, Rounds[i].y, -2.9f), Vector3.forward); var n = Vector3.Slerp(Vector3.back, Out(h), 0.5f); float r = 0.044f; var c = h - n * 0.022f; int s = i == 0 ? REV : TAIL, seg = lod == 0 ? 28 : 12; Dish("Body", s, c, Quaternion.LookRotation(n), new[] { (r, -0.004f), (r * 0.9f, 0.004f), (r * 0.55f, 0.009f), (0f, 0.011f) }, seg, o => new Vector2(0.5f + o.x / r * 0.4f, 0.5f + o.y / r * 0.4f)); In("Body").Tube(CHROME, Circle(c, r + 0.002f, Quaternion.LookRotation(n), seg), 0.0035f, lod == 0 ? 6 : 4, 1, CLEAN); }
                    for (int sd = -1; sd <= 1; sd += 2) { var h = Hit(Whole, new Vector3(sd * 0.775f, 0.746f, -2.9f), Vector3.forward); var n = Out(h); Dish("Body", IND, h - n * 0.018f, Quaternion.LookRotation(n), new[] { (0.030f, -0.004f), (0.026f, 0.004f), (0f, 0.009f) }, lod == 0 ? 20 : 8, o => new Vector2(0.5f + o.x * 12f, 0.5f + o.y * 12f)); }
                }
                if (lod < 2) foreach (float y in new[] { 0.255f, 0.312f }) { float half = Mathf.Lerp(0.440f, 0.400f, (y - 0.198f) / 0.17f); var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) { float x = k / (float)n * half; l.Add(Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back) + Vector3.back * 0.032f); } Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                { var h = Hit(new Vector3(0, 0.560f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.058f, 0.046f), 0.35f, Vector3.up); } { var h = Hit(new Vector3(0, 0.800f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.056f, 0.044f), 0.35f, Vector3.up); }
                NumberPlate(0.495f, 0.40f, 0.112f, -0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 1) Lining(0.90f, -0.45f, 0.012f, q => q.tag == "wframe"); if (lod == 0) Lining(0.90f, -1.30f, 0.012f, q => q.tag == "canvas" || q.tag == "wframe" || q.tag == "screen");
                Handles(Handle, PAINT, "F", 0.026f); DoorMirrors(new Vector2(0.165f, 0.905f), new Vector3(0.170f, 0.108f, 0.095f), PAINT, 0.026f, 0.62f);
                Tailpipes(0.040f, new Vector3(0f, 0.255f, -1.78f), new Vector3(0.95f, 0.11f, 0.28f)); WiperPair(0.945f, 0.30f, (-0.56f, -0.04f, -0.10f), (0.0f, 0.52f, 0.43f));
                FoldedTop(1.24f, -0.90f, 0.945f);
                // a hoop behind each seat
                foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); int n = lod == 0 ? 16 : 6; l.Add(new Vector3(sd * 0.345f - 0.155f, 0.74f, -0.800f)); for (int k = 0; k <= n; k++) { float a = Mathf.PI * (1f - k / (float)n); l.Add(new Vector3(sd * 0.345f + Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 0.6f) * 0.150f, 0.96f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.6f) * 0.135f, -0.775f)); } l.Add(new Vector3(sd * 0.345f + 0.155f, 0.74f, -0.800f)); In("Body").Tube(TRIM, l, 0.019f, lod == 0 ? 10 : 5, 2); }
                var cabin = Here();
                if (lod == 0)
                {
                    StandardCabin(new CabinPlan { floor = 0.190f, seatX = 0.350f, seatY = 0.020f, seatZ = -0.32f, half = 0.750f, tall = 0.92f, cloth = ACCENT, card = ACCENT, dashTop = 0.850f, dashFront = 0.04f, dashBack = 0.31f, bulkhead = 0.36f, scuttle = 0.888f, sill = 0.862f, doorFront = 0.34f, doorBack = -0.58f, roof = 1.205f, headerZ = -0.21f, bench = false, knobR = 0.021f, wheelR = 0.178f, spokes = new[] { 0f, 180f, 270f }, shelfBack = -1.24f, vents = true, tunnel = 0.31f, lever = 0.055f, winder = false, digital = true });
                    Cockpit(0.745f, 0.19f, 0.845f, -0.755f, -1.24f);
                    // the red start button, left of the wheel
                    var b = new Vector3(-0.590f, 0.790f, 0.036f); In("Body").Cylinder(CHROME, b, b + Vector3.back * 0.006f, 0.019f, 0.019f, 20, false, true); In("Body").Cylinder(ACCENT, b, b + Vector3.back * 0.012f, 0.0145f, 0.013f, 20, false, true);
                }
                else CockpitFar(0.72f, 0.60f, 0.32f, -1.22f, 0.350f, -0.58f, 0.94f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // sixteen-inch alloy, five broad spokes
            static readonly Outline Window = new Outline(0.072f, -0.018f, 0.010f, 0.172f, -0.078f, 0.020f, 0.182f, 0f, 0.19f, 0.172f, 0.078f, 0.020f, 0.072f, 0.018f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.72f - 0.022f * Field.Step(0.035f, 0.110f, r) + 0.012f * Field.Step(0.140f, 0.182f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.140f, 0.030f, 0.010f, RIM, 0.010f, true);
        }
    }
}
