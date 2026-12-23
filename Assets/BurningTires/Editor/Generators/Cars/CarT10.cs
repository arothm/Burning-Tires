using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T10: a sleek five-door wedge whose windscreen lies almost in line with the bonnet: lamps like a
        // C round the corners, a smooth nose over a low dark intake, rear handles hidden in the window
        // frame, one thin bar of light across the whole tail, a dark lower bumper, slim tall wheels.
        sealed class CarT10 : Everyday
        {
            public CarT10(CarSpec s) : base(s)
            {
                LineY = 0.760f; LineSlope = -0.060f; LineLean = 0.36f; LineK = 0.040f; SideLean = 0.03f; Tuck = 0.20f; TuckY = 0.50f; ArchSwell = 0.020f; KTop = 0.08f; KNose = 0.09f; KCorner = 0.11f; NoseBow = 0.17f;
                belt1 = -0.045f; Side(false, 0.80f, 0.86f, 0.125f, 2.31f, 0.29f, 2.26f, 0.60f, 2.03f, 0.80f, 1.34f, 0.97f, 0.19f, 1.39f, -0.13f, 1.43f, -1.15f, 1.34f, -1.97f, 1.09f, -2.20f, 1.03f, -2.29f, 0.37f); Fit();
                screenLowY = 0.008f; lampEnd = new Outline(0.560f, 0.690f, 0.010f, 0.700f, 0.655f, 0.02f, 0.740f, 0.570f, 0.03f, 0.98f, 0.560f, 0f, 0.98f, 0.790f, 0f, 0.740f, 0.752f, 0.04f, 0.560f, 0.715f, 0.010f); lampSide = new Outline(2.7f, 0.45f, 0f, 2.7f, 1.0f, 0f, 1.640f, 0.815f, 0.01f, 1.900f, 0.690f, 0.04f, 1.960f, 0.560f, 0.02f);
                leds.Add(new[] { (0.575f, 0.703f), (0.660f, 0.716f), (0.740f, 0.734f) }); leds.Add(new[] { (0.745f, 0.655f), (0.775f, 0.620f), (0.790f, 0.590f) }); bulbs.Add((0.735f, 0.690f, 0.022f)); headAt = new Vector3(0.70f, 0.69f, 2.03f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.235f, 0f, 0.590f, 0.235f, 0.02f, 0.560f, 0.340f, 0.03f, 0.400f, 0.420f, 0.03f, -0.5f, 0.425f, 0f), sink = 0.045f, bars = 3 });
                tails.Add((new Outline(-0.5f, 0.900f, 0f, 0.560f, 0.900f, 0.01f, 0.700f, 0.880f, 0.02f, 0.98f, 0.845f, 0f, 0.98f, 0.945f, 0f, 0.600f, 0.938f, 0.02f, -0.5f, 0.932f, 0f), new Outline(-2.6f, 0.5f, 0f, -2.06f, 0.850f, 0.01f, -1.920f, 0.948f, 0.008f, -2.6f, 1.02f, 0f), TAIL, "lamp")); tailAt = new Vector3(0.62f, 0.915f, -2.17f);
                FourDoors(-0.42f, -1.08f, -1.20f, -1.66f); handles = new[] { (-0.23f, 0.885f) }; mirror = new Vector2(0.62f, 0.965f);
                bonnet = new Outline(-0.5f, 1.31f, 0f, 0.690f, 1.20f, 0.04f, 0.630f, 1.84f, 0.10f, 0.30f, 2.05f, 0.3f, -0.5f, 2.08f, 0f); lid = new Outline(-0.5f, 0.560f, 0f, 0.480f, 0.560f, 0.05f, 0.545f, 0.89f, 0.02f, 0.560f, 0.950f, 0.02f, 0.660f, 1.060f, 0.03f, 0.560f, 1.365f, 0.05f, -0.5f, 1.375f, 0f); lidAhead = -1.040f; backLow = 0.040f;
                skirt = 0.235f; bumperR = 0.480f; emblemF = new Vector2(0, 0.660f); emblemSize = new Vector2(0.105f, 0.072f); emblemR = new Vector2(0, 0.845f); plateRear = 0.690f; plateFront = 0.380f;
            }
            static readonly Outline Slot = new Outline(0.066f, -0.010f, 0.005f, 0.194f, -0.062f, 0.010f, 0.200f, 0f, 0.2f, 0.194f, 0.040f, 0.010f, 0.066f, 0.004f, 0.005f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 7, (r, w, r1) => w * 0.80f - 0.010f * Field.Step(0.04f, 0.14f, r) + 0.014f * Field.Step(0.16f, r1, r), 0.030f, 0.008f);
        }
    }
}
