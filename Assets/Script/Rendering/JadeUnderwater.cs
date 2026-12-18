using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FisherStrike.Jade
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class JadeUnderwater : MonoBehaviour
    {
        static readonly int SurfaceY = Shader.PropertyToID("_SurfaceHeight");

        Camera target;
        JadeEffects effects;
        JadeRenderPass underwater;
        JadeRenderPass finish;

        // EnemyMotor also needs the water level when the visual layer is disabled.
        public float SurfaceHeight
        {
            get
            {
                if (!effects) FindEffects();
                var water = effects && effects.water ? effects.water.material : null;
                return water ? water.GetFloat(SurfaceY) : 0f;
            }
        }

        void FindEffects() => effects = GetComponentInChildren<JadeEffects>(true);
        void OnTransformChildrenChanged() => FindEffects();

        void OnEnable()
        {
            target = GetComponent<Camera>();
            FindEffects();
            underwater = new JadeRenderPass(RenderPassEvent.BeforeRenderingTransparents);
            finish = new JadeRenderPass(RenderPassEvent.BeforeRenderingPostProcessing);
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Enqueue;

        void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (camera != target || !effects || !effects.isActiveAndEnabled ||
                !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data) || !data.renderPostProcessing)
                return;

            if (effects.HasWaterLayers && camera.transform.position.y < SurfaceHeight)
            {
                underwater.Effects = effects;
                data.scriptableRenderer.EnqueuePass(underwater);
            }

            // Like the original volume, bloom and vignette also apply above the lake.
            if (effects.HasPostLayers)
            {
                finish.Effects = effects;
                data.scriptableRenderer.EnqueuePass(finish);
            }
        }
    }
}
