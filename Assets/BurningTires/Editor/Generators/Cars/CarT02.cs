using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T02: a low, sharp saloon with a fast roof and a high, cut-off tail: three creases meet at one
        // point low on the front door and fold the side into triangles, a wide patterned grille runs
        // into the lamps, a thin light bar joins the tail lamps in the shape of an H.
        sealed class CarT02 : Everyday
        {
            public CarT02(CarSpec s) : base(s)
            {
                LineY = 0.790f; LineSlope = -0.065f; LineLean = 0.40f; LineK = 0.014f; SideLean = 0.030f; Tuck = 0.22f; TuckY = 0.48f; ArchSwell = 0.008f;
                belt1 = -0.042f; Side(false, 0.80f, 0.86f, 0.130f, 2.26f, 0.28f, 2.21f, 0.59f, 1.98f, 0.79f, 0.99f, 0.98f, 0.19f, 1.37f, -0.24f, 1.42f, -1.04f, 1.33f, -1.84f, 1.06f, -2.36f, 1.05f, -2.45f, 0.37f); Fit();
                lampEnd = new Outline(0.500f, 0.640f, 0.010f, 0.640f, 0.606f, 0.03f, 0.98f, 0.655f, 0f, 0.98f, 0.770f, 0f, 0.720f, 0.725f, 0.06f, 0.500f, 0.672f, 0.010f); lampSide = new Outline(2.6f, 0.45f, 0f, 2.6f, 0.9f, 0f, 1.58f, 0.800f, 0.015f, 1.66f, 0.735f, 0.02f, 2.00f, 0.55f, 0f);
                bulbs.Add((0.640f, 0.663f, 0.023f)); bulbs.Add((0.725f, 0.683f, 0.022f)); leds.Add(new[] { (0.530f, 0.668f), (0.620f, 0.690f), (0.700f, 0.712f), (0.770f, 0.730f) }); headAt = new Vector3(0.66f, 0.67f, 2.02f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.340f, 0f, 0.400f, 0.345f, 0.02f, 0.720f, 0.480f, 0.02f, 0.640f, 0.590f, 0.02f, 0.490f, 0.648f, 0.01f, -0.5f, 0.660f, 0f), sink = 0.030f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.225f, 0f, 0.560f, 0.225f, 0.02f, 0.520f, 0.300f, 0.02f, -0.5f, 0.305f, 0f), sink = 0.035f, bars = 2 });
                tails.Add((new Outline(0.560f, 0.850f, 0.008f, 0.700f, 0.780f, 0.02f, 0.98f, 0.800f, 0f, 0.98f, 1.000f, 0f, 0.690f, 0.985f, 0.02f, 0.560f, 0.935f, 0.008f), new Outline(-2.6f, 0.6f, 0f, -2.20f, 0.80f, 0.01f, -2.14f, 0.895f, 0.01f, -2.02f, 0.965f, 0.01f, -2.6f, 1.02f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.680f, 0.800f, 0.004f, 0.98f, 0.815f, 0f, 0.98f, 0.850f, 0f, 0.655f, 0.840f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.70f, 0.90f, -2.33f);
                bands.Add((false, TAIL, 0.022f, new[] { (0f, 0.893f), (0.28f, 0.893f), (0.562f, 0.893f) })); bands.Add((false, TRIM, 0.055f, new[] { (0f, 0.852f), (0.28f, 0.852f), (0.540f, 0.850f) }));
                FourDoors(-0.45f, -1.10f, -1.26f, -1.62f); handles = new[] { (-0.25f, 0.862f), (-1.09f, 0.905f) }; mirror = new Vector2(0.60f, 0.985f);
                bonnet = new Outline(-0.5f, 0.98f, 0f, 0.700f, 0.86f, 0.03f, 0.640f, 1.80f, 0.06f, 0.30f, 2.03f, 0.3f, -0.5f, 2.06f, 0f); lid = new Outline(-0.5f, 0.640f, 0f, 0.440f, 0.640f, 0.03f, 0.545f, 0.850f, 0.02f, 0.560f, 0.945f, 0.02f, 0.660f, 1.000f, 0.02f, 0.660f, 1.45f, 0f, -0.5f, 1.45f, 0f); lidAhead = -1.900f;
                skirt = 0.215f; bumperR = 0.350f; emblemF = new Vector2(0, 0.700f); emblemR = new Vector2(0, 0.960f); plateRear = 0.500f; plateFront = 0.405f;
            }
            // the folds of the side
            protected override void Ridges() { Ridge(new Vector2(0.62f, 0.420f), new Vector2(-1.75f, 0.900f)); Ridge(new Vector2(0.62f, 0.420f), new Vector2(-1.30f, 0.330f)); Ridge(new Vector2(0.60f, 0.425f), new Vector2(0.92f, 0.86f)); }
            protected override float Sculpt(Vector3 p, float d) => p.x < 0.5f || p.y > 0.95f ? d : d + Facet(p, new Vector2(0.62f, 0.420f), new Vector2(-1.75f, 0.900f), new Vector2(-1.30f, 0.330f), 0.15f, 0.026f, 0.030f) + Facet(p, new Vector2(0.60f, 0.425f), new Vector2(0.92f, 0.86f), new Vector2(-1.2f, 0.86f), 0.10f, 0.012f, 0.030f);
            protected override void MoreFittings()
            {
                if (lod == 2) return; // small bright facets in the grille
                for (int r = 0; r < 4; r++) for (int i = 0; i < 7; i++) foreach (int sd in new[] { -1, 1 }) { float x = 0.05f + i * 0.088f + (r & 1) * 0.044f, y = 0.405f + r * 0.062f; if (openings[0].o.D(x, y) > -0.030f) continue; var h = At(sd * x, y, true, 0.012f); int a = In("Body").v.Count; var mb = In("Body"); var n = (Out(h) + Vector3.up * 0.5f).normalized; mb.Add(h + new Vector3(-0.034f, 0, 0), n, CLEAN); mb.Add(h + new Vector3(0, 0.022f, -0.006f), n, CLEAN); mb.Add(h + new Vector3(0.034f, 0, 0), n, CLEAN); mb.Add(h + new Vector3(0, -0.022f, 0.004f), n, CLEAN); mb.QuadN(TRIM, a, a + 1, a + 2, a + 3); }
            }
            static readonly Outline Slot = new Outline(0.066f, -0.006f, 0.004f, 0.184f, -0.074f, 0.012f, 0.190f, 0f, 0.2f, 0.184f, 0.062f, 0.012f, 0.066f, 0.006f, 0.004f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 7, (r, w, r1) => w * 0.78f - 0.018f * Field.Step(0.04f, 0.13f, r) + 0.022f * Field.Step(0.15f, r1, r), 0.030f, 0.010f);
        }
    }
}
