using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class PickupManager : MonoBehaviour
{
    [SerializeField] private GameObject _healthPickupPrefab;
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private string _spawnPointTag = "PickupSpawnPoint";
    [SerializeField] private float _respawnDelay = 10f;
    private bool _spawnedInitialSet;

    private void Start()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkManager.Singleton.OnServerStarted += OnServerStarted;

        if (NetworkManager.Singleton.IsServer)
            TrySpawnInitialSet();
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
    }

    private void OnServerStarted()
    {
        TrySpawnInitialSet();
    }

    private void TrySpawnInitialSet()
    {
        if (_spawnedInitialSet)
            return;

        _spawnedInitialSet = true;
        SpawnAll();
    }

    private void SpawnAll()
    {
        if (_spawnPoints == null || _spawnPoints.Length == 0)
        {
            GameObject[] taggedPoints;
            try
            {
                taggedPoints = GameObject.FindGameObjectsWithTag(_spawnPointTag);
            }
            catch (UnityException)
            {
                Debug.LogWarning($"Tag '{_spawnPointTag}' is not defined. Add it in Tags and Layers.");
                return;
            }

            _spawnPoints = new Transform[taggedPoints.Length];
            for (int i = 0; i < taggedPoints.Length; i++)
                _spawnPoints[i] = taggedPoints[i].transform;
        }

        if (_spawnPoints == null || _spawnPoints.Length == 0)
            return;

        for (int i = 0; i < _spawnPoints.Length; i++)
        {
            Transform point = _spawnPoints[i];
            if (point == null)
                continue;

            SpawnPickup(point.position);
        }
    }

    public void OnPickedUp(Vector3 position)
    {
        StartCoroutine(RespawnAfterDelay(position));
    }

    private IEnumerator RespawnAfterDelay(Vector3 position)
    {
        yield return new WaitForSeconds(_respawnDelay);
        SpawnPickup(position);
    }

    private void SpawnPickup(Vector3 position)
    {
        if (_healthPickupPrefab == null)
            return;

        GameObject pickupObject = Instantiate(_healthPickupPrefab, position, Quaternion.identity);

        HealthPickup pickup = pickupObject.GetComponent<HealthPickup>();
        if (pickup != null)
            pickup.Init(this);

        NetworkObject networkObject = pickupObject.GetComponent<NetworkObject>();
        if (networkObject != null)
            networkObject.Spawn();
    }
}
