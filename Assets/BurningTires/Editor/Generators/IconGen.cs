using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The game icon (exe and Android launcher): a tyre seen face-on with a five-spoke rim,
    // flames licking up behind it, on a dark rounded tile. Drawn analytically with
    // anti-aliased edges, then handed to PlayerSettings for every platform.
    public static class IconGen
    {
        const int S = 1024;

        static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
        static Color Over(Color dst, Color src, float a) => Color.Lerp(dst, src, Mathf.Clamp01(a));

        public static Texture2D Make()
        {
            var px = new Color[S * S];
            float aa = 1.5f / S;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float u = (i + 0.5f) / S, v = (j + 0.5f) / S; // v = 0 at the bottom
                    // rounded tile
                    float qx = Mathf.Max(Mathf.Abs(u - 0.5f) - 0.5f + 0.18f, 0f), qy = Mathf.Max(Mathf.Abs(v - 0.5f) - 0.5f + 0.18f, 0f);
                    float tileD = Mathf.Sqrt(qx * qx + qy * qy) - 0.18f;
                    float tile = 1f - Smooth(-aa, aa, tileD);
                    // background: charcoal with a hot glow from below
                    float glow = Mathf.Exp(-Mathf.Pow((v - 0.05f) / 0.45f, 2f)) * Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.55f, 2f));
                    var c = Color.Lerp(new Color(0.05f, 0.05f, 0.07f), new Color(0.12f, 0.11f, 0.14f), v);
                    c = Color.Lerp(c, new Color(0.55f, 0.12f, 0.03f), glow * 0.8f);

                    // flames behind the tyre: noisy tongues rising from the bottom
                    float n1 = TextureGen.Fbm(u * 0.999f, v * 0.5f + 0.3f, 6, 4, 77) * 0.5f + 0.5f;
                    float n2 = TextureGen.Fbm(u * 0.999f, 0.1f, 9, 3, 91) * 0.5f + 0.5f;
                    float height = 0.48f + 0.32f * n2 - 0.35f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 1.6f);
                    float flame = Smooth(0.05f, -0.05f, v - height * (0.75f + 0.5f * n1));
                    if (flame > 0f)
                    {
                        float heat = Mathf.Clamp01(1f - v / Mathf.Max(0.05f, height));
                        var fc = Color.Lerp(new Color(0.85f, 0.12f, 0.02f), new Color(1f, 0.55f, 0.08f), heat);
                        fc = Color.Lerp(fc, new Color(1f, 0.92f, 0.55f), Mathf.Pow(heat, 3f));
                        c = Over(c, fc, flame);
                    }

                    // the tyre
                    float dx = u - 0.5f, dy = v - 0.54f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx);
                    const float R0 = 0.33f, R1 = 0.215f, Rim = 0.205f;
                    // tread blocks notch the outer edge
                    float tread = Mathf.Abs(Mathf.Sin(ang * 18f));
                    float outer = R0 - (tread > 0.82f ? 0.012f : 0f);
                    float tyre = Smooth(outer + aa, outer - aa, r) * Smooth(R1 - aa, R1 + aa, r);
                    if (tyre > 0f)
                    {
                        float k = (r - R1) / (R0 - R1);
                        float shade = 0.07f + 0.06f * Mathf.Sin(k * Mathf.PI) + 0.05f * Mathf.Clamp01(-dx * 4f + dy * 4f);
                        var tc = new Color(shade, shade, shade * 1.05f);
                        // a sidewall line and fire light on the lower edge
                        if (Mathf.Abs(k - 0.62f) < 0.02f) tc *= 1.8f;
                        tc = Color.Lerp(tc, new Color(0.9f, 0.3f, 0.05f), Mathf.Clamp01(-dy * 3.2f - 0.25f) * 0.55f);
                        c = Over(c, tc, tyre);
                    }
                    // rim: bright metal, five spokes, a hub
                    float rim = Smooth(Rim + aa, Rim - aa, r);
                    if (rim > 0f)
                    {
                        float lip = Smooth(Rim - 0.03f, Rim - 0.02f, r);
                        float spokeA = Mathf.Repeat(ang + Mathf.PI / 2f, Mathf.PI * 2f / 5f) - Mathf.PI / 5f;
                        float spokeW = 0.05f + 0.07f * (r / Rim);
                        float spoke = Smooth(spokeW + 0.01f, spokeW - 0.01f, Mathf.Abs(spokeA) * r * 4f) * Smooth(0.03f, 0.05f, r);
                        float hub = Smooth(0.06f, 0.05f, r);
                        float metal = Mathf.Max(lip, Mathf.Max(spoke, hub));
                        float light = 0.55f + 0.35f * Mathf.Clamp01(0.5f + dx * 2.5f + dy * 3f);
                        var mc = new Color(light, light * 0.97f, light * 0.95f);
                        mc = Color.Lerp(mc, new Color(1f, 0.45f, 0.12f), Mathf.Clamp01(-dy * 4f) * 0.5f);
                        var hole = new Color(0.03f, 0.03f, 0.035f);
                        // brake caliper glimpsed through the spokes
                        if (r > 0.09f && r < 0.16f && ang > 0.3f && ang < 1.3f) hole = new Color(0.75f, 0.08f, 0.06f);
                        c = Over(c, Color.Lerp(hole, mc, metal), rim);
                    }
                    c.a = tile;
                    px[j * S + i] = c;
                }
            var tex = TextureGen.WriteRect("Icon", px, S, S, true, true);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(tex));
        }

        public static void Apply()
        {
            var icon = Make();
            foreach (var t in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone })
            {
                var sizes = PlayerSettings.GetIconSizes(t, IconKind.Any);
                var arr = new Texture2D[Mathf.Max(1, sizes.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = icon;
                PlayerSettings.SetIcons(t, arr, IconKind.Any);
            }
            // Android: adaptive launcher icon (background + foreground layers)
            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            var bg = Background();
            foreach (var ic in adaptive) ic.SetTextures(bg, icon, icon);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
        }

        static Texture2D Background()
        {
            const int N = 432;
            var px = new Color[N * N];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float v = (j + 0.5f) / N;
                    px[j * N + i] = Color.Lerp(new Color(0.35f, 0.08f, 0.02f), new Color(0.06f, 0.06f, 0.08f), Mathf.Clamp01(v * 1.4f));
                }
            return TextureGen.WriteRect("IconBackground", px, N, N, true);
        }
    }
}
