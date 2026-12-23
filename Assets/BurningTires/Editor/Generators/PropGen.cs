using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // Race and pursuit props: a water-filled road barrier with chevron boards (closes side
    // streets during a race), the start/finish gantry with a chequered banner, a checkpoint
    // arrow board and the police light bar (red and blue lenses with real lights).
    public static class PropGen
    {
        public class Set { public GameObject barrier, gantry, arrow, lightBar; }

        public static Set Make()
        {
            var s = new Set();
            var plastic = GenAssets.Lit("Prop_BarrierPlastic", new Color(0.9f, 0.88f, 0.84f), TextureGen.Concrete(), 2f, 0f, 0.5f, 0.4f);
            var red = GenAssets.Lit("Prop_BarrierRed", new Color(0.78f, 0.08f, 0.06f), TextureGen.Concrete(), 2f, 0f, 0.55f, 0.4f);
            var chevTex = Chevrons();
            var chev = GenAssets.Lit("Prop_Chevron", Color.white, null, 1f, 0f, 0.5f, 1f, new Color(0.25f, 0.25f, 0.25f));
            chev.SetTexture("_BaseMap", chevTex); chev.SetTexture("_EmissionMap", chevTex);
            var metal = GenAssets.Lit("Prop_Metal", new Color(0.18f, 0.19f, 0.2f), TextureGen.BrushedMetal(), 1f, 1f, 0.6f, 0.4f);

            // barrier: two alternating red/white water-filled blocks (4 m) with a chevron board on top
            {
                var mb = new MeshBuilder(4);
                for (int k = 0; k < 2; k++)
                {
                    float x = -1f + k * 2f;
                    int sub = k == 0 ? 0 : 1;
                    mb.Box(sub, new Vector3(x, 0.32f, 0), new Vector3(1.96f, 0.64f, 0.62f), 0.5f);
                    mb.Box(sub, new Vector3(x, 0.8f, 0), new Vector3(1.9f, 0.32f, 0.36f), 0.5f);
                }
                for (int k = -1; k <= 1; k += 2) mb.Cylinder(3, new Vector3(k * 1.4f, 0.95f, 0), new Vector3(k * 1.4f, 1.6f, 0), 0.03f, 0.03f, 6);
                mb.FlatQuad(2, new Vector3(-1.8f, 1.15f, -0.04f), new Vector3(-1.8f, 1.65f, -0.04f), new Vector3(1.8f, 1.65f, -0.04f), new Vector3(1.8f, 1.15f, -0.04f),
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                mb.FlatQuad(2, new Vector3(1.8f, 1.15f, 0.04f), new Vector3(1.8f, 1.65f, 0.04f), new Vector3(-1.8f, 1.65f, 0.04f), new Vector3(-1.8f, 1.15f, 0.04f),
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                var go = Root("RaceBarrier", mb.ToMesh("RaceBarrier"), new[] { plastic, red, chev, metal }, ShadowCastingMode.On);
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, 0); bc.size = new Vector3(3.9f, 1.2f, 0.62f);
                s.barrier = Save(go);
            }
            // gantry: two truss posts and a banner (16 m span by default; scaled at runtime)
            {
                var flagTex = Chequer();
                var banner = GenAssets.Lit("Prop_Banner", Color.white, null, 1f, 0f, 0.35f, 1f, new Color(0.35f, 0.35f, 0.35f));
                banner.SetTexture("_BaseMap", flagTex); banner.SetTexture("_EmissionMap", flagTex);
                banner.SetTextureScale("_BaseMap", new Vector2(8, 1)); banner.SetTextureScale("_EmissionMap", new Vector2(8, 1));
                var mb = new MeshBuilder(2);
                for (int k = -1; k <= 1; k += 2)
                {
                    float x = k * 8.5f;
                    mb.Box(0, new Vector3(x, 3.4f, 0), new Vector3(0.5f, 6.8f, 0.5f), 0.5f);
                    mb.Box(0, new Vector3(x, 0.1f, 0), new Vector3(1.2f, 0.2f, 1.2f), 0.5f);
                }
                mb.Box(0, new Vector3(0, 6.9f, 0), new Vector3(17.5f, 0.5f, 0.5f), 0.5f);
                mb.FlatQuad(1, new Vector3(-8.2f, 5.6f, -0.27f), new Vector3(-8.2f, 6.65f, -0.27f), new Vector3(8.2f, 6.65f, -0.27f), new Vector3(8.2f, 5.6f, -0.27f),
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                mb.FlatQuad(1, new Vector3(8.2f, 5.6f, 0.27f), new Vector3(8.2f, 6.65f, 0.27f), new Vector3(-8.2f, 6.65f, 0.27f), new Vector3(-8.2f, 5.6f, 0.27f),
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                var go = Root("StartGantry", mb.ToMesh("StartGantry"), new[] { metal, banner }, ShadowCastingMode.On);
                s.gantry = Save(go);
            }
            // checkpoint arrow board (points along +x of its face)
            {
                var mb = new MeshBuilder(2);
                mb.Cylinder(0, new Vector3(0, 0, 0), new Vector3(0, 1.4f, 0), 0.05f, 0.05f, 6);
                mb.FlatQuad(1, new Vector3(-1.2f, 1.3f, -0.06f), new Vector3(-1.2f, 2.3f, -0.06f), new Vector3(1.2f, 2.3f, -0.06f), new Vector3(1.2f, 1.3f, -0.06f),
                            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                var go = Root("ArrowBoard", mb.ToMesh("ArrowBoard"), new[] { metal, chev }, ShadowCastingMode.On);
                s.arrow = Save(go);
            }
            // police light bar: housing and two lens halves, each with a light
            {
                var housing = GenAssets.Lit("Prop_LightBarHousing", new Color(0.05f, 0.05f, 0.06f), TextureGen.BrushedMetal(), 1f, 0.5f, 0.6f, 0.4f);
                var lensR = GenAssets.Lit("Prop_LensRed", new Color(0.5f, 0.02f, 0.02f), null, 1f, 0f, 0.95f, 1f, new Color(0f, 0f, 0f));
                var lensB = GenAssets.Lit("Prop_LensBlue", new Color(0.02f, 0.06f, 0.5f), null, 1f, 0f, 0.95f, 1f, new Color(0f, 0f, 0f));
                var mb = new MeshBuilder(3);
                mb.Box(0, new Vector3(0, 0.03f, 0), new Vector3(1.2f, 0.06f, 0.3f), 1f);
                mb.Box(1, new Vector3(-0.31f, 0.11f, 0), new Vector3(0.56f, 0.1f, 0.26f), 1f);
                mb.Box(2, new Vector3(0.31f, 0.11f, 0), new Vector3(0.56f, 0.1f, 0.26f), 1f);
                var go = Root("PoliceLightBar", mb.ToMesh("PoliceLightBar"), new[] { housing, lensR, lensB }, ShadowCastingMode.Off);
                var bar = go.AddComponent<LightBar>();
                bar.body = go.GetComponent<MeshRenderer>();
                for (int k = 0; k < 2; k++)
                {
                    var l = new GameObject(k == 0 ? "Red" : "Blue", typeof(Light)).GetComponent<Light>();
                    l.transform.SetParent(go.transform, false);
                    l.transform.localPosition = new Vector3(k == 0 ? -0.35f : 0.35f, 0.3f, 0);
                    l.type = LightType.Point; l.range = 18f; l.intensity = 0f; l.shadows = LightShadows.None;
                    l.color = k == 0 ? new Color(1f, 0.1f, 0.08f) : new Color(0.15f, 0.3f, 1f);
                    if (k == 0) bar.red = l; else bar.blue = l;
                }
                s.lightBar = Save(go);
            }
            return s;
        }

        static GameObject Root(string name, Mesh mesh, Material[] mats, ShadowCastingMode shadows)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = GenAssets.SaveMesh(mesh, "Prop_" + name);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows;
            return go;
        }

        static GameObject Save(GameObject go)
        {
            System.IO.Directory.CreateDirectory(GenAssets.PrefabDir);
            var p = PrefabUtility.SaveAsPrefabAsset(go, $"{GenAssets.PrefabDir}/{go.name}.prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static Texture2D Chevrons()
        {
            const int W = 256, H = 64;
            var px = new Color[W * H];
            var red = new Color(0.8f, 0.06f, 0.04f); var white = new Color(0.95f, 0.95f, 0.92f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)H, v = Mathf.Abs(y / (float)H - 0.5f);
                    bool stripe = Mathf.Repeat(u - v * 0.9f, 1f) < 0.5f;
                    bool edge = y < 3 || y > H - 4 || x < 3 || x > W - 4;
                    px[y * W + x] = edge ? white * 0.8f : stripe ? red : white;
                }
            return TextureGen.WriteRect("Prop_Chevrons", px, W, H, true);
        }

        static Texture2D Chequer()
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    px[y * S + x] = ((x / 16 + y / 16) % 2 == 0) ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.05f, 0.05f, 0.05f);
            return TextureGen.WriteRect("Prop_Chequer", px, S, S, true);
        }
    }
}
