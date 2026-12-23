using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T04: looks like a saloon, but the rear window and the lid are one long hatch: one straight, sharp
        // line from lamp to lamp, a wide low grille of upright ribs in a bright frame, thin pointed tail lamps.
        sealed class CarT04 : Everyday
        {
            public CarT04(CarSpec s) : base(s)
            {
                LineY = 0.850f; LineSlope = -0.018f; LineLean = 0.52f; LineK = 0.004f; SideLean = 0.022f; Tuck = 0.20f; TuckY = 0.50f; ArchSwell = 0.010f;
                belt1 = -0.020f; Side(false, 0.82f, 0.87f, 0.125f, 2.23f, 0.29f, 2.19f, 0.71f, 1.95f, 0.88f, 0.92f, 1.01f, 0.17f, 1.43f, -0.21f, 1.47f, -1.05f, 1.40f, -1.99f, 1.07f, -2.36f, 1.03f, -2.46f, 0.37f); Fit();
                lampEnd = new Outline(0.500f, 0.655f, 0.006f, 0.700f, 0.635f, 0.03f, 0.98f, 0.660f, 0f, 0.98f, 0.850f, 0f, 0.740f, 0.808f, 0.05f, 0.530f, 0.765f, 0.006f); lampSide = new Outline(2.6f, 0.5f, 0f, 2.6f, 0.95f, 0f, 1.60f, 0.855f, 0.01f, 1.68f, 0.760f, 0.02f, 1.98f, 0.58f, 0f);
                bulbs.Add((0.600f, 0.705f, 0.030f)); bulbs.Add((0.695f, 0.720f, 0.028f)); leds.Add(new[] { (0.545f, 0.752f), (0.660f, 0.775f), (0.770f, 0.795f) }); leds.Add(new[] { (0.545f, 0.668f), (0.660f, 0.662f), (0.760f, 0.672f) }); headAt = new Vector3(0.65f, 0.715f, 2.02f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.535f, 0f, 0.380f, 0.535f, 0.015f, 0.470f, 0.640f, 0.010f, 0.500f, 0.725f, 0.015f, 0.300f, 0.752f, 0.05f, -0.5f, 0.760f, 0f), sink = 0.035f, upright = true, bars = 11, barHigh = 0.010f, barMat = TRIM, frame = CHROME, frameR = 0.009f });
                openings.Add(new Opening { o = new Outline(-0.5f, 0.250f, 0f, 0.640f, 0.250f, 0.02f, 0.690f, 0.370f, 0.03f, 0.560f, 0.385f, 0.02f, 0.450f, 0.340f, 0.03f, -0.5f, 0.340f, 0f), sink = 0.045f, bars = 2 });
                tails.Add((new Outline(0.440f, 0.905f, 0.004f, 0.700f, 0.822f, 0.02f, 0.98f, 0.815f, 0f, 0.98f, 0.965f, 0f, 0.700f, 0.955f, 0.02f, 0.440f, 0.932f, 0.004f), new Outline(-2.7f, 0.6f, 0f, -2.18f, 0.80f, 0.01f, -2.02f, 0.930f, 0.005f, -2.7f, 1.02f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.640f, 0.868f, 0.004f, 0.98f, 0.850f, 0f, 0.98f, 0.885f, 0f, 0.560f, 0.893f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.68f, 0.89f, -2.34f);
                FourDoors(-0.43f, -1.12f, -1.24f, -1.70f); handles = new[] { (-0.23f, 0.885f), (-1.06f, 0.898f) }; mirror = new Vector2(0.56f, 1.005f);
                bonnet = new Outline(-0.5f, 0.92f, 0f, 0.700f, 0.80f, 0.03f, 0.650f, 1.80f, 0.06f, 0.30f, 1.99f, 0.4f, -0.5f, 2.03f, 0f); lid = new Outline(-0.5f, 0.560f, 0f, 0.480f, 0.560f, 0.05f, 0.540f, 0.860f, 0.02f, 0.555f, 0.960f, 0.02f, 0.690f, 1.030f, 0.03f, 0.580f, 1.425f, 0.05f, -0.5f, 1.435f, 0f); lidAhead = -0.960f; backLow = 0.045f;
                skirt = 0.225f; bumperR = 0.330f; emblemF = new Vector2(0, 0.800f); emblemSize = new Vector2(0.080f, 0.070f); plateRear = 0.700f; plateFront = 0.440f;
            }
            // letters' room: a shallow level hollow across the hatch, with an empty bright bar in it
            protected override float Sculpt(Vector3 p, float d) => p.z > -2.2f || p.x > 0.5f ? d : d + 0.004f * Field.Step(0.42f, 0.36f, p.x) * Field.Bell(p.y - 0.905f, 0.022f);
            static readonly Outline Slot = new Outline(0.060f, -0.012f, 0.008f, 0.184f, -0.056f, 0.014f, 0.190f, 0f, 0.2f, 0.184f, 0.056f, 0.014f, 0.060f, 0.012f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 7, (r, w, r1) => w * 0.80f - 0.020f * Field.Step(0.04f, 0.12f, r) + 0.024f * Field.Step(0.14f, r1, r), 0.030f, 0.010f);
        }
    }
}
