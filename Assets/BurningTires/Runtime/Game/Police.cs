using System.Collections.Generic;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.Game
{
    // Night-race police (port of Police.js). During the race units join from behind on the
    // circuit and chase with the racing AI; when they see the player up close they drive at
    // them directly. After the finish the streets open: units path-find through the street grid
    // to the player (or the last sighting), and the player escapes by staying out of sight for
    // the cooldown. Stopping beside a unit for three seconds is a bust.
    public class Police
    {
        public enum Status { Idle, Pursuit, Cooldown, Escaped, Busted }
        public Status status = Status.Idle;
        public float cooldown, bust, nearest = float.MaxValue;
        public int disabled;
        public const float Cooldown = 12f, BustTime = 3f, SeeDist = 170f;

        class Unit
        {
            public VehicleController v; public AIDriver ai; public LightBar bar;
            public bool los; public float losTimer, pathTimer, stuck, reverse, wreckTimer; public int seg, stuckCount;
            public List<Vector2> path;
        }

        readonly GameManager gm; readonly RaceSession race; readonly CityLayout W;
        readonly List<Unit> units = new List<Unit>();
        readonly int max; readonly CarSpec spec;
        float spawnTimer = 6f;
        Vector2? lastSeen;

        public int UnitCount => units.FindAll(u => !u.v.Wrecked).Count;

        public Police(GameManager gm, RaceSession race)
        {
            this.gm = gm; this.race = race; W = CityLayout.Get();
            max = race.ev.tier switch { "E" => 2, "D" => 3, "C" => 3, _ => 4 };
            var tier = gm.roster.InTier(race.ev.tier);
            tier.Sort((a, b) => b.PI.CompareTo(a.PI));
            spec = tier[0];
        }

        Unit Make(Vector3 pos, float yaw)
        {
            var go = Object.Instantiate(spec.prefab, pos + Vector3.up * 0.4f, Quaternion.Euler(0, yaw, 0));
            go.name = "Police " + (units.Count + 1);
            var v = go.GetComponent<VehicleController>();
            var input = go.GetComponent<CarInput>(); if (input) input.enabled = false;
            v.isPlayer = false;
            var P = spec.ClonePhysics(); P.torque *= 1.06f; P.grip += 0.04f;
            v.SetPhysics(P);
            var dmg = go.GetComponent<CarDamage>(); if (dmg) dmg.damageScale = 0.75f;
            CarAppearance.Apply(go, new Color(0.06f, 0.07f, 0.09f), new Color(0.79f, 0.8f, 0.82f), new Color(0.11f, 0.3f, 0.85f), null);
            var lights = go.GetComponent<CarLights>(); if (lights) { lights.headlights = true; lights.castLight = false; }
            // light bar on the roof
            var bar = Object.Instantiate(gm.lightBarPrefab, go.transform).GetComponent<LightBar>();
            var B = spec.body;
            float roofZ = -B.length * 0.5f + (B.uRR + B.uRF) * 0.5f * B.length;
            bar.transform.localPosition = new Vector3(0, B.roofHeight + 0.01f, roofZ);
            bar.on = true; bar.pattern = units.Count % 2;
            var u = new Unit { v = v, bar = bar, ai = new AIDriver(v, race.track, 1.05f, 1f, 0f) { place = race.Place } };
            units.Add(u);
            return u;
        }

        bool SpawnOnRoute()
        {
            var p = race.playerRacer;
            float s = race.track.WrapS(p.progress - 150f - Random.value * 60f);
            for (int k = 0; k < 5; k++)
            {
                var at = race.track.PointAt(s - k * 12f, (Random.value - 0.5f) * 3f);
                if (TooClose(at, 10f)) continue;
                var u = Make(at, race.track.YawAt(s - k * 12f) * Mathf.Rad2Deg);
                u.ai.Project();
                return true;
            }
            return false;
        }

        bool TooClose(Vector3 at, float d)
        {
            foreach (var r in race.racers) if (r.v && (r.v.transform.position - at).sqrMagnitude < d * d) return true;
            foreach (var u in units) if ((u.v.transform.position - at).sqrMagnitude < d * d) return true;
            return false;
        }

        // a street spot out of the player's sight, driving back toward an intersection
        bool FindSpawn(Vector3 P, float minD, float maxD, out Vector3 pos, out float yaw)
        {
            pos = default; yaw = 0;
            for (int t = 0; t < 40; t++)
            {
                float a = Random.value * 6.2832f, r = Random.Range(minD, maxD); if (!W.Nearest(P.x + Mathf.Cos(a) * r, P.z + Mathf.Sin(a) * r, out var h, 90f, P.y, e => e.kind != RoadKind.Runway && e.len > 40f)) continue;
                float s = Mathf.Clamp(h.s, 8f, h.edge.len - 8f); var mid = h.edge.At(s); float d = Vector2.Distance(new Vector2(mid.x, mid.z), new Vector2(P.x, P.z)); if (d < minD * 0.9f || d > maxD * 1.15f || d < 280f && CityLayout.LineOfSight(mid, P)) continue; if (WorldStream.Instance && WorldStream.Instance.Ready(mid, 20f) < 1f) continue;
                var fd = h.edge.Dir(s); int dir = fd.x * (P.x - mid.x) + fd.y * (P.z - mid.z) >= 0f ? 1 : -1; pos = CityLayout.Lane(h.edge, s, dir, h.edge.LaneOff, out yaw); if (TooClose(pos, 14f)) continue; return true;
            }
            return false;
        }

        bool SpawnInCity(float minD = 160f, float maxD = 320f)
        {
            if (!FindSpawn(race.playerRacer.v.transform.position, minD, maxD, out var p, out var y)) return false;
            Make(p, y);
            return true;
        }

        public void StartEscape()
        {
            status = Status.Pursuit; cooldown = 0; bust = 0;
            int want = Mathf.Min(max, units.Count + 2);
            while (units.Count < want) if (!SpawnInCity(110f, 260f)) break;
            foreach (var u in units) { u.path = null; u.pathTimer = 0; }
        }

        public void Update(float dt, string phase)
        {
            if (status == Status.Escaped || status == Status.Busted) { foreach (var u in units) u.bar.on = status != Status.Escaped; return; }
            var Pv = race.playerRacer.v;
            var P = Pv.transform.position;
            spawnTimer -= dt;
            if (phase == "race")
            {
                if (race.PlayerProgress01 > 0.15f && units.Count < max - 1 && spawnTimer <= 0 && race.state == RaceSession.State.Racing)
                    if (SpawnOnRoute()) { if (status == Status.Idle) { status = Status.Pursuit; gm.hud.Toast("POLICE IN PURSUIT", new Color(1f, 0.25f, 0.2f)); } spawnTimer = 22f; }
            }
            else if (status == Status.Pursuit && units.Count < max && spawnTimer <= 0) { if (SpawnInCity()) spawnTimer = 14f; }

            bool seen = false, close = false; nearest = float.MaxValue;
            foreach (var u in units.ToArray())
            {
                var v = u.v;
                if (v.Wrecked)
                {
                    if (u.wreckTimer == 0) disabled++;
                    u.wreckTimer += dt; u.bar.on = false;
                    if (u.wreckTimer > 6f) { Object.Destroy(v.gameObject); units.Remove(u); }
                    continue;
                }
                var vp = v.transform.position;
                float d = Vector2.Distance(new Vector2(P.x, P.z), new Vector2(vp.x, vp.z));
                bool same = Mathf.Abs(vp.y - P.y) < 2.5f;
                u.losTimer -= dt;
                if (u.losTimer <= 0) { u.losTimer = 0.2f + Random.value * 0.1f; u.los = same && d < 260f && CityLayout.LineOfSight(vp, P); }
                if ((u.los && d < SeeDist) || (same && d < 35f)) seen = true;
                if (same && d < 9f) close = true;
                nearest = Mathf.Min(nearest, d);
                if (phase == "escape" && status == Status.Pursuit && d > 450f && !u.los)
                {
                    if (FindSpawn(P, 180f, 320f, out var np, out var ny)) { v.ResetTo(np + Vector3.up * 0.3f, ny); u.path = null; }
                    continue;
                }
                Drive(u, dt, phase, d, same);
            }
            if (phase == "escape")
            {
                if (seen) { status = Status.Pursuit; cooldown = 0; lastSeen = new Vector2(P.x, P.z); }
                else
                {
                    if (status == Status.Pursuit) gm.hud.Toast("OUT OF SIGHT · STAY HIDDEN", Color.white);
                    status = Status.Cooldown;
                    cooldown += dt;
                    if (cooldown >= Cooldown) { status = Status.Escaped; gm.hud.Toast("ESCAPED!", new Color(0.4f, 1f, 0.5f)); }
                }
            }
            else if (seen) lastSeen = new Vector2(P.x, P.z);
            if (close && Pv.SpeedMs < 2.5f && status != Status.Idle) bust += dt / BustTime;
            else bust = Mathf.Max(0, bust - dt / 1.2f);
            if (bust >= 1f) status = Status.Busted;
        }

        void Drive(Unit u, float dt, string phase, float d, bool same)
        {
            var v = u.v; var Pv = race.playerRacer.v; var P = Pv.transform.position;
            bool direct = u.los && same && d < (phase == "race" ? 45f : 120f);
            if (!direct && phase == "race")
            {
                u.ai.Project();
                u.ai.progress = race.playerRacer.progress - 100f;
                u.ai.Update(dt, new List<AIDriver>(race.Drivers), race.playerRacer.progress, true);
                return;
            }
            Vector2 target; float vmax = 75f;
            if (direct)
            {
                var vel = Pv.GetComponent<Rigidbody>().linearVelocity;
                float lead = Mathf.Min(1.1f, d / Mathf.Max(12f, v.SpeedMs));
                target = new Vector2(P.x + vel.x * lead, P.z + vel.z * lead);
            }
            else
            {
                var goal = status == Status.Cooldown && lastSeen.HasValue ? lastSeen.Value : new Vector2(P.x, P.z);
                u.pathTimer -= dt;
                if (u.path == null || u.pathTimer <= 0) { u.path = Plan(v, goal); u.seg = 0; u.pathTimer = 1.2f; }
                if (!Follow(u, out target, out vmax)) target = goal;
                var vp = v.transform.position;
                if (status == Status.Cooldown && lastSeen.HasValue && Vector2.Distance(new Vector2(vp.x, vp.z), goal) < 30f)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    lastSeen = goal + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 250f;
                }
            }
            Steer(u, target, vmax, dt, direct);
        }

        List<Vector2> Plan(VehicleController v, Vector2 goal)
        {
            var vp = v.transform.position; var f = new Vector2(v.transform.forward.x, v.transform.forward.z).normalized; var pts = new List<Vector2> { new Vector2(vp.x, vp.z) };
            if (W.Nearest(vp.x, vp.z, out var h, 400f, vp.y) && W.Nearest(goal.x, goal.y, out var g, 400f, race.playerRacer.v.transform.position.y))
            {
                void Along(CityLayout.Edge e, float s0, float s1) { int m = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(s1 - s0) / 14f)); for (int i = 1; i <= m; i++) { var q = e.At(Mathf.Lerp(s0, s1, i / (float)m)); pts.Add(new Vector2(q.x, q.z)); } }
                if (h.edge == g.edge) Along(h.edge, h.s, g.s);
                else
                {
                    // out of the end it faces, unless that is a long way round
                    var d = h.edge.Dir(h.s); bool fwd = Vector2.Dot(d, f) >= 0f; int from = fwd ? h.edge.b : h.edge.a, to = g.s < g.edge.len * 0.5f ? g.edge.a : g.edge.b; var path = W.FindPath(from, to, null, 3000); if (path != null && path.Count > 0 && path[0] == h.edge.id && v.SpeedMs < 12f) { fwd = !fwd; from = fwd ? h.edge.b : h.edge.a; path = W.FindPath(from, to, null, 3000); }
                    Along(h.edge, h.s, fwd ? h.edge.len : 0f); int at = from; if (path != null) foreach (int id in path) { var e = W.edges[id]; if (id == g.edge.id) break; bool ab = e.a == at; Along(e, ab ? 0f : e.len, ab ? e.len : 0f); at = e.Other(at); } Along(g.edge, at == g.edge.a ? 0f : g.edge.len, g.s);
                }
            }
            pts.Add(goal); return pts;
        }

        bool Follow(Unit u, out Vector2 target, out float vmax)
        {
            target = default; vmax = 75f;
            var pts = u.path; var v = u.v;
            if (pts == null || pts.Count < 2) return false;
            var vp = v.transform.position; var p = new Vector2(vp.x, vp.z);
            int k = u.seg; float t;
            for (;;)
            {
                var a = pts[k]; var b = pts[k + 1]; var ab = b - a;
                t = Vector2.Dot(p - a, ab) / Mathf.Max(1e-3f, ab.sqrMagnitude);
                if (t > 1 && k < pts.Count - 2) { k++; continue; }
                break;
            }
            u.seg = k; t = Mathf.Clamp01(t);
            float L = 7f + v.SpeedMs * 0.25f;
            var cur = Vector2.Lerp(pts[k], pts[k + 1], t);
            int j = k;
            for (;;)
            {
                var b = pts[j + 1]; float l = Vector2.Distance(cur, b);
                if (l >= L || j >= pts.Count - 2) { target = l > 0 ? Vector2.Lerp(cur, b, Mathf.Min(1, L / l)) : cur; break; }
                L -= l; cur = b; j++;
            }
            float dist = Vector2.Distance(pts[k + 1], p);
            for (int c = k + 1; c < pts.Count - 1 && dist < 140f; c++)
            {
                var a = pts[c - 1]; var b = pts[c]; var n = pts[c + 1];
                float ang = Vector2.Angle(b - a, n - b) * Mathf.Deg2Rad;
                if (ang > 0.4f)
                {
                    float vc = 10f + (1f - Mathf.Min(1f, ang / 1.6f)) * 14f;
                    vmax = Mathf.Min(vmax, Mathf.Sqrt(vc * vc + 2f * 7.5f * Mathf.Max(0, dist - 8f)));
                }
                dist += Vector2.Distance(n, b);
            }
            return true;
        }

        void Steer(Unit u, Vector2 target, float vmax, float dt, bool direct)
        {
            var v = u.v; var c = new CarControls();
            var tr = v.transform; var to = new Vector3(target.x, tr.position.y, target.y) - tr.position;
            float fwd = Vector3.Dot(to, tr.forward), right = Vector3.Dot(to, tr.right);
            float ang = Mathf.Atan2(right, fwd); // > 0: target to the right
            float speed = v.SpeedMs;
            float limit = v.Physics.steerMax * Mathf.Lerp(1f, 0.2f, Mathf.Clamp01((speed - 4f) / 62f));
            float steer = Mathf.Clamp(ang / limit, -1f, 1f) + Mathf.Clamp(v.Beta * 0.9f, -0.4f, 0.4f);
            float tgt = vmax;
            if (Mathf.Abs(ang) > 1.3f) tgt = Mathf.Min(tgt, 9f); else if (Mathf.Abs(ang) > 0.55f) tgt = Mathf.Min(tgt, 17f);
            if (u.reverse > 0) { u.reverse -= dt; c.brake = 1f; c.steer = steer > 0 ? -1f : 1f; v.controls = c; return; }
            if (speed < 1.5f && v.controls.throttle > 0.5f) u.stuck += dt; else u.stuck = Mathf.Max(0, u.stuck - dt);
            if (u.stuck > 1.4f)
            {
                u.stuck = 0; u.reverse = 1.2f; u.stuckCount++;
                if (u.stuckCount > 3 && !u.los && FindSpawn(race.playerRacer.v.transform.position, 160f, 300f, out var np, out var ny)) { v.ResetTo(np + Vector3.up * 0.3f, ny); u.path = null; u.stuckCount = 0; }
            }
            if (speed > 6f) u.stuckCount = 0;
            c.throttle = speed < tgt - 1f ? 1f : speed < tgt + 1f ? 0.4f : 0f;
            c.brake = speed > tgt + 2f ? Mathf.Clamp((speed - tgt) / 6f, 0.2f, 1f) : 0f;
            c.steer = Mathf.Clamp(steer, -1f, 1f);
            c.handbrake = Mathf.Abs(ang) > 1.3f && speed > 9f;
            c.nitro = direct && fwd > 25f && Mathf.Abs(ang) < 0.12f && speed > 18f && v.Nitro > 0.2f;
            v.controls = c;
        }

        public IEnumerable<Vector2> Dots() { foreach (var u in units) if (!u.v.Wrecked) yield return new Vector2(u.v.transform.position.x, u.v.transform.position.z); }

        public void Dispose() { foreach (var u in units) if (u.v) Object.Destroy(u.v.gameObject); units.Clear(); }
    }
}
