using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // D06: a solid five-door hatchback: level shoulders with one straight crease, a grille wide at
        // the top and narrow below, upright corner intakes, red lines along the foot of the bumpers and
        // skirts, a deep roof spoiler with a triangular brake light in its middle, two large exhausts.
        sealed class CarD06 : Coach
        {
            public CarD06(CarSpec s) : base(s)
            {
                Top = new Cv(2.16f, 0.720f, 2.06f, 0.792f, 1.90f, 0.853f, 1.6f, 0.930f, 1.3f, 0.982f, 0.95f, 1.024f, 0.7f, 1.012f, 0.4f, 0.985f, 0f, 0.980f, -0.8f, 0.986f, -1.3f, 0.994f, -1.8f, 0.998f, -2.1f, 0.990f);
                Roof = new Cv(0.5f, 1.312f, 0.25f, 1.418f, 0.08f, 1.442f, -0.09f, 1.4485f, -0.5f, 1.440f, -1.0f, 1.416f, -1.4f, 1.386f, -1.57f, 1.371f, -1.8f, 1.345f);
                Under = new Cv(2.2f, 0.205f, 1.7f, 0.158f, 1.2f, 0.142f, 0f, 0.140f, -1.2f, 0.142f, -1.7f, 0.190f, -2.13f, 0.250f);
                Plan = new Cv(2.2f, 0.790f, 1.8f, 0.860f, 1.325f, 0.871f, 0.6f, 0.867f, 0f, 0.866f, -0.6f, 0.868f, -1.325f, 0.871f, -1.7f, 0.852f, -2.13f, 0.795f);
                Front = new Cv(0.18f, 2.180f, 0.29f, 2.209f, 0.45f, 2.203f, 0.65f, 2.166f, 0.76f, 2.090f, 0.86f, 1.970f, 0.96f, 1.80f);
                Rear = new Cv(0.20f, 2.095f, 0.35f, 2.132f, 0.50f, 2.118f, 0.65f, 2.094f, 0.80f, 2.045f, 0.98f, 1.964f, 1.15f, 1.800f, 1.37f, 1.575f, 1.5f, 1.44f);
                GlassFoot = new Cv(0.95f, 0.735f, 0.4f, 0.762f, -0.3f, 0.766f, -1.0f, 0.754f, -1.6f, 0.718f, -2.0f, 0.665f); Waist = 0.980f; GlassLean = 0.32f; GlassBulge = 0.014f;
                LineY = 0.62f; UpBow = 0.42f; LowBow = 0.14f; ArchSwell = 0.027f; SwellWide = 0.13f; ArchR = 0.367f; NoseBow = 0.18f; TailBow = 0.14f; RoofCrown = 0.070f; BonnetCrown = 0.042f;
                KTop = 0.060f; KNose = 0.070f; KCorner = 0.18f; KTail = 0.045f; KTailCorner = 0.14f; KRoof = 0.070f; KPillar = 0.060f; KScreen = 0.05f; KWaist = 0.040f; KUnder = 0.045f;
                ScreenLow = new Vector2(0.95f, 1.027f); ScreenHigh = new Vector2(0.255f, 1.423f); ScreenBow = 0.17f; ScreenBulge = 0.010f;
            }
            protected override (int near, int mid, int far) Crisp => (57000, 20500, 3900);

            // the shoulder crease, straight from the front wing to the tail lamp
            static readonly Cv Line = new Cv(1.8f, 0.838f, 1.2f, 0.862f, 0f, 0.888f, -1.2f, 0.908f, -2.0f, 0.918f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y < 0.5f || y > 1.05f) return d;
                float u = y - Line[z], w = (1f - Field.Step(1.35f, 1.75f, z)) * Field.Step(-1.95f, -1.70f, z);
                d += 0.013f * w * (lod == 0 ? Field.Step(-0.003f, 0.012f, u) : Field.Step(-0.013f, 0.032f, u)) * Mathf.Exp(-Mathf.Max(0f, u) / 0.080f) * (1f - Field.Step(0.050f, 0.110f, u));
                // a shallow hollow low in the doors that rises to the back
                float v = y - (0.485f - 0.035f * z); return d + 0.009f * Field.Bell(v, 0.075f) * (1f - Field.Step(0.55f, 0.85f, Mathf.Abs(z + 0.02f)));
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline FrontGlass = new Outline(0.735f, 1.008f, 0.015f, 0.285f, 1.312f, 0.05f, 0.130f, 1.348f, 0.12f, -0.265f, 1.356f, 0.016f, -0.300f, 1.012f, 0.016f);
            static readonly Outline RearGlass = new Outline(-0.385f, 1.014f, 0.016f, -0.350f, 1.356f, 0.016f, -0.860f, 1.334f, 0.14f, -1.135f, 1.205f, 0.06f, -1.225f, 1.062f, 0.05f, -1.080f, 1.030f, 0.06f);
            static readonly Outline Pillar = new Outline(-0.288f, 1.000f, 0f, -0.397f, 1.000f, 0f, -0.362f, 1.368f, 0f, -0.253f, 1.368f, 0f);
            static readonly Outline Door = new Outline(0.780f, 0.300f, 0.05f, 0.830f, 0.65f, 0.4f, 0.785f, 0.990f, 0.03f, 0.300f, 1.334f, 0.06f, 0.130f, 1.370f, 0.12f, -0.290f, 1.378f, 0.015f, -0.342f, 1.000f, 0.3f, -0.352f, 0.75f, 0.3f, -0.342f, 0.300f, 0.05f);
            static readonly Outline DoorR = new Outline(-0.342f, 0.300f, 0.05f, -0.352f, 0.75f, 0.3f, -0.342f, 1.000f, 0.3f, -0.290f, 1.378f, 0.015f, -0.865f, 1.356f, 0.14f, -1.155f, 1.218f, 0.06f, -1.272f, 1.040f, 0.10f, -1.262f, 0.830f, 0.08f, -1.050f, 0.665f, 0.16f, -0.908f, 0.430f, 0.14f, -0.870f, 0.300f, 0.05f);
            static readonly Outline Handle = new Outline(-0.130f, 0.812f, 0.020f, -0.130f, 0.858f, 0.020f, -0.308f, 0.862f, 0.020f, -0.308f, 0.816f, 0.020f), HandleR = new Outline(-1.030f, 0.828f, 0.020f, -1.030f, 0.874f, 0.020f, -1.208f, 0.878f, 0.020f, -1.208f, 0.832f, 0.020f);
            static readonly Outline Fuel = new Outline(-1.400f, 0.752f, 0.035f, -1.545f, 0.752f, 0.035f, -1.545f, 0.880f, 0.035f, -1.400f, 0.876f, 0.035f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Grille = new Outline(-0.5f, 0.302f, 0f, 0.340f, 0.302f, 0.030f, 0.405f, 0.440f, 0.10f, 0.535f, 0.612f, 0.020f, 0.500f, 0.660f, 0.020f, -0.5f, 0.672f, 0f);
            static readonly Outline Intake = new Outline(0.655f, 0.320f, 0.020f, 0.738f, 0.338f, 0.020f, 0.752f, 0.555f, 0.016f, 0.688f, 0.545f, 0.020f);
            static readonly Outline Lamp = new Outline(0.548f, 0.660f, 0.012f, 0.780f, 0.662f, 0.05f, 0.95f, 0.730f, 0f, 0.95f, 0.860f, 0f, 0.790f, 0.806f, 0.08f, 0.590f, 0.736f, 0.030f), LampSide = new Outline(2.40f, 0.50f, 0f, 2.40f, 1.0f, 0f, 1.560f, 0.850f, 0.012f, 1.700f, 0.745f, 0.05f, 1.960f, 0.60f, 0f);
            static readonly Outline Foot = new Outline(-0.5f, 0.10f, 0f, 0.95f, 0.10f, 0f, 0.95f, 0.232f, 0f, -0.5f, 0.232f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 1.054f, 0f, 0.36f, 1.048f, 1f, 0.708f, 1.020f, 0.030f, 0.606f, 1.352f, 0.045f, 0.30f, 1.378f, 1f, -0.5f, 1.383f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 1.036f, 0f, 0.600f, 1.046f, 0.05f, 0.565f, 1.300f, 0.05f, -0.5f, 1.318f, 0f);
            static readonly Outline Tails = new Outline(0.390f, 0.800f, 0.018f, 0.620f, 0.768f, 0.10f, 0.98f, 0.768f, 0f, 0.98f, 0.930f, 0f, 0.620f, 0.930f, 0.06f, 0.390f, 0.905f, 0.018f), TailSide = new Outline(-2.35f, 0.60f, 0f, -1.900f, 0.68f, 0f, -1.690f, 0.850f, 0.025f, -1.760f, 0.945f, 0.03f, -2.35f, 1.00f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.585f, 0f, 0.470f, 0.585f, 0.05f, 0.560f, 0.700f, 0.08f, 0.610f, 0.930f, 0.10f, 0.680f, 1.050f, 0.06f, 0.628f, 1.350f, 0.1f, 0.590f, 1.52f, 0f, -0.5f, 1.52f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.720f, 0.10f, 0f, 0.655f, 0.395f, 0.05f, 0.40f, 0.415f, 0.1f, -0.5f, 0.415f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.21f, 0.29f), new Vector2(2.16f, 0.65f), new Vector2(1.90f, 0.85f), new Vector2(0.95f, 1.03f), new Vector2(0.25f, 1.42f), new Vector2(-0.09f, 1.45f), new Vector2(-1.57f, 1.37f), new Vector2(-1.96f, 0.98f), new Vector2(-2.09f, 0.65f), new Vector2(-2.13f, 0.35f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.92f, 0.12f, -2.15f), new Vector3(0.92f, 1.47f, 2.23f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.86f, 0.60f, 0.79f) }, { "Door_FR", new Vector3(0.86f, 0.60f, 0.79f) }, { "Door_RL", new Vector3(-0.86f, 0.60f, -0.35f) }, { "Door_RR", new Vector3(0.86f, 0.60f, -0.35f) },
                { "Hatch", new Vector3(0f, 1.38f, -1.44f) }, { "BrakeLight", new Vector3(0f, 1.38f, -1.44f) }, { "Bonnet", new Vector3(0f, 1.01f, 1.02f) },
            };
            public override Vector3 Eye => new Vector3(-0.37f, 1.165f, -0.20f);
            public override Vector3 HeadLamp => new Vector3(0.70f, 0.715f, 2.02f);
            public override Vector3 TailLamp => new Vector3(0.66f, 0.855f, -1.97f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.505f, 0.302f, -2.140f), new Vector3(0.505f, 0.302f, -2.140f) };

            protected override void Cuts()
            {
                KWaist = lod == 0 ? 0.040f : 0.075f; Arches(); if (lod == 1) Mark(p => p.z < -1.15f ? p.y - 0.975f : 0.2f); if (lod == 0) Mark(Sym(p => p.x < 0.6f || p.z > 1.7f || p.z < -1.9f ? 0.05f : p.y - Line[p.z] - 0.004f));
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.050f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.80f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.785f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Grille, 1.7f), DARK, 0.002f, null, Paint, "grille", 0.016f, TRIM, new Vector3(0, 0, -0.050f)); Area(FrontLine(Intake, 1.7f), DARK, 0.002f, null, Paint, "intake", 0.014f, UNDER, new Vector3(0, 0, -0.045f)); Area(FrontLine(Foot, 1.72f), UNDER, 0.001f, null, Paint, "foot", 0.008f);
                Pane(FrontLine(Screen, 0.1f), 0.018f, "screen", UNDER); Pane(RearLine(HatchGlass, -1.45f), 0.022f, "hatchglass", TRIM);
                Area(CornerLine(Tails, TailSide), TAIL, 0.004f, Inset(0.001f), Paint, "lamp", 0.018f, TRIM);
                if (lod < 2) { Area(Sym(p => Mathf.Max(p.y - 0.838f, Mathf.Max(p.x - 0.600f, 0.430f - p.x))), REV, 0f, null, Tag("lamp"), "white", 0.006f, TRIM); Area(Sym(p => Mathf.Max(p.y - 0.838f, Mathf.Max(0.600f - p.x, p.x - 0.745f))), IND, 0f, null, Tag("lamp"), "amber", 0.006f, TRIM); }
                SidePanes(new[] { FrontGlass, RearGlass }, 0.012f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                Area(RearLine(Diffuser, -1.72f), UNDER, 0.002f, null, Paint, "diffuser", 0.012f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.238f - 0.010f * p.z * p.z, Mathf.Max(Mathf.Abs(p.z) - 0.930f, 0.5f - p.x))); if (lod < 2) Area(skirt, TRIM, 0.002f, Plate(skirt, 0.013f), Paint, "skirt", 0.018f); else Area(skirt, TRIM, 0f, null, Paint, "skirt");
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.17f * p.x * p.x - 0.988f) - (lod == 0 ? 0.015f : 0.022f), Mathf.Max(p.x - 0.66f, 0.9f - p.y))), UNDER, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.640f, 1.68f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.700f, p.z + 1.68f), null, q => Skin(q) && q.mat == PAINT, 0.003f); }
                if (lod < 2) { Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); Area(SideLine(HandleR, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                FuelFlap(Fuel, 1); DoorPair(Door); DoorPair(DoorR, "R");
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.435f)), "Hatch", "lamp", "white", "amber", "diffuser");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.730f, 0.640f, (p.z - 0.95f) / 1.05f), Mathf.Max(1.018f - p.z - 0.17f * p.x * p.x, 0.742f - p.y)));
            }
            const float Red = 0.226f;

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("accentred", () => GenAssets.Lit("Car_AccentRed", new Color(0.72f, 0.025f, 0.03f), TextureGen.PaintDetail(), 3f, 0f, 0.8f, 0.1f));
                m[CLOTH] = Shared("stitchblue", () => GenAssets.Lit("Car_StitchLightBlue", new Color(0.36f, 0.66f, 0.84f), TextureGen.PaintDetail(), 3f, 0f, 0.55f, 0.1f)); // stitching and the wheel's two buttons
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.645f, 0.703f), 0.030f, 0.016f, 0.026f); Reflector(new Vector2(0.728f, 0.730f), 0.030f, 0.016f, 0.026f); }
                // mesh in the grille: slanted bars both ways at the finest level, a few level ones farther away
                if (lod == 0)
                {
                    var mb = In("Body"); float Half(float y) => y < 0.44f ? Lerp(0.342f, 0.408f, (y - 0.302f) / 0.138f) : y < 0.612f ? Lerp(0.408f, 0.530f, (y - 0.44f) / 0.172f) : 0.505f;
                    for (int dir = -1; dir <= 1; dir += 2) for (float x0 = -0.90f; x0 <= 0.90f; x0 += 0.050f)
                    {
                        var l = new List<Vector3>(); for (int k = 0; k <= 7; k++) { float y = Mathf.Lerp(0.312f, 0.658f, k / 7f), x = x0 + dir * (y - 0.485f) * 1.15f; if (Mathf.Abs(x) < Half(y) - 0.006f) l.Add(On(x, y, 0.036f)); }
                        if (l.Count > 1) mb.Tube(UNDER, l, 0.0034f, 3, 1);
                    }
                }
                else if (lod == 1) foreach (float y in new[] { 0.38f, 0.46f, 0.54f, 0.61f }) { var l = new List<Vector3>(); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * Lerp(0.35f, 0.49f, (y - 0.34f) / 0.27f), y, 0.034f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.forward); }
                { var h = Hit(Whole, new Vector3(-0.330f, 0.585f, 2.9f), Vector3.back); Badge("Body", h - Vector3.forward * 0.020f, Vector3.Slerp(Vector3.forward, Out(h), 0.5f), new Vector2(0.074f, 0.046f), 0.35f, Vector3.up); } // off centre
                { var h = Hit(Whole, new Vector3(0, 0.790f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.092f, 0.052f), 0.9f, Vector3.up); } { var h = Hit(new Vector3(0, 0.880f, -2.9f), Vector3.forward); Badge("Hatch", h, Out(h), new Vector2(0.092f, 0.052f), 0.9f, Vector3.up); }
                Lip(0.240f, 0.770f, true, 0.016f, 0.013f, ACCENT); Lip(0.436f, 0.660f, false, 0.010f, 0.013f, ACCENT);
                if (lod < 2) foreach (float x in new[] { -0.27f, -0.09f, 0.09f, 0.27f }) Pad("Body", UNDER, new Vector3(x, 0.310f, -2.085f), new Vector3(0.012f, 0.125f, 0.110f), 0.2f, null, 10, 6);
                NumberPlate(0.690f, 0.40f, 0.112f, 0.006f, "Hatch");
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.985f, -1.86f, 0.022f, q => q.group != "Bonnet" && q.tag != "spoiler" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, PAINT, "F", 0.026f); Handles(HandleR, PAINT, "R", 0.026f); DoorMirrors(new Vector2(0.605f, 1.012f), new Vector3(0.190f, 0.130f, 0.105f), TRIM, 0.028f, 0.60f);
                Tailpipes(0.050f, new Vector3(0f, 0.255f, -1.90f), new Vector3(0.86f, 0.11f, 0.26f)); WiperPair(1.052f, 0.93f, (0.02f, 0.62f, 0.10f), (-0.58f, -0.02f, -0.46f));
                if (lod == 2) { stripOut = 0.018f; SideStrip(TRIM, 0.090f, (-0.342f, 1.010f), (-0.325f, 1.180f), (-0.308f, 1.355f)); }
                { stripOut = lod == 0 ? 0.0155f : lod == 1 ? 0.018f : 0.010f; SideStrip(ACCENT, 0.012f, (-0.900f, Red), (-0.72f, Red), (-0.45f, Red), (-0.22f, Red), (0f, Red), (0.22f, Red), (0.45f, Red), (0.72f, Red), (0.900f, Red)); } stripOut = 0.008f;
                RoofSpoiler(-1.30f, -1.735f, 1.352f, 0.585f, 0.050f);
                // the triangular brake light, point down, hung in the middle of the spoiler's edge: a mesh of its own
                {
                    void Prism(string group, int sub, float half, float top, float low, float back, float front) { var mb = In(group); Vector3 a = new Vector3(-half, top, 0), b = new Vector3(half, top, 0), c = new Vector3(0, low, 0), f = Vector3.back * -back, g = Vector3.back * -front; void Face(Vector3 n, params Vector3[] p) { int s = mb.v.Count; foreach (var q in p) mb.Add(q, n, new Vector2(0.5f + q.x / half * 0.35f, 0.5f + (q.y - (top + low) * 0.5f) / (top - low) * 0.7f)); if (p.Length == 3) mb.TriN(sub, s, s + 1, s + 2); else mb.QuadN(sub, s, s + 1, s + 2, s + 3); }
                      Face(Vector3.back, a + f, b + f, c + f); Face(new Vector3(-(top - low), -half, 0).normalized, a + f, c + f, c + g, a + g); Face(new Vector3(top - low, -half, 0).normalized, b + f, c + f, c + g, b + g); Face(Vector3.up, a + f, b + f, b + g, a + g); }
                    Prism("Hatch", TRIM, 0.084f, 1.336f, 1.262f, -1.722f, -1.620f); Prism(lod == 0 ? "BrakeLight" : "Hatch", TAIL, 0.066f, 1.331f, 1.273f, -1.729f, -1.700f);
                }
                var cabin = Here();
                if (lod == 0)
                {
                    StandardCabin(new CabinPlan { stitch = CLOTH, pedal = CHROME, floor = 0.255f, seatX = 0.370f, seatY = 0.115f, seatZ = -0.02f, half = 0.795f, tall = 1.08f, dashTop = 0.960f, dashFront = 0.42f, dashBack = 0.78f, bulkhead = 0.89f, scuttle = 1.018f, sill = 0.970f, doorFront = 0.77f, doorBack = -0.33f, roof = 1.400f, headerZ = 0.13f, benchZ = -0.82f, benchY = 0.27f, shelfY = 0.955f, shelfBack = -1.78f, archZ = -1.36f, benchHalf = 0.63f, rearBack = -0.93f, rearSill = 0.955f, spokes = new[] { 0f, 180f, 270f }, winder = false, screen = 0.225f });
                    foreach (float x in new[] { -0.058f, 0.058f }) RoundBox(In("Body"), CLOTH, new Vector3(-0.370f, 0.875f, 0.255f) + Quaternion.Euler(-27f, 0, 0) * new Vector3(x, -0.052f, -0.010f), new Vector3(0.034f, 0.024f, 0.016f), Quaternion.Euler(-27f, 0, 0), 0.4f, 12, 6); // the two mode buttons
                }
                else CabinFar(0.93f, 0.370f, 1.03f, -0.35f, 0.78f, -1.75f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // nineteen-inch alloy: five pairs of thin spokes
            static readonly Outline Window = new Outline(0.060f, -0.010f, 0.008f, 0.196f, -0.095f, 0.014f, 0.222f, 0f, 0.21f, 0.196f, 0.095f, 0.014f, 0.060f, 0.010f, 0.008f), Slit = new Outline(0.082f, -0.0035f, 0.003f, 0.214f, -0.0225f, 0.009f, 0.220f, 0f, 0.21f, 0.214f, 0.0225f, 0.009f, 0.082f, 0.0035f, 0.003f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.74f - 0.024f * Field.Step(0.032f, 0.130f, r) + 0.012f * Field.Step(0.180f, 0.224f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.168f, 0.030f, 0.009f, RIM, 0.008f, true, "", Slit);
        }
    }
}
