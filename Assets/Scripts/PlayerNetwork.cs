using System;
using System.Collections;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

public class PlayerNetwork : NetworkBehaviour
{
    public const int MaxHp = 100;

    public readonly SyncVar<string> Nickname = new SyncVar<string>("Player");
    public readonly SyncVar<int> HP = new SyncVar<int>(MaxHp);
    public readonly SyncVar<bool> IsAlive = new SyncVar<bool>(true);
    public readonly SyncVar<int> RespawnSecondsLeft = new SyncVar<int>(0);
    public readonly SyncVar<int> Score = new SyncVar<int>(0);

    public event Action<string> NicknameChanged;
    public event Action<int> HpChanged;
    public event Action<bool> AliveChanged;
    public event Action<int> RespawnSecondsChanged;
    public event Action<int> ScoreChanged;

    [SerializeField] private float _respawnDelay = 3f;
    [SerializeField] private string _respawnPointTag = "RespawnPoint";

    [Header("Visuals")]
    [SerializeField] private GameObject[] _visualRoots;

    private Coroutine _respawnRoutine;
    private Renderer[] _cachedRenderers;

    private void Awake()
    {
        _cachedRenderers = GetComponentsInChildren<Renderer>(true);

        Nickname.OnChange += OnNicknameChanged;
        HP.OnChange += OnHpChanged;
        IsAlive.OnChange += OnIsAliveChanged;
        RespawnSecondsLeft.OnChange += OnRespawnSecondsChanged;
        Score.OnChange += OnScoreChanged;
    }

    private void OnDestroy()
    {
        Nickname.OnChange -= OnNicknameChanged;
        HP.OnChange -= OnHpChanged;
        IsAlive.OnChange -= OnIsAliveChanged;
        RespawnSecondsLeft.OnChange -= OnRespawnSecondsChanged;
        Score.OnChange -= OnScoreChanged;
    }

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();

        if (base.IsServerInitialized)
        {
            RespawnSecondsLeft.Value = 0;

            if (HP.Value <= 0)
                HP.Value = MaxHp;

            IsAlive.Value = true;
        }

        RefreshVisuals(IsAlive.Value);

        NicknameChanged?.Invoke(Nickname.Value);
        HpChanged?.Invoke(HP.Value);
        AliveChanged?.Invoke(IsAlive.Value);
        RespawnSecondsChanged?.Invoke(RespawnSecondsLeft.Value);
        ScoreChanged?.Invoke(Score.Value);
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        if (base.Owner.IsLocalClient)
            SubmitNicknameServerRpc(ConnectionUI.PlayerNickname);
    }

    public override void OnStopNetwork()
    {
        base.OnStopNetwork();

        if (_respawnRoutine != null)
        {
            StopCoroutine(_respawnRoutine);
            _respawnRoutine = null;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void SubmitNicknameServerRpc(string nickname)
    {
        string safeValue = string.IsNullOrWhiteSpace(nickname)
            ? $"Player_{OwnerId}"
            : nickname.Trim();

        if (safeValue.Length > 32)
            safeValue = safeValue.Substring(0, 32);

        Nickname.Value = safeValue;
    }

    private void OnNicknameChanged(string oldValue, string newValue, bool asServer)
    {
        NicknameChanged?.Invoke(newValue);
    }

    private void OnHpChanged(int oldValue, int newValue, bool asServer)
    {
        HpChanged?.Invoke(newValue);

        if (!base.IsServerInitialized)
            return;

        if (newValue <= 0 && IsAlive.Value)
        {
            IsAlive.Value = false;

            if (_respawnRoutine != null)
                StopCoroutine(_respawnRoutine);

            _respawnRoutine = StartCoroutine(RespawnRoutine());
        }
    }

    private void OnIsAliveChanged(bool oldValue, bool newValue, bool asServer)
    {
        RefreshVisuals(newValue);
        AliveChanged?.Invoke(newValue);

        if (base.IsServerInitialized)
            SetVisualsObserversRpc(newValue);
    }

    private void OnRespawnSecondsChanged(int oldValue, int newValue, bool asServer)
    {
        RespawnSecondsChanged?.Invoke(newValue);
    }

    private void OnScoreChanged(int oldValue, int newValue, bool asServer)
    {
        ScoreChanged?.Invoke(newValue);
    }

    [ObserversRpc(BufferLast = true)]
    private void SetVisualsObserversRpc(bool visible)
    {
        RefreshVisuals(visible);
    }

    [ObserversRpc(BufferLast = true)]
    private void TeleportObserversRpc(Vector3 position, Quaternion rotation)
    {
        TeleportLocal(position, rotation);
    }

    private void TeleportLocal(Vector3 position, Quaternion rotation)
    {
        PlayerMovementPredicted predictedMovement = GetComponent<PlayerMovementPredicted>();

        if (predictedMovement != null)
        {
            predictedMovement.ForceTeleport(position, rotation);
            return;
        }

        CharacterController cc = GetComponent<CharacterController>();

        if (cc != null)
            cc.enabled = false;

        transform.position = position;
        transform.rotation = rotation;

        if (cc != null)
            cc.enabled = true;
    }

    private void TeleportToRandomRespawnPoint()
    {
        GameObject[] respawnPoints = null;

        try
        {
            respawnPoints = GameObject.FindGameObjectsWithTag(_respawnPointTag);
        }
        catch (UnityException)
        {
            Debug.LogWarning($"Tag '{_respawnPointTag}' is not defined. Add it in Tags and Layers.");
        }

        if (respawnPoints == null || respawnPoints.Length == 0)
            return;

        int randomIndex = UnityEngine.Random.Range(0, respawnPoints.Length);
        GameObject selectedPoint = respawnPoints[randomIndex];

        if (selectedPoint == null)
            return;

        Vector3 respawnPosition = selectedPoint.transform.position;
        Quaternion respawnRotation = selectedPoint.transform.rotation;

        TeleportLocal(respawnPosition, respawnRotation);
        TeleportObserversRpc(respawnPosition, respawnRotation);
    }

    private void RefreshVisuals(bool visible)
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
                    renderers[j].enabled = visible;
            }

            return;
        }

        if (_cachedRenderers == null)
            return;

        for (int i = 0; i < _cachedRenderers.Length; i++)
        {
            if (_cachedRenderers[i] != null)
                _cachedRenderers[i].enabled = visible;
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

        TeleportToRandomRespawnPoint();

        HP.Value = MaxHp;
        IsAlive.Value = true;
        RespawnSecondsLeft.Value = 0;

        RefreshVisuals(true);
        SetVisualsObserversRpc(true);

        _respawnRoutine = null;
    }

    public bool ApplyDamage(int amount)
    {
        if (!base.IsServerInitialized)
            return false;

        if (amount <= 0 || !IsAlive.Value)
            return false;

        HP.Value = Mathf.Max(0, HP.Value - amount);
        return true;
    }

    public bool Heal(int amount)
    {
        if (!base.IsServerInitialized)
            return false;

        if (amount <= 0 || !IsAlive.Value || HP.Value >= MaxHp)
            return false;

        HP.Value = Mathf.Min(MaxHp, HP.Value + amount);
        return true;
    }

    public void AddScore(int amount)
    {
        if (!base.IsServerInitialized)
            return;

        Score.Value += amount;
    }

    public void ResetForNewRound()
    {
        if (!base.IsServerInitialized)
            return;

        if (_respawnRoutine != null)
        {
            StopCoroutine(_respawnRoutine);
            _respawnRoutine = null;
        }

        TeleportToRandomRespawnPoint();

        HP.Value = MaxHp;
        IsAlive.Value = true;
        RespawnSecondsLeft.Value = 0;
        Score.Value = 0;

        RefreshVisuals(true);
        SetVisualsObserversRpc(true);
    }
}