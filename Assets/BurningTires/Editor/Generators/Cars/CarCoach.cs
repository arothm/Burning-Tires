using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The outer side of a convex line of straight edges seen from the side, rounded at its corners:
    // noses, tails and hatches of flat panels. Points (z, y) from top to bottom; `ahead`: the car lies behind it.
    public sealed class Planes
    {
        readonly Vector2[] p, n; readonly float[] k;
        public Planes(bool ahead, params float[] zyk) // z, y, rounding of the corner
        {
            int c = zyk.Length / 3; p = new Vector2[c]; n = new Vector2[c - 1]; k = new float[c]; for (int i = 0; i < c; i++) { p[i] = new Vector2(zyk[i * 3], zyk[i * 3 + 1]); k[i] = Mathf.Max(1e-4f, zyk[i * 3 + 2]); }
            for (int i = 0; i < c - 1; i++) { var d = (p[i + 1] - p[i]).normalized; n[i] = ahead ? new Vector2(-d.y, d.x) : new Vector2(d.y, -d.x); }
        }
        public float D(float z, float y) { float d = Vector2.Dot(new Vector2(z, y) - p[0], n[0]); for (int i = 1; i < n.Length; i++) d = Field.Max(d, Vector2.Dot(new Vector2(z, y) - p[i], n[i]), k[i]); return d; }
    }

    public static partial class CarGen
    {
        // The usual layout of a car: a lower body between nose, tail and flanks with a line along the
        // side, and a glass house on top. A car fills in the curves and radii (k: a square corner gets
        // a rounding of about 0.57 k), then draws its cut lines with the helpers below.
        abstract class Coach : Model
        {
            protected Coach(CarSpec s) : base(s) { }
            protected float ZF => B.axleShift + B.wheelbase / 2f; protected float ZR => B.axleShift - B.wheelbase / 2f;
            // side view on the centre line: bonnet, then the waist under the glass; roof; underside
            protected Cv Top, Roof, Under;
            // plan view: half the width at the side line; foot of the side glass at height Waist
            protected Cv Plan, GlassFoot;
            protected float Waist = 0.93f, GlassLean = 0.37f, GlassBulge = 0.008f;
            // the side line: its height, the lean of the panel above it, how tight it is; tuck under the car
            protected float LineY = 0.8f, LineSlope, LineLean = 0.26f, LineK = 0.008f, SideLean = 0.02f, TuckY = 0.55f, Tuck = 0.16f;
            // UpBow > 0: no line but one soft bow, fullest at LineY; how strongly it curves above and below
            protected float UpBow, LowBow = 0.30f, LowTuck = 1.1f;
            // ends: straight edges, or curves of distance over height
            protected Planes Nose, Tail; protected Cv Front, Rear; protected float NoseBow = 0.05f, TailBow = 0.05f;
            // windscreen from foot to header (z, y), its bend across the car and along itself
            protected Vector2 ScreenLow, ScreenHigh; protected float ScreenBow = 0.10f, ScreenBulge = 0.004f;
            protected float HouseFoot = 0.05f; // how far down inside the body the glass house reaches
            protected float SwellWide = 0.12f, RoofCrown = 0.085f, BonnetCrown = 0.03f, ArchSwell, ArchR = 0.342f;
            protected float KTop = 0.026f, KNose = 0.035f, KCorner = 0.07f, KTail = 0.04f, KTailCorner = 0.07f, KRoof = 0.045f, KScreen = 0.045f, KPillar = 0.045f, KWaist = 0.012f, KUnder = 0.03f;

            static float Slope(Cv c, float z) { float s = (c[z + 0.01f] - c[z - 0.01f]) / 0.02f; return Mathf.Sqrt(1f + s * s); }
            protected virtual float NoseBowAt(float ax) => NoseBow * ax * ax;
            protected virtual float TailBowAt(float ax) => TailBow * ax * ax;
            protected virtual float LineAt(float z) => LineY + LineSlope * z;
            protected virtual float Flank(float ax, float y, float z)
            {
                if (UpBow > 0f)
                {
                    float u = y - LineAt(z), c = u > 0f ? UpBow : LowBow, k = Mathf.Max(0f, 0.36f - y), e = (ax - (Plan[z] - c * u * u - LowTuck * k * k)) / Mathf.Sqrt(1f + 4f * c * c * u * u);
                    foreach (float za in new[] { ZF, ZR }) { float dz = z - za, dy = y - WheelR(za); e -= ArchSwell * Field.Bell(Mathf.Sqrt(dz * dz + dy * dy) - ArchAt(za), SwellWide) * Field.Step(0.1f, 0.35f, y); }
                    return e;
                }
                float yc = LineAt(z), w = Plan[z], t = Mathf.Max(0f, TuckY - y), lower = ax - (w - SideLean * (yc - y) - Tuck * t * t), upper = (ax - (w - LineLean * (y - yc))) / Mathf.Sqrt(1f + LineLean * LineLean); float d = Field.Max(lower, upper, LineK);
                if (ArchSwell > 0f) foreach (float za in new[] { ZF, ZR }) { float dz = z - za, dy = y - WheelR(za); d -= ArchSwell * Field.Bell(Mathf.Sqrt(dz * dz + dy * dy) - ArchAt(za), 0.11f) * Field.Step(0.1f, 0.35f, y); }
                return d;
            }
            protected virtual float Deck(float ax, float y, float z) => (y - Top[z] + BonnetCrown * Mathf.Pow(ax / 0.77f, 2.5f)) / Slope(Top, z);
            protected virtual float NoseD(float ax, float y, float z) => Nose != null ? Nose.D(z + NoseBowAt(ax), y) : z + NoseBowAt(ax) - Front[y];
            protected virtual float TailD(float ax, float y, float z) => Tail != null ? Tail.D(z - TailBowAt(ax), y) : -z + TailBowAt(ax) - Rear[y];
            protected virtual float House(float ax, float y, float z)
            {
                Vector2 d = (ScreenHigh - ScreenLow).normalized, m = new Vector2(z + ScreenBow * ax * ax, y) - ScreenLow; float t = Mathf.Clamp01(Vector2.Dot(m, d) / (ScreenHigh - ScreenLow).magnitude);
                float screen = Vector2.Dot(m, new Vector2(d.y, -d.x)) - ScreenBulge * 4f * t * (1f - t), roof = (y - Roof[z] + RoofCrown * ax * ax) / Slope(Roof, z), h = Mathf.Clamp01((y - Waist) / Mathf.Max(0.1f, B.roofHeight - Waist));
                float glass = (ax - GlassFoot[z] + GlassLean * (y - Waist) - GlassBulge * 4f * h * (1f - h)) / Mathf.Sqrt(1f + GlassLean * GlassLean);
                return Field.Max(Field.Max(roof, screen, KScreen), glass, z > 0f ? KPillar : KRoof);
            }
            // room for what makes the car itself: beads, bulges, lips
            protected virtual float Sculpt(Vector3 p, float d) => d;
            protected float Low(float ax, float y, float z) // the body without the glass house and the tail
            {
                float side = Field.Max(Flank(ax, y, z), NoseD(ax, y, z), KCorner);
                return Field.Max(Field.Max(side, Deck(ax, y, z), Mathf.Lerp(KTop, KNose, Field.Step(B.length * 0.36f, B.length * 0.47f, z))), Under[z] - y, KUnder);
            }
            protected override float Shape(Vector3 p)
            {
                float ax = p.x, y = p.y, z = p.z, low = Low(ax, y, z);
                float all = y < Waist - HouseFoot - 0.07f ? low : Field.Min(low, Mathf.Max(House(ax, y, z), Waist - HouseFoot - y), KWaist); // the house ends inside the body, or its foot would leave a step in the flanks
                return Sculpt(p, Field.Max(all, TailD(ax, y, z), y < Waist ? KTailCorner : Mathf.Lerp(KTailCorner, KTail, Field.Step(Waist, Waist + 0.1f, y))));
            }
            protected override float ArchGap(Vector3 p) { float dy = Mathf.Max(0f, p.y - B.wheelRadius), dz = p.z - ZF; return ArchR - 0.004f - Mathf.Sqrt(dz * dz + dy * dy); }
            protected float FlankX(float y, float z) => Mathf.Abs(Hit(new Vector3(1.4f, Mathf.Clamp(y, Under[z] + 0.06f, 0.8f), z), Vector3.left).x);

            // ---------------------------------------------------------------- lines drawn in a view, kept off the surfaces that face away from it
            protected static Func<Vector3, float> FrontLine(Outline o, float behind = 0f) => Sym(p => Mathf.Max(o.D(p.x, p.y), behind - p.z));
            // dark openings in the rear bumper for pipes of radius r, so that no paint shows inside them
            protected void PipeHoles(float r) { var es = Exhausts; Area(p => { float d = 9f; foreach (var e in es) d = Mathf.Min(d, Mathf.Sqrt((p.x - e.x) * (p.x - e.x) + (p.y - e.y) * (p.y - e.y)) - r - 0.009f); return Mathf.Max(d, p.z + 1.5f); }, DARK, 0.002f, null, Paint, "outlet", 0.008f, UNDER, new Vector3(0, 0, 0.070f)); }
            protected void SquareHoles(float hx, float hy) { var es = Exhausts; Area(p => { float d = 9f; foreach (var e in es) d = Mathf.Min(d, Mathf.Max(Mathf.Abs(p.x - e.x) - hx, Mathf.Abs(p.y - e.y) - hy) - 0.008f); return Mathf.Max(d, p.z + 1.5f); }, DARK, 0.002f, null, Paint, "outlet", 0.008f, UNDER, new Vector3(0, 0, 0.070f)); }
            protected static Func<Vector3, float> RearLine(Outline o, float ahead = 0f) => Sym(p => Mathf.Max(o.D(p.x, p.y), p.z - ahead));
            // a lamp round a corner: its outline from ahead (behind) and from the side, together
            protected static Func<Vector3, float> CornerLine(Outline end, Outline side) => Sym(p => Mathf.Max(end.D(p.x, p.y), side.D(p.z, p.y)));
            protected static Func<Vector3, float> SideLine(Outline o, float inner = 0.4f) => Sym(p => Mathf.Max(o.D(p.z, p.y), inner - p.x));
            protected static Func<Vector3, float> TopLine(Outline o, float under = 0.6f) => Sym(p => Mathf.Max(o.D(p.x, p.z), under - p.y));
            protected static Func<Vector3, float> In(Func<Vector3, float> line, float d) => p => line(p) + d; // drawn in by d
            // the side line as a fold: vertices along both ends of its rounding and on the line
            protected void Fold(float inner = 0.6f) { float h = LineK / Mathf.Max(0.05f, LineLean + SideLean) * 0.8f; if (lod == 1) h = Mathf.Max(h, 0.007f); foreach (float d in new[] { -h, h }) { float o = d; Crease(p => Mathf.Abs(p.x) < inner ? 0.05f : p.y - LineAt(p.z) - o, 1); } }
            protected static bool Paint(Piece q) => q.mat == PAINT;
            protected static Func<Piece, bool> Tag(string t) => q => q.tag == t;
            protected static bool Skin(Piece q) => q.group == "Body" && q.tag != "seal" && q.tag != "floor" && q.tag != "bumper";

            protected float ArchAt(float za) => ArchR + WheelR(za) - B.wheelRadius; // ArchR is the front one
            protected virtual float ArchD(Vector3 p, float za) { float dy = Mathf.Max(0f, p.y - WheelR(za)), dz = p.z - za; return Mathf.Max(Mathf.Sqrt(dz * dz + dy * dy) - ArchAt(za), 0.45f - p.x); }
            protected void Arches(float lip = 0.02f) { foreach (float za in new[] { ZF, ZR }) { float z0 = za; Hole(Sym(p => ArchD(p, z0)), lip); } Area(Sym(p => p.y - Under[p.z] - 0.012f), UNDER, tag: "floor"); }
            // black plastic round the wheel arches
            protected void ArchTrims(float wide, float lift, int mat = UNDER, bool crisp = false) { foreach (float za in new[] { ZF, ZR }) { float z0 = za; Func<Vector3, float> ring = Sym(p => ArchD(p, z0) - wide); Area(ring, mat, 0.001f, crisp ? Plate(ring, lift) : Raised(ring, lift, 0.012f), Paint, "archtrim", crisp ? lift + 0.006f : 0.012f); } }
            // a pane in a black frame
            protected void Pane(Func<Vector3, float> line, float border, string tag, int frame = TRIM, float inset = 0.003f, int glass = GLASS, string on = null) { Area(line, frame, 0.004f, Inset(inset), on == null ? Paint : Tag(on), tag, seal: true); Area(In(line, border), glass, 0f, null, Tag(tag), "glass"); }
            protected void SidePanes(Outline[] panes, float border, params Outline[] pillars)
            {
                float All(Vector3 p, float grow) { float d = 9f; foreach (var o in panes) d = Mathf.Min(d, o.D(p.z, p.y) - grow); if (grow > 0f) foreach (var o in pillars) d = Mathf.Min(d, o.D(p.z, p.y)); return Mathf.Max(d, 0.4f - p.x); }
                Area(Sym(p => All(p, border)), TRIM, 0f, null, Paint, "frame"); Area(Sym(p => All(p, 0f)), GLASS, 0.002f, Inset(0.004f), Tag("frame"), "glass", 0.008f, TRIM, default, new Vector3(-0.024f, 0, 0));
            }
            // doors on both sides; name: F or R
            // one group on both sides of the car becomes a left and a right one, "X" to "XL" and "XR"
            protected void Pair(string group) => Then(() => { foreach (var q in pieces.ToArray()) if (q.group == group) { pieces.Remove(q); foreach (int sd in new[] { -1, 1 }) { int side = sd; pieces.Add(new Piece { s = q.s.Where(c => c.x * side > 0f), mat = q.mat, group = group + (side < 0 ? "L" : "R"), noFold = q.noFold, edge = q.edge, edgeSub = q.edgeSub, tag = q.tag }); } } });
            // `inner`: how far from the middle of the car they begin (gullwings take part of the roof)
            protected void DoorPair(Outline o, string name = "F", float gap = 0.0042f, Func<Piece, bool> of = null, float inner = 0.36f)
            {
                Shut(SideLine(o, inner), "Door", q => Skin(q) && (of == null || of(q)), gap, 0.018f);
                Then(() => { foreach (var q in pieces.ToArray()) if (q.group == "Door") { pieces.Remove(q); foreach (int sd in new[] { -1, 1 }) { int side = sd; pieces.Add(new Piece { s = q.s.Where(c => c.x * side > 0f), mat = q.mat, group = $"Door_{name}{(side < 0 ? "L" : "R")}", noFold = q.noFold, edge = q.edge, edgeSub = q.edgeSub, tag = q.tag }); } } });
            }
            protected void FuelFlap(Outline o, int side) => Shut(p => p.x * side > 0f ? Mathf.Max(o.D(p.z, p.y), 0.5f - Mathf.Abs(p.x)) : 0.5f, null, q => Skin(q) && q.mat == PAINT, 0.003f);
            protected void Bonnet(Func<Vector3, float> line) => Shut(Sym(line), "Bonnet", q => Skin(q) && q.mat == PAINT, 0.004f, 0.02f);
            protected void Lid(Func<Vector3, float> line, string name, params string[] not) => Shut(line, name, q => Skin(q) && Array.IndexOf(not, q.tag) < 0, 0.0042f, 0.018f);
            // a spoiler that carries the roof on over the rear glass: from z0 back to (z1, y1), `half` wide at its end; `sink`: how far its underside lies in the roof
            protected void RoofSpoiler(float z0, float z1, float y1, float half, float thick, int mat = PAINT, string group = "Hatch", float taper = 0.05f, float bow = 0.10f)
            {
                var mb = In(group); int nx = lod == 0 ? 20 : lod == 1 ? 10 : 4, nz = lod == 0 ? 8 : lod == 1 ? 4 : 2, tip = lod == 0 ? 5 : lod == 1 ? 3 : 1, caps = lod == 0 ? 3 : 1; float end = thick * 0.6f, r = end * 0.5f;
                // section at x: along the top to the tip, round it, back underneath
                List<Vector3> Section(float x, float w) // w: 1 at the full width
                {
                    float ax = Mathf.Abs(x), zt = z1 + bow * ax * ax, y0 = Hit(new Vector3(x, 2.2f, z0), Vector3.down).y + 0.001f, yt = y1 - RoofCrown * ax * ax; var l = new List<Vector3>();
                    for (int i = 0; i <= nz; i++) { float t = i / (float)nz; l.Add(new Vector3(x, Mathf.Lerp(y0, yt, t) + 0.006f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(z0, zt + r, t))); }
                    for (int i = 1; i <= tip; i++) { float a = i / (tip + 1f) * Mathf.PI; l.Add(new Vector3(x, yt - r + Mathf.Cos(a) * r, zt + r - Mathf.Sin(a) * r)); }
                    for (int i = nz; i >= 0; i--) { float t = i / (float)nz; l.Add(new Vector3(x, Mathf.Lerp(y0 - thick * 1.4f, yt - end, t), Mathf.Lerp(z0, zt + r, t))); }
                    if (w < 1f) { var c = (l[0] + l[nz] + l[l.Count - 1] + l[nz + tip + 1]) * 0.25f; for (int i = 0; i < l.Count; i++) l[i] = new Vector3(l[i].x, c.y + (l[i].y - c.y) * w, l[i].z + (zt - l[i].z) * 0f); } return l;
                }
                var rows = new List<List<Vector3>>(); float hw = half + taper * 0f;
                for (int i = caps; i >= 1; i--) { float a = i / (float)caps * Mathf.PI / 2f; rows.Add(Section(-hw - Mathf.Sin(a) * r, Mathf.Max(0.02f, Mathf.Cos(a)))); }
                for (int i = 0; i <= nx; i++) rows.Add(Section(Mathf.Lerp(-hw, hw, i / (float)nx), 1f));
                for (int i = 1; i <= caps; i++) { float a = i / (float)caps * Mathf.PI / 2f; rows.Add(Section(hw + Mathf.Sin(a) * r, Mathf.Max(0.02f, Mathf.Cos(a)))); }
                int n = rows[0].Count; var g = new Vector3[rows.Count, n]; var uv = new Vector2[rows.Count, n]; for (int i = 0; i < rows.Count; i++) for (int k = 0; k < n; k++) { g[i, k] = rows[i][k]; uv[i, k] = mat == PAINT ? CLEAN : new Vector2(g[i, k].x, g[i, k].z); }
                int from = mb.v.Count; mb.Grid(mat, g, uv); int mid = from + (rows.Count / 2) * n + nz / 2; if (mb.n[mid].y < 0f) mb.FlipFrom(from, mat);
            }
            // a pull handle over a recess in the door
            protected void Handles(Outline o, int sub, string door = "F", float lift = 0.012f)
            {
                Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity; foreach (var p in o.Points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
                for (int sd = -1; sd <= 1; sd += 2) { var c = Hit(new Vector3(sd * 1.4f, (lo.y + hi.y) * 0.5f, (lo.x + hi.x) * 0.5f), Vector3.left * sd); var n = Out(c); Pad($"Door_{door}{(sd < 0 ? "L" : "R")}", sub, c + n * (lift * 0.5f), new Vector3(lift + 0.004f, (hi.y - lo.y) * 0.56f, (hi.x - lo.x) * 0.96f), 0.35f, Quaternion.FromToRotation(Vector3.right * sd, n), 20, 8); }
            }
            // bumper section round the nose or tail: how far a point is outside the band |y - mid| < half, `thick` deep, ending at z = end
            protected float Band(Vector3 p, bool front, float outer, float half, float mid, float tall, float thick, float end, float bow, float corner, float round)
            {
                float z = front ? p.z : -p.z, plan = Field.Max(p.x - half, z + bow * p.x * p.x - outer, corner), d = Field.Max(plan, -plan - thick, round); return Field.Max(Field.Max(d, Mathf.Abs(p.y - mid) - tall / 2f, round), end - z, round);
            }
        }
    }
}
