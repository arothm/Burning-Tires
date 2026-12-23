using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Command-line builds (see CLAUDE.md):
    //   Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.BuildScript.GenerateAndBuildPC -quit
    //   Unity.exe -batchmode -projectPath . -buildTarget Android -executeMethod BurningTires.EditorTools.BuildScript.BuildAndroid -quit
    public static class BuildScript
    {
        public const string PcPath = "Builds/PC/Burning Tires.exe";
        public const string AndroidPath = "Builds/Android/BurningTires.apk";

        public static void Generate() => Run(() => SceneBuilder.Generate());

        // compiles the scripts (batch mode aborts on compile errors) and exits
        public static void Check() => Run(() => Debug.Log("[BurningTires] scripts compile"));

        public static void GenerateAndBuildPC() => Run(() => { SceneBuilder.Generate(); Build(BuildTarget.StandaloneWindows64, PcPath); });

        // the player again without regenerating the city (code, shader or artwork changes)
        public static void QuickBuildPC() => Run(() => { SceneBuilder.RebuildBoot(); Build(BuildTarget.StandaloneWindows64, PcPath); });

        // a development player, for recording pipeline states (PsoWarmup) and profiling
        public const string PcDevPath = "Builds/PCDev/Burning Tires.exe";
        public static void BuildPCDev() => Run(() => Build(BuildTarget.StandaloneWindows64, PcDevPath, BuildOptions.Development));

        [MenuItem("Burning Tires/Build PC")]
        public static void BuildPC() => Run(() => Build(BuildTarget.StandaloneWindows64, PcPath));

        [MenuItem("Burning Tires/Build Android APK")]
        public static void BuildAndroid() => Run(() => { ProjectSetup.Apply(); GradleTempFix(); Build(BuildTarget.Android, AndroidPath); });

        // Gradle fails with "Unable to establish loopback connection" when TEMP is an 8.3 short path
        // (C:\Users\SOMEUS~1\...): Java's Selector pipe uses an AF_UNIX socket in TEMP, and Windows
        // rejects that path. Point TEMP/TMP at <project drive>:\gtmp; Gradle inherits them.
        static void GradleTempFix()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor) return;
            string tmp = Path.Combine(Path.GetPathRoot(Path.GetFullPath(".")), "gtmp");
            Directory.CreateDirectory(tmp);
            System.Environment.SetEnvironmentVariable("TEMP", tmp);
            System.Environment.SetEnvironmentVariable("TMP", tmp);
        }

        static void Build(BuildTarget target, string path, BuildOptions extra = BuildOptions.None)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var opts = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(System.Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path), // Boot, FreeRoam and every tile
                locationPathName = path,
                target = target,
                options = extra,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[BurningTires] Build {target}: {s.result}, {s.totalSize / (1024f * 1024f):F1} MB, {s.totalTime.TotalSeconds:F0} s, {s.totalErrors} errors -> {path}");
            if (s.result != BuildResult.Succeeded) throw new System.Exception("Build failed: " + s.result);
        }

        static void Run(System.Action a)
        {
            try { a(); }
            catch (System.Exception e)
            {
                Debug.LogError("[BurningTires] " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }
    }
}
