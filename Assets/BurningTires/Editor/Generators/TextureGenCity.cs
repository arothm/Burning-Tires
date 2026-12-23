using System;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Textures of the buildings, street furniture and showrooms, and real lettering for signs.
    public static partial class TextureGen
    {
        // the glass mask (blue channel) of the pixel being written; read by Make after each pixel
        [ThreadStatic] static float glassOut;

        // a soft step up at e over w
        static float Up(float e, float w, float x) => Mathf.Clamp01((x - e) / w + 0.5f);
        // 1 inside a rectangle with edges w wide
        static float Box01(float x0, float x1, float y0, float y1, float x, float y, float w = 0.004f)
            => Mathf.Min(Mathf.Min(Up(x0, w, x), 1f - Up(x1, w, x)), Mathf.Min(Up(y0, w, y), 1f - Up(y1, w, y)));

        struct Px { public Color c; public float h, met, sm, ao, glass; }

        // ---------------------------------------------------------------- wall finishes (metres in, one bay = 3 x 3.2 m)
        static Px BrickAt(float x, float y, float u0, float v0, Color a, Color b, Color joint, int seed)
        {
            // 0.215 x 0.065 m bricks with 10 mm joints, in rows that tile over four bays
            const float bw = 3f / 13.33333f, bh = 3.2f / 43f;
            int row = Mathf.FloorToInt(y / bh);
            float bx = x / bw + (row & 1) * 0.5f;
            int col = Mathf.FloorToInt(bx);
            float fx = (bx - col) * bw, fy = y - row * bh;
            float e = Mathf.Min(Mathf.Min(fx, bw - fx), Mathf.Min(fy, bh - fy));
            float brick = S(0.003f, 0.008f, e + Perlin(u0 * 256f, v0 * 256f, 256, seed + 5) * 0.0018f);
            float id = Rand(Mod(col, 53), Mod(row, 172), seed), id2 = Rand(Mod(col, 53), Mod(row, 172), seed + 3);
            float n = Fbm(u0, v0, 96, 3, seed + 9);
            var c = Color.Lerp(a, b, id) * (0.88f + 0.24f * id2 + n * 0.12f);
            if (id2 > 0.93f) c *= 0.62f; // burnt headers
            Px p;
            p.c = Color.Lerp(joint * (1f + n * 0.15f), c, brick);
            p.h = brick * (0.75f + id * 0.12f) + n * 0.09f; p.met = 0f; p.sm = 0.2f + 0.08f * brick * id; p.ao = 0.68f + 0.32f * brick; p.glass = 0f;
            return p;
        }

        static Px BlockAt(float x, float y, float u0, float v0, Color a, float w, float h, int seed)
        {
            int row = Mathf.FloorToInt(y / h);
            float bx = x / w + (row & 1) * 0.5f; int col = Mathf.FloorToInt(bx);
            float fx = (bx - col) * w, fy = y - row * h;
            float e = Mathf.Min(Mathf.Min(fx, w - fx), Mathf.Min(fy, h - fy));
            float face = S(0.004f, 0.016f, e);
            float id = Rand(Mod(col, 16), Mod(row, 32), seed);
            float n = Fbm(u0, v0, 24, 5, seed + 1), pit = Mathf.Max(0f, -Fbm(u0, v0, 160, 2, seed + 2) - 0.3f);
            Px p;
            p.c = a * (0.9f + id * 0.14f + n * 0.1f - pit * 0.4f) * (0.72f + 0.28f * face);
            p.h = face * (0.8f + id * 0.1f) + n * 0.1f - pit; p.met = 0f; p.sm = 0.3f + n * 0.05f; p.ao = 0.7f + 0.3f * face - pit * 0.3f; p.glass = 0f;
            return p;
        }

        static Px Render01(float u0, float v0, Color a, int seed, float rough = 1f)
        {
            float n = Fbm(u0, v0, 20, 5, seed), g = Fbm(u0, v0, 200, 2, seed + 4);
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u0, v0, 9, 4, seed + 8)) * 90f) * S(0.15f, 0.4f, Fbm(u0, v0, 5, 2, seed + 11));
            Px p;
            p.c = a * (0.94f + n * 0.09f + g * 0.05f - crack * 0.3f);
            p.h = n * 0.1f + g * 0.16f * rough - crack * 0.5f; p.met = 0f; p.sm = 0.26f + n * 0.05f; p.ao = 1f - crack * 0.3f; p.glass = 0f;
            return p;
        }

        // a window: frame, sashes and glass set back in the wall
        static void Window(ref Px p, float u, float v, float x0, float x1, float y0, float y1, float frame, int cols, int rows, float bar, Color fc, float fMet, float reveal = 0.012f)
        {
            float outer = Box01(x0 - reveal, x1 + reveal, y0 - reveal, y1 + reveal, u, v, 0.003f);
            if (outer <= 0f) return;
            // the reveal: masonry turning into the opening, in its own shade
            var r = p; r.c = p.c * 0.55f; r.h = -0.9f; r.ao = 0.45f;
            p = Mix(p, r, outer);
            float win = Box01(x0, x1, y0, y1, u, v, 0.002f);
            if (win <= 0f) return;
            float inX = (u - x0) / (x1 - x0), inY = (v - y0) / (y1 - y0);
            float asp = (x1 - x0) * 3f / ((y1 - y0) * 3.2f);
            float ex = Mathf.Min(u - x0, x1 - u), ey = Mathf.Min(v - y0, y1 - v) * 3.2f / 3f;
            float solid = 1f - Up(frame, 0.003f, Mathf.Min(ex, ey));
            float cx = Mathf.Abs(Mathf.Repeat(inX * cols + 0.5f, 1f) - 0.5f) / cols * (x1 - x0), cy = Mathf.Abs(Mathf.Repeat(inY * rows + 0.5f, 1f) - 0.5f) / rows * (y1 - y0) * 3.2f / 3f;
            if (cols > 1) solid = Mathf.Max(solid, 1f - Up(bar * 0.5f, 0.003f, cx));
            if (rows > 1) solid = Mathf.Max(solid, 1f - Up(bar * 0.5f, 0.003f, cy));
            Px f; f.c = fc; f.h = -1.25f; f.met = fMet; f.sm = 0.55f; f.ao = 0.8f; f.glass = 0f;
            Px g; g.c = new Color(0.03f, 0.04f, 0.05f); g.h = -1.7f; g.met = 0f; g.sm = 0.95f; g.ao = 0.85f; g.glass = 1f;
            p = Mix(p, Mix(g, f, solid), win);
        }

        static Px Mix(Px a, Px b, float t)
        {
            Px p;
            p.c = Color.Lerp(a.c, b.c, t); p.h = Mathf.Lerp(a.h, b.h, t); p.met = Mathf.Lerp(a.met, b.met, t);
            p.sm = Mathf.Lerp(a.sm, b.sm, t); p.ao = Mathf.Lerp(a.ao, b.ao, t); p.glass = Mathf.Lerp(a.glass, b.glass, t);
            return p;
        }

        // a raised band or block of dressed stone
        static void Stone(ref Px p, float x0, float x1, float y0, float y1, float u, float v, Color c, float lift)
        {
            float k = Box01(x0, x1, y0, y1, u, v, 0.006f);
            if (k <= 0f) return;
            Px s; s.c = c * (0.97f + 0.06f * Rand(Mathf.FloorToInt(u * 90f), Mathf.FloorToInt(v * 90f), 5)); s.h = lift; s.met = 0f; s.sm = 0.34f; s.ao = 1f; s.glass = 0f;
            p = Mix(p, s, k);
        }

        public const int FacadeStyles = 8;
        // 0 precast office, 1 brick, 2 curtain wall, 3 ribbon windows, 4 limestone, 5 stucco, 6 loft, 7 glass with fins
        public static Set City(int style) => Make("City_" + style, 2048, 4.5f, (float u0, float v0, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float U = u0 * 4f, V = v0 * 4f;
            float u = U - Mathf.Floor(U), v = V - Mathf.Floor(V);
            float x = U * 3f, y = V * 3.2f; // metres across the texture
            Px p;
            var alu = new Color(0.62f, 0.63f, 0.65f); var dark = new Color(0.06f, 0.065f, 0.07f); var white = new Color(0.82f, 0.81f, 0.78f);
            switch (style)
            {
                case 0:
                {
                    p = Render01(u0, v0, new Color(0.72f, 0.71f, 0.68f), 500, 0.6f);
                    float joint = Mathf.Max(1f - Up(0.006f, 0.004f, Mathf.Min(u, 1f - u)), 1f - Up(0.007f, 0.004f, Mathf.Min(v, 1f - v)));
                    p.c *= 1f - joint * 0.6f; p.h -= joint * 0.9f; p.ao -= joint * 0.4f;
                    Stone(ref p, 0.12f, 0.88f, 0.19f, 0.225f, u, v, new Color(0.76f, 0.75f, 0.72f), 0.7f);
                    Window(ref p, u, v, 0.15f, 0.85f, 0.24f, 0.86f, 0.018f, 2, 1, 0.02f, alu * 0.55f, 0.85f);
                    break;
                }
                case 1:
                {
                    p = BrickAt(x, y, u0, v0, new Color(0.46f, 0.2f, 0.14f), new Color(0.58f, 0.29f, 0.2f), new Color(0.56f, 0.53f, 0.48f), 520);
                    // soldier course over the window, stone sill
                    float lintel = Box01(0.2f, 0.8f, 0.815f, 0.885f, u, v, 0.004f);
                    if (lintel > 0f)
                    {
                        float k = Mathf.Repeat(u * 40f, 1f), e = S(0.03f, 0.1f, Mathf.Min(k, 1f - k)) * S(0f, 0.006f, Mathf.Min(v - 0.815f, 0.885f - v));
                        var s = p; s.c = Color.Lerp(new Color(0.5f, 0.47f, 0.42f), new Color(0.52f, 0.24f, 0.17f) * (0.85f + 0.3f * Rand(Mathf.FloorToInt(U * 40f), 3, 7)), e); s.h = 0.7f + e * 0.3f; s.ao = 0.7f + 0.3f * e;
                        p = Mix(p, s, lintel);
                    }
                    Stone(ref p, 0.215f, 0.785f, 0.175f, 0.215f, u, v, new Color(0.7f, 0.67f, 0.6f), 1.3f);
                    Window(ref p, u, v, 0.245f, 0.755f, 0.225f, 0.81f, 0.02f, 1, 2, 0.03f, white, 0f, 0.012f);
                    break;
                }
                case 2:
                {
                    // unitised curtain wall: a vision panel over a spandrel, thin aluminium mullions
                    p.c = new Color(0.03f, 0.04f, 0.05f); p.h = 0f; p.met = 0f; p.sm = 0.95f; p.ao = 1f; p.glass = 1f;
                    if (v < 0.27f)
                    {
                        // enamelled spandrel glass
                        p.glass = 0f; p.c = new Color(0.16f, 0.2f, 0.23f) * (0.95f + 0.1f * Rand(Mathf.FloorToInt(U * 2f), Mathf.FloorToInt(V), 21)); p.sm = 0.9f;
                    }
                    float mu = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Abs(u - 0.5f)), mv = Mathf.Min(Mathf.Min(v, 1f - v), Mathf.Abs(v - 0.27f));
                    float bar = Mathf.Max(1f - Up(0.0105f, 0.003f, mu), 1f - Up(0.011f, 0.003f, mv));
                    Px f; f.c = alu * 0.8f; f.h = 1.2f; f.met = 0.95f; f.sm = 0.62f; f.ao = 1f; f.glass = 0f;
                    p = Mix(p, f, bar);
                    break;
                }
                case 3:
                {
                    p = Render01(u0, v0, new Color(0.84f, 0.84f, 0.82f), 560, 0.15f); p.sm = 0.5f;
                    float gap = Mathf.Max(1f - Up(0.004f, 0.003f, Mathf.Min(u, 1f - u)), 1f - Up(0.004f, 0.003f, Mathf.Min(Mathf.Min(v, 1f - v), Mathf.Abs(v - 0.16f))));
                    p.c *= 1f - gap * 0.75f; p.h -= gap * 0.9f; p.ao -= gap * 0.4f;
                    Window(ref p, u, v, -0.05f, 1.05f, 0.33f, 0.88f, 0.012f, 1, 1, 0f, dark, 0.8f, 0.006f);
                    float mu = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Abs(u - 0.5f));
                    float bar = (1f - Up(0.009f, 0.003f, mu)) * Box01(0f, 1f, 0.33f, 0.88f, 0.5f, v);
                    Px f; f.c = dark; f.h = -1f; f.met = 0.8f; f.sm = 0.55f; f.ao = 0.9f; f.glass = 0f;
                    p = Mix(p, f, bar);
                    break;
                }
                case 4:
                {
                    var stone = new Color(0.74f, 0.69f, 0.59f);
                    p = BlockAt(x, y, u0, v0, stone, 0.75f, 0.4f, 580);
                    // moulded surround with a keystone and a bracketed sill
                    Stone(ref p, 0.215f, 0.785f, 0.13f, 0.9f, u, v, stone * 1.06f, 1.25f);
                    Stone(ref p, 0.235f, 0.765f, 0.15f, 0.88f, u, v, stone * 0.98f, 0.85f);
                    Stone(ref p, 0.455f, 0.545f, 0.865f, 0.95f, u, v, stone * 1.08f, 1.6f);
                    Stone(ref p, 0.19f, 0.81f, 0.11f, 0.15f, u, v, stone * 1.08f, 1.7f);
                    Window(ref p, u, v, 0.262f, 0.738f, 0.165f, 0.86f, 0.018f, 2, 3, 0.016f, new Color(0.2f, 0.19f, 0.17f), 0.1f);
                    break;
                }
                case 5:
                {
                    p = Render01(u0, v0, new Color(0.86f, 0.84f, 0.8f), 600, 1.4f);
                    // louvred shutters folded back on both sides
                    foreach (float sx in new[] { 0.115f, 0.735f })
                    {
                        float k = Box01(sx, sx + 0.15f, 0.215f, 0.815f, u, v, 0.004f);
                        if (k <= 0f) continue;
                        float iu = (u - sx) / 0.15f, iv = (v - 0.215f) / 0.6f;
                        bool rail = iu < 0.13f || iu > 0.87f || iv < 0.04f || iv > 0.96f || Mathf.Abs(iv - 0.5f) < 0.025f;
                        float l = Mathf.Repeat(iv * 34f, 1f);
                        Px s; s.c = new Color(0.17f, 0.29f, 0.27f) * (rail ? 1f : 0.65f + 0.5f * l); s.h = 0.5f + (rail ? 0.4f : l * 0.35f); s.met = 0f; s.sm = 0.42f; s.ao = rail ? 1f : 0.55f + 0.45f * l; s.glass = 0f;
                        p = Mix(p, s, k);
                    }
                    Stone(ref p, 0.25f, 0.75f, 0.17f, 0.205f, u, v, new Color(0.78f, 0.76f, 0.7f), 1.1f);
                    Window(ref p, u, v, 0.28f, 0.72f, 0.215f, 0.815f, 0.02f, 2, 2, 0.022f, white, 0f);
                    break;
                }
                case 6:
                {
                    p = BrickAt(x, y, u0, v0, new Color(0.3f, 0.21f, 0.17f), new Color(0.42f, 0.3f, 0.23f), new Color(0.38f, 0.36f, 0.33f), 620);
                    // a painted steel lintel, riveted
                    float lintel = Box01(0.05f, 0.95f, 0.885f, 0.935f, u, v, 0.004f);
                    if (lintel > 0f)
                    {
                        float ru = Mathf.Abs(Mathf.Repeat(u * 22f, 1f) - 0.5f) / 22f, rv = Mathf.Abs(v - 0.91f);
                        float rivet = S(0.0075f, 0.004f, Mathf.Sqrt(ru * ru + rv * rv));
                        Px s; s.c = new Color(0.12f, 0.15f, 0.15f); s.h = 1f + rivet * 0.6f; s.met = 0.2f; s.sm = 0.45f; s.ao = 1f; s.glass = 0f;
                        p = Mix(p, s, lintel);
                    }
                    Stone(ref p, 0.06f, 0.94f, 0.085f, 0.12f, u, v, new Color(0.5f, 0.48f, 0.44f), 1.1f);
                    Window(ref p, u, v, 0.08f, 0.92f, 0.13f, 0.88f, 0.014f, 5, 5, 0.0125f, new Color(0.07f, 0.08f, 0.08f), 0.3f);
                    break;
                }
                default:
                {
                    // floor-to-ceiling glass, slab edges and deep vertical fins
                    p.c = new Color(0.03f, 0.04f, 0.05f); p.h = 0f; p.met = 0f; p.sm = 0.95f; p.ao = 1f; p.glass = 1f;
                    float slab = 1f - Up(0.035f, 0.004f, Mathf.Min(v, 1f - v));
                    Px f; f.c = new Color(0.24f, 0.22f, 0.2f); f.h = 0.8f; f.met = 0.9f; f.sm = 0.55f; f.ao = 1f; f.glass = 0f;
                    p = Mix(p, f, slab);
                    float fin = 1f - Up(0.017f, 0.003f, Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f) / 2f);
                    f.h = 2.4f; f.c = new Color(0.36f, 0.31f, 0.26f);
                    p = Mix(p, f, fin);
                    break;
                }
            }
            // grime gathers under sills and in the hollows
            if (p.glass < 0.5f)
            {
                float d = S(0.25f, 0.95f, Fbm(u0, v0, 7, 4, 640) * 0.5f + 0.5f + (1f - p.ao) * 0.6f);
                p.c *= 1f - d * 0.2f; p.sm -= d * 0.06f;
            }
            c = p.c; h = p.h; met = p.met; sm = Mathf.Clamp01(p.sm); ao = Mathf.Clamp01(p.ao); glassOut = p.glass;
        });

        // Shop fronts: four bays of 4 m, one storey of 4.2 m. Display window, entrance, divided window, wide window.
        public static Set Storefront(int look) => Make("Storefront_" + look, 2048, 3.5f, (float u0, float v0, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float U = u0 * 4f; int bay = Mathf.FloorToInt(U); float u = U - bay, v = v0;
            Color frame = look == 0 ? new Color(0.05f, 0.055f, 0.06f) : look == 1 ? new Color(0.13f, 0.2f, 0.18f) : new Color(0.62f, 0.62f, 0.63f);
            float fMet = look == 2 ? 0.9f : 0.15f;
            // pilasters between the bays
            Px p = look == 1 ? BrickAt(U * 4f, v * 4.2f, u0, v0, new Color(0.4f, 0.19f, 0.14f), new Color(0.5f, 0.25f, 0.18f), new Color(0.5f, 0.47f, 0.43f), 700)
                             : BlockAt(U * 4f, v * 4.2f, u0, v0, look == 0 ? new Color(0.34f, 0.34f, 0.35f) : new Color(0.66f, 0.64f, 0.6f), 1f, 0.6f, 720);
            // the painted shop frame
            float inside = Box01(0.045f, 0.955f, 0f, 0.95f, u, v, 0.003f);
            Px f; f.c = frame; f.h = 0.8f; f.met = fMet; f.sm = 0.52f; f.ao = 1f; f.glass = 0f;
            p = Mix(p, f, inside);
            Px g; g.c = new Color(0.03f, 0.04f, 0.05f); g.h = -0.6f; g.met = 0f; g.sm = 0.96f; g.ao = 0.9f; g.glass = 1f;
            float riser = bay == 1 ? 0.02f : 0.115f;
            // glazing up to the transom, small lights above it
            void Pane(ref Px q, float x0, float x1, float y0, float y1) { q = Mix(q, g, Box01(x0, x1, y0, y1, u, v, 0.0025f)); }
            if (bay == 1)
            {
                Pane(ref p, 0.075f, 0.27f, 0.115f, 0.6f); Pane(ref p, 0.73f, 0.925f, 0.115f, 0.6f);
                Pane(ref p, 0.325f, 0.485f, 0.09f, 0.575f); Pane(ref p, 0.515f, 0.675f, 0.09f, 0.575f);
                // push bars
                Px b; b.c = new Color(0.75f, 0.76f, 0.78f); b.h = 1.2f; b.met = 1f; b.sm = 0.8f; b.ao = 1f; b.glass = 0f;
                p = Mix(p, b, Mathf.Max(Box01(0.468f, 0.476f, 0.24f, 0.36f, u, v), Box01(0.524f, 0.532f, 0.24f, 0.36f, u, v)));
                float seam = 1f - Up(0.002f, 0.0015f, Mathf.Abs(u - 0.5f)); p.c *= 1f - seam * 0.8f * Box01(0.3f, 0.7f, 0.02f, 0.6f, u, v);
            }
            else if (bay == 2)
                for (int k = 0; k < 3; k++) Pane(ref p, 0.075f + k * 0.288f, 0.075f + k * 0.288f + 0.274f, riser, 0.6f);
            else Pane(ref p, 0.075f, 0.925f, riser, 0.6f);
            for (int k = 0; k < 4; k++) Pane(ref p, 0.075f + k * 0.2155f, 0.075f + k * 0.2155f + 0.204f, 0.62f, 0.715f);
            if (bay != 1)
            {
                // panelled stall riser
                float k = Box01(0.09f, 0.91f, 0.02f, 0.095f, u, v, 0.003f) - Box01(0.1f, 0.9f, 0.03f, 0.085f, u, v, 0.003f);
                p.h += k * 0.8f; p.ao -= k * 0.15f;
            }
            // the fascia board that carries the sign, and its moulding
            float fas = Box01(0.03f, 0.97f, 0.745f, 0.93f, u, v, 0.003f);
            f.c = frame * 0.8f; f.h = 1.4f; f.sm = 0.45f; p = Mix(p, f, fas);
            float mould = Mathf.Max(Box01(0f, 1f, 0.728f, 0.745f, u, v, 0.003f), Box01(0f, 1f, 0.93f, 0.952f, u, v, 0.003f));
            f.c = frame * 1.25f; f.h = 2f; p = Mix(p, f, mould);
            float d = S(0.3f, 0.95f, Fbm(u0, v0, 8, 4, 760) * 0.5f + 0.5f) * (0.4f + 0.6f * S(0.2f, 0f, v));
            if (p.glass < 0.5f) { p.c *= 1f - d * 0.35f; p.sm -= d * 0.1f; }
            c = p.c; h = p.h; met = p.met; sm = Mathf.Clamp01(p.sm); ao = p.ao; glassOut = p.glass;
        });

        // grain, wear and dirt for every painted or metal prop (one tile = 1 m): R, G, B
        public static Set PropGrain() => Make("PropGrain", 1024, 0.7f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float grain = Fbm(u, v, 48, 4, 801) * 0.5f + 0.5f;
            float chips = S(0.62f, 0.7f, Fbm(u, v, 14, 5, 807) * 0.5f + 0.5f);
            float scratch = 0f;
            for (int k = 0; k < 3; k++)
            {
                float a = Perlin(u * (3 + k) + v * 40f * (k == 1 ? -1 : 1), v * 5f, 240, 811 + k);
                scratch = Mathf.Max(scratch, Mathf.Clamp01(1f - Mathf.Abs(a) * 60f) * S(0.1f, 0.5f, Fbm(u, v, 6, 2, 821 + k)));
            }
            float dirt = S(0.42f, 0.85f, Fbm(u, v, 5, 5, 831) * 0.5f + 0.5f);
            c = new Color(Mathf.Clamp01(grain), Mathf.Clamp01(chips * 0.8f + scratch * 0.7f), dirt);
            h = grain * 0.25f - chips * 0.6f - scratch * 0.4f; met = 0f; sm = 0.5f; ao = 1f;
        }, false);

        // ---------------------------------------------------------------- showroom floors and walls
        // polished porcelain, 1.2 m slabs (one tile = 2.4 m)
        public static Set Porcelain() => Make("Porcelain", 1024, 1.2f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float gx = Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - 0.5f), gy = Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - 0.5f);
            float joint = S(0.4965f, 0.4985f, Mathf.Max(gx, gy));
            float vein = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u, v, 3, 5, 841) + Fbm(u, v, 9, 3, 843) * 0.3f) * 16f) * 0.5f;
            float n = Fbm(u, v, 6, 5, 845);
            float t = 0.33f + n * 0.035f + vein * 0.06f + Rand(Mathf.FloorToInt(u * 2f), Mathf.FloorToInt(v * 2f), 847) * 0.02f;
            c = new Color(t, t, t * 1.02f) * (1f - joint * 0.5f);
            h = -joint; met = 0f; sm = 0.9f + n * 0.03f - joint * 0.5f; ao = 1f - joint * 0.3f;
        });

        // workshop floor: grey epoxy with scuffs, tyre marks and a few oil stains (one tile = 6 m)
        public static Set Epoxy() => Make("Epoxy", 2048, 1f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float n = Fbm(u, v, 5, 5, 851), f = Fbm(u, v, 90, 3, 853);
            float speck = S(0.32f, 0.22f, Cells(u, v, 220, 855, out float id));
            float t = 0.27f + n * 0.03f + (id - 0.5f) * speck * 0.1f;
            float oil = S(0.7f, 0.82f, Fbm(u, v, 6, 4, 857) * 0.5f + 0.5f);
            float tyre = 0f;
            for (int k = 0; k < 2; k++)
            {
                float line = Mathf.Repeat(u + 0.13f * Mathf.Sin(v * 6.2832f + k * 2f) + k * 0.43f, 1f) * 6f - 2f;
                tyre = Mathf.Max(tyre, S(0.12f, 0.09f, Mathf.Abs(line)) * (0.35f + 0.3f * f));
            }
            c = new Color(t, t * 1.01f, t * 1.03f) * (1f - oil * 0.55f - tyre * 0.4f);
            h = f * 0.05f; met = 0f; sm = Mathf.Clamp01(0.72f + n * 0.1f - f * 0.1f + oil * 0.15f - tyre * 0.25f); ao = 1f;
        });

        // indoor brick (one tile = 3 x 3.2 m)
        public static Set RoomBrick() => Make("RoomBrick", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            // whole courses per tile: 14 bricks by 42 rows
            float x = u * 14f, y = v * 42f; int row = Mathf.FloorToInt(y);
            x += (row & 1) * 0.5f; int col = Mathf.FloorToInt(x);
            float fx = (x - col) * 0.214f, fy = (y - row) * 0.076f, e = Mathf.Min(Mathf.Min(fx, 0.214f - fx), Mathf.Min(fy, 0.076f - fy));
            float b = S(0.003f, 0.009f, e + Fbm(u, v, 128, 2, 861) * 0.002f), id = Rand(Mod(col, 14), row, 863), n = Fbm(u, v, 40, 4, 865);
            c = Color.Lerp(new Color(0.42f, 0.4f, 0.37f), Color.Lerp(new Color(0.36f, 0.16f, 0.11f), new Color(0.55f, 0.3f, 0.21f), id) * (0.9f + n * 0.25f), b);
            h = b * (0.8f + id * 0.15f) + n * 0.1f; met = 0f; sm = 0.24f + 0.06f * id; ao = 0.65f + 0.35f * b;
        });

        // vertical timber slats with dark gaps (one tile = 1 m)
        public static Set Slats() => Make("Slats", 1024, 4f, (float u, float v, out Color c, out float h, out float met, out float sm, out float ao) =>
        {
            float s = u * 12f; int k = Mathf.FloorToInt(s); float f = s - k;
            float on = S(0.1f, 0.16f, Mathf.Min(f, 1f - f) + 0.04f);
            float grain = Fbm(u * 1f, v, 4, 3, 871 + k) * 0.5f + Perlin(u * 180f, v * 6f, 180, 873) * 0.5f;
            float id = Rand(k, 1, 875);
            c = Color.Lerp(new Color(0.012f, 0.011f, 0.01f), new Color(0.4f, 0.25f, 0.14f) * (0.8f + id * 0.35f + grain * 0.22f), on);
            h = on * (1.6f - Mathf.Pow(Mathf.Abs(f - 0.5f) * 2f, 4f) * 0.4f); met = 0f; sm = on * (0.42f + grain * 0.1f); ao = 0.35f + 0.65f * on;
        });

        // ---------------------------------------------------------------- lettering
        static Font signFont;
        // Coverage of a string set in the interface typeface, centred in a w x h canvas (row 0 at the bottom).
        public static float[] Lettering(string text, int w, int h, float margin = 0.12f, bool italic = false)
        {
            if (!signFont) signFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/BurningTires/UI/Fonts/" + (italic ? "Inter-SemiBoldItalic.ttf" : "Inter-SemiBold.ttf"));
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/BurningTires/UI/Fonts/" + (italic ? "Inter-SemiBoldItalic.ttf" : "Inter-SemiBold.ttf"));
            if (!font) return TextMask(text, w, h, margin);
            const int size = 160;
            font.RequestCharactersInTexture(text, size);
            float adv = 0f; float lo = 0f, hi = 0f;
            foreach (char ch in text) { font.GetCharacterInfo(ch, out var ci, size); adv += ci.advance + size * 0.02f; if (char.IsLetterOrDigit(ch)) { lo = Mathf.Min(lo, 0f); hi = Mathf.Max(hi, ci.maxY); } }
            if (adv <= 0f || hi <= 0f) return TextMask(text, w, h, margin);
            float k = Mathf.Min(w * (1f - margin) / adv, h * (1f - margin * 2f) / (hi - lo));
            float x = (w - adv * k) * 0.5f, baseY = (h - (hi + lo) * k) * 0.5f;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var old = RenderTexture.active; RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            GL.PushMatrix(); GL.LoadPixelMatrix(0, w, 0, h);
            var mat = new Material(font.material) { color = Color.white };
            mat.SetPass(0);
            GL.Begin(GL.QUADS); GL.Color(Color.white);
            foreach (char ch in text)
            {
                font.GetCharacterInfo(ch, out var ci, size);
                float x0 = x + ci.minX * k, x1 = x + ci.maxX * k, y0 = baseY + ci.minY * k, y1 = baseY + ci.maxY * k;
                GL.TexCoord(ci.uvBottomLeft); GL.Vertex3(x0, y0, 0); GL.TexCoord(ci.uvTopLeft); GL.Vertex3(x0, y1, 0);
                GL.TexCoord(ci.uvTopRight); GL.Vertex3(x1, y1, 0); GL.TexCoord(ci.uvBottomRight); GL.Vertex3(x1, y0, 0);
                x += (ci.advance + size * 0.02f) * k;
            }
            GL.End(); GL.PopMatrix();
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels(); var mask = new float[w * h]; float sum = 0f;
            for (int i = 0; i < px.Length; i++) { mask[i] = Mathf.Clamp01(px[i].a > 0f ? Mathf.Max(px[i].r, px[i].a) : px[i].r); sum += mask[i]; }
            UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(mat);
            return sum > w * h * 0.004f ? mask : TextMask(text, w, h, margin);
        }

        public static readonly string[] ShopNames =
        {
            "CORNER CAFE", "NOODLE HOUSE", "CITY BOOKS", "24H MARKET", "BAKERY", "PHARMACY", "BARBER", "RECORDS",
            "FLOWERS", "LAUNDRY", "HARDWARE", "PIZZA", "TAILOR", "ARCADE", "OPTICIAN", "SNEAKERS",
            "SUSHI BAR", "GALLERY", "PHONE REPAIR", "WINE CELLAR", "FITNESS", "TOYS", "DENTIST", "BURGERS",
        };
        // 4 x 6 shop signs in one sheet
        public static Texture2D ShopSigns()
        {
            const int W = 2048, H = 1536, cw = W / 4, ch = H / 6;
            var px = new Color[W * H];
            var backs = new[] { "#14161a", "#7a1420", "#0f3d3a", "#1b2f57", "#ece6d8", "#2c4a2a", "#0b0b0d", "#c8501c" };
            var inks = new[] { "#ffd9a0", "#fff2df", "#e8fff4", "#ffffff", "#1a1a1c", "#f4f7e0", "#ff5a7a", "#fff6e8" };
            for (int i = 0; i < ShopNames.Length; i++)
            {
                int cx = i % 4 * cw, cy = i / 4 * ch, k = (i * 5 + i / 3) % backs.Length;
                ColorUtility.TryParseHtmlString(backs[k], out var bg); ColorUtility.TryParseHtmlString(inks[k], out var ink);
                var m = Lettering(ShopNames[i], cw, ch, 0.24f, i % 3 == 1);
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        float e = Mathf.Min(Mathf.Min(x, cw - 1 - x), Mathf.Min(y, ch - 1 - y));
                        var c = bg * (0.85f + 0.15f * y / ch);
                        if (e > 12 && e < 17) c = Color.Lerp(bg, ink, 0.6f);
                        c = Color.Lerp(c, ink, m[y * cw + x]); c.a = 1f;
                        px[(cy + y) * W + cx + x] = c;
                    }
            }
            return WriteRect("ShopSigns", px, W, H, true);
        }
    }
}
