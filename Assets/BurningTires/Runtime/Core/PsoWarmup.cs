using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace BurningTires.Core
{
    // Removes the first-use hitches of DX12/Vulkan, where the driver builds a pipeline state
    // (shader variant + render state + target formats) the first time something is drawn.
    //   Recording: run a development player (BuildScript.BuildPCDev, Builds/PCDev) with
    //   -bt-record-pso <file>; every pipeline state the session uses is traced and saved when it
    //   quits. Tracing needs a development build.
    //   Playing: the recordings in StreamingAssets/PSO for this graphics API are compiled on
    //   worker threads at startup, while the menu is up.
    [DefaultExecutionOrder(-1000)]
    public class PsoWarmup : MonoBehaviour
    {
        public const string Folder = "PSO";
        GraphicsStateCollection trace;
        string tracePath;
        public static int WarmedStates { get; private set; }
        public static float WarmupMs { get; private set; }
        // nothing left to compile (the boot screen waits for this)
        public static bool Finished => !running || job.IsCompleted;
        static bool running;
        static Unity.Jobs.JobHandle job;

        void Awake()
        {
            DontDestroyOnLoad(gameObject); // lives in the Boot scene; a recording runs until the game quits
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bt-record-pso");
            if (i >= 0 && i + 1 < args.Length)
            {
                tracePath = args[i + 1];
                trace = new GraphicsStateCollection();
                bool ok = trace.BeginTrace();
                Debug.Log($"[BurningTires] PSO trace started ({ok}, development={Debug.isDebugBuild}) -> " + tracePath);
                return;
            }
            if (Array.IndexOf(args, "-bt-nowarmup") >= 0) return;
            WarmUp();
        }

        GraphicsStateCollection warm;
        bool traceMisses;

        void WarmUp()
        {
            string dir = Path.Combine(Application.streamingAssetsPath, Folder);
            if (!Directory.Exists(dir)) return;
            var args = Environment.GetCommandLineArgs();
            var sw = Stopwatch.StartNew();
            int files = 0;
            // every recording for this API merged into one collection
            foreach (var f in Directory.GetFiles(dir, "*.graphicsstate"))
            {
                try
                {
                    var c = new GraphicsStateCollection(f);
                    if (c.graphicsDeviceType != SystemInfo.graphicsDeviceType || c.runtimePlatform != Application.platform) continue;
                    if (warm == null) warm = c; else warm.Append(c);
                    files++;
                }
                catch (Exception e) { Debug.LogWarning("[BurningTires] PSO file skipped " + Path.GetFileName(f) + ": " + e.Message); }
            }
            if (warm == null) return;
            // -bt-pso-misses: record states used at runtime that the warm-up did not cover
            traceMisses = Array.IndexOf(args, "-bt-pso-misses") >= 0;
            job = warm.WarmUp(default, traceMisses);
            running = true;
            // test runs go straight into the game: finish first so the measurements are fair
            if (Array.IndexOf(args, "-bt-autodrive") >= 0 || Array.IndexOf(args, "-bt-race") >= 0) job.Complete();
            WarmedStates = warm.totalGraphicsStateCount;
            WarmupMs = (float)sw.Elapsed.TotalMilliseconds;
            Debug.Log($"[BurningTires] PSO warm-up: {WarmedStates} states, {warm.variantCount} variants from {files} files, {WarmupMs:F0} ms");
        }

        void ReportMisses()
        {
            if (!traceMisses || warm == null) return;
            traceMisses = false;
            var miss = warm.cacheMissCollection;
            Debug.Log($"[BurningTires] PSO cache misses: {(miss != null ? miss.totalGraphicsStateCount : 0)} states, {(miss != null ? miss.variantCount : 0)} variants not warmed");
        }

        void OnApplicationQuit() { ReportMisses(); SaveTrace(); }
        void OnDestroy() { ReportMisses(); SaveTrace(); }

        void SaveTrace()
        {
            if (trace == null) return;
            trace.EndTrace();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(tracePath)));
            bool ok = trace.SaveToFile(tracePath);
            Debug.Log($"[BurningTires] PSO trace saved ({ok}): {trace.variantCount} variants, {trace.totalGraphicsStateCount} states -> {tracePath}");
            trace = null;
        }
    }
}
