using BurningTires.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BurningTires.CameraRig
{
    // Chase camera: follows the car's travel direction with spring lag, widens the FOV with
    // speed and nitro, and has a bonnet view (C / gamepad right stick press). Holding an arrow
    // key (or the right stick) looks another way: Up from the front bumper, Down behind, Left
    // and Right to the sides; letting go returns to the road.
    public class ChaseCamera : MonoBehaviour
    {
        public VehicleController target;
        public float distance = 5.6f, height = 1.9f, lookHeight = 1.0f;
        public float followRate = 5f, yawRate = 4f;
        public float baseFov = 62f, speedFov = 14f;
        int mode; // 0 chase, 1 far chase, 2 bonnet
        public void NextMode() => mode = (mode + 1) % 3;
        // test runs: -bt-camyaw <deg> swings the chase camera around the car (90 = from the side)
        static float testYaw = float.NaN;
        static float TestYaw
        {
            get
            {
                if (float.IsNaN(testYaw))
                {
                    var a = System.Environment.GetCommandLineArgs();
                    int i = System.Array.IndexOf(a, "-bt-camyaw");
                    testYaw = i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) ? y : 0f;
                }
                return testYaw;
            }
        }
        float yaw, look; // look: degrees away from straight ahead
        bool bumper;
        static float[] testCam;
        Vector3 vel;
        Camera cam;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake() => cam = GetComponent<Camera>();

        void Start()
        {
            if (!target) return;
            yaw = target.transform.eulerAngles.y;
            Snap();
        }

        public void Snap()
        {
            if (!target) return;
            var t = target.transform;
            yaw = t.eulerAngles.y;
            vel = Vector3.zero; look = 0f;
            transform.position = t.position - Quaternion.Euler(0, yaw, 0) * Vector3.forward * distance + Vector3.up * height;
            transform.LookAt(t.position + Vector3.up * lookHeight);
        }

        // which way the player wants to look; front: the bumper view
        static float LookInput(out bool front)
        {
            front = false;
            var kb = Keyboard.current; var pad = Gamepad.current;
            float x = 0f, y = 0f;
            if (!CarInput.Locked)
            {
                if (kb != null)
                {
                    x = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                    y = kb.downArrowKey.isPressed ? -1f : 0f;
                    front = kb.upArrowKey.isPressed && x == 0f && y == 0f;
                }
                if (pad != null)
                {
                    var s = pad.rightStick.ReadValue();
                    if (s.sqrMagnitude > 0.25f) return Mathf.Atan2(s.x, s.y) * Mathf.Rad2Deg;
                }
            }
            if (y < 0f) return x == 0f ? 180f : x * 135f;
            return x * 90f;
        }

        // never under the road or the land, and nothing of the ground between the camera and the car: the
        // spring runs behind at speed, so this looks at where the camera really is
        float lift, lean;
        void StayAbove(Vector3 pivot, float dt, bool cut)
        {
            var W = World.CityLayout.Get(); var p = transform.position; p.y += cut ? 0f : lift; float need = float.MinValue, floor = 0f;
            for (int k = 1; k <= 4; k++)
            {
                float f = k * 0.25f; var m = Vector3.Lerp(pivot, transform.position, f); float g = W.GroundAt(m.x, m.z, Mathf.Max(m.y, pivot.y)); if (k == 4) floor = g + 0.45f;
                need = Mathf.Max(need, pivot.y + (g + (k == 4 ? 0.75f : 0.3f) - pivot.y) / f);
            }
            float want = Mathf.Clamp(need - transform.position.y, 0f, 12f); lift = cut ? want : Mathf.Lerp(lift, want, 1f - Mathf.Exp(-(want > lift ? 18f : 4f) * dt));
            p = transform.position; p.y = Mathf.Max(p.y + lift, floor); lastLift = p.y - transform.position.y; transform.position = p;
        }
        float lastLift;

        void LateUpdate()
        {
            if (lastLift != 0f) { var q = transform.position; q.y -= lastLift; transform.position = q; lastLift = 0f; } // the spring works without the lift
            if (!target || Time.timeScale == 0f) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            if (!CarInput.Locked && ((kb != null && kb.cKey.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame))) NextMode();

            float dt = Time.deltaTime;
            var t = target.transform;
            var rb = target.GetComponent<Rigidbody>();
            Vector3 v = rb.linearVelocity; v.y = 0f;
            // follow the direction of travel when moving forward, the body heading otherwise
            float heading = t.eulerAngles.y;
            if (v.sqrMagnitude > 9f && target.ForwardSpeed > 0f)
            {
                float travel = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                heading = Mathf.LerpAngle(heading, travel, 0.5f);
            }
            yaw = Mathf.LerpAngle(yaw, heading, 1f - Mathf.Exp(-yawRate * dt));

            float speed01 = Mathf.Clamp01(target.SpeedMs / 70f);
            float fov = baseFov + speedFov * speed01 + (target.NitroActive ? 6f : 0f);
            if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-3f * dt));

            float want = LookInput(out bool front);
            // looking back is a cut (a swing would pass through the car); the sides swing quickly
            float turn = Mathf.Abs(Mathf.DeltaAngle(look, want));
            bool cut = turn > 130f || front != bumper;
            bumper = front;
            look = cut ? want : Mathf.MoveTowardsAngle(look, want, 720f * dt);

            var body = target.spec.body;
            // test runs and artwork: -bt-cam x,y,z,lookX,lookY,lookZ,fov (metres in the car's space)
            if (testCam == null) { var s = Game.GameManager.Arg("-bt-cam"); testCam = s == null ? new float[0] : System.Array.ConvertAll(s.Split(','), q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)); }
            if (testCam.Length == 7)
            {
                var flat = Quaternion.Euler(0, t.eulerAngles.y, 0);
                transform.position = t.position + flat * new Vector3(testCam[0], testCam[1], testCam[2]);
                transform.LookAt(t.position + flat * new Vector3(testCam[3], testCam[4], testCam[5]));
                cam.fieldOfView = testCam[6];
                return;
            }
            if (front)
            {
                transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0f, 0.62f, body.length * 0.5f + 0.12f)), Quaternion.LookRotation(t.forward, Vector3.up));
                return;
            }
            if (mode == 2)
            {
                // bonnet view: rigid to the body; looking back moves to the boot
                float back = Mathf.Abs(Mathf.DeltaAngle(0f, look)) > 100f ? -0.9f : 0.35f;
                transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0f, 1.25f, back)), Quaternion.LookRotation(Quaternion.AngleAxis(look, t.up) * t.forward, Vector3.up));
                return;
            }
            float dist = (mode == 1 ? distance * 1.45f : distance) + speed01 * 0.8f;
            float h = mode == 1 ? height * 1.35f : height;
            float view = yaw + look + TestYaw;
            // on a slope the camera leans with the road: behind a car going downhill the road is higher
            var flatBack = Quaternion.Euler(0, view, 0) * Vector3.back; float slope = Vector3.Dot(t.forward, flatBack) * t.forward.y / Mathf.Max(0.2f, 1f - t.forward.y * t.forward.y); if (target.GroundedWheels == 0) slope = 0f;
            lean = Mathf.Lerp(lean, Mathf.Clamp(slope, -0.35f, 0.45f), 1f - Mathf.Exp(-6f * dt));
            Vector3 desired = t.position + flatBack * dist + Vector3.up * (h + dist * (lean > 0f ? lean : lean * 0.5f));
            // keep out of walls
            Vector3 pivot = t.position + Vector3.up * lookHeight;
            Vector3 dir = desired - pivot;
            // only visible geometry pushes the camera (the kerb surfaces of the blocks do not)
            int n = Physics.SphereCastNonAlloc(pivot, 0.25f, dir.normalized, hits, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var hc = hits[i].collider;
                if (hits[i].rigidbody || !(hc.GetComponent<Renderer>() || hc.name.StartsWith("BuildingSolid")) || hits[i].distance <= 0f) continue;
                best = Mathf.Min(best, hits[i].distance);
            }
            if (best < float.MaxValue)
            {
                // a wall right behind the car: look over the roof, not from inside the body
                float room = Mathf.Max(0.8f, best - 0.1f), clear = body.length * 0.5f + 0.7f; desired = pivot + dir.normalized * room + Vector3.up * (Mathf.Clamp01((clear - room) / clear) * 1.9f);
            }
            bool looking = Mathf.Abs(Mathf.DeltaAngle(0f, look)) > 1f;
            if (cut || looking) { transform.position = desired; vel = rb.linearVelocity; }
            else transform.position = Vector3.SmoothDamp(transform.position, desired, ref vel, 1f / followRate);
            StayAbove(pivot, dt, cut);
            transform.rotation = Quaternion.LookRotation(pivot + (TestYaw != 0f ? Vector3.zero : Quaternion.Euler(0, yaw + look, 0) * Vector3.forward * 2f) - transform.position, Vector3.up);
        }
    }
}
