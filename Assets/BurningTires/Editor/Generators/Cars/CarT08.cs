using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T08: an elegant saloon of full, smooth surfaces: a long bonnet, an arched roof and a boot that
        // slopes away, an upright grille of bright level bars round a badge, lamps with two curved lines
        // of light, bright window frames, rounded tail lamps that run into the lid.
        sealed class CarT08 : Everyday
        {
            public CarT08(CarSpec s) : base(s)
            {
                crisp = (7500, 3950, 740); LineY = 0.700f; UpBow = 0.34f; LowBow = 0.13f; LowTuck = 1.0f; ArchSwell = 0.016f; SwellWide = 0.13f; KTop = 0.08f; KNose = 0.10f; KCorner = 0.12f; KTailCorner = 0.075f; NoseBow = 0.17f;
                belt1 = -0.012f; Side(false, 0.82f, 0.86f, 0.130f, 2.31f, 0.29f, 2.26f, 0.70f, 2.01f, 0.87f, 0.88f, 1.00f, 0.14f, 1.42f, -0.30f, 1.47f, -1.09f, 1.39f, -1.83f, 1.06f, -2.52f, 1.03f, -2.61f, 0.38f); Fit();
                lampEnd = new Outline(0.490f, 0.640f, 0.03f, 0.660f, 0.600f, 0.06f, 0.98f, 0.640f, 0f, 0.98f, 0.840f, 0f, 0.760f, 0.812f, 0.08f, 0.520f, 0.752f, 0.04f); lampSide = new Outline(2.7f, 0.45f, 0f, 2.7f, 1.0f, 0f, 1.660f, 0.850f, 0.03f, 1.740f, 0.750f, 0.05f, 2.02f, 0.56f, 0f);
                bulbs.Add((0.640f, 0.690f, 0.032f)); foreach (float k in new[] { 0f, 0.042f }) leds.Add(new[] { (0.540f + k * 0.4f, 0.738f - k), (0.620f, 0.763f - k), (0.700f, 0.780f - k), (0.770f, 0.775f - k), (0.805f - k * 0.3f, 0.752f - k) }); headAt = new Vector3(0.65f, 0.71f, 2.10f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.480f, 0f, 0.300f, 0.480f, 0.05f, 0.415f, 0.600f, 0.05f, 0.395f, 0.735f, 0.04f, -0.5f, 0.762f, 0f), sink = 0.040f, bars = 4, barHigh = 0.012f, barMat = CHROME, frame = CHROME, frameR = 0.010f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.245f, 0f, 0.620f, 0.245f, 0.03f, 0.690f, 0.345f, 0.03f, 0.460f, 0.370f, 0.03f, 0.360f, 0.345f, 0.03f, -0.5f, 0.345f, 0f), sink = 0.045f, bars = 2 });
                tails.Add((new Outline(0.420f, 0.805f, 0.03f, 0.640f, 0.775f, 0.05f, 0.98f, 0.790f, 0f, 0.98f, 0.945f, 0f, 0.640f, 0.950f, 0.05f, 0.420f, 0.915f, 0.03f), new Outline(-2.8f, 0.5f, 0f, -2.32f, 0.775f, 0.03f, -2.19f, 0.900f, 0.03f, -2.30f, 0.965f, 0.03f, -2.8f, 1.02f, 0f), TAIL, "lamp")); tails.Add((new Outline(0.445f, 0.838f, 0.004f, 0.98f, 0.822f, 0f, 0.98f, 0.872f, 0f, 0.445f, 0.884f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.65f, 0.87f, -2.49f);
                FourDoors(-0.47f, -1.17f, -1.32f, -1.66f); handles = new[] { (-0.27f, 0.880f), (-1.16f, 0.885f) }; mirror = new Vector2(0.52f, 0.995f); handleMat = PAINT;
                bonnet = new Outline(-0.5f, 0.86f, 0f, 0.720f, 0.74f, 0.04f, 0.640f, 1.86f, 0.12f, 0.36f, 2.10f, 0.3f, -0.5f, 2.14f, 0f); lid = new Outline(-0.5f, 0.620f, 0f, 0.500f, 0.620f, 0.06f, 0.525f, 0.80f, 0.04f, 0.545f, 0.945f, 0.03f, 0.690f, 1.000f, 0.03f, 0.690f, 1.5f, 0f, -0.5f, 1.5f, 0f); lidAhead = -1.890f;
                bands.Add((false, CHROME, 0.020f, new[] { (0f, 0.420f), (0.35f, 0.420f), (0.640f, 0.425f) })); strips = new[] { new[] { (0.72f, 0.290f), (0f, 0.283f), (-0.90f, 0.290f) } }; stripWide = 0.012f; bumperR = 0.330f; emblemF = new Vector2(0, 0.622f); emblemSize = new Vector2(0.150f, 0.150f); emblemR = new Vector2(0, 0.945f); plateRear = 0.735f; plateFront = 0.400f;
            }
            // one long soft line that falls gently towards the rear
            protected override void Ridges() { foreach (float s in new[] { -0.10f, -0.024f, 0f, 0.024f }) { float o = s; Ridge(p => p.y - 0.838f - 0.020f * p.z - o); } }
            protected override float Sculpt(Vector3 p, float d) { if (p.x < 0.5f || p.y > 0.95f) return d; float l = p.y - 0.838f - 0.020f * p.z; return d - 0.007f * Field.Bell(l, 0.022f) * Field.Step(1.95f, 1.5f, p.z) * Field.Step(-2.2f, -1.5f, p.z) + 0.010f * Field.Bell(l + 0.10f, 0.07f) * Field.Step(1.0f, 0.6f, Mathf.Abs(p.z)); }
            protected override void MoreFittings()
            {
                WindowLine(CHROME, 0.006f, (0.53f, Belt(0.5f) - 0.010f), (0f, Belt(0f) - 0.012f), (-0.47f, Belt(-0.47f) - 0.012f), (-1.2f, Belt(-1.2f) - 0.012f), (-1.62f, Belt(-1.62f) - 0.006f), (-1.68f, Belt(-1.68f) + 0.030f), (-1.42f, Rail(-1.42f) + 0.010f), (-1.12f, Rail(-1.12f) + 0.012f), (-0.6f, Rail(-0.6f) + 0.012f), (-0.12f, Rail(-0.12f) + 0.010f));
            }
            static readonly Outline Slot = new Outline(0.066f, -0.004f, 0.003f, 0.194f, -0.036f, 0.010f, 0.200f, 0f, 0.2f, 0.194f, 0.036f, 0.010f, 0.066f, 0.004f, 0.003f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 12, (r, w, r1) => w * 0.80f - 0.022f * Field.Step(0.04f, 0.12f, r) + 0.026f * Field.Step(0.14f, r1, r), 0.032f, 0.010f);
        }
    }
}
