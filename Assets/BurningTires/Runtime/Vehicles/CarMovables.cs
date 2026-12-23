using UnityEngine;

namespace BurningTires.Vehicles
{
    // Moving parts of a modelled car: pop-up headlamps that rise when the lights go on, and a soft
    // top given as two sets of meshes, raised and folded. It is folded in dry weather.
    public class CarMovables : MonoBehaviour
    {
        [Tooltip("Lids with their lamps; they turn about their own x axis.")]
        public Transform[] pops = new Transform[0];
        public float popAngle;
        public Renderer[] topUp = new Renderer[0], topDown = new Renderer[0];

        CarLights lights; float open, check; bool folded;

        void Awake() { lights = GetComponent<CarLights>(); open = lights && lights.headlights ? 1f : 0f; Dry(); Pose(open, folded); }

        void Dry() { if (topDown.Length > 0) folded = World.Weather.RainNow < 0.02f && World.Weather.Wet < 0.35f; }

        void Update()
        {
            float want = lights && lights.headlights ? 1f : 0f;
            if (pops.Length > 0 && open != want) { open = Mathf.MoveTowards(open, want, Time.deltaTime * 2f); Lamps(open); }
            if (topDown.Length > 0 && (check -= Time.deltaTime) < 0f) { check = 1f; bool was = folded; Dry(); if (was != folded) Top(folded); }
        }

        void Lamps(float k) { k = Mathf.SmoothStep(0f, 1f, k); foreach (var t in pops) if (t) t.localRotation = Quaternion.Euler(popAngle * k, 0f, 0f); }
        void Top(bool down) { foreach (var r in topUp) if (r) r.enabled = !down; foreach (var r in topDown) if (r) r.enabled = down; }

        // lamps: 0 closed, 1 open
        public void Pose(float lamps, bool down) { Lamps(lamps); Top(down); }
    }
}
