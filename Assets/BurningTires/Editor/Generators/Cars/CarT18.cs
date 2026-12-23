using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T18: a tall panel van with a short sloping nose, a very big windscreen and long flat sides
        // without windows: a trapezoid grille, tall swept lamps, a black lower bumper, a rail for the
        // sliding door, two tall rear doors on visible hinges, narrow lamps high on the rear corners.
        // The flat side lies in one piece in the paint map (z -2.5 to 0.3, y 1.35 to 2.25) for company signs.
        sealed class CarT18 : Everyday
        {
            public CarT18(CarSpec s) : base(s)
            {
                crisp = (8000, 4100, 740); LineY = 1.150f; LineSlope = 0f; LineLean = 0.045f; LineK = 0.030f; SideLean = 0.015f; Tuck = 0.10f; TuckY = 0.55f; ArchSwell = 0.012f; NoseBow = 0.17f; TailBow = 0.012f; KNose = 0.07f; KCorner = 0.12f; KTop = 0.05f; KTailCorner = 0.045f; KTail = 0.05f; GlassLean = 0.075f; GlassBulge = 0.012f; RoofCrown = 0.05f; KRoof = 0.12f; KPillar = 0.09f; ScreenBow = 0.13f; ArchR = 0.402f; KWaist = 0.05f; HouseFoot = 0.25f; footLean = 0.30f;
                belt1 = 0f; Side(true, 0.84f, 0.975f, 0.022f, 2.67f, 0.56f, 2.62f, 0.91f, 2.40f, 1.14f, 1.57f, 1.39f, 0.96f, 2.28f, 0.18f, 2.53f, -2.75f, 2.50f, -2.83f, 1.26f, -2.845f, 0.90f, -2.86f, 0.51f);
                check = new[] { new Vector2(2.67f, 0.56f), new Vector2(2.62f, 0.91f), new Vector2(2.40f, 1.14f), new Vector2(1.57f, 1.39f), new Vector2(0.96f, 2.28f), new Vector2(0.68f, 2.50f), new Vector2(0.18f, 2.53f), new Vector2(-2.75f, 2.50f), new Vector2(-2.83f, 1.26f), new Vector2(-2.86f, 0.51f) };
                roof = new[] { 1.30f, 2.12f, 0.96f, 2.32f, 0.68f, 2.50f, 0.18f, 2.53f, -1.3f, 2.545f, -2.75f, 2.52f, -3.1f, 2.50f }; rear = new[] { 0.37f, 2.83f, 0.51f, 2.86f, 1.26f, 2.83f, 1.9f, 2.805f, 2.50f, 2.77f, 2.7f, 2.74f }; by = new[] { (front, 1), (front, 3), (top, 1), (top, 3), (roof, 1), (roof, 2), (roof, 3), (rear, 4), (rear, 2), (rear, 1) }; ScreenHigh = new Vector2(0.90f, 2.36f); GlassFoot = new Cv(1.75f, W - 0.105f, 1.30f, W - 0.050f, 0.90f, W - 0.026f, 0.45f, W - 0.022f, 0f, W - 0.022f, -1.2f, W - 0.022f, -2.4f, W - 0.022f, -2.9f, W - 0.028f); Fit();
                lampEnd = new Outline(0.560f, 0.880f, 0.03f, 0.780f, 0.860f, 0.04f, 1.15f, 0.900f, 0f, 1.15f, 1.300f, 0f, 0.860f, 1.200f, 0.06f, 0.600f, 1.020f, 0.04f); lampSide = new Outline(3.0f, 0.7f, 0f, 3.0f, 1.5f, 0f, 1.950f, 1.300f, 0.03f, 2.060f, 1.080f, 0.05f, 2.36f, 0.84f, 0f); bulbs.Add((0.680f, 0.950f, 0.048f)); bulbs.Add((0.770f, 1.040f, 0.040f)); headAt = new Vector3(0.72f, 0.98f, 2.42f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.660f, 0f, 0.360f, 0.660f, 0.04f, 0.545f, 0.940f, 0.04f, 0.480f, 1.000f, 0.03f, -0.5f, 1.010f, 0f), sink = 0.045f, bars = 3, barHigh = 0.030f, barMat = CHROME });
                var ts = new Outline(-3.0f, 1.0f, 0f, -2.730f, 1.400f, 0.02f, -2.700f, 1.980f, 0.02f, -3.0f, 2.2f, 0f); tails.Add((new Outline(0.905f, 1.400f, 0.015f, 1.15f, 1.400f, 0f, 1.15f, 1.980f, 0f, 0.890f, 1.980f, 0.015f), ts, TAIL, "lamp")); tails.Add((new Outline(0.80f, 1.560f, 0f, 1.15f, 1.560f, 0f, 1.15f, 1.690f, 0f, 0.80f, 1.690f, 0f), null, IND, "+amber")); tails.Add((new Outline(0.80f, 1.410f, 0f, 1.15f, 1.410f, 0f, 1.15f, 1.540f, 0f, 0.80f, 1.540f, 0f), null, REV, "+white")); tailAt = new Vector3(0.96f, 1.80f, -2.78f);
                drop = 0.41f; step = 0.05f; stepZ = 0.95f; belt0 = Waist + 0.09f; panes = new[] { FrontPane(0.42f) }; doors = new[] { FrontDoor(1.46f, 0.33f, 0.38f) }; handles = new[] { (0.52f, 1.190f) }; handleMat = UNDER; mirror = new Vector2(1.10f, 1.560f); mirrorSize = new Vector3(0.22f, 0.40f, 0.13f); mirrorMat = UNDER;
                bonnet = new Outline(-0.5f, 1.60f, 0f, 0.780f, 1.46f, 0.03f, 0.660f, 2.14f, 0.08f, 0.30f, 2.42f, 0.3f, -0.5f, 2.45f, 0f); lid = new Outline(0.004f, 0.560f, 0f, 0.850f, 0.560f, 0.03f, 0.850f, 2.330f, 0.05f, 0.004f, 2.360f, 0f); lidAhead = -2.60f; backGlass = false; screenLowY = 0.05f;
                bumperF = 0.640f; skirt = 0.360f; bumperR = 0.540f; emblemF = new Vector2(0, 0.835f); emblemSize = new Vector2(0.170f, 0.070f); plateRear = 0f; plateFront = 0.560f; rows = new[] { 0.45f }; seatX = 0.45f;
                strips = new[] { new[] { (0.22f, 1.290f), (-0.8f, 1.290f), (-2.10f, 1.290f) }, new[] { (1.18f, 0.640f), (0.4f, 0.640f), (-1.16f, 0.640f) } }; stripMat = UNDER; stripWide = 0.040f;
            }
            public override bool OneSided => true; // the sliding door
            // pressed panel lines: shallow fields above the rail, between flat posts, with mesh edges along their slopes
            static float FieldA(Vector3 p) => p.x < 0.6f ? 1f : Mathf.Max(Mathf.Abs(p.z + 0.62f) - 0.60f, Mathf.Abs(p.y - 0.95f) - 0.18f);
            static float FieldB(Vector3 p) => p.x < 0.6f ? 1f : Mathf.Max(Mathf.Abs(p.z + 2.03f) - 0.52f, Mathf.Abs(p.y - 0.97f) - 0.16f);
            protected override float Sculpt(Vector3 p, float d) => lod == 2 || p.x < 0.6f || p.z > 0.25f || p.y < 0.70f ? d : d + 0.006f * (Field.Step(0f, -0.06f, FieldA(p)) + Field.Step(0f, -0.06f, FieldB(p)));
            protected override void Ridges() { foreach (float s in new[] { 0f, 0.06f }) { float o = s; Ridge(Sym(p => FieldA(p) + o)); Ridge(Sym(p => FieldB(p) + o)); } }
            protected override void Extra()
            {
                if (lod == 2) return; var o = new Outline(0.245f, 0.420f, 0.03f, 0.245f, 2.300f, 0.05f, -1.080f, 2.300f, 0.05f, -1.080f, 0.420f, 0.03f); Shut(p => p.x > 0.5f ? o.D(p.z, p.y) : 0.5f, null, q => Skin(q) && q.mat == PAINT, 0.005f, 0.012f);
            }
            protected override void MoreFittings()
            {
                if (Tiny) return; PlateAt(new Vector3(-0.30f, 0.760f, At(0.30f, 0.760f, false, 0f).z - 0.008f), 0.42f, 0.108f, false); if (lod == 2) return; var mb = In("Body");
                foreach (int sd in new[] { -1, 1 }) foreach (float y in new[] { 0.78f, 1.28f, 2.10f }) { var h = Hit(new Vector3(sd * 0.900f, y, -3.4f), Vector3.forward); mb.Box(UNDER, h, new Vector3(0.10f, 0.050f, 0.03f)); mb.Cylinder(UNDER, h + new Vector3(sd * 0.03f, -0.035f, -0.012f), h + new Vector3(sd * 0.03f, 0.035f, -0.012f), 0.013f, 0.013f, 8); }
                Pad("Body", UNDER, new Vector3(0.070f, 1.220f, At(0.07f, 1.22f, false, 0f).z - 0.012f), new Vector3(0.040f, 0.20f, 0.03f));
            }
            static readonly Outline Slot = new Outline(0.128f, -0.022f, 0.010f, 0.158f, -0.026f, 0.010f, 0.158f, 0.026f, 0.010f, 0.128f, 0.022f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 8, (r, w, r1) => w * 0.55f + 0.030f * Field.Step(0.130f, 0.085f, r) + 0.026f * Field.Step(0.155f, r1, r), 0.040f, 0.020f, WDARK, 5);
        }
    }
}
