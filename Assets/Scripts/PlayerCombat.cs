using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerNetwork))]
public class PlayerCombat : NetworkBehaviour
{
    [Header("Shooting")]
    [SerializeField] private GameObject _projectilePrefab;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private float _shotCooldown = 0.4f;
    [SerializeField] private int _maxAmmo = 10;

    public NetworkVariable<int> Ammo = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private PlayerNetwork _playerNetwork;
    private float _lastShotServerTime = -999f;

    private void Awake()
    {
        _playerNetwork = GetComponent<PlayerNetwork>();
    }

    public override void OnNetworkSpawn()
    {
        _playerNetwork.IsAlive.OnValueChanged += OnIsAliveChanged;

        if (IsServer)
            Ammo.Value = _maxAmmo;
    }

    public override void OnNetworkDespawn()
    {
        _playerNetwork.IsAlive.OnValueChanged -= OnIsAliveChanged;
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (_playerNetwork != null && !_playerNetwork.IsAlive.Value)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (_firePoint == null)
                return;

            ShootServerRpc(_firePoint.position, _firePoint.forward);
        }
    }

    private void OnIsAliveChanged(bool previous, bool next)
    {
        if (!IsServer)
            return;

        if (!previous && next)
            Ammo.Value = _maxAmmo;
    }

    [ServerRpc]
    private void ShootServerRpc(Vector3 position, Vector3 direction, ServerRpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        if (_playerNetwork == null || !_playerNetwork.IsAlive.Value)
            return;

        if (_projectilePrefab == null)
            return;

        if (Ammo.Value <= 0)
            return;

        if (Time.time < _lastShotServerTime + _shotCooldown)
            return;

        _lastShotServerTime = Time.time;
        Ammo.Value--;

        Vector3 safeDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        Vector3 spawnPosition = position + safeDir * 1.2f;

        GameObject projectileObject = Instantiate(
            _projectilePrefab,
            spawnPosition,
            Quaternion.LookRotation(safeDir)
        );

        NetworkObject projectileNetworkObject = projectileObject.GetComponent<NetworkObject>();
        if (projectileNetworkObject == null)
        {
            Destroy(projectileObject);
            return;
        }

        projectileNetworkObject.SpawnWithOwnership(OwnerClientId);
    }
}
