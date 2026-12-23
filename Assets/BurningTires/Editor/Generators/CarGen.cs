using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Builds a car prefab from its CarSpec, ported from the three.js platform car (CarModel +
    // IdentityCar): a lofted shell on adaptive stations with creases and arch cut-outs, a separate
    // greenhouse (glass, pillars, seals), surface-fitted lamps, grilles, vents, skirts, diffuser,
    // mirrors, spoiler, exhaust tips, a cabin, and wheels with five rim styles, discs and calipers.
    // Paint carries a per-car body-detail map (shut lines, handle recesses, fuel flap, AO, grime).
    // Three LODs share the materials.
    public static partial class CarGen
    {
        // body submeshes (one material each)
        public const int PAINT = 0, GLASS = 1, TRIM = 2, CHROME = 3, DARK = 4, UNDER = 5, HEAD = 6, TAIL = 7, REV = 8, IND = 9,
                         LENS = 10, PLATE = 11, INTERIOR = 12, CARBON = 13, ACCENT = 14, CLOTH = 15, BODY_SUBS = 16;
        // wheel submeshes
        const int TYRE = 0, RIM = 1, DISC = 2, WDARK = 3, WHEEL_SUBS = 4;
        // corner (caliper + knuckle) submeshes
        const int CAL = 0, KNUCKLE = 1;

        static readonly Vector2 CLEAN = new Vector2(0.5f, 0.5f); // a clean spot of the body-detail map

        // ---------------------------------------------------------------- materials
        static Dictionary<string, Material> shared;

        public static void ResetCache() => shared = null;

        static Material Shared(string key, Func<Material> make)
        {
            shared ??= new Dictionary<string, Material>();
            if (!shared.TryGetValue(key, out var m) || m == null) { m = make(); shared[key] = m; }
            return m;
        }

        static Material Transparent(Material m, float alpha, bool castShadows = false)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 1f); // premultiplied: reflections stay bright on clear glass
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c);
            m.SetShaderPassEnabled("ShadowCaster", castShadows);
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Emissive(Material m, Color e, Texture2D map = null)
        {
            GenAssets.Glow(m, e);
            if (map) m.SetTexture("_EmissionMap", map);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Color Hex(string h, Color fallback)
        {
            if (!string.IsNullOrEmpty(h) && ColorUtility.TryParseHtmlString(h, out var c)) return c;
            return fallback;
        }

        public static Material[] BodyMaterials(CarSpec spec, TextureGen.Set bodyMaps)
        {
            var peel = TextureGen.PaintDetail();
            var paint = GenAssets.Lit(spec.id + "_Paint", spec.defaultColor, bodyMaps, 1f, 0f, 1f, 1f, clearCoat: 1f, clearCoatSmoothness: 0.93f);
            paint.SetTexture("_DetailNormalMap", peel.normal);
            paint.SetTextureScale("_DetailAlbedoMap", new Vector2(60f, 30f));
            paint.SetFloat("_DetailNormalMapScale", 0.35f);
            paint.SetTexture("_DetailAlbedoMap", Texture2D.grayTexture);
            paint.SetFloat("_DetailAlbedoMapScale", 1f);
            paint.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(paint);

            var m = new Material[BODY_SUBS];
            m[PAINT] = paint;
            m[GLASS] = Shared("glass", () => Transparent(GenAssets.Lit("Car_Glass", new Color(0.035f, 0.045f, 0.05f), null, 1f, 0f, 0.98f), 0.66f));
            m[TRIM] = Shared("trim", () => GenAssets.Lit("Car_GlossBlack", new Color(0.022f, 0.022f, 0.024f), TextureGen.PaintDetail(), 4f, 0f, 0.82f, 0.2f));
            m[CHROME] = Shared("chrome", () => GenAssets.Lit("Car_Chrome", new Color(0.92f, 0.92f, 0.94f), TextureGen.BrushedMetal(), 3f, 1f, 1.25f, 0.15f));
            m[DARK] = Shared("dark", () => GenAssets.Lit("Car_GrilleMesh", new Color(0.05f, 0.05f, 0.055f), TextureGen.Grille(), 1f, 0f, 1f, 1f));
            m[UNDER] = Shared("under", () => GenAssets.Lit("Car_TexturedPlastic", new Color(0.045f, 0.045f, 0.048f), TextureGen.Concrete(), 8f, 0f, 0.6f, 0.35f));
            var lamp = TextureGen.Lamp();
            m[HEAD] = Shared("head", () => Emissive(GenAssets.Lit("Car_LampHead", Color.white, TextureGen.HeadLamp(), 1f, 0f, 1f, 0.8f), Color.black, TextureGen.LampEmission(true)));
            m[TAIL] = Shared("tail", () => Emissive(GenAssets.Lit("Car_LampTail", Color.white, TextureGen.TailLamp(), 1f, 0f, 1f, 0.6f), Color.black, TextureGen.LampEmission(false)));
            m[REV] = Shared("rev", () => Emissive(GenAssets.Lit("Car_LampReverse", new Color(0.75f, 0.76f, 0.78f), lamp, 1f, 0.3f, 1f, 0.6f), Color.black));
            m[IND] = Shared("ind", () => Emissive(GenAssets.Lit("Car_LampIndicator", new Color(0.85f, 0.38f, 0.04f), lamp, 1f, 0.1f, 1f, 0.6f), Color.black));
            m[LENS] = Shared("lens", () => Transparent(GenAssets.Lit("Car_LampLens", new Color(0.01f, 0.011f, 0.012f), null, 1f, 0f, 0.97f), 0.06f)); // black: only its reflections show
            m[PLATE] = Shared("plate", () => GenAssets.Lit("Car_Plate", Color.white, TextureGen.Plate(), 1f, 0f, 0.7f, 0.6f));
            m[INTERIOR] = Shared("interior", () => GenAssets.Lit("Car_Interior", new Color(0.09f, 0.09f, 0.095f), TextureGen.Fabric(), 6f, 0f, 0.55f, 0.6f));
            m[CARBON] = Shared("carbon", () => GenAssets.Lit("Car_Carbon", Color.white, TextureGen.Carbon(), 6f, 0f, 1f, 0.4f, clearCoat: 1f, clearCoatSmoothness: 0.92f));
            m[ACCENT] = Shared("accent", () => GenAssets.Lit("Car_TrimRed", new Color(0.80f, 0.03f, 0.025f), TextureGen.PaintDetail(), 4f, 0f, 0.6f, 0.2f)); // red trim lines
            m[CLOTH] = m[INTERIOR]; // the middle of the seats, for cars with a cloth of their own
            return m;
        }

        static Material[] WheelMaterials() => new[]
        {
            Shared("tyre", () => GenAssets.Lit("Car_Tyre", Color.white, TextureGen.Tyre(), 1f, 0f, 1f, 1f)),
            Shared("rim", () => GenAssets.Lit("Car_Rim", new Color(0.79f, 0.8f, 0.82f), TextureGen.BrushedMetal(), 2f, 1f, 1.1f, 0.4f)),
            Shared("disc", () => GenAssets.Lit("Car_BrakeDisc", new Color(0.5f, 0.49f, 0.48f), TextureGen.BrushedMetal(), 1f, 1f, 0.85f, 0.6f)),
            Shared("wdark", () => GenAssets.Lit("Car_WheelDark", new Color(0.05f, 0.05f, 0.052f), TextureGen.Concrete(), 4f, 0.3f, 0.6f, 0.3f)),
        };

        static Material[] CornerMaterials(CarSpec spec)
        {
            var c = Hex(spec.look?.caliper, new Color(0.82f, 0.08f, 0.08f));
            string key = "cal" + ColorUtility.ToHtmlStringRGB(c);
            return new[]
            {
                Shared(key, () => GenAssets.Lit("Car_Caliper_" + ColorUtility.ToHtmlStringRGB(c), c, TextureGen.PaintDetail(), 3f, 0f, 0.72f, 0.3f)),
                Shared("knuckle", () => GenAssets.Lit("Car_Knuckle", new Color(0.16f, 0.16f, 0.17f), TextureGen.Concrete(), 4f, 0.6f, 0.55f, 0.5f)),
            };
        }

        // ---------------------------------------------------------------- indexed surfaces
        // positions + UVs + quads; smooth normals from the faces; emitted into one submesh
        class Surf
        {
            public readonly List<Vector3> p = new List<Vector3>();
            public readonly List<Vector2> t = new List<Vector2>();
            public readonly List<int> tri = new List<int>();
            public int V(Vector3 pos, Vector2 uv) { p.Add(pos); t.Add(uv); return p.Count - 1; }
            public void Q(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
            public Vector3[] Normals()
            {
                var nn = new Vector3[p.Count];
                for (int i = 0; i < tri.Count; i += 3)
                {
                    Vector3 f = Vector3.Cross(p[tri[i + 1]] - p[tri[i]], p[tri[i + 2]] - p[tri[i]]);
                    nn[tri[i]] += f; nn[tri[i + 1]] += f; nn[tri[i + 2]] += f;
                }
                for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].sqrMagnitude > 1e-14f ? nn[i].normalized : Vector3.up;
                return nn;
            }
            // check: vertex `probe` should face `dir`; flips the whole surface if not
            public void Emit(MeshBuilder mb, int sub, int probe, Vector3 dir)
            {
                var nn = Normals();
                bool flip = probe >= 0 && probe < nn.Length && Vector3.Dot(nn[probe], dir) < 0f;
                int b0 = mb.v.Count;
                for (int i = 0; i < p.Count; i++) mb.Add(p[i], flip ? -nn[i] : nn[i], t[i]);
                for (int i = 0; i < tri.Count; i += 3)
                    if (flip) mb.Tri(sub, b0 + tri[i], b0 + tri[i + 2], b0 + tri[i + 1]);
                    else mb.Tri(sub, b0 + tri[i], b0 + tri[i + 1], b0 + tri[i + 2]);
            }
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        // ---------------------------------------------------------------- body shell
        static void Shell(MeshBuilder mb, CarShape S, int N, int lod, bool open)
        {
            var B = S.B;
            var pick = new List<int>();
            pick.AddRange(S.Pick(lod));
            var ring = new List<(int k, float side)>();
            foreach (int k in pick) ring.Add((k, 1f));
            for (int i = pick.Count - 2; i >= 1; i--) ring.Add((pick[i], -1f));
            int R = ring.Count;
            var us = S.Stations(N); N = us.Length - 1; // the arches add their own stations
            float nyCab = S.NyTop(B.cabinWidth);
            bool InCab(int k) => S.sec[k].y >= nyCab - 1e-3f && S.sec[k].x < B.cabinWidth * 0.985f;
            float uBack = new Cabin(S).midEngine ? B.uB - 0.06f : B.uRB; // the engine bay of a mid-engined car stays closed
            bool UIn(float u) => u > uBack + 0.004f && u < B.uWB - 0.004f;
            var s = new Surf();
            foreach (float u in us)
                foreach (var (k, side) in ring)
                    s.V(S.Surf(u, S.sec[k].x, S.sec[k].y, side), S.DetailUV(u, S.secS[k], side));
            for (int i = 0; i < N; i++)
                for (int k = 0; k < R; k++)
                {
                    int k2 = (k + 1) % R;
                    if (S.secRaw[ring[k].k] == S.secRaw[ring[k2].k] && ring[k].side == ring[k2].side) continue; // crease pair
                    if (open && UIn(us[i]) && UIn(us[i + 1]) && InCab(ring[k].k) && InCab(ring[k2].k)) continue; // cabin opening
                    s.Q(i * R + k, i * R + k2, (i + 1) * R + k2, (i + 1) * R + k);
                }
            // the roof-centre vertex of the nose station faces up (outside the cabin opening)
            int probe = (int)(N * 0.92f) * R + (pick.Count - 1);
            s.Emit(mb, PAINT, probe, Vector3.up);
        }

        // ---------------------------------------------------------------- arches
        static void Arches(MeshBuilder mb, CarShape S, int lod)
        {
            var B = S.B;
            foreach (float zA in new[] { S.zF, S.zR })
            {
                float tw = zA == S.zF ? B.tireWidthF : B.tireWidthR;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (lod == 0)
                    {
                        var pts = new List<Vector3>();
                        const int n = 18;
                        for (int i = 0; i <= n; i++)
                        {
                            float th = 0.06f + i / (float)n * (Mathf.PI - 0.12f);
                            float z = zA + Mathf.Cos(th) * S.archR, y = B.wheelRadius + Mathf.Sin(th) * S.archR;
                            float u = S.UOf(z), ny = S.NyAtY(u, y);
                            if (float.IsNaN(ny)) continue;
                            float x = S.NxAt(ny) * S.Hw(u);
                            pts.Add(new Vector3(sd * (x - 0.004f), y + 0.004f, z));
                        }
                        if (pts.Count > 3) mb.Tube(PAINT, pts, 0.007f, 6, 2, CLEAN);
                    }
                    // liner: inward-facing half drum round the tyre
                    float outer = S.Hw(S.UOf(zA)) * 0.97f - 0.02f, innerX = B.track / 2 - tw / 2 - 0.08f;
                    int segs = lod == 0 ? 14 : 8;
                    var grid = new Vector3[2, segs + 1];
                    var uvs = new Vector2[2, segs + 1];
                    float r = S.archR - 0.012f;
                    for (int k = 0; k <= segs; k++)
                    {
                        float th = -0.06f + k / (float)segs * (Mathf.PI + 0.12f);
                        float y = B.wheelRadius + Mathf.Sin(th) * r, z = zA + Mathf.Cos(th) * r;
                        grid[0, k] = new Vector3(sd * innerX, y, z); grid[1, k] = new Vector3(sd * outer, y, z);
                        uvs[0, k] = new Vector2(k / (float)segs * 2f, 0); uvs[1, k] = new Vector2(k / (float)segs * 2f, 0.5f);
                    }
                    int from = mb.v.Count;
                    mb.Grid(UNDER, grid, uvs);
                    // normals must point toward the axle (inside the drum)
                    if (mb.v.Count > from)
                    {
                        Vector3 axle = new Vector3(mb.v[from].x, B.wheelRadius, zA);
                        if (Vector3.Dot(mb.n[from + 1], axle - mb.v[from + 1]) < 0f) FlipLast(mb, from, UNDER);
                    }
                }
            }
        }

        static void FlipLast(MeshBuilder mb, int from, int sub)
        {
            for (int i = from; i < mb.v.Count; i++) mb.n[i] = -mb.n[i];
            mb.ReverseTrianglesFrom(sub, from);
        }

        // ---------------------------------------------------------------- details (grille, skirts, plates ...)
        static void Details(MeshBuilder mb, CarShape S, CarSpec spec, int lod)
        {
            var B = S.B; var F = S.F;
            float hwm = B.width / 2;
            Vector3 fwd = Vector3.forward, back = Vector3.back, up = Vector3.up;
            bool race = B.spoiler == "wing" || B.spoiler == "bigwing";
            int kit = race ? CARBON : UNDER;
            int k = lod == 0 ? 1 : 2;   // density divisor
            int Nn(int v) => Mathf.Max(1, v / k);
            var grilleUV = new Vector4(0, 0, 6, 1.5f);

            // grille and intakes
            if (F.grille != null && F.grille.on)
            {
                Vent(mb, (a, b) => S.FrontPoint(Lerp(-F.grille.x, F.grille.x, a) * hwm, Lerp(F.grille.y0, F.grille.y1, b)), fwd, Nn(16), Nn(6), lod, F.grille.y1 - F.grille.y0 > 0.25f ? 5 : 2, 0.011f, F.grilleChrome ? CHROME : TRIM, 0.7f);
                if (F.grilleLower.on)
                    Vent(mb, (a, b) => S.FrontPoint(Lerp(-F.grilleLower.x, F.grilleLower.x, a) * hwm, Lerp(F.grilleLower.y0, F.grilleLower.y1, b)), fwd, Nn(16), Nn(4), lod, 2);
                if (F.corners != null && F.corners.on)
                    for (int sd = -1; sd <= 1; sd += 2)
                        { int side = sd; Vent(mb, (a, b) => S.FrontPoint(side * Lerp(F.corners.x0, F.corners.x1, a) * hwm, Lerp(F.corners.y0, F.corners.y1 + a * F.corners.rise, b)), fwd, Nn(8), Nn(4), lod, 1); }
                if (false)
                {
                    var frame = new List<Vector3>();
                    for (int i = 0; i <= 16; i++) frame.Add(S.FrontPoint(Lerp(-F.grille.x, F.grille.x, i / 16f) * hwm, F.grille.y1) + new Vector3(0, 0, 0.006f));
                    mb.Tube(CHROME, frame, 0.009f, 5, 1);
                    frame.Clear();
                    for (int i = 0; i <= 16; i++) frame.Add(S.FrontPoint(Lerp(-F.grille.x, F.grille.x, i / 16f) * hwm, F.grille.y0) + new Vector3(0, 0, 0.006f));
                    mb.Tube(CHROME, frame, 0.009f, 5, 1);
                }
            }
            else
            {
                float gw = B.noseP > 5 ? 0.62f : 0.42f;
                Vent(mb, (a, b) => S.FrontPoint(Lerp(-gw, gw, a) * hwm, Lerp(0.1f, B.noseP > 5 ? 0.62f : 0.42f, b)), fwd, Nn(16), Nn(6), lod, B.noseP > 5 ? 5 : 3, 0.011f);
                if (B.noseP <= 5) Vent(mb, (a, b) => S.FrontPoint(Lerp(-0.34f, 0.34f, a) * hwm, Lerp(0.55f, 0.66f, b)), fwd, Nn(14), 3, lod, 1, 0.008f);
                if (B.noseP <= 5)
                    for (int sd = -1; sd <= 1; sd += 2)
                        { int side = sd; Vent(mb, (a, b) => S.FrontPoint(side * Lerp(0.54f, 0.84f, a) * hwm, Lerp(0.14f, 0.34f + a * 0.08f, b)), fwd, Nn(8), Nn(4), lod, 1); }
            }
            // badge
            if (lod == 0)
            {
                bool strip = F.lamps != null && Array.Exists(F.lamps, l => l.t == "cFront" && l.a.Length > 2 && l.a[2] > 0.6f && l.a[1] < 0.8f); // keep clear of a centre light line
                var bp = S.FrontPoint(0, strip ? 0.86f : 0.75f);
                mb.Disc(CHROME, bp + new Vector3(0, 0, 0.014f), NormalOf((a, b) => S.FrontPoint(Lerp(-0.1f, 0.1f, a), Lerp(B.noseP > 5 ? 0.7f : 0.7f, 0.8f, b)), 0.5f, 0.5f, fwd), 0.042f, 24);
            }
            // splitter lip
            {
                var sp = new List<Vector2>();
                int n = lod == 0 ? 14 : 6;
                for (int i = 0; i <= n; i++) { var p = S.FrontPoint(Lerp(-0.72f, 0.72f, i / (float)n) * hwm, 0.02f); sp.Add(new Vector2(p.x, p.z + 0.06f)); }
                var outline = new List<Vector2>(sp);
                for (int i = sp.Count - 1; i >= 0; i--) outline.Add(new Vector2(sp[i].x, sp[i].y - 0.18f));
                // outline is in (x, z); extrude downward along y by 0.022
                mb.Extrude(kit, outline, 0.022f, Matrix4x4.TRS(new Vector3(0, S.Bottom(0.98f) + 0.034f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), false);
            }
            // side skirts
            for (int sd = -1; sd <= 1; sd += 2)
                mb.Patch(kit, (a, b) => S.SidePoint(Lerp(S.zR + S.archR + 0.04f, S.zF - S.archR - 0.04f, a), Lerp(0f, 0.16f, b), sd), Nn(30), Nn(6), new Vector3(sd, -0.2f, 0), 0.009f, new Vector4(0, 0, 4, 0.3f));
            // rear diffuser and strakes
            mb.Patch(kit, (a, b) => S.RearPoint(Lerp(-0.8f, 0.8f, a) * hwm, Lerp(0.02f, 0.3f, b)), Nn(36), Nn(8), back, 0.009f, new Vector4(0, 0, 3, 0.6f));
            if (lod == 0)
                for (int i = -3; i <= 3; i++)
                {
                    var p = S.RearPoint(i * 0.11f * hwm * 1.5f, 0.05f);
                    mb.Box(kit, new Vector3(p.x, S.Bottom(0.02f) + 0.085f, p.z + 0.16f), new Vector3(0.012f, 0.075f, 0.36f));
                }
            // rear plate
            mb.Patch(PLATE, (a, b) => S.RearPoint(Lerp(0.26f, -0.26f, a), Lerp(0.4f, 0.54f, b)), 4, 1, back, 0.006f);
            if (lod == 0)
            {
                // door handles (the recess is in the body-detail map)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var hp = S.SidePoint(S.handleZ, 0.8f, sd);
                    Handle(mb, hp, sd);
                }
            }
            if (B.sideIntake)
                for (int sd = -1; sd <= 1; sd += 2)
                    { int side = sd; Vent(mb, (a, b) => S.SidePoint(Lerp(S.zR + S.archR + 0.1f, S.zR + S.archR + 0.62f - b * 0.18f, a), Lerp(0.3f, 0.7f, b), side), new Vector3(sd, 0, 0), Nn(8), Nn(6), lod, 3, 0.012f, CARBON); }
            if (B.hoodVents)
            {
                float z0 = S.ZOf(B.uWB) + 0.28f;
                for (int sd = -1; sd <= 1; sd += 2)
                    { int side = sd; Vent(mb, (a, b) => S.TopPoint(side * Lerp(0.26f, 0.5f - b * 0.05f, a) * hwm, Lerp(z0, z0 + 0.3f, b)), up, Nn(6), Nn(6), lod, 4, 0.007f); }
            }
            if (B.hoodScoop)
            {
                // the dome itself is a bulge in the shell (CarShape); the intake mouth sits on its front slope
                float u0 = B.uWB + (1f - B.uWB) * 0.62f;
                Vent(mb, (a, b) => S.TopPoint(Lerp(-0.17f, 0.17f, a), S.ZOf(u0 + Lerp(0.0125f, -0.008f, b))), new Vector3(0, 0.3f, 1f), Nn(10), Nn(5), lod, 1, 0.007f);
            }
        }

        // ---------------------------------------------------------------- lamps
        struct LampAnchors { public Vector3 headL, headR, tailL, tailR; }

        static int ZoneSub(int zone) => zone switch { 0 => HEAD, 6 => HEAD, 7 => HEAD, 1 => TAIL, 2 => TAIL, 8 => TAIL, 3 => REV, 4 => IND, _ => TRIM };

        static Func<float, float, Vector3> LampFn(CarShape S, Lamp e, float sd)
        {
            var B = S.B; float hwm = B.width / 2;
            var a = e.a;
            float A(int i, float d = 0f) => i < a.Length ? a[i] : d;
            switch (e.t)
            {
                case "front": return (u, v) => S.FrontPoint(sd * (Lerp(A(0), A(1), u) + v * A(4)) * hwm, Lerp(A(2), A(3), v) - u * A(5));
                case "rear": return (u, v) => S.RearPoint(sd * Lerp(A(0), A(1), u) * hwm, Lerp(A(2), A(3), v) + u * A(4));
                case "wrap":
                    {
                        var corner = S.RearPoint(sd * 0.95f * hwm, (A(1) + A(2)) / 2);
                        return (u, v) =>
                        {
                            float ny = Lerp(A(1), A(2), v);
                            if (u < 0.72f) return S.RearPoint(sd * Lerp(A(0), 0.95f, u / 0.72f) * hwm, ny);
                            return S.SidePoint(corner.z + 0.02f + (u - 0.72f) / 0.28f * A(3), ny, sd);
                        };
                    }
                case "side": { float z0 = e.refR ? S.zR : S.zF; return (u, v) => S.SidePoint(z0 + Lerp(A(0), A(1), u), Lerp(A(2), A(3), v), sd); }
                case "cRear": return (u, v) => S.RearPoint(Lerp(-A(0), A(0), u) * hwm, Lerp(A(1), A(2), v));
                case "cFront": return (u, v) => S.FrontPoint(Lerp(-A(0), A(0), u) * hwm, Lerp(A(1), A(2), v));
            }
            return null;
        }

        // ---------------------------------------------------------------- spoiler
        static void Spoiler(MeshBuilder mb, CarShape S, int lod)
        {
            var B = S.B;
            if (B.spoiler == "wing" || B.spoiler == "bigwing")
            {
                bool big = B.spoiler == "bigwing";
                float c = big ? 0.42f : 0.32f, t = 0.13f, span = B.width * (big ? 0.94f : 0.86f);
                int N = lod == 0 ? 18 : 8;
                var top = new List<Vector2>(); var bot = new List<Vector2>();
                for (int i = 0; i <= N; i++)
                {
                    float xx = (1 - Mathf.Cos(i / (float)N * Mathf.PI)) / 2;
                    float yt = 5 * t * (0.2969f * Mathf.Sqrt(xx) - 0.126f * xx - 0.3516f * xx * xx + 0.2843f * xx * xx * xx - 0.1015f * xx * xx * xx * xx);
                    float camber = -0.06f * Mathf.Sin(xx * Mathf.PI);
                    top.Add(new Vector2(xx * c, (camber + yt) * c)); bot.Add(new Vector2(xx * c, (camber - yt) * c));
                }
                var outline = new List<Vector2>(top);
                for (int i = bot.Count - 2; i >= 1; i--) outline.Add(bot[i]);
                float zW = S.ZOf(0.035f) + c * 0.6f;
                float h = S.TopPoint(0, zW).y + B.wingHeight;
                // airfoil: shape x runs backward (leading edge forward at zW), y up; extruded across the car
                var rot = Quaternion.Euler(7f, 0, 0) * Quaternion.Euler(0, 90, 0); // chord runs backward, span along +x, trailing edge raised
                mb.Extrude(CARBON, outline, span, Matrix4x4.TRS(new Vector3(-span / 2, h, zW), rot, Vector3.one), true, true, true);
                var ep = new[] { new Vector2(-0.04f, -0.07f), new Vector2(c + 0.06f, -0.04f), new Vector2(c + 0.08f, 0.1f), new Vector2(0.02f, 0.07f) };
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    mb.Extrude(CARBON, ep, 0.012f, Matrix4x4.TRS(new Vector3(sd * span / 2 + (sd > 0 ? 0 : -0.012f), h, zW), Quaternion.Euler(0, 90, 0), Vector3.one), false);
                    float ux = sd * span * 0.28f;
                    var bse = S.TopPoint(ux, zW - c * 0.4f);
                    float upH = h - bse.y + 0.02f;
                    mb.Box(TRIM, new Vector3(ux, bse.y + upH / 2 - 0.01f, zW - c * 0.35f), new Vector3(0.018f, upH, 0.13f), 1f, Quaternion.Euler(7f, 0, 0));
                }
            }
            else if (B.spoiler == "ducktail")
            {
                // a kick-up of the deck: the surface rises toward the tail, then a short back face
                float z0 = S.ZOf(0.16f), z1 = S.ZOf(0.045f), half = 0.4f;
                Vector3 Deck(float a, float b)
                {
                    float x = Lerp(-half, half, a) * B.width;
                    var p = S.TopPoint(x, Lerp(z0, z1, b));
                    float edge = 1f - Mathf.Pow(Mathf.Abs(a - 0.5f) * 2f, 6f);
                    return p + Vector3.up * (0.055f * b * b * edge + 0.002f);
                }
                int from = mb.v.Count;
                mb.Patch(PAINT, Deck, lod == 0 ? 16 : 6, lod == 0 ? 6 : 2, Vector3.up, 0f);
                mb.Patch(PAINT, (a, b) => Vector3.Lerp(Deck(a, 1f), S.TopPoint(Lerp(-half, half, a) * B.width, z1) + Vector3.down * 0.01f, b), lod == 0 ? 16 : 6, 1, Vector3.back, 0f);
                for (int i = from; i < mb.v.Count; i++) mb.uv[i] = CLEAN;
            }
            else if (B.spoiler == "roof")
            {
                RoofLip(mb, S, lod);
            }
        }

        // ---------------------------------------------------------------- exhaust tips
        static List<Vector3> Exhausts(MeshBuilder mb, CarShape S, int lod)
        {
            var B = S.B; float hwm = B.width / 2;
            var outs = new List<Vector3>();
            var tips = new List<Tip>(S.F.tips ?? new Tip[0]);
            if (tips.Count == 0)
            {
                int n = Mathf.Max(1, B.exhaust);
                float[] xs = n == 1 ? new[] { 0.55f } : n == 2 ? new[] { -0.18f, 0.18f } : new[] { -0.62f, -0.5f, 0.5f, 0.62f };
                foreach (float x in xs) tips.Add(new Tip { x = x, r = n == 4 ? 0.045f : 0.058f, len = 0.16f, dy = 0.09f });
            }
            int segs = lod == 0 ? 16 : 8;
            foreach (var tip in tips)
            {
                if (tip.up)
                {
                    float z0 = S.ZOf(tip.u);
                    var tp = S.TopPoint(tip.x * hwm, z0);
                    mb.Cylinder(CHROME, tp + Vector3.down * 0.05f, tp + Vector3.up * tip.len * 0.5f, tip.r, tip.r * 0.95f, segs, false, false);
                    if (lod == 0) mb.Disc(UNDER, tp + Vector3.up * (tip.len * 0.5f - 0.02f), Vector3.up, tip.r * 0.9f, segs);
                    outs.Add(tp + Vector3.up * tip.len * 0.5f);
                    continue;
                }
                float x = tip.x * hwm;
                var p = S.RearPoint(x, 0.2f);
                float y = S.Bottom(0.02f) + (tip.dy > 0 ? tip.dy : 0.09f), z = p.z + 0.02f;
                var a = new Vector3(x, y, z + tip.len * 0.5f); var b = new Vector3(x, y, z - tip.len * 0.5f);
                mb.Cylinder(CHROME, a, b, tip.r, tip.r * 0.97f, segs, false, false);
                if (lod == 0)
                {
                    mb.Cylinder(UNDER, b + Vector3.forward * 0.1f, b, tip.r * 0.9f, tip.r * 0.9f, segs, true, false, true);
                    mb.Disc(CHROME, b, Vector3.back, tip.r * 0.97f, segs, null, tip.r * 0.9f);
                }
                outs.Add(b);
            }
            return outs;
        }

        // ---------------------------------------------------------------- the whole body at one LOD
        struct BodyResult { public Mesh mesh; public LampAnchors lamps; public List<Vector3> exhausts; }

        static BodyResult BuildBody(CarSpec spec, CarShape S, int lod)
        {
            var mb = new MeshBuilder(BODY_SUBS);
            var B = S.B;
            int N = lod == 0 ? 120 : lod == 1 ? 60 : 20;
            Shell(mb, S, N, lod, lod == 0);
            Greenhouse(mb, S, lod);
            Arches(mb, S, lod);
            // underbody tray
            mb.Box(UNDER, new Vector3(0, B.rideHeight + 0.03f, B.axleShift), new Vector3(B.width * 0.8f, 0.05f, B.length * 0.8f), 2f);
            var res = new BodyResult();
            if (lod < 2)
            {
                Details(mb, S, spec, lod);
                Mirrors(mb, S, lod);
            }
            res.lamps = Lamps(mb, S, lod);
            Spoiler(mb, S, lod);
            res.exhausts = Exhausts(mb, S, lod);
            if (lod == 0) Interior(mb, S);
            res.mesh = mb.ToMesh($"{spec.id}_Body{lod}");
            return res;
        }

        // ---------------------------------------------------------------- wheels (axis = local X, outer face +X)
        static readonly float[] TYRE_V = { 0f, 0.06f, 0.12f, 0.18f, 0.24f, 0.3f, 0.4f, 0.6f, 0.7f, 0.76f, 0.82f, 0.88f, 0.94f, 1f };

        static Vector2[] TyreProfile(float R, float Rr, float w)
        {
            float h = R - Rr;
            var half = new[] { new Vector2(Rr - 0.006f, 0.8f), new Vector2(Rr + 0.1f * h, 0.97f), new Vector2(Rr + 0.3f * h, 1f), new Vector2(Rr + 0.55f * h, 0.99f),
                               new Vector2(R - 0.03f, 0.94f), new Vector2(R - 0.01f, 0.85f), new Vector2(R, 0.7f) };
            var pts = new Vector2[14];
            for (int i = 0; i < 7; i++) { pts[i] = new Vector2(half[i].x, -half[i].y * w); pts[13 - i] = new Vector2(half[i].x, half[i].y * w); }
            return pts;
        }

        // caliper and knuckle: steer with the wheel but do not spin
        public static Mesh Corner(CarSpec spec, float tw, bool front)
        {
            var B = spec.body;
            float R = B.RadiusAt(front), Rr = RimRadius(B, front), w = tw / 2;
            float Rd = Rr * 0.82f, xd = -w * 0.25f, th = 0.03f;
            float phi = front ? -0.78f : 0.68f;
            var mb = new MeshBuilder(2);
            Matrix4x4 Polar(float ph, float x0)
            {
                var m = Matrix4x4.identity;
                m.SetColumn(0, new Vector4(0, Mathf.Cos(ph), Mathf.Sin(ph), 0));
                m.SetColumn(1, new Vector4(0, -Mathf.Sin(ph), Mathf.Cos(ph), 0));
                m.SetColumn(2, new Vector4(1, 0, 0, 0));
                m.SetColumn(3, new Vector4(x0, 0, 0, 1));
                return m;
            }
            List<Vector2> Sector(float r0, float r1, float a)
            {
                var o = new List<Vector2>();
                for (int i = 0; i <= 6; i++) { float t = Lerp(-a, a, i / 6f); o.Add(new Vector2(Mathf.Cos(t) * r1, Mathf.Sin(t) * r1)); }
                for (int i = 6; i >= 0; i--) { float t = Lerp(-a, a, i / 6f); o.Add(new Vector2(Mathf.Cos(t) * r0, Mathf.Sin(t) * r0)); }
                return o;
            }
            float xo = xd + th / 2 + 0.009f, xi = xd - th / 2 - 0.009f;
            mb.Extrude(CAL, Sector(Rd * 0.58f, Rd + 0.012f, 0.5f), 0.028f, Polar(phi, xo), false);
            mb.Extrude(CAL, Sector(Rd * 0.6f, Rd + 0.012f, 0.46f), 0.03f, Polar(phi, xi - 0.03f), false);
            float bw = 2 * (Rd + 0.01f) * Mathf.Sin(0.3f), bl = xo + 0.028f - (xi - 0.03f);
            var bridgeC = Polar(phi, xi - 0.03f).MultiplyPoint3x4(new Vector3(Rd + 0.01f, 0, bl / 2));
            mb.Box(CAL, bridgeC, new Vector3(bl, 0.012f, bw), 1f, Quaternion.Euler(phi * Mathf.Rad2Deg, 0, 0));
            // knuckle: hub boss and arms inboard of the inner half
            float xk = xi - 0.06f;
            mb.Box(KNUCKLE, new Vector3(xk, 0, 0), new Vector3(0.028f, 0.12f, 0.12f));
            mb.Box(KNUCKLE, new Vector3(xk - 0.008f, Rr * 0.4f, -0.01f), new Vector3(0.026f, Rr * 0.7f, 0.04f), 1f, Quaternion.Euler(0, 0, -4.6f));
            mb.Box(KNUCKLE, new Vector3(xk - 0.004f, -Rr * 0.42f, 0.004f), new Vector3(0.03f, Rr * 0.72f, 0.046f), 1f, Quaternion.Euler(0, 0, 2.9f));
            return mb.ToMesh($"corner_{R:0.00}_{tw:0.00}_{B.RimAt(front):0.00}_{(front ? "F" : "R")}");
        }

        // ---------------------------------------------------------------- body-detail maps
        public static TextureGen.Set BodyMaps(CarShape S, string id)
        {
            const int W = 2048, H = 2048;
            var height = new float[W * H];
            var ao = new float[W * H];
            var grime = new float[W * H];
            var scratch = new float[W * H];
            for (int i = 0; i < ao.Length; i++) ao[i] = 1f;
            var B = S.B;
            Vector2 Px(float u, float s, float sd) { var t = S.DetailUV(u, s, sd); return new Vector2(t.x * W, t.y * H); }
            float SOf(float ny) => S.SOfNy(ny);
            float UZ(float z) => S.UOf(z);

            void Seg(Vector2 a, Vector2 b, float coreW, float haloW, float depth, float aoAmt)
            {
                int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - haloW * 2 - 2)), x1 = Mathf.Min(W - 1, (int)(Mathf.Max(a.x, b.x) + haloW * 2 + 2));
                int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - haloW * 2 - 2)), y1 = Mathf.Min(H - 1, (int)(Mathf.Max(a.y, b.y) + haloW * 2 + 2));
                Vector2 ab = b - a; float len2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        float d = Vector2.Distance(p, a + ab * t);
                        int i = y * W + x;
                        height[i] = Mathf.Min(height[i], -depth * Mathf.Exp(-(d * d) / (coreW * coreW)));
                        ao[i] = Mathf.Min(ao[i], 1f - aoAmt * Mathf.Exp(-(d * d) / (haloW * haloW)));
                    }
            }
            void Groove(Func<float, Vector2[]> pts)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var p = pts(sd);
                    for (int i = 0; i < p.Length - 1; i++) Seg(p[i], p[i + 1], 1.5f, 5f, 1.6f, 0.55f);
                }
            }
            void Blob(Vector2 c, float rx, float ry, float depth, float aoAmt)
            {
                int x0 = Mathf.Max(0, (int)(c.x - rx * 2)), x1 = Mathf.Min(W - 1, (int)(c.x + rx * 2));
                int y0 = Mathf.Max(0, (int)(c.y - ry * 2)), y1 = Mathf.Min(H - 1, (int)(c.y + ry * 2));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x - c.x) / rx, dy = (y - c.y) / ry, f = Mathf.Exp(-(dx * dx + dy * dy) * 2f);
                        int i = y * W + x;
                        height[i] -= depth * f;
                        ao[i] = Mathf.Min(ao[i], 1f - aoAmt * f);
                    }
            }

            // doors
            Groove(sd => new[] { Px(UZ(S.zDoorF), SOf(0.16f), sd), Px(UZ(S.zDoorF + 0.06f), SOf(0.97f), sd) });
            Groove(sd => new[] { Px(UZ(S.zDoorR), SOf(0.16f), sd), Px(UZ(S.zDoorR), SOf(0.97f), sd) });
            Groove(sd => new[] { Px(UZ(S.zDoorR), SOf(0.16f), sd), Px(UZ(S.zDoorF), SOf(0.16f), sd) });
            float rxH = 0.1f / S.L * W, ryH = 0.035f / S.secLen * H * 0.5f;
            for (int sd = -1; sd <= 1; sd += 2) Blob(Px(UZ(S.handleZ), SOf(0.8f), sd), rxH, ryH, 0.8f, 0.12f);
            // bonnet
            float uHood = UZ(S.hoodZ);
            Groove(sd => new[] { Px(uHood, S.sCrease, sd), Px(uHood, 1f, sd) });
            Groove(sd => new[] { Px(uHood, S.sCrease, sd), Px(0.955f, S.sCrease - 0.02f, sd) });
            // bumper splits ahead of the front arch and behind the rear arch
            float uFB = UZ(S.zF + S.archR + 0.06f), uRB = UZ(S.zR - S.archR - 0.06f);
            Groove(sd => new[] { Px(uFB, SOf(0.2f), sd), Px(uFB + 0.004f, SOf(0.6f), sd), Px(0.995f, SOf(0.62f), sd) });
            Groove(sd => new[] { Px(uRB, SOf(0.2f), sd), Px(uRB - 0.004f, SOf(0.6f), sd), Px(0.005f, SOf(0.62f), sd) });
            // boot lid
            Groove(sd => new[] { Px(S.bootU, S.sCrease, sd), Px(S.bootU, 1f, sd) });
            Groove(sd => new[] { Px(S.bootU, S.sCrease, sd), Px(0.03f, S.sCrease - 0.02f, sd) });
            // fuel flap (right rear quarter)
            {
                var c = Px(UZ(S.fuelZ), SOf(0.9f), 1f);
                float w = 0.17f / S.L * W, h = 0.13f / S.secLen * H * 0.5f;
                var q = new[] { c + new Vector2(-w / 2, -h / 2), c + new Vector2(w / 2, -h / 2), c + new Vector2(w / 2, h / 2), c + new Vector2(-w / 2, h / 2) };
                for (int i = 0; i < 4; i++) Seg(q[i], q[(i + 1) % 4], 1.4f, 4f, 1.4f, 0.4f);
            }
            // AO: sills and underside
            float sSill = SOf(0.12f);
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;
                float s = v < 0.5f ? v * 2f : (1f - v) * 2f;
                float f = 1f - CarShape.Smooth(0f, sSill + 0.1f, s);
                for (int x = 0; x < W; x++) { int i = y * W + x; ao[i] *= 1f - 0.4f * f; grime[i] = Mathf.Max(grime[i], 0.5f * f); }
            }
            // arch halos and grime fans behind the wheels
            var rnd = new System.Random(7);
            foreach (float zA in new[] { S.zF, S.zR })
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    for (int i = 0; i <= 24; i++)
                    {
                        float th = i / 24f * Mathf.PI;
                        float z = zA + Mathf.Cos(th) * (S.archR + 0.02f), y = B.wheelRadius + Mathf.Sin(th) * (S.archR + 0.02f);
                        float ny = S.NyAtY(S.UOf(z), y);
                        if (float.IsNaN(ny)) continue;
                        var c = Px(S.UOf(z), SOf(ny), sd);
                        int x0 = Mathf.Max(0, (int)c.x - 52), x1 = Mathf.Min(W - 1, (int)c.x + 52), y0 = Mathf.Max(0, (int)c.y - 52), y1 = Mathf.Min(H - 1, (int)c.y + 52);
                        for (int yy = y0; yy <= y1; yy++) for (int xx = x0; xx <= x1; xx++)
                            {
                                float d = Vector2.Distance(new Vector2(xx, yy), c) / 52f;
                                if (d < 1f) ao[yy * W + xx] = Mathf.Min(ao[yy * W + xx], 1f - 0.18f * (1f - d));
                            }
                    }
                    for (int i = 0; i < 260; i++)
                    {
                        float z = Mathf.Max(S.ZOf(0.08f), zA - S.archR * (0.4f + (float)rnd.NextDouble() * 1.6f)), ny = (float)rnd.NextDouble() * 0.45f;
                        var c = Px(UZ(z), SOf(ny), sd);
                        float r = 8f + (float)rnd.NextDouble() * 32f;
                        float a = Mathf.Max(0f, (1f - ny / 0.45f) * 0.5f * (1f - (zA - z) / (S.archR * 2.2f)));
                        int x0 = Mathf.Max(0, (int)(c.x - r)), x1 = Mathf.Min(W - 1, (int)(c.x + r)), y0 = Mathf.Max(0, (int)(c.y - r)), y1 = Mathf.Min(H - 1, (int)(c.y + r));
                        for (int yy = y0; yy <= y1; yy++) for (int xx = x0; xx <= x1; xx++)
                            {
                                float d = Vector2.Distance(new Vector2(xx, yy), c) / r;
                                if (d < 1f) grime[yy * W + xx] = Mathf.Min(1f, grime[yy * W + xx] + a * (1f - d));
                            }
                    }
                }
            // fine scratches (swirl marks) and dust
            for (int i = 0; i < 900; i++)
            {
                var a = new Vector2((float)rnd.NextDouble() * W, (float)rnd.NextDouble() * H);
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, len = 8f + (float)rnd.NextDouble() * 44f;
                var b = a + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * len;
                int steps = (int)len;
                for (int k = 0; k <= steps; k++)
                {
                    var p = Vector2.Lerp(a, b, k / (float)steps);
                    int x = (int)p.x, y = (int)p.y;
                    if (x >= 0 && y >= 0 && x < W && y < H) scratch[y * W + x] = Mathf.Max(scratch[y * W + x], 0.35f + 0.4f * (float)rnd.NextDouble());
                }
            }
            // pack
            var albedo = new Color[W * H]; var mask = new Color[W * H]; var normal = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float dust = TextureGen.Fbm(x / (float)W, y / (float)H, 8, 4, 131) * 0.5f + 0.5f;
                    float g = Mathf.Clamp01(grime[i] * 0.6f + CarShape.Smooth(0.55f, 0.85f, dust) * 0.08f);
                    albedo[i] = Color.Lerp(Color.white, new Color(0.6f, 0.56f, 0.5f), g * 0.55f);
                    float sm = 0.66f * (1f - 0.5f * g) * (1f - 0.15f * scratch[i]);
                    mask[i] = new Color(0.28f, ao[i], 0f, sm);
                    float hl = height[y * W + Mathf.Max(0, x - 1)], hr = height[y * W + Mathf.Min(W - 1, x + 1)];
                    float hd = height[Mathf.Max(0, y - 1) * W + x], hu = height[Mathf.Min(H - 1, y + 1) * W + x];
                    var nn = new Vector3((hl - hr) * 1.4f, (hd - hu) * 1.4f, 1f).normalized;
                    normal[i] = new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, nn.z * 0.5f + 0.5f, 1f);
                }
            return new TextureGen.Set
            {
                albedo = TextureGen.Write($"Body_{id}_Albedo", albedo, W, true, false, false),
                normal = TextureGen.Write($"Body_{id}_Normal", normal, W, false, true, false),
                mask = TextureGen.Write($"Body_{id}_Mask", mask, W, false, false, false),
            };
        }

        // ---------------------------------------------------------------- prefab
        // traffic: a lighter prefab driven by World.TrafficCar: an everyday car at its own three levels, or body LOD1/LOD2 of another
        public static GameObject Prefab(CarSpec spec, bool traffic = false)
        {
            var B = spec.body; var P = spec.physics;
            var S = new CarShape(spec);
            var M = Model.For(spec); bool own = traffic && M != null && M.Traffic; // a car modelled on its own; otherwise the shared platform shape
            var sw = System.Diagnostics.Stopwatch.StartNew(); var took = new System.Text.StringBuilder(); void Lap(string w) { took.Append($" {w} {sw.Elapsed.TotalSeconds:0.0}"); sw.Restart(); }
            var parts = M?.Build(0); if (M != null) foreach (var q in parts) q.mesh = GenAssets.SaveMesh(q.mesh, $"{spec.id}_{q.name}0");
            Mesh wheelF = null, wheelR = null; if (M != null) { wheelF = GenAssets.SaveMesh(M.Wheel(0, true), $"wheel_{spec.id}_F0"); wheelR = GenAssets.SaveMesh(M.Wheel(0, false), $"wheel_{spec.id}_R0"); }
            Lap("LOD0"); var bodyMats = BodyMaterials(spec, M != null ? BakePaint(M, parts, wheelF, wheelR) : BodyMaps(S, spec.id));
            M?.Materials(bodyMats); Lap("bake");
            Lap("LOD1+2"); var wheelMats = WheelMaterials(); M?.WheelMaterials(wheelMats); if (M?.WheelAccent != null) wheelMats = new List<Material>(wheelMats) { M.WheelAccent }.ToArray();
            var cornerMats = CornerMaterials(spec);

            var root = new GameObject(spec.displayName);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = P.mass;
            VehicleController vc = null;
            CarLights lights = null;
            BurningTires.World.TrafficCar tc = null;
            if (!traffic)
            {
                vc = root.AddComponent<VehicleController>();
                vc.spec = spec;
                root.AddComponent<CarInput>();
                lights = root.AddComponent<CarLights>();
            }
            else
            {
                tc = root.AddComponent<BurningTires.World.TrafficCar>();
                tc.wheelRadius = B.wheelRadius;
                tc.length = B.length; tc.width = B.width; tc.paints = spec.paints.Length > 0 ? spec.paints : new[] { spec.defaultColor };
                rb.isKinematic = false;
            }

            var bodyRenderers = new Renderer[3];
            BodyResult body0 = default;
            var near = new List<Renderer>(); var moving = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() }; // objects of their own at the finest level; those that move or change, at every level
            void Moving(List<Model.Part> from, int lod)
            {
                foreach (var q in from) if (Model.Moves(q.name))
                {
                    var holder = root.transform.Find(q.name); if (!holder) { holder = new GameObject(q.name).transform; holder.SetParent(root.transform, false); holder.localPosition = q.pivot; }
                    var go = new GameObject(q.name + " LOD" + lod, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(holder, false); go.GetComponent<MeshFilter>().sharedMesh = lod == 0 ? q.mesh : GenAssets.SaveMesh(q.mesh, $"{spec.id}_{q.name}{lod}"); var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = bodyMats; moving[lod].Add(mr);
                }
            }
            for (int lod = 0; lod < 3; lod++)
            {
                if (M != null && lod == 0) { Vector3 h = M.HeadLamp, t = M.TailLamp, l = new Vector3(-1, 1, 1); body0 = new BodyResult { lamps = new LampAnchors { headR = h, headL = Vector3.Scale(h, l), tailR = t, tailL = Vector3.Scale(t, l) }, exhausts = new List<Vector3>(M.Exhausts) }; if (traffic && !own) continue; }
                if (M == null && traffic && lod == 0) { body0 = BuildBody(spec, S, 1); continue; }
                var made = M == null ? null : lod == 0 ? parts : M.Build(lod); if (made != null) Moving(made, lod);
                var res = M == null ? BuildBody(spec, S, lod) : new BodyResult { mesh = made.Find(q => q.name == "Body").mesh, lamps = body0.lamps, exhausts = body0.exhausts };
                if (lod == 0) body0 = res;
                var go = new GameObject("Body LOD" + lod, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                if (M == null || lod > 0) res.mesh = GenAssets.SaveMesh(res.mesh, $"{spec.id}_Body{lod}");
                go.GetComponent<MeshFilter>().sharedMesh = res.mesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterials = bodyMats;
                bodyRenderers[lod] = mr;
            }
            // doors, lids and the sunroof of a modelled car: objects of their own at the finest level
            if (M != null && !traffic)
                foreach (var q in parts)
                {
                    if (q.name == "Body" || Model.Moves(q.name)) continue;
                    var holder = root.transform.Find(q.name.StartsWith("Door") ? "Doors" : "Panels"); if (!holder) { holder = new GameObject(q.name.StartsWith("Door") ? "Doors" : "Panels").transform; holder.SetParent(root.transform, false); }
                    var go = new GameObject(q.name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(holder, false); go.transform.localPosition = q.pivot;
                    go.GetComponent<MeshFilter>().sharedMesh = q.mesh; var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = bodyMats; near.Add(mr);
                }
            Transform Anchor(string name, Vector3 p) { var t = new GameObject(name).transform; t.SetParent(root.transform, false); t.localPosition = p; return t; }
            if (traffic)
            {
                if (!own) bodyRenderers = new[] { bodyRenderers[1], bodyRenderers[2] };
                tc.bodies = bodyRenderers;
                tc.paintIndex = PAINT; tc.headIndex = HEAD; tc.tailIndex = TAIL; tc.indicatorIndex = IND;
            }
            else
            {
                var painted = new List<Renderer>(bodyRenderers); painted.AddRange(near); foreach (var l in moving) painted.AddRange(l);
                if (moving[0].Count > 0)
                {
                    var mv = root.AddComponent<CarMovables>(); mv.popAngle = M.PopUp; var pops = new List<Transform>(); foreach (string n in new[] { "Pop_L", "Pop_R" }) if (root.transform.Find(n)) pops.Add(root.transform.Find(n)); mv.pops = pops.ToArray();
                    Renderer[] Of(string n) { var t = root.transform.Find(n); return t ? t.GetComponentsInChildren<Renderer>(true) : new Renderer[0]; } mv.topUp = Of("TopUp"); mv.topDown = Of("TopDown"); var up = new List<Transform>(); foreach (Transform t in root.transform) if (t.name.StartsWith("Rise")) up.Add(t); mv.Spoiler(up.ToArray(), M.Rise.by, M.Rise.turn, M.RiseHalf, M.AirBrake);
                    var flaps = new List<Transform>(); foreach (Transform t in root.transform) if (t.name.StartsWith("Flap")) flaps.Add(t); mv.flaps = flaps.ToArray(); mv.flapTurn = M.FlapTurn; mv.flapAt = flaps.ConvertAll(t => new Vector2(Mathf.Sign(t.localPosition.x), t.localPosition.z > 0f ? 1f : -1f)).ToArray(); mv.Pose(0f, false);
                }
                lights.bodies = painted.ToArray();
                var damage = root.AddComponent<CarDamage>();
                damage.bodies = System.Array.ConvertAll(lights.bodies, r => r.GetComponent<MeshFilter>());
                damage.paintIndex = PAINT;
                lights.headIndex = HEAD; lights.tailIndex = TAIL; lights.reverseIndex = REV; lights.indicatorIndex = IND;
                lights.headL = Anchor("Head L", body0.lamps.headL); lights.headR = Anchor("Head R", body0.lamps.headR);
                lights.tailL = Anchor("Tail L", body0.lamps.tailL); lights.tailR = Anchor("Tail R", body0.lamps.tailR);
                var ex = new List<Transform>();
                for (int i = 0; i < body0.exhausts.Count; i++) { var x = Anchor("Exhaust " + i, body0.exhausts[i]); if (M != null) x.localRotation = Quaternion.LookRotation(-M.ExhaustWay); ex.Add(x); } // flames leave along -forward
                lights.exhausts = ex.ToArray();
            }

            // colliders: lower body and cabin, low friction so walls glance off
            var slick = new PhysicsMaterial("CarBody") { dynamicFriction = 0.15f, staticFriction = 0.15f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum };
            string pmPath = GenAssets.Root + "/CarBody.physicMaterial";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
            if (existing == null) AssetDatabase.CreateAsset(slick, pmPath); else slick = existing;
            var lowerCol = root.AddComponent<BoxCollider>();
            float bottom = B.rideHeight + 0.16f, belt = B.hoodHeight;
            lowerCol.center = new Vector3(0, (bottom + belt) * 0.5f, 0);
            lowerCol.size = new Vector3(B.width * 0.96f, belt - bottom, B.length * 0.96f);
            lowerCol.sharedMaterial = slick;
            var cabinCol = root.AddComponent<BoxCollider>();
            float roofZ = -B.length * 0.5f + (B.uRR + B.uRF) * 0.5f * B.length;
            cabinCol.center = new Vector3(0, (belt + B.roofHeight) * 0.5f, roofZ);
            cabinCol.size = new Vector3(B.width * B.roofWidth, B.roofHeight - belt, (B.uWB - B.uRB) * B.length * 0.8f);
            cabinCol.sharedMaterial = slick;
            if (own)
            {
                // the cabin reaches from the first to the last point of the outline above the middle of the windows
                float middle = (belt + B.roofHeight) * 0.5f, z0 = 9f, z1 = -9f; foreach (var q in M.OutlinePoints) if (q.y > middle) { z0 = Mathf.Min(z0, q.x); z1 = Mathf.Max(z1, q.x); } cabinCol.center = new Vector3(0, middle, (z0 + z1) * 0.5f); cabinCol.size = new Vector3(B.width * 0.8f, B.roofHeight - belt, z1 - z0);
                float mid = (M.OutlinePoints[0].x + M.OutlinePoints[M.OutlinePoints.Length - 1].x) * 0.5f; lowerCol.center = new Vector3(0, lowerCol.center.y, mid); // the overhangs differ
            }

            // wheels
            string[] names = { "FL", "FR", "RL", "RR" };
            var lod0 = new List<Renderer> { bodyRenderers[0] }; var lod1 = new List<Renderer> { bodyRenderers[traffic && !own ? 0 : 1] }; var lod2 = new List<Renderer> { bodyRenderers[traffic && !own ? 1 : 2] };
            lod0.AddRange(near); if (!traffic) { lod0.AddRange(moving[0]); lod1.AddRange(moving[1]); lod2.AddRange(moving[2]); }
            var spins = new List<Transform>(); var pivots = new List<Transform>(); var filters = new List<MeshFilter>(); var second = new List<Mesh>(); bool sets = !traffic && M != null && M.SecondWheels != null; // the second wheel set
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2, leftSide = i % 2 == 0;
                float tw = front ? B.tireWidthF : B.tireWidthR;
                var w0 = M != null ? front ? wheelF : wheelR : GenAssets.SaveMeshShared(Wheel(spec, tw, 0));
                var w1 = GenAssets.SaveMeshShared(M != null ? M.Wheel(1, front) : Wheel(spec, tw, 1));
                var corner = own ? null : GenAssets.SaveMeshShared(Corner(spec, tw, front));
                float zA = B.axleShift + (front ? B.wheelbase * 0.5f : -B.wheelbase * 0.5f);
                float x = (leftSide ? -1f : 1f) * B.TrackAt(front) * 0.5f;
                var design = new Vector3(x, B.RadiusAt(front), zA);
                var mount = new GameObject("Mount " + names[i]).transform;
                mount.SetParent(root.transform, false);
                mount.localPosition = design; // springs are preloaded to hold the static load at full extension = design height
                var pivot = new GameObject("Wheel " + names[i]).transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = design;
                var spin = new GameObject("Spin").transform;
                spin.SetParent(pivot, false);
                var mirror = leftSide ? new Vector3(-1, 1, 1) : Vector3.one;
                Renderer MakeR(string name, Transform parent, Mesh mesh, Material[] mats)
                {
                    var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(parent, false);
                    go.transform.localScale = mirror;
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.GetComponent<MeshRenderer>(); r.sharedMaterials = mats;
                    return r;
                }
                spins.Add(spin); pivots.Add(pivot);
                if (own)
                {
                    lod0.Add(MakeR("Wheel LOD0", spin, w0, wheelMats)); lod1.Add(MakeR("Wheel LOD1", spin, w1, wheelMats)); lod2.Add(MakeR("Wheel LOD2", spin, GenAssets.SaveMeshShared(M.Wheel(2, front)), wheelMats)); continue;
                }
                if (traffic)
                {
                    var r1t = MakeR("Wheel", spin, w1, wheelMats);
                    lod0.Add(r1t); lod1.Add(r1t);
                    continue;
                }
                var r0 = MakeR("Wheel LOD0", spin, w0, wheelMats);
                var r1 = MakeR("Wheel LOD1", spin, w1, wheelMats);
                var rc = MakeR("Corner", pivot, corner, cornerMats);
                lod0.Add(r0); lod0.Add(rc); lod1.Add(r1);
                var r2 = M != null ? MakeR("Wheel LOD2", spin, GenAssets.SaveMeshShared(M.Wheel(2, front)), wheelMats) : r1; lod2.Add(r2);
                if (sets) { var rs = new[] { r0, r1, r2 }; for (int l = 0; l < 3; l++) { filters.Add(rs[l].GetComponent<MeshFilter>()); second.Add(GenAssets.SaveMeshShared(M.SecondWheel(l, front))); } }
                vc.wheels[i] = new VehicleController.Wheel { mount = mount, steerPivot = pivot, spin = spin, front = front };
            }
            if (sets) { var ws = root.AddComponent<CarWheelSet>(); ws.label = M.SecondWheels; ws.color = M.SecondWheelsColour; ws.filters = filters.ToArray(); ws.stock = filters.ConvertAll(f => f.sharedMesh).ToArray(); ws.second = second.ToArray(); }
            var group = root.AddComponent<LODGroup>();
            if (traffic)
            {
                tc.spins = spins.ToArray(); tc.pivots = pivots.ToArray();
                group.SetLODs(own ? new[] { new LOD(0.16f, lod0.ToArray()), new LOD(0.045f, lod1.ToArray()), new LOD(0.006f, lod2.ToArray()) } : new[] { new LOD(0.05f, lod0.ToArray()), new LOD(0.006f, lod2.ToArray()) });
            }
            else group.SetLODs(new[] { new LOD(0.22f, lod0.ToArray()), new LOD(0.06f, lod1.ToArray()), new LOD(0.008f, lod2.ToArray()) });
            group.RecalculateBounds();

            if (!traffic) AddContact(root, B);
            System.IO.Directory.CreateDirectory(GenAssets.PrefabDir);
            string path = $"{GenAssets.PrefabDir}/{(traffic ? "Traffic_" : "")}{spec.id}.prefab";
            Lap("fit"); var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Lap("save"); if (M != null) Debug.Log($"[BurningTires] car time {spec.id}{(traffic ? " traffic" : "")}:{took}");
            UnityEngine.Object.DestroyImmediate(root);
            if (traffic) return prefab;
            spec.prefab = prefab;
            EditorUtility.SetDirty(spec);
            return prefab;
        }
    }
}
