using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E04: a short, tall three-door hatchback with a wheel at each corner: round shoulders that swell
        // over all four wheels, a level window line and black windscreen pillars, so that the glass
        // reads as one visor; tall lamps that follow the corners.
        sealed class CarE04 : Coach
        {
            public CarE04(CarSpec s) : base(s)
            {
                Top = new Cv(1.95f, 0.72f, 1.85f, 0.845f, 1.68f, 0.941f, 1.4f, 1.008f, 0.97f, 1.088f, 0.75f, 1.060f, 0.4f, 1.015f, 0f, 1.000f, -0.8f, 1.000f, -1.3f, 1.004f, -1.8f, 0.995f);
                Roof = new Cv(0.6f, 1.385f, 0.37f, 1.467f, 0.2f, 1.496f, 0.03f, 1.508f, -0.15f, 1.5095f, -0.6f, 1.493f, -1.0f, 1.463f, -1.33f, 1.430f, -1.6f, 1.40f);
                Under = new Cv(1.95f, 0.235f, 1.5f, 0.185f, 1f, 0.168f, 0f, 0.164f, -1f, 0.168f, -1.5f, 0.215f, -1.8f, 0.268f);
                Plan = new Cv(1.95f, 0.750f, 1.6f, 0.806f, 1.2f, 0.816f, 0.6f, 0.811f, 0f, 0.810f, -0.6f, 0.813f, -1.2f, 0.816f, -1.5f, 0.800f, -1.78f, 0.755f);
                Front = new Cv(0.20f, 1.935f, 0.38f, 1.994f, 0.55f, 1.977f, 0.66f, 1.955f, 0.76f, 1.921f, 0.86f, 1.835f, 0.95f, 1.70f);
                Rear = new Cv(0.20f, 1.735f, 0.38f, 1.780f, 0.55f, 1.768f, 0.68f, 1.742f, 0.84f, 1.712f, 1.00f, 1.681f, 1.20f, 1.512f, 1.43f, 1.330f, 1.55f, 1.23f);
                GlassFoot = new Cv(0.9f, 0.690f, 0.4f, 0.712f, -0.3f, 0.716f, -0.9f, 0.706f, -1.5f, 0.675f); Waist = 1.00f; GlassLean = 0.31f; GlassBulge = 0.012f;
                LineY = 0.62f; UpBow = 0.50f; LowBow = 0.16f; ArchSwell = 0.030f; SwellWide = 0.16f; ArchR = 0.343f; NoseBow = 0.17f; TailBow = 0.13f; RoofCrown = 0.075f; BonnetCrown = 0.045f;
                KTop = 0.075f; KNose = 0.09f; KCorner = 0.20f; KTail = 0.05f; KTailCorner = 0.16f; KRoof = 0.07f; KPillar = 0.06f; KScreen = 0.05f; KWaist = 0.012f; KUnder = 0.05f;
                ScreenLow = new Vector2(0.97f, 1.090f); ScreenHigh = new Vector2(0.37f, 1.466f); ScreenBow = 0.16f; ScreenBulge = 0.010f;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.780f, 1.045f, 0.015f, 0.330f, 1.362f, 0.05f, 0.200f, 1.402f, 0.12f, -0.310f, 1.406f, 0.018f, -0.350f, 1.038f, 0.018f);
            static readonly Outline Quarter = new Outline(-0.420f, 1.038f, 0.02f, -0.385f, 1.406f, 0.02f, -0.800f, 1.386f, 0.05f, -1.010f, 1.060f, 0.075f);
            static readonly Outline Pillar = new Outline(-0.340f, 1.026f, 0f, -0.430f, 1.026f, 0f, -0.395f, 1.418f, 0f, -0.300f, 1.418f, 0f);
            static readonly Outline Visor = new Outline(1.02f, 1.030f, 0.01f, 0.480f, 1.390f, 0.02f, 0.24f, 1.390f, 0f, 0.72f, 1.030f, 0f);
            static readonly Outline Door = new Outline(0.800f, 0.262f, 0.05f, 0.840f, 0.70f, 0.4f, 0.800f, 1.032f, 0.03f, 0.355f, 1.384f, 0.06f, 0.200f, 1.424f, 0.12f, -0.330f, 1.428f, 0.015f, -0.375f, 1.03f, 0.3f, -0.385f, 0.80f, 0.3f, -0.375f, 0.262f, 0.05f);
            static readonly Outline Handle = new Outline(-0.140f, 0.868f, 0.02f, -0.140f, 0.918f, 0.02f, -0.315f, 0.918f, 0.02f, -0.315f, 0.868f, 0.02f);
            static readonly Outline Fuel = new Outline(-1.18f, 0.755f, 0.035f, -1.34f, 0.755f, 0.035f, -1.34f, 0.885f, 0.035f, -1.18f, 0.885f, 0.035f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.482f, 0.668f, 0.030f, 0.700f, 0.690f, 0.06f, 0.812f, 0.800f, 0.10f, 0.800f, 0.965f, 0.035f, 0.640f, 0.945f, 0.09f, 0.500f, 0.780f, 0.08f);
            static readonly Outline LampSide = new Outline(2.10f, 0.50f, 0f, 2.10f, 1.15f, 0f, 1.60f, 1.10f, 0.1f, 1.290f, 0.985f, 0.02f, 1.420f, 0.890f, 0.12f, 1.720f, 0.660f, 0.05f), TailSide = new Outline(-2.0f, 0.50f, 0f, -1.480f, 0.50f, 0f, -1.455f, 0.86f, 0.4f, -1.385f, 1.060f, 0f, -2.0f, 1.10f, 0f);
            static readonly Outline Slot = new Outline(-0.5f, 0.742f, 0f, 0.380f, 0.742f, 0.018f, 0.392f, 0.790f, 0.018f, -0.5f, 0.790f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.300f, 0f, 0.400f, 0.300f, 0.03f, 0.462f, 0.515f, 0.05f, -0.5f, 0.530f, 0f);
            static readonly Outline Pocket = new Outline(0.520f, 0.335f, 0.025f, 0.690f, 0.345f, 0.04f, 0.700f, 0.485f, 0.03f, 0.560f, 0.505f, 0.03f);
            static readonly Outline Screen = new Outline(-0.5f, 1.106f, 0f, 0.35f, 1.102f, 1f, 0.668f, 1.076f, 0.03f, 0.575f, 1.402f, 0.045f, 0.30f, 1.426f, 1f, -0.5f, 1.430f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 1.040f, 0f, 0.580f, 1.040f, 0.05f, 0.535f, 1.390f, 0.04f, -0.5f, 1.400f, 0f);
            static readonly Outline Tails = new Outline(0.560f, 0.700f, 0.03f, 0.830f, 0.700f, 0.02f, 0.830f, 1.010f, 0.03f, 0.655f, 1.000f, 0.05f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.640f, 0f, 0.500f, 0.640f, 0.05f, 0.545f, 0.705f, 0.02f, 0.645f, 1.010f, 0.1f, 0.600f, 1.38f, 0.1f, 0.560f, 1.55f, 0f, -0.5f, 1.55f, 0f);
            static readonly Outline Lower = new Outline(-0.5f, 0.10f, 0f, 0.600f, 0.10f, 0f, 0.560f, 0.355f, 0.04f, -0.5f, 0.375f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.99f, 0.38f), new Vector2(1.91f, 0.76f), new Vector2(1.68f, 0.94f), new Vector2(0.97f, 1.09f), new Vector2(0.37f, 1.46f), new Vector2(0.03f, 1.51f), new Vector2(-1.33f, 1.43f), new Vector2(-1.67f, 1.00f), new Vector2(-1.74f, 0.68f), new Vector2(-1.78f, 0.38f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.86f, 0.15f, -1.80f), new Vector3(0.86f, 1.52f, 2.00f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.80f, 0.60f, 0.80f) }, { "Door_FR", new Vector3(0.80f, 0.60f, 0.80f) }, { "Hatch", new Vector3(0f, 1.43f, -1.24f) }, { "Bonnet", new Vector3(0f, 1.07f, 1.03f) },
            };
            public override Vector3 Eye => new Vector3(0.36f, 1.22f, -0.18f);
            public override Vector3 HeadLamp => new Vector3(0.64f, 0.80f, 1.80f);
            public override Vector3 TailLamp => new Vector3(0.68f, 0.86f, -1.66f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.47f, 0.285f, -1.775f), new Vector3(0.47f, 0.285f, -1.775f) };

            protected override void Cuts()
            {
                Arches();
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.085f, "headlamp");
                if (lod < 2) Area(FrontLine(Slot, 1.5f), UNDER, 0.002f, null, Paint, "slot", 0.012f, UNDER, new Vector3(0, 0, -0.03f));
                Area(FrontLine(Intake, 1.5f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.050f)); Area(FrontLine(Pocket, 1.5f), UNDER, 0.002f, null, Paint, "pocket", 0.014f, UNDER, new Vector3(0, 0, -0.045f));
                Pane(FrontLine(Screen, 0.1f), 0.018f, "screen", TRIM);
                Pane(RearLine(HatchGlass, -1.1f), 0.022f, "hatchglass", TRIM);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.02f, TRIM); if (lod < 2) { Area(Sym(p => p.y - 0.762f), REV, 0f, null, Tag("lamp"), "clear", 0.006f, TRIM); Area(Sym(p => Mathf.Max(p.y - 0.815f, 0.762f - p.y)), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar, Visor } : new[] { Visor });
                Area(RearLine(Lower, -1.4f), UNDER, 0.002f, null, Paint, "insert", 0.01f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.16f * p.x * p.x - 1.000f) - 0.016f, Mathf.Max(p.x - 0.62f, 0.9f - p.y))), UNDER, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.640f, 1.50f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.640f, p.z + 1.46f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f);
                FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.235f)), "Hatch", "lamp", "clear", "amber", "insert");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.655f, 0.560f, (p.z - 0.95f) / 0.8f), Mathf.Max(1.030f - p.z - 0.16f * p.x * p.x, 0.838f - p.y + 0.02f * p.x)));
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[CLOTH] = Shared("clothred", () => GenAssets.Lit("Car_ClothRed", new Color(0.52f, 0.035f, 0.04f), TextureGen.Fabric(), 7f, 0f, 0.4f, 0.7f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                // main lamp, high beam above it, indicator in the outer corner
                if (lod < 2) { Reflector(new Vector2(0.585f, 0.765f), 0.058f, 0.020f); Reflector(new Vector2(0.690f, 0.872f), 0.042f, 0.022f, 0.026f); foreach (int sd in new[] { -1, 1 }) { var h = Hit(new Vector3(sd * 0.735f, 0.800f, 2.9f), Vector3.back); Pad("Body", IND, h - Out(h) * 0.034f, new Vector3(0.050f, 0.040f, 0.020f), 0.6f, Quaternion.LookRotation(Out(h)), 14, 6); } }
                Reflector(new Vector2(0.615f, 0.415f), 0.047f, 0.026f, 0.024f);
                { var h = Hit(new Vector3(0, 0.770f, 2.9f), Vector3.back); Badge("Body", h, Vector3.Slerp(Vector3.forward, Out(h), 0.6f), new Vector2(0.082f, 0.070f), 0.5f, Vector3.up, 0.004f); }
                { var h = Hit(new Vector3(0, 0.945f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.075f, 0.062f), 0.5f, Vector3.up); }
                if (lod == 0) foreach (float y in new[] { 0.372f, 0.446f }) { var l = new List<Vector3>(); for (int k = -8; k <= 8; k++) { float x = k / 8f * Mathf.Lerp(0.415f, 0.440f, (y - 0.3f) / 0.2f); var h = Hit(new Vector3(x, y, 2.9f), Vector3.back); l.Add(h + Vector3.back * 0.022f); } Slat("Body", UNDER, l, 0.014f, 0.024f, Vector3.forward); }
                NumberPlate(0.800f, 0.40f, 0.112f, 0.006f, "Hatch");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(1.00f, -1.62f, 0.022f, q => q.group != "Bonnet" && q.tag != "spoiler" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, PAINT, "F", 0.026f); DoorMirrors(new Vector2(0.640f, 1.050f), new Vector3(0.190f, 0.130f, 0.105f), PAINT, 0.026f, 0.62f);
                Tailpipes(0.030f); WiperPair(1.105f, 0.95f, (-0.02f, -0.60f, -0.10f), (0.56f, 0.02f, 0.46f));
                if (lod == 2) SideStrip(TRIM, 0.085f, (-0.385f, 1.03f), (-0.345f, 1.40f));
                RoofSpoiler(-1.18f, -1.425f, 1.420f, 0.520f, 0.034f); if (lod == 2) EndStrip(UNDER, 0.045f, true, false, (-0.38f, 0.766f), (0f, 0.766f), (0.38f, 0.766f));
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { drive = 1, cloth = CLOTH, benchCloth = false, stitch = ACCENT, pedal = CHROME, floor = 0.285f, seatX = 0.36f, seatY = 0.115f, seatZ = 0.05f, half = 0.735f, dashTop = 1.005f, dashFront = 0.47f, dashBack = 0.82f, bulkhead = 0.92f, scuttle = 1.075f, sill = 1.020f, doorFront = 0.79f, doorBack = -0.36f, roof = 1.455f, headerZ = 0.24f, benchZ = -0.78f, benchY = 0.27f, shelfY = 0.98f, shelfBack = -1.45f, archZ = -1.19f, spokes = new[] { 8f, 172f, 270f } });
                else CabinFar(0.95f, 0.36f, 1.05f, -0.30f, 0.80f, -1.45f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // sixteen-inch alloy: twelve slim spokes
            static readonly Outline Window = new Outline(0.052f, -0.0045f, 0.004f, 0.178f, -0.0385f, 0.012f, 0.182f, 0f, 0.18f, 0.178f, 0.0385f, 0.012f, 0.052f, 0.0045f, 0.004f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 12, (r, w, r1) => w * 0.72f - 0.024f * Field.Step(0.028f, 0.120f, r) + 0.010f * Field.Step(0.150f, 0.185f, r) + 0.006f * Field.Step(r1 - 0.010f, r1, r), 0.128f, 0.026f, 0.007f, RIM, 0.009f, true);
        }
    }
}
