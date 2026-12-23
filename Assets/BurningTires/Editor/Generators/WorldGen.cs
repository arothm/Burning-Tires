using System;
using System.Collections.Generic;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = BurningTires.World.CityLayout;

namespace BurningTires.EditorTools
{
    // Builds the 54 km2 world from its plan (WorldPlan): roads and bridges (RoadGen), city blocks
    // (BlockGen), what stands in the country (SceneryGen), the land (TerrainGen), water, street
    // lamps, shops and location markers. Everything near is sorted into tiles that become scenes
    // of their own (Tiles); the main scene keeps the land, the water, the markers and a plain far
    // version of every building.
    public static class WorldGen
    {
        public static CityLayout Map; public static WorldPlan Plan; public static Transform Root; public static Mats M;
        public static readonly List<Vector3> LampFeet = new List<Vector3>();

        public class Mats
        {
            public Material asphalt, white, yellow, paving, kerb, lawn, concrete, ground, grass, roof, unit, barrier, steel, darkSteel, water, riverbed,
                            lampMetal, lampGlow, lampPool, shop, bark, leaves, needles, parapet;
            public BuildingGen.Mats city;
            public Material amber, dirt, gravel, runway, sea;
        }

        internal static GameObject Static(Transform parent, string name, Mesh mesh, Material[] mats, bool collider, bool shadows = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        // ---------------------------------------------------------------- materials
        public static Mats MakeMaterials()
        {
            var metal = TextureGen.BrushedMetal();
            var m = new Mats
            {
                asphalt = GenAssets.Ground("Asphalt", new Color(1.55f, 1.54f, 1.52f), /* worn asphalt reflects about 7% */ TextureGen.Asphalt(), 1f, 0.7f),
                white = GenAssets.Ground("RoadPaint_White", new Color(0.8f, 0.8f, 0.78f), null, 1f, 0.75f, 1f, 0.3f, 0.6f),
                yellow = GenAssets.Ground("RoadPaint_Yellow", new Color(0.86f, 0.62f, 0.1f), null, 1f, 0.75f, 1f, 0.3f, 0.6f),
                paving = GenAssets.Ground("Paving", Color.white, TextureGen.Paving(), 1f, 0.55f, 0f, 0.5f, 0.5f),
                kerb = GenAssets.Ground("Kerb", new Color(0.85f, 0.84f, 0.82f), TextureGen.Concrete(), 1f, 0.6f, 0f, 0.5f, 0f),
                concrete = GenAssets.Ground("Concrete", new Color(0.82f, 0.8f, 0.77f), TextureGen.Concrete(), 1f, 0.8f, 0f, 0.5f, 0.8f),
                lawn = GenAssets.Lit("Lawn", Color.white, TextureGen.Lawn(), 1f, 0f, 1f, 1f),
                ground = GenAssets.Ground("CityGround", new Color(0.42f, 0.42f, 0.43f), TextureGen.Concrete(), 0.6f, 0.9f),
                grass = GenAssets.Lit("Ground", Color.white, TextureGen.Ground(), 1f, 0f, 1f, 1f),
                roof = GenAssets.Lit("RoofGravel", Color.white, TextureGen.Roof(), 1f, 0f, 1f, 1f),
                unit = GenAssets.Lit("RoofUnit", new Color(0.55f, 0.56f, 0.57f), metal, 0.5f, 1f, 0.6f, 0.6f),
                barrier = GenAssets.Lit("Barrier", Color.white, TextureGen.Barrier(), 1f, 0f, 1f, 1f),
                steel = GenAssets.Lit("BridgeSteel", Color.white, TextureGen.Steel(), 1f, 0.3f, 1f, 1f),
                darkSteel = GenAssets.Lit("DarkSteel", new Color(0.2f, 0.21f, 0.22f), metal, 1f, 1f, 0.55f, 0.5f),
                water = GenAssets.Lit("River", new Color(0.05f, 0.09f, 0.1f), TextureGen.Ripples(), 1f, 0f, 0.95f, 0.6f),
                riverbed = GenAssets.Lit("Riverbed", new Color(0.12f, 0.11f, 0.09f), null, 1f, 0f, 0.1f),
                lampMetal = GenAssets.Lit("LampMetal", new Color(0.12f, 0.13f, 0.14f), metal, 1f, 1f, 0.6f, 0.4f),
                lampGlow = GenAssets.Lit("LampGlow", new Color(0.95f, 0.93f, 0.85f), null, 1f, 0f, 0.9f, 1f, new Color(0.2f, 0.18f, 0.14f)),
                lampPool = GenAssets.Unlit("LampPool", new Color(0f, 0f, 0f, 0f), PoolTexture()),
                shop = GenAssets.Lit("ShopCladding", new Color(0.11f, 0.11f, 0.13f), metal, 2f, 0.3f, 0.6f, 0.4f),
                bark = GenAssets.Lit("Bark", Color.white, TextureGen.Bark(), 1f, 0f, 1f, 1f),
                leaves = GenAssets.Lit("Leaves", Color.white, TextureGen.Leaves(), 1f, 0f, 1f, 1f),
                needles = GenAssets.Lit("Needles", Color.white, TextureGen.Needles(), 3f, 0f, 1f, 1f),
                parapet = GenAssets.Lit("Parapet", new Color(0.6f, 0.6f, 0.58f), TextureGen.Concrete(), 1f, 0f, 1f, 1f),
                dirt = GenAssets.Ground("DirtRoad", Color.white, TextureGen.DirtRoad(), 1f, 0.7f, 0f, 0.6f, 1f),
                gravel = GenAssets.Ground("Shoulder", new Color(0.62f, 0.58f, 0.5f), TextureGen.DirtRoad(), 1f, 0.7f, 0f, 0.6f, 0.7f),
                runway = GenAssets.Ground("RunwayConcrete", new Color(0.62f, 0.62f, 0.6f), TextureGen.Concrete(), 1f, 0.9f),
                sea = GenAssets.Lit("Sea", new Color(0.03f, 0.1f, 0.13f), TextureGen.Ripples(), 1f, 0f, 0.95f, 1f),
                amber = GenAssets.Lit("City_Amber", new Color(0.8f, 0.4f, 0.05f), null, 1f, 0f, 0.8f, 1f, new Color(4f, 1.7f, 0.15f)),
            };
            m.city = BuildingGen.MakeMaterials(m.roof);
            return m;
        }

        static Texture2D PoolTexture()
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
                    px[y * S + x] = new Color(a, a * 0.92f, a * 0.78f, a);
                }
            return TextureGen.WriteRect("LampPool", px, S, S, true, true);
        }

        // ---------------------------------------------------------------- build
        public static CityWorld Build(Mats m, Transform parent, out Tiles tiles)
        {
            M = m; var plan = new WorldPlan { Log = x => Debug.Log("[BurningTires] " + x) }.Run(); Plan = plan; var W = Map = plan.W; CityLayout.Use(W); LampFeet.Clear();
            System.IO.Directory.CreateDirectory(GenAssets.Root.Replace("/Generated", "/Resources") + "/World"); string file = GenAssets.Root.Replace("/Generated", "/Resources") + "/World/map.bytes"; System.IO.File.WriteAllBytes(file, W.Save()); AssetDatabase.ImportAsset(file);
            var root = Root = new GameObject("City").transform; root.SetParent(parent, false);
            var world = root.gameObject.AddComponent<CityWorld>();
            world.water = m.water; world.lampGlow = m.lampGlow; world.lampPool = m.lampPool; world.asphalt = m.asphalt;

            var t = tiles = new Tiles();
            t.Define("Road", new[] { m.asphalt, m.dirt, m.concrete, m.barrier, m.gravel, m.steel, m.darkSteel, m.runway, m.paving, m.kerb }, true);
            t.Define("Marks", new[] { m.white, m.yellow }, false, true, false); t.Define("Walk", new[] { m.paving, m.kerb, m.lawn, m.concrete }); t.Define("Solid", null, true, false); t.Define("Prop", new[] { m.city.prop }, false, true, true, true);
            t.Define("Walls", m.city.walls, false, true, true, true); t.Define("Pool", new[] { m.lampPool }, false, true, false); t.Define("Far Walls", m.city.walls, false, true, false, true, true); t.Define("Far Prop", new[] { m.city.prop }, false, true, false, true, true);
            CityDetailGen.Begin(t); CityDetailGen.Prepare(m.city, m.amber); Models.Prepare(t, m.city); { var lit = new List<Material>(System.Array.FindAll(m.city.walls, x => x != m.roof)) { Models.Glow }; world.facades = lit.ToArray(); } Trees.Prepare(t); TerrainGen.Begin(plan); Step("plan");
            RoadGen.Build(t, plan); Step("roads"); BlockGen.Build(t, plan, m.city); Step("blocks"); SceneryGen.Build(t, plan); Step("scenery"); CityDetailGen.Furnish(W); Step("furniture");
            Water(plan, m, root); Shops(W, m, root, world, t);
            CityDetailGen.Emit(m.city, m.amber); var far = new GameObject("Far").transform; far.SetParent(root, false); Step("detail"); t.Emit(far); AssetDatabase.SaveAssets(); Step("meshes");
            world.lampSpots = RoadGen.Lamps.ToArray();
            var stream = root.gameObject.AddComponent<WorldStream>(); var ks = new List<Vector2Int>(); foreach (var k in t.roots.Keys) ks.Add(new Vector2Int(k.x, k.z)); stream.tiles = ks.ToArray(); var fk = new List<Vector2Int>(); var fg = new List<GameObject>(); foreach (var kv in t.fars) { fk.Add(new Vector2Int(kv.Key.x, kv.Key.z)); fg.Add(kv.Value); } stream.farKeys = fk.ToArray(); stream.farObjects = fg.ToArray();
            Debug.Log($"[BurningTires] World: {t.roots.Count} tiles, {t.fars.Count} far tiles, {world.lampSpots.Length} lamps");
            return world;
        }
        static double last; static void Step(string what) { double n = EditorApplication.timeSinceStartup; if (last > 0) Debug.Log($"[BurningTires] {what}: {n - last:F1} s"); last = n; }

        // ---------------------------------------------------------------- water
        static void Water(WorldPlan P, Mats m, Transform root)
        {
            var W = P.W; var mb = new MeshBuilder(1); float run = 0f; int f = 0; var q = W.river;
            for (int i = 0; i < q.Length; i++)
            {
                var d = (q[Mathf.Min(q.Length - 1, i + 1)] - q[Mathf.Max(0, i - 1)]).normalized; if (i > 0) run += (q[i] - q[i - 1]).magnitude; float w = P.RiverHalf(i / (q.Length - 1f)) + 3f, fall = 0f; foreach (float s in new[] { -1f, 1f }) { var p = q[i] + new Vector2(d.y, -d.x) * s * w; mb.Add(new Vector3(p.x, CityLayout.WaterY + fall, p.y), Vector3.up, new Vector2(run, s * w) / 12f); } if (i > 0) mb.QuadN(0, f + i * 2 - 2, f + i * 2, f + i * 2 + 1, f + i * 2 - 1);
            }
            var river = Static(root, "River", GenAssets.SaveMesh(mb.ToMesh("River"), "World_River"), new[] { m.water }, false, false); river.AddComponent<WaterFlow>();
            var sea = new MeshBuilder(1); const float step = 200f; for (float x = -6000f; x < 6000f; x += step) for (float z = -6000f; z < 0f; z += step) { bool wet = false; for (int a = 0; a <= 2 && !wet; a++) for (int b = 0; b <= 2; b++) if (P.Shore(x + a * step / 2, z + b * step / 2) < 60f) { wet = true; break; } if (!wet) continue; int k = sea.v.Count; foreach (var (a, b) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) }) { var p = new Vector3(x + a * step, CityLayout.WaterY - 0.02f, z + b * step); sea.Add(p, Vector3.up, new Vector2(p.x, p.z) / 16f); } sea.QuadN(0, k, k + 1, k + 2, k + 3); }
            Static(root, "Sea", GenAssets.SaveMesh(sea.ToMesh("Sea"), "World_Sea"), new[] { m.sea }, false, false);
            var lake = new MeshBuilder(1); lake.Disc(0, W.lake, Vector3.up, W.lakeR * 1.35f, 48); for (int i = 0; i < lake.v.Count; i++) lake.uv[i] = new Vector2(lake.v[i].x, lake.v[i].z) / 14f; Static(root, "Lake", GenAssets.SaveMesh(lake.ToMesh("Lake"), "World_Lake"), new[] { m.sea }, false, false);
        }

        // ---------------------------------------------------------------- lamps
        static Mesh[] lampMeshes;
        // a street lamp; its arm reaches along yaw, over the road; pool: where its light falls
        public static void Lamp(Vector3 p, float yaw, int type, Vector3 pool, Tiles t)
        {
            CityDetailGen.PlaceBig("Lamp" + type, () => (GenAssets.SaveMesh(LampMesh(type == 0), "World_Lamp" + type), GenAssets.SaveMesh(LampMesh(type == 0, true), "World_LampFar" + type), new[] { M.lampMetal, M.lampGlow }), 110f, p, Quaternion.Euler(0, yaw, 0), Vector3.one, 8.5f);
            LampFeet.Add(p); CityDetailGen.Solid(p, yaw, new Vector3(0.24f, 5f, 0.24f)); var h = p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 7.7f, 2.3f); RoadGen.Lamps.Add(new Vector4(h.x, h.y, h.z, yaw));
            var c = pool + Vector3.up * 0.035f; const float pr = 6.5f; t.At("Pool", c.x, c.z).FlatQuad(0, c + new Vector3(-pr, 0, -pr), c + new Vector3(-pr, 0, pr), c + new Vector3(pr, 0, pr), c + new Vector3(pr, 0, -pr), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
        }

        // led: slim pole with a flat lantern; sodium: tapered pole with a curved arm and a bowl. Arm along +z.
        static Mesh LampMesh(bool led, bool far = false)
        {
            var mb = new MeshBuilder(2);
            var prof = led
                ? new[] { new Vector2(0.11f, 0f), new Vector2(0.1f, 0.4f), new Vector2(0.075f, 0.5f), new Vector2(0.06f, 7.8f), new Vector2(0.001f, 7.85f) }
                : new[] { new Vector2(0.16f, 0f), new Vector2(0.15f, 0.6f), new Vector2(0.1f, 0.75f), new Vector2(0.065f, 7.6f), new Vector2(0.001f, 7.7f) };
            for (int i = 0; i < prof.Length - 1; i++)
                mb.Cylinder(0, new Vector3(0, prof[i].y, 0), new Vector3(0, prof[i + 1].y, 0), prof[i].x, prof[i + 1].x, far ? 4 : 12, i == 0, i == prof.Length - 2);
            if (led)
            {
                mb.Cylinder(0, new Vector3(0, 7.7f, 0), new Vector3(0, 7.75f, 2.2f), 0.045f, 0.04f, far ? 3 : 8);
                mb.Box(0, new Vector3(0, 7.72f, 2.35f), new Vector3(0.34f, 0.09f, 0.75f));
                mb.Box(1, new Vector3(0, 7.665f, 2.35f), new Vector3(0.28f, 0.02f, 0.62f));
            }
            else
            {
                var arm = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float t = i / 8f; arm.Add(new Vector3(0, 7.5f + Mathf.Sin(t * Mathf.PI * 0.5f) * 0.5f - t * t * 0.25f, t * 2.1f)); }
                mb.Tube(0, arm, 0.045f, far ? 3 : 8, far ? 1 : 2);
                var end = arm[arm.Count - 1];
                mb.Dome(0, end + new Vector3(0, 0.02f, 0.2f), Quaternion.identity, new Vector3(0.28f, 0.16f, 0.36f), 12, 4);
                mb.Disc(1, end + new Vector3(0, -0.01f, 0.2f), Vector3.down, 0.24f, 12, new Vector2(0.5f, 0.5f));
            }
            return mb.ToMesh((led ? "LampLED" : "LampSodium") + (far ? "_far" : ""));
        }

        // ---------------------------------------------------------------- shops and markers
        static void Shops(L W, Mats m, Transform root, CityWorld world, Tiles tiles)
        {
            var markers = new GameObject("Markers").transform; markers.SetParent(root, false);
            world.markers = markers;
            var signs = new List<Material>();
            var ring = GenAssets.SaveMesh(RingMesh(), "World_MarkerRing");
            var beam = GenAssets.SaveMesh(BeamMesh(), "World_MarkerBeam");
            var quad = GenAssets.SaveMesh(QuadMesh(), "World_Quad");
            var beamTex = BeamTexture();
            foreach (var loc in W.locations)
            {
                string key = loc.type == "event" ? "Event_" + loc.ev.diff : "Loc_" + loc.type;
                var mk = new GameObject(loc.id).transform;
                mk.SetParent(markers, false);
                mk.position = new Vector3(loc.x, loc.y + 0.04f, loc.z);
                var ringMat = GenAssets.Unlit("Marker_Ring_" + key, loc.color * 1.6f, null);
                var beamMat = GenAssets.Unlit("Marker_Beam_" + key, loc.color * 0.9f, beamTex);
                string letter = loc.type == "garage" ? "G" : loc.type == "dealer" ? "$" : loc.type == "tuning" ? "T" : null;
                var iconMat = GenAssets.Unlit("Marker_Icon_" + key, Color.white, TextureGen.Icon("Icon_" + key, letter, loc.color), false);
                Child(mk, "Ring", ring, ringMat, Vector3.zero, Vector3.one);
                Child(mk, "Beam", beam, beamMat, Vector3.zero, Vector3.one);
                var icon = Child(mk, "Icon", quad, iconMat, new Vector3(0, 4.2f, 0), Vector3.one * 2.6f);
                var fx = mk.gameObject.AddComponent<MarkerFx>();
                fx.icon = icon.transform; fx.beam = mk.Find("Beam"); fx.color = loc.color;

                if (loc.lot == null || loc.lot.Length < 4) continue;
                // the shop: a glazed pavilion with a lit sign facing the road
                var c = Poly.Centre(loc.lot); var shopRoot = new GameObject("Shop " + loc.id).transform; shopRoot.SetParent(tiles.Root(c.x, c.y), false); BuildingGen.Pavilion(loc, m.city, shopRoot);
                var f0 = loc.lot[0]; var f1 = loc.lot[1]; var out2 = new Vector2((f1 - f0).y, -(f1 - f0).x).normalized; var toRoadW = new Vector3(out2.x, 0, out2.y); var face = (f0 + f1) * 0.5f - out2 * 0.38f;
                string sub = loc.type == "dealer" ? "TIER " + string.Join(" / ", loc.dealer.tiers) + " CARS" : loc.type == "garage" ? "GARAGE" : "TUNING SHOP";
                var signTex = TextureGen.Sign("Sign_" + loc.id, loc.name, sub, loc.color);
                var signMat = GenAssets.Lit("Sign_" + loc.id, Color.white, null, 1f, 0f, 0.6f, 1f, Color.white * 0.8f);
                signMat.SetTexture("_BaseMap", signTex); signMat.SetTexture("_EmissionMap", signTex);
                signs.Add(signMat);
                var sign = Child(shopRoot, "Sign " + loc.id, quad, signMat, new Vector3(face.x, L.Curb + 6.75f, face.y), new Vector3(16f, 4f, 1f));
                sign.transform.rotation = Quaternion.LookRotation(-toRoadW);
            }
            // the shop signs along the streets and the small lamps over them follow the same clock
            signs.Add(m.city.signs); signs.Add(m.city.bulb); signs.Add(Models.Glow);
            world.signs = signs.ToArray();
        }

        static GameObject Child(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // a unit quad in the XY plane facing -z (so LookRotation(dir) shows it to a viewer at +dir... see callers)
        static Mesh QuadMesh()
        {
            var mb = new MeshBuilder(1);
            mb.FlatQuad(0, new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            return mb.ToMesh("Quad");
        }

        static Mesh RingMesh()
        {
            var mb = new MeshBuilder(1);
            mb.Disc(0, Vector3.zero, Vector3.up, 4.2f, 48, new Vector2(0.5f, 0.5f), 3.6f);
            mb.Disc(0, new Vector3(0, 0.005f, 0), Vector3.up, 2.6f, 48, new Vector2(0.5f, 0.5f), 2.45f);
            return mb.ToMesh("MarkerRing");
        }

        static Mesh BeamMesh()
        {
            var mb = new MeshBuilder(1);
            const int seg = 24; const float r = 1.4f, h = 60f;
            int baseIdx = mb.v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Add(d * r, d, new Vector2(i / (float)seg, 0));
                mb.Add(d * r * 0.7f + Vector3.up * h, d, new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++) { int k = baseIdx + i * 2; mb.Quad(0, k, k + 1, k + 3, k + 2); }
            return mb.ToMesh("MarkerBeam");
        }

        static Texture2D BeamTexture()
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = (y + 0.5f) / S;
                    float a = Mathf.Pow(1f - v, 2.2f) * 0.8f;
                    px[y * S + x] = new Color(a, a, a, a);
                }
            return TextureGen.WriteRect("MarkerBeam", px, S, S, true);
        }

        public static Vector3 SpawnPoint(out float yaw)
        {
            var W = CityLayout.Get();
            var home = W.GetLocation("garage-home");
            var p = W.SpawnAt(home, out yaw);
            return p + Vector3.up * 0.6f;
        }
    }
}
