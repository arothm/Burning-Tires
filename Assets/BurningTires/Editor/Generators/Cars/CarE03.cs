using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E03: a small two-seat roadster, all soft curves: sides that bow outwards, round ends, an oval
        // mouth, lamps under lids in the bonnet, a waist that dips at the door, a soft top (raised and folded).
        sealed class CarE03 : Roadster
        {
            public CarE03(CarSpec s) : base(s)
            {
                Top = new Cv(1.95f, 0.575f, 1.80f, 0.642f, 1.64f, 0.692f, 1.2f, 0.775f, 0.8f, 0.836f, 0.45f, 0.877f, 0.2f, 0.868f, -0.2f, 0.850f, -0.6f, 0.855f, -1.0f, 0.863f, -1.3f, 0.849f, -1.6f, 0.826f, -1.81f, 0.803f, -1.95f, 0.772f);
                Roof = new Cv(0.1f, 1.172f, -0.03f, 1.212f, -0.15f, 1.232f, -0.27f, 1.2395f, -0.45f, 1.232f, -0.66f, 1.190f, -0.8f, 1.105f, -1.06f, 0.862f, -1.25f, 0.690f);
                Under = new Cv(1.95f, 0.245f, 1.5f, 0.175f, 1f, 0.158f, 0f, 0.153f, -1f, 0.158f, -1.5f, 0.195f, -2.0f, 0.262f);
                Plan = new Cv(1.95f, 0.735f, 1.6f, 0.792f, 1.15f, 0.820f, 0.6f, 0.823f, 0f, 0.825f, -0.5f, 0.827f, -1.1f, 0.8275f, -1.5f, 0.814f, -1.9f, 0.765f);
                Front = new Cv(0.20f, 1.915f, 0.31f, 1.958f, 0.42f, 1.955f, 0.56f, 1.903f, 0.66f, 1.80f); Rear = new Cv(0.22f, 1.990f, 0.35f, 2.027f, 0.43f, 2.018f, 0.52f, 2.013f, 0.60f, 2.005f, 0.68f, 1.990f, 0.78f, 1.925f, 0.85f, 1.85f);
                GlassFoot = new Cv(0.5f, 0.690f, 0f, 0.706f, -0.5f, 0.700f, -1.1f, 0.655f); Waist = 0.80f; GlassLean = 0.42f; GlassBulge = 0.012f;
                LineY = 0.56f; UpBow = 0.80f; NoseBow = 0.17f; TailBow = 0.13f; ArchSwell = 0.013f; ArchR = 0.331f; RoofCrown = 0.13f;
                KTop = 0.10f; KNose = 0.12f; KCorner = 0.30f; KTail = 0.10f; KTailCorner = 0.28f; KRoof = 0.09f; KPillar = 0.05f; KScreen = 0.05f; KWaist = 0.010f; KUnder = 0.06f;
                ScreenLow = new Vector2(0.45f, 0.880f); ScreenHigh = new Vector2(-0.03f, 1.212f); ScreenBow = 0.12f;
            }
            // flatter behind the doors, so the edge rises over the rear wheels
            protected override float Deck(float ax, float y, float z) { float s = (Top[z + 0.01f] - Top[z - 0.01f]) / 0.02f; return (y - Top[z] + Lerp(0.030f, 0.072f, Field.Step(-1.05f, -0.15f, z)) * Mathf.Pow(ax / 0.77f, 2.5f)) / Mathf.Sqrt(1f + s * s); }

            // side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.322f, 0.838f, 0.02f, -0.055f, 1.112f, 0.05f, -0.10f, 1.125f, 0.10f, -0.560f, 1.128f, 0.05f, -0.660f, 0.842f, 0.03f);
            static readonly Outline Door = new Outline(0.440f, 0.232f, 0.05f, 0.480f, 0.55f, 0.4f, 0.440f, 0.840f, 0.05f, 0.400f, 0.98f, 0f, -0.500f, 0.98f, 0f, -0.520f, 0.80f, 0.3f, -0.500f, 0.232f, 0.06f);
            static readonly Outline Fuel = new Outline(-1.245f, 0.655f, 0.025f, -1.375f, 0.655f, 0.025f, -1.375f, 0.765f, 0.025f, -1.245f, 0.765f, 0.025f);
            // front and rear view (|x|, y)
            static readonly Outline Mouth = new Outline(-0.5f, 0.345f, 0f, 0.180f, 0.348f, 0.22f, 0.338f, 0.412f, 0.045f, 0.322f, 0.482f, 0.034f, 0.16f, 0.470f, 0.5f, -0.5f, 0.466f, 0f);
            static readonly Outline Unit = new Outline(0.460f, 0.478f, 0.016f, 0.700f, 0.486f, 0.016f, 0.700f, 0.530f, 0.016f, 0.460f, 0.520f, 0.016f);
            static readonly Outline Screen = new Outline(-0.5f, 0.905f, 0f, 0.35f, 0.900f, 1f, 0.640f, 0.872f, 0.035f, 0.520f, 1.150f, 0.045f, 0.28f, 1.170f, 1f, -0.5f, 1.174f, 0f);
            static readonly Outline Plastic = new Outline(-0.5f, 0.918f, 0f, 0.430f, 0.918f, 0.05f, 0.380f, 1.095f, 0.05f, -0.5f, 1.105f, 0f);
            static readonly Outline Lamp = new Outline(0.395f, 0.580f, 0.055f, 0.752f, 0.580f, 0.055f, 0.752f, 0.692f, 0.055f, 0.395f, 0.692f, 0.055f);
            static readonly Outline Recess = new Outline(-0.5f, 0.462f, 0f, 0.290f, 0.462f, 0.03f, 0.270f, 0.596f, 0.03f, -0.5f, 0.596f, 0f);
            // seen from above (|x|, z)
            static readonly Outline Lid1 = new Outline(0.385f, 1.500f, 0.030f, 0.650f, 1.500f, 0.030f, 0.640f, 1.700f, 0.045f, 0.395f, 1.735f, 0.040f);
            static readonly Outline Hood = new Outline(-0.5f, 0.515f, 0f, 0.30f, 0.500f, 1f, 0.590f, 0.440f, 0.05f, 0.640f, 1.440f, 0.05f, 0.345f, 1.470f, 0.03f, 0.335f, 1.760f, 0.04f, -0.5f, 1.800f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.96f, 0.31f), new Vector2(1.90f, 0.56f), new Vector2(1.64f, 0.69f), new Vector2(0.45f, 0.88f), new Vector2(-0.03f, 1.21f), new Vector2(-0.27f, 1.24f), new Vector2(-0.66f, 1.19f), new Vector2(-1.06f, 0.86f), new Vector2(-1.81f, 0.79f), new Vector2(-1.97f, 0.68f), new Vector2(-2.01f, 0.35f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.85f, 0.14f, -2.02f), new Vector3(0.85f, 1.25f, 1.97f));
            static readonly Vector3 PopHinge = new Vector3(0.517f, 0.690f, 1.505f);
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.80f, 0.55f, 0.45f) }, { "Door_FR", new Vector3(0.80f, 0.55f, 0.45f) }, { "Boot", new Vector3(0f, 0.855f, -1.17f) }, { "Bonnet", new Vector3(0f, 0.86f, 0.52f) }, { "Pop_L", new Vector3(-0.517f, 0.690f, 1.505f) }, { "Pop_R", PopHinge },
            };
            public override float PopUp => -45f;
            public override Vector3 Eye => new Vector3(-0.34f, 1.05f, -0.30f);
            public override Vector3 HeadLamp => new Vector3(0.517f, 0.77f, 1.97f);
            public override Vector3 TailLamp => new Vector3(0.62f, 0.635f, -1.96f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.44f, 0.244f, -1.995f) };

            protected override void Cuts()
            {
                Arches();
                SoftTop(DoorGlass, Plastic, 0.045f);
                Pane(FrontLine(Screen, -0.3f), 0.014f, "screen", UNDER);
                Area(FrontLine(Mouth, 1.5f), UNDER, 0.001f, null, Paint, "mouth", 0.016f, UNDER, new Vector3(0, 0, -0.12f));
                if (lod < 2) Area(FrontLine(Unit, 1.5f), IND, 0.003f, Inset(0.001f), Paint, "unit", 0.012f, UNDER); if (lod < 2) Area(Sym(p => p.x - 0.565f), REV, 0f, null, Tag("unit"), "side", 0.006f, TRIM);
                Area(RearLine(Lamp, -1.55f), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.02f, UNDER); if (lod < 2) { Area(Sym(p => p.x - 0.585f), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.485f), REV, 0f, null, Tag("amber"), "clear", 0.006f, TRIM); }
                if (lod < 2) { var dip = RearLine(Recess, -1.5f); Area(dip, PAINT, 0f, Raised(dip, -0.013f, 0.022f), Paint, "recess"); }
                PopLids(Lid1, 0.45f);
                // the seams of the bumpers
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.556f, 1.46f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.553f, p.z + 1.46f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                FuelFlap(Fuel, -1); DoorPair(Door, "F", 0.004f, q => q.tag != "wframe" && q.tag != "screen" && q.tag != "glass");
                Lid(Sym(p => Field.Max(Mathf.Max(p.x - 0.60f - 0.05f * (p.z + 1.2f), 0.700f - p.y), p.z + 1.165f - 0.10f * p.x * p.x, 0.06f)), "Boot", "lamp", "amber", "clear", "wframe");
                Bonnet(p => Mathf.Max(Hood.D(p.x, p.z), 0.45f - p.y));
            }

            public override void Materials(Material[] m) { EightiesMaterials(m); m[CLOTH] = Shared("canvas", () => GenAssets.Lit("Car_Canvas", new Color(0.055f, 0.055f, 0.058f), TextureGen.Fabric(), 9f, 0f, 0.35f, 0.8f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                PopLamps(PopHinge, new Vector2(0.215f, 0.120f), 0.133f, 0.200f, 0.245f);
                Well(0.375f, 0.655f, 1.485f, 1.745f, 0.505f);
                NumberPlate(0.530f, 0.42f, 0.112f, -0.006f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.52f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 1) Lining(0.86f, -0.3f, 0.012f, q => q.tag == "wframe");
                if (lod == 0) { Lining(0.84f, -1.30f, 0.012f, q => q.tag == "canvas" || q.tag == "wframe" || q.tag == "screen"); }
                // the tiny upright finger pulls
                for (int sd = -1; sd <= 1; sd += 2) if (lod < 2) { var h = Hit(new Vector3(sd * 1.4f, 0.742f, -0.462f), Vector3.left * sd); var n = Out(h); Pad(sd < 0 ? "Door_FL" : "Door_FR", CHROME, h + n * 0.004f, new Vector3(0.014f, 0.062f, 0.018f), 0.5f, Quaternion.FromToRotation(Vector3.right * sd, n), 14, 8); }
                DoorMirrors(new Vector2(0.300f, 0.815f), new Vector3(0.150f, 0.098f, 0.085f), PAINT, 0.022f, 0.66f);
                Tailpipes(0.021f, new Vector3(0.36f, 0.275f, -1.72f), new Vector3(0.36f, 0.10f, 0.30f)); WiperPair(0.905f, 0.46f, (-0.56f, -0.06f, -0.10f), (0.0f, 0.50f, 0.42f));
                if (lod == 2) { EndStrip(IND, 0.044f, true, true, (0.570f, 0.504f), (0.630f, 0.506f), (0.695f, 0.508f)); EndStrip(REV, 0.044f, true, true, (0.465f, 0.500f), (0.570f, 0.504f)); }
                FoldedTop(1.22f, -0.78f, 0.885f);
                var cabin = Here(); if (lod == 0) { StandardCabin(new CabinPlan { floor = 0.20f, seatX = 0.345f, seatY = 0.02f, seatZ = -0.16f, half = 0.725f, dashTop = 0.815f, dashFront = 0.20f, dashBack = 0.46f, bulkhead = 0.50f, scuttle = 0.855f, sill = 0.800f, doorFront = 0.44f, doorBack = -0.49f, roof = 1.165f, headerZ = -0.09f, tall = 0.88f, bench = false, stack = true, knobR = 0.021f, wheelR = 0.182f, spokes = new[] { 0f, 180f, 270f }, shelfBack = -1.12f, vents = false, tunnel = 0.27f, lever = 0.06f }); Cockpit(0.725f, 0.20f, 0.79f, -0.60f, -1.12f); foreach (float x in new[] { -0.60f, -0.075f, 0.075f, 0.60f }) Eyeball(new Vector3(x, 0.740f, 0.194f), 0.036f); }
                else { CockpitFar(0.70f, 0.60f, 0.46f, -1.10f, 0.345f, -0.42f, 0.90f); } Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // fourteen-inch alloy with seven plain rounded spokes
            static readonly Outline Window = new Outline(0.060f, -0.006f, 0.006f, 0.144f, -0.0445f, 0.020f, 0.149f, 0f, 0.15f, 0.144f, 0.0445f, 0.020f, 0.060f, 0.006f, 0.006f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 7, (r, w, r1) => w * 0.70f - 0.020f * Field.Step(0.030f, 0.110f, r) + 0.004f * Field.Step(0.135f, 0.155f, r) + 0.006f * Field.Step(r1 - 0.010f, r1, r), 0.115f, 0.026f, 0.008f, RIM, 0.010f, true);
        }
    }
}
