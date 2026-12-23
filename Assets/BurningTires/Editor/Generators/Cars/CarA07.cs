using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A07: wide, round and heavy, a short nose and large plain surfaces. An upright horseshoe grille in
        // the middle; slim lamps of four square blocks in a row. One huge C runs from the windscreen pillar
        // over the door and back along the sill: a raised strip with a deep intake behind it, and dark paint
        // behind that. A raised spine along the middle of roof and engine cover. One thin line of light over
        // the full width of the tail, above an open black back with a wide pipe in its middle.
        sealed class CarA07 : Coach
        {
            public CarA07(CarSpec s) : base(s)
            {
                Top = new Cv(2.38f, 0.470f, 2.26f, 0.562f, 2.1f, 0.644f, 1.94f, 0.702f, 1.6f, 0.784f, 1.355f, 0.826f, 1.03f, 0.872f, 0.7f, 0.888f, 0.2f, 0.892f, -0.4f, 0.898f, -0.9f, 0.905f, -1.35f, 0.906f, -1.69f, 0.896f, -1.95f, 0.866f, -2.15f, 0.836f, -2.35f, 0.800f);
                Roof = new Cv(0.50f, 1.108f, 0.31f, 1.187f, 0.15f, 1.199f, 0.03f, 1.199f, -0.2f, 1.187f, -0.51f, 1.138f, -0.9f, 1.060f, -1.3f, 0.970f, -1.69f, 0.878f, -2.0f, 0.795f, -2.3f, 0.715f);
                Under = new Cv(2.38f, 0.135f, 1.9f, 0.120f, 1.2f, 0.114f, 0f, 0.112f, -1.2f, 0.118f, -1.75f, 0.185f, -2.3f, 0.310f);
                Plan = new Cv(2.28f, 0.820f, 2.0f, 0.950f, 1.7f, 1.004f, 1.355f, 1.012f, 0.9f, 0.992f, 0.4f, 0.972f, -0.1f, 0.976f, -0.6f, 0.998f, -1.0f, 1.010f, -1.355f, 1.012f, -1.75f, 0.992f, -2.05f, 0.940f, -2.28f, 0.880f);
                Front = new Cv(0.10f, 2.235f, 0.21f, 2.305f, 0.36f, 2.304f, 0.48f, 2.290f, 0.55f, 2.262f, 0.61f, 2.185f, 0.68f, 2.03f);
                Rear = new Cv(0.22f, 2.140f, 0.39f, 2.239f, 0.58f, 2.225f, 0.72f, 2.200f, 0.82f, 2.168f, 0.88f, 2.095f, 0.94f, 1.98f);
                GlassFoot = new Cv(1.08f, 0.680f, 0.5f, 0.770f, 0.05f, 0.788f, -0.35f, 0.760f, -0.75f, 0.675f, -1.15f, 0.560f, -1.6f, 0.430f, -2.0f, 0.330f); Waist = 0.894f; GlassLean = 0.48f; GlassBulge = 0.020f;
                LineY = 0.670f; UpBow = 0.38f; LowBow = 0.11f; ArchSwell = 0.008f; SwellWide = 0.15f; ArchR = 0.383f; NoseBow = 0.250f; TailBow = 0.140f; RoofCrown = 0.115f; BonnetCrown = 0.034f;
                KTop = 0.080f; KNose = 0.050f; KCorner = 0.170f; KTail = 0.030f; KTailCorner = 0.120f; KRoof = 0.095f; KPillar = 0.070f; KScreen = 0.046f; KWaist = 0.045f; KUnder = 0.045f;
                ScreenLow = new Vector2(1.03f, 0.872f); ScreenHigh = new Vector2(0.31f, 1.186f); ScreenBow = 0.24f; ScreenBulge = 0.020f;
            }
            protected override (int near, int mid, int far) Crisp => (49700, 17600, 3500); protected override float InnerDeep => 0.040f;

            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.68f, 1.10f, z) * (1f - Field.Step(1.66f, 2.16f, z)), rear = (1f - Field.Step(-1.0f, -0.5f, z)) * Field.Step(-2.15f, -1.65f, z);
                float u = (ax - 0.810f) / 0.190f, v = (ax - 0.815f) / 0.200f; return d - 0.050f * front * Mathf.Exp(-u * u) - 0.030f * rear * Mathf.Exp(-v * v);
            }
            // the spine: a thin raised edge along the middle of roof and engine cover
            protected override float House(float ax, float y, float z) { float along = (1f - Field.Step(0.20f, 0.27f, z)) * Field.Step(-1.90f, -1.70f, z); return base.House(ax, y, z) - 0.013f * along * (1f - Field.Step(0.007f, lod == 0 ? 0.021f : 0.036f, ax)); }

            // ---------------------------------------------------------------- the C in the side view (z, y): outer edge of the strip
            static readonly (float z, float y)[] C = { (0.660f, 0.972f), (0.360f, 1.090f), (0.060f, 1.134f), (-0.230f, 1.112f), (-0.460f, 1.010f), (-0.590f, 0.850f), (-0.625f, 0.670f), (-0.560f, 0.480f), (-0.390f, 0.335f), (-0.120f, 0.262f), (0.250f, 0.236f), (0.700f, 0.226f), (0.900f, 0.224f) };
            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.760f, 0.922f, 0.020f, 0.310f, 1.094f, 0.10f, 0.055f, 1.130f, 0.18f, -0.215f, 1.106f, 0.10f, -0.420f, 1.012f, 0.10f, -0.505f, 0.926f, 0.040f);
            static readonly Outline Door = new Outline(0.790f, 0.262f, 0.07f, 0.870f, 0.62f, 0.4f, 0.830f, 0.890f, 0.06f, 0.314f, 1.104f, 0.10f, 0.055f, 1.142f, 0.18f, -0.222f, 1.118f, 0.10f, -0.432f, 1.020f, 0.10f, -0.535f, 0.900f, 0.12f, -0.592f, 0.670f, 0.24f, -0.530f, 0.490f, 0.14f, -0.360f, 0.350f, 0.16f, -0.120f, 0.268f, 0.16f);
            // the dark side of the car: behind the strip of the C
            static readonly Outline Behind = new Outline(-0.250f, 1.140f, 0f, -0.485f, 1.018f, 0.06f, -0.625f, 0.850f, 0.12f, -0.662f, 0.670f, 0.20f, -0.590f, 0.460f, 0.14f, -0.400f, 0.302f, 0.14f, -0.120f, 0.226f, 0.20f, -0.100f, 0.02f, 0f, -2.60f, 0.02f, 0f, -2.60f, 1.30f, 0f, -0.250f, 1.30f, 0f);
            static readonly Outline Intake = new Outline(-0.640f, 0.850f, 0.05f, -0.676f, 0.670f, 0.24f, -0.606f, 0.450f, 0.14f, -0.700f, 0.430f, 0.040f, -0.800f, 0.560f, 0.14f, -0.815f, 0.760f, 0.12f, -0.730f, 0.900f, 0.040f);
            static readonly Outline Handle = new Outline(-0.280f, 0.742f, 0.014f, -0.280f, 0.780f, 0.014f, -0.450f, 0.784f, 0.014f, -0.450f, 0.746f, 0.014f);
            static readonly Outline Fuel = new Outline(-1.030f, 0.850f, 0.050f, -1.140f, 0.850f, 0.050f, -1.140f, 0.935f, 0.050f, -1.030f, 0.935f, 0.050f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Shoe = new Outline(-0.5f, 0.178f, 0f, 0.142f, 0.178f, 0.020f, 0.176f, 0.380f, 0.14f, 0.130f, 0.548f, 0.110f, -0.5f, 0.562f, 0f), ShoeIn = new Outline(-0.5f, 0.190f, 0f, 0.128f, 0.190f, 0.014f, 0.160f, 0.380f, 0.13f, 0.118f, 0.532f, 0.100f, -0.5f, 0.545f, 0f);
            static readonly Outline Lamp = new Outline(0.440f, 0.534f, 0.010f, 0.860f, 0.560f, 0.020f, 0.888f, 0.630f, 0.016f, 0.850f, 0.640f, 0.012f, 0.450f, 0.596f, 0.010f);
            static readonly Outline Corner = new Outline(0.250f, 0.180f, 0.020f, 0.760f, 0.190f, 0.040f, 0.880f, 0.360f, 0.050f, 0.800f, 0.430f, 0.050f, 0.330f, 0.370f, 0.060f);
            static readonly Outline Screen = new Outline(-0.5f, 0.906f, 0f, 0.38f, 0.902f, 1f, 0.660f, 0.894f, 0.045f, 0.545f, 1.100f, 0.080f, 0.29f, 1.142f, 0.8f, -0.5f, 1.152f, 0f);
            static readonly Outline Line = new Outline(-0.5f, 0.748f, 0f, 0.700f, 0.744f, 0.5f, 0.925f, 0.716f, 0.006f, 0.932f, 0.734f, 0.006f, 0.700f, 0.763f, 0.5f, -0.5f, 0.767f, 0f);
            static readonly Outline Back = new Outline(-0.5f, 0.405f, 0f, 0.600f, 0.405f, 0.12f, 0.840f, 0.470f, 0.080f, 0.885f, 0.690f, 0.050f, 0.700f, 0.728f, 0.4f, -0.5f, 0.734f, 0f);
            static readonly Outline Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.930f, 0.10f, 0f, 0.880f, 0.360f, 0.06f, 0.600f, 0.384f, 0.10f, -0.5f, 0.384f, 0f);
            // from above (|x|, z)
            static readonly Outline Glass = new Outline(0.024f, -0.640f, 0.02f, 0.260f, -0.665f, 0.06f, 0.285f, -0.90f, 0.5f, 0.215f, -1.430f, 0.06f, 0.024f, -1.460f, 0.02f);

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.31f, 0.21f), new Vector2(2.26f, 0.55f), new Vector2(1.94f, 0.70f), new Vector2(1.03f, 0.87f), new Vector2(0.31f, 1.19f), new Vector2(0.03f, 1.21f), new Vector2(-0.51f, 1.15f), new Vector2(-1.69f, 0.90f), new Vector2(-2.15f, 0.82f), new Vector2(-2.24f, 0.39f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.05f, 0.08f, -2.26f), new Vector3(1.05f, 1.25f, 2.33f));
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.93f, 0.58f, 0.80f) }, { "Door_FR", new Vector3(0.93f, 0.58f, 0.80f) }, { "Bonnet", new Vector3(0f, 0.850f, 1.10f) }, { "Rise_Wing", new Vector3(0f, 0.840f, -1.960f) },
            };
            public override (Vector3 by, float turn) Rise => (new Vector3(0f, 0.150f, -0.030f), -6f); public override float AirBrake => 44f; // it stands up under hard braking
            public override Vector3 Eye => new Vector3(-0.375f, 1.000f, -0.040f);
            public override Vector3 HeadLamp => new Vector3(0.66f, 0.590f, 2.05f);
            public override Vector3 TailLamp => new Vector3(0.70f, 0.750f, -2.10f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.100f, 0.480f, -2.246f), new Vector3(0.100f, 0.480f, -2.246f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.060f, aft = lod == 2 ? 0.012f : 0.060f;
                Area(FrontLine(Shoe, 1.9f), CHROME, 0.004f, null, Paint, "shoe", 0.012f, UNDER); Area(FrontLine(ShoeIn, 1.9f), DARK, 0f, null, Tag("shoe"), "grille", 0.012f, CHROME, new Vector3(0, 0, lod == 2 ? -0.010f : -0.045f));
                ClearLamp(FrontLine(Lamp, 1.40f), TRIM, 0.040f, "headlamp"); Area(FrontLine(Corner, 1.55f), DARK, 0.002f, null, Paint, "intake", 0.018f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, 0.18f), 0.017f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.88f - p.y)), 0.016f, "backglass", TRIM); SidePanes(new[] { DoorGlass }, 0.012f);
                if (lod < 2) Area(RearLine(Line, -1.75f), TAIL, 0.002f, Inset(0.002f), Paint, "lamp", 0.006f, TRIM); Area(RearLine(Back, -1.80f), DARK, 0.002f, null, Paint, "net", 0.014f, UNDER, new Vector3(0, 0, aft));
                Area(RearLine(Diffuser, -1.70f), CARBON, 0.002f, null, Paint, "diffuser", 0.014f);
                Area(SideLine(Intake, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.080f), Paint, "sideintake", 0.020f, UNDER);
                Area(Sym(p => Mathf.Max(p.x - (lod == 0 ? 0.0215f : 0.038f), Mathf.Max(Mathf.Abs(p.z + 0.79f) - 1.08f, 0.80f - p.y))), PAINT, 0f, null, Paint, "spine"); // its edges, so that the mesh keeps it
                Area(Sym(p => Mathf.Max(Behind.D(p.z, p.y), Mathf.Min(0.02f - p.x, p.y - 0.80f))), ACCENT, 0f, null, Paint, "behind"); // the second colour
                var skirt = Sym(p => Mathf.Max(p.y - 0.185f, Mathf.Max(p.z - 0.945f, Mathf.Max(-0.925f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, CARBON, 0.002f, null, q => q.mat == PAINT || q.tag == "behind", "skirt", 0.012f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.24f * p.x * p.x - 1.060f) - 0.014f, Mathf.Max(p.x - 0.58f, 0.78f - p.y))), DARK, 0f, null, Paint, "cowl");
                if (lod < 2) { Shut(p => Mathf.Max(p.y - 0.480f, 1.755f - p.z), null, q => Skin(q) && q.mat == PAINT, 0.003f); Area(SideLine(Handle, 0.5f), PAINT, 0f, Inset(0.013f), Paint, "cup", 0.004f); }
                FuelFlap(Fuel, -1); DoorPair(Door, "F", 0.0042f, null, 0.36f);
                // the engine's cover, which stays shut
                Shut(Sym(p => Mathf.Max(p.x - Mathf.Lerp(0.480f, 0.620f, (-0.55f - p.z) / 0.8f), Mathf.Max(p.z + 0.580f, Mathf.Max(-1.840f - p.z, 0.82f - p.y)))), null, q => Skin(q) && (q.mat == PAINT || q.tag == "behind"), 0.004f);
                Bonnet(p => Mathf.Max(p.x - Mathf.Lerp(0.640f, 0.460f, (p.z - 1.05f) / 0.85f), Mathf.Max(1.100f - p.z - 0.24f * p.x * p.x, Mathf.Max(p.z + 0.25f * p.x * p.x - 1.960f, 0.50f - p.y))));
            }

            public override void Materials(Material[] m) { ModernMaterials(m); m[ACCENT] = Shared("darkblue", () => GenAssets.Lit("Car_PaintDark", new Color(0.018f, 0.026f, 0.046f), TextureGen.PaintDetail(), 2f, 0.35f, 0.72f, 0.12f, clearCoat: 1f, clearCoatSmoothness: 0.93f)); m[CLOTH] = Shared("satintrim", () => GenAssets.Lit("Car_TrimSatin", new Color(0.50f, 0.51f, 0.52f), TextureGen.PaintDetail(), 4f, 0.95f, 0.66f, 0.2f)); }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 })
                {
                    // the C: a satin strip proud of the skin, parted at the door's front edge
                    {
                        var l = new List<Vector3>(); int n = lod == 0 ? 72 : lod == 1 ? 30 : 14; for (int i = 0; i <= n; i++) { float u = i / (float)n * (C.Length - 1); int k = Mathf.Min((int)u, C.Length - 2); float f = u - k; Vector2 P(int j) { var (z, y) = C[Mathf.Clamp(j, 0, C.Length - 1)]; return new Vector2(z, y); } Vector2 a = P(k - 1), b = P(k), c = P(k + 1), e = P(k + 2), q = 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - e) * (f * f) + (3f * b - a - 3f * c + e) * (f * f * f)); var h = Hit(new Vector3(sd * 1.5f, q.y, q.x), Vector3.left * sd); l.Add(h + Out(h) * 0.001f); }
                        // a flat band with rounded edges
                        int w = lod == 0 ? 7 : lod == 1 ? 5 : 3; var g = new Vector3[l.Count, w]; var t = new Vector2[l.Count, w]; for (int i = 0; i < l.Count; i++) { var d = (l[Mathf.Min(l.Count - 1, i + 1)] - l[Mathf.Max(0, i - 1)]).normalized; var o = Out(l[i]); var across = Vector3.Cross(d, o).normalized; float wide = 0.0135f * Mathf.Min(1f, Mathf.Min(i, l.Count - 1 - i) / (lod == 2 ? 1f : 4f) + 0.25f); for (int k = 0; k < w; k++) { float s = k / (w - 1f) * 2f - 1f; g[i, k] = l[i] + across * (s * wide) + o * (0.0125f * Mathf.Pow(Mathf.Max(0f, 1f - s * s), 0.45f) - 0.003f); t[i, k] = new Vector2(s * 0.01f, i * 0.03f); } }
                        var mb = In("Body"); int from = mb.v.Count; mb.Grid(CLOTH, g, t); float sum = 0f; for (int i = 0; i < l.Count; i++) sum += Vector3.Dot(mb.n[from + i * w + w / 2], Out(l[i])); if (sum < 0f) mb.FlipFrom(from, CLOTH);
                    }
                    if (lod < 2)
                    {
                        // four square blocks in a row
                        for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(0.505f, 0.815f, i / 3f), y = Mathf.Lerp(0.567f, 0.597f, i / 3f); var h = On(sd * x, y, 0.018f); var q = Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.45f), Vector3.up) * Quaternion.Euler(0, 0, sd * 4f); RoundBox(In("Body"), CHROME, h - q * Vector3.forward * 0.010f, new Vector3(0.062f, 0.041f, 0.018f), q, 0.12f, lod == 0 ? 16 : 8, lod == 0 ? 6 : 4); RoundBox(In("Body"), HEAD, h - q * Vector3.forward * 0.003f, new Vector3(0.050f, 0.031f, 0.012f), q, 0.12f, lod == 0 ? 16 : 8, lod == 0 ? 6 : 4); }
                        foreach (float y in lod == 0 ? new[] { 0.232f, 0.282f, 0.332f } : new[] { 0.255f, 0.315f }) { float x0 = Mathf.Lerp(0.272f, 0.330f, (y - 0.18f) / 0.19f), x1 = Span(Corner, y, 0.014f, 0.6f); var l = new List<Vector3>(); for (int k = 0; k <= 5; k++) l.Add(On(sd * Mathf.Lerp(x0, x1, k / 5f), y, 0.028f)); Slat("Body", UNDER, l, 0.007f, 0.024f, Vector3.forward); }
                    }
                }
                // fine mesh in the horseshoe; the open back: mesh, two dark struts and the glint of the machine behind
                if (lod == 0) { HexMesh("Body", CHROME, ShoeIn, 0.0125f, 0.004f, (x, y) => On(x, y, 0.016f), 0.194f, 0.540f, 0.170f, 0.0016f); HexMesh("Body", UNDER, Back, 0.0260f, 0.006f, (x, y) => Aft(x, y, 0.028f), 0.410f, 0.730f, 0.88f, 0.0034f); }
                else if (lod == 1) { foreach (float y in new[] { 0.25f, 0.32f, 0.39f, 0.46f }) { var l = new List<Vector3>(); float x1 = Span(ShoeIn, y, 0.006f); for (int k = -2; k <= 2; k++) l.Add(On(k / 2f * x1, y, 0.016f)); Slat("Body", CHROME, l, 0.004f, 0.010f, Vector3.forward); } foreach (float y in new[] { 0.46f, 0.53f, 0.60f, 0.67f }) { var l = new List<Vector3>(); float x1 = Span(Back, y, 0.012f); for (int k = -4; k <= 4; k++) l.Add(Aft(k / 4f * x1, y, 0.028f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.back); } }
                { var h = On(0f, 0.500f, 0.002f); Badge("Body", h, Out(h), new Vector2(0.092f, 0.044f), 0.9f, Vector3.up); }
                Lip(0.150f, 0.840f, true, 0.036f, 0.018f, UNDER);
                // the wide pipe in the middle: a flat oval with two bores
                {
                    var mb = In("Body"); var c = new Vector3(0f, 0.480f, lod == 2 ? -2.262f : -2.246f); int seg = lod == 0 ? 48 : lod == 1 ? 20 : 10; var path = new List<Vector3>(); for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2f, x = Mathf.Cos(a), y = Mathf.Sin(a); path.Add(c + new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.62f) * 0.215f, Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.72f) * 0.056f, 0)); }
                    var g = new Vector3[seg + 1, 2]; var t = new Vector2[seg + 1, 2]; for (int i = 0; i <= seg; i++) { g[i, 0] = path[i] + Vector3.forward * 0.12f; g[i, 1] = path[i]; t[i, 0] = new Vector2(i * 0.02f, 0.12f); t[i, 1] = new Vector2(i * 0.02f, 0); } int from = mb.v.Count; mb.Grid(CHROME, g, t); if (Vector3.Dot(mb.n[from + 1], path[0] - c) < 0f) mb.FlipFrom(from, CHROME);
                    if (lod < 2) mb.Tube(CHROME, path, 0.0045f, lod == 0 ? 8 : 4, 1); { int f0 = mb.v.Count; float deep = lod == 2 ? 0.002f : 0.012f; mb.Add(c + Vector3.forward * deep, Vector3.back, Vector2.zero); for (int i = 0; i <= seg; i++) mb.Add(path[i] + Vector3.forward * deep, Vector3.back, new Vector2(path[i].x, path[i].y)); for (int i = 1; i <= seg; i++) mb.TriN(UNDER, f0, f0 + i, f0 + i + 1); }
                    if (lod < 2) foreach (var e in Exhausts) { mb.Tube(CHROME, Circle(e + Vector3.forward * 0.004f, 0.043f, Quaternion.identity, lod == 0 ? 28 : 12), 0.0034f, lod == 0 ? 7 : 4, 1); mb.Disc(DARK, e + Vector3.forward * 0.009f, Vector3.back, 0.043f, lod == 0 ? 28 : 12); }
                }
                if (lod == 2) EndStrip(TAIL, 0.024f, false, true, (0f, 0.757f), (0.350f, 0.756f), (0.600f, 0.755f), (0.760f, 0.748f), (0.880f, 0.734f), (0.925f, 0.725f)); // one line, never broken
                Blade("Rise_Wing", ACCENT, 0.740f, lod == 2 ? 0.8680f : 0.8560f, -1.960f, 0.240f, 0.028f, -3f, -0.130f, 0.026f, 0.84f); if (lod < 2) foreach (int sd in new[] { -1, 1 }) Fin("Rise_Wing", UNDER, sd * 0.340f, 0.022f, new[] { (-1.915f, 0.850f), (-1.990f, 0.842f) }, new[] { (-1.890f, 0.640f), (-1.965f, 0.630f) });
                if (lod < 2) foreach (float x in new[] { -0.70f, -0.46f, -0.22f, 0.22f, 0.46f, 0.70f }) Fin("Body", CARBON, x, 0.012f, new[] { (-1.880f, 0.300f), (-2.175f, 0.372f) }, new[] { (-1.880f, 0.190f), (-2.215f, 0.210f) });
                NumberPlate(0.612f, 0.42f, 0.110f, 0.014f);
                if (lod < 2) EngineBay(-0.660f, -1.500f, 0.32f, 0.44f, 0.880f, CHROME, TRIM, 0.18f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.56f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.906f, -0.58f, 0.020f, q => q.group != "Bonnet" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen" || q.tag == "behind"));
                Handles(Handle, PAINT, "F", 0.013f); DoorMirrors(new Vector2(0.620f, 0.924f), new Vector3(0.200f, 0.118f, 0.115f), PAINT, 0.055f, 0.55f); WiperPair(0.900f, 1.022f, (-0.44f, 0.12f, -0.30f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.828f, df = 0.375f, fl = 0.170f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.375f, seatY = 0.016f, seatZ = 0f, half = 0.812f, tall = 0.90f, dashTop = dt, dashFront = df, dashBack = 0.76f, bulkhead = 0.88f, scuttle = 0.868f, sill = 0.878f, doorFront = 0.80f, doorBack = -0.480f, roof = 1.172f, headerZ = 0.19f, bench = false, shelfBack = -0.58f, wheelR = 0.174f, wheelShape = 2, spokes = new[] { 8f, 172f, 270f }, spokeSub = CLOTH, winder = false, dials = 1, stack = false, tunnel = 0.20f, lever = 0.040f, knob = CHROME });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.56f, -0.560f), new Vector3(1.46f, 0.80f, 0.02f));
                    // the tall narrow console: a thin blade of metal from dash to tunnel with four small round dials, one above the other
                    var a = new Vector3(0, dt - 0.030f, df + 0.010f); var b = new Vector3(0, fl + 0.270f, df - 0.250f); var dn = b - a; var q = Quaternion.LookRotation(Vector3.Cross(dn, Vector3.right).normalized, -dn.normalized); if ((q * Vector3.forward).z > 0f) q = Quaternion.LookRotation(-(q * Vector3.forward), -dn.normalized); RoundBox(mb, CLOTH, (a + b) * 0.5f, new Vector3(0.082f, dn.magnitude, 0.030f), q, 0.25f, 18, 10); RoundBox(mb, INTERIOR, (a + b) * 0.5f - q * Vector3.forward * 0.026f, new Vector3(0.150f, dn.magnitude, 0.044f), q, 0.2f, 18, 8);
                    for (int i = 0; i < 4; i++) { var c = Vector3.Lerp(a, b, 0.17f + i * 0.17f) + q * Vector3.forward * 0.016f; Dish("Body", CHROME, c, q, new[] { (0.0275f, -0.001f), (0.0265f, 0.0060f), (0.0225f, 0.0070f), (0.0215f, 0.0040f) }, 26); mb.Disc(TRIM, c + q * Vector3.forward * 0.0042f, q * Vector3.forward, 0.0218f, 26); mb.Box(HEAD, c + q * new Vector3(0.004f, 0.006f, 0.0050f), new Vector3(0.0018f, 0.018f, 0.0012f)); }
                    // the lit line that parts the seats: up the tunnel, along the roof and down behind, like a C
                    var arc = new List<Vector3>(); foreach (var (z, y) in new[] { (0.170f, 1.142f), (0.000f, 1.160f), (-0.200f, 1.148f), (-0.380f, 1.085f), (-0.480f, 0.960f), (-0.515f, 0.780f), (-0.490f, 0.620f), (-0.400f, 0.500f), (-0.260f, 0.430f) }) arc.Add(new Vector3(0, y, z)); var fine = new List<Vector3>(); for (int i = 0; i <= 40; i++) { float u = i / 40f * (arc.Count - 1); int k = Mathf.Min((int)u, arc.Count - 2); float f = u - k; Vector3 p0 = arc[Mathf.Max(0, k - 1)], p1 = arc[k], p2 = arc[k + 1], p3 = arc[Mathf.Min(arc.Count - 1, k + 2)]; fine.Add(0.5f * (2f * p1 + (p2 - p0) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (f * f) + (3f * p1 - p0 - 3f * p2 + p3) * (f * f * f))); }
                    mb.Tube(INTERIOR, fine, 0.0140f, 8, 1); mb.Tube(HEAD, fine.ConvertAll(p => p + new Vector3(0, p.y > 1.0f ? -0.011f : 0f, 0.0095f)), 0.0060f, 6, 1, new Vector2(0.5f, 0.95f));
                }
                else CabinFar(0.82f, 0.375f, 0.878f, -0.26f, 0.86f, -0.58f);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // thin split spokes, seven of them
            static readonly Outline Wide = new Outline(0.078f, -0.0150f, 0.008f, 0.214f, -0.0520f, 0.011f, 0.232f, 0f, 0.232f, 0.214f, 0.0520f, 0.011f, 0.078f, 0.0150f, 0.008f), Split = new Outline(0.092f, 0f, 0.004f, 0.220f, -0.0170f, 0.007f, 0.232f, 0f, 0.232f, 0.220f, 0.0170f, 0.007f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, Wide, 7, (r, w, r1) => w * 0.74f - 0.028f * Field.Step(0.036f, 0.130f, r) + 0.017f * Field.Step(0.160f, 0.232f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.190f, 0.042f, 0.012f, RIM, 0.009f, true, "", Split);
        }
    }
}
