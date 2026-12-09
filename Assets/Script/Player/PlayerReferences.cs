using UnityEngine;

public class PlayerReferences : MonoBehaviour
{
    [SerializeField] private PlayerInput _playerInput;

    [SerializeField] private GameObject _playerRoot;
    
    [SerializeField] private Camera _camera;

    [SerializeField] private Rigidbody _rigidbody;
    
    
    public PlayerInput PlayerInput => _playerInput;
    public GameObject PlayerRoot => _playerRoot;
    
    public Camera Camera => _camera;

    public Rigidbody Rigidbody => _rigidbody;
}
