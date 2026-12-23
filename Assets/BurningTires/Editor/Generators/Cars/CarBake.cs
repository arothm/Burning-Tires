using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BurningTires.EditorTools
{
    public static partial class CarGen
    {
        // The paint's maps for a modelled car: darkness in gaps, arches and under the body measured
        // with rays against the finished car standing on the ground, and road dirt along the sills.
        public static TextureGen.Set BakePaint(Model M, List<Model.Part> parts, Mesh wheelF, Mesh wheelR)
        {
            int N = M.Traffic ? 512 : 1024; const int Rays = 96; const float Reach = 0.7f;
            var B = M.B; var root = new GameObject("Bake"); var off = new Vector3(0, -300, 0); root.transform.position = off;
            void Col(Mesh m, Vector3 at, bool mirror = false) { var g = new GameObject("c"); g.transform.SetParent(root.transform, false); g.transform.localPosition = at; if (mirror) g.transform.localScale = new Vector3(-1, 1, 1); g.AddComponent<MeshCollider>().sharedMesh = m; }
            foreach (var q in parts) Col(q.mesh, q.pivot);
            for (int i = 0; i < 4; i++) Col(i < 2 ? wheelF : wheelR, new Vector3((i % 2 == 0 ? -1 : 1) * B.TrackAt(i < 2) * 0.5f, B.RadiusAt(i < 2), B.axleShift + (i < 2 ? 0.5f : -0.5f) * B.wheelbase), i % 2 == 0);
            var ground = new GameObject("g").AddComponent<BoxCollider>(); ground.transform.SetParent(root.transform, false); ground.size = new Vector3(20, 1, 20); ground.center = new Vector3(0, -0.5f, 0);
            bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; Physics.SyncTransforms();

            var dirs = new Vector3[Rays]; for (int i = 0; i < Rays; i++) { float r = Mathf.Sqrt((i + 0.5f) / Rays), a = i * 2.399963f; dirs[i] = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), Mathf.Sqrt(1f - r * r)); } // more rays near the normal
            var ao = new float[N * N]; var dirt = new float[N * N]; var set = new bool[N * N];
            var from = new List<Vector3>(); var to = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (var q in parts)
            {
                if (q.mesh.subMeshCount <= PAINT) continue; var v = q.mesh.vertices; var n = q.mesh.normals; var uv = q.mesh.uv; int b0 = from.Count;
                for (int i = 0; i < v.Length; i++) { from.Add(v[i] + q.pivot); to.Add(n[i]); uvs.Add(uv[i]); }
                foreach (int i in q.mesh.GetTriangles(PAINT)) tris.Add(i + b0);
            }
            // which point of the surface each texel shows, on a grid of 256 (2 cm)
            int H = 256; var at = new Vector3[H * H]; var face = new Vector3[H * H]; var hit = new bool[H * H]; var used = new List<int>();
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2]; if (from[a].x + from[b].x + from[c].x < 0f) continue;
                Vector2 A = uvs[a] * H, C1 = uvs[b] * H, C2 = uvs[c] * H; float d = (C1.x - A.x) * (C2.y - A.y) - (C2.x - A.x) * (C1.y - A.y); if (Mathf.Abs(d) < 1e-6f) continue;
                int x0 = Mathf.Max(0, (int)(Mathf.Min(A.x, Mathf.Min(C1.x, C2.x)) - 1)), x1 = Mathf.Min(H - 1, (int)(Mathf.Max(A.x, Mathf.Max(C1.x, C2.x)) + 1)), y0 = Mathf.Max(0, (int)(Mathf.Min(A.y, Mathf.Min(C1.y, C2.y)) - 1)), y1 = Mathf.Min(H - 1, (int)(Mathf.Max(A.y, Mathf.Max(C1.y, C2.y)) + 1));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f - A.x, py = y + 0.5f - A.y, u = (px * (C2.y - A.y) - (C2.x - A.x) * py) / d, w = ((C1.x - A.x) * py - px * (C1.y - A.y)) / d; int k = y * H + x;
                        if (hit[k] || u < -0.001f || w < -0.001f || u + w > 1.001f) continue;
                        hit[k] = true; used.Add(k); at[k] = from[a] + (from[b] - from[a]) * u + (from[c] - from[a]) * w; face[k] = (to[a] + (to[b] - to[a]) * u + (to[c] - to[a]) * w).normalized;
                    }
            }
            var occ = new float[H * H];
            for (int side = 0; side < (M.OneSided ? 2 : 1); side++)
            using (var rays = new NativeArray<RaycastCommand>(used.Count * Rays, Allocator.TempJob)) using (var hits = new NativeArray<RaycastHit>(used.Count * Rays, Allocator.TempJob))
            {
                var cmd = rays; var query = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, true);
                for (int i = 0; i < used.Count; i++) { var n = face[used[i]]; var o = at[used[i]]; if (side == 1) { n.x = -n.x; o.x = -o.x; } var rot = Quaternion.FromToRotation(Vector3.forward, n); o += off + n * 0.004f; for (int k = 0; k < Rays; k++) cmd[i * Rays + k] = new RaycastCommand(o, rot * dirs[k], query, Reach); }
                RaycastCommand.ScheduleBatch(rays, hits, 256).Complete();
                for (int i = 0; i < used.Count; i++) { float s = 0f; for (int k = 0; k < Rays; k++) { var h = hits[i * Rays + k]; s += h.colliderEntityId != default ? Mathf.Sqrt(h.distance / Reach) : 1f; } occ[used[i]] = Mathf.Max(occ[used[i]], Mathf.Clamp01(s / Rays)); }
            }
            // evened out over neighbours, then into the full map with the road dirt
            var soft = new float[H * H]; foreach (int k in used) { int x = k % H, y = k / H; float s = 0f, g = 0f; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= H || yy >= H || !hit[yy * H + xx]) continue; float w = (dx == 0 ? 2 : 1) * (dy == 0 ? 2 : 1); s += occ[yy * H + xx] * w; g += w; } soft[k] = s / g; }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float fx = (x + 0.5f) * H / N - 0.5f, fy = (y + 0.5f) * H / N - 0.5f; int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy); float s = 0f, g = 0f; Vector3 p = Vector3.zero;
                    for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) { int xx = x0 + dx, yy = y0 + dy; if (xx < 0 || yy < 0 || xx >= H || yy >= H) continue; int q = yy * H + xx; if (!hit[q]) continue; float w = (dx == 0 ? 1f - (fx - x0) : fx - x0) * (dy == 0 ? 1f - (fy - y0) : fy - y0) + 1e-4f; s += soft[q] * w; p += at[q] * w; g += w; }
                    if (g < 1e-3f) continue; int k = y * N + x; p /= g; ao[k] = s / g; set[k] = true;
                    float z = p.z - B.axleShift, behind = Mathf.Max(Field.Bell(z - B.wheelbase / 2 + 0.52f, 0.22f), Field.Bell(z + B.wheelbase / 2 + 0.5f, 0.2f)); dirt[k] = Field.Step(0.62f, 0.2f, p.y) * (0.35f + 0.65f * behind);
                }
            Physics.queriesHitBackfaces = back; Object.DestroyImmediate(root);
            // spread into the empty texels, so nothing bleeds in from the background
            for (int pass = 0; pass < 24; pass++)
            {
                var was = (bool[])set.Clone();
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        int k = y * N + x; if (was[k]) continue; float s = 0f, e = 0f; int c = 0;
                        for (int j = 0; j < 4; j++) { int xx = x + (j == 0 ? 1 : j == 1 ? -1 : 0), yy = y + (j == 2 ? 1 : j == 3 ? -1 : 0); if (xx < 0 || yy < 0 || xx >= N || yy >= N) continue; int q = yy * N + xx; if (was[q]) { s += ao[q]; e += dirt[q]; c++; } }
                        if (c > 0) { ao[k] = s / c; dirt[k] = e / c; set[k] = true; }
                    }
            }
            var albedo = new Color[N * N]; var mask = new Color[N * N]; var normal = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int k = y * N + x; float n = TextureGen.Fbm(x / (float)N, y / (float)N, 10, 4, 77) * 0.5f + 0.5f, g = set[k] ? dirt[k] * CarShape.Smooth(0.25f, 0.8f, n) : 0f, o = set[k] ? ao[k] : 1f;
                    albedo[k] = Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.52f), g * 0.32f); mask[k] = new Color(0.28f, Mathf.Lerp(0.25f, 1f, o), 0f, 0.62f * (1f - 0.4f * g));
                    if (M.Worn > 0f && set[k])
                    {
                        // an old car: dull and dusty all over, with light rust that starts at the lower edges
                        float dust = M.Worn * (0.25f + 0.75f * dirt[k]) * CarShape.Smooth(0.2f, 0.7f, n), r = M.Worn * CarShape.Smooth(0.60f, 0.72f, (TextureGen.Fbm(x / (float)N, y / (float)N, 28, 5, 131) * 0.5f + 0.5f) + 0.16f * dirt[k] + 0.10f * (1f - o) - 0.04f);
                        albedo[k] = Color.Lerp(Color.Lerp(albedo[k], new Color(0.60f, 0.55f, 0.47f), dust * 0.55f), new Color(0.33f, 0.17f, 0.09f), r); mask[k] = new Color(mask[k].r * (1f - r), mask[k].g, 0f, Mathf.Lerp(mask[k].a * (1f - 0.55f * dust), 0.12f, r));
                    } normal[k] = new Color(0.5f, 0.5f, 1f, 1f);
                }
            string id = M.spec.id;
            return new TextureGen.Set { albedo = TextureGen.Write($"Body_{id}_Albedo", albedo, N, true, false, false), normal = TextureGen.Write($"Body_{id}_Normal", normal, N, false, true, false), mask = TextureGen.Write($"Body_{id}_Mask", mask, N, false, false, false) };
        }
    }
}
