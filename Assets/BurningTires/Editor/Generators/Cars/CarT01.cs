using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T01: a mid-size saloon with a softly sloping roof and a short boot: slim lamps that run into
        // a thin strip on the nose, a very large dark trapezoid grille, one rising shoulder line.
        sealed class CarT01 : Everyday
        {
            public CarT01(CarSpec s) : base(s)
            {
                crisp = (8200, 4100, 740); LineY = 0.800f; LineSlope = -0.045f; LineLean = 0.34f; LineK = 0.030f; SideLean = 0.035f; Tuck = 0.20f; TuckY = 0.50f; ArchSwell = 0.012f;
                belt1 = -0.028f; Side(false, 0.80f, 0.86f, 0.125f, 2.30f, 0.29f, 2.25f, 0.65f, 2.02f, 0.83f, 1.05f, 0.99f, 0.31f, 1.39f, -0.11f, 1.44f, -0.94f, 1.36f, -1.64f, 1.05f, -2.24f, 1.02f, -2.33f, 0.37f); Fit();
                lampEnd = new Outline(0.430f, 0.668f, 0.008f, 0.640f, 0.640f, 0.05f, 0.98f, 0.660f, 0f, 0.98f, 0.800f, 0f, 0.700f, 0.760f, 0.08f, 0.430f, 0.700f, 0.008f); lampSide = new Outline(2.6f, 0.5f, 0f, 2.6f, 0.9f, 0f, 1.62f, 0.830f, 0.02f, 1.70f, 0.735f, 0.03f, 2.02f, 0.58f, 0f);
                bulbs.Add((0.610f, 0.700f, 0.026f)); bulbs.Add((0.700f, 0.712f, 0.024f)); leds.Add(new[] { (0.460f, 0.676f), (0.560f, 0.665f), (0.660f, 0.664f), (0.760f, 0.680f) }); headAt = new Vector3(0.63f, 0.70f, 2.10f);
                bands.Add((true, TRIM, 0.020f, new[] { (0f, 0.690f), (0.2f, 0.688f), (0.428f, 0.683f) })); bands.Add((false, CHROME, 0.022f, new[] { (0f, 0.873f), (0.24f, 0.873f), (0.468f, 0.872f) }));
                openings.Add(new Opening { o = new Outline(-0.5f, 0.245f, 0f, 0.655f, 0.245f, 0.03f, 0.690f, 0.300f, 0.03f, 0.455f, 0.590f, 0.035f, -0.5f, 0.605f, 0f), sink = 0.045f, bars = 7, barHigh = 0.011f, frame = TRIM, frameR = 0.006f });
                tails.Add((new Outline(0.470f, 0.842f, 0.012f, 0.98f, 0.800f, 0f, 0.98f, 0.948f, 0f, 0.480f, 0.905f, 0.014f), new Outline(-2.6f, 0.6f, 0f, -2.02f, 0.80f, 0.02f, -1.90f, 0.925f, 0.02f, -2.6f, 1.02f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.500f, 0.848f, 0.004f, 0.625f, 0.843f, 0.004f, 0.625f, 0.866f, 0.004f, 0.500f, 0.868f, 0.004f), null, REV, "+white")); tails.Add((new Outline(0.640f, 0.842f, 0.004f, 0.98f, 0.820f, 0f, 0.98f, 0.850f, 0f, 0.640f, 0.866f, 0.004f), new Outline(-2.6f, 0.6f, 0f, -2.02f, 0.80f, 0.02f, -1.90f, 0.925f, 0.02f, -2.6f, 1.02f, 0f), IND, "+amber")); tailAt = new Vector3(0.66f, 0.875f, -2.22f);
                FourDoors(-0.42f, -1.03f, -1.18f, -1.47f);
                handles = new[] { (-0.22f, 0.845f), (-1.02f, 0.880f) }; mirror = new Vector2(0.62f, 0.985f);
                bonnet = new Outline(-0.5f, 1.02f, 0f, 0.690f, 0.92f, 0.03f, 0.590f, 1.90f, 0.10f, 0.30f, 2.06f, 0.5f, -0.5f, 2.10f, 0f); lid = new Outline(-0.5f, 0.600f, 0f, 0.455f, 0.600f, 0.05f, 0.475f, 0.840f, 0.02f, 0.660f, 0.960f, 0.02f, 0.660f, 1.45f, 0f, -0.5f, 1.45f, 0f); lidAhead = -1.700f;
                skirt = 0.225f; bumperR = 0.330f; emblemF = new Vector2(0, 0.648f); emblemR = new Vector2(0, 0.930f); plateRear = 0.700f; plateFront = 0.430f;
            }
            static readonly Outline Slot = new Outline(0.078f, -0.004f, 0.004f, 0.182f, -0.040f, 0.014f, 0.187f, 0f, 0.2f, 0.182f, 0.040f, 0.014f, 0.078f, 0.004f, 0.004f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 10, (r, w, r1) => w * 0.80f - 0.020f * Field.Step(0.04f, 0.13f, r) + 0.022f * Field.Step(0.15f, r1, r), 0.030f, 0.010f);
        }
    }
}
