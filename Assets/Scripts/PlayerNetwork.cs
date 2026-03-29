using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerNetwork : NetworkBehaviour
{
    private const int MaxHp = 100;

    public NetworkVariable<FixedString32Bytes> Nickname = new(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public NetworkVariable<int> HP = new(
        MaxHp,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public NetworkVariable<bool> IsAlive = new(
        true,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public NetworkVariable<int> RespawnSecondsLeft = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    [SerializeField] private float _respawnDelay = 3f;
    [SerializeField] private string _respawnPointTag = "RespawnPoint";

    [Header("Visuals")]
    [SerializeField] private GameObject[] _visualRoots;

    private Coroutine _respawnRoutine;
    private Renderer[] _cachedRenderers;

    private void Awake()
    {
        _cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public override void OnNetworkSpawn()
    {
        HP.OnValueChanged += OnHpChanged;
        IsAlive.OnValueChanged += OnIsAliveChanged;

        if (IsOwner)
        {
            SubmitNicknameServerRpc(ConnectionUI.PlayerNickname);
        }

        if (IsServer)
            RespawnSecondsLeft.Value = 0;

        OnNicknameChanged(default, Nickname.Value);
        OnIsAliveChanged(!IsAlive.Value, IsAlive.Value);
    }

    public override void OnNetworkDespawn()
    {
        HP.OnValueChanged -= OnHpChanged;
        IsAlive.OnValueChanged -= OnIsAliveChanged;

        if (_respawnRoutine != null)
        {
            StopCoroutine(_respawnRoutine);
            _respawnRoutine = null;
        }
    }

    [ServerRpc]
    private void SubmitNicknameServerRpc(string nickname)
    {
        string safeValue = string.IsNullOrWhiteSpace(nickname)
            ? $"Player_{OwnerClientId}"
            : nickname.Trim();

        if (safeValue.Length > 32)
            safeValue = safeValue.Substring(0, 32);

        Nickname.Value = safeValue;
    }

    private void OnNicknameChanged(FixedString32Bytes previous, FixedString32Bytes next)
    {
        // Reserved for future server-side nickname reactions.
    }

    private void OnHpChanged(int previous, int next)
    {
        if (!IsServer)
            return;

        if (next <= 0 && IsAlive.Value)
        {
            IsAlive.Value = false;

            if (_respawnRoutine != null)
                StopCoroutine(_respawnRoutine);

            _respawnRoutine = StartCoroutine(RespawnRoutine());
        }
    }

    private void OnIsAliveChanged(bool previous, bool next)
    {
        if (_visualRoots != null && _visualRoots.Length > 0)
        {
            for (int i = 0; i < _visualRoots.Length; i++)
            {
                GameObject root = _visualRoots[i];
                if (root == null)
                    continue;

                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < renderers.Length; j++)
                    renderers[j].enabled = next;
            }

            return;
        }

        if (_cachedRenderers == null)
            return;

        for (int i = 0; i < _cachedRenderers.Length; i++)
        {
            if (_cachedRenderers[i] != null)
                _cachedRenderers[i].enabled = next;
        }
    }

    private IEnumerator RespawnRoutine()
    {
        float remainingTime = _respawnDelay;

        while (remainingTime > 0f)
        {
            RespawnSecondsLeft.Value = Mathf.CeilToInt(remainingTime);
            float waitTime = Mathf.Min(1f, remainingTime);
            yield return new WaitForSeconds(waitTime);
            remainingTime -= waitTime;
        }

        GameObject[] respawnPoints;
        try
        {
            respawnPoints = GameObject.FindGameObjectsWithTag(_respawnPointTag);
        }
        catch (UnityException)
        {
            respawnPoints = null;
            Debug.LogWarning($"Tag '{_respawnPointTag}' is not defined. Add it in Tags and Layers.");
        }

        if (respawnPoints != null && respawnPoints.Length > 0)
        {
            int randomIndex = Random.Range(0, respawnPoints.Length);
            GameObject selectedPoint = respawnPoints[randomIndex];

            if (selectedPoint != null)
                transform.position = selectedPoint.transform.position;
        }

        HP.Value = MaxHp;
        IsAlive.Value = true;
        RespawnSecondsLeft.Value = 0;
        _respawnRoutine = null;
    }

    public bool ApplyDamage(int amount)
    {
        if (!IsServer)
            return false;

        if (amount <= 0 || !IsAlive.Value)
            return false;

        HP.Value = Mathf.Max(0, HP.Value - amount);
        return true;
    }

    public bool Heal(int amount)
    {
        if (!IsServer)
            return false;

        if (amount <= 0 || !IsAlive.Value || HP.Value >= MaxHp)
            return false;

        HP.Value = Mathf.Min(MaxHp, HP.Value + amount);
        return true;
    }
}
