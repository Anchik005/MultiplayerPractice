using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    [SerializeField] private GameManager _gameManager;

    [SerializeField] private GameObject _lobbyPanel;
    [SerializeField] private GameObject _gameHudPanel;
    [SerializeField] private GameObject _resultsPanel;

    [SerializeField] private TMP_Text _lobbyText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _resultsText;

    [SerializeField] private int _requiredPlayers = 2;

    private void Update()
    {
        if (_gameManager == null)
            _gameManager = FindObjectOfType<GameManager>();

        if (_gameManager == null)
            return;

        GameManager.GameState state = _gameManager.CurrentState.Value;

        if (_lobbyPanel != null)
            _lobbyPanel.SetActive(state == GameManager.GameState.WaitingForPlayers);

        if (_gameHudPanel != null)
            _gameHudPanel.SetActive(state == GameManager.GameState.InProgress);

        if (_resultsPanel != null)
            _resultsPanel.SetActive(state == GameManager.GameState.ShowingResults);

        if (_lobbyText != null)
        {
            _lobbyText.text =
                $"Ожидание игроков: {_gameManager.ConnectedPlayers.Value}/{_requiredPlayers}";
        }

        if (_timerText != null)
        {
            _timerText.text =
                $"Время: {Mathf.CeilToInt(_gameManager.MatchTimer.Value)}";
        }

        if (_resultsText != null &&
            state == GameManager.GameState.ShowingResults)
        {
            _resultsText.text = BuildResultsText();
        }
    }

    private string BuildResultsText()
    {
        string text = "Результаты:\n";

        PlayerNetwork[] players = FindObjectsOfType<PlayerNetwork>();

        foreach (PlayerNetwork player in players)
        {
            text += $"{player.Nickname.Value}: {player.Score.Value}\n";
        }

        text += "\nВозврат в лобби...";
        return text;
    }
}