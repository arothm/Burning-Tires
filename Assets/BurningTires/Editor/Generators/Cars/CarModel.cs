using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // A car modelled on its own (not the shared platform shape). The body is one smooth field
        // (negative inside) made from the side, plan and front outlines of the car. The shell is
        // meshed from it, then cut: lamps, glass and trims become pieces of the same surface, doors
        // and lids become separate objects with a real gap and folded edges. Each car gives the
        // field, the cut lines and its parts; everything else is shared.
        // Car space: +Z forward, +X right, origin on the ground midway between the axles.
        public abstract partial class Model
        {
            public sealed class Piece { public Soup s; public int mat; public string group = "Body"; public ulong noFold; public float edge = 0.014f; public int edgeSub = -1; public string tag = ""; }
            // a separate object of the finest level: its mesh is in car space, the pivot is its hinge
            public sealed class Part { public string name; public Mesh mesh; public Vector3 pivot; }

            public readonly CarSpec spec; public readonly CarBody B;
            protected int lod, level; protected float cell, fine; // level: as asked for; lod: how finely it is built
            protected readonly List<Piece> pieces = new List<Piece>();
            readonly List<Func<Vector3, float>> marks = new List<Func<Vector3, float>>(); readonly List<Action> steps = new List<Action>(); readonly List<Func<Vector3, float>> lines = new List<Func<Vector3, float>>();
            readonly List<Func<Vector3, float>> open = new List<Func<Vector3, float>>(); // windows and wheel arches
            readonly Dictionary<string, MeshBuilder> builders = new Dictionary<string, MeshBuilder>();
            protected Func<Vector3, float> F; int bits; readonly Vector3[] sinks = new Vector3[64]; ulong dark; // cuts whose edges are dark further in

            protected Model(CarSpec s) { spec = s; B = s.body; }

            public static Model For(CarSpec s) => s.model switch { "E01" => new CarE01(s), "E02" => new CarE02(s), "E03" => new CarE03(s), "E04" => new CarE04(s), "E05" => new CarE05(s), "E06" => new CarE06(s), "E07" => new CarE07(s), "D01" => new CarD01(s), "D02" => new CarD02(s), "D03" => new CarD03(s), "D04" => new CarD04(s), "D05" => new CarD05(s), "D06" => new CarD06(s), "D07" => new CarD07(s), "C01" => new CarC01(s), "C02" => new CarC02(s), "C03" => new CarC03(s), "C04" => new CarC04(s), "C05" => new CarC05(s), "C06" => new CarC06(s), "C07" => new CarC07(s), "B01" => new CarB01(s), "B02" => new CarB02(s), "B03" => new CarB03(s), "B04" => new CarB04(s), "B05" => new CarB05(s), "B06" => new CarB06(s), "B07" => new CarB07(s), "A01" => new CarA01(s), "A02" => new CarA02(s), "A03" => new CarA03(s), "A04" => new CarA04(s), "A05" => new CarA05(s), "A06" => new CarA06(s), "A07" => new CarA07(s), "T01" => new CarT01(s), "T02" => new CarT02(s), "T03" => new CarT03(s), "T04" => new CarT04(s), "T05" => new CarT05(s), "T06" => new CarT06(s), "T07" => new CarT07(s), "T08" => new CarT08(s), "T09" => new CarT09(s), "T10" => new CarT10(s), "T11" => new CarT11(s), "T12" => new CarT12(s), "T13" => new CarT13(s), "T14" => new CarT14(s), "T15" => new CarT15(s), "T16" => new CarT16(s), "T17" => new CarT17(s), "T18" => new CarT18(s), "T19" => new CarT19(s), "T20" => new CarT20(s), _ => null };

            // ---------------------------------------------------------------- what a car provides
            protected abstract float Shape(Vector3 p);              // p.x >= 0: both sides are alike
            protected abstract void Cuts();                          // the cut lines, in order
            protected abstract void Fittings();                      // lamps' insides, mirrors, cabin, plates ...
            public abstract Mesh Wheel(int lod, bool front);
            public virtual string SecondWheels => null; public virtual Color SecondWheelsColour => new Color(0.05f, 0.05f, 0.055f); public virtual Mesh SecondWheel(int lod, bool front) => null; // a second set for the tuning shop, by name
            protected virtual float InnerDeep => 0.018f; // how far the dark skin of the farthest model lies under the panels
            protected virtual float FarCell => 0.1f; // mesh size of the farthest model
            protected virtual bool HardFolds => false; ulong folds; // flat panels that meet in hard folds along the lines given by Crease
            protected virtual (int near, int mid, int far) Crisp => default; // triangles of the body at each level, for bodies with crisp folds; 0: the soft way
            protected virtual float NearThin => 1f; // how much coarser the paint of the nearest model is (bodies with many small folds)
            protected virtual float FarTrim => 1f; // how much coarser the black parts of the farthest model are
            public abstract Dictionary<string, Vector3> Hinges { get; }
            public abstract Vector3 HeadLamp { get; }                // right-hand side
            public abstract Vector3 TailLamp { get; }
            public abstract Vector3[] Exhausts { get; }
            public virtual float PopUp => 0f;                        // degrees the pop-up lamps (parts "Pop_L", "Pop_R") turn to open
            public virtual bool Traffic => false; // everyday cars of the traffic: one object, 20,000, 7,000 and 1,500 triangles
            public virtual bool OneSided => false; // has a fitting on one side only: the shading map, shared by both sides, leaves out its shadow
            public virtual float Worn => spec.id.EndsWith("old") ? 1f : 0f; // more dirt and some rust, 0 to 1
            protected bool Tiny => Traffic && level == 2;
            public virtual Vector3 DoorTurn => new Vector3(0f, 62f, 0f); // how the left front door opens, in degrees about its hinge; the right one mirrors it
            public virtual Vector3 ExhaustWay => Vector3.back; // where the pipes blow
            public virtual float AirBrake => 0f; // degrees a raised spoiler tips up under hard braking
            public virtual float FlapTurn => 28f; // degrees a flap opens; positive lifts its rear edge
            public virtual float RiseHalf => 0f; // where a spoiler with three heights stops first, 0 to 1
            public virtual (Vector3 by, float turn) Rise => default; // how a spoiler (parts "Rise...") moves at speed
            protected abstract (Vector3 lo, Vector3 hi) Box { get; }
            public virtual void Materials(Material[] m) { }
            public virtual void WheelMaterials(Material[] m) { }
            public virtual bool CentreNut => false; // one large nut instead of a cap
            public virtual Material WheelAccent => null; // a fifth material for the wheels: a coloured line on the rim

            // ---------------------------------------------------------------- helpers for the cut lines
            protected static Vector3 Abs(Vector3 p) { p.x = Mathf.Abs(p.x); return p; }
            protected static Func<Vector3, float> Sym(Func<Vector3, float> f) => p => f(Abs(p));
            protected Func<Vector3, float> Inset(float d) { var f = F; return p => f(p) + d; } // d > 0: into the car
            protected Func<Vector3, float> Raised(Func<Vector3, float> line, float h, float round) { var f = F; return p => f(p) - h * Mathf.Sin(Mathf.PI / 2f * Mathf.Clamp01(-line(p) / round)); }
            // a plate of its own on the skin, with a crisp edge folded down to it (rounded into the skin on the farthest model, which has no edges)
            protected Func<Vector3, float> Plate(Func<Vector3, float> line, float h) => lod == 2 ? Raised(line, h, 0.02f) : Inset(-h);
            protected bool Fine => lod == 0;

            void Each(Func<Vector3, float> line, Func<Piece, bool> of, Action<Piece, List<Piece>> split) { if (line != null) lines.Add(line); steps.Add(() => { var o = new List<Piece>(); foreach (var q in pieces) if (of == null || of(q)) split(q, o); else o.Add(q); pieces.Clear(); foreach (var q in o) if (q.s.t.Count > 0) pieces.Add(q); }); }
            static Piece Like(Piece q, Soup s) => new Piece { s = s, mat = q.mat, group = q.group, noFold = q.noFold, edge = q.edge, edgeSub = q.edgeSub, tag = q.tag };

            // removes what lies inside the line (wheel arches, openings)
            protected void Hole(Func<Vector3, float> f, float edge, Func<Piece, bool> of = null) { int bit = bits++; open.Add(f); Each(f, of, (q, o) => { var r = Like(q, q.s.Part(f, 0f, false, bit)); r.edge = Mathf.Max(q.edge, edge); o.Add(r); }); }
            // what lies inside gets another material, and sits on another surface if `on` is given
            protected void Area(Func<Vector3, float> f, int mat, float gap = 0f, Func<Vector3, float> on = null, Func<Piece, bool> of = null, string tag = null, float edge = 0.008f, int edgeSub = -1, Vector3 sink = default, Vector3 walls = default, bool seal = false)
            {
                if (mat == GLASS) open.Add(f); bool parted = gap > 0f; if (lod == 2) gap = 0f; // no gaps far away
                int bit = bits++; sinks[bit] = sink != default ? sink : walls; if (on != null || sinks[bit].magnitude > 0.018f) dark |= 1UL << bit; // the walls round a sunk piece run down to it
                Each(f, of ?? (q => q.mat == PAINT), (q, o) =>
                {
                    bool fold = parted || on != null; var r = Like(q, q.s.Part(f, gap / 2f, false, bit)); var i = Like(q, q.s.Part(f, -gap / 2f, true, bit));
                    if (on != null && i.s.t.Count > 0) i.s = i.s.On(on); else if (sink != default) { fold = true; i.s = i.s.Moved(sink); }
                    i.mat = mat; i.edge = edge; i.edgeSub = edgeSub; if (tag != null) i.tag = tag; if (!fold) { r.noFold |= 1UL << bit; i.noFold |= 1UL << bit; }
                    o.Add(r); o.Add(i);
                    if (seal && parted && lod < 2) { var fl = q.s.field; var strip = q.s.Part(f, 0.013f, true, -1).Part(f, -0.013f, false, -1); if (strip.t.Count > 0) o.Add(new Piece { s = strip.On(p => fl(p) + 0.0125f), mat = UNDER, group = q.group, tag = "seal", noFold = ulong.MaxValue }); }
                });
            }
            // a modern lamp: the panel turns into a clear cover with dark walls behind it down to a back of its own; its lamps are fittings
            protected void ClearLamp(Func<Vector3, float> f, int back, float deep, string tag, int wall = TRIM, float gap = 0.004f)
            {
                if (lod == 2) { Area(f, HEAD, 0f, null, null, tag); return; }
                int bit = bits++; dark |= 1UL << bit; var on = F;
                Each(f, q => q.mat == PAINT, (q, o) =>
                {
                    var r = Like(q, q.s.Part(f, gap / 2f, false, bit)); var i = Like(q, q.s.Part(f, -gap / 2f, true, bit)); o.Add(r); if (i.s.t.Count == 0) return;
                    var b = Like(q, i.s.On(p => on(p) + deep)); b.mat = back; b.tag = tag; b.noFold = ulong.MaxValue; i.mat = LENS; i.tag = "cover"; i.edge = deep; i.edgeSub = wall; o.Add(b); o.Add(i);
                });
            }
            // a shut line: both sides stay, `group` names the part inside it
            protected void Shut(Func<Vector3, float> f, string group, Func<Piece, bool> of = null, float gap = 0.004f, float edge = 0.016f, bool seal = true)
            {
                if (lod == 2 && group != "Pop") return; // too thin to see there
                int bit = bits++; dark |= 1UL << bit; var raw = f; var on = F;
                // the distance along the surface, so the gap has the same width where the line is seen at a slant
                f = p =>
                {
                    float d = raw(p); if (Mathf.Abs(d) > 0.02f) return d;
                    var n = Field.Grad(on, p).normalized; var g = Field.Grad(raw, p); g -= n * Vector3.Dot(g, n); return d / Mathf.Max(0.12f, g.magnitude);
                };
                Each(raw, of, (q, o) =>
                {
                    float g = Fine ? gap : lod == 1 ? gap * 0.8f : 0f; var a = Like(q, q.s.Part(f, g / 2f, false, bit)); var b = Like(q, q.s.Part(f, -g / 2f, true, bit));
                    a.edge = b.edge = Mathf.Max(q.edge, edge); if (group != null) b.group = group; o.Add(a); o.Add(b);
                    if (!seal || lod == 2) return;
                    // a dark strip behind the gap, so no light shows through it
                    var fl = q.s.field; var strip = q.s.Part(f, 0.013f, true, -1).Part(f, -0.013f, false, -1); if (strip.t.Count > 0) o.Add(new Piece { s = strip.On(p => fl(p) + 0.0125f), mat = UNDER, group = q.group, tag = "seal", noFold = ulong.MaxValue });
                });
            }
            // a crease or bead of the shape itself: fine mesh along it, no cut
            protected void Mark(Func<Vector3, float> f) => marks.Add(f);
            // the edge of a crease: vertices exactly along it, nothing to see but a clean reflection
            protected void Crease(Func<Vector3, float> f, int upTo = 0) { if (lod > upTo) return; int bit = bits++; if (HardFolds) folds |= 1UL << bit; Each(null, q => q.mat == PAINT, (q, o) => { var a = q.s.Part(f, 0f, false, bit, true); var b = q.s.Part(f, 0f, true, bit, true); var r = Like(q, a.t.Count == 0 ? b : b.t.Count == 0 ? a : Soup.Join(a, b)); r.noFold |= 1UL << bit; o.Add(r); }); }
            // a crease that the reducer keeps in place
            protected void Ridge(Func<Vector3, float> f) { if (lod > 1) return; int bit = bits; Crease(f, 1); folds |= 1UL << bit; }
            protected void Then(Action a) => steps.Add(a);
            // no dark skin under this part of the farthest model
            protected void Leave(Func<Vector3, float> f) => open.Add(f);

            // parts that move or change in the game: objects of their own at every distance
            public static bool Moves(string group) => group.StartsWith("Pop") || group.StartsWith("Top") || group.StartsWith("Rise") || group.StartsWith("Flap");
            protected MeshBuilder In(string group) { if (lod > 0 && !Moves(group)) group = "Body"; if (!builders.TryGetValue(group, out var mb)) builders[group] = mb = new MeshBuilder(BODY_SUBS); return mb; }

            // ---------------------------------------------------------------- paint coordinates
            // Along the car and round its section; at the blunt ends u runs on across the width, so
            // the nose and tail are not squeezed into a line. Both sides share the map.
            public Vector2 PaintUV(Vector3 p)
            {
                float ax = Mathf.Abs(p.x), half = B.length / 2f, k = Field.Step(half * 0.5f, half * 0.92f, Mathf.Abs(p.z));
                float u = p.z + Mathf.Sign(p.z) * k * (B.width / 2f - ax);
                return new Vector2(u / (B.length + B.width) + 0.5f, Mathf.Atan2(p.y - B.roofHeight * 0.45f, ax + 0.02f + k * 0.5f) / Mathf.PI + 0.5f);
            }
            protected virtual Vector2 UV(Piece q, Vector3 p, Vector3 n)
            {
                if (q.mat == PAINT) return PaintUV(p);
                if (q.mat == HEAD) return new Vector2(0.5f + (Mathf.Abs(p.x) - HeadLamp.x) * 2.4f, 0.42f + (p.y - HeadLamp.y) * 2.4f); // the glow is strongest in the middle of the lamp
                // laid on from the side the surface faces, in metres
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                return ay > ax && ay > az ? new Vector2(p.x, p.z) : ax > az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            }

            // ---------------------------------------------------------------- building
            public List<Part> Build(int level)
            {
                this.level = level; lod = Traffic ? Mathf.Min(level + 1, 2) : level; int left = level == 0 ? Crisp.near : level == 1 ? Crisp.mid : Crisp.far; bool crisp = lod == 2 && left > 0; cell = lod == 0 ? 0.034f : lod == 1 || crisp ? 0.056f : FarCell; fine = lod == 0 ? 0.0135f : lod == 1 || crisp ? 0.034f : FarCell * 0.75f;
                pieces.Clear(); steps.Clear(); lines.Clear(); marks.Clear(); open.Clear(); builders.Clear(); bits = 0; Array.Clear(sinks, 0, 64); dark = 0; folds = 0; made.Clear(); solids.Clear();
                var sw = System.Diagnostics.Stopwatch.StartNew(); var took = new System.Text.StringBuilder(); void Lap(string w) { took.Append($" {w} {sw.Elapsed.TotalSeconds:0.0}"); sw.Restart(); }
                F = Sym(Shape); Cuts();
                var (lo, hi) = Box; float pad = cell * 1.7f; lo -= Vector3.one * pad; hi += Vector3.one * pad;
                lo.x = -(Mathf.Ceil(hi.x / cell) + 0.5f) * cell; hi.x = -lo.x; // no vertices to one side of the middle only
                var shell = Soup.Mesh(F, lo, hi, cell); Soup plain = Traffic && lod == 2 && !Tiny ? Soup.Mesh(F, lo, hi, 0.080f) : null; // the skin under the panels needs none of their lines
                Lap("mesh"); float bend = Mathf.Cos((lod == 0 ? 7.5f : lod == 1 ? 15f : 30f) * Mathf.Deg2Rad), least = fine * 0.55f;
                shell.Refine((a, b, na, nb) =>
                {
                    float l = (a - b).magnitude; if (l < least * 1.35f) return false;
                    if (Vector3.Dot(na, nb) < bend) return true;
                    var m = (a + b) * 0.5f; if (lod < 2) foreach (var f in marks) if (Mathf.Abs(f(m)) < l * 0.6f) return true;
                    if (l < fine * 1.35f) return false;
                    foreach (var f in lines) if (Mathf.Abs(f(m)) < l * 0.6f) return true;
                    return false;
                }, 6);
                pieces.Add(new Piece { s = shell, mat = PAINT });
                Lap("refine"); foreach (var s in steps) s(); Lap($"cut {shell.Triangles}");
                if (!crisp) System.Threading.Tasks.Parallel.ForEach(pieces, q => { bool seal = q.tag == "seal", floor = q.tag == "floor", black = !seal && (q.mat == UNDER || q.mat == ACCENT); q.s.Thin((lod == 0 ? black ? 0.0005f : 0.0003f * NearThin : lod == 1 ? 0.0014f * NearThin : 0.011f) * (seal ? 5f : floor ? lod == 2 ? 3f * FarTrim : lod == 1 ? 2f : 2f * NearThin : lod > 0 && q.mat != PAINT ? FarTrim : 1f), lod == 0 ? seal ? 35f : floor ? 24f * Mathf.Sqrt(NearThin) : black ? 18f : 11f * Mathf.Sqrt(NearThin) : lod == 1 ? seal ? 45f : 24f * Mathf.Sqrt(NearThin) : 55f, lod == 0 ? 0.2f : lod == 1 ? 0.35f : 0.7f, q.tag == "seal" ? 0 : q.noFold, lod == 0 ? seal ? 0.0018f : 0.00025f : lod == 1 ? seal ? 0.004f : 0.0012f : 0.005f); });
                if (left > 0) Soup.Reduce(pieces.ConvertAll(q => q.s), pieces.ConvertAll(q => q.tag == "floor" ? 0.05f : q.tag == "seal" ? 0.3f : 1f), left, lod == 0 ? 0.002f : lod == 1 ? 0.006f : 0.03f, lod == 0 ? 0.001f : lod == 1 ? 0.003f : 0.02f, folds); Lap("thin");
                if (lod == 2 && !Tiny)
                {
                    // a dark skin under the panels, open at the windows and wheels: nothing shows through where the coarse edges do not meet
                    var inner = plain ?? shell; foreach (var f in open) inner = inner.Part(f, -0.006f, false, bits < 63 ? bits++ : 63);
                    inner = inner.Part(p => p.y - 0.24f, 0f, false, 63).On(p => F(p) + InnerDeep); if (crisp) Soup.Reduce(new[] { inner }, new[] { 1f }, 400, Traffic ? 0.06f : 0.04f, Traffic ? 0.05f : 0.03f); else inner.Thin(0.02f * Mathf.Min(FarTrim, 1.5f), 65f, 0.9f, 0, 0.012f); var ib = In("Body"); int was = ib.Triangles;
                    inner.Emit(ib, UNDER, (p, n) => new Vector2(p.z, p.y), 0f, 0.0014f, 0, 0, null, -1, Wall, _ => -1); Count("inner", ib.Triangles - was);
                }
                foreach (var q in pieces) { var piece = q; var mb = In(q.group); int had = mb.Triangles; bool seal = q.tag == "seal";
                    if (crisp && !HardFolds) { q.s.EmitCrisp(mb, q.mat, (p, n) => UV(piece, p, n), 24f); Count(q.tag == "" ? "paint " + q.group : q.tag, mb.Triangles - had); continue; }
                    q.s.Emit(mb, q.mat, (p, n) => UV(piece, p, n), lod == 2 ? 0f : q.edge, 0.0014f, lod == 0 ? 1 : 0, q.noFold, null, q.edgeSub, Wall, c => (c & dark) != 0 ? UNDER : -1, HardFolds ? lod == 0 ? 0.012f : lod == 1 ? 0.020f : 0.035f : 0f); Count(seal ? "seal" : q.tag == "" ? "paint " + q.group : q.tag, mb.Triangles - had); }
                Lap("emit"); int before = Total; boxDetail = lod == 0 ? 0.66f : 1f; Fittings(); boxDetail = 1f; Count("fittings", Total - before);
                Lap("fittings"); Debug.Log($"[BurningTires] car time {spec.id} LOD{level}:{took}; {Made}"); var parts = new List<Part>();
                foreach (var kv in builders) if (kv.Value.v.Count > 0) { Hinges.TryGetValue(kv.Key, out var pivot); parts.Add(new Part { name = kv.Key, mesh = Moved(kv.Value, pivot).Tidy().ToMesh($"{spec.id}_{kv.Key}{level}"), pivot = pivot }); }
                return parts;
            }
            protected int Total { get { int c = 0; foreach (var b in builders.Values) c += b.Triangles; return c; } }
            Vector3 Wall(ulong c) { for (int i = 0; c != 0; i++, c >>= 1) if ((c & 1) != 0 && sinks[i] != default) return sinks[i]; return default; }
            readonly SortedDictionary<string, int> made = new SortedDictionary<string, int>(); protected void Count(string what, int n) { made.TryGetValue(what, out int c); made[what] = c + n; }
            public string Made => string.Join(", ", System.Linq.Enumerable.Select(made, k => $"{k.Key} {k.Value}")); // triangles by part, for the log
            static MeshBuilder Moved(MeshBuilder mb, Vector3 pivot) { for (int i = 0; i < mb.v.Count; i++) mb.v[i] -= pivot; return mb; }

            // ---------------------------------------------------------------- measuring
            // where the driver looks from, for pictures of the cabin
            public virtual Vector3 Eye => new Vector3(-0.30f, 1.10f, -0.62f);
            // the shell without mirrors, wipers and exhaust
            public Bounds Bounds()
            {
                Build(0); var b = new Bounds(new Vector3(0, 0.5f, 0), Vector3.zero);
                Widest = Vector3.zero; foreach (var q in pieces) foreach (int i in q.s.t) { var v = q.s.p[i]; if (Mathf.Abs(v.x) > Mathf.Abs(Widest.x)) { Widest = v; WidestTag = q.tag; } if (v.z < Rearmost.z) { Rearmost = v; RearTag = q.tag; } b.Encapsulate(v); } return b;
            }
            public Vector3 Widest, Rearmost; public string WidestTag, RearTag;
            public abstract Vector2[] OutlinePoints { get; }
            // how far the finished surface is from a point of the side outline (below it, or behind the blunt ends)
            public float OutlineError(Vector2 q) { var p = new Vector3(0f, q.y, q.x); var g = Field.Grad(Whole, p); return Whole(p) / Mathf.Max(0.3f, g.magnitude); }
            // smallest space between the front tyre and the arch line with the wheel turned and raised
            public float TyreClearance(float steer, float travel)
            {
                Build(2); float best = 1f, R = B.wheelRadius, w = B.tireWidthF / 2f - 0.004f; var c = new Vector3(B.track / 2f, R + travel, B.axleShift + B.wheelbase / 2f);
                foreach (float a in new[] { -steer, 0f, steer }) { var turn = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); for (int i = 0; i <= 48; i++) for (int s = -1; s <= 1; s++) { float t = i / 48f * Mathf.PI * 2f; var o = turn * new Vector3(s * w, Mathf.Sin(t) * (R - (s == 0 ? 0f : 0.022f)), Mathf.Cos(t) * (R - (s == 0 ? 0f : 0.022f))); var p = c + o; if (p.y < 0.2f) continue; float gap = ArchGap(p), skin = -(F(p) + 0.012f); // inside the opening, or behind the wing and under the liner
                    best = Mathf.Min(best, Mathf.Max(gap, Mathf.Min(skin, gap + LinerRoom))); } }
                return best;
            }
            protected const float LinerRoom = 0.024f;
            protected float WheelR(float za) => B.RadiusAt(za > B.axleShift); // of the axle at za
            protected abstract float ArchGap(Vector3 p); // how far a point is inside the front wheel's opening

            // ---------------------------------------------------------------- parts every car has
            // inside skin of roof, pillars and door frames, seen through the glass
            protected void Lining(float above, float behind, float depth, Func<Piece, bool> of) { foreach (var q in pieces.ToArray()) if (of(q) || q.tag == "seal") { var s = q.s.Part(p => Mathf.Max(above - p.y, behind - p.z), 0f, true, -1); s.Thin(0.004f, 40f, 0.4f, 0, 0.003f); int had = Total; s.EmitBack(In(q.group), INTERIOR, q.tag == "seal" ? depth - 0.010f : depth); Count("(lining)", Total - had); } }

            // the closed dark drum over a wheel
            protected void Liner(float z, float r, float inner, Func<float, float, float> outer, Func<float, float> under = null)
            {
                var mb = In("Body"); int n = lod == 0 ? 28 : lod == 1 ? 14 : 8; float cy = WheelR(z); r += cy - B.wheelRadius; float Low(float e) => Mathf.Asin(Mathf.Clamp((cy - (under != null ? under(z + e * (r + 0.03f)) + 0.006f : B.rideHeight + 0.03f)) / r, 0f, 1f)); float lowA = Low(1f), lowB = Low(-1f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var g = new Vector3[4, n + 1]; var t = new Vector2[4, n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float a = Lerp(-lowA, Mathf.PI + lowB, i / (float)n), y = cy + Mathf.Sin(a) * r, zz = z + Mathf.Cos(a) * r;
                        if (a < 0f) zz = z + r; else if (a > Mathf.PI) zz = z - r;
                        float ox = outer(y, zz) - 0.012f; Vector3 P(float x, float k) => new Vector3(sd * x, cy + (y - cy) * k, z + (zz - z) * k);
                        g[0, i] = P(inner, 0f); g[1, i] = P(inner, 0.96f); g[2, i] = P(inner + 0.03f, 1f); g[3, i] = P(ox, 1f);
                        for (int j = 0; j < 4; j++) t[j, i] = new Vector2(a * r, j * 0.12f);
                    }
                    int from = mb.v.Count; mb.Grid(UNDER, g, t); int probe = from; for (int i = from; i < mb.v.Count; i++) if (Mathf.Abs(mb.v[i].y - (cy + r)) < 0.02f && Mathf.Abs(mb.v[i].x) > inner + 0.02f) probe = i;
                    if (mb.n[probe].y > 0f) mb.FlipFrom(from, UNDER);
                    // the slot between the sill and the drum
                    if (under != null && lod < 2) { float e = z > 0f ? -1f : 1f, zz = z + e * (r - 0.004f), bottom = under(zz) + 0.004f, ox = outer(bottom + 0.05f, zz) - 0.016f; mb.Box(UNDER, new Vector3(sd * (inner + ox) * 0.5f, bottom + 0.008f, zz), new Vector3(ox - inner, 0.006f, 0.052f)); }
                }
            }

            // a tube along a line on the surface
            protected void Bead(string group, int sub, IList<Vector3> path, float r, int sides = 6) { if (lod < 2) In(group).Tube(sub, path, r, lod == 0 ? sides : 4, 1, CLEAN); }

            protected void Pad(string group, int sub, Vector3 c, Vector3 size, float edge = 0.35f, Quaternion? q = null, int seg = 18, int rings = 8) { if (lod == 0) RoundBox(In(group), sub, c, size, q ?? Quaternion.identity, edge, seg, rings); else RoundBox(In(group), sub, c, size, q ?? Quaternion.identity, edge, lod == 1 ? 8 : 6, 4); }

            // a point of the surface: straight in from outside along `dir`
            public Vector3 Hit(Vector3 from, Vector3 dir) => Hit(F, from, dir);
            protected static Vector3 Hit(Func<Vector3, float> F, Vector3 from, Vector3 dir)
            {
                float t = 0f; for (int i = 0; i < 200 && t < 4f; i++) { float d = F(from + dir * t); if (d < 1e-5f) break; t += Mathf.Clamp(d * 0.6f, 1e-5f, 0.05f); }
                return Field.Snap(F, from + dir * t);
            }
            public Vector3 Out(Vector3 p) => Field.Grad(F, p).normalized;

            // ---------------------------------------------------------------- wheels
            // A pressed or cast face with openings: x = face(r, angle) over the wheel's plane, the
            // openings are cut out of it and their edges run back into the wheel.
            protected static Soup Face(Func<float, float, float> x, float r0, float r1, int nr, int na)
            {
                float X(Vector3 p) => p.x - x(Mathf.Sqrt(p.y * p.y + p.z * p.z), Mathf.Atan2(p.z, p.y)); var s = new Soup { field = X };
                for (int i = 0; i <= nr; i++) for (int k = 0; k < na; k++) { float r = Lerp(r0, r1, i / (float)nr), a = (k + (i & 1) * 0.5f) / na * Mathf.PI * 2f; s.p.Add(new Vector3(x(r, a), Mathf.Cos(a) * r, Mathf.Sin(a) * r)); s.cut.Add(0); }
                for (int i = 0; i < nr; i++) for (int k = 0; k < na; k++)
                    {
                        int a = i * na + k, b = i * na + (k + 1) % na, c = a + na, d = b + na;
                        if ((i & 1) == 0) { s.t.AddRange(new[] { a, c, b, b, c, d }); } else { s.t.AddRange(new[] { a, c, d, a, d, b }); }
                    }
                if (Vector3.Cross(s.p[s.t[1]] - s.p[s.t[0]], s.p[s.t[2]] - s.p[s.t[0]]).x < 0f) for (int i = 0; i < s.t.Count; i += 3) (s.t[i + 1], s.t[i + 2]) = (s.t[i + 2], s.t[i + 1]);
                return s;
            }

            // tyre, barrel and brake disc for the size in the spec; the face is the car's own
            protected static void WheelBase(MeshBuilder mb, float R, float Rr, float tw, int lod, float discR)
            {
                float w = tw / 2f; bool f = lod == 0; int seg = f ? 52 : lod == 1 ? 24 : 14;
                mb.Lathe(TYRE, TyreProfile(R, Rr, w), seg, Vector3.zero, true, 1f, TYRE_V);
                void Ring(int sub, float x, float r, float thick, int sides) { var l = new List<Vector3>(); for (int k = 0; k <= seg; k++) { float a = k / (float)seg * Mathf.PI * 2; l.Add(new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r)); } mb.Tube(sub, l, thick, sides, 1); }
                mb.Cylinder(RIM, new Vector3(-w * 0.78f, 0, 0), new Vector3(w * 0.78f, 0, 0), Rr - 0.006f, Rr - 0.006f, f ? 48 : lod == 1 ? 18 : 10, false, false, true);
                if (lod < 2) Ring(RIM, w * 0.8f, Rr - 0.002f, 0.0075f, f ? 8 : 4);
                mb.Disc(WDARK, new Vector3(-w * 0.72f, 0, 0), Vector3.right, Rr - 0.01f, f ? 28 : 12);
                if (!f) return;
                float xd = -w * 0.2f, hat = discR * 0.55f;
                foreach (float s in new[] { -1f, 1f }) mb.Disc(DISC, new Vector3(xd + s * 0.0095f, 0, 0), new Vector3(s, 0, 0), discR, 44, null, hat);
                mb.Cylinder(DISC, new Vector3(xd - 0.0095f, 0, 0), new Vector3(xd + 0.0095f, 0, 0), discR, discR, 44, false, false);
                mb.Cylinder(WDARK, new Vector3(xd, 0, 0), new Vector3(w * 0.3f, 0, 0), hat, hat * 0.95f, 24, false, true);
                mb.Cylinder(WDARK, new Vector3(w * 0.66f, -Rr + 0.022f, 0.012f), new Vector3(w * 0.66f + 0.026f, -Rr + 0.03f, 0.012f), 0.0042f, 0.003f, 6, false, true); // valve
            }
        }
    }
}
