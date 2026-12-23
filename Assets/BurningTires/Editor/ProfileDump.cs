using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Reads a recording made by a development player (-profiler-enable -profiler-log-file x.raw)
    // and prints what the main thread spends its time on: -executeMethod ...ProfileDump.Run -btProfile <raw>
    public static class ProfileDump
    {
        public static void Run()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-btProfile"); string path = a[i + 1];
            ProfilerDriver.LoadProfile(path, false); int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex; int n = 0; float all = 0f;
            var self = new Dictionary<string, float>(); var tree = new Dictionary<string, Vector2>(); var kids = new List<int>();
            for (int f = Mathf.Max(first + 1, last - 240); f < last; f += 4)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false); if (v == null || !v.valid) continue; n++; all += v.frameTimeMs;
                void Walk(int id, string p, int d)
                {
                    var c = new List<int>(); v.GetItemChildren(id, c);
                    foreach (int k in c) { string nm = v.GetItemName(k); float t = v.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime), s = v.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnSelfTime), calls = v.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnCalls); self.TryGetValue(nm, out var o); self[nm] = o + s; string q = p + "/" + nm; if (d < 14 && t > 0.05f) { tree.TryGetValue(q, out var w); tree[q] = w + new Vector2(t, calls); Walk(k, q, d + 1); } else Walk(k, q, d + 1); }
                }
                Walk(v.GetRootItemID(), "", 0);
            }
            // the worker threads together: what the main thread waits for
            var work = new Dictionary<string, Vector2>(); int m = 0;
            for (int f = Mathf.Max(first + 1, last - 200); f < last; f += 20)
            {
                m++;
                for (int th = 1; th < 60; th++)
                {
                    using var r = ProfilerDriver.GetRawFrameDataView(f, th); if (r == null || !r.valid) break; if (!r.threadGroupName.Contains("Job") && !r.threadName.Contains("Render")) continue;
                    for (int k = 0; k < r.sampleCount; k++) { string nm = (r.threadName.Contains("Render") ? "[render] " : "") + r.GetSampleName(k); work.TryGetValue(nm, out var o); work[nm] = o + new Vector2(r.GetSampleTimeMs(k), 1f); }
                }
            }
            var b = new StringBuilder($"[Profile] {path}: frames {first}..{last}, read {n}, average {all / Mathf.Max(1, n):F1} ms\n-- own time\n");
            foreach (var kv in self.OrderByDescending(k => k.Value).Take(32)) b.Append($"{kv.Value / n,7:F2} {kv.Key}\n"); b.Append("-- worker threads, summed, nested\n"); foreach (var kv in work.OrderByDescending(k => k.Value.x).Take(40)) b.Append($"{kv.Value.x / m,7:F2} x{kv.Value.y / m,-6:F0}{kv.Key}\n");
            foreach (var nm in new[] { "Draw Calls Count", "SetPass Calls Count", "Batches Count", "Triangles Count", "Shadow Casters Count", "Visible Skinned Meshes Count" }) using (var v = ProfilerDriver.GetRawFrameDataView(last - 5, 0)) { int id = v.GetMarkerId(nm); if (id != FrameDataView.invalidMarkerId) b.Append($"{nm} = {v.GetCounterValueAsLong(id)}\n"); }
            b.Append("-- tree\n");
            foreach (var kv in tree.Where(k => k.Value.x / n > 0.4f).OrderBy(k => k.Key)) { int d = kv.Key.Count(c => c == '/'); b.Append($"{kv.Value.x / n,7:F2} x{kv.Value.y / n,-6:F0}{new string(' ', d)}{kv.Key.Substring(kv.Key.LastIndexOf('/') + 1)}\n"); }
            System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(path, ".txt"), b.ToString()); Debug.Log("[Profile] written");
        }
    }
}
