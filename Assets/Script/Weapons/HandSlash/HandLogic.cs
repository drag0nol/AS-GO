using UnityEngine;

[DisallowMultipleComponent]
public sealed class HandLogic : MonoBehaviour
{
    [SerializeField] private GameObject _slashPrefab;
    [SerializeField] private Transform _leftHand, _rightHand;
    [SerializeField, Min(0.01f)] private float _activeSeconds = 0.3f;

    private GameObject _leftSlash, _rightSlash;

    public void SlashLeft() => Swing(_leftHand, ref _leftSlash);
    public void SlashRight() => Swing(_rightHand, ref _rightSlash);

    private void Swing(Transform hand, ref GameObject current)
    {
        Clear(ref current);
        current = Instantiate(_slashPrefab, hand, false);
        // Follow the animated hand through the swing, including when both hands move.
        if (current.TryGetComponent(out Rigidbody body))
            body.isKinematic = true;
        Destroy(current, _activeSeconds);
    }

    private void OnDisable()
    {
        Clear(ref _leftSlash);
        Clear(ref _rightSlash);
    }

    private static void Clear(ref GameObject slash)
    {
        if (!slash) return;
        slash.SetActive(false);
        Destroy(slash);
        slash = null;
    }
}
