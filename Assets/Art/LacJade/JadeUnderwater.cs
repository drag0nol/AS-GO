using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace FisherStrike.Jade
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class JadeUnderwater : MonoBehaviour
    {
        [SerializeField] Material water;
        Camera target;
        WaterPass pass;

        void OnEnable()
        {
            target = GetComponent<Camera>();
            pass = new WaterPass();
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            pass = null;
        }

        void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (camera != target || !water || !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                return;
            if (!data.renderPostProcessing || camera.transform.position.y >= water.GetFloat(WaterPass.SurfaceHeight))
                return;

            pass.Water = water;
            data.scriptableRenderer.EnqueuePass(pass);
        }

        sealed class WaterPass : ScriptableRenderPass
        {
            public static readonly int SurfaceHeight = Shader.PropertyToID("_SurfaceHeight");
            static readonly int FogDensity = Shader.PropertyToID("_JadeFogDensity");
            static readonly int AxisY = Shader.PropertyToID("_JadeAxisY");
            public Material Water;

            public WaterPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            sealed class Data
            {
                public TextureHandle source;
                public Material material;
                public float density;
                public float axisY;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;

                var source = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                desc.name = "Lac de jade";
                desc.clearBuffer = false;
                var destination = graph.CreateTexture(desc);
                using (var builder = graph.AddRasterRenderPass<Data>("Jade | Water and fog", out var data))
                {
                    data.source = source;
                    data.axisY = SystemInfo.graphicsUVStartsAtTop ? -1f : 1f;
                    data.material = Water;
                    data.density = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
                    builder.UseTexture(source);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.SetGlobalFloat(FogDensity, d.density);
                        ctx.cmd.SetGlobalFloat(AxisY, d.axisY);
                        Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0);
                    });
                }
                resources.cameraColor = destination;
            }
        }
    }
}
