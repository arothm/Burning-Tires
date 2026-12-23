using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // C05: a rounded coupe with heavy shoulders: a long bonnet, a small domed cabin and very full
        // hips; oval lamp covers with three round lamps each, a duct ahead of the rear wheel, a panel in
        // the roof that lifts out, dark ovals with four round tail lamps, and a hoop of a wing that
        // stands on the body sides and arches over the hatch: a part of its own that can be hidden.
        sealed class CarC05 : Coach
        {
            public CarC05(CarSpec s) : base(s)
            {
                Top = new Cv(2.3f, 0.480f, 2.14f, 0.590f, 2.0f, 0.655f, 1.80f, 0.727f, 1.4f, 0.798f, 1.0f, 0.852f, 0.6f, 0.888f, 0.49f, 0.898f, 0.2f, 0.905f, -0.4f, 0.915f, -1.0f, 0.932f, -1.5f, 0.946f, -1.77f, 0.945f, -2.0f, 0.938f, -2.22f, 0.916f, -2.4f, 0.880f);
                Roof = new Cv(0.3f, 1.110f, 0.1f, 1.205f, -0.05f, 1.252f, -0.18f, 1.270f, -0.32f, 1.2765f, -0.55f, 1.258f, -0.82f, 1.211f, -1.1f, 1.146f, -1.45f, 1.050f, -1.77f, 0.950f, -2.0f, 0.868f);
                Under = new Cv(2.3f, 0.180f, 1.7f, 0.142f, 1.2f, 0.132f, 0f, 0.130f, -1.2f, 0.134f, -1.8f, 0.190f, -2.4f, 0.260f);
                Plan = new Cv(2.3f, 0.745f, 1.95f, 0.830f, 1.6f, 0.874f, 1.275f, 0.882f, 0.8f, 0.866f, 0.3f, 0.852f, -0.2f, 0.853f, -0.7f, 0.874f, -1.275f, 0.894f, -1.7f, 0.884f, -2.0f, 0.848f, -2.35f, 0.775f);
                Front = new Cv(0.13f, 2.158f, 0.20f, 2.194f, 0.28f, 2.211f, 0.40f, 2.202f, 0.50f, 2.170f, 0.58f, 2.118f, 0.66f, 2.020f, 0.75f, 1.880f);
                Rear = new Cv(0.20f, 2.255f, 0.36f, 2.311f, 0.52f, 2.306f, 0.70f, 2.288f, 0.89f, 2.262f, 1.0f, 2.230f);
                GlassFoot = new Cv(0.6f, 0.677f, 0.2f, 0.732f, -0.3f, 0.749f, -0.8f, 0.717f, -1.2f, 0.657f, -1.7f, 0.552f, -2.0f, 0.477f); Waist = 0.880f; GlassLean = 0.46f; GlassBulge = 0.022f;
                LineY = 0.600f; UpBow = 0.56f; LowBow = 0.16f; ArchSwell = 0.012f; SwellWide = 0.16f; ArchR = 0.368f; NoseBow = 0.26f; TailBow = 0.20f; RoofCrown = 0.125f; BonnetCrown = 0.040f;
                KTop = 0.090f; KNose = 0.080f; KCorner = 0.21f; KTail = 0.045f; KTailCorner = 0.17f; KRoof = 0.090f; KPillar = 0.075f; KScreen = 0.055f; KWaist = 0.055f; KUnder = 0.05f;
                ScreenLow = new Vector2(0.49f, 0.916f); ScreenHigh = new Vector2(-0.05f, 1.255f); ScreenBow = 0.20f; ScreenBulge = 0.012f;
            }
            protected override (int near, int mid, int far) Crisp => (60000, 20000, 3600); protected override float InnerDeep => 0.040f;

            // full hips: the deck swells over the rear wheels, the wings a little over the front ones
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.45f, 1.0f, z) * (1f - Field.Step(1.60f, 2.00f, z)), hip = (1f - Field.Step(-1.00f, -0.45f, z)) * Field.Step(-2.20f, -1.70f, z);
                float u = (ax - 0.680f) / 0.21f, v = (ax - 0.720f) / 0.19f; return d - 0.022f * front * Mathf.Exp(-u * u) - 0.022f * hip * Mathf.Exp(-v * v);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.265f, 0.952f, 0.018f, -0.020f, 1.112f, 0.07f, -0.200f, 1.162f, 0.14f, -0.590f, 1.146f, 0.030f, -0.680f, 0.956f, 0.020f);
            static readonly Outline Quarter = new Outline(-0.760f, 0.964f, 0.018f, -0.678f, 1.128f, 0.025f, -0.880f, 1.082f, 0.09f, -1.175f, 0.994f, 0.025f, -1.130f, 0.972f, 0.025f);
            static readonly Outline Pillar = new Outline(-0.664f, 0.944f, 0f, -0.776f, 0.950f, 0f, -0.686f, 1.140f, 0f, -0.574f, 1.158f, 0f);
            static readonly Outline Door = new Outline(0.455f, 0.245f, 0.07f, 0.545f, 0.60f, 0.4f, 0.375f, 0.936f, 0.04f, -0.005f, 1.134f, 0.07f, -0.200f, 1.186f, 0.14f, -0.632f, 1.168f, 0.020f, -0.728f, 0.945f, 0.2f, -0.790f, 0.70f, 0.4f, -0.680f, 0.245f, 0.08f);
            static readonly Outline Handle = new Outline(-0.440f, 0.800f, 0.022f, -0.440f, 0.848f, 0.022f, -0.620f, 0.856f, 0.022f, -0.620f, 0.808f, 0.022f);
            static readonly Outline Duct = new Outline(-0.785f, 0.415f, 0.016f, -0.862f, 0.455f, 0.020f, -0.880f, 0.600f, 0.022f, -0.832f, 0.592f, 0.016f);
            static readonly Outline Fuel = new Outline(-1.345f, 0.752f, 0.045f, -1.465f, 0.752f, 0.045f, -1.465f, 0.838f, 0.045f, -1.345f, 0.838f, 0.045f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Lamp = new Outline(0.410f, 0.500f, 0.050f, 0.620f, 0.480f, 0.12f, 0.98f, 0.545f, 0f, 0.98f, 0.690f, 0f, 0.720f, 0.665f, 0.12f, 0.425f, 0.610f, 0.055f), LampSide = new Outline(2.45f, 0.35f, 0f, 2.45f, 0.85f, 0f, 1.660f, 0.720f, 0.05f, 1.720f, 0.600f, 0.06f, 1.95f, 0.44f, 0f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.226f, 0f, 0.270f, 0.228f, 0.040f, 0.310f, 0.310f, 0.05f, 0.268f, 0.396f, 0.045f, -0.5f, 0.408f, 0f);
            static readonly Outline Side = new Outline(0.372f, 0.240f, 0.035f, 0.665f, 0.262f, 0.040f, 0.650f, 0.372f, 0.045f, 0.345f, 0.390f, 0.035f);
            static readonly Outline Screen = new Outline(-0.5f, 0.944f, 0f, 0.32f, 0.940f, 1f, 0.652f, 0.920f, 0.035f, 0.525f, 1.150f, 0.075f, 0.28f, 1.198f, 1f, -0.5f, 1.210f, 0f);
            static readonly Outline Oval = new Outline(0.300f, 0.622f, 0.062f, 0.98f, 0.622f, 0f, 0.98f, 0.758f, 0f, 0.300f, 0.758f, 0.062f), OvalSide = new Outline(-2.55f, 0.50f, 0f, -2.075f, 0.50f, 0f, -2.045f, 0.69f, 0.07f, -2.075f, 0.88f, 0f, -2.55f, 0.88f, 0f);
            // from above (|x|, z)
            static readonly Outline HatchGlass = new Outline(-0.5f, -0.700f, 0f, 0.450f, -0.735f, 0.10f, 0.525f, -1.15f, 0.7f, 0.490f, -1.660f, 0.13f, -0.5f, -1.735f, 0f);
            static readonly Outline Hatch = new Outline(-0.5f, -0.645f, 0f, 0.490f, -0.685f, 0.09f, 0.580f, -1.15f, 0.6f, 0.625f, -1.750f, 0.20f, 0.690f, -2.7f, 0f, -0.5f, -2.7f, 0f);
            static readonly Outline Targa = new Outline(-0.5f, -0.135f, 0f, 0.455f, -0.185f, 0.040f, 0.478f, -0.40f, 0.6f, 0.455f, -0.600f, 0.040f, -0.5f, -0.585f, 0f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.21f, 0.28f), new Vector2(2.14f, 0.55f), new Vector2(1.80f, 0.73f), new Vector2(0.49f, 0.91f), new Vector2(-0.05f, 1.25f), new Vector2(-0.32f, 1.27f), new Vector2(-0.82f, 1.21f), new Vector2(-1.77f, 0.96f), new Vector2(-2.22f, 0.89f), new Vector2(-2.31f, 0.36f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-0.93f, 0.10f, -2.33f), new Vector3(0.93f, 1.30f, 2.23f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.83f, 0.58f, 0.50f) }, { "Door_FR", new Vector3(0.83f, 0.58f, 0.50f) }, { "Hatch", new Vector3(0f, 1.240f, -0.68f) }, { "Bonnet", new Vector3(0f, 0.915f, 0.58f) }, { "Targa", new Vector3(0f, 1.265f, -0.37f) }, { "HoopWing", new Vector3(0f, 0.90f, -2.05f) },
            };
            public override Vector3 Eye => new Vector3(-0.355f, 1.035f, -0.38f);
            public override Vector3 HeadLamp => new Vector3(0.62f, 0.575f, 1.99f);
            public override Vector3 TailLamp => new Vector3(0.60f, 0.690f, -2.20f);
            public override Vector3[] Exhausts => new[] { new Vector3(0.500f, 0.275f, -2.298f) };

            protected override void Cuts()
            {
                Arches();
                ClearLamp(CornerLine(Lamp, LampSide), TRIM, 0.055f, "headlamp"); if (lod == 2) Area(Sym(p => p.x - 0.760f), HEAD, 0f, null, Tag("headlamp"), "lit"); else Area(Sym(p => 0.778f - p.x), IND, 0f, null, Tag("headlamp"), "corner");
                Area(FrontLine(Mouth, 1.7f), DARK, 0.002f, null, Paint, "mouth", 0.016f, UNDER, new Vector3(0, 0, -0.055f)); Area(FrontLine(Side, 1.7f), DARK, 0.002f, null, Paint, "side", 0.014f, UNDER, new Vector3(0, 0, -0.045f));
                Pane(FrontLine(Screen, -0.2f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(HatchGlass.D(p.x, p.z), 0.88f - p.y)), 0.026f, "hatchglass", TRIM);
                Area(CornerLine(Oval, OvalSide), TRIM, 0.004f, Inset(0.001f), Paint, "dark", 0.012f, UNDER);
                foreach (var (x, r, sub) in new[] { (0.700f, 0.047f, TAIL), (0.590f, 0.047f, TAIL), (0.480f, 0.047f, IND), (0.372f, 0.044f, REV) }) { if (lod == 2 && sub != TAIL) continue; var ring = Round(new Vector2(x, 0.690f), r, true); Area(ring, sub, 0f, Inset(-0.003f), Tag("dark"), "lamp", 0.006f, TRIM); }
                SidePanes(new[] { DoorGlass, Quarter }, 0.010f, lod < 2 ? new[] { Pillar } : new Outline[0]);
                if (lod < 2) Area(SideLine(Duct, 0.5f), DARK, 0.002f, null, Paint, "duct", 0.010f, UNDER, new Vector3(-0.030f, 0, 0));
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.20f * p.x * p.x - 0.528f) - 0.014f, Mathf.Max(p.x - 0.58f, 0.80f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.462f, 1.68f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Shut(p => Mathf.Max(p.y - 0.585f, p.z + 1.68f), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                PipeHoles(0.058f); FuelFlap(Fuel, -1); DoorPair(Door);
                Lid(Sym(p => Mathf.Max(Hatch.D(p.x, p.z), 0.785f - p.y)), "Hatch", "dark", "lamp");
                Shut(Sym(p => Mathf.Max(Targa.D(p.x, p.z), 1.0f - p.y)), "Targa", q => Skin(q) && q.mat == PAINT, 0.004f, 0.016f);
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.625f, 0.415f, (p.z - 0.55f) / 1.35f), Mathf.Max(0.550f - p.z - 0.20f * p.x * p.x, Mathf.Max(p.z + 0.30f * p.x * p.x - 2.000f, 0.50f - p.y))));
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                if (lod < 2) { Reflector(new Vector2(0.492f, 0.550f), 0.036f, 0.022f, 0.032f); Reflector(new Vector2(0.592f, 0.564f), 0.040f, 0.022f, 0.032f); Reflector(new Vector2(0.697f, 0.586f), 0.040f, 0.022f, 0.032f); }
                if (lod < 2) foreach (float y in lod == 0 ? new[] { 0.290f, 0.340f } : new[] { 0.315f }) { var l = new List<Vector3>(); int n = lod == 0 ? 8 : 4; for (int k = -n; k <= n; k++) l.Add(On(k / (float)n * 0.268f, y, 0.034f)); Slat("Body", UNDER, l, 0.007f, 0.020f, Vector3.forward); }
                { var h = Hit(new Vector3(0, 0.470f, 2.9f), Vector3.back); Badge("Body", h, Out(h), new Vector2(0.080f, 0.056f), 0.9f, Vector3.up); } { var h = Hit(new Vector3(0, 0.690f, -2.9f), Vector3.forward); Badge("Body", h, Out(h), new Vector2(0.074f, 0.052f), 0.9f, Vector3.up); }
                Lip(0.176f, 0.640f, true, 0.014f, 0.026f, UNDER);
                NumberPlate(0.490f, 0.40f, 0.112f, 0.006f);
                // the hoop: a blade that starts on the body sides and arches over the hatch
                {
                    string g0 = lod == 0 ? "HoopWing" : "Body"; var mb = In(g0); int n = lod == 0 ? 56 : lod == 1 ? 22 : 20; var sec = lod == 2 ? new[] { (0f, 0f), (0.35f, 1f), (1f, 0.05f), (0.45f, -0.7f) } : new[] { (0f, 0f), (0.03f, 0.45f), (0.16f, 0.90f), (0.38f, 1f), (0.70f, 0.66f), (1f, 0.14f), (1f, -0.10f), (0.65f, -0.45f), (0.25f, -0.66f), (0.04f, -0.42f) };
                    Vector2 At(float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(-Mathf.Sign(c) * 0.705f * Mathf.Pow(Mathf.Abs(c), 0.62f), 0.825f + 0.338f * Mathf.Pow(Mathf.Max(0f, s), 0.55f)); }
                    var g = new Vector3[n + 1, sec.Length + 1]; var uv = new Vector2[n + 1, sec.Length + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float a = i / (float)n * Mathf.PI; var c = At(a); var t = (At(Mathf.Min(Mathf.PI, a + 0.02f)) - At(Mathf.Max(0f, a - 0.02f))).normalized; var up = new Vector2(-t.y, t.x); float foot = 1f - Field.Step(0f, 0.75f, Mathf.Sin(a)), chord = Mathf.Lerp(0.165f, 0.235f, foot), zf = -1.985f + 0.070f * foot;
                        for (int k = 0; k <= sec.Length; k++) { var (u, v) = sec[k % sec.Length]; var q = c + up * (v * 0.015f); g[i, k] = new Vector3(q.x, q.y + u * 0.012f * (1f - foot), zf - u * chord); uv[i, k] = CLEAN; }
                    }
                    int from = mb.v.Count; mb.Grid(PAINT, g, uv); if (mb.n[from + (n / 2) * (sec.Length + 1) + (lod == 2 ? 1 : 3)].y < 0f) mb.FlipFrom(from, PAINT);
                    if (lod == 0) Pad(g0, TAIL, new Vector3(0, 1.166f, -2.148f), new Vector3(0.200f, 0.010f, 0.012f), 0.3f, null, 14, 6);
                }
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.55f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.885f, -1.58f, 0.022f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                Handles(Handle, PAINT, "F", 0.022f); DoorMirrors(new Vector2(0.165f, 0.948f), new Vector3(0.185f, 0.118f, 0.105f), PAINT, 0.028f, 0.80f);
                Tailpipes(0.054f, new Vector3(0.40f, 0.275f, -2.00f), new Vector3(0.42f, 0.14f, 0.32f)); WiperPair(0.950f, 0.48f, (-0.52f, -0.02f, -0.42f), (-0.02f, 0.52f, 0.08f));
                if (lod == 2) SideStrip(TRIM, 0.085f, (-0.718f, 0.962f), (-0.692f, 1.020f), (-0.664f, 1.072f), (-0.656f, 1.090f));
                var cabin = Here();
                if (lod == 0)
                {
                    StandardCabin(new CabinPlan { floor = 0.195f, seatX = 0.355f, seatY = 0.040f, seatZ = -0.27f, half = 0.755f, rearSill = 0.86f, dashTop = 0.878f, dashFront = 0.08f, dashBack = 0.40f, bulkhead = 0.48f, scuttle = 0.908f, sill = 0.926f, doorFront = 0.40f, doorBack = -0.69f, roof = 1.205f, headerZ = -0.12f, benchZ = -0.98f, benchY = 0.17f, shelfY = 0.780f, shelfBack = -1.68f, archZ = -1.275f, benchHalf = 0.54f, tunnel = 0.25f, lever = 0.10f, wheelR = 0.186f, spokes = new[] { 0f, 180f, 270f }, winder = false, tall = 0.96f });
                    // the dash sweeps round the driver: a turned centre panel that runs down into the tunnel
                    var mb = In("Body"); RoundBox(mb, INTERIOR, new Vector3(-0.075f, 0.735f, 0.055f), new Vector3(0.055f, 0.27f, 0.32f), Quaternion.Euler(-8f, -20f, 0), 0.35f, 20, 8); RoundBox(mb, INTERIOR, new Vector3(-0.045f, 0.590f, -0.075f), new Vector3(0.075f, 0.17f, 0.34f), Quaternion.Euler(-20f, -14f, 0), 0.4f, 18, 8); RoundBox(mb, INTERIOR, new Vector3(-0.355f, 0.908f, 0.150f), new Vector3(0.56f, 0.050f, 0.20f), Quaternion.identity, 0.5f, 26, 8);
                }
                else CabinFar(0.88f, 0.355f, 0.925f, -0.54f, 0.34f, -1.45f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // seventeen-inch alloy: five wide flat spokes
            static readonly Outline Window = new Outline(0.074f, -0.016f, 0.012f, 0.176f, -0.070f, 0.020f, 0.194f, 0f, 0.20f, 0.176f, 0.070f, 0.020f, 0.074f, 0.016f, 0.012f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Window, 5, (r, w, r1) => w * 0.70f - 0.018f * Field.Step(0.034f, 0.110f, r) + 0.010f * Field.Step(0.150f, 0.196f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.152f, 0.032f, 0.010f, RIM, 0.010f, true);
        }
    }
}
