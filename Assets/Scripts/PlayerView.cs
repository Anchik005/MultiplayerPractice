using TMPro;
using Unity.Collections;
using Unity.Netcode;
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

    public override void OnNetworkSpawn()
    {
        if (_playerNetwork == null)
        {
            Debug.LogError($"PlayerNetwork not found on object {gameObject.name}");
            return;
        }

        _playerNetwork.Nickname.OnValueChanged += OnNicknameChanged;
        _playerNetwork.HP.OnValueChanged += OnHpChanged;
        _playerNetwork.IsAlive.OnValueChanged += OnIsAliveChanged;
        _playerNetwork.RespawnSecondsLeft.OnValueChanged += OnRespawnSecondsChanged;

        if (_playerCombat != null)
            _playerCombat.Ammo.OnValueChanged += OnAmmoChanged;

        OnNicknameChanged(default, _playerNetwork.Nickname.Value);
        OnHpChanged(0, _playerNetwork.HP.Value);
        OnIsAliveChanged(!_playerNetwork.IsAlive.Value, _playerNetwork.IsAlive.Value);
        OnRespawnSecondsChanged(0, _playerNetwork.RespawnSecondsLeft.Value);

        if (_playerCombat != null)
            OnAmmoChanged(0, _playerCombat.Ammo.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (_playerNetwork == null)
            return;

        _playerNetwork.Nickname.OnValueChanged -= OnNicknameChanged;
        _playerNetwork.HP.OnValueChanged -= OnHpChanged;
        _playerNetwork.IsAlive.OnValueChanged -= OnIsAliveChanged;
        _playerNetwork.RespawnSecondsLeft.OnValueChanged -= OnRespawnSecondsChanged;

        if (_playerCombat != null)
            _playerCombat.Ammo.OnValueChanged -= OnAmmoChanged;
    }

    private void OnNicknameChanged(FixedString32Bytes oldValue, FixedString32Bytes newValue)
    {
        if (_nicknameText != null)
            _nicknameText.text = newValue.ToString();
    }

    private void OnHpChanged(int oldValue, int newValue)
    {
        if (_hpText != null)
            _hpText.text = $"HP: {newValue}/{_maxHp}";

        if (_hpBar != null)
        {
            float fillAmount = Mathf.Clamp01((float)newValue / _maxHp);
            _hpBar.fillAmount = fillAmount;

            if (fillAmount > 0.6f)
                _hpBar.color = Color.green;
            else if (fillAmount > 0.3f)
                _hpBar.color = Color.yellow;
            else
                _hpBar.color = Color.red;
        }
    }

    private void OnAmmoChanged(int oldValue, int newValue)
    {
        if (_ammoText != null)
            _ammoText.text = $"Ammo: {newValue}";
    }

    private void OnIsAliveChanged(bool oldValue, bool newValue)
    {
        UpdateRespawnText();
    }

    private void OnRespawnSecondsChanged(int oldValue, int newValue)
    {
        UpdateRespawnText();
    }

    private void UpdateRespawnText()
    {
        if (_stateText == null || _playerNetwork == null)
            return;

        if (_playerNetwork.IsAlive.Value || !IsOwner)
        {
            _stateText.text = string.Empty;
            return;
        }

        int seconds = Mathf.Max(0, _playerNetwork.RespawnSecondsLeft.Value);
        _stateText.text = $"Respawn in: {seconds}";
    }
}
