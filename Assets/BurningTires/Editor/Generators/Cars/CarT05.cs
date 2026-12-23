using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T05: a simple, slightly tall budget saloon with a short boot and plain surfaces: a slim dark
        // grille whose badge runs into Y-shaped lamps, black sills, plain wheel covers, a small lip on the boot.
        sealed class CarT05 : Everyday
        {
            public CarT05(CarSpec s) : base(s)
            {
                LineY = 0.700f; UpBow = 0.30f; LowBow = 0.10f; LowTuck = 0.9f; ArchSwell = 0.020f; SwellWide = 0.10f;
                belt1 = -0.012f; Side(false, 0.84f, 0.87f, 0.140f, 2.15f, 0.33f, 2.11f, 0.75f, 1.89f, 0.90f, 0.97f, 1.04f, 0.31f, 1.46f, -0.13f, 1.50f, -0.92f, 1.43f, -1.49f, 1.08f, -2.15f, 1.05f, -2.24f, 0.39f); Fit();
                lampEnd = new Outline(0.510f, 0.700f, 0.010f, 0.660f, 0.650f, 0.03f, 0.98f, 0.680f, 0f, 0.98f, 0.890f, 0f, 0.760f, 0.850f, 0.05f, 0.510f, 0.782f, 0.012f); lampSide = new Outline(2.5f, 0.5f, 0f, 2.5f, 1.0f, 0f, 1.62f, 0.905f, 0.03f, 1.67f, 0.780f, 0.03f, 1.90f, 0.60f, 0f);
                bulbs.Add((0.720f, 0.765f, 0.040f)); leds.Add(new[] { (0.530f, 0.742f), (0.610f, 0.742f), (0.660f, 0.785f), (0.740f, 0.822f) }); leds.Add(new[] { (0.612f, 0.738f), (0.660f, 0.700f), (0.730f, 0.685f) }); headAt = new Vector3(0.70f, 0.76f, 1.96f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.672f, 0f, 0.300f, 0.675f, 0.02f, 0.500f, 0.700f, 0.010f, 0.500f, 0.782f, 0.010f, 0.300f, 0.790f, 0.03f, -0.5f, 0.795f, 0f), sink = 0.030f, bars = 3, barHigh = 0.010f });
                openings.Add(new Opening { o = new Outline(-0.5f, 0.270f, 0f, 0.540f, 0.270f, 0.03f, 0.600f, 0.350f, 0.03f, 0.500f, 0.480f, 0.03f, -0.5f, 0.490f, 0f), sink = 0.045f, bars = 4, barHigh = 0.012f });
                bands.Add((true, CHROME, 0.012f, new[] { (0.075f, 0.735f), (0.28f, 0.737f), (0.495f, 0.742f) }));
                tails.Add((new Outline(0.560f, 0.790f, 0.02f, 0.98f, 0.770f, 0f, 0.98f, 0.985f, 0f, 0.560f, 0.975f, 0.02f), new Outline(-2.5f, 0.6f, 0f, -2.02f, 0.77f, 0.03f, -1.93f, 0.985f, 0.03f, -2.5f, 1.05f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.575f, 0.905f, 0.003f, 0.655f, 0.880f, 0.003f, 0.655f, 0.892f, 0.003f, 0.575f, 0.960f, 0.003f), null, REV, "+white")); tails.Add((new Outline(0.670f, 0.800f, 0.003f, 0.98f, 0.790f, 0f, 0.98f, 0.860f, 0f, 0.670f, 0.868f, 0.003f), null, IND, "+amber")); tailAt = new Vector3(0.68f, 0.90f, -2.12f);
                FourDoors(-0.42f, -0.99f, -1.13f, 0f); handles = new[] { (-0.24f, 0.870f), (-0.99f, 0.880f) }; mirror = new Vector2(0.63f, 1.040f); mirrorSize = new Vector3(0.205f, 0.150f, 0.11f);
                bonnet = new Outline(-0.5f, 0.97f, 0f, 0.700f, 0.87f, 0.03f, 0.640f, 1.75f, 0.08f, 0.30f, 1.93f, 0.4f, -0.5f, 1.96f, 0f); lid = new Outline(-0.5f, 0.600f, 0f, 0.510f, 0.600f, 0.05f, 0.535f, 0.790f, 0.02f, 0.545f, 0.985f, 0.02f, 0.670f, 1.030f, 0.02f, 0.670f, 1.55f, 0f, -0.5f, 1.55f, 0f); lidAhead = -1.545f;
                skirt = 0.290f; bumperR = 0.370f; bumperF = 0.250f; handleMat = UNDER; mirrorMat = UNDER; emblemF = new Vector2(0, 0.735f); emblemSize = new Vector2(0.140f, 0.062f); emblemR = new Vector2(0, 0.960f); plateRear = 0.720f; plateFront = 0.400f;
            }
            // the small lip on the boot
            protected override float Sculpt(Vector3 p, float d) => p.z > -1.9f || p.y < 0.95f ? d : d - 0.014f * Field.Bell(p.z + 2.10f, 0.05f) * Field.Step(0.70f, 0.60f, p.x);
            static readonly Outline Slot = new Outline(0.140f, -0.016f, 0.008f, 0.172f, -0.020f, 0.010f, 0.176f, 0f, 0.2f, 0.172f, 0.020f, 0.010f, 0.140f, 0.016f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 9, (r, w, r1) => w * 0.80f + 0.016f * Field.Step(0.15f, 0.05f, r) - 0.004f * Mathf.Cos(Mathf.PI * r / r1), 0.030f, 0.006f);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimcover", () => GenAssets.Lit("Car_WheelCover", new Color(0.62f, 0.63f, 0.645f), TextureGen.PaintDetail(), 2f, 0.35f, 0.55f, 0.15f));
        }
    }
}
