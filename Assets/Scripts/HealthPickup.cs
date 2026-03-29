using Unity.Netcode;
using UnityEngine;

public class HealthPickup : NetworkBehaviour
{
    [SerializeField] private int _healAmount = 40;

    private PickupManager _manager;
    private Vector3 _spawnPosition;

    public void Init(PickupManager manager)
    {
        _manager = manager;
        _spawnPosition = transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer)
            return;

        PlayerNetwork player = other.GetComponent<PlayerNetwork>();
        if (player == null)
            return;

        if (!player.IsAlive.Value)
            return;

        if (!player.Heal(_healAmount))
            return;

        _manager?.OnPickedUp(_spawnPosition);

        if (NetworkObject != null && NetworkObject.IsSpawned)
            NetworkObject.Despawn(destroy: true);
    }
}
