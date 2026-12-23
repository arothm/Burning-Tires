using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T07: a very long, soft-edged saloon with a flat bonnet, a formal cabin and a long boot: wide
        // square lamps with corner lights, a bright grille between them, a thick rubber moulding along the
        // flat doors. In yellow with a sign on its roof it is the taxi; Roof tells where the sign stands.
        sealed class CarT07 : Everyday
        {
            public CarT07(CarSpec s) : base(s)
            {
                LineY = 0.680f; UpBow = 0.26f; LowBow = 0.12f; LowTuck = 1.0f; ArchSwell = 0.010f; GlassLean = 0.36f; NoseBow = 0.10f; TailBow = 0.075f; KNose = 0.09f; KTop = 0.06f; KCorner = 0.11f; RoofCrown = 0.07f;
                Side(false, 0.86f, 0.90f, 0.135f, 2.48f, 0.32f, 2.42f, 0.69f, 2.21f, 0.84f, 0.86f, 0.97f, 0.21f, 1.39f, -0.32f, 1.44f, -1.02f, 1.40f, -1.62f, 1.01f, -2.80f, 0.97f, -2.91f, 0.40f); Fit();
                lampEnd = new Outline(0.400f, 0.610f, 0.015f, 0.98f, 0.610f, 0f, 1.10f, 0.610f, 0f, 1.10f, 0.790f, 0f, 0.700f, 0.782f, 0.04f, 0.400f, 0.775f, 0.015f); lampSide = new Outline(2.8f, 0.5f, 0f, 2.8f, 0.9f, 0f, 2.050f, 0.790f, 0.02f, 2.050f, 0.612f, 0.02f); amber = 0.790f; bulbs.Add((0.500f, 0.692f, 0.052f)); bulbs.Add((0.660f, 0.692f, 0.052f)); headAt = new Vector3(0.58f, 0.70f, 2.33f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.615f, 0f, 0.345f, 0.615f, 0.02f, 0.370f, 0.770f, 0.02f, -0.5f, 0.785f, 0f), sink = 0.030f, bars = 3, barHigh = 0.008f, barMat = CHROME, frame = CHROME, frameR = 0.012f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.300f, 0f, 0.480f, 0.300f, 0.02f, 0.460f, 0.380f, 0.02f, -0.5f, 0.385f, 0f), sink = 0.04f, bars = 1 });
                var ts = new Outline(-3.1f, 0.4f, 0f, -2.660f, 0.655f, 0.02f, -2.660f, 0.900f, 0.03f, -3.1f, 1.0f, 0f); tails.Add((new Outline(0.440f, 0.655f, 0.015f, 1.10f, 0.655f, 0f, 1.10f, 0.900f, 0f, 0.440f, 0.892f, 0.015f), ts, TAIL, "lamp")); tails.Add((new Outline(0.450f, 0.665f, 0.004f, 0.600f, 0.665f, 0.004f, 0.600f, 0.735f, 0.004f, 0.450f, 0.735f, 0.004f), null, REV, "+white")); tails.Add((new Outline(0.620f, 0.665f, 0.004f, 1.10f, 0.665f, 0f, 1.10f, 0.735f, 0f, 0.620f, 0.735f, 0.004f), ts, IND, "+amber")); tailAt = new Vector3(0.66f, 0.80f, -2.84f);
                drop = 0.090f; FourDoors(-0.40f, -1.07f, -1.20f, 0f, 0.30f, 0.030f); handles = new[] { (-0.20f, 0.845f), (-1.03f, 0.850f) }; mirror = new Vector2(0.56f, 0.985f); mirrorSize = new Vector3(0.215f, 0.140f, 0.11f);
                bonnet = new Outline(-0.5f, 0.91f, 0f, 0.760f, 0.82f, 0.04f, 0.720f, 2.20f, 0.06f, -0.5f, 2.30f, 0f); lid = new Outline(-0.5f, 0.640f, 0f, 0.425f, 0.640f, 0.03f, 0.430f, 0.905f, 0.02f, 0.760f, 0.925f, 0.03f, 0.740f, 1.5f, 0f, -0.5f, 1.5f, 0f); lidAhead = -1.685f;
                strips = new[] { new[] { (1.98f, 0.560f), (1.86f, 0.560f) }, new[] { (1.04f, 0.560f), (0.4f, 0.562f), (-0.4f, 0.562f), (-1.02f, 0.560f) }, new[] { (-1.90f, 0.560f), (-2.3f, 0.560f), (-2.70f, 0.560f) } }; stripMat = UNDER; stripWide = 0.060f;
                emblemF = new Vector2(0, 0.700f); emblemSize = new Vector2(0.095f, 0.045f); emblemR = new Vector2(0, 0.880f); plateRear = 0.740f; plateFront = 0.455f; seatX = 0.40f;
            }
            // the roof carries a taxi sign ("..._taxi") or a light bar without any markings ("..._police")
            protected override void MoreFittings()
            {
                float z = -0.36f, y = Hit(new Vector3(0, 2f, z), Vector3.down).y; var mb = In("Body");
                if (spec.id.EndsWith("taxi")) { if (Tiny) mb.Box(ACCENT, new Vector3(0, y + 0.085f, z), new Vector3(0.62f, 0.14f, 0.16f)); else { RoundBox(mb, UNDER, new Vector3(0, y + 0.012f, z), new Vector3(0.66f, 0.030f, 0.22f), Quaternion.identity, 0.3f, 10, 4); RoundBox(mb, ACCENT, new Vector3(0, y + 0.095f, z), new Vector3(0.62f, 0.140f, 0.165f), Quaternion.identity, 0.35f, 14, 6); } }
                if (!spec.id.EndsWith("police")) return; mb.Box(UNDER, new Vector3(0, y + 0.035f, z), new Vector3(1.16f, 0.030f, 0.26f));
                foreach (int sd in new[] { -1, 1 }) { if (Tiny) { mb.Box(sd < 0 ? TAIL : ACCENT, new Vector3(sd * 0.32f, y + 0.085f, z), new Vector3(0.52f, 0.08f, 0.24f)); continue; } RoundBox(mb, sd < 0 ? TAIL : ACCENT, new Vector3(sd * 0.36f, y + 0.090f, z), new Vector3(0.46f, 0.085f, 0.25f), Quaternion.identity, 0.4f, 12, 6); mb.Box(UNDER, new Vector3(sd * 0.46f, y + 0.012f, z), new Vector3(0.06f, 0.04f, 0.16f)); }
                RoundBox(mb, LENS, new Vector3(0, y + 0.088f, z), new Vector3(0.24f, 0.080f, 0.24f), Quaternion.identity, 0.3f, 8, 4);
            }
            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = spec.id.EndsWith("police") ? Shared("bluelamp", () => GenAssets.Lit("Car_BlueLamp", new Color(0.03f, 0.10f, 0.55f), null, 1f, 0f, 0.85f)) : Shared("taxisign", () => GenAssets.Lit("Car_TaxiSign", new Color(0.95f, 0.88f, 0.62f), null, 1f, 0f, 0.6f, 1f, new Color(0.7f, 0.58f, 0.25f)));
            }
            public override Vector3[] Exhausts => new[] { new Vector3(0.62f, 0.290f, -2.80f) };
            static readonly Outline Slot = new Outline(0.142f, -0.020f, 0.010f, 0.176f, -0.024f, 0.010f, 0.176f, 0.024f, 0.010f, 0.142f, 0.020f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 9, (r, w, r1) => w * 0.74f + 0.014f * Field.Step(0.14f, 0.05f, r) + 0.010f * Field.Step(0.17f, r1, r), 0.040f, 0.012f);
        }
    }
}
