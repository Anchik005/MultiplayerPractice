using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _runSpeed = 8f;
    [SerializeField] private float _jumpForce = 7f;
    [SerializeField] private float _gravity = -20f;

    [Header("Mouse Settings")]
    [SerializeField] private float _mouseSensitivity = 2f;
    [SerializeField] private float _smoothTime = 0.1f;
    [SerializeField] private bool _invertY = false;

    [Header("Camera Settings")]
    [SerializeField] private float _cameraDistance = 5f;
    [SerializeField] private float _cameraHeight = 2f;
    [SerializeField] private LayerMask _cameraCollisionMask = ~0;

    private Rigidbody _rb;
    private CapsuleCollider _capsuleCollider;
    private Camera _playerCamera;
    private Transform _cameraTransform;

    private float _xRotation;
    private float _yRotation;
    private Vector2 _currentMouseDelta;
    private Vector2 _targetMouseDelta;
    private Vector2 _smoothVelocity;

    private bool _isGrounded;
    private float _verticalVelocity;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _capsuleCollider = GetComponent<CapsuleCollider>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
            return;

        SetupPhysics();
        CreateCamera();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void SetupPhysics()
    {
        _rb.freezeRotation = true;
        _rb.mass = 1f;
        _rb.linearDamping = 0f;
        _rb.angularDamping = 0f;
        _rb.useGravity = false;

        _capsuleCollider.height = 2f;
        _capsuleCollider.radius = 0.5f;
        _capsuleCollider.center = new Vector3(0f, 1f, 0f);
    }

    private void CreateCamera()
    {
        GameObject cameraObj = new GameObject($"PlayerCamera_{OwnerClientId}");
        _playerCamera = cameraObj.AddComponent<Camera>();
        _cameraTransform = _playerCamera.transform;
        cameraObj.AddComponent<AudioListener>();
        cameraObj.tag = "MainCamera";

        Camera oldMainCamera = Camera.main;

        if (oldMainCamera != null && oldMainCamera != _playerCamera)
        {
            _playerCamera.fieldOfView = oldMainCamera.fieldOfView;
            _playerCamera.nearClipPlane = oldMainCamera.nearClipPlane;
            _playerCamera.farClipPlane = oldMainCamera.farClipPlane;
            _playerCamera.clearFlags = oldMainCamera.clearFlags;
            _playerCamera.backgroundColor = oldMainCamera.backgroundColor;

            oldMainCamera.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        HandleMouseLook();
        HandleCursor();
        HandleJump();
    }

    private void FixedUpdate()
    {
        if (!IsOwner)
            return;

        HandleMovement();
        HandleGravity();
    }

    private void LateUpdate()
    {
        if (!IsOwner || _cameraTransform == null)
            return;

        UpdateCameraPosition();
    }

    private void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity * (_invertY ? 1f : -1f);

        _targetMouseDelta = new Vector2(mouseX, mouseY);
        _currentMouseDelta = Vector2.SmoothDamp(
            _currentMouseDelta,
            _targetMouseDelta,
            ref _smoothVelocity,
            _smoothTime);

        _yRotation += _currentMouseDelta.x;
        transform.rotation = Quaternion.Euler(0f, _yRotation, 0f);

        _xRotation += _currentMouseDelta.y;
        _xRotation = Mathf.Clamp(_xRotation, -80f, 80f);
    }

    private void HandleMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 move = transform.right * horizontal + transform.forward * vertical;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        float speed = Input.GetKey(KeyCode.LeftShift) ? _runSpeed : _walkSpeed;

        Vector3 velocity = move * speed;
        velocity.y = _rb.linearVelocity.y;
        _rb.linearVelocity = velocity;
    }

    private void HandleGravity()
    {
        CheckGrounded();

        if (_isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;
        else
            _verticalVelocity += _gravity * Time.fixedDeltaTime;

        Vector3 velocity = _rb.linearVelocity;
        velocity.y = _verticalVelocity;
        _rb.linearVelocity = velocity;
    }

    private void CheckGrounded()
    {
        float rayLength = 1.15f;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        _isGrounded = Physics.Raycast(rayOrigin, Vector3.down, rayLength);
    }

    private void HandleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
        {
            _verticalVelocity = _jumpForce;

            Vector3 velocity = _rb.linearVelocity;
            velocity.y = _verticalVelocity;
            _rb.linearVelocity = velocity;
        }
    }

    private void HandleCursor()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void UpdateCameraPosition()
    {
        Quaternion cameraRotation = Quaternion.Euler(_xRotation, _yRotation, 0f);

        Vector3 focusPoint = transform.position + Vector3.up * 1.5f;
        Vector3 desiredPosition =
            transform.position
            - cameraRotation * Vector3.forward * _cameraDistance
            + Vector3.up * _cameraHeight;

        if (Physics.Linecast(focusPoint, desiredPosition, out RaycastHit hit, _cameraCollisionMask))
            desiredPosition = hit.point;

        _cameraTransform.position = desiredPosition;
        _cameraTransform.LookAt(focusPoint);
    }

    private void OnDestroy()
    {
        if (_playerCamera != null)
            Destroy(_playerCamera.gameObject);

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}