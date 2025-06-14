using System;
using System.Collections.Generic;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class LobbyListUI : MonoBehaviour
{
  [SerializeField] private Transform lobbyListContent; // O objeto 'Content' da ScrollView
  [SerializeField] private GameObject lobbyItemPrefab; // O prefab que criamos

  private void Start()
  {
    // Se inscreve no evento do LobbyManager
    LobbyManager.Instance.OnLobbyListChanged += UpdateLobbyList;

    // Esconde a UI no início
    lobbyListContent.gameObject.SetActive(false);
  }

  private void OnDestroy()
  {
    // Se desinscreve para evitar erros ao mudar de cena
    if (LobbyManager.Instance != null)
    {
      LobbyManager.Instance.OnLobbyListChanged -= UpdateLobbyList;
    }
  }

  private void UpdateLobbyList(object sender, LobbyManager.OnLobbyListChangedEventArgs e)
  {
    // Mostra a UI
    lobbyListContent.gameObject.SetActive(true);

    // 1. Limpa a lista antiga
    foreach (Transform child in lobbyListContent)
    {
      Destroy(child.gameObject);
    }

    // 2. Popula a lista com os novos lobbies
    foreach (Lobby lobby in e.lobbyList)
    {
      // Instancia o prefab
      GameObject lobbyItemGO = Instantiate(lobbyItemPrefab, lobbyListContent);

      // Pega o script do item
      LobbyListItemUI lobbyItemUI = lobbyItemGO.GetComponent<LobbyListItemUI>();

      // Passa as informações do lobby para o item da UI
      lobbyItemUI.SetLobbyInfo(lobby);
    }
  }
}