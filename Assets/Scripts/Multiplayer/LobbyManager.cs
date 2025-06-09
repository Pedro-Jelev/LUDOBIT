using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class LobbyManager : NetworkBehaviour
{
  public static LobbyManager Instance;
  private string lobbyName;
  private bool isServicesInitialized = false;

  public const string KEY_PLAYER_NAME = "PlayerName";
  public event EventHandler OnLeftLobby;
  public event EventHandler<LobbyEventArgs> OnJoinedLobby;
  public event EventHandler<LobbyEventArgs> OnJoinedLobbyUpdate;
  public event EventHandler<LobbyEventArgs> OnKickedFromLobby;
  public event EventHandler<LobbyEventArgs> OnLobbyGameModeChanged;
  public class LobbyEventArgs : EventArgs
  {
    public Lobby lobby;
  }

  public event EventHandler<OnLobbyListChangedEventArgs> OnLobbyListChanged;
  public class OnLobbyListChangedEventArgs : EventArgs
  {
    public List<Lobby> lobbyList;
  }

  private float heartbeatTimer;
  private float lobbyPollTimer;
  private float refreshLobbyListTimer = 5f;
  private Lobby joinedLobby;
  private string playerName;


  private void Start()
  {
    Authenticated(PlayerData.Instance.NomeUsuario);
  }
  private void Awake()
  {
    Instance = this;
  }

  private void Update()
  {
    if (!isServicesInitialized) return;
    // HandleRefreshLobbyList();
    HandleLobbyHeartbeat();
    HandleLobbyPolling();
  }

  public async void Authenticated(string playerName)
  {
    this.playerName = playerName;
    InitializationOptions initializationOptions = new InitializationOptions();
    initializationOptions.SetProfile(playerName);
    await UnityServices.InitializeAsync(initializationOptions);

    AuthenticationService.Instance.SignedIn += () =>
    {
      RefreshLobbyList();
    };

    await AuthenticationService.Instance.SignInAnonymouslyAsync();
    PlayerData.Instance.Lobby_Authentication = AuthenticationService.Instance.PlayerId;
    isServicesInitialized = true;
  }

  private void HandleRefreshLobbyList()
  {
    if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn)
    {
      refreshLobbyListTimer -= Time.deltaTime;
      if (refreshLobbyListTimer < 0f)
      {
        float refreshLobbyListTimerMax = 5f;
        refreshLobbyListTimer = refreshLobbyListTimerMax;
        RefreshLobbyList();
      }
    }
  }

  private async void HandleLobbyHeartbeat()
  {
    if (IsLobbyHost())
    {
      heartbeatTimer -= Time.deltaTime;
      if (heartbeatTimer < 0f)
      {
        float heartbeatTimerMax = 15f;
        heartbeatTimer = heartbeatTimerMax;
        await LobbyService.Instance.SendHeartbeatPingAsync(joinedLobby.Id);
      }
    }
  }

  private async void HandleLobbyPolling()
  {
    if (joinedLobby != null)
    {
      lobbyPollTimer -= Time.deltaTime;
      if (lobbyPollTimer < 0f)
      {
        float lobbyPollTimerMax = 1.1f;
        lobbyPollTimer = lobbyPollTimerMax;

        joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);
        OnJoinedLobbyUpdate?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });

        if (!IsPlayerInLobby())
        {
          OnKickedFromLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
          joinedLobby = null;
        }
      }
    }
  }

  public Lobby GetJoinedLobby()
  {
    return joinedLobby;
  }

  public bool IsLobbyHost()
  {
    Debug.Log(GetJoinedLobby());
    Debug.Log(PlayerData.Instance.Lobby_Authentication);
    Debug.Log(joinedLobby != null);
    return joinedLobby != null && joinedLobby.HostId == PlayerData.Instance.Lobby_Authentication;
  }

  private bool IsPlayerInLobby()
  {
    if (joinedLobby != null && joinedLobby.Players != null)
    {
      foreach (Player player in joinedLobby.Players)
      {
        if (player.Id == AuthenticationService.Instance.PlayerId)
        {
          return true;
        }
      }
    }
    return false;
  }

  private Player GetPlayer()
  {
    return new Player(PlayerData.Instance.Lobby_Authentication, null, new Dictionary<string, PlayerDataObject>
    {
      {KEY_PLAYER_NAME, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName)}
    });
  }

  public async void CreateLobby()
  {
    int maxPlayers = 4;
    bool isPrivate = false;
    Player player = GetPlayer();
    CreateLobbyOptions options = new CreateLobbyOptions
    {
      Player = player,
      IsPrivate = isPrivate,
    };
    Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(PlayerData.Instance.NomeUsuario, maxPlayers, options);
    joinedLobby = lobby;
    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });

    Debug.Log(joinedLobby.LobbyCode);
    PrintPlayers();
  }

  public async void RefreshLobbyList()
  {
    try
    {
      QueryLobbiesOptions options = new QueryLobbiesOptions();
      options.Count = 25;
      options.Filters = new List<QueryFilter>
      {new QueryFilter(field: QueryFilter.FieldOptions.AvailableSlots, op: QueryFilter.OpOptions.GT, value: "0")};
      options.Order = new List<QueryOrder>
      {new QueryOrder(asc: false, field: QueryOrder.FieldOptions.Created)};
      QueryResponse lobbyListQueryResponse = await LobbyService.Instance.QueryLobbiesAsync();
      OnLobbyListChanged?.Invoke(this, new OnLobbyListChangedEventArgs { lobbyList = lobbyListQueryResponse.Results });
    }
    catch (LobbyServiceException e)
    {
      Debug.Log(e);
    }
  }

  public async void JoinLobbyByCode(string lobbyCode)
  {
    Player player = GetPlayer();
    Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode, new JoinLobbyByCodeOptions { Player = player });
    joinedLobby = lobby;
    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
    PrintPlayers();
  }

  public async void JoinLobby(Lobby lobby)
  {
    Player player = GetPlayer();
    joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, new JoinLobbyByIdOptions
    {
      Player = player
    });
  }

  private async void LeaveLobby()
  {
    try
    {
      await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, AuthenticationService.Instance.PlayerId);
    }
    catch (LobbyServiceException e)
    {
      Debug.Log(e);
    }
  }

  public void StartGame()
  {
    Debug.Log(IsLobbyHost());
    if (!IsLobbyHost()) return;

    try
    {
      // PASSO 1: Preencher os dados dos jogadores
      foreach (var player in joinedLobby.Players)
      {
        // Encontra o NetworkClient correspondente ao PlayerId do Lobby
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
          if (client.PlayerObject.IsOwner && client.PlayerObject.GetComponent<PlayerData>() != null)
          {
            var playerData = client.PlayerObject.GetComponent<PlayerData>();

            // Pega os dados do Lobby e os atribui à NetworkVariable
            if (player.Id == client.ClientId.ToString())
            {
              string nameFromLobby = player.Data[KEY_PLAYER_NAME].Value;
              playerData.NomeUsuario = nameFromLobby;
              Debug.Log($"Dados definidos para {nameFromLobby}");
            }
          }
        }
      }

      // PASSO 2: Carregar a cena
      string gameSceneName = "SuaCenaDeJogo";
      NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }
    catch (System.Exception e)
    {
      Debug.LogError($"Falha ao iniciar o jogo: {e.Message}");
    }
  }

  private void PrintPlayers()
  {
    Debug.Log("Players in Lobby " + joinedLobby.Name);
    foreach (Player player in joinedLobby.Players)
    {
      Debug.Log(joinedLobby.HostId == PlayerData.Instance.Lobby_Authentication);
      Debug.Log(player.Id);
    }
  }
}