using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T14: a huge off-roader with square sides, a tall bonnet that dips in the middle and a long flat
        // roof: a large grille of thick level bars between high lamps, flat doors, wide arches, side
        // steps and roof rails, blocks of tail lamps beside an upright tailgate.
        sealed class CarT14 : Everyday
        {
            public CarT14(CarSpec s) : base(s)
            {
                LineY = 1.080f; LineSlope = 0f; LineLean = 0.24f; LineK = 0.040f; SideLean = 0.012f; Tuck = 0.20f; TuckY = 0.60f; ArchSwell = 0.028f; NoseBow = 0.09f; TailBow = 0.07f; KNose = 0.05f; KCorner = 0.09f; KTop = 0.045f; GlassLean = 0.22f; RoofCrown = 0.05f; KRoof = 0.07f; ScreenBow = 0.07f; ArchR = 0.462f;
                belt1 = 0f; Side(true, 0.92f, 0.94f, 0.090f, 2.35f, 0.49f, 2.31f, 1.07f, 2.16f, 1.21f, 0.96f, 1.30f, 0.36f, 1.87f, -0.14f, 1.95f, -2.13f, 1.89f, -2.48f, 1.32f, -2.58f, 0.97f, -2.63f, 0.54f); Fit();
                lampEnd = new Outline(0.560f, 0.930f, 0.015f, 1.10f, 0.930f, 0f, 1.10f, 1.120f, 0f, 0.560f, 1.095f, 0.015f); lampSide = new Outline(2.7f, 0.6f, 0f, 2.7f, 1.3f, 0f, 1.970f, 1.120f, 0.02f, 2.010f, 0.935f, 0.02f); bulbs.Add((0.640f, 1.015f, 0.042f)); bulbs.Add((0.750f, 1.012f, 0.038f)); leds.Add(new[] { (0.580f, 0.950f), (0.700f, 0.948f), (0.830f, 0.950f) }); headAt = new Vector3(0.71f, 1.01f, 2.22f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.720f, 0f, 0.480f, 0.720f, 0.03f, 0.545f, 0.900f, 0.03f, 0.540f, 1.080f, 0.015f, -0.5f, 1.085f, 0f), sink = 0.050f, bars = 4, barHigh = 0.040f, barDeep = 0.004f, barMat = CHROME, frame = CHROME, frameR = 0.013f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.500f, 0f, 0.520f, 0.500f, 0.03f, 0.500f, 0.620f, 0.03f, -0.5f, 0.620f, 0f), sink = 0.05f, bars = 2 }); openings.Add(new Opening { o = new Outline(0.640f, 0.620f, 0.02f, 0.840f, 0.640f, 0.02f, 0.840f, 0.760f, 0.02f, 0.660f, 0.730f, 0.02f), sink = 0.03f });
                tails.Add((new Outline(0.640f, 0.990f, 0.015f, 1.10f, 0.990f, 0f, 1.10f, 1.270f, 0f, 0.660f, 1.270f, 0.015f), new Outline(-2.9f, 0.6f, 0f, -2.400f, 0.990f, 0.02f, -2.330f, 1.270f, 0.02f, -2.9f, 1.4f, 0f), TAIL, "lamp")); tails.Add((new Outline(0.660f, 1.010f, 0.004f, 1.10f, 1.010f, 0f, 1.10f, 1.085f, 0f, 0.660f, 1.085f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.80f, 1.14f, -2.50f);
                FourDoors(-0.42f, -1.20f, -1.26f, -2.10f, 0.40f); Quarter(-1.20f, -1.26f, -2.03f, -2.16f, 0.01f); handles = new[] { (-0.22f, 1.170f), (-1.10f, 1.170f) }; handleMat = CHROME; mirror = new Vector2(0.68f, 1.350f); mirrorSize = new Vector3(0.22f, 0.215f, 0.13f);
                bonnet = new Outline(-0.5f, 0.95f, 0f, 0.820f, 0.88f, 0.03f, 0.800f, 2.08f, 0.06f, -0.5f, 2.22f, 0f); lid = new Outline(-0.5f, 0.800f, 0f, 0.620f, 0.800f, 0.03f, 0.635f, 1.290f, 0.02f, 0.700f, 1.860f, 0.05f, -0.5f, 1.865f, 0f); lidAhead = -1.90f; backIn = 0.10f; backLow = 0.06f;
                skirt = 0.400f; bumperF = 0.470f; emblemF = new Vector2(0, 0.900f); emblemSize = new Vector2(0.155f, 0.105f); emblemR = new Vector2(0, 1.180f); plateRear = 1.010f; plateFront = 0.565f;
                bands.Add((false, CHROME, 0.060f, new[] { (0f, 1.230f), (0.30f, 1.230f), (0.600f, 1.230f) }));
            }
            // the bonnet dips in the middle, between two broad ridges
            protected override float Sculpt(Vector3 p, float d) => p.z < 0.9f || p.y < 1.05f ? d : d + 0.030f * Field.Step(0.42f, 0.22f, p.x) * Field.Step(0.95f, 1.25f, p.z) * Field.Step(2.26f, 1.95f, p.z);
            protected override void MoreFittings()
            {
                RoofRails(0.05f, -1.95f, 0.665f, CHROME, 0.030f); SideSteps(0.86f, -0.86f, 0.360f, 0.900f); if (!Tiny) RoofSpoiler(-2.02f, -2.20f, 1.885f, 0.64f, 0.035f);
            }
            static readonly Outline Slot = new Outline(0.082f, -0.016f, 0.010f, 0.204f, -0.066f, 0.016f, 0.212f, 0f, 0.2f, 0.204f, 0.066f, 0.016f, 0.082f, 0.016f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 6, (r, w, r1) => w * 0.72f - 0.012f * Field.Step(0.05f, 0.14f, r) + 0.020f * Field.Step(0.15f, r1, r), 0.046f, 0.020f);
        }
    }
}
