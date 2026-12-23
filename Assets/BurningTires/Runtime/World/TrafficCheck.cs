using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BurningTires.World
{
    // Test runs with -bt-diag: watches the traffic twice a second and logs, every 20 seconds, the models
    // seen, cars standing in one another and the smallest gap from bumper to bumper in a lane.
    public sealed class TrafficCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init() { if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bt-diag") >= 0) DontDestroyOnLoad(new GameObject("TrafficCheck", typeof(TrafficCheck))); }

        readonly Dictionary<string, int> touching = new Dictionary<string, int>(); readonly HashSet<string> models = new HashSet<string>();
        float next, report; int looks, most; float gap = 99f; string gapAt = "";

        void Update()
        {
            if (!Traffic.Instance || Time.time < next) return; next = Time.time + 0.5f; var cars = Traffic.Instance.GetComponentsInChildren<TrafficCar>(); if (cars.Length == 0) return; looks++; most = Mathf.Max(most, cars.Length);
            foreach (var c in cars) models.Add(c.name.Substring(c.name.LastIndexOf(' ') + 1));
            for (int i = 0; i < cars.Length; i++) for (int j = i + 1; j < cars.Length; j++)
            {
                TrafficCar a = cars[i], b = cars[j]; var d = b.transform.position - a.transform.position; if (Mathf.Abs(d.y) > 2.5f || d.sqrMagnitude > 400f) continue;
                string pair = a.name + " / " + b.name; if (Overlap(a, b)) { touching.TryGetValue(pair, out int n); touching[pair] = n + 1; continue; }
                var f = a.transform.forward; if (Vector3.Dot(f, b.transform.forward) < 0.95f || Mathf.Abs(Vector3.Dot(d, a.transform.right)) > 1.2f) continue;
                float g = Mathf.Abs(Vector3.Dot(d, f)) - (a.length + b.length) * 0.5f; if (g < gap) { gap = g; gapAt = pair; }
            }
            if (Time.time < report) return; report = Time.time + 20f;
            Debug.Log($"[BurningTires] traffic check: {looks} looks, up to {most} cars, {models.Count} models; {touching.Count} pairs overlapped, {touching.Values.Sum()} times ({string.Join(", ", touching.OrderByDescending(k => k.Value).Take(6).Select(k => k.Key + " x" + k.Value))}); smallest gap {gap:0.0} m ({gapAt}); seen {string.Join(" ", models.OrderBy(m => m))}");
        }

        // two boxes on the ground, by their separating axes
        static bool Overlap(TrafficCar a, TrafficCar b)
        {
            Vector3 d = b.transform.position - a.transform.position; Vector3 af = Flat(a.transform.forward), ar = Flat(a.transform.right), bf = Flat(b.transform.forward), br = Flat(b.transform.right);
            foreach (var x in new[] { af, ar, bf, br })
            {
                float ra = Mathf.Abs(Vector3.Dot(af, x)) * a.length * 0.5f + Mathf.Abs(Vector3.Dot(ar, x)) * a.width * 0.5f, rb = Mathf.Abs(Vector3.Dot(bf, x)) * b.length * 0.5f + Mathf.Abs(Vector3.Dot(br, x)) * b.width * 0.5f;
                if (Mathf.Abs(Vector3.Dot(d, x)) > ra + rb) return false;
            }
            return true;
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }
    }
}
