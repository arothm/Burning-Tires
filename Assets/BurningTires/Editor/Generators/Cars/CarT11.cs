using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T11: a tiny five-door city car, 3.6 m long, with short ends and a tall cabin: a slim grille
        // between large lamps, round fog lamps in a wide lower intake, tall C-shaped tail lamps beside
        // an upright hatch with a small spoiler.
        sealed class CarT11 : Everyday
        {
            public CarT11(CarSpec s) : base(s)
            {
                ArchR = 0.354f; LineY = 0.720f; UpBow = 0.36f; LowBow = 0.14f; LowTuck = 1.0f; ArchSwell = 0.013f; SwellWide = 0.10f; NoseBow = 0.24f; TailBow = 0.12f; KCorner = 0.10f; KTailCorner = 0.055f; GlassLean = 0.30f;
                belt1 = -0.010f; Side(true, 0.82f, 0.90f, 0.105f, 1.88f, 0.33f, 1.84f, 0.71f, 1.59f, 0.91f, 0.98f, 1.05f, 0.40f, 1.44f, 0.01f, 1.49f, -1.29f, 1.41f, -1.58f, 0.98f, -1.68f, 0.67f, -1.72f, 0.37f); Fit();
                lampEnd = new Outline(0.400f, 0.650f, 0.02f, 0.560f, 0.615f, 0.05f, 0.90f, 0.660f, 0f, 0.90f, 0.930f, 0f, 0.640f, 0.850f, 0.06f, 0.420f, 0.735f, 0.03f); lampSide = new Outline(2.2f, 0.45f, 0f, 2.2f, 1.1f, 0f, 1.300f, 0.945f, 0.02f, 1.400f, 0.790f, 0.05f, 1.64f, 0.58f, 0f);
                bulbs.Add((0.555f, 0.710f, 0.045f)); leds.Add(new[] { (0.440f, 0.722f), (0.540f, 0.775f), (0.620f, 0.815f) }); headAt = new Vector3(0.56f, 0.72f, 1.66f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.655f, 0f, 0.388f, 0.665f, 0.010f, 0.395f, 0.715f, 0.010f, -0.5f, 0.708f, 0f), sink = 0.020f, frame = CHROME, frameR = 0.005f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.270f, 0f, 0.560f, 0.270f, 0.05f, 0.630f, 0.380f, 0.05f, 0.560f, 0.475f, 0.05f, 0.340f, 0.440f, 0.04f, -0.5f, 0.440f, 0f), sink = 0.040f, bars = 3, barHigh = 0.012f });
                tails.Add((new Outline(0.540f, 0.700f, 0.04f, 0.90f, 0.690f, 0f, 0.90f, 1.010f, 0f, 0.600f, 1.010f, 0.05f, 0.560f, 0.920f, 0.03f), new Outline(-2.0f, 0.5f, 0f, -1.590f, 0.690f, 0.04f, -1.400f, 0.930f, 0.05f, -1.440f, 1.010f, 0.03f, -2.0f, 1.10f, 0f), TAIL, "lamp"));
                tails.Add((new Outline(0.610f, 0.790f, 0.015f, 0.90f, 0.780f, 0f, 0.90f, 0.900f, 0f, 0.640f, 0.905f, 0.015f), null, IND, "+amber")); tailAt = new Vector3(0.62f, 0.86f, -1.62f);
                FourDoors(-0.28f, -0.98f, -1.06f, 0f); handles = new[] { (-0.10f, 0.885f), (-0.90f, 0.900f) }; mirror = new Vector2(0.72f, 1.060f); mirrorSize = new Vector3(0.175f, 0.130f, 0.10f);
                bonnet = new Outline(-0.5f, 0.98f, 0f, 0.590f, 0.90f, 0.03f, 0.560f, 1.42f, 0.08f, 0.30f, 1.66f, 0.3f, -0.5f, 1.70f, 0f); lid = new Outline(-0.5f, 0.520f, 0f, 0.480f, 0.520f, 0.05f, 0.525f, 0.700f, 0.03f, 0.600f, 1.020f, 0.03f, 0.530f, 1.390f, 0.05f, -0.5f, 1.395f, 0f); lidAhead = -1.10f; backIn = 0.060f; backLow = 0.045f;
                bumperR = 0.400f; bumperF = 0.225f; skirt = 0.210f; emblemF = new Vector2(0, 0.765f); emblemSize = new Vector2(0.095f, 0.050f); emblemR = new Vector2(0, 0.905f); plateRear = 0.740f; plateFront = 0.365f;
            }
            // one crease low on the doors
            protected override void Ridges() { foreach (float s in new[] { -0.070f, 0f, 0.070f }) { float o = s; Ridge(p => p.y - 0.530f + 0.05f * p.z - o); } }
            protected override float Sculpt(Vector3 p, float d) => p.x < 0.5f || p.y > 0.8f ? d : d + 0.014f * Field.Bell(p.y - 0.530f + 0.05f * p.z, 0.080f) * Field.Step(0.95f, 0.62f, Mathf.Abs(p.z));
            protected override void MoreFittings() { if (Tiny) return; RoofSpoiler(-1.22f, -1.385f, 1.405f, 0.47f, 0.028f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) { var h = At(sd * 0.515f, 0.365f, true, 0f); Bulb(h - Vector3.forward * 0.006f, 0.036f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.3f)), REV); } }
            static readonly Outline Slot = new Outline(0.060f, -0.006f, 0.004f, 0.156f, -0.050f, 0.012f, 0.162f, 0f, 0.2f, 0.156f, 0.050f, 0.012f, 0.060f, 0.006f, 0.004f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 7, (r, w, r1) => w * 0.80f - 0.012f * Field.Step(0.04f, 0.11f, r) + 0.016f * Field.Step(0.12f, r1, r), 0.028f, 0.008f);
        }
    }
}
