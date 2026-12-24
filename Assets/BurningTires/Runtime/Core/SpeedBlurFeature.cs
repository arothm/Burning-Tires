using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BurningTires.Core
{
    // The "Motion Blur" option. URP's own blur smears whatever is next to a pixel, so at speed it
    // copied the player's car onto the road behind it. This one only gathers from things that move
    // across the screen like the pixel itself does: the car the camera follows stays sharp and
    // leaves no copies (SpeedBlur.shader). The length is a shutter time, whatever the frame rate.
    public class SpeedBlurFeature : ScriptableRendererFeature
    {
        public Shader shader;
        public static int Level = -1; // -1 off, 0 to 3: set by GraphicsOptions
        Material material; BlurPass pass;

        public override void Create() => pass = new BlurPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (Level < 0 || !shader || data.cameraData.cameraType != CameraType.Game || data.cameraData.renderType != CameraRenderType.Base || !data.cameraData.postProcessEnabled || Time.timeScale == 0f) return;
            if (!material) material = CoreUtils.CreateEngineMaterial(shader);
            pass.Setup(material); renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); material = null; }

        class BlurPass : ScriptableRenderPass
        {
            Material mat; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            static readonly int Params = Shader.PropertyToID("_BlurParams"), BlitTex = Shader.PropertyToID("_BlitTexture"), ScaleBias = Shader.PropertyToID("_BlitScaleBias"), Motion = Shader.PropertyToID("_MotionVectorTexture");
            // share of a 60 Hz frame the shutter is open, samples
            static readonly Vector2[] Levels = { new Vector2(0.35f, 7f), new Vector2(0.55f, 9f), new Vector2(0.8f, 13f), new Vector2(1.05f, 19f) };

            public void Setup(Material m) { mat = m; ConfigureInput(ScriptableRenderPassInput.Motion); requiresIntermediateTexture = true; }

            class Data { public Material mat; public MaterialPropertyBlock block; public TextureHandle source, motion; public Vector4 p; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); if (res.isActiveTargetBackBuffer || !res.motionVectorColor.IsValid()) return;
                var src = res.activeColorTexture; var desc = graph.GetTextureDesc(src); desc.clearBuffer = false; desc.depthBufferBits = DepthBits.None; desc.msaaSamples = MSAASamples.None; desc.name = "_SpeedBlur"; var dst = graph.CreateTexture(desc);
                var l = Levels[Mathf.Clamp(Level, 0, 3)];
                using (var b = graph.AddRasterRenderPass<Data>("Speed Blur", out var d))
                {
                    d.mat = mat; d.block = block; d.source = src; d.motion = res.motionVectorColor; d.p = new Vector4(l.x / 60f / Mathf.Max(Time.deltaTime, 1f / 240f), 0.045f, l.y, 0f);
                    b.UseTexture(src); b.UseTexture(d.motion); b.SetRenderAttachment(dst, 0, AccessFlags.Write);
                    b.SetRenderFunc(static (Data x, RasterGraphContext ctx) =>
                    {
                        x.block.Clear(); x.block.SetTexture(BlitTex, x.source); x.block.SetTexture(Motion, x.motion); x.block.SetVector(ScaleBias, new Vector4(1, 1, 0, 0)); x.block.SetVector(Params, x.p);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, x.mat, 0, MeshTopology.Triangles, 3, 1, x.block);
                    });
                }
                res.cameraColor = dst;
            }
        }
    }
}
