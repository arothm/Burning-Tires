using UnityEngine;

namespace BurningTires.Vehicles
{
    // Moving parts of a modelled car: pop-up headlamps that rise when the lights go on, and a soft
    // top given as two sets of meshes, raised and folded. It is folded in dry weather. A spoiler that
    // lies flush in the tail rises above 120 km/h and goes down again below 80.
    public class CarMovables : MonoBehaviour
    {
        [Tooltip("Lids with their lamps; they turn about their own x axis.")]
        public Transform[] pops = new Transform[0];
        public float popAngle;
        public Renderer[] topUp = new Renderer[0], topDown = new Renderer[0];

        [Tooltip("Parts of a spoiler that rises at speed, how far they move and how far they turn about x.")]
        public Transform[] rises = new Transform[0];
        public Vector3 riseBy; public float riseTurn;
        [SerializeField] Vector3[] rest = new Vector3[0];

        CarLights lights; Rigidbody body; float open, check, up; bool folded, fast;

        void Awake() { lights = GetComponent<CarLights>(); body = GetComponentInParent<Rigidbody>(); open = lights && lights.headlights ? 1f : 0f; Dry(); Pose(open, folded); }

        void Dry() { if (topDown.Length > 0) folded = World.Weather.RainNow < 0.02f && World.Weather.Wet < 0.35f; }

        void Update()
        {
            float want = lights && lights.headlights ? 1f : 0f;
            if (pops.Length > 0 && open != want) { open = Mathf.MoveTowards(open, want, Time.deltaTime * 2f); Lamps(open); }
            if (rises.Length > 0)
            {
                float v = body ? body.linearVelocity.magnitude * 3.6f : 0f; fast = v > (fast ? 80f : 120f); float to = fast ? 1f : 0f;
                if (up != to) { up = Mathf.MoveTowards(up, to, Time.deltaTime * 1.2f); Rise(up); }
            }
            if (topDown.Length > 0 && (check -= Time.deltaTime) < 0f) { check = 1f; bool was = folded; Dry(); if (was != folded) Top(folded); }
        }

        void Lamps(float k) { k = Mathf.SmoothStep(0f, 1f, k); foreach (var t in pops) if (t) t.localRotation = Quaternion.Euler(popAngle * k, 0f, 0f); }
        void Top(bool down) { foreach (var r in topUp) if (r) r.enabled = !down; foreach (var r in topDown) if (r) r.enabled = down; }

        void Rise(float k) { k = Mathf.SmoothStep(0f, 1f, k); for (int i = 0; i < rises.Length && i < rest.Length; i++) if (rises[i]) { rises[i].localPosition = rest[i] + riseBy * k; rises[i].localRotation = Quaternion.Euler(riseTurn * k, 0f, 0f); } }

        public void Spoiler(Transform[] parts, Vector3 by, float turn) { rises = parts; riseBy = by; riseTurn = turn; rest = System.Array.ConvertAll(parts, t => t.localPosition); }

        // lamps (and the spoiler): 0 closed, 1 open
        public void Pose(float lamps, bool down) { Lamps(lamps); Top(down); Rise(lamps); }
    }
}
