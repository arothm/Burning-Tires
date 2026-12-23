using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Cut-out textures for plants, drawn leaf by leaf: a broadleaf twig, a pine twig, a palm frond
    // and a tuft of grass. Colour is close to white-green so a material can tint it.
    public static class FoliageTex
    {
        const int N = 512;
        class Canvas
        {
            public readonly Color[] c = new Color[N * N], n = new Color[N * N]; public Canvas(Color bg) { bg.a = 0f; for (int i = 0; i < c.Length; i++) { c[i] = bg; n[i] = new Color(0.5f, 0.5f, 1f, 1f); } }
            // a leaf: from its stem along dir; width profile peaks at 'belly'
            public void Leaf(Vector2 at, float deg, float len, float wid, Color col, float belly = 0.4f, float point = 1f, bool rib = true)
            {
                float a = deg * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var q = new Vector2(-d.y, d.x); float ext = Mathf.Max(len, wid) + 2f; var mid = at + d * len * 0.5f;
                for (int y = Mathf.Max(0, (int)(mid.y - ext)); y < Mathf.Min(N, mid.y + ext); y++) for (int x = Mathf.Max(0, (int)(mid.x - ext)); x < Mathf.Min(N, mid.x + ext); x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - at; float t = Vector2.Dot(p, d) / len, s = Vector2.Dot(p, q); if (t < 0f || t > 1f) continue; float w = wid * 0.5f * (t < belly ? Mathf.Sin(t / belly * Mathf.PI * 0.5f) : Mathf.Pow(Mathf.Cos((t - belly) / (1f - belly) * Mathf.PI * 0.5f), point)); if (Mathf.Abs(s) > w || w < 0.3f) continue;
                    float k = s / w, vein = rib ? Mathf.Max(0f, 1f - Mathf.Abs(s) / 1.6f) * 0.22f + Mathf.Max(0f, Mathf.Sin((t * 9f - Mathf.Abs(k) * 1.4f) * 6.283f) - 0.75f) * 0.35f : 0f; var o = col * (0.86f + 0.14f * Mathf.Abs(k) + vein) * (0.92f + 0.16f * t); o.a = 1f; int i = y * N + x; c[i] = o; float nx = k * 0.45f; var nn = new Vector3(q.x * nx, q.y * nx, 1f).normalized; n[i] = new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, nn.z * 0.5f + 0.5f, 1f);
                }
            }
            public void Stem(Vector2 a, Vector2 b, float w0, float w1, Color col)
            {
                int m = Mathf.CeilToInt((b - a).magnitude); for (int k = 0; k <= m; k++) { float t = k / (float)Mathf.Max(1, m), w = Mathf.Lerp(w0, w1, t); var p = Vector2.Lerp(a, b, t); for (int y = (int)(p.y - w); y <= p.y + w; y++) for (int x = (int)(p.x - w); x <= p.x + w; x++) if (x >= 0 && y >= 0 && x < N && y < N && (new Vector2(x + 0.5f, y + 0.5f) - p).sqrMagnitude <= w * w) { var o = col; o.a = 1f; c[y * N + x] = o; } }
            }
            public (Texture2D, Texture2D) Save(string name) => (Import(name + "_Albedo", c, false), Import(name + "_Normal", n, true));
        }

        static Texture2D Import(string name, Color[] px, bool normal)
        {
            var t = TextureGen.Write(name, px, N, !normal, normal, false); var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t));
            if (!normal) { imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.4f; imp.maxTextureSize = 512; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(t));
        }
        static (Texture2D, Texture2D) Cached(string name, System.Func<Canvas> draw)
        {
            if (TextureGen.KeepTextures) { var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureGen.Dir}/{name}_Albedo.png"); var b = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureGen.Dir}/{name}_Normal.png"); if (a && b) return (a, b); }
            return draw().Save(name);
        }

        public static (Texture2D, Texture2D) Broad() => Cached("Twig_Broad", () =>
        {
            var r = new System.Random(5); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var k = new Canvas(new Color(0.42f, 0.55f, 0.24f)); var bark = new Color(0.3f, 0.23f, 0.16f); var leaves = new List<(Vector2 p, float a, float l, Color c)>();
            // a stem with side twigs, leaves in pairs along each
            var root = new Vector2(N * 0.5f, 6f); var tip = new Vector2(N * 0.52f, N * 0.8f); k.Stem(root, tip, 3.4f, 1.4f, bark);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.12f + i * 0.095f; var s = Vector2.Lerp(root, tip, t); float side = i % 2 == 0 ? 1f : -1f, ang = 90f - side * R(38f, 62f), len = R(120f, 190f) * (1.15f - t * 0.55f); var e = s + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * len; k.Stem(s, e, 1.8f, 0.9f, bark);
                for (int j = 0; j < 7; j++) { float u = 0.2f + j * 0.13f; var q = Vector2.Lerp(s, e, u); float g = R(0.72f, 1.12f); leaves.Add((q, ang + (j % 2 == 0 ? 1 : -1) * R(30f, 62f), R(52f, 78f), new Color(0.46f * g, 0.6f * g, 0.25f * g))); } leaves.Add((e, ang, R(60f, 80f), new Color(0.52f, 0.66f, 0.28f)));
            }
            for (int i = 0; i < 14; i++) { float g = R(0.8f, 1.15f); leaves.Add((Vector2.Lerp(root, tip, R(0.3f, 1f)), R(20f, 160f), R(55f, 80f), new Color(0.47f * g, 0.61f * g, 0.25f * g))); }
            leaves.Sort((x, y) => x.c.g.CompareTo(y.c.g)); foreach (var l in leaves) k.Leaf(l.p, l.a, l.l, l.l * 0.52f, l.c); return k;
        });

        public static (Texture2D, Texture2D) Pine() => Cached("Twig_Pine", () =>
        {
            var r = new System.Random(8); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var k = new Canvas(new Color(0.2f, 0.32f, 0.2f)); var bark = new Color(0.24f, 0.17f, 0.12f);
            void Twig(Vector2 s, float ang, float len, float w) { var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); var e = s + d * len; k.Stem(s, e, w, 0.9f, bark); int n = (int)(len / 2.6f); for (int i = 0; i < n; i++) { float t = i / (float)n, g = R(0.62f, 1.2f); var c = new Color(0.25f * g, 0.42f * g, 0.25f * g); foreach (float sd in new[] { -1f, 1f }) k.Leaf(s + d * len * t, ang + sd * R(34f, 60f), R(30f, 44f) * (1f - t * 0.35f), 4.4f, c, 0.3f, 0.6f, false); } }
            var root = new Vector2(N * 0.5f, 4f); for (int i = 0; i < 10; i++) { float t = 0.08f + i * 0.09f; Twig(Vector2.Lerp(root, new Vector2(N * 0.5f, N * 0.9f), t), 90f + (i % 2 == 0 ? 1 : -1) * R(42f, 58f), (1f - t * 0.72f) * N * 0.44f, 1.6f); } Twig(root, 90f, N * 0.93f, 3f); return k;
        });

        public static (Texture2D, Texture2D) Palm() => Cached("Frond_Palm", () =>
        {
            var r = new System.Random(3); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var k = new Canvas(new Color(0.34f, 0.46f, 0.2f)); for (int i = 0; i < 62; i++) { float t = i / 61f, y = 10f + t * (N - 40f), len = N * 0.46f * Mathf.Sin(Mathf.PI * Mathf.Clamp(0.12f + t * 0.86f, 0f, 1f)) + 16f, g = R(0.72f, 1.14f); foreach (float sd in new[] { -1f, 1f }) k.Leaf(new Vector2(N * 0.5f, y), 90f - sd * Mathf.Lerp(68f, 24f, t) + R(-4f, 4f), len, 10f, new Color(0.38f * g, 0.52f * g, 0.22f * g), 0.2f, 0.7f, false); }
            k.Stem(new Vector2(N * 0.5f, 0), new Vector2(N * 0.5f, N - 24f), 4f, 1.2f, new Color(0.5f, 0.5f, 0.27f)); return k;
        });

        public static (Texture2D, Texture2D) Grass() => Cached("Tuft_Grass", () =>
        {
            var r = new System.Random(12); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var k = new Canvas(new Color(0.36f, 0.46f, 0.18f)); for (int i = 0; i < 150; i++) { float x = N * (0.5f + (float)(r.NextDouble() - r.NextDouble()) * 0.44f), g = R(0.62f, 1.2f), dry = R(0f, 1f) > 0.86f ? 1f : 0f; k.Leaf(new Vector2(x, 0), 90f + (N * 0.5f - x) / N * 62f + R(-16f, 16f), N * R(0.35f, 0.96f), R(6f, 11f), Color.Lerp(new Color(0.38f * g, 0.54f * g, 0.18f * g), new Color(0.66f, 0.58f, 0.32f), dry * 0.8f), 0.12f, 0.8f, false); } return k;
        });
    }
}
