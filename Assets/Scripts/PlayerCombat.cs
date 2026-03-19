using Unity.Netcode;
using UnityEngine;

public class PlayerCombat : NetworkBehaviour
{
    [SerializeField] private PlayerNetwork _playerNetwork;
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _attackRadius = 3f;
    [SerializeField] private float _attackCooldown = 0.5f;

    private float _lastAttackTime;

    private void Awake()
    {
        if (_playerNetwork == null)
            _playerNetwork = GetComponent<PlayerNetwork>();
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (Input.GetKeyDown(KeyCode.F) && Time.time >= _lastAttackTime + _attackCooldown)
        {
            TryAttackNearestTarget();
            _lastAttackTime = Time.time;
        }
    }

    private void TryAttackNearestTarget()
    {
        PlayerNetwork[] allPlayers = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);

        PlayerNetwork bestTarget = null;
        float bestDistance = float.MaxValue;

        foreach (PlayerNetwork player in allPlayers)
        {
            if (player == null)
                continue;

            if (player.NetworkObjectId == NetworkObjectId)
                continue;

            float distance = Vector3.Distance(transform.position, player.transform.position);

            if (distance <= _attackRadius && distance < bestDistance)
            {
                bestDistance = distance;
                bestTarget = player;
            }
        }

        if (bestTarget != null)
        {
            Debug.Log($"[Combat] Target found: {bestTarget.name}, distance={bestDistance}");
            DealDamageServerRpc(bestTarget.NetworkObjectId, _damage);
        }
        else
        {
            Debug.Log("[Combat] No target in attack radius");
        }
    }

    [ServerRpc]
    private void DealDamageServerRpc(ulong targetObjectId, int damage)
    {
        if (damage <= 0)
            return;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetObjectId, out NetworkObject targetObject))
            return;

        PlayerNetwork targetPlayer = targetObject.GetComponent<PlayerNetwork>();
        if (targetPlayer == null)
            return;

        if (targetPlayer.NetworkObjectId == NetworkObjectId)
            return;

        int nextHp = Mathf.Max(0, targetPlayer.HP.Value - damage);
        targetPlayer.HP.Value = nextHp;

        Debug.Log($"[Combat][Server] Damage applied. New HP: {nextHp}");
    }
}