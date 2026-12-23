using UnityEngine;

namespace BurningTires.Vehicles
{
    // Moving parts of a modelled car: pop-up headlamps that rise when the lights go on, and a soft
    // top given as two sets of meshes, raised and folded. It is folded in dry weather. A spoiler that
    // lies flush in the tail rises above 120 km/h and goes down again below 80. Flaps in the nose and
    // tail each move by themselves: up with speed, further on the inside of a bend, right up in braking.
    public class CarMovables : MonoBehaviour
    {
        [Tooltip("Lids with their lamps; they turn about their own x axis.")]
        public Transform[] pops = new Transform[0];
        public float popAngle;
        public Renderer[] topUp = new Renderer[0], topDown = new Renderer[0];

        [Tooltip("Parts of a spoiler that rises at speed, how far they move and how far they turn about x.")]
        public Transform[] rises = new Transform[0];
        public Vector3 riseBy; public float riseTurn;
        [Tooltip("A height in between, 0 to 1, where the spoiler stops first; the rest of the way above 200 km/h. 0: none.")]
        public float riseHalf;
        [Tooltip("Degrees a raised spoiler tips up under hard braking. 0: it does not.")]
        public float airBrake;
        [SerializeField] Vector3[] rest = new Vector3[0];

        [Tooltip("Aero flaps, each on its own hinge, and where they sit: x -1 left or 1 right, y 1 front or -1 rear.")]
        public Transform[] flaps = new Transform[0];
        public Vector2[] flapAt = new Vector2[0]; public float flapTurn = 28f;
        float[] flapNow; Vector3 before, pull; float tip;

        CarLights lights; Rigidbody body; float open, check, up; bool folded, fast, full;

        void Awake() { lights = GetComponent<CarLights>(); body = GetComponentInParent<Rigidbody>(); open = lights && lights.headlights ? 1f : 0f; Dry(); Pose(open, folded); }

        void Dry() { if (topDown.Length > 0) folded = World.Weather.RainNow < 0.02f && World.Weather.Wet < 0.35f; }

        void Update()
        {
            float want = lights && lights.headlights ? 1f : 0f;
            if (pops.Length > 0 && open != want) { open = Mathf.MoveTowards(open, want, Time.deltaTime * 2f); Lamps(open); }
            if (rises.Length > 0)
            {
                float v = body ? body.linearVelocity.magnitude * 3.6f : 0f; fast = v > (fast ? 80f : 120f); full = v > (full ? 170f : 200f); float to = !fast ? 0f : full || riseHalf <= 0f ? 1f : riseHalf;
                if (body && Time.deltaTime > 0f && (airBrake > 0f || flaps.Length > 0)) { var now = body.linearVelocity; pull = Vector3.Lerp(pull, transform.InverseTransformDirection((now - before) / Time.deltaTime), 1f - Mathf.Exp(-Time.deltaTime * 6f)); before = now; }
                float stand = airBrake > 0f && up > 0.5f && v > 60f ? Mathf.InverseLerp(4f, 9f, -pull.z) : 0f;
                if (up != to || tip != stand) { up = Mathf.MoveTowards(up, to, Time.deltaTime * 1.2f); tip = Mathf.MoveTowards(tip, stand, Time.deltaTime * 4f); Rise(up); }
            }
            if (flaps.Length > 0 && body && Time.deltaTime > 0f) Flaps(Time.deltaTime);
            if (topDown.Length > 0 && (check -= Time.deltaTime) < 0f) { check = 1f; bool was = folded; Dry(); if (was != folded) Top(folded); }
        }

        void Lamps(float k) { k = Mathf.SmoothStep(0f, 1f, k); foreach (var t in pops) if (t) t.localRotation = Quaternion.Euler(popAngle * k, 0f, 0f); }
        void Top(bool down) { foreach (var r in topUp) if (r) r.enabled = !down; foreach (var r in topDown) if (r) r.enabled = down; }

        void Rise(float k) { if (riseHalf <= 0f) k = Mathf.SmoothStep(0f, 1f, k); for (int i = 0; i < rises.Length && i < rest.Length; i++) if (rises[i]) { rises[i].localPosition = rest[i] + riseBy * k; rises[i].localRotation = Quaternion.Euler(riseTurn * k + airBrake * tip, 0f, 0f); } }

        void Flaps(float dt)
        {
            var v = body.linearVelocity; if (rises.Length == 0) { pull = Vector3.Lerp(pull, transform.InverseTransformDirection((v - before) / dt), 1f - Mathf.Exp(-dt * 6f)); before = v; }
            if (flapNow == null || flapNow.Length != flaps.Length) flapNow = new float[flaps.Length];
            float speed = v.magnitude * 3.6f, on = Mathf.InverseLerp(60f, 110f, speed), brake = Mathf.InverseLerp(3f, 9f, -pull.z), bend = Mathf.Clamp(pull.x / 9f, -1f, 1f); // pull.x: towards the inside of the bend
            for (int i = 0; i < flaps.Length && i < flapAt.Length; i++)
            {
                if (!flaps[i]) continue; float want = on * Mathf.Clamp01(0.18f + 0.65f * Mathf.Max(0f, bend * flapAt[i].x) + (flapAt[i].y > 0f ? 0.55f : 0.9f) * brake);
                float now = Mathf.MoveTowards(flapNow[i], want, dt * 3f); if (now == flapNow[i]) continue; flapNow[i] = now; flaps[i].localRotation = Quaternion.Euler(flapTurn * now, 0f, 0f);
            }
        }

        public void Spoiler(Transform[] parts, Vector3 by, float turn, float half = 0f, float brake = 0f) { riseHalf = half; airBrake = brake; rises = parts; riseBy = by; riseTurn = turn; rest = System.Array.ConvertAll(parts, t => t.localPosition); }

        // lamps (and the spoiler): 0 closed, 1 open
        public void Pose(float lamps, bool down) { Lamps(lamps); Top(down); Rise(lamps); }
    }
}
