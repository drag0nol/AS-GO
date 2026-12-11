using UnityEngine;

public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private PlayerReferences _pRef;
    
    [Header("Settings")]
    [SerializeField] private float _moveSpeed;

    [SerializeField] private float _sprintMultiplier;
    [SerializeField] private float _lookSpeed;
    [Space]
    [SerializeField] private float _FOV;
    [SerializeField] private float _FOVAdder;
    
    [Header("Jump Settings")]
    [SerializeField] private float _jumpHeight;
    [SerializeField] private float _jumpTime;
    [SerializeField] private bool _isJumping;
    
    
    float _cameraPitch;
    float _cameraYawOffset;
    bool _isSprinting;
    
    
    [Header("Debug")]
    [SerializeField] Vector3 _moveDirection;
    [SerializeField] Vector2 _lookDirection;


    void Awake()
    {
        _moveDirection = Vector3.zero;
        _sprintMultiplier = 1f;
        _isSprinting = false;
    }

    private void Start()
    {
        _pRef.PlayerInput.OnMove += HandleMove;
        _pRef.PlayerInput.OnLook += HandleLook;
        _pRef.PlayerInput.OnJump += HandleJump;
        _pRef.PlayerInput.OnSprint += handleSprint;
        
        _cameraPitch = Mathf.DeltaAngle(0f, _pRef.Camera.transform.eulerAngles.x);
        _cameraYawOffset = Mathf.DeltaAngle(
            _pRef.PlayerRoot.transform.eulerAngles.y,
            _pRef.Camera.transform.eulerAngles.y
        );
    }

    void OnDestroy()
    {
        _pRef.PlayerInput.OnMove -= HandleMove;
        _pRef.PlayerInput.OnLook -= HandleLook;
        _pRef.PlayerInput.OnJump -= HandleJump;
        _pRef.PlayerInput.OnSprint -= handleSprint;
    }

    void Update()
    {
        // movement
        _pRef.PlayerRoot.transform.Translate(_moveDirection * (_moveSpeed * _sprintMultiplier * Time.deltaTime));
        
        Vector2 lookDelta = _lookDirection;
        _lookDirection = Vector2.zero;

         _pRef.PlayerRoot.transform.Rotate(
             Vector3.up,
             lookDelta.x * 0.1f * _lookSpeed,
             Space.World
         );

        _cameraPitch = Mathf.Clamp(
            _cameraPitch - lookDelta.y * 0.1f * _lookSpeed,
            -59f,
            59f
        );
        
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
            _sprintMultiplier = 1.5f;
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

    void HandleLook(Vector2 ctx)
    {
        _lookDirection = ctx;
    }

    void HandleJump()
    {
        if (_isJumping) return;
        
        _isJumping = true;
        
        JumpLoop();
    }

    async void JumpLoop()
    {
        // float initYAxis = _pRef.PlayerRoot.transform.position.y;
        //
        // float targetYAxis = _pRef.PlayerRoot.transform.position.y + _jumpHeight;
        //
        // float step = _jumpHeight / _jumpTime;
        //
        // Debug.Log($"{initYAxis}: {targetYAxis}: {step}");
        //
        // // init pos -> target
        // while (_pRef.PlayerRoot.transform.position.y < targetYAxis)
        // {
        //     _pRef.PlayerRoot.transform.position += Vector3.up * step * _jumpHeight * Time.deltaTime;
        //     await Awaitable.NextFrameAsync();
        // }
        //
        // while (!Physics.Raycast(transform.position, Vector3.down, 1.1f))
        // {
        //     _pRef.PlayerRoot.transform.position -= Vector3.up * step * Time.deltaTime;
        //     await Awaitable.NextFrameAsync();
        // }

        await Awaitable.NextFrameAsync();
        
        _isJumping = false;
    }
}
