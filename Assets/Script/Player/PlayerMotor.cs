using UnityEngine;
using Unity.Cinemachine;

public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private PlayerReferences _pRef;
    [SerializeField] private CinemachineCamera _fpsCamera;
    
    [Header("Settings")]
    [SerializeField] private float _moveSpeed;
    [SerializeField] private float _maxSpeed;

    [SerializeField] private float _sprintMultiplier;
    [SerializeField] private float _lookSpeed;
    [Space]
    [SerializeField] private float _FOV;
    [SerializeField] private float _FOVAdder;
    
    [SerializeField] private bool _isGoingUp;
    [SerializeField] private bool _isGoingDown;
    
    [SerializeField] private float _strafeMultiplier = 0.75f;
    [SerializeField] private float _backwardMultiplier = 0.5f;
    
    [SerializeField] private float _gamepadLookSpeed = 150f;
    bool _lookIsGamepad;
    
    public bool IsGoingUp { get => _isGoingUp; set => _isGoingUp = value; }
    public bool IsGoingDown { get => _isGoingDown; set => _isGoingDown = value; }
    public bool InputLocked { get; set; }
    
    
    float _cameraPitch;
    float _cameraYaw;
    bool _isSprinting;
    
    
    [Header("Debug")]
    [SerializeField] Vector3 _moveDirection;
    [SerializeField] Vector2 _lookDirection;


    void Awake()
    {
        _moveDirection = Vector3.zero;
        _isSprinting = false;
    }

    private void Start()
    {
        _pRef.PlayerInput.OnMove += HandleMove;
        _pRef.PlayerInput.OnLook += HandleLook;
        _pRef.PlayerInput.OnSprint += handleSprint;

        Vector3 view = _pRef.Rigidbody.rotation.eulerAngles;
        _cameraPitch = Mathf.DeltaAngle(0f, view.x);
        _cameraYaw = view.y;
    }

    void OnDestroy()
    {
        _pRef.PlayerInput.OnMove -= HandleMove;
        _pRef.PlayerInput.OnLook -= HandleLook;
        _pRef.PlayerInput.OnSprint -= handleSprint;
    }

    void FixedUpdate()
    {
        if (InputLocked)
        {
            _lookDirection = Vector2.zero;
            return;
        }

        Vector3 dir = _moveDirection;
        dir.x *= _strafeMultiplier;
        if (dir.z < 0f) dir.z *= _backwardMultiplier;

        if (dir != Vector3.zero)
        {
            Vector3 targetVel = _pRef.Rigidbody.rotation * dir * _maxSpeed * _sprintMultiplier;

            float targetSpeed = targetVel.magnitude;
            Vector3 targetDir = targetVel / targetSpeed;

            float currentSpeed = Vector3.Dot(_pRef.Rigidbody.linearVelocity, targetDir);

            if (currentSpeed < targetSpeed)
            {
                float add = Mathf.Min(_moveSpeed * Time.fixedDeltaTime, targetSpeed - currentSpeed);
                _pRef.Rigidbody.AddForce(targetDir * add, ForceMode.VelocityChange);
            }
        }
        
        
        if (_isGoingUp)
        {
            _pRef.Rigidbody.AddForce(Vector3.up * _moveSpeed, ForceMode.Acceleration);
        }
        if (_isGoingDown)
        {
            _pRef.Rigidbody.AddForce(Vector3.down * _moveSpeed, ForceMode.Acceleration);
        }
        
        Vector2 lookDelta;
        if (_lookIsGamepad)
        {
            lookDelta = _lookDirection * _gamepadLookSpeed * GameSettings.GamepadSensitivity * Time.fixedDeltaTime;
        }
        else
        {
            lookDelta = _lookDirection * 0.1f * _lookSpeed * GameSettings.MouseSensitivity;
            _lookDirection = Vector2.zero;
        }

        _cameraYaw = Mathf.Repeat(_cameraYaw + lookDelta.x, 360f);
        _cameraPitch = Mathf.Clamp(_cameraPitch - lookDelta.y, -90f, 90f);
        _pRef.Rigidbody.MoveRotation(Quaternion.Euler(_cameraPitch, _cameraYaw, 0f));

        float fov = _FOV + (_isSprinting ? _FOVAdder : 0f);
        if (_fpsCamera)
            _fpsCamera.Lens.FieldOfView = fov;
        else
            _pRef.Camera.fieldOfView = fov;
    }

    void handleSprint(bool sprint)
    {
        _isSprinting = sprint;

        if (sprint)
            _sprintMultiplier = 2f;
        else
            _sprintMultiplier = 1f;
    }
    

    void HandleMove(Vector2 ctx)
    {
        if (ctx == Vector2.zero)
            _moveDirection = Vector3.zero;
        else
            _moveDirection = new Vector3(ctx.x, 0, ctx.y);
    }

    void HandleLook(Vector2 ctx, bool isGamepad)
    {
        if (Time.timeScale == 0f && !isGamepad)
        {
            _lookDirection = Vector2.zero;
            return;
        }
        _lookIsGamepad = isGamepad;
        if (isGamepad)
            _lookDirection = ctx;
        else
            _lookDirection += ctx;
    }
}
