using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E02: a three-door hatchback of the seventies drawn with a ruler: flat panels, tight folds, an
        // upright black grille with a red outline and one round lamp at each end, black arch trims, a
        // very thick rear pillar that leans forward.
        sealed class CarE02 : Coach
        {
            public CarE02(CarSpec s) : base(s)
            {
                Top = new Cv(1.95f, 0.838f, 1.78f, 0.862f, 1.45f, 0.901f, 1.1f, 0.938f, 0.78f, 0.968f, 0.55f, 0.955f, 0.2f, 0.939f, -0.4f, 0.937f, -1.2f, 0.937f, -1.8f, 0.934f);
                Roof = new Cv(0.6f, 1.330f, 0.30f, 1.362f, 0.1f, 1.383f, -0.04f, 1.39f, -0.3f, 1.3895f, -0.7f, 1.380f, -1.0f, 1.367f, -1.22f, 1.356f, -1.5f, 1.342f);
                Under = new Cv(1.9f, 0.262f, 1.5f, 0.195f, 1f, 0.172f, 0f, 0.168f, -1f, 0.172f, -1.5f, 0.215f, -1.85f, 0.285f);
                Plan = new Cv(1.92f, 0.768f, 1.6f, 0.790f, 1.2f, 0.803f, 0.6f, 0.8045f, 0f, 0.805f, -0.6f, 0.805f, -1.2f, 0.803f, -1.6f, 0.794f, -1.85f, 0.782f);
                GlassFoot = new Cv(0.8f, 0.750f, 0.4f, 0.757f, -0.2f, 0.759f, -0.8f, 0.757f, -1.3f, 0.749f, -1.8f, 0.738f);
                Waist = 0.93f; LineY = 0.80f; LineSlope = -0.0085f; LineK = 0.0013f; KTop = 0.022f; KNose = 0.026f; KCorner = 0.05f; KTail = 0.032f; KTailCorner = 0.05f; KRoof = 0.034f; KPillar = 0.036f; KScreen = 0.034f;
                Nose = new Planes(true, 1.842f, 0.815f, 0f, 1.862f, 0.56f, 0.03f, 1.819f, 0.20f, 0f);
                Tail = new Planes(false, -1.22f, 1.354f, 0f, -1.70f, 0.88f, 0.045f, -1.78f, 0.63f, 0.05f, -1.788f, 0.42f, 0.05f, -1.74f, 0.20f, 0f);
                ScreenLow = new Vector2(0.78f, 0.97f); ScreenHigh = new Vector2(0.30f, 1.35f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.683f, 0.952f, 0.012f, 0.268f, 1.284f, 0.03f, 0.215f, 1.297f, 0.05f, -0.468f, 1.300f, 0.018f, -0.499f, 0.950f, 0.018f);
            static readonly Outline Quarter = new Outline(-0.561f, 0.950f, 0.02f, -0.532f, 1.299f, 0.02f, -0.862f, 1.290f, 0.045f, -1.110f, 0.950f, 0.045f);
            static readonly Outline Pillar = new Outline(-0.485f, 0.938f, 0f, -0.575f, 0.938f, 0f, -0.545f, 1.312f, 0f, -0.455f, 1.312f, 0f);
            static readonly Outline Door = new Outline(0.766f, 0.236f, 0.025f, 0.766f, 0.905f, 0.015f, 0.728f, 0.945f, 0.03f, 0.282f, 1.318f, 0.05f, 0.215f, 1.330f, 0.06f, -0.500f, 1.334f, 0.015f, -0.533f, 0.93f, 0.3f, -0.545f, 0.80f, 0.3f, -0.545f, 0.236f, 0.03f);
            static readonly Outline Vent = new Outline(0.383f, 0.92f, 0f, 0.363f, 0.92f, 0f, 0.333f, 1.245f, 0f, 0.353f, 1.245f, 0f);
            static readonly Outline Handle = new Outline(-0.345f, 0.838f, 0.012f, -0.345f, 0.880f, 0.012f, -0.500f, 0.880f, 0.012f, -0.500f, 0.838f, 0.012f);
            static readonly Outline Fuel = new Outline(-1.40f, 0.655f, 0.02f, -1.54f, 0.655f, 0.02f, -1.54f, 0.765f, 0.02f, -1.40f, 0.765f, 0.02f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Grille = new Outline(-0.5f, 0.606f, 0f, 0.676f, 0.606f, 0.014f, 0.676f, 0.822f, 0.014f, -0.5f, 0.822f, 0f);
            static readonly Outline Red = new Outline(-0.664f, 0.618f, 0.010f, 0.664f, 0.618f, 0.010f, 0.664f, 0.810f, 0.010f, -0.664f, 0.810f, 0.010f);
            static readonly Outline Screen = new Outline(-0.5f, 0.984f, 0f, 0.40f, 0.981f, 1f, 0.692f, 0.970f, 0.028f, 0.572f, 1.306f, 0.035f, 0.30f, 1.322f, 1f, -0.5f, 1.326f, 0f);
            static readonly Outline HatchBlack = new Outline(-0.5f, 0.905f, 0f, 0.640f, 0.905f, 0.03f, 0.548f, 1.312f, 0.03f, -0.5f, 1.318f, 0f);
            static readonly Outline HatchGlass = new Outline(-0.5f, 0.955f, 0f, 0.575f, 0.955f, 0.045f, 0.503f, 1.268f, 0.045f, -0.5f, 1.272f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, 0.500f, 0f, 0.484f, 0.500f, 0.02f, 0.484f, 0.765f, 0.05f, 0.662f, 0.885f, 0.05f, 0.566f, 1.310f, 0.3f, 0.540f, 1.45f, 0f, -0.5f, 1.45f, 0f);
            static readonly Outline Lamp = new Outline(0.503f, 0.622f, 0.010f, 0.722f, 0.622f, 0.010f, 0.722f, 0.738f, 0.010f, 0.503f, 0.738f, 0.010f);
            static readonly Outline Blinker = new Outline(0.468f, 0.402f, 0.008f, 0.622f, 0.402f, 0.008f, 0.622f, 0.458f, 0.008f, 0.468f, 0.458f, 0.008f);
            const float LampX = 0.566f, LampY = 0.714f, LampR = 0.0875f; // seven inches

            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.89f, 0.39f), new Vector2(1.85f, 0.72f), new Vector2(1.78f, 0.86f), new Vector2(0.78f, 0.97f), new Vector2(0.30f, 1.35f), new Vector2(-0.04f, 1.39f), new Vector2(-1.22f, 1.35f), new Vector2(-1.70f, 0.88f), new Vector2(-1.78f, 0.63f), new Vector2(-1.82f, 0.39f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.83f, 0.15f, -1.82f), new Vector3(0.83f, 1.41f, 1.89f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.79f, 0.58f, 0.74f) }, { "Door_FR", new Vector3(0.79f, 0.58f, 0.74f) }, { "Hatch", new Vector3(0f, 1.345f, -1.235f) }, { "Bonnet", new Vector3(0f, 0.955f, 0.84f) },
            };
            public override Vector3 Eye => new Vector3(-0.34f, 1.14f, -0.27f);
            public override Vector3 HeadLamp => new Vector3(LampX, LampY, 1.82f);
            public override Vector3 TailLamp => new Vector3(0.61f, 0.68f, -1.77f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.40f, 0.232f, -1.812f) };

            protected override void Cuts()
            {
                Arches();
                Swept(p => Band(p, true, 1.890f, 0.8135f, 0.430f, 0.104f, 0.062f, 1.592f, 0.055f, 0.12f, 0.022f), true, 0.8135f, 0.430f, 0.104f, 0.062f, 1.592f, 0.12f, 0.022f, UNDER, "bumper", FrontLine(Blinker, 1.6f));
                Swept(p => Band(p, false, 1.815f, 0.8135f, 0.405f, 0.104f, 0.062f, 1.592f, 0.055f, 0.12f, 0.022f), false, 0.8135f, 0.405f, 0.104f, 0.062f, 1.592f, 0.12f, 0.022f, UNDER, "bumper");
                // the small chin spoiler, leaning forward to its lower edge
                Swept(p => Band(p, true, 1.842f + 0.024f * Field.Step(0.275f, 0.20f, p.y), 0.797f, 0.236f, 0.080f, 0.045f, 1.58f, 0.055f, 0.12f, 0.012f), true, 0.797f, 0.236f, 0.080f, 0.045f, 1.58f, 0.12f, 0.012f, UNDER, "chin");
                Area(FrontLine(Blinker, 1.6f), IND, 0.002f, null, q => q.tag == "bumper" , "blinker", 0.006f, UNDER);
                Fold();
                // the grille: a sunk black box behind lamps and bars
                Area(FrontLine(Grille, 1.4f), UNDER, 0.001f, null, Paint, "grille", 0.012f, UNDER, new Vector3(0, 0, -0.052f));
                Pane(FrontLine(Screen, 0.1f), 0.016f, "screen", UNDER);
                Area(RearLine(HatchBlack, -1.0f), UNDER, 0f, null, Paint, "hatchblack"); Area(RearLine(HatchGlass, -1.0f), GLASS, 0f, null, Tag("hatchblack"), "glass");
                Area(RearLine(Lamp, -1.5f), TRIM, 0.004f, Inset(0.001f), Paint, "lamp", 0.02f); Area(In(RearLine(Lamp, -1.5f), 0.008f), TAIL, 0f, Inset(-0.004f), Tag("lamp"), "red", 0.006f, TRIM);
                Area(Sym(p => 0.652f - p.x), IND, 0f, null, Tag("red"), "amber", 0.006f, TRIM); Area(Sym(p => p.x - 0.552f), REV, 0f, null, Tag("red"), "white", 0.006f, TRIM);
                SidePanes(new[] { DoorGlass, Quarter }, 0.013f, lod < 2 ? new[] { Pillar } : new Outline[0]); if (lod == 0) Area(SideLine(Vent, 0.5f), TRIM, 0f, null, Tag("glass"), "vent");
                // the vents at the foot of the windscreen
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.10f * p.x * p.x - 0.802f) - 0.014f, Mathf.Max(p.x - 0.66f, 0.8f - p.y))), DARK, 0f, null, Paint, "cowl");
                // arch trims and the stripe over the sill
                ArchTrims(0.040f, 0.0095f); if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.y - 0.300f) - 0.023f, Mathf.Max(Mathf.Abs(p.z) - 0.83f, 0.5f - p.x))), UNDER, 0f, null, Paint, "stripe");
                if (lod < 2) Area(SideLine(Handle, 0.5f), DARK, 0.001f, null, Paint, "pocket", 0.001f, -1, new Vector3(-0.016f, 0, 0));
                // shut lines
                FuelFlap(Fuel, 1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.y), p.z + 1.232f)), "Hatch", "lamp", "red", "amber", "white");
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.690f, 0.668f, (p.z - 0.82f) / 1f), Mathf.Max(0.824f - p.z - 0.10f * p.x * p.x, 0.838f - p.y)));
            }

            public override void Materials(Material[] m) { EightiesMaterials(m); m[CLOTH] = Shared("tartan", () => GenAssets.Lit("Car_ClothTartan", Color.white, TextureGen.Tartan(), 6f, 0f, 0.4f, 0.6f)); }
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                float Face(float x, float y) => Hit(new Vector3(x, y, 2.4f), Vector3.back).z;
                for (int sd = -1; sd <= 1; sd += 2) RoundLamp(new Vector3(sd * LampX, LampY, Face(LampX, LampY) - 0.010f), LampR, Quaternion.Euler(0, sd * 3f, 0));
                // bars between the lamps, then short ones round them
                int bars = lod == 2 ? 4 : 8; float pitch = 0.176f / (bars + 1), thick = lod == 2 ? 0.010f : 0.0052f;
                for (int i = 0; i < bars; i++)
                {
                    float y = 0.626f + pitch * (i + 1), dy = y - LampY, half = Mathf.Sqrt(Mathf.Max(0f, Mathf.Pow(LampR + 0.010f, 2f) - dy * dy)); var ends = half > 0f ? new[] { (-LampX + half, LampX - half) } : new[] { (-0.66f, 0.66f) }; int n = lod == 0 ? 10 : lod == 1 ? 5 : 2;
                    foreach (var (a, b) in ends) { var l = new List<Vector3>(); for (int k = 0; k <= n; k++) { float x = Lerp(a, b, k / (float)n); l.Add(new Vector3(x, y, Face(x, y) - 0.008f)); } Slat("Body", UNDER, l, thick, 0.020f, Vector3.forward); }
                    if (lod == 0 && half > 0f && 0.66f - LampX - half > 0.006f) foreach (int sd in new[] { -1, 1 }) Slat("Body", UNDER, new[] { new Vector3(sd * (LampX + half), y, Face(LampX + half, y) - 0.008f), new Vector3(sd * 0.664f, y, Face(0.664f, y) - 0.008f) }, thick, 0.020f, Vector3.forward);
                }
                { var l = new List<Vector3>(); foreach (var q in Red.Points) l.Add(new Vector3(q.x, q.y, Face(q.x, q.y) - 0.001f)); l.Add(l[0]); In("Body").Tube(ACCENT, l, lod == 2 ? 0.007f : 0.0052f, lod == 0 ? 8 : 4, 1, CLEAN); }
                RoundBadge("Body", new Vector3(0, LampY, Face(0, LampY) - 0.004f), Vector3.forward, 0.043f);
                { var h = Hit(new Vector3(0, 0.80f, -2.4f), Vector3.forward); RoundBadge("Hatch", h - Vector3.forward * -0.001f, Out(h), 0.034f);  }
                NumberPlate(0.672f, 0.40f, 0.112f, 0.006f, "Hatch");
                Liner(ZF, ArchR + LinerRoom - 0.004f, 0.50f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.49f, FlankX, z => Under[z]);
                if (lod == 0) Lining(0.90f, -1.72f, 0.022f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchblack"));
                Handles(Handle, TRIM); DoorMirrors(new Vector2(0.535f, 0.905f), new Vector3(0.158f, 0.100f, 0.070f), UNDER, 0.030f, 0.32f);
                Tailpipes(0.019f, new Vector3(-0.38f, 0.255f, -1.52f)); WiperPair(0.99f, 0.76f, (-0.60f, -0.08f, -0.12f), (-0.02f, 0.52f, 0.42f));
                if (lod == 2) { SideStrip(UNDER, 0.046f, (-0.80f, 0.30f), (0f, 0.30f), (0.80f, 0.30f)); SideStrip(TRIM, 0.088f, (-0.532f, 0.94f), (-0.500f, 1.31f)); }
                if (lod == 1) SideStrip(TRIM, 0.020f, (0.373f, 0.945f), (0.343f, 1.285f));
                // rain gutters along the roof
                if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { var l = new List<Vector3>(); foreach (var (z, y) in new[] { (0.62f, 1.040f), (0.45f, 1.178f), (0.315f, 1.288f), (0.22f, 1.338f), (0f, 1.347f), (-0.4f, 1.346f), (-0.8f, 1.337f), (-1.18f, 1.318f) }) { var h = Hit(new Vector3(sd * 1.3f, y, z), Vector3.left * sd); l.Add(h + Out(h) * 0.001f); } In("Body").Tube(PAINT, l, 0.0052f, lod == 0 ? 6 : 4, 2, CLEAN); }
                if (lod == 0) StandardCabin(new CabinPlan { cloth = CLOTH, knob = PLATE, knobR = 0.0225f, sill = 0.925f, roof = 1.345f, scuttle = 0.965f }); else CabinFar();
            }
            void CabinFar()
            {
                In("Body").Box(INTERIOR, new Vector3(0, 0.86f, -0.45f), new Vector3(1.42f, 0.03f, 2.1f));
                if (lod == 1) foreach (int sd in new[] { -1, 1 }) { Pad("Body", CLOTH, new Vector3(sd * 0.35f, 0.95f, -0.37f), new Vector3(0.44f, 0.24f, 0.14f)); Pad("Body", INTERIOR, new Vector3(sd * 0.35f, 1.12f, -0.44f), new Vector3(0.24f, 0.14f, 0.09f)); }
            }

            // thirteen-inch alloy: closed face, a ring of small rectangular slots, a black cap
            static readonly Outline Slot = new Outline(0.121f, -0.0125f, 0.004f, 0.139f, -0.0135f, 0.004f, 0.139f, 0.0135f, 0.004f, 0.121f, 0.0125f, 0.004f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Slot, 16, (r, w, r1) => w * 0.60f - 0.010f * Field.Step(0.045f, 0.075f, r) + 0.014f * Field.Step(0.080f, 0.112f, r) - 0.004f * Field.Step(0.115f, 0.124f, r) - 0.008f * Field.Step(0.138f, r1 - 0.004f, r) + 0.006f * Field.Step(r1 - 0.010f, r1, r), 0.112f, 0.030f, 0.010f, WDARK);
        }
    }
}
