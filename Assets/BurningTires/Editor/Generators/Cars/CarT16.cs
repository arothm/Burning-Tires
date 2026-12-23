using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A pickup: the cab and the load bed are two bodies with 25 mm between them, and the bed is
        // hollow, with a floor, ribs, walls and boxes over the wheels.
        abstract class Pickup : Everyday
        {
            protected Pickup(CarSpec s) : base(s) { bed = true; }
            protected float gapZ, bedHalf, bedFront, bedRear, bedFloor, bedRim, wheelTop, wheelIn;
            protected override void Extra()
            {
                Hole(Sym(p => Mathf.Max(Mathf.Max(p.x - bedHalf, bedFloor + 0.05f - p.y), Mathf.Max(p.z - bedFront, bedRear - p.z))), 0.035f);
                if (lod < 2) Shut(p => p.z - gapZ, null, q => q.group == "Body" && q.tag != "seal" && q.mat != GLASS, 0.025f, 0.10f);
                Bumpers();
            }
            protected virtual void Bumpers() { }
            protected override void MoreFittings()
            {
                BedTub(bedFront - 0.004f, bedRear + 0.004f, bedHalf - 0.004f, bedFloor, bedRim - 0.004f, UNDER, wheelTop, wheelIn);
                if (lod == 2) { var l = new List<(float z, float y)>(); for (int i = 0; i <= 8; i++) l.Add((gapZ - 0.001f * (i % 2), Mathf.Lerp(0.46f, bedRim - 0.03f, i / 8f))); SideStrip(UNDER, 0.030f, l.ToArray()); }
                More();
            }
            protected virtual void More() { }
        }

        // T16: a high double-cab pickup: a trapezoid grille with bright edges that runs into swept lamps,
        // pockets for fog lamps in a high bumper, flared arches, side steps, tall upright tail lamps.
        sealed class CarT16 : Pickup
        {
            public CarT16(CarSpec s) : base(s)
            {
                LineY = 1.030f; LineSlope = -0.004f; LineLean = 0.28f; LineK = 0.030f; SideLean = 0.02f; Tuck = 0.16f; TuckY = 0.60f; ArchSwell = 0.040f; SwellWide = 0.12f; NoseBow = 0.15f; TailBow = 0.03f; KNose = 0.06f; KCorner = 0.10f; KTop = 0.022f; KTailCorner = 0.022f; GlassLean = 0.28f; ArchR = 0.445f; RoofCrown = 0.07f;
                belt1 = 0f; Side(false, 0.86f, 0.96f, 0.105f, 2.54f, 0.54f, 2.49f, 0.94f, 2.28f, 1.11f, 1.16f, 1.22f, 0.57f, 1.74f, 0.14f, 1.81f, -0.71f, 1.76f, -0.87f, 1.20f, -2.73f, 1.20f, -2.79f, 0.62f); tailIn = 0.055f; noseIn = 0f; GlassFoot = new Cv(1.26f, W - 0.18f, 0.66f, W - 0.105f, -0.4f, W - 0.105f, -0.87f, W - 0.115f, -2.79f, W - 0.13f); Fit();
                lampEnd = new Outline(0.500f, 0.860f, 0.02f, 0.700f, 0.835f, 0.04f, 1.10f, 0.880f, 0f, 1.10f, 1.080f, 0f, 0.780f, 1.030f, 0.05f, 0.500f, 0.960f, 0.02f); lampSide = new Outline(2.9f, 0.6f, 0f, 2.9f, 1.3f, 0f, 1.950f, 1.080f, 0.02f, 2.020f, 0.970f, 0.03f, 2.24f, 0.80f, 0f); bulbs.Add((0.620f, 0.915f, 0.038f)); leds.Add(new[] { (0.520f, 0.945f), (0.640f, 0.975f), (0.760f, 1.005f) }); headAt = new Vector3(0.64f, 0.92f, 2.33f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.690f, 0f, 0.400f, 0.690f, 0.03f, 0.470f, 0.850f, 0.03f, 0.490f, 0.950f, 0.015f, -0.5f, 0.935f, 0f), sink = 0.04f, bars = 4, barHigh = 0.018f, frame = CHROME, frameR = 0.012f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.450f, 0f, 0.420f, 0.450f, 0.03f, 0.400f, 0.560f, 0.03f, -0.5f, 0.560f, 0f), sink = 0.05f, bars = 2 }); openings.Add(new Opening { o = new Outline(0.560f, 0.540f, 0.03f, 0.780f, 0.560f, 0.03f, 0.760f, 0.720f, 0.03f, 0.580f, 0.690f, 0.03f), sink = 0.035f });
                var ts = new Outline(-3.0f, 0.5f, 0f, -2.660f, 0.770f, 0.015f, -2.650f, 1.150f, 0.015f, -3.0f, 1.3f, 0f); tails.Add((new Outline(0.740f, 0.770f, 0.012f, 1.10f, 0.770f, 0f, 1.10f, 1.150f, 0f, 0.740f, 1.150f, 0.012f), ts, TAIL, "lamp")); tails.Add((new Outline(0.70f, 0.860f, 0f, 1.10f, 0.860f, 0f, 1.10f, 0.955f, 0f, 0.70f, 0.955f, 0f), null, IND, "+amber")); tails.Add((new Outline(0.70f, 0.775f, 0f, 1.10f, 0.775f, 0f, 1.10f, 0.850f, 0f, 0.70f, 0.850f, 0f), null, REV, "+white")); tailAt = new Vector3(0.81f, 1.05f, -2.72f);
                FourDoors(0.10f, -0.62f, -0.70f, 0f, 0.42f); handles = new[] { (0.30f, 1.060f), (-0.52f, 1.060f) }; handleMat = CHROME; mirror = new Vector2(0.86f, 1.275f); mirrorSize = new Vector3(0.21f, 0.19f, 0.12f); mirrorMat = CHROME;
                bonnet = new Outline(-0.5f, 1.15f, 0f, 0.720f, 1.05f, 0.03f, 0.680f, 2.05f, 0.08f, 0.30f, 2.32f, 0.3f, -0.5f, 2.35f, 0f); lid = new Outline(-0.5f, 0.735f, 0f, 0.715f, 0.735f, 0.02f, 0.715f, 1.6f, 0f, -0.5f, 1.6f, 0f); lidAhead = -2.70f; backIn = 0.10f; backLow = 0.10f; backHigh = 0.09f;
                gapZ = -0.905f; bedHalf = 0.735f; bedFront = -0.985f; bedRear = -2.665f; bedFloor = 0.770f; bedRim = 1.195f; wheelTop = 0.910f; wheelIn = 0.545f; crisp = (8300, 4000, 700);
                skirt = 0.400f; bumperF = 0.440f; emblemF = new Vector2(0, 0.820f); emblemSize = new Vector2(0.130f, 0.090f); emblemR = new Vector2(0, 1.080f); plateRear = 0f; plateFront = 0.505f;
            }
            protected override void Bumpers() => Swept(p => Band(p, false, 2.788f, 0.850f, 0.620f, 0.170f, 0.120f, 2.42f, 0.03f, 0.06f, 0.025f), false, 0.850f, 0.620f, 0.170f, 0.120f, 2.42f, 0.06f, 0.025f, CHROME, "bumper");
            protected override void More()
            {
                SideSteps(0.92f, -0.86f, 0.375f, 0.830f, CHROME); if (Tiny) return; Pad("Body", UNDER, new Vector3(0, 0.708f, -2.735f), new Vector3(1.20f, 0.012f, 0.085f), 0.1f); PlateAt(new Vector3(0, 0.625f, -2.792f), 0.42f, 0.108f, false); Pad("Body", UNDER, new Vector3(0, 0.985f, -2.752f), new Vector3(0.20f, 0.050f, 0.030f));
                if (lod < 2) foreach (int sd in new[] { -1, 1 }) { var h = At(sd * 0.665f, 0.630f, true, 0f); Bulb(h - Vector3.forward * 0.02f, 0.040f, Quaternion.identity, REV); }
            }
            static readonly Outline Slot = new Outline(0.076f, -0.014f, 0.010f, 0.192f, -0.060f, 0.016f, 0.200f, 0f, 0.2f, 0.192f, 0.060f, 0.016f, 0.076f, 0.014f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 6, (r, w, r1) => w * 0.72f - 0.012f * Field.Step(0.05f, 0.13f, r) + 0.020f * Field.Step(0.14f, r1, r), 0.044f, 0.018f);
        }
    }
}
