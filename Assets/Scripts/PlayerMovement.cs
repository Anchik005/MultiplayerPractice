using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerNetwork))]
public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _gravity = -20f;

    private CharacterController _characterController;
    private PlayerNetwork _playerNetwork;
    private Rigidbody _rigidbody;
    private float _verticalVelocity;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _playerNetwork = GetComponent<PlayerNetwork>();
        _rigidbody = GetComponent<Rigidbody>();

        // Player uses CharacterController for movement. Rigidbody physics should not tilt it.
        if (_rigidbody != null)
        {
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (_playerNetwork != null && !_playerNetwork.IsAlive.Value)
        {
            _verticalVelocity = 0f;
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 horizontalMove = new Vector3(horizontal, 0f, vertical);
        if (horizontalMove.sqrMagnitude > 1f)
            horizontalMove.Normalize();

        if (horizontalMove.sqrMagnitude > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(horizontalMove, Vector3.up);
            transform.rotation = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
        }

        if (_characterController.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -1f;

        _verticalVelocity += _gravity * Time.deltaTime;

        Vector3 totalMove = horizontalMove * _speed;
        totalMove.y = _verticalVelocity;

        _characterController.Move(totalMove * Time.deltaTime);
    }
}
