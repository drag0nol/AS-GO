using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DamageVignette : MaskableGraphic
{
    [SerializeField] private LifeSystem _life;
    [SerializeField, Min(.01f)] private float _fadeDuration = .35f;

    protected override void OnEnable()
    {
        base.OnEnable();
        canvasRenderer.SetAlpha(0f);
        if (Application.isPlaying && _life) _life.OnDamage += Flash;
    }

    protected override void OnDisable()
    {
        if (_life) _life.OnDamage -= Flash;
        base.OnDisable();
    }

    private void Flash(int before, int after)
    {
        if (after >= before || after <= 0) return;
        canvasRenderer.SetAlpha(1f);
        CrossFadeAlpha(0f, _fadeDuration, false);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        const int steps = 40;
        for (int row = 0; row <= steps; row++)
        {
            float v = (float)row / steps;
            float y = Mathf.Abs(2f * v - 1f);
            for (int col = 0; col <= steps; col++)
            {
                float u = (float)col / steps;
                float x = Mathf.Abs(2f * u - 1f);
                // Rounded contours leave the centre clear, even on wide screens.
                float edge = Mathf.Pow(x * x * x * x + y * y * y * y, .25f);
                Color tint = color;
                tint.a *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1.05f, edge));
                var uv = new Vector2(u, v);
                mesh.AddVert(Rect.NormalizedToPoint(rect, uv), tint, uv);

                if (row == 0 || col == 0) continue;
                int top = mesh.currentVertCount - 1;
                int bottom = top - steps - 1;
                mesh.AddTriangle(bottom - 1, top - 1, top);
                mesh.AddTriangle(bottom - 1, top, bottom);
            }
        }
    }
}
