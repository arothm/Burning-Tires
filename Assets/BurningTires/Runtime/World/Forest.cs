using System.Collections.Generic;
using BurningTires.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.World
{
    // Draws the terrain's trees in instanced groups. Unity's own terrain trees are drawn one by one
    // with a custom shader (tens of thousands of draw calls); here a group of 500 is one. The terrain
    // keeps the trees themselves, and their colliders.
    [RequireComponent(typeof(Terrain))]
    public class Forest : MonoBehaviour
    {
        const float Cell = 64f; const int Most = 500;
        class Kind { public Mesh near, far; public Material[] mats; public float nearAt, farAt; }
        class Patch { public Vector3 centre; public float radius; public List<Matrix4x4>[] at; }

        Terrain land; Kind[] kinds; readonly List<Patch> patches = new List<Patch>(), active = new List<Patch>();
        List<Matrix4x4>[] near, shade, rest, bare; // per kind: full detail; far with shadows; far; far without the trunk
        readonly Plane[] planes = new Plane[6]; Vector3 lastPos; Vector3 lastDir; float lastFov, timer; bool built;

        void Start()
        {
            land = GetComponent<Terrain>(); var data = land.terrainData; var protos = data.treePrototypes; if (protos.Length == 0) { enabled = false; return; }
            kinds = new Kind[protos.Length]; int K = kinds.Length;
            for (int i = 0; i < K; i++)
            {
                var fs = protos[i].prefab.GetComponentsInChildren<MeshFilter>(true); var a = fs[0]; var b = fs[fs.Length - 1]; bool small = a.sharedMesh.bounds.max.y < 4f;
                kinds[i] = new Kind { near = a.sharedMesh, far = b.sharedMesh, mats = a.GetComponent<MeshRenderer>().sharedMaterials, nearAt = small ? 30f : 62f, farAt = small ? 260f : 1e6f };
            }
            List<Matrix4x4>[] Lists() { var l = new List<Matrix4x4>[K]; for (int i = 0; i < K; i++) l[i] = new List<Matrix4x4>(64); return l; }
            near = Lists(); shade = Lists(); rest = Lists(); bare = Lists();

            var map = new Dictionary<Vector2Int, Patch>(); var o = land.transform.position; var size = data.size;
            foreach (var t in data.treeInstances)
            {
                var p = o + Vector3.Scale(t.position, size); var key = new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                if (!map.TryGetValue(key, out var c)) { c = new Patch { at = new List<Matrix4x4>[K], centre = new Vector3((key.x + 0.5f) * Cell, p.y, (key.y + 0.5f) * Cell) }; map[key] = c; patches.Add(c); }
                (c.at[t.prototypeIndex] ??= new List<Matrix4x4>()).Add(Matrix4x4.TRS(p, Quaternion.Euler(0f, t.rotation * Mathf.Rad2Deg, 0f), new Vector3(t.widthScale, t.heightScale, t.widthScale)));
                c.radius = Mathf.Max(c.radius, Vector3.Distance(p, c.centre) + 14f);
            }
            land.drawTreesAndFoliage = data.detailPrototypes.Length > 0; built = true;
            // the grass is drawn by the terrain as well: only its trees are switched off
            if (land.drawTreesAndFoliage) land.treeDistance = 0f;
        }

        static float Reach => GraphicsOptions.TreeReach;

        bool Seen(Vector3 c, float r, float margin) { for (int i = 0; i < 4; i++) if (planes[i].GetDistanceToPoint(c) < -r - margin) return false; return true; }

        void Collect(Vector3 p, float reach, float shadows)
        {
            for (int i = 0; i < kinds.Length; i++) { near[i].Clear(); shade[i].Clear(); rest[i].Clear(); bare[i].Clear(); }
            foreach (var c in active)
            {
                float d = Vector3.Distance(c.centre, p), r = c.radius; if (d - r > 90f && !Seen(c.centre, r, 6f + d * 0.05f)) continue;
                for (int k = 0; k < kinds.Length; k++)
                {
                    var l = c.at[k]; if (l == null) continue; var q = kinds[k]; if (d - r > q.farAt) continue;
                    if (d - r > q.nearAt) { (d - r < shadows ? shade : d < 700f ? rest : bare)[k].AddRange(l); continue; }
                    foreach (var m in l) { float x = m.m03 - p.x, y = m.m13 - p.y, z = m.m23 - p.z; (x * x + y * y + z * z < q.nearAt * q.nearAt ? near : shadows > 0f ? shade : rest)[k].Add(m); }
                }
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main; float reach = Reach; if (!built || !cam || reach < 1f || Showroom.Active || !land.isActiveAndEnabled) return; var p = cam.transform.position; var f = cam.transform.forward; bool moved = false;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f || (p - lastPos).sqrMagnitude > 2500f) { timer = 0.4f; moved = true; active.Clear(); foreach (var c in patches) { float x = c.centre.x - p.x, z = c.centre.z - p.z; if (x * x + z * z < reach * reach) active.Add(c); } }
            // the lists hold for a few metres and degrees (Seen has that much to spare)
            if (moved || (p - lastPos).sqrMagnitude > 9f || Vector3.Dot(f, lastDir) < 0.9994f || Mathf.Abs(cam.fieldOfView - lastFov) > 1.5f)
            {
                lastPos = p; lastDir = f; lastFov = cam.fieldOfView; GeometryUtility.CalculateFrustumPlanes(cam, planes); Collect(p, reach, Mathf.Min(GraphicsOptions.ShadowReach, 260f));
            }
            for (int k = 0; k < kinds.Length; k++)
            {
                var q = kinds[k]; Draw(q, q.near, near[k], p, 90f, true, 0, null); Draw(q, q.far, shade[k], p, 420f, true, 0, null);
                Draw(q, q.far, rest[k], p, 900f, false, 0, cam); Draw(q, q.far, bare[k], p, reach + 100f, false, 1, cam);
            }
        }

        static void Draw(Kind k, Mesh mesh, List<Matrix4x4> at, Vector3 p, float around, bool shadows, int from, Camera only)
        {
            int n = at.Count; if (n == 0) return;
            for (int s = from; s < mesh.subMeshCount && s < k.mats.Length; s++)
            {
                if (mesh.GetIndexCount(s) == 0) continue;
                var rp = new RenderParams(k.mats[s]) { worldBounds = new Bounds(p, Vector3.one * around * 2f), receiveShadows = shadows, shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, camera = only };
                for (int i = 0; i < n; i += Most) Graphics.RenderMeshInstanced(rp, mesh, s, at, Mathf.Min(Most, n - i), i);
            }
        }
    }
}
