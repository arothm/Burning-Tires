using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Working yards: the harbour's sheds and container stacks, the industrial belt's factories,
    // tank farms and pipe racks. Things stand square to the longest street and keep clear of each
    // other, leaving lanes wide enough to drive (and drift) through.
    public static class YardGen
    {
        struct Rect { public Vector2 c; public float w, d; }
        public static void Fill(Tiles T, CityLayout.Block b, List<Vector2> kerb, Rng r)
        {
            var inner = Poly.Inset(kerb, 9f); if (inner == null) return; var W = WorldGen.Map; Vector2 dir = Vector2.right; float best = 0f; for (int i = 0; i < inner.Count; i++) { var e = inner[(i + 1) % inner.Count] - inner[i]; if (e.sqrMagnitude > best) { best = e.sqrMagnitude; dir = e.normalized; } }
            var nor = new Vector2(-dir.y, dir.x); float yaw = Mathf.Atan2(nor.x, nor.y) * Mathf.Rad2Deg; var placed = new List<Rect>(); const float y = CityLayout.Curb; var o = Poly.Centre(inner);
            float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f; foreach (var q in inner) { float u = Vector2.Dot(q - o, dir), v = Vector2.Dot(q - o, nor); u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); v0 = Mathf.Min(v0, v); v1 = Mathf.Max(v1, v); }
            Vector2 At(float u, float v) => o + dir * u + nor * v;
            bool Fits(float u, float v, float w, float d, float gap)
            {
                foreach (float a in new[] { -0.5f, 0f, 0.5f }) foreach (float c in new[] { -0.5f, 0f, 0.5f }) if (!Poly.Inside(inner, At(u + a * w, v + c * d))) return false; foreach (var p in placed) if (Mathf.Abs(p.c.x - u) < (p.w + w) * 0.5f + gap && Mathf.Abs(p.c.y - v) < (p.d + d) * 0.5f + gap) return false;
                foreach (var l in W.locations) if (l.lot != null && l.lot.Length > 0) { var c = Poly.Centre(l.lot); if ((c - At(u, v)).magnitude < Mathf.Max(w, d) * 0.5f + 24f) return false; } return true;
            }
            bool Try(float w, float d, float gap, out Vector3 p, out float u, out float v, int tries = 40) { for (int k = 0; k < tries; k++) { u = r.Range(u0 + w / 2, Mathf.Max(u0 + w / 2 + 0.1f, u1 - w / 2)); v = r.Range(v0 + d / 2, Mathf.Max(v0 + d / 2 + 0.1f, v1 - d / 2)); if (!Fits(u, v, w, d, gap)) continue; placed.Add(new Rect { c = new Vector2(u, v), w = w, d = d }); var q = At(u, v); p = new Vector3(q.x, y, q.y); return true; } p = default; u = v = 0f; return false; }
            bool harbour = b.region == Region.Harbour; float area = Poly.Area(inner);
            // the street side: works behind a palisade with open gates, docks with trailers and pallets by the kerb
            var line = Poly.Inset(kerb, 3.2f); if (line != null)
            {
                float run = r.Range(0f, 40f); bool fence = !harbour && r.Next() < 0.7f; for (int i = 0; i < line.Count; i++)
                {
                    var a = line[i]; var c = line[(i + 1) % line.Count]; float L = (c - a).magnitude; if (L < 3.2f) { run += L; continue; } var d = (c - a) / L; float ya = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
                    if (fence) for (float s = 1.5f; s < L - 1.4f; s += 3f) { run += 3f; if (run % 84f < 13f) continue; var q = a + d * s; var at = new Vector3(q.x, y, q.y); CityDetailGen.Place("Palisade", Models.Palisade, at, Quaternion.Euler(0, ya, 0), Vector3.one, true); T.At("Solid", q.x, q.y).Box(0, at + Vector3.up, new Vector3(3f, 2f, 0.12f), 1f, Quaternion.Euler(0, ya, 0)); }
                    for (float s = 14f; s < L - 14f; s += r.Range(17f, 38f)) { float u = r.Next(); var n = new Vector2(-d.y, d.x); if (!Poly.Inside(line, a + d * s + n * 3f)) n = -n; if (u < 0.3f) { var q = a + d * s + n * 9.5f; var uv = new Vector2(Vector2.Dot(q - o, dir), Vector2.Dot(q - o, nor)); if (!Fits(uv.x, uv.y, 13f, 13f, 1f)) continue; placed.Add(new Rect { c = uv, w = 13f, d = 13f }); Models.Trailer(r.Int(3), new Vector3(q.x, y, q.y), ya + (r.Next() < 0.5f ? 0f : 90f)); } else if (u < 0.62f) { var q = a + d * s + n * 2.6f; Models.Pallets(r.Int(4), new Vector3(q.x, y, q.y), ya); } }
                }
            }
            int halls = Mathf.Clamp((int)(area / (harbour ? 9500f : 5200f)), area > 2600f ? 1 : 0, 12); for (int i = 0; i < halls; i++) if (Try(43f, 27f, 11f, out var p, out _, out _)) Models.Hall(r.Int(6), p, yaw + (r.Next() < 0.5f ? 180f : 0f));
            if (!harbour)
            {
                float u = r.Next(); if (u < 0.42f) for (int i = 0; i < 6; i++) { float s = r.Range(0.6f, 1f); if (Try(17f * s, 17f * s, 4f, out var p, out _, out _)) Models.Tank(p, s); } if (u > 0.3f && u < 0.75f && Try(8f, 8f, 5f, out var c, out _, out _, 60)) Models.Chimney(c); for (int i = 0; i < 2; i++) if (Try(5f, 27f, 5f, out var p, out _, out _)) Models.PipeRack(p, yaw);
            }
            // container rows
            int rows = Mathf.Clamp((int)(area / (harbour ? 1250f : 6500f)), 1, harbour ? 34 : 6);
            for (int i = 0; i < rows; i++)
            {
                int n = 3 + r.Int(5); float w = n * 2.6f; if (!Try(w, 12.6f, 6.5f, out var p, out float cu, out float cv)) continue; int high = 1 + r.Int(harbour ? 4 : 2);
                for (int k = 0; k < n; k++) { int hh = Mathf.Max(1, high - (r.Next() < 0.35f ? 1 : 0) - (r.Next() < 0.12f ? 1 : 0)); var q = At(cu - w / 2 + (k + 0.5f) * 2.6f, cv); for (int l = 0; l < hh; l++) Models.Container(r.Int(Models.Boxes), new Vector3(q.x, y + l * 2.64f, q.y), yaw + (r.Next() < 0.5f ? 180f : 0f), l < 2); }
            }
            // lamps are on the streets; a few loose things in the lanes
            for (int i = 0; i < area / 2500f; i++) { var q = At(r.Range(u0, u1), r.Range(v0, v1)); if (!Poly.Inside(inner, q)) continue; bool free = true; foreach (var pl in placed) if (Mathf.Abs(pl.c.x - Vector2.Dot(q - o, dir)) < pl.w / 2 + 1.5f && Mathf.Abs(pl.c.y - Vector2.Dot(q - o, nor)) < pl.d / 2 + 1.5f) free = false; if (free) CityDetailGen.Loose(r.Next() < 0.6f ? 8 : 4, new Vector3(q.x, y, q.y), r.Next() * 360f); }
        }
    }
}
