using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.World
{
    // Traffic: cars follow the lanes of the road network with right-hand traffic, choose a way at
    // each junction (an arc from lane to lane; round the island at a roundabout), keep their
    // distance, slow for bends, turns and the player, and show brake lights, indicators and
    // headlights at night. A hit knocks a car loose into physics; it rejoins its lane after.
    public class Traffic : MonoBehaviour
    {
        public static Traffic Instance { get; private set; }

        public GameObject[] prefabs;
        [Range(0, 60)] public int count = 34;
        public bool night;

        class Agent
        {
            public TrafficCar car; public bool active; public int edge, dir, next = -1, nextDir, lane; public float s, speed, cruise, steer, settle, turnSign, yaw;
            public Vector3 pos; public Vector2 fwd; public Turn turn;
        }
        // the way through a junction: points from the end of one lane to the start of the next
        class Turn { public Vector3[] p; public float[] cum; public float at, len; }

        readonly List<Agent> agents = new List<Agent>();
        CityLayout W;
        Transform focus;
        bool enabledTraffic = true;
        float respawnMin;
        readonly List<Rigidbody> movers = new List<Rigidbody>();

        void Awake() { Instance = this; }

        void Start()
        {
            W = CityLayout.Get();
            // a new mix every time: fewer cars than the pool holds are out at once
            var order = new List<GameObject>(prefabs); for (int i = order.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (order[i], order[k]) = (order[k], order[i]); }
            for (int i = 0; i < 60; i++)
            {
                var go = Instantiate(order[i % order.Count], transform);
                go.name = "Traffic " + i + " " + order[i % order.Count].name.Replace("Traffic_", "");
                var car = go.GetComponent<TrafficCar>();
                car.SetPaint(car.paints[Random.Range(0, car.paints.Length)]);
                car.Hit = OnHit;
                go.SetActive(false);
                agents.Add(new Agent { car = car });
            }
        }

        public void SetFocus(Transform t) { focus = t; }
        // everyone off the road (the player has moved far away)
        public void Clear() { foreach (var a in agents) Deactivate(a); respawnMin = 60f; }
        public void AddMover(Rigidbody rb) { if (rb && !movers.Contains(rb)) movers.Add(rb); }
        public void RemoveMover(Rigidbody rb) => movers.Remove(rb);

        // off during races; on afterwards (cars come back out of sight)
        public void SetEnabled(bool on)
        {
            if (on == enabledTraffic) return;
            enabledTraffic = on;
            foreach (var a in agents) Deactivate(a);
            respawnMin = on ? 140f : 0f;
        }

        void Deactivate(Agent a) { a.active = false; if (a.car) a.car.gameObject.SetActive(false); }

        // ------------------------------------------------------------ roads
        static bool Drivable(CityLayout.Edge e) => e.kind != RoadKind.Dirt && e.kind != RoadKind.Track && e.kind != RoadKind.Runway && e.len > 24f;
        static float Limit(CityLayout.Edge e) => e.kind switch { RoadKind.Motorway => 24f, RoadKind.Viaduct => 17f, RoadKind.Country => 16f, RoadKind.Boulevard => 14f, RoadKind.Avenue => 12.5f, RoadKind.Lane => 6.5f, _ => 9.5f };
        // wide roads have an inner and an outer lane
        static float Off(CityLayout.Edge e, int lane)
        {
            if (e.kind == RoadKind.Motorway) return lane == 0 ? 9.2f : 5.4f; if (e.kind == RoadKind.Boulevard) return lane == 0 ? 14.2f : 9.6f; if (e.kind == RoadKind.Avenue) return lane == 0 ? 7.9f : 2.9f; return e.LaneOff;
        }
        static float From(CityLayout.Edge e, int dir) => dir > 0 ? e.trimA : e.len - e.trimB; static float To(CityLayout.Edge e, int dir) => dir > 0 ? e.len - e.trimB : e.trimA;

        readonly List<int> near = new List<int>(); Vector3 nearAt; float nearTime;
        void Gather(Vector3 p)
        {
            nearTime -= Time.deltaTime; if (near.Count > 0 && nearTime > 0f && (p - nearAt).sqrMagnitude < 90f * 90f) return; nearAt = p; nearTime = 3f; near.Clear();
            foreach (var e in W.edges) { if (!Drivable(e)) continue; var a = e.At(e.len * 0.5f); if (new Vector2(a.x - p.x, a.z - p.z).magnitude - e.len * 0.5f < 430f) near.Add(e.id); }
        }

        bool Spawn(Agent a, Vector3 nearPos, float min, float max)
        {
            for (int tries = 0; tries < 30 && near.Count > 0; tries++)
            {
                var e = W.edges[near[Random.Range(0, near.Count)]]; float s = Random.Range(e.trimA + 2f, Mathf.Max(e.trimA + 3f, e.len - e.trimB - 2f)); int dir = Random.value < 0.5f ? 1 : -1, lane = Random.value < 0.6f ? 0 : 1; var p = e.At(s, Off(e, lane) * dir); float d = new Vector2(p.x - nearPos.x, p.z - nearPos.z).magnitude; if (d < min || d > max) continue;
                bool clear = true; foreach (var o in agents) if (o != a && o.active && (o.pos - p).sqrMagnitude < 15f * 15f) { clear = false; break; } if (!clear) continue; if (WorldStream.Instance && WorldStream.Instance.Ready(p, 1f) < 1f) continue;
                a.active = true; a.edge = e.id; a.dir = dir; a.lane = lane; a.s = s; a.turn = null; a.next = -1; a.turnSign = 0; a.cruise = Random.Range(0.85f, 1.1f); a.speed = Limit(e) * 0.6f; a.steer = a.settle = 0; Place(a); a.car.gameObject.SetActive(true); a.car.Teleport(a.pos, Pose(a)); return true;
            }
            Deactivate(a); return false;
        }

        void Place(Agent a)
        {
            if (a.turn != null) { var T = a.turn; float s = Mathf.Clamp(a.turn.at, 0f, T.len); int i = 0; while (i < T.p.Length - 2 && T.cum[i + 1] < s) i++; float t = (s - T.cum[i]) / Mathf.Max(1e-4f, T.cum[i + 1] - T.cum[i]); a.pos = Vector3.Lerp(T.p[i], T.p[i + 1], t); var d0 = T.p[i + 1] - T.p[i]; var d1 = i + 2 < T.p.Length ? T.p[i + 2] - T.p[i + 1] : d0; var d = Vector3.Slerp(d0.normalized, d1.normalized, t); a.fwd = new Vector2(d.x, d.z).normalized; }
            else { var e = W.edges[a.edge]; a.pos = e.At(a.s, Off(e, a.lane) * a.dir); a.fwd = e.Dir(a.s) * a.dir; }
            a.yaw = Mathf.Atan2(a.fwd.x, a.fwd.y) * Mathf.Rad2Deg;
        }

        // nose and tail follow the road's height
        Quaternion Pose(Agent a)
        {
            float rise = 0f; if (a.turn == null) { var e = W.edges[a.edge]; rise = (e.At(a.s + 1.8f * a.dir).y - e.At(a.s - 1.8f * a.dir).y) / 3.6f; } return Quaternion.Euler(-Mathf.Atan(rise) * Mathf.Rad2Deg, a.yaw, 0f);
        }

        // the next road: mostly ahead, sometimes a turn
        void Decide(Agent a)
        {
            var e = W.edges[a.edge]; int n = a.dir > 0 ? e.b : e.a; var outD = e.Dir(a.dir > 0 ? e.len : 0f) * a.dir; float total = 0f; var node = W.nodes[n]; a.next = -1; a.turnSign = 0f; float pick = Random.value;
            for (int pass = 0; pass < 2; pass++)
            {
                float run = 0f; foreach (int id in node.edges)
                {
                    var o = W.edges[id]; if (id == a.edge || !Drivable(o)) continue; int od = o.a == n ? 1 : -1; var d = o.Dir(od > 0 ? 0f : o.len) * od; float ang = Vector2.SignedAngle(d, outD); if (Mathf.Abs(ang) > 142f) continue; float w = Mathf.Abs(ang) < 32f ? 3.2f : 1f; if (o.kind == RoadKind.Lane) w *= 0.35f; if (o.Sky != e.Sky) w *= 0.5f; if (o.kind == e.kind) w *= 1.4f;
                    if (pass == 0) total += w; else { run += w; if (run >= pick * total) { a.next = id; a.nextDir = od; a.turnSign = Mathf.Abs(ang) < 32f ? 0f : Mathf.Sign(ang); return; } }
                }
                if (total <= 0f) break;
            }
            a.next = a.edge; a.nextDir = -a.dir; a.turnSign = -1f; // a dead end: turn round
        }

        Turn Through(Agent a, int lane)
        {
            var e = W.edges[a.edge]; var o = W.edges[a.next]; var node = W.nodes[a.dir > 0 ? e.b : e.a]; float s0 = a.s, s1 = From(o, a.nextDir); Vector3 E = e.At(s0, Off(e, a.lane) * a.dir), X = o.At(s1, Off(o, lane) * a.nextDir); var de = e.Dir(s0) * a.dir; var dx = o.Dir(s1) * a.nextDir; var pts = new List<Vector3> { E };
            if (node.roundabout)
            {
                // counter-clockwise round the island
                const float R = 23f; float a0 = Mathf.Atan2(E.z - node.p.z, E.x - node.p.x) + 0.35f, a1 = Mathf.Atan2(X.z - node.p.z, X.x - node.p.x) - 0.35f; while (a1 < a0) a1 += 6.2832f; int m = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 0.22f)); for (int i = 0; i <= m; i++) { float t = Mathf.Lerp(a0, a1, i / (float)m); pts.Add(new Vector3(node.p.x + Mathf.Cos(t) * R, node.p.y, node.p.z + Mathf.Sin(t) * R)); } pts.Add(X);
                for (int it = 0; it < 2; it++) { var q = new List<Vector3> { pts[0] }; for (int i = 0; i < pts.Count - 1; i++) { q.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.25f)); q.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.75f)); } q.Add(pts[pts.Count - 1]); pts = q; }
            }
            else { float L = Vector3.Distance(E, X) * (a.next == a.edge ? 1.1f : 0.42f); Vector3 c0 = E + new Vector3(de.x, 0, de.y) * L, c1 = X - new Vector3(dx.x, 0, dx.y) * L; for (int i = 1; i <= 14; i++) { float t = i / 14f, u = 1f - t; pts.Add(u * u * u * E + 3f * u * u * t * c0 + 3f * u * t * t * c1 + t * t * t * X); } }
            var T = new Turn { p = pts.ToArray(), cum = new float[pts.Count] }; for (int i = 1; i < T.p.Length; i++) T.cum[i] = T.cum[i - 1] + Vector3.Distance(T.p[i - 1], T.p[i]); T.len = Mathf.Max(0.5f, T.cum[T.p.Length - 1]); return T;
        }

        // ------------------------------------------------------------ update
        void Update()
        {
            if (W == null || !enabledTraffic || !focus) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; var P = focus.position; Gather(P);
            // fewer cars out in the country
            var reg = W.RegionAt(P.x, P.z); float busy = CityLayout.Urban(reg) ? 1f : reg == Region.Suburbs || reg == Region.Uptown ? 0.7f : 0.42f; int want = Mathf.Min(Mathf.RoundToInt(count * busy), agents.Count), spawned = 0;
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (i >= want) { if (a.active && !a.car.Loose && (a.pos - P).sqrMagnitude > 160f * 160f) Deactivate(a); continue; }
                if (!a.active) { if (spawned++ < 3) Spawn(a, P, Mathf.Max(respawnMin, 40f), 390f); }
                else if (new Vector2(a.pos.x - P.x, a.pos.z - P.z).sqrMagnitude > 470f * 470f && !a.car.Loose) Spawn(a, P, 230f, 420f);
            }
            if (spawned == 0) respawnMin = 0;

            foreach (var a in agents)
            {
                if (!a.active) continue;
                if (a.car.Loose)
                {
                    // knocked: wait until it has settled, then put it back on the nearest lane
                    var rb = a.car.Body; a.pos = rb.position;
                    if (a.car.LooseTime > 2.5f && rb.linearVelocity.magnitude < 0.6f && rb.angularVelocity.magnitude < 0.6f)
                    {
                        if (Vector3.Dot(rb.transform.up, Vector3.up) < 0.5f || !W.Nearest(a.pos.x, a.pos.z, out var h, 30f, a.pos.y, Drivable) || h.dist > h.edge.w * 0.5f + 1f) { Deactivate(a); continue; }
                        a.car.Settle(); var f = rb.transform.forward; var d = h.edge.Dir(h.s); a.edge = h.edge.id; a.dir = d.x * f.x + d.y * f.z >= 0f ? 1 : -1; a.s = h.s; a.lane = 0; a.turn = null; a.next = -1; a.speed = 0f; a.settle = 1f; Place(a); a.car.Teleport(a.pos, Pose(a));
                    }
                    else if (a.car.LooseTime > 20f) Deactivate(a);
                    a.car.SetLights(night, true, 2); continue;
                }
                var e = W.edges[a.edge]; float hx = a.fwd.x, hz = a.fwd.y, target = Limit(e) * a.cruise, gap = 45f;
                foreach (var o in agents)
                {
                    if (o == a || !o.active) continue; float dx = o.pos.x - a.pos.x, dz = o.pos.z - a.pos.z, along = dx * hx + dz * hz; if (along <= 0 || along > 45f || Mathf.Abs(o.pos.y - a.pos.y) > 3f) continue;
                    if (Mathf.Abs(dx * hz - dz * hx) < 2.1f) { if (a.turn != null && o.fwd.x * hx + o.fwd.y * hz < 0.2f && along > 9f) continue; gap = Mathf.Min(gap, along - (o.car.length + a.car.length) * 0.5f + 4.4f); } // from bumper to bumper
                }
                foreach (var mv in movers) { if (!mv) continue; var mp = mv.position; float dx = mp.x - a.pos.x, dz = mp.z - a.pos.z, along = dx * hx + dz * hz; if (along > 0 && along < 45f && Mathf.Abs(dx * hz - dz * hx) < 2.6f && Mathf.Abs(mp.y - a.pos.y) < 2.5f) gap = Mathf.Min(gap, along - 1); }
                if (gap < 45f) target = Mathf.Min(target, Mathf.Max(0, (gap - 7f) * 0.95f));
                float left = 0f;
                if (a.turn != null) target = Mathf.Min(target, a.turnSign == 0f ? 11f : 6.5f);
                else
                {
                    // ease off for bends and for the junction ahead
                    left = (To(e, a.dir) - a.s) * a.dir; float s2 = Mathf.Clamp(a.s + a.dir * Mathf.Max(12f, a.speed * 1.6f), 0f, e.len); float bend = Vector2.Angle(a.fwd, e.Dir(s2) * a.dir); if (bend > 6f) target = Mathf.Min(target, Mathf.Max(6f, 260f / bend));
                    if (a.next < 0 && left < 60f) Decide(a); if (a.next >= 0) { float vt = a.turnSign != 0f ? 6.5f : W.nodes[a.dir > 0 ? e.b : e.a].edges.Count > 2 ? 11f : 99f; if (left < 40f) target = Mathf.Min(target, vt + left * 0.22f); }
                }
                if (a.settle > 0) { a.settle -= dt * 0.5f; target *= 0.5f; }
                float acc = target > a.speed ? 2.4f : 6.5f, v0 = a.speed; a.speed += Mathf.Sign(target - a.speed) * Mathf.Min(Mathf.Abs(target - a.speed), acc * dt); bool braking = target < v0 - 0.4f || a.speed < 0.3f && gap < 12f; float step = a.speed * dt;
                if (a.turn != null)
                {
                    a.turn.at += step;
                    if (a.turn.at >= a.turn.len) { float over = a.turn.at - a.turn.len; a.edge = a.next; a.dir = a.nextDir; a.s = From(W.edges[a.edge], a.dir) + over * a.dir; a.turn = null; a.next = -1; a.turnSign = 0f; }
                }
                else { a.s += step * a.dir; if (left <= step) { if (a.next < 0) Decide(a); int lane = W.edges[a.next].lanes > 1 ? (a.turnSign > 0f ? 0 : a.turnSign < 0f ? 1 : a.lane) : 0; a.turn = Through(a, lane); a.lane = lane; } }
                float y0 = a.yaw; Place(a); float steerTarget = Mathf.Clamp(Mathf.DeltaAngle(y0, a.yaw) / Mathf.Max(0.05f, step) * 2.7f * 1.1f, -32f, 32f); a.steer += (steerTarget - a.steer) * Mathf.Min(1f, dt * 8f);
                a.car.Drive(a.pos, Pose(a), a.speed, a.steer, dt); int ind = a.settle > 0 ? 2 : a.turnSign != 0f && (a.turn != null || left < 45f && a.next >= 0) ? a.turnSign > 0f ? 1 : -1 : 0; a.car.SetLights(night, braking, ind);
            }
        }

        void OnHit(TrafficCar car, Collision c)
        {
            if (car.Loose || !c.rigidbody || c.rigidbody.isKinematic) return;
            float rel = c.relativeVelocity.magnitude;
            if (rel < 2.5f) return;
            var a = agents.Find(x => x.car == car);
            float yr = car.transform.eulerAngles.y * Mathf.Deg2Rad;
            var own = new Vector3(Mathf.Sin(yr), 0, Mathf.Cos(yr)) * (a != null ? a.speed : 0f);
            car.Knock(own);
        }

        // minimap dots
        public IEnumerable<Vector2> Dots()
        {
            foreach (var a in agents) if (a.active) yield return new Vector2(a.pos.x, a.pos.z);
        }

        // ------------------------------------------------------------ headlight beams at night
        // Real spot lights on the traffic cars nearest the camera (pooled); farther cars only glow.
        Light[] beams;
        readonly Agent[] beamOwner = new Agent[16];
        readonly List<(float d, Agent a)> beamNear = new List<(float, Agent)>();
        float beamTimer;

        void LateUpdate()
        {
            int n = Application.isMobilePlatform ? 4 : 12;
            if (beams == null)
            {
                beams = new Light[n];
                for (int i = 0; i < n; i++)
                {
                    var go = new GameObject("Traffic Beam " + i);
                    go.transform.SetParent(transform, false);
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Spot; l.spotAngle = 70f; l.innerSpotAngle = 30f; l.range = 34f; l.intensity = 22f;
                    l.color = new Color(1f, 0.93f, 0.82f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
                    go.SetActive(false);
                    beams[i] = l;
                }
            }
            var cam = Camera.main;
            beamTimer -= Time.deltaTime;
            if (beamTimer <= 0f && cam)
            {
                beamTimer = 0.25f;
                beamNear.Clear();
                if (night)
                {
                    var c = cam.transform.position;
                    foreach (var a in agents)
                    {
                        if (!a.active || !a.car || a.car.Loose) continue;
                        float d = (a.car.transform.position - c).sqrMagnitude;
                        if (d < 180f * 180f) beamNear.Add((d, a));
                    }
                    beamNear.Sort((x, y) => x.d.CompareTo(y.d));
                }
                for (int i = 0; i < beams.Length; i++) beamOwner[i] = i < beamNear.Count ? beamNear[i].a : null;
            }
            for (int i = 0; i < beams.Length; i++)
            {
                var a = beamOwner[i];
                bool on = a != null && a.active && a.car && a.car.gameObject.activeInHierarchy;
                if (beams[i].gameObject.activeSelf != on) beams[i].gameObject.SetActive(on);
                if (!on) continue;
                var t = a.car.transform;
                beams[i].transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0f, 0.75f, a.car.length * 0.5f + 0.1f)), t.rotation * Quaternion.Euler(7f, 0f, 0f));
            }
        }
    }
}
