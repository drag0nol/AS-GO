using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Camera))]
public sealed class LakeAnimationClock : MonoBehaviour
{
    private Camera _camera;
    private ClockPass _pass;

    private void OnEnable()
    {
        _camera = GetComponent<Camera>();
        _pass = new ClockPass { renderPassEvent = RenderPassEvent.BeforeRenderingPrePasses };
        RenderPipelineManager.beginCameraRendering += Enqueue;
    }

    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Enqueue;

    private void Enqueue(ScriptableRenderContext context, Camera camera)
    {
        if (camera == _camera)
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_pass);
    }

    private sealed class ClockPass : ScriptableRenderPass
    {
        private static readonly int Current = Shader.PropertyToID("_TimeParameters");
        private static readonly int Previous = Shader.PropertyToID("_LastTimeParameters");
        private sealed class ClockData { public float time, delta; }

        private static Vector4 Parameters(float t) => new(t, Mathf.Sin(t), Mathf.Cos(t), 0f);

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            using var builder = graph.AddRasterRenderPass<ClockData>("Lake animation time", out var data);
            data.time = Time.unscaledTime;
            data.delta = Time.unscaledDeltaTime;
            builder.AllowGlobalStateModification(true);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc(static (ClockData d, RasterGraphContext ctx) =>
            {
                ctx.cmd.SetGlobalVector(Current, Parameters(d.time));
                ctx.cmd.SetGlobalVector(Previous, Parameters(d.time - d.delta));
            });
        }
    }
}
