using TMPro;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.UI;

public class LobbyListItemUI : MonoBehaviour
{
  [SerializeField] private TextMeshProUGUI lobbyNameText;
  [SerializeField] private TextMeshProUGUI playerCountText;
  [SerializeField] private Button joinButton;

  private Lobby lobby;

  private void Awake()
  {
    // Adiciona um listener ao botão para chamar a função de entrar no lobby
    joinButton.onClick.AddListener(() =>
    {
      LobbyManager.Instance.JoinLobby(lobby);
    });
  }

  // Método público para ser chamado pelo controlador da UI
  public void SetLobbyInfo(Lobby lobby)
  {
    this.lobby = lobby;
    lobbyNameText.text = $"{lobby.Name} / {lobby.LobbyCode}"; 
    playerCountText.text = $"{lobby.Players.Count}/{lobby.MaxPlayers}";
  }
}
