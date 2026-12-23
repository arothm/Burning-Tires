using System.Collections.Generic;
using BurningTires.World;
using UnityEngine;

namespace BurningTires.Vehicles
{
    // AI racer (port of AIDriver.js): Stanley-style steering on a moving racing line, speed
    // planning from the curvature ahead and the car's grip, overtaking, nitro on straights,
    // rubber-banding against the player, small mistakes and stuck recovery.
    // Unity is left-handed: positive lateral, curvature and steer all point to the right.
    public class AIDriver
    {
        public readonly VehicleController v;
        public RaceTrack track;
        public float skill, baseSkill, aggression, laneBias;
        public System.Action<VehicleController, float, float> place; // reset to (s, lateral)

        public RaceTrack.Proj info;
        public int hint = -1;
        public float progress; // metres along the race (laps included)

        float targetLat, stuckTimer, reverseTimer, mistakeTimer, wobble;
        int overtakeSide, stuckCount;
        const float G = 9.81f;

        public AIDriver(VehicleController v, RaceTrack track, float skill, float aggression, float laneBias)
        {
            this.v = v; this.track = track; this.skill = baseSkill = skill; this.aggression = aggression; this.laneBias = laneBias;
            mistakeTimer = 3f + Random.value * 10f;
        }

        public void Project()
        {
            var p = v.transform.position;
            info = track.Project(p.x, p.z, hint);
            hint = info.index;
        }

        public void ResetState() { stuckTimer = reverseTimer = 0; stuckCount = 0; overtakeSide = 0; targetLat = info.lateral; }

        // others: every car's driver (for traffic avoidance); playerProgress for rubber-banding
        public void Update(float dt, IList<AIDriver> others, float playerProgress, bool racing)
        {
            var T = track; var c = new CarControls();
            float s = info.s, speed = v.SpeedMs, L = T.length;
            float gap = progress - playerProgress;
            float band = Mathf.Clamp(-gap / 400f, -1f, 1f);
            skill = baseSkill * (1f + band * (band > 0 ? 0.07f : 0.05f));

            mistakeTimer -= dt;
            if (mistakeTimer < 0) { wobble = (Random.value - 0.5f) * 0.25f * (1.1f - skill); mistakeTimer = 6f + Random.value * 14f; }
            wobble *= 1f - dt * 1.5f;

            float look = 9f + speed * 0.5f;
            float curvAhead = T.CurvatureAt(s + look * 1.6f) * 0.6f + T.CurvatureAt(s + look * 0.8f) * 0.4f;
            float ideal = Mathf.Clamp(curvAhead * 650f, -1f, 1f) * (T.halfWidth - 2.3f) + laneBias;

            bool blocked = false;
            foreach (var o in others)
            {
                if (o == null || o == this) continue;
                float ds = o.info.s - s;
                if (ds > L / 2) ds -= L; else if (ds < -L / 2) ds += L;
                if (ds > 0 && ds < 22f + Mathf.Max(speed * 0.3f, (speed - o.v.SpeedMs) * 2f)) // see a stopped or slow car from further away
                {
                    float dl = o.info.lateral - targetLat;
                    if (Mathf.Abs(dl) < 3.4f && o.v.SpeedMs < speed + 3f)
                    {
                        if (overtakeSide == 0) overtakeSide = o.info.lateral > 0 ? -1 : 1;
                        ideal = Mathf.Clamp(o.info.lateral + overtakeSide * 4.2f, -(T.halfWidth - 1.5f), T.halfWidth - 1.5f);
                        if (ds < 9f && Mathf.Abs(dl) < 2.4f) blocked = true;
                    }
                }
            }
            if (!blocked && Random.value < dt * 0.3f) overtakeSide = 0;
            targetLat = Mathf.Lerp(targetLat, Mathf.Clamp(ideal, -(T.halfWidth - 1.4f), T.halfWidth - 1.4f), Mathf.Clamp01(dt * 1.3f));

            // lateral control: heading error, cross-track error, curvature feed-forward, yaw damping
            float preview = s + 2f + speed * 0.28f;
            float yaw = v.transform.eulerAngles.y * Mathf.Deg2Rad;
            float headErr = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, T.YawAt(preview) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float kPath = T.CurvatureAt(preview);
            float e = info.lateral - targetLat; // > 0: right of the line -> steer left
            float vs = Mathf.Max(speed, 1f);
            float delta = headErr - Mathf.Atan(1.4f * e / (vs + 3f)) + Mathf.Atan(v.spec.body.wheelbase * kPath) - 0.06f * (v.YawRate - vs * kPath);
            if (v.ForwardSpeed < -0.5f) delta = -delta;
            var P = v.Physics;
            float limit = P.steerMax * Mathf.Lerp(1f, 0.2f, Mathf.Clamp01((speed - 4f) / 62f));
            float steer = Mathf.Clamp(delta / limit, -1f, 1f) + wobble;

            // speed planning
            float decel = 8.5f * skill, mu = P.grip * 0.94f * skill, kd = mu * P.downforce / P.mass;
            float targetSpeed = 120f, brakeDist = speed * speed / (2f * decel) + 35f;
            for (float d = 0; d < brakeDist; d += 4f)
            {
                float k = Mathf.Abs(T.CurvatureAt(s + d)) * T.cornerFactor;
                float denom = k - kd;
                float vmax = denom <= 1e-5f ? 120f : Mathf.Sqrt(mu * G / denom);
                float allowed = Mathf.Sqrt(vmax * vmax + 2f * decel * Mathf.Max(0, d - 6f));
                if (allowed < targetSpeed) targetSpeed = allowed;
            }
            if (blocked) targetSpeed = Mathf.Min(targetSpeed, speed - 2f);

            float throttle, brake = 0f;
            if (speed < targetSpeed - 1f) throttle = 1f;
            else if (speed > targetSpeed + 1.5f) { throttle = 0f; brake = Mathf.Clamp((speed - targetSpeed) / 6f, 0.2f, 1f); }
            else throttle = 0.45f;
            if (Mathf.Abs(v.Beta) > 0.2f) throttle *= 0.6f;

            bool straight = true;
            for (float d = 0; d < 160f; d += 20f) if (Mathf.Abs(T.CurvatureAt(s + d)) > 1f / 260f) { straight = false; break; }
            bool nitro = straight && speed > 22f && v.Nitro > 0.25f && throttle > 0.9f && Random.value < 0.6f + aggression * 0.4f;

            // stuck recovery
            if (racing && speed < 1.5f && reverseTimer <= 0) stuckTimer += dt; else stuckTimer = Mathf.Max(0, stuckTimer - dt);
            if (stuckTimer > 2.2f) { reverseTimer = 1.3f; stuckTimer = 0; stuckCount++; }
            if (stuckCount > 2) { stuckCount = 0; place?.Invoke(v, s, targetLat); return; }
            if (reverseTimer > 0)
            {
                reverseTimer -= dt;
                c.brake = 1f; c.steer = steer > 0 ? -1f : 1f;
                v.controls = c;
                return;
            }
            if (speed > 6f) stuckCount = 0;
            c.throttle = throttle; c.brake = brake; c.steer = Mathf.Clamp(steer, -1f, 1f); c.nitro = nitro;
            v.controls = c;
        }
    }
}
