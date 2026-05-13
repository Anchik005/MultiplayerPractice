using FishNet;
using TMPro;
using UnityEngine;

public class ConnectionUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField _nicknameInput;
    [SerializeField] private TMP_InputField _serverAddressInput;
    [SerializeField] private TMP_InputField _serverPortInput;
    [SerializeField] private GameObject _menuPanel;

    public static string PlayerNickname { get; private set; } = "Player";

    public void StartAsHost()
    {
        SaveNickname();

        if (InstanceFinder.NetworkManager == null)
        {
            Debug.LogError("FishNet NetworkManager not found.");
            return;
        }

        InstanceFinder.ServerManager.StartConnection();
        ApplyClientEndpoint("127.0.0.1", null);
        InstanceFinder.ClientManager.StartConnection();

        DisableMenu();
    }

    public void StartAsClient()
    {
        SaveNickname();

        if (InstanceFinder.NetworkManager == null)
        {
            Debug.LogError("FishNet NetworkManager not found.");
            return;
        }

        ApplyClientEndpoint(null, null);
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

    private void ApplyClientEndpoint(string forcedAddress, ushort? forcedPort)
    {
        if (InstanceFinder.NetworkManager == null)
            return;

        string address = ResolveAddress(forcedAddress);
        ushort? port = ResolvePort(forcedPort);

        if (!string.IsNullOrWhiteSpace(address))
            InstanceFinder.TransportManager.Transport.SetClientAddress(address);

        if (port.HasValue)
            InstanceFinder.TransportManager.Transport.SetPort(port.Value);

        Debug.Log($"[Client] Target endpoint: {InstanceFinder.TransportManager.Transport.GetClientAddress()}:{InstanceFinder.TransportManager.Transport.GetPort()}");
    }

    private string ResolveAddress(string forcedAddress)
    {
        if (!string.IsNullOrWhiteSpace(forcedAddress))
            return forcedAddress.Trim();

        if (_serverAddressInput != null && !string.IsNullOrWhiteSpace(_serverAddressInput.text))
            return _serverAddressInput.text.Trim();

        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--server-ip")
                return args[i + 1];
        }

        return InstanceFinder.TransportManager.Transport.GetClientAddress();
    }

    private ushort? ResolvePort(ushort? forcedPort)
    {
        if (forcedPort.HasValue)
            return forcedPort.Value;

        if (_serverPortInput != null && ushort.TryParse(_serverPortInput.text, out ushort uiPort))
            return uiPort;

        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--server-port" && ushort.TryParse(args[i + 1], out ushort cliPort))
                return cliPort;
        }

        return null;
    }
}
