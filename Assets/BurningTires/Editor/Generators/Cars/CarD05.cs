using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D05: a slim two-door coupe with a separate boot: thin tense sides, one crease that fades out
        // along the door and a second that rises over the rear wheel, pointed lamps swept far up the
        // wings, lamps at the back that narrow towards the plate, a large raised wing.
        sealed class CarD05 : Coach
        {
            public CarD05(CarSpec s) : base(s)
            {
                Top = new Cv(2.18f, 0.540f, 2.05f, 0.632f, 1.84f, 0.712f, 1.5f, 0.782f, 1.0f, 0.852f, 0.64f, 0.901f, 0.3f, 0.895f, -0.3f, 0.895f, -0.9f, 0.915f, -1.45f, 0.944f, -1.8f, 0.944f, -2.12f, 0.932f, -2.3f, 0.920f);
                Roof = new Cv(0.4f, 1.060f, 0.2f, 1.172f, 0.01f, 1.264f, -0.25f, 1.2855f, -0.5f, 1.266f, -0.74f, 1.222f, -1.1f, 1.100f, -1.45f, 0.942f, -1.7f, 0.820f);
                Under = new Cv(2.2f, 0.185f, 1.7f, 0.142f, 1.2f, 0.132f, 0f, 0.130f, -1.2f, 0.132f, -1.8f, 0.180f, -2.25f, 0.245f);
                Plan = new Cv(2.2f, 0.755f, 1.8f, 0.808f, 1.26f, 0.829f, 0.7f, 0.824f, 0f, 0.824f, -0.6f, 0.827f, -1.26f, 0.8295f, -1.8f, 0.810f, -2.25f, 0.752f);
                Front = new Cv(0.13f, 2.158f, 0.20f, 2.190f, 0.28f, 2.196f, 0.42f, 2.178f, 0.55f, 2.130f, 0.66f, 2.035f, 0.76f, 1.860f);
                Rear = new Cv(0.20f, 2.200f, 0.36f, 2.252f, 0.50f, 2.244f, 0.66f, 2.218f, 0.80f, 2.190f, 0.92f, 2.150f, 1.02f, 2.10f);
                GlassFoot = new Cv(0.7f, 0.655f, 0.3f, 0.688f, -0.4f, 0.698f, -0.9f, 0.674f, -1.4f, 0.605f, -1.8f, 0.525f); Waist = 0.92f; GlassLean = 0.42f; GlassBulge = 0.014f;
                LineY = 0.60f; UpBow = 0.42f; LowBow = 0.15f; ArchSwell = 0.017f; SwellWide = 0.11f; ArchR = 0.360f; NoseBow = 0.19f; TailBow = 0.14f; RoofCrown = 0.10f; BonnetCrown = 0.030f;
                KTop = 0.050f; KNose = 0.050f; KCorner = 0.15f; KTail = 0.030f; KTailCorner = 0.11f; KRoof = 0.070f; KPillar = 0.055f; KScreen = 0.045f; KWaist = 0.045f; KUnder = 0.04f;
                ScreenLow = new Vector2(0.64f, 0.902f); ScreenHigh = new Vector2(0.01f, 1.263f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (62000, 20000, 3700);

            // the first crease leaves the front arch and dies along the door, the second climbs over the rear wheel
            static readonly Cv First = new Cv(1.1f, 0.640f, 0.5f, 0.664f, 0f, 0.682f, -0.6f, 0.700f), Second = new Cv(-0.3f, 0.705f, -0.8f, 0.752f, -1.3f, 0.795f, -1.8f, 0.815f, -2.2f, 0.820f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.5f || y > 1.0f || z > 1.05f) return d;
                float Edge(float u) => (lod == 0 ? Field.Step(-0.003f, 0.012f, u) : Field.Step(-0.012f, 0.030f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.085f) * (1f - Field.Step(0.055f, 0.120f, u));
                float a = Field.Step(-0.35f, 0.35f, z) * (1f - Field.Step(0.75f, 0.98f, z)), b = 1f - Field.Step(-0.95f, -0.40f, z);
                if (a > 0f) d += 0.012f * a * Edge(y - First[z]); if (b > 0f) d += 0.013f * b * Edge(y - Second[z]);
                return d;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.425f, 0.930f, 0.015f, 0.060f, 1.140f, 0.05f, -0.110f, 1.182f, 0.12f, -0.545f, 1.172f, 0.016f, -0.640f, 0.936f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.708f, 0.942f, 0.016f, -0.618f, 1.162f, 0.018f, -0.810f, 1.118f, 0.08f, -1.130f, 0.985f, 0.018f, -1.090f, 0.956f, 0.02f);
            static readonly Outline Pillar = new Outline(-0.630f, 0.924f, 0f, -0.722f, 0.924f, 0f, -0.622f, 1.180f, 0f, -0.532f, 1.180f, 0f);
            static readonly Outline Door = new Outline(0.575f, 0.275f, 0.05f, 0.640f, 0.60f, 0.3f, 0.515f, 0.916f, 0.03f, 0.075f, 1.160f, 0.06f, -0.115f, 1.206f, 0.12f, -0.570f, 1.196f, 0.015f, -0.668f, 0.930f, 0.2f, -0.725f, 0.70f, 0.3f, -0.650f, 0.275f, 0.06f);
            static readonly Outline Handle = new Outline(-0.405f, 0.784f, 0.018f, -0.405f, 0.828f, 0.018f, -0.575f, 0.836f, 0.018f, -0.575f, 0.792f, 0.018f);
            static readonly Outline Fuel = new Outline(-1.215f, 0.700f, 0.03f, -1.330f, 0.700f, 0.03f, -1.330f, 0.775f, 0.03f, -1.215f, 0.772f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.430f, 0.578f, 0.010f, 0.90f, 0.610f, 0.03f, 0.90f, 0.780f, 0.02f, 0.740f, 0.752f, 0.10f, 0.600f, 0.676f, 0.050f), LampSide = new Outline(2.35f, 0.40f, 0f, 2.35f, 0.95f, 0f, 1.330f, 0.800f, 0.010f, 1.640f, 0.655f, 0.06f, 1.98f, 0.46f, 0f);
            static readonly Outline Slot = new Outline(-0.5f, 0.548f, 0f, 0.322f, 0.543f, 0.010f, 0.352f, 0.596f, 0.012f, -0.5f, 0.606f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.215f, 0f, 0.480f, 0.215f, 0.018f, 0.405f, 0.405f, 0.028f, -0.5f, 0.414f, 0f);
            static readonly Outline Pocket = new Outline(0.585f, 0.245f, 0.014f, 0.690f, 0.262f, 0.016f, 0.672f, 0.352f, 0.018f, 0.550f, 0.334f, 0.016f);
            static readonly Outline Screen = new Outline(-0.5f, 0.926f, 0f, 0.32f, 0.922f, 1f, 0.622f, 0.904f, 0.028f, 0.492f, 1.196f, 0.040f, 0.27f, 1.218f, 1f, -0.5f, 1.222f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 0.976f, 0f, 0.488f, 0.976f, 0.045f, 0.462f, 1.160f, 0.050f, -0.5f, 1.186f, 0f);
            static readonly Outline Tails = new Outline(0.350f, 0.752f, 0.010f, 0.600f, 0.692f, 0.05f, 0.95f, 0.682f, 0f, 0.95f, 0.842f, 0f, 0.600f, 0.838f, 0.05f, 0.350f, 0.812f, 0.010f), TailSide = new Outline(-2.45f, 0.60f, 0f, -2.040f, 0.62f, 0f, -1.930f, 0.765f, 0.03f, -2.010f, 0.880f, 0.03f, -2.45f, 0.95f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.585f, 0f, 0.300f, 0.585f, 0.035f, 0.325f, 0.700f, 0.02f, 0.335f, 0.835f, 0.010f, 0.625f, 0.862f, 0.02f, 0.655f, 1.30f, 0f, -0.5f, 1.30f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.19f, 0.28f), new Vector2(2.13f, 0.55f), new Vector2(1.84f, 0.71f), new Vector2(0.64f, 0.90f), new Vector2(0.01f, 1.26f), new Vector2(-0.25f, 1.28f), new Vector2(-0.74f, 1.22f), new Vector2(-1.45f, 0.95f), new Vector2(-2.12f, 0.93f), new Vector2(-2.25f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.87f, 0.11f, -2.27f), new Vector3(0.87f, 1.31f, 2.21f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.81f, 0.55f, 0.61f) }, { "Door_FR", new Vector3(0.81f, 0.55f, 0.61f) }, { "Boot", new Vector3(0f, 0.94f, -1.54f) }, { "Bonnet", new Vector3(0f, 0.89f, 0.70f) },
            };
            public override Vector3 Eye => new Vector3(0.345f, 1.035f, -0.42f);
            public override Vector3 HeadLamp => new Vector3(0.60f, 0.632f, 2.00f);
            public override Vector3 TailLamp => new Vector3(0.60f, 0.765f, -2.16f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.480f, 0.278f, -2.265f) };

            protected override void Cuts()
            {
                Arches(); if (lod == 0) Mark(Sym(p => p.x < 0.6f || p.z > 1.0f ? 0.05f : p.y - (p.z > -0.38f ? First[p.z] : Second[p.z]) - 0.004f));
                ClearLamp(CornerLine(Lamp, LampSide), CHROME, 0.045f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.76f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.735f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Slot, 1.7f), DARK, 0.002f, null, Paint, "slot", 0.010f, UNDER, new Vector3(0, 0, -0.030f));
                Area(FrontLine(Intake, 1.8f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.055f)); Area(FrontLine(Pocket, 1.7f), DARK, 0.002f, null, Paint, "pocket", 0.012f, UNDER, new Vector3(0, 0, -0.035f));
                Pane(FrontLine(Screen, -0.1f), 0.017f, "screen", UNDER); Pane(RearLine(BackGlass, -0.70f), 0.020f, "backglass", UNDER);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM); if (lod < 2) { Area(Sym(p => Mathf.Max(p.y - 0.756f, p.x - 0.600f)), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); Area(Sym(p => Mathf.Max(p.y - 0.756f, 0.600f - p.x)), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.011f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 0.680f) - 0.015f, Mathf.Max(p.x - 0.57f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.520f, 1.60f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.560f, p.z + 1.62f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                var skirt = Sym(p => Mathf.Max(p.y - 0.232f - 0.008f * p.z * p.z, Mathf.Max(Mathf.Abs(p.z) - 0.90f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.010f), Paint, "skirt", 0.015f);
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                PipeHoles(0.046f); FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.540f)), "Boot", "lamp", "white", "amber", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.695f, 0.560f, (p.z - 0.7f) / 1.25f), Mathf.Max(0.705f - p.z - 0.16f * p.x * p.x, 0.632f - p.y)));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[CLOTH] = Shared("clothdark", () => GenAssets.Lit("Car_ClothDark", new Color(0.075f, 0.078f, 0.085f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.75f));
                m[ACCENT] = Shared("trimblue", () => GenAssets.Lit("Car_TrimBlue", new Color(0.10f, 0.16f, 0.30f), TextureGen.PaintDetail(), 3f, 0.25f, 0.62f, 0.2f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimbright", () => GenAssets.Lit("Car_RimBright", new Color(0.70f, 0.71f, 0.725f), TextureGen.PaintDetail(), 2f, 0.97f, 0.76f, 0.10f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.605f, 0.630f), 0.034f, 0.014f, 0.028f); Reflector(new Vector2(0.690f, 0.668f), 0.032f, 0.014f, 0.026f); }
                if (lod < 2) foreach (float y in new[] { 0.272f, 0.336f }) { float half = Mathf.Lerp(0.455f, 0.410f, (y - 0.215f) / 0.19f); var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * half, y, 0.032f)); Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                { var h = Hit(Whole, new Vector3(0, 0.577f, 2.9f), Vector3.back); Badge("Body", h + Vector3.back * 0.004f, Vector3.Slerp(Vector3.forward, Out(h), 0.6f), new Vector2(0.074f, 0.050f), 0.5f, Vector3.up); } { var h = Hit(new Vector3(0, 0.868f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.062f, 0.042f), 0.5f, Vector3.up); }
                Lip(0.198f, 0.690f, true, 0.018f, 0.030f, PAINT);
                NumberPlate(0.690f, 0.40f, 0.112f, 0.006f, "Boot");
                // the raised wing: a blade that droops at its ends, on two feet
                { var mb = In("Boot"); int nx = lod == 0 ? 28 : lod == 1 ? 12 : 6; var sec = lod == 2 ? new[] { (0f, 0.4f), (0.55f, 1f), (1f, 0.1f), (0.5f, -0.6f) } : new[] { (0f, 0f), (0.03f, 0.45f), (0.18f, 0.92f), (0.42f, 1f), (0.75f, 0.62f), (1f, 0.12f), (1f, -0.10f), (0.6f, -0.45f), (0.2f, -0.62f), (0.03f, -0.42f) }; var g = new Vector3[nx + 1, sec.Length + 1]; var uv = new Vector2[nx + 1, sec.Length + 1];
                  for (int i = 0; i <= nx; i++) { float a = Mathf.Sin((i / (float)nx - 0.5f) * Mathf.PI), x = a * 0.705f, e = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(a), 8f)), 0.5f), drop = 0.055f * Mathf.Pow(Mathf.Abs(a), 5f), chord = 0.205f * Lerp(0.55f, 1f, e); for (int k = 0; k <= sec.Length; k++) { var (u, v) = sec[k % sec.Length]; g[i, k] = new Vector3(x, 1.138f - drop + v * 0.017f * Lerp(0.15f, 1f, e) + u * 0.016f, -1.925f - 0.045f * a * a * -1f - u * chord); uv[i, k] = CLEAN; } }
                  int from = mb.v.Count; mb.Grid(PAINT, g, uv); if (mb.n[from + (nx / 2) * (sec.Length + 1) + (lod == 2 ? 1 : 3)].y < 0f) mb.FlipFrom(from, PAINT); }
                foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.500f, 1.030f, -2.015f), new Vector3(0.036f, 0.225f, 0.120f), 0.40f, Quaternion.Euler(10f, 0, 0), 18, 8);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.92f, -1.38f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.026f); DoorMirrors(new Vector2(0.300f, 0.925f), new Vector3(0.175f, 0.108f, 0.095f), PAINT, 0.028f, 0.60f);
                Tailpipes(0.046f, new Vector3(-0.42f, 0.275f, -1.96f), new Vector3(0.38f, 0.12f, 0.30f)); WiperPair(0.930f, 0.63f, (-0.02f, -0.54f, -0.10f), (0.54f, 0.02f, 0.42f));
                if (lod == 2) SideStrip(TRIM, 0.080f, (-0.675f, 0.940f), (-0.578f, 1.168f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, floor = 0.200f, seatX = 0.345f, seatY = 0.050f, seatZ = -0.24f, half = 0.735f, rearSill = 0.85f, dashTop = 0.862f, dashFront = 0.17f, dashBack = 0.50f, bulkhead = 0.59f, scuttle = 0.895f, sill = 0.908f, doorFront = 0.53f, doorBack = -0.63f, roof = 1.215f, headerZ = -0.08f, benchZ = -0.90f, benchY = 0.17f, shelfY = 0.910f, shelfBack = -1.38f, archZ = -1.26f, benchHalf = 0.52f, wheelR = 0.182f, spokes = new[] { 0f, 180f, 270f }, winder = false, panel = true, panelSub = ACCENT, card = ACCENT, gauge = new Vector3(0.575f, 1.010f, 0.200f) });
                else CabinFar(0.87f, 0.345f, 0.92f, -0.55f, 0.44f, -1.30f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // sixteen-inch alloy, bright silver: five spokes that widen towards the rim
            static readonly Outline Window = new Outline(0.070f, -0.014f, 0.010f, 0.172f, -0.066f, 0.026f, 0.182f, 0f, 0.19f, 0.172f, 0.066f, 0.026f, 0.070f, 0.014f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.72f - 0.018f * Field.Step(0.035f, 0.110f, r) + 0.010f * Field.Step(0.140f, 0.182f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.140f, 0.030f, 0.010f, RIM, 0.010f, true);
            // for tuning: eighteen inches, six spokes set deep behind a wide lip
            static readonly Outline Deep = new Outline(0.062f, -0.014f, 0.008f, 0.162f, -0.066f, 0.016f, 0.170f, 0f, 0.18f, 0.162f, 0.066f, 0.016f, 0.062f, 0.014f, 0.008f);
            public override string SecondWheels => "18-inch deep dish"; public override Color SecondWheelsColour => new Color(0.70f, 0.71f, 0.725f);
            public override Mesh SecondWheel(int lod, bool front) => SlottedWheel(lod, front, Deep, 6, (r, w, r1) => w * 0.34f + 0.010f * (1f - Field.Step(0.030f, 0.070f, r)) + (w * 0.62f) * Field.Step(0.182f, r1 - 0.004f, r), 0.140f, 0.030f, 0.012f, RIM, 0.010f, true, "b", null, 0.724f);
        }
    }
}
