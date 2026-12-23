using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T13: a sharp modern SUV with a rising waist: one black grille right across the nose with the
        // lamps inside it and lights like boomerangs round its ends, a shoulder that kicks up at the
        // rear door, thin tail lamps joined by a line over a large black bumper.
        sealed class CarT13 : Everyday
        {
            public CarT13(CarSpec s) : base(s)
            {
                LineY = 0.930f; LineSlope = -0.020f; LineLean = 0.40f; LineK = 0.012f; SideLean = 0.022f; Tuck = 0.22f; TuckY = 0.55f; ArchSwell = 0.014f; NoseBow = 0.14f; TailBow = 0.11f; KNose = 0.06f; KCorner = 0.10f; GlassLean = 0.33f; ArchR = 0.420f;
                trims = 0.050f; belt1 = -0.030f; Side(true, 0.87f, 0.89f, 0.120f, 2.28f, 0.37f, 2.23f, 0.88f, 2.04f, 1.03f, 1.02f, 1.15f, 0.32f, 1.61f, -0.15f, 1.66f, -1.73f, 1.58f, -2.20f, 1.15f, -2.34f, 0.83f, -2.38f, 0.46f); Fit();
                lampEnd = new Outline(0.560f, 0.690f, 0.015f, 0.740f, 0.665f, 0.02f, 0.770f, 0.760f, 0.03f, 0.740f, 0.835f, 0.02f, 0.560f, 0.820f, 0.015f); lampSide = new Outline(2.8f, 0.5f, 0f, 2.8f, 1.1f, 0f, 1.75f, 1.10f, 0f, 1.75f, 0.5f, 0f); bulbs.Add((0.625f, 0.755f, 0.034f)); bulbs.Add((0.705f, 0.752f, 0.030f)); headAt = new Vector3(0.67f, 0.76f, 2.15f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.540f, 0f, 0.560f, 0.545f, 0.05f, 0.800f, 0.610f, 0.03f, 0.880f, 0.760f, 0.03f, 0.800f, 0.880f, 0.02f, 0.480f, 0.900f, 0.10f, -0.5f, 0.880f, 0f), sink = 0.022f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.330f, 0f, 0.600f, 0.330f, 0.03f, 0.650f, 0.420f, 0.03f, 0.560f, 0.455f, 0.03f, -0.5f, 0.455f, 0f), sink = 0.045f, bars = 2 });
                tails.Add((new Outline(0.560f, 0.945f, 0.004f, 0.700f, 0.880f, 0.01f, 1.00f, 0.880f, 0f, 1.00f, 1.040f, 0f, 0.560f, 1.000f, 0.006f), new Outline(-2.8f, 0.6f, 0f, -2.16f, 0.885f, 0.01f, -1.920f, 1.045f, 0.004f, -2.8f, 1.1f, 0f), TAIL, "lamp")); tails.Add((new Outline(0.690f, 0.900f, 0.004f, 1.00f, 0.900f, 0f, 1.00f, 0.945f, 0f, 0.640f, 0.945f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.72f, 0.96f, -2.27f);
                bands.Add((false, TAIL, 0.020f, new[] { (0f, 0.980f), (0.28f, 0.980f), (0.565f, 0.977f) }));
                FourDoors(-0.42f, -1.16f, -1.30f, -1.78f); Quarter(-1.16f, -1.30f, -1.58f, -1.79f, 0.05f); handles = new[] { (-0.22f, 1.010f), (-1.16f, 1.030f) }; mirror = new Vector2(0.67f, 1.180f); mirrorSize = new Vector3(0.20f, 0.155f, 0.12f);
                bonnet = new Outline(-0.5f, 1.01f, 0f, 0.740f, 0.90f, 0.03f, 0.700f, 1.92f, 0.08f, 0.30f, 2.09f, 0.3f, -0.5f, 2.12f, 0f); lid = new Outline(-0.5f, 0.620f, 0f, 0.540f, 0.620f, 0.05f, 0.555f, 0.930f, 0.02f, 0.560f, 1.020f, 0.02f, 0.700f, 1.150f, 0.03f, 0.610f, 1.550f, 0.05f, -0.5f, 1.555f, 0f); lidAhead = -1.48f; backIn = 0.09f; backLow = 0.06f;
                skirt = 0.320f; bumperR = 0.660f; bumperF = 0.320f; emblemF = new Vector2(0, 0.950f); emblemSize = new Vector2(0.130f, 0.042f); emblemR = new Vector2(0, 1.060f); plateRear = 0.780f; plateFront = 0.470f;
            }
            // the shoulder kicks up at the rear door
            protected override float LineAt(float z) => LineY + LineSlope * z + 0.075f * Field.Step(-0.75f, -1.25f, z);
            protected override void Ridges() { foreach (float s in new[] { -0.08f, 0f, 0.08f }) { float o = s; Ridge(p => p.y - 0.55f - o); } }
            protected override float Sculpt(Vector3 p, float d) => p.x < 0.5f || p.y > 0.8f ? d : d + 0.018f * Field.Bell(p.y - 0.55f, 0.10f) * Field.Step(0.98f, 0.70f, Mathf.Abs(p.z));
            protected override void MoreFittings()
            {
                RoofRails(-0.02f, -1.58f, 0.530f, UNDER); if (Tiny) return; RoofSpoiler(-1.62f, -1.82f, 1.565f, 0.53f, 0.030f);
                // the lights at the ends of the grille
                foreach (int sd in new[] { -1, 1 }) { var l = new System.Collections.Generic.List<Vector3>(); foreach (var (x, y) in new[] { (0.690f, 0.872f), (0.795f, 0.855f), (0.845f, 0.762f), (0.795f, 0.650f), (0.715f, 0.600f) }) l.Add(At(sd * x, y, true, -0.001f)); In("Body").Tube(HEAD, l, 0.010f, 4, 1, new Vector2(0.5f, 0.42f)); }
                if (lod == 0) HexMesh("Body", UNDER, openings[0].o, 0.058f, 0.02f, (x, y) => Mathf.Abs(x) > 0.53f && Mathf.Abs(x) < 0.79f && y > 0.65f && y < 0.85f ? At(x, y, true, 0.03f) : At(x, y, true, 0.008f), 0.56f, 0.87f, 0.80f, 0.005f);
            }
            static readonly Outline Slot = new Outline(0.070f, -0.022f, 0.006f, 0.206f, -0.058f, 0.008f, 0.214f, 0f, 0.2f, 0.200f, 0.090f, 0.010f, 0.086f, 0.026f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 5, (r, w, r1) => w * 0.80f - 0.018f * Field.Step(0.04f, 0.13f, r) + 0.022f * Field.Step(0.15f, r1, r), 0.032f, 0.010f);
        }
    }
}
