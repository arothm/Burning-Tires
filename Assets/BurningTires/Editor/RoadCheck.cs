using System.Collections.Generic;
using System.IO;
using BurningTires.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Measures every junction of the generated map on its real colliders: steps across the lanes,
    // missing road and ground showing through the paving. Run it after changing roads or terrain:
    // -executeMethod BurningTires.EditorTools.RoadCheck.Run (about two minutes; the report is in the log).
    public static class RoadCheck
    {
        const float StepLimit = 0.12f, Reach = 34f;

        public static void Run()
        {
            var W = new CityLayout();
            W.Load(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/BurningTires/Resources/World/map.bytes").bytes);
            var land = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/BurningTires/Generated/Terrain/Land.asset");
            var tiles = new Dictionary<(int x, int z), List<CityLayout.Node>>();
            foreach (var n in W.nodes)
            {
                if (n.edges.Count < 3) continue;
                var k = (Mathf.FloorToInt(n.p.x / 512f), Mathf.FloorToInt(n.p.z / 512f));
                if (!tiles.TryGetValue(k, out var l)) tiles[k] = l = new List<CityLayout.Node>();
                l.Add(n);
            }
            var found = new List<(float size, string text)>(); int seen = 0, steps = 0, ground = 0;
            foreach (var t in tiles)
            {
                string path = $"Assets/BurningTires/Scenes/Tiles/Tile_{t.Key.x}_{t.Key.z}.unity"; if (!File.Exists(path)) continue;
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single); Physics.SyncTransforms();
                foreach (var n in t.Value)
                {
                    seen++;
                    float step = Steps(W, n, t.Key, out string at); if (step > StepLimit) { steps++; found.Add((step, $"node {n.id} {n.p:F0}: step of {step:F2} m, {at}")); }
                    float over = Ground(land, n, out at); if (over > 0f) { ground++; found.Add((over * 0.1f, $"node {n.id} {n.p:F0}: ground {over:F2} m above the road, {at}")); }
                }
            }
            found.Sort((a, b) => b.size.CompareTo(a.size));
            string report = $"[BurningTires] road check: {seen} junctions, {steps} with a step over {StepLimit * 100f:F0} cm, {ground} with ground through the road";
            for (int i = 0; i < Mathf.Min(40, found.Count); i++) report += "\n" + found[i].text;
            Debug.Log(report);
        }

        static float Road(Vector3 from, float reach, float level)
        {
            float y = float.NaN;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, reach)) if (h.collider.name.StartsWith("Road") && h.normal.y > level && (float.IsNaN(y) || h.point.y > y)) y = h.point.y;
            return y;
        }

        // drives four lines along each road, out of the junction, and compares the height every 25 cm
        static float Steps(CityLayout W, CityLayout.Node n, (int x, int z) tile, out string at)
        {
            float worst = 0f; at = "";
            foreach (int id in n.edges)
            {
                var e = W.edges[id]; if (e.Sky) continue;
                bool atA = e.a == n.id; float far = Mathf.Min((atA ? e.trimA : e.trimB) + 16f, e.len * 0.5f);
                foreach (float off in new[] { -0.32f, -0.17f, 0.17f, 0.32f })
                {
                    float before = float.NaN;
                    for (float s = 0f; s < far; s += 0.25f)
                    {
                        var p = e.At(atA ? s : e.len - s, off * e.w);
                        bool here = Mathf.FloorToInt(p.x / 512f) == tile.x && Mathf.FloorToInt(p.z / 512f) == tile.z;
                        float y = here ? Road(p + Vector3.up * 3f, 6f, -1f) : float.NaN;
                        if (Mathf.Abs(y - before) > worst) { worst = Mathf.Abs(y - before); at = $"{e.kind} {id} at {p:F0}"; }
                        before = y;
                    }
                }
            }
            return worst;
        }

        static float Ground(TerrainData land, CityLayout.Node n, out string at)
        {
            float worst = 0f; at = "";
            for (float gx = -Reach; gx <= Reach; gx += 1f)
                for (float gz = -Reach; gz <= Reach; gz += 1f)
                {
                    float x = n.p.x + gx, z = n.p.z + gz, road = Road(new Vector3(x, n.p.y + 6f, z), 9f, 0.97f); if (float.IsNaN(road)) continue;
                    float over = land.GetInterpolatedHeight(x / land.size.x + 0.5f, z / land.size.z + 0.5f) - 20f - road; // the terrain starts 20 m below sea level
                    if (over > 0.02f && over < 5f && over > worst) { worst = over; at = $"at {x:F0}, {z:F0}"; }
                }
            return worst;
        }
    }
}
