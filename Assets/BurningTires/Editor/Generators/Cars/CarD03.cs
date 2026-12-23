using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D03: a compact coupe with a long bonnet and short tail: pulled in at the doors, full over the
        // rear wheels, two raised areas along the roof, a real vent behind each front wheel whose line
        // runs into the sill and kicks up ahead of the rear wheel, a lip formed by the boot lid.
        sealed class CarD03 : Coach
        {
            public CarD03(CarSpec s) : base(s)
            {
                Top = new Cv(2.10f, 0.600f, 1.98f, 0.690f, 1.80f, 0.752f, 1.5f, 0.814f, 1.1f, 0.872f, 0.69f, 0.920f, 0.4f, 0.912f, 0f, 0.905f, -0.8f, 0.930f, -1.3f, 0.964f, -1.53f, 0.975f, -1.80f, 0.962f, -1.95f, 0.967f, -2.07f, 0.986f, -2.2f, 1.01f);
                Roof = new Cv(0.5f, 1.060f, 0.3f, 1.190f, 0.09f, 1.284f, -0.12f, 1.317f, -0.3f, 1.311f, -0.59f, 1.267f, -0.9f, 1.182f, -1.2f, 1.084f, -1.53f, 0.963f, -1.8f, 0.862f);
                Under = new Cv(2.14f, 0.175f, 1.7f, 0.140f, 1.2f, 0.130f, 0f, 0.128f, -1.2f, 0.132f, -1.7f, 0.180f, -2.13f, 0.235f);
                Plan = new Cv(2.14f, 0.800f, 1.7f, 0.850f, 1.29f, 0.870f, 0.8f, 0.858f, 0.2f, 0.842f, -0.4f, 0.846f, -0.9f, 0.860f, -1.29f, 0.867f, -1.7f, 0.852f, -2.13f, 0.790f);
                Front = new Cv(0.13f, 2.110f, 0.20f, 2.142f, 0.29f, 2.146f, 0.40f, 2.134f, 0.55f, 2.092f, 0.65f, 2.030f, 0.74f, 1.900f);
                Rear = new Cv(0.20f, 2.080f, 0.37f, 2.127f, 0.55f, 2.112f, 0.72f, 2.080f, 0.86f, 2.062f, 0.96f, 2.082f, 1.05f, 2.10f);
                GlassFoot = new Cv(0.7f, 0.692f, 0.3f, 0.722f, -0.3f, 0.728f, -0.9f, 0.695f, -1.4f, 0.605f, -1.8f, 0.515f); Waist = 0.94f; GlassLean = 0.44f; GlassBulge = 0.012f;
                LineY = 0.60f; UpBow = 0.62f; LowBow = 0.16f; ArchSwell = 0.020f; SwellWide = 0.13f; ArchR = 0.357f; NoseBow = 0.22f; TailBow = 0.17f; RoofCrown = 0.085f; BonnetCrown = 0.030f;
                KTop = 0.060f; KNose = 0.060f; KCorner = 0.17f; KTail = 0.022f; KTailCorner = 0.10f; KRoof = 0.060f; KPillar = 0.055f; KScreen = 0.045f; KWaist = 0.055f; KUnder = 0.04f;
                ScreenLow = new Vector2(0.69f, 0.920f); ScreenHigh = new Vector2(0.09f, 1.281f); ScreenBow = 0.17f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (62000, 20000, 3700);

            // the line from the vent down into the sill, up again before the rear wheel
            static readonly Cv Sill = new Cv(0.95f, 0.500f, 0.80f, 0.415f, 0.60f, 0.335f, 0.3f, 0.290f, 0f, 0.278f, -0.4f, 0.282f, -0.62f, 0.318f, -0.78f, 0.400f, -0.92f, 0.520f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z;
                if (ax > 0.6f && y < 0.75f && z < 1.0f && z > -0.98f) { float u = y - Sill[z], w = Field.Step(-0.95f, -0.80f, z) * (1f - Field.Step(0.80f, 0.95f, z)); d += w * 0.016f * (lod == 0 ? Field.Step(-0.004f, 0.016f, u) : Field.Step(-0.014f, 0.036f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.11f); }
                // wing tops the driver can see, hips over the rear wheels
                if (y > 0.6f && ax > 0.3f) { d -= 0.016f * Field.Bell(z - 1.30f, 0.42f) * Field.Bell(ax - 0.700f, 0.115f) * Field.Step(0.62f, 0.76f, y); d -= 0.020f * Field.Bell(z + 1.32f, 0.40f) * Field.Bell(y - 0.800f, 0.105f) * Field.Step(0.6f, 0.75f, ax); }
                // the roof: a dip along the middle between two raised areas
                if (y > 0.98f) d += Field.Step(1.00f, 1.20f, y) * (0.007f * Field.Bell(ax, 0.15f) * (1f - Field.Step(0.02f, 0.18f, z)) * Field.Step(-1.05f, -0.70f, z) + 0.007f * (1f - Field.Bell(ax, 0.15f)) * Field.Step(0.42f, 0.62f, ax));
                return d;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.475f, 0.952f, 0.015f, 0.130f, 1.158f, 0.05f, -0.040f, 1.212f, 0.12f, -0.470f, 1.200f, 0.016f, -0.560f, 0.962f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.625f, 0.968f, 0.016f, -0.540f, 1.190f, 0.018f, -0.780f, 1.142f, 0.08f, -1.080f, 1.018f, 0.030f, -1.040f, 0.985f, 0.03f);
            static readonly Outline Pillar = new Outline(-0.550f, 0.950f, 0f, -0.640f, 0.950f, 0f, -0.545f, 1.205f, 0f, -0.455f, 1.205f, 0f);
            static readonly Outline Door = new Outline(0.600f, 0.300f, 0.05f, 0.690f, 0.60f, 0.3f, 0.560f, 0.938f, 0.03f, 0.145f, 1.178f, 0.06f, -0.045f, 1.236f, 0.12f, -0.495f, 1.223f, 0.015f, -0.590f, 0.955f, 0.2f, -0.650f, 0.70f, 0.3f, -0.560f, 0.300f, 0.06f);
            static readonly Outline Handle = new Outline(-0.350f, 0.808f, 0.018f, -0.350f, 0.852f, 0.018f, -0.520f, 0.858f, 0.018f, -0.520f, 0.814f, 0.018f);
            static readonly Outline Fuel = new Outline(-1.245f, 0.752f, 0.05f, -1.375f, 0.752f, 0.05f, -1.375f, 0.872f, 0.05f, -1.245f, 0.872f, 0.05f);
            static readonly Outline Vent = new Outline(0.872f, 0.455f, 0.008f, 0.835f, 0.440f, 0.010f, 0.768f, 0.690f, 0.010f, 0.822f, 0.700f, 0.012f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.470f, 0.588f, 0.020f, 0.95f, 0.610f, 0.04f, 0.95f, 0.760f, 0.05f, 0.700f, 0.750f, 0.15f, 0.520f, 0.672f, 0.050f), LampSide = new Outline(2.25f, 0.42f, 0f, 2.25f, 0.95f, 0f, 1.600f, 0.768f, 0.03f, 1.690f, 0.640f, 0.05f, 1.88f, 0.50f, 0f);
            static readonly Outline Grille = new Outline(-0.5f, 0.205f, 0f, 0.360f, 0.205f, 0.020f, 0.520f, 0.330f, 0.020f, 0.420f, 0.468f, 0.022f, -0.5f, 0.476f, 0f);
            static readonly Outline Side = new Outline(0.640f, 0.255f, 0.014f, 0.705f, 0.268f, 0.014f, 0.752f, 0.478f, 0.016f, 0.698f, 0.492f, 0.014f);
            static readonly Outline Screen = new Outline(-0.5f, 0.944f, 0f, 0.33f, 0.940f, 1f, 0.652f, 0.922f, 0.028f, 0.510f, 1.212f, 0.04f, 0.27f, 1.238f, 1f, -0.5f, 1.243f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.004f, 0f, 0.505f, 1.004f, 0.050f, 0.478f, 1.205f, 0.050f, -0.5f, 1.232f, 0f);
            static readonly Outline Tails = new Outline(0.360f, 0.800f, 0.004f, 0.590f, 0.735f, 0.030f, 0.95f, 0.728f, 0f, 0.95f, 0.885f, 0f, 0.560f, 0.876f, 0.040f, 0.360f, 0.816f, 0.004f), TailSide = new Outline(-2.35f, 0.60f, 0f, -1.900f, 0.68f, 0f, -1.800f, 0.800f, 0.03f, -1.860f, 0.900f, 0.03f, -2.35f, 0.95f, 0f);
            static readonly Outline Lower = new Outline(-0.5f, 0.05f, 0f, 0.700f, 0.05f, 0f, 0.655f, 0.405f, 0.045f, 0.360f, 0.440f, 0.06f, -0.5f, 0.440f, 0f);
            static readonly Outline Boot = new Outline(-0.5f, 0.575f, 0f, 0.330f, 0.575f, 0.035f, 0.352f, 0.790f, 0.010f, 0.600f, 0.880f, 0.02f, 0.640f, 1.30f, 0f, -0.5f, 1.30f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.14f, 0.26f), new Vector2(2.09f, 0.55f), new Vector2(1.80f, 0.75f), new Vector2(0.69f, 0.92f), new Vector2(0.09f, 1.28f), new Vector2(-0.12f, 1.31f), new Vector2(-0.59f, 1.26f), new Vector2(-1.53f, 0.98f), new Vector2(-2.00f, 0.97f), new Vector2(-2.13f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.91f, 0.11f, -2.15f), new Vector3(0.91f, 1.33f, 2.16f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.84f, 0.55f, 0.66f) }, { "Door_FR", new Vector3(0.84f, 0.55f, 0.66f) }, { "Boot", new Vector3(0f, 0.97f, -1.56f) }, { "Bonnet", new Vector3(0f, 0.905f, 0.75f) },
            };
            public override Vector3 Eye => new Vector3(-0.36f, 1.045f, -0.36f);
            public override Vector3 HeadLamp => new Vector3(0.62f, 0.665f, 1.96f);
            public override Vector3 TailLamp => new Vector3(0.66f, 0.810f, -2.01f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.500f, 0.300f, -2.120f), new Vector3(0.500f, 0.300f, -2.120f) };

            protected override void Cuts()
            {
                Arches(); if (lod < 2) Mark(Sym(p => p.x < 0.6f || Mathf.Abs(p.z) > 0.93f ? 0.05f : p.y - Sill[p.z] - 0.006f));
                ClearLamp(CornerLine(Lamp, LampSide), DARK, 0.055f, "headlamp"); if (lod == 2) Area(Sym(p => Mathf.Max(p.y - 0.70f, p.x - 0.70f)), HEAD, 0f, null, Tag("headlamp"), "lit");
                Area(FrontLine(Grille, 1.7f), DARK, 0.002f, null, Paint, "grille", 0.014f, UNDER, new Vector3(0, 0, -0.050f));
                Area(FrontLine(Side, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.060f));
                if (lod < 2) Area(SideLine(Vent, 0.5f), DARK, 0.001f, null, Paint, "vent", 0.012f, UNDER, new Vector3(-0.055f, 0, 0));
                Pane(FrontLine(Screen, 0f), 0.017f, "screen", UNDER); Pane(RearLine(BackGlass, -0.62f), 0.020f, "backglass", UNDER);
                Area(RearLine(Lower, -1.75f), UNDER, 0.002f, null, Paint, "lower", 0.012f);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM); if (lod < 2) { Area(Sym(p => Mathf.Max(p.y - 0.768f, p.x - 0.690f)), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); Area(Sym(p => Mathf.Max(p.y - 0.768f, 0.690f - p.x)), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.010f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.17f * p.x * p.x - 0.728f) - 0.015f, Mathf.Max(p.x - 0.60f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.560f, 1.60f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.700f, p.z + 1.655f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.575f)), "Boot", "lamp", "white", "amber", "backglass", "lower");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.720f, 0.650f, (p.z - 0.75f) / 1.2f), Mathf.Max(0.752f - p.z - 0.17f * p.x * p.x, 0.690f - p.y)));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimmattblack", () => GenAssets.Lit("Car_RimMattBlack", new Color(0.045f, 0.045f, 0.047f), TextureGen.PaintDetail(), 2f, 0.4f, 0.42f, 0.15f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under, bool front = true) { var h = Hit(Whole, new Vector3(x, y, front ? 2.9f : -2.9f), front ? Vector3.back : Vector3.forward); return h - Out(h) * under; }
                if (lod < 2)
                {
                    Reflector(new Vector2(0.622f, 0.665f), 0.036f, 0.016f, 0.030f); Reflector(new Vector2(0.715f, 0.692f), 0.028f, 0.014f, 0.024f);
                    // the daytime light: an L along the foot and up the outer end
                    foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); foreach (var (x, y) in new[] { (0.520f, 0.612f), (0.580f, 0.616f), (0.640f, 0.621f), (0.700f, 0.629f), (0.748f, 0.638f), (0.772f, 0.655f), (0.782f, 0.690f) }) l.Add(On(sd * x, y, 0.010f)); In("Body").Tube(HEAD, l, 0.0062f, lod == 0 ? 8 : 4, lod == 0 ? 3 : 1, new Vector2(0.5f, 0.45f)); }
                }
                // the mesh of the grille and its shutters behind
                if (lod < 2) for (int i = 0; i < 4; i++) { float y = 0.250f + i * 0.058f, half = y < 0.33f ? Mathf.Lerp(0.375f, 0.505f, (y - 0.205f) / 0.125f) : Mathf.Lerp(0.505f, 0.425f, (y - 0.33f) / 0.14f); var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * half, y, 0.030f)); Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                foreach (int sd in new[] { -1, 1 }) if (lod == 0) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) l.Add(On(sd * Mathf.Lerp(0.672f, 0.722f, k / 4f), Mathf.Lerp(0.275f, 0.470f, k / 4f), 0.028f)); In("Body").Tube(UNDER, l, 0.006f, 6, 2, CLEAN); }
                { var h = Hit(new Vector3(0, 0.560f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.070f, 0.048f), 0.45f, Vector3.up); } { var h = Hit(new Vector3(0, 0.880f, -2.9f), Vector3.forward); Badge("Boot", h, Out(h), new Vector2(0.068f, 0.046f), 0.45f, Vector3.up); }
                stripOn = "Boot"; EndStrip(TAIL, lod == 2 ? 0.014f : 0.010f, false, false, (-0.345f, 0.808f), (-0.23f, 0.808f), (-0.12f, 0.808f), (0f, 0.808f), (0.12f, 0.808f), (0.23f, 0.808f), (0.345f, 0.808f)); stripOn = "Body";
                NumberPlate(0.690f, 0.40f, 0.112f, 0.006f, "Boot");
                if (lod < 2) foreach (float x in new[] { -0.24f, -0.08f, 0.08f, 0.24f }) { var a = On(x, 0.250f, -0.004f, false); Pad("Body", UNDER, a + Vector3.up * 0.045f, new Vector3(0.010f, 0.120f, 0.075f), 0.2f, Quaternion.Euler(-12f, 0, 0), 12, 6); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.94f, -1.45f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, PAINT, "F", 0.026f); DoorMirrors(new Vector2(0.330f, 0.945f), new Vector3(0.185f, 0.110f, 0.100f), PAINT, 0.030f, 0.60f);
                Tailpipes(0.050f, new Vector3(0f, 0.265f, -1.80f), new Vector3(0.90f, 0.12f, 0.24f)); WiperPair(0.950f, 0.68f, (-0.56f, 0.02f, -0.10f), (0.02f, 0.52f, 0.42f));
                if (lod == 2) SideStrip(TRIM, 0.080f, (-0.593f, 0.965f), (-0.505f, 1.195f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { floor = 0.200f, seatX = 0.36f, seatY = 0.050f, seatZ = -0.18f, half = 0.765f, tall = 1.02f, dashTop = 0.880f, dashFront = 0.22f, dashBack = 0.55f, bulkhead = 0.64f, scuttle = 0.915f, rearSill = 0.87f, sill = 0.925f, doorFront = 0.58f, doorBack = -0.56f, roof = 1.245f, headerZ = -0.02f, benchZ = -0.86f, benchY = 0.17f, shelfY = 0.935f, shelfBack = -1.45f, archZ = -1.28f, benchHalf = 0.54f, wheelR = 0.178f, spokes = new[] { 0f, 180f, 270f }, winder = false, digital = true, screen = 0.215f });
                else CabinFar(0.88f, 0.36f, 0.94f, -0.50f, 0.50f, -1.35f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // eighteen-inch alloy, matt black: ten slim spokes, five nuts in the open
            static readonly Outline Window = new Outline(0.074f, -0.0125f, 0.006f, 0.198f, -0.0500f, 0.012f, 0.206f, 0f, 0.21f, 0.198f, 0.0500f, 0.012f, 0.074f, 0.0125f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 10, (r, w, r1) => w * 0.74f - 0.024f * Field.Step(0.035f, 0.120f, r) + 0.014f * Field.Step(0.150f, 0.205f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.155f, 0.031f, 0.010f, RIM, 0.009f, true);
        }
    }
}
