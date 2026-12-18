using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FisherStrike.Jade.Editor
{
    [CustomEditor(typeof(JadeLayer), true)]
    internal sealed class JadeLayerEditor : UnityEditor.Editor
    {
        readonly UnityEditor.Editor[] editors = new UnityEditor.Editor[4];

        void OnDisable()
        {
            foreach (var editor in editors)
                if (editor) DestroyImmediate(editor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("Les réglages du matériau sont partagés entre les scènes. Pour masquer cet effet ici, désactive cet objet.", MessageType.Info);
            ShowGraph(nameof(JadeLayer.material), "Matériau", 0);
            if (target is JadeBloomLayer)
            {
                ShowGraph(nameof(JadeBloomLayer.highlights), "Seuil", 1);
                ShowGraph(nameof(JadeBloomLayer.blur), "Flou", 2);
                ShowGraph(nameof(JadeBloomLayer.scatter), "Diffusion", 3);
            }
            serializedObject.ApplyModifiedProperties();
        }

        void ShowGraph(string field, string label, int slot)
        {
            var property = serializedObject.FindProperty(field);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(property, new GUIContent(label));
            var material = property.objectReferenceValue as Material;
            if (!material || !material.shader) return;

            if (GUILayout.Button("Ouvrir le Shader Graph"))
                AssetDatabase.OpenAsset(material.shader);

            CreateCachedEditor(material, typeof(MaterialEditor), ref editors[slot]);
            var inspector = (MaterialEditor)editors[slot];
            var inputs = MaterialEditor.GetMaterialProperties(inspector.targets);
            foreach (var input in inputs)
                if ((input.propertyFlags & ShaderPropertyFlags.HideInInspector) == 0)
                    inspector.ShaderProperty(input, input.displayName);
        }
    }
}
