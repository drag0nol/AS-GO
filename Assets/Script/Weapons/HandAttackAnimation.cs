using UnityEngine;

[DisallowMultipleComponent]
public sealed class HandAttackAnimation : MonoBehaviour
{
    private enum Attack { Shot, Slash }

    [SerializeField] private WeaponBrain _weaponBrain;
    [SerializeField] private Animator _characterAnimator;
    [SerializeField] private HandLogic _slash;
    [SerializeField] private Attack _left = Attack.Slash;
    [SerializeField] private Attack _right = Attack.Slash;

    private void OnEnable()
    {
        SetPose("Bras gauche", "G", _left);
        SetPose("Bras droit", "D", _right);
        _weaponBrain.LeftWeaponTrigger += PlayLeft;
        _weaponBrain.RightWeaponTrigger += PlayRight;
    }

    private void OnDisable()
    {
        _weaponBrain.LeftWeaponTrigger -= PlayLeft;
        _weaponBrain.RightWeaponTrigger -= PlayRight;
        if (!_characterAnimator || !_characterAnimator.isActiveAndEnabled) return;

        // Akimbo uses the shot poses and supplies its own animation triggers.
        SetPose("Bras gauche", "G", Attack.Shot);
        SetPose("Bras droit", "D", Attack.Shot);
    }

    private void SetPose(string layer, string side, Attack attack)
    {
        _characterAnimator.ResetTrigger("shoot_" + side);
        _characterAnimator.ResetTrigger("slash_" + side);
        _characterAnimator.Play(layer + ".Pose " + attack, _characterAnimator.GetLayerIndex(layer), 0f);
    }

    private void PlayLeft()
    {
        if (Time.timeScale <= 0f) return;
        _characterAnimator.SetTrigger(_left == Attack.Slash ? "slash_G" : "shoot_G");
        if (_left == Attack.Slash && _slash) _slash.SlashLeft();
    }

    private void PlayRight()
    {
        if (Time.timeScale <= 0f) return;
        _characterAnimator.SetTrigger(_right == Attack.Slash ? "slash_D" : "shoot_D");
        if (_right == Attack.Slash && _slash) _slash.SlashRight();
    }
}
