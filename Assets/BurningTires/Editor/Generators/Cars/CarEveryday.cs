using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // The everyday cars of the traffic: one object each, with 20,000, 7,000 and 1,500 triangles.
        // The body's curves come from the ten points of the side view in the car's prompt and are
        // fitted until the finished surface runs through them; a car adds its own flanks, lamps,
        // grille, windows and wheels. Windscreens, doors, bonnet and boot follow from the curves.
        abstract class Everyday : Coach
        {
            protected Everyday(CarSpec s) : base(s) { ArchR = B.wheelRadius + 0.044f; HouseFoot = 0.13f; KWaist = 0.016f; KTop = 0.05f; KNose = 0.07f; NoseBow = 0.15f; TailBow = 0.12f; KTailCorner = 0.05f; }
            public override bool Traffic => true;
            protected override (int near, int mid, int far) Crisp => crisp; protected (int, int, int) crisp = (8500, 4150, 740); // triangles of the body at each distance
            protected override float InnerDeep => 0.035f;
            public override Dictionary<string, Vector3> Hinges { get; } = new Dictionary<string, Vector3>();
            protected override (Vector3, Vector3) Box => (new Vector3(-B.width / 2f - 0.03f, 0.10f, O[9].x - 0.03f), new Vector3(B.width / 2f + 0.03f, B.roofHeight + 0.03f, O[0].x + 0.03f));
            public override Vector3[] Exhausts => new Vector3[0];
            public override Vector3 HeadLamp => headAt; public override Vector3 TailLamp => tailAt; protected Vector3 headAt, tailAt;
            public override Vector3 Eye => new Vector3(-0.36f, B.roofHeight - 0.30f, O[4].x - 0.45f);

            // ---------------------------------------------------------------- the curves
            protected Vector2[] O; public override Vector2[] OutlinePoints => check ?? O; protected Vector2[] check; // the prompt's points, where they are not the ten the curves need: nose foot, nose top, bonnet front, screen foot, screen top, roof, roof end, rear window foot, tail top, tail foot
            protected float W => bodyWide > 0f ? bodyWide : B.width / 2f; protected float bodyWide; protected bool hatch; // bodyWide: half the width without wings that stand out
            protected float[] top, roof, front, rear, plan; protected (float[] c, int k)[] by; protected float noseIn, tailIn, linerIn; // how far the body stays behind its bumpers at the foot of nose and tail
            protected void Curves() { Top = new Cv(top); Roof = new Cv(roof); Front = new Cv(front); Rear = new Cv(rear); Plan = new Cv(plan); F = Sym(Shape); }
            // hatch: the tail carries the rear window; otherwise there is a boot. nose, tail: width of the ends against the middle
            protected void Side(bool hatch, float nose, float tail, float shoulder, params float[] zy)
            {
                this.hatch = hatch; O = new Vector2[10]; for (int i = 0; i < 10; i++) O[i] = new Vector2(zy[i * 2], zy[i * 2 + 1]);
                Vector2 P(int i, int j, float t) => Vector2.Lerp(O[i], O[j], t); float w = W, up = B.rideHeight;
                front = new[] { O[0].y - 0.14f, O[0].x - 0.035f, O[0].y, O[0].x, P(0, 1, 0.5f).y, Mathf.Max(O[0].x, O[1].x) + 0.004f, O[1].y, O[1].x, O[2].y, P(1, 2, 0.35f).x, O[2].y + 0.12f, P(1, 2, 0.9f).x - 0.1f };
                var m = P(2, 3, 0.45f); float waist = O[3].y - 0.012f; Vector2 e = hatch ? new Vector2(O[7].x, waist + 0.03f) : O[7];
                top = hatch ? new[] { O[1].x + 0.02f, O[1].y + 0.02f, O[2].x, O[2].y, m.x, m.y + 0.022f, O[3].x, O[3].y, O[3].x - 0.4f, waist, 0f, waist, e.x + 0.4f, waist + 0.02f - belt1 * 0.6f, O[9].x, waist + 0.02f }
                            : new[] { O[1].x + 0.02f, O[1].y + 0.02f, O[2].x, O[2].y, m.x, m.y + 0.022f, O[3].x, O[3].y, O[3].x * 0.35f, waist, e.x + 0.55f, waist + 0.01f + Mathf.Max(0f, belt1 * (e.x + 0.55f)), O[7].x, O[7].y, O[8].x + 0.18f, Mathf.Lerp(O[7].y, O[8].y, 0.7f), O[8].x, O[8].y, O[9].x - 0.1f, O[8].y - 0.02f };
                var b = P(6, 7, 0.5f);
                roof = hatch ? new[] { O[4].x + 0.35f, O[4].y - 0.13f, O[4].x, O[4].y + 0.008f, O[5].x, O[5].y, (O[5].x + O[6].x) * 0.5f, (O[5].y + O[6].y) * 0.5f + 0.012f, O[6].x, O[6].y, O[6].x - 0.4f, O[6].y - 0.06f }
                             : new[] { O[4].x + 0.35f, O[4].y - 0.13f, O[4].x, O[4].y + 0.008f, O[5].x, O[5].y, (O[5].x + O[6].x) * 0.5f, (O[5].y + O[6].y) * 0.5f + 0.012f, O[6].x, O[6].y, b.x, b.y + 0.010f, O[7].x, O[7].y - 0.03f, O[7].x - 0.25f, O[7].y - 0.20f };
                rear = hatch ? new[] { O[9].y - 0.14f, -O[9].x - 0.04f, O[9].y, -O[9].x, O[8].y, -O[8].x, O[7].y, -O[7].x, b.y, -b.x + 0.012f, O[6].y, -O[6].x + 0.05f, O[6].y + 0.10f, -O[6].x - 0.02f }
                             : new[] { O[9].y - 0.14f, -O[9].x - 0.04f, O[9].y, -O[9].x, P(9, 8, 0.55f).y, -P(9, 8, 0.55f).x + 0.012f, O[8].y - 0.05f, -O[8].x + 0.012f, O[8].y + 0.10f, -O[8].x - 0.05f, O[8].y + 0.3f, -O[8].x - 0.2f };
                plan = new[] { O[0].x, w * nose, ZF + Mathf.Min(0.42f, 0.6f * (O[0].x - ZF)), w * Mathf.Lerp(nose, 1f, 0.86f), ZF, w * 0.985f, 0.3f, w * 0.985f, -0.3f, w * 0.985f, ZR, w * 0.99f, ZR - Mathf.Min(0.45f, 0.6f * (ZR - O[9].x)), w * Mathf.Lerp(tail, 1f, 0.75f), O[9].x, w * tail }; // short ends: the points keep apart, or the curve bulges behind the wheels
                Under = new Cv(O[0].x, Mathf.Min(O[0].y - 0.08f, up + 0.05f), ZF + 0.35f, up + 0.012f, 0f, up, ZR - 0.35f, up + 0.02f, O[9].x, Mathf.Min(O[9].y - 0.08f, up + 0.02f + Mathf.Min(0.10f, 0.25f * (ZR - 0.35f - O[9].x)))); // rises gently: a short tail would make the curve sag under the doors
                Waist = waist; belt0 = waist + 0.036f; GlassFoot = new Cv(O[3].x + 0.1f, w - shoulder - 0.075f, O[3].x - 0.5f, w - shoulder, -0.4f, w - shoulder, O[7].x, w - shoulder - (hatch ? 0.02f : 0.045f), O[9].x, w - shoulder - (hatch ? 0.03f : 0.12f));
                ScreenLow = O[3]; ScreenHigh = O[4]; screenLowY = 0.035f * Mathf.Clamp01(1.5f * (O[4].y - O[3].y) / (O[3].x - O[4].x));
                by = hatch ? new[] { (front, 1), (front, 3), (top, 1), (top, 3), (roof, 1), (roof, 2), (roof, 4), (rear, 3), (rear, 2), (rear, 1) } : new[] { (front, 1), (front, 3), (top, 1), (top, 3), (roof, 1), (roof, 2), (roof, 4), (top, 6), (top, 8), (rear, 1) };
            }
            // the glass house, with the wall behind the cab of a truck (bed) standing straight between the points 6 and 7
            protected bool bed; Planes back; protected float footLean = 0f; // below the waist the house leans in, so that its foot stays inside the body
            protected override float House(float ax, float y, float z)
            {
                Vector2 d = (ScreenHigh - ScreenLow).normalized, m = new Vector2(z + ScreenBow * ax * ax, y) - ScreenLow; float t = Mathf.Clamp01(Vector2.Dot(m, d) / (ScreenHigh - ScreenLow).magnitude), up = Mathf.Max(0f, y - Waist);
                float screen = Vector2.Dot(m, new Vector2(d.y, -d.x)) - ScreenBulge * 4f * t * (1f - t), s = (Roof[z + 0.01f] - Roof[z - 0.01f]) / 0.02f, roof = (y - Roof[z] + RoofCrown * ax * ax) / Mathf.Sqrt(1f + s * s), h = Mathf.Clamp01(up / Mathf.Max(0.1f, B.roofHeight - Waist));
                float glass = (ax - GlassFoot[z] + GlassLean * up - GlassBulge * 4f * h * (1f - h) + footLean * Mathf.Max(0f, Waist - 0.02f - y)) / Mathf.Sqrt(1f + GlassLean * GlassLean), a = Field.Max(roof, screen, KScreen); if (bed) a = Field.Max(a, back.D(z - 0.05f * ax * ax, y), 0.045f);
                return Field.Max(a, glass, z > 0f ? KPillar : KRoof);
            }
            // shifts the curves until the surface runs through the outline's points and is as wide as it should be
            protected void Fit()
            {
                if (bed) { back = new Planes(false, O[6].x, O[6].y, 0.02f, O[7].x, O[7].y, 0.02f); for (int i = 0; i < 3; i++) { roof[10 + i * 2] = O[6].x - 0.3f * (i + 1); roof[11 + i * 2] = O[6].y - 0.035f * (i + 1); } top[15] = O[8].y; }
                var Q = (Vector2[])OutlinePoints.Clone(); Q[0].x -= noseIn; Q[Q.Length - 1].x += tailIn;
                for (int pass = 0; pass < 14; pass++)
                {
                    Curves();
                    for (int i = 0; i < Q.Length; i++)
                    {
                        if (bed && i == 8) continue; var p = new Vector3(0f, Q[i].y, Q[i].x); var g = Field.Grad(F, p); float l = Mathf.Max(0.3f, g.magnitude), e = F(p) / l; var n = g / l; var (c, k) = by[i];
                        float along = c == front ? n.z : c == rear ? -n.z : n.y; c[k * 2 + 1] += Mathf.Clamp(e * (i == 8 && !hatch ? 0.35f : 0.7f) / Mathf.Max(0.35f, along), -0.03f, 0.03f);
                        if (i == 8 && !hatch) { rear[7] += Mathf.Clamp(e * 0.7f, -0.02f, 0.02f); top[19] = top[17] - 0.015f; }
                        if (i == 4) { ScreenHigh += new Vector2(e * 0.6f, e * 0.2f); } if (i == 3) ScreenLow += new Vector2(e * 0.4f, 0f);
                    }
                    if (check == null) roof[7] = (roof[5] + roof[9]) * 0.5f + 0.010f; Curves(); float wide = 0f; for (int i = 0; i <= 20; i++) for (int j = 0; j <= 8; j++) { float z = Mathf.Lerp(ZF + 0.5f, ZR - 0.5f, i / 20f), y = Mathf.Lerp(0.35f, Waist - 0.02f, j / 8f); wide = Mathf.Max(wide, Hit(new Vector3(1.5f, y, z), Vector3.left).x); }
                    float d = W - (trims > 0f ? 0.0105f : 0f) - wide; for (int i = 1; i < plan.Length; i += 2) plan[i] += d * 0.8f;
                }
                Curves();
            }

            // the narrowest of three places along the doors as a share of the full width: far below 1 when the width was fitted to something else
            public float DoorWidth() { float least = 9f; foreach (float z in new[] { ZF - 0.55f, 0f, ZR + 0.55f }) { float body = 0f; for (float y = 0.35f; y < Waist - HouseFoot - 0.03f; y += 0.04f) body = Mathf.Max(body, Hit(new Vector3(1.5f, y, z), Vector3.left).x); least = Mathf.Min(least, body); } return least / W; }
            // a panel pressed in behind the point c, between the lines from it to a and to b (side view: z, y): two creases and a fold between them
            protected static float Facet(Vector3 p, Vector2 c, Vector2 a, Vector2 b, float slope, float deep, float soft = 0.012f)
            {
                var q = new Vector2(p.z, p.y) - c; Vector2 u = (a - c).normalized, v = (b - c).normalized; float s = Mathf.Sign(u.x * v.y - u.y * v.x), da = s * (u.x * q.y - u.y * q.x), db = -s * (v.x * q.y - v.y * q.x);
                float e = Field.Min(Field.Min(da, db, soft), Mathf.Max(0f, Mathf.Min((a - c).magnitude, (b - c).magnitude) - q.magnitude) * 0.5f, 0.05f); return e <= 0f ? 0f : Mathf.Min(deep, e * slope);
            }
            // a pressed line along the side: height h at 0, falling off below it (above for h < 0) over `wide`
            protected static float Press(float below, float h, float wide) => below < 0f ? h * Field.Step(-0.012f, 0f, below) * 0f : h * Field.Step(0f, 0.010f, below) * (1f - Field.Step(0.2f, 1f, below / wide));
            // ---------------------------------------------------------------- lines that follow from the curves
            // the windscreen's edge at a height, seen from the side, `back` behind the glass
            protected float PillarZ(float y, float back = 0.075f) { float t = (y - ScreenLow.y) / (ScreenHigh.y - ScreenLow.y), x = GlassFoot[0.3f] - GlassLean * (y - Waist); return (ScreenLow.x + (ScreenHigh.x - ScreenLow.x) * t) - ScreenBow * x * x - back; }
            protected float belt0 = 0.95f, belt1, drop = 0.095f; protected float Belt(float z) => belt0 + belt1 * z; protected float Rail(float z) => Roof[z] - drop;
            // the front door's window: from the pillar back to z
            protected float step, stepZ; // the front window's sill steps down by `step` ahead of stepZ
            protected Outline FrontPane(float z, float corner = 0f)
            {
                float zt = PillarZ(Rail(ScreenHigh.x - 0.2f)), yt = Rail(zt - 0.05f), z0 = PillarZ(Belt(ScreenLow.x)); if (step > 0f) z0 = PillarZ(Belt(ScreenLow.x) - step); var l = new List<float> { z0 + corner, Belt(z0) - step, 0.02f, zt + 0.02f, yt - 0.01f, 0.06f }; float mid = (zt + z) / 2f; l.AddRange(new[] { mid, Rail(mid), 0.8f, z, Rail(z), 0.012f, z, Belt(z), 0.014f }); if (step > 0f) l.AddRange(new[] { stepZ, Belt(stepZ), 0.05f, stepZ + 0.10f, Belt(stepZ) - step, 0.05f }); return new Outline(l.ToArray());
            }
            // a window behind the front one: from z0 along the rail to the points given (z, y, rounding)
            protected Outline RearPane(float z0, float z1, params float[] rest)
            {
                var l = new List<float> { z0, Belt(z0), 0.014f, z0, Rail(z0), 0.012f, (z0 + z1) / 2f, Rail((z0 + z1) / 2f), 0.8f, z1, Rail(z1), 0.05f }; l.AddRange(rest); return new Outline(l.ToArray());
            }
            // the windows of four doors with a post at z = b; the rear door's window ends along a slanted post from (top) to (foot), a small one behind it ends at `tip`; 0: none
            protected void FourDoors(float b, float topZ, float foot, float tip, float sill = 0.30f, float half = 0.035f)
            {
                var rear = RearPane(b - half, topZ, foot, Belt(foot), 0.03f); if (tip == 0f) { panes = new[] { FrontPane(b + half), rear }; posts = new[] { Post(b + half, b - half) }; }
                else
                {
                    float g = 0.055f, ty = Rail(topZ - g) - 0.004f, my = Mathf.Lerp(topZ - g, tip, 0.45f); panes = new[] { FrontPane(b + half), rear, new Outline(foot - g, Belt(foot), 0.012f, topZ - g, ty, 0.012f, my, Mathf.Min(Rail(my), Mathf.Lerp(ty, Belt(tip) + 0.03f, 0.40f) + 0.03f), 0.3f, tip, Belt(tip) + 0.028f, 0.02f, tip + 0.02f, Belt(tip) + 0.004f, 0.02f) };
                    posts = new[] { Post(b + half, b - half), new Outline(foot + 0.01f, Belt(foot) - 0.010f, 0f, topZ + 0.01f, Rail(topZ) + 0.010f, 0f, topZ - g - 0.01f, Rail(topZ - g) + 0.008f, 0f, foot - g - 0.01f, Belt(foot) - 0.010f, 0f) };
                }
                doors = new[] { FrontDoor(PillarZ(Belt(ScreenLow.x)) + 0.045f, b, sill), RearDoor(b, foot - 0.01f, sill) };
            }
            // the third window of tall cars, from the slanted post to the rear pillar
            protected void Quarter(float topZ, float foot, float endTop, float endFoot, float low = 0.03f) { float g = 0.055f; panes[2] = new Outline(foot - g, Belt(foot), 0.014f, topZ - g, Rail(topZ - g), 0.014f, endTop, Rail(endTop) - 0.012f, 0.05f, endFoot, Belt(endFoot) + low, 0.05f, endFoot + 0.05f, Belt(endFoot) + 0.004f, 0.03f); }
            // the black post between two windows
            protected Outline Post(float z0, float z1) => new Outline(z0 + 0.01f, Belt(z0) - 0.010f, 0f, z0 + 0.01f, Rail(z0) + 0.010f, 0f, z1 - 0.01f, Rail(z1) + 0.010f, 0f, z1 - 0.01f, Belt(z1) - 0.010f, 0f);
            // doors end at the windows' black edge
            protected Outline FrontDoor(float zf, float zb, float sill) => new Outline(zf, sill, 0.04f, zf + 0.015f, 0.62f, 0.3f, zf - 0.005f, Belt(zf) - 0.03f, 0.05f, PillarZ(Belt(ScreenLow.x)) - 0.03f, Belt(zf) + 0.034f, 0f, zb, Belt(zb) + 0.034f, 0f, zb, sill, 0.04f);
            protected Outline RearDoor(float zb, float zr, float sill) { float za = ZR, r = ArchAt(ZR) + 0.055f; float A(float y) => za + Mathf.Sqrt(Mathf.Max(0.0001f, r * r - (y - WheelR(za)) * (y - WheelR(za)))); return new Outline(zb, sill, 0.04f, zb, Belt(zb) + 0.034f, 0f, zr, Belt(zr) + 0.034f, 0f, zr - 0.005f, Belt(zr) - 0.05f, 0.05f, Mathf.Max(zr + 0.004f, A(0.62f)), Mathf.Min(0.72f, Belt(zr) - 0.16f), 0.10f, Mathf.Max(zr + 0.005f, A(0.50f)), 0.50f, 0.2f, Mathf.Max(zr + 0.006f, A(WheelR(za))), WheelR(za), 0.2f, Mathf.Max(zr + 0.007f, A(sill) + 0.02f), sill, 0.04f); }

            // ---------------------------------------------------------------- what a car hangs on its body
            protected sealed class Opening { public Outline o; public bool front = true; public float sink = 0.04f; public int bars; public float barHigh = 0.008f, barDeep = 0.016f, margin = 0.012f; public int barMat = UNDER, back = DARK; public bool upright; public int frame = -1; public float frameR = 0.006f; public float corner = 9f; }
            protected readonly List<Opening> openings = new List<Opening>(); protected readonly List<(Outline end, Outline side, int mat, string tag)> tails = new List<(Outline, Outline, int, string)>();
            protected Outline lampEnd, lampSide; protected bool clear = true; protected readonly List<(float x, float y, float r)> bulbs = new List<(float, float, float)>(); protected readonly List<(float x, float y)[]> leds = new List<(float, float)[]>(); protected float amber = 9f; // the lamp's part further out than this is amber
            protected Outline[] panes, posts = new Outline[0], doors = new Outline[0]; protected (float z, float y)[] handles = new (float, float)[0]; protected int handleMat = PAINT, frameMat = -1; protected Vector2 mirror; protected Vector3 mirrorSize = new Vector3(0.20f, 0.135f, 0.11f); protected int mirrorMat = PAINT;
            protected Outline bonnet, lid; protected float lidAhead; protected float plateRear = 0.74f, plateFront = 0.44f; protected float skirt = 0f, bumperF = 0f, bumperR = 0f, screenLowY = 0.035f; protected float trims = 0f; protected Vector2 emblemF, emblemR, emblemSize = new Vector2(0.10f, 0.07f); protected float antenna = 0f;
            protected (float z, float y)[][] strips = new (float, float)[0][]; protected int stripMat = CHROME; protected float stripWide = 0.018f; protected int clothMat = INTERIOR; protected bool roofBlack;
            // thin strips on the nose or tail along points (x, y), on both halves
            protected readonly List<(bool front, int mat, float high, (float x, float y)[] at)> bands = new List<(bool, int, float, (float, float)[])>();
            protected bool waistFold = true; // off where the glass house stands flush on the body
            protected virtual void Ridges() { } // edges along the creases pressed into the doors
            protected void Ridge(Vector2 a, Vector2 b) { var u = (b - a).normalized; Ridge(p => u.x * (p.y - a.y) - u.y * (p.z - a.x)); } // through two points of the side view (z, y)
            protected virtual void Extra() { } protected virtual void MoreFittings() { }

            Outline ScreenFront() { float yb = ScreenLow.y + screenLowY, yt = ScreenHigh.y - 0.035f, xb = GlassFoot[ScreenLow.x - 0.15f] - GlassLean * (yb - Waist) - 0.045f, xt = GlassFoot[ScreenHigh.x] - GlassLean * (yt - Waist) - 0.07f; return new Outline(-0.5f, yb + 0.012f, 0f, xb * 0.6f, yb + 0.008f, 0.8f, xb, yb - 0.012f, 0.03f, xt, yt - 0.022f, 0.05f, xt * 0.55f, yt - 0.004f, 0.8f, -0.5f, yt, 0f); }
            protected bool backGlass = true; protected float backIn = 0.07f, backLow = 0.03f, backHigh = 0.035f;
            Outline ScreenRear() { float yb = O[7].y + backLow, yt = O[6].y - backHigh, xb = GlassFoot[O[7].x] - GlassLean * (yb - Waist) - backIn, xt = GlassFoot[O[6].x] - GlassLean * (yt - Waist) - backIn; return new Outline(-0.5f, yb, 0f, xb, yb + 0.004f, 0.045f, xt, yt - 0.016f, 0.05f, xt * 0.5f, yt - 0.002f, 0.8f, -0.5f, yt, 0f); }

            protected override void Cuts()
            {
                // edges along the fold where the glass house stands on the body: these meshes are too coarse to round it by themselves
                if (KWaist > 0f && waistFold) foreach (float s in new[] { -0.8f, 0.8f }) { float o = s * KWaist; Ridge(Sym(p => Low(p.x, p.y, p.z) - Mathf.Max(House(p.x, p.y, p.z), Waist - HouseFoot - p.y) - o)); }
                Ridges(); Arches(0.022f); if (trims > 0f) ArchTrims(trims, 0.010f);
                if (lampEnd == null) { } else if (clear) { ClearLamp(CornerLine(lampEnd, lampSide), TRIM, 0.045f, "headlamp"); if (amber < 9f) Area(Sym(p => amber - p.x), IND, 0f, null, Tag("headlamp"), "corner"); }
                else { Area(CornerLine(lampEnd, lampSide), HEAD, 0.003f, Inset(0.002f), Paint, "headlamp", 0.014f, TRIM); if (amber < 9f) Area(Sym(p => amber - p.x), IND, 0f, null, Tag("headlamp"), "corner"); }
                if (lampSide != null && amber >= 9f) { float tip = 9f; foreach (var p in lampSide.Points) tip = Mathf.Min(tip, p.x); tip += 0.085f; Area(Sym(p => p.z - tip), IND, 0f, null, Tag("headlamp"), "corner"); } // the indicator sits in the lamp's rear tip
                foreach (var q in openings) { var o = q; var line = o.front ? FrontLine(o.o, O[2].x - 0.45f) : RearLine(o.o, O[8].x + 0.5f); Area(line, lod == 2 ? UNDER : o.back, 0.002f, null, Paint, "mouth", 0.014f, UNDER, new Vector3(0, 0, (o.front ? -1f : 1f) * (lod == 2 ? 0.010f : o.sink))); }
                float mid = (ScreenHigh.x + ScreenLow.x) / 2f; Pane(FrontLine(ScreenFront(), ScreenHigh.x - 0.25f), 0.020f, "screen", UNDER); if (backGlass) Pane(RearLine(ScreenRear(), O[6].x + 0.25f), 0.022f, "backglass", UNDER);
                foreach (var (end, side, mat, tag) in tails) if (tag[0] != '+') Area(side != null ? CornerLine(end, side) : RearLine(end, O[8].x + 0.4f), mat, 0.003f, Inset(0.001f), Paint, tag, 0.014f, TRIM); else if (lod < 2) Area(side != null ? CornerLine(end, side) : RearLine(end, O[8].x + 0.4f), mat, 0f, null, q => q.mat == TAIL, tag);
                if (Tiny) Area(Sym(p => { float d = 9f; foreach (var o in panes) d = Mathf.Min(d, o.D(p.z, p.y)); return Mathf.Max(d, 0.4f - p.x); }), GLASS, 0f, null, Paint, "glass"); else SidePanes(panes, 0.014f, posts);
                Extra();
                if (skirt > 0f) Area(Sym(p => Mathf.Max(p.y - skirt, Mathf.Max(0.5f - p.x, Mathf.Max(ZR + ArchR - p.z, p.z - ZF + ArchR)))), UNDER, 0f, null, Paint, "skirt");
                if (bumperF > 0f) Area(p => Mathf.Max(p.y - bumperF, ZF + 0.1f - p.z), UNDER, 0f, null, Paint, "low"); if (bumperR > 0f) Area(p => Mathf.Max(p.y - bumperR, p.z - ZR + 0.1f), UNDER, 0f, null, Paint, "low");
                if (lod == 2) return;
                Area(Sym(p => Mathf.Max(Mathf.Abs(p.z + ScreenBow * p.x * p.x - ScreenLow.x + 0.006f) - 0.020f, Mathf.Max(p.x - GlassFoot[ScreenLow.x] + 0.03f, 0.75f - p.y))), DARK, 0f, null, Paint, "cowl");
                foreach (var d in doors) Shut(SideLine(d, 0.36f), null, q => Skin(q) && q.mat != GLASS && q.tag != "headlamp" && q.tag != "cover", 0.0042f, 0.012f);
                if (lid != null) Shut(Sym(p => Mathf.Max(lid.D(p.x, p.y), p.z - lidAhead)), null, q => Skin(q) && q.mat != GLASS && q.tag != "backglass", 0.0042f, 0.012f);
                if (bonnet != null) Shut(TopLine(bonnet, 0.55f), null, q => Skin(q) && q.mat == PAINT, 0.004f, 0.012f);
            }

            public override void Materials(Material[] m) => ModernMaterials(m);
            public override void WheelMaterials(Material[] m) => m[RIM] = SilverRim();

            // ---------------------------------------------------------------- fittings
            protected Vector3 At(float x, float y, bool front, float under) { var f = front ? Vector3.forward : Vector3.back; var h = Hit(F, new Vector3(x, y, 0) + f * 3.4f, -f); return h - Out(h) * under; }
            protected void Emblem(Vector2 at, bool front, Vector2 size, float edge = 0.9f) { if (lod == 2 || at.y <= 0f) return; var h = At(at.x, at.y, front, 0f); var q = Quaternion.LookRotation(Out(h), Vector3.up); RoundBox(In("Body"), CHROME, h, new Vector3(size.x, size.y, 0.016f), q, edge, 10, 4); RoundBox(In("Body"), TRIM, h + Out(h) * 0.004f, new Vector3(size.x * 0.78f, size.y * 0.74f, 0.012f), q, edge, 10, 4); }
            // a bright bowl with a lit middle, behind a clear cover
            protected void Bulb(Vector3 c, float r, Quaternion q, int mat) { In("Body").Tube(CHROME, Circle(c, r + 0.002f, q, 12), 0.004f, 3, 1, CLEAN); Dish("Body", mat, c, q, new[] { (r, -0.002f), (r * 0.8f, -r * 0.5f), (r * 0.36f, -r * 0.62f), (0f, -r * 0.25f) }, 12, o => new Vector2(0.5f + o.x / r * 0.42f, 0.42f + o.y / r * 0.4f)); }
            protected void Rods(Opening o)
            {
                if (lod == 2 || o.bars == 0) return; Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity; foreach (var p in o.o.Points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
                bool both = lo.x > 0f; if (!both) lo.x = 0f; var f = o.front ? Vector3.forward : Vector3.back;
                if (o.upright) { for (int i = 0; i < o.bars; i++) { float x = Mathf.Lerp(lo.x, hi.x, (i + 0.5f) / o.bars); float a = lo.y, b = hi.y; while (a < b && o.o.D(x, a) > -o.margin) a += 0.004f; while (b > a && o.o.D(x, b) > -o.margin) b -= 0.004f; if (b - a < 0.02f) continue; foreach (int sd in new[] { -1, 1 }) { var p = At(sd * x, a, o.front, o.barDeep); var q = At(sd * x, b, o.front, o.barDeep); In("Body").Box(o.barMat, (p + q) / 2f, new Vector3(o.barHigh, (q - p).magnitude, 0.014f), 1f, Quaternion.FromToRotation(Vector3.up, (q - p).normalized)); } } return; }
                for (int i = 0; i < o.bars; i++)
                {
                    float y = Mathf.Lerp(lo.y, hi.y, (i + 0.5f) / o.bars), a = both ? lo.x : 0f, b = hi.x; if (both) while (a < b && o.o.D(a, y) > -o.margin) a += 0.004f; while (b > a && o.o.D(b, y) > -o.margin) b -= 0.004f; if (b - a < 0.03f) continue;
                    foreach (int sd in both ? new[] { -1, 1 } : new[] { 1 }) { var l = new List<Vector3>(); int n = both ? 4 : 8; for (int k = 0; k <= n; k++) l.Add(At(both ? sd * Mathf.Lerp(a, b, k / (float)n) : Mathf.Lerp(-b, b, k / (float)n), y, o.front, o.barDeep)); if (both && sd < 0) l.Reverse(); Slat("Body", o.barMat, l, o.barHigh, 0.014f, f); }
                }
            }
            // a bright bead round an opening or window
            protected void Rim(Outline o, bool front, int mat, float r) { if (lod == 2) return; bool both = true; foreach (var p in o.Points) if (p.x < 0f) both = false; foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); Vector2 last = new Vector2(9f, 9f); foreach (var p in o.Points) { if (!both && p.x < -0.001f) { continue; } if ((p - last).magnitude < 0.045f) continue; last = p; l.Add(At(sd * p.x, p.y, front, -r * 0.2f)); } if (both) l.Add(l[0]); In("Body").Tube(mat, l, r, 3, 1, CLEAN); } }
            protected void WindowLine(int mat, float r, params (float z, float y)[] line) { if (lod == 2) return; foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); foreach (var (z, y) in line) { var h = Hit(new Vector3(sd * 1.5f, y, z), Vector3.left * sd); l.Add(h + Out(h) * r * 0.3f); } In("Body").Tube(mat, l, r, 4, 1, CLEAN); } }

            protected override void Fittings()
            {
                if (lod < 2)
                {
                    foreach (var (x, y, r) in bulbs) foreach (int sd in new[] { -1, 1 }) { var h = At(sd * x, y, true, 0f); Bulb(h - Vector3.forward * 0.014f, r, Quaternion.LookRotation(Vector3.Slerp(Vector3.forward, Out(h), 0.25f)), HEAD); }
                    foreach (var line in leds) foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); foreach (var (x, y) in line) l.Add(At(sd * x, y, true, 0.010f)); if (sd < 0) l.Reverse(); Slat("Body", HEAD, l, 0.009f, 0.008f, Vector3.forward); }
                    foreach (var o in openings) { Rods(o); if (o.frame >= 0) Rim(o.o, o.front, o.frame, o.frameR); }
                }
                var arches = Here(); float inner = linerIn > 0f ? linerIn : W - 0.30f; Liner(ZF, ArchR + LinerRoom - 0.004f, inner, FlankX, z => Under[z]); Liner(ZR, ArchR + LinerRoom - 0.004f, inner, FlankX, z => Under[z]); Tuck(arches, 0.004f);
                if (!Tiny) foreach (var (fr, mat, high, at) in bands) foreach (int sd in new[] { -1, 1 })
                    {
                        var mb = In("Body"); var f = fr ? Vector3.forward : Vector3.back; int first = mb.v.Count; foreach (var (x, y) in at) foreach (float s in new[] { -0.5f, 0.5f }) { var h = At(sd * x, y + s * high, fr, lod == 2 ? -0.009f : -0.004f); mb.Add(h, Out(h), CLEAN); }
                        for (int i = 0; i < at.Length - 1; i++) mb.QuadN(mat, first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
                    }
                Emblem(emblemF, true, emblemSize); Emblem(emblemR, false, emblemSize);
                if (plateRear > 0f && !Tiny) NumberPlate(plateRear, 0.42f, 0.108f, 0.006f); if (plateFront > 0f && !Tiny) NumberPlate(plateFront, 0.42f, 0.108f, 0.012f, "Body", true);
                if (lod < 2) foreach (var (z, y) in handles) foreach (int sd in new[] { -1, 1 }) { var h = Hit(new Vector3(sd * 1.5f, y, z), Vector3.left * sd); RoundBox(In("Body"), handleMat, h + Out(h) * 0.012f, new Vector3(0.022f, 0.026f, 0.175f), Quaternion.FromToRotation(Vector3.right * sd, Out(h)), 0.4f, 8, 4); }
                DoorMirrors(mirror, mirrorSize, mirrorMat, 0.03f, 0.45f); if (lod < 2) for (int sd = -1; sd <= 1; sd += 2) { var foot = Hit(new Vector3(sd * 1.5f, mirror.y, mirror.x), Vector3.left * sd); var c = foot + new Vector3(sd * (0.03f + mirrorSize.x * 0.5f), mirrorSize.y * 0.2f, 0.004f); var q = Quaternion.Euler(0, sd * -7f, 0); RoundBox(In("Body"), CHROME, c + q * new Vector3(0, 0, -mirrorSize.z * 0.47f), new Vector3(mirrorSize.x * 0.84f, mirrorSize.y * 0.78f, 0.010f), q, 0.3f, 10, 4); }
                if (lod < 2) foreach (var (x0, x1) in new[] { (-W * 0.64f, -0.03f), (0.02f, W * 0.58f) }) { var l = new List<Vector3>(); for (int k = 0; k <= 4; k++) { var h = Hit(new Vector3(Mathf.Lerp(x0, x1, k / 4f), ScreenLow.y + screenLowY + 0.012f + 0.004f * k, ScreenLow.x + 0.12f), Vector3.back); l.Add(h + Out(h) * 0.010f); } In("Body").Tube(TRIM, l, 0.007f, 3, 1, CLEAN); In("Body").Tube(TRIM, new List<Vector3> { l[0] + new Vector3(0.05f, -0.045f, 0.02f), l[2] + Vector3.up * 0.006f }, 0.006f, 3, 1, CLEAN); }
                if (Exhausts.Length > 0) Tailpipes(0.028f); if (!Tiny) foreach (var s in strips) SideStrip(stripMat, stripWide, s);
                if (level == 1) { stripOut = 0.007f; foreach (var d in doors) { var l = new List<(float, float)>(); foreach (var p in d.Points) l.Add((p.x, p.y)); int first = 0; for (int i = 0; i < l.Count; i++) if (l[i].Item2 > l[first].Item2 - 1e-4f && l[i].Item1 < l[first].Item1 + 1e-4f) first = i; Seam(d); } stripOut = 0.008f; }
                var cabin = Here(); Cabin(); Tuck(cabin, lod == 2 ? 0.045f : 0.018f);
                MoreFittings();
            }
            // the edge of a door as a thin dark line on the middle model
            void Seam(Outline d)
            {
                float lo = 9f, hi = -9f, zb = 9f; foreach (var p in d.Points) { lo = Mathf.Min(lo, p.y); hi = Mathf.Max(hi, p.y); zb = Mathf.Min(zb, p.x); } float y0 = lo + 0.02f, y1 = hi - 0.03f; var l = new List<(float, float)>();
                foreach (float t in new[] { 0f, 0.33f, 0.66f, 1f }) { float y = Mathf.Lerp(y0, y1, t), z = zb; while (z < 3f && d.D(z, y) > 0f) z += 0.005f; l.Add((z, y)); } SideStrip(UNDER, 0.007f, l.ToArray());
            }
            // floor, dashboard, wheel and seats, seen through tinted glass; rows: where the seat backs stand
            protected float[] rows; protected float seatX = 0.37f;
            protected virtual void Cabin()
            {
                float y = Belt(0f) - 0.06f, zf = O[4].x - 0.55f, zb = O[6].x + (hatch ? 0.15f : -0.1f), back = O[7].x + 0.06f; if (Tiny) return; In("Body").Box(INTERIOR, new Vector3(0, y, (ScreenLow.x + back) / 2f), new Vector3(W * 2f - 0.40f, 0.03f, ScreenLow.x - back)); if (lod == 2) return;
                foreach (float z in rows ?? new[] { zf, zb }) foreach (int sd in new[] { -1, 1 }) { float f = z > -0.4f ? 1f : 0.86f; Pad("Body", clothMat, new Vector3(sd * seatX, y + 0.13f * f, z), new Vector3(0.48f, 0.34f * f, 0.15f)); Pad("Body", INTERIOR, new Vector3(sd * seatX, y + 0.36f * f, z - 0.06f), new Vector3(0.25f, 0.15f, 0.09f)); }
                Pad("Body", INTERIOR, new Vector3(0, y + 0.01f, ScreenLow.x - 0.42f), new Vector3(W * 2f - 0.46f, 0.16f, 0.46f), 0.3f); var c = new Vector3(-seatX, y + 0.05f, ScreenLow.x - 0.70f); In("Body").Tube(INTERIOR, Circle(c, 0.185f, Quaternion.Euler(-65f, 0, 0) * Quaternion.identity, 12), 0.015f, 4, 1);
            }

            // ---------------------------------------------------------------- what tall cars and trucks carry
            protected void RoofRails(float z0, float z1, float x, int mat, float lift = 0.035f)
            {
                if (lod == 2) return; foreach (int sd in new[] { -1, 1 }) { var l = new List<Vector3>(); for (int k = 0; k <= 8; k++) { float t = k / 8f; var h = Hit(new Vector3(sd * x, B.roofHeight + 0.4f, Mathf.Lerp(z0, z1, t)), Vector3.down); l.Add(h + Vector3.up * (k == 0 || k == 8 ? 0f : lift)); } In("Body").Tube(mat, l, 0.016f, 5, 1, CLEAN); }
            }
            protected void SideSteps(float z0, float z1, float y, float x, int mat = UNDER) { if (Tiny) return; foreach (int sd in new[] { -1, 1 }) RoundBox(In("Body"), mat, new Vector3(sd * x, y, (z0 + z1) / 2f), new Vector3(0.15f, 0.05f, z0 - z1), Quaternion.identity, 0.3f, 8, 4); }
            // a wing standing over a wheel: a strip `thick` deep along the upper part of an outline seen from the side, from x0 out to x1; f: its field
            protected void Strip(Func<Vector3, float> f, Outline o, float low, float thick, float x0, float x1, int mat, string tag)
            {
                f = Sym(f); solids.Add(f); var g = f;
                Then(() =>
                {
                    var c = new List<(Vector2 p, Vector2 n)>(); Vector2 last = new Vector2(9f, 9f); float step = lod == 0 ? 0.02f : lod == 1 ? 0.05f : 0.10f; foreach (var q in o.Points) { if (q.y < low || (q - last).magnitude < step) continue; last = q; const float e = 0.004f; var n = new Vector2(o.D(q.x + e, q.y) - o.D(q.x - e, q.y), o.D(q.x, q.y + e) - o.D(q.x, q.y - e)).normalized; c.Add((q - n * thick * 0.5f, n)); }
                    float h = thick * 0.5f, r = Mathf.Min(0.014f, h * 0.6f); var sec = lod == 2 ? new[] { new Vector2(x0, h), new Vector2(x1, h), new Vector2(x1, -h), new Vector2(x0, -h) } : new[] { new Vector2(x0, h), new Vector2(x1 - r, h), new Vector2(x1, h - r), new Vector2(x1, r - h), new Vector2(x1 - r, -h), new Vector2(x0, -h) }; int m = sec.Length; var s = new Soup { field = g };
                    foreach (int sd in new[] { -1, 1 })
                    {
                        int from = s.p.Count; foreach (var (p, n) in c) foreach (var k in sec) { s.p.Add(new Vector3(sd * k.x, p.y + n.y * k.y, p.x + n.x * k.y)); s.cut.Add(0); }
                        void T(int a, int b, int d) { if (sd > 0) s.t.AddRange(new[] { from + a, from + b, from + d }); else s.t.AddRange(new[] { from + a, from + d, from + b }); }
                        for (int i = 0; i < c.Count - 1; i++) for (int k = 0; k < m; k++) { int k1 = (k + 1) % m; T(i * m + k, i * m + k1, (i + 1) * m + k1); T(i * m + k, (i + 1) * m + k1, (i + 1) * m + k); }
                        for (int k = 1; k < m - 1; k++) { T(0, k + 1, k); int e = (c.Count - 1) * m; T(e, e + k, e + k + 1); }
                    }
                    s.Orient(); pieces.Add(new Piece { s = s, mat = mat, tag = tag });
                });
            }
            // the inside of a load bed: floor, walls, ribs and the boxes over the wheels; `half` wide, from z0 back to z1
            protected void BedTub(float z0, float z1, float half, float floor, float rim, int mat, float wheelTop = 0f, float wheelIn = 0f)
            {
                var mb = In("Body"); void F4(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want) { if (Vector3.Dot(Vector3.Cross(b - a, d - a), want) < 0f) (b, d) = (d, b); mb.FlatQuad(mat, a, b, c, d, new Vector2(a.x + a.y, a.z), new Vector2(b.x + b.y, b.z), new Vector2(c.x + c.y, c.z), new Vector2(d.x + d.y, d.z)); }
                Vector3 P(float x, float y, float z) => new Vector3(x, y, z); F4(P(-half, floor, z0), P(half, floor, z0), P(half, floor, z1), P(-half, floor, z1), Vector3.up); F4(P(-half, floor, z0), P(half, floor, z0), P(half, rim, z0), P(-half, rim, z0), Vector3.back); F4(P(-half, floor, z1), P(half, floor, z1), P(half, rim, z1), P(-half, rim, z1), Vector3.forward);
                foreach (int sd in new[] { -1, 1 }) { F4(P(sd * half, floor, z0), P(sd * half, floor, z1), P(sd * half, rim, z1), P(sd * half, rim, z0), Vector3.left * sd); if (wheelTop > 0f) mb.Box(mat, P(sd * (half + wheelIn) / 2f, (floor + wheelTop) / 2f, ZR), new Vector3(half - wheelIn, wheelTop - floor, ArchAt(ZR) * 2f + 0.06f)); }
                if (lod < 2) for (int i = 0; i < 9; i++) mb.Box(mat, P(Mathf.Lerp(-half, half, (i + 0.5f) / 9f), floor + 0.006f, (z0 + z1) / 2f), new Vector3(half * 0.11f, 0.012f, z0 - z1 - 0.04f));
            }
            // a flat piece standing on the skin of the tail or nose
            protected void Block(int mat, Vector3 c, Vector3 size, float edge = 0.25f) { foreach (int sd in new[] { -1, 1 }) if (Tiny) In("Body").Box(mat, new Vector3(sd * c.x, c.y, c.z), size); else RoundBox(In("Body"), mat, new Vector3(sd * c.x, c.y, c.z), size, Quaternion.identity, edge, 8, 4); }

            // ---------------------------------------------------------------- wheels
            // a tyre, a face with openings (slot: as for SlottedWheel) and a cap
            protected Mesh PlainWheel(int level, bool front, Outline slot, int slots, Func<float, float, float, float> face, float capR, float capH, int capSub = RIM, int nuts = 0)
            {
                float tw = front ? B.tireWidthF : B.tireWidthR, R = B.RadiusAt(front), Rr = R * B.RimAt(front), w = tw / 2f, h = R - Rr, r1 = Rr - 0.006f, T = Mathf.PI * 2f / slots; var mb = new MeshBuilder(WHEEL_SUBS);
                var prof = level == 0 ? new[] { new Vector2(Rr, -w * 0.8f), new Vector2(Rr + 0.4f * h, -w), new Vector2(R - 0.012f, -w * 0.88f), new Vector2(R, -w * 0.7f), new Vector2(R, w * 0.7f), new Vector2(R - 0.016f, w * 0.90f), new Vector2(Rr + 0.45f * h, w), new Vector2(Rr + 0.12f * h, w * 0.97f), new Vector2(Rr - 0.006f, w * 0.82f) }
                    : level == 1 ? new[] { new Vector2(R - 0.02f, -w * 0.95f), new Vector2(R, -w * 0.7f), new Vector2(R, w * 0.7f), new Vector2(R - 0.025f, w * 0.93f), new Vector2(Rr + 0.3f * h, w), new Vector2(Rr - 0.006f, w * 0.82f) } : new[] { new Vector2(R, -w * 0.8f), new Vector2(R, w * 0.85f), new Vector2(Rr, w * 0.95f) };
                mb.Lathe(TYRE, prof, level == 0 ? 26 : level == 1 ? 16 : 9, Vector3.zero, true);
                if (level == 2) { mb.Disc(RIM, new Vector3(w * 0.80f, 0, 0), Vector3.right, Rr, 7); mb.Disc(WDARK, new Vector3(-w * 0.7f, 0, 0), Vector3.left, R - 0.01f, 7); return mb.Tidy().ToMesh($"wheel_{spec.id}_{(front ? "F" : "R")}_2"); }
                mb.Disc(WDARK, new Vector3(-w * 0.55f, 0, 0), Vector3.right, Rr - 0.004f, level == 0 ? 18 : 10); mb.Disc(WDARK, new Vector3(-w * 0.7f, 0, 0), Vector3.left, R - 0.02f, level == 0 ? 18 : 9); if (level == 0) { mb.Cylinder(WDARK, new Vector3(-w * 0.78f, 0, 0), new Vector3(w * 0.78f, 0, 0), Rr - 0.005f, Rr - 0.005f, 24, false, false, true); mb.Disc(DISC, new Vector3(0.01f, 0, 0), Vector3.right, Rr * 0.74f, 22, null, Rr * 0.3f); }
                var s = Face((r, a) => face(r, w, r1), 0.012f, r1, level == 0 ? 8 : 4, Mathf.Max(level == 0 ? 36 : 16, slots * (level == 0 ? 6 : 3))); float Cut(Vector3 p) { float r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Repeat(Mathf.Atan2(p.z, p.y) + T / 2f, T) - T / 2f; return slot.D(r * Mathf.Cos(a), r * Mathf.Sin(a)); }
                s = s.Part(Cut, 0f, false, 0); s.Thin(level == 0 ? 0.0028f : 0.004f, level == 0 ? 32f : 45f, 0.05f, 0, level == 0 ? 0.0012f : 0.004f); s.Emit(mb, RIM, (p, n) => new Vector2(p.y * 2f, p.z * 2f), level == 0 ? 0.012f : 0f, 0.002f, 0);
                float hx = face(0f, w, r1); if (capR > 0f) mb.Dome(capSub, new Vector3(hx - 0.001f, 0, 0), Quaternion.Euler(0, 90, 0), new Vector3(capR, capR, capH), level == 0 ? 14 : 8, level == 0 ? 3 : 1);
                if (level == 0) for (int i = 0; i < nuts; i++) { float a = (i + 0.5f) / nuts * Mathf.PI * 2f, r = Rr * 0.30f; mb.Cylinder(WDARK, new Vector3(face(r, w, r1) - 0.004f, Mathf.Cos(a) * r, Mathf.Sin(a) * r), new Vector3(face(r, w, r1) + 0.010f, Mathf.Cos(a) * r, Mathf.Sin(a) * r), 0.010f, 0.009f, 6, false, true); }
                return mb.Tidy().ToMesh($"wheel_{spec.id}_{(front ? "F" : "R")}_{level}");
            }
        }
    }
}
