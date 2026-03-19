using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PlayerView : NetworkBehaviour
{
    [SerializeField] private PlayerNetwork _playerNetwork;
    [SerializeField] private TMP_Text _nicknameText;
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private Image _hpBar;
    [SerializeField] private int _maxHp = 100;

    private void Awake()
    {
        if (_playerNetwork == null)
            _playerNetwork = GetComponent<PlayerNetwork>();
    }

    public override void OnNetworkSpawn()
    {
        if (_playerNetwork == null)
        {
            Debug.LogError($"PlayerNetwork не найден на объекте {gameObject.name}");
            return;
        }

        _playerNetwork.Nickname.OnValueChanged += OnNicknameChanged;
        _playerNetwork.HP.OnValueChanged += OnHpChanged;

        OnNicknameChanged(default, _playerNetwork.Nickname.Value);
        OnHpChanged(0, _playerNetwork.HP.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (_playerNetwork == null)
            return;

        _playerNetwork.Nickname.OnValueChanged -= OnNicknameChanged;
        _playerNetwork.HP.OnValueChanged -= OnHpChanged;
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
}