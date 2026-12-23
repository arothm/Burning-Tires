using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T19: a flat-fronted box of a minibus with almost no bonnet: a huge windscreen, wide lamps, a slim
        // bright grille, three large windows a side with rows of seats behind them, a sliding door, gutters
        // along the roof, a tall tailgate between narrow lamps. "..._rack" has a roof rack and a blue stripe.
        sealed class CarT19 : Everyday
        {
            bool Rack => spec.id.EndsWith("rack");
            public CarT19(CarSpec s) : base(s)
            {
                LineY = 1.000f; LineSlope = 0f; LineLean = 0.05f; LineK = 0.040f; SideLean = 0.012f; Tuck = 0.10f; TuckY = 0.50f; ArchSwell = 0.010f; NoseBow = 0.16f; TailBow = 0.030f; KNose = 0.06f; KCorner = 0.11f; KTop = 0.04f; KTailCorner = 0.045f; KTail = 0.05f; GlassLean = 0.13f; GlassBulge = 0.010f; RoofCrown = 0.07f; KRoof = 0.09f; KPillar = 0.08f; ScreenBow = 0.15f; ArchR = 0.398f; KWaist = 0.04f; HouseFoot = 0.22f;
                belt1 = 0f; Side(true, 0.86f, 0.965f, 0.022f, 2.37f, 0.40f, 2.32f, 0.83f, 2.23f, 1.03f, 1.90f, 1.19f, 1.24f, 1.92f, 0.73f, 1.98f, -2.14f, 1.96f, -2.25f, 1.19f, -2.30f, 0.79f, -2.33f, 0.44f); GlassFoot = new Cv(2.0f, W - 0.100f, 1.55f, W - 0.045f, 1.15f, W - 0.024f, 0.7f, W - 0.022f, 0f, W - 0.022f, -1.2f, W - 0.022f, -1.9f, W - 0.022f, -2.35f, W - 0.030f); Fit();
                lampEnd = new Outline(0.440f, 0.760f, 0.03f, 0.92f, 0.760f, 0f, 0.92f, 0.960f, 0f, 0.700f, 0.940f, 0.03f, 0.460f, 0.900f, 0.03f); lampSide = new Outline(2.7f, 0.6f, 0f, 2.7f, 1.2f, 0f, 2.030f, 0.965f, 0.03f, 2.070f, 0.770f, 0.03f); bulbs.Add((0.540f, 0.828f, 0.046f)); bulbs.Add((0.655f, 0.835f, 0.042f)); amber = 0.722f; headAt = new Vector3(0.58f, 0.83f, 2.22f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.775f, 0f, 0.415f, 0.775f, 0.015f, 0.430f, 0.880f, 0.015f, -0.5f, 0.880f, 0f), sink = 0.025f, bars = 2, barHigh = 0.016f, barMat = CHROME, frame = CHROME, frameR = 0.008f }); openings.Add(new Opening { o = new Outline(-0.5f, 0.420f, 0f, 0.480f, 0.420f, 0.03f, 0.460f, 0.530f, 0.03f, -0.5f, 0.530f, 0f), sink = 0.04f, bars = 2 });
                var ts = new Outline(-2.7f, 0.5f, 0f, -2.215f, 0.880f, 0.02f, -2.180f, 1.330f, 0.02f, -2.7f, 1.5f, 0f); tails.Add((new Outline(0.715f, 0.880f, 0.015f, 0.95f, 0.880f, 0f, 0.95f, 1.330f, 0f, 0.705f, 1.330f, 0.015f), ts, TAIL, "lamp")); tails.Add((new Outline(0.65f, 1.020f, 0f, 0.95f, 1.020f, 0f, 0.95f, 1.130f, 0f, 0.65f, 1.130f, 0f), null, IND, "+amber")); tails.Add((new Outline(0.65f, 0.890f, 0f, 0.95f, 0.890f, 0f, 0.95f, 1.000f, 0f, 0.65f, 1.000f, 0f), null, REV, "+white")); tailAt = new Vector3(0.77f, 1.23f, -2.24f);
                drop = 0.185f; belt0 = Waist + 0.030f; float a = 0.62f, b = -0.62f, h = 0.040f; panes = new[] { FrontPane(a + h), RearPane(a - h, b + h, b + h, Belt(b), 0.03f), RearPane(b - h, -2.02f, -2.06f, Belt(-2f), 0.04f) }; posts = new[] { Post(a + h, a - h), Post(b + h, b - h) };
                doors = new[] { FrontDoor(1.76f, a, 0.36f) }; handles = new[] { (0.78f, 1.020f) }; mirror = new Vector2(1.46f, 1.330f); mirrorSize = new Vector3(0.17f, 0.26f, 0.11f); mirrorMat = UNDER;
                lid = new Outline(-0.5f, 0.600f, 0f, 0.690f, 0.600f, 0.04f, 0.690f, 1.300f, 0.02f, 0.650f, 1.880f, 0.06f, -0.5f, 1.890f, 0f); lidAhead = -2.05f; backIn = 0.10f; backLow = 0.07f; backHigh = 0.13f; screenLowY = 0.05f;
                skirt = 0.270f; bumperF = 0.290f; bumperR = 0.330f; emblemF = new Vector2(0, 0.985f); emblemSize = new Vector2(0.110f, 0.075f); emblemR = new Vector2(0, 1.120f); plateRear = 0.860f; plateFront = 0.610f; rows = new[] { 0.95f, 0.12f, -0.72f, -1.55f }; seatX = 0.38f; crisp = (8000, 4000, 700);
            }
            public override bool OneSided => true; // the sliding door
            protected override void Extra()
            {
                if (Rack) Area(Sym(p => Mathf.Max(Mathf.Abs(p.y - 0.900f - 0.06f * Field.Step(1.2f, 2.2f, p.z)) - 0.045f, Mathf.Max(0.5f - p.x, Mathf.Max(p.z - 1.95f, -2.12f - p.z)))), ACCENT, 0f, null, Paint, "stripe");
                if (lod == 2) return; var o = new Outline(0.575f, 0.380f, 0.03f, 0.575f, 1.840f, 0.05f, -0.640f, 1.840f, 0.05f, -0.640f, 0.380f, 0.03f); Shut(p => p.x > 0.4f ? o.D(p.z, p.y) : 0.5f, null, q => Skin(q) && q.mat != GLASS, 0.005f, 0.012f);
            }
            protected override void MoreFittings()
            {
                // the gutters, and the rail of the sliding door
                if (Tiny) { if (Rack) In("Body").Box(UNDER, new Vector3(0, 2.030f, -0.55f), new Vector3(1.12f, 0.03f, 2.3f)); return; } var mb = In("Body");
                foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 8; k++) { var h = Hit(new Vector3(sd * 1.3f, Roof[Mathf.Lerp(1.10f, -2.02f, k / 8f)] - 0.115f, Mathf.Lerp(1.10f, -2.02f, k / 8f)), Vector3.left * sd); l.Add(h + Out(h) * 0.003f); } mb.Tube(PAINT, l, 0.010f, 4, 1, CLEAN); }
                { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) { var h = Hit(new Vector3(1.3f, 1.060f, Mathf.Lerp(-0.70f, -2.00f, k / 4f)), Vector3.left); l.Add(h + Out(h) * 0.001f); } mb.Tube(UNDER, l, 0.012f, 4, 1, CLEAN); }
                if (!Rack) return; float y = 2.040f, x0 = 0.58f, z0 = 0.62f, z1 = -1.75f;
                foreach (int sd in new[] { -1, 1 }) { foreach (float u in new[] { 0f, 0.085f }) mb.Tube(UNDER, new List<Vector3> { new Vector3(sd * x0, y + u, z0), new Vector3(sd * x0, y + u, z1) }, 0.011f, 5, 1); foreach (float z in new[] { z0, -0.18f, -0.97f, z1 }) mb.Tube(UNDER, new List<Vector3> { new Vector3(sd * x0, y - 0.12f, z), new Vector3(sd * x0, y + 0.085f, z) }, 0.011f, 5, 1); }
                for (int i = 0; i < 8; i++) { float z = Mathf.Lerp(z0, z1, i / 7f); mb.Tube(UNDER, new List<Vector3> { new Vector3(-x0, y, z), new Vector3(x0, y, z) }, 0.009f, 4, 1); } foreach (float z in new[] { z0, z1 }) mb.Tube(UNDER, new List<Vector3> { new Vector3(-x0, y + 0.085f, z), new Vector3(x0, y + 0.085f, z) }, 0.011f, 5, 1);
            }
            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("busstripe", () => GenAssets.Lit("Car_BusStripe", new Color(0.165f, 0.361f, 0.659f), TextureGen.PaintDetail(), 2f, 0.05f, 0.75f, 0.1f)); }
            static readonly Outline Slot = new Outline(0.122f, -0.018f, 0.008f, 0.150f, -0.022f, 0.008f, 0.150f, 0.022f, 0.008f, 0.122f, 0.018f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 8, (r, w, r1) => w * 0.60f + 0.026f * Field.Step(0.125f, 0.080f, r) + 0.024f * Field.Step(0.148f, r1, r), 0.056f, 0.024f, DISC);
        }
    }
}
