using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E05: a narrow, angular fastback of the eighties: flat panels with small radii, one straight line
        // from nose to tail, black below it, pop-up lamps under flat lids over a slim black nose panel,
        // a long glass hatch, wide tail lamps joined by a dark panel.
        sealed class CarE05 : Coach
        {
            public CarE05(CarSpec s) : base(s)
            {
                Top = new Cv(1.95f, 0.700f, 1.81f, 0.768f, 1.6f, 0.796f, 1.0f, 0.865f, 0.46f, 0.930f, 0.2f, 0.915f, -0.4f, 0.905f, -1.2f, 0.912f, -1.75f, 0.930f, -1.95f, 0.932f, -2.10f, 0.914f, -2.25f, 0.905f);
                Roof = new Cv(0.2f, 1.225f, 0.05f, 1.262f, -0.09f, 1.300f, -0.2f, 1.322f, -0.38f, 1.335f, -0.6f, 1.327f, -0.88f, 1.294f, -1.2f, 1.194f, -1.5f, 1.085f, -1.81f, 0.962f, -2.0f, 0.880f);
                Under = new Cv(1.95f, 0.270f, 1.5f, 0.195f, 1f, 0.168f, 0f, 0.160f, -1f, 0.168f, -1.5f, 0.205f, -2.2f, 0.290f);
                Plan = new Cv(1.95f, 0.772f, 1.6f, 0.790f, 1.2f, 0.800f, 0.5f, 0.804f, -0.4f, 0.805f, -1.2f, 0.803f, -1.8f, 0.792f, -2.2f, 0.768f);
                GlassFoot = new Cv(0.5f, 0.705f, 0f, 0.722f, -0.6f, 0.722f, -1.2f, 0.706f, -1.8f, 0.672f); Waist = 0.91f; GlassLean = 0.42f; GlassBulge = 0.006f;
                LineY = 0.705f; LineSlope = -0.012f; LineLean = 0.20f; LineK = 0.0030f; SideLean = 0.025f; TuckY = 0.45f; Tuck = 0.20f; ArchSwell = 0.010f; SwellWide = 0.06f; ArchR = 0.333f;
                Nose = new Planes(true, 1.835f, 0.780f, 0f, 1.938f, 0.665f, 0.025f, 1.948f, 0.55f, 0.02f, 1.940f, 0.20f, 0f);
                Tail = new Planes(false, -2.085f, 0.930f, 0f, -2.120f, 0.890f, 0.02f, -2.172f, 0.550f, 0.03f, -2.165f, 0.20f, 0f);
                NoseBow = 0.050f; TailBow = 0.045f; BonnetCrown = 0.026f; RoofCrown = 0.075f;
                KTop = 0.028f; KNose = 0.030f; KCorner = 0.055f; KTail = 0.030f; KTailCorner = 0.050f; KRoof = 0.050f; KPillar = 0.045f; KScreen = 0.040f; KWaist = 0.010f; KUnder = 0.035f;
                ScreenLow = new Vector2(0.46f, 0.932f); ScreenHigh = new Vector2(-0.09f, 1.300f); ScreenBow = 0.10f;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.330f, 0.935f, 0.012f, -0.120f, 1.232f, 0.03f, -0.200f, 1.262f, 0.05f, -0.660f, 1.268f, 0.018f, -0.725f, 0.928f, 0.018f);
            static readonly Outline Quarter = new Outline(-0.785f, 0.928f, 0.018f, -0.725f, 1.266f, 0.02f, -0.930f, 1.238f, 0.05f, -1.440f, 1.000f, 0.05f, -1.420f, 0.930f, 0.03f);
            static readonly Outline Pillar = new Outline(-0.715f, 0.918f, 0f, -0.795f, 0.918f, 0f, -0.735f, 1.278f, 0f, -0.650f, 1.278f, 0f);
            static readonly Outline Door = new Outline(0.440f, 0.235f, 0.03f, 0.440f, 0.880f, 0.02f, 0.400f, 0.925f, 0.03f, -0.105f, 1.262f, 0.05f, -0.200f, 1.292f, 0.06f, -0.690f, 1.298f, 0.015f, -0.755f, 0.92f, 0.3f, -0.760f, 0.75f, 0.3f, -0.760f, 0.235f, 0.03f);
            static readonly Outline Handle = new Outline(-0.545f, 0.812f, 0.010f, -0.545f, 0.860f, 0.010f, -0.715f, 0.860f, 0.010f, -0.715f, 0.812f, 0.010f);
            static readonly Outline Fuel = new Outline(-1.545f, 0.735f, 0.02f, -1.685f, 0.735f, 0.02f, -1.685f, 0.845f, 0.02f, -1.545f, 0.845f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Panel = new Outline(-0.5f, 0.612f, 0f, 0.700f, 0.612f, 0.008f, 0.700f, 0.676f, 0.008f, -0.5f, 0.676f, 0f);
            static readonly Outline Blinker = new Outline(0.520f, 0.456f, 0.008f, 0.760f, 0.456f, 0.008f, 0.760f, 0.522f, 0.008f, 0.520f, 0.522f, 0.008f);
            static readonly Outline Driving = new Outline(0.315f, 0.452f, 0.008f, 0.480f, 0.452f, 0.008f, 0.480f, 0.526f, 0.008f, 0.315f, 0.526f, 0.008f);
            static readonly Outline Screen = new Outline(-0.5f, 0.948f, 0f, 0.40f, 0.944f, 1f, 0.652f, 0.930f, 0.025f, 0.520f, 1.252f, 0.035f, 0.28f, 1.270f, 1f, -0.5f, 1.274f, 0f);
            static readonly Outline Tails = new Outline(0.330f, 0.690f, 0.010f, 0.745f, 0.690f, 0.010f, 0.745f, 0.828f, 0.010f, 0.330f, 0.828f, 0.010f);
            static readonly Outline Dark = new Outline(-0.5f, 0.680f, 0f, 0.755f, 0.680f, 0.012f, 0.755f, 0.838f, 0.012f, -0.5f, 0.838f, 0f);
            // from above (|x|, z)
            static readonly Outline LidUp = new Outline(0.330f, 1.555f, 0.012f, 0.665f, 1.555f, 0.012f, 0.660f, 1.765f, 0.012f, 0.330f, 1.785f, 0.012f);
            static readonly Outline HatchGlass = new Outline(-0.5f, -0.905f, 0f, 0.480f, -0.925f, 0.04f, 0.575f, -1.690f, 0.04f, -0.5f, -1.715f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.845f, 0f, 0.560f, -0.860f, 0.03f, 0.655f, -1.76f, 0.05f, 0.665f, -2.6f, 0f, -0.5f, -2.6f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.98f, 0.37f), new Vector2(1.93f, 0.67f), new Vector2(1.81f, 0.77f), new Vector2(0.46f, 0.93f), new Vector2(-0.09f, 1.29f), new Vector2(-0.38f, 1.33f), new Vector2(-0.88f, 1.29f), new Vector2(-1.81f, 0.96f), new Vector2(-2.10f, 0.91f), new Vector2(-2.23f, 0.40f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.83f, 0.14f, -2.20f), new Vector3(0.83f, 1.35f, 1.97f));
            static readonly Vector3 Hinge = new Vector3(0.4975f, 0.772f, 1.56f);
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.78f, 0.55f, 0.42f) }, { "Door_FR", new Vector3(0.78f, 0.55f, 0.42f) }, { "Hatch", new Vector3(0f, 1.30f, -0.86f) }, { "Bonnet", new Vector3(0f, 0.92f, 0.52f) }, { "Pop_L", new Vector3(-Hinge.x, Hinge.y, Hinge.z) }, { "Pop_R", Hinge },
            };
            public override float PopUp => -42f;
            public override Vector3 Eye => new Vector3(0.33f, 1.11f, -0.42f);
            public override Vector3 HeadLamp => new Vector3(0.4975f, 0.86f, 1.99f);
            public override Vector3 TailLamp => new Vector3(0.55f, 0.76f, -2.13f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.42f, 0.245f, -2.200f) };

            const float Split = 0.505f; // where the black lower body begins
            protected override void Cuts()
            {
                Arches(0.026f);
                Swept(p => Band(p, true, 1.980f, 0.8115f, 0.440f, 0.200f, 0.070f, 1.545f, 0.05f, 0.10f, 0.018f), true, 0.8115f, 0.440f, 0.200f, 0.070f, 1.545f, 0.10f, 0.018f, UNDER, "bumper", p => Mathf.Min(FrontLine(Blinker, 1.6f)(p), FrontLine(Driving, 1.6f)(p)));
                Swept(p => Band(p, false, 2.228f, 0.8115f, 0.455f, 0.190f, 0.080f, 1.545f, 0.05f, 0.10f, 0.018f), false, 0.8115f, 0.455f, 0.190f, 0.080f, 1.545f, 0.10f, 0.018f, UNDER, "bumper");
                if (lod < 2) Area(FrontLine(Blinker, 1.6f), IND, 0.002f, null, q => q.tag == "bumper", "blinker", 0.006f, TRIM); if (lod < 2) Area(FrontLine(Driving, 1.6f), REV, 0.002f, null, q => q.tag == "bumper", "driving", 0.006f, TRIM);
                Fold();
                if (lod < 2) Area(FrontLine(Panel, 1.6f), TRIM, 0.002f, Inset(0.004f), Paint, "panel", 0.010f);
                Pane(FrontLine(Screen, -0.4f), 0.015f, "screen", UNDER);
                Pane(Sym(p => Mathf.Max(HatchGlass.D(p.x, p.z), 0.80f - p.y)), 0.028f, "hatchglass", TRIM);
                Area(RearLine(Dark, -1.9f), TRIM, 0.004f, Inset(0.001f), Paint, "dark", 0.012f); Area(RearLine(Tails, -1.9f), TAIL, 0f, Inset(-0.003f), Tag("dark"), "lamp", 0.006f, TRIM);
                if (lod < 2) { Area(Sym(p => 0.648f - p.x), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.415f), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.013f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                PopLids(LidUp, 0.62f);
                // black below the split, a thin moulding along it
                Area(Sym(p => p.y - Split), CARBON, 0f, null, Paint, "lower");
                if (lod == 0) { var bead = Sym(p => Mathf.Max(Mathf.Abs(p.y - Split) - 0.014f, 0.5f - p.x)); Area(bead, UNDER, 0f, Raised(bead, 0.005f, 0.014f), q => q.mat == PAINT || q.tag == "lower", "bead"); }
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.10f * p.x * p.x - 0.482f) - 0.015f, Mathf.Max(p.x - 0.62f, 0.7f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) Area(SideLine(Handle, 0.5f), TRIM, 0.001f, null, Paint, "pocket", 0.001f, -1, new Vector3(-0.016f, 0, 0));
                FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.850f - p.y)), "Hatch", "lamp", "dark", "amber", "white");
                Bonnet(p => Mathf.Max(p.x - 0.700f, Mathf.Max(0.505f - p.z - 0.10f * p.x * p.x, Mathf.Max(p.z + 0.05f * p.x * p.x - 1.845f, 0.60f - p.y))));
            }

            protected override float FarTrim => 2.2f; protected override float FarCell => 0.125f; protected override float InnerDeep => 0.032f;
            public override void Materials(Material[] m) { EightiesMaterials(m); m[CARBON] = Shared("paintblack", () => GenAssets.Lit("Car_PaintBlack", new Color(0.082f, 0.082f, 0.082f), TextureGen.Concrete(), 5f, 0f, 0.88f, 0.03f)); m[CLOTH] = Shared("clothbrown", () => GenAssets.Lit("Car_ClothRedBrown", new Color(0.34f, 0.085f, 0.055f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.7f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                PopLamps(Hinge, new Vector2(0.285f, 0.118f), 0.140f, 0.205f, 0.318f); Well(0.322f, 0.675f, 1.540f, 1.795f, 0.585f);
                if (lod == 2) { EndStrip(IND, 0.066f, true, true, (0.520f, 0.489f), (0.760f, 0.489f)); EndStrip(REV, 0.070f, true, true, (0.315f, 0.489f), (0.480f, 0.489f)); }
                if (lod == 2) EndStrip(TRIM, 0.060f, true, false, (-0.70f, 0.643f), (-0.35f, 0.643f), (0.35f, 0.643f), (0.70f, 0.643f));
                { var h = Hit(new Vector3(0, 0.645f, 2.9f), Vector3.back); Badge("Body", h, Vector3.forward, new Vector2(0.085f, 0.034f), 0.4f, Vector3.up, 0.001f); }
                { var h = Hit(new Vector3(0, 0.865f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.070f, 0.030f), 0.4f, Vector3.up); }
                NumberPlate(0.760f, 0.34f, 0.112f, 0.008f);
                // lip on the end of the hatch
                { var mb = In("Hatch"); int n = lod == 0 ? 20 : lod == 1 ? 10 : 4; var g = new Vector3[n + 1, 5]; var t = new Vector2[n + 1, 5]; for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(-0.655f, 0.655f, i / (float)n), e = Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(x) / 0.655f, 8f), 0.5f); Vector3 P(float z) => Hit(new Vector3(x, 1.6f, z), Vector3.down); var a = P(-1.965f); var b = P(-2.080f); var top = b + new Vector3(0, 0.026f * e, -0.012f * e); g[i, 0] = a + Vector3.down * 0.002f; g[i, 1] = Vector3.Lerp(a, top, 0.55f) + Vector3.up * 0.002f * e; g[i, 2] = top; g[i, 3] = top + new Vector3(0, -0.007f * e, -0.008f * e); g[i, 4] = b + new Vector3(0, -0.012f, -0.004f); for (int k = 0; k < 5; k++) t[i, k] = CLEAN; } int from = mb.v.Count; mb.Grid(PAINT, g, t); if (mb.n[from + n / 2 * 5 + 1].y < 0f) mb.FlipFrom(from, PAINT); }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.48f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.47f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.90f, -1.80f, 0.020f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, UNDER); DoorMirrors(new Vector2(0.235f, 0.880f), new Vector3(0.165f, 0.095f, 0.070f), UNDER, 0.028f, 0.30f);
                Tailpipes(0.020f, new Vector3(-0.40f, 0.275f, -1.90f), new Vector3(0.32f, 0.11f, 0.34f)); WiperPair(0.955f, 0.45f, (0.02f, 0.57f, 0.10f), (-0.52f, -0.02f, -0.44f));
                if (lod == 2) SideStrip(TRIM, 0.085f, (-0.755f, 0.93f), (-0.690f, 1.27f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, floor = 0.215f, seatX = 0.325f, seatY = 0.05f, seatZ = -0.24f, half = 0.715f, dashTop = 0.880f, dashFront = 0.165f, dashBack = 0.45f, bulkhead = 0.50f, scuttle = 0.915f, sill = 0.905f, rearSill = 0.80f, doorFront = 0.42f, doorBack = -0.72f, roof = 1.275f, headerZ = -0.17f, benchZ = -1.02f, benchY = 0.17f, shelfY = 0.86f, shelfBack = -1.85f, archZ = -1.22f, benchHalf = 0.56f, wheelR = 0.183f, spokes = new[] { 0f, 180f, 270f } });
                else CabinFar(0.87f, 0.325f, 0.93f, -0.56f, 0.34f, -1.72f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // fourteen-inch factory alloy: a flat face with eight slots near the rim
            static readonly Outline Slot = new Outline(0.104f, -0.0165f, 0.006f, 0.146f, -0.0235f, 0.006f, 0.149f, 0f, 0.15f, 0.146f, 0.0235f, 0.006f, 0.104f, 0.0165f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Slot, 10, (r, w, r1) => w * 0.70f - 0.007f * Field.Step(0.030f, 0.045f, r) + 0.004f * Field.Step(0.060f, 0.095f, r) - 0.010f * Field.Step(0.150f, r1 - 0.004f, r) + 0.008f * Field.Step(r1 - 0.010f, r1, r), 0.112f, 0.029f, 0.008f, WDARK);

            // the second set: a deep racing wheel with eight plain spokes
            static readonly Outline Gap = new Outline(0.060f, -0.0125f, 0.008f, 0.160f, -0.0475f, 0.014f, 0.166f, 0f, 0.17f, 0.160f, 0.0475f, 0.014f, 0.060f, 0.0125f, 0.008f);
            public override string SecondWheels => "Black eight-spoke";
            public override Mesh SecondWheel(int lod, bool front) => SlottedWheel(lod, front, Gap, 8, (r, w, r1) => w * 0.52f - 0.008f * Field.Step(0.034f, 0.060f, r) + 0.014f * Field.Step(0.080f, 0.150f, r) - 0.010f * Field.Step(0.152f, r1 - 0.008f, r) + 0.026f * Field.Step(r1 - 0.012f, r1, r), 0.112f, 0.030f, 0.010f, WDARK, 0.008f, true, "b");
        }
    }
}
