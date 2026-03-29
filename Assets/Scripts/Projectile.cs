using Unity.Netcode;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;
    [SerializeField] private float _lifeTime = 4f;

    private float _aliveTime;

    private void Update()
    {
        transform.Translate(Vector3.forward * (_speed * Time.deltaTime));

        if (!IsServer)
            return;

        _aliveTime += Time.deltaTime;
        if (_aliveTime >= _lifeTime && NetworkObject != null && NetworkObject.IsSpawned)
            NetworkObject.Despawn(destroy: true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer)
            return;

        PlayerNetwork targetPlayer = other.GetComponent<PlayerNetwork>();
        if (targetPlayer == null)
            return;

        if (targetPlayer.OwnerClientId == OwnerClientId)
            return;

        targetPlayer.ApplyDamage(_damage);

        if (NetworkObject != null && NetworkObject.IsSpawned)
            NetworkObject.Despawn(destroy: true);
    }
}
