using System.Collections;
using BurningTires.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BurningTires.Core
{
    // The first scene: a loading screen while the city scene loads and the graphics pipeline
    // states compile (PsoWarmup), so the menu opens without a frozen black window or a stutter.
    public class Boot : MonoBehaviour
    {
        public string scene = "FreeRoam";
        public Overlay overlay;

        IEnumerator Start()
        {
            bool test = Game.GameManager.Has("-bt-shot") || Game.GameManager.Has("-bt-quit");
            Application.targetFrameRate = 60;
            overlay.Show("Loading", 0);
            float start = Time.realtimeSinceStartup;
            yield return null; yield return null;
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            DontDestroyOnLoad(gameObject); // this routine outlives the scene it started in
            while (!op.isDone) { overlay.Progress(op.progress * 0.8f); yield return null; }
            for (int i = 0; i < 3; i++) yield return null;
            while (!PsoWarmup.Finished && Time.realtimeSinceStartup - start < 25f) { overlay.Progress(0.88f); yield return null; }
            // the tiles around the first view
            var st = World.WorldStream.Instance; while (st && Camera.main && Time.realtimeSinceStartup - start < 45f) { float k = st.Ready(Camera.main.transform.position); if (k >= 1f) break; overlay.Progress(0.88f + 0.1f * k); yield return null; }
            // long enough to see the artwork
            while (!test && Time.realtimeSinceStartup - start < 3f) { overlay.Progress(Mathf.Lerp(0.88f, 1f, (Time.realtimeSinceStartup - start) / 3f)); yield return null; }
            yield return overlay.Hide();
            Destroy(gameObject);
        }
    }
}
