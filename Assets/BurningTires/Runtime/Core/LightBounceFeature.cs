using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BurningTires.Core
{
    // The "Light Bouncing" option on PC: one bounce of diffuse light in screen space, after the
    // opaque scene and before anything transparent (LightBounce.shader). No ray-tracing hardware
    // or acceleration structures; the quality level sets the reach and the number of samples.
    public class LightBounceFeature : ScriptableRendererFeature
    {
        public Shader shader;
        [Range(0, 3)] public int quality = 2;
        public float strength = 1.5f;

        Material material;
        BouncePass pass;

        public override void Create()
        {
            pass = new BouncePass { renderPassEvent = RenderPassEvent.AfterRenderingSkybox };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var type = data.cameraData.cameraType;
            // not for multisampled side renders (menu pictures)
            if (data.cameraData.cameraTargetDescriptor.msaaSamples > 1) return;
            if (!shader || (type != CameraType.Game && type != CameraType.SceneView)) return;
            if (!material) material = CoreUtils.CreateEngineMaterial(shader);
            pass.Setup(material, quality, strength);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); material = null; }

        class BouncePass : ScriptableRenderPass
        {
            Material mat; int q; float strength;
            static readonly int Params = Shader.PropertyToID("_BounceParams"), Params2 = Shader.PropertyToID("_BounceParams2"),
                                Size = Shader.PropertyToID("_BounceSize"), BounceTex = Shader.PropertyToID("_BounceTex"),
                                BlitTex = Shader.PropertyToID("_BlitTexture"), ScaleBias = Shader.PropertyToID("_BlitScaleBias");
            // reach (m), directions, steps
            static readonly Vector3[] Levels = { new Vector3(4f, 3f, 6f), new Vector3(7f, 4f, 8f), new Vector3(11f, 5f, 10f), new Vector3(16f, 7f, 13f) };

            public void Setup(Material m, int quality, float s)
            {
                mat = m; q = Mathf.Clamp(quality, 0, 3); strength = s;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
                requiresIntermediateTexture = true;
            }

            class Data
            {
                public Material mat; public MaterialPropertyBlock block; public int index;
                public TextureHandle source, bounce;
                public Vector4 p, p2, size;
            }
            readonly MaterialPropertyBlock[] blocks = { new MaterialPropertyBlock(), new MaterialPropertyBlock(), new MaterialPropertyBlock(), new MaterialPropertyBlock(), new MaterialPropertyBlock(), new MaterialPropertyBlock() };

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                var cam = frame.Get<UniversalCameraData>();
                if (res.isActiveTargetBackBuffer) return;
                var colour = res.activeColorTexture;
                var full = graph.GetTextureDesc(colour);
                full.clearBuffer = false; full.depthBufferBits = DepthBits.None; full.msaaSamples = MSAASamples.None;
                int w = Mathf.Max(1, cam.cameraTargetDescriptor.width / 2), h = Mathf.Max(1, cam.cameraTargetDescriptor.height / 2);
                var half = full;
                half.sizeMode = TextureSizeMode.Explicit; half.width = w; half.height = h;
                half.format = GraphicsFormat.B10G11R11_UFloatPack32;
                half.filterMode = FilterMode.Bilinear; half.wrapMode = TextureWrapMode.Clamp;
                half.enableRandomWrite = false;
                half.name = "_LightBounceA"; var a = graph.CreateTexture(half);
                half.name = "_LightBounceB"; var b = graph.CreateTexture(half);
                full.name = "_LightBounceColor"; var dst = graph.CreateTexture(full);

                var L = Levels[q];
                // with temporal anti-aliasing the noise moves every frame and averages out
                float noise = cam.antialiasing == AntialiasingMode.TemporalAntiAliasing ? Time.frameCount % 16 : 0f;
                var p = new Vector4(L.x, L.y, L.z, noise);
                var size = new Vector4(w, h, 1f / w, 1f / h);
                int block = 0;
                void Add(string name, int index, TextureHandle src, TextureHandle to, float blurStep, TextureHandle bounce = default)
                {
                    using var builder = graph.AddRasterRenderPass<Data>(name, out var d);
                    d.mat = mat; d.block = blocks[block++]; d.index = index; d.source = src; d.bounce = bounce;
                    d.p = p; d.p2 = new Vector4(strength, blurStep, 0, 0); d.size = size;
                    builder.UseTexture(src);
                    if (bounce.IsValid()) builder.UseTexture(bounce);
                    if (res.cameraDepthTexture.IsValid()) builder.UseTexture(res.cameraDepthTexture);
                    if (res.cameraNormalsTexture.IsValid()) builder.UseTexture(res.cameraNormalsTexture);
                    builder.SetRenderAttachment(to, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (Data x, RasterGraphContext ctx) =>
                    {
                        x.block.Clear();
                        x.block.SetTexture(BlitTex, x.source);
                        x.block.SetVector(ScaleBias, new Vector4(1, 1, 0, 0));
                        if (x.bounce.IsValid()) x.block.SetTexture(BounceTex, x.bounce);
                        x.block.SetVector(Params, x.p); x.block.SetVector(Params2, x.p2); x.block.SetVector(Size, x.size);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, x.mat, x.index, MeshTopology.Triangles, 3, 1, x.block);
                    });
                }
                Add("Light Bounce Gather", 0, colour, a, 1f);
                Add("Light Bounce Blur", 1, a, b, 1f);
                Add("Light Bounce Blur", 2, b, a, 1f);
                Add("Light Bounce Composite", 3, colour, dst, 1f, a);
                res.cameraColor = dst;
            }
        }
    }
}
