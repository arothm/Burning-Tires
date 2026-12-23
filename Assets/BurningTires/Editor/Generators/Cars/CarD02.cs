using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D02: a square three-box coupe with an upright cabin: flat-topped box flares over all four
        // wheels joined by deep skirts, four round lamps in a flat black grille with a small pair of
        // kidneys, a raised boot under a tall wing on two end plates.
        sealed class CarD02 : Coach
        {
            public CarD02(CarSpec s) : base(s)
            {
                Top = new Cv(1.98f, 0.735f, 1.88f, 0.792f, 1.5f, 0.846f, 1.0f, 0.908f, 0.66f, 0.952f, 0.4f, 0.945f, 0f, 0.938f, -0.8f, 0.948f, -1.2f, 0.995f, -1.42f, 1.032f, -1.8f, 1.045f, -2.12f, 1.043f, -2.3f, 1.035f);
                Roof = new Cv(0.4f, 1.160f, 0.10f, 1.334f, -0.05f, 1.360f, -0.29f, 1.3705f, -0.6f, 1.358f, -0.80f, 1.341f, -0.92f, 1.314f, -1.1f, 1.222f, -1.42f, 1.036f, -1.7f, 0.87f);
                Under = new Cv(2.05f, 0.225f, 1.6f, 0.170f, 1.1f, 0.155f, 0f, 0.150f, -1.1f, 0.155f, -1.6f, 0.205f, -2.3f, 0.290f);
                Plan = new Cv(2.05f, 0.765f, 1.6f, 0.790f, 1.28f, 0.796f, 0.6f, 0.797f, -0.6f, 0.797f, -1.28f, 0.797f, -1.8f, 0.788f, -2.3f, 0.760f);
                GlassFoot = new Cv(0.7f, 0.700f, 0.3f, 0.716f, -0.5f, 0.720f, -1.0f, 0.712f, -1.5f, 0.690f); Waist = 0.945f; GlassLean = 0.36f; GlassBulge = 0.008f;
                LineY = 0.800f; LineLean = 0.24f; LineK = 0.0050f; SideLean = 0.030f; TuckY = 0.45f; Tuck = 0.20f; ArchR = 0.345f;
                Nose = new Planes(true, 1.860f, 0.802f, 0f, 2.012f, 0.716f, 0.022f, 1.978f, 0.20f, 0f);
                Tail = new Planes(false, -2.090f, 1.060f, 0f, -2.140f, 1.020f, 0.025f, -2.212f, 0.62f, 0.02f, -2.205f, 0.20f, 0f);
                NoseBow = 0.045f; TailBow = 0.045f; BonnetCrown = 0.028f; RoofCrown = 0.075f;
                KTop = 0.035f; KNose = 0.030f; KCorner = 0.065f; KTail = 0.030f; KTailCorner = 0.055f; KRoof = 0.050f; KPillar = 0.045f; KScreen = 0.042f; KWaist = 0.014f; KUnder = 0.035f;
                ScreenLow = new Vector2(0.66f, 0.952f); ScreenHigh = new Vector2(0.10f, 1.331f); ScreenBow = 0.12f; ScreenBulge = 0.004f;
            }

            // box flares (z from the wheel, y) and the skirts between them
            static readonly Outline Flare = new Outline(-0.485f, 0.10f, 0f, -0.440f, 0.460f, 0.05f, -0.315f, 0.700f, 0.035f, 0.315f, 0.700f, 0.035f, 0.440f, 0.460f, 0.05f, 0.485f, 0.10f, 0f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.6f || y > 0.80f) return d;
                float box = 9f; foreach (float za in new[] { ZF, ZR }) if (Mathf.Abs(z - za) < 0.62f) box = Mathf.Min(box, Field.Max(ax - 0.8400f + 0.05f * Mathf.Max(0f, y - 0.5f), Flare.D(z - za, y), 0.022f));
                box = Mathf.Min(box, Field.Max(Field.Max(ax - 0.826f, y - 0.300f, 0.022f), Mathf.Abs(z) - 0.95f, 0.02f));
                return Field.Min(d, Mathf.Max(box, Under[z] - y + 0.004f), 0.014f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.560f, 0.968f, 0.015f, 0.090f, 1.255f, 0.04f, 0.000f, 1.284f, 0.07f, -0.505f, 1.296f, 0.016f, -0.555f, 0.965f, 0.016f);
            static readonly Outline Quarter = new Outline(-0.630f, 0.965f, 0.016f, -0.580f, 1.296f, 0.018f, -0.770f, 1.286f, 0.045f, -1.055f, 1.062f, 0.030f, -0.990f, 0.965f, 0.035f);
            static readonly Outline Pillar = new Outline(-0.545f, 0.954f, 0f, -0.640f, 0.954f, 0f, -0.590f, 1.308f, 0f, -0.493f, 1.308f, 0f);
            static readonly Outline Door = new Outline(0.735f, 0.330f, 0.03f, 0.745f, 0.80f, 0.4f, 0.650f, 0.950f, 0.03f, 0.105f, 1.280f, 0.05f, 0.000f, 1.306f, 0.07f, -0.530f, 1.318f, 0.015f, -0.585f, 0.95f, 0.3f, -0.595f, 0.75f, 0.3f, -0.590f, 0.330f, 0.03f);
            static readonly Outline Handle = new Outline(-0.375f, 0.832f, 0.010f, -0.375f, 0.874f, 0.010f, -0.540f, 0.874f, 0.010f, -0.540f, 0.832f, 0.010f);
            static readonly Outline Fuel = new Outline(-1.36f, 0.822f, 0.02f, -1.49f, 0.822f, 0.02f, -1.49f, 0.935f, 0.02f, -1.36f, 0.935f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Grille = new Outline(-0.5f, 0.565f, 0f, 0.700f, 0.565f, 0.014f, 0.694f, 0.696f, 0.014f, -0.5f, 0.696f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.268f, 0f, 0.480f, 0.268f, 0.014f, 0.500f, 0.372f, 0.016f, -0.5f, 0.372f, 0f);
            static readonly Outline Blinker = new Outline(0.545f, 0.425f, 0.008f, 0.715f, 0.425f, 0.008f, 0.715f, 0.475f, 0.008f, 0.545f, 0.475f, 0.008f);
            static readonly Outline Screen = new Outline(-0.5f, 0.968f, 0f, 0.36f, 0.964f, 1f, 0.655f, 0.948f, 0.024f, 0.530f, 1.288f, 0.035f, 0.28f, 1.304f, 1f, -0.5f, 1.308f, 0f);
            static readonly Outline BackGlass = new Outline(-0.5f, 1.058f, 0f, 0.632f, 1.058f, 0.030f, 0.535f, 1.302f, 0.035f, -0.5f, 1.312f, 0f);
            static readonly Outline Tails = new Outline(0.365f, 0.742f, 0.010f, 0.742f, 0.742f, 0.010f, 0.742f, 0.886f, 0.010f, 0.365f, 0.886f, 0.010f);
            static readonly Outline Boot = new Outline(-0.5f, 0.610f, 0f, 0.338f, 0.610f, 0.025f, 0.348f, 0.905f, 0.015f, 0.685f, 0.912f, 0.02f, 0.670f, 1.30f, 0f, -0.5f, 1.30f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.05f, 0.34f), new Vector2(2.01f, 0.69f), new Vector2(1.88f, 0.79f), new Vector2(0.66f, 0.95f), new Vector2(0.10f, 1.33f), new Vector2(-0.29f, 1.37f), new Vector2(-0.86f, 1.33f), new Vector2(-1.42f, 1.03f), new Vector2(-2.12f, 1.04f), new Vector2(-2.29f, 0.41f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.86f, 0.13f, -2.24f), new Vector3(0.86f, 1.39f, 2.04f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.78f, 0.55f, 0.73f) }, { "Door_FR", new Vector3(0.78f, 0.55f, 0.73f) }, { "Boot", new Vector3(0f, 1.03f, -1.47f) }, { "Bonnet", new Vector3(0f, 0.935f, 0.74f) },
            };
            public override Vector3 Eye => new Vector3(-0.34f, 1.115f, -0.22f);
            const float LampY = 0.631f, LampR = 0.053f;
            public override Vector3 HeadLamp => new Vector3(0.52f, LampY, 1.99f);
            public override Vector3 TailLamp => new Vector3(0.55f, 0.812f, -2.16f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.50f, 0.262f, -2.285f), new Vector3(-0.435f, 0.262f, -2.285f) };

            protected override void Cuts()
            {
                float soft = 0.030f; Arches(0.022f); var mouth = FrontLine(Intake, 1.7f); var blink = FrontLine(Blinker, 1.7f); Func<Piece, bool> bump = q => q.tag == "bumper";
                Swept(p => Band(p, true, 2.054f, 0.812f, 0.372f, 0.305f, 0.070f, 1.690f, 0.050f, 0.10f, soft), true, 0.812f, 0.372f, 0.305f, 0.070f, 1.690f, 0.10f, soft, PAINT, "bumper", p => Mathf.Min(mouth(p), blink(p)));
                Swept(p => Band(p, false, 2.293f, 0.806f, 0.440f, 0.265f, 0.070f, 1.690f, 0.045f, 0.10f, soft), false, 0.806f, 0.440f, 0.265f, 0.070f, 1.690f, 0.10f, soft, PAINT, "bumper");
                Area(mouth, DARK, 0.002f, null, bump, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.034f)); if (lod < 2) Area(blink, IND, 0.002f, null, bump, "blinker", 0.006f, TRIM);
                Fold();
                Area(FrontLine(Grille, 1.7f), UNDER, 0.001f, null, Skinned, "grille", 0.014f, UNDER, new Vector3(0, 0, -0.022f));
                Pane(FrontLine(Screen, -0.1f), 0.016f, "screen", UNDER, on: null);
                Pane(RearLine(BackGlass, -0.86f), 0.018f, "backglass", UNDER);
                Area(RearLine(Tails, -1.9f), TAIL, 0.004f, Inset(-0.002f), Skinned, "lamp", 0.016f, TRIM);
                if (lod < 2) { Area(Sym(p => 0.640f - p.x), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.455f), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.12f * p.x * p.x - 0.688f) - 0.015f, Mathf.Max(p.x - 0.61f, 0.8f - p.y))), DARK, 0f, null, Skinned, "cowl");
                if (lod < 2) Area(SideLine(Handle, 0.5f), TRIM, 0.001f, null, Skinned, "pocket", 0.001f, -1, new Vector3(-0.016f, 0, 0));
                FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Boot.D(p.x, p.y), p.z + 1.475f)), "Boot", "lamp", "amber", "white", "backglass");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.715f, 0.690f, (p.z - 0.75f) / 1.1f), Mathf.Max(0.715f - p.z - 0.12f * p.x * p.x, 0.748f - p.y)));
            }
            static bool Skinned(Piece q) => q.mat == PAINT && q.tag != "bumper";

            public override void Materials(Material[] m) => EightiesMaterials(m);
            protected override float FarTrim => 2f; protected override (int near, int mid, int far) Crisp => (61000, 19000, 3600); protected override float InnerDeep => 0.032f;
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                float Face(float x, float y) => Hit(new Vector3(x, y, 2.6f), Vector3.back).z;
                foreach (int sd in new[] { -1, 1 }) foreach (float x in new[] { 0.445f, 0.588f }) RoundLamp(new Vector3(sd * x, LampY, Face(x, LampY) - 0.012f), LampR, Quaternion.Euler(0, sd * 3f, 0));
                // the pair of kidneys
                foreach (int sd in new[] { -1, 1 })
                {
                    var c = new Vector3(sd * 0.0385f, LampY, Face(0.0385f, LampY)); RoundBox(In("Body"), CHROME, c + Vector3.back * 0.008f, new Vector3(0.068f, 0.112f, 0.024f), Quaternion.identity, 0.45f, lod == 0 ? 48 : 12, lod == 0 ? 8 : 4);
                    if (lod < 2) RoundBox(In("Body"), DARK, c + Vector3.back * 0.004f, new Vector3(0.054f, 0.097f, 0.020f), Quaternion.identity, 0.45f, lod == 0 ? 48 : 12, lod == 0 ? 8 : 4); if (lod == 0) for (int i = -3; i <= 3; i++) RoundBox(In("Body"), TRIM, c + new Vector3(i * 0.0070f, 0, 0.004f), new Vector3(0.0026f, 0.088f, 0.010f), Quaternion.identity, 0.3f, 8, 4);
                }
                if (lod == 0) for (int i = 0; i < 5; i++) { float y = 0.588f + i * 0.0215f; foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 5; k++) { float x = sd * Lerp(0.080f, 0.382f, k / 5f); l.Add(new Vector3(x, y, Face(x, y) - 0.014f)); } Slat("Body", UNDER, l, 0.0045f, 0.014f, Vector3.forward); } }
                { var h = Hit(new Vector3(0, 0.770f, 2.9f), Vector3.back); RoundBadge("Bonnet", h, Out(h), 0.026f); } { var h = Hit(new Vector3(0, 0.955f, -2.9f), Vector3.forward); RoundBadge("Boot", h, Out(h), 0.028f); }
                NumberPlate(0.800f, 0.40f, 0.112f, 0.008f, "Boot");
                // the wing on its end plates
                float tilt = -5f; Pad("Boot", PAINT, new Vector3(0, 1.205f, -2.055f), new Vector3(1.300f, 0.026f, 0.190f), 0.42f, Quaternion.Euler(tilt, 0, 0), 26, 8);
                foreach (int sd in new[] { -1, 1 }) Pad("Boot", PAINT, new Vector3(sd * 0.628f, 1.105f, -2.040f), new Vector3(0.034f, 0.205f, 0.175f), 0.30f, Quaternion.Euler(tilt, 0, 0), 16, 8);
                if (lod == 2) { EndStrip(IND, 0.050f, true, true, (0.545f, 0.450f), (0.715f, 0.450f)); EndStrip(IND, 0.136f, false, true, (0.645f, 0.814f), (0.735f, 0.814f)); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.93f, -1.40f, 0.022f, q => q.group != "Bonnet" && q.group != "Boot" && (q.mat == PAINT && q.tag != "bumper" || q.tag == "frame" || q.tag == "screen" || q.tag == "backglass"));
                Handles(Handle, UNDER); DoorMirrors(new Vector2(0.470f, 0.950f), new Vector3(0.175f, 0.105f, 0.085f), PAINT, 0.026f, 0.40f);
                Tailpipes(0.025f, new Vector3(-0.42f, 0.290f, -1.98f), new Vector3(0.36f, 0.13f, 0.34f)); WiperPair(0.980f, 0.64f, (-0.56f, -0.04f, -0.10f), (0.0f, 0.52f, 0.44f));
                if (lod == 2) SideStrip(TRIM, 0.095f, (-0.593f, 0.96f), (-0.543f, 1.30f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { floor = 0.225f, seatX = 0.34f, seatY = 0.065f, seatZ = -0.05f, half = 0.715f, dashTop = 0.900f, dashFront = 0.35f, dashBack = 0.63f, bulkhead = 0.69f, scuttle = 0.940f, sill = 0.930f, doorFront = 0.70f, doorBack = -0.57f, roof = 1.318f, headerZ = 0.03f, benchZ = -0.88f, benchY = 0.20f, shelfY = 0.955f, shelfBack = -1.40f, archZ = -1.28f, benchHalf = 0.58f, wheelR = 0.190f, spokes = new[] { 0f, 180f, 270f } });
                else CabinFar(0.88f, 0.34f, 0.97f, -0.38f, 0.56f, -1.30f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // fifteen-inch cross-spoke wheel: a ring of diamonds inside a ring of triangles
            static readonly Outline Outer = new Outline(0.128f, -0.0030f, 0.003f, 0.173f, -0.0335f, 0.006f, 0.177f, 0f, 0.18f, 0.173f, 0.0335f, 0.006f, 0.128f, 0.0030f, 0.003f), Inner = new Outline(0.066f, 0f, 0.004f, 0.112f, -0.0205f, 0.006f, 0.158f, 0f, 0.004f, 0.112f, 0.0205f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Outer, 12, (r, w, r1) => w * 0.70f - 0.026f * Field.Step(0.030f, 0.120f, r) + 0.008f * Field.Step(0.140f, 0.178f, r) + 0.010f * Field.Step(r1 - 0.010f, r1, r), 0.130f, 0.032f, 0.009f, RIM, 0.009f, true, "", Inner);
        }
    }
}
