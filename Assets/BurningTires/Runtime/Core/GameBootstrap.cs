using System;
using System.Collections;
using System.IO;
using System.Text;
using BurningTires.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BurningTires.Core
{
    // Scene entry point: frame rate, graphics preset, debug keys and command-line test hooks.
    //   F5..F8 preset Low..Ultra (F3, the frame rate, is in UI.Overlay).
    // Test hooks (used by the build checks; see CLAUDE.md):
    //   -bt-preset <Low|Medium|High|Ultra|Mobile>  -bt-autodrive  -bt-log <file>
    //   -bt-shot <file.png> -bt-shot-at <seconds>  -bt-quit <seconds>  -bt-view x,y,z,yaw,pitch
    public class GameBootstrap : MonoBehaviour
    {
        public GraphicsOptions graphics;
        public UI.Hud hud;
        VehicleController player => Game.GameManager.Instance ? Game.GameManager.Instance.player : null;
        VehicleController tracked;

        bool autodrive;
        float laneShift;
        StreamWriter log;
        int frames; float frameTime, worst, testSpeed = -1f, raceOver; bool raceEnd;

        void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.fixedDeltaTime = 0.01f;
        }

        void Start()
        {
            // nothing is baked: ambient light and the default reflection come from the sky at load
            DynamicGI.UpdateEnvironment();
            var settings = GraphicsOptions.EnsureLoaded();
            if (Application.isMobilePlatform) settings.preset = GraphicsPreset.Mobile;
            string arg = Arg("-bt-preset");
            if (arg != null && Enum.TryParse(arg, true, out GraphicsPreset p)) settings.ApplyPreset(p);
            graphics?.Apply(settings);

            var traffic = World.Traffic.Instance;
            if (traffic && Has("-bt-notraffic")) traffic.enabled = false;
            autodrive = Has("-bt-autodrive");
            float.TryParse(Arg("-bt-lane"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out laneShift);
            // performance probes: -bt-noland hides the terrain, -bt-notrees its forests
            if (Has("-bt-noland") && Terrain.activeTerrain) Terrain.activeTerrain.gameObject.SetActive(false);
            if (Terrain.activeTerrain && !Has("-bt-notrees")) Terrain.activeTerrain.gameObject.AddComponent<World.Forest>(); else GraphicsOptions.TreeReach = 0f;
            var preset = settings.preset;
            // -bt-view x,y,z,yaw,pitch: a fixed camera for art checks
            string view = Arg("-bt-view");
            if (view != null && graphics && graphics.cam)
            {
                var f = Array.ConvertAll(view.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
                var chase = graphics.cam.GetComponent<CameraRig.ChaseCamera>();
                if (chase) chase.enabled = false;
                graphics.cam.transform.SetPositionAndRotation(new Vector3(f[0], f[1], f[2]), Quaternion.Euler(f[4], f[3], 0f));
            }
            string logPath = Arg("-bt-log");
            if (logPath != null) { log = new StreamWriter(logPath, false, Encoding.UTF8) { AutoFlush = true }; log.WriteLine($"device={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} res={Screen.width}x{Screen.height} preset={preset} psoStates={PsoWarmup.WarmedStates} psoMs={PsoWarmup.WarmupMs:F0}"); }
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Error || type == LogType.Exception) log?.WriteLine($"[{type}] {msg} {stack}"); };
            string shot = Arg("-bt-shot");
            if (shot != null) StartCoroutine(Shot(shot, float.TryParse(Arg("-bt-shot-at"), out var at) ? at : 8f));
            if (float.TryParse(Arg("-bt-quit"), out var q)) StartCoroutine(QuitAfter(q));
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                for (int i = 0; i < 4; i++)
                    if (kb[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.F5 + i)].wasPressedThisFrame) SetPreset((GraphicsPreset)i);
            }
            // -bt-speed <x>: test runs in faster game time; -bt-race-end: quit once the race is over
            if (testSpeed < 0f) { testSpeed = float.TryParse(Arg("-bt-speed"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ts) ? ts : 1f; raceEnd = Has("-bt-race-end"); Vehicles.CarDamage.LogHits = Has("-bt-log"); }
            if (testSpeed > 1f && Time.timeScale == 1f && Game.GameManager.Instance.TestMode) Time.timeScale = testSpeed;
            if (raceEnd && (Game.GameManager.Instance.race?.state ?? 0) >= Game.RaceSession.State.Finished && (raceOver += Time.unscaledDeltaTime) > 2.5f) { raceEnd = false; Application.Quit(); }
            if (player && player != tracked) { tracked = player; Goto(); }
            if (log != null) FrameTimingManager.CaptureFrameTimings();
            frames++; frameTime += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (frameTime >= 1f)
            {
                log?.WriteLine($"t={Time.timeSinceLevelLoad:F0} fps={frames / frameTime:F0} {Timing()}worstMs={worst * 1000f:F1} speedKmh={(player ? player.SpeedMs * 3.6f : 0f):F0} gear={(player ? player.Gear : 0)} rpm={(player ? player.Rpm : 0f):F0} grounded={(player ? player.GroundedWheels : 0)}{RaceInfo()}");
                frames = 0; frameTime = 0f; worst = 0f;
            }
        }

        void LateUpdate()
        {
            // autodrive (a test drive along the roads) overrides CarInput, which runs in Update; -bt-lane <m> shifts it to the right
            if (autodrive && player && Game.GameManager.Instance.race == null) { driver ??= new World.RoadDriver { shift = laneShift, gps = Game.GameManager.Instance.gps }; player.controls = driver.Drive(player); }
        }
        World.RoadDriver driver;

        // -bt-at <place id | x,z>: a test run starts there (plan coordinates of docs/map-plan.md in metres from the middle)
        void Goto()
        {
            string at = Arg("-bt-at"); if (at == null || !Game.GameManager.Instance.TestMode || gone) return; gone = true; var W = World.CityLayout.Get(); Vector3 p; float yaw; var loc = W.GetLocation(at);
            if (loc != null) p = W.SpawnAt(loc, out yaw); else { var v = at.Split(','); p = W.Recover(new Vector3(float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture)), Vector3.forward, out yaw); }
            player.ResetTo(p + Vector3.up * 0.5f, yaw);
        }
        bool gone;

        static readonly FrameTiming[] timing = new FrameTiming[1];
        static string Timing() => FrameTimingManager.GetLatestTimings(1, timing) == 0 ? "" : $"cpuMs={timing[0].cpuMainThreadFrameTime:F1} renderMs={timing[0].cpuRenderThreadFrameTime:F1} gpuMs={timing[0].gpuFrameTime:F1} ";

        static string RaceInfo()
        {
            var gm = Game.GameManager.Instance;
            if (!gm) return "";
            var r = gm.race;
            string s = $" mode={gm.mode} health={(gm.player && gm.player.Damage ? gm.player.Damage.Health : 1f):F2}";
            if (r != null) s += $" race={r.state} pos={r.PlayerPosition}/{r.racers.Count} lap={r.PlayerLap}/{r.laps} progress={r.PlayerProgress01:F2}" + (r.police != null ? $" police={r.police.status}/{r.police.UnitCount}" : "");
            if (World.Traffic.Instance) s += $" traffic={System.Linq.Enumerable.Count(World.Traffic.Instance.Dots())}";
            if (World.Pedestrians.Instance) s += World.Pedestrians.Instance.Report;
            if (World.WorldStream.Instance) s += $" tiles={World.WorldStream.Instance.Loaded}"; if (gm.player) s += $" at={gm.player.transform.position.x:F0},{gm.player.transform.position.y:F0},{gm.player.transform.position.z:F0}";
            return s;
        }

        public void SetPreset(GraphicsPreset p)
        {
            graphics?.Apply(p);
            GraphicsOptions.Settings?.Save();
        }

        IEnumerator Shot(string path, float at)
        {
            yield return new WaitForSecondsRealtime(at);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            log?.WriteLine("shot " + path);
            if (player && Has("-bt-diag"))
                foreach (var r in player.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Wheel") || r.name == "Corner")
                        log?.WriteLine($"diag {r.transform.parent?.parent?.name}/{r.name} active={r.gameObject.activeInHierarchy} en={r.enabled} vis={r.isVisible} pos={r.transform.position} b={r.bounds} mesh={(r.GetComponent<MeshFilter>()?.sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.name : "NULL")} car={player.transform.position} forced={r.forceRenderingOff}");
        }

        IEnumerator QuitAfter(float s)
        {
            yield return new WaitForSecondsRealtime(s);
            log?.WriteLine("quit");
            log?.Flush();
            Application.Quit();
        }

        static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }
    }
}
