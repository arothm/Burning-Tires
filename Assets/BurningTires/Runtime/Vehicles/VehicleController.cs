using System.Collections.Generic;
using System;
using UnityEngine;

namespace BurningTires.Vehicles
{
    public struct CarControls
    {
        public float throttle, brake, steer; // steer: -1 left .. +1 right
        public bool handbrake, nitro, horn;
        public bool hold; // kept still by the game (menus, showrooms): brakes without a driver, so no brake lights and no reverse gear
    }

    // Vehicle dynamics ported from the three.js game (archive/threejs/src/vehicles/Vehicle.js):
    // Pacejka-style tyres per axle with load sensitivity, a traction circle with traction
    // control, an automatic gearbox, engine braking, nitro, drag, and the stability and
    // counter-steer assists. Here the model drives a Rigidbody: four raycast springs give the
    // axle loads (so weight transfer comes from the suspension), and PhysX handles slopes,
    // kerbs, walls and car-to-car contact.
    //
    // Frame: +Z forward, +X right, +Y up. Positive lateral speed, yaw rate and steer all point
    // to the right. The original equations are mirror-symmetric, so their signs carry over.
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        const float G = 9.81f;

        [Serializable]
        public class Wheel
        {
            public Transform mount;     // at the wheel centre with the suspension fully extended
            public Transform steerPivot; // yaws with the steering (front wheels)
            public Transform spin;      // rolls with the wheel
            public bool front;
            [NonSerialized] public bool grounded;
            [NonSerialized] public float compression, springForce, rot;
            [NonSerialized] public Vector3 contact, normal;
        }

        public CarSpec spec;
        public Wheel[] wheels = new Wheel[4];
        public bool isPlayer = true;
        public LayerMask groundMask = ~0;

        [Header("Suspension")]
        public float travel = 0.16f;
        [Tooltip("Ride frequency (Hz) front and rear; spring rates come from these and the axle loads.")]
        public float freqFront = 1.55f, freqRear = 1.75f;
        [Tooltip("Share of critical damping.")]
        public float dampingRatio = 0.32f;
        [Tooltip("Anti-roll stiffness as a share of the axle's spring rate.")]
        public float antiRollFront = 0.55f, antiRollRear = 0.35f;
        [Tooltip("Height of the tyre force application above the contact, as a share of the CG height (less roll).")]
        public float forceHeight = 0.6f;

        // state, read by the camera, HUD, audio and effects
        public CarControls controls;
        public static readonly List<VehicleController> All = new List<VehicleController>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
        public int Gear { get; private set; } = 1;
        public float Rpm { get; private set; }
        public float SpeedMs { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float Steer { get; private set; }
        float rearSteer;
        public float Nitro { get; private set; } = 1f;
        public bool NitroActive { get; private set; }
        public bool Limiter { get; private set; }
        public float WheelSpin { get; private set; }
        public float RearSlide { get; private set; }
        public float FrontSlide { get; private set; }
        public bool Drifting { get; private set; }
        public int GroundedWheels { get; private set; }
        public event Action<bool> Shifted;   // true = up
        public event Action Backfire;

        Rigidbody rb;
        CarPhysics P;
        CarBody B;
        Handling handling;
        float a, b, wheelbase;  // CG to front/rear axle
        float shiftTimer, reverseTimer, lastThrottle, longAcc;
        float surfaceGrip = 1f;
        float[] restLoad = new float[4], kSpring = new float[4], cDamp = new float[4];
        CarDamage damage;

        public float WetGrip { get; set; } = 1f; // set by the weather
        public float SurfaceGrip { get => surfaceGrip; set => surfaceGrip = value; }
        public CarDamage Damage => damage;
        public bool Wrecked => damage && damage.Wrecked;
        public bool Frozen { get; set; }

        // the physics in use: the spec's, or an upgraded copy (career parts)
        public CarPhysics Physics => P;
        public float YawRate => rb ? rb.angularVelocity.y : 0f;
        // body slip angle (radians, positive = sliding toward the right)
        public float Beta
        {
            get
            {
                if (!rb) return 0f;
                var v = transform.InverseTransformDirection(rb.linearVelocity);
                return v.z > 2f ? Mathf.Atan2(v.x, v.z) : 0f;
            }
        }
        public void SetPhysics(CarPhysics p) { P = p; Setup(); }
        public void RefillNitro(float amount) { Nitro = Mathf.Clamp01(Nitro + amount); }

        void Awake()
        {
            if (!GetComponent<CarAudio>()) gameObject.AddComponent<CarAudio>();
            rb = GetComponent<Rigidbody>();
            if (P == null) P = spec.physics;
            Setup();
        }

        void Setup()
        {
            if (!rb) rb = GetComponent<Rigidbody>();
            B = spec.body;
            handling = isPlayer ? Handling.Sport : Handling.Raw;
            wheelbase = B.wheelbase;
            b = wheelbase * P.weightFront;
            a = wheelbase - b;
            rb.mass = P.mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // CG between the axles by the weight split, low in the body
            // the rear axle sits at axleShift - wheelbase/2, the CG b metres ahead of it
            rb.centerOfMass = new Vector3(0f, P.cgHeight - 0.12f, B.axleShift - wheelbase * 0.5f + b);
            float I = P.mass * (a * a + b * b) * 0.55f;
            // x = pitch, y = yaw (as in the original), z = roll
            rb.inertiaTensor = new Vector3(I * 0.95f, I, P.mass * 0.5f);
            rb.inertiaTensorRotation = Quaternion.identity;
            Rpm = P.idle;
            damage = GetComponent<CarDamage>();

            // springs: each corner holds its static share of the weight at the designed ride
            // height (compression = travel), with a rate from the ride frequency
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float share = front ? P.weightFront : 1f - P.weightFront;
                float cornerMass = P.mass * share * 0.5f;
                float w = 2f * Mathf.PI * (front ? freqFront : freqRear);
                restLoad[i] = cornerMass * G;
                kSpring[i] = cornerMass * w * w;
                cDamp[i] = 2f * dampingRatio * Mathf.Sqrt(kSpring[i] * cornerMass);
            }
        }

        float TorqueAt(float rpm)
        {
            float t = rpm < P.peakRpm
                ? 0.55f + 0.45f * Mathf.Sin(Mathf.Clamp01((rpm - P.idle) / (P.peakRpm - P.idle)) * Mathf.PI / 2f)
                : 1f - 0.28f * Mathf.Pow(Mathf.Clamp((rpm - P.peakRpm) / (P.redline - P.peakRpm), 0f, 1.2f), 1.5f);
            return P.torque * t;
        }

        float Ratio => (Gear == -1 ? 3.2f : P.gears[Gear - 1]) * P.final;

        static float Pac(float alpha, float B, float C) => Mathf.Sin(C * Mathf.Atan(B * alpha));

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Suspension(dt);
            Drive(dt);
        }

        void Suspension(float dt)
        {
            GroundedWheels = 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                Vector3 origin = w.mount.position + transform.up * travel;
                float len = travel * 2f + B.RadiusAt(w.front);
                if (UnityEngine.Physics.Raycast(origin, -transform.up, out var hit, len, groundMask, QueryTriggerInteraction.Ignore))
                {
                    float prev = w.compression;
                    w.compression = Mathf.Clamp(len - hit.distance, 0f, travel * 2f);
                    float vel = (w.compression - prev) / dt;
                    // progressive bump stop in the last 3 cm
                    float bump = Mathf.Max(0f, w.compression - (travel * 2f - 0.03f));
                    w.springForce = Mathf.Max(0f, restLoad[i] + (w.compression - travel) * kSpring[i] + bump * bump * kSpring[i] * 60f + vel * cDamp[i]);
                    w.grounded = true;
                    w.contact = hit.point;
                    w.normal = hit.normal;
                    rb.AddForceAtPosition(transform.up * w.springForce, w.mount.position);
                    GroundedWheels++;
                }
                else
                {
                    w.grounded = false;
                    w.compression = Mathf.MoveTowards(w.compression, 0f, dt * 2f);
                    w.springForce = 0f;
                }
            }
            // anti-roll bars
            AntiRoll(0, 1, kSpring[0] * antiRollFront);
            AntiRoll(2, 3, kSpring[2] * antiRollRear);
        }

        void AntiRoll(int l, int r, float k)
        {
            var wl = wheels[l]; var wr = wheels[r];
            float f = (wl.compression - wr.compression) * k;
            if (wl.grounded) rb.AddForceAtPosition(transform.up * f, wl.mount.position);
            if (wr.grounded) rb.AddForceAtPosition(-transform.up * f, wr.mount.position);
        }

        void Drive(float dt)
        {
            var c = controls;
            // held cars (the grid before the start, menus) stand on their brakes in neutral; the driver may rev
            bool held = Frozen || c.hold;
            float rev = Frozen ? c.throttle : 0f;
            if (held) { c = default; c.brake = 1f; c.handbrake = true; }
            if (Wrecked) { c.throttle = 0f; c.brake = 0.3f; c.nitro = false; c.handbrake = true; }
            var H = isPlayer ? handling : Handling.Raw;
            Vector3 up = transform.up;
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 v = rb.linearVelocity;
            float vF = Vector3.Dot(v, fwd), vL = Vector3.Dot(v, right);
            float speed = Mathf.Sqrt(vF * vF + vL * vL);
            float yawRate = rb.angularVelocity.y;
            float R = B.DriveRadius, m = P.mass;

            // --- gear selection (auto box with reverse)
            float throttle = c.throttle, brake = c.brake;
            // (a held car must not read its brakes as "reverse, please": the whole grid used to back up)
            if (held) { if (Gear < 1) Gear = 1; reverseTimer = 0f; }
            else if (Gear > 0 && vF < 0.6f && c.brake > 0.5f && c.throttle < 0.1f)
            {
                reverseTimer += dt;
                if (reverseTimer > 0.25f) { Gear = -1; reverseTimer = 0f; }
            }
            else if (Gear == -1 && vF > -0.6f && c.throttle > 0.3f) { Gear = 1; reverseTimer = 0f; }
            else reverseTimer = 0f;
            if (Gear == -1) { throttle = c.brake; brake = c.throttle; }

            // --- steering: speed sensitive, counter-steer when the rear really slides
            float beta = speed > 3f ? Mathf.Atan2(vL, Mathf.Abs(vF)) : 0f;
            float steerLimit = P.steerMax * Mathf.Lerp(1f, 0.2f, Mathf.Clamp01((speed - 4f) / 62f));
            float target = c.steer * steerLimit;
            float slideB = Mathf.Sign(beta) * Mathf.Max(0f, Mathf.Abs(beta) - 0.1f);
            if (speed > 6f && vF > 0f && isPlayer) target += Mathf.Clamp(slideB * H.counter, -0.35f, 0.35f);
            target = Mathf.Clamp(target, -P.steerMax, P.steerMax);
            Steer += Mathf.Clamp(target - Steer, -H.steerRate * dt, H.steerRate * dt);
            float d = Steer, cd = Mathf.Cos(d), sd = Mathf.Sin(d);

            // --- engine and gearbox
            if (shiftTimer > 0f) shiftTimer -= dt;
            float ratio = Ratio;
            float wheelRpm = Mathf.Abs(vF / R) * ratio * 60f / (2f * Mathf.PI);
            float clutchRpm = P.idle + throttle * 3200f * Mathf.Clamp01(1f - speed / 12f);
            float targetRpm = Mathf.Max(wheelRpm, clutchRpm, P.idle + rev * (P.redline * 0.82f - P.idle));
            if (WheelSpin > 0.1f) targetRpm = Mathf.Max(targetRpm, wheelRpm + WheelSpin * 2200f);
            Rpm = Mathf.Lerp(Rpm, targetRpm, Mathf.Clamp01(dt * 14f));
            Limiter = false;
            if (Rpm > P.redline) { Rpm = P.redline - 150f * UnityEngine.Random.value; Limiter = true; }

            if (Gear > 0 && shiftTimer <= 0f)
            {
                if (Rpm > P.redline * 0.965f && Gear < P.gears.Length && throttle > 0.2f && WheelSpin < 0.5f)
                {
                    Gear++; shiftTimer = P.shiftTime;
                    Shifted?.Invoke(true);
                    if (UnityEngine.Random.value < 0.7f) Backfire?.Invoke();
                }
                else if (Gear > 1)
                {
                    float lower = Rpm * P.gears[Gear - 2] / P.gears[Gear - 1];
                    if ((Rpm < P.redline * 0.48f && lower < P.redline * 0.86f) || (brake > 0.3f && lower < P.redline * 0.8f))
                    {
                        Gear--; shiftTimer = 0.12f;
                        Shifted?.Invoke(false);
                    }
                }
            }
            if (lastThrottle > 0.8f && throttle < 0.1f && Rpm > P.redline * 0.6f && UnityEngine.Random.value < 0.55f) Backfire?.Invoke();
            lastThrottle = throttle;

            float drive = 0f;
            if (shiftTimer <= 0f && !Limiter)
            {
                float health = damage ? 0.65f + 0.35f * Mathf.Clamp01(damage.Health / 0.5f) : 1f;
                drive = throttle * TorqueAt(Rpm) * ratio * 0.86f / R * health;
                if (Gear == -1) drive = -drive * 0.6f;
            }
            if (throttle < 0.05f && Gear > 0 && Mathf.Abs(vF) > 1f)
                drive -= Mathf.Sign(vF) * 0.07f * P.torque * ratio / R * Mathf.Clamp(Rpm / 3000f, 0.3f, 1f);
            bool wantNitro = c.nitro && Nitro > 0f && throttle > 0.1f && Gear > 0;
            NitroActive = wantNitro;
            if (wantNitro) { drive += P.nitroForce; Nitro = Mathf.Max(0f, Nitro - dt / P.nitroTime); }

            // --- axle loads from the springs (weight transfer is physical now)
            var wf0 = wheels[0]; var wf1 = wheels[1]; var wr0 = wheels[2]; var wr1 = wheels[3];
            float sF = m * G * (b / wheelbase), sR = m * G * (a / wheelbase);
            float wF = wf0.springForce + wf1.springForce;
            float wR = wr0.springForce + wr1.springForce;
            bool frontDown = wf0.grounded || wf1.grounded, rearDown = wr0.grounded || wr1.grounded;
            // downforce
            rb.AddForce(-up * P.downforce * speed * speed);

            // --- tyre forces
            float vFabs = Mathf.Max(Mathf.Abs(vF), 3f);
            float dirS = vF >= 0f ? 1f : -1f;
            float alphaF = Mathf.Atan2(vL + yawRate * a, vFabs) - d * dirS;
            // steered rear wheels: against the front ones below 60 km/h, with them (less) above 100
            rearSteer = P.rearSteer * Mathf.Deg2Rad * Mathf.Clamp(d / 0.35f, -1f, 1f) * Mathf.Lerp(-1f, 0.6f, Mathf.InverseLerp(16.7f, 27.8f, speed));
            float alphaR = Mathf.Atan2(vL - yawRate * b, vFabs) - rearSteer * dirS;
            float mu = P.grip * surfaceGrip * WetGrip * H.grip;
            float lsF = Mathf.Max(wF, 1f) / sF, lsR = Mathf.Max(wR, 1f) / sR;
            float muF = mu * (1f - 0.08f * (lsF - 1f)), muR = mu * (1f - 0.08f * (lsR - 1f));
            float FyF = -muF * wF * Pac(alphaF, 10f * Mathf.Pow(lsF, -0.4f), 1.45f);
            float FyR = -muR * wR * Pac(alphaR, 13f * Mathf.Pow(lsR, -0.4f), 1.5f) * (c.handbrake ? 0.42f : 1f);
            if (vF < 0f) { FyF *= 0.8f; FyR *= 0.8f; }
            // a standing tyre makes no cornering force: without this, full lock at a standstill
            // (slip angle = steer angle) became a rearward drag that cancelled the throttle
            float roll = Mathf.Clamp01(speed / 3f);
            FyF *= roll * roll * (3f - 2f * roll);

            float brakeF = brake * P.brake;
            // the split follows the weight: with a fixed one a mid-engined car locked its light front and ran straight on
            float bias = Mathf.Clamp(P.weightFront + 0.14f, 0.5f, 0.76f);
            float FxF = -dirS * brakeF * bias;
            float FxR = drive - dirS * (brakeF * (1f - bias) + (c.handbrake ? P.brake * 0.45f : 0f));
            if (Mathf.Abs(vF) < 0.4f && throttle < 0.05f) { FxF = 0f; FxR = c.handbrake || brake > 0f ? 0f : FxR; }

            // traction circles (traction control keeps lateral grip in reserve)
            float maxR = muR * wR * 1.05f, maxF = muF * wF * 1.05f;
            if (FxR > 0f && H.tcs > 0f)
            {
                float avail = Mathf.Sqrt(Mathf.Max(0f, maxR * maxR - FyR * FyR)) * 0.97f;
                if (FxR > avail) FxR = Mathf.Lerp(FxR, avail, H.tcs);
            }
            float totR = Mathf.Sqrt(FxR * FxR + FyR * FyR);
            WheelSpin = 0f;
            if (totR > maxR && maxR > 0f)
            {
                float k = maxR / totR;
                if (Mathf.Abs(drive) > maxR * 0.9f && throttle > 0.5f) WheelSpin = Mathf.Clamp01((Mathf.Abs(drive) - maxR) / maxR + 0.25f);
                FxR *= k; FyR *= k * 0.92f;
            }
            float totF = Mathf.Sqrt(FxF * FxF + FyF * FyF);
            if (totF > maxF && maxF > 0f) { float k = maxF / totF; FxF *= k; FyF *= k; }

            // apply at the axles, raised toward the CG so the body rolls like the original tune
            float lift = P.cgHeight * forceHeight;
            if (frontDown)
            {
                Vector3 pF = AxlePoint(wf0, wf1) + up * lift;
                rb.AddForceAtPosition(fwd * (FxF * cd - FyF * sd) + right * (FyF * cd + FxF * sd), pF);
            }
            if (rearDown)
            {
                Vector3 pR = AxlePoint(wr0, wr1) + up * lift;
                rb.AddForceAtPosition(fwd * FxR + right * FyR, pR);
            }

            // aero drag, rolling resistance and lateral air drag
            bool grounded = GroundedWheels >= 2;
            float off = surfaceGrip < 1f ? 1f : 0f;
            rb.AddForce(fwd * (-P.drag * vF * Mathf.Abs(vF) - (grounded ? P.roll + off * 600f * H.offroad : 0f) * vF)
                        + right * (-P.drag * 2f * vL * Mathf.Abs(vL)));

            if (grounded)
            {
                // yaw damping, stability assist and low-speed kinematics act on the body directly
                float r = yawRate;
                r *= 1f - (isPlayer ? 0.6f : 0.9f) * dt * (c.handbrake ? 0.2f : 1f);
                float vLnew = vL;
                if (H.stability > 0f && vF > 3f && speed > 4f)
                {
                    float hb = c.handbrake ? 0.15f : 1f;
                    float rMax = (mu * G * 1.05f + P.downforce * speed * speed * mu / m) / speed;
                    float rCap = rMax * Mathf.Max(Mathf.Pow(Mathf.Min(1f, Mathf.Abs(c.steer) * 2f), 0.8f), 0.04f);
                    float rDes = Mathf.Clamp(vF * Mathf.Tan(d) / wheelbase, -rCap, rCap);
                    r += (rDes - r) * Mathf.Clamp01(H.stability * hb * dt);
                    vLnew *= 1f - Mathf.Clamp01(H.slipDamp * hb * dt);
                }
                if (speed < 4f)
                {
                    float k = 1f - speed / 4f;
                    r = Mathf.Lerp(r, vF * Mathf.Tan(d) / wheelbase, k * 0.6f);
                    vLnew *= 1f - k * 0.6f;
                }
                var av = rb.angularVelocity; av.y = r; rb.angularVelocity = av;
                v += right * (vLnew - vL);
                if (brake > 0f && Mathf.Abs(vF) < 0.35f && throttle < 0.05f) v -= fwd * vF;
                rb.linearVelocity = v;
            }

            float ax = (Vector3.Dot(rb.linearVelocity, fwd) - vF) / dt;
            longAcc = Mathf.Lerp(longAcc, ax, Mathf.Clamp01(dt * 8f));
            ForwardSpeed = vF;
            SpeedMs = speed;

            // slip metrics for effects and audio
            RearSlide = Mathf.Clamp01(Mathf.Max(0f, Mathf.Abs(alphaR) - 0.12f) * 3f + (c.handbrake && speed > 3f ? 0.7f : 0f));
            FrontSlide = Mathf.Clamp01(Mathf.Max(0f, Mathf.Abs(alphaF) - 0.16f) * 2.5f + (brake > 0.9f && speed > 25f ? 0.25f : 0f));
            Drifting = Mathf.Abs(beta) > 0.22f && speed > 12f && vF > 0f && grounded;
            if (Drifting) Nitro = Mathf.Min(1f, Nitro + dt * 0.07f);
            else if (speed > 45f) Nitro = Mathf.Min(1f, Nitro + dt * 0.012f);

            // wheel rotation
            float rot = vF / R * dt * Mathf.Rad2Deg;
            float frontRot = rot * R / B.wheelRadius; wheels[0].rot += frontRot; wheels[1].rot += frontRot;
            float rearRot = c.handbrake ? 0f : rot + WheelSpin * 0.9f * dt * 60f * Mathf.Rad2Deg * Mathf.Sign(throttle > 0f ? throttle : 1f);
            wheels[2].rot += rearRot; wheels[3].rot += rearRot;
        }

        static Vector3 AxlePoint(Wheel l, Wheel r)
        {
            if (l.grounded && r.grounded) return (l.contact + r.contact) * 0.5f;
            return l.grounded ? l.contact : r.contact;
        }

        void LateUpdate()
        {
            foreach (var w in wheels)
            {
                if (w.steerPivot)
                {
                    w.steerPivot.localPosition = w.mount.localPosition + Vector3.up * (w.compression - travel);
                    w.steerPivot.localRotation = Quaternion.Euler(0f, (w.front ? Steer : rearSteer) * Mathf.Rad2Deg, 0f);
                }
                if (w.spin) w.spin.localRotation = Quaternion.Euler(w.rot % 360f, 0f, 0f);
            }
        }

        // put the car back on its wheels where it is (or at a given pose)
        public void ResetTo(Vector3 pos, float yawDeg)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos + Vector3.up * 0.4f;
            rb.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            transform.SetPositionAndRotation(rb.position, rb.rotation);
            Gear = 1; Rpm = P.idle; Steer = 0f; rearSteer = 0f; shiftTimer = 0f;
            foreach (var w in wheels) { w.compression = travel; w.springForce = 0f; }
        }

        public void Recover() => ResetTo(transform.position, transform.eulerAngles.y);
    }
}
