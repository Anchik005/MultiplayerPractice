using FishNet;
using TMPro;
using UnityEngine;

public class ConnectionUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField _nicknameInput;
    [SerializeField] private GameObject _menuPanel;

    public static string PlayerNickname { get; private set; } = "Player";

    public void StartAsHost()
    {
        SaveNickname();

        if (InstanceFinder.NetworkManager == null)
        {
            Debug.LogError("FishNet NetworkManager не найден.");
            return;
        }

        // Host = Server + Client.
        InstanceFinder.ServerManager.StartConnection();
        InstanceFinder.ClientManager.StartConnection();

        DisableMenu();
    }

    public void StartAsClient()
    {
        SaveNickname();

        if (InstanceFinder.NetworkManager == null)
        {
            Debug.LogError("FishNet NetworkManager не найден.");
            return;
        }

        // Client подключается к уже запущенному серверу/хосту.
        InstanceFinder.ClientManager.StartConnection();

        DisableMenu();
    }

    private void SaveNickname()
    {
        string rawValue = _nicknameInput != null ? _nicknameInput.text : string.Empty;
        string trimmed = string.IsNullOrWhiteSpace(rawValue) ? "Player" : rawValue.Trim();

        if (trimmed.Length > 32)
            trimmed = trimmed.Substring(0, 32);

        PlayerNickname = trimmed;
    }

    private void DisableMenu()
    {
        if (_menuPanel != null)
            _menuPanel.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}