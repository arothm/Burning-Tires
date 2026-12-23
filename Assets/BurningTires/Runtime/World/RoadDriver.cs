using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.World
{
    // Drives a car along the road network, in its lane, straight on at junctions: for test drives.
    public class RoadDriver
    {
        readonly CityLayout W = CityLayout.Get(); int edge = -1, dir = 1; public float shift, cruise = 30f;

        int Next(CityLayout.Edge e, int d, out int nd)
        {
            int n = d > 0 ? e.b : e.a; var o = e.Dir(d > 0 ? e.len : 0f) * d; int best = -1; float ba = 999f; nd = 1; foreach (int id in W.nodes[n].edges) { var q = W.edges[id]; if (id == e.id || q.Sky || q.kind == RoadKind.Runway) continue; int dd = q.a == n ? 1 : -1; float a = Vector2.Angle(o, q.Dir(dd > 0 ? 0f : q.len) * dd); if (a < ba) { ba = a; best = id; nd = dd; } } return best;
        }

        // the point a distance ahead in the lane, across junctions
        Vector3 Ahead(float s, float dist)
        {
            var e = W.edges[edge]; int d = dir; float at = s; for (int k = 0; k < 6; k++) { float left = d > 0 ? e.len - at : at; if (dist <= left) return e.At(at + d * dist, (e.LaneOff + shift) * d); dist -= left; int n = Next(e, d, out int nd); if (n < 0) return e.At(d > 0 ? e.len : 0f, e.LaneOff * d); e = W.edges[n]; d = nd; at = d > 0 ? 0f : e.len; } return e.At(at, e.LaneOff * d);
        }

        // on the way to a destination: the point a distance ahead along the route
        Vector3 On(float dist) => gps.At(gps.Along + dist);
        public Gps gps;

        public CarControls Drive(VehicleController v)
        {
            var t = v.transform; var p = t.position; var f = t.forward;
            if (!W.Nearest(p.x, p.z, out var h, 200f, p.y, e => !e.Sky && e.kind != RoadKind.Runway)) return new CarControls { throttle = 0.3f };
            if (h.edge.id != edge) { var d = h.edge.Dir(h.s); edge = h.edge.id; dir = d.x * f.x + d.y * f.z >= 0f ? 1 : -1; }
            bool led = gps != null && gps.Target != null && gps.line.Count > 1; float sp = v.SpeedMs; var target = led ? On(7f + sp * 0.55f) : Ahead(h.s, 7f + sp * 0.55f); var to = t.InverseTransformPoint(target); float steer = Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(1f, to.z)) * 2.4f, -1f, 1f);
            var a1 = led ? On(6f + sp * 0.9f) : Ahead(h.s, 6f + sp * 0.9f); var a2 = led ? On(16f + sp * 1.7f) : Ahead(h.s, 16f + sp * 1.7f); float bend = Vector3.Angle(Vector3.ProjectOnPlane(a1 - p, Vector3.up), Vector3.ProjectOnPlane(a2 - a1, Vector3.up)); float want = Mathf.Clamp(300f / Mathf.Max(4f, bend), 7f, cruise); return new CarControls { steer = steer, throttle = sp < want ? 0.85f : 0f, brake = sp > want + 2.5f ? Mathf.Clamp01((sp - want) * 0.14f) : 0f };
        }
    }
}
