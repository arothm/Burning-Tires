using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E07: an egg on wheels: tall domed cabin, round lamps in pairs, a crease that runs from the
        // bonnet's edge down through the doors, deep bumpers and skirts, tail lamps that are rings
        // round a patch of body colour, four exhausts in a black diffuser.
        sealed class CarE07 : Coach
        {
            public CarE07(CarSpec s) : base(s)
            {
                Top = new Cv(1.92f, 0.72f, 1.85f, 0.850f, 1.76f, 0.922f, 1.5f, 1.002f, 1.25f, 1.045f, 1.02f, 1.071f, 0.75f, 1.050f, 0.4f, 1.010f, 0f, 1.000f, -0.8f, 1.000f, -1.3f, 1.002f, -1.8f, 0.985f);
                Roof = new Cv(0.65f, 1.345f, 0.40f, 1.448f, 0.2f, 1.474f, 0f, 1.4855f, -0.15f, 1.4855f, -0.6f, 1.466f, -1.0f, 1.433f, -1.17f, 1.412f, -1.5f, 1.365f);
                Under = new Cv(1.95f, 0.225f, 1.5f, 0.175f, 1f, 0.158f, 0f, 0.155f, -1f, 0.158f, -1.4f, 0.195f, -1.75f, 0.245f);
                Plan = new Cv(1.95f, 0.745f, 1.6f, 0.777f, 1.15f, 0.781f, 0.6f, 0.777f, 0f, 0.777f, -0.6f, 0.778f, -1.15f, 0.781f, -1.45f, 0.772f, -1.75f, 0.735f);
                Front = new Cv(0.20f, 1.890f, 0.37f, 1.944f, 0.55f, 1.929f, 0.67f, 1.904f, 0.80f, 1.852f, 0.92f, 1.780f, 1.02f, 1.64f);
                Rear = new Cv(0.20f, 1.690f, 0.37f, 1.722f, 0.55f, 1.707f, 0.67f, 1.684f, 0.82f, 1.640f, 0.97f, 1.594f, 1.15f, 1.435f, 1.41f, 1.186f, 1.55f, 1.05f);
                GlassFoot = new Cv(0.9f, 0.648f, 0.4f, 0.671f, -0.3f, 0.675f, -0.9f, 0.662f, -1.5f, 0.626f); Waist = 1.00f; GlassLean = 0.31f; GlassBulge = 0.020f;
                LineY = 0.60f; UpBow = 0.46f; LowBow = 0.12f; ArchSwell = 0.030f; SwellWide = 0.14f; ArchR = 0.343f; NoseBow = 0.20f; TailBow = 0.17f; RoofCrown = 0.105f; BonnetCrown = 0.060f;
                KTop = 0.08f; KNose = 0.10f; KCorner = 0.19f; KTail = 0.07f; KTailCorner = 0.17f; KRoof = 0.10f; KPillar = 0.07f; KScreen = 0.05f; KWaist = 0.055f; KUnder = 0.05f;
                ScreenLow = new Vector2(1.02f, 1.073f); ScreenHigh = new Vector2(0.40f, 1.441f); ScreenBow = 0.18f; ScreenBulge = 0.012f;
            }

            // the crease: from the lamps along the bonnet's edge, then down through the door
            static readonly Cv Line = new Cv(1.80f, 0.893f, 1.5f, 0.918f, 1.2f, 0.936f, 0.9f, 0.940f, 0.5f, 0.918f, 0.1f, 0.882f, -0.35f, 0.838f, -0.9f, 0.790f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z;
                if (ax > 0.45f && y > 0.7f && y < 1.15f) { float u = y - Line[z], w = Field.Step(-0.85f, -0.35f, z) * (1f - Field.Step(1.25f, 1.60f, z)); d += 0.012f * w * (lod == 0 ? Field.Step(-0.003f, 0.013f, u) : Field.Step(-0.014f, 0.034f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.060f); }
                return d;
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.775f, 1.035f, 0.02f, 0.345f, 1.330f, 0.06f, 0.200f, 1.372f, 0.14f, -0.340f, 1.378f, 0.02f, -0.385f, 1.028f, 0.02f);
            static readonly Outline Quarter = new Outline(-0.455f, 1.028f, 0.02f, -0.415f, 1.378f, 0.02f, -0.700f, 1.362f, 0.09f, -0.910f, 1.190f, 0.12f, -0.935f, 1.040f, 0.05f);
            static readonly Outline Pillar = new Outline(-0.375f, 1.016f, 0f, -0.465f, 1.016f, 0f, -0.425f, 1.390f, 0f, -0.330f, 1.390f, 0f);
            static readonly Outline Door = new Outline(0.755f, 0.360f, 0.06f, 0.800f, 0.70f, 0.4f, 0.790f, 1.020f, 0.03f, 0.365f, 1.350f, 0.07f, 0.200f, 1.394f, 0.14f, -0.360f, 1.400f, 0.015f, -0.410f, 1.02f, 0.3f, -0.420f, 0.80f, 0.3f, -0.400f, 0.360f, 0.08f);
            static readonly Outline Handle = new Outline(-0.185f, 0.900f, 0.012f, -0.185f, 0.936f, 0.012f, -0.350f, 0.936f, 0.012f, -0.350f, 0.900f, 0.012f);
            static readonly Outline Fuel = new Outline(-1.09f, 0.775f, 0.03f, -1.23f, 0.775f, 0.03f, -1.23f, 0.895f, 0.03f, -1.09f, 0.895f, 0.03f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Intake = new Outline(-0.5f, 0.285f, 0f, 0.405f, 0.285f, 0.03f, 0.470f, 0.455f, 0.05f, -0.5f, 0.480f, 0f);
            static readonly Outline Vent = new Outline(0.545f, 0.320f, 0.03f, 0.665f, 0.330f, 0.04f, 0.690f, 0.495f, 0.03f, 0.590f, 0.465f, 0.03f);
            static readonly Outline Screen = new Outline(-0.5f, 1.092f, 0f, 0.33f, 1.086f, 1f, 0.640f, 1.058f, 0.035f, 0.545f, 1.362f, 0.05f, 0.28f, 1.394f, 1f, -0.5f, 1.400f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 1.045f, 0f, 0.42f, 1.045f, 0.3f, 0.535f, 1.070f, 0.06f, 0.485f, 1.345f, 0.06f, -0.5f, 1.365f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.555f, 0f, 0.455f, 0.555f, 0.06f, 0.525f, 0.70f, 0.05f, 0.535f, 0.935f, 0.06f, 0.610f, 1.03f, 0.05f, 0.560f, 1.35f, 0.1f, 0.520f, 1.50f, 0f, -0.5f, 1.50f, 0f);
            static readonly Outline Ring = new Outline(0.553f, 0.665f, 0.055f, 0.728f, 0.665f, 0.055f, 0.728f, 0.915f, 0.055f, 0.553f, 0.915f, 0.055f), Middle = new Outline(0.598f, 0.717f, 0.030f, 0.683f, 0.717f, 0.030f, 0.683f, 0.863f, 0.030f, 0.598f, 0.863f, 0.030f);
            static readonly Outline Low = new Outline(0.535f, 0.462f, 0.018f, 0.690f, 0.462f, 0.018f, 0.690f, 0.512f, 0.018f, 0.535f, 0.512f, 0.018f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.640f, 0.10f, 0f, 0.590f, 0.352f, 0.05f, 0.30f, 0.375f, 0.1f, -0.5f, 0.375f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.94f, 0.37f), new Vector2(1.90f, 0.67f), new Vector2(1.76f, 0.92f), new Vector2(1.02f, 1.07f), new Vector2(0.40f, 1.44f), new Vector2(0.00f, 1.49f), new Vector2(-1.17f, 1.41f), new Vector2(-1.57f, 0.97f), new Vector2(-1.68f, 0.67f), new Vector2(-1.72f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.83f, 0.14f, -1.74f), new Vector3(0.83f, 1.50f, 1.96f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.77f, 0.60f, 0.76f) }, { "Door_FR", new Vector3(0.77f, 0.60f, 0.76f) }, { "Hatch", new Vector3(0f, 1.41f, -1.10f) }, { "Bonnet", new Vector3(0f, 1.05f, 1.08f) },
            };
            public override Vector3 Eye => new Vector3(-0.345f, 1.215f, -0.19f);
            static readonly Vector2 Main = new Vector2(0.572f, 0.782f), Small = new Vector2(0.560f, 0.603f);
            public override Vector3 HeadLamp => new Vector3(Main.x, Main.y, 1.79f);
            public override Vector3 TailLamp => new Vector3(0.64f, 0.79f, -1.60f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.510f, 0.278f, -1.715f), new Vector3(-0.415f, 0.278f, -1.725f), new Vector3(0.415f, 0.278f, -1.725f), new Vector3(0.510f, 0.278f, -1.715f) };

            const float Stripe = 0.262f;
            protected override void Cuts()
            {
                KWaist = lod == 0 ? 0.055f : 0.090f; Arches(); if (lod == 1) Mark(p => p.z < -1.0f ? p.y - 0.985f : 0.2f); if (lod == 0) Mark(Sym(p => p.x < 0.5f || p.z < -0.85f || p.z > 1.60f ? 0.05f : p.y - Line[p.z] - 0.005f));
                ClearLamp(Round(Main, 0.096f), TRIM, 0.080f, "headlamp"); ClearLamp(Round(Small, 0.054f), TRIM, 0.050f, "lowlamp");
                Area(FrontLine(Intake, 1.5f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.050f)); Area(FrontLine(Vent, 1.5f), UNDER, 0.002f, null, Paint, "vent", 0.014f, UNDER, new Vector3(0, 0, -0.040f));
                Pane(FrontLine(Screen, 0.1f), 0.018f, "screen", UNDER);
                Pane(RearLine(HatchGlass, -0.95f), 0.020f, "hatchglass", TRIM);
                var ring = RearLine(Ring, -1.3f); Area(lod == 2 ? ring : p => Mathf.Max(ring(p), -Middle.D(Mathf.Abs(p.x), p.y)), TAIL, 0.003f, Inset(-0.006f), Paint, "lamp", 0.018f, TRIM);
                if (lod < 2) { Area(RearLine(Low, -1.3f), REV, 0.003f, Inset(0.001f), Paint, "low", 0.014f, TRIM); Area(Sym(p => 0.612f - p.x), IND, 0f, null, Tag("low"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.4f), UNDER, 0.002f, null, Paint, "diffuser", 0.012f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.325f - 0.02f * p.z * p.z, Mathf.Max(Mathf.Abs(p.z) - 0.795f, 0.5f - p.x))); if (lod < 2) Area(skirt, PAINT, 0.002f, Plate(skirt, 0.011f), Paint, "skirt", 0.016f);
                if (lod == 0) Area(Sym(p => Mathf.Max(Mathf.Abs(p.y - Stripe) - 0.016f, Mathf.Max(Mathf.Abs(p.z) - 0.735f, 0.5f - p.x))), ACCENT, 0f, null, Tag("skirt"), "stripe");
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.18f * p.x * p.x - 1.050f) - 0.015f, Mathf.Max(p.x - 0.59f, 0.9f - p.y))), UNDER, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.690f, 1.44f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.560f, p.z + 1.40f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.085f)), "Hatch", "lamp", "low", "amber", "diffuser");
                // the bonnet closes on the crease
                Bonnet(p => Mathf.Max(Line[p.z] + 0.006f - p.y, Mathf.Max(1.080f - p.z - 0.18f * p.x * p.x, p.x - 0.80f)));
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("accentwhite", () => GenAssets.Lit("Car_AccentWhite", new Color(0.86f, 0.86f, 0.85f), TextureGen.PaintDetail(), 3f, 0f, 0.8f, 0.1f)); }
            protected override float InnerDeep => 0.030f;
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                if (lod < 2) { Reflector(Main, 0.074f, 0.022f); Reflector(Small, 0.040f, 0.016f, 0.024f); }
                { var h = Hit(new Vector3(0, 0.742f, 2.9f), Vector3.back); Badge("Body", h, Vector3.Slerp(Vector3.forward, Out(h), 0.7f), new Vector2(0.082f, 0.094f), 0.32f, Vector3.up, 0.004f); }
                { var h = Hit(new Vector3(0, 0.900f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.070f, 0.080f), 0.32f, Vector3.up); }
                // chrome bars beside the badge
                if (lod < 2) foreach (int sd in new[] { -1, 1 }) { int n = lod == 0 ? 12 : 5; var l = new List<Vector3>(); for (int k = 0; k <= n; k++) l.Add(Hit(new Vector3(sd * Lerp(0.062f, 0.300f, k / (float)n), 0.740f, 2.9f), Vector3.back) + Vector3.forward * 0.002f); In("Body").Tube(CHROME, l, 0.0075f, lod == 0 ? 10 : 4, 1, CLEAN); }
                else EndStrip(CHROME, 0.016f, true, true, (0.060f, 0.740f), (0.300f, 0.740f));
                if (lod == 0) foreach (float y in new[] { 0.348f, 0.412f }) { var l = new List<Vector3>(); for (int k = -8; k <= 8; k++) { float x = k / 8f * Mathf.Lerp(0.415f, 0.448f, (y - 0.3f) / 0.15f); l.Add(Hit(new Vector3(x, y, 2.9f), Vector3.back) + Vector3.back * 0.022f); } Slat("Body", UNDER, l, 0.012f, 0.024f, Vector3.forward); }
                // fins of the diffuser
                if (lod < 2) foreach (float x in new[] { -0.27f, -0.09f, 0.09f, 0.27f }) Pad("Body", UNDER, new Vector3(x, 0.285f, -1.685f), new Vector3(0.012f, 0.105f, 0.090f), 0.2f, null, 10, 6);
                NumberPlate(0.775f, 0.40f, 0.112f, 0.006f, "Hatch");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.48f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(1.00f, -1.50f, 0.022f, q => q.group != "Bonnet" && q.tag != "spoiler" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, CHROME, "F", 0.022f); DoorMirrors(new Vector2(0.640f, 1.040f), new Vector3(0.180f, 0.125f, 0.105f), ACCENT, 0.026f, 0.70f);
                Tailpipes(0.036f); WiperPair(1.090f, 1.00f, (0.02f, 0.56f, 0.10f), (-0.52f, -0.02f, -0.42f));
                if (lod == 2) { stripOut = 0.022f; SideStrip(TRIM, 0.105f, (-0.420f, 1.02f), (-0.406f, 1.14f), (-0.392f, 1.26f), (-0.378f, 1.37f)); stripOut = 0.008f; EndStrip(PAINT, 0.140f, false, true, (0.600f, 0.790f), (0.681f, 0.790f)); }
                if (lod > 0) { stripOut = lod == 1 ? 0.013f : 0.008f; SideStrip(ACCENT, 0.034f, (-0.735f, Stripe), (-0.37f, Stripe), (0f, Stripe), (0.37f, Stripe), (0.735f, Stripe)); stripOut = 0.008f; }
                RoofSpoiler(-0.98f, -1.350f, 1.398f, 0.490f, 0.040f);
                var cabin = Here();
                if (lod == 0) StandardCabin(new CabinPlan { stitch = ACCENT, pedal = CHROME, panel = true, boost = true, dials = 1, tall = 1.12f, floor = 0.285f, seatX = 0.345f, seatY = 0.125f, seatZ = 0.03f, half = 0.705f, dashTop = 0.995f, dashFront = 0.47f, dashBack = 0.80f, bulkhead = 0.90f, scuttle = 1.060f, sill = 1.008f, doorFront = 0.75f, doorBack = -0.39f, roof = 1.425f, headerZ = 0.27f, benchZ = -0.72f, benchY = 0.27f, shelfY = 0.97f, shelfBack = -1.36f, archZ = -1.15f, benchHalf = 0.56f, spokes = new[] { 8f, 172f, 270f } });
                else CabinFar(0.95f, 0.345f, 1.05f, -0.28f, 0.82f, -1.34f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // seventeen-inch alloy: five broad spokes to the edge
            static readonly Outline Window = new Outline(0.066f, -0.014f, 0.010f, 0.186f, -0.090f, 0.016f, 0.207f, 0f, 0.20f, 0.186f, 0.090f, 0.016f, 0.066f, 0.014f, 0.010f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.74f - 0.022f * Field.Step(0.030f, 0.110f, r) + 0.012f * Field.Step(0.150f, 0.200f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.140f, 0.028f, 0.008f, WDARK, 0.009f, true);
        }
    }
}
