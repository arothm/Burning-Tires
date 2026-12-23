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
            Clearance();
            // -btPlayNoReflect: no reflections at all, which is what some phones make of the sky's
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-btPlayNoReflect") >= 0) { RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null; var pr = UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>(); if (pr) pr.enabled = false; }
            if (Time.realtimeSinceStartup - began > 420f) { Debug.LogError("[BurningTires] play test timed out at game time " + Time.timeSinceLevelLoad); Leave(1); return; }
            if (next >= shots.Count) { Debug.Log($"[BurningTires] camera: {low} of {watched} frames below the ground, lowest {lowest:F2} m above it {lowAt}"); Debug.Log($"[BurningTires] play test done: {frames} frames, game time {Time.timeSinceLevelLoad:F0} s"); Leave(0); return; }
            // the map and the pause menu stop the game's clock
            if ((Time.timeScale == 0f ? Time.realtimeSinceStartup - began : Time.timeSinceLevelLoad) < shots[next].t) return;
            if (shots[next].view.StartsWith("tap:")) { Tap(shots[next].view.Substring(4)); next++; return; }
            if (shots[next].view == "wall") { Wall(); next++; return; }
            if (shots[next].view.StartsWith("dive:")) { if (Dive(shots[next].view.Substring(5))) next++; return; }
            if (shots[next].view.StartsWith("live")) { if (Live($"{Arg("-btPlayOut")}_{next}.png")) next++; return; }
            // "end": once the race is over (or is past the time given)
            if (shots[next].view == "end") { var race = Game.GameManager.Instance.race; if (race == null || race.state < Game.RaceSession.State.Finished) return; Debug.Log($"[BurningTires] race over: {race.state}, place {race.PlayerPosition} of {race.racers.Count}, {Time.timeSinceLevelLoad:F0} s, health {(Game.GameManager.Instance.player.Damage ? Game.GameManager.Instance.player.Damage.Health : 1f):F2}"); shots[next] = (0f, "game"); }
            // a view of the world itself: go there and wait until its tiles have loaded
            if (shots[next].view.StartsWith("w")) { if (!Visit(shots[next].view)) return; }
            if (shots[next].view.StartsWith("k") && !KeyArt.Stage(int.Parse(shots[next].view.Substring(1)))) return;
            try { Shoot(shots[next].view, $"{Arg("-btPlayOut")}_{next}.png"); } catch (Exception e) { Debug.LogException(e); }
            next++;
        }

        // how far the chase camera stays above the ground, over the whole run
        static int low, watched; static float lowest = 99f; static string lowAt = "";
        static void Clearance()
        {
            var gm = Game.GameManager.Instance; var cam = Camera.main; if (!gm || !gm.player || !cam || gm.mode != Game.GameManager.Mode.Free && gm.mode != Game.GameManager.Mode.Race) return;
            var ch = cam.GetComponent<CameraRig.ChaseCamera>(); if (!ch || !ch.enabled || World.Showroom.Active || !World.WorldStream.Instance || World.WorldStream.Instance.Ready(gm.player.transform.position, 60f) < 1f) return;
            var p = cam.transform.position; float up = p.y - World.CityLayout.Get().GroundAt(p.x, p.z, gm.player.transform.position.y); watched++;
            if (up < 0.1f) low++; if (up < lowest) { lowest = up; lowAt = $"at {p:F0}, {gm.player.SpeedMs * 3.6f:F0} km/h, t {Time.timeSinceLevelLoad:F1}"; }
        }

        // "wall": the car with its back half a metre from the nearest wall, where the camera has no room behind it
        static void Wall()
        {
            var v = Game.GameManager.Instance.player; var rb = v.GetComponent<Rigidbody>(); var c = v.transform.position; RaycastHit best = default; float near = 90f;
            for (int k = 0; k < 72; k++)
            {
                var d = Quaternion.Euler(0f, k * 5f, 0f) * Vector3.forward;
                if (!Physics.Raycast(c + Vector3.up * 1.5f, d, out var h, near, ~0, QueryTriggerInteraction.Ignore) || h.rigidbody || Mathf.Abs(h.normal.y) > 0.1f) continue;
                if (!Physics.Raycast(c + Vector3.up * 4f, d, out var up, h.distance + 0.5f, ~0, QueryTriggerInteraction.Ignore) || up.collider != h.collider) continue; // tall ones only
                best = h; near = h.distance;
            }
            if (!best.collider) { Debug.Log("[BurningTires] wall: none within 90 m"); return; }
            var n = new Vector3(best.normal.x, 0f, best.normal.z).normalized; var to = best.point + n * (v.spec.body.length * 0.5f + 0.5f); to.y = World.CityLayout.Get().GroundAt(to.x, to.z, c.y + 1f) + 0.5f;
            v.ResetTo(to, Quaternion.LookRotation(n).eulerAngles.y); rb.linearVelocity = Vector3.zero; Camera.main.GetComponent<CameraRig.ChaseCamera>().Snap();
            Debug.Log($"[BurningTires] wall: {best.collider.name}, car at {to:F1}");
        }

        // "dive:<x,z>": the car at speed down the steepest hillside around a place
        static float dive = -1f;
        static bool Dive(string at)
        {
            var v = Game.GameManager.Instance.player; var f = at.Split(','); var land = Terrain.activeTerrain; var c = new Vector3(float.Parse(f[0], CultureInfo.InvariantCulture), 0, float.Parse(f[1], CultureInfo.InvariantCulture)); float H(Vector3 q) => land.SampleHeight(q) + land.transform.position.y; var st = World.WorldStream.Instance;
            if (dive < 0f) { dive = Time.realtimeSinceStartup; c.y = H(c) + 1f; v.ResetTo(c, 0f); return false; }
            if (st && st.Ready(v.transform.position, 300f) < 1f && Time.realtimeSinceStartup - dive < 40f) return false;
            float best = 0f; Vector3 a = c, dir = Vector3.forward; var W = World.CityLayout.Get();
            for (int i = 0; i < 20; i++) for (int j = 0; j < 20; j++) for (int k = 0; k < 16; k++)
            {
                var p = c + new Vector3((i - 10) * 15f, 0, (j - 10) * 15f); var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; float h0 = H(p), last = h0; bool ok = !W.Nearest(p.x, p.z, out _, 15f);
                for (int s = 1; s <= 10 && ok; s++) { float h = H(p + d * s * 12f); ok = h < last && last - h < 10f; last = h; } if (ok && h0 - last > best) { best = h0 - last; a = p; dir = d; }
            }
            a.y = H(a) + 0.8f; v.ResetTo(a, Quaternion.LookRotation(dir).eulerAngles.y); v.GetComponent<Rigidbody>().linearVelocity = (dir * 120f + Vector3.down * best).normalized * 50f; Camera.main.GetComponent<CameraRig.ChaseCamera>().Snap(); dive = -1f;
            Debug.Log($"[BurningTires] dive from {a:F0}: {best:F0} m down over 120 m at 180 km/h"); return true;
        }

        // "tap:<location id>": a click on that pin of the open map
        static void Tap(string id)
        {
            var gm = Game.GameManager.Instance; UnityEngine.UIElements.VisualElement map = null; foreach (var d in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude)) map ??= UnityEngine.UIElements.UQueryExtensions.Q<UI.MapView>(d.rootVisualElement);
            var l = World.CityLayout.Get().GetLocation(id); if (map == null || l == null) { Debug.LogError("[BurningTires] tap: no map or no place " + id); return; }
            var at = map.worldBound.position + ((UI.MapView)map).PinAt(l);
            foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp }) { var e = new Event { type = type, mousePosition = at, button = 0, clickCount = 1 }; if (type == EventType.MouseDown) using (var x = UnityEngine.UIElements.PointerDownEvent.GetPooled(e)) { x.target = map; map.SendEvent(x); } else using (var x = UnityEngine.UIElements.PointerUpEvent.GetPooled(e)) { x.target = map; map.SendEvent(x); } }
            Debug.Log($"[BurningTires] tapped {id} at {at}: destination {(gm.gps.Target != null ? gm.gps.Target.name : "none")}, {gm.gps.Left:F0} m");
        }

        // "live": the game's own frame as it runs, with motion effects and the HUD over it
        static RenderTexture scene, ui; static int liveFrom = -1;
        static bool Live(string file)
        {
            var cam = Camera.main; var hud = UnityEngine.Object.FindAnyObjectByType<UI.Hud>(); var panel = hud ? hud.panelSettings : null;
            if (liveFrom < 0)
            {
                var size = (Arg("-btSize") ?? "1920x1080").Split('x'); int w = int.Parse(size[0]), h = int.Parse(size[1]);
                scene = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); liveFrom = Time.frameCount; cam.targetTexture = scene;
                if (panel) { panel.targetTexture = ui; panel.clearColor = true; panel.colorClearValue = Color.clear; }
                return false;
            }
            if (Time.frameCount < liveFrom + 8) return false;
            Texture2D Read(RenderTexture r) { RenderTexture.active = r; var x = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); x.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); x.Apply(); RenderTexture.active = null; return x; }
            var a = Read(scene); var b = Read(ui); var pa = a.GetPixels32(); var pb = b.GetPixels32(); int seen = 0;
            // the panel's colours are already multiplied by their alpha
            for (int i = 0; i < pa.Length; i++) { int k = 255 - pb[i].a; if (pb[i].a > 0) seen++; pa[i] = new Color32((byte)Mathf.Min(255, pb[i].r + pa[i].r * k / 255), (byte)Mathf.Min(255, pb[i].g + pa[i].g * k / 255), (byte)Mathf.Min(255, pb[i].b + pa[i].b * k / 255), 255); }
            a.SetPixels32(pa); a.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, a.EncodeToPNG());
            var gm = Game.GameManager.Instance; Debug.Log($"[BurningTires] live shot {file}: HUD covers {100f * seen / pa.Length:F0} %, {(gm && gm.player ? gm.player.SpeedMs * 3.6f : 0f):F0} km/h, black {Black(pa):F1} %");
            if (gm && gm.player && (cam.transform.position - gm.player.transform.position).magnitude < 3f) { var names = new List<string>(); foreach (var c in Physics.OverlapSphere(gm.player.transform.position + Vector3.up, 3f, ~0, QueryTriggerInteraction.Ignore)) if (c.attachedRigidbody != gm.player.GetComponent<Rigidbody>()) names.Add($"{c.transform.parent?.name}/{c.name}{(c.GetComponent<Renderer>() ? "" : " (unseen)")}"); Debug.Log($"[BurningTires] camera: close to the car at {gm.player.transform.position:F1}; around it: {string.Join(", ", names)}"); }
            cam.targetTexture = null; if (panel) panel.targetTexture = null; scene.Release(); ui.Release(); UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); liveFrom = -1; return true;
        }
        static float Black(Color32[] p) { int n = 0; foreach (var c in p) if (c.r + c.g + c.b < 4) n++; return 100f * n / p.Length; }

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
            Debug.Log($"[BurningTires] black pixels {Black(tex.GetPixels32()):F1} %; reflections: {RenderSettings.defaultReflectionMode}, {(RenderSettings.customReflectionTexture ? RenderSettings.customReflectionTexture.name : "none")}, intensity {RenderSettings.reflectionIntensity:F2}");
            UnityEngine.Object.DestroyImmediate(tex);
            cam.targetTexture = t0; cam.transform.SetPositionAndRotation(p0, q0); cam.fieldOfView = f0; cam.nearClipPlane = n0; rt.Release();
            Debug.Log("[BurningTires] shot " + file);
            // -btPlayDump <name>: where the objects with that name are, and whether they draw
            string dump = Arg("-btPlayDump");
            if (dump != null) foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == dump) { var r = t.GetComponent<Renderer>(); Debug.Log($"[BurningTires] play dump {t.root.name}/{t.parent?.name}/{t.name} active={t.gameObject.activeInHierarchy} self={t.gameObject.activeSelf} pos={t.position} visible={r && r.isVisible} enabled={r && r.enabled} mat={(r ? r.sharedMaterial : null)} bounds={(r ? r.bounds : default)}"); }
        }
    }
}
