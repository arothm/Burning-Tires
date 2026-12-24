using System.Collections.Generic;
using System.Threading.Tasks;
using BurningTires.World;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The land: one 12 km Unity terrain shaped by the plan (WorldPlan.LandHeight) and cut or
    // filled to meet every road. Seven ground materials are blended by region, height, slope and
    // noise; forests, scrub and grass grow by region.
    public static class TerrainGen
    {
        public const float Size = 12000f, Base = -20f, Height = 640f;
        const int Res = 4097, SplatRes = 2048, GrassRes = 2048;
        const string Dir = GenAssets.Root + "/Terrain";
        static float Smooth(float a, float b, float x) => WorldPlan.Smooth(a, b, x);

        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, System.Collections.Generic.List<Vector2>> Outlines = new System.Collections.Concurrent.ConcurrentDictionary<int, System.Collections.Generic.List<Vector2>>();
        public static void Begin(WorldPlan p) { Outlines.Clear(); }

        // the finished ground at a point: the plan's land, joined to the roads
        public static float HeightAt(WorldPlan P, float x, float z)
        {
            var W = P.W; float land = P.LandHeight(x, z);
            if (Mathf.Abs(x) > CityLayout.HalfX + 60f || Mathf.Abs(z) > CityLayout.HalfZ + 60f) return land;
            if (W.Nearest(x, z, out var h, 130f, float.NaN, e => !e.Sky))
            {
                var e = h.edge; bool walk = (e.region == Region.Suburbs || e.region == Region.Uptown || CityLayout.Urban(e.region)) && (e.kind == RoadKind.Street || e.kind == RoadKind.Avenue); float edge = e.w * 0.5f + (walk ? 2.2f : 0f) + 1.4f;
                // under a bridge the land keeps its own shape
                bool span = e.bridge && (P.RiverDist(h.p.x, h.p.z, out float al) < P.RiverHalf(al) + 6f || P.LandHeight(h.p.x, h.p.z) < h.p.y - 2.2f);
                if (!span)
                {
                    float road = h.p.y - 0.34f, L = 7f + Mathf.Abs(land - road) * 1.7f, t = Smooth(edge, edge + L, h.dist); // cuttings and embankments
                    if (e.kind == RoadKind.Runway || e.kind == RoadKind.Track) t = Smooth(edge + 14f, edge + 14f + L * 1.6f, h.dist);
                    land = Mathf.Lerp(road, land, t);
                }
                else land = Mathf.Min(land, h.p.y - 0.34f + 1.3f * Mathf.Max(0f, h.dist - edge)); // but it never rises above the road: a cliff beside it is cut back
                // the paving of a junction reaches past the roads themselves: keep the ground below all of it
                foreach (bool atA in new[] { true, false })
                {
                    var n = W.nodes[atA ? e.a : e.b]; if ((atA ? h.s : e.len - h.s) > (atA ? e.trimA : e.trimB) + 16f) continue; var o = Outlines.GetOrAdd(n.id, _ => RoadGen.Outline(W, n)); if (o.Count < 3) continue;
                    var p = new Vector2(x, z); float d = float.MaxValue; bool inside = false;
                    for (int i = 0, j = o.Count - 1; i < o.Count; j = i++)
                    {
                        Vector2 u = o[j], v = o[i], uv = v - u; float k = Mathf.Clamp01(Vector2.Dot(p - u, uv) / Mathf.Max(1e-6f, uv.sqrMagnitude)); d = Mathf.Min(d, (u + uv * k - p).magnitude);
                        if ((v.y > z) != (u.y > z) && x < (u.x - v.x) * (z - v.y) / (u.y - v.y) + v.x) inside = !inside;
                    }
                    land = Mathf.Min(land, n.p.y - 0.34f + (inside ? 0f : 0.6f * Mathf.Max(0f, d - 4.5f)));
                }
            }
            var b = W.BlockAt(x, z); if (b != null && b.use != BlockUse.Water) land = Mathf.Min(land, -0.7f); return land;
        }

        public static Terrain Build(Transform parent, WorldPlan P, WorldGen.Mats m)
        {
            var W = P.W; System.IO.Directory.CreateDirectory(Dir); var data = new TerrainData { heightmapResolution = Res }; data.size = new Vector3(Size, Height, Size);
            // on disk first: Unity drops the painted layers of terrain data that is saved afterwards
            string path = Dir + "/Land.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(data, path);
            var hs = new float[Res, Res]; Parallel.For(0, Res, j => { for (int i = 0; i < Res; i++) { float x = -Size / 2 + i * Size / (Res - 1), z = -Size / 2 + j * Size / (Res - 1); hs[j, i] = Mathf.Clamp01((HeightAt(P, x, z) - Base) / Height); } }); data.SetHeights(0, 0, hs);

            var layers = new[] { Layer("Meadow", TextureGen.Ground(), 9f), Layer("Grass", TextureGen.Lawn(), 7f), Layer("Rock", TextureGen.Rock(), 14f), Layer("Sand", TextureGen.Sand(), 5f), Layer("DryEarth", TextureGen.DryEarth(), 11f), Layer("ForestFloor", TextureGen.ForestFloor(), 6f), Layer("Field", TextureGen.Field(), 12f), Layer("Verge", TextureGen.DirtRoad(), 5f) };
            data.terrainLayers = layers; data.alphamapResolution = SplatRes; var al = new float[SplatRes, SplatRes, layers.Length]; float cell = Size / (Res - 1);
            float H(int i, int j) => hs[Mathf.Clamp(j, 0, Res - 1), Mathf.Clamp(i, 0, Res - 1)] * Height + Base;
            Parallel.For(0, SplatRes, j =>
            {
                var w = new float[8]; for (int i = 0; i < SplatRes; i++)
                {
                    float x = -Size / 2 + (i + 0.5f) / SplatRes * Size, z = -Size / 2 + (j + 0.5f) / SplatRes * Size; int hi = Mathf.RoundToInt((x + Size / 2) / cell), hj = Mathf.RoundToInt((z + Size / 2) / cell); float h = H(hi, hj), sx = (H(hi + 1, hj) - H(hi - 1, hj)) / (2 * cell), sz = (H(hi, hj + 1) - H(hi, hj - 1)) / (2 * cell), slope = Mathf.Atan(Mathf.Sqrt(sx * sx + sz * sz)) * Mathf.Rad2Deg;
                    float n = WorldPlan.Fbm(x, z, 160f, 3, 301) * 0.5f + 0.5f, n2 = WorldPlan.Fbm(x, z, 46f, 2, 303) * 0.5f + 0.5f, jx = WorldPlan.Fbm(x, z, 120f, 2, 305) * 70f, jz = WorldPlan.Fbm(x, z, 120f, 2, 307) * 70f; bool inside = Mathf.Abs(x) < CityLayout.HalfX && Mathf.Abs(z) < CityLayout.HalfZ; var reg = inside ? W.RegionAt(x + jx, z + jz) : z > 0 ? x < -1800f ? Region.Canyon : Region.Highlands : x < 0 ? Region.Farmland : Region.Industrial;
                    for (int k = 0; k < 8; k++) w[k] = 0f; float lush = Smooth(0.42f, 0.7f, n);
                    switch (reg)
                    {
                        case Region.Canyon: w[4] = 0.8f; w[0] = 0.25f * lush; break;
                        case Region.Highlands: w[5] = 0.55f + 0.4f * n; w[1] = 0.45f * (1f - n); break;
                        case Region.Farmland: { int fx = Mathf.FloorToInt((x + z * 0.18f) / 190f), fz = Mathf.FloorToInt((z - x * 0.18f) / 260f); float f = WorldPlan.Fbm(fx * 57f + 3f, fz * 91f, 40f, 1, 311) * 0.5f + 0.5f; float u = Mathf.Repeat((x + z * 0.18f) / 190f, 1f), v = Mathf.Repeat((z - x * 0.18f) / 260f, 1f); bool border = u < 0.03f || v < 0.022f; if (border) w[1] = 1f; else if (f < 0.36f) w[6] = 1f; else if (f < 0.6f) w[0] = 1f; else w[1] = 1f; break; }
                        case Region.Airfield: w[0] = 0.6f; w[1] = 0.5f * lush; break;
                        case Region.Beachfront: case Region.Sea: w[3] = 1f; break;
                        case Region.Harbour: case Region.Industrial: w[7] = 0.6f; w[0] = 0.6f * n; break;
                        default: w[1] = 0.55f + 0.4f * lush; w[0] = 0.4f * (1f - lush); break;
                    }
                    // cliffs, high ground, the shore, the edges of the roads
                    float rock = Mathf.Clamp01(Smooth(reg == Region.Canyon ? 23f : 29f, reg == Region.Canyon ? 34f : 42f, slope + (n2 - 0.5f) * 12f) + Smooth(230f, 330f, h + (n - 0.5f) * 60f)), sand = inside || z < 0 ? Smooth(130f, 60f, P.Shore(x, z) + (n2 - 0.5f) * 40f) * Smooth(9f, 3f, h) : 0f; float dl = Mathf.Sqrt((x - W.lake.x) * (x - W.lake.x) + (z - W.lake.z) * (z - W.lake.z)); if (dl < W.lakeR * 1.5f) sand = Mathf.Max(sand, Smooth(5f, 1f, h - WorldPlan.LakeLevel)); if (h < 0.4f && P.RiverDist(x, z, out float ra) < P.RiverHalf(ra) + 22f) sand = Mathf.Max(sand, 0.7f);
                    float verge = 0f; if (inside && W.Nearest(x, z, out var hit, 26f, float.NaN, e => !e.Sky)) verge = Smooth(hit.edge.w * 0.5f + 6.5f, hit.edge.w * 0.5f + 1f, hit.dist + (n2 - 0.5f) * 5f) * 0.85f;
                    float rest = 0f; for (int k = 0; k < 8; k++) rest += w[k]; float keep = (1f - rock) * (1f - sand) * (1f - verge) / Mathf.Max(1e-4f, rest); for (int k = 0; k < 8; k++) w[k] *= keep; w[2] += rock * (1f - verge) * (1f - sand); w[3] += sand * (1f - verge); w[7] += verge; for (int k = 0; k < 8; k++) al[j, i, k] = w[k];
                }
            });
            data.SetAlphamaps(0, 0, al);

            // ---- trees: pine forest, scrub in the canyon, copses between the fields
            var kinds = new (int sp, int look)[] { (TreeGen.Pine, 0), (TreeGen.Pine, 1), (TreeGen.Oak, 0), (TreeGen.Oak, 2), (TreeGen.Birch, 0), (TreeGen.Shrub, 0), (TreeGen.Shrub, 2), (TreeGen.Poplar, 0) }; var protos = new List<TreePrototype>(); foreach (var (sp, look) in kinds) protos.Add(new TreePrototype { prefab = TreePrefab(sp, look) }); data.treePrototypes = protos.ToArray();
            var trees = new List<TreeInstance>(); var rng = new System.Random(77); float Rn() => (float)rng.NextDouble(); const float grid = 11f; int nx = (int)(Size * 0.94f / grid);
            for (int a = 0; a < nx; a++) for (int c = 0; c < nx; c++)
            {
                float x = (a - nx / 2 + Rn()) * grid, z = (c - nx / 2 + Rn()) * grid; bool inside = Mathf.Abs(x) < CityLayout.HalfX && Mathf.Abs(z) < CityLayout.HalfZ; if (!inside && (Rn() > 0.22f || P.Shore(x, z) < 0f)) continue; var reg = inside ? W.RegionAt(x, z) : z > 0 ? x < -1800f ? Region.Canyon : Region.Highlands : Region.Farmland; float f = WorldPlan.Fbm(x, z, 420f, 3, 321), u = Rn(); int kind; float s = 0.8f + Rn() * 0.5f;
                switch (reg)
                {
                    case Region.Highlands: if (u > 0.5f + f * 0.45f) continue; kind = Rn() < 0.85f ? (Rn() < 0.5f ? 0 : 1) : Rn() < 0.6f ? 4 : 5; break;
                    case Region.Canyon: if (u > 0.13f + f * 0.12f) continue; kind = Rn() < 0.86f ? 6 : 1; s *= kind == 6 ? 1.5f : 0.7f; break;
                    case Region.Farmland: if (u > (f > 0.42f ? 0.5f : 0.012f)) continue; kind = Rn() < 0.62f ? 2 : Rn() < 0.5f ? 4 : 5; break;
                    case Region.Suburbs: case Region.Uptown: if (u > (f > 0.2f ? 0.3f : 0.07f)) continue; kind = Rn() < 0.45f ? 2 : Rn() < 0.35f ? 4 : Rn() < 0.4f ? 0 : 5; break;
                    case Region.Airfield: if (u > (f > 0.45f ? 0.25f : 0.02f) || W.RegionAt(x + 200, z) != reg) continue; kind = Rn() < 0.6f ? 5 : 2; break;
                    case Region.Downtown: case Region.OldTown: case Region.Industrial: if (u > 0.05f) continue; kind = Rn() < 0.5f ? 2 : 5; break;
                    default: continue;
                }
                float nxz = (x + Size / 2) / Size, nz = (z + Size / 2) / Size, h = data.GetInterpolatedHeight(nxz, nz) + Base; if (h < 0.6f && reg != Region.Downtown && reg != Region.OldTown && reg != Region.Industrial || h > 330f || data.GetSteepness(nxz, nz) > (kind == 6 ? 40f : 33f)) continue; if (P.Shore(x, z) < 130f || P.RiverDist(x, z, out float ral) < P.RiverHalf(ral) + 9f || new Vector2(x - W.lake.x, z - W.lake.z).magnitude < W.lakeR * 1.32f) continue;
                if (inside) { if (W.BlockAt(x, z) != null || W.Nearest(x, z, out var hit, 60f) && hit.dist < hit.edge.w * 0.5f + (hit.edge.kind == RoadKind.Track || hit.edge.kind == RoadKind.Runway ? 34f : kind >= 5 && kind <= 6 ? 4.5f : 6.5f) || SceneryGen.Occupied(x, z, 2.4f) || !RoadGen.Free(W, new Vector3(x, h, z), 4.5f)) continue; }
                trees.Add(new TreeInstance { position = new Vector3(nxz, (h - Base - 0.12f) / Height, nz), prototypeIndex = kind, widthScale = s, heightScale = s * (0.9f + Rn() * 0.25f), rotation = Rn() * 6.2832f, color = Color.white, lightmapColor = Color.white });
            }
            data.SetTreeInstances(trees.ToArray(), false);

            // ---- grass near the camera (its density follows the options)
            var tuft = GrassPrefab(); data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode); data.SetDetailResolution(GrassRes, 32);
            DetailPrototype Tuft(GameObject g, float lo, float hi) => new DetailPrototype { prototype = g, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit, minWidth = lo, maxWidth = hi, minHeight = lo, maxHeight = hi, noiseSpread = 0.3f, healthyColor = Color.white, dryColor = Color.white, density = 1f, alignToGround = 0.6f, positionJitter = 1f };
            data.detailPrototypes = new[] { Tuft(tuft.green, 0.7f, 1.35f), Tuft(tuft.dry, 0.7f, 1.4f) }; var g0 = new int[GrassRes, GrassRes]; var g1 = new int[GrassRes, GrassRes];
            Parallel.For(0, GrassRes, j => { for (int i = 0; i < GrassRes; i++) { float x = -Size / 2 + (i + 0.5f) / GrassRes * Size, z = -Size / 2 + (j + 0.5f) / GrassRes * Size; if (Mathf.Abs(x) > CityLayout.HalfX || Mathf.Abs(z) > CityLayout.HalfZ) continue; float green = al[j, i, 0] * 0.8f + al[j, i, 1] + al[j, i, 5] * 0.45f, dry = al[j, i, 4] * 0.5f + al[j, i, 0] * 0.35f; if (green + dry < 0.25f || W.BlockAt(x, z) != null) continue; if (W.Nearest(x, z, out var hit, 30f) && hit.dist < hit.edge.w * 0.5f + 5.4f) continue; float n = WorldPlan.Fbm(x, z, 24f, 2, 331) * 0.5f + 0.5f; g0[j, i] = Mathf.RoundToInt(green * 11f * (0.4f + n)); g1[j, i] = Mathf.RoundToInt(dry * 8f * (0.3f + n)); } });
            data.SetDetailLayer(0, 0, 0, g0); data.SetDetailLayer(0, 0, 1, g1);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/TerrainLit.mat"); if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(mat, Dir + "/TerrainLit.mat"); } mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_MASKMAP"); mat.enableInstancing = true;
            var go = Terrain.CreateTerrainGameObject(data); go.name = "Land"; if (parent) go.transform.SetParent(parent, false); go.transform.position = new Vector3(-Size / 2, Base, -Size / 2);
            var terrain = go.GetComponent<Terrain>(); terrain.materialTemplate = mat; terrain.drawInstanced = true; terrain.heightmapPixelError = 4f; terrain.basemapDistance = 1100f; terrain.treeDistance = 1800f; terrain.treeBillboardDistance = 1800f; terrain.treeMaximumFullLODCount = 600; terrain.detailObjectDistance = 95f; terrain.detailObjectDensity = 1f; terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; terrain.groupingID = 1;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic); AssetDatabase.SaveAssets(); Debug.Log($"[BurningTires] Land: {trees.Count} trees");
            var back = data.GetAlphamaps(0, 0, SplatRes, SplatRes); var share = new float[layers.Length]; for (int j = 0; j < SplatRes; j += 8) for (int i = 0; i < SplatRes; i += 8) for (int k = 0; k < share.Length; k++) share[k] += back[j, i, k] * 64f / (SplatRes * (float)SplatRes);
            string sum = ""; for (int k = 0; k < share.Length; k++) sum += $" {layers[k].name.Substring(6)} {share[k]:P0}"; if (share[0] > 0.98f) Debug.LogError("[BurningTires] the ground's layers were lost"); else Debug.Log("[BurningTires] Land layers:" + sum); return terrain;
        }

        static TerrainLayer Layer(string name, TextureGen.Set set, float tile)
        {
            string path = Dir + "/Layer_" + name + ".terrainlayer"; var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path); if (!l) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            l.diffuseTexture = set.albedo; l.normalMapTexture = set.normal; l.maskMapTexture = set.mask; l.tileSize = new Vector2(tile, tile); l.normalScale = 1f;
            // mask: R metallic, G occlusion, A smoothness (B height unused)
            l.maskMapRemapMin = Vector4.zero; l.maskMapRemapMax = Vector4.one; l.smoothness = 1f; l.metallic = 0f; EditorUtility.SetDirty(l); return l;
        }

        static GameObject TreePrefab(int species, int look)
        {
            var (near, far, mats) = Trees.Model(species, look); var go = new GameObject($"LandTree{species}_{look}"); var rs = new Renderer[2];
            for (int lod = 0; lod < 2; lod++) { var l = new GameObject("LOD" + lod, typeof(MeshFilter), typeof(MeshRenderer)); l.transform.SetParent(go.transform, false); l.GetComponent<MeshFilter>().sharedMesh = lod == 0 ? near : far; var mr = l.GetComponent<MeshRenderer>(); mr.sharedMaterials = mats; if (lod == 1) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rs[lod] = mr; }
            var lg = go.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(species == TreeGen.Shrub ? 0.05f : 0.16f, new[] { rs[0] }), new LOD(species == TreeGen.Shrub ? 0.012f : 0.006f, new[] { rs[1] }) }); if (species != TreeGen.Shrub) { var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.28f; cc.height = 5f; cc.center = new Vector3(0, 2.3f, 0); }
            System.IO.Directory.CreateDirectory(GenAssets.PrefabDir); var prefab = PrefabUtility.SaveAsPrefabAsset(go, GenAssets.PrefabDir + $"/LandTree{species}_{look}.prefab"); Object.DestroyImmediate(go); return prefab;
        }

        static (GameObject green, GameObject dry) GrassPrefab()
        {
            var mb = new MeshBuilder(1) { packColours = true }; for (int k = 0; k < 3; k++) { var d = Quaternion.Euler(0, k * 60f, 0) * Vector3.right * 0.42f; mb.tint = new Color(k / 2f, 0f, 0.55f, 1f); int f = mb.Add(-d, Vector3.up, new Vector2(0, 0)); mb.Add(d, Vector3.up, new Vector2(1, 0)); mb.tint = new Color(k / 2f, 1f, 1f, 1f); mb.Add(d + Vector3.up * 0.46f, Vector3.up, new Vector2(1, 1)); mb.Add(-d + Vector3.up * 0.46f, Vector3.up, new Vector2(0, 1)); mb.Quad(0, f, f + 1, f + 2, f + 3); }
            var mesh = GenAssets.SaveMesh(mb.ToMesh("GrassTuft"), "GrassTuft"); var tex = FoliageTex.Grass(); GameObject One(string n, Color a, Color b) { var m = GenAssets.Custom(n, "BurningTires/Foliage", tex.Item1); m.SetTexture("_BumpMap", tex.Item2); m.SetColor("_Tint", a); m.SetColor("_Tint2", b); m.SetFloat("_Cutoff", 0.35f); m.SetFloat("_Through", 0.5f); m.SetFloat("_Smoothness", 0.2f); EditorUtility.SetDirty(m); var go = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); go.GetComponent<MeshFilter>().sharedMesh = mesh; var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var p = PrefabUtility.SaveAsPrefabAsset(go, GenAssets.PrefabDir + $"/{n}.prefab"); Object.DestroyImmediate(go); return p; }
            return (One("Grass_Green", new Color(0.5f, 0.62f, 0.4f), new Color(0.72f, 0.8f, 0.5f)), One("Grass_Dry", new Color(1f, 0.82f, 0.62f), new Color(1.3f, 1.1f, 0.8f)));
        }
    }
}
