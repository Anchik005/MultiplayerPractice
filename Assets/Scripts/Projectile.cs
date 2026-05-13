using FishNet.Object;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 40;
    [SerializeField] private float _lifeTime = 4f;

    private float _aliveTime;

    private void Update()
    {
        transform.Translate(Vector3.forward * (_speed * Time.deltaTime));

        if (!base.IsServerInitialized)
            return;

        _aliveTime += Time.deltaTime;

        if (_aliveTime >= _lifeTime)
            ServerManager.Despawn(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!base.IsServerInitialized)
            return;

        PlayerNetwork targetPlayer = other.GetComponent<PlayerNetwork>();

        if (targetPlayer == null)
            return;

        if (targetPlayer.OwnerId == OwnerId)
            return;

        bool wasAlive = targetPlayer.IsAlive.Value;

        bool damaged = targetPlayer.ApplyDamage(_damage);

        if (damaged && wasAlive && targetPlayer.HP.Value <= 0)
        {
            PlayerNetwork shooter = Owner?.FirstObject?.GetComponent<PlayerNetwork>();

            if (shooter != null)
                shooter.AddScore(1);
        }

        ServerManager.Despawn(gameObject);
    }
}