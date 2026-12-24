using UnityEngine;

namespace BurningTires.Core
{
    // Keeps the city reflection probe at the camera and re-renders it time-sliced (one face per
    // frame), so paint and glass reflect the street around the car, the sky and the time of day.
    [RequireComponent(typeof(ReflectionProbe))]
    public class ProbeFollow : MonoBehaviour
    {
        [Tooltip("Seconds between refreshes (0 = never after the first). Set by the graphics preset.")]
        public float interval = 1.5f;
        public float height = 3f;
        ReflectionProbe probe;
        int renderId = -1;
        float next, started;

        int mask = -1; bool skyOnly;
        // only the sky, nothing of the city: nearly free
        public bool SkyOnly { set { if (!probe) probe = GetComponent<ReflectionProbe>(); if (mask == -1) mask = probe.cullingMask == 0 ? ~0 : probe.cullingMask; if (value == skyOnly) return; skyOnly = value; probe.cullingMask = value ? 0 : mask; next = 0f; } }

        void Awake() { if (!probe) probe = GetComponent<ReflectionProbe>(); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam)
            {
                var p = cam.transform.position;
                transform.position = new Vector3(p.x, Mathf.Max(p.y, height), p.z);
            }
            // a time-sliced render takes a few frames; never wait on one for more than 3 s
            bool done = renderId < 0 || probe.IsFinishedRendering(renderId) || Time.unscaledTime - started > 3f;
            if (done && Time.unscaledTime >= next && (interval > 0f || renderId < 0))
            {
                renderId = probe.RenderProbe();
                started = Time.unscaledTime;
                next = Time.unscaledTime + Mathf.Max(0.1f, interval);
            }
        }
    }
}
