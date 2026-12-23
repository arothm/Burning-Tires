using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // E01: a tiny two-seat coupe of 1990. Roof in one line from above the driver to an upright
        // chopped tail with two panes and a slim spoiler bar between them; low waist, big glass, a
        // rubber strip along the doors. The numbers follow the car's prompt: OutlinePoints is its
        // side outline, and CarStudio measures the finished surface against it.
        sealed class CarE01 : Model
        {
            public CarE01(CarSpec s) : base(s) { }

            const float ZF = 1.15f, ZR = -1.15f, ArchR = 0.342f;
            // ---------------------------------------------------------------- the outlines
            // side view, on the centre line: nose and bonnet, then the waist under the glass
            static readonly Cv Top = new Cv(1.96f, 0.44f, 1.89f, 0.577f, 1.845f, 0.612f, 1.78f, 0.644f, 1.70f, 0.672f, 1.5f, 0.722f, 1.28f, 0.774f, 0.98f, 0.838f, 0.70f, 0.884f, 0.4f, 0.874f, 0f, 0.868f, -0.6f, 0.866f, -1.2f, 0.861f, -1.6f, 0.853f, -1.9f, 0.847f);
            static readonly Cv Roof = new Cv(0.5f, 1.155f, 0.12f, 1.249f, -0.03f, 1.264f, -0.18f, 1.27f, -0.42f, 1.255f, -0.71f, 1.211f, -1.0f, 1.138f, -1.3f, 1.046f, -1.5f, 0.980f, -1.69f, 0.914f, -1.81f, 0.870f, -1.95f, 0.815f);
            static readonly Cv Under = new Cv(1.95f, 0.228f, 1.5f, 0.205f, 1f, 0.188f, 0f, 0.185f, -1f, 0.19f, -1.5f, 0.225f, -1.9f, 0.262f);
            // the blunt ends: distance ahead (behind) at each height
            static readonly Cv Front = new Cv(0.1f, 1.76f, 0.17f, 1.855f, 0.24f, 1.908f, 0.32f, 1.930f, 0.40f, 1.928f, 0.49f, 1.917f, 0.57f, 1.899f, 0.7f, 1.86f);
            static readonly Cv Rear = new Cv(0.1f, 1.72f, 0.2f, 1.795f, 0.28f, 1.828f, 0.36f, 1.841f, 0.45f, 1.845f, 0.53f, 1.844f, 0.62f, 1.836f, 0.70f, 1.824f, 0.76f, 1.816f, 0.81f, 1.814f, 0.84f, 1.814f, 0.9f, 1.79f, 0.985f, 1.735f, 1.1f, 1.66f);
            // plan view: half width at the waist; section: share of it at each height
            static readonly Cv Plan = new Cv(1.95f, 0.772f, 1.7f, 0.800f, 1.45f, 0.819f, 1.15f, 0.827f, 0.6f, 0.828f, 0f, 0.8295f, -0.6f, 0.8295f, -1.15f, 0.829f, -1.5f, 0.818f, -1.7f, 0.803f, -1.95f, 0.775f);
            static readonly Cv Section = new Cv(0.12f, 0.925f, 0.25f, 0.966f, 0.36f, 0.987f, 0.5f, 0.999f, 0.6f, 1.0f, 0.7f, 0.991f, 0.8f, 0.966f, 0.9f, 0.922f, 1.0f, 0.87f);
            static readonly Cv GlassFoot = new Cv(0.8f, 0.752f, 0.5f, 0.770f, 0f, 0.779f, -0.6f, 0.777f, -1.0f, 0.762f, -1.4f, 0.728f, -1.75f, 0.683f, -1.9f, 0.66f);
            static float Bow(float ax) => (0.11f + 0.15f * ax * ax) * ax * ax;      // the nose in plan
            static float BowR(float ax) => (0.10f + 0.25f * ax * ax) * ax * ax;
            static float Slope(Cv c, float z) { float s = (c[z + 0.01f] - c[z - 0.01f]) / 0.02f; return Mathf.Sqrt(1f + s * s); }

            protected override float Shape(Vector3 p)
            {
                float ax = p.x, y = p.y, z = p.z;
                // lower body
                float zn = z + Bow(ax) * Field.Step(0.9f, 1.75f, z), crown = 0.062f * Mathf.Pow(ax / 0.775f, 2.5f) * (1f - 0.75f * Mathf.SmoothStep(0f, 1f, (zn - 0.55f) / 1.3f)); // flat across the lamps
                float bulge = 0.009f * (1f - Field.Step(0.33f, 0.47f, ax)) * Field.Step(1.80f, 1.55f, zn) * Field.Step(0.6f, 0.75f, zn);
                float top = (y - Top[zn] + crown - bulge) / Slope(Top, zn);
                float tail = Field.Step(-0.85f, -1.75f, z), w = Plan[z] * Section[y] - tail * (0.045f * Field.Step(0.6f, 0.86f, y) + 0.05f * Field.Step(0.8f, 1.02f, y));
                foreach (float za in new[] { ZF, ZR }) { float dz = z - za, dy = y - B.wheelRadius; if (Mathf.Abs(dz) < 0.6f && y > 0.1f) w += 0.007f * Field.Bell(Mathf.Sqrt(dz * dz + dy * dy) - 0.365f, 0.045f) * Field.Step(0.15f, 0.4f, y); }
                w += 0.005f * (1f - Field.Step(0.694f, 0.724f, y)) * Field.Step(0.55f, 0.7f, y);   // the soft line at handle height
                float side = ax - w;
                float lip = 0.008f * Field.Bell(y - 0.226f, 0.022f) * Field.Step(1.3f, 1.6f, z);     // the chin spoiler's edge
                float front = z + Bow(ax) - Front[y] - lip, rear = -z + BowR(ax) - Rear[y];
                side -= lip * 0.6f;
                float ends = Field.Max(side, front, 0.17f);
                float low = Field.Max(Field.Max(ends, top, Mathf.Lerp(0.085f, 0.03f, Field.Step(1.55f, 1.88f, zn + ax * 0.12f))), Under[z] - y, 0.03f);
                // glass house
                float t = (y - 0.89f) / 0.34f, bow = Mathf.Lerp(0.22f, 0.13f, Mathf.Clamp01(t)) * ax * ax;
                float screen = (z + bow - 0.68f) * 0.519f + (y - 0.89f) * 0.8548f - 0.012f * (1f - (2f * t - 1f) * (2f * t - 1f));
                float back = Field.Step(-0.8f, -1.7f, z), roof = (y - Roof[z] + Mathf.Lerp(0.125f, 0.06f, back) * ax * ax) / Slope(Roof, z);
                float k = Mathf.Lerp(0.50f, 0.44f, back), h = Mathf.Clamp01((y - 0.86f) / 0.36f), rise = 0.5f * (y - 0.86f + Mathf.Sqrt((y - 0.86f) * (y - 0.86f) + 0.0004f)), glass = (ax - GlassFoot[z] + k * rise - 0.014f * (1f - (2f * h - 1f) * (2f * h - 1f))) / Mathf.Sqrt(1f + k * k);
                float up = Field.Max(Field.Max(roof, screen, 0.07f), glass, Mathf.Lerp(0.085f, 0.045f, back));
                float all = Field.Min(low, up, Mathf.Lerp(0.018f, 0.12f, Field.Step(-0.55f, -1.2f, z)));
                all = Field.Max(all, rear, Mathf.Lerp(0.17f, 0.05f, Field.Step(0.66f, 0.86f, y)));
                // the spoiler bar: a slim rounded blade across the edge between the two panes
                if (z < -1.5f && y > 0.7f) { float bz = z + 1.752f - 0.5f * BowR(ax), by = y - 0.862f + 0.05f * ax * ax, u = bz * 0.864f + by * 0.504f, v = -bz * 0.504f + by * 0.864f, bar = Mathf.Sqrt(Mathf.Pow(Mathf.Max(0f, Mathf.Abs(u) - 0.052f), 2f) + v * v) - 0.0125f + 0.04f * Field.Step(0.44f, 0.60f, ax); all = Field.Min(all, Mathf.Max(bar, ax - 0.66f), 0.012f); }
                return all;
            }
            protected override (Vector3, Vector3) Box => (new Vector3(-0.86f, 0.16f, -1.86f), new Vector3(0.86f, 1.29f, 1.95f));
            // ---------------------------------------------------------------- the cut lines
            // side view (z, y)
            static readonly Outline DoorGlass = new Outline(0.55f, 0.808f, 0.02f, 0.342f, 0.957f, 0.6f, 0.167f, 1.066f, 0.8f, 0.012f, 1.138f, 0.25f, -0.11f, 1.163f, 0.3f, -0.29f, 1.170f, 1f, -0.612f, 1.150f, 0.012f, -0.573f, 0.838f, 0.02f, 0.0f, 0.828f, 4f);
            static readonly Outline Quarter = new Outline(-0.655f, 0.842f, 0.015f, -1.1f, 0.852f, 2f, -1.525f, 0.880f, 0.012f, -1.35f, 0.966f, 0.8f, -1.13f, 1.040f, 1.2f, -0.91f, 1.098f, 1.2f, -0.690f, 1.138f, 0.015f);
            static readonly Outline Pillar = new Outline(-0.56f, 0.83f, 0f, -0.67f, 0.83f, 0f, -0.704f, 1.152f, 0f, -0.595f, 1.166f, 0f);
            static readonly Outline Door = new Outline(0.706f, 0.74f, 0.25f, 0.688f, 0.822f, 0.012f, 0.545f, 0.838f, 0.04f, 0.357f, 0.990f, 0.6f, 0.183f, 1.098f, 0.8f, 0.025f, 1.168f, 0.25f, -0.10f, 1.192f, 0.3f, -0.29f, 1.200f, 1f, -0.640f, 1.180f, 0.012f, -0.606f, 0.85f, 0.4f, -0.608f, 0.5f, 0.6f, -0.596f, 0.36f, 0.3f, -0.535f, 0.236f, 0.07f, 0.655f, 0.236f, 0.02f, 0.672f, 0.40f, 0.6f);
            static readonly Outline Handle = new Outline(-0.497f, 0.703f, 0.010f, -0.328f, 0.703f, 0.010f, -0.328f, 0.768f, 0.010f, -0.497f, 0.768f, 0.010f);
            static readonly Outline Fuel = new Outline(-0.69f, 0.575f, 0.025f, -0.80f, 0.575f, 0.025f, -0.80f, 0.725f, 0.04f, -0.69f, 0.725f, 0.025f);
            // front view, wrapped round the corner (s, y)
            static readonly Outline Lamp = new Outline(0.428f, 0.556f, 0.012f, 0.440f, 0.648f, 0.014f, 0.72f, 0.655f, 1f, 0.985f, 0.634f, 0.014f, 0.965f, 0.537f, 0.014f, 0.70f, 0.547f, 1f);
            static readonly Outline Bumper = new Outline(-0.5f, 0.589f, 0f, 0.405f, 0.589f, 0.012f, 0.428f, 0.549f, 0.012f, 0.70f, 0.5405f, 1f, 0.97f, 0.529f, 0.3f, 1.9f, 0.529f, 0f, 1.9f, -0.5f, 0f, -0.5f, -0.5f, 0f);
            static readonly Outline Gap = new Outline(-0.5f, 0.580f, 0f, 0.408f, 0.580f, 0.008f, 0.408f, 0.598f, 0.008f, -0.5f, 0.598f, 0f); // the thin slot between the lights
            static readonly Outline Mouth = new Outline(-0.5f, 0.252f, 0f, 0.50f, 0.252f, 0.02f, 0.535f, 0.35f, 0.03f, -0.5f, 0.355f, 0f);
            static readonly Outline Screen = new Outline(-0.5f, 0.899f, 0f, 0.35f, 0.890f, 1f, 0.60f, 0.868f, 0.6f, 0.700f, 0.853f, 0.018f, 0.566f, 1.158f, 0.05f, 0.30f, 1.189f, 1f, -0.5f, 1.202f, 0f);
            // from above (|x|, z)
            static readonly Outline HatchGlass = new Outline(-0.5f, -0.742f, 0f, 0.30f, -0.748f, 1f, 0.503f, -0.762f, 0.05f, 0.553f, -1.2f, 3f, 0.558f, -1.53f, 0.06f, 0.50f, -1.625f, 0.06f, 0.2f, -1.648f, 1f, -0.5f, -1.655f, 0f);
            static readonly Cv HatchSide = new Cv(-0.70f, 0.517f, -1.2f, 0.572f, -1.45f, 0.590f, -1.6f, 0.608f, -1.75f, 0.628f, -1.9f, 0.640f);
            static readonly Outline Sunroof = new Outline(-0.4f, -0.02f, 0.05f, 0.4f, -0.02f, 0.05f, 0.4f, -0.47f, 0.05f, -0.4f, -0.47f, 0.05f);
            // tail, wrapped (s, y)
            static readonly Outline Tail = new Outline(0.275f, 0.568f, 0.012f, 0.90f, 0.568f, 0.012f, 0.90f, 0.674f, 0.012f, 0.275f, 0.674f, 0.012f);
            static readonly Outline Pane = new Outline(-0.5f, 0.704f, 0f, 0.604f, 0.704f, 0.012f, 0.584f, 0.814f, 0.015f, -0.5f, 0.818f, 0f);
            static readonly Outline Plate = new Outline(-0.5f, 0.375f, 0f, 0.27f, 0.375f, 0.02f, 0.285f, 0.505f, 0.02f, -0.5f, 0.505f, 0f);
            static readonly Cv Rubber = new Cv(1f, 0.500f, 0.7f, 0.503f, -0.6f, 0.510f, -1f, 0.513f);
            // distance round the front (rear) corner: the width, then back along the flank
            static float Wrap(Vector3 p) => p.x + Mathf.Max(0f, 1.735f - p.z - 1.25f * (p.y - 0.53f));
            static float WrapR(Vector3 p) => p.x + Mathf.Max(0f, p.z + 1.70f);
            // keeps a line drawn in one view off the surfaces that face away from it
            static float Only(float d, float guard) => Mathf.Max(d, guard);

            Func<Vector3, float> lampLine, tailLine, paneLine, screenLine, hatchLine;

            protected override void Cuts()
            {
                Func<Vector3, float> S(Func<Vector3, float> f) => Sym(f);
                bool paint(Piece q) => q.mat == PAINT;
                foreach (float za in new[] { ZF, ZR }) { float z0 = za; Hole(S(p => { float dy = Mathf.Max(0f, p.y - B.wheelRadius), dz = p.z - z0; return Only(Mathf.Sqrt(dz * dz + dy * dy) - ArchR, 0.5f - p.x); }), 0.02f); }
                Area(S(p => p.y - Under[p.z] - 0.012f), UNDER, tag: "floor");
                // the soft line along the side and the spoiler bar
                foreach (float y0 in new[] { 0.694f, 0.709f, 0.724f }) { float h = y0; Crease(p => Mathf.Abs(p.x) < 0.68f ? 0.05f : p.y - h); }
                foreach (float y0 in new[] { 0.832f, 0.845f, 0.86f }) { float h = y0; Mark(S(p => Mathf.Max(Mathf.Abs(p.y - h + 0.05f * p.x * p.x), Mathf.Max(p.z + 1.68f, p.x - 0.62f)))); }
                // lamps at the front: clear block, amber corner
                lampLine = S(p => Only(Lamp.D(Wrap(p), p.y), 1.3f - p.z));
                Area(lampLine, lod < 2 ? LENS : HEAD, 0.004f, Inset(0.001f), paint, "lamp", 0.02f, TRIM, default, new Vector3(0, 0, -0.036f));
                Area(S(p => 0.668f - Wrap(p)), IND, 0.003f, null, q => q.tag == "lamp", "amber", 0.02f, TRIM);
                // tail band and the upright pane over it
                tailLine = S(p => Only(Tail.D(WrapR(p), p.y), p.z + 1.45f));
                Area(tailLine, TRIM, 0.004f, Inset(0.001f), paint, "tail", 0.02f);
                Area(S(p => Only(Mathf.Max(Tail.D(WrapR(p), p.y) + 0.010f, 0.287f - WrapR(p)), p.z + 1.45f)), TAIL, 0f, Inset(-0.002f), q => q.tag == "tail", "red", 0.006f, TRIM);
                Area(S(p => WrapR(p) - 0.385f), REV, 0f, null, q => q.tag == "red", "white", 0.006f, TRIM);
                Area(S(p => Mathf.Abs(WrapR(p) - 0.72f) - 0.065f), IND, 0f, null, q => q.tag == "red", "amber", 0.006f, TRIM);
                paneLine = S(p => Only(Pane.D(p.x, p.y), p.z + 1.45f));
                Area(paneLine, TRIM, 0.004f, Inset(0.002f), paint, "pane", 0.014f);
                Area(S(p => Only(Pane.D(p.x, p.y) + 0.012f, p.z + 1.45f)), lod < 2 ? GLASS : INTERIOR, 0f, null, q => q.tag == "pane", "paneglass");
                // glass with its black borders
                screenLine = S(p => Only(Screen.D(p.x, p.y), Mathf.Max(-0.1f - p.z, p.z - 0.9f)));
                Area(screenLine, TRIM, 0.004f, Inset(0.003f), paint, "screen");
                Area(S(p => Only(Screen.D(p.x, p.y) + 0.026f, -0.1f - p.z)), GLASS, 0f, null, q => q.tag == "screen", "glass");
                hatchLine = S(p => Only(HatchGlass.D(p.x, p.z), 0.88f - p.y));
                Area(hatchLine, TRIM, 0.004f, Inset(0.002f), paint, "hatchglass");
                Area(S(p => Only(HatchGlass.D(p.x, p.z) + 0.030f, 0.88f - p.y)), GLASS, 0f, null, q => q.tag == "hatchglass", "glass");
                Area(S(p => Only(Mathf.Min(Mathf.Min(DoorGlass.D(p.z, p.y) - 0.022f, Quarter.D(p.z, p.y) - 0.016f), Pillar.D(p.z, p.y)), 0.4f - p.x)), TRIM, 0f, null, paint, "frame");
                Area(S(p => Only(Mathf.Min(DoorGlass.D(p.z, p.y), Quarter.D(p.z, p.y)), 0.4f - p.x)), GLASS, 0.002f, Inset(0.004f), q => q.tag == "frame", "glass", 0.008f, TRIM, default, new Vector3(-0.024f, 0, 0));
                Area(S(p => Only(Sunroof.D(p.x, p.z), 1f - p.y)), TRIM, 0f, Inset(0.001f), paint, "seal");
                Area(S(p => Only(Sunroof.D(p.x, p.z) + 0.012f, 1f - p.y)), GLASS, 0.003f, Inset(-0.001f), q => q.tag == "seal", "sunroof", 0.012f);
                // the scuttle between bonnet and windscreen
                Area(S(p => Only(Mathf.Abs(p.z + 0.2f * p.x * p.x - 0.712f) - 0.034f, Mathf.Max(p.x - 0.705f, 0.75f - p.y))), DARK, 0f, null, paint, "cowl");
                // openings under the bumper
                Area(S(p => Only(Mouth.D(p.x, p.y), 1.4f - p.z)), DARK, 0.001f, null, paint, "mouth", 0.001f, -1, new Vector3(0, 0, -0.05f));
                Area(S(p => Only(Gap.D(p.x, p.y), 1.4f - p.z)), DARK, 0.001f, null, paint, "slot", 0.001f, -1, new Vector3(0, 0, -0.022f));
                Area(S(p => Only(Plate.D(p.x, p.y), p.z + 1.4f)), PAINT, 0.001f, null, paint, "plate", 0.001f, -1, new Vector3(0, 0, 0.016f));
                // the rubber strip along the doors, from arch to arch

                if (lod < 2)
                {
                    Func<Vector3, float> rub = S(p => Mathf.Max(Mathf.Abs(p.y - Rubber[p.z]) - 0.017f, Only(Mathf.Abs(p.z - 0.012f) - 0.755f, 0.5f - p.x)));
                    Area(rub, UNDER, 0.001f, Raised(rub, 0.0085f, 0.012f), paint, "rubber", 0.004f);
                    Area(S(p => Only(Handle.D(p.z, p.y), 0.5f - p.x)), TRIM, 0.002f, Raised(S(p => Handle.D(p.z, p.y)), 0.004f, 0.005f), paint, "handle", 0.008f);
                    Area(S(p => Only(Handle.D(p.z, p.y) + 0.013f, 0.5f - p.x)), DARK, 0.001f, null, q => q.tag == "handle", "pocket", 0.001f, -1, new Vector3(-0.020f, 0, 0));
                }
                // shut lines
                bool body(Piece q) => q.group == "Body" && q.tag != "seal" && q.tag != "floor";
                bool skin(Piece q) => body(q) && (q.mat == PAINT || q.tag == "rubber");
                Shut(S(p => Only(Bumper.D(Wrap(p), p.y), 1.12f - p.z)), "BumperF", skin);
                Shut(S(p => Mathf.Max(p.y - 0.556f, p.z + 1.1f)), "BumperR", skin);
                Shut(p => p.x < 0f ? Only(Fuel.D(p.z, p.y), 0.5f + p.x) : 0.5f, null, q => body(q) && q.mat == PAINT, 0.003f);
                Func<Vector3, float> door = S(p => Only(Door.D(p.z, p.y), 0.36f - p.x));
                Shut(door, "Door", body, 0.0042f, 0.018f);
                Then(() => { foreach (var q in pieces.ToArray()) if (q.group == "Door") { pieces.Remove(q); foreach (int sd in new[] { -1, 1 }) { int side = sd; pieces.Add(new Piece { s = q.s.Where(c => c.x * side > 0f), mat = q.mat, group = side < 0 ? "Door_FL" : "Door_FR", noFold = q.noFold, edge = q.edge, edgeSub = q.edgeSub, tag = q.tag }); } } });
                Shut(S(p => Mathf.Max(p.x - HatchSide[p.z], Mathf.Max(p.z + 0.722f, 0.690f - p.y))), "Hatch", q => body(q) && q.tag != "tail" && q.mat != TAIL, 0.0042f, 0.018f);
                Shut(S(p => Mathf.Max(p.x - Mathf.Lerp(0.722f, 0.655f, (p.z - 0.72f) / 1.03f), Mathf.Max(0.7455f - p.z - 0.2f * p.x * p.x, Mathf.Max(0.55f - p.y, 0.6f - p.z)))), "Bonnet", q => body(q) && q.mat == PAINT, 0.004f, 0.02f);
                Then(() => { foreach (var q in pieces) if (q.group == "BumperF" || q.group == "BumperR") q.group = "Body"; else if (q.tag == "sunroof") q.group = "Sunroof"; });
            }
            // the prompt's side outline on the centre line (z, y)
            public override Vector2[] OutlinePoints { get; } = { new Vector2(1.93f, 0.32f), new Vector2(1.89f, 0.57f), new Vector2(1.70f, 0.67f), new Vector2(0.68f, 0.89f), new Vector2(0.12f, 1.23f), new Vector2(-0.18f, 1.27f), new Vector2(-0.71f, 1.21f), new Vector2(-1.69f, 0.91f), new Vector2(-1.81f, 0.84f), new Vector2(-1.84f, 0.36f) };
            protected override float ArchGap(Vector3 p) { float dy = Mathf.Max(0f, p.y - B.wheelRadius), dz = p.z - ZF; return ArchR - 0.004f - Mathf.Sqrt(dz * dz + dy * dy); }
            // an outline drawn in by d and stopped at |x| = side
            static float Outlined(Outline o, float x, float y, float d, float side) => Mathf.Max(o.D(x, y) + d, x - side);

            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>
            {
                { "Door_FL", new Vector3(-0.80f, 0.55f, 0.66f) }, { "Door_FR", new Vector3(0.80f, 0.55f, 0.66f) },
                { "Hatch", new Vector3(0f, 1.20f, -0.73f) }, { "Bonnet", new Vector3(0f, 0.86f, 0.75f) }, { "Sunroof", new Vector3(0f, 1.25f, -0.03f) },
            };
            public override Vector3 HeadLamp => new Vector3(0.55f, 0.60f, 1.76f);
            public override Vector3 TailLamp => new Vector3(0.58f, 0.622f, -1.80f);
            public override Vector3[] Exhausts => new[] { new Vector3(-0.44f, 0.236f, -1.838f) };
            public override void WheelMaterials(Material[] m) => m[RIM] = Shared("rimsilver", () => GenAssets.Lit("Car_RimSilver", new Color(0.56f, 0.57f, 0.585f), TextureGen.PaintDetail(), 2f, 0.97f, 0.62f, 0.15f));
            // lamps of the eighties: ribbed clear glass, a bright bowl, one bulb
            public override void Materials(Material[] m)
            {
                m[GLASS] = Shared("glass80", () => Transparent(GenAssets.Lit("Car_GlassGreenGrey", new Color(0.075f, 0.095f, 0.088f), null, 1f, 0f, 0.95f), 0.42f)); m[PAINT].SetFloat("_DetailNormalMapScale", 0.12f);
                m[INTERIOR] = Shared("interior80", () => GenAssets.Lit("Car_InteriorCharcoal", new Color(0.19f, 0.19f, 0.2f), TextureGen.Fabric(), 6f, 0f, 0.5f, 0.6f));
                m[LENS] = Shared("lens80", () => Transparent(GenAssets.Lit("Car_LampLensRibbed", new Color(0.30f, 0.31f, 0.32f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.2f), 0.2f));
                m[HEAD] = Shared("head80", () => Emissive(GenAssets.Lit("Car_LampReflector", new Color(0.88f, 0.89f, 0.9f), TextureGen.LampRibs(), 1f, 0.15f, 0.8f, 0.4f), Color.black, TextureGen.LampGlow(true)));
                m[TAIL] = Shared("tail80", () => Emissive(GenAssets.Lit("Car_LampTailRibbed", new Color(0.62f, 0.022f, 0.025f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.3f), Color.black, TextureGen.LampGlow(false)));
                m[IND] = Shared("ind80", () => Emissive(GenAssets.Lit("Car_LampAmberRibbed", new Color(0.95f, 0.36f, 0.03f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.3f), Color.black, null));
                m[REV] = Shared("rev80", () => Emissive(GenAssets.Lit("Car_LampClearRibbed", new Color(0.78f, 0.79f, 0.8f), TextureGen.LampRibs(), 9f, 0.25f, 0.95f, 0.3f), Color.black));
            }
            // ---------------------------------------------------------------- fitted parts
            protected override void Fittings()
            {
                var I = Quaternion.identity;
                if (lod < 2)
                {
                    // bowl and bulb behind the headlamp glass
                    foreach (var q in pieces.ToArray())
                        if (q.tag == "lamp" && q.mat == LENS)
                        {
                            // the fluted bright reflector (its patch of the lamp texture glows a little with the lamp on)
                            var bowl = q.s.Moved(new Vector3(0, 0, -0.030f)); bowl.Emit(In("Body"), HEAD, (p, n) => LampUV(p));
                        }
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var c = Hit(new Vector3(sd * 0.555f, 0.602f, 2.4f), Vector3.back) + new Vector3(0, -0.004f, -0.026f);
                        int uv0 = In("Body").uv.Count; Pad("Body", HEAD, c, new Vector3(0.036f, 0.036f, 0.030f), 0.9f); for (int i = uv0; i < In("Body").uv.Count; i++) In("Body").uv[i] = new Vector2(0.5f, 0.95f);
                        Bead("Body", CHROME, Circle(c + new Vector3(0, 0, -0.004f), 0.024f, Quaternion.LookRotation(Out(Hit(c + Vector3.forward * 0.5f, Vector3.back)))), 0.0035f);
                    }
                }
                Liner(ZF, ArchR + LinerRoom - 0.004f, 0.52f, Flank); Liner(ZR, ArchR + LinerRoom - 0.004f, 0.52f, Flank);
                if (lod == 0) Lining(0.80f, -1.66f, 0.022f, q => q.mat == PAINT || q.mat == TRIM && (q.tag == "frame" || q.tag == "screen" || q.tag == "hatchglass"));
                // dark space behind the upright pane
                foreach (var q in pieces.ToArray()) if (q.tag == "paneglass" && lod < 2) q.s.Moved(new Vector3(0, 0, 0.035f)).Emit(In(q.group), INTERIOR, (p, n) => new Vector2(p.x, p.y));
                if (lod < 2) { var h = In("Hatch"); for (int i = 0; i < 9; i++) { float x = -0.592f + 1.184f * i / 8f, z = -1.812f + BowR(Mathf.Abs(x)) + 0.036f; if (i == 0 || i == 8) h.Box(INTERIOR, new Vector3(x * 0.995f, 0.757f, z), new Vector3(0.006f, 0.1f, 0.05f)); else foreach (float y in new[] { 0.708f, 0.806f }) h.Box(INTERIOR, new Vector3(x, y, z), new Vector3(0.150f, 0.006f, 0.05f)); } }
                if (lod == 2) SideFar(); Exhaust(); Mirrors(); Badges(); Wipers();
                if (lod == 0) Cabin(); else CabinFar();
            }
            float Flank(float y, float z) => Mathf.Abs(Hit(new Vector3(1.2f, Mathf.Clamp(y, 0.24f, 0.7f), z), Vector3.left).x);

            static List<Vector3> Circle(Vector3 c, float r, Quaternion q) { var l = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f; l.Add(c + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); } return l; }

            protected override Vector2 UV(Piece q, Vector3 p, Vector3 n) => q.mat == HEAD ? LampUV(p) : base.UV(q, p, n);
            static Vector2 LampUV(Vector3 p) => new Vector2(0.5f + (Mathf.Abs(p.x) - 0.555f) * 3.4f, Mathf.Clamp((p.y - 0.550f) * 8f, 0.02f, 0.86f));

            void Exhaust()
            {
                var mb = In("Body"); int seg = lod == 0 ? 24 : 8;
                foreach (var e in Exhausts)
                {
                    var a = e + new Vector3(0, 0, 0.2f); mb.Cylinder(CHROME, a, e, 0.0225f, 0.0225f, seg, false, false);
                    if (lod > 0) { mb.Disc(DARK, e, Vector3.back, 0.0225f, seg); continue; }
                    mb.Cylinder(UNDER, a, e, 0.0195f, 0.0195f, seg, true, false, true); mb.Disc(CHROME, e, Vector3.back, 0.0225f, seg, null, 0.0195f);
                }
                if (lod == 0) RoundBox(mb, CHROME, new Vector3(-0.42f, 0.25f, -1.52f), new Vector3(0.34f, 0.12f, 0.36f), Quaternion.identity, 0.4f, 20, 8); // silencer
                // the invented number plate in its recess
                mb.Patch(PLATE, (u, v) => { var q = Hit(new Vector3(Lerp(0.155f, -0.155f, u), Lerp(0.385f, 0.49f, v), -2.4f), Vector3.forward); q.z = -1.8375f; return q; }, 4, 1, Vector3.back, 0f);
            }

            void Mirrors()
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    string g = sd < 0 ? "Door_FL" : "Door_FR"; var foot = Hit(new Vector3(sd * 1.3f, 0.866f, 0.415f), Vector3.left * sd);
                    // the black triangle in the corner of the window carries the arm
                    if (lod == 0) { var tri = new Outline(0.553f, 0.808f, 0.006f, 0.367f, 0.943f, 0.01f, 0.360f, 0.822f, 0.01f); int side = sd; var mb = In(g); Patch(mb, UNDER, tri, side, 0.007f); }
                    Pad(g, UNDER, foot + new Vector3(sd * 0.035f, 0.004f, -0.005f), new Vector3(0.11f, 0.05f, 0.085f), 0.5f);
                    var q = Quaternion.Euler(0, sd * -7f, 0); var c = foot + new Vector3(sd * 0.128f, 0.022f, 0.004f);
                    Pad(g, UNDER, c, new Vector3(0.186f, 0.118f, 0.098f), 0.42f, q, 26, 14);
                    if (lod == 0) Pad(g, CHROME, c + q * new Vector3(0, 0, -0.0455f), new Vector3(0.160f, 0.094f, 0.012f), 0.28f, q, 22, 6);
                }
            }
            // a flat trim laid on the side of the car, given in the side view
            void Patch(MeshBuilder mb, int sub, Outline o, int side, float lift)
            {
                var pts = new List<Vector3>(); Vector2 mid = Vector2.zero; foreach (var p in o.Points) mid += p; mid /= o.Points.Count;
                Vector3 At(Vector2 p) { var h = Hit(new Vector3(side * 1.3f, p.y, p.x), Vector3.left * side); return h + Out(h) * lift; }
                int c = mb.Add(At(mid), Out(At(mid)), CLEAN), first = mb.v.Count, n = o.Points.Count;
                foreach (var p in o.Points) { var h = At(p); mb.Add(h, Out(h), CLEAN); }
                for (int i = 0; i < n; i++) mb.TriN(sub, c, first + i, first + (i + 1) % n);
                foreach (var p in o.Points) pts.Add(At(p) - Out(At(p)) * 0.004f); pts.Add(pts[0]); mb.Tube(sub, pts, 0.0045f, 6, 1, CLEAN);
            }

            // the rubber strip and the door handle of the farthest model
            void SideFar()
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var l = new List<Vector3>(); for (int i = 0; i <= 5; i++) { float z = Lerp(-0.74f, 0.76f, i / 5f); l.Add(Hit(new Vector3(sd * 1.3f, Rubber[z], z), Vector3.left * sd)); }
                    In("Body").Tube(UNDER, l, 0.016f, 4, 1, CLEAN);
                    var h = Hit(new Vector3(sd * 1.3f, 0.735f, -0.41f), Vector3.left * sd); In("Body").Box(TRIM, h, new Vector3(0.012f, 0.062f, 0.165f));
                }
            }

            void Badges()
            {
                if (lod > 0) return;
                // empty badge shapes: a frame on the bonnet's edge and one between the tail lights
                var h = Hit(new Vector3(0, 1.4f, 1.802f), Vector3.down); var n = Out(h); var q = Quaternion.LookRotation(n, Vector3.up);
                RoundBox(In("Bonnet"), CHROME, h + n * 0.003f, new Vector3(0.062f, 0.050f, 0.010f), q, 0.25f, 24, 6); RoundBox(In("Bonnet"), TRIM, h + n * 0.0065f, new Vector3(0.050f, 0.038f, 0.006f), q, 0.25f, 24, 6);
                var r = Hit(new Vector3(0, 0.628f, -2.4f), Vector3.forward); var m = Out(r); var w = Quaternion.LookRotation(m, Vector3.up);
                RoundBox(In("Body"), CHROME, r + m * 0.003f, new Vector3(0.056f, 0.046f, 0.009f), w, 0.25f, 24, 6); RoundBox(In("Body"), TRIM, r + m * 0.0055f, new Vector3(0.045f, 0.035f, 0.006f), w, 0.25f, 24, 6);
            }

            void Wipers()
            {
                if (lod > 1) return;
                Vector3 On(float x, float y, float lift) { var q = Hit(new Vector3(x, y + 0.55f, 0.685f + 0.32f), new Vector3(0, -0.865f, -0.5f).normalized); return q + Out(q) * lift; }
                foreach (var (x0, x1, px) in new[] { (-0.62f, -0.05f, -0.06f), (-0.02f, 0.56f, 0.50f) })
                {
                    var blade = new List<Vector3>(); var arm = new List<Vector3>();
                    for (int i = 0; i <= 10; i++) { float t = i / 10f; blade.Add(On(Lerp(x0, x1, t), 0.926f + 0.012f * t, 0.012f)); }
                    for (int i = 0; i <= 6; i++) { float t = i / 6f; arm.Add(On(Lerp(px, (x0 + x1) / 2f, t), Lerp(0.900f, 0.933f, t), Lerp(0.02f, 0.024f, t))); }
                    Bead("Body", TRIM, blade, 0.006f, 5); Bead("Body", TRIM, arm, 0.0055f, 5);
                }
            }
            // ---------------------------------------------------------------- the cabin (left-hand drive, two seats)
            void CabinFar()
            {
                var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, 0.80f, -0.35f), new Vector3(1.40f, 0.03f, 2.1f));
                if (lod == 1) foreach (int sd in new[] { -1, 1 }) { Pad("Body", INTERIOR, new Vector3(sd * 0.36f, 0.86f, -0.44f), new Vector3(0.46f, 0.30f, 0.16f)); Pad("Body", INTERIOR, new Vector3(sd * 0.36f, 1.05f, -0.52f), new Vector3(0.24f, 0.14f, 0.09f)); }
            }

            void Cabin()
            {
                var mb = In("Body"); var I = Quaternion.identity; const float floor = 0.26f, dx = 0.365f;
                mb.Box(INTERIOR, new Vector3(0, 0.50f, 0.78f), new Vector3(1.36f, 0.56f, 0.02f), 1f); // bulkhead
                mb.Box(INTERIOR, new Vector3(0, floor - 0.02f, 0.05f), new Vector3(1.36f, 0.04f, 1.5f), 1f);
                // load floor behind the seats, stepped up over the tank, and the trim up to the glass
                RoundBox(mb, INTERIOR, new Vector3(0, 0.52f, -1.18f), new Vector3(1.16f, 0.14f, 1.02f), I, 0.12f, 28, 8);
                RoundBox(mb, INTERIOR, new Vector3(0, 0.44f, -0.70f), new Vector3(1.24f, 0.36f, 0.10f), I, 0.15f, 24, 8);
                RoundBox(mb, INTERIOR, new Vector3(0, 0.60f, -1.67f), new Vector3(1.10f, 0.18f, 0.05f), I, 0.2f, 24, 8);
                foreach (int sd in new[] { -1, 1 })
                {
                    mb.Box(INTERIOR, new Vector3(sd * 0.665f, 0.63f, -1.12f), new Vector3(0.05f, 0.42f, 1.0f), 1f);
                    RoundBox(mb, INTERIOR, new Vector3(sd * 0.60f, 0.62f, -1.16f), new Vector3(0.16f, 0.30f, 0.62f), I, 0.4f, 18, 8);  // over the wheel
                    mb.Box(INTERIOR, new Vector3(sd * 0.665f, 0.800f, -1.02f), new Vector3(0.12f, 0.02f, 0.66f), 1f);
                    RoundBox(mb, INTERIOR, new Vector3(sd * 0.655f, 0.235f, 0.04f), new Vector3(0.12f, 0.10f, 1.2f), I, 0.3f, 14, 8); // sill
                    mb.Box(INTERIOR, new Vector3(sd * 0.70f, 0.50f, 0.735f), new Vector3(0.03f, 0.54f, 0.13f), 1f);                      // foot of the A-pillar
                    // the door's inside: card, armrest, pull, window winder
                    string g = sd < 0 ? "Door_FL" : "Door_FR"; var d = In(g);
                    RoundBox(d, INTERIOR, new Vector3(sd * 0.722f, 0.555f, 0.03f), new Vector3(0.05f, 0.56f, 1.18f), I, 0.12f, 22, 10);
                    RoundBox(d, INTERIOR, new Vector3(sd * 0.735f, 0.822f, 0.0f), new Vector3(0.075f, 0.028f, 1.10f), I, 0.3f, 16, 6);
                    RoundBox(d, INTERIOR, new Vector3(sd * 0.68f, 0.60f, -0.10f), new Vector3(0.08f, 0.06f, 0.46f), I, 0.4f, 16, 8);
                    RoundBox(d, TRIM, new Vector3(sd * 0.692f, 0.73f, 0.26f), new Vector3(0.018f, 0.035f, 0.10f), I, 0.4f, 12, 6);
                    d.Cylinder(DARK, new Vector3(sd * 0.698f, 0.42f, 0.42f), new Vector3(sd * 0.69f, 0.42f, 0.42f), 0.075f, 0.072f, 24, false, true);
                    Bucket(mb, new Vector3(sd * dx, floor, -0.26f));
                }
                // dashboard: a deep top pad that runs up to the glass, a slim lower roll, the centre stack
                RoundBox(mb, INTERIOR, new Vector3(0, 0.765f, 0.57f), new Vector3(1.36f, 0.10f, 0.36f), I, 0.28f, 30, 10);
                RoundBox(mb, INTERIOR, new Vector3(0, 0.79f, 0.71f), new Vector3(1.12f, 0.07f, 0.22f), I, 0.35f, 26, 8);
                RoundBox(mb, INTERIOR, new Vector3(0.20f, 0.665f, 0.52f), new Vector3(0.98f, 0.17f, 0.26f), I, 0.25f, 26, 8);
                RoundBox(mb, INTERIOR, new Vector3(-dx, 0.63f, 0.56f), new Vector3(0.62f, 0.14f, 0.26f), I, 0.25f, 22, 8);
                RoundBox(mb, INTERIOR, new Vector3(0, 0.50f, 0.46f), new Vector3(0.27f, 0.52f, 0.30f), Quaternion.Euler(-14f, 0, 0), 0.16f, 22, 10);
                RoundBox(mb, INTERIOR, new Vector3(0, 0.36f, 0.02f), new Vector3(0.21f, 0.20f, 0.90f), I, 0.25f, 18, 8);
                Quaternion face = Quaternion.Euler(-14f, 0, 0);
                foreach (float y in new[] { 0.70f, 0.635f, 0.57f, 0.505f }) RoundBox(mb, y > 0.69f ? DARK : TRIM, new Vector3(0, y, 0.315f + (y - 0.5f) * 0.25f), new Vector3(0.21f, 0.05f, 0.016f), face, 0.2f, 18, 6);
                foreach (float x in new[] { -0.60f, 0.62f }) RoundBox(mb, DARK, new Vector3(x, 0.71f, 0.415f), new Vector3(0.10f, 0.055f, 0.03f), I, 0.2f, 14, 6);
                // instrument binnacle: hood, dark glass, three dials
                RoundBox(mb, INTERIOR, new Vector3(-dx, 0.845f, 0.50f), new Vector3(0.40f, 0.05f, 0.22f), I, 0.4f, 24, 8);
                RoundBox(mb, TRIM, new Vector3(-dx, 0.775f, 0.465f), new Vector3(0.36f, 0.115f, 0.03f), Quaternion.Euler(-18f, 0, 0), 0.25f, 22, 8);
                foreach (var (x, r) in new[] { (-0.115f, 0.042f), (0f, 0.047f), (0.115f, 0.038f) })
                {
                    var c = new Vector3(-dx + x, 0.777f, 0.4465f); var fq = Quaternion.Euler(-18f, 0, 0); mb.Tube(CHROME, Circle(c, r, fq), 0.0018f, 5, 1);
                    for (int i = 0; i < 9; i++) { float an = Mathf.Deg2Rad * (-120f + i * 30f); var dv = new Vector3(Mathf.Sin(an), Mathf.Cos(an), 0); mb.Cylinder(PLATE, c + fq * (dv * r * 0.78f) - Vector3.forward * 0.001f, c + fq * (dv * r * 0.92f) - Vector3.forward * 0.001f, 0.0011f, 0.0011f, 4, false, false, false, new Vector2(0.5f, 0.12f)); }
                    mb.Cylinder(IND, c - Vector3.forward * 0.003f, c + fq * new Vector3(-r * 0.62f, -r * 0.42f, -0.003f), 0.0014f, 0.0008f, 4);
                }
                // steering wheel: thin rim, three spokes, padded middle; column and stalks
                var wc = new Vector3(-dx, 0.735f, 0.265f); var wr = Quaternion.Euler(-27f, 0, 0); mb.Tube(INTERIOR, Circle(wc, 0.183f, wr), 0.0135f, 10, 1);
                RoundBox(mb, INTERIOR, wc + wr * new Vector3(0, -0.012f, 0.022f), new Vector3(0.16f, 0.105f, 0.045f), wr, 0.45f, 20, 8);
                foreach (float a in new[] { 8f, 172f, 270f }) RoundBox(mb, INTERIOR, wc + wr * (Quaternion.Euler(0, 0, a) * new Vector3(0.115f, 0, 0.012f)), new Vector3(0.14f, 0.034f, 0.016f), wr * Quaternion.Euler(0, 0, a), 0.4f, 14, 6);
                mb.Cylinder(INTERIOR, wc + wr * new Vector3(0, 0, 0.03f), wc + wr * new Vector3(0, 0, 0.27f), 0.04f, 0.05f, 16);
                foreach (float s in new[] { -1f, 1f }) mb.Cylinder(TRIM, wc + wr * new Vector3(s * 0.04f, 0.01f, 0.075f), wc + wr * new Vector3(s * 0.155f, 0.03f, 0.06f), 0.0055f, 0.0075f, 8, false, true);
                // gear lever in its boot, handbrake, pedals, mirror, visors
                mb.Cylinder(INTERIOR, new Vector3(0, 0.45f, 0.10f), new Vector3(0, 0.53f, 0.09f), 0.052f, 0.018f, 16); mb.Cylinder(CHROME, new Vector3(0, 0.52f, 0.09f), new Vector3(0, 0.60f, 0.08f), 0.006f, 0.006f, 8);
                RoundBox(mb, TRIM, new Vector3(0, 0.622f, 0.078f), new Vector3(0.044f, 0.062f, 0.044f), I, 0.75f, 14, 8);
                RoundBox(mb, INTERIOR, new Vector3(0.045f, 0.50f, -0.20f), new Vector3(0.032f, 0.036f, 0.26f), Quaternion.Euler(-16f, 0, 0), 0.4f, 12, 6);
                for (int i = 0; i < 3; i++) RoundBox(mb, TRIM, new Vector3(-dx + (i - 1) * 0.085f, 0.36f, 0.66f), new Vector3(0.05f, 0.065f, 0.012f), Quaternion.Euler(25f, 0, 0), 0.3f, 10, 6);
                RoundBox(mb, TRIM, new Vector3(0, 1.145f, 0.10f), new Vector3(0.215f, 0.058f, 0.028f), Quaternion.Euler(6f, 0, 0), 0.4f, 18, 8);
                foreach (int sd in new[] { -1, 1 }) RoundBox(mb, INTERIOR, new Vector3(sd * 0.30f, 1.172f, 0.03f), new Vector3(0.36f, 0.016f, 0.13f), Quaternion.Euler(16f, 0, 0), 0.3f, 16, 6);
            }

            static void Bucket(MeshBuilder mb, Vector3 at)
            {
                var lean = Quaternion.Euler(-22f, 0, 0); Vector3 hip = at + new Vector3(0, 0.17f, -0.17f);
                RoundBox(mb, INTERIOR, at + new Vector3(0, 0.045f, 0.10f), new Vector3(0.40f, 0.07f, 0.42f), Quaternion.identity, 0.2f, 14, 6);
                RoundBox(mb, INTERIOR, at + new Vector3(0, 0.15f, 0.10f), new Vector3(0.34f, 0.14f, 0.50f), Quaternion.Euler(-9f, 0, 0), 0.32f, 22, 10);
                RoundBox(mb, INTERIOR, hip + lean * new Vector3(0, 0.27f, 0), new Vector3(0.36f, 0.60f, 0.12f), lean, 0.30f, 22, 12);
                foreach (float s in new[] { -1f, 1f })
                {
                    RoundBox(mb, INTERIOR, at + new Vector3(s * 0.205f, 0.175f, 0.10f), new Vector3(0.10f, 0.15f, 0.47f), Quaternion.Euler(-9f, 0, s * -12f), 0.5f, 16, 8);
                    RoundBox(mb, INTERIOR, hip + lean * new Vector3(s * 0.20f, 0.23f, 0.045f), new Vector3(0.10f, 0.46f, 0.15f), lean * Quaternion.Euler(0, s * -18f, 0), 0.5f, 16, 10);
                    mb.Cylinder(CHROME, hip + lean * new Vector3(s * 0.045f, 0.54f, 0), hip + lean * new Vector3(s * 0.045f, 0.62f, 0), 0.0055f, 0.0055f, 8, false, false);
                }
                RoundBox(mb, INTERIOR, hip + lean * new Vector3(0, 0.665f, 0.008f), new Vector3(0.25f, 0.15f, 0.085f), lean, 0.42f, 20, 10);
            }
            // ---------------------------------------------------------------- wheels
            // Fourteen-inch alloy: a plain, mostly closed face with a ring of small slots near the rim.
            static readonly Outline Slot = new Outline(0.121f, -0.019f, 0.008f, 0.147f, -0.022f, 0.009f, 0.147f, 0.022f, 0.009f, 0.121f, 0.019f, 0.008f);
            const int Slots = 10;
            public override Mesh Wheel(int lod, bool front)
            {
                float tw = front ? B.tireWidthF : B.tireWidthR, R = B.wheelRadius, Rr = R * B.rimRatio, w = tw / 2f; var mb = new MeshBuilder(WHEEL_SUBS);
                WheelBase(mb, R, Rr, tw, lod, 0.121f);
                float r1 = Rr - 0.006f; const float T = Mathf.PI * 2f / Slots;
                float X(float r, float a) => w * 0.62f + 0.016f * Field.Step(0.05f, 0.105f, r) - 0.012f * Field.Step(0.118f, r1 - 0.006f, r) + 0.006f * Field.Step(r1 - 0.012f, r1, r);
                var s = Face(X, 0.012f, r1, lod == 0 ? 26 : lod == 1 ? 9 : 6, lod == 0 ? 132 : lod == 1 ? 48 : 30);
                // fold a point into the first sector: radius outward, y along the turn
                float Cut(Vector3 p) { float r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Atan2(p.z, p.y); a = Mathf.Repeat(a + T / 2f, T) - T / 2f; return Slot.D(r * Mathf.Cos(a), r * Mathf.Sin(a)); }
                if (lod == 0) s.Refine((a, b, _, _) => (a - b).magnitude > 0.0045f && Mathf.Abs(Cut((a + b) * 0.5f)) < (a - b).magnitude * 0.7f, 2);
                s = s.Part(Cut, 0f, false, 0); s.Thin(lod == 0 ? 0.00025f : 0.0015f, lod == 0 ? 12f : 26f, 0.05f, 0, lod == 0 ? 0.0002f : 0.001f); s.Emit(mb, RIM, (p, n) => new Vector2(p.y * 2f, p.z * 2f), lod == 0 ? 0.024f : 0.01f, 0.0022f, lod == 0 ? 2 : 0);
                int seg = lod == 0 ? 40 : 14; float hx = w * 0.62f;
                mb.Dome(RIM, new Vector3(hx - 0.001f, 0, 0), Quaternion.Euler(0, 90, 0), new Vector3(0.047f, 0.047f, 0.013f), seg, lod == 0 ? 8 : 3);
                if (lod == 0) { var l = new List<Vector3>(); for (int k = 0; k <= 40; k++) { float a = k / 40f * Mathf.PI * 2f; l.Add(new Vector3(hx + 0.0004f, Mathf.Cos(a) * 0.0495f, Mathf.Sin(a) * 0.0495f)); } mb.Tube(WDARK, l, 0.0016f, 5, 1); }
                return mb.Tidy().ToMesh($"wheel_{spec.id}_{(front ? "F" : "R")}_{lod}");
            }
        }
    }
}
