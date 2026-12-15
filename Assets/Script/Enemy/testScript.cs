using UnityEngine;

public class testScript : MonoBehaviour
{

    [SerializeField] private WeaponBrain _weaponBrain;


    private void Awake()
    {
        // if (_weaponBrain)
            // _weaponBrain.LeftWeaponTrigger += Print;
    }

    private void OnDestroy()
    {
        if (_weaponBrain)
            _weaponBrain.LeftWeaponTrigger -= Print;
    }

    void Print()
    {
        Debug.Log("Triggered");
    }

    private void OnEnable()
    {
        if (_weaponBrain)
            _weaponBrain.LeftWeaponTrigger += Print;
    }

    private void OnDisable()
    {
        if (_weaponBrain)
            _weaponBrain.LeftWeaponTrigger -= Print;
    }
}
