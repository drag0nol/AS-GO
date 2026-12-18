using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private PlayerReferences _pRef;
    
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
    
    
    float _cameraPitch;
    float _cameraYawOffset;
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

        _pRef.LifeSystem.OnDeath += HandleDeath;
        
        _cameraPitch = Mathf.DeltaAngle(0f, _pRef.Camera.transform.eulerAngles.x);
        _cameraYawOffset = Mathf.DeltaAngle(
            _pRef.PlayerRoot.transform.eulerAngles.y,
            _pRef.Camera.transform.eulerAngles.y
        );
    }

    private void HandleDeath()
    {
        SceneManager.LoadScene("MenuGameOver"); // Game Over
    }

    void OnDestroy()
    {
        _pRef.PlayerInput.OnMove -= HandleMove;
        _pRef.PlayerInput.OnLook -= HandleLook;
        _pRef.PlayerInput.OnSprint -= handleSprint;
    }

    void FixedUpdate()
    {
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
            // Debug.Log("Going Up");
        }
        if (_isGoingDown)
        {
            _pRef.Rigidbody.AddForce(Vector3.down * _moveSpeed, ForceMode.Acceleration);
            // Debug.Log("Going Down");
        }
        
        Vector2 lookDelta;
        if (_lookIsGamepad)
        {
            lookDelta = _lookDirection * _gamepadLookSpeed * Time.fixedDeltaTime;
        }
        else
        {
            lookDelta = _lookDirection * 0.1f * _lookSpeed;
            _lookDirection = Vector2.zero;
        }

        _pRef.PlayerRoot.transform.Rotate(Vector3.up, lookDelta.x, Space.World);

        _cameraPitch = Mathf.Clamp(_cameraPitch - lookDelta.y, -90f, 90f);
        
        _pRef.transform.rotation = Quaternion.Euler(
            _cameraPitch,
            _pRef.PlayerRoot.transform.eulerAngles.y + _cameraYawOffset,
            0f
        );
        
        
        // change FOV if sprinting
        if (_isSprinting)
        {
            _pRef.Camera.fieldOfView = _FOV + _FOVAdder;
        }
        else
        {
            _pRef.Camera.fieldOfView = _FOV;
        }
        
        
        Debug.DrawRay(transform.position, Vector3.down * 1.1f, Color.red);  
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
        _lookIsGamepad = isGamepad;
        if (isGamepad)
            _lookDirection = ctx;
        else
            _lookDirection += ctx;
    }
}
