using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D01: a clean hatchback of the late nineties: low bonnet, long side glass, upright one-piece
        // hatch, one soft shoulder line; big clear lamps beside a slim mesh grille, a deep chin lip,
        // slim skirts, a small spoiler over the rear glass.
        sealed class CarD01 : Coach
        {
            public CarD01(CarSpec s) : base(s)
            {
                Top = new Cv(2.08f, 0.60f, 2.00f, 0.672f, 1.86f, 0.733f, 1.6f, 0.790f, 1.2f, 0.862f, 0.81f, 0.922f, 0.6f, 0.918f, 0.2f, 0.920f, -0.6f, 0.930f, -1.4f, 0.935f, -2.1f, 0.930f);
                Roof = new Cv(0.5f, 1.175f, 0.19f, 1.322f, 0f, 1.352f, -0.15f, 1.3605f, -0.35f, 1.3605f, -0.7f, 1.350f, -1.0f, 1.332f, -1.23f, 1.312f, -1.6f, 1.275f);
                Under = new Cv(2.12f, 0.195f, 1.7f, 0.150f, 1.2f, 0.140f, 0f, 0.138f, -1.2f, 0.142f, -1.7f, 0.190f, -2.1f, 0.255f);
                Plan = new Cv(2.12f, 0.790f, 1.7f, 0.828f, 1.31f, 0.834f, 0.6f, 0.836f, 0f, 0.837f, -0.7f, 0.836f, -1.31f, 0.832f, -1.8f, 0.808f, -2.1f, 0.780f);
                Front = new Cv(0.14f, 2.060f, 0.22f, 2.100f, 0.34f, 2.113f, 0.48f, 2.100f, 0.61f, 2.073f, 0.68f, 2.030f, 0.76f, 1.900f);
                Rear = new Cv(0.20f, 2.040f, 0.38f, 2.072f, 0.55f, 2.070f, 0.72f, 2.056f, 0.88f, 2.037f, 0.96f, 1.840f, 1.05f, 1.690f, 1.31f, 1.250f, 1.42f, 1.07f);
                GlassFoot = new Cv(0.8f, 0.725f, 0.4f, 0.745f, -0.3f, 0.750f, -1.0f, 0.738f, -1.6f, 0.708f); Waist = 0.93f; GlassLean = 0.36f; GlassBulge = 0.012f;
                LineY = 0.60f; UpBow = 0.44f; LowBow = 0.14f; ArchSwell = 0.016f; SwellWide = 0.12f; ArchR = 0.338f+0.003f; NoseBow = 0.17f; TailBow = 0.12f; RoofCrown = 0.075f; BonnetCrown = 0.045f;
                KTop = 0.055f; KNose = 0.070f; KCorner = 0.16f; KTail = 0.045f; KTailCorner = 0.12f; KRoof = 0.060f; KPillar = 0.055f; KScreen = 0.045f; KWaist = 0.030f; KUnder = 0.04f;
                ScreenLow = new Vector2(0.81f, 0.922f); ScreenHigh = new Vector2(0.19f, 1.323f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }

            // the soft shoulder line, level from the lamps to the tail
            static float Line(float z) => 0.790f - 0.018f * z;
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z;
                if (ax > 0.5f && y > 0.7f && y < 0.95f) { float u = y - Line(z); d += 0.0065f * Field.Step(-1.85f, -1.45f, z) * (1f - Field.Step(1.35f, 1.70f, z)) * Field.Step(-0.004f, 0.016f, u) * Mathf.Exp(-Mathf.Max(0f, u) / 0.05f); }
                return d;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.640f, 0.945f, 0.015f, 0.185f, 1.232f, 0.05f, 0.060f, 1.266f, 0.10f, -0.560f, 1.278f, 0.018f, -0.610f, 0.948f, 0.018f);
            static readonly Outline Quarter = new Outline(-0.685f, 0.950f, 0.018f, -0.635f, 1.278f, 0.02f, -1.110f, 1.256f, 0.05f, -1.420f, 0.985f, 0.045f, -1.400f, 0.955f, 0.03f);
            static readonly Outline Pillar = new Outline(-0.600f, 0.936f, 0f, -0.695f, 0.936f, 0f, -0.645f, 1.290f, 0f, -0.548f, 1.290f, 0f);
            static readonly Outline Door = new Outline(0.700f, 0.232f, 0.04f, 0.735f, 0.62f, 0.4f, 0.690f, 0.930f, 0.03f, 0.205f, 1.252f, 0.06f, 0.055f, 1.290f, 0.10f, -0.585f, 1.300f, 0.015f, -0.640f, 0.94f, 0.3f, -0.655f, 0.75f, 0.3f, -0.640f, 0.232f, 0.04f);
            static readonly Outline Handle = new Outline(-0.425f, 0.812f, 0.018f, -0.425f, 0.862f, 0.018f, -0.595f, 0.862f, 0.018f, -0.595f, 0.812f, 0.018f);
            static readonly Outline Fuel = new Outline(-1.555f, 0.680f, 0.03f, -1.700f, 0.680f, 0.03f, -1.700f, 0.800f, 0.03f, -1.555f, 0.800f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.392f, 0.548f, 0.030f, 0.90f, 0.560f, 0.04f, 0.90f, 0.700f, 0.05f, 0.62f, 0.700f, 0.15f, 0.420f, 0.670f, 0.045f), LampSide = new Outline(2.20f, 0.40f, 0f, 2.20f, 0.90f, 0f, 1.640f, 0.735f, 0.03f, 1.720f, 0.555f, 0.05f, 1.85f, 0.40f, 0f);
            static readonly Outline Grille = new Outline(-0.5f, 0.590f, 0f, 0.352f, 0.584f, 0.014f, 0.372f, 0.652f, 0.018f, -0.5f, 0.664f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.268f, 0f, 0.470f, 0.268f, 0.022f, 0.500f, 0.395f, 0.035f, -0.5f, 0.408f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.944f, 0f, 0.36f, 0.940f, 1f, 0.688f, 0.920f, 0.028f, 0.572f, 1.262f, 0.04f, 0.30f, 1.284f, 1f, -0.5f, 1.288f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 0.968f, 0f, 0.585f, 0.968f, 0.045f, 0.515f, 1.262f, 0.045f, -0.5f, 1.276f, 0f);
            static readonly Outline Tails = new Outline(0.530f, 0.670f, 0.020f, 0.95f, 0.670f, 0f, 0.95f, 0.865f, 0f, 0.545f, 0.865f, 0.030f), TailSide = new Outline(-2.30f, 0.60f, 0f, -1.860f, 0.60f, 0f, -1.845f, 0.700f, 0.03f, -1.880f, 0.880f, 0.03f, -2.30f, 0.90f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.600f, 0f, 0.480f, 0.600f, 0.04f, 0.505f, 0.665f, 0.02f, 0.520f, 0.880f, 0.04f, 0.655f, 0.925f, 0.05f, 0.575f, 1.29f, 0.2f, 0.545f, 1.42f, 0f, -0.5f, 1.42f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.11f, 0.34f), new Vector2(2.07f, 0.61f), new Vector2(1.86f, 0.73f), new Vector2(0.81f, 0.92f), new Vector2(0.19f, 1.32f), new Vector2(-0.15f, 1.36f), new Vector2(-1.23f, 1.31f), new Vector2(-1.78f, 0.98f), new Vector2(-2.03f, 0.88f), new Vector2(-2.07f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.86f, 0.12f, -2.09f), new Vector3(0.86f, 1.38f, 2.13f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.82f, 0.55f, 0.69f) }, { "Door_FR", new Vector3(0.82f, 0.55f, 0.69f) }, { "Hatch", new Vector3(0f, 1.315f, -1.18f) }, { "Bonnet", new Vector3(0f, 0.905f, 0.87f) },
            };
            public override Vector3 Eye => new Vector3(0.36f, 1.095f, -0.36f);
            public override Vector3 HeadLamp => new Vector3(0.60f, 0.628f, 1.99f);
            public override Vector3 TailLamp => new Vector3(0.66f, 0.775f, -1.99f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.50f, 0.262f, -2.070f) };

            protected override void Cuts()
            {
                Arches();
                ClearLamp(CornerLine(Lamp, LampSide), HEAD, 0.055f, "headlamp"); if (lod < 2) Area(Sym(p => 0.715f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.6f), DARK, 0.002f, null, Paint, "grille", 0.012f, UNDER, new Vector3(0, 0, -0.030f));
                Area(FrontLine(Intake, 1.6f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.050f));
                Pane(FrontLine(Screen, 0f), 0.017f, "screen", UNDER);
                Pane(RearLine(HatchGlass, -1.05f), 0.022f, "hatchglass", TRIM);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.02f, TRIM); if (lod < 2) { Area(Sym(p => p.y - 0.722f), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); Area(Sym(p => 0.668f - p.x), IND, 0f, null, Tag("white"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 0.838f) - 0.015f, Mathf.Max(p.x - 0.64f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.530f, 1.63f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.580f, p.z + 1.63f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                var skirt = Sym(p => Mathf.Max(p.y - 0.212f - 0.006f * p.z * p.z, Mathf.Max(Mathf.Abs(p.z) - 0.955f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.009f), Paint, "skirt", 0.014f);
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.165f)), "Hatch", "lamp", "white", "amber");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.725f, 0.640f, (p.z - 0.85f) / 1.1f), Mathf.Max(0.865f - p.z - 0.16f * p.x * p.x, 0.690f - p.y)));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[CLOTH] = Shared("clothred", () => GenAssets.Lit("Car_ClothRed", new Color(0.52f, 0.035f, 0.04f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.7f));
                m[CARBON] = Shared("titanium", () => GenAssets.Lit("Car_Titanium", new Color(0.52f, 0.49f, 0.45f), TextureGen.PaintDetail(), 3f, 1f, 0.72f, 0.1f));
            }
            protected override float InnerDeep => 0.032f;
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimwhite", () => GenAssets.Lit("Car_RimWhite", new Color(0.90f, 0.89f, 0.85f), TextureGen.PaintDetail(), 2f, 0f, 0.82f, 0.08f));

            protected override void Fittings()
            {
                if (lod < 2) { foreach (float x in new[] { 0.485f, 0.610f }) Reflector(new Vector2(x, 0.628f), 0.048f, 0.016f, 0.028f); }
                { var h = Hit(new Vector3(0, 0.625f, 2.9f), Vector3.back); Badge("Body", h, Vector3.Slerp(Vector3.forward, Out(h), 0.5f), new Vector2(0.064f, 0.052f), 0.35f, Vector3.up, 0.002f); if (lod == 0) RoundBox(In("Body"), CLOTH, h + Vector3.forward * 0.0065f, new Vector3(0.050f, 0.039f, 0.006f), Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.5f)), 0.35f, 20, 6); }
                { var h = Hit(new Vector3(0, 0.900f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.060f, 0.048f), 0.35f, Vector3.up); }
                if (lod == 0) foreach (float y in new[] { 0.312f, 0.356f }) { var l = new List<Vector3>(); for (int k = -8; k <= 8; k++) { float x = k / 8f * 0.480f; l.Add(Hit(new Vector3(x, y, 2.9f), Vector3.back) + Vector3.back * 0.026f); } Slat("Body", UNDER, l, 0.010f, 0.022f, Vector3.forward); }
                Lip(0.205f, 0.700f, true, 0.020f, 0.045f, PAINT); Lip(0.262f, 0.660f, false, 0.014f, 0.022f, PAINT);
                NumberPlate(0.770f, 0.40f, 0.112f, 0.006f, "Hatch");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.53f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.93f, -1.82f, 0.022f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, PAINT, "F", 0.026f); DoorMirrors(new Vector2(0.510f, 0.945f), new Vector3(0.180f, 0.112f, 0.095f), PAINT, 0.026f, 0.55f);
                Tailpipes(0.034f, new Vector3(0.46f, 0.285f, -1.78f), new Vector3(0.30f, 0.12f, 0.36f)); WiperPair(0.948f, 0.79f, (-0.02f, -0.60f, -0.10f), (0.56f, 0.02f, 0.46f));
                if (lod == 2) SideStrip(TRIM, 0.095f, (-0.648f, 0.94f), (-0.597f, 1.28f));
                RoofSpoiler(-1.10f, -1.335f, 1.325f, 0.515f, 0.032f);
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, carpet = CLOTH, card = CLOTH, stitch = CLOTH, knob = CARBON, tall = 1.05f, floor = 0.215f, seatX = 0.36f, seatY = 0.060f, seatZ = -0.17f, half = 0.755f, dashTop = 0.880f, dashFront = 0.28f, dashBack = 0.66f, bulkhead = 0.74f, scuttle = 0.915f, sill = 0.920f, doorFront = 0.67f, doorBack = -0.62f, roof = 1.305f, headerZ = 0.09f, benchZ = -1.02f, benchY = 0.19f, shelfY = 0.90f, shelfBack = -1.76f, archZ = -1.31f, benchHalf = 0.60f, spokes = new[] { 5f, 175f, 270f } });
                else CabinFar(0.87f, 0.36f, 0.95f, -0.50f, 0.62f, -1.72f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // fifteen-inch alloy, white: seven pairs of slim spokes, five nuts in the open
            static readonly Outline Window = new Outline(0.060f, -0.0125f, 0.006f, 0.170f, -0.0490f, 0.014f, 0.176f, 0f, 0.18f, 0.170f, 0.0490f, 0.014f, 0.060f, 0.0125f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 9, (r, w, r1) => w * 0.72f - 0.020f * Field.Step(0.030f, 0.100f, r) + 0.012f * Field.Step(0.130f, 0.175f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.131f, 0.030f, 0.010f, RIM, 0.009f, true);
        }
    }
}
