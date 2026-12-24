using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Procedural PBR textures, generated once and saved as PNG assets.
    // Every surface gets three maps: albedo (sRGB), normal, and a linear mask packed for URP Lit:
    // R = metallic, G = occlusion, A = smoothness (used as both the metallic and occlusion map).
    public static partial class TextureGen
    {
        public const string Dir = "Assets/BurningTires/Generated/Textures";

        // ---------------------------------------------------------------- noise (tileable)
        static int Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }
        static float Rand(int x, int y, int seed) => (Hash(x, y, seed) & 0xffffff) / (float)0xffffff;

        static Vector2 Grad(int x, int y, int seed)
        {
            float a = Rand(x, y, seed) * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static int Mod(int a, int p) => ((a % p) + p) % p;

        // Perlin noise in [-1,1] with period p (in lattice cells), so textures tile.
        public static float Perlin(float x, float y, int p, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float Dot(int ix, int iy) { var g = Grad(Mod(ix, p), Mod(iy, p), seed); return g.x * (fx - (ix - x0)) + g.y * (fy - (iy - y0)); }
            float u = Fade(fx), v = Fade(fy);
            return Mathf.Lerp(Mathf.Lerp(Dot(x0, y0), Dot(x0 + 1, y0), u), Mathf.Lerp(Dot(x0, y0 + 1), Dot(x0 + 1, y0 + 1), u), v) * 1.41f;
        }

        // fBm over [0,1)^2 with a base period of `freq` cells
        public static float Fbm(float u, float v, int freq, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                int f = freq << o;
                sum += Perlin(u * f, v * f, f, seed + o * 31) * amp;
                norm += amp; amp *= gain;
            }
            return sum / norm;
        }

        // Worley / cell noise: distance to the nearest feature point (tileable), for aggregate stones
        public static float Cells(float u, float v, int freq, int seed, out float id)
        {
            float x = u * freq, y = v * freq;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float best = 9f; id = 0f;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    int hx = Mod(gx, freq), hy = Mod(gy, freq);
                    float px = gx + Rand(hx, hy, seed), py = gy + Rand(hx, hy, seed + 7);
                    float d = (px - x) * (px - x) + (py - y) * (py - y);
                    if (d < best) { best = d; id = Rand(hx, hy, seed + 13); }
                }
            return Mathf.Sqrt(best);
        }

        // ---------------------------------------------------------------- map sets
        public class Maps
        {
            public int size;
            public Color[] albedo, mask;
            public float[] height;
            public Maps(int s) { size = s; albedo = new Color[s * s]; mask = new Color[s * s]; height = new float[s * s]; }
        }

        public struct Set { public Texture2D albedo, normal, mask; }

        // Fill the maps with fn(u, v, ref albedo, ref height, ref metallic, ref smoothness, ref ao).
        public delegate void Pixel(float u, float v, out Color albedo, out float height, out float metallic, out float smoothness, out float ao);

        // generated sets are cached for the rest of the generation run (many cars share them)
        static readonly System.Collections.Generic.Dictionary<string, Set> cache = new System.Collections.Generic.Dictionary<string, Set>();
        public static void ResetCache() => cache.Clear();

        // -bt-keeptex: reuse maps that are already on disk (quick rebuilds when only geometry changed)
        public static bool KeepTextures => Array.IndexOf(Environment.GetCommandLineArgs(), "-bt-keeptex") >= 0;

        // -bt-retex A,B: with -bt-keeptex, make these again all the same
        static bool Again(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-bt-retex"); return i >= 0 && i < a.Length - 1 && Array.IndexOf(a[i + 1].Split(','), name) >= 0; }

        public static Set Make(string name, int size, float normalStrength, Pixel fn, bool colour = true)
        {
            if (cache.TryGetValue(name, out var have) && have.albedo != null) return have;
            if (KeepTextures && !Again(name))
            {
                Texture2D Load(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{name}_{s}.png");
                var disk = new Set { albedo = Load("Albedo"), normal = Load("Normal"), mask = Load("Mask") };
                if (disk.albedo && disk.normal && disk.mask) { cache[name] = disk; return disk; }
            }
            var m = new Maps(size);
            // rows in parallel: the pixel functions only do arithmetic
            System.Threading.Tasks.Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    glassOut = 0f;
                    fn((x + 0.5f) / size, (y + 0.5f) / size, out var c, out var h, out var met, out var sm, out var ao);
                    int i = y * size + x;
                    m.albedo[i] = c; m.height[i] = h;
                    m.mask[i] = new Color(met, ao, glassOut, sm);
                }
            });
            var set = Save(name, m, normalStrength, colour);
            cache[name] = set;
            return set;
        }

        static Set Save(string name, Maps m, float strength, bool colour = true)
        {
            int s = m.size;
            var normal = new Color[s * s];
            System.Threading.Tasks.Parallel.For(0, s, y =>
            {
                for (int x = 0; x < s; x++)
                {
                    float hl = m.height[y * s + Mod(x - 1, s)], hr = m.height[y * s + Mod(x + 1, s)];
                    float hd = m.height[Mod(y - 1, s) * s + x], hu = m.height[Mod(y + 1, s) * s + x];
                    var nn = new Vector3((hl - hr) * strength * s / 512f, (hd - hu) * strength * s / 512f, 1f).normalized;
                    normal[y * s + x] = new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, nn.z * 0.5f + 0.5f, 1f);
                }
            });
            return new Set
            {
                albedo = Write(name + "_Albedo", m.albedo, s, colour, false),
                normal = Write(name + "_Normal", normal, s, false, true),
                mask = Write(name + "_Mask", m.mask, s, false, false),
            };
        }

        public static Texture2D Write(string name, Color[] px, int size, bool srgb, bool normalMap, bool repeat = true)
        {
            Directory.CreateDirectory(Dir);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, !srgb);
            tex.SetPixels(px);
            tex.Apply();
            string path = $"{Dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float S(float e0, float e1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));

        // ---------------------------------------------------------------- the surfaces
        // Asphalt, one tile = 4 m: aggregate stones, binder, fine pores, worn smoother patches, faint tar seams.
        public static Set Asphalt() => Make("Asphalt", 1024, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float stones = Cells(u, v, 160, 11, out float id);
            float stone = 1f - S(0.22f, 0.48f, stones);
            float pores = Mathf.Max(0f, -Fbm(u, v, 128, 2, 3)) ;
            float patch = Fbm(u, v, 3, 4, 5) * 0.5f + 0.5f;     // large-scale wear and repairs
            float stain = S(0.55f, 0.8f, Fbm(u, v, 5, 4, 9) * 0.5f + 0.5f);
            float tone = 0.13f + stone * (0.05f + id * 0.07f) + patch * 0.035f - stain * 0.035f; // worn asphalt albedo ~0.12-0.22
            c = new Color(tone, tone, tone * 1.04f);
            h = stone * 0.6f - pores * 0.8f + Fbm(u, v, 32, 3, 7) * 0.15f;
            met = 0f;
            sm = Mathf.Clamp01(0.18f + stone * 0.12f * id + patch * 0.08f + stain * 0.12f - pores * 0.3f);
            ao = Mathf.Clamp01(1f - pores * 1.4f);
        });

        // Concrete paving: 1 m slabs (4 per 2 m tile), joints, trowel marks, dirt in the joints.
        public static Set Paving() => Make("Paving", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float gx = Mathf.Abs((u * 2f) % 1f - 0.5f), gy = Mathf.Abs((v * 2f) % 1f - 0.5f);
            float joint = S(0.488f, 0.497f, Mathf.Max(gx, gy));
            int sx = Mathf.FloorToInt(u * 2f), sy = Mathf.FloorToInt(v * 2f);
            float slab = Rand(sx, sy, 21) * 0.06f;
            float n = Fbm(u, v, 24, 4, 23);
            float dirt = S(0.4f, 0.9f, Fbm(u, v, 4, 4, 29) * 0.5f + 0.5f);
            float tone = 0.42f + slab + n * 0.04f - dirt * 0.08f - joint * 0.18f;
            c = new Color(tone * 1.02f, tone, tone * 0.96f);
            h = -joint * 1.2f + n * 0.12f + Fbm(u, v, 96, 2, 31) * 0.05f;
            met = 0f;
            sm = Mathf.Clamp01(0.28f + n * 0.05f - dirt * 0.08f - joint * 0.15f);
            ao = 1f - joint * 0.5f;
        });

        // Plain weathered concrete (kerbs, pillars, roofs' parapets)
        public static Set Concrete() => Make("Concrete", 512, 2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 8, 5, 41);
            float pits = Mathf.Max(0f, -Fbm(u, v, 96, 2, 43) - 0.35f);
            float tone = 0.5f + n * 0.06f - pits * 0.3f;
            c = new Color(tone, tone * 0.99f, tone * 0.96f);
            h = n * 0.2f - pits * 2f;
            met = 0f; sm = 0.25f + n * 0.05f; ao = 1f - pits;
        });

        // Gravel roof
        public static Set Roof() => Make("RoofGravel", 512, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float g = Cells(u, v, 64, 51, out float id);
            float stone = 1f - S(0.2f, 0.5f, g);
            float tone = 0.22f + id * 0.1f * stone + Fbm(u, v, 4, 3, 53) * 0.04f;
            c = new Color(tone, tone * 0.97f, tone * 0.93f);
            h = stone; met = 0f; sm = 0.15f; ao = 0.6f + stone * 0.4f;
        });

        // One facade bay: 3 m wide x 3.2 m floor, a window with frame and sill.
        // style 0: grey render, 1: red brick, 2: dark cladding with tall glass, 3: white panels with ribbon windows
        public static Set Facade(int style) => Make("Facade4_" + style, 2048, 5f, (float u0, float v0, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            // the texture holds 4 x 4 bays; u, v are bay-local, u0, v0 texture-wide
            float u = (u0 * 4f) % 1f, v = (v0 * 4f) % 1f;
            // window rectangle in bay space
            float wx0 = style == 2 ? 0.06f : style == 3 ? 0.02f : 0.2f, wx1 = 1f - wx0;
            float wy0 = style == 2 ? 0.06f : style == 3 ? 0.4f : 0.28f, wy1 = style == 2 ? 0.94f : style == 3 ? 0.86f : 0.82f;
            float frameW = 0.02f;
            bool inWin = u > wx0 && u < wx1 && v > wy0 && v < wy1;
            bool inGlass = u > wx0 + frameW && u < wx1 - frameW && v > wy0 + frameW && v < wy1 - frameW;
            float mullion = style == 2 ? 0f : (Mathf.Abs(u - 0.5f) < 0.008f || (style == 3 && (u < 0.03f || u > 0.97f)) ? 1f : 0f);
            float wallN = Fbm(u0, v0, 32, 4, 61 + style);
            float grime = S(0.3f, 1f, (1f - v) * 0.5f + Fbm(u0, v0, 12, 3, 67) * 0.5f); // streaks under sills
            Color wall; float wallH = 0f, wallSm = 0.3f;
            if (style == 1)
            {
                // bricks 0.25 x 0.075 m -> 12 x 43 per bay
                float bx = u * 12f, by = v * 43f;
                int row = Mathf.FloorToInt(by);
                bx += (row & 1) * 0.5f;
                float mx = Mathf.Abs(bx % 1f - 0.5f), my = Mathf.Abs(by % 1f - 0.5f);
                float mortar = S(0.42f, 0.47f, Mathf.Max(mx, my * 0.85f));
                float bid = Rand(Mathf.FloorToInt(bx), row, 71);
                wall = Color.Lerp(new Color(0.36f + bid * 0.1f, 0.13f + bid * 0.04f, 0.09f), new Color(0.55f, 0.53f, 0.5f), mortar);
                wallH = -mortar * 0.8f + wallN * 0.1f; wallSm = 0.22f;
            }
            else if (style == 2)
            {
                wall = new Color(0.07f, 0.075f, 0.08f); wallSm = 0.55f; wallH = wallN * 0.05f;
            }
            else if (style == 3)
            {
                // composite panels with shadow gaps at the bay edges
                float gap = Mathf.Max(S(0.012f, 0.004f, Mathf.Min(u, 1f - u)), S(0.012f, 0.004f, Mathf.Min(v, 1f - v)));
                float t = 0.8f + wallN * 0.03f;
                wall = Color.Lerp(new Color(t, t * 0.99f, t * 0.96f), new Color(0.2f, 0.2f, 0.21f), gap);
                wallH = -gap * 0.8f + wallN * 0.05f; wallSm = 0.5f - gap * 0.3f;
            }
            else
            {
                float t = 0.62f + wallN * 0.05f;
                wall = new Color(t, t * 0.98f, t * 0.94f); wallH = wallN * 0.25f; wallSm = 0.3f;
            }
            wall *= 1f - grime * 0.25f;
            if (inGlass && mullion < 0.5f)
            {
                // tinted glass with a faint interior gradient (rooms read as depth)
                float depth = Mathf.InverseLerp(wy0, wy1, v);
                c = new Color(0.03f, 0.045f, 0.06f) * (0.8f + depth * 0.4f);
                h = -0.6f; met = 0.0f; sm = 0.94f; ao = 0.8f;
            }
            else if (inWin)
            {
                c = style == 2 ? new Color(0.12f, 0.12f, 0.13f) : new Color(0.55f, 0.56f, 0.58f); // aluminium frames
                h = -0.2f; met = 0.85f; sm = 0.55f; ao = 0.75f;
            }
            else
            {
                // sill under the window
                bool sill = style < 2 && u > wx0 - 0.02f && u < wx1 + 0.02f && v > wy0 - 0.035f && v < wy0;
                c = sill ? new Color(0.7f, 0.7f, 0.68f) : wall;
                h = sill ? 0.5f : wallH;
                met = 0f; sm = sill ? 0.35f : wallSm;
                // recess shading around the window
                float dx = Mathf.Max(wx0 - u, u - wx1, 0f), dy = Mathf.Max(wy0 - v, v - wy1, 0f);
                ao = 1f - 0.25f * Mathf.Exp(-Mathf.Max(dx, dy) * 40f);
            }
        });


        // Night windows for a facade (same 4 x 4 bays): some rooms lit in warm, neutral or cool
        // light, brighter at the ceiling, some with blinds half down; unlit glass stays black.
        public static Texture2D FacadeEmit(int style)
        {
            const int S = 512;
            var px = new Color[S * S];
            float wx0 = style == 2 ? 0.06f : style == 3 ? 0.02f : 0.2f, wx1 = 1f - wx0;
            float wy0 = style == 2 ? 0.06f : style == 3 ? 0.4f : 0.28f, wy1 = style == 2 ? 0.94f : style == 3 ? 0.86f : 0.82f;
            float frameW = 0.02f;
            float pLit = style == 0 ? 0.46f : style == 2 ? 0.42f : style == 1 ? 0.36f : 0.4f;
            Color[] warm = { new Color(1f, 0.7f, 0.4f), new Color(1f, 0.83f, 0.62f), new Color(0.98f, 0.62f, 0.32f) };
            Color[] cool = { new Color(0.8f, 0.9f, 1f), new Color(0.93f, 0.96f, 1f), new Color(1f, 0.92f, 0.78f) };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float U = (x + 0.5f) / S * 4f, V = (y + 0.5f) / S * 4f;
                    int bx = Mathf.FloorToInt(U), by = Mathf.FloorToInt(V);
                    float u = U - bx, v = V - by;
                    // the office mullion splits a bay into two rooms
                    int room = style == 2 ? 0 : (u > 0.5f ? 1 : 0);
                    bool glass = u > wx0 + frameW && u < wx1 - frameW && v > wy0 + frameW && v < wy1 - frameW && (style == 2 || Mathf.Abs(u - 0.5f) > 0.008f);
                    Color c = Color.black;
                    if (glass && Rand(bx * 2 + room, by, 401 + style) < pLit)
                    {
                        float r = Rand(bx * 2 + room, by, 409 + style);
                        bool office = style == 0 || style == 2;
                        var pal = office && r < 0.75f ? cool : warm;
                        var col = pal[Mathf.FloorToInt(Rand(bx * 2 + room, by, 419) * 3f) % 3];
                        float wv = Mathf.InverseLerp(wy0, wy1, v), wu = Mathf.InverseLerp(wx0, wx1, u);
                        float level = 0.55f + 0.45f * wv;                      // the ceiling light
                        level *= 1f - 0.35f * Mathf.Pow(Mathf.Abs(wu - 0.5f) * 2f, 3f); // darker at the sides
                        float blind = Rand(bx * 2 + room, by, 431) < 0.4f ? Rand(bx * 2 + room, by, 433) * 0.7f : 0f;
                        if (wv > 1f - blind) level *= 0.3f + 0.15f * (Mathf.Repeat(wv * 60f, 1f) < 0.5f ? 1f : 0f);
                        float bright = 0.3f + 0.6f * Rand(bx * 2 + room, by, 443) * Rand(bx * 2 + room, by, 447);
                        // a silhouette now and then (furniture, plants)
                        if (Rand(bx * 2 + room, by, 449) < 0.25f && wv < 0.35f && Mathf.Abs(wu - Rand(bx, by, 457)) < 0.18f) level *= 0.25f;
                        c = col * level * bright;
                    }
                    px[y * S + x] = new Color(c.r, c.g, c.b, 1f);
                }
            return WriteRect("FacadeEmit" + style, px, S, S, true);
        }

        // soft round sprite (stars, sparks, flames): white with a smooth alpha falloff
        public static Texture2D SoftDot()
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            return WriteRect("Fx_SoftDot", px, S, S, true, true);
        }

        // tyre smoke puff: a lumpy cloud with soft edges
        public static Texture2D SmokePuff()
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    float dx = u * 2f - 1f, dy = v * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = Fbm(u, v, 4, 4, 501);
                    float a = Mathf.Clamp01((1f - r) * 1.6f) * Mathf.Clamp01(0.35f + n * 1.1f);
                    float shade = 0.82f + n * 0.18f;
                    px[y * S + x] = new Color(shade, shade, shade, a * a);
                }
            return WriteRect("Fx_Smoke", px, S, S, true, true);
        }

        // skid mark: rubber with tread lines, fading at the edges (u across, v along)
        public static Texture2D SkidTread()
        {
            const int W = 64, H = 128;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float edge = S(0f, 0.18f, Mathf.Min(u, 1f - u));
                    float groove = Mathf.Abs(u - 0.33f) < 0.04f || Mathf.Abs(u - 0.66f) < 0.04f ? 0.45f : 1f;
                    float n = 0.75f + 0.25f * Fbm(u, v, 8, 3, 511);
                    px[y * W + x] = new Color(0.02f, 0.02f, 0.02f, 0.7f * edge * groove * n);
                }
            return WriteRect("Fx_Skid", px, W, H, true, true);
        }

        // Tyre: tread blocks across the width (u around the wheel, v across the profile)
        public static Set Tyre() => Make("Tyre", 1024, 2.2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            // v 0.4..0.6 is the tread, the shoulders run to 0.3 / 0.7, the rest is sidewall
            float t = (v - 0.5f) / 0.1f, at = Mathf.Abs(t), n = Fbm(u, v, 16, 4, 81);
            float groove = 0f, sipe = 0f;
            if (at < 1.9f)
            {
                foreach (float g in new[] { 0.26f, 0.7f }) groove = Mathf.Max(groove, 1f - S(0.035f, 0.055f, Mathf.Abs(at - g)));
                // fine cuts, slanted on the ribs and straight over the shoulder
                float slant = at < 0.7f ? t * 0.9f : Mathf.Sign(t) * 0.63f;
                float a = Mathf.Abs(Mathf.Repeat(u * 72f + slant, 1f) - 0.5f);
                sipe = (1f - S(0.03f, 0.06f, at < 0.26f ? 1f : a)) * (at > 1.7f ? 0f : 1f);
            }
            // sidewall: moulding rings and a band of raised marks
            float side = at > 2f ? 1f : 0f, d = at / 5f; // 0 centre .. 1 bead
            float ring = (1f - S(0.004f, 0.008f, Mathf.Abs(d - 0.52f))) + (1f - S(0.004f, 0.008f, Mathf.Abs(d - 0.8f)));
            float mark = side * (d > 0.58f && d < 0.72f && Mathf.Repeat(u * 4f, 1f) < 0.42f && Rand(Mathf.FloorToInt(u * 96f), Mathf.FloorToInt(d * 30f), 83) > 0.45f ? 1f : 0f);
            float cut = Mathf.Max(groove, sipe * 0.7f);
            c = new Color(0.036f, 0.036f, 0.038f) * (1f + n * 0.25f + mark * 0.35f) * (1f - cut * 0.5f);
            h = -cut + ring * 0.35f * side + mark * 0.3f + n * 0.05f;
            met = 0f; sm = Mathf.Clamp01((side > 0 ? 0.4f : 0.26f) + n * 0.05f - cut * 0.15f); ao = 1f - cut * 0.65f;
        });

        // Brushed metal (rims, trims): fine anisotropic streaks in roughness
        public static Set BrushedMetal() => Make("BrushedMetal", 512, 0.6f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float streak = Fbm(u * 0.05f, v, 64, 3, 91);
            float n = Fbm(u, v, 8, 3, 93);
            float t = 0.72f + streak * 0.05f;
            c = new Color(t, t, t * 1.01f);
            h = streak * 0.3f; met = 1f; sm = 0.68f + streak * 0.08f + n * 0.04f; ao = 1f;
        });

        // Body micro-detail: very low-contrast orange peel and dust, tiles every 2 m
        public static Set PaintDetail() => Make("PaintDetail", 512, 0.25f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float peel = Fbm(u, v, 64, 2, 101);
            float dust = S(0.55f, 0.95f, Fbm(u, v, 4, 4, 103) * 0.5f + 0.5f);
            c = Color.white;
            h = peel; met = 0f; sm = 1f - dust * 0.25f; ao = 1f;
        });

        // Grille mesh: hexagonal honeycomb, dark holes, satin plastic ribs (tiles every ~12 cm)
        public static Set Grille() => Make("GrilleHoney", 512, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            // pointy hex grid, tileable: 8 cells across, 5 row pairs down
            var p = new Vector2(u * 8f, v * 5f * 1.7320508f);
            var sz = new Vector2(1f, 1.7320508f);
            Vector2 M(Vector2 q) => new Vector2(q.x - sz.x * Mathf.Floor(q.x / sz.x), q.y - sz.y * Mathf.Floor(q.y / sz.y)) - sz * 0.5f;
            Vector2 ga = M(p), gb = M(p - sz * 0.5f);
            var g = ga.sqrMagnitude < gb.sqrMagnitude ? ga : gb;
            g = new Vector2(Mathf.Abs(g.x), Mathf.Abs(g.y));
            float hd = Mathf.Max(g.x * 0.5f + g.y * 0.8660254f, g.x); // 0 centre .. 0.5 edge
            float hole = 1f - S(0.36f, 0.41f, hd);
            c = Color.Lerp(new Color(0.06f, 0.06f, 0.065f), new Color(0.005f, 0.005f, 0.006f), hole);
            h = 1f - hole; met = 0f; sm = Mathf.Lerp(0.55f, 0.1f, hole); ao = Mathf.Lerp(1f, 0.2f, hole);
        });

        // Lamp reflector: fluted optics and a chrome bowl, read through the lens
        public static Set Lamp() => Make("LampReflector", 256, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float flute = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 24f));
            float bowl = 1f - Mathf.Clamp01(Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f) + Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 2f));
            float edge = S(0.0f, 0.06f, Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)));
            float t = 0.7f + 0.3f * flute;
            c = new Color(t, t, t);
            h = flute * 0.3f + bowl * 0.5f; met = 0.6f; sm = 0.82f + flute * 0.1f; ao = Mathf.Lerp(0.5f, 1f, edge);
        });

        // Moulded lamp glass of older cars: upright ribs crossed by a few level ones
        public static Set LampRibs() => Make("LampRibs", 256, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float rib = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 12f)), row = 1f - S(0f, 0.03f, Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f));
            float t = 0.72f + 0.28f * rib - row * 0.12f; c = new Color(t, t, t); h = rib * 0.55f - row * 0.35f; met = 1f; sm = 0.96f; ao = 1f;
        });

        // Where an older lamp shines. Reflector: bright round the bulb (u = 0.5), the bulb itself in the
        // top strip. Coloured: an even glow behind the ribs, dim enough to keep its colour.
        public static Texture2D LampGlow(bool reflector)
        {
            const int N = 128; var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N, d = (u - 0.5f) / 0.3f, e = (v - 0.42f) / 0.42f, g = reflector ? v > 0.9f ? 1f : 0.10f + 0.5f * Mathf.Exp(-(d * d + e * e)) : 0.07f + 0.07f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 12f));
                    px[y * N + x] = new Color(g, g, g, 1f);
                }
            return Write(reflector ? "LampGlowReflector" : "LampGlowRibs", px, N, true, false);
        }

        // Headlamp cluster seen through the lens: a dark chrome bowl, two projector modules
        // (bright ring, dark glass) and a daytime-running strip along the top edge.
        static float Proj(float u, float v, float cu, out float ring)
        {
            float dx = (u - cu) / 0.13f, dy = (v - 0.45f) / 0.36f, d = Mathf.Sqrt(dx * dx + dy * dy);
            ring = S(0.62f, 0.7f, d) * (1f - S(0.95f, 1.02f, d));
            return 1f - S(0.6f, 0.66f, d);
        }

        public static Set HeadLamp() => Make("HeadLamp", 512, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float l1 = Proj(u, v, 0.3f, out float r1), l2 = Proj(u, v, 0.66f, out float r2);
            float lensIn = Mathf.Max(l1, l2), ring = Mathf.Max(r1, r2);
            float drl = S(0.8f, 0.83f, v) * (1f - S(0.95f, 0.98f, v)) * S(0.03f, 0.06f, u) * (1f - S(0.94f, 0.97f, u));
            float flute = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 40f)) * 0.15f;
            c = new Color(0.5f, 0.51f, 0.53f) * (1f + flute);
            c = Color.Lerp(c, new Color(0.85f, 0.86f, 0.88f), ring);
            c = Color.Lerp(c, new Color(0.04f, 0.045f, 0.05f), lensIn);
            c = Color.Lerp(c, new Color(0.92f, 0.93f, 0.95f), drl);
            h = ring * 0.6f - lensIn * 0.3f + drl * 0.4f;
            met = Mathf.Lerp(0.6f, 0.1f, drl); sm = Mathf.Lerp(0.82f, 0.95f, Mathf.Max(lensIn, ring)); ao = 1f - 0.4f * S(0.4f, 0f, Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)) * 4f);
        });

        // Tail lamp: red diffuser with horizontal LED bars and a dark surround
        public static Set TailLamp() => Make("TailLamp", 512, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float bar = S(0.25f, 0.4f, Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3f)));
            float edge = S(0f, 0.05f, Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)));
            float optic = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 60f)) * 0.2f;
            c = Color.Lerp(new Color(0.1f, 0.006f, 0.008f), new Color(0.55f, 0.03f, 0.03f), bar * edge) * (1f + optic);
            h = bar * 0.4f + optic; met = 0.1f; sm = 0.9f; ao = Mathf.Lerp(0.6f, 1f, edge);
        });

        // Emission masks matching HeadLamp / TailLamp (sRGB, used as _EmissionMap)
        public static Texture2D LampEmission(bool head)
        {
            string name = head ? "HeadLamp_Emission" : "TailLamp_Emission";
            const int N = 256;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N, e;
                    if (head)
                    {
                        float l1 = Proj(u, v, 0.3f, out _), l2 = Proj(u, v, 0.66f, out _);
                        float drl = S(0.8f, 0.83f, v) * (1f - S(0.95f, 0.98f, v)) * S(0.03f, 0.06f, u) * (1f - S(0.94f, 0.97f, u));
                        e = Mathf.Max(Mathf.Max(l1, l2), drl * 0.9f) + 0.03f;
                    }
                    else
                    {
                        float bar = S(0.25f, 0.4f, Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3f)));
                        float edge = S(0f, 0.05f, Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)));
                        e = (0.25f + 0.75f * bar) * edge;
                    }
                    px[y * N + x] = new Color(e, e, e, 1f);
                }
            return Write(name, px, N, true, false, false);
        }

        // Number plate: white reflective with a dark border and abstract embossed glyph blocks
        public static Set Plate() => Make("Plate", 256, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float border = (u < 0.03f || u > 0.97f || v < 0.08f || v > 0.92f) ? 1f : 0f;
            float gx = (u - 0.08f) / 0.84f * 7f, gy = (v - 0.22f) / 0.56f;
            float glyph = 0f;
            if (gx > 0 && gx < 7 && gy > 0 && gy < 1)
            {
                int gi = Mathf.FloorToInt(gx);
                float fx = gx - gi;
                int seg = Mathf.FloorToInt(gy * 5f);
                bool on = ((Hash(gi, seg, 501) & 3) != 0) && fx > 0.15f && fx < 0.8f && (fx < 0.32f || fx > 0.63f || seg % 2 == 0);
                if (gi == 3) on = gy > 0.45f && gy < 0.55f && fx > 0.25f && fx < 0.7f;
                glyph = on ? 1f : 0f;
            }
            float ink = Mathf.Max(border, glyph);
            c = Color.Lerp(new Color(0.86f, 0.86f, 0.82f), new Color(0.03f, 0.03f, 0.035f), ink);
            h = glyph; met = 0f; sm = Mathf.Lerp(0.55f, 0.35f, ink); ao = 1f;
        });

        // Seat fabric: fine weave with a quilted stitch every few centimetres
        public static Set Fabric() => Make("Fabric", 256, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float weave = Mathf.Sin(u * Mathf.PI * 96f) * Mathf.Sin(v * Mathf.PI * 96f) * 0.5f + 0.5f;
            float stitch = 1f - S(0.0f, 0.04f, Mathf.Abs((v * 6f) % 1f - 0.5f) - 0.44f);
            float n = Fbm(u, v, 8, 3, 141);
            c = new Color(1f, 1f, 1f) * (0.85f + weave * 0.15f + n * 0.05f);
            h = weave * 0.3f - stitch * 0.6f; met = 0f; sm = 0.25f + weave * 0.08f; ao = 1f - stitch * 0.35f;
        });

        // Tartan seat cloth: a dark ground with light and red threads both ways, woven in a twill
        public static Set Tartan() => Make("Tartan", 512, 2.2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            const int T = 128; int x = Mathf.FloorToInt(u * T), y = Mathf.FloorToInt(v * T);
            Color Thread(int i) { i %= 64; if (i >= 30 && i < 34) return new Color(0.50f, 0.03f, 0.03f); if (i >= 8 && i < 14 || i >= 50 && i < 56) return new Color(0.46f, 0.46f, 0.45f); if (i >= 20 && i < 22 || i >= 42 && i < 44) return new Color(0.62f, 0.62f, 0.60f); return new Color(0.035f, 0.035f, 0.038f); }
            bool warp = ((x + y) & 3) < 2; float fx = Mathf.Repeat(u * T, 1f) - 0.5f, fy = Mathf.Repeat(v * T, 1f) - 0.5f, d = warp ? fx : fy, n = Fbm(u, v, 8, 3, 143);
            c = Thread(warp ? x : y) * (0.92f + n * 0.12f); c.a = 1f; h = 1f - d * d * 3f; met = 0f; sm = 0.2f; ao = 0.75f + 0.25f * (1f - Mathf.Abs(d) * 2f);
        });

        // the same noises spread over 0..1
        static float Fb(float u, float v, int freq, int octaves, int seed) => Mathf.Clamp01(Fbm(u, v, freq, octaves, seed) * 0.75f + 0.5f);
        static float Pn(float u, float v, int freq, int seed) => Mathf.Clamp01(Perlin(u * freq, v * freq, freq, seed) * 0.5f + 0.5f);

        // Large-scale wear for the ground. R: blotches, G: patches (even spread, for thresholds), B: cracks, A: grain
        public static Set WearNoise() => Make("WearNoise", 1024, 1f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float r = Mathf.Clamp01((Fb(u, v, 4, 5, 331) - 0.5f) * 1.7f + 0.5f), g = Mathf.Clamp01((Fb(u + 0.02f * Fb(u, v, 16, 2, 335), v, 6, 3, 332) - 0.5f) * 1.7f + 0.5f); float wx = (Fb(u, v, 12, 3, 333) - 0.5f) * 0.05f, wy = (Fb(u, v, 12, 3, 334) - 0.5f) * 0.05f;
            float a1 = Mathf.Abs(Fb(u + wx, v + wy, 7, 2, 336) - 0.5f), a2 = Mathf.Abs(Fb(u - wy, v + wx, 13, 2, 337) - 0.5f); float crack = Mathf.Max(S(0.0045f, 0.0015f, a1), 0.7f * S(0.005f, 0.0015f, a2)); c = new Color(r, g, crack, Mathf.Clamp01((Fb(u, v, 48, 3, 338) - 0.5f) * 1.8f + 0.5f)); h = 0; met = 0; sm = 0; ao = 1;
        }, false);

        // Clouds for the sky: R billows, G fine detail
        public static Set Clouds() => Make("Clouds", 1024, 1f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float wx = (Fb(u, v, 5, 4, 351) - 0.5f) * 0.09f, wy = (Fb(u, v, 5, 4, 352) - 0.5f) * 0.09f, b = 0f, a = 0.55f, t = 0f; int f = 5; for (int i = 0; i < 6; i++) { b += (1f - Mathf.Abs(Pn(u + wx, v + wy, f, 353 + i) * 2f - 1f)) * a; t += a; a *= 0.52f; f *= 2; } b /= t; float low = Fb(u, v, 3, 2, 361);
            float r = Mathf.Clamp01((b * 0.55f + low * 0.45f - 0.36f) * 2.3f), g = Mathf.Clamp01((Fb(u, v, 10, 5, 362) - 0.5f) * 1.8f + 0.5f); c = new Color(r, g, 0); h = 0; met = 0; sm = 0; ao = 1;
        }, false);

        public static Texture2D RainDrop()
        {
            const int S = 32; var px = new Color[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = Mathf.Abs((x + 0.5f) / S * 2f - 1f), v = (y + 0.5f) / S; px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(1f - dx * dx * 1.1f) * Mathf.Sin(v * Mathf.PI)); } return Write("RainDrop", px, S, true, false, false);
        }
        public static Texture2D RainRing()
        {
            const int S = 64; var px = new Color[S * S]; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy); px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.14f) * 0.8f + Mathf.Clamp01(1f - r / 0.25f) * 0.6f); } return Write("RainRing", px, S, true, false, false);
        }

        // Clothes on people. R: folds (light on the ridges), G: threads, B: wear; the height is the folds
        public static Set Cloth() => Make("Cloth", 512, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float wx = Fb(u, v, 3, 3, 311) * 0.22f, wy = Fb(u, v, 3, 3, 312) * 0.22f; float a = Fb(u + wx, v * 1f + wy, 5, 3, 313), b = Fb(u + wy, v + wx, 9, 2, 314); float ridge = 1f - Mathf.Abs(a * 2f - 1f) * 2.2f, fine = 1f - Mathf.Abs(b * 2f - 1f) * 2f;
            float f = Mathf.Clamp01(0.35f + 0.5f * Mathf.Max(0f, ridge) + 0.2f * Mathf.Max(0f, fine)); float th = 0.5f + 0.25f * Mathf.Sin(u * Mathf.PI * 2f * 64f) + 0.25f * Mathf.Sin(v * Mathf.PI * 2f * 64f), n = Fb(u, v, 24, 3, 315); c = new Color(f, Mathf.Clamp01(th * 0.6f + n * 0.4f), n); h = f * 0.62f + th * 0.004f; met = 0; sm = 0.2f; ao = 1f;
        }, false);

        // The face, unrolled around the head (u: 0.5 in front, v: 13 cm below to 13 cm above the eyes).
        // R: shade, G: lips and cheeks, B: brows, lashes; mask R: where a beard grows
        public static Set FaceMap() => Make("PersonFace", 1024, 2.2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float lon = (u - 0.5f) * Mathf.PI * 2f, Y = v * 0.26f - 0.13f, X = Mathf.Abs(Mathf.Sin(lon)) * 0.0765f; bool front = Mathf.Abs(lon) < Mathf.PI * 0.5f; float Ga(float d, float s) => Mathf.Exp(-d * d / (s * s));
            float n = Fb(u, v, 40, 3, 321), blot = Fb(u, v, 7, 3, 322), pore = Pn(u, v, 190, 323); float shade = 0.72f + 0.12f * (blot - 0.5f) + 0.08f * (n - 0.5f), lips = 0f, brow = 0f, beard = 0f; h = 0.5f + pore * 0.05f + n * 0.05f;
            if (front)
            {
                // lips: an upper bow and a fuller lower lip
                float w = Mathf.Clamp01(1f - X / 0.0255f), up = -0.0665f + 0.0085f * Mathf.Pow(w, 0.55f) - 0.0022f * Ga(X, 0.004f), lo = -0.0665f - 0.0098f * Mathf.Pow(w, 0.6f); lips = w > 0f ? S(-0.0008f, 0.0012f, Mathf.Min(up - Y, Y - lo)) : 0f; float line = Ga(Y + 0.0665f + 0.0009f * Ga(X, 0.005f), 0.0011f) * S(0f, 0.12f, w); shade -= 0.42f * line; h += 0.12f * lips - 0.35f * line + lips * 0.05f * Mathf.Sin(lon * 260f);
                // brows and the dark line of the lashes round the eye
                float bx = (X - 0.031f) / 0.019f, by = 0.0225f + 0.0035f * (1f - bx * bx) - 0.001f * bx; float hairs = 0.65f + 0.35f * Mathf.Sin((X * 1500f + Y * 900f) * 1.1f + n * 6f); brow = Mathf.Abs(bx) < 1.1f ? Mathf.Clamp01(1.25f - Mathf.Abs(Y - by) / (0.0038f * (1.15f - 0.45f * Mathf.Max(0f, bx)))) * S(1.1f, 0.75f, Mathf.Abs(bx)) * hairs : 0f;
                float ex = (X - 0.031f) / 0.0155f, ey = (Y + 0.001f) / 0.0068f, er = Mathf.Sqrt(ex * ex + ey * ey); brow = Mathf.Max(brow, S(1.12f, 0.9f, er) * 0.9f); shade -= 0.12f * Ga(er - 1.35f, 0.4f) + 0.05f * Ga(X - 0.028f, 0.014f) * Ga(Y + 0.017f, 0.007f); h -= 0.25f * Ga(er - 1.5f, 0.12f) * (Y > 0 ? 1f : 0.35f);
                // nostrils, the folds beside the nose, warmth on cheeks and nose
                shade -= 0.5f * Ga(X - 0.0085f, 0.0042f) * Ga(Y + 0.0425f, 0.0032f) + 0.09f * Ga(X - 0.02f - (-0.036f - Y) * 0.45f, 0.0035f) * S(-0.07f, -0.05f, Y) * S(-0.03f, -0.04f, Y); lips = Mathf.Max(lips * 0.85f, 0.2f * Ga(X - 0.044f, 0.018f) * Ga(Y + 0.03f, 0.018f) + 0.16f * Ga(X, 0.013f) * Ga(Y + 0.032f, 0.013f));
                beard = Mathf.Max(S(0.03f, 0.05f, X + (-0.05f - Y) * 0.55f) * S(-0.01f, -0.045f, Y), Mathf.Max(S(-0.074f, -0.084f, Y), Ga(Y + 0.053f, 0.005f) * S(0.031f, 0.026f, X))) * (1f - lips) * S(0.0f, -0.03f, Y);
            }
            else beard = S(-0.04f, -0.07f, Y) * S(2.1f, 1.75f, Mathf.Abs(lon));
            beard *= 0.55f + 0.45f * Pn(u, v, 256, 324); h += beard * 0.1f * pore; c = new Color(Mathf.Clamp01(shade), Mathf.Clamp01(lips), Mathf.Clamp01(brow)); met = Mathf.Clamp01(beard); sm = 0.4f; ao = 1f;
        }, false);

        // Carbon fibre: 2x2 twill, tows alternating direction
        public static Set Carbon() => Make("Carbon", 256, 2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            const float N = 16f;
            int ix = Mathf.FloorToInt(u * N), iy = Mathf.FloorToInt(v * N);
            bool dir = ((ix + iy / 2 * 2 + (iy % 2 == 0 ? 0 : 1)) / 2 % 2) == 0;
            float fx = u * N % 1f, fy = v * N % 1f;
            float tow = dir ? Mathf.Sin(fx * Mathf.PI) : Mathf.Sin(fy * Mathf.PI);
            float sheen = dir ? 0.06f : 0.035f;
            c = new Color(sheen, sheen, sheen * 1.08f) * (0.8f + tow * 0.4f);
            h = tow * 0.5f; met = 0.2f; sm = 0.6f + tow * 0.15f; ao = 0.9f + tow * 0.1f;
        });

        // Jersey barrier concrete: board-formed, a grime band at the base, a red/white reflective strip
        public static Set Barrier() => Make("Barrier", 512, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 8, 5, 141) * 0.4f + Fbm(u, v * 0.25f, 32, 4, 145) * 0.6f;
            float board = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 6f)) * 0.04f;
            float grime = S(0.35f, 0f, v) * (0.7f + Fbm(u, v, 16, 3, 143) * 0.3f);
            float tone = 0.6f + n * 0.05f - grime * 0.3f - board;
            c = new Color(tone, tone * 0.985f, tone * 0.95f);
            h = n * 0.25f - board * 2f; met = 0f; sm = 0.22f + n * 0.05f; ao = 1f - grime * 0.3f;
            if (v > 0.78f && v < 0.86f)
            {
                bool red = Mathf.Repeat(u * 4f - v * 2f, 1f) < 0.5f;
                c = red ? new Color(0.62f, 0.05f, 0.04f) : new Color(0.85f, 0.85f, 0.82f);
                sm = 0.6f; h = 0.3f;
            }
        });

        // Painted structural steel with rivet rows and weathering
        public static Set Steel() => Make("Steel", 512, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 6, 4, 151);
            float rx = Mathf.Repeat(u * 16f, 1f) - 0.5f, ry = Mathf.Repeat(v * 4f, 1f) - 0.5f;
            float rivet = Mathf.Max(0f, 1f - Mathf.Sqrt(rx * rx + ry * ry * 16f) * 6f) * (Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f) < 0.1f ? 1f : 0f);
            float plate = S(0.48f, 0.5f, Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f));
            float rust = S(0.55f, 0.8f, Fbm(u, v, 8, 4, 153) * 0.5f + 0.5f) * 0.5f;
            c = Color.Lerp(new Color(0.16f, 0.24f, 0.3f) * (0.95f + n * 0.1f), new Color(0.3f, 0.16f, 0.08f), rust);
            h = rivet * 0.8f - plate * 0.4f + n * 0.05f; met = 0.3f; sm = 0.45f - rust * 0.3f; ao = 1f - plate * 0.3f;
        });

        // Close-cut park lawn (one tile = 6 m)
        public static Set Lawn() => Make("Lawn", 1024, 3f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 6, 5, 161) * 0.5f + 0.5f;
            float blades = Fbm(u, v, 256, 2, 163);
            float clover = S(0.62f, 0.75f, Fbm(u, v, 24, 3, 165) * 0.5f + 0.5f);
            c = new Color(0.1f + n * 0.05f, 0.2f + n * 0.06f, 0.06f) * (1f + blades * 0.35f);
            c = Color.Lerp(c, new Color(0.08f, 0.22f, 0.07f), clover * 0.5f);
            h = blades * 0.5f + clover * 0.3f; met = 0f; sm = 0.18f + blades * 0.05f; ao = 0.85f + blades * 0.15f;
            c = new Color(c.r * 2.1f, c.g * 1.65f, c.b * 2.4f); // as bright as the real thing in sunlight
        });

        // Tree bark: vertical furrows (u around, v up)
        public static Set Bark() => Make("Bark", 512, 6f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float f = Cells(u * 1f, v * 0.25f, 16, 171, out float id);
            float furrow = S(0.05f, 0.25f, f);
            float n = Fbm(u, v, 32, 3, 173);
            float moss = S(0.55f, 0.8f, Fbm(u, v, 4, 3, 175) * 0.5f + 0.5f) * (1f - furrow);
            c = Color.Lerp(new Color(0.16f, 0.12f, 0.09f) * (0.6f + furrow * 0.5f + n * 0.1f), new Color(0.18f, 0.22f, 0.08f), moss * 0.6f);
            h = furrow + n * 0.2f; met = 0f; sm = 0.15f; ao = 0.55f + furrow * 0.45f;
        });

        // Foliage clumps: overlapping leaves in the normal map, light and dark leaves in the albedo
        public static Set Leaves() => Make("Leaves", 1024, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float cell = Cells(u, v, 40, 181, out float id);
            float leaf = 1f - S(0.15f, 0.55f, cell);
            float clump = Fbm(u, v, 6, 4, 183) * 0.5f + 0.5f;
            float tone = 0.65f + id * 0.5f;
            c = new Color(0.15f, 0.29f, 0.07f) * tone * (0.7f + clump * 0.6f);
            c = Color.Lerp(c, new Color(0.3f, 0.36f, 0.1f), S(0.8f, 1f, id) * 0.5f);
            h = leaf * 0.8f + clump * 0.6f; met = 0f; sm = 0.35f + leaf * 0.2f; ao = 0.6f + leaf * 0.25f + clump * 0.15f;
        });

        // River ripples (normal map only; one tile = 12 m)
        public static Set Ripples() => Make("Ripples", 512, 1.5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            h = 0f;
            for (int k = 0; k < 9; k++)
            {
                float fx = Mathf.Round((Rand(k, 0, 191) - 0.5f) * 12f), fy = Mathf.Round(1f + Rand(k, 1, 191) * 10f);
                h += (0.4f + Rand(k, 2, 191)) * Mathf.Sin((u * fx + v * fy) * Mathf.PI * 2f + Rand(k, 3, 191) * 6.28f) * 0.15f;
            }
            h += Fbm(u, v, 16, 3, 193) * 0.15f;
            c = new Color(0.02f, 0.05f, 0.06f); met = 0f; sm = 0.96f; ao = 1f;
        });

        // ---------------------------------------------------------------- text (5 x 7 pixel font, upscaled smoothly)
        static readonly System.Collections.Generic.Dictionary<char, string> Font = new System.Collections.Generic.Dictionary<char, string>
        {
            ['A'] = "01110100011000111111100011000110001", ['B'] = "11110100011000111110100011000111110", ['C'] = "01110100011000010000100001000101110",
            ['D'] = "11110100011000110001100011000111110", ['E'] = "11111100001000011110100001000011111", ['F'] = "11111100001000011110100001000010000",
            ['G'] = "01110100011000010111100011000101111", ['H'] = "10001100011000111111100011000110001", ['I'] = "01110001000010000100001000010001110",
            ['J'] = "00111000100001000010000101001001100", ['K'] = "10001100101010011000101001001010001", ['L'] = "10000100001000010000100001000011111",
            ['M'] = "10001110111010110101100011000110001", ['N'] = "10001100011100110101100111000110001", ['O'] = "01110100011000110001100011000101110",
            ['P'] = "11110100011000111110100001000010000", ['Q'] = "01110100011000110001101011001001101", ['R'] = "11110100011000111110101001001010001",
            ['S'] = "01111100001000001110000010000111110", ['T'] = "11111001000010000100001000010000100", ['U'] = "10001100011000110001100011000101110",
            ['V'] = "10001100011000110001100010101000100", ['W'] = "10001100011000110101101011010101010", ['X'] = "10001100010101000100010101000110001",
            ['Y'] = "10001100010101000100001000010000100", ['Z'] = "11111000010001000100010001000011111",
            ['0'] = "01110100011001110101110011000101110", ['1'] = "00100011000010000100001000010001110", ['2'] = "01110100010000100010001000100011111",
            ['3'] = "11111000100010000010000011000101110", ['4'] = "00010001100101010010111110001000010", ['5'] = "11111100001111000001000011000101110",
            ['6'] = "00110010001000011110100011000101110", ['7'] = "11111000010001000100010000100001000", ['8'] = "01110100011000101110100011000101110",
            ['9'] = "01110100011000101111000010001001100", ['$'] = "00100011111010001110001011111000100", ['-'] = "00000000000000011111000000000000000",
            ['.'] = "00000000000000000000000000110001100", ['\''] = "00100001000100000000000000000000000", ['&'] = "01100100101010001000101011001001101",
            ['/'] = "00001000010001000100010001000010000", [' '] = "00000000000000000000000000000000000",
        };

        // Coverage of a string drawn into a w x h canvas (1 inside a glyph); glyphs scaled to fit the height.
        public static float[] TextMask(string text, int w, int h, float margin = 0.12f)
        {
            text = text.ToUpperInvariant();
            var mask = new float[w * h];
            int n = Mathf.Max(1, text.Length);
            float gh = h * (1f - margin * 2f);
            float gw = gh * 5f / 7f, adv = gw * 1.25f;
            if (adv * n > w * (1f - margin)) { adv = w * (1f - margin) / n; gw = adv / 1.25f; gh = gw * 7f / 5f; }
            float x0 = (w - adv * n + (adv - gw)) * 0.5f, y0 = (h - gh) * 0.5f;
            float cell = gw / 5f;
            for (int k = 0; k < text.Length; k++)
            {
                if (!Font.TryGetValue(text[k], out var g)) continue;
                float gx = x0 + k * adv;
                for (int py = Mathf.Max(0, (int)y0 - 2); py < Mathf.Min(h, (int)(y0 + gh) + 2); py++)
                    for (int px = Mathf.Max(0, (int)gx - 2); px < Mathf.Min(w, (int)(gx + gw) + 2); px++)
                    {
                        // distance to the nearest lit cell, rounded cells
                        float fx = (px + 0.5f - gx) / cell, fy = (y0 + gh - (py + 0.5f)) / cell;
                        float best = 9f;
                        int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy);
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int ix = cx + dx, iy = cy + dy;
                                if (ix < 0 || ix > 4 || iy < 0 || iy > 6 || g[iy * 5 + ix] != '1') continue;
                                float qx = Mathf.Clamp(fx, ix + 0.08f, ix + 0.92f), qy = Mathf.Clamp(fy, iy + 0.08f, iy + 0.92f);
                                best = Mathf.Min(best, Mathf.Sqrt((fx - qx) * (fx - qx) + (fy - qy) * (fy - qy)));
                            }
                        float cov = Mathf.Clamp01((0.5f - best) * cell * 0.5f + 0.5f);
                        int i = py * w + px;
                        mask[i] = Mathf.Max(mask[i], cov);
                    }
            }
            return mask;
        }

        // A lit sign: title and subtitle on a dark gradient with coloured bars (albedo doubles as emission)
        public static Texture2D Sign(string name, string title, string sub, Color accent)
        {
            const int W = 1024, H = 256;
            var px = new Color[W * H];
            var t = Lettering(title.ToUpperInvariant(), W, 150, 0.12f, true);
            var b = Lettering(sub, W, 64, 0.14f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float g = Mathf.Lerp(0.02f, 0.08f, y / (float)H);
                    var c = new Color(g, g, g * 1.1f);
                    if (y < 14 || y >= H - 14) c = accent;
                    if (y >= 86 && y < 236) c = Color.Lerp(c, Color.white, t[(y - 86) * W + x]);
                    if (y >= 20 && y < 84) c = Color.Lerp(c, accent, b[(y - 20) * W + x]);
                    px[y * W + x] = c;
                }
            return WriteRect(name, px, W, H, true);
        }

        // Round icon (letter or chequered flag) for map markers; alpha = coverage
        public static Texture2D Icon(string name, string letter, Color ring)
        {
            const int S = 256;
            var px = new Color[S * S];
            var m = letter == null ? null : Lettering(letter, S, S, 0.24f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S - 0.5f, dy = (y + 0.5f) / S - 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float disc = Mathf.Clamp01((0.92f - d) * 60f);
                    float rim = Mathf.Clamp01((0.92f - d) * 60f) * Mathf.Clamp01((d - 0.8f) * 60f);
                    Color c = new Color(0f, 0f, 0f, disc * 0.55f);
                    c = Color.Lerp(c, new Color(ring.r, ring.g, ring.b, 1f), rim);
                    float ink;
                    if (m != null) ink = m[y * S + x];
                    else
                    {
                        // chequered flag
                        float fx = (x / (float)S - 0.27f) / 0.47f, fy = (y / (float)S - 0.3f) / 0.36f;
                        bool inFlag = fx >= 0 && fx < 1 && fy >= 0 && fy < 1;
                        bool pole = x / (float)S > 0.22f && x / (float)S < 0.255f && y / (float)S > 0.2f && y / (float)S < 0.72f;
                        ink = inFlag ? ((Mathf.FloorToInt(fx * 6) + Mathf.FloorToInt(fy * 4)) % 2 == 0 ? 1f : 0.08f) : pole ? 0.85f : 0f;
                        if (inFlag && ink < 0.5f) { c = Color.Lerp(c, new Color(0.05f, 0.05f, 0.05f, 1f), 1f); continue; }
                    }
                    c = Color.Lerp(c, Color.white, ink * disc);
                    px[y * S + x] = c;
                }
            return WriteRect(name, px, S, S, true, true);
        }

        public static Texture2D WriteRect(string name, Color[] px, int w, int h, bool srgb, bool alpha = false, bool always = false)
        {
            if (KeepTextures && !always) { var disk = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{name}.png"); if (disk) return disk; }
            Directory.CreateDirectory(Dir);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
            tex.SetPixels(px);
            tex.Apply();
            string path = $"{Dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.alphaIsTransparency = alpha;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Weathered rock for the hill slopes (one tile = 14 m): strata, cracks, lichen
        public static Set Rock() => Make("Rock", 1024, 6f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float strata = Fbm(u * 0.5f, v * 3f, 8, 4, 191) * 0.5f + 0.5f;
            float crack = S(0.0f, 0.12f, Cells(u, v, 10, 193, out float id));
            float grain = Fbm(u, v, 96, 3, 195);
            float lichen = S(0.6f, 0.78f, Fbm(u, v, 12, 3, 197) * 0.5f + 0.5f);
            c = new Color(0.36f, 0.34f, 0.31f) * (0.75f + strata * 0.4f + grain * 0.08f + id * 0.12f);
            c = Color.Lerp(c, new Color(0.38f, 0.4f, 0.22f), lichen * 0.45f);
            h = strata * 0.6f + crack * 0.5f + grain * 0.15f; met = 0f; sm = 0.22f + (1 - crack) * 0.05f - lichen * 0.08f; ao = 0.5f + crack * 0.5f;
        });

        // Wet silt and pebbles by the water (one tile = 6 m)
        public static Set Silt() => Make("Silt", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float pebble = 1f - S(0.1f, 0.4f, Cells(u, v, 48, 201, out float id));
            float n = Fbm(u, v, 8, 4, 203) * 0.5f + 0.5f;
            float wet = S(0.45f, 0.7f, Fbm(u, v, 5, 3, 205) * 0.5f + 0.5f);
            c = Color.Lerp(new Color(0.3f, 0.26f, 0.2f) * (0.8f + n * 0.3f), new Color(0.42f, 0.4f, 0.36f) * (0.7f + id * 0.5f), pebble * 0.7f);
            c *= 1f - wet * 0.35f;
            h = pebble * 0.7f + n * 0.2f; met = 0f; sm = 0.2f + wet * 0.45f + pebble * 0.1f; ao = 0.6f + pebble * 0.4f;
        });

        // Packed earth with stones, for dirt roads and verges (one tile = 4 m)
        public static Set DirtRoad() => Make("DirtRoad", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float st = 1f - S(0.12f, 0.36f, Cells(u, v, 70, 401, out float id)), big = 1f - S(0.1f, 0.3f, Cells(u, v, 22, 403, out float id2)); big *= id2 > 0.6f ? 1f : 0f; float n = Fbm(u, v, 5, 5, 405) * 0.5f + 0.5f, g = Fbm(u, v, 128, 2, 407);
            c = Color.Lerp(new Color(0.34f, 0.27f, 0.19f) * (0.75f + n * 0.45f + g * 0.08f), new Color(0.46f, 0.43f, 0.38f) * (0.7f + id * 0.5f), Mathf.Max(st * 0.6f * (id > 0.45f ? 1f : 0.2f), big * 0.85f)); h = st * 0.4f + big * 0.8f + n * 0.4f + g * 0.1f; met = 0f; sm = 0.12f + big * 0.15f; ao = 0.65f + st * 0.2f + n * 0.15f;
        });

        // Beach sand: fine grain, wind ripples, a few shells
        public static Set Sand() => Make("Sand", 1024, 2.4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 4, 5, 411), g = Fbm(u, v, 200, 2, 413), rip = Mathf.Sin((v * 26f + Fbm(u, v, 3, 3, 415) * 1.6f) * 6.2832f) * 0.5f + 0.5f, sh = 1f - S(0.05f, 0.16f, Cells(u, v, 34, 417, out float id)); sh *= id > 0.86f ? 1f : 0f;
            c = new Color(0.66f, 0.56f, 0.41f) * (0.92f + n * 0.12f + g * 0.1f + rip * 0.05f); c = Color.Lerp(c, new Color(0.85f, 0.8f, 0.72f), sh); h = rip * 0.5f + g * 0.15f + sh * 0.4f; met = 0f; sm = 0.14f + g * 0.03f; ao = 0.85f + rip * 0.15f;
        });

        // Cracked red-brown canyon earth
        public static Set DryEarth() => Make("DryEarth", 1024, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float cr = S(0.02f, 0.09f, Cells(u, v, 13, 421, out float id)), st = 1f - S(0.1f, 0.34f, Cells(u, v, 46, 423, out float id2)); st *= id2 > 0.55f ? 1f : 0f; float n = Fbm(u, v, 6, 5, 425) * 0.5f + 0.5f, g = Fbm(u, v, 140, 2, 427);
            c = new Color(0.5f, 0.32f, 0.2f) * (0.72f + n * 0.4f + id * 0.1f + g * 0.07f); c = Color.Lerp(c, new Color(0.55f, 0.43f, 0.32f) * (0.75f + id2 * 0.4f), st * 0.8f); c *= 0.7f + 0.3f * cr; h = cr * 0.4f + st * 0.8f + n * 0.3f; met = 0f; sm = 0.1f + st * 0.08f; ao = 0.55f + cr * 0.45f;
        });

        // Forest floor: needles, leaf litter, moss
        public static Set ForestFloor() => Make("ForestFloor", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float leaf = 1f - S(0.1f, 0.42f, Cells(u, v, 52, 431, out float id)), nd = Fbm(u * 3f, v * 0.7f, 60, 2, 433) * 0.5f + 0.5f, n = Fbm(u, v, 5, 5, 435) * 0.5f + 0.5f, moss = S(0.55f, 0.72f, Fbm(u, v, 7, 4, 437) * 0.5f + 0.5f);
            c = Color.Lerp(new Color(0.2f, 0.14f, 0.085f) * (0.7f + nd * 0.6f), new Color(0.36f, 0.24f, 0.12f) * (0.6f + id * 0.7f), leaf * 0.65f); c = Color.Lerp(c, new Color(0.13f, 0.19f, 0.06f) * (0.7f + nd * 0.5f), moss * 0.85f); h = leaf * 0.5f + nd * 0.35f + n * 0.4f + moss * 0.3f; met = 0f; sm = 0.14f + moss * 0.06f; ao = 0.55f + leaf * 0.25f + n * 0.2f;
            c = new Color(c.r * 1.4f, c.g * 1.4f, c.b * 1.35f); // as bright as the real thing in sunlight
        });

        // A ploughed and sown field: furrows with young green rows
        public static Set Field() => Make("Field", 1024, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float row = Mathf.Sin((u * 16f + Fbm(u, v, 3, 3, 441) * 0.12f) * 6.2832f) * 0.5f + 0.5f, clod = 1f - S(0.1f, 0.45f, Cells(u, v, 60, 443, out float id)), n = Fbm(u, v, 5, 4, 445) * 0.5f + 0.5f, crop = S(0.62f, 0.86f, row) * S(0.25f, 0.6f, Fbm(u, v, 90, 2, 447) * 0.5f + 0.5f + n * 0.2f);
            c = new Color(0.29f, 0.2f, 0.12f) * (0.7f + id * 0.35f + n * 0.25f); c = Color.Lerp(c, new Color(0.24f, 0.36f, 0.1f) * (0.75f + id * 0.5f), crop * 0.9f); h = row * 0.9f + clod * 0.35f + crop * 0.4f; met = 0f; sm = 0.12f; ao = 0.5f + row * 0.5f;
            c = new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.45f); // as bright as the real thing in sunlight
        });

        // Conifer needles: fine streaks in the normal map, dark blue-green
        public static Set Needles() => Make("Needles", 512, 5f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float streak = Fbm(u * 6f, v * 0.5f, 48, 2, 211) * 0.5f + 0.5f;
            float clump = Fbm(u, v, 6, 3, 213) * 0.5f + 0.5f;
            c = new Color(0.1f, 0.2f, 0.12f) * (0.7f + streak * 0.5f + clump * 0.3f);
            h = streak * 0.6f + clump * 0.5f; met = 0f; sm = 0.3f + streak * 0.1f; ao = 0.5f + clump * 0.5f;
        });

        // Grass/dirt ground outside the city
        public static Set Ground() => Make("Ground", 1024, 2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 6, 5, 111) * 0.5f + 0.5f;
            float blades = Fbm(u, v, 128, 2, 113);
            float dirt = S(0.6f, 0.75f, n);
            c = Color.Lerp(new Color(0.1f, 0.16f, 0.05f) * (1f + blades * 0.3f), new Color(0.2f, 0.16f, 0.11f), dirt);
            h = blades * 0.4f + n * 0.3f; met = 0f; sm = 0.12f + dirt * 0.05f; ao = 0.8f + blades * 0.2f;
            c = new Color(c.r * 2.75f, c.g * 2.25f, c.b * 2.7f); // as bright as the real thing in sunlight
        });
    }
}
