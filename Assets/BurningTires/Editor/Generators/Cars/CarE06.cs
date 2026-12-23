using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E06: a neat small hatchback: softly bowed flat panels, trapezoid lamps beside a slatted grille,
        // black arch trims joined by thick door mouldings, one red line through bumpers and mouldings,
        // a black frame round the hatch glass and a ribbed panel on the rear pillar.
        sealed class CarE06 : Coach
        {
            public CarE06(CarSpec s) : base(s)
            {
                Top = new Cv(1.90f, 0.665f, 1.80f, 0.745f, 1.72f, 0.788f, 1.5f, 0.832f, 1.2f, 0.880f, 0.84f, 0.932f, 0.6f, 0.918f, 0.2f, 0.900f, -0.4f, 0.895f, -1.2f, 0.895f, -1.7f, 0.890f);
                Roof = new Cv(0.6f, 1.230f, 0.32f, 1.312f, 0.15f, 1.340f, -0.02f, 1.352f, -0.2f, 1.3545f, -0.6f, 1.345f, -0.9f, 1.328f, -1.20f, 1.302f, -1.5f, 1.27f);
                Under = new Cv(1.9f, 0.255f, 1.5f, 0.190f, 1f, 0.170f, 0f, 0.166f, -1f, 0.170f, -1.5f, 0.210f, -1.8f, 0.275f);
                Plan = new Cv(1.90f, 0.715f, 1.6f, 0.752f, 1.2f, 0.7650f, 0.6f, 0.7655f, 0f, 0.7655f, -0.6f, 0.764f, -1.2f, 0.758f, -1.6f, 0.742f, -1.8f, 0.722f);
                GlassFoot = new Cv(0.8f, 0.682f, 0.4f, 0.696f, -0.3f, 0.700f, -0.9f, 0.692f, -1.4f, 0.674f, -1.8f, 0.655f); Waist = 0.89f; GlassLean = 0.33f; GlassBulge = 0.010f;
                LineY = 0.56f; UpBow = 0.42f; LowBow = 0.14f; LowTuck = 0.8f; ArchSwell = 0.008f; SwellWide = 0.08f; ArchR = 0.341f;
                Nose = new Planes(true, 1.700f, 0.800f, 0f, 1.800f, 0.740f, 0.05f, 1.876f, 0.640f, 0.05f, 1.876f, 0.50f, 0.03f, 1.860f, 0.20f, 0f);
                Tail = new Planes(false, -1.205f, 1.305f, 0f, -1.660f, 0.880f, 0.045f, -1.760f, 0.610f, 0.05f, -1.765f, 0.45f, 0.04f, -1.750f, 0.20f, 0f);
                NoseBow = 0.095f; TailBow = 0.070f; BonnetCrown = 0.034f; RoofCrown = 0.080f;
                KTop = 0.050f; KNose = 0.050f; KCorner = 0.10f; KTail = 0.045f; KTailCorner = 0.075f; KRoof = 0.055f; KPillar = 0.050f; KScreen = 0.042f; KWaist = 0.012f; KUnder = 0.035f;
                ScreenLow = new Vector2(0.84f, 0.932f); ScreenHigh = new Vector2(0.32f, 1.313f); ScreenBow = 0.12f; ScreenBulge = 0.006f;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.690f, 0.918f, 0.015f, 0.275f, 1.232f, 0.04f, 0.170f, 1.262f, 0.08f, -0.400f, 1.268f, 0.018f, -0.445f, 0.912f, 0.018f);
            static readonly Outline Quarter = new Outline(-0.505f, 0.912f, 0.018f, -0.462f, 1.268f, 0.02f, -0.850f, 1.256f, 0.045f, -1.050f, 0.930f, 0.05f);
            static readonly Outline Pillar = new Outline(-0.435f, 0.900f, 0f, -0.515f, 0.900f, 0f, -0.472f, 1.280f, 0f, -0.390f, 1.280f, 0f);
            static readonly Outline Door = new Outline(0.750f, 0.235f, 0.03f, 0.770f, 0.60f, 0.4f, 0.735f, 0.900f, 0.03f, 0.290f, 1.258f, 0.05f, 0.170f, 1.290f, 0.08f, -0.425f, 1.297f, 0.015f, -0.480f, 0.90f, 0.3f, -0.490f, 0.70f, 0.3f, -0.485f, 0.235f, 0.03f);
            static readonly Outline Ribbed = new Outline(-1.080f, 0.935f, 0.018f, -0.905f, 1.240f, 0.018f, -1.045f, 1.235f, 0.018f, -1.330f, 0.935f, 0.03f);
            static readonly Outline Handle = new Outline(-0.275f, 0.790f, 0.012f, -0.275f, 0.838f, 0.012f, -0.440f, 0.838f, 0.012f, -0.440f, 0.790f, 0.012f);
            static readonly Outline Fuel = new Outline(-1.24f, 0.690f, 0.02f, -1.375f, 0.690f, 0.02f, -1.375f, 0.805f, 0.02f, -1.24f, 0.805f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.428f, 0.582f, 0.014f, 0.780f, 0.582f, 0.014f, 0.780f, 0.722f, 0.022f, 0.486f, 0.722f, 0.018f);
            static readonly Outline Grille = new Outline(-0.5f, 0.590f, 0f, 0.408f, 0.590f, 0.010f, 0.462f, 0.712f, 0.012f, -0.5f, 0.712f, 0f);
            static readonly Outline FogA = new Outline(0.300f, 0.318f, 0.010f, 0.440f, 0.318f, 0.010f, 0.440f, 0.392f, 0.010f, 0.300f, 0.392f, 0.010f), FogB = new Outline(0.470f, 0.318f, 0.010f, 0.620f, 0.318f, 0.010f, 0.620f, 0.392f, 0.010f, 0.470f, 0.392f, 0.010f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.310f, 0f, 0.255f, 0.310f, 0.012f, 0.255f, 0.420f, 0.012f, -0.5f, 0.420f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.948f, 0f, 0.36f, 0.944f, 1f, 0.638f, 0.926f, 0.028f, 0.532f, 1.262f, 0.04f, 0.28f, 1.280f, 1f, -0.5f, 1.284f, 0f);
            static readonly Outline HatchBlack = new Outline(-0.5f, 0.900f, 0f, 0.612f, 0.900f, 0.03f, 0.532f, 1.284f, 0.03f, -0.5f, 1.300f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 0.925f, 0f, 0.552f, 0.925f, 0.05f, 0.480f, 1.236f, 0.05f, -0.5f, 1.246f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.565f, 0f, 0.440f, 0.565f, 0.03f, 0.450f, 0.810f, 0.05f, 0.622f, 0.880f, 0.05f, 0.545f, 1.285f, 0.2f, 0.520f, 1.42f, 0f, -0.5f, 1.42f, 0f);
            static readonly Outline Tails = new Outline(0.462f, 0.640f, 0.010f, 0.900f, 0.640f, 0f, 0.900f, 0.792f, 0f, 0.462f, 0.792f, 0.010f);
            static readonly Outline TailSide = new Outline(-1.625f, 0.640f, 0.010f, -1.625f, 0.792f, 0.010f, -1.95f, 0.792f, 0f, -1.95f, 0.640f, 0f);
            static readonly Outline Dark = new Outline(-0.5f, 0.640f, 0f, 0.440f, 0.640f, 0.008f, 0.440f, 0.792f, 0.008f, -0.5f, 0.792f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.91f, 0.34f), new Vector2(1.87f, 0.65f), new Vector2(1.72f, 0.79f), new Vector2(0.84f, 0.93f), new Vector2(0.32f, 1.31f), new Vector2(-0.02f, 1.35f), new Vector2(-1.20f, 1.30f), new Vector2(-1.65f, 0.88f), new Vector2(-1.76f, 0.61f), new Vector2(-1.80f, 0.35f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.80f, 0.15f, -1.79f), new Vector3(0.80f, 1.37f, 1.90f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.75f, 0.55f, 0.74f) }, { "Door_FR", new Vector3(0.75f, 0.55f, 0.74f) }, { "Hatch", new Vector3(0f, 1.30f, -1.20f) }, { "Bonnet", new Vector3(0f, 0.915f, 0.90f) },
            };
            public override Vector3 Eye => new Vector3(-0.325f, 1.10f, -0.24f);
            public override Vector3 HeadLamp => new Vector3(0.59f, 0.652f, 1.83f);
            public override Vector3 TailLamp => new Vector3(0.59f, 0.715f, -1.72f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.40f, 0.232f, -1.790f), new Vector3(-0.335f, 0.232f, -1.790f) };

            const float Red = 0.512f; // the red line, level round the whole car
            protected override void Cuts()
            {
                Arches();
                var marks = new[] { FrontLine(FogA, 1.5f), FrontLine(FogB, 1.5f), FrontLine(Mouth, 1.5f) };
                Swept(p => Band(p, true, 1.913f, 0.776f, 0.418f, 0.255f, 0.060f, 1.560f, 0.095f, 0.13f, 0.026f), true, 0.776f, 0.418f, 0.255f, 0.060f, 1.560f, 0.13f, 0.026f, UNDER, "bumper", p => Mathf.Min(marks[0](p), Mathf.Min(marks[1](p), Mathf.Min(marks[2](p), lod == 0 ? Mathf.Abs(p.y - Red) : 1f))));
                Swept(p => Band(p, false, 1.800f, 0.768f, 0.425f, 0.235f, 0.060f, 1.545f, 0.070f, 0.12f, 0.026f), false, 0.768f, 0.425f, 0.235f, 0.060f, 1.545f, 0.12f, 0.026f, UNDER, "bumper", p => lod == 0 ? Mathf.Abs(p.y - Red) : 1f);
                Func<Piece, bool> bump = q => q.tag == "bumper";
                if (lod < 2) foreach (var l in new[] { marks[0], marks[1] }) Area(l, REV, 0.002f, null, bump, "fog", 0.006f, TRIM); if (lod < 2) Area(marks[2], DARK, 0.002f, null, bump, "mouth", 0.010f, UNDER, new Vector3(0, 0, -0.03f));
                ClearLamp(FrontLine(Lamp, 1.45f), HEAD, 0.048f, "headlamp"); if (lod < 2) Area(Sym(p => 0.694f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.4f), UNDER, 0.001f, null, Paint, "grille", 0.012f, UNDER, new Vector3(0, 0, -0.045f));
                Pane(FrontLine(Screen, 0f), 0.016f, "screen", UNDER);
                { var l = RearLine(HatchBlack, -1.0f); Area(l, UNDER, 0.003f, Plate(l, 0.013f), Paint, "hatchblack", 0.020f); Area(RearLine(HatchGlass, -1.0f), GLASS, 0f, Inset(0.002f), Tag("hatchblack"), "glass", 0.018f, UNDER); }
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.02f, TRIM); if (lod < 2) { Area(Sym(p => p.y - 0.688f), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); Area(Sym(p => 0.752f - p.y), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); }
                Area(RearLine(Dark, -1.45f), UNDER, 0.002f, Inset(0.002f), Paint, "dark", 0.010f);
                SidePanes(new[] { DoorGlass, Quarter }, 0.013f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(SideLine(Ribbed, 0.45f), UNDER, 0.002f, Inset(0.001f), Paint, "ribbed", 0.010f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.12f * p.x * p.x - 0.868f) - 0.015f, Mathf.Max(p.x - 0.60f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                ArchTrims(0.046f, 0.0125f, UNDER, true);
                var mould = Sym(p => Mathf.Max(Mathf.Abs(p.y - 0.482f) - 0.058f, Mathf.Max(Mathf.Abs(p.z) - 0.86f, 0.5f - p.x))); Area(mould, UNDER, 0.002f, Plate(mould, 0.0125f), Paint, "moulding", 0.018f);
                if (lod == 0) Area(p => Mathf.Abs(p.y - Red) - 0.0085f, ACCENT, 0f, null, q => q.tag == "bumper" || q.tag == "moulding", "red");
                if (lod < 2) Area(SideLine(Handle, 0.5f), DARK, 0.001f, null, Paint, "pocket", 0.001f, -1, new Vector3(-0.016f, 0, 0));
                FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.205f)), "Hatch", "lamp", "white", "amber", "ribbed");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.640f, 0.610f, (p.z - 0.85f) / 0.9f), Mathf.Max(0.895f - p.z - 0.12f * p.x * p.x, 0.728f - p.y)));
            }

            public override void Materials(Material[] m) { EightiesMaterials(m); m[CLOTH] = Shared("carpetred", () => GenAssets.Lit("Car_CarpetRed", new Color(0.46f, 0.03f, 0.035f), TextureGen.Fabric(), 9f, 0f, 0.25f, 1f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                Vector3 At(float x, float y, float from) => Hit(new Vector3(x, y, from), from > 0f ? Vector3.back : Vector3.forward);
                // two bulbs behind the ribbed glass, the amber corner
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2)
                    {
                        foreach (float x in new[] { 0.535f, 0.632f }) { var h = At(sd * x, 0.650f, 2.9f); Dish("Body", CHROME, h + Vector3.back * 0.040f, Quaternion.identity, new[] { (0.020f, 0f), (0.018f, 0.012f), (0.010f, 0.018f), (0f, 0.019f) }, lod == 0 ? 18 : 8); }
                    }
                if (lod == 2) { EndStrip(REV, 0.044f, false, true, (0.470f, 0.664f), (0.700f, 0.664f)); EndStrip(IND, 0.036f, false, true, (0.470f, 0.771f), (0.700f, 0.771f)); }
                if (lod == 2) foreach (float x in new[] { 0.300f, 0.475f }) EndStrip(REV, 0.072f, true, true, (x, 0.355f), (x + 0.145f, 0.355f));
                if (lod > 0)
                {
                    float h = lod == 1 ? 0.018f : 0.022f; BumperLine(ACCENT, Red, h, true, 0.776f, 0.13f, 1.565f); BumperLine(ACCENT, Red, h, false, 0.768f, 0.12f, 1.550f);
                    var mb = In("Body"); for (int sd = -1; sd <= 1; sd += 2) { int n = mb.v.Count; foreach (float z in new[] { 0.855f, 0.43f, 0f, -0.43f, -0.855f }) foreach (float s in new[] { -0.5f, 0.5f }) mb.Add(Hit(new Vector3(sd * 1.4f, Red + s * h, z), Vector3.left * sd) + Vector3.right * sd * (lod == 1 ? 0.0145f : 0.019f), Vector3.right * sd, CLEAN); for (int i = 0; i < 4; i++) mb.QuadN(ACCENT, n + i * 2, n + i * 2 + 1, n + i * 2 + 3, n + i * 2 + 2); }
                }
                int bars = lod == 2 ? 3 : 6; float pitch = 0.122f / (bars + 1);
                for (int i = 0; i < bars; i++) { float y = 0.590f + pitch * (i + 1), w = Mathf.Lerp(0.405f, 0.456f, (y - 0.590f) / 0.122f); int n = lod == 0 ? 12 : lod == 1 ? 6 : 2; var l = new List<Vector3>(); for (int k = 0; k <= n; k++) { float x = Lerp(-w, w, k / (float)n); l.Add(At(x, y, 2.9f) + Vector3.back * 0.008f); } Slat("Body", UNDER, l, lod == 2 ? 0.010f : 0.0055f, 0.022f, Vector3.forward); }
                { var h = At(0, 0.652f, 2.9f); Badge("Body", h, Vector3.Slerp(Vector3.forward, Out(h), 0.5f), new Vector2(0.058f, 0.066f), 0.35f, Vector3.up, 0.002f); }
                // ribs across the panel between the tail lamps and up the rear pillars
                if (lod == 0) for (int i = 0; i < 5; i++) { float y = 0.655f + i * 0.0305f; var l = new List<Vector3>(); for (int k = 0; k <= 10; k++) l.Add(At(Lerp(-0.432f, 0.432f, k / 10f), y, -2.9f) + Vector3.forward * 0.001f); In("Hatch").Tube(UNDER, l, 0.0045f, 5, 1, CLEAN); }
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { int n = lod == 0 ? 7 : 4; for (int i = 0; i < n; i++) { float t = (i + 0.6f) / n, y = Lerp(0.948f, 1.228f, t); var l = new List<Vector3>(); float z0 = Lerp(-1.092f, -0.922f, t), z1 = Lerp(-1.300f, -1.040f, t); for (int k = 0; k <= 3; k++) { var h = Hit(new Vector3(sd * 1.4f, y, Lerp(z0, z1, k / 3f)), Vector3.left * sd); l.Add(h); } In("Body").Tube(UNDER, l, 0.0050f, lod == 0 ? 6 : 3, 1, CLEAN); } var b = Hit(new Vector3(sd * 1.4f, 1.010f, -1.150f), Vector3.left * sd); RoundBadge("Body", b + Out(b) * 0.004f, Out(b), 0.026f); }
                NumberPlate(0.722f, 0.40f, 0.112f, 0.010f, "Hatch");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.485f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.47f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.88f, -1.62f, 0.022f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchblack" || q.tag == "ribbed"));
                Handles(Handle, UNDER); DoorMirrors(new Vector2(0.560f, 0.915f), new Vector3(0.165f, 0.105f, 0.085f), UNDER, 0.024f, 0.45f);
                Tailpipes(0.019f, new Vector3(-0.37f, 0.262f, -1.52f), new Vector3(0.30f, 0.11f, 0.34f)); WiperPair(0.958f, 0.83f, (-0.56f, -0.04f, -0.10f), (0.0f, 0.52f, 0.44f));
                if (lod == 2) SideStrip(TRIM, 0.080f, (-0.475f, 0.91f), (-0.432f, 1.27f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { stitch = ACCENT, carpet = CLOTH, floor = 0.235f, seatX = 0.33f, seatY = 0.075f, seatZ = -0.04f, half = 0.690f, dashTop = 0.880f, dashFront = 0.42f, dashBack = 0.70f, bulkhead = 0.78f, scuttle = 0.915f, sill = 0.890f, rearSill = 0.86f, doorFront = 0.72f, doorBack = -0.46f, roof = 1.300f, headerZ = 0.20f, benchZ = -0.83f, benchY = 0.21f, shelfY = 0.86f, shelfBack = -1.52f, archZ = -1.21f, benchHalf = 0.56f, spokes = new[] { 5f, 175f, 270f } });
                else CabinFar(0.82f, 0.33f, 0.92f, -0.36f, 0.62f, -1.48f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // fifteen-inch alloy: a flat middle and a ring of large slots at the rim
            static readonly Outline Slot = new Outline(0.124f, -0.0285f, 0.008f, 0.163f, -0.0375f, 0.010f, 0.168f, 0f, 0.17f, 0.163f, 0.0375f, 0.010f, 0.124f, 0.0285f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Slot, 10, (r, w, r1) => w * 0.72f - 0.006f * Field.Step(0.100f, 0.120f, r) - 0.008f * Field.Step(0.165f, r1 - 0.004f, r) + 0.010f * Field.Step(r1 - 0.012f, r1, r), 0.123f, 0.027f, 0.007f, WDARK, 0.008f, true);
        }
    }
}
