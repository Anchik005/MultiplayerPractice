using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerNetwork))]
public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _gravity = -20f;

    private CharacterController _characterController;
    private PlayerNetwork _playerNetwork;
    private float _verticalVelocity;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _playerNetwork = GetComponent<PlayerNetwork>();
    }

    private void Update()
    {
        // Движение читает только локальный владелец игрока.
        if (!base.IsOwner)
            return;

        float horizontal = 0f;
        float vertical = 0f;

        // Используем KeyCode, чтобы не зависеть от настроек Input Manager.
        if (Input.GetKey(KeyCode.A))
            horizontal -= 1f;
        if (Input.GetKey(KeyCode.D))
            horizontal += 1f;
        if (Input.GetKey(KeyCode.W))
            vertical += 1f;
        if (Input.GetKey(KeyCode.S))
            vertical -= 1f;

        // Отправляем ввод на сервер.
        MoveServerRpc(horizontal, vertical);
    }

    [ServerRpc(RequireOwnership = false)]
    private void MoveServerRpc(float horizontal, float vertical, NetworkConnection sender = null)
    {
        // Защита: двигать этот объект может только его владелец.
        if (sender != base.Owner)
            return;

        // Мёртвый игрок не двигается.
        if (_playerNetwork != null && !_playerNetwork.IsAlive.Value)
        {
            _verticalVelocity = 0f;
            return;
        }

        Vector3 horizontalMove = new Vector3(horizontal, 0f, vertical);

        if (horizontalMove.sqrMagnitude > 1f)
            horizontalMove.Normalize();

        // Поворачиваем игрока в сторону движения.
        if (horizontalMove.sqrMagnitude > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(horizontalMove, Vector3.up);
            transform.rotation = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
        }

        // Простая гравитация.
        if (_characterController.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -1f;

        _verticalVelocity += _gravity * Time.deltaTime;

        Vector3 totalMove = horizontalMove * _speed;
        totalMove.y = _verticalVelocity;

        _characterController.Move(totalMove * Time.deltaTime);
    }
}