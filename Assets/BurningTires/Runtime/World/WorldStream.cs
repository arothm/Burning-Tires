using System.Collections;
using System.Collections.Generic;
using BurningTires.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BurningTires.World
{
    // Loads the world's tiles around the player, one at a time and spread over frames, and drops
    // those far behind. A tile is a scene of its own (Tile_x_z); while it is away, a plain far
    // version of its buildings stands in the main scene.
    public class WorldStream : MonoBehaviour
    {
        public static WorldStream Instance { get; private set; }
        public Vector2Int[] tiles; public Vector2Int[] farKeys; public GameObject[] farObjects;
        enum State { Out, Loading, In, Leaving }
        readonly Dictionary<Vector2Int, State> state = new Dictionary<Vector2Int, State>(); readonly Dictionary<Vector2Int, GameObject> far = new Dictionary<Vector2Int, GameObject>();
        public Transform focus; bool busy; Vector3 jump; bool jumping;
        public static string SceneName(Vector2Int t) => $"Tile_{t.x}_{t.y}";
        public int Loaded { get { int n = 0; foreach (var s in state.Values) if (s == State.In) n++; return n; } }

        // how many tiles each way: phones keep fewer
        static float Radius { get { int l = GraphicsOptions.Settings == null ? 2 : Mathf.Clamp(GraphicsOptions.Settings.lod, 0, 3); return Application.isMobilePlatform ? 330f + l * 70f : 640f + l * 190f; } }

        void Awake()
        {
            Instance = this; foreach (var t in tiles) state[t] = State.Out; for (int i = 0; i < farKeys.Length; i++) far[farKeys[i]] = farObjects[i];
            Application.backgroundLoadingPriority = ThreadPriority.Low;
        }

        static float Dist(Vector2Int t, Vector3 p)
        {
            const float S = CityLayout.Tile; float x0 = t.x * S, z0 = t.y * S, dx = Mathf.Max(0f, Mathf.Max(x0 - p.x, p.x - x0 - S)), dz = Mathf.Max(0f, Mathf.Max(z0 - p.z, p.z - z0 - S)); return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // is everything within reach of a point there? (0..1)
        public float Ready(Vector3 p, float reach = 260f) { int n = 0, k = 0; foreach (var kv in state) if (Dist(kv.Key, p) < reach) { n++; if (kv.Value == State.In) k++; } return n == 0 ? 1f : k / (float)n; }
        // before moving the player far away: load there first
        public void Aim(Vector3 p) { jump = p; jumping = true; }
        public void Landed() => jumping = false;

        void Update()
        {
            if (busy) return; var cam = Camera.main; if (!focus && !cam && !jumping) return; Vector3 p = jumping ? jump : focus ? focus.position : cam.transform.position; if (Showroom.Active && !jumping) return; float R = Radius;
            // look ahead at speed
            if (!jumping && focus) { var rb = focus.GetComponent<Rigidbody>(); if (rb) p += Vector3.ClampMagnitude(rb.linearVelocity, 70f) * 2.2f; }
            Vector2Int best = default; float bd = float.MaxValue; foreach (var kv in state) if (kv.Value == State.Out) { float d = Dist(kv.Key, p); if (d < R && d < bd) { bd = d; best = kv.Key; } }
            if (bd < float.MaxValue) { StartCoroutine(Load(best, bd < 60f)); return; }
            foreach (var kv in state) if (kv.Value == State.In && Dist(kv.Key, p) > R + 240f) { StartCoroutine(Drop(kv.Key)); return; }
        }

        IEnumerator Load(Vector2Int t, bool now)
        {
            busy = true; state[t] = State.Loading; Application.backgroundLoadingPriority = now || jumping ? ThreadPriority.High : ThreadPriority.Low; var op = SceneManager.LoadSceneAsync(SceneName(t), LoadSceneMode.Additive); if (op == null) { state[t] = State.In; busy = false; yield break; }
            while (!op.isDone) yield return null; state[t] = State.In; if (far.TryGetValue(t, out var f) && f) f.SetActive(false); yield return null; busy = false;
        }
        IEnumerator Drop(Vector2Int t)
        {
            busy = true; state[t] = State.Leaving; if (far.TryGetValue(t, out var f) && f) f.SetActive(true); Mesh[] own = null; foreach (var g in SceneManager.GetSceneByName(SceneName(t)).GetRootGameObjects()) { var ti = g.GetComponent<TileInfo>(); if (ti) own = ti.own; } var op = SceneManager.UnloadSceneAsync(SceneName(t)); while (op != null && !op.isDone) yield return null;
            if (own != null && !Application.isEditor) for (int i = 0; i < own.Length; i++) { if (own[i]) Resources.UnloadAsset(own[i]); if ((i & 7) == 7) yield return null; }
            // (no sweep of all unused assets here: that stalls the game)
            state[t] = State.Out; yield return null; busy = false;
        }
    }
}
