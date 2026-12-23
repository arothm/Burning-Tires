using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.World
{
    // Directions to a location: the quickest way along the road graph (big roads count as faster),
    // the next turn, and a new route whenever the car leaves the line.
    public class Gps
    {
        public enum Step { Straight, Left, Right, SlightLeft, SlightRight, UTurn, Roundabout, Arrive }
        public struct Turn { public float at, angle; public Step step; }

        public CityLayout.Location Target { get; private set; }
        public readonly List<Vector3> line = new List<Vector3>(); // from the car's road to the marker
        readonly List<float> cum = new List<float>(), lane = new List<float>(); float laneNow; readonly List<Turn> turns = new List<Turn>();
        public int Index { get; private set; }     // the piece of the line the car is on
        public float Along { get; private set; }   // metres driven along the line
        public float Length => cum.Count > 0 ? cum[cum.Count - 1] : 0f;
        public float Left => Mathf.Max(0f, Length - Along);
        public bool WrongWay { get; private set; }
        public int Version { get; private set; }   // changes with every new line

        const float Arrived = 24f, Lost = 32f;
        float timer, lost, wrong;

        public void Clear() { Target = null; line.Clear(); cum.Clear(); lane.Clear(); turns.Clear(); Index = 0; Along = 0f; WrongWay = false; Version++; }

        public void Set(CityLayout.Location l, Vector3 p, Vector3 forward) { Clear(); if (l == null) return; Target = l; Route(p, forward); }

        // what a metre of each road costs
        static float Cost(RoadKind k) => k switch { RoadKind.Motorway => 0.6f, RoadKind.Boulevard => 0.75f, RoadKind.Avenue => 0.82f, RoadKind.Viaduct => 0.8f, RoadKind.Country => 0.85f, RoadKind.Lane => 1.15f, RoadKind.Dirt => 2.2f, RoadKind.Track => 4f, RoadKind.Runway => 6f, _ => 1f };

        void Route(Vector3 p, Vector3 forward)
        {
            line.Clear(); cum.Clear(); lane.Clear(); turns.Clear(); Index = 0; Along = 0f; lost = wrong = 0f; WrongWay = false; Version++;
            var W = CityLayout.Get(); if (Target == null || !W.Nearest(p.x, p.z, out var h, 2000f, p.y, e => e.kind != RoadKind.Runway)) return;
            var goal = W.edges[Target.edge]; float gc = Cost(goal.kind);
            // from the destination outwards: every node learns the edge to take
            int n = W.nodes.Count; var dist = new float[n]; var via = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; via[i] = -1; }
            dist[goal.a] = Target.s * gc; dist[goal.b] = Mathf.Min(dist[goal.b], (goal.len - Target.s) * gc); via[goal.a] = via[goal.b] = goal.id;
            for (int round = 0; round < n; round++)
            {
                int u = -1; float best = float.MaxValue; for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0) break; done[u] = true;
                foreach (int id in W.nodes[u].edges) { var e = W.edges[id]; int o = e.Other(u); float d = best + e.len * Cost(e.kind); if (d < dist[o]) { dist[o] = d; via[o] = id; } }
            }
            // which way to leave: turning round costs as much as a detour of 160 m
            var at = h.edge; float c = Cost(at.kind); var dir = at.Dir(h.s); float face = dir.x * forward.x + dir.y * forward.z;
            float ahead = (at.len - h.s) * c + dist[at.b] + (face < 0f ? 160f : 0f), back = h.s * c + dist[at.a] + (face >= 0f ? 160f : 0f);
            bool direct = at.id == goal.id && Mathf.Abs(Target.s - h.s) * c + ((Target.s - h.s) * face < 0f ? 160f : 0f) <= Mathf.Min(ahead, back);
            if (direct) Piece(at, h.s, Target.s);
            else
            {
                int node = ahead <= back ? at.b : at.a; Piece(at, h.s, node == at.b ? at.len : 0f); var last = at; bool fwd = node == at.b;
                for (int guard = 0; guard < n + 2; guard++)
                {
                    var e = W.edges[via[node]]; bool end = e.id == goal.id && dist[node] >= (node == goal.a ? Target.s : goal.len - Target.s) * gc - 0.01f; bool f = e.a == node;
                    var din = last.Dir(fwd ? Mathf.Max(0f, last.len - Mathf.Max(16f, last.trimB + 4f)) : Mathf.Min(last.len, Mathf.Max(16f, last.trimA + 4f))) * (fwd ? 1f : -1f);
                    var dout = e.Dir(f ? Mathf.Min(e.len, Mathf.Max(16f, e.trimA + 4f)) : Mathf.Max(0f, e.len - Mathf.Max(16f, e.trimB + 4f))) * (f ? 1f : -1f);
                    Junction(W.nodes[node], -Vector2.SignedAngle(din, dout)); Piece(e, f ? 0f : e.len, end ? Target.s : f ? e.len : 0f);
                    if (end) break; last = e; fwd = f; node = e.Other(node);
                }
            }
            Add(new Vector3(Target.x, Target.y, Target.z)); turns.Add(new Turn { at = Length, step = Step.Arrive });
        }

        void Junction(CityLayout.Node j, float angle)
        {
            float a = Mathf.Abs(angle); if (j.edges.Count < 3 && a < 100f || !j.roundabout && a < 26f) return;
            var s = j.roundabout ? Step.Roundabout : a > 150f ? Step.UTurn : a < 48f ? angle < 0f ? Step.SlightLeft : Step.SlightRight : angle < 0f ? Step.Left : Step.Right;
            turns.Add(new Turn { at = Length, angle = angle, step = s });
        }

        void Piece(CityLayout.Edge e, float from, float to)
        {
            laneNow = e.LaneOff; Add(e.At(from)); int i0 = e.Seg(from), i1 = e.Seg(to);
            if (to >= from) for (int i = i0 + 1; i <= i1; i++) Add(e.pts[i]); else for (int i = i0; i > i1; i--) Add(e.pts[i]);
            Add(e.At(to));
        }

        void Add(Vector3 p)
        {
            if (line.Count == 0) { line.Add(p); cum.Add(0f); lane.Add(laneNow); return; }
            float d = Flat(line[line.Count - 1], p); if (d < 0.05f) return; line.Add(p); cum.Add(cum[cum.Count - 1] + d); lane.Add(laneNow);
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // follows the car; true on the frame it arrives
        public bool Update(Vector3 p, Vector3 forward, float dt)
        {
            if (Target == null) return false;
            if (Flat(p, new Vector3(Target.x, 0f, Target.z)) < Arrived) return true;
            timer -= dt; if (timer > 0f) return false; const float every = 0.15f; timer = every;
            if (line.Count < 2) { Route(p, forward); return false; }
            // the nearest point of the line, not far from where the car was
            float best = float.MaxValue; int at = Index; float along = Along;
            for (int i = 0; i < line.Count - 1; i++)
            {
                if (cum[i + 1] < Along - 60f) continue; if (cum[i] > Along + 200f) break;
                var a = line[i]; var b = line[i + 1]; float dx = b.x - a.x, dz = b.z - a.z, t = Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / Mathf.Max(1e-6f, dx * dx + dz * dz));
                float d = Flat(p, new Vector3(a.x + dx * t, 0f, a.z + dz * t)); if (d < best) { best = d; at = i; along = Mathf.Lerp(cum[i], cum[i + 1], t); }
            }
            Index = at; Along = along; var q = line[at + 1] - line[at]; var way = new Vector2(q.x, q.z).normalized; float along01 = way.x * forward.x + way.y * forward.z;
            WrongWay = along01 < -0.5f; lost = best > Lost ? lost + every : 0f; wrong = WrongWay ? wrong + every : 0f;
            if (lost > 0.8f || wrong > 5f) Route(p, forward);
            return false;
        }

        // the next thing to do and how far away it is
        public Turn Next(out float metres)
        {
            if (WrongWay) { metres = 0f; return new Turn { step = Step.UTurn, angle = 180f, at = Along }; }
            foreach (var t in turns) if (t.at > Along - 4f) { metres = Mathf.Max(0f, t.at - Along); return t; }
            metres = Left; return new Turn { step = Step.Arrive, at = Length };
        }

        // a point of the line, in the lane to the right of it
        public Vector3 At(float s)
        {
            s = Mathf.Clamp(s, 0f, Length); int i = Mathf.Clamp(Index, 0, line.Count - 2); while (i < line.Count - 2 && cum[i + 1] < s) i++; while (i > 0 && cum[i] > s) i--;
            var d = line[i + 1] - line[i]; d.y = 0f; d.Normalize(); return Vector3.Lerp(line[i], line[i + 1], Mathf.InverseLerp(cum[i], cum[i + 1], s)) + new Vector3(d.z, 0f, -d.x) * lane[i + 1];
        }

        // for the maps: the line from the car on, at most this many metres of it
        public IEnumerable<Vector3> Ahead(Vector3 car, float metres)
        {
            if (line.Count < 2) yield break; float k = Mathf.InverseLerp(cum[Index], cum[Index + 1], Along); yield return Vector3.Lerp(line[Index], line[Index + 1], k);
            for (int i = Index + 1; i < line.Count && cum[i] - Along < metres; i++) yield return line[i];
        }
    }
}
