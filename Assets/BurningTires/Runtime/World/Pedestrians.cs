using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.World
{
    // People walking the sidewalks (port of Pedestrians.js). Each walks the loop around a block
    // and stops now and then to look around or check a phone. They watch every car near them:
    // from its speed and direction they work out when it will reach them and how far they must
    // move to be clear of it, then step back, sprint aside or, with no time left, dive out of the
    // way and get up again. Bodies far away stop animating; the pool follows the player.
    public class Pedestrians : MonoBehaviour
    {
        public static Pedestrians Instance { get; private set; }
        public GameObject[] prefabs;
        [Range(0, 200)] public int count = 120;
        public float animateDistance = 70f;

        enum Act { Walk, StepBack, Sprint, Dive, Watch }

        class Ped
        {
            public Person body;
            public bool active, phone;
            public CityLayout.Block block; public Walk walk;
            public float len, t, dir, baseSpeed, speed, lane, pause, scale;
            public Person.Clip pauseClip;
            public Vector2 pos, off;     // layout metres; off: how far from the walking line
            public Vector2 move;         // evasion velocity
            public Act act; public float actTime, actEnd, notice, nerve;
            public float yaw; public Vector2 watch;
        }

        // a moving car as the walkers see it, in layout space
        struct Threat { public Vector2 p, dir; public float speed, halfW, halfL, y; public bool horn; }

        // the loop people walk: the block's kerb line, moved in
        class Walk { public Vector2[] p; public float[] cum; public float len; }
        readonly Dictionary<int, Walk> walks = new Dictionary<int, Walk>();
        Walk WalkOf(CityLayout.Block b)
        {
            if (walks.TryGetValue(b.id, out var w)) return w; float d = b.use == BlockUse.Park ? 1.5f : b.region == Region.OldTown ? 1.5f : 2.7f; var o = new List<Vector2>(); int n = b.poly.Length;
            for (int i = 0; i < n; i++) { var t = b.poly[(i + 1) % n] - b.poly[(i - 1 + n) % n]; var q = b.poly[i] + new Vector2(-t.y, t.x).normalized * d; if (o.Count == 0 || (o[o.Count - 1] - q).sqrMagnitude > 0.6f) o.Add(q); }
            w = new Walk { p = o.ToArray(), cum = new float[o.Count + 1] }; for (int i = 0; i < o.Count; i++) w.cum[i + 1] = w.cum[i] + (o[(i + 1) % o.Count] - o[i]).magnitude; w.len = w.cum[o.Count]; return walks[b.id] = w;
        }

        readonly List<Ped> peds = new List<Ped>();
        readonly List<Threat> threats = new List<Threat>();
        List<CityLayout.Block> land;
        Transform focus;

        void Awake() => Instance = this;

        void Start()
        {
            land = CityLayout.Get().blocks.FindAll(b => b.use != BlockUse.Water && b.use != BlockUse.Yard && b.area > 200f);
            for (int i = 0; i < 200; i++)
            {
                var go = Instantiate(prefabs[i % prefabs.Length], transform);
                go.SetActive(false);
                var p = new Ped { body = go.GetComponent<Person>() };
                p.body.Dress();
                p.scale = Random.Range(0.92f, 1.08f) * (i % prefabs.Length >= prefabs.Length / 2 ? 0.95f : 1f);
                go.transform.localScale = Vector3.one * p.scale;
                p.phone = Random.value < 0.35f;
                p.nerve = Random.Range(0.1f, 0.3f); // reaction time
                peds.Add(p);
            }
        }

        public void SetFocus(Transform t) => focus = t;

        void Spawn(Ped p, Vector3 near, float min, float max)
        {
            for (int k = 0; k < 14 && close.Count > 0; k++)
            {
                var b = close[Random.Range(0, close.Count)]; var w = WalkOf(b); if (w.len < 30f) continue;
                p.block = b; p.walk = w; p.len = w.len; p.t = Random.value * p.len; p.dir = Random.value < 0.5f ? 1 : -1; p.lane = (Random.value - 0.5f) * (b.region == Region.OldTown ? 0.7f : 1.2f); LoopPos(p, out p.pos, out float yaw); float d = Vector2.Distance(p.pos, new Vector2(near.x, near.z)); if (d < min || d > max) continue;
                p.baseSpeed = (1.1f + Random.value * 0.6f) * p.scale; p.speed = p.baseSpeed;
                p.pause = 0; p.off = Vector2.zero; p.act = Act.Walk; p.actTime = p.notice = 0;
                p.active = true;
                p.yaw = yaw + (p.dir < 0 ? 180f : 0f);
                p.body.gameObject.SetActive(true);
                return;
            }
            p.active = false; p.body.gameObject.SetActive(false);
        }

        // the point on the walking line (with the walker's lane) and the direction of +t
        void LoopPos(Ped p, out Vector2 at, out float yaw)
        {
            var w = p.walk; float t = Mathf.Repeat(p.t, p.len); int lo = 0, hi = w.p.Length - 1; while (lo < hi) { int m = (lo + hi + 1) >> 1; if (w.cum[m] <= t) lo = m; else hi = m - 1; }
            var a = w.p[lo]; var b = w.p[(lo + 1) % w.p.Length]; float L = Mathf.Max(1e-3f, w.cum[lo + 1] - w.cum[lo]), u = (t - w.cum[lo]) / L; var dir = (b - a) / L; float x = a.x + dir.x * L * u, z = a.y + dir.y * L * u; yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            float yr = yaw * Mathf.Deg2Rad;
            at = new Vector2(x + Mathf.Cos(yr) * p.lane, z - Mathf.Sin(yr) * p.lane);
        }

        readonly List<CityLayout.Block> close = new List<CityLayout.Block>(); float closeTimer;

        void GatherThreats()
        {
            threats.Clear();
            foreach (var v in VehicleController.All)
            {
                if (!v || !v.spec) continue;
                var wp = v.transform.position;
                bool horn = v.controls.horn;
                var vel = v.transform.forward * v.ForwardSpeed;
                float sp = v.SpeedMs;
                if (sp < 1.2f && !horn) continue;
                var b = sp > 1.2f ? vel : v.transform.forward; var a = wp; var d = new Vector2(b.x, b.z);
                threats.Add(new Threat { p = new Vector2(a.x, a.z), dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up, speed = sp, halfW = v.spec.body.width * 0.5f, halfL = v.spec.body.length * 0.5f, y = wp.y, horn = horn });
            }
        }

        // free ground beside the walker? (walls, lamps and trees have colliders; cars do not count)
        static bool Clear(Vector2 from, Vector2 dir, float dist)
        {
            var a = from; var b = from + dir * dist;
            var o = new Vector3(a.x, CityLayout.Curb + 0.9f, a.y); var d = new Vector3(b.x, CityLayout.Curb + 0.9f, b.y) - o;
            return !Physics.SphereCast(o, 0.25f, d.normalized, out var hit, d.magnitude + 0.2f, ~0, QueryTriggerInteraction.Ignore) || hit.rigidbody;
        }

        // decide what to do about the cars around
        void React(Ped p)
        {
            bool down = p.act == Act.Dive && p.actTime < 1.3f;
            if (down) return;
            foreach (var c in threats)
            {
                if (Mathf.Abs(c.y - CityLayout.Curb) > 2.5f) continue;
                var r = p.pos - c.p;
                if (r.sqrMagnitude > 60f * 60f) continue;
                float along = Vector2.Dot(r, c.dir);
                var right = new Vector2(c.dir.y, -c.dir.x);
                float lat = Vector2.Dot(r, right), aLat = Mathf.Abs(lat);
                float body = c.halfW + 0.4f; // the car's side plus the walker's own width
                if (along < -c.halfL - 0.3f) continue;
                float eta = c.speed > 1f ? Mathf.Max(0f, along - c.halfL) / c.speed : 99f;
                bool touching = along < c.halfL + 0.35f && aLat < body;
                if (along < c.halfL && aLat < c.halfW) overlaps++;
                if (eta < 1.9f && aLat < body + 0.75f && c.speed > 1.5f || touching)
                {
                    if (p.act == Act.Dive || (p.act == Act.Sprint && !touching && eta > 0.35f)) return;
                    // a moment to notice (none when the car is on top of them)
                    if (!touching && eta > 0.5f && p.notice < p.nerve) { p.notice += Time.deltaTime; return; }
                    float side = lat >= 0f ? 1f : -1f;
                    float need = body + 0.55f - aLat;
                    if (!Clear(p.pos, right * side, need + 0.3f)) { side = -side; need = body + 0.55f + aLat; }
                    var away = right * side;
                    float pace = need / Mathf.Max(eta - 0.1f, 0.05f);
                    p.watch = c.p;
                    if (!touching && need < 0.75f && eta > 0.35f) Begin(p, Act.StepBack, away * (need / 0.45f), Person.JumpTime);
                    else if (!touching && pace < 4.6f) Begin(p, Act.Sprint, away * Mathf.Max(3.4f, pace), Mathf.Clamp(eta + 0.5f, 0.8f, 2.4f));
                    else
                    {
                        // a dive: in the air for as long as it takes, hard and flat
                        float v = Mathf.Clamp((need + 0.5f) / Mathf.Clamp(eta, 0.16f, 0.5f), 4.2f, 10f);
                        Begin(p, Act.Dive, away * v + c.dir * Mathf.Min(1.5f, c.speed * 0.08f), Person.DiveTime);
                    }
                    return;
                }
                // near miss coming, or a horn: stop, turn and watch it go by
                bool near = eta < 2.4f && aLat < body + 3f && c.speed > 7f;
                bool honked = c.horn && along > 0f && r.sqrMagnitude < 26f * 26f && aLat < 7f;
                if ((near || honked) && p.act == Act.Walk && p.speed > 0.2f)
                {
                    p.watch = c.p;
                    float side = lat >= 0f ? 1f : -1f;
                    if (honked && aLat < body + 1.6f && Clear(p.pos, right * side, 1.2f)) Begin(p, Act.Sprint, right * side * 3.2f, 0.7f);
                    else Begin(p, Act.Watch, Vector2.zero, 1.4f + p.nerve * 3f);
                    return;
                }
            }
            if (p.act == Act.Walk) p.notice = Mathf.Max(0f, p.notice - Time.deltaTime);
        }

        void Begin(Ped p, Act a, Vector2 move, float time) { if (a == Act.Dive) dodges++; else if (a == Act.StepBack) hops++; else if (a == Act.Sprint) sprints++; p.act = a; p.move = move; p.actTime = 0f; p.actEnd = time; p.notice = 0f; p.pause = 0f; }

        void Update()
        {
            if (!focus || land == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            var P = focus.position; var cam = Camera.main ? Camera.main.transform.position : P;
            closeTimer -= dt; if (closeTimer <= 0f) { closeTimer = 1f; close.Clear(); foreach (var b in land) if (P.x > b.x0 - 240f && P.x < b.x1 + 240f && P.z > b.z0 - 240f && P.z < b.z1 + 240f) close.Add(b); }
            GatherThreats();
            for (int i = 0; i < peds.Count; i++)
            {
                var p = peds[i];
                if (i >= count) { if (p.active) { p.active = false; p.body.gameObject.SetActive(false); } continue; }
                if (!p.active) { Spawn(p, P, 0f, 260f); if (!p.active) continue; }
                else if ((p.pos - new Vector2(P.x, P.z)).sqrMagnitude > 300f * 300f) { Spawn(p, P, 130f, 280f); if (!p.active) continue; }

                LoopPos(p, out var line, out float yaw0);
                var before = p.pos;
                p.pos = line + p.off;
                if (threats.Count > 0) React(p);

                Person.Clip clip; float pace = 0f, want; float turn = 260f;
                p.actTime += dt;
                float walkYaw = yaw0 + (p.dir < 0 ? 180f : 0f);
                switch (p.act)
                {
                    case Act.Dive:
                    {
                        // full speed until the landing, then a short slide
                        float k = 1f - Mathf.Clamp01((p.actTime - 0.5f) / 0.3f);
                        if (p.actTime < 0.07f) k *= 0.5f;
                        p.off += p.move * (k * dt);
                        clip = Person.Clip.Dive; p.speed = 0f;
                        want = Yaw(p.move); turn = p.actTime < 0.2f ? 1500f : 0f;
                        break;
                    }
                    case Act.Sprint:
                        p.off += p.move * dt; pace = p.move.magnitude; p.speed = pace;
                        clip = Person.Clip.Run; want = Yaw(p.move); turn = 900f;
                        break;
                    case Act.StepBack:
                    {
                        // the leap clip travels toward its local +x
                        float k = Mathf.Clamp01(p.actTime / Person.JumpTime);
                        if (k > 0.25f && k < 0.75f) p.off += p.move * dt;
                        clip = Person.Clip.Jump; p.speed = 0f;
                        want = Mathf.Atan2(-p.move.y, p.move.x) * Mathf.Rad2Deg; turn = 1200f;
                        break;
                    }
                    case Act.Watch:
                        clip = Person.Clip.Startle; p.speed = Mathf.MoveTowards(p.speed, 0f, dt * 6f);
                        p.t += p.speed * p.dir * dt;
                        want = Yaw(p.watch - p.pos); turn = 420f;
                        foreach (var c in threats) if ((c.p - p.watch).sqrMagnitude < 9f) { p.watch = c.p; break; }
                        break;
                    default:
                    {
                        if (p.pause > 0) p.pause -= dt;
                        else if (Random.value < dt * 0.02f) { p.pause = 3 + Random.value * 5; p.pauseClip = p.phone ? Person.Clip.Phone : Person.Clip.Idle; }
                        clip = p.pause > 0 ? p.pauseClip : Person.Clip.Walk;
                        float goal = p.pause > 0 ? 0f : p.baseSpeed;
                        p.speed = Mathf.MoveTowards(p.speed, goal, dt * 3f);
                        p.t += p.speed * p.dir * dt;
                        // back to the walking line at a stroll
                        if (p.pause <= 0) p.off = Vector2.MoveTowards(p.off, Vector2.zero, dt * 0.7f);
                        var step = p.pos - before;
                        want = p.pause > 0 || step.sqrMagnitude < 1e-6f ? walkYaw : Mathf.LerpAngle(walkYaw, Yaw(step), 0.6f);
                        pace = p.speed;
                        break;
                    }
                }
                if (p.act != Act.Walk && p.actTime >= p.actEnd)
                {
                    // shaken: turn round and look at what just happened before walking on
                    bool shaken = p.act == Act.Sprint || p.act == Act.Dive;
                    p.act = Act.Walk;
                    if (shaken) Begin(p, Act.Watch, Vector2.zero, 1.6f + p.nerve * 4f);
                }
                p.yaw = Mathf.MoveTowardsAngle(p.yaw, want, turn * dt);
                bool near = (new Vector3(p.pos.x, CityLayout.Curb, p.pos.y) - cam).sqrMagnitude < animateDistance * animateDistance;
                p.body.Step(clip, dt, Mathf.Max(pace, p.speed), p.scale, near);
                var at = line + p.off;
                p.body.transform.SetPositionAndRotation(new Vector3(at.x, Ground(p, at), at.y), Quaternion.Euler(0, p.yaw, 0));
            }
        }

        // pavement height, or the road's when a dodge ends beyond the kerb
        static float Ground(Ped p, Vector2 at)
        {
            if (p.off.sqrMagnitude < 1f || CityLayout.Inside(p.block.poly, at.x, at.y)) return CityLayout.Curb;
            float o = 9f; var q = p.block.poly; for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) { var d = q[i] - q[j]; float t = Mathf.Clamp01(Vector2.Dot(at - q[j], d) / Mathf.Max(1e-6f, d.sqrMagnitude)); o = Mathf.Min(o, (q[j] + d * t - at).magnitude); } return Mathf.Lerp(CityLayout.Curb, 0.01f, Mathf.Clamp01(o / 0.25f));
        }

        // for the test log: how many dodged and how often a car overlapped someone
        int dodges, hops, sprints, overlaps;
        public string Report => $" peds: dives={dodges} hops={hops} sprints={sprints} overlapFrames={overlaps}";

        static float Yaw(Vector2 d) => d.sqrMagnitude < 1e-8f ? 0f : Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
    }
}
