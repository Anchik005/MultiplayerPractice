using TMPro;
using Unity.Netcode;
using UnityEngine;

public class ConnectionUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField _nicknameInput;
    [SerializeField] private GameObject _menuPanel;

    public static string PlayerNickname { get; private set; } = "Player";

    public void StartAsHost()
    {
        SaveNickname();

        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager.Singleton не найден.");
            return;
        }

        bool started = NetworkManager.Singleton.StartHost();
        if (started)
        {
            DisableMenu();
        }
        else
        {
            Debug.LogError("Не удалось запустить Host.");
        }
    }

    public void StartAsClient()
    {
        SaveNickname();

        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager.Singleton не найден.");
            return;
        }

        bool started = NetworkManager.Singleton.StartClient();
        if (started)
        {
            DisableMenu();
        }
        else
        {
            Debug.LogError("Не удалось запустить Client.");
        }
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