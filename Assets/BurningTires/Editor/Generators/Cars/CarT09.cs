using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T09: a smooth electric saloon with a short nose and no grille at all: the glass runs in one arc
        // from windscreen to boot, pointed lamps, handles flush with very clean doors, tail lamps shaped
        // like a C, a small lip on the boot, covered wheels.
        sealed class CarT09 : Everyday
        {
            public CarT09(CarSpec s) : base(s)
            {
                LineY = 0.700f; UpBow = 0.32f; LowBow = 0.13f; LowTuck = 1.1f; ArchSwell = 0.022f; SwellWide = 0.12f; KTop = 0.08f; KNose = 0.10f; KCorner = 0.12f; NoseBow = 0.17f; ArchR = B.wheelRadius + 0.042f;
                belt1 = -0.030f; Side(false, 0.80f, 0.85f, 0.130f, 2.28f, 0.29f, 2.23f, 0.61f, 1.95f, 0.81f, 1.11f, 0.98f, 0.26f, 1.40f, -0.16f, 1.44f, -1.01f, 1.36f, -1.85f, 1.08f, -2.32f, 1.07f, -2.42f, 0.36f); Fit();
                lampEnd = new Outline(0.530f, 0.660f, 0.015f, 0.680f, 0.590f, 0.05f, 0.98f, 0.640f, 0f, 0.98f, 0.850f, 0f, 0.780f, 0.812f, 0.04f, 0.600f, 0.720f, 0.05f); lampSide = new Outline(2.6f, 0.45f, 0f, 2.6f, 1.0f, 0f, 1.540f, 0.850f, 0.01f, 1.700f, 0.730f, 0.05f, 2.00f, 0.54f, 0f);
                bulbs.Add((0.670f, 0.665f, 0.028f)); leds.Add(new[] { (0.560f, 0.668f), (0.630f, 0.712f), (0.710f, 0.758f), (0.775f, 0.790f) }); headAt = new Vector3(0.68f, 0.68f, 2.00f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.250f, 0f, 0.440f, 0.250f, 0.02f, 0.480f, 0.315f, 0.03f, 0.380f, 0.335f, 0.02f, -0.5f, 0.335f, 0f), sink = 0.045f, bars = 1 });
                tails.Add((new Outline(0.520f, 0.885f, 0.010f, 0.640f, 0.880f, 0.02f, 0.670f, 0.800f, 0.02f, 0.98f, 0.785f, 0f, 0.98f, 1.000f, 0f, 0.690f, 0.985f, 0.03f, 0.520f, 0.945f, 0.010f), new Outline(-2.7f, 0.5f, 0f, -2.16f, 0.790f, 0.02f, -2.02f, 0.945f, 0.015f, -2.7f, 1.04f, 0f), TAIL, "lamp")); tails.Add((new Outline(0.700f, 0.850f, 0.004f, 0.98f, 0.840f, 0f, 0.98f, 0.880f, 0f, 0.700f, 0.892f, 0.004f), null, IND, "+amber")); tailAt = new Vector3(0.68f, 0.91f, -2.29f);
                FourDoors(-0.40f, -1.10f, -1.22f, -1.62f); mirror = new Vector2(0.66f, 0.985f);
                bonnet = new Outline(-0.5f, 1.09f, 0f, 0.690f, 0.98f, 0.04f, 0.620f, 1.76f, 0.12f, 0.30f, 1.98f, 0.3f, -0.5f, 2.01f, 0f); lid = new Outline(-0.5f, 0.620f, 0f, 0.480f, 0.620f, 0.06f, 0.525f, 0.86f, 0.03f, 0.540f, 0.960f, 0.02f, 0.680f, 1.020f, 0.03f, 0.680f, 1.5f, 0f, -0.5f, 1.5f, 0f); lidAhead = -1.900f; backLow = 0.040f; backHigh = 0.015f;
                skirt = 0.215f; bumperR = 0.390f; emblemF = new Vector2(0, 0.640f); emblemSize = new Vector2(0.050f, 0.055f); emblemR = new Vector2(0, 0.985f); plateRear = 0.730f; plateFront = 0.430f;
            }
            protected override float Sculpt(Vector3 p, float d) => p.z > -2.0f || p.y < 0.95f ? d : d - 0.014f * Field.Bell(p.z + 2.27f, 0.045f) * Field.Step(0.72f, 0.62f, p.x); // the lip
            // the roof is glass from the header to the rear window, and a flush handle is only an outline
            protected override void Extra() { Area(Sym(p => Mathf.Max(p.x - 0.500f + 0.03f * Mathf.Abs(p.z), Mathf.Max(p.z - 0.14f, Mathf.Max(-0.94f - p.z, 1.2f - p.y)))), TRIM, 0f, null, Paint, "roof"); if (lod < 2) foreach (float z in new[] { -0.26f, -1.03f }) { float at = z; Shut(SideLine(new Outline(at + 0.095f, 0.868f, 0.012f, at + 0.095f, 0.892f, 0.012f, at - 0.095f, 0.898f, 0.012f, at - 0.095f, 0.874f, 0.012f), 0.5f), null, q => Skin(q) && q.mat == PAINT, 0.003f, 0.008f, false); } }
            static readonly Outline Slot = new Outline(0.120f, -0.010f, 0.005f, 0.208f, -0.022f, 0.008f, 0.208f, 0.004f, 0.008f, 0.120f, 0.006f, 0.005f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 10, (r, w, r1) => w * 0.80f - 0.012f * Field.Step(0.06f, 0.18f, r) + 0.012f * Field.Step(0.20f, r1, r), 0.030f, 0.006f);
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimaero", () => GenAssets.Lit("Car_RimAero", new Color(0.22f, 0.225f, 0.235f), TextureGen.PaintDetail(), 2f, 0.45f, 0.55f, 0.15f));
        }
    }
}
