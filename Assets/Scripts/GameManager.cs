using System.Collections;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    [SerializeField] private int _requiredPlayers = 2;
    [SerializeField] private float _matchDuration = 60f;
    [SerializeField] private float _resultsDuration = 5f;

    public readonly SyncVar<GameState> CurrentState =
        new SyncVar<GameState>(GameState.WaitingForPlayers);

    public readonly SyncVar<int> ConnectedPlayers =
        new SyncVar<int>(0);

    public readonly SyncVar<float> MatchTimer =
        new SyncVar<float>(60f);

    private Coroutine _returnToLobbyRoutine;

    public enum GameState
    {
        WaitingForPlayers,
        InProgress,
        ShowingResults
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        CurrentState.Value = GameState.WaitingForPlayers;
        MatchTimer.Value = _matchDuration;
        ConnectedPlayers.Value = 0;

        Debug.Log("[Server] GameManager started.");
    }

    private void Update()
    {
        if (!base.IsServerInitialized)
            return;

        RecountPlayers();

        if (CurrentState.Value == GameState.WaitingForPlayers)
        {
            if (ConnectedPlayers.Value >= _requiredPlayers)
                StartMatch();

            return;
        }

        if (CurrentState.Value == GameState.InProgress)
        {
            MatchTimer.Value -= Time.deltaTime;

            if (MatchTimer.Value <= 0f)
                EndMatch();
        }
    }

    private void RecountPlayers()
    {
        int count = ServerManager.Clients.Count;

        if (ConnectedPlayers.Value == count)
            return;

        ConnectedPlayers.Value = count;

        Debug.Log($"[Server] Connected players: {ConnectedPlayers.Value}/{_requiredPlayers}");
    }

    private void StartMatch()
    {
        ResetPlayers();

        MatchTimer.Value = _matchDuration;
        CurrentState.Value = GameState.InProgress;

        Debug.Log("[Server] Match started!");
    }

    private void EndMatch()
    {
        if (CurrentState.Value == GameState.ShowingResults)
            return;

        CurrentState.Value = GameState.ShowingResults;
        MatchTimer.Value = 0f;

        Debug.Log("[Server] Match ended!");

        if (_returnToLobbyRoutine != null)
            StopCoroutine(_returnToLobbyRoutine);

        _returnToLobbyRoutine = StartCoroutine(ReturnToLobbyAfterDelay());
    }

    private IEnumerator ReturnToLobbyAfterDelay()
    {
        yield return new WaitForSeconds(_resultsDuration);

        ResetPlayers();

        MatchTimer.Value = _matchDuration;
        CurrentState.Value = GameState.WaitingForPlayers;

        Debug.Log("[Server] Returned to lobby.");

        _returnToLobbyRoutine = null;
    }

    private void ResetPlayers()
    {
        foreach (NetworkConnection conn in ServerManager.Clients.Values)
        {
            foreach (NetworkObject nob in conn.Objects)
            {
                PlayerNetwork player = nob.GetComponent<PlayerNetwork>();

                if (player != null)
                    player.ResetForNewRound();
            }
        }
    }
}