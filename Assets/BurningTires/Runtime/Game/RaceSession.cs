using System.Collections.Generic;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.Game
{
    // A race on city streets (port of Race.js): the circuit is a loop of real streets with the
    // side roads closed by barriers. AI rivals from the event's tier, a countdown, laps with
    // half-way checks, live positions, DNF on a wreck, and at night the police join in: after
    // the finish the streets open and the player has to escape them to keep the prize.
    public class RaceSession
    {
        public enum State { Countdown, Racing, Finished, Escape, Done }

        public class Racer
        {
            public VehicleController v;
            public AIDriver ai;      // every car has one (projection); the player's drives only on autopilot
            public bool autopilot;
            public string name;
            public bool player, finished, dnf;
            public int lap;
            public bool halfway, crossed;
            public bool rails; public float railS, railSpeed;
            public float prevS, progress, finishTime, lapStart, bestLap = float.MaxValue;
        }

        public readonly CareerData.RaceEvent ev;
        public readonly CityLayout.Location loc;
        public readonly RaceRoute route;
        public readonly RaceTrack track;
        public readonly int laps;
        public readonly List<Racer> racers = new List<Racer>();
        public Racer playerRacer;
        public State state;
        public float time, countdown = 3.5f;
        public bool night;
        public Police police;
        public int finishPlace;
        public string resultNote;
        public int prize;

        readonly GameManager gm;
        readonly List<GameObject> props = new List<GameObject>();
        readonly List<AIDriver> drivers = new List<AIDriver>();
        float finishedTimer, offRouteTimer;
        const float OffRoute = 24f;

        public RaceSession(GameManager gm, CityLayout.Location loc, bool autopilot)
        {
            this.gm = gm; this.loc = loc; ev = loc.ev;
            var W = CityLayout.Get();
            route = new RaceRoute(W, loc.plan, ev);
            track = route.Track;
            laps = route.laps;
            night = GameManager.IsNight(gm.Hour);

            Traffic.Instance?.SetEnabled(false);
            CityWorld.Instance?.SetMarkersVisible(false);
            BuildProps(W);

            // grid: the player starts in the back half of the field
            var diff = ev.Difficulty;
            int n = diff.opponents;
            var pool = gm.roster.InTier(ev.tier);
            pool.Sort((a, b) => a.PI.CompareTo(b.PI));
            if (ev.diff == "easy" && pool.Count > 2) pool = pool.GetRange(0, 2);
            else if (ev.diff == "hard" && pool.Count > 2) pool = pool.GetRange(pool.Count - 2, 2);
            int pSlot = Mathf.Clamp(Mathf.CeilToInt(n * 0.6f) + Random.Range(0, 2), 0, n);
            var used = new HashSet<Color> { gm.owned.color };
            int ai = 0;
            for (int k = 0; k <= n; k++)
            {
                float s = track.length - RaceTrack.GridS(k), lat = RaceTrack.GridLateral(k);
                var pos = track.PointAt(s, lat) + Vector3.up * 0.4f;
                float yaw = track.YawAt(s) * Mathf.Rad2Deg;
                Racer r;
                if (k == pSlot)
                {
                    gm.SpawnPlayer(gm.owned, pos, yaw);
                    r = new Racer { v = gm.player, name = "YOU", player = true, autopilot = autopilot, ai = new AIDriver(gm.player, track, 1f, 0.5f, 0f) };
                    playerRacer = r;
                }
                else
                {
                    var spec = pool[(ai + Random.Range(0, pool.Count)) % pool.Count];
                    var go = Object.Instantiate(spec.prefab, pos, Quaternion.Euler(0, yaw, 0));
                    var v = go.GetComponent<VehicleController>();
                    var input = go.GetComponent<CarInput>(); if (input) input.enabled = false;
                    v.isPlayer = false;
                    var P = spec.ClonePhysics();
                    float up = ev.diff == "hard" ? 1f : ev.diff == "medium" ? 0.5f : 0f;
                    P.torque *= 1f + 0.06f * up; P.grip += 0.03f * up;
                    v.SetPhysics(P);
                    var dmg = go.GetComponent<CarDamage>(); if (dmg) dmg.damageScale = 0.4f;
                    Color paint = gm.roster.paints[Random.Range(0, gm.roster.paints.Length)];
                    for (int t = 0; used.Contains(paint) && t < 20; t++) paint = gm.roster.paints[Random.Range(0, gm.roster.paints.Length)];
                    used.Add(paint);
                    CarAppearance.Apply(go, paint, gm.roster.rimColors[Random.Range(0, gm.roster.rimColors.Length)], gm.roster.calipers[Random.Range(0, gm.roster.calipers.Length)],
                        Random.value < 0.3f ? Color.HSVToRGB(Random.value, 0.8f, 1f) : (Color?)null);
                    var lights = go.GetComponent<CarLights>(); if (lights) { lights.castLight = false; lights.headlights = night || gm.Headlights; }
                    float skill = diff.skill * (0.97f + Random.value * 0.06f);
                    r = new Racer { v = v, name = gm.roster.aiNames[ai % gm.roster.aiNames.Length], autopilot = true, ai = new AIDriver(v, track, skill, Random.value, (Random.value - 0.5f) * 1.5f) };
                    ai++;
                }
                r.ai.place = Place; drivers.Add(r.ai);
                racers.Add(r);
            }
            foreach (var r in racers) { r.v.Frozen = true; Project(r); r.prevS = Info(r).s; r.progress = Info(r).s - track.length; }
            if (night) police = new Police(gm, this);
            state = State.Countdown;
        }

        // ------------------------------------------------------------ props: closed side roads, start gantry
        void BuildProps(CityLayout W)
        {
            // barriers close every side road; for each junction, the roads the race does not use
            var used = new HashSet<int>(loc.plan.edges); var done = new HashSet<int>(); if (W.edges.Find(e => e.Sky) is CityLayout.Edge skyEdge && !loc.plan.sky) used.Add(skyEdge.id); // its ramps start inside the boulevard
            var racing = new HashSet<int>(loc.plan.edges); bool OnRoute(Vector3 p) => W.Nearest(p.x, p.z, out var h, 40f, p.y, q => racing.Contains(q.id)) && h.dist < (h.edge.Sky ? 6f : h.edge.w * 0.5f) + 2.2f && Mathf.Abs(h.p.y - p.y) < 4.5f;
            foreach (var nd in route.nodes)
            {
                if (!done.Add(nd.node.id)) continue;
                foreach (int id in nd.node.edges)
                {
                    if (used.Contains(id)) continue; var e = W.edges[id]; bool atA = e.a == nd.node.id; float w = e.Sky ? 12f : e.w; int pieces = Mathf.CeilToInt(w / 4f);
                    Vector3 Piece(float from, int i) => e.At(atA ? from : e.len - from, -w / 2 + 2f + i * (w - 4f) / Mathf.Max(1, pieces - 1));
                    // roads that part at a narrow angle share their asphalt for a while: close this one where it is clear of the race
                    float near = Mathf.Min((atA ? e.trimA : e.trimB) + 3f, e.len * 0.45f), at = near; bool ramp = false; foreach (int q in nd.node.edges) if (racing.Contains(q) && W.edges[q].Sky) ramp = true;
                    if (!ramp) { bool Clear(float from) { for (int i = 0; i < pieces; i++) if (OnRoute(Piece(from, i))) return false; return true; } while (at < e.len * 0.45f && at < near + 120f && !Clear(at)) at += 4f; if (!Clear(at)) at = near; }
                    float s = atA ? at : e.len - at; var d = e.Dir(s);
                    for (int i = 0; i < pieces; i++) if (!OnRoute(Piece(at, i))) props.Add(Object.Instantiate(gm.barrierPrefab, Piece(at, i), Quaternion.LookRotation(new Vector3(d.x, 0, d.y) * (atA ? 1f : -1f))));
                }
            }
            // gantry over the start line
            var sp = track.PointAt(0);
            float yaw = track.YawAt(0) * Mathf.Rad2Deg;
            var g = Object.Instantiate(gm.gantryPrefab, sp, Quaternion.Euler(0, yaw, 0));
            g.transform.localScale = new Vector3(Mathf.Max(1f, route.startWidth / 16f), 1f, 1f);
            props.Add(g);
            // arrow boards on the outside of corners
            foreach (var nd in route.nodes)
            {
                if (!nd.corner) continue; float hw = Mathf.Max(nd.from.w, nd.to.w) * 0.5f; var outside = -(nd.dout - nd.din).normalized; var n = nd.node.p; var p = new Vector3(n.x + outside.x * (hw + 0.5f) + nd.din.x * 3f, n.y, n.z + outside.y * (hw + 0.5f) + nd.din.y * 3f); p.y = Mathf.Max(n.y, W.GroundAt(p.x, p.z, n.y));
                var a = Object.Instantiate(gm.arrowPrefab, p, Quaternion.LookRotation(new Vector3(-nd.din.x, 0, -nd.din.y))); if (nd.turn < 0) a.transform.localScale = new Vector3(-1, 1, 1); props.Add(a);
            }
        }

        // A rival beyond the loaded part of the world runs along the route on rails, at the pace a
        // good lap needs, until the ground under it is there again.
        void Rails(Racer r, float dt)
        {
            var st = WorldStream.Instance; if (!st || r.player || !r.v) return; var p = r.v.transform.position; bool gone = st.Ready(p, 45f) < 1f; var rb = r.v.GetComponent<Rigidbody>();
            if (!gone) { if (r.rails) { r.rails = false; rb.isKinematic = false; var f = r.v.transform.forward; rb.linearVelocity = r.dnf ? Vector3.zero : f * r.railSpeed; r.ai.hint = -1; r.ai.Project(); } return; }
            if (!r.rails) { r.rails = true; r.railS = Info(r).s; r.railSpeed = Mathf.Max(8f, r.v.SpeedMs); rb.isKinematic = true; }
            if (r.dnf) return; // a wreck stays where it is
            float curve = 0f; for (int k = 0; k < 4; k++) curve = Mathf.Max(curve, Mathf.Abs(track.CurvatureAt(r.railS + k * 14f))); float want = Mathf.Min(42f, Mathf.Sqrt(9f / Mathf.Max(0.004f, curve))); r.railSpeed = Mathf.MoveTowards(r.railSpeed, want, dt * (want > r.railSpeed ? 4.5f : 11f)); r.railS = track.WrapS(r.railS + r.railSpeed * dt);
            r.v.transform.SetPositionAndRotation(track.PointAt(r.railS, (racers.IndexOf(r) & 1) == 0 ? 2.2f : -2.2f) + Vector3.up * 0.05f, Quaternion.Euler(0, track.YawAt(r.railS) * Mathf.Rad2Deg, 0)); rb.position = r.v.transform.position;
        }

        // ------------------------------------------------------------ helpers
        static RaceTrack.Proj Info(Racer r) => r.ai.info;
        RaceTrack.Proj playerInfo => playerRacer.ai.info;
        static void Project(Racer r) => r.ai.Project();

        public void Place(VehicleController v, float s, float lateral)
        {
            var p = track.PointAt(s, lateral);
            v.ResetTo(p + Vector3.up * 0.3f, track.YawAt(s) * Mathf.Rad2Deg);
            var r = racers.Find(x => x.v == v);
            if (r != null) { r.ai.hint = -1; r.ai.Project(); r.ai.ResetState(); }
        }

        public void ResetPlayer()
        {
            var info = playerInfo;
            Place(playerRacer.v, info.s - 4f, Mathf.Clamp(info.lateral, -3f, 3f));
        }

        public List<Racer> Standings()
        {
            var l = new List<Racer>(racers);
            l.Sort((a, b) =>
            {
                if (a.finished != b.finished) return a.finished ? -1 : 1;
                if (a.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.dnf != b.dnf) return a.dnf ? 1 : -1;
                return b.progress.CompareTo(a.progress);
            });
            return l;
        }

        public int PlayerPosition => Standings().IndexOf(playerRacer) + 1;
        public int PlayerLap => Mathf.Clamp(playerRacer.lap + 1, 1, laps);
        public float PlayerLapTime => time - playerRacer.lapStart;
        public float PlayerProgress01 => Mathf.Clamp01(playerRacer.progress / (track.length * laps));
        public bool PlayerOffRoute => offRouteTimer > 0.5f;

        // ------------------------------------------------------------ update
        public void Update(float dt)
        {
            if (state == State.Countdown)
            {
                int before = Mathf.CeilToInt(countdown - 0.5f);
                countdown -= dt;
                int after = Mathf.CeilToInt(countdown - 0.5f);
                if (after != before && before <= 3) Vehicles.CarAudio.PlayOneShot(after > 0 ? Vehicles.CarAudio.Sfx.Beep : Vehicles.CarAudio.Sfx.BeepHigh, Vector3.zero, 0.7f, true);
                foreach (var r in racers)
                {
                    r.v.Frozen = true;
                    // rivals blip the throttle on the line
                    if (!r.player) r.v.controls = new CarControls { throttle = Mathf.Clamp01(Mathf.PerlinNoise(UnityEngine.Time.time * 1.6f, r.name.Length * 3.7f) * 2.2f - 0.7f) };
                }
                if (countdown <= 0) { state = State.Racing; foreach (var r in racers) { r.v.Frozen = false; r.lapStart = 0; } gm.hud.Toast("GO!", UI.GameUI.Accent); }
                return;
            }
            if (state == State.Done) return;
            time += dt;
            foreach (var r in racers) { Rails(r, dt); Project(r); }
            // laps and progress
            foreach (var r in racers)
            {
                if (r.finished || r.dnf) continue;
                float s = Info(r).s, L = track.length;
                if (s > L * 0.4f && s < L * 0.6f) r.halfway = true;
                if (r.prevS > L * 0.8f && s < L * 0.2f)
                {
                    if (!r.crossed) { r.crossed = true; r.halfway = false; }
                    else if (r.halfway)
                    {
                        r.lap++; r.halfway = false;
                        float lapTime = time - r.lapStart; r.lapStart = time;
                        if (r.lap > 0 && lapTime < r.bestLap) r.bestLap = lapTime;
                        if (r.lap >= laps) { r.finished = true; r.finishTime = time; if (r.player) OnPlayerFinish(); }
                        else if (r.player && r.lap == laps - 1) gm.hud.Toast("FINAL LAP", Color.white);
                    }
                }
                else if (r.prevS < L * 0.2f && s > L * 0.8f && !r.halfway)
                {
                    // backwards over the line
                    if (r.lap > 0) { r.lap--; r.halfway = true; } else r.crossed = false;
                }
                r.prevS = s;
                r.progress = r.lap * L + s - (r.crossed ? 0f : L);
                if (r.v.Wrecked && !r.finished) { r.dnf = true; if (r.player) OnPlayerWreck(); }
            }
            // AI
            var others = drivers;
            foreach (var r in racers)
            {
                r.ai.progress = r.progress;
                if (!r.autopilot) continue;
                if (r.dnf || r.rails) continue;
                r.ai.Update(dt, others, playerRacer.progress, state == State.Racing);
            }
            // the player leaving the circuit
            if (state == State.Racing && !playerRacer.finished)
            {
                if (Mathf.Abs(playerInfo.lateral) > OffRoute) { offRouteTimer += dt; if (offRouteTimer > 4f) { ResetPlayer(); offRouteTimer = 0; gm.hud.Toast("BACK ON TRACK", Color.white); } }
                else offRouteTimer = 0;
            }
            police?.Update(dt, state == State.Escape ? "escape" : "race");
            if (police != null && police.status == Police.Status.Busted && state != State.Done) { Busted(); return; }
            if (state == State.Finished)
            {
                finishedTimer += dt;
                bool all = racers.TrueForAll(r => r.finished || r.dnf);
                if (all || finishedTimer > 8f) Complete();
            }
            else if (state == State.Escape)
            {
                if (police == null || police.status == Police.Status.Escaped) Complete();
            }
        }

        void OnPlayerFinish()
        {
            finishPlace = PlayerPosition;
            gm.hud.Toast(finishPlace == 1 ? "YOU WIN!" : $"FINISHED {Ordinal(finishPlace)}", finishPlace == 1 ? new Color(1f, 0.8f, 0.2f) : Color.white);
            if (playerRacer.autopilot && !gm.TestMode) playerRacer.autopilot = false;
            if (police != null && police.UnitCount > 0)
            {
                state = State.Escape;
                RemoveProps();
                police.StartEscape();
                gm.hud.Toast("POLICE! GET AWAY", new Color(1f, 0.2f, 0.2f));
            }
            else state = State.Finished;
        }

        void OnPlayerWreck()
        {
            finishPlace = 0;
            resultNote = "Wrecked: did not finish";
            Complete();
        }

        void Busted()
        {
            var (cost, paid) = gm.career.BustFine(ev);
            prize = -paid;
            resultNote = $"Busted by the police: fined {Career.Fmt(paid)}";
            finishPlace = -1;
            state = State.Done;
            gm.OnRaceComplete(this);
        }

        void Complete()
        {
            if (state == State.Done) return;
            if (finishPlace == 0 && playerRacer.finished) finishPlace = Standings().IndexOf(playerRacer) + 1;
            prize = gm.career.AwardRace(ev, playerRacer.finished ? finishPlace : 0);
            if (police != null && police.status == Police.Status.Escaped && playerRacer.finished)
            {
                int bonus = gm.career.EscapeBonus(ev, police.disabled);
                prize += bonus;
                resultNote = $"Escaped the police: +{Career.Fmt(bonus)}";
            }
            state = State.Done;
            foreach (var r in racers) if (r.autopilot && r.v) r.v.controls = new CarControls { hold = true }; // finished cars drive on until now, then stop
            gm.OnRaceComplete(this);
        }

        public void Abandon()
        {
            state = State.Done;
            gm.career.AwardRace(ev, 0);
        }

        void RemoveProps() { foreach (var p in props) if (p) Object.Destroy(p); props.Clear(); }

        // remove rivals, police and props; the player keeps driving in free roam
        public void Dispose()
        {
            RemoveProps();
            foreach (var r in racers) if (!r.player && r.v) Object.Destroy(r.v.gameObject);
            police?.Dispose();
            CityWorld.Instance?.SetMarkersVisible(true);
            Traffic.Instance?.SetEnabled(true);
            if (playerRacer?.v) playerRacer.v.Frozen = false;
        }

        public static string Ordinal(int n) => n + (n % 100 >= 11 && n % 100 <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
        public static string Time(float t) => t >= float.MaxValue / 2 ? "--:--.--" : $"{(int)(t / 60)}:{t % 60:00.00}";

        // racers + police cars, for the police AI
        public IEnumerable<AIDriver> Drivers => drivers;
    }
}
