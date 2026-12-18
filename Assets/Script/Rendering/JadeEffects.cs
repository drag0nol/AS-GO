using UnityEngine;

namespace FisherStrike.Jade
{
    [DisallowMultipleComponent]
    public sealed class JadeEffects : MonoBehaviour
    {
        [Header("Sous la surface")]
        public JadeLayer background;
        public JadeLayer water;
        public JadeLayer depthFog;
        public JadeLayer bubbles;
        public JadeLayer particles;

        [Header("Image finale")]
        public JadeBloomLayer bloom;
        public JadeLayer vignette;

        internal bool HasWaterLayers =>
            JadeLayer.Visible(background) || JadeLayer.Visible(water) || JadeLayer.Visible(depthFog) ||
            JadeLayer.Visible(bubbles) || JadeLayer.Visible(particles);

        internal bool HasPostLayers => (bloom && bloom.CanRender) || JadeLayer.Visible(vignette);
    }
}
