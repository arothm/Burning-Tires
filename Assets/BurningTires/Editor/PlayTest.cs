using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Runs the real game in play mode inside a batch-mode editor and saves pictures, so a change
    // can be checked without building a player. The game's own test arguments work as usual:
    //   Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.PlayTest.Run
    //             -btPlayOut D:/shots/name -btPlayShots "20:3,1.2,5,0,0.6,0,32;21:game" -bt-quit 999 [-bt-... game arguments]
    // (no -quit). A shot is seconds:view; "game" is the game's own camera, otherwise the camera
    // x,y,z and the point looked at x,y,z are relative to the player's car, then the field of view.
    public static class PlayTest
    {
        const string Key = "BurningTires.PlayTest";
        static List<(float t, string view)> shots; static int next, frames; static float began; static int lastFrame;

        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i < a.Length - 1 ? a[i + 1] : null; }

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            // only these switch the game to its temporary career: never play on the player's own save
            if (!Array.Exists(args, a => a == "-bt-autodrive" || a == "-bt-race" || a == "-bt-ui")) { Debug.LogError("[BurningTires] a play test needs -bt-autodrive, -bt-race or -bt-ui"); EditorApplication.Exit(1); return; }
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            SessionState.SetBool(Key, true);
            Hook(); // this project enters play mode without a domain reload, so the load hook does not run again
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (shots == null)
            {
                shots = new List<(float, string)>(); began = Time.realtimeSinceStartup;
                foreach (var s in (Arg("-btPlayShots") ?? "20:game").Split(';')) { int c = s.IndexOf(':'); shots.Add((float.Parse(s.Substring(0, c), CultureInfo.InvariantCulture), s.Substring(c + 1))); }
                Debug.Log("[BurningTires] play test started");
            }
            frames++;
            if (Time.realtimeSinceStartup - began > 420f) { Debug.LogError("[BurningTires] play test timed out at game time " + Time.timeSinceLevelLoad); Leave(1); return; }
            if (next >= shots.Count) { Debug.Log($"[BurningTires] play test done: {frames} frames, game time {Time.timeSinceLevelLoad:F0} s"); Leave(0); return; }
            if (Time.timeSinceLevelLoad < shots[next].t) return;
            // "end": once the race is over (or is past the time given)
            if (shots[next].view == "end") { var race = Game.GameManager.Instance.race; if (race == null || race.state < Game.RaceSession.State.Finished) return; Debug.Log($"[BurningTires] race over: {race.state}, place {race.PlayerPosition} of {race.racers.Count}, {Time.timeSinceLevelLoad:F0} s, health {(Game.GameManager.Instance.player.Damage ? Game.GameManager.Instance.player.Damage.Health : 1f):F2}"); shots[next] = (0f, "game"); }
            // a view of the world itself: go there and wait until its tiles have loaded
            if (shots[next].view.StartsWith("w")) { if (!Visit(shots[next].view)) return; }
            if (shots[next].view.StartsWith("k") && !KeyArt.Stage(int.Parse(shots[next].view.Substring(1)))) return;
            try { Shoot(shots[next].view, $"{Arg("-btPlayOut")}_{next}.png"); } catch (Exception e) { Debug.LogException(e); }
            next++;
        }

        // the game changes shared materials and settings while it runs (window light, wet roads); the
        // editor would save them on the way out, and the next build would have dark windows
        static void Leave(int code)
        {
            int n = 0; foreach (var o in Resources.FindObjectsOfTypeAll<UnityEngine.Object>()) if (o && EditorUtility.IsPersistent(o) && EditorUtility.IsDirty(o)) { EditorUtility.ClearDirty(o); n++; }
            Debug.Log($"[BurningTires] play test left {n} changed assets unsaved"); EditorApplication.Exit(code);
        }

        static int visit = -1; static float since;
        // w<x>,<y>,<z>,<x>,<y>,<z>,<fov>: camera and target in world metres; a height of g+5 is 5 m above the ground
        static bool Visit(string view)
        {
            var cam = Camera.main; var f = view.Substring(1).Split(','); float N(string t) => float.Parse(t, CultureInfo.InvariantCulture); float Y(string t, float x, float z) => t.StartsWith("g") ? World.CityLayout.Get().GroundAt(x, z, 0f) + N(t.Substring(1)) : N(t);
            var p = new Vector3(N(f[0]), 0, N(f[2])); var q = new Vector3(N(f[3]), 0, N(f[5])); p.y = Y(f[1], p.x, p.z); q.y = Y(f[4], q.x, q.z);
            if (visit != next) { visit = next; since = Time.realtimeSinceStartup; var ch = cam.GetComponent<CameraRig.ChaseCamera>(); if (ch) ch.enabled = false; }
            cam.transform.position = p; cam.transform.LookAt(q); cam.fieldOfView = N(f[6]); var st = World.WorldStream.Instance; if (st) st.Aim(p); float wait = Time.realtimeSinceStartup - since; if (st && (st.Ready(p, 420f) < 1f || st.Ready(q, 60f) < 1f && (q - p).magnitude < 700f) && wait < 60f) { ready = Time.realtimeSinceStartup; return false; } return Time.realtimeSinceStartup - ready > 1.6f && wait > 2f;
        }
        static float ready;

        static void Shoot(string view, string file)
        {
            var cam = Camera.main; var size = (Arg("-btSize") ?? "1600x900").Split('x');
            int w = int.Parse(size[0]), h = int.Parse(size[1]);
            Vector3 p0 = cam.transform.position; var q0 = cam.transform.rotation; float f0 = cam.fieldOfView; var t0 = cam.targetTexture; float n0 = cam.nearClipPlane;
            if (view.StartsWith("w") || view.StartsWith("k")) { }
            else if (view != "game")
            {
                var v = Array.ConvertAll(view.Split(','), x => float.Parse(x, CultureInfo.InvariantCulture));
                var car = Game.GameManager.Instance.player.transform;
                // inside a shop the car on show is the subject
                if (World.Showroom.Active && World.Showroom.Active.stand) car = World.Showroom.Active.stand;
                var at = car.position; var rot = Quaternion.Euler(0, car.eulerAngles.y, 0);
                cam.transform.position = at + rot * new Vector3(v[0], v[1], v[2]);
                cam.transform.LookAt(at + rot * new Vector3(v[3], v[4], v[5]));
                cam.fieldOfView = v[6]; cam.nearClipPlane = 0.05f;
            }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            for (int i = 0; i < 6; i++) cam.Render(); // temporal effects settle
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            cam.targetTexture = t0; cam.transform.SetPositionAndRotation(p0, q0); cam.fieldOfView = f0; cam.nearClipPlane = n0; rt.Release();
            Debug.Log("[BurningTires] shot " + file);
            // -btPlayDump <name>: where the objects with that name are, and whether they draw
            string dump = Arg("-btPlayDump");
            if (dump != null) foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == dump) { var r = t.GetComponent<Renderer>(); Debug.Log($"[BurningTires] play dump {t.root.name}/{t.parent?.name}/{t.name} active={t.gameObject.activeInHierarchy} self={t.gameObject.activeSelf} pos={t.position} visible={r && r.isVisible} enabled={r && r.enabled} mat={(r ? r.sharedMaterial : null)} bounds={(r ? r.bounds : default)}"); }
        }
    }
}
