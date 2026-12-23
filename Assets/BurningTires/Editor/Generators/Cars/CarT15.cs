using System;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T15: a short, upright off-roader: a narrow box with wings of its own standing over the wheels,
        // seven slots between two round lamps, a flat windscreen, a black removable roof, a bumper that
        // stands apart from the body and a spare wheel on the tailgate.
        sealed class CarT15 : Everyday
        {
            const float Edge = 0.9385f; // half the width, at the flares
            public CarT15(CarSpec s) : base(s)
            {
                bodyWide = 0.775f; linerIn = 0.45f; ArchR = 0.480f; LineY = 1.120f; LineSlope = 0f; LineLean = 0.12f; LineK = 0.020f; SideLean = 0.02f; Tuck = 0.05f; TuckY = 0.55f; ArchSwell = 0f; NoseBow = 0.03f; TailBow = 0.02f; KNose = 0.030f; KCorner = 0.055f; KTailCorner = 0.045f; KTop = 0.030f; GlassLean = 0.10f; GlassBulge = 0.003f; RoofCrown = 0.03f; KRoof = 0.05f; KPillar = 0.035f; ScreenBow = 0.015f; BonnetCrown = 0.02f;
                belt1 = 0f; Side(true, 0.80f, 0.985f, 0.035f, 1.90f, 0.60f, 1.82f, 1.08f, 1.69f, 1.14f, 0.34f, 1.19f, 0.13f, 1.81f, -0.21f, 1.86f, -1.98f, 1.85f, -2.11f, 1.23f, -2.13f, 0.93f, -2.15f, 0.63f);
                front[5] = 1.815f; front[7] = 1.815f; top[1] = 1.12f; noseIn = 0.090f; tailIn = 0.030f; Under = new Cv(1.90f, 0.50f, 1.2f, 0.42f, 0f, 0.40f, -1.2f, 0.42f, -2.15f, 0.50f); GlassFoot = new Cv(1.0f, 0.738f, 0.3f, 0.740f, -0.6f, 0.740f, -1.5f, 0.740f, -2.3f, 0.738f); Fit(); // straight: a bulge here would make the fit shrink the tub
                headAt = new Vector3(0.455f, 0.955f, 1.80f); tailAt = new Vector3(0.70f, 0.95f, -2.17f); bulbs.Clear();
                for (int i = 0; i < 4; i++) { float x = i * 0.082f, h = 0.022f; openings.Add(new Opening { o = i == 0 ? new Outline(-0.1f, 0.770f, 0f, h, 0.770f, 0.02f, h, 1.055f, 0.02f, -0.1f, 1.055f, 0f) : new Outline(x - h, 0.770f, 0.02f, x + h, 0.770f, 0.02f, x + h, 1.055f, 0.02f, x - h, 1.055f, 0.02f), sink = 0.05f }); }
                FourDoors(-0.62f, -1.90f, -1.92f, 0f, 0.46f, 0.045f); drop = 0.115f; doors = new[] { doors[0] }; handles = new[] { (-0.42f, 1.060f) }; handleMat = UNDER; mirror = new Vector2(0.24f, 1.270f); mirrorSize = new Vector3(0.20f, 0.170f, 0.10f); mirrorMat = UNDER;
                bonnet = new Outline(-0.5f, 0.42f, 0f, 0.700f, 0.42f, 0.02f, 0.600f, 1.755f, 0.02f, -0.5f, 1.765f, 0f); lid = new Outline(-0.5f, 0.620f, 0f, 0.560f, 0.620f, 0.04f, 0.560f, 1.215f, 0.03f, -0.5f, 1.215f, 0f); lidAhead = -2.0f; backIn = 0.09f; backLow = 0.05f; backHigh = 0.12f; screenLowY = 0.05f;
                plateRear = 0f; plateFront = 0f; emblemF = Vector2.zero; clothMat = INTERIOR; rows = new[] { -0.42f, -1.35f };
            }
            // the wings: a flat top and sloping ends round the wheel, open above the tyre
            static readonly Outline WingF = new Outline(1.830f, 0.800f, 0.03f, 1.700f, 0.985f, 0.05f, 0.860f, 0.985f, 0.06f, 0.560f, 0.560f, 0.02f, 0.560f, 0.400f, 0f, 1.900f, 0.400f, 0f), WingR = new Outline(-0.610f, 0.560f, 0.02f, -0.880f, 0.975f, 0.06f, -1.600f, 0.975f, 0.06f, -1.800f, 0.640f, 0.02f, -1.800f, 0.400f, 0f, -0.610f, 0.400f, 0f);
            static float Wing(Vector3 p, Outline o, float inner) { float a = o.D(p.z, p.y); return Field.Max(Field.Max(Mathf.Max(a, -a - 0.042f), 0.53f - p.y, 0.02f), Mathf.Max(p.x - Edge, inner - p.x), 0.02f); }
            static readonly Vector3 Spare = new Vector3(0f, 1.055f, -2.232f);
            protected override void Extra()
            {
                Strip(p => Wing(p, WingF, 0.49f), WingF, 0.53f, 0.042f, 0.52f, Edge, UNDER, "wing"); Strip(p => Wing(p, WingR, 0.69f), WingR, 0.53f, 0.042f, 0.72f, Edge, UNDER, "wing");
                Swept(p => Band(p, true, 1.902f, 0.800f, 0.610f, 0.165f, 0.120f, 1.72f, 0.045f, 0.08f, 0.03f), true, 0.800f, 0.610f, 0.165f, 0.120f, 1.72f, 0.08f, 0.03f, UNDER, "bumper"); Swept(p => Band(p, false, 2.160f, 0.800f, 0.600f, 0.120f, 0.080f, 1.95f, 0.03f, 0.08f, 0.03f), false, 0.800f, 0.600f, 0.120f, 0.080f, 1.95f, 0.08f, 0.03f, UNDER, "bumper");
                Solid(p => { float r = Mathf.Sqrt(p.x * p.x + (p.y - Spare.y) * (p.y - Spare.y)); return Field.Max(Mathf.Max(r - 0.392f, Mathf.Min(0.215f - r, p.z - Spare.z + 0.03f)), Mathf.Abs(p.z - Spare.z) - 0.089f, 0.03f); }, new Vector3(0, 0.65f, -2.33f), new Vector3(0.40f, 1.46f, -2.13f), UNDER, "spare", 0.9f);
                // the removable black roof: everything above the doors and behind them
                Area(Sym(p => Mathf.Max(Mathf.Min(1.765f - p.y, Mathf.Max(p.z + 0.62f, Belt(0f) - 0.035f - p.y)), p.z - 0.16f)), UNDER, 0f, null, Paint, "roof");
            }
            protected override void MoreFittings()
            {
                foreach (int sd in new[] { -1, 1 }) { var h = At(sd * 0.455f, 0.955f, true, 0f); RoundLamp(h + Vector3.forward * 0.006f, 0.095f, Quaternion.identity, 0.05f, TRIM); }
                Block(IND, new Vector3(0.80f, 0.880f, 1.770f), new Vector3(0.090f, 0.050f, 0.030f)); Block(UNDER, new Vector3(0.690f, 0.960f, -2.150f), new Vector3(0.150f, 0.235f, 0.070f)); Block(TAIL, new Vector3(0.690f, 0.995f, -2.186f), new Vector3(0.120f, 0.135f, 0.020f)); Block(IND, new Vector3(0.690f, 0.895f, -2.186f), new Vector3(0.120f, 0.045f, 0.020f));
                var mb = In("Body"); for (int i = 0; i < 5; i++) { float a = i / 5f * 360f; var q = Quaternion.Euler(0, 0, a); mb.Box(CHROME, Spare + q * new Vector3(0, 0.125f, -0.052f), new Vector3(0.055f, 0.19f, 0.03f), 1f, q); }
                if (Tiny) return; mb.Cylinder(TRIM, Spare + Vector3.back * 0.03f, Spare + Vector3.back * 0.075f, 0.05f, 0.045f, 10); PlateAt(new Vector3(0, 0.610f, 1.906f), 0.42f, 0.108f, true); PlateAt(new Vector3(-0.52f, 0.800f, -2.150f), 0.30f, 0.15f, false);
                if (lod == 2) return;
                foreach (int sd in new[] { -1, 1 })
                {
                    foreach (float y in new[] { 0.62f, 0.98f }) { var h = Hit(new Vector3(sd * 1.4f, y, 0.285f), Vector3.left * sd); mb.Box(PAINT, h, new Vector3(0.022f, 0.045f, 0.11f)); mb.Cylinder(PAINT, h + new Vector3(sd * 0.012f, -0.03f, 0.03f), h + new Vector3(sd * 0.012f, 0.03f, 0.03f), 0.012f, 0.012f, 8); }
                    var c = Hit(new Vector3(sd * 0.56f, 1.6f, 1.52f), Vector3.down); mb.Box(UNDER, c + Vector3.up * 0.008f, new Vector3(0.035f, 0.022f, 0.12f)); foreach (float y in new[] { 0.78f, 1.10f }) { var h = At(0.565f, y, false, 0f); mb.Box(PAINT, h, new Vector3(0.10f, 0.045f, 0.022f)); }
                }
                foreach (int sd in new[] { -1, 1 }) mb.Tube(UNDER, new System.Collections.Generic.List<Vector3> { new Vector3(sd * 0.60f, 0.40f, 0.62f), new Vector3(sd * 0.60f, 0.40f, -0.66f) }, 0.05f, 6, 1);
            }
            static readonly Outline Slot = new Outline(0.072f, -0.012f, 0.008f, 0.190f, -0.070f, 0.018f, 0.198f, 0f, 0.2f, 0.190f, 0.070f, 0.018f, 0.072f, 0.012f, 0.008f);
            public override Mesh Wheel(int lod, bool front)
            {
                return PlainWheel(lod, front, Slot, 5, (r, w, r1) => w * 0.70f - 0.012f * Field.Step(0.05f, 0.12f, r) + 0.024f * Field.Step(0.14f, r1, r), 0.040f, 0.022f);
            }
        }
    }
}
