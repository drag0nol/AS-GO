using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Keeps a copied button in the colours of the original, which change with the chosen axolotl.
public sealed class SameStyle : MonoBehaviour
{
    public Button Source;

    private Graphic[] _mine, _theirs;

    private void LateUpdate()
    {
        if (!Source) return;
        _mine ??= GetComponentsInChildren<Graphic>(true);
        _theirs ??= Source.GetComponentsInChildren<Graphic>(true);
        GetComponent<Button>().colors = Source.colors;
        for (int i = 0; i < Mathf.Min(_mine.Length, _theirs.Length); i++)
            _mine[i].color = _theirs[i].color;
    }
}
