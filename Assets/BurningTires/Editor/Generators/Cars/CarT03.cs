using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T03: a large saloon with a long bonnet and roof on a wide stance: a thin upper grille with room
        // for a badge, a very wide lower one of level bars, slim lamps with three lines of light, tail
        // lamps shaped like a C and a wide bright strip.
        sealed class CarT03 : Everyday
        {
            public CarT03(CarSpec s) : base(s)
            {
                crisp = (7900, 4050, 740); LineY = 0.780f; LineSlope = -0.030f; LineLean = 0.36f; LineK = 0.022f; SideLean = 0.030f; Tuck = 0.20f; TuckY = 0.50f; ArchSwell = 0.014f;
                belt1 = -0.026f; Side(false, 0.82f, 0.87f, 0.130f, 2.39f, 0.29f, 2.34f, 0.65f, 2.09f, 0.82f, 1.02f, 1.00f, 0.24f, 1.40f, -0.20f, 1.45f, -1.03f, 1.37f, -1.76f, 1.07f, -2.40f, 1.04f, -2.50f, 0.38f); Fit();
                lampEnd = new Outline(0.500f, 0.660f, 0.010f, 0.660f, 0.632f, 0.03f, 0.98f, 0.665f, 0f, 0.98f, 0.800f, 0f, 0.740f, 0.752f, 0.06f, 0.500f, 0.712f, 0.010f); lampSide = new Outline(2.7f, 0.5f, 0f, 2.7f, 0.9f, 0f, 1.68f, 0.825f, 0.02f, 1.76f, 0.745f, 0.02f, 2.10f, 0.57f, 0f);
                foreach (float k in new[] { 0f, 1f, 2f }) leds.Add(new[] { (0.700f + k * 0.030f, 0.668f + k * 0.022f), (0.770f + k * 0.018f, 0.688f + k * 0.020f), (0.810f + k * 0.008f, 0.712f + k * 0.018f) }); bulbs.Add((0.585f, 0.690f, 0.026f)); bulbs.Add((0.665f, 0.698f, 0.024f)); headAt = new Vector3(0.66f, 0.70f, 2.16f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.650f, 0f, 0.240f, 0.645f, 0.03f, 0.488f, 0.662f, 0.006f, 0.488f, 0.708f, 0.006f, 0.200f, 0.690f, 0.05f, -0.5f, 0.682f, 0f), sink = 0.022f, bars = 1, barHigh = 0.007f });
                openings.Add(new Opening { o = new Outline(-0.5f, 0.235f, 0f, 0.700f, 0.235f, 0.03f, 0.740f, 0.300f, 0.03f, 0.590f, 0.555f, 0.05f, -0.5f, 0.580f, 0f), sink = 0.050f, bars = 7, barHigh = 0.022f, barMat = TRIM, barDeep = 0.012f });
                tails.Add((new Outline(0.500f, 0.900f, 0.010f, 0.640f, 0.905f, 0.01f, 0.665f, 0.800f, 0.01f, 0.98f, 0.790f, 0f, 0.98f, 0.985f, 0f, 0.500f, 0.965f, 0.012f), new Outline(-2.7f, 0.6f, 0f, -2.22f, 0.79f, 0.02f, -2.06f, 0.945f, 0.02f, -2.7f, 1.02f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.700f, 0.845f, 0.004f, 0.98f, 0.835f, 0f, 0.98f, 0.880f, 0f, 0.695f, 0.885f, 0.004f), null, IND, "+amber")); tails.Add((new Outline(0.510f, 0.908f, 0.004f, 0.630f, 0.912f, 0.004f, 0.630f, 0.930f, 0.004f, 0.510f, 0.928f, 0.004f), null, REV, "+white")); tailAt = new Vector3(0.68f, 0.92f, -2.39f);
                bands.Add((false, CHROME, 0.034f, new[] { (0f, 0.885f), (0.30f, 0.885f), (0.640f, 0.880f) }));
                FourDoors(-0.45f, -1.12f, -1.29f, -1.62f); handles = new[] { (-0.24f, 0.850f), (-1.10f, 0.878f) }; mirror = new Vector2(0.62f, 0.990f);
                bonnet = new Outline(-0.5f, 1.00f, 0f, 0.720f, 0.88f, 0.03f, 0.630f, 1.95f, 0.10f, 0.30f, 2.13f, 0.4f, -0.5f, 2.17f, 0f); lid = new Outline(-0.5f, 0.640f, 0f, 0.480f, 0.640f, 0.04f, 0.505f, 0.870f, 0.02f, 0.690f, 0.975f, 0.02f, 0.690f, 1.50f, 0f, -0.5f, 1.50f, 0f); lidAhead = -1.820f;
                skirt = 0.225f; bumperR = 0.330f; emblemF = new Vector2(0, 0.690f); emblemSize = new Vector2(0.125f, 0.085f); emblemR = new Vector2(0, 0.950f); plateRear = 0.745f; plateFront = 0.420f; strips = new[] { new[] { (0.72f, 0.330f), (0.2f, 0.318f), (-0.4f, 0.318f), (-0.86f, 0.330f) } }; stripWide = 0.014f;
            }
            // a hollow over the sills
            protected override void Ridges() { foreach (float s in new[] { -0.07f, 0f, 0.07f }) { float o = s; Ridge(p => p.y - 0.47f + 0.03f * p.z - o); } }
            protected override float Sculpt(Vector3 p, float d) => p.x < 0.5f || p.y > 0.75f ? d : d + 0.018f * Field.Bell(p.y - 0.47f + 0.03f * p.z, 0.085f) * Field.Step(1.05f, 0.75f, Mathf.Abs(p.z));
            public override Vector3[] Exhausts => new[] { new Vector3(0.58f, 0.275f, -2.44f) };
            static readonly Outline Slot = new Outline(0.074f, -0.010f, 0.006f, 0.194f, -0.034f, 0.010f, 0.200f, 0f, 0.2f, 0.194f, 0.034f, 0.010f, 0.074f, 0.010f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 10, (r, w, r1) => w * 0.80f - 0.024f * Field.Step(0.04f, 0.12f, r) + 0.026f * Field.Step(0.14f, r1, r), 0.030f, 0.010f);
        }
    }
}
