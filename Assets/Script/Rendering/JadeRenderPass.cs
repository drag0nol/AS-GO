using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace FisherStrike.Jade
{
    // One full-screen graph per active child. Transparent shots are drawn between the two passes.
    internal sealed class JadeRenderPass : ScriptableRenderPass
    {
        static readonly int FogDensity = Shader.PropertyToID("_JadeFogDensity");
        static readonly int AxisY = Shader.PropertyToID("_JadeAxisY");
        static readonly int BlurDirection = Shader.PropertyToID("_JadeBlurDirection");
        static readonly int BloomTexture = Shader.PropertyToID("_JadeBloomTexture");

        readonly bool underwater;
        readonly TextureHandle[] levels = new TextureHandle[6];
        internal JadeEffects Effects { get; set; }

        internal JadeRenderPass(RenderPassEvent stage)
        {
            renderPassEvent = stage;
            requiresIntermediateTexture = true;
            underwater = stage == RenderPassEvent.BeforeRenderingTransparents;
            if (underwater) ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            var color = resources.activeColorTexture;
            if (underwater)
            {
                var depth = resources.cameraDepthTexture;
                if (!depth.IsValid()) return;

                Apply(graph, ref color, "Jade / Background", Effects.background, depth);
                Apply(graph, ref color, "Jade / Surface", Effects.water, depth);
                Apply(graph, ref color, "Jade / Depth fog", Effects.depthFog, depth);
                Apply(graph, ref color, "Jade / Bubbles", Effects.bubbles, depth);
                Apply(graph, ref color, "Jade / Particles", Effects.particles, depth);
            }
            else
            {
                if (Effects.bloom && Effects.bloom.CanRender)
                {
                    var camera = frameData.Get<UniversalCameraData>().cameraTargetDescriptor;
                    color = Bloom(graph, color, Effects.bloom, camera.width, camera.height);
                }
                Apply(graph, ref color, "Jade / Vignette", Effects.vignette);
            }
            resources.cameraColor = color;
        }

        static void Apply(RenderGraph graph, ref TextureHandle color, string label, JadeLayer layer, TextureHandle depth = default)
        {
            if (JadeLayer.Visible(layer))
                color = Draw(graph, color, label, layer.material, depth: depth);
        }

        TextureHandle Bloom(RenderGraph graph, TextureHandle scene, JadeBloomLayer bloom, int width, int height)
        {
            // Extract highlights at half resolution, then blur progressively smaller images.
            var texel = new Vector4(1f / width, 1f / height, 0, 0);
            width = Mathf.Max(1, width / 2);
            height = Mathf.Max(1, height / 2);
            levels[0] = Draw(graph, scene, "Jade / Highlights", bloom.highlights, width, height, texel);
            int count = 1;
            while (count < levels.Length && Mathf.Max(width, height) >= 8)
            {
                width = Mathf.Max(1, width / 2);
                height = Mathf.Max(1, height / 2);
                var horizontal = Draw(graph, levels[count - 1], "Jade / Blur X", bloom.blur,
                    width, height, new Vector4(1f / width, 0, 0, 0));
                levels[count] = Draw(graph, horizontal, "Jade / Blur Y", bloom.blur,
                    width, height, new Vector4(0, 1f / height, 0, 0));
                count++;
            }

            // Recombine the blurred levels, then add the glow once to the full-resolution image.
            var glow = levels[count - 1];
            for (int i = count - 2; i >= 0; i--)
            {
                var size = graph.GetTextureDesc(levels[i]);
                glow = Draw(graph, levels[i], "Jade / Scatter", bloom.scatter, size.width, size.height, glow: glow);
            }
            return Draw(graph, scene, "Jade / Bloom", bloom.material, glow: glow);
        }

        sealed class Data
        {
            public TextureHandle source, glow;
            public Material material;
            public Vector4 offset;
            public bool underwater;
            public float density;
        }

        static TextureHandle Draw(RenderGraph graph, TextureHandle source, string label, Material material,
            int width = 0, int height = 0, Vector4 offset = default,
            TextureHandle glow = default, TextureHandle depth = default)
        {
            var desc = graph.GetTextureDesc(source);
            desc.name = label;
            desc.clearBuffer = false;
            if (width > 0)
            {
                desc.sizeMode = TextureSizeMode.Explicit;
                desc.width = width;
                desc.height = height;
                desc.filterMode = FilterMode.Bilinear;
                desc.wrapMode = TextureWrapMode.Clamp;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
            }
            var destination = graph.CreateTexture(desc);
            using (var builder = graph.AddRasterRenderPass<Data>(desc.name, out var data))
            {
                data.source = source;
                data.material = material;
                data.glow = glow;
                data.offset = offset;
                data.underwater = depth.IsValid();
                data.density = data.underwater && RenderSettings.fog ? RenderSettings.fogDensity : 0f;
                builder.UseTexture(source);
                if (data.underwater) builder.UseTexture(depth);
                if (glow.IsValid()) builder.UseTexture(glow);
                builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                if (data.underwater || offset != Vector4.zero || glow.IsValid())
                    builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                {
                    if (d.underwater)
                    {
                        ctx.cmd.SetGlobalFloat(FogDensity, d.density);
                        ctx.cmd.SetGlobalFloat(AxisY, SystemInfo.graphicsUVStartsAtTop ? -1f : 1f);
                    }
                    if (d.offset != Vector4.zero) ctx.cmd.SetGlobalVector(BlurDirection, d.offset);
                    if (d.glow.IsValid()) ctx.cmd.SetGlobalTexture(BloomTexture, d.glow);
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0);
                });
            }
            return destination;
        }
    }
}
