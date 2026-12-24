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

        // Everything solid that stands on a road's lanes: signals, lamps, trees and street furniture of every tile.
        // -executeMethod BurningTires.EditorTools.RoadCheck.Obstacles (about a minute)
        public static void Obstacles()
        {
            var W = new CityLayout();
            W.Load(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/BurningTires/Resources/World/map.bytes").bytes);
            var all = new SortedDictionary<string, (int n, int on, int paved)>(); var found = new List<(float depth, string text)>(); int tiles = 0;
            var land = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/BurningTires/Generated/Terrain/Land.asset"); var hits = new Dictionary<Vector2Int, string>(); int casts = 0;
            void Look(string name, Vector3 p)
            {
                all.TryGetValue(name, out var c); c.n++;
                if (W.OnLanes(p, 0.15f, out var h)) { c.on++; if (name.EndsWith("Cone")) { all[name] = c; return; } /* the roadworks */ float depth = h.edge.w * 0.5f - h.dist; found.Add((depth, $"{name} at {p.x:F1}, {p.z:F1}: {depth:F1} m into {h.edge.kind} {h.edge.id}, {Mathf.Min(h.s, h.edge.len - h.s):F0} m from its end")); }
                else if (RoadGen.OnJunction(W, p, out var near, name == "GuardRail" ? 0.9f : 0f)) { c.paved++; found.Add((0f, $"{name} at {p.x:F1}, {p.z:F1}: on the corner of junction {near.id}")); }
                all[name] = c; if (name == "GuardRail" || name.EndsWith("Cone") || name.StartsWith("Building")) return;
                float line = RoadGen.RaceLine(W, p); if ((name == "Planter" || name == "Cabinet" || name == "PostBox" || name.StartsWith("Shelter")) && RoadGen.RaceTurn(W, p)) found.Add((0f, $"{name} at {p.x:F1}, {p.z:F1}: beside a corner of a race"));
                if (line < 3.5f) found.Add((3.5f - line, $"{name} at {p.x:F1}, {p.z:F1}: {line:F1} m from a race's line"));
            }
            foreach (var path in Directory.GetFiles("Assets/BurningTires/Scenes/Tiles", "*.unity"))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); tiles++; Physics.SyncTransforms();
                var part = Path.GetFileNameWithoutExtension(path).Split('_'); Sweep(int.Parse(part[1]), int.Parse(part[2]));
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var cd in root.GetComponentsInChildren<CityDetail>(true))
                        foreach (var cell in cd.cells) foreach (var g in cell.groups)
                        {
                            var mesh = cd.pieces[g.piece].mesh; string name = mesh ? mesh.name.Replace("Piece_", "") : "?"; if (Flat(name)) continue;
                            foreach (var m in g.at) { var p = (Vector3)m.GetColumn(3); Look(name, p); }
                        }
                    foreach (var sp in root.GetComponentsInChildren<StreetProp>(true)) Look("loose " + sp.name, sp.transform.position);
                }
            }
            // drives a ball as wide as a pole's gap down every metre of lane in the tile, on the real colliders
            void Sweep(int tx, int tz)
            {
                foreach (var e in W.edges)
                    for (float s = 0f; s < e.len - 0.5f; s += 4f)
                    {
                        var m = e.At(s); if (Mathf.FloorToInt(m.x / 512f) != tx || Mathf.FloorToInt(m.z / 512f) != tz) continue;
                        float half = (e.Sky ? Mathf.Min(6.1f, e.w * 0.5f) : e.w * 0.5f) - 0.7f, middle = e.kind == RoadKind.Boulevard ? 3.1f : e.kind == RoadKind.Motorway ? 1.2f : 0f;
                        for (float o = -half; o <= half; o += 0.6f)
                        {
                            if (Mathf.Abs(o) < middle) continue; var a = e.At(s, o) + Vector3.up; var d = e.At(Mathf.Min(e.len, s + 4f), o) + Vector3.up - a; casts++;
                            if (!Physics.SphereCast(a, 0.35f, d.normalized, out var h, d.magnitude, ~0, QueryTriggerInteraction.Ignore) || h.collider is TerrainCollider || !W.OnLanes(h.point + Vector3.down, 0.2f, out _)) continue;
                            if (h.collider.name.StartsWith("Road") && W.Nearest(h.point.x, h.point.z, out var sky, 9f, float.NaN, x => x.Sky) && sky.dist < 9f && sky.p.y < 6.5f) continue; // the skyway's ramps come down in the middle of the boulevards
                            hits[new Vector2Int(Mathf.RoundToInt(h.point.x / 3f), Mathf.RoundToInt(h.point.z / 3f))] = $"{h.collider.name} at {h.point.x:F1}, {h.point.y:F1}, {h.point.z:F1} on {e.kind} {e.id}, {o:F1} m from its middle, {s:F0} of {e.len:F0} m";
                        }
                    }
            }
            // the terrain against every road, not only at the junctions
            var covered = new Dictionary<Vector2Int, (float over, string text)>();
            if (land) foreach (var e in W.edges)
            {
                if (e.Sky) continue;
                for (float s = 0f; s <= e.len; s += 2f) for (float o = -e.w * 0.5f; o <= e.w * 0.5f; o += 1f)
                {
                    var p = e.At(s, o); float over = land.GetInterpolatedHeight(p.x / land.size.x + 0.5f, p.z / land.size.z + 0.5f) + TerrainGen.Base - p.y; if (over < 0.02f) continue;
                    var k = new Vector2Int(Mathf.RoundToInt(p.x / 30f), Mathf.RoundToInt(p.z / 30f)); if (!covered.TryGetValue(k, out var c) || over > c.over) covered[k] = (over, $"{over:F2} m of land over {e.kind} {e.id} at {p.x:F0}, {p.y:F0}, {p.z:F0}, {s:F0} of {e.len:F0} m");
                }
            }
            if (land) foreach (var t in land.treeInstances) Look("Forest", Vector3.Scale(t.position, land.size) + new Vector3(-land.size.x * 0.5f, TerrainGen.Base, -land.size.z * 0.5f));
            found.Sort((a, b) => b.depth.CompareTo(a.depth));
            var report = new System.Text.StringBuilder($"[BurningTires] obstacle check: {tiles} tiles, {found.Count} things on the lanes");
            foreach (var kv in all) if (kv.Value.on + kv.Value.paved > 0 || kv.Key == "Signal" || kv.Key.StartsWith("World_Lamp")) report.Append($"\n  {kv.Key}: {kv.Value.on} on lanes, {kv.Value.paved} on a junction's corner, of {kv.Value.n}");
            for (int i = 0; i < Mathf.Min(60, found.Count); i++) report.Append("\n    " + found[i].text);
            var lands = new List<(float over, string text)>(covered.Values); lands.Sort((a, b) => b.over.CompareTo(a.over)); report.Append($"\n  land over the roads: {lands.Count} places"); for (int i = 0; i < Mathf.Min(40, lands.Count); i++) report.Append("\n    " + lands[i].text);
            report.Append($"\n  swept lanes: {casts} casts, {hits.Count} places where something solid is in the way"); int shown = 0; foreach (var h in hits.Values) if (shown++ < 60) report.Append("\n    " + h);
            Debug.Log(report.ToString());
        }
        // lies in the road or hangs above it
        static bool Flat(string name) => name.EndsWith("Manhole") || name.EndsWith("Drain") || name.EndsWith("TunnelLight");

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
