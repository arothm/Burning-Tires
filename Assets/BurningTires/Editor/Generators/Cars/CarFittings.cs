using System;
using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // Parts the modelled cars share: separately meshed solids (bumpers, spoilers), lamps, grille
        // bars, seats, dashboards, mirrors, wheels. A car gives the places and sizes.
        public abstract partial class Model
        {
            // ---------------------------------------------------------------- solids beside the shell
            protected readonly List<Func<Vector3, float>> solids = new List<Func<Vector3, float>>();
            // the body and its bumpers and spoilers as one shape, for measuring
            protected float Whole(Vector3 p) { float d = F(p); foreach (var f in solids) d = Mathf.Min(d, f(p)); return d; }
            // a part with a shape of its own; it can be cut like the shell (of: q => q.tag == tag)
            protected void Solid(Func<Vector3, float> f, Vector3 lo, Vector3 hi, int mat, string tag, float scale = 0.6f, string group = "Body")
            {
                f = Sym(f); solids.Add(f); var g = f;
                Then(() =>
                {
                    float c = cell * scale, small = fine * scale, bend = Mathf.Cos((lod == 0 ? 9f : lod == 1 ? 18f : 34f) * Mathf.Deg2Rad); lo.x = -Mathf.Max(Mathf.Abs(lo.x), Mathf.Abs(hi.x)); hi.x = -lo.x;
                    lo -= Vector3.one * c * 1.7f; hi += Vector3.one * c * 1.7f; lo.x = -(Mathf.Ceil(hi.x / c) + 0.5f) * c; hi.x = -lo.x;
                    var s = Soup.Mesh(g, lo, hi, c); s.Refine((a, b, na, nb) => { float l = (a - b).magnitude; return l > small * 0.6f && Vector3.Dot(na, nb) < bend; }, 4);
                    pieces.Add(new Piece { s = s, mat = mat, group = group, tag = tag });
                });
            }

            // A bumper or lip: a band swept round the nose or tail and back along the flanks, light on
            // triangles. f: its field (see Band); mark: a line cut into it later, meshed finer.
            protected void Swept(Func<Vector3, float> f, bool front, float half, float mid, float tall, float thick, float end, float corner, float round, int mat, string tag, Func<Vector3, float> mark = null, string group = "Body")
            {
                f = Sym(f); solids.Add(f); var g = f; if (mark != null) lines.Add(mark);
                Then(() =>
                {
                    float dir = front ? 1f : -1f, r = Mathf.Max(0.004f, round * 0.57f), a = thick / 2f, b = tall / 2f; int per = lod == 0 ? 2 : lod == 1 ? 1 : 0, bends = lod == 0 ? 7 : lod == 1 ? 3 : 2;
                    // where the outer face lies: straight in from ahead, round the corner, then along the side
                    var at = new List<Vector3>(); Vector3 March(Vector3 o, Vector3 d) { float t = 0f; for (int i = 0; i < 300 && t < 3f; i++) { float e = g(o + d * t); if (e < 1e-5f) break; t += Mathf.Clamp(e * 0.6f, 1e-5f, 0.05f); } return Field.Snap(g, o + d * t); }
                    float cr = Mathf.Max(0.03f, corner * 0.6f), xs = half - cr, nose = Mathf.Abs(March(new Vector3(xs, mid, dir * 3f), Vector3.back * dir).z) - cr; int flat = lod == 0 ? 5 : 2;
                    for (int i = 0; i <= flat; i++) at.Add(March(new Vector3(xs * i / flat, mid, dir * 3f), Vector3.back * dir));
                    for (int i = 1; i <= bends; i++) { float t = i / (bends + 1f) * Mathf.PI / 2f; var d = new Vector3(Mathf.Sin(t), 0, dir * Mathf.Cos(t)); at.Add(March(new Vector3(xs, mid, dir * nose) + d * 0.6f, -d)); }
                    float z0 = nose, z1 = end + r; int run = lod == 0 ? 3 : 2; for (int i = 0; i <= run; i++) at.Add(March(new Vector3(1.6f, mid, dir * Lerp(z0, z1, i / (float)run)), Vector3.left));
                    // directions to the points of a rounded rectangle, seen from the middle of the section
                    var sec = new List<Vector2>(); for (int q = 0; q < 4; q++) { float sx = q == 0 || q == 3 ? 1f : -1f, sy = q < 2 ? 1f : -1f; for (int i = 0; i <= (lod == 2 ? 0 : per + 1); i++) { float t = (q + (lod == 2 ? 0.5f : i / (per + 1f))) * Mathf.PI / 2f; var v = new Vector2(sx * (a - r) + Mathf.Cos(t) * r, sy * (b - r) + Mathf.Sin(t) * r); sec.Add(v); } if (lod == 0 && q % 2 == 0) sec.Add(new Vector2(0, sy * b)); }
                    var s = new Soup { field = g }; var ring = new List<int[]>(); int m = sec.Count;
                    void Row(Vector3 c, Vector3 n, float shrink)
                    {
                        var row = new int[m]; for (int k = 0; k < m; k++) { var d = (n * sec[k].x + Vector3.up * sec[k].y).normalized; float lo = 0f, hi = Mathf.Max(a, b) * 1.6f; for (int i = 0; i < 22; i++) { float h = (lo + hi) / 2f; if (g(c + d * h) < 0f) lo = h; else hi = h; } row[k] = s.p.Count; s.p.Add(c + d * lo); s.cut.Add(0); } ring.Add(row);
                    }
                    var mids = new List<(Vector3 c, Vector3 n)>(); foreach (var p in at) { var n = Field.Grad(g, p); n.y = 0f; n.Normalize(); mids.Add((p - n * a, n)); }
                    var last = mids[mids.Count - 1]; for (int i = 1; i <= (lod == 0 ? 3 : 1); i++) { float t = i / (lod == 0 ? 3f : 1f) * 0.94f * Mathf.PI / 2f; mids.Add((last.c + Vector3.back * dir * r * Mathf.Sin(t), last.n)); }
                    for (int i = mids.Count - 1; i >= 0; i--) { var (c, n) = mids[i]; if (c.x < 1e-4f) continue; Row(new Vector3(-c.x, c.y, c.z), new Vector3(-n.x, 0, n.z), 1f); } foreach (var (c, n) in mids) Row(c, n, 1f);
                    void T(int x, int y, int z) { if (Vector3.Cross(s.p[y] - s.p[x], s.p[z] - s.p[x]).sqrMagnitude > 1e-16f) s.t.AddRange(new[] { x, y, z }); }
                    // the left half's sections run the same way round: outward, then up
                    for (int i = 0; i < ring.Count - 1; i++) for (int k = 0; k < m; k++) { int k1 = (k + 1) % m; T(ring[i][k], ring[i + 1][k], ring[i + 1][k1]); T(ring[i][k], ring[i + 1][k1], ring[i][k1]); }
                    foreach (int e in new[] { 0, ring.Count - 1 }) { Vector3 c = Vector3.zero; foreach (int i in ring[e]) c += s.p[i]; c /= m; int ci = s.p.Count; s.p.Add(Field.Snap(g, c)); s.cut.Add(0); for (int k = 0; k < m; k++) { int k1 = (k + 1) % m; if (e == 0) T(ci, ring[e][k], ring[e][k1]); else T(ci, ring[e][k1], ring[e][k]); } }
                    s.Orient(); if (mark != null) s.Refine((u, v, _, _) => { float l = (u - v).magnitude; return l > fine * 0.9f && Mathf.Abs(mark((u + v) * 0.5f)) < l * 0.6f; }, 5);
                    pieces.Add(new Piece { s = s, mat = mat, group = group, tag = tag });
                });
            }

            // ---------------------------------------------------------------- strips and rings
            protected static List<Vector3> Circle(Vector3 c, float r, Quaternion q, int n = 24) { var l = new List<Vector3>(); for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f; l.Add(c + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); } return l; }
            // a level grille bar along a path: rounded front edge, open at the back
            protected void Slat(string group, int sub, IList<Vector3> path, float h, float d, Vector3 forward)
            {
                var mb = In(group); var prof = lod == 0 ? new[] { (-d, 0.5f), (-0.3f * h, 0.5f), (-0.05f * h, 0.28f), (-0.05f * h, -0.28f), (-0.3f * h, -0.5f), (-d, -0.5f) } : new[] { (-d, 0.5f), (0f, 0.4f), (0f, -0.4f), (-d, -0.5f) };
                var g = new Vector3[path.Count, prof.Length]; var t = new Vector2[path.Count, prof.Length];
                for (int i = 0; i < path.Count; i++) for (int k = 0; k < prof.Length; k++) { g[i, k] = path[i] + forward * prof[k].Item1 + Vector3.up * (prof[k].Item2 * h); t[i, k] = new Vector2(path[i].x, k * 0.01f); }
                int from = mb.v.Count; mb.Grid(sub, g, t); if (Vector3.Dot(mb.n[from + prof.Length / 2], forward) < 0f) mb.FlipFrom(from, sub);
            }
            // a round shell about the axis q * forward: profile (radius, height along the axis), seen from its front
            protected void Dish(string group, int sub, Vector3 c, Quaternion q, (float r, float z)[] prof, int seg, Func<Vector3, Vector2> uv = null)
            {
                var mb = In(group); var g = new Vector3[prof.Length, seg]; var t = new Vector2[prof.Length, seg];
                for (int i = 0; i < prof.Length; i++) for (int k = 0; k < seg; k++) { float a = k / (float)seg * Mathf.PI * 2f; var o = new Vector3(Mathf.Cos(a) * prof[i].r, Mathf.Sin(a) * prof[i].r, prof[i].z); g[i, k] = c + q * o; t[i, k] = uv != null ? uv(o) : new Vector2(o.x, o.y); }
                int from = mb.v.Count; mb.Grid(sub, g, t, true); var f = q * Vector3.forward; float s = 0f; for (int i = from; i < mb.v.Count; i++) s += Vector3.Dot(mb.n[i], f); if (s < 0f) mb.FlipFrom(from, sub);
                for (int i = from; i < mb.v.Count; i++) if ((mb.v[i] - c - f * Vector3.Dot(mb.v[i] - c, f)).sqrMagnitude < 1e-10f) mb.n[i] = f;
            }

            // ---------------------------------------------------------------- lamps
            // a round sealed-beam headlamp: bright ring, bowl, bulb cap, ribbed domed glass. c: middle of the glass's edge
            protected void RoundLamp(Vector3 c, float r, Quaternion q, float deep = 0.042f, int ring = CHROME)
            {
                Vector2 uv(Vector3 o) => new Vector2(0.5f + o.x / r * 0.42f, 0.42f + o.y / r * 0.40f); int seg = lod == 0 ? 36 : lod == 1 ? 16 : 10;
                if (lod == 2) { Dish("Body", HEAD, c, q, new[] { (r, 0f), (r * 0.6f, r * 0.12f), (0f, r * 0.18f) }, seg, uv); return; }
                In("Body").Tube(ring, Circle(c, r + 0.003f, q, seg), 0.0052f, lod == 0 ? 8 : 4, 1, CLEAN);
                Dish("Body", HEAD, c, q, new[] { (r, -0.002f), (r * 0.94f, -deep * 0.35f), (r * 0.8f, -deep * 0.62f), (r * 0.55f, -deep * 0.86f), (r * 0.3f, -deep * 0.97f), (0f, -deep) }, seg, uv);
                Dish("Body", HEAD, c, q, new[] { (r * 0.20f, -deep * 0.98f), (r * 0.20f, -deep * 0.45f), (r * 0.14f, -deep * 0.3f), (0f, -deep * 0.24f) }, 16, _ => new Vector2(0.5f, 0.95f));
                Dish("Body", LENS, c, q, new[] { (r, 0f), (r * 0.82f, r * 0.07f), (r * 0.55f, r * 0.135f), (r * 0.28f, r * 0.17f), (0f, r * 0.182f) }, seg, o => new Vector2(o.x, o.y));
            }
            // lamps of the eighties: ribbed clear glass, a bright bowl, one bulb; green-grey window glass
            protected static void EightiesMaterials(Material[] m)
            {
                m[GLASS] = Shared("glass80", () => Transparent(GenAssets.Lit("Car_GlassGreenGrey", new Color(0.075f, 0.095f, 0.088f), null, 1f, 0f, 0.95f), 0.42f)); m[PAINT].SetFloat("_DetailNormalMapScale", 0.12f);
                m[INTERIOR] = Shared("interior80", () => GenAssets.Lit("Car_InteriorCharcoal", new Color(0.19f, 0.19f, 0.2f), TextureGen.Fabric(), 6f, 0f, 0.5f, 0.6f));
                m[LENS] = Shared("lens80", () => Transparent(GenAssets.Lit("Car_LampLensRibbed", new Color(0.30f, 0.31f, 0.32f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.2f), 0.2f));
                m[HEAD] = Shared("head80", () => Emissive(GenAssets.Lit("Car_LampReflector", new Color(0.88f, 0.89f, 0.9f), TextureGen.LampRibs(), 1f, 0.15f, 0.8f, 0.4f), Color.black, TextureGen.LampGlow(true)));
                m[TAIL] = Shared("tail80", () => Emissive(GenAssets.Lit("Car_LampTailRibbed", new Color(0.62f, 0.022f, 0.025f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.3f), Color.black, TextureGen.LampGlow(false)));
                m[IND] = Shared("ind80", () => Emissive(GenAssets.Lit("Car_LampAmberRibbed", new Color(0.95f, 0.36f, 0.03f), TextureGen.LampRibs(), 9f, 0f, 0.95f, 0.3f), Color.black, null));
                m[REV] = Shared("rev80", () => Emissive(GenAssets.Lit("Car_LampClearRibbed", new Color(0.78f, 0.79f, 0.8f), TextureGen.LampRibs(), 9f, 0.25f, 0.95f, 0.3f), Color.black));
            }
            // clear covers, smooth reflectors and lenses
            protected static void ModernMaterials(Material[] m)
            {
                m[PAINT].SetFloat("_DetailNormalMapScale", 0.12f); m[GLASS] = Shared("glassnew", () => Transparent(GenAssets.Lit("Car_GlassTinted", new Color(0.05f, 0.06f, 0.06f), null, 1f, 0f, 0.96f), 0.5f));
                m[INTERIOR] = Shared("interior80", () => GenAssets.Lit("Car_InteriorCharcoal", new Color(0.19f, 0.19f, 0.2f), TextureGen.Fabric(), 6f, 0f, 0.5f, 0.6f));
                m[HEAD] = Shared("headnew", () => Emissive(GenAssets.Lit("Car_LampReflectorClear", new Color(0.88f, 0.89f, 0.9f), TextureGen.LampRibs(), 1f, 0.6f, 0.9f, 0.05f), Color.black, TextureGen.LampGlow(true)));
                m[TAIL] = Shared("tailnew", () => Emissive(GenAssets.Lit("Car_LampTailClear", new Color(0.55f, 0.012f, 0.016f), TextureGen.LampRibs(), 14f, 0f, 0.97f, 0.10f), Color.black, TextureGen.LampGlow(false)));
                m[IND] = Shared("indnew", () => Emissive(GenAssets.Lit("Car_LampAmberClear", new Color(0.92f, 0.36f, 0.04f), TextureGen.LampRibs(), 14f, 0f, 0.97f, 0.10f), Color.black, null));
                m[REV] = Shared("revnew", () => Emissive(GenAssets.Lit("Car_LampWhiteClear", new Color(0.80f, 0.81f, 0.82f), TextureGen.LampRibs(), 14f, 0.25f, 0.97f, 0.12f), Color.black));
            }
            // a round reflector with its bulb or projector behind a clear cover; `under`: how far its ring lies below the surface
            protected void Reflector(Vector2 at, float r, float under = 0.018f, float deep = 0.032f, bool rear = false, int ring = CHROME)
            {
                for (int sd = -1; sd <= 1; sd += 2) { var h = Hit(new Vector3(sd * at.x, at.y, rear ? -2.9f : 2.9f), rear ? Vector3.forward : Vector3.back); var f = rear ? Vector3.back : Vector3.forward; var n = Vector3.Slerp(f, Out(h), 0.25f); RoundLamp(h - f * under - n * r * 0.1f, r, Quaternion.LookRotation(n), deep, ring); }
            }
            protected static Material SilverRim() => Shared("rimsilver", () => GenAssets.Lit("Car_RimSilver", new Color(0.56f, 0.57f, 0.585f), TextureGen.PaintDetail(), 2f, 0.97f, 0.62f, 0.15f));

            // ---------------------------------------------------------------- outside fittings
            // a flat trim laid on the side of the car, given in the side view
            protected void SidePatch(MeshBuilder mb, int sub, Outline o, int side, float lift)
            {
                var pts = new List<Vector3>(); Vector2 mid = Vector2.zero; foreach (var p in o.Points) mid += p; mid /= o.Points.Count;
                Vector3 At(Vector2 p) { var h = Hit(new Vector3(side * 1.3f, p.y, p.x), Vector3.left * side); return h + Out(h) * lift; }
                int c = mb.Add(At(mid), Out(At(mid)), CLEAN), first = mb.v.Count, n = o.Points.Count;
                foreach (var p in o.Points) { var h = At(p); mb.Add(h, Out(h), CLEAN); }
                for (int i = 0; i < n; i++) mb.TriN(sub, c, first + i, first + (i + 1) % n);
                foreach (var p in o.Points) pts.Add(At(p) - Out(At(p)) * 0.004f); pts.Add(pts[0]); mb.Tube(sub, pts, 0.0045f, 6, 1, CLEAN);
            }
            // a flat strip on the flanks along points of the side view: stripes and pillars of the farthest model
            protected float stripOut = 0.008f; // how far side strips stand off the skin
            protected void SideStrip(int sub, float wide, params (float z, float y)[] line)
            {
                var mb = In("Body"); for (int sd = -1; sd <= 1; sd += 2)
                {
                    int first = mb.v.Count, n = line.Length; for (int i = 0; i < n; i++) { var a = line[Mathf.Max(0, i - 1)]; var b = line[Mathf.Min(n - 1, i + 1)]; var o = new Vector2(-(b.y - a.y), b.z - a.z).normalized * wide / 2f; foreach (float s in new[] { -1f, 1f }) { var h = Hit(new Vector3(sd * 1.4f, line[i].y + s * o.y, line[i].z + s * o.x), Vector3.left * sd); mb.Add(h + Out(h) * stripOut, Vector3.right * sd, CLEAN); } }
                    for (int i = 0; i < n - 1; i++) mb.QuadN(sub, first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
                }
            }
            // A lip along the foot of a bumper: it stands `reach` ahead of the skin at height y, `tall` high, and runs out to nothing at x = half
            protected void Lip(float y, float half, bool front, float reach, float tall, int mat, string group = "Body")
            {
                var mb = In(group); var f = front ? Vector3.forward : Vector3.back; int n = lod == 0 ? 36 : lod == 1 ? 14 : reach > 0.08f ? 12 : 6; var prof = lod == 2 ? reach > 0.08f ? new[] { (-0.012f, 0.5f), (0.96f, 0.1f), (1f, -0.5f) } : new[] { (-0.012f, 0.5f), (1f, -0.2f), (-0.012f, -0.5f) } : new[] { (-0.012f, 0.5f), (0.45f, 0.30f), (0.93f, 0.02f), (1f, -0.12f), (0.93f, -0.26f), (0.3f, -0.5f), (-0.012f, -0.5f) };
                var g = new Vector3[n + 1, prof.Length]; var t = new Vector2[n + 1, prof.Length];
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Sin((i / (float)n - 0.5f) * Mathf.PI) , x = a * half, e = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(a), 6f)), 0.5f); var o = Vector3.zero;
                    for (int k = 0; k < prof.Length; k++) { float at = y + prof[k].Item2 * tall * Mathf.Lerp(0.3f, 1f, e); var h = Hit(new Vector3(x, at, 0) + f * 2.9f, -f); if (k == 0) { o = Out(h); o.y = 0f; o.Normalize(); } g[i, k] = h + o * (prof[k].Item1 < 0f ? prof[k].Item1 : prof[k].Item1 * reach * e); t[i, k] = mat == PAINT ? CLEAN : new Vector2(x, at); }
                }
                int from = mb.v.Count; mb.Grid(mat, g, t); if (mb.n[from + n / 2 * prof.Length + 1].y < 0f) mb.FlipFrom(from, mat);
            }
            // the same on the nose or tail, along points (x, y): slots and lamps too thin for the farthest model's mesh
            protected string stripOn = "Body"; // the part that carries it
            protected void EndStrip(int sub, float high, bool front, bool both, params (float x, float y)[] line)
            {
                var mb = In(stripOn); var f = front ? Vector3.forward : Vector3.back; foreach (int sd in both ? new[] { -1, 1 } : new[] { 1 })
                {
                    int first = mb.v.Count; foreach (var (x, y) in line) foreach (float s in new[] { -0.5f, 0.5f }) { var h = Hit(Whole, new Vector3(sd * x, y + s * high, 0) + f * 2.9f, -f); mb.Add(h + f * 0.010f, f, CLEAN); }
                    for (int i = 0; i < line.Length - 1; i++) mb.QuadN(sub, first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
                }
            }
            // a level line round a whole bumper on the farther models, back to z = `end` on the flanks; half, corner: as given to Swept
            protected void BumperLine(int sub, float y, float high, bool front, float half, float corner, float end)
            {
                var mb = In("Body"); float dir = front ? 1f : -1f, xs = half - corner, nose = Mathf.Abs(Hit(Whole, new Vector3(xs, y, dir * 2.9f), Vector3.back * dir).z) - corner; int bends = lod == 1 ? 5 : 2, flat = lod == 1 ? 4 : 2;
                foreach (int sd in new[] { -1, 1 })
                {
                    int first = mb.v.Count, n = 0; void Put(Vector3 from, Vector3 d) { d.x *= sd; from.x *= sd; foreach (float s in new[] { -0.5f, 0.5f }) mb.Add(Hit(Whole, from + Vector3.up * (y + s * high), d) - d * (lod == 1 ? 0.003f : 0.008f), -d, CLEAN); n++; }
                    for (int i = 0; i <= flat; i++) Put(new Vector3(xs * i / flat, 0, dir * 2.9f), Vector3.back * dir);
                    for (int i = 1; i <= bends; i++) { float a = i / (bends + 1f) * Mathf.PI / 2f; var d = new Vector3(Mathf.Sin(a), 0, dir * Mathf.Cos(a)); Put(new Vector3(xs, 0, dir * nose) + d * 0.6f, -d); }
                    foreach (float z in new[] { nose, end }) Put(new Vector3(1.6f, 0, dir * z), Vector3.left);
                    for (int i = 0; i < n - 1; i++) mb.QuadN(sub, first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
                }
            }
            // door mirror on an arm; at: where the arm meets the door in the side view (z, y); size: width, height, depth
            protected void DoorMirrors(Vector2 at, Vector3 size, int shell, float arm = 0.035f, float edge = 0.42f, float turn = 7f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    string g = sd < 0 ? "Door_FL" : "Door_FR"; var foot = Hit(new Vector3(sd * 1.3f, at.y, at.x), Vector3.left * sd); var q = Quaternion.Euler(0, sd * -turn, 0);
                    Pad(g, UNDER, foot + new Vector3(sd * arm * 0.6f, 0.002f, -0.004f), new Vector3(arm * 2.2f + 0.03f, size.y * 0.42f, size.z * 0.8f), 0.5f);
                    var c = foot + new Vector3(sd * (arm + size.x * 0.5f), size.y * 0.2f, 0.004f); Pad(g, shell, c, size, edge, q, 26, 14);
                    if (lod == 0) Pad(g, CHROME, c + q * new Vector3(0, 0, -size.z * 0.465f), new Vector3(size.x * 0.86f, size.y * 0.8f, 0.012f), 0.28f, q, 22, 6);
                }
            }
            // an empty badge: a bright frame round a dark field
            protected void Badge(string group, Vector3 at, Vector3 n, Vector2 size, float edge, Vector3 up, float lift = 0.003f)
            {
                if (lod > 0) return; var q = Quaternion.LookRotation(n, up); RoundBox(In(group), CHROME, at + n * lift, new Vector3(size.x, size.y, 0.010f), q, edge, 24, 6); RoundBox(In(group), TRIM, at + n * (lift + 0.0035f), new Vector3(size.x * 0.81f, size.y * 0.78f, 0.006f), q, edge, 24, 6);
            }
            // a round lamp's outline on the skin about the point seen from ahead or behind at (x, y)
            protected Func<Vector3, float> Round(Vector2 at, float r, bool rear = false) { var c = Hit(new Vector3(at.x, at.y, rear ? -2.9f : 2.9f), rear ? Vector3.forward : Vector3.back); return Sym(p => (p - c).magnitude - r); }
            protected void RoundBadge(string group, Vector3 at, Vector3 n, float r)
            {
                if (lod > 0) return; var q = Quaternion.LookRotation(n, Vector3.up); Dish(group, TRIM, at, q, new[] { (r, 0.002f), (r * 0.6f, 0.004f), (0f, 0.005f) }, 28); In(group).Tube(CHROME, Circle(at + n * 0.002f, r, q, 28), r * 0.085f + 0.0015f, 8, 1, CLEAN);
            }
            // tailpipes: a tube open at the back, and the silencer it comes from
            protected void Tailpipes(float r, Vector3? silencer = null, Vector3? size = null, int sub = CHROME)
            {
                var mb = In("Body"); int seg = lod == 0 ? 24 : 8;
                foreach (var e in Exhausts)
                {
                    var a = e + new Vector3(0, 0, 0.2f); mb.Cylinder(sub, a, e, r, r, seg, false, false);
                    if (lod > 0) { mb.Disc(DARK, e, Vector3.back, r, seg); continue; }
                    mb.Cylinder(UNDER, a, e, r - 0.003f, r - 0.003f, seg, true, false, true); mb.Disc(sub, e, Vector3.back, r, seg, null, r - 0.003f);
                }
                if (lod == 0 && silencer != null) RoundBox(mb, CHROME, silencer.Value, size ?? new Vector3(0.34f, 0.12f, 0.36f), Quaternion.identity, 0.4f, 20, 8);
            }
            // the same with square-edged tips, hx by hy (half); power: how square; lean: the tip's upper edge stands back
            protected void SquarePipes(float hx, float hy, float deep = 0.2f, int sub = CHROME, float power = 6f, float lean = 0f)
            {
                var mb = In("Body"); int seg = lod == 0 ? 36 : lod == 1 ? 16 : 8;
                void Ring(int mat, Vector3 e, (float inset, float z)[] rows, bool inward)
                {
                    var g = new Vector3[rows.Length, seg]; var t = new Vector2[rows.Length, seg];
                    for (int i = 0; i < rows.Length; i++) for (int k = 0; k < seg; k++) { float a = (k + 0.5f) / seg * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a), x = (hx - rows[i].inset) * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power), y = (hy - rows[i].inset) * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power); g[i, k] = e + new Vector3(x, y, rows[i].z + lean * y); t[i, k] = new Vector2(k * 0.01f, rows[i].z); }
                    int from = mb.v.Count; mb.Grid(mat, g, t, true); var o = mb.v[from] - e; o.z = 0f; if (Vector3.Dot(mb.n[from], o) < 0f != inward) mb.FlipFrom(from, mat);
                }
                foreach (var e in Exhausts)
                {
                    Ring(sub, e, lod == 0 ? new[] { (0f, deep), (0f, 0.003f), (0.0012f, 0.0006f), (0.0035f, 0f) } : new[] { (0f, deep), (0f, 0f) }, false);
                    if (lod == 0) Ring(UNDER, e, new[] { (0.0035f, 0f), (0.0045f, 0.003f), (0.0045f, deep * 0.8f) }, true);
                    float z = lod == 0 ? deep * 0.7f : 0.004f; int q = mb.v.Count; foreach (var (sx, sy) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) mb.Add(e + new Vector3(sx * hx * 0.97f, sy * hy * 0.97f, z + lean * sy * hy), Vector3.back, new Vector2(sx * hx, sy * hy)); mb.QuadN(DARK, q, q + 1, q + 2, q + 3);
                }
            }
            // The engine of a mid-engined car under its glass, from z0 (front) to z1: a dark tub, the block, two covers in `covers`, the intake between them.
            protected void EngineBay(float z0, float z1, float half, float floor, float top, int covers, int intake = UNDER, float bank = 0.21f)
            {
                var mb = In("Body"); var I = Quaternion.identity; float mid = (z0 + z1) * 0.5f, l = z0 - z1;
                mb.Box(UNDER, new Vector3(0, floor, mid), new Vector3(half * 2f, 0.03f, l)); mb.Box(UNDER, new Vector3(0, (floor + top) * 0.5f, z0), new Vector3(half * 2f, top - floor, 0.02f)); mb.Box(UNDER, new Vector3(0, (floor + top) * 0.5f - 0.04f, z1), new Vector3(half * 2f, top - floor - 0.08f, 0.02f)); foreach (int sd in new[] { -1, 1 }) mb.Box(UNDER, new Vector3(sd * half, (floor + top) * 0.5f, mid), new Vector3(0.02f, top - floor, l));
                float el = Mathf.Min(0.66f, l * 0.72f), ey = top - 0.13f; RoundBox(mb, TRIM, new Vector3(0, (floor + ey) * 0.5f, mid), new Vector3(bank * 2f + 0.10f, ey - floor, el), I, 0.15f, 18, 6);
                foreach (int sd in new[] { -1, 1 })
                {
                    var q = Quaternion.Euler(0, 0, sd * -20f); var c = new Vector3(sd * bank, ey, mid); RoundBox(mb, covers, c, new Vector3(0.150f, 0.090f, el), q, 0.28f, 22, 8);
                    if (lod == 0) for (int i = 0; i < 5; i++) RoundBox(mb, covers, c + q * new Vector3(0, 0.046f, (i - 2) * el * 0.19f), new Vector3(0.110f, 0.010f, 0.014f), q, 0.4f, 8, 4);
                    if (lod == 0) for (int i = 0; i < 4; i++) { float z = mid + (i - 1.5f) * el * 0.22f; mb.Tube(intake, new List<Vector3> { new Vector3(sd * 0.03f, ey + 0.055f, z), new Vector3(sd * 0.075f, ey + 0.050f, z), new Vector3(sd * 0.112f, ey + 0.005f, z) }, 0.020f, 10, 2); }
                }
                if (lod > 0) return; RoundBox(mb, intake, new Vector3(0, ey + 0.035f, mid), new Vector3(0.105f, 0.085f, el * 0.94f), I, 0.35f, 20, 8); mb.Tube(TRIM, new List<Vector3> { new Vector3(0, ey + 0.03f, mid + el * 0.45f), new Vector3(0, ey + 0.03f, z0 - 0.09f), new Vector3(half * 0.6f, ey - 0.02f, z0 - 0.07f), new Vector3(half - 0.03f, ey - 0.06f, z0 - 0.07f) }, 0.038f, 12, 3);
            }
            // a wing's blade across the car: middle at (y, z), nose first; pitch: degrees the tail end stands up; sweep, droop: how far the ends lie back and down (per x squared); tip: the ends' chord against the middle's
            protected void Blade(string group, int sub, float half, float y, float z, float chord, float thick, float pitch, float sweep = 0f, float droop = 0f, float tip = 1f)
            {
                var mb = In(group); int n = lod == 0 ? 30 : lod == 1 ? 12 : droop > 0.08f ? 14 : 6; var sec = lod == 2 ? new[] { (0f, 0f), (0.35f, 1f), (1f, 0.05f), (0.45f, -0.7f) } : new[] { (0f, 0f), (0.03f, 0.45f), (0.16f, 0.90f), (0.38f, 1f), (0.70f, 0.66f), (1f, 0.14f), (1f, -0.10f), (0.65f, -0.45f), (0.25f, -0.66f), (0.04f, -0.42f) };
                var g = new Vector3[n + 3, sec.Length]; var t = new Vector2[n + 3, sec.Length]; float sn = Mathf.Sin(pitch * Mathf.Deg2Rad), cs = Mathf.Cos(pitch * Mathf.Deg2Rad);
                for (int i = 0; i < n + 3; i++)
                {
                    bool end = i == 0 || i == n + 2; float a = Mathf.Clamp((i - 1f) / n, 0f, 1f) * 2f - 1f, x = a * half + (end ? Mathf.Sign(a) * thick * 0.25f : 0f), c = chord * Mathf.Lerp(1f, tip, a * a), h = thick * 0.5f * (end ? 0.25f : 1f);
                    for (int k = 0; k < sec.Length; k++) { float u = (0.5f - sec[k].Item1) * c, v = sec[k].Item2 * h; g[i, k] = new Vector3(x, y - droop * x * x + v * cs - u * sn, z - sweep * x * x + u * cs + v * sn); t[i, k] = sub == PAINT ? CLEAN : new Vector2(x, g[i, k].z); }
                }
                int from = mb.v.Count; mb.Grid(sub, g, t, true); if (mb.n[from + (n / 2 + 1) * sec.Length + (sec.Length > 4 ? 3 : 1)].y < 0f) mb.FlipFrom(from, sub);
                foreach (int e in new[] { 0, n + 2 }) { var o = Vector3.right * (e == 0 ? -1f : 1f); int first = mb.v.Count; for (int k = 0; k < sec.Length; k++) mb.Add(g[e, k], o, t[e, k]); for (int k = 1; k < sec.Length - 1; k++) mb.TriN(sub, first, first + k, first + k + 1); }
            }
            // an upright plate at x, between two edges given in the side view (z, y) with as many points: wing arms, fins, end plates
            protected void Fin(string group, int sub, float x, float thick, (float z, float y)[] a, (float z, float y)[] b, float lean = 0f)
            {
                var mb = In(group); int n = a.Length; Vector3 P((float z, float y) q, float s) => new Vector3(x + s * thick * 0.5f + lean * (q.y - a[0].y), q.y, q.z); Vector2 T((float z, float y) q) => sub == PAINT ? CLEAN : new Vector2(q.z, q.y);
                foreach (float s in new[] { -1f, 1f }) { int first = mb.v.Count; for (int i = 0; i < n; i++) { mb.Add(P(a[i], s), Vector3.right * s, T(a[i])); mb.Add(P(b[i], s), Vector3.right * s, T(b[i])); } for (int i = 0; i < n - 1; i++) mb.QuadN(sub, first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2); }
                if (lod == 2) return;
                void Edge((float z, float y) p, (float z, float y) q, Vector3 o) { var d = P(q, 0f) - P(p, 0f); var m = Vector3.Cross(d, Vector3.right).normalized; if (d.sqrMagnitude < 1e-9f) return; if (Vector3.Dot(m, o) < 0f) m = -m; int f = mb.v.Count; mb.Add(P(p, -1f), m, T(p)); mb.Add(P(p, 1f), m, T(p)); mb.Add(P(q, 1f), m, T(q)); mb.Add(P(q, -1f), m, T(q)); mb.QuadN(sub, f, f + 1, f + 2, f + 3); }
                for (int i = 0; i < n - 1; i++) { var o = P(a[i], 0f) - P(b[i], 0f) + P(a[i + 1], 0f) - P(b[i + 1], 0f); Edge(a[i], a[i + 1], o); Edge(b[i], b[i + 1], -o); }
                Edge(a[0], b[0], P(a[0], 0f) - P(a[1], 0f)); Edge(a[n - 1], b[n - 1], P(a[n - 1], 0f) - P(a[n - 2], 0f));
            }
            // half the width of an outline at height y, less a margin (outlines that start at the middle)
            protected static float Span(Outline o, float y, float margin, float from = 0f) { float x = from; while (x < 1.2f && o.D(x, y) < -margin) x += 0.004f; return x; }
            // six-sided cells across an opening; at: the point under the skin for an (x, y) of the front view
            protected void HexMesh(string group, int sub, Outline o, float s, float margin, Func<float, float, Vector3> at, float y0, float y1, float half, float wire = 0.0028f)
            {
                float dx = s * 1.5f, dy = s * Mathf.Sqrt(3f); var mb = In(group); int n = Mathf.CeilToInt(half / dx), m = Mathf.CeilToInt((y1 - y0) / dy) + 1; bool Out2(Vector2 q) => o.D(Mathf.Abs(q.x), q.y) > -margin;
                for (int i = -n; i <= n; i++) for (int j = 0; j < m; j++) for (int e = 0; e < 3; e++)
                {
                    float cx = i * dx, cy = y0 + (j + (i & 1) * 0.5f) * dy, a0 = e * 60f * Mathf.Deg2Rad, a1 = (e + 1) * 60f * Mathf.Deg2Rad; Vector2 p = new Vector2(cx + Mathf.Cos(a0) * s, cy + Mathf.Sin(a0) * s), q = new Vector2(cx + Mathf.Cos(a1) * s, cy + Mathf.Sin(a1) * s);
                    if (!Out2(p) && !Out2(q)) mb.Tube(sub, new List<Vector3> { at(p.x, p.y), at(q.x, q.y) }, wire, 3, 1);
                }
            }
            // the invented number plate, upright or leaning with the panel behind it
            protected void NumberPlate(float y, float w = 0.31f, float h = 0.105f, float lift = 0.006f, string group = "Body", bool front = false)
            {
                var d = front ? Vector3.back : Vector3.forward; float from = front ? 2.9f : -2.9f; Vector3 On(float yy) => Hit(new Vector3(0, yy, from), d); Vector3 lo = On(y - h / 2f), hi = On(y + h / 2f); var n = Vector3.ProjectOnPlane(-d, hi - lo).normalized;
                Vector3 mid = (lo + hi) * 0.5f, up = (hi - lo).normalized; float s = front ? -1f : 1f; if (lod == 2) lift += 0.014f; if (lod == 0) RoundBox(In(group), TRIM, mid + n * (lift - 0.004f), new Vector3(w + 0.012f, h + 0.012f, 0.008f), Quaternion.LookRotation(n, up), 0.12f, 20, 6);
                In(group).Patch(PLATE, (u, v) => mid + n * (lift + 0.0015f) + new Vector3((0.5f - u) * w * s, 0, 0) + up * ((v - 0.5f) * h), 4, 1, n, 0f);
            }
            // a plate on a bumper or a bare panel, its middle at c
            protected void PlateAt(Vector3 c, float w, float h, bool front)
            {
                var n = front ? Vector3.forward : Vector3.back; float s = front ? -1f : 1f; if (lod == 0) RoundBox(In("Body"), TRIM, c, new Vector3(w + 0.012f, h + 0.012f, 0.010f), Quaternion.LookRotation(n), 0.1f, 20, 6);
                In("Body").Patch(PLATE, (u, v) => c + n * 0.0065f + new Vector3((0.5f - u) * w * s, (v - 0.5f) * h, 0), 4, 1, n, 0f);
            }
            // wipers on the windscreen: blades from (x0, y) to (x1, y), arms from px. `steep`: the screen's slope as (z, y) rise
            protected void WiperPair(float baseY, float baseZ, params (float x0, float x1, float px)[] w)
            {
                if (lod > 1) return; Vector3 On(float x, float y, float lift) { var q = Hit(new Vector3(x, y + 0.45f, baseZ + 0.36f), new Vector3(0, -0.78f, -0.62f).normalized); return q + Out(q) * lift; }
                float y0 = 0f; { var q = On(0f, baseY, 0f); y0 = baseY - q.y; } // aim so the blade's foot lies at baseY
                foreach (var (x0, x1, px) in w)
                {
                    var blade = new List<Vector3>(); var arm = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; blade.Add(On(Lerp(x0, x1, t), baseY + y0 + 0.018f + 0.012f * t, 0.012f)); }
                    for (int i = 0; i <= 6; i++) { float t = i / 6f; arm.Add(On(Lerp(px, (x0 + x1) / 2f, t), baseY + y0 + Lerp(-0.012f, 0.025f, t), Lerp(0.02f, 0.024f, t))); }
                    Bead("Body", TRIM, blade, 0.006f, 5); Bead("Body", TRIM, arm, 0.0055f, 5);
                }
            }

            // ---------------------------------------------------------------- the cabin
            // brings what was added to the parts since `from` back under the skin
            protected Dictionary<string, int> Here() { var d = new Dictionary<string, int>(); foreach (var g in new[] { "Body", "Door_FL", "Door_FR", "Door_RL", "Door_RR", "Pop_L", "Pop_R" }) if (lod == 0 || g == "Body" || Moves(g)) d[g] = In(g).v.Count; return d; }
            protected void Tuck(Dictionary<string, int> from, float depth, Vector3? along = null) { foreach (var kv in from) { var mb = In(kv.Key); System.Threading.Tasks.Parallel.For(kv.Value, mb.v.Count, i => { for (int k = 0; k < 4; k++) { var p = mb.v[i]; float d = F(p) + depth; if (d <= 1e-4f) break; var g = Field.Grad(F, p); mb.v[i] = along != null ? p + along.Value * (d / Mathf.Max(0.3f, -Vector3.Dot(g, along.Value))) : p - g * (d / Mathf.Max(0.2f, g.sqrMagnitude)); } }); } }
            // a sports seat; at: on the floor under the front of the cushion; cloth: material of the middle
            protected static void Bucket(MeshBuilder mb, Vector3 at, int cloth = INTERIOR, float tall = 1f, bool rests = true, int seam = -1)
            {
                var lean = Quaternion.Euler(-22f, 0, 0); Vector3 hip = at + new Vector3(0, 0.17f, -0.17f);
                RoundBox(mb, INTERIOR, at + new Vector3(0, 0.045f, 0.10f), new Vector3(0.40f, 0.07f, 0.42f), Quaternion.identity, 0.2f, 14, 6);
                RoundBox(mb, cloth, at + new Vector3(0, 0.15f, 0.10f), new Vector3(0.34f, 0.14f, 0.50f), Quaternion.Euler(-9f, 0, 0), 0.32f, 22, 10);
                RoundBox(mb, cloth, hip + lean * new Vector3(0, 0.27f * tall, 0), new Vector3(0.36f, 0.60f * tall, 0.12f), lean, 0.30f, 22, 12);
                foreach (float s in new[] { -1f, 1f })
                {
                    RoundBox(mb, INTERIOR, at + new Vector3(s * 0.205f, 0.175f, 0.10f), new Vector3(0.10f, 0.15f, 0.47f), Quaternion.Euler(-9f, 0, s * -12f), 0.5f, 16, 8);
                    RoundBox(mb, INTERIOR, hip + lean * new Vector3(s * 0.20f, 0.23f * tall, 0.045f), new Vector3(0.10f, 0.46f * tall, 0.15f), lean * Quaternion.Euler(0, s * -18f, 0), 0.5f, 16, 10);
                    if (rests) mb.Cylinder(CHROME, hip + lean * new Vector3(s * 0.045f, 0.54f * tall, 0), hip + lean * new Vector3(s * 0.045f, 0.54f * tall + 0.08f, 0), 0.0055f, 0.0055f, 8, false, false);
                }
                // stitching along the bolsters
                if (seam >= 0) foreach (float s in new[] { -1f, 1f }) { var l = new List<Vector3>(); for (int i = 0; i <= 8; i++) l.Add(hip + lean * new Vector3(s * 0.142f, (0.06f + 0.46f * i / 8f) * tall, 0.0615f)); mb.Tube(seam, l, 0.0028f, 4, 1); l = new List<Vector3>(); var fl = Quaternion.Euler(-9f, 0, 0); for (int i = 0; i <= 6; i++) l.Add(at + new Vector3(0, 0.15f, 0.10f) + fl * new Vector3(s * 0.140f, 0.0705f, -0.17f + 0.36f * i / 6f)); mb.Tube(seam, l, 0.0028f, 4, 1); }
                if (rests) RoundBox(mb, INTERIOR, hip + lean * new Vector3(0, 0.54f * tall + 0.125f, 0.008f), new Vector3(0.25f, 0.15f, 0.085f), lean, 0.42f, 20, 10);
            }
            protected static void Dial(MeshBuilder mb, Vector3 c, float r, Quaternion q)
            {
                mb.Tube(CHROME, Circle(c, r, q), 0.0018f, 5, 1);
                for (int i = 0; i < 9; i++) { float an = Mathf.Deg2Rad * (-120f + i * 30f); var dv = new Vector3(Mathf.Sin(an), Mathf.Cos(an), 0); mb.Cylinder(PLATE, c + q * (dv * r * 0.78f) - Vector3.forward * 0.001f, c + q * (dv * r * 0.92f) - Vector3.forward * 0.001f, 0.0011f, 0.0011f, 4, false, false, false, new Vector2(0.5f, 0.12f)); }
                mb.Cylinder(IND, c - Vector3.forward * 0.003f, c + q * new Vector3(-r * 0.62f, -r * 0.42f, -0.003f), 0.0014f, 0.0008f, 4);
            }
            // the rim of a steering wheel: 0 round, 1 nearly square, 2 flat at the bottom
            static List<Vector3> WheelRim(Vector3 c, float r, Quaternion q, int shape, int n = 36) { var l = new List<Vector3>(); for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f, x = Mathf.Cos(a), y = Mathf.Sin(a); if (shape == 1) { x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.62f); y = Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.62f) * 0.88f; } else if (shape == 2 && y < -0.74f) y = -0.74f + 0.05f * (y + 0.74f); l.Add(c + q * new Vector3(x * r, y * r, 0)); } return l; }
            // steering wheel with its column and stalks; spokes: angles in degrees
            protected static void SteeringWheel(MeshBuilder mb, Vector3 c, float r, float tilt, float[] spokes, Vector3 pad, float rim = 0.0135f, int spokeSub = INTERIOR, int shape = 0)
            {
                var q = Quaternion.Euler(tilt, 0, 0); mb.Tube(INTERIOR, WheelRim(c, r, q, shape), rim, 10, 1); RoundBox(mb, INTERIOR, c + q * new Vector3(0, -0.012f, 0.022f), pad, q, 0.45f, 20, 8);
                foreach (float a in spokes) RoundBox(mb, spokeSub, c + q * (Quaternion.Euler(0, 0, a) * new Vector3(r * 0.63f, 0, 0.012f)), new Vector3(r * 0.77f, 0.034f, 0.016f), q * Quaternion.Euler(0, 0, a), 0.4f, 14, 6);
                mb.Cylinder(INTERIOR, c + q * new Vector3(0, 0, 0.03f), c + q * new Vector3(0, 0, 0.27f), 0.04f, 0.05f, 16);
                foreach (float s in new[] { -1f, 1f }) mb.Cylinder(TRIM, c + q * new Vector3(s * 0.04f, 0.01f, 0.075f), c + q * new Vector3(s * 0.155f, 0.03f, 0.06f), 0.0055f, 0.0075f, 8, false, true);
            }

            // Measures of a cabin; the defaults suit a small upright hatchback.
            protected sealed class CabinPlan
            {
                public float floor = 0.24f, seatX = 0.35f, seatY = 0.08f, seatZ = -0.05f, half = 0.735f; // half: middle of the door cards
                public float dashTop = 0.90f, dashFront = 0.44f, dashBack = 0.74f, bulkhead = 0.80f, scuttle;      // dashFront: the side towards the seats
                public float sill = 0.92f, doorFront = 0.72f, doorBack = -0.50f, roof = 1.30f, headerZ = 0.18f, tall = 1f;
                public int drive = -1, cloth = INTERIOR, knob = TRIM, spokeSub = INTERIOR; public float knobR = 0.024f, wheelR = 0.185f; public int wheelShape; public int carpet = INTERIOR, pedal = TRIM, stitch = -1; public float[] spokes = { 8f, 172f, 270f }; public int dials = 3; public bool panel, boost; public int card = -1; /* gauge: one more dial, on the windscreen pillar */ public int panelSub = PAINT; public Vector3? gauge; public bool winder = true, digital; public float screen; // screen: width of a display standing on the dash
                public bool vents = true; public float tunnel = 0.175f, lever = 0.13f; // corner vents; top of the tunnel over the floor; length of the gear lever
                public float rearBack; /* four doors: the rear end of the rear doors' cards */ public float rearSill; public float sideTop => rearSill > 0f ? rearSill : sill; // height of the trims beside the bench
                public bool bench = true, benchCloth = true, stack = true; public float benchZ = -0.86f, benchY = 0.22f, shelfY = 0.90f, shelfBack = -1.50f, archZ = -1.2f, benchHalf = 0.60f;
            }
            protected void StandardCabin(CabinPlan c)
            {
                var mb = In("Body"); int had = Total; var I = Quaternion.identity; float mid = (c.dashFront + c.dashBack) * 0.5f, deep = c.dashBack - c.dashFront, wide = c.half * 2f - 0.06f, dx = c.drive * c.seatX;
                mb.Box(INTERIOR, new Vector3(0, (c.floor + c.dashTop) * 0.5f, c.bulkhead), new Vector3(wide, c.dashTop - c.floor, 0.02f), 1f); mb.Box(c.carpet, new Vector3(0, c.floor - 0.02f, (c.bulkhead + c.shelfBack) * 0.5f), new Vector3(wide, 0.04f, c.bulkhead - c.shelfBack), 1f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    RoundBox(mb, INTERIOR, new Vector3(sd * (c.half - 0.05f), c.floor - 0.01f, 0.1f), new Vector3(0.12f, 0.10f, 1.3f), I, 0.3f, 14, 8);
                    mb.Box(INTERIOR, new Vector3(sd * (c.half - 0.015f), (c.floor + c.dashTop) * 0.5f, c.bulkhead - 0.05f), new Vector3(0.03f, c.dashTop - c.floor, 0.12f), 1f);
                    // the door's inside: card, top roll, armrest, pull, window winder
                    var d = In(sd < 0 ? "Door_FL" : "Door_FR"); float dm = (c.doorFront + c.doorBack) * 0.5f, dl = c.doorFront - c.doorBack - 0.04f, low = c.floor + 0.02f;
                    RoundBox(d, INTERIOR, new Vector3(sd * c.half, (low + c.sill) * 0.5f, dm), new Vector3(0.05f, c.sill - low - 0.02f, dl), I, 0.12f, 22, 10); RoundBox(d, INTERIOR, new Vector3(sd * (c.half - 0.014f), c.sill - 0.012f, dm), new Vector3(0.07f, 0.028f, dl - 0.06f), I, 0.3f, 16, 6);
                    RoundBox(d, INTERIOR, new Vector3(sd * (c.half - 0.045f), c.floor + 0.38f, dm - 0.12f), new Vector3(0.08f, 0.06f, 0.46f), I, 0.4f, 16, 8); RoundBox(d, TRIM, new Vector3(sd * (c.half - 0.03f), c.sill - 0.11f, dm + 0.24f), new Vector3(0.018f, 0.035f, 0.10f), I, 0.4f, 12, 6);
                    if (c.card >= 0) RoundBox(d, c.card, new Vector3(sd * (c.half - 0.010f), c.floor + 0.50f * (c.sill - c.floor) + 0.06f, dm - 0.05f), new Vector3(0.042f, 0.40f * (c.sill - c.floor), dl * 0.66f), I, 0.14f, 20, 8); // insert
                    if (!c.winder) RoundBox(d, CHROME, new Vector3(sd * (c.half - 0.030f), c.sill - 0.155f, dm + 0.26f), new Vector3(0.014f, 0.022f, 0.085f), I, 0.4f, 12, 6);
                    else d.Cylinder(TRIM, new Vector3(sd * (c.half - 0.02f), c.floor + 0.44f, dm + 0.26f), new Vector3(sd * (c.half - 0.05f), c.floor + 0.44f, dm + 0.26f), 0.012f, 0.012f, 10, false, true); if (c.winder) d.Cylinder(TRIM, new Vector3(sd * (c.half - 0.045f), c.floor + 0.44f, dm + 0.26f), new Vector3(sd * (c.half - 0.05f), c.floor + 0.40f, dm + 0.16f), 0.007f, 0.007f, 8, false, true);
                    Bucket(mb, new Vector3(sd * c.seatX, c.floor + c.seatY, c.seatZ), c.cloth, c.tall, true, c.stitch);
                }
                if (c.bench) Bench(mb, c);
                if (c.rearBack != 0f) for (int sd = -1; sd <= 1; sd += 2)
                {
                    var d = In(sd < 0 ? "Door_RL" : "Door_RR"); float z0 = c.doorBack - 0.06f, dm = (z0 + c.rearBack) * 0.5f, dl = z0 - c.rearBack, low = c.floor + 0.02f;
                    RoundBox(d, INTERIOR, new Vector3(sd * c.half, (low + c.sill) * 0.5f, dm), new Vector3(0.05f, c.sill - low - 0.02f, dl), I, 0.12f, 20, 8); RoundBox(d, INTERIOR, new Vector3(sd * (c.half - 0.014f), c.sill - 0.012f, dm), new Vector3(0.07f, 0.028f, dl - 0.05f), I, 0.3f, 14, 6);
                    RoundBox(d, INTERIOR, new Vector3(sd * (c.half - 0.040f), c.floor + 0.40f, dm), new Vector3(0.07f, 0.055f, dl * 0.7f), I, 0.4f, 14, 6); RoundBox(d, CHROME, new Vector3(sd * (c.half - 0.030f), c.sill - 0.155f, dm + dl * 0.3f), new Vector3(0.014f, 0.022f, 0.085f), I, 0.4f, 10, 6);
                }
                // dashboard: a flat top with a rolled edge, a lower shelf, the centre stack
                RoundBox(mb, INTERIOR, new Vector3(0, c.dashTop - 0.045f, mid), new Vector3(wide, 0.09f, deep), I, 0.22f, 30, 10); RoundBox(mb, INTERIOR, new Vector3(0, c.dashTop - 0.145f, mid + 0.025f), new Vector3(wide - 0.02f, 0.17f, deep - 0.05f), I, 0.2f, 26, 8); RoundBox(mb, INTERIOR, new Vector3(-dx, c.dashTop - 0.27f, mid + 0.02f), new Vector3(0.56f, 0.10f, deep - 0.05f), I, 0.25f, 22, 8);
                if (c.vents) foreach (float x in new[] { -c.half + 0.13f, c.half - 0.13f }) { RoundBox(mb, TRIM, new Vector3(x, c.dashTop - 0.105f, c.dashFront + 0.008f), new Vector3(0.115f, 0.062f, 0.03f), I, 0.2f, 16, 6); for (int i = 0; i < 4; i++) RoundBox(mb, DARK, new Vector3(x, c.dashTop - 0.123f + i * 0.012f, c.dashFront - 0.007f), new Vector3(0.095f, 0.004f, 0.012f), I, 0.4f, 8, 4); }
                if (c.stack)
                {
                    RoundBox(mb, INTERIOR, new Vector3(0, (c.floor + c.dashTop - 0.1f) * 0.5f, c.dashFront + 0.10f), new Vector3(0.25f, c.dashTop - 0.1f - c.floor, 0.24f), Quaternion.Euler(8f, 0, 0), 0.16f, 22, 10); var fq = Quaternion.Euler(8f, 0, 0);
                    for (int i = 0; i < 4; i++) { float y = c.dashTop - 0.13f - i * 0.062f; RoundBox(mb, i == 0 ? DARK : TRIM, new Vector3(0, y, c.dashFront - 0.022f - i * 0.0085f + 0.012f), new Vector3(0.20f, 0.05f, 0.016f), fq, 0.2f, 18, 6); if (i > 1) foreach (float x in new[] { -0.06f, 0f, 0.06f }) mb.Cylinder(INTERIOR, new Vector3(x, y, c.dashFront - i * 0.0085f - 0.01f), new Vector3(x, y, c.dashFront - i * 0.0085f - 0.034f), 0.013f, 0.011f, 12, false, true); }
                }
                if (c.scuttle > c.dashTop) { RoundBox(mb, INTERIOR, new Vector3(0, (c.dashTop + c.scuttle) * 0.5f - 0.03f, c.bulkhead - 0.055f), new Vector3(wide - 0.04f, c.scuttle - c.dashTop + 0.06f, 0.11f), I, 0.2f, 26, 8); mb.Box(INTERIOR, new Vector3(0, c.scuttle - 0.05f, c.bulkhead - 0.012f), new Vector3(wide, 0.12f, 0.01f), 1f); }
                RoundBox(mb, INTERIOR, new Vector3(0, c.floor + c.tunnel * 0.5f - 0.0075f, c.dashFront - 0.44f), new Vector3(0.20f, c.tunnel + 0.015f, 0.92f), I, 0.25f, 18, 8);
                // instruments
                var tq = Quaternion.Euler(14f, 0, 0); RoundBox(mb, INTERIOR, new Vector3(dx, c.dashTop + 0.022f, mid - deep * 0.18f), new Vector3(0.40f, 0.05f, deep * 0.62f), I, 0.35f, 24, 8); RoundBox(mb, TRIM, new Vector3(dx, c.dashTop - 0.045f, c.dashFront + 0.006f), new Vector3(0.36f, 0.105f, 0.03f), tq, 0.25f, 22, 8);
                if (c.digital)
                {
                    // one dark display: an arc for the revs, a bar and two figures' worth of blocks
                    var at = new Vector3(dx, c.dashTop - 0.045f, c.dashFront - 0.014f); RoundBox(mb, DARK, at, new Vector3(0.270f, 0.098f, 0.014f), tq, 0.2f, 20, 6); Vector3 On(float x, float y) => at + tq * new Vector3(x, y, -0.0085f);
                    var arc = new List<Vector3>(); for (int k = 0; k <= 20; k++) { float a = Mathf.Lerp(205f, 10f, k / 20f) * Mathf.Deg2Rad; arc.Add(On(Mathf.Cos(a) * 0.060f, -0.012f + Mathf.Sin(a) * 0.046f)); } mb.Tube(REV, arc, 0.0016f, 4, 1); mb.Tube(TAIL, arc.GetRange(17, 4), 0.0024f, 4, 1);
                    foreach (float x in new[] { -0.100f, 0.100f }) for (int k = 0; k < 4; k++) RoundBox(mb, REV, On(x, -0.026f + k * 0.016f), new Vector3(k == 0 ? 0.040f : 0.026f, 0.0035f, 0.002f), tq, 0.2f, 8, 4); foreach (float x in new[] { -0.012f, 0.012f }) RoundBox(mb, REV, On(x, -0.010f), new Vector3(0.014f, 0.024f, 0.002f), tq, 0.2f, 8, 4);
                }
                else foreach (var (x, r) in c.dials == 0 ? new (float, float)[0] : c.dials == 1 ? new[] { (0f, 0.062f) } : c.dials == 2 ? new[] { (-0.075f, 0.046f), (0.075f, 0.046f) } : c.dials == 5 ? new[] { (-0.148f, 0.021f), (-0.085f, 0.033f), (0f, 0.046f), (0.085f, 0.033f), (0.148f, 0.021f) } : new[] { (-0.115f, 0.040f), (0f, 0.044f), (0.115f, 0.036f) }) Dial(mb, new Vector3(dx + x, c.dashTop - 0.045f, c.dashFront - 0.012f), r, tq);
                SteeringWheel(mb, new Vector3(dx, c.dashTop - 0.085f, c.dashFront - 0.165f), c.wheelR, 27f, c.spokes, new Vector3(0.15f, 0.10f, 0.045f), 0.0135f, c.spokeSub, c.wheelShape); if (c.stitch >= 0) { var wq = Quaternion.Euler(27f, 0, 0); mb.Tube(c.stitch, Circle(new Vector3(dx, c.dashTop - 0.085f, c.dashFront - 0.165f) + wq * Vector3.back * 0.0115f, c.wheelR - 0.0085f, wq, 28), 0.0022f, 4, 1); }
                if (c.panel) RoundBox(mb, c.panelSub, new Vector3(0, c.dashTop - 0.135f, c.dashFront - 0.004f), new Vector3(wide - 0.03f, 0.120f, 0.034f), I, 0.25f, 30, 8, CLEAN); // a painted dash panel
                if (c.screen > 0f) { var at = new Vector3(0, c.dashTop + 0.045f, c.dashFront + 0.075f); var sq = Quaternion.Euler(8f, 0, 0); RoundBox(mb, TRIM, at, new Vector3(c.screen, c.screen * 0.56f, 0.018f), sq, 0.12f, 20, 6); RoundBox(mb, DARK, at + Vector3.back * 0.006f, new Vector3(c.screen - 0.016f, c.screen * 0.56f - 0.016f, 0.010f), sq, 0.08f, 20, 6); }
                if (c.gauge is Vector3 pg) { var gq = Quaternion.LookRotation((new Vector3(dx, c.roof - 0.13f, c.seatZ - 0.15f) - pg).normalized) * Quaternion.Euler(0, 180f, 0); mb.Cylinder(TRIM, pg, pg + gq * Vector3.forward * 0.055f, 0.036f, 0.024f, 20, false, true); Dial(mb, pg + gq * Vector3.back * 0.002f, 0.031f, gq); }
                if (c.boost) { var g = new Vector3(dx + 0.225f, c.dashTop + 0.040f, c.dashFront + 0.075f); mb.Cylinder(TRIM, g, g + new Vector3(0, 0.004f, 0.075f), 0.040f, 0.030f, 20, false, true); mb.Cylinder(TRIM, g + new Vector3(0, -0.055f, 0.03f), g + new Vector3(0, -0.02f, 0.03f), 0.022f, 0.022f, 12); Dial(mb, g + Vector3.back * 0.002f, 0.034f, I); } // boost gauge on a pod
                // gear lever, handbrake, pedals, mirror, visors
                float gz = c.dashFront - 0.24f, gy = c.floor + c.tunnel - 0.005f; mb.Cylinder(INTERIOR, new Vector3(0, gy, gz), new Vector3(0, gy + 0.08f, gz - 0.01f), 0.052f, 0.018f, 16); mb.Cylinder(CHROME, new Vector3(0, gy + 0.07f, gz - 0.01f), new Vector3(0, gy + 0.07f + c.lever, gz - 0.025f), 0.006f, 0.006f, 8);
                RoundBox(mb, c.knob, new Vector3(0, gy + 0.085f + c.lever, gz - 0.027f), new Vector3(c.knobR * 2f, c.knobR * 2f, c.knobR * 2f), I, 1f, 16, 10, c.knob == PLATE ? new Vector2(0.5f, 0.12f) : (Vector2?)null);
                RoundBox(mb, INTERIOR, new Vector3(0.03f, gy + 0.05f, gz - 0.30f), new Vector3(0.032f, 0.036f, 0.26f), Quaternion.Euler(-16f, 0, 0), 0.4f, 12, 6); for (int i = 0; i < 3; i++) RoundBox(mb, c.pedal, new Vector3(dx + (i - 1) * 0.085f, c.floor + 0.11f, c.bulkhead - 0.12f), new Vector3(0.05f, 0.065f, 0.012f), Quaternion.Euler(25f, 0, 0), 0.3f, 10, 6);
                RoundBox(mb, TRIM, new Vector3(0, c.roof - 0.065f, c.headerZ + 0.02f), new Vector3(0.215f, 0.058f, 0.028f), Quaternion.Euler(6f, 0, 0), 0.4f, 18, 8); foreach (int sd in new[] { -1, 1 }) RoundBox(mb, INTERIOR, new Vector3(sd * 0.30f, c.roof - 0.012f, c.headerZ - 0.05f), new Vector3(0.36f, 0.016f, 0.13f), Quaternion.Euler(10f, 0, 0), 0.3f, 16, 6);
                Count("(cabin)", Total - had);
            }
            // farther away: a dark floor at the height of the waist and the front seats' upper halves
            protected void CabinFar(float y, float seatX, float seatY, float seatZ, float front, float back, int cloth = INTERIOR)
            {
                In("Body").Box(INTERIOR, new Vector3(0, y, (front + back) / 2f), new Vector3(1.42f, 0.03f, front - back)); if (lod != 1) return;
                foreach (int sd in new[] { -1, 1 }) { Pad("Body", cloth, new Vector3(sd * seatX, seatY, seatZ), new Vector3(0.44f, 0.24f, 0.14f)); Pad("Body", INTERIOR, new Vector3(sd * seatX, seatY + 0.17f, seatZ - 0.07f), new Vector3(0.24f, 0.14f, 0.09f)); }
            }
            // rear bench, wheel boxes and the shelf over the luggage
            void Bench(MeshBuilder mb, CabinPlan c)
            {
                var I = Quaternion.identity; int cl = c.benchCloth ? c.cloth : INTERIOR; float w = c.benchHalf * 2f; var lean = Quaternion.Euler(-20f, 0, 0);
                RoundBox(mb, INTERIOR, new Vector3(0, c.floor + c.benchY * 0.45f, c.benchZ), new Vector3(w, c.benchY, 0.46f), I, 0.15f, 24, 8); RoundBox(mb, cl, new Vector3(0, c.floor + c.benchY + 0.05f, c.benchZ), new Vector3(w, 0.16f, 0.50f), Quaternion.Euler(-7f, 0, 0), 0.22f, 28, 10);
                float h = c.shelfY - (c.floor + c.benchY) - 0.02f; RoundBox(mb, cl, new Vector3(0, c.floor + c.benchY + 0.06f + h * 0.5f, c.benchZ - 0.30f), new Vector3(w, h, 0.14f), lean, 0.2f, 28, 10);
                mb.Box(INTERIOR, new Vector3(0, c.shelfY, (c.benchZ - 0.42f + c.shelfBack) * 0.5f), new Vector3(c.half * 2f - 0.10f, 0.02f, Mathf.Abs(c.benchZ - 0.42f - c.shelfBack)), 1f);
                for (int sd = -1; sd <= 1; sd += 2) { mb.Box(INTERIOR, new Vector3(sd * (c.half - 0.02f), (c.floor + c.sideTop) * 0.5f, ((c.rearBack != 0f ? c.rearBack : c.doorBack) + c.shelfBack) * 0.5f - 0.02f), new Vector3(0.03f, c.sideTop - c.floor, (c.rearBack != 0f ? c.rearBack : c.doorBack) - c.shelfBack - 0.02f), 1f); RoundBox(mb, INTERIOR, new Vector3(sd * (c.half - 0.07f), c.floor + 0.24f, c.archZ), new Vector3(0.15f, 0.46f, 0.70f), I, 0.4f, 18, 8); }
            }

            // ---------------------------------------------------------------- wheels
            // A plain, mostly closed face with a ring of small openings near the rim. slot: one opening, radius outward
            // on x; face: height of the face at a radius, from half the tyre's width and the face's outer radius.
            protected Mesh SlottedWheel(int lod, bool front, Outline slot, int slots, Func<float, float, float, float> face, float discR, float capR, float capH, int capSub = RIM, float step = 0.006f, bool spokes = false, string set = "", Outline between = null, float ratio = 0f)
            {
                float tw = front ? B.tireWidthF : B.tireWidthR, R = B.RadiusAt(front), Rr = R * (ratio > 0f ? ratio : B.RimAt(front)), w = tw / 2f; var mb = new MeshBuilder(WHEEL_SUBS + (WheelAccent != null ? 1 : 0));
                WheelBase(mb, R, Rr, tw, lod, discR);
                float r1 = Rr - 0.006f, fold = 1f; if (lod == 2 && spokes && slots > 8) { slots /= 2; fold = 0.5f; } float T = Mathf.PI * 2f / slots; // far away: half as many, twice as wide
                var s = Face((r, a) => face(r, w, r1), 0.012f, r1, lod == 0 ? 24 : lod == 1 ? 9 : 4, lod == 0 ? 112 : lod == 1 ? spokes ? Mathf.Max(44, slots * 6) : 44 : spokes ? slots * 4 : 16); // spokes: the openings are large and stay open far away
                // fold a point into the first sector: radius outward, y along the turn
                float Cut(Vector3 p) { float r = Mathf.Sqrt(p.y * p.y + p.z * p.z), a = Mathf.Atan2(p.z, p.y); a = (Mathf.Repeat(a + T / 2f, T) - T / 2f) * fold; float d = slot.D(r * Mathf.Cos(a), r * Mathf.Sin(a)); if (between != null && lod < 2) { a = a > 0f ? a - T / 2f : a + T / 2f; d = Mathf.Min(d, between.D(r * Mathf.Cos(a), r * Mathf.Sin(a))); } return d; } // between: a second ring of openings, half a sector on
                if (lod == 0) s.Refine((a, b, _, _) => (a - b).magnitude > step && Mathf.Abs(Cut((a + b) * 0.5f)) < (a - b).magnitude * 0.7f, 2);
                if (lod < 2 || spokes) s = s.Part(Cut, 0f, false, 0); s.Thin(lod == 0 ? 0.0004f : 0.0015f, lod == 0 ? 15f : 26f, 0.05f, 0, lod == 0 ? 0.0002f : 0.001f); s.Emit(mb, RIM, (p, n) => new Vector2(p.y * 2f, p.z * 2f), lod == 0 ? 0.024f : 0.01f, 0.0022f, lod == 0 ? 1 : 0);
                int seg = lod == 0 ? 40 : 14; float hx = face(0f, w, r1);
                if (CentreNut) { mb.Cylinder(capSub, new Vector3(hx - 0.004f, 0, 0), new Vector3(hx + capH, 0, 0), capR, capR * 0.94f, 6, false, true); mb.Cylinder(WDARK, new Vector3(hx, 0, 0), new Vector3(hx + capH + 0.001f, 0, 0), capR * 0.5f, capR * 0.5f, lod == 0 ? 20 : 8, false, true); }
                else mb.Dome(capSub, new Vector3(hx - 0.001f, 0, 0), Quaternion.Euler(0, 90, 0), new Vector3(capR, capR, capH), seg, lod == 0 ? 8 : 3);
                if (lod == 0) { var l = new List<Vector3>(); for (int k = 0; k <= 40; k++) { float a = k / 40f * Mathf.PI * 2f; l.Add(new Vector3(hx + 0.0004f, Mathf.Cos(a) * (capR + 0.0025f), Mathf.Sin(a) * (capR + 0.0025f))); } mb.Tube(WDARK, l, 0.0016f, 5, 1); }
                if (WheelAccent != null && lod < 2) { float ra = r1 - 0.008f; var l = new List<Vector3>(); int n = lod == 0 ? 56 : 24; for (int k = 0; k <= n; k++) { float a = k / (float)n * Mathf.PI * 2f; l.Add(new Vector3(face(ra, w, r1) + 0.0004f, Mathf.Cos(a) * ra, Mathf.Sin(a) * ra)); } mb.Tube(WHEEL_SUBS, l, 0.0026f, lod == 0 ? 4 : 3, 1); }
                return mb.Tidy().ToMesh($"wheel_{spec.id}{set}_{(front ? "F" : "R")}_{lod}");
            }
        }
    }
}
