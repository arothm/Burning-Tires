using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D07: a wide five-door hatchback: arches swollen far out of the doors, vents behind the front
        // wheels, white lines that run from the lamps down into the bumper, a grey blade across the
        // intake, very thin tail lamps that all but meet at the badge, one wide exhaust in the middle.
        sealed class CarD07 : Coach
        {
            public CarD07(CarSpec s) : base(s)
            {
                Top = new Cv(2.22f, 0.725f, 2.12f, 0.800f, 1.96f, 0.863f, 1.6f, 0.930f, 1.3f, 0.978f, 1.0f, 1.016f, 0.7f, 1.002f, 0.4f, 0.984f, 0f, 0.986f, -0.8f, 1.003f, -1.3f, 1.014f, -1.8f, 1.014f, -2.05f, 1.004f);
                Roof = new Cv(0.55f, 1.305f, 0.30f, 1.412f, 0.12f, 1.432f, -0.05f, 1.4365f, -0.5f, 1.424f, -1.0f, 1.395f, -1.35f, 1.364f, -1.49f, 1.350f, -1.75f, 1.320f);
                Under = new Cv(2.25f, 0.205f, 1.75f, 0.158f, 1.2f, 0.142f, 0f, 0.140f, -1.2f, 0.142f, -1.7f, 0.190f, -2.10f, 0.245f);
                Plan = new Cv(2.25f, 0.800f, 1.85f, 0.866f, 1.335f, 0.878f, 0.75f, 0.864f, 0f, 0.862f, -0.6f, 0.868f, -1.335f, 0.888f, -1.7f, 0.866f, -2.10f, 0.800f);
                Front = new Cv(0.18f, 2.240f, 0.29f, 2.269f, 0.45f, 2.262f, 0.66f, 2.226f, 0.76f, 2.150f, 0.86f, 2.030f, 0.96f, 1.86f);
                Rear = new Cv(0.20f, 2.066f, 0.34f, 2.101f, 0.50f, 2.085f, 0.65f, 2.063f, 0.80f, 1.998f, 0.98f, 1.884f, 1.15f, 1.720f, 1.35f, 1.494f, 1.5f, 1.34f);
                GlassFoot = new Cv(1.0f, 0.745f, 0.4f, 0.770f, -0.3f, 0.774f, -1.0f, 0.756f, -1.5f, 0.718f, -1.9f, 0.660f); Waist = 0.985f; GlassLean = 0.34f; GlassBulge = 0.014f;
                LineY = 0.62f; UpBow = 0.42f; LowBow = 0.14f; ArchSwell = 0.054f; SwellWide = 0.19f; ArchR = 0.371f; NoseBow = 0.20f; TailBow = 0.16f; RoofCrown = 0.072f; BonnetCrown = 0.045f;
                KTop = 0.060f; KNose = 0.065f; KCorner = 0.19f; KTail = 0.045f; KTailCorner = 0.15f; KRoof = 0.075f; KPillar = 0.060f; KScreen = 0.05f; KWaist = 0.040f; KUnder = 0.045f;
                ScreenLow = new Vector2(1.0f, 1.019f); ScreenHigh = new Vector2(0.305f, 1.415f); ScreenBow = 0.17f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (52300, 20000, 3850);

            // the shoulder rises to the back
            static readonly Cv Line = new Cv(1.8f, 0.838f, 1.2f, 0.862f, 0f, 0.894f, -1.0f, 0.926f, -2.0f, 0.950f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.4f || y > 1.05f) return d;
                float u = y - Line[z], w = (1f - Field.Step(1.35f, 1.75f, z)) * Field.Step(-1.90f, -1.60f, z);
                d += 0.013f * w * (lod == 0 ? Field.Step(-0.003f, 0.012f, u) : Field.Step(-0.013f, 0.032f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.080f) * (1f - Field.Step(0.050f, 0.110f, u));
                return d + 0.012f * Field.Bell(y - 0.470f, 0.080f) * (1f - Field.Step(0.45f, 0.80f, Mathf.Abs(z + 0.02f)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline FrontGlass = new Outline(0.785f, 1.014f, 0.015f, 0.325f, 1.306f, 0.05f, 0.160f, 1.340f, 0.12f, -0.245f, 1.344f, 0.016f, -0.280f, 1.018f, 0.016f);
            static readonly Outline RearGlass = new Outline(-0.365f, 1.022f, 0.016f, -0.330f, 1.344f, 0.016f, -0.800f, 1.318f, 0.14f, -1.085f, 1.180f, 0.06f, -1.165f, 1.080f, 0.04f, -1.020f, 1.042f, 0.06f);
            static readonly Outline Pillar = new Outline(-0.268f, 1.006f, 0f, -0.377f, 1.006f, 0f, -0.342f, 1.356f, 0f, -0.233f, 1.356f, 0f);
            static readonly Outline Door = new Outline(0.820f, 0.305f, 0.05f, 0.868f, 0.65f, 0.4f, 0.835f, 0.996f, 0.03f, 0.340f, 1.328f, 0.06f, 0.160f, 1.362f, 0.12f, -0.270f, 1.366f, 0.015f, -0.322f, 1.005f, 0.3f, -0.332f, 0.75f, 0.3f, -0.322f, 0.305f, 0.05f);
            static readonly Outline DoorR = new Outline(-0.322f, 0.305f, 0.05f, -0.332f, 0.75f, 0.3f, -0.322f, 1.005f, 0.3f, -0.270f, 1.366f, 0.015f, -0.805f, 1.340f, 0.14f, -1.105f, 1.193f, 0.06f, -1.215f, 1.050f, 0.10f, -1.222f, 0.860f, 0.08f, -1.030f, 0.690f, 0.16f, -0.890f, 0.440f, 0.14f, -0.850f, 0.305f, 0.05f);
            static readonly Outline Handle = new Outline(-0.105f, 0.814f, 0.020f, -0.105f, 0.860f, 0.020f, -0.283f, 0.865f, 0.020f, -0.283f, 0.819f, 0.020f), HandleR = new Outline(-0.975f, 0.842f, 0.020f, -0.975f, 0.888f, 0.020f, -1.153f, 0.893f, 0.020f, -1.153f, 0.847f, 0.020f);
            static readonly Outline Fuel = new Outline(-1.420f, 0.778f, 0.035f, -1.560f, 0.778f, 0.035f, -1.560f, 0.898f, 0.035f, -1.420f, 0.894f, 0.035f);
            static readonly Outline Vent = new Outline(0.962f, 0.430f, 0.010f, 0.912f, 0.420f, 0.012f, 0.922f, 0.620f, 0.10f, 1.010f, 0.755f, 0.012f, 1.075f, 0.752f, 0.012f, 0.985f, 0.610f, 0.10f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Grille = new Outline(-0.5f, 0.650f, 0f, 0.480f, 0.656f, 0.012f, 0.505f, 0.712f, 0.014f, -0.5f, 0.722f, 0f);
            static readonly Outline Intake = new Outline(-0.5f, 0.262f, 0f, 0.500f, 0.262f, 0.030f, 0.548f, 0.400f, 0.05f, 0.480f, 0.545f, 0.035f, -0.5f, 0.560f, 0f);
            static readonly Outline Pocket = new Outline(0.600f, 0.280f, 0.020f, 0.752f, 0.292f, 0.024f, 0.770f, 0.420f, 0.024f, 0.628f, 0.420f, 0.024f);
            static readonly Outline Lamp = new Outline(0.532f, 0.660f, 0.012f, 0.800f, 0.672f, 0.05f, 0.98f, 0.745f, 0f, 0.98f, 0.880f, 0f, 0.800f, 0.808f, 0.08f, 0.560f, 0.734f, 0.020f), LampSide = new Outline(2.45f, 0.50f, 0f, 2.45f, 1.0f, 0f, 1.600f, 0.862f, 0.012f, 1.740f, 0.755f, 0.05f, 2.010f, 0.60f, 0f);
            static readonly Outline Foot = new Outline(-0.5f, 0.10f, 0f, 0.98f, 0.10f, 0f, 0.98f, 0.222f, 0f, -0.5f, 0.222f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 1.040f, 0f, 0.36f, 1.034f, 1f, 0.716f, 1.008f, 0.030f, 0.606f, 1.345f, 0.045f, 0.30f, 1.372f, 1f, -0.5f, 1.377f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 1.052f, 0f, 0.590f, 1.066f, 0.05f, 0.556f, 1.290f, 0.05f, -0.5f, 1.306f, 0f);
            static readonly Outline Tails = new Outline(0.088f, 0.862f, 0.012f, 0.560f, 0.842f, 0.20f, 1.0f, 0.830f, 0f, 1.0f, 0.950f, 0f, 0.640f, 0.932f, 0.10f, 0.420f, 0.896f, 0.10f, 0.088f, 0.892f, 0.012f), TailSide = new Outline(-2.35f, 0.70f, 0f, -1.830f, 0.78f, 0f, -1.640f, 0.895f, 0.025f, -1.720f, 0.960f, 0.03f, -2.35f, 1.02f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.590f, 0f, 0.480f, 0.590f, 0.05f, 0.575f, 0.710f, 0.08f, 0.625f, 0.940f, 0.10f, 0.690f, 1.060f, 0.06f, 0.620f, 1.340f, 0.1f, 0.590f, 1.52f, 0f, -0.5f, 1.52f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.780f, 0.10f, 0f, 0.690f, 0.395f, 0.05f, 0.44f, 0.462f, 0.08f, -0.5f, 0.462f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.27f, 0.29f), new Vector2(2.22f, 0.66f), new Vector2(1.96f, 0.86f), new Vector2(1.00f, 1.02f), new Vector2(0.30f, 1.41f), new Vector2(-0.05f, 1.44f), new Vector2(-1.49f, 1.35f), new Vector2(-1.88f, 0.98f), new Vector2(-2.06f, 0.65f), new Vector2(-2.10f, 0.34f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.96f, 0.12f, -2.12f), new Vector3(0.96f, 1.45f, 2.29f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.86f, 0.60f, 0.83f) }, { "Door_FR", new Vector3(0.86f, 0.60f, 0.83f) }, { "Door_RL", new Vector3(-0.86f, 0.60f, -0.33f) }, { "Door_RR", new Vector3(0.86f, 0.60f, -0.33f) },
                { "Hatch", new Vector3(0f, 1.36f, -1.36f) }, { "Bonnet", new Vector3(0f, 1.00f, 1.07f) },
            };
            public override Vector3 Eye => new Vector3(-0.37f, 1.155f, -0.18f);
            public override Vector3 HeadLamp => new Vector3(0.69f, 0.722f, 2.08f);
            public override Vector3 TailLamp => new Vector3(0.62f, 0.888f, -1.90f);
            public override Vector3[] Exhausts => new[] { new Vector3(0f, 0.300f, -2.112f) };

            protected override void Cuts()
            {
                KWaist = lod == 0 ? 0.040f : 0.075f; Arches(); if (lod == 1) Mark(p => p.z < -1.10f ? p.y - 0.985f : 0.2f); if (lod == 0) Mark(Sym(p => p.x < 0.6f || p.z > 1.7f || p.z < -1.8f ? 0.05f : p.y - Line[p.z] - 0.004f));
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.82f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.815f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.8f), DARK, 0.002f, null, Paint, "grille", 0.010f, TRIM, new Vector3(0, 0, -0.030f)); Area(FrontLine(Intake, 1.75f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.060f));
                Area(FrontLine(Pocket, 1.75f), UNDER, 0.002f, null, Paint, "pocket", 0.012f, UNDER, new Vector3(0, 0, -0.022f)); Area(FrontLine(Foot, 1.78f), UNDER, 0.001f, null, Paint, "foot", 0.008f);
                Pane(FrontLine(Screen, 0.1f), 0.018f, "screen", UNDER); Pane(RearLine(HatchGlass, -1.38f), 0.022f, "hatchglass", TRIM);
                Area(CornerLine(Tails, TailSide), TAIL, 0.003f, Inset(0.001f), Paint, "lamp", 0.014f, TRIM);
                if (lod < 2) { Area(Sym(p => Mathf.Max(p.y - 0.872f, Mathf.Max(p.x - 0.700f, 0.640f - p.x))), REV, 0f, null, Tag("lamp"), "white", 0.005f, TRIM); Area(Sym(p => Mathf.Max(p.y - 0.872f, 0.700f - p.x)), IND, 0f, null, Tag("lamp"), "amber", 0.005f, TRIM); }
                SidePanes(new[] { FrontGlass, RearGlass }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.72f), UNDER, 0.002f, null, Paint, "diffuser", 0.012f);
                Area(SideLine(Vent, 0.5f), DARK, 0.001f, null, Paint, "vent", 0.010f, UNDER, new Vector3(-0.055f, 0, 0));
                var skirt = Sym(p => Mathf.Max(p.y - 0.252f - 0.012f * p.z * p.z, Mathf.Max(Mathf.Abs(p.z) - 0.925f, 0.5f - p.x))); if (lod < 2) Area(skirt, UNDER, 0.002f, Plate(skirt, 0.014f), Paint, "skirt", 0.018f); else Area(skirt, UNDER, 0f, null, Paint, "skirt");
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.17f * p.x * p.x - 1.038f) - (lod == 0 ? 0.015f : 0.022f), Mathf.Max(p.x - 0.67f, 0.9f - p.y))), UNDER, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.640f, 1.70f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.740f, p.z + 1.70f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) { Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); Area(SideLine(HandleR, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                FuelFlap(Fuel, 1); DoorPair(Door); DoorPair(DoorR, "R");
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.355f)), "Hatch", "white", "amber", "diffuser"); // the lamps are cut along the hatch's edge
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.745f, 0.640f, (p.z - 1.0f) / 1.05f), Mathf.Max(1.068f - p.z - 0.17f * p.x * p.x, 0.748f - p.y)));
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[INTERIOR] = Shared("suededark", () => GenAssets.Lit("Car_SuedeDark", new Color(0.135f, 0.135f, 0.142f), TextureGen.Fabric(), 11f, 0f, 0.28f, 0.45f));
                m[ACCENT] = Shared("trimgrey", () => GenAssets.Lit("Car_TrimSatinGrey", new Color(0.30f, 0.31f, 0.325f), TextureGen.PaintDetail(), 3f, 0.55f, 0.62f, 0.15f)); // the blade across the intake
                m[CLOTH] = Shared("accentred", () => GenAssets.Lit("Car_AccentRed", new Color(0.72f, 0.025f, 0.03f), TextureGen.PaintDetail(), 3f, 0f, 0.8f, 0.1f)); // stitching and the wheel's centre mark
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();
            public override Material WheelAccent => Shared("accentred", () => GenAssets.Lit("Car_AccentRed", new Color(0.72f, 0.025f, 0.03f), TextureGen.PaintDetail(), 3f, 0f, 0.8f, 0.1f));

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                var lit = new Vector2(0.5f, 0.5f);
                if (lod < 2) { Reflector(new Vector2(0.625f, 0.704f), 0.026f, 0.015f, 0.022f); Reflector(new Vector2(0.700f, 0.722f), 0.028f, 0.015f, 0.024f); }
                // the daytime light: a C from the lamp's lower edge down the bumper and back inwards
                foreach (int sd in new[] { -1, 1 })
                {
                    var c = new[] { new Vector2(0.700f, 0.655f), new Vector2(0.778f, 0.652f), new Vector2(0.812f, 0.615f), new Vector2(0.806f, 0.545f), new Vector2(0.775f, 0.490f), new Vector2(0.715f, 0.468f), new Vector2(0.640f, 0.462f) };
                    int n = lod == 0 ? 28 : lod == 1 ? 12 : 4; var l = new List<Vector3>(); for (int k = 0; k <= n; k++) { float t = k / (float)n * (c.Length - 1); int i = Mathf.Min(c.Length - 2, (int)t); t -= i; Vector2 a = c[Mathf.Max(0, i - 1)], b = c[i], e = c[i + 1], g = c[Mathf.Min(c.Length - 1, i + 2)]; var p = 0.5f * (2f * b + (e - a) * t + (2f * a - 5f * b + 4f * e - g) * t * t + (3f * b - a - 3f * e + g) * t * t * t); l.Add(On(sd * p.x, p.y, 0.001f)); }
                    if (lod < 2) In("Body").Tube(TRIM, l.ConvertAll(p => p - Vector3.forward * 0.0045f), 0.0125f, lod == 0 ? 8 : 4, 1); In("Body").Tube(HEAD, l.ConvertAll(p => p + Vector3.forward * 0.005f), lod == 2 ? 0.011f : 0.0085f, lod == 0 ? 8 : lod == 1 ? 4 : 3, 1, lit);
                }
                // lower lights: lit blocks set like a chequered flag
                foreach (int sd in new[] { -1, 1 })
                    if (lod < 2) { for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) if ((i + j) % 2 == 0) { float y = 0.316f + j * 0.034f, x = 0.632f + i * 0.034f + (y - 0.316f) * 0.10f; var h = On(sd * x, y, 0.012f); Pad("Body", HEAD, h, new Vector3(0.030f, 0.030f, 0.014f), 0.15f, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(On(sd * x, y, 0f)), 0.8f)), lod == 0 ? 6 : 4, 4); } }
                    else { var h = On(sd * 0.690f, 0.350f, 0.004f); Pad("Body", HEAD, h, new Vector3(0.100f, 0.080f, 0.014f), 0.15f, Quaternion.LookRotation(Out(On(sd * 0.690f, 0.350f, 0f))), 4, 4); }
                // the blade across the intake, bent up at its ends; two dark bars behind it
                { var l = new List<Vector3>(); int n = lod == 0 ? 14 : lod == 1 ? 6 : 3; for (int k = -n; k <= n; k++) { float a = k / (float)n, x = a * 0.560f; l.Add(On(x, 0.345f + 0.050f * Mathf.Pow(Mathf.Abs(a), 4f), -0.004f)); } Slat("Body", ACCENT, l, 0.012f, 0.034f, Vector3.forward); }
                if (lod < 2) foreach (float y in new[] { 0.440f, 0.495f }) { var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * 0.505f, y, 0.036f)); Slat("Body", UNDER, l, 0.008f, 0.020f, Vector3.forward); }
                { var h = Hit(Whole, new Vector3(0, 0.690f, 2.9f), Vector3.back); Badge("Body", h + Vector3.forward * 0.002f, Vector3.Slerp(Vector3.forward, Out(h), 0.6f), new Vector2(0.092f, 0.112f), 0.45f, Vector3.up); } { var h = Hit(new Vector3(0, 0.877f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.082f, 0.098f), 0.45f, Vector3.up); }
                Lip(0.225f, 0.760f, true, 0.022f, 0.020f, UNDER);
                NumberPlate(0.700f, 0.40f, 0.112f, 0.006f, "Hatch");
                if (lod < 2) foreach (float x in new[] { -0.40f, -0.21f, 0.21f, 0.40f }) Pad("Body", UNDER, new Vector3(x, 0.310f, -2.060f), new Vector3(0.012f, 0.150f, 0.100f), 0.2f, null, 10, 6);
                // one wide exhaust: a flattened tube, open at the back
                {
                    var mb = In("Body"); int n = lod == 0 ? 36 : lod == 1 ? 14 : 8; Vector3 P(float a, float k, float z) { float cx = Mathf.Cos(a), sy = Mathf.Sin(a); return new Vector3(Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.55f) * (0.098f - k), 0.300f + Mathf.Sign(sy) * Mathf.Pow(Mathf.Abs(sy), 0.70f) * (0.043f - k), z); }
                    void Ring(int sub, bool inside, params (float k, float z)[] prof) { var g = new Vector3[prof.Length, n]; var uv = new Vector2[prof.Length, n]; for (int i = 0; i < prof.Length; i++) for (int k = 0; k < n; k++) { g[i, k] = P(k / (float)n * Mathf.PI * 2f, prof[i].k, prof[i].z); uv[i, k] = new Vector2(g[i, k].x, g[i, k].z); } int s = mb.v.Count; mb.Grid(sub, g, uv, true); float o = 0f; for (int i = s; i < mb.v.Count; i++) o += mb.n[i].x * mb.v[i].x; if (o < 0f != inside) mb.FlipFrom(s, sub); }
                    Ring(CHROME, false, (0f, -1.93f), (0f, -2.106f), (0.0015f, -2.112f), (0.004f, -2.112f)); Ring(UNDER, true, (0.004f, -2.112f), (0.006f, -2.108f), (0.006f, -1.98f));
                    int first = mb.v.Count; for (int k = 0; k < n; k++) mb.Add(P(k / (float)n * Mathf.PI * 2f, 0.006f, -1.985f), Vector3.back, Vector2.zero); for (int k = 1; k < n - 1; k++) mb.TriN(DARK, first, first + k, first + k + 1);
                }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.57f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.990f, -1.80f, 0.022f, q => q.group != "Bonnet" && q.tag != "spoiler" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, PAINT, "F", 0.026f); Handles(HandleR, PAINT, "R", 0.026f); DoorMirrors(new Vector2(0.655f, 1.018f), new Vector3(0.190f, 0.130f, 0.105f), TRIM, 0.028f, 0.60f);
                WiperPair(1.040f, 0.98f, (0.02f, 0.62f, 0.10f), (-0.58f, -0.02f, -0.46f));
                if (lod == 2) { stripOut = 0.018f; SideStrip(TRIM, 0.090f, (-0.322f, 1.016f), (-0.305f, 1.180f), (-0.288f, 1.343f)); stripOut = 0.008f; }
                RoofSpoiler(-1.22f, -1.655f, 1.334f, 0.575f, 0.046f);
                var cabin = Here();
                if (lod == 0)
                {
                    StandardCabin(new CabinPlan { stitch = CLOTH, pedal = CHROME, floor = 0.255f, seatX = 0.370f, seatY = 0.105f, seatZ = 0.00f, half = 0.790f, tall = 1.12f, dashTop = 0.950f, dashFront = 0.44f, dashBack = 0.82f, bulkhead = 0.93f, scuttle = 1.005f, sill = 0.955f, doorFront = 0.80f, doorBack = -0.31f, roof = 1.385f, headerZ = 0.18f, benchZ = -0.80f, benchY = 0.27f, shelfY = 0.965f, shelfBack = -1.70f, archZ = -1.36f, benchHalf = 0.62f, rearBack = -0.91f, rearSill = 0.960f, spokes = new[] { 0f, 180f, 270f }, winder = false, digital = true });
                    var mb = In("Body"); var sq = Quaternion.Euler(-10f, 0, 0); var at = new Vector3(0, 0.915f, 0.415f); RoundBox(mb, TRIM, at, new Vector3(0.160f, 0.250f, 0.018f), sq, 0.12f, 20, 6); RoundBox(mb, DARK, at + sq * Vector3.back * 0.006f, new Vector3(0.144f, 0.234f, 0.010f), sq, 0.08f, 20, 6); // the tall screen
                    var wq = Quaternion.Euler(-27f, 0, 0); RoundBox(mb, CLOTH, new Vector3(-0.370f, 0.865f, 0.275f) + wq * new Vector3(0, 0.185f, -0.001f), new Vector3(0.022f, 0.030f, 0.031f), wq, 0.4f, 12, 8); // the mark at the top of the wheel
                }
                else CabinFar(0.93f, 0.370f, 1.03f, -0.33f, 0.80f, -1.68f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // nineteen-inch alloy: ten thin spokes and a red line round the lip
            static readonly Outline Window = new Outline(0.054f, -0.006f, 0.005f, 0.216f, -0.0575f, 0.012f, 0.222f, 0f, 0.22f, 0.216f, 0.0575f, 0.012f, 0.054f, 0.006f, 0.005f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 10, (r, w, r1) => w * 0.76f - 0.030f * Field.Step(0.030f, 0.130f, r) + 0.016f * Field.Step(0.170f, 0.224f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.172f, 0.030f, 0.008f, WDARK, 0.0125f, true);
        }
    }
}
