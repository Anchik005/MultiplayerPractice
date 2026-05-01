using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerNetwork))]
public class PlayerMovementPredicted : NetworkBehaviour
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

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();

        if (base.TimeManager != null)
        {
            base.TimeManager.OnTick += OnTick;
            base.TimeManager.OnPostTick += OnPostTick;
        }
    }

    public override void OnStopNetwork()
    {
        base.OnStopNetwork();

        if (base.TimeManager != null)
        {
            base.TimeManager.OnTick -= OnTick;
            base.TimeManager.OnPostTick -= OnPostTick;
        }
    }

    private void OnTick()
    {
        MoveData moveData = default;

        // Ввод собирает только владелец объекта.
        if (base.IsOwner)
        {
            moveData = new MoveData
            {
                Horizontal = GetHorizontalInput(),
                Vertical = GetVerticalInput()
            };
        }

        // Этот вызов нужен и на клиенте, и на сервере:
        // владелец предсказывает движение, сервер получает и проверяет,
        // наблюдатели получают итоговое состояние.
        Move(moveData);
    }

    private void OnPostTick()
    {
        // Reconcile нужно создавать после симуляции тика,
        // чтобы сервер отправлял клиенту уже итоговую позицию.
        if (base.IsServerInitialized)
            CreateReconcile();
    }

    public override void CreateReconcile()
    {
        ReconcileData reconcileData = new ReconcileData
        {
            Position = transform.position,
            Rotation = transform.rotation,
            VerticalVelocity = _verticalVelocity
        };

        Reconcile(reconcileData);
    }

    [Replicate]
    private void Move(
        MoveData moveData,
        ReplicateState state = ReplicateState.Invalid,
        Channel channel = Channel.Unreliable)
    {
        // Жив ли игрок — проверяем не через входные данные,
        // а через сетевое состояние PlayerNetwork.
        if (_playerNetwork != null && !_playerNetwork.IsAlive.Value)
        {
            _verticalVelocity = 0f;
            return;
        }

        float tickDelta = (float)base.TimeManager.TickDelta;

        Vector3 horizontalMove = new Vector3(moveData.Horizontal, 0f, moveData.Vertical);

        if (horizontalMove.sqrMagnitude > 1f)
            horizontalMove.Normalize();

        if (horizontalMove.sqrMagnitude > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(horizontalMove, Vector3.up);
            transform.rotation = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
        }

        if (_characterController.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -1f;

        _verticalVelocity += _gravity * tickDelta;

        Vector3 totalMove = horizontalMove * _speed;
        totalMove.y = _verticalVelocity;

        _characterController.Move(totalMove * tickDelta);
    }

    [Reconcile]
    private void Reconcile(
        ReconcileData reconcileData,
        Channel channel = Channel.Unreliable)
    {
        bool wasEnabled = _characterController.enabled;

        if (wasEnabled)
            _characterController.enabled = false;

        transform.position = reconcileData.Position;
        transform.rotation = reconcileData.Rotation;
        _verticalVelocity = reconcileData.VerticalVelocity;

        if (wasEnabled)
            _characterController.enabled = true;
    }

    private float GetHorizontalInput()
    {
        float value = 0f;

        if (Input.GetKey(KeyCode.A))
            value -= 1f;

        if (Input.GetKey(KeyCode.D))
            value += 1f;

        return value;
    }

    private float GetVerticalInput()
    {
        float value = 0f;

        if (Input.GetKey(KeyCode.W))
            value += 1f;

        if (Input.GetKey(KeyCode.S))
            value -= 1f;

        return value;
    }
}

public struct MoveData : IReplicateData
{
    public float Horizontal;
    public float Vertical;

    private uint _tick;

    public void Dispose() { }

    public uint GetTick()
    {
        return _tick;
    }

    public void SetTick(uint value)
    {
        _tick = value;
    }
}

public struct ReconcileData : IReconcileData
{
    public Vector3 Position;
    public Quaternion Rotation;
    public float VerticalVelocity;

    private uint _tick;

    public void Dispose() { }

    public uint GetTick()
    {
        return _tick;
    }

    public void SetTick(uint value)
    {
        _tick = value;
    }
}