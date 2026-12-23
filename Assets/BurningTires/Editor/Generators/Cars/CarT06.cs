using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T06: a boxy saloon of flat sides, thin pillars and upright glass that sits high on its wheels:
        // a tall bright grille of upright bars between one large square lamp a side, a bright strip at the
        // waist, bright bumpers with black ends, wide tail lamps in blocks of colour.
        sealed class CarT06 : Everyday
        {
            public CarT06(CarSpec s) : base(s)
            {
                crisp = (8400, 4050, 740); LineY = 0.780f; LineSlope = 0f; LineLean = 0.16f; LineK = 0.030f; SideLean = 0.03f; Tuck = 0.30f; TuckY = 0.50f; ArchSwell = 0.006f; GlassLean = 0.30f; GlassBulge = 0.006f;
                NoseBow = 0.035f; TailBow = 0.030f; KNose = 0.030f; KTop = 0.030f; KCorner = 0.06f; ScreenBow = 0.06f; RoofCrown = 0.06f; ArchR = 0.336f; backIn = 0.055f; backLow = 0.045f;
                Side(false, 0.955f, 0.950f, 0.075f, 1.86f, 0.40f, 1.82f, 0.75f, 1.74f, 0.91f, 0.66f, 0.96f, 0.25f, 1.38f, -0.21f, 1.44f, -0.83f, 1.40f, -1.21f, 0.99f, -2.20f, 0.96f, -2.28f, 0.43f); front[5] = 1.815f; front[1] = 1.79f; top[1] = 0.895f; top[0] = 1.88f; noseIn = 0.045f; tailIn = 0.040f; Fit();
                clear = false; lampEnd = new Outline(0.310f, 0.600f, 0.012f, 0.98f, 0.600f, 0f, 0.98f, 0.775f, 0f, 0.310f, 0.775f, 0.012f); lampSide = new Outline(2.2f, 0.5f, 0f, 2.2f, 0.9f, 0f, 1.705f, 0.775f, 0.008f, 1.705f, 0.600f, 0.008f); amber = 0.640f; headAt = new Vector3(0.48f, 0.69f, 1.80f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.565f, 0f, 0.285f, 0.565f, 0.008f, 0.285f, 0.850f, 0.010f, -0.5f, 0.850f, 0f), sink = 0.022f, upright = true, bars = 9, barHigh = 0.010f, barDeep = 0.004f, barMat = CHROME, frame = CHROME, frameR = 0.013f, margin = 0.006f });
                var ts = new Outline(-2.7f, 0.4f, 0f, -2.165f, 0.640f, 0.006f, -2.165f, 0.840f, 0.006f, -2.7f, 1.0f, 0f); tails.Add((new Outline(0.340f, 0.640f, 0.010f, 0.98f, 0.640f, 0f, 0.98f, 0.840f, 0f, 0.340f, 0.840f, 0.010f), ts, TAIL, "lamp")); tails.Add((new Outline(0.600f, 0.650f, 0.003f, 0.98f, 0.650f, 0f, 0.98f, 0.830f, 0f, 0.600f, 0.830f, 0.003f), ts, IND, "+amber")); tails.Add((new Outline(0.350f, 0.650f, 0.003f, 0.455f, 0.650f, 0.003f, 0.455f, 0.735f, 0.003f, 0.350f, 0.735f, 0.003f), null, REV, "+white")); tailAt = new Vector3(0.52f, 0.74f, -2.24f);
                FourDoors(-0.33f, -0.83f, -0.93f, 0f, 0.34f, 0.022f); drop = 0.080f; handles = new[] { (-0.17f, 0.855f), (-0.79f, 0.855f) }; handleMat = CHROME; mirror = new Vector2(0.40f, 1.000f); mirrorSize = new Vector3(0.150f, 0.100f, 0.05f); mirrorMat = UNDER;
                bonnet = new Outline(-0.5f, 0.69f, 0f, 0.660f, 0.68f, 0.02f, 0.665f, 1.70f, 0.02f, -0.5f, 1.72f, 0f); lid = new Outline(-0.5f, 0.605f, 0f, 0.560f, 0.605f, 0.02f, 0.620f, 0.880f, 0.02f, 0.620f, 1.4f, 0f, -0.5f, 1.4f, 0f); lidAhead = -1.265f;
                strips = new[] { new[] { (1.70f, 0.800f), (1.0f, 0.803f), (0f, 0.803f), (-1.1f, 0.803f), (-2.13f, 0.800f) } }; stripWide = 0.016f; plateRear = 0f; plateFront = 0f; emblemF = new Vector2(0, 0.790f); emblemSize = new Vector2(0.060f, 0.055f); clothMat = INTERIOR;
            }
            protected override void Extra()
            {
                // bright bumpers with black ends
                Swept(p => Band(p, true, 1.862f, 0.800f, 0.455f, 0.125f, 0.050f, 1.56f, 0.030f, 0.05f, 0.016f), true, 0.800f, 0.455f, 0.125f, 0.050f, 1.56f, 0.05f, 0.016f, CHROME, "bumper"); Swept(p => Band(p, false, 2.282f, 0.792f, 0.480f, 0.125f, 0.050f, 1.98f, 0.025f, 0.05f, 0.016f), false, 0.792f, 0.480f, 0.125f, 0.050f, 1.98f, 0.05f, 0.016f, CHROME, "bumper");
                Area(Sym(p => 0.690f - p.x), UNDER, 0f, null, Tag("bumper"), "corner");
            }
            protected override void MoreFittings()
            {
                if (lod == 2) return; PlateAt(new Vector3(0, 0.455f, 1.866f), 0.42f, 0.10f, true); PlateAt(new Vector3(0, 0.735f, At(0, 0.735f, false, 0f).z - 0.006f), 0.36f, 0.12f, false);
                foreach (int sd in new[] { -1, 1 }) { WindowLineAt(sd); } In("Body").Cylinder(TRIM, new Vector3(-0.40f, 0.300f, -2.10f), new Vector3(-0.40f, 0.292f, -2.27f), 0.020f, 0.020f, 8, false, true);
            }
            void WindowLineAt(int sd) { var l = new List<Vector3>(); foreach (var (z, y) in new[] { (0.60f, 0.985f), (0.30f, 1.300f), (0.14f, 1.362f), (-0.33f, 1.372f), (-0.80f, 1.335f), (-0.98f, 1.020f) }) { var h = Hit(new Vector3(sd * 1.4f, y, z), Vector3.left * sd); l.Add(h + Out(h) * 0.002f); } In("Body").Tube(CHROME, l, 0.006f, 3, 1, CLEAN); }
            public override Vector3[] Exhausts => new Vector3[0];
            public override void Materials(Material[] m) => EightiesMaterials(m);
            static readonly Outline Slot = new Outline(0.112f, -0.014f, 0.006f, 0.134f, -0.017f, 0.006f, 0.134f, 0.017f, 0.006f, 0.112f, 0.014f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 12, (r, w, r1) => w * 0.62f + 0.020f * Field.Step(0.115f, 0.075f, r) + 0.024f * Field.Step(0.135f, r1, r), 0.052f, 0.022f, CAPS);
            const int CAPS = DISC;
        }
    }
}
