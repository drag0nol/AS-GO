using System.Collections.Generic;
using UnityEngine;

public sealed class SharedAxolotlModel : MonoBehaviour
{
    [System.Serializable]
    private struct Part
    {
        public SkinnedMeshRenderer source;
        public SkinnedMeshRenderer target;
        [HideInInspector] public int[] boneMap;
    }

    [SerializeField] private Part[] _parts;
    [SerializeField, Min(.001f)] private float _unitScale = 1;

#if UNITY_EDITOR
    [ContextMenu("Rebuild bone bindings")]
    public void RebuildBindings()
    {
        UnityEditor.Undo.RecordObject(this, "Bind axolotl meshes");
        for (int i = 0; i < _parts.Length; i++)
        {
            var source = _parts[i].source;
            var sourceBones = source.bones;
            var targetBones = _parts[i].target.bones;
            var map = new int[sourceBones.Length];
            System.Array.Fill(map, -1);
            foreach (var weight in source.sharedMesh.GetAllBoneWeights())
            {
                int index = weight.boneIndex;
                if (map[index] >= 0) continue;
                string boneName = sourceBones[index].name;
                int match = System.Array.FindIndex(targetBones, b => b && b.name == boneName);
                if (match < 0) throw new System.InvalidOperationException($"Missing bone {boneName} on {_parts[i].target}");
                map[index] = match;
            }
            _parts[i].boneMap = map;
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    private void Awake()
    {
        var sockets = new Dictionary<Transform, Transform>();
        foreach (var part in _parts)
        {
            var target = part.target;
            if (part.boneMap == null || part.boneMap.Length != part.source.sharedMesh.bindposeCount)
            {
                Debug.LogError($"Rebuild bone bindings for {target}", this);
                continue;
            }
            var targetBones = target.bones;
            var bones = new Transform[part.boneMap.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                int index = part.boneMap[i];
                if (index < 0)
                {
                    bones[i] = target.rootBone;
                    continue;
                }

                var bone = targetBones[index];
                if (_unitScale == 1f)
                {
                    bones[i] = bone;
                    continue;
                }
                if (!sockets.TryGetValue(bone, out var socket))
                {
                    socket = new GameObject("Mesh units").transform;
                    socket.SetParent(bone, false);
                    socket.localScale = Vector3.one * _unitScale;
                    sockets.Add(bone, socket);
                }
                bones[i] = socket;
            }

            var bounds = target.localBounds;
            target.sharedMesh = part.source.sharedMesh;
            target.bones = bones;
            target.localBounds = bounds;
        }
    }
}
