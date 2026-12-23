using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A01: a long, stone-smooth mid-engined car without one straight crease: an oval nose with a wide
        // low mouth, two slim oval lamps in an opening on each side, a teardrop of a cabin, leaf-shaped
        // mirrors on thin stalks. Four pipes in one ring high in the tail, three round lights in an oval pod
        // on each side. The doors take part of the roof with them; four flaps move on hinges of their own.
        sealed class CarA01 : Coach
        {
            public CarA01(CarSpec s) : base(s)
            {
                Top = new Cv(2.45f, 0.385f, 2.36f, 0.430f, 2.2f, 0.525f, 1.99f, 0.614f, 1.6f, 0.722f, 1.397f, 0.771f, 1.07f, 0.842f, 0.7f, 0.858f, 0.2f, 0.858f, -0.4f, 0.868f, -0.8f, 0.880f, -1.2f, 0.892f, -1.57f, 0.892f, -1.9f, 0.850f, -2.12f, 0.812f, -2.35f, 0.750f);
                Roof = new Cv(0.52f, 1.060f, 0.33f, 1.148f, 0.15f, 1.167f, 0.05f, 1.170f, -0.15f, 1.160f, -0.51f, 1.101f, -0.9f, 1.018f, -1.25f, 0.945f, -1.57f, 0.872f, -1.9f, 0.790f, -2.2f, 0.720f);
                Under = new Cv(2.45f, 0.140f, 1.9f, 0.120f, 1.2f, 0.112f, 0f, 0.110f, -1.2f, 0.116f, -1.8f, 0.180f, -2.3f, 0.260f);
                Plan = new Cv(2.40f, 0.700f, 2.0f, 0.862f, 1.7f, 0.928f, 1.397f, 0.952f, 0.9f, 0.926f, 0.4f, 0.906f, -0.2f, 0.916f, -0.7f, 0.966f, -1.1f, 1.002f, -1.397f, 1.008f, -1.8f, 0.976f, -2.1f, 0.918f, -2.35f, 0.835f);
                Front = new Cv(0.10f, 2.320f, 0.21f, 2.407f, 0.32f, 2.400f, 0.42f, 2.364f, 0.50f, 2.255f, 0.58f, 2.085f, 0.66f, 1.88f);
                Rear = new Cv(0.18f, 2.100f, 0.37f, 2.217f, 0.55f, 2.205f, 0.70f, 2.178f, 0.79f, 2.146f, 0.85f, 2.070f, 0.92f, 1.90f);
                GlassFoot = new Cv(1.1f, 0.630f, 0.5f, 0.705f, 0f, 0.718f, -0.4f, 0.690f, -0.8f, 0.612f, -1.2f, 0.505f, -1.6f, 0.390f, -2.0f, 0.290f); Waist = 0.852f; GlassLean = 0.50f; GlassBulge = 0.016f;
                LineY = 0.640f; UpBow = 0.42f; LowBow = 0.14f; ArchSwell = 0.012f; SwellWide = 0.15f; ArchR = 0.375f; NoseBow = 0.300f; TailBow = 0.160f; RoofCrown = 0.130f; BonnetCrown = 0.030f;
                KTop = 0.080f; KNose = 0.075f; KCorner = 0.170f; KTail = 0.050f; KTailCorner = 0.140f; KRoof = 0.105f; KPillar = 0.075f; KScreen = 0.050f; KWaist = 0.075f; KUnder = 0.050f;
                ScreenLow = new Vector2(1.07f, 0.842f); ScreenHigh = new Vector2(0.33f, 1.148f); ScreenBow = 0.24f; ScreenBulge = 0.016f;
            }
            protected override (int near, int mid, int far) Crisp => (51300, 18000, 3600); protected override float InnerDeep => 0.040f;

            // round wings over the wheels, full hips at the back
            protected override float Deck(float ax, float y, float z)
            {
                float d = base.Deck(ax, y, z), front = Field.Step(0.62f, 1.10f, z) * (1f - Field.Step(1.60f, 2.15f, z)), rear = (1f - Field.Step(-1.0f, -0.45f, z)) * Field.Step(-2.15f, -1.6f, z);
                float u = (ax - 0.790f) / 0.190f, v = (ax - 0.780f) / 0.220f; return d - 0.066f * front * Mathf.Exp(-u * u) - 0.040f * rear * Mathf.Exp(-v * v);
            }
            // a deep channel that climbs across the lower door into the scoop behind it
            static readonly Cv Channel = new Cv(0.95f, 0.290f, 0.5f, 0.330f, 0f, 0.420f, -0.4f, 0.560f, -0.75f, 0.690f, -1.1f, 0.740f);
            protected override float Sculpt(Vector3 p, float d)
            {
                float ax = p.x, y = p.y, z = p.z; if (ax < 0.5f || y > 0.98f || z > 1.0f || z < -1.12f) return d;
                float along = (1f - Field.Step(0.35f, 0.92f, z)) * Field.Step(-1.02f, -0.74f, z); return d + 0.062f * along * Field.Bell(y - Channel[z], 0.170f);
            }

            // ---------------------------------------------------------------- side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.770f, 0.888f, 0.020f, 0.300f, 1.050f, 0.10f, 0.100f, 1.090f, 0.18f, -0.240f, 1.066f, 0.050f, -0.430f, 0.900f, 0.060f);
            static readonly Outline Door = new Outline(0.840f, 0.270f, 0.08f, 0.915f, 0.58f, 0.4f, 0.860f, 0.840f, 0.12f, 0.330f, 1.062f, 0.10f, 0.185f, 1.180f, 0.10f, 0.170f, 1.50f, 0f, -0.360f, 1.50f, 0f, -0.360f, 1.110f, 0.12f, -0.530f, 0.880f, 0.15f, -0.585f, 0.620f, 0.25f, -0.500f, 0.270f, 0.08f);
            static readonly Outline Scoop = new Outline(-0.725f, 0.590f, 0.040f, -0.700f, 0.710f, 0.08f, -0.745f, 0.822f, 0.045f, -0.930f, 0.812f, 0.10f, -1.060f, 0.758f, 0.030f, -0.960f, 0.640f, 0.12f);
            static readonly Outline Fuel = new Outline(-1.270f, 0.800f, 0.055f, -1.385f, 0.800f, 0.055f, -1.385f, 0.910f, 0.055f, -1.270f, 0.910f, 0.055f);
            static readonly Cv Trim = new Cv(1.00f, 0.640f, 0.7f, 0.720f, 0.3f, 0.772f, -0.2f, 0.795f, -0.60f, 0.820f, -0.70f, 0.832f);
            // ---------------------------------------------------------------- front and rear view (|x|, y)
            static readonly Outline Opening = new Outline(0.560f, 0.440f, 0.040f, 0.720f, 0.440f, 0.10f, 0.862f, 0.545f, 0.050f, 0.850f, 0.625f, 0.045f, 0.730f, 0.600f, 0.12f, 0.570f, 0.510f, 0.045f);
            static readonly Outline Mouth = new Outline(-0.5f, 0.196f, 0f, 0.560f, 0.200f, 0.06f, 0.690f, 0.262f, 0.045f, 0.560f, 0.330f, 0.08f, -0.5f, 0.342f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.874f, 0f, 0.36f, 0.872f, 1f, 0.620f, 0.866f, 0.050f, 0.480f, 1.066f, 0.090f, 0.25f, 1.108f, 0.8f, -0.5f, 1.118f, 0f);
            static readonly Outline Pod = new Outline(0.638f, 0.520f, 0.056f, 0.756f, 0.520f, 0.056f, 0.730f, 0.784f, 0.056f, 0.612f, 0.784f, 0.056f);
            static readonly Outline Mesh2 = new Outline(0.240f, 0.462f, 0.025f, 0.590f, 0.466f, 0.040f, 0.570f, 0.590f, 0.040f, 0.205f, 0.578f, 0.040f), Diffuser = new Outline(-0.5f, 0.10f, 0f, 0.900f, 0.10f, 0f, 0.845f, 0.395f, 0.06f, 0.560f, 0.425f, 0.10f, -0.5f, 0.425f, 0f);
            // from above (|x|, z)
            static readonly Outline Glass = new Outline(-0.5f, -0.690f, 0f, 0.310f, -0.715f, 0.10f, 0.300f, -1.05f, 0.6f, 0.215f, -1.470f, 0.10f, -0.5f, -1.520f, 0f);
            static readonly Outline FlapF = new Outline(0.240f, 2.100f, 0.030f, 0.215f, 1.945f, 0.030f, 0.470f, 1.885f, 0.030f, 0.500f, 2.010f, 0.035f), FlapR = new Outline(0.330f, -1.960f, 0.025f, 0.640f, -1.915f, 0.025f, 0.625f, -2.005f, 0.030f, 0.325f, -2.065f, 0.030f);
            static readonly Vector2 Ring = new Vector2(0f, 0.702f); const float RingR = 0.112f;
            static readonly (float x, float y)[] Lights = { (0.692f, 0.580f), (0.684f, 0.652f), (0.677f, 0.724f) }, Ovals = { (0.662f, 0.500f), (0.782f, 0.560f) };

            public override Vector2[] OutlinePoints { get; } = { new Vector2(2.41f, 0.21f), new Vector2(2.36f, 0.42f), new Vector2(1.99f, 0.61f), new Vector2(1.07f, 0.84f), new Vector2(0.33f, 1.15f), new Vector2(0.05f, 1.17f), new Vector2(-0.51f, 1.10f), new Vector2(-1.57f, 0.89f), new Vector2(-2.12f, 0.79f), new Vector2(-2.22f, 0.37f) };
            protected override (Vector3, Vector3) Box => (new Vector3(-1.05f, 0.08f, -2.24f), new Vector3(1.05f, 1.19f, 2.43f));
            public override Vector3 DoorTurn => new Vector3(0f, 0f, -68f); // gullwings
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.050f, 1.160f, -0.08f) }, { "Door_FR", new Vector3(0.050f, 1.160f, -0.08f) }, { "Hatch", new Vector3(0f, 0.760f, -1.93f) }, { "Bonnet", new Vector3(0f, 0.560f, 1.86f) },
                { "Flap_FL", new Vector3(-0.370f, 0.505f, 2.055f) }, { "Flap_FR", new Vector3(0.370f, 0.505f, 2.055f) }, { "Flap_RL", new Vector3(-0.485f, 0.825f, -1.938f) }, { "Flap_RR", new Vector3(0.485f, 0.825f, -1.938f) },
            };
            public override Vector3 Eye => new Vector3(-0.355f, 0.965f, -0.055f);
            public override Vector3 HeadLamp => new Vector3(0.72f, 0.530f, 2.05f);
            public override Vector3 TailLamp => new Vector3(0.69f, 0.660f, -2.10f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.044f, 0.746f, -2.160f), new Vector3(0.044f, 0.746f, -2.160f), new Vector3(-0.044f, 0.658f, -2.174f), new Vector3(0.044f, 0.658f, -2.174f) };

            protected override void Cuts()
            {
                Arches(0.022f); float far = lod == 2 ? -0.012f : -0.050f; Func<Vector3, float> Disc(float x, float y, float r) => Sym(p => Mathf.Max(Mathf.Sqrt((p.x - x) * (p.x - x) + (p.y - y) * (p.y - y)) - r, p.z + 1.8f));
                Area(FrontLine(Opening, 1.55f), DARK, 0.002f, null, Paint, "headlamp", 0.018f, UNDER, new Vector3(0, lod == 2 ? -0.006f : -0.022f, far));
                Area(FrontLine(Mouth, 1.7f), DARK, 0.002f, null, Paint, "intake", 0.018f, UNDER, new Vector3(0, 0, far));
                Pane(FrontLine(Screen, 0.20f), 0.018f, "screen", UNDER); Pane(Sym(p => Mathf.Max(Glass.D(p.x, p.z), 0.86f - p.y)), 0.022f, "backglass", TRIM);
                SidePanes(new[] { DoorGlass }, 0.012f);
                Area(SideLine(Scoop, 0.5f), DARK, 0.002f, Inset(lod == 2 ? 0.018f : 0.075f), Paint, "scoop", 0.018f, UNDER);
                Area(RearLine(Pod, -1.80f), TRIM, 0.003f, Inset(lod == 2 ? 0f : 0.016f), Paint, "pod", 0.014f, UNDER); if (lod == 2) foreach (var (x, y) in Lights) Area(Disc(x, y, 0.034f), TAIL, 0f, null, Tag("pod"), "lamp");
                Area(Disc(0f, Ring.y, RingR), DARK, 0.002f, null, Paint, "ring", 0.020f, UNDER, new Vector3(0, 0, lod == 2 ? 0.010f : 0.055f));
                Area(RearLine(Mesh2, -1.80f), DARK, 0.002f, null, Paint, "mesh", 0.014f, UNDER, new Vector3(0, 0, lod == 2 ? 0.012f : 0.050f));
                Area(RearLine(Diffuser, -1.70f), CARBON, 0.002f, null, Paint, "diffuser", 0.014f);
                var skirt = Sym(p => Mathf.Max(p.y - 0.180f, Mathf.Max(p.z - 0.985f, Mathf.Max(-0.965f - p.z, 0.5f - p.x)))); if (lod < 2) Area(skirt, CARBON, 0.002f, Plate(skirt, 0.012f), Paint, "skirt", 0.016f);
                if (lod < 2) Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + 0.24f * p.x * p.x - 1.090f) - 0.014f, Mathf.Max(p.x - 0.56f, 0.74f - p.y))), DARK, 0f, null, Paint, "cowl");
                FuelFlap(Fuel, -1);
                Shut(Sym(p => Mathf.Max(FlapF.D(p.x, p.z), 0.40f - p.y)), "Flap_F", q => Skin(q) && q.mat == PAINT, 0.004f, 0.012f); Shut(Sym(p => Mathf.Max(FlapR.D(p.x, p.z), 0.60f - p.y)), "Flap_R", q => Skin(q) && q.mat == PAINT, 0.004f, 0.012f); Pair("Flap_F"); Pair("Flap_R");
                DoorPair(Door, "F", 0.0042f, null, 0.048f);
                // the clamshells: the wings go with the bonnet, the hips and the engine's glass with the tail
                Lid(Sym(p => Mathf.Max(0.575f - p.y, Mathf.Max(p.z + 0.500f + 0.20f * p.x * p.x, -1.890f + 0.10f * p.x * p.x - p.z))), "Hatch", "lamp", "pod", "ring");
                Shut(Sym(p => Mathf.Max(0.500f - p.y, Mathf.Max(1.122f - p.z - 0.13f * p.x * p.x, p.z + 0.25f * p.x * p.x - 1.850f))), "Bonnet", q => Skin(q) && q.mat == PAINT, 0.004f, 0.02f);
            }

            public override void Materials(Material[] m)
            {
                ModernMaterials(m); m[ACCENT] = Shared("satintrim", () => GenAssets.Lit("Car_TrimSatin", new Color(0.50f, 0.51f, 0.52f), TextureGen.PaintDetail(), 4f, 0.95f, 0.66f, 0.2f));
                m[CLOTH] = Shared("leathertan", () => GenAssets.Lit("Car_LeatherTan", new Color(0.36f, 0.19f, 0.095f), TextureGen.Fabric(), 9f, 0f, 0.45f, 0.4f));
            }
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimgrey", () => GenAssets.Lit("Car_RimGrey", new Color(0.27f, 0.275f, 0.285f), TextureGen.PaintDetail(), 2f, 0.92f, 0.62f, 0.14f));
            public override bool CentreNut => true;

            // a slim oval lamp: dark shell, bright ring, bowl and clear dome, facing n
            void Oval(Vector3 c, Vector3 n, float a, float b, float tilt)
            {
                var q = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0, 0, tilt); int seg = lod == 0 ? 36 : lod == 1 ? 18 : 10; var mb = In("Body");
                void Shell(int sub, (float k, float z)[] prof, bool lamp)
                {
                    var g = new Vector3[prof.Length, seg]; var t = new Vector2[prof.Length, seg];
                    for (int i = 0; i < prof.Length; i++) for (int j = 0; j < seg; j++) { float w = j / (float)seg * Mathf.PI * 2f, x = Mathf.Cos(w), y = Mathf.Sin(w); float e = b * (prof[i].k - 1f); g[i, j] = c + q * new Vector3(x * Mathf.Max(0f, a + e * (prof[i].k > 0f ? 1f : a / b)), y * Mathf.Max(0f, b + e), prof[i].z); t[i, j] = lamp ? new Vector2(0.5f + x * 0.4f * prof[i].k, 0.42f + y * 0.38f * prof[i].k) : new Vector2(x * a, y * b); }
                    int from = mb.v.Count; mb.Grid(sub, g, t, true); float s = 0f; for (int i = from; i < mb.v.Count; i++) s += Vector3.Dot(mb.n[i], n); if (s < 0f) mb.FlipFrom(from, sub); for (int i = mb.v.Count - seg; i < mb.v.Count; i++) if (prof[prof.Length - 1].k == 0f) mb.n[i] = n;
                }
                if (lod == 2) { Shell(HEAD, new[] { (1f, 0f), (0f, 0.006f) }, true); return; }
                Shell(TRIM, new[] { (1.06f, -0.050f), (1.16f, -0.004f), (1.10f, 0.003f), (1.02f, 0f) }, false); Shell(CHROME, new[] { (1.02f, 0f), (0.96f, 0.003f), (0.90f, -0.002f) }, false);
                Shell(HEAD, new[] { (0.90f, -0.003f), (0.80f, -0.016f), (0.50f, -0.028f), (0f, -0.032f) }, true); foreach (float s in new[] { -0.42f, 0.42f }) Dish("Body", HEAD, c + q * new Vector3(s * a, 0, -0.018f), q, new[] { (b * 0.50f, 0f), (b * 0.42f, 0.008f), (0f, 0.011f) }, lod == 0 ? 20 : 8, _ => new Vector2(0.5f, 0.95f));
                Shell(LENS, new[] { (0.91f, 0f), (0.70f, 0.007f), (0.35f, 0.011f), (0f, 0.012f) }, false);
            }
            // a mirror like a leaf, round end inwards, on a thin bent stalk that grows out of the wing
            void LeafMirror(int sd)
            {
                var mb = In("Body"); var foot = Hit(new Vector3(sd * 0.800f, 1.6f, 0.965f), Vector3.down) - Vector3.up * 0.012f; var hub = new Vector3(sd * 0.925f, 0.992f, 0.800f); var path = new List<Vector3>(); int n = lod == 0 ? 12 : lod == 1 ? 6 : 3;
                for (int i = 0; i <= n; i++) { float t = i / (float)n; path.Add(Vector3.Lerp(Vector3.Lerp(foot, foot + new Vector3(sd * 0.020f, 0.120f, -0.010f), t), Vector3.Lerp(foot + new Vector3(sd * 0.020f, 0.120f, -0.010f), hub, t), t)); }
                mb.Tube(CARBON, path, 0.0095f, lod == 0 ? 12 : 5, 1); int seg = lod == 0 ? 40 : lod == 1 ? 16 : 8, rows = lod == 0 ? 10 : lod == 1 ? 5 : 3; var q = Quaternion.Euler(0, sd * -9f, sd * 8f); var c = hub + new Vector3(sd * 0.045f, 0.006f, 0f);
                Vector3 At(float w, float k, float z) { float x = Mathf.Cos(w), y = Mathf.Sin(w); return c + q * new Vector3(sd * x * 0.108f * k, Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 1f + 0.45f * Mathf.Max(0f, x)) * 0.056f * (1f - 0.22f * x) * k, z); }
                void Skin2(int sub, Func<float, (float k, float z)> of, int r, Vector3 face) { var g = new Vector3[r + 1, seg]; var t = new Vector2[r + 1, seg]; for (int i = 0; i <= r; i++) for (int j = 0; j < seg; j++) { var (k, z) = of(i / (float)r); g[i, j] = At(j / (float)seg * Mathf.PI * 2f, k, z); t[i, j] = sub == PAINT ? CLEAN : new Vector2(g[i, j].x, g[i, j].y); } int from = mb.v.Count; mb.Grid(sub, g, t, true); float s = 0f; for (int i = from; i < mb.v.Count; i++) s += Vector3.Dot(mb.n[i], q * face); if (s < 0f) mb.FlipFrom(from, sub); for (int j = mb.v.Count - seg; j < mb.v.Count; j++) mb.n[j] = q * face; }
                Skin2(PAINT, t => (Mathf.Cos(t * Mathf.PI * 0.5f), -0.018f + 0.082f * Mathf.Sin(t * Mathf.PI * 0.5f)), rows, Vector3.forward); Skin2(TRIM, t => (Mathf.Lerp(1f, 0.90f, t), -0.018f - 0.004f * Mathf.Sin(t * Mathf.PI)), lod == 0 ? 4 : 1, Vector3.back); Skin2(CHROME, t => (Mathf.Lerp(0.90f, 0f, t), -0.0165f), 1, Vector3.back);
            }
            // a dark floor under a flap, so that nothing shows through when it stands open
            void Below(Outline o)
            {
                var p = o.Points; foreach (int sd in new[] { -1, 1 }) { var mb = In("Body"); var g = new Vector3[5, 5]; var t = new Vector2[5, 5]; var m = (p[0] + p[1] + p[2] + p[3]) * 0.25f; for (int i = 0; i < 5; i++) for (int k = 0; k < 5; k++) { var a = Vector2.Lerp(Vector2.Lerp(p[0], p[1], i / 4f), Vector2.Lerp(p[3], p[2], i / 4f), k / 4f); a = m + (a - m) * 1.10f; var h = Hit(new Vector3(sd * a.x, 1.6f, a.y), Vector3.down); g[i, k] = h - Out(h) * 0.024f; t[i, k] = a; } int from = mb.v.Count; mb.Grid(UNDER, g, t); if (mb.n[from + 12].y < 0f) mb.FlipFrom(from, UNDER); }
            }

            protected override void Fittings()
            {
                Vector3 On(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, 2.9f), Vector3.back); return h - Out(h) * under; }
                Vector3 Aft(float x, float y, float under) { var h = Hit(Whole, new Vector3(x, y, -2.9f), Vector3.forward); return h - Out(h) * under; }
                foreach (int sd in new[] { -1, 1 })
                {
                    foreach (var (x, y) in Ovals) { var h = Hit(Whole, new Vector3(sd * x, y, 2.9f), Vector3.back); Oval(h - Vector3.forward * (lod == 2 ? -0.010f : 0.020f), Vector3.Slerp(Vector3.forward, Out(h), 0.35f), 0.056f, 0.027f, sd * 26f); }
                    if (lod < 2) foreach (var (x, y) in Lights)
                    {
                        var h = Aft(sd * x, y, 0.012f); var q = Quaternion.LookRotation(Vector3.Slerp(Vector3.back, Out(h), 0.5f), Vector3.up); int seg = lod == 0 ? 28 : 12; In("Body").Tube(ACCENT, Circle(h, 0.0325f, q, seg), 0.0034f, lod == 0 ? 7 : 4, 1); // three round lights, one above the other
                        Dish("Body", TAIL, h, q, new[] { (0.0315f, -0.001f), (0.0235f, 0.0070f), (0.0140f, 0.0100f), (0f, 0.0110f) }, seg);
                    }
                    LeafMirror(sd);
                    if (lod < 2) foreach (var (z0, z1, g) in new[] { (0.980f, 0.905f, "Body"), (0.892f, -0.572f, sd < 0 ? "Door_FL" : "Door_FR"), (-0.588f, -0.690f, "Body") }) // the metal line along the side, parted at the door
                    {
                        int n = lod == 0 ? Mathf.Max(3, (int)((z0 - z1) * 26f)) : Mathf.Max(2, (int)((z0 - z1) * 10f)); var l = new List<Vector3>(); for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(z0, z1, i / (float)n); l.Add(Hit(new Vector3(sd * 1.4f, Trim[z], z), Vector3.left * sd)); } In(g).Tube(ACCENT, l, 0.0050f, lod == 0 ? 8 : 4, 1);
                    }
                }
                In("Body").Tube(ACCENT, Circle(new Vector3(0, Ring.y, Aft(0, Ring.y, 0f).z - 0.002f), RingR, Quaternion.Euler(Mathf.Atan2(Aft(0, Ring.y + 0.08f, 0f).z - Aft(0, Ring.y - 0.08f, 0f).z, 0.16f) * Mathf.Rad2Deg, 0, 0), lod == 0 ? 56 : lod == 1 ? 24 : 12), 0.0085f, lod == 0 ? 10 : 4, 1); Tailpipes(0.0385f, null, null, ACCENT);
                if (lod == 0) { HexMesh("Body", UNDER, Mouth, 0.0200f, 0.010f, (x, y) => On(x, y, 0.030f), 0.204f, 0.340f, 0.68f, 0.0028f); HexMesh("Body", UNDER, Mesh2, 0.0170f, 0.007f, (x, y) => Aft(x, y, 0.024f), 0.468f, 0.588f, 0.60f, 0.0026f); }
                else if (lod == 1) foreach (float y in new[] { 0.232f, 0.268f, 0.304f }) { float x1 = Span(Mouth, y, 0.012f); var l = new List<Vector3>(); for (int k = -4; k <= 4; k++) l.Add(On(k / 4f * x1, y, 0.028f)); Slat("Body", UNDER, l, 0.008f, 0.014f, Vector3.forward); }
                if (lod < 2)
                {
                    Below(FlapF); Below(FlapR);
                    // leather straps over the edge of the bonnet, each with its buckle
                    foreach (int sd in new[] { -1, 1 }) { var g = new Vector3[9, 4]; var t = new Vector2[9, 4]; for (int i = 0; i < 9; i++) for (int k = 0; k < 4; k++) { float w = new[] { -1f, -0.8f, 0.8f, 1f }[k]; var h = Hit(new Vector3(sd * 0.560f + w * 0.0165f, 1.6f, Mathf.Lerp(1.660f, 1.850f, i / 8f)), Vector3.down); g[i, k] = h + Out(h) * (k == 0 || k == 3 ? -0.004f : 0.0070f); t[i, k] = new Vector2(w * 0.02f, i * 0.024f); } var mb = In("Body"); int from = mb.v.Count; mb.Grid(CLOTH, g, t); if (mb.n[from + 17].y < 0f) mb.FlipFrom(from, CLOTH); var b = Hit(new Vector3(sd * 0.560f, 1.6f, 1.735f), Vector3.down); if (lod == 0) RoundBox(mb, ACCENT, b + Out(b) * 0.0085f, new Vector3(0.042f, 0.006f, 0.030f), Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, Out(b)), Out(b)), 0.3f, 16, 6); }
                    foreach (float x in new[] { -0.46f, -0.28f, -0.10f, 0.10f, 0.28f, 0.46f }) Fin("Body", CARBON, x, 0.010f, new[] { (-1.900f, 0.300f), (-2.170f, 0.395f) }, new[] { (-1.900f, 0.200f), (-2.190f, 0.225f) });
                }
                { var h = Hit(new Vector3(0, 1.4f, 2.170f), Vector3.down); Badge("Body", h, Out(h), new Vector2(0.090f, 0.042f), 0.9f, Vector3.forward); }
                Lip(0.140f, 0.780f, true, 0.040f, 0.016f, CARBON); NumberPlate(0.510f, 0.36f, 0.100f, 0.008f);
                if (lod < 2) EngineBay(-0.640f, -1.560f, 0.44f, 0.42f, 0.875f, ACCENT, CHROME, 0.17f);
                var arches = Here(); Liner(ZF, ArchR + LinerRoom - 0.004f, 0.62f, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.58f, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (lod == 0) Lining(0.860f, -0.60f, 0.020f, q => q.group != "Bonnet" && q.group != "Hatch" && (q.mat == PAINT || q.tag == "frame" || q.tag == "screen"));
                WiperPair(0.862f, 1.055f, (-0.42f, 0.10f, -0.30f));
                var cabin = Here();
                if (lod == 0)
                {
                    float dt = 0.785f, df = 0.375f, fl = 0.166f, tn = 0.27f;
                    StandardCabin(new CabinPlan { floor = fl, seatX = 0.355f, seatY = 0.012f, seatZ = 0.010f, half = 0.775f, tall = 0.88f, dashTop = dt, dashFront = df, dashBack = 0.78f, bulkhead = 0.90f, scuttle = 0.838f, sill = 0.846f, doorFront = 0.82f, doorBack = -0.470f, roof = 1.135f, headerZ = 0.21f, bench = false, shelfBack = -0.56f, wheelR = 0.174f, spokes = new[] { 10f, 170f, 270f }, spokeSub = ACCENT, winder = false, dials = 5, tunnel = tn, lever = 0.055f, cloth = CLOTH, card = CLOTH, knob = ACCENT, pedal = ACCENT });
                    var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.52f, -0.570f), new Vector3(1.40f, 0.70f, 0.02f)); float ty = fl + tn; // the wall to the engine
                    // the gear lever's linkage in the open: two rods between three posts with ball joints
                    foreach (float x in new[] { -0.020f, 0.020f }) mb.Cylinder(ACCENT, new Vector3(x, ty + 0.040f, 0.305f), new Vector3(x, ty + 0.028f, -0.265f), 0.0055f, 0.0055f, 10, true, true);
                    foreach (float z in new[] { 0.29f, 0.01f, -0.25f }) { RoundBox(mb, ACCENT, new Vector3(0, ty + 0.018f, z), new Vector3(0.066f, 0.050f, 0.018f), Quaternion.identity, 0.3f, 16, 6); foreach (float x in new[] { -0.020f, 0.020f }) RoundBox(mb, CHROME, new Vector3(x, ty + 0.036f, z - 0.012f), Vector3.one * 0.020f, Quaternion.identity, 1f, 10, 6); }
                    RoundBox(mb, ACCENT, new Vector3(0, ty + 0.004f, 0.02f), new Vector3(0.130f, 0.010f, 0.62f), Quaternion.identity, 0.2f, 14, 4);
                    // a polished centre panel with a row of toggle switches; bright bezels round the dials; leather straps on the dash
                    var pq = Quaternion.Euler(8f, 0, 0); var pc = new Vector3(0, dt - 0.120f, df - 0.028f); RoundBox(mb, ACCENT, pc, new Vector3(0.205f, 0.118f, 0.010f), pq, 0.18f, 22, 6); for (int i = 0; i < 6; i++) { var c = pc + pq * new Vector3((i - 2.5f) * 0.031f, -0.034f, -0.004f); mb.Cylinder(CHROME, c, c + pq * Vector3.back * 0.006f, 0.0075f, 0.0065f, 12, false, true); mb.Cylinder(CHROME, c, c + pq * new Vector3(0, i % 2 == 0 ? 0.008f : -0.008f, -0.024f), 0.0026f, 0.0040f, 8, false, true); }
                    foreach (float x in new[] { -0.052f, 0.052f }) { var c = pc + pq * new Vector3(x, 0.018f, -0.006f); mb.Cylinder(TRIM, c, c + pq * Vector3.back * 0.004f, 0.028f, 0.028f, 24, false, true); Dial(mb, c + pq * Vector3.back * 0.005f, 0.026f, pq); }
                    var tq = Quaternion.Euler(14f, 0, 0); foreach (var (x, r) in new[] { (-0.148f, 0.021f), (-0.085f, 0.033f), (0f, 0.046f), (0.085f, 0.033f), (0.148f, 0.021f) }) mb.Tube(CHROME, Circle(new Vector3(-0.355f + x, dt - 0.045f, df - 0.015f), r + 0.0035f, tq), 0.0042f, 8, 1);
                    foreach (float x in new[] { 0.20f, 0.52f }) RoundBox(mb, CLOTH, new Vector3(x, dt - 0.115f, df - 0.004f), new Vector3(0.026f, 0.150f, 0.012f), Quaternion.identity, 0.3f, 12, 6);
                }
                else CabinFar(0.78f, 0.355f, 0.835f, -0.26f, 0.85f, -0.56f, CLOTH);
                Tuck(cabin, lod == 2 ? 0.045f : 0.016f);
            }

            // a turbine: thin blades that lean against the turn
            static readonly Outline Window = new Outline(0.076f, -0.0190f, 0.007f, 0.208f, -0.0560f, 0.010f, 0.224f, -0.018f, 0.23f, 0.219f, 0.0210f, 0.010f, 0.078f, 0.0060f, 0.007f), Far = new Outline(0.082f, -0.0230f, 0.008f, 0.206f, -0.0720f, 0.012f, 0.222f, -0.018f, 0.23f, 0.217f, 0.0370f, 0.012f, 0.082f, 0.0100f, 0.008f);
            public override Mesh Wheel(int lod, bool front) => SlottedWheel(lod, front, lod == 0 ? Window : Far, lod == 0 ? 16 : 11, (r, w, r1) => w * 0.72f - 0.026f * Field.Step(0.036f, 0.125f, r) + 0.016f * Field.Step(0.155f, 0.224f, r) + 0.005f * Field.Step(r1 - 0.010f, r1, r), 0.180f, 0.036f, 0.014f, RIM, 0.009f, true);
        }
    }
}
