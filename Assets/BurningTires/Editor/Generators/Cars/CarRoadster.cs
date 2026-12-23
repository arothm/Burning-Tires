using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        public abstract partial class Model
        {
            // ---------------------------------------------------------------- pop-up lamps
            // lids cut from the bonnet, given from above; each becomes an object with its lamp under it
            protected void PopLids(Outline o, float under)
            {
                Shut(Sym(p => Mathf.Max(o.D(p.x, p.z), under - p.y)), "Pop", q => q.group == "Body" && q.mat == PAINT, 0.0036f, 0.012f);
                Then(() => { foreach (var q in pieces.ToArray()) if (q.group == "Pop") { pieces.Remove(q); foreach (int sd in new[] { -1, 1 }) { int side = sd; var c = Like(q, q.s.Where(v => v.x * side > 0f)); c.group = side < 0 ? "Pop_L" : "Pop_R"; pieces.Add(c); } } });
            }
            // the lamp in its housing, drawn as it stands when open and then laid under the closed lid.
            // hinge: right-hand side; face: width and height of the glass; up: of its middle over the hinge's bottom edge; ahead: of the hinge; wide: housing
            protected void PopLamps(Vector3 hinge, Vector2 face, float top, float ahead, float wide)
            {
                var start = Here();
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var h = new Vector3(hinge.x * sd, hinge.y, hinge.z); var mb = In(sd < 0 ? "Pop_L" : "Pop_R"); int from = mb.v.Count; float mid = top - 0.012f - face.y / 2f, low = mid - face.y / 2f - 0.014f;
                    // side view of the housing: up to the lid's front edge, down behind the bonnet
                    var side = new List<Vector2> { new Vector2(ahead, top - 0.004f), new Vector2(ahead, low), new Vector2(0.03f, low), new Vector2(0.012f, -0.010f) };
                    mb.Extrude(TRIM, side, wide, Matrix4x4.TRS(h + new Vector3(wide / 2f, 0, 0), Quaternion.Euler(0, -90f, 0), Vector3.one), false);
                    var c = h + new Vector3(0, mid, ahead);
                    if (lod < 2)
                    {
                        RoundBox(mb, HEAD, c, new Vector3(face.x, face.y, 0.016f), Quaternion.identity, 0.12f, lod == 0 ? 28 : 12, 6); if (lod == 0) RoundBox(mb, LENS, c, new Vector3(face.x + 0.004f, face.y + 0.004f, 0.026f), Quaternion.identity, 0.12f, 28, 6);
                        var l = new List<Vector3>(); foreach (var p in new Outline(-face.x / 2f, -face.y / 2f, 0.014f, face.x / 2f, -face.y / 2f, 0.014f, face.x / 2f, face.y / 2f, 0.014f, -face.x / 2f, face.y / 2f, 0.014f).Points) l.Add(c + new Vector3(p.x, p.y, 0.006f)); l.Add(l[0]); mb.Tube(CHROME, l, 0.004f, lod == 0 ? 6 : 4, 1, CLEAN);
                    }
                    else mb.Patch(HEAD, (u, v) => c + new Vector3((0.5f - u) * face.x, (v - 0.5f) * face.y, 0.004f), 1, 1, Vector3.forward, 0f);
                    var q = Quaternion.Euler(-PopUp, 0, 0); for (int i = from; i < mb.v.Count; i++) { mb.v[i] = h + q * (mb.v[i] - h); mb.n[i] = q * mb.n[i]; }
                }
                Tuck(start, 0.012f, Quaternion.Euler(-PopUp, 0, 0) * Vector3.down); // the outer corners follow the bonnet, within the plane of the glass
            }
            // the dark box a lamp drops into, open at the top
            protected void Well(float x0, float x1, float z0, float z1, float y)
            {
                if (lod == 2) return; var mb = In("Body");
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float xm = sd * (x0 + x1) / 2f, zm = (z0 + z1) / 2f; Vector3 A(float x, float z) { var h = Hit(new Vector3(sd * x, 1.2f, z), Vector3.down); return h - Out(h) * 0.013f; }
                    var c = new[] { (x0, z0), (x1, z0), (x1, z1), (x0, z1) }; for (int i = 0; i < 4; i++) { var (ax, az) = c[i]; var (bx, bz) = c[(i + 1) % 4]; Vector3 a = A(ax, az), b = A(bx, bz), n = (new Vector3(xm, 0, zm) - new Vector3(sd * (ax + bx) / 2f, 0, (az + bz) / 2f)).normalized; mb.Patch(UNDER, (u, v) => { var p = Vector3.Lerp(a, b, u); p.y = Lerp(y, p.y, v); return p; }, 4, 1, n, 0f); }
                    mb.Patch(UNDER, (u, v) => new Vector3(xm + (u - 0.5f) * (x1 - x0), y, zm + (v - 0.5f) * (z1 - z0)), 1, 1, Vector3.up, 0f);
                }
            }
            // a round vent whose ball turns in its socket
            protected void Eyeball(Vector3 c, float r)
            {
                var q = Quaternion.Euler(-8f, 180f, 0); Dish("Body", TRIM, c, q, new[] { (r * 1.18f, -0.004f), (r * 1.1f, 0.004f), (r, 0.003f), (r * 0.94f, -0.006f) }, 28); Dish("Body", INTERIOR, c, q, new[] { (r * 0.94f, -0.006f), (r * 0.72f, 0.004f), (r * 0.66f, 0.004f), (r * 0.60f, -0.010f), (0f, -0.012f) }, 24);
                foreach (float a in new[] { -0.3f, 0f, 0.3f }) RoundBox(In("Body"), TRIM, c + q * new Vector3(0, a * r, -0.002f), new Vector3(r * 1.16f, 0.004f, 0.008f), q, 0.4f, 8, 4);
            }
        }

        // An open two-seater: a coach whose glass house is a windscreen in its frame and a soft top.
        // The top (with the side and rear windows) is the part "TopUp", the folded one "TopDown".
        abstract class Roadster : Coach
        {
            protected Roadster(CarSpec s) : base(s) { }
            // how far a point lies ahead of the windscreen's plane
            protected float ScreenD(Vector3 p) { Vector2 d = (ScreenHigh - ScreenLow).normalized, m = new Vector2(p.z + ScreenBow * p.x * p.x, p.y) - ScreenLow; return Vector2.Dot(m, new Vector2(d.y, -d.x)); }
            // frame: how far the windscreen's frame reaches back
            protected void SoftTop(Outline door, Outline rear, float frame)
            {
                Func<Vector3, float> line = Sym(p => Mathf.Max(House(p.x, p.y, p.z) - 0.005f, Mathf.Max(ScreenD(p) + frame, Waist - 0.04f - p.y))); Leave(Sym(p => Mathf.Max(House(p.x, p.y, p.z) - 0.05f, Mathf.Max(ScreenD(p) + frame, Waist - 0.02f - p.y))));
                Area(Sym(p => Mathf.Max(House(p.x, p.y, p.z) - 0.005f, Mathf.Max(-ScreenD(p) - frame, Waist - 0.04f - p.y))), PAINT, 0f, null, Paint, "wframe", 0.012f, UNDER);
                Area(line, CLOTH, 0.003f, null, Paint, "canvas", 0.010f);
                Pane(SideLine(door, 0.35f), 0.010f, "sideglass", TRIM, 0.002f, GLASS, "canvas"); Pane(RearLine(rear, -0.55f), 0.012f, "rearglass", CLOTH, 0.002f, GLASS, "canvas");
                Then(() => { foreach (var q in pieces) if (q.group == "Body" && q.s.t.Count > 0) { var c = (q.s.p[q.s.t[0]] + q.s.p[q.s.t[1]] + q.s.p[q.s.t[2]]) / 3f; c.x = Mathf.Abs(c.x); if (q.tag == "canvas" || q.tag == "sideglass" || q.tag == "rearglass" || q.tag == "glass" && ScreenD(c) < -frame || q.tag == "seal" && line(c) < 0.012f) q.group = "TopUp"; } });
            }
            // the top folded away behind the seats, under its cover
            protected void FoldedTop(float wide, float z, float y)
            {
                Pad("TopDown", CLOTH, new Vector3(0, y - 0.045f, z - 0.13f), new Vector3(wide, 0.13f, 0.32f), 0.34f, Quaternion.Euler(4f, 0, 0), 40, 10); Pad("TopDown", CLOTH, new Vector3(0, y + 0.022f, z - 0.155f), new Vector3(wide * 0.95f, 0.062f, 0.24f), 0.45f, Quaternion.Euler(3f, 0, 0), 40, 8);
                if (lod == 0) for (int sd = -1; sd <= 1; sd += 2) { In("TopDown").Cylinder(TRIM, new Vector3(sd * wide * 0.46f, y - 0.08f, z + 0.03f), new Vector3(sd * wide * 0.47f, y + 0.012f, z - 0.24f), 0.010f, 0.010f, 8); RoundBox(In("TopDown"), CLOTH, new Vector3(sd * wide * 0.30f, y + 0.045f, z - 0.15f), new Vector3(0.03f, 0.03f, 0.27f), Quaternion.Euler(3f, 0, 0), 0.4f, 12, 6); }
            }
            // back wall, shelf and side trims of the cockpit; half: of its width, low: floor, y: shelf
            protected void Cockpit(float half, float low, float y, float wall, float back)
            {
                var mb = In("Body"); var I = Quaternion.identity; int had = Total; RoundBox(mb, INTERIOR, new Vector3(0, (low + y) / 2f, wall), new Vector3(half * 2f - 0.05f, y - low, 0.07f), Quaternion.Euler(-9f, 0, 0), 0.12f, 24, 10); mb.Box(INTERIOR, new Vector3(0, y - 0.03f, (wall + back) / 2f - 0.03f), new Vector3(half * 2f - 0.03f, 0.02f, wall - back), 1f);
                mb.Box(INTERIOR, new Vector3(0, y - 0.01f, back - 0.02f), new Vector3(half * 2f - 0.10f, 0.12f, 0.012f), 1f); for (int sd = -1; sd <= 1; sd += 2) RoundBox(mb, INTERIOR, new Vector3(sd * (half - 0.015f), y - 0.17f, (wall + back) / 2f + 0.02f), new Vector3(0.05f, 0.40f, wall - back + 0.10f), I, 0.12f, 16, 8); Count("(cockpit)", Total - had);
            }
            // farther away: a dark tub with two seat backs
            protected void CockpitFar(float half, float y, float front, float back, float seatX, float seatZ, float seatTop)
            {
                var mb = In("Body"); mb.Box(INTERIOR, new Vector3(0, y, (front + back) / 2f), new Vector3(half * 2f, 0.03f, front - back)); mb.Box(INTERIOR, new Vector3(0, (y + 0.76f) / 2f, front - 0.18f), new Vector3(half * 2f - 0.12f, 0.76f - y, 0.24f)); mb.Box(INTERIOR, new Vector3(0, (y + 0.78f) / 2f, -0.80f), new Vector3(half * 2f - 0.04f, 0.78f - y, 0.30f));
                foreach (int sd in new[] { -1, 1 }) { mb.Box(INTERIOR, new Vector3(sd * (half + 0.01f), (y + 0.79f) / 2f, (front + back) / 2f), new Vector3(0.02f, 0.79f - y, front - back)); if (lod == 1) { Pad("Body", INTERIOR, new Vector3(sd * seatX, seatTop - 0.18f, seatZ), new Vector3(0.44f, 0.36f, 0.13f)); Pad("Body", INTERIOR, new Vector3(sd * seatX, seatTop + 0.075f, seatZ - 0.05f), new Vector3(0.24f, 0.14f, 0.08f)); } else mb.Box(INTERIOR, new Vector3(sd * seatX, seatTop - 0.10f, seatZ), new Vector3(0.40f, 0.48f, 0.10f)); }
            }
        }
    }
}
