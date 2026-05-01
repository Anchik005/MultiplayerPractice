using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

[RequireComponent(typeof(PlayerNetwork))]
public class PlayerCombat : NetworkBehaviour
{
    [Header("Shooting")]
    [SerializeField] private GameObject _projectilePrefab;
    [SerializeField] private Transform _firePoint;
    [SerializeField] private float _shotCooldown = 0.4f;
    [SerializeField] private int _maxAmmo = 10;

    public readonly SyncVar<int> Ammo = new SyncVar<int>(0);

    public event Action<int> AmmoChanged;

    private PlayerNetwork _playerNetwork;
    private float _lastShotServerTime = -999f;

    private void Awake()
    {
        _playerNetwork = GetComponent<PlayerNetwork>();
        Ammo.OnChange += OnAmmoSyncChanged;
    }

    private void OnDestroy()
    {
        Ammo.OnChange -= OnAmmoSyncChanged;
    }

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();

        if (base.IsServerInitialized)
            Ammo.Value = _maxAmmo;

        if (_playerNetwork != null)
            _playerNetwork.AliveChanged += OnAliveChanged;

        AmmoChanged?.Invoke(Ammo.Value);
    }

    public override void OnStopNetwork()
    {
        base.OnStopNetwork();

        if (_playerNetwork != null)
            _playerNetwork.AliveChanged -= OnAliveChanged;
    }

    private void Update()
    {
        if (!base.IsOwner)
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

    private void OnAmmoSyncChanged(int oldValue, int newValue, bool asServer)
    {
        AmmoChanged?.Invoke(newValue);
    }

    private void OnAliveChanged(bool alive)
    {
        if (!base.IsServerInitialized)
            return;

        if (alive)
            Ammo.Value = _maxAmmo;
    }

    [ServerRpc]
    private void ShootServerRpc(Vector3 position, Vector3 direction)
    {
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

        Vector3 safeDir = direction.sqrMagnitude > 0.0001f
            ? direction.normalized
            : transform.forward;

        Vector3 spawnPosition = position + safeDir * 1.2f;

        GameObject projectileObject = Instantiate(
            _projectilePrefab,
            spawnPosition,
            Quaternion.LookRotation(safeDir)
        );

        ServerManager.Spawn(projectileObject, Owner);
    }
}