using System;
using System.Collections.Generic;
using BurningTires.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.World
{
    // Draws the small and repeated geometry of one tile. Everything that repeats (balconies,
    // awnings, street furniture, trees, houses) exists once as a mesh and is drawn with GPU
    // instancing from per-cell lists of places; what is unique to a building (cornices, signs) is
    // a small merged mesh per cell. Cells switch on by distance in three bands (street furniture,
    // building details, trees and houses), following the "Level of Details" option, and pieces
    // with a far mesh change to it with distance.
    public class CityDetail : MonoBehaviour
    {
        [Serializable] public class Piece { public Mesh mesh, far; public float farAt; public Material[] mats; public bool shadows = true; }
        [Serializable] public class Group { public int piece; public Matrix4x4[] at; }
        [Serializable] public class Cell { public GameObject go; public Vector3 centre; public float top; public int band; public Group[] groups; }

        public Piece[] pieces;
        public Cell[] cells;
        public Material[] materials;   // by submesh: prop, signs, bulb, amber
        public Material amber;         // the flashing lamps of the traffic signals
        float timer; static Color amberBase; static int amberUsers, amberFrame;
        readonly List<Cell> active = new List<Cell>();
        List<Matrix4x4>[] batch; // two per piece: near and far
        static readonly Plane[] planes = new Plane[6]; static int planeFrame = -1;

        // metres from a cell's middle: street furniture, building details, trees and houses
        static Vector3 Reach
        {
            get
            {
                int l = GraphicsOptions.Settings == null ? 2 : Mathf.Clamp(GraphicsOptions.Settings.lod, 0, 3);
                if (Application.isMobilePlatform) return l switch { 0 => new Vector3(80f, 115f, 320f), 1 => new Vector3(95f, 145f, 400f), 2 => new Vector3(125f, 195f, 520f), _ => new Vector3(155f, 255f, 650f) };
                return l switch { 0 => new Vector3(115f, 185f, 600f), 1 => new Vector3(165f, 265f, 800f), 2 => new Vector3(225f, 375f, 1100f), _ => new Vector3(315f, 515f, 1500f) };
            }
        }

        void Start()
        {
            if (amber && amberUsers++ == 0) amberBase = amber.GetColor("_EmissionColor");
            foreach (var c in cells) if (c.go) c.go.SetActive(false);
            batch = new List<Matrix4x4>[pieces.Length * 2];
            for (int i = 0; i < batch.Length; i++) batch[i] = new List<Matrix4x4>(16);
        }

        void LateUpdate()
        {
            // junctions are uncontrolled: their signals flash amber
            if (amber && amberFrame != Time.frameCount) { amberFrame = Time.frameCount; amber.SetColor("_EmissionColor", amberBase * (Mathf.Repeat(Time.time, 1.1f) < 0.55f ? 1f : 0.02f)); }
            var cam = Camera.main;
            if (!cam || Showroom.Active) return;
            var p = cam.transform.position;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                timer = UnityEngine.Random.Range(0.18f, 0.32f); // tiles take turns
                var reach = Reach;
                float ground = active.Count > 0 ? active[0].centre.y : 0f; bool high = p.y - ground > 160f; // from high above the furniture is invisible
                active.Clear();
                foreach (var c in cells)
                {
                    float r = c.band == 0 ? reach.x : c.band == 1 ? reach.y + (high ? 250f : 0f) : reach.z; float dx = c.centre.x - p.x, dz = c.centre.z - p.z;
                    bool on = !(c.band == 0 && high) && dx * dx + dz * dz < r * r;
                    if (c.go && on != c.go.activeSelf) c.go.SetActive(on);
                    if (on && c.groups.Length > 0) active.Add(c);
                }
            }
            if (active.Count == 0) return;
            if (planeFrame != Time.frameCount) { planeFrame = Time.frameCount; GeometryUtility.CalculateFrustumPlanes(cam, planes); }
            foreach (var b in batch) b.Clear();
            foreach (var c in active)
            {
                // cells close by always draw: their shadows fall into view
                float dx = c.centre.x - p.x, dz = c.centre.z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 90f && !GeometryUtility.TestPlanesAABB(planes, new Bounds(c.centre + Vector3.up * (c.top * 0.5f - 2f), new Vector3(88f, c.top + 8f, 88f)))) continue;
                foreach (var g in c.groups) { var pc = pieces[g.piece]; batch[g.piece * 2 + (pc.far && d > pc.farAt ? 1 : 0)].AddRange(g.at); }
            }
            var world = new Bounds(p, Vector3.one * 4000f);
            for (int i = 0; i < batch.Length; i++)
            {
                int n = batch[i].Count;
                if (n == 0) continue;
                var pc = pieces[i >> 1]; bool far = (i & 1) == 1; var mesh = far ? pc.far : pc.mesh; bool own = pc.mats != null && pc.mats.Length > 0; var mats = own ? pc.mats : materials;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (mesh.GetIndexCount(s) == 0) continue;
                    var rp = new RenderParams(mats[s]) { worldBounds = world, receiveShadows = true, shadowCastingMode = pc.shadows && !far && (own || s == 0) ? ShadowCastingMode.On : ShadowCastingMode.Off };
                    for (int k = 0; k < n; k += 500) Graphics.RenderMeshInstanced(rp, mesh, s, batch[i], Mathf.Min(500, n - k), k);
                }
            }
        }

        void OnDestroy() { if (amber && --amberUsers == 0) amber.SetColor("_EmissionColor", amberBase); }
    }
}
