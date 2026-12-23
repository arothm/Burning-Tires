using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // T20: a tiny work truck: a two-seat cab over the front wheels and a long open bed whose flat
        // floor lies above the wheels, with low sides that fold down on latches, rope hooks, an open
        // frame below and small tail lamps under the bed. "..._cargo" carries crates, sacks and gas bottles.
        sealed class CarT20 : Everyday
        {
            const float Bed = 0.590f, BedFront = 0.455f, Floor = 0.665f; // underside and front end of the bed, its floor
            public CarT20(CarSpec s) : base(s)
            {
                LineY = 0.900f; LineSlope = 0f; LineLean = 0.05f; LineK = 0.030f; SideLean = 0.008f; Tuck = 0.10f; TuckY = 0.40f; ArchSwell = 0f; NoseBow = 0.09f; TailBow = 0.004f; KNose = 0.05f; KCorner = 0.09f; KTop = 0.018f; KTailCorner = 0.018f; GlassLean = 0.14f; GlassBulge = 0.006f; RoofCrown = 0.05f; KRoof = 0.06f; KPillar = 0.05f; ScreenBow = 0.10f; KWaist = 0.03f; ArchR = 0.324f; HouseFoot = 0.16f; footLean = 0f; BonnetCrown = 0.01f;
                belt1 = 0f; Side(false, 0.93f, 0.995f, 0.022f, 1.80f, 0.39f, 1.77f, 0.71f, 1.73f, 0.92f, 1.60f, 1.09f, 1.26f, 1.71f, 1.06f, 1.76f, 0.58f, 1.73f, 0.51f, 0.94f, -1.56f, 0.94f, -1.59f, 0.60f);
                top = new[] { 1.79f, 0.80f, 1.73f, 0.92f, 1.67f, 1.02f, 1.60f, 1.09f, 1.30f, 1.085f, 0.75f, 1.075f, 0.56f, 0.945f, 0.50f, 0.94f, 0.40f, 0.94f, 0f, 0.94f, -0.8f, 0.94f, -1.70f, 0.94f }; by[7] = (top, 7); bed = true;
                Under = new Cv(1.80f, 0.27f, 1.3f, 0.185f, 0.6f, 0.180f, -0.5f, 0.180f, -1.6f, 0.180f); Fit();
                clear = false; lampEnd = new Outline(0.400f, 0.590f, 0.03f, 0.80f, 0.590f, 0f, 0.80f, 0.800f, 0f, 0.400f, 0.780f, 0.03f); lampSide = new Outline(2.0f, 0.4f, 0f, 2.0f, 1.0f, 0f, 1.630f, 0.800f, 0.02f, 1.640f, 0.590f, 0.02f); amber = 0.640f; headAt = new Vector3(0.52f, 0.69f, 1.76f); tailAt = new Vector3(0.52f, 0.520f, -1.575f);
                openings.Add(new Opening { o = new Outline(-0.5f, 0.330f, 0f, 0.400f, 0.330f, 0.02f, 0.380f, 0.400f, 0.02f, -0.5f, 0.400f, 0f), sink = 0.03f, bars = 1 }); drop = 0.110f; belt0 = Waist + 0.030f;
                panes = new[] { FrontPane(0.70f) }; doors = new[] { FrontDoor(1.50f, 0.615f, 0.330f) }; handles = new[] { (0.74f, 0.930f) }; handleMat = UNDER; mirror = new Vector2(1.36f, 1.190f); mirrorSize = new Vector3(0.14f, 0.200f, 0.08f); mirrorMat = UNDER; backIn = 0.09f; backLow = 0.28f; backHigh = 0.10f; screenLowY = 0.045f;
                bumperF = 0.470f; plateRear = 0f; plateFront = 0.520f; emblemF = new Vector2(0, 0.760f); emblemSize = new Vector2(0.085f, 0.060f); rows = new[] { 0.78f }; seatX = 0.33f; crisp = (7600, 3900, 640);
            }
            protected override float Deck(float ax, float y, float z) => z < 0.53f ? y - 0.94f : base.Deck(ax, y, z);
            // nothing but the frame below the bed
            protected override float Sculpt(Vector3 p, float d) => Mathf.Max(d, Mathf.Min(Bed - p.y, BedFront - p.z));
            protected override void Extra()
            {
                Hole(Sym(p => Mathf.Max(Mathf.Max(p.x - 0.695f, Floor + 0.04f - p.y), Mathf.Max(p.z - 0.390f, -1.548f - p.z))), 0.030f); Area(Sym(p => Mathf.Max(p.y - Bed - 0.012f, p.z - BedFront + 0.006f)), UNDER, 0f, null, null, "floor");
                if (lod < 2) Shut(p => p.z - 0.478f, null, q => q.group == "Body" && q.tag != "seal" && q.mat != GLASS, 0.022f, 0.06f); if (lod < 2) Shut(SideLine(new Outline(0.395f, 0.690f, 0f, 0.395f, 1.2f, 0f, -1.545f, 1.2f, 0f, -1.545f, 0.690f, 0f), 0.6f), null, q => Skin(q) && q.mat == PAINT, 0.004f, 0.010f, false);
            }
            protected override void MoreFittings()
            {
                BedTub(0.386f, -1.544f, 0.691f, Floor, 0.936f, PAINT); var mb = In("Body");
                foreach (int sd in new[] { -1, 1 }) { mb.Box(UNDER, new Vector3(sd * 0.33f, 0.545f, -0.62f), new Vector3(0.055f, 0.120f, 1.90f)); if (!Tiny) mb.Box(UNDER, new Vector3(sd * 0.60f, 0.330f, -1.300f), new Vector3(0.17f, 0.30f, 0.008f)); }
                mb.Cylinder(UNDER, new Vector3(-0.56f, 0.268f, ZR), new Vector3(0.56f, 0.268f, ZR), 0.040f, 0.040f, Tiny ? 4 : 8); mb.Box(UNDER, new Vector3(0, 0.40f, 0.42f), new Vector3(0.90f, 0.34f, 0.10f)); mb.Box(UNDER, new Vector3(0.52f, 0.440f, -0.25f), new Vector3(0.24f, 0.20f, 0.46f)); mb.Box(UNDER, new Vector3(0, 0.520f, -1.565f), new Vector3(1.30f, 0.085f, 0.035f));
                Block(TAIL, new Vector3(0.545f, 0.520f, -1.584f), new Vector3(0.090f, 0.070f, 0.014f)); Block(IND, new Vector3(0.450f, 0.520f, -1.584f), new Vector3(0.090f, 0.070f, 0.014f)); if (Tiny) { if (spec.id.EndsWith("cargo")) Cargo(mb); return; }
                Block(REV, new Vector3(0.365f, 0.520f, -1.584f), new Vector3(0.060f, 0.070f, 0.014f)); PlateAt(new Vector3(0, 0.515f, -1.587f), 0.33f, 0.165f, false);
                if (lod < 2)
                {
                    foreach (int sd in new[] { -1, 1 })
                    {
                        foreach (float z in new[] { 0.36f, -1.51f }) { var h = Hit(new Vector3(sd * 1.2f, 0.850f, z), Vector3.left * sd); mb.Box(CHROME, h, new Vector3(0.022f, 0.085f, 0.030f)); }
                        for (int i = 0; i < 5; i++) { float z = Mathf.Lerp(0.20f, -1.38f, i / 4f); var h = Hit(new Vector3(sd * 1.2f, 0.628f, z), Vector3.left * sd); mb.Tube(UNDER, new List<Vector3> { h + new Vector3(0, 0.012f, 0.03f), h + new Vector3(sd * 0.022f, -0.014f, 0.018f), h + new Vector3(sd * 0.022f, -0.014f, -0.018f), h + new Vector3(0, 0.012f, -0.03f) }, 0.005f, 4, 1); }
                        mb.Box(CHROME, new Vector3(sd * 0.60f, 0.850f, -1.592f), new Vector3(0.030f, 0.085f, 0.012f));
                    }
                    // the guard behind the cab's window
                    foreach (int sd in new[] { -1, 1 }) mb.Tube(PAINT, new List<Vector3> { new Vector3(sd * 0.60f, 0.93f, 0.43f), new Vector3(sd * 0.60f, 1.42f, 0.43f), new Vector3(0, 1.43f, 0.43f) }, 0.014f, 5, 1, CLEAN);
                    foreach (float y in new[] { 1.10f, 1.27f }) mb.Tube(PAINT, new List<Vector3> { new Vector3(-0.60f, y, 0.43f), new Vector3(0.60f, y, 0.43f) }, 0.009f, 4, 1, CLEAN);
                }
                if (spec.id.EndsWith("cargo")) Cargo(mb);
            }
            void Cargo(MeshBuilder mb)
            {
                void Crate(Vector3 c, Vector3 s) { if (lod == 2) { mb.Box(ACCENT, c, s); return; } mb.Box(UNDER, c, s * 0.94f); for (int k = 0; k < 3; k++) { float y = c.y + (k - 1) * s.y * 0.34f; foreach (int e in new[] { -1, 1 }) { mb.Box(ACCENT, new Vector3(c.x, y, c.z + e * s.z * 0.485f), new Vector3(s.x, s.y * 0.26f, s.z * 0.03f)); mb.Box(ACCENT, new Vector3(c.x + e * s.x * 0.485f, y, c.z), new Vector3(s.x * 0.03f, s.y * 0.26f, s.z)); } } }
                Crate(new Vector3(-0.36f, Floor + 0.17f, 0.08f), new Vector3(0.52f, 0.32f, 0.42f)); Crate(new Vector3(0.28f, Floor + 0.17f, 0.10f), new Vector3(0.56f, 0.32f, 0.40f)); Crate(new Vector3(-0.30f, Floor + 0.49f, 0.08f), new Vector3(0.50f, 0.30f, 0.40f));
                int seg = lod < 2 ? 14 : Tiny ? 6 : 8; for (int i = 0; i < 3; i++) { var c = new Vector3(-0.46f + i * 0.34f, Floor, -1.32f); mb.Cylinder(CHROME, c, c + Vector3.up * 0.48f, 0.150f, 0.150f, seg, false, false); mb.Dome(CHROME, c + Vector3.up * 0.48f, Quaternion.identity, new Vector3(0.150f, 0.150f, 0.09f), seg, lod < 2 ? 3 : 1); if (!Tiny) mb.Cylinder(CHROME, c + Vector3.up * 0.55f, c + Vector3.up * 0.63f, 0.075f, 0.075f, seg, false, true); }
                foreach (var (x, y, z, a) in new[] { (-0.34f, 0.10f, -0.52f, 8f), (0.33f, 0.10f, -0.55f, -6f), (0f, 0.27f, -0.54f, 82f), (0.36f, 0.27f, -0.50f, 20f) }) RoundBox(mb, CLOTH, new Vector3(x, Floor + y, z), new Vector3(0.62f, 0.20f, 0.40f), Quaternion.Euler(0, a, 0), 0.75f, lod < 2 ? 12 : 6, lod < 2 ? 6 : 3);
            }
            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("cratewood", () => GenAssets.Lit("Car_CrateWood", new Color(0.52f, 0.38f, 0.23f), TextureGen.PaintDetail(), 2f, 0f, 0.25f, 0.4f)); m[CLOTH] = Shared("sacks", () => GenAssets.Lit("Car_Sacks", new Color(0.60f, 0.53f, 0.40f), TextureGen.PaintDetail(), 2f, 0f, 0.12f, 0.6f));
            }
            static readonly Outline Slot = new Outline(0.094f, -0.014f, 0.006f, 0.116f, -0.018f, 0.006f, 0.116f, 0.018f, 0.006f, 0.094f, 0.014f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => PlainWheel(lod, front, Slot, 8, (r, w, r1) => w * 0.55f + 0.022f * Field.Step(0.095f, 0.060f, r) + 0.022f * Field.Step(0.115f, r1, r), 0.030f, 0.014f, RIM, 4);
        }
    }
}
