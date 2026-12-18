using UnityEngine;

namespace FisherStrike.Jade
{
    public sealed class JadeBloomLayer : JadeLayer
    {
        [Header("Diffusion du bloom")]
        [Tooltip("Seuil des zones lumineuses")]
        public Material highlights;
        [Tooltip("Flou horizontal et vertical")]
        public Material blur;
        [Tooltip("Répartition de la lumière entre les niveaux de détail")]
        public Material scatter;

        internal bool CanRender => Visible(this) && highlights && blur && scatter;
    }
}
