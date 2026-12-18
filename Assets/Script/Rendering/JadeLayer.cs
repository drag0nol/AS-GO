using UnityEngine;

namespace FisherStrike.Jade
{
    [DisallowMultipleComponent]
    public class JadeLayer : MonoBehaviour
    {
        [Tooltip("Matériau du Shader Graph. Désactive cet objet pour masquer uniquement cette couche.")]
        public Material material;

        internal static bool Visible(JadeLayer layer) =>
            layer && layer.isActiveAndEnabled && layer.material;
    }
}
