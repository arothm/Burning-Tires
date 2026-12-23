using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T17: a very large, square pickup with four full doors: an upright grille with two thick level
        // bars between C-shaped lights, a bright bumper, a front window whose sill steps down at the
        // mirror, tall square tail lamps and a flat tailgate with a wide pressed field.
        sealed class CarT17 : Pickup
        {
            public CarT17(CarSpec s) : base(s)
            {
                LineY = 1.180f; LineSlope = 0f; LineLean = 0.20f; LineK = 0.040f; SideLean = 0.010f; Tuck = 0.14f; TuckY = 0.62f; ArchSwell = 0.022f; SwellWide = 0.09f; NoseBow = 0.06f; TailBow = 0.02f; KNose = 0.05f; KCorner = 0.075f; KTop = 0.022f; KTailCorner = 0.022f; GlassLean = 0.24f; ArchR = 0.475f; RoofCrown = 0.05f; KRoof = 0.06f;
                belt1 = 0f; Side(false, 0.93f, 0.97f, 0.110f, 2.80f, 0.59f, 2.74f, 1.14f, 2.62f, 1.26f, 1.27f, 1.35f, 0.62f, 1.90f, 0.15f, 1.96f, -1.03f, 1.90f, -1.21f, 1.37f, -3.03f, 1.37f, -3.09f, 0.67f); tailIn = 0.060f; noseIn = 0.045f; top[1] = 1.24f; belt0 = Waist + 0.085f; step = 0.055f; stepZ = 0.62f; GlassFoot = new Cv(1.37f, W - 0.185f, 0.77f, W - 0.110f, -0.6f, W - 0.110f, -1.21f, W - 0.120f, -3.09f, W - 0.14f); Fit();
                lampEnd = new Outline(0.650f, 0.840f, 0.015f, 1.10f, 0.840f, 0f, 1.10f, 1.170f, 0f, 0.650f, 1.170f, 0.015f); lampSide = new Outline(3.1f, 0.6f, 0f, 3.1f, 1.4f, 0f, 2.520f, 1.170f, 0.015f, 2.520f, 0.840f, 0.015f); bulbs.Add((0.775f, 1.005f, 0.055f)); leds.Add(new[] { (0.900f, 1.145f), (0.780f, 1.146f), (0.672f, 1.146f) }); leds.Add(new[] { (0.900f, 0.866f), (0.780f, 0.865f), (0.672f, 0.865f) }); headAt = new Vector3(0.78f, 1.00f, 2.66f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.830f, 0f, 0.638f, 0.830f, 0.02f, 0.638f, 1.170f, 0.02f, -0.5f, 1.170f, 0f), sink = 0.05f, frame = CHROME, frameR = 0.016f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.480f, 0f, 0.460f, 0.480f, 0.02f, 0.440f, 0.530f, 0.02f, -0.5f, 0.530f, 0f), sink = 0.05f });
                var ts = new Outline(-3.4f, 0.5f, 0f, -2.960f, 0.900f, 0.015f, -2.960f, 1.310f, 0.015f, -3.4f, 1.5f, 0f); tails.Add((new Outline(0.830f, 0.900f, 0.012f, 1.10f, 0.900f, 0f, 1.10f, 1.310f, 0f, 0.830f, 1.310f, 0.012f), ts, TAIL, "lamp")); tails.Add((new Outline(0.80f, 1.040f, 0f, 1.10f, 1.040f, 0f, 1.10f, 1.140f, 0f, 0.80f, 1.140f, 0f), null, REV, "+white")); tails.Add((new Outline(0.80f, 0.905f, 0f, 1.10f, 0.905f, 0f, 1.10f, 0.980f, 0f, 0.80f, 0.980f, 0f), null, IND, "+amber")); tailAt = new Vector3(0.91f, 1.22f, -3.02f);
                FourDoors(0.08f, -0.93f, -1.02f, 0f, 0.44f, 0.040f); handles = new[] { (0.30f, 1.170f), (-0.80f, 1.170f) }; mirror = new Vector2(0.92f, 1.420f); mirrorSize = new Vector3(0.25f, 0.27f, 0.14f); mirrorMat = UNDER;
                bonnet = new Outline(-0.5f, 1.26f, 0f, 0.860f, 1.18f, 0.03f, 0.840f, 2.56f, 0.05f, -0.5f, 2.66f, 0f); lid = new Outline(-0.5f, 0.820f, 0f, 0.810f, 0.820f, 0.02f, 0.810f, 1.8f, 0f, -0.5f, 1.8f, 0f); lidAhead = -3.00f; backIn = 0.11f; backLow = 0.11f; backHigh = 0.09f;
                gapZ = -1.245f; bedHalf = 0.800f; bedFront = -1.330f; bedRear = -2.955f; bedFloor = 0.850f; bedRim = 1.365f; wheelTop = 0.990f; wheelIn = 0.600f; crisp = (8300, 4200, 700);
                skirt = 0.420f; emblemF = new Vector2(0, 1.000f); emblemSize = new Vector2(0.210f, 0.085f); emblemR = new Vector2(0, 1.120f); plateRear = 0f; plateFront = 0f;
            }
            // the bonnet's two ridges and the pressed field of the tailgate
            protected override float Sculpt(Vector3 p, float d) => p.z < -2.9f ? d + 0.012f * Field.Step(0.70f, 0.67f, p.x) * Field.Step(0.13f, 0.10f, Mathf.Abs(p.y - 1.120f)) : p.z > 1.3f && p.y > 1.15f ? d + 0.018f * Field.Step(0.52f, 0.40f, p.x) * Field.Step(1.35f, 1.6f, p.z) * Field.Step(2.62f, 2.40f, p.z) : d;
            protected override void Bumpers()
            {
                Swept(p => Band(p, true, 2.796f, 0.950f, 0.660f, 0.230f, 0.110f, 2.36f, 0.05f, 0.07f, 0.035f), true, 0.950f, 0.660f, 0.230f, 0.110f, 2.36f, 0.07f, 0.035f, CHROME, "bumper"); Swept(p => Band(p, false, 3.093f, 0.950f, 0.690f, 0.190f, 0.130f, 2.62f, 0.025f, 0.06f, 0.030f), false, 0.950f, 0.690f, 0.190f, 0.130f, 2.62f, 0.06f, 0.030f, CHROME, "bumper");
            }
            protected override void More()
            {
                // two thick bars across the grille
                foreach (float y in new[] { 0.935f, 1.065f }) { if (Tiny) { foreach (int sd in new[] { -1, 1 }) In("Body").Box(CHROME, At(sd * 0.31f, y, true, 0.006f), new Vector3(0.62f, 0.060f, 0.03f)); continue; } var l = new System.Collections.Generic.List<Vector3>(); for (int k = 0; k <= 6; k++) l.Add(At(Mathf.Lerp(-0.620f, 0.620f, k / 6f), y, true, 0.002f)); Slat("Body", CHROME, l, 0.064f, 0.035f, Vector3.forward); }
                SideSteps(1.16f, -1.12f, 0.400f, 0.900f, UNDER); if (Tiny) return; Pad("Body", UNDER, new Vector3(0, 0.788f, -3.030f), new Vector3(1.40f, 0.012f, 0.10f), 0.1f); PlateAt(new Vector3(0, 0.690f, -3.098f), 0.31f, 0.15f, false); PlateAt(new Vector3(0, 0.660f, 2.802f), 0.31f, 0.15f, true); Pad("Body", UNDER, new Vector3(0, 1.290f, -3.052f), new Vector3(0.24f, 0.05f, 0.03f));
                if (lod < 2) foreach (int sd in new[] { -1, 1 }) Bulb(new Vector3(sd * 0.60f, 0.655f, 2.784f), 0.045f, Quaternion.identity, REV);
            }
            static readonly Outline Slot = new Outline(0.080f, -0.014f, 0.010f, 0.204f, -0.064f, 0.016f, 0.212f, 0f, 0.2f, 0.204f, 0.064f, 0.016f, 0.080f, 0.014f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 6, (r, w, r1) => w * 0.72f - 0.010f * Field.Step(0.05f, 0.14f, r) + 0.018f * Field.Step(0.15f, r1, r), 0.050f, 0.022f);
        }
    }
}
