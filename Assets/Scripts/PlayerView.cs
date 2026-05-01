using FishNet.Object;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerView : NetworkBehaviour
{
    [SerializeField] private PlayerNetwork _playerNetwork;
    [SerializeField] private PlayerCombat _playerCombat;

    [SerializeField] private TMP_Text _nicknameText;
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private TMP_Text _ammoText;
    [SerializeField] private TMP_Text _stateText;
    [SerializeField] private Image _hpBar;

    [SerializeField] private int _maxHp = 100;

    private void Awake()
    {
        if (_playerNetwork == null)
            _playerNetwork = GetComponent<PlayerNetwork>();

        if (_playerCombat == null)
            _playerCombat = GetComponent<PlayerCombat>();
    }

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();

        if (_playerNetwork == null)
        {
            Debug.LogError($"PlayerNetwork not found on object {gameObject.name}");
            return;
        }

        _playerNetwork.NicknameChanged += OnNicknameChanged;
        _playerNetwork.HpChanged += OnHpChanged;
        _playerNetwork.AliveChanged += OnAliveChanged;
        _playerNetwork.RespawnSecondsChanged += OnRespawnSecondsChanged;

        if (_playerCombat != null)
            _playerCombat.AmmoChanged += OnAmmoChanged;

        OnNicknameChanged(_playerNetwork.Nickname.Value);
        OnHpChanged(_playerNetwork.HP.Value);
        OnAliveChanged(_playerNetwork.IsAlive.Value);
        OnRespawnSecondsChanged(_playerNetwork.RespawnSecondsLeft.Value);

        if (_playerCombat != null)
            OnAmmoChanged(_playerCombat.Ammo.Value);
    }

    public override void OnStopNetwork()
    {
        base.OnStopNetwork();

        if (_playerNetwork != null)
        {
            _playerNetwork.NicknameChanged -= OnNicknameChanged;
            _playerNetwork.HpChanged -= OnHpChanged;
            _playerNetwork.AliveChanged -= OnAliveChanged;
            _playerNetwork.RespawnSecondsChanged -= OnRespawnSecondsChanged;
        }

        if (_playerCombat != null)
            _playerCombat.AmmoChanged -= OnAmmoChanged;
    }

    private void OnNicknameChanged(string value)
    {
        if (_nicknameText != null)
            _nicknameText.text = value;
    }

    private void OnHpChanged(int value)
    {
        if (_hpText != null)
            _hpText.text = $"HP: {value}/{_maxHp}";

        if (_hpBar != null)
        {
            float fillAmount = Mathf.Clamp01((float)value / _maxHp);
            _hpBar.fillAmount = fillAmount;

            if (fillAmount > 0.6f)
                _hpBar.color = Color.green;
            else if (fillAmount > 0.3f)
                _hpBar.color = Color.yellow;
            else
                _hpBar.color = Color.red;
        }
    }

    private void OnAmmoChanged(int value)
    {
        if (_ammoText != null)
            _ammoText.text = $"Ammo: {value}";
    }

    private void OnAliveChanged(bool value)
    {
        UpdateRespawnText();
    }

    private void OnRespawnSecondsChanged(int value)
    {
        UpdateRespawnText();
    }

    private void UpdateRespawnText()
    {
        if (_stateText == null || _playerNetwork == null)
            return;

        if (_playerNetwork.IsAlive.Value || !base.IsOwner)
        {
            _stateText.text = string.Empty;
            return;
        }

        int seconds = Mathf.Max(0, _playerNetwork.RespawnSecondsLeft.Value);
        _stateText.text = $"Respawn in: {seconds}";
    }
}