using FishNet;
using UnityEngine;

public class ServerAutoStart : MonoBehaviour
{
    private void Start()
    {
        if (!Application.isBatchMode)
            return;

        if (InstanceFinder.NetworkManager == null)
        {
            Debug.LogError("[Server] NetworkManager not found.");
            return;
        }

        Debug.Log("[Server] Headless mode detected. Starting server...");
        InstanceFinder.ServerManager.StartConnection();
    }
}