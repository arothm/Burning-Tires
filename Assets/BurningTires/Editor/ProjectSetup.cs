using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Player settings for PC (Windows, Mono) and Android (IL2CPP, ARM64).
    public static class ProjectSetup
    {
        public const string Version = "0.2.0";

        public static void Apply()
        {
            PlayerSettings.companyName = "Burning Tires";
            PlayerSettings.productName = "Burning Tires";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.burningtires.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.burningtires.game");

            // PC: borderless full screen at the desktop resolution; 16:9 windows for windowed mode
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.bakeCollisionMeshes = true; // otherwise every tile cooks its colliders while you drive
            PlayerSettings.gcIncremental = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            // Android: landscape, ARM64, IL2CPP
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.bundleVersion = "0.9.0";
            // ASTC: the compressed format every current ARM64 GPU reads
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            EditorUserBuildSettings.buildAppBundle = false;
            // our own loading screen carries "Made with Unity"
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.enableFrameTimingStats = true; // CPU and GPU times in the test log
            IconGen.Apply();
            AssetDatabase.SaveAssets();
        }
    }
}
