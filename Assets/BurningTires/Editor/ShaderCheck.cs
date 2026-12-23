using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.EditorTools
{
    // Compiles our shaders for the phone's graphics systems (Vulkan and OpenGL ES) as well as for PC,
    // without a build: an error that only the phone would show turns up here.
    //   Unity.exe -batchmode -projectPath . -executeMethod BurningTires.EditorTools.ShaderCheck.Run -logFile <log> -quit
    public static class ShaderCheck
    {
        public static void Run()
        {
            int bad = 0, n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/BurningTires/Shaders" }))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid)); var sub = ShaderUtil.GetShaderData(shader).GetSubshader(0);
                for (int i = 0; i < sub.PassCount; i++) foreach (var (platform, target) in new[] { (ShaderCompilerPlatform.Vulkan, BuildTarget.Android), (ShaderCompilerPlatform.GLES3x, BuildTarget.Android), (ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64) })
                {
                    var pass = sub.GetPass(i); if (!pass.HasShaderStage(ShaderType.Fragment)) continue;
                    var c = pass.CompileVariant(ShaderType.Fragment, new string[0], platform, target); var v = pass.CompileVariant(ShaderType.Vertex, new string[0], platform, target); n++; if (c.Success && v.Success) continue; bad++;
                    foreach (var m in c.Messages) Debug.LogError($"[BurningTires] shader {shader.name}, {pass.Name}, {platform}: {m.message} ({m.file}:{m.line})"); foreach (var m in v.Messages) Debug.LogError($"[BurningTires] shader {shader.name}, {pass.Name}, {platform}, vertex: {m.message} ({m.file}:{m.line})");
                }
            }
            Debug.Log($"[BurningTires] shader check: {n - bad} of {n} passes compile for phone and PC");
        }
    }
}
