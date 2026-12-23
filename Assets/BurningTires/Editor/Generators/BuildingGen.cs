using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = BurningTires.World.CityLayout;

namespace BurningTires.EditorTools
{
    // The buildings: every lot becomes one tower on a podium or a row of narrower houses, each
    // with its own height, style and colour. Walls are prisms wrapped in the bay textures of
    // TextureGen.City (rooms behind the glass come from the Facade shader); the ground floors on
    // the street are shop fronts with signs, awnings and lamps. Balconies, fire escapes, awnings
    // and rooftop equipment are instanced pieces; cornices and signs are merged per detail cell.
    public static class BuildingGen
    {
        public const float Floor = 3.2f, Bay = 3f, Ground = 4.2f, ShopBay = 4f;
        public const int Styles = TextureGen.FacadeStyles;
        // submeshes of the wall builder: the facade styles, three shop fronts, the roof
        public const int Shop0 = Styles, Roof = Styles + 3, Subs = Styles + 4;

        public class Mats { public Material[] walls; public Material prop, signs, bulb; }

        // finishes for the Prop shader: paint or plastic, and bare metal
        public static Color Paint(string hex, float smooth = 0.4f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = Mathf.Clamp(smooth, 0.02f, 0.97f) * 0.49f; return c; }
        public static Color Paint(Color c, float smooth = 0.4f) { c.a = Mathf.Clamp(smooth, 0.02f, 0.97f) * 0.49f; return c; }
        public static Color Metal(string hex, float smooth = 0.6f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = 0.51f + Mathf.Clamp01(smooth) * 0.49f; return c; }

        public static Mats MakeMaterials(Material roof)
        {
            var m = new Mats { walls = new Material[Subs] };
            string[] names = { "Office", "Brick", "Curtain", "Ribbon", "Limestone", "Stucco", "Loft", "Fins" };
            for (int i = 0; i < Styles; i++)
            {
                var f = m.walls[i] = Facade("City_" + names[i], TextureGen.City(i), new Vector2(0.25f, 0.25f));
                bool office = i == 0 || i == 2 || i == 3 || i == 7;
                f.SetVector("_BaySize", new Vector4(Bay, Floor, 0, 0));
                f.SetVector("_RoomBays", new Vector4(i == 3 || i == 6 ? 2f : 1f, 1f, 0, 0));
                f.SetFloat("_RoomDepth", office ? 7f : 4.5f);
                f.SetFloat("_LitShare", office ? 0.27f : 0.33f);
                f.SetFloat("_DayGlow", office ? 0.06f : 0.09f);
                // office towers carry mirror coatings, each its own shade; houses have plain glass
                f.SetColor("_GlassTint", i == 2 ? new Color(0.42f, 0.53f, 0.6f, 0.62f) : i == 7 ? new Color(0.5f, 0.45f, 0.38f, 0.6f) : i == 3 ? new Color(0.36f, 0.42f, 0.44f, 0.5f) : i == 0 ? new Color(0.36f, 0.4f, 0.42f, 0.4f) : new Color(0.24f, 0.27f, 0.3f, 0.26f));
                f.SetFloat("_CoolShare", office ? 0.6f : 0.12f);
                f.SetFloat("_Blinds", office ? 0.35f : 0.26f);
            }
            for (int i = 0; i < 3; i++)
            {
                var f = m.walls[Shop0 + i] = Facade("City_Shop" + i, TextureGen.Storefront(i), new Vector2(0.25f, 1f));
                f.SetVector("_BaySize", new Vector4(ShopBay, Ground, 0, 0));
                f.SetVector("_RoomBays", new Vector4(1f, 1f, 0, 0));
                f.SetFloat("_RoomDepth", 7f); f.SetFloat("_LitShare", 0.86f); f.SetFloat("_CoolShare", 0.35f);
                f.SetFloat("_Blinds", 0.03f); f.SetFloat("_LampGain", 1.25f); f.SetFloat("_DayGlow", 0.3f); f.SetFloat("_Shop", 1f); f.SetColor("_GlassTint", new Color(0.12f, 0.13f, 0.14f, 0.12f));
            }
            m.walls[Roof] = roof;
            var g = TextureGen.PropGrain();
            m.prop = GenAssets.Custom("City_Prop", "BurningTires/Prop", g.albedo);
            m.prop.SetTexture("_BumpMap", g.normal);
            var sheet = TextureGen.ShopSigns();
            m.signs = GenAssets.Lit("City_Signs", Color.white, null, 1f, 0f, 0.55f, 1f, Color.white * 0.75f);
            m.signs.SetTexture("_BaseMap", sheet); m.signs.SetTexture("_EmissionMap", sheet);
            m.bulb = GenAssets.Lit("City_Bulb", new Color(0.95f, 0.93f, 0.85f), null, 1f, 0f, 0.8f, 1f, new Color(3.2f, 2.5f, 1.6f));
            return m;
        }

        static Material Facade(string name, TextureGen.Set t, Vector2 tile)
        {
            var m = GenAssets.Custom(name, "BurningTires/Facade", t.albedo);
            m.SetTextureScale("_BaseMap", tile);
            m.SetTexture("_BumpMap", t.normal);
            m.SetTexture("_MaskMap", t.mask);
            m.SetFloat("_BumpScale", 1f); m.SetFloat("_Smoothness", 1f);
            m.SetColor("_EmissionColor", Color.white); // DayNight scales it with the hour
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- outline helpers (x, z; interior on the left)
        static Vector2 Out(Vector2 a, Vector2 b) { var d = (b - a).normalized; return new Vector2(d.y, -d.x); }

        static List<Vector2> Offset(List<Vector2> p, float d)
        {
            var o = new List<Vector2>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                var n0 = Out(p[(i - 1 + p.Count) % p.Count], p[i]); var n1 = Out(p[i], p[(i + 1) % p.Count]);
                float k = Mathf.Max(0.3f, 1f + Vector2.Dot(n0, n1));
                o.Add(p[i] + (n0 + n1) / k * d);
            }
            return o;
        }

        static List<Vector2> Rect(float x0, float z0, float x1, float z1) => new List<Vector2> { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) };

        // cut or round the corner at index i
        static List<Vector2> Corner(List<Vector2> p, int i, float r, bool round)
        {
            var c = p[i]; var a = p[(i - 1 + p.Count) % p.Count]; var b = p[(i + 1) % p.Count];
            var da = (a - c).normalized * r; var db = (b - c).normalized * r;
            var o = new List<Vector2>();
            for (int k = 0; k < p.Count; k++)
            {
                if (k != i) { o.Add(p[k]); continue; }
                if (!round) { o.Add(c + da); o.Add(c + db); continue; }
                const int seg = 8;
                var m = c + da + db;
                for (int s = 0; s <= seg; s++)
                {
                    float t = s / (float)seg * Mathf.PI * 0.5f;
                    o.Add(m - db * Mathf.Cos(t) - da * Mathf.Sin(t));
                }
            }
            return o;
        }

        // walls around an outline from y0 to y1. subs(edge) picks the material; unit is the bay size
        static void Walls(MeshBuilder mb, List<Vector2> p, float y0, float y1, Func<int, int> subs, float bayW, float bayH, float v0, float uo)
        {
            float run = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Count];
                float len = Vector2.Distance(a, b);
                int sub = subs(i);
                if (len < 0.02f) continue;
                var n = Out(a, b);
                // a curve: short faces share smooth normals and one continuous texture
                var pa = p[(i - 1 + p.Count) % p.Count]; var nb = p[(i + 2) % p.Count];
                var np = Out(pa, a); var nn = Out(b, nb);
                var na = Vector2.Dot(np, n) > 0.75f ? (np + n).normalized : n; var nbv = Vector2.Dot(nn, n) > 0.75f ? (nn + n).normalized : n;
                bool curve = na != n || nbv != n;
                float u0, u1;
                if (curve && len < 2.4f) { u0 = run / bayW; run += len; u1 = run / bayW; }
                else { u0 = 0f; u1 = Mathf.Max(1f, Mathf.Round(len / bayW)); run = 0f; }
                if (sub < 0) continue;
                float va = v0, vb = v0 + (y1 - y0) / bayH;
                int q0 = mb.Add(new Vector3(a.x, y0, a.y), new Vector3(na.x, 0, na.y), new Vector2(uo + u0, va));
                int q1 = mb.Add(new Vector3(a.x, y1, a.y), new Vector3(na.x, 0, na.y), new Vector2(uo + u0, vb));
                int q2 = mb.Add(new Vector3(b.x, y1, b.y), new Vector3(nbv.x, 0, nbv.y), new Vector2(uo + u1, vb));
                int q3 = mb.Add(new Vector3(b.x, y0, b.y), new Vector3(nbv.x, 0, nbv.y), new Vector2(uo + u1, va));
                mb.QuadN(sub, q0, q1, q2, q3);
            }
        }

        static void Cap(MeshBuilder mb, int sub, List<Vector2> p, float y, float tile = 6f, bool up = true) => Poly.Fill(mb, sub, p, y, tile, up);

        // a profile (outward, height) swept around the outline: cornices, bands, parapets
        static void Sweep(MeshBuilder mb, int sub, List<Vector2> p, float y, params Vector2[] prof)
        {
            float v = 0f;
            for (int k = 0; k < prof.Length - 1; k++)
            {
                var a = Offset(p, prof[k].x); var b = Offset(p, prof[k + 1].x);
                float h = Vector2.Distance(prof[k], prof[k + 1]);
                for (int i = 0; i < p.Count; i++)
                {
                    int j = (i + 1) % p.Count;
                    float len = Vector2.Distance(p[i], p[j]);
                    var n = Out(p[i], p[j]); var d = prof[k + 1] - prof[k];
                    var nn = new Vector3(n.x * d.y, -d.x, n.y * d.y).normalized;
                    int q0 = mb.Add(new Vector3(a[i].x, y + prof[k].y, a[i].y), nn, new Vector2(0, v));
                    int q1 = mb.Add(new Vector3(b[i].x, y + prof[k + 1].y, b[i].y), nn, new Vector2(0, v + h));
                    int q2 = mb.Add(new Vector3(b[j].x, y + prof[k + 1].y, b[j].y), nn, new Vector2(len, v + h));
                    int q3 = mb.Add(new Vector3(a[j].x, y + prof[k].y, a[j].y), nn, new Vector2(len, v));
                    mb.QuadN(sub, q0, q1, q2, q3);
                }
                v += h;
            }
        }

        // ---------------------------------------------------------------- one building
        public class Site
        {
            public List<Vector2> plan;     // outline at the ground
            public bool[] street;          // edges that face a street
            public float height;
            public string district;
            public int style = -1;
        }

        public class Sink
        {
            public Func<float, float, MeshBuilder> walls;   // by position
            public Func<float, float, MeshBuilder> detail;  // submeshes: prop, signs, bulb
            public MeshBuilder solid;                       // collision
        }

        static readonly string[][] Tints =
        {
            new[] { "#ffffff", "#f1e9dc", "#dfe3e6", "#e9dccb" },                     // office
            new[] { "#ffffff", "#ffe2cf", "#e3cdbf", "#d9b8a8", "#fff1e0" },          // brick
            new[] { "#ffffff", "#e6f1f4", "#f4ecdf" },                                // curtain
            new[] { "#ffffff", "#ecebe6", "#dcd8cf", "#c9d2d6", "#8f979c" },          // ribbon
            new[] { "#ffffff", "#f7ead2", "#e6dccb", "#efe0c4" },                     // limestone
            new[] { "#f3dfb9", "#e9c5a0", "#f5efe2", "#d9b6a0", "#c9d3c0", "#e7d3c9", "#d2c4a8" }, // stucco
            new[] { "#ffffff", "#e2cbb9", "#c8b8aa", "#f0ded0" },                     // loft
            new[] { "#ffffff", "#f0e2d0" },                                           // fins
        };

        public static void Build(Sink s, Site b, Rng r)
        {
            var c = Vector2.zero; foreach (var q in b.plan) c += q; c /= b.plan.Count;
            var walls = s.walls(c.x, c.y); var det = s.detail(c.x, c.y);
            int style = b.style;
            if (style < 0)
            {
                float u = r.Next();
                style = b.district == "downtown" ? (u < 0.34f ? 2 : u < 0.56f ? 7 : u < 0.72f ? 3 : u < 0.88f ? 4 : 0)
                      : b.district == "midtown" ? (u < 0.2f ? 0 : u < 0.44f ? 1 : u < 0.6f ? 4 : u < 0.72f ? 3 : u < 0.86f ? 6 : 5)
                      : (u < 0.38f ? 1 : u < 0.7f ? 5 : u < 0.88f ? 6 : 0);
            }
            int floors = Mathf.Max(1, Mathf.RoundToInt((b.height - Ground) / Floor));
            ColorUtility.TryParseHtmlString(Tints[style][r.Int(Tints[style].Length)], out var tint);
            tint *= 0.93f + 0.07f * r.Next(); tint.a = r.Next();
            float y0 = L.Curb - 0.4f, y1 = L.Curb + Ground;
            float uo = r.Int(4), vo = r.Int(4);
            bool classic = style == 1 || style == 4 || style == 5 || style == 6;
            int shop = classic ? (r.Next() < 0.5f ? 1 : 0) : (r.Next() < 0.6f ? 0 : 2);
            Color trim = style == 1 ? Paint("#b9b1a2", 0.3f) : style == 4 ? Paint("#cbbd9f", 0.3f) : style == 5 ? Paint("#d9d3c6", 0.3f) : style == 6 ? Paint("#5d5750", 0.35f) : style == 3 ? Paint("#c9c9c6", 0.45f) : Metal("#8d9296", 0.55f);

            // ground floor: shop fronts on the street, plain walls in the alleys
            walls.tint = tint;
            var plan = b.plan;
            var shopTint = Color.white; shopTint.a = tint.a;
            for (int pass = 0; pass < 2; pass++)
            {
                walls.tint = pass == 0 ? shopTint : tint;
                int want = pass;
                Walls(walls, plan, pass == 0 ? L.Curb : y0, y1, i => (b.street[i] ? 0 : 1) == want ? (want == 0 ? Shop0 + shop : style) : -1, want == 0 ? ShopBay : Bay, want == 0 ? Ground : Floor, want == 0 ? 0f : vo + 0.2f, uo);
            }
            walls.tint = tint;

            // the upper floors, with a setback on tall buildings
            var body = plan;
            float top = y1 + floors * Floor;
            float setY = top; var tower = body;
            if (floors > 16 && r.Next() < 0.7f)
            {
                int podium = 2 + r.Int(5);
                setY = y1 + podium * Floor;
                tower = Offset(body, -(2.5f + r.Next() * 3.5f));
            }
            else if (floors > 9 && r.Next() < 0.55f)
            {
                setY = y1 + Mathf.RoundToInt(floors * (0.55f + 0.25f * r.Next())) * Floor;
                tower = Offset(body, -(1.6f + r.Next() * 2f));
            }
            Walls(walls, body, y1, setY, _ => style, Bay, Floor, vo, uo);
            if (setY < top)
            {
                Cap(walls, Roof, body, setY);
                Parapet(det, body, setY, trim, 0.7f);
                Walls(walls, tower, setY, top, _ => style, Bay, Floor, vo + 1, uo + 1);
            }
            Cap(walls, Roof, tower, top);
            walls.tint = Color.white;

            // ---- trims
            det.tint = trim;
            if (style == 4) Sweep(det, 0, tower, top - 1.1f, V(0, 0), V(0.12f, 0.1f), V(0.12f, 0.45f), V(0.5f, 0.75f), V(0.62f, 0.8f), V(0.62f, 1.05f), V(0, 1.15f));
            else if (classic) Sweep(det, 0, tower, top - 0.55f, V(0, 0), V(0.16f, 0.12f), V(0.3f, 0.35f), V(0.3f, 0.52f), V(0, 0.58f));
            Parapet(det, tower, top, trim, classic ? 0.95f : 0.8f);
            // the belt course over the ground floor
            Sweep(det, 0, plan, y1 - 0.08f, V(0, -0.02f), V(0.14f, 0f), V(0.18f, 0.16f), V(0.12f, 0.24f), V(0, 0.26f));
            if (style == 4 && floors > 5) Sweep(det, 0, body, y1 + 2 * Floor - 0.1f, V(0, 0), V(0.16f, 0.06f), V(0.16f, 0.22f), V(0, 0.28f));

            for (int i = 0; i < plan.Count; i++)
            {
                var a = plan[i]; var e = plan[(i + 1) % plan.Count];
                float len = Vector2.Distance(a, e);
                if (len < 5f) continue;
                if (b.street[i]) StreetSide(det, a, e, len, shop, r, trim);
                if (b.street[i] && setY - y1 > Floor * 1.5f) Upper(det, a, e, len, y1, Mathf.RoundToInt((setY - y1) / Floor), style, r, trim);
            }
            RoofTop(tower, top, style, floors, r);

            // collision: the walls up to well above any car
            for (int i = 0; i < plan.Count; i++)
            {
                var a = plan[i]; var e = plan[(i + 1) % plan.Count]; var n = Out(a, e);
                var nn = new Vector3(n.x, 0, n.y);
                int k = s.solid.Add(new Vector3(a.x, -1f, a.y), nn, Vector2.zero); s.solid.Add(new Vector3(a.x, 14f, a.y), nn, Vector2.zero);
                s.solid.Add(new Vector3(e.x, 14f, e.y), nn, Vector2.zero); s.solid.Add(new Vector3(e.x, -1f, e.y), nn, Vector2.zero);
                s.solid.QuadN(0, k, k + 1, k + 2, k + 3);
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Parapet(MeshBuilder d, List<Vector2> p, float y, Color c, float h)
        {
            d.tint = c;
            Sweep(d, 0, p, y, V(0, -0.02f), V(0, h - 0.14f), V(0.08f, h - 0.12f), V(0.08f, h), V(-0.34f, h), V(-0.34f, h - 0.12f), V(-0.28f, h - 0.14f), V(-0.28f, 0f));
        }

        // a point on a wall: metres along it, height and distance out
        struct Face
        {
            public Vector2 a, t, n; public Quaternion rot;
            public Face(Vector2 a, Vector2 b) { this.a = a; t = (b - a).normalized; n = Out(a, b); rot = Quaternion.LookRotation(new Vector3(n.x, 0, n.y)); }
            public Vector3 P(float u, float y, float o) { var q = a + t * u + n * o; return new Vector3(q.x, y, q.y); }
            // size: along the wall, up, out
            // a piece hung on the wall: local x along the wall, y up, z out
            public void Hang(string name, Func<MeshBuilder> make, float u, float y, float o, Vector3? scale = null) 
            {
                CityDetailGen.Place(name, make, P(u, y, o), rot, scale ?? Vector3.one, false);
            }
            public void Box(MeshBuilder m, float u, float y, float o, float w, float h, float d, Quaternion? tilt = null) => m.Box(0, P(u, y, o), new Vector3(w, h, d), 1f, tilt.HasValue ? rot * tilt.Value : rot);
        }

        static readonly string[] AwningA = { "#8f1d22", "#1f4d3a", "#20406e", "#2a2a2c", "#b5651d", "#6b2447", "#d9d2c2" };

        // ---------------------------------------------------------------- shop fronts
        static void StreetSide(MeshBuilder d, Vector2 a, Vector2 b, float len, int look, Rng r, Color trim)
        {
            var f = new Face(a, b);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / ShopBay));
            float w = len / bays;
            float fasY = L.Curb + Ground * 0.8375f, fasH = Ground * 0.185f;
            // shops take one to three bays; each gets a sign, some an awning
            for (int k = 0; k < bays;)
            {
                int n = Mathf.Min(bays - k, 1 + r.Int(3));
                float u0 = k * w, u1 = (k + n) * w, um = (u0 + u1) * 0.5f;
                int id = r.Int(TextureGen.ShopNames.Length);
                float sw = Mathf.Min(n * w - 0.5f, 4.6f), sh = sw / 4f * 1f; // the sheet's cells are 2:1
                sh = Mathf.Min(fasH + 0.12f, sw * 0.5f); sw = Mathf.Min(sw, sh * 5.2f);
                // sign box on the fascia, printed face
                f.Hang("SignBox", SignBox, um, fasY, 0.1f, new Vector3(sw + 0.08f, sh + 0.08f, 1f));
                {
                    float cx = (id % 4) / 4f, cy = (id / 4) / 6f;
                    // use the middle strip of the cell so long signs keep their proportions
                    float vh = Mathf.Clamp01(sh / sw * 2f), v0 = cy + (1f - vh) * 0.5f / 6f, v1 = cy + (1f + vh) * 0.5f / 6f;
                    d.tint = Color.white;
                    var p0 = f.P(um + sw / 2, fasY - sh / 2, 0.19f); var p1 = f.P(um + sw / 2, fasY + sh / 2, 0.19f);
                    var p2 = f.P(um - sw / 2, fasY + sh / 2, 0.19f); var p3 = f.P(um - sw / 2, fasY - sh / 2, 0.19f);
                    var nn = new Vector3(f.n.x, 0, f.n.y);
                    // seen from the street, +u runs to the viewer's left or right: pick the reading direction
                    bool flip = Vector3.Cross(p1 - p0, p3 - p0).normalized.x * nn.x + Vector3.Cross(p1 - p0, p3 - p0).normalized.z * nn.z < 0f;
                    int q = d.Add(p0, nn, V(flip ? cx + 0.25f : cx, v0)); d.Add(p1, nn, V(flip ? cx + 0.25f : cx, v1)); d.Add(p2, nn, V(flip ? cx : cx + 0.25f, v1)); d.Add(p3, nn, V(flip ? cx : cx + 0.25f, v0));
                    d.QuadN(1, q, q + 1, q + 2, q + 3);
                }
                // two or three goose-neck lamps over it
                if (look != 2)
                    for (int l = 0; l < Mathf.Min(3, n + 1); l++)
                    {
                        float lu = Mathf.Lerp(um - sw * 0.36f, um + sw * 0.36f, n == 0 ? 0.5f : l / (float)Mathf.Max(1, Mathf.Min(3, n + 1) - 1));
                        f.Hang("GooseLamp", GooseLamp, lu, fasY + sh / 2, 0f);
                    }
                if (r.Next() < 0.5f)
                {
                    // one mesh per colour and width, so the stripes keep their size
                    int col = r.Int(AwningA.Length), stripe = r.Next() < 0.6f ? 1 : 0, wide = n;
                    f.Hang($"Awning{wide}_{col}{stripe}", () => Awning(wide * ShopBay - 0.24f, col, stripe == 1), um, L.Curb + Ground * 0.715f, 0f, new Vector3((u1 - u0 - 0.24f) / (wide * ShopBay - 0.24f), 1, 1));
                }
                k += n;
            }
        }

        static MeshBuilder SignBox() { var m = CityDetailGen.New(); m.tint = Paint("#1a1b1e", 0.5f); m.Box(0, Vector3.zero, new Vector3(1f, 1f, 0.14f)); return m; }

        static MeshBuilder GooseLamp()
        {
            var d = CityDetailGen.New(); d.tint = Metal("#2b2c2e", 0.5f);
            d.Tube(0, new[] { new Vector3(0, 0.1f, 0.05f), new Vector3(0, 0.34f, 0.2f), new Vector3(0, 0.3f, 0.42f), new Vector3(0, 0.2f, 0.46f) }, 0.014f, 5, 2, V(0, 0));
            d.Cylinder(0, new Vector3(0, 0.22f, 0.46f), new Vector3(0, 0.1f, 0.46f), 0.03f, 0.1f, 8, true, false);
            d.tint = Color.white; d.Disc(2, new Vector3(0, 0.105f, 0.46f), Vector3.down, 0.088f, 8);
            return d;
        }

        // a sloping striped canopy on arms, with a scalloped valance; w metres wide, centred
        static MeshBuilder Awning(float w, int colour, bool striped)
        {
            var d = CityDetailGen.New();
            var ca = Paint(AwningA[colour], 0.12f); var cb = striped ? Paint("#e8e2d4", 0.12f) : ca;
            const float outw = 1.35f, drop = 0.62f, val = 0.22f;
            Vector3 P(float u, float y, float o) => new Vector3(u, y, o);
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.36f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-w / 2, w / 2, i / (float)n), b = Mathf.Lerp(-w / 2, w / 2, (i + 1f) / n);
                d.tint = (i & 1) == 0 ? ca : cb;
                foreach (int side in new[] { 1, -1 }) // the cloth has two faces
                {
                    var p0 = P(a, 0, 0.03f); var p1 = P(b, 0, 0.03f); var p2 = P(b, -drop, outw); var p3 = P(a, -drop, outw);
                    var nn = Vector3.Cross(p1 - p0, p3 - p0).normalized; if (nn.y < 0) nn = -nn; nn *= side;
                    var lift = nn * 0.006f;
                    int q = d.Add(p0 + lift, nn, V(a, 0)); d.Add(p1 + lift, nn, V(b, 0)); d.Add(p2 + lift, nn, V(b, 1.4f)); d.Add(p3 + lift, nn, V(a, 1.4f));
                    d.QuadN(0, q, q + 1, q + 2, q + 3);
                    var on = Vector3.forward * side; float m = (a + b) * 0.5f;
                    q = d.Add(p3, on, V(a, 0)); d.Add(p2, on, V(b, 0)); d.Add(P(b, -drop - val * 0.55f, outw), on, V(b, val)); d.Add(P(m, -drop - val, outw), on, V(m, val)); d.Add(P(a, -drop - val * 0.55f, outw), on, V(a, val));
                    d.TriN(0, q, q + 1, q + 2); d.TriN(0, q, q + 2, q + 3); d.TriN(0, q, q + 3, q + 4);
                }
            }
            d.tint = Metal("#3a3b3d", 0.5f);
            foreach (float u in new[] { -w / 2 + 0.05f, w / 2 - 0.05f }) d.Cylinder(0, P(u, -drop - 0.02f, outw), P(u, -drop - 0.35f, 0.02f), 0.013f, 0.013f, 5, false, false);
            return d;
        }

        // ---------------------------------------------------------------- upper floors
        static void Upper(MeshBuilder d, Vector2 a, Vector2 b, float len, float y1, int floors, int style, Rng r, Color trim)
        {
            var f = new Face(a, b);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / Bay));
            float w = len / bays;
            int show = Mathf.Min(floors, 14);
            if (style == 7 || (style == 0 && r.Next() < 0.5f))
            {
                // full-height vertical fins or piers
                float dep = style == 7 ? 0.28f : 0.16f, wd = style == 7 ? 0.09f : 0.42f;
                for (int k = 0; k <= bays; k++) f.Hang(style == 7 ? "Fin" : "Pier", () => { var m = CityDetailGen.New(); m.tint = style == 7 ? Metal("#6d5f4f", 0.5f) : Paint("#b8b6b0", 0.3f); m.Box(0, new Vector3(0, 0.5f, dep / 2), new Vector3(wd, 1f, dep)); return m; }, Mathf.Clamp(k * w, wd / 2, len - wd / 2), y1, 0f, new Vector3(1, floors * Floor, 1));
            }
            if (style == 5 || (style == 1 && r.Next() < 0.35f) || (style == 3 && r.Next() < 0.35f))
            {
                // balconies in one or two columns
                int cols = Mathf.Max(1, bays / 4); bool solid = style == 3;
                for (int c = 0; c < cols; c++)
                {
                    int k = Mathf.Clamp(Mathf.RoundToInt((c + 0.5f) * bays / cols), 0, bays - 1);
                    for (int fl = 0; fl < show; fl++)
                    {
                        bool flowers = r.Next() < 0.3f;
                        f.Hang((solid ? "BalconyGlass" : "BalconyRail") + (flowers ? "F" : ""), () => Balcony(2.8f, solid, flowers), (k + 0.5f) * w, y1 + fl * Floor + 0.32f, 0f, new Vector3(Mathf.Min(w * 0.96f, 2.9f) / 2.8f, 1, 1));
                    }
                }
            }
            else if (style == 1 && floors >= 2 && floors <= 9 && len > 9f && r.Next() < 0.55f) 
            {
                float u = (1 + r.Int(Mathf.Max(1, bays - 2))) * w;
                for (int k = 0; k < floors; k++) { int kind = k == floors - 1 ? 2 : k & 1; f.Hang("FireEscape" + kind, () => FireEscape(kind), u, y1 + k * Floor + 0.3f, 0f); }
            }
            if (style == 1 || style == 5 || style == 6 || style == 0)
            {
                // air conditioners under a few windows, a drainpipe at one corner
                int units = r.Int(Mathf.Min(6, bays * show / 5 + 1));
                for (int i = 0; i < units; i++)
                {
                    float u = (r.Int(bays) + 0.5f) * w, y = y1 + r.Int(show) * Floor + 0.42f;
                    f.Hang("AirUnit", AirUnit, u, y, 0f);
                }
                float pu = r.Next() < 0.5f ? 0.22f : len - 0.22f;
                f.Hang("DrainPipe", () => { var m = CityDetailGen.New(); m.tint = Metal("#5b5d5e", 0.35f); m.Cylinder(0, new Vector3(0, 0, 0.09f), new Vector3(0, 1, 0.09f), 0.055f, 0.055f, 6, false, false); return m; }, pu, y1 + 0.2f, 0f, new Vector3(1, floors * Floor - 0.2f, 1));
            }
        }

        static MeshBuilder AirUnit()
        {
            var d = CityDetailGen.New();
            d.tint = Paint("#c9c8c2", 0.35f); d.Box(0, new Vector3(0, 0, 0.2f), new Vector3(0.78f, 0.5f, 0.34f));
            d.tint = Paint("#4a4b4c", 0.3f); d.Disc(0, new Vector3(-0.12f, 0, 0.372f), Vector3.forward, 0.19f, 12);
            d.tint = Metal("#55585a", 0.4f); d.Box(0, new Vector3(0, -0.29f, 0.2f), new Vector3(0.7f, 0.05f, 0.34f));
            return d;
        }

        // pieces built against a wall at z = 0, facing +z
        static MeshBuilder Balcony(float w, bool glass, bool flowers)
        {
            const float dep = 1.05f, rail = 1.02f;
            var d = CityDetailGen.New(); var f = new Face(new Vector2(w / 2, 0), new Vector2(-w / 2, 0)); float u = w / 2, y = 0f;
            d.tint = Paint("#bdb7aa", 0.3f);
            f.Box(d, u, y - 0.08f, dep / 2, w, 0.16f, dep);
            if (glass)
            {
                d.tint = Paint("#8fa3a8", 0.95f);
                f.Box(d, u, y + rail * 0.48f, dep - 0.03f, w - 0.06f, rail * 0.86f, 0.02f);
                f.Box(d, u - w / 2 + 0.02f, y + rail * 0.48f, dep / 2, 0.02f, rail * 0.86f, dep - 0.08f); f.Box(d, u + w / 2 - 0.02f, y + rail * 0.48f, dep / 2, 0.02f, rail * 0.86f, dep - 0.08f);
            }
            d.tint = glass ? Metal("#9a9da0", 0.6f) : Metal("#1d1f20", 0.45f);
            f.Box(d, u, y + rail, dep - 0.03f, w, 0.045f, 0.05f);
            f.Box(d, u - w / 2 + 0.025f, y + rail, dep / 2, 0.05f, 0.045f, dep); f.Box(d, u + w / 2 - 0.025f, y + rail, dep / 2, 0.05f, 0.045f, dep);
            if (!glass)
            {
                int n = Mathf.RoundToInt(w / 0.28f);
                for (int i = 0; i <= n; i++) f.Box(d, u - w / 2 + 0.025f + (w - 0.05f) * i / n, y + rail / 2, dep - 0.03f, 0.018f, rail, 0.018f);
                for (int i = 1; i < 4; i++) { f.Box(d, u - w / 2 + 0.025f, y + rail / 2, dep * i / 4f, 0.018f, rail, 0.018f); f.Box(d, u + w / 2 - 0.025f, y + rail / 2, dep * i / 4f, 0.018f, rail, 0.018f); }
            }
            if (flowers)
            {
                d.tint = Paint("#7a4a34", 0.2f); f.Box(d, u, y + 0.16f, dep - 0.2f, w * 0.5f, 0.24f, 0.22f);
                var q = new Rng(41);
                for (int i = 0; i < 9; i++) { float g = 0.8f + q.Next() * 0.4f; d.tint = Paint(new Color(0.2f * g, 0.36f * g, 0.13f * g), 0.2f); d.Dome(0, f.P(u + (i / 8f - 0.5f) * w * 0.44f, y + 0.26f, dep - 0.2f), Quaternion.Euler(-90, i * 40f, 0), new Vector3(0.12f, 0.13f, 0.12f + q.Next() * 0.14f), 7, 3); }
            }
            return d;
        }

        // one landing with the stair to the next (0 and 1 climb opposite ways, 2 is the top one)
        static MeshBuilder FireEscape(int kind)
        {
            var d = CityDetailGen.New(); d.tint = Metal("#26211f", 0.3f);
            const float w = 3.6f, dep = 1.1f, y = 0f; const float u = w / 2;
            var f = new Face(new Vector2(w / 2, 0), new Vector2(-w / 2, 0));
            f.Box(d, u, y, dep / 2 + 0.05f, w, 0.05f, dep);
            f.Box(d, u, y + 0.95f, dep, w, 0.04f, 0.04f); f.Box(d, u, y + 0.5f, dep, w, 0.03f, 0.03f);
            f.Box(d, u - w / 2, y + 0.95f, dep / 2, 0.04f, 0.04f, dep); f.Box(d, u + w / 2, y + 0.95f, dep / 2, 0.04f, 0.04f, dep);
            for (int i = 0; i <= 5; i++) f.Box(d, u - w / 2 + w * i / 5f, y + 0.48f, dep, 0.035f, 0.95f, 0.035f);
            foreach (float e in new[] { -1f, 1f }) d.Cylinder(0, f.P(u + e * (w / 2 - 0.2f), y - 0.05f, dep), f.P(u + e * (w / 2 - 0.2f), y - 0.9f, 0.02f), 0.025f, 0.025f, 5, false, false);
            if (kind == 2) return d;
            float dir = kind == 0 ? 1f : -1f;
            var p0 = f.P(u - dir * 1.2f, y + 0.02f, 0.62f); var p1 = f.P(u + dir * 1.2f, y + Floor, 0.62f);
            var rot = Quaternion.LookRotation((p1 - p0).normalized, Vector3.up);
            foreach (float o in new[] { -0.28f, 0.28f }) d.Box(0, (p0 + p1) / 2 + Vector3.forward * o, new Vector3(0.03f, 0.14f, (p1 - p0).magnitude), 1f, rot);
            for (int s = 1; s < 11; s++) f.Box(d, u - dir * 1.2f + dir * 2.4f * s / 11f, y + Floor * s / 11f, 0.62f, 0.24f, 0.025f, 0.55f);
            return d;
        }

        // ---------------------------------------------------------------- rooftops
        static void RoofTop(List<Vector2> plan, float y, int style, int floors, Rng r)
        {
            var c = Vector2.zero; foreach (var q in plan) c += q; c /= plan.Count;
            float rad = float.MaxValue; for (int i = 0; i < plan.Count; i++) { var a = plan[i]; var b = plan[(i + 1) % plan.Count]; rad = Mathf.Min(rad, Mathf.Abs(Vector2.Dot(c - a, Out(a, b)))); }
            var used = new List<Vector3>();
            bool Spot(float size, out Vector3 at)
            {
                at = default;
                for (int t = 0; t < 12; t++)
                {
                    float a = r.Next() * Mathf.PI * 2, k = Mathf.Sqrt(r.Next()) * Mathf.Max(0f, rad - size - 0.6f);
                    at = new Vector3(c.x + Mathf.Cos(a) * k, y, c.y + Mathf.Sin(a) * k);
                    bool ok = true; foreach (var u in used) if ((u - at).magnitude < u.y * 0f + size + 2.2f) { ok = false; break; }
                    if (ok) { used.Add(at); return true; }
                }
                return false;
            }
            if (rad < 3f) return;
            Vector3 p;
            void Put(string name, Func<MeshBuilder> make, float yaw = 0f, float tall = 1f) => CityDetailGen.Place(name, make, p, Quaternion.Euler(0, yaw, 0), new Vector3(1, tall, 1), false);
            if (Spot(1.8f, out p)) Put("StairHead", StairHead, r.Int(4) * 90f);
            int units = 1 + r.Int(floors > 10 ? 5 : 3);
            for (int i = 0; i < units; i++) { if (!Spot(1.5f, out p)) break; int k = r.Int(2); Put("RoofUnit" + k, () => RoofUnit(k), r.Int(4) * 90f); }
            for (int i = 0; i < 3 + r.Int(4); i++) { if (!Spot(0.4f, out p)) break; Put("RoofVent", RoofVent); }
            if ((style == 1 || style == 6 || style == 4) && floors >= 4 && floors < 22 && r.Next() < 0.6f && Spot(2.2f, out p)) Put("WaterTank", WaterTank, r.Next() * 90f);
            if (floors > 14 && r.Next() < 0.6f && Spot(1f, out p)) Put("Antenna", Antenna, r.Next() * 360f, 0.7f + r.Next() * 1.1f);
            else if (floors < 12 && r.Next() < 0.5f && Spot(0.8f, out p)) Put("Dish", Dish, r.Next() * 360f);
        }

        static MeshBuilder StairHead()
        {
            var d = CityDetailGen.New();
            d.tint = Paint("#8b867c", 0.25f); d.Box(0, Vector3.up * 1.35f, new Vector3(3f, 2.7f, 3.6f));
            d.tint = Metal("#3b3d3f", 0.4f); d.Box(0, new Vector3(0, 1.05f, 1.82f), new Vector3(0.95f, 2.1f, 0.05f));
            d.tint = Paint("#4b4a47", 0.2f); d.Box(0, Vector3.up * 2.76f, new Vector3(3.3f, 0.12f, 3.9f));
            return d;
        }

        static MeshBuilder RoofUnit(int kind)
        {
            var d = CityDetailGen.New(); float w = kind == 0 ? 2f : 3f, h = kind == 0 ? 1.2f : 1.6f;
            d.tint = Paint("#a9aba8", 0.4f); d.Box(0, Vector3.up * (h / 2 + 0.25f), new Vector3(w, h, 1.5f));
            d.tint = Metal("#4a4d4f", 0.4f); d.Box(0, Vector3.up * 0.12f, new Vector3(w * 0.9f, 0.24f, 1.2f));
            for (int k = 0; k < 2; k++)
            {
                var q = new Vector3((k - 0.5f) * w * 0.48f, h + 0.25f, 0);
                d.tint = Metal("#6a6d6f", 0.5f); d.Cylinder(0, q, q + Vector3.up * 0.16f, 0.4f, 0.4f, 14, false, false);
                d.tint = Paint("#1c1d1f", 0.3f); d.Disc(0, q + Vector3.up * 0.1f, Vector3.up, 0.39f, 14);
                d.tint = Metal("#85898b", 0.5f); for (int b = 0; b < 3; b++) d.Box(0, q + Vector3.up * 0.13f, new Vector3(0.74f, 0.012f, 0.09f), 1f, Quaternion.Euler(0, b * 60f, 0));
            }
            d.tint = Paint("#33363a", 0.3f); d.Box(0, new Vector3(0, h / 2 + 0.25f, 0.76f), new Vector3(w * 0.82f, h * 0.66f, 0.03f));
            d.tint = Metal("#a4a8aa", 0.55f); d.Box(0, new Vector3(w / 2 + 0.6f, 0.5f, 0), new Vector3(1.3f, 0.5f, 0.6f));
            return d;
        }

        static MeshBuilder RoofVent()
        {
            var d = CityDetailGen.New(); d.tint = Metal("#8d9193", 0.5f);
            d.Cylinder(0, Vector3.zero, Vector3.up * 0.7f, 0.14f, 0.14f, 8, false, false); d.Cylinder(0, Vector3.up * 0.78f, Vector3.up * 0.95f, 0.25f, 0.05f, 8);
            return d;
        }

        // a timber water tank on a steel frame
        static MeshBuilder WaterTank()
        {
            var d = CityDetailGen.New(); d.tint = Metal("#38332f", 0.3f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) d.Box(0, new Vector3(sx * 1.05f, 1.3f, sz * 1.05f), new Vector3(0.12f, 2.6f, 0.12f));
            foreach (int sx in new[] { -1, 1 }) { d.Box(0, new Vector3(sx * 1.05f, 1.3f, 0), new Vector3(0.05f, 0.05f, 3.2f), 1f, Quaternion.Euler(48f, 0, 0)); d.Box(0, new Vector3(0, 1.3f, sx * 1.05f), new Vector3(3.2f, 0.05f, 0.05f), 1f, Quaternion.Euler(0, 0, 48f)); }
            d.Box(0, Vector3.up * 2.6f, new Vector3(2.6f, 0.14f, 2.6f));
            // staves: each board its own shade
            var q = new Rng(6);
            for (int k = 0; k < 28; k++)
            {
                float a = k / 28f * 360f, g = 0.8f + q.Next() * 0.4f; d.tint = Paint(new Color(0.44f * g, 0.32f * g, 0.22f * g), 0.18f);
                d.Box(0, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1.3f) + Vector3.up * 3.98f, new Vector3(0.3f, 2.64f, 0.07f), 1f, Quaternion.Euler(0, a, 0));
            }
            d.tint = Paint("#4c4038", 0.2f); d.Cylinder(0, Vector3.up * 5.3f, Vector3.up * 6.3f, 1.46f, 0.04f, 20, true, false);
            d.tint = Metal("#2c2a28", 0.4f); for (int k = 0; k < 4; k++) d.Cylinder(0, Vector3.up * (3f + k * 0.62f), Vector3.up * (3.05f + k * 0.62f), 1.36f, 1.36f, 20, false, false);
            return d;
        }

        static MeshBuilder Antenna()
        {
            var d = CityDetailGen.New(); d.tint = Metal("#9aa0a3", 0.55f); const float h = 12f;
            d.Cylinder(0, Vector3.zero, Vector3.up * h * 0.6f, 0.16f, 0.1f, 8, false, false); d.Cylinder(0, Vector3.up * h * 0.6f, Vector3.up * h, 0.06f, 0.02f, 6, false, true);
            for (int k = 1; k < 5; k++) d.Box(0, Vector3.up * h * k * 0.13f, new Vector3(1.2f - k * 0.15f, 0.05f, 0.05f), 1f, Quaternion.Euler(0, k * 50f, 0));
            return d;
        }

        static MeshBuilder Dish()
        {
            var d = CityDetailGen.New();
            d.tint = Paint("#d6d6d2", 0.4f); d.Dome(0, Vector3.up * 1f, Quaternion.Euler(-140, 0, 0), new Vector3(0.5f, 0.5f, 0.16f), 12, 4);
            d.tint = Metal("#707376", 0.5f); d.Cylinder(0, Vector3.zero, Vector3.up * 0.95f, 0.035f, 0.035f, 6, false, false);
            return d;
        }

        // the same building from far away: its outline and height in the same walls
        public static void Far(MeshBuilder mb, Site b, Rng r)
        {
            int style = b.style >= 0 ? b.style : b.district == "downtown" ? 2 : 0; var p = WorldPlan.Thin(new List<Vector2>(b.plan), 1.2f); mb.tint = new Color(1, 1, 1, r.Next()); Walls(mb, p, L.Curb - 0.4f, L.Curb + b.height, _ => style, Bay, Floor, 0f, 0f); Cap(mb, Roof, p, L.Curb + b.height); mb.tint = Color.white;
        }

        // the garage, dealer and tuning shop on the street: a glazed pavilion under a clad upper storey
        public static void Pavilion(L.Location loc, Mats m, Transform parent)
        {
            // the lot's first edge runs along the pavement
            var p = Poly.Inset(loc.lot, 0.8f); if (p == null || p.Count != 4) p = new List<Vector2>(loc.lot); const int front = 0;
            var walls = new MeshBuilder(Subs) { packColours = true };
            var d = new MeshBuilder(3) { packColours = true };
            walls.tint = Color.white;
            int look = loc.type == "dealer" ? 2 : 0;
            Walls(walls, p, L.Curb, L.Curb + Ground, i => i == front || i == (front + 1) % 4 || i == (front + 3) % 4 ? Shop0 + look : -1, ShopBay, Ground, 0f, 0f);
            Walls(walls, p, L.Curb - 0.4f, L.Curb + Ground, i => i == (front + 2) % 4 ? 6 : -1, Bay, Floor, 0f, 0f);
            float h = 9f, y1 = L.Curb + Ground;
            var up = Offset(p, 0.35f);
            // metal cassettes above, with a lit edge under the overhang
            for (int i = 0; i < 4; i++)
            {
                var f = new Face(up[i], up[(i + 1) % 4]); float len = Vector2.Distance(up[i], up[(i + 1) % 4]);
                int n = Mathf.Max(2, Mathf.RoundToInt(len / 2f));
                for (int k = 0; k < n; k++) for (int row = 0; row < 3; row++)
                {
                    d.tint = Metal((k + row) % 5 == 0 ? "#3b3e42" : "#33363a", 0.5f);
                    f.Box(d, (k + 0.5f) * len / n, y1 + 0.2f + (row + 0.5f) * (h - Ground - 0.2f) / 3f, -0.05f, len / n - 0.03f, (h - Ground - 0.2f) / 3f - 0.03f, 0.1f);
                }
                d.tint = Paint("#0d0e10", 0.3f); f.Box(d, len / 2, y1 + (h - Ground) / 2f + 0.1f, -0.13f, len, h - Ground, 0.06f);
            }
            d.tint = Paint("#2a2c2f", 0.4f);
            Cap(d, 0, up, y1 + 0.02f, 2f, false);
            Cap(walls, Roof, up, L.Curb + h);
            Parapet(d, up, L.Curb + h - 0.1f, Metal("#2a2c2f", 0.5f), 0.6f);
            RoofTop(p, L.Curb + h, 0, 3, new Rng((uint)(loc.id.Length * 131 + loc.id[loc.id.Length - 1])));
            // uplight strip as real glowing geometry
            for (int i = 0; i < 4; i++)
            {
                if (i == (front + 2) % 4) continue;
                var f = new Face(up[i], up[(i + 1) % 4]); float len = Vector2.Distance(up[i], up[(i + 1) % 4]);
                var a = f.P(0.1f, y1 + 0.13f, 0.012f); var b = f.P(len - 0.1f, y1 + 0.13f, 0.012f); var nn = new Vector3(f.n.x, 0, f.n.y);
                d.tint = Color.white;
                int q = d.Add(a, nn, V(0, 0)); d.Add(a + Vector3.up * 0.06f, nn, V(0, 1)); d.Add(b + Vector3.up * 0.06f, nn, V(1, 1)); d.Add(b, nn, V(1, 0));
                d.QuadN(2, q, q + 1, q + 2, q + 3);
            }
            WorldGen.Static(parent, loc.id, GenAssets.SaveMesh(walls.ToMesh("Shop_" + loc.id), "World_Shop_" + loc.id), m.walls, false);
            WorldGen.Static(parent, loc.id + " Detail", GenAssets.SaveMesh(d.ToMesh("ShopDetail_" + loc.id), "World_ShopDetail_" + loc.id), new[] { m.prop, m.signs, m.bulb }, false);
            var solid = new MeshBuilder(1); Poly.Band(solid, 0, p, -1f, 12f); var go = new GameObject("BuildingSolid " + loc.id); go.transform.SetParent(parent, false);
            go.AddComponent<MeshCollider>().sharedMesh = GenAssets.SaveMesh(solid.ToMesh("ShopSolid_" + loc.id), "World_ShopSolid_" + loc.id);
        }
    }
}
