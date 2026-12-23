using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T12: a square, calm SUV with a long flat bonnet and an upright cabin: a black honeycomb grille,
        // slim lamps at the height of the bonnet, black trims round the arches, roof rails, and tall
        // tail lamps that stand upright beside the rear window and turn outwards at the foot like an L.
        sealed class CarT12 : Everyday
        {
            public CarT12(CarSpec s) : base(s)
            {
                LineY = 0.960f; LineSlope = -0.008f; LineLean = 0.34f; LineK = 0.030f; SideLean = 0.020f; Tuck = 0.20f; TuckY = 0.55f; ArchSwell = 0.012f; NoseBow = 0.13f; TailBow = 0.10f; KNose = 0.06f; KCorner = 0.10f; GlassLean = 0.30f; ArchR = 0.420f;
                trims = 0.055f; belt1 = -0.012f; Side(true, 0.88f, 0.90f, 0.115f, 2.27f, 0.37f, 2.22f, 0.92f, 2.04f, 1.06f, 1.00f, 1.16f, 0.35f, 1.61f, -0.17f, 1.68f, -1.77f, 1.61f, -2.24f, 1.14f, -2.38f, 0.84f, -2.42f, 0.47f); Fit();
                lampEnd = new Outline(0.520f, 0.905f, 0.008f, 1.00f, 0.890f, 0f, 1.00f, 1.000f, 0f, 0.700f, 0.985f, 0.02f, 0.520f, 0.965f, 0.008f); lampSide = new Outline(2.6f, 0.6f, 0f, 2.6f, 1.2f, 0f, 1.760f, 1.010f, 0.01f, 1.820f, 0.930f, 0.02f, 2.00f, 0.80f, 0f);
                bulbs.Add((0.590f, 0.934f, 0.020f)); bulbs.Add((0.660f, 0.937f, 0.020f)); leds.Add(new[] { (0.540f, 0.957f), (0.660f, 0.968f), (0.780f, 0.975f) }); headAt = new Vector3(0.66f, 0.93f, 2.10f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.560f, 0f, 0.420f, 0.560f, 0.05f, 0.520f, 0.660f, 0.05f, 0.508f, 0.955f, 0.010f, -0.5f, 0.965f, 0f), sink = 0.035f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.360f, 0f, 0.620f, 0.360f, 0.03f, 0.680f, 0.440f, 0.03f, 0.600f, 0.480f, 0.03f, -0.5f, 0.480f, 0f), sink = 0.045f, bars = 2 });
                tails.Add((new Outline(0.575f, 0.890f, 0.010f, 1.00f, 0.880f, 0f, 1.00f, 1.560f, 0f, 0.665f, 1.545f, 0.02f, 0.735f, 1.165f, 0.02f, 0.720f, 1.010f, 0.03f, 0.575f, 0.990f, 0.010f), new Outline(-2.8f, 0.5f, 0f, -2.18f, 0.890f, 0.03f, -2.13f, 1.140f, 0.05f, -1.80f, 1.560f, 0.03f, -2.3f, 1.80f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.590f, 0.905f, 0.004f, 0.700f, 0.905f, 0.004f, 0.700f, 0.972f, 0.004f, 0.590f, 0.970f, 0.004f), null, REV, "+white")); tails.Add((new Outline(0.710f, 0.902f, 0.004f, 1.00f, 0.895f, 0f, 1.00f, 0.965f, 0f, 0.710f, 0.972f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.74f, 1.05f, -2.26f);
                FourDoors(-0.42f, -1.14f, -1.28f, -1.85f); Quarter(-1.14f, -1.28f, -1.66f, -1.86f); handles = new[] { (-0.22f, 1.030f), (-1.14f, 1.038f) }; mirror = new Vector2(0.66f, 1.190f); mirrorSize = new Vector3(0.20f, 0.165f, 0.12f);
                bonnet = new Outline(-0.5f, 0.99f, 0f, 0.740f, 0.88f, 0.03f, 0.720f, 1.98f, 0.06f, 0.30f, 2.12f, 0.3f, -0.5f, 2.14f, 0f); lid = new Outline(-0.5f, 0.640f, 0f, 0.560f, 0.640f, 0.05f, 0.570f, 1.000f, 0.02f, 0.715f, 1.020f, 0.02f, 0.725f, 1.165f, 0.02f, 0.640f, 1.580f, 0.05f, -0.5f, 1.585f, 0f); lidAhead = -1.50f; backIn = 0.125f; backLow = 0.05f;
                skirt = 0.330f; bumperR = 0.560f; bumperF = 0.345f; emblemF = new Vector2(0, 0.800f); emblemSize = new Vector2(0.115f, 0.095f); emblemR = new Vector2(0, 1.075f); plateRear = 0.850f; plateFront = 0.500f;
            }
            protected override void MoreFittings()
            {
                RoofRails(0.02f, -1.62f, 0.545f, CHROME); if (Tiny) return; RoofSpoiler(-1.68f, -1.86f, 1.600f, 0.55f, 0.030f);
                if (lod == 0) HexMesh("Body", TRIM, openings[0].o, 0.052f, 0.018f, (x, y) => At(x, y, true, 0.012f), 0.58f, 0.95f, 0.52f, 0.004f);
            }
            static readonly Outline Slot = new Outline(0.076f, -0.012f, 0.008f, 0.206f, -0.080f, 0.014f, 0.214f, 0f, 0.2f, 0.206f, 0.080f, 0.014f, 0.076f, 0.012f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 5, (r, w, r1) => w * 0.80f - 0.020f * Field.Step(0.04f, 0.13f, r) + 0.024f * Field.Step(0.15f, r1, r), 0.032f, 0.010f);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimdusk", () => GenAssets.Lit("Car_RimDusk", new Color(0.085f, 0.087f, 0.092f), TextureGen.PaintDetail(), 2f, 0.6f, 0.6f, 0.15f));
        }
    }
}
