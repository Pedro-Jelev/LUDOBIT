using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Netcode.Transports.UTP;
using UnityEngine.SceneManagement;
using Unity.Networking.Transport.Relay;


public class LobbyManager : NetworkBehaviour
{
  public static LobbyManager Instance;
  private string lobbyName;
  [SerializeField] private TextMeshProUGUI lobbyCode;
  private bool isServicesInitialized = false;
  private LobbyManager lobbyManager;

  public const string KEY_PLAYER_NAME = "PlayerName";
  public const string KEY_RELAY_CODE = "RelayJoinCode";
  public const string KEY_LOBBY_CODE = "LobbyCode";
  public const string KEY_PLAYER_CHARACTER = "Character";
  public const string KEY_GAME_MODE = "GameMode";
  public const string KEY_START_GAME = "StartGame";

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
  private bool alreadyStartedGame;
  public string RelayJoinCode;
  public bool joinedGame;

  private void Start()
  {
    Authenticated(PlayerData.Instance.NomeUsuario);
  }

  private void OnClientConnected(ulong clientId)
  {
    Debug.Log($"HOST: Cliente com ID {clientId} se conectou. Total de jogadores: {NetworkManager.Singleton.ConnectedClients.Count}");
    // Aqui você pode habilitar o botão "Start Game" apenas quando
    // NetworkManager.Singleton.ConnectedClients.Count == joinedLobby.Players.Count
  }
  private void Awake()
  {
    NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    Instance = this;

    DontDestroyOnLoad(gameObject);
    // FindFirstObjectByType é a versão atual, não obsoleta
    lobbyManager = FindObjectOfType<LobbyManager>();
  }

  private void Update()
  {
    if (!isServicesInitialized) return;
    HandleLobbyHeartbeat();
    HandleLobbyPolling();
  }

  public async void Authenticated(string playerName)
  {
    if (PlayerData.Instance.Lobby_Authentication != "")
    {
      Debug.Log("O usuário já está logado de forma anônima.");
      isServicesInitialized = true;
      return;
    }

    try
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
    }
    catch (System.Exception e)
    {
      Debug.Log(e);
      throw;
    }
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
        float refreshLobbyListTimerMax = 2f;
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

        if (!IsLobbyHost())
        {
          Debug.Log("Relay Code: " + joinedLobby.Data[KEY_RELAY_CODE].Value);
          if (joinedLobby.Data[KEY_RELAY_CODE].Value != "" && !joinedGame)
          {
            joinedGame = true;
            JoinGame(joinedLobby.Data[KEY_RELAY_CODE].Value);
          }
        }

        if (!alreadyStartedGame)
        {
          if (IsLobbyHost())
          {
            if (joinedLobby.Data[KEY_RELAY_CODE].Value != "")
            {
              JoinGame(joinedLobby.Data[KEY_RELAY_CODE].Value);
            }
          }
        }

        if (!IsPlayerInLobby())
        {
          OnKickedFromLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
          joinedLobby = null;
        }

        if (joinedLobby.Players.Count == 2 && IsLobbyHost() && !alreadyStartedGame)
        {
          // Start game if there are 2 players in the lobby
          Debug.Log("Starting game");
          PrintPlayers();
          StartGame();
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
    try
    {
      int maxPlayers = 2;
      bool isPrivate = false;

      Player player = GetPlayer();
      CreateLobbyOptions options = new CreateLobbyOptions
      {
        Player = player,
        IsPrivate = isPrivate,
        Data = new Dictionary<string, DataObject>
        {
          { KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Public, "") },
          { KEY_START_GAME, new DataObject(DataObject.VisibilityOptions.Public, "0") },
          { KEY_LOBBY_CODE, new DataObject(DataObject.VisibilityOptions.Public, "...") }
        }
      };

      Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(PlayerData.Instance.NomeUsuario, maxPlayers, options);
      joinedLobby = lobby;

      await LobbyService.Instance.UpdateLobbyAsync(lobby.Id, new UpdateLobbyOptions
      {
        Data = new Dictionary<string, DataObject>
        {
          { KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Public, "") },
          { KEY_START_GAME, new DataObject(DataObject.VisibilityOptions.Public, "0") },
          { KEY_LOBBY_CODE, new DataObject(DataObject.VisibilityOptions.Public, lobby.LobbyCode) }
        }
      });

      heartbeatTimer = 15f;
    }
    catch (Exception e)
    {
      Debug.LogError($"Erro ao criar lobby: {e}");
      NetworkManager.Singleton.Shutdown();
    }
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

  public async void JoinLobbyByCode()
  {
    Debug.Log(lobbyCode.text);
    Player player = GetPlayer();
    Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode.text.Trim().ToUpper(), new JoinLobbyByCodeOptions { Player = player });
    joinedLobby = lobby;
    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
    PrintPlayers();
  }

  public async void JoinLobby(Lobby lobby)
  {
    Debug.Log($"CLIENTE: Tentando entrar no lobby '{lobby.Name}'...");
    Player player = GetPlayer();
    joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, new JoinLobbyByIdOptions
    {
      Player = player,
    });

    if (IsHost)
    {
      await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
      {
        Data = new Dictionary<string, DataObject>
        {
          {KEY_START_GAME, new DataObject(DataObject.VisibilityOptions.Public, "1")}
        }
      });
    }

    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
  }

  public async void LeaveLobby()
  {
    {
      if (joinedLobby == null) return;

      Debug.Log("Saindo do lobby...");
      try
      {
        string playerId = AuthenticationService.Instance.PlayerId;
        await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, playerId);

        if (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsHost)
        {
          NetworkManager.Singleton.Shutdown();
        }

        joinedLobby = null;
        OnLeftLobby?.Invoke(this, EventArgs.Empty);

        Debug.Log("Saiu do lobby com sucesso.");
      }
      catch (LobbyServiceException e)
      {
        Debug.Log(e);
      }
    }
  }

  private void SceneManager_OnLoadComplete(ulong clientId, string sceneName, LoadSceneMode mode)
  {
    Debug.Log($"Cena carregada por clientId: {clientId} - Cena: {sceneName}");
  }

  public async void StartGame()
  {
    if (!IsLobbyHost())
    {
      Debug.LogWarning("Tentativa de iniciar o jogo por um não-host.");
      return;
    }

    try
    {
      Debug.Log("Iniciando o jogo...");
      joinedLobby = await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
      {
        IsLocked = true
      });

      CreateRelay();

      Debug.Log($"Host: {NetworkManager.Singleton.IsHost}");
      Debug.Log("Antes de carregar a cena...");

      SceneManager.LoadScene("Sala", UnityEngine.SceneManagement.LoadSceneMode.Single);
      Debug.Log("Depois de chamar o LoadScene...");

    }
    catch (LobbyServiceException e)
    {
      Debug.LogError($"Erro ao iniciar o jogo: {e}");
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

  public void JoinGame(string relayJoinCode)
  {
    Debug.Log("JoinGame " + relayJoinCode);
    if (string.IsNullOrEmpty(relayJoinCode))
    {
      Debug.Log("Invalid Relay code, wait");
      return;
    }

    RelayJoinCode = relayJoinCode;
    // OnLobbyStartGame?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
    if (LobbyManager.Instance.IsHost)
    {
      CreateRelay();
    }
    else
    {
      JoinRelay(LobbyManager.Instance.RelayJoinCode);
    }
    SceneManager.LoadScene("Sala");
  }

  public async void CreateRelay()
  {
    Debug.Log("Creating Relay...");
    try
    {
      Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);

      string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
      Debug.Log("Allocated Relay JoinCode: " + joinCode);


      NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(
          allocation.RelayServer.IpV4,
          (ushort)allocation.RelayServer.Port,
          allocation.AllocationIdBytes,
          allocation.Key,
          allocation.ConnectionData
      );

      StartHost();

      RelayJoinCode = joinCode;
      await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
      {
        Data = new Dictionary<string, DataObject>
        {
          { KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Public, joinCode) }
        }
      });
      alreadyStartedGame = true;
    }
    catch (RelayServiceException e)
    {
      Debug.Log(e);
    }
  }

  public async void JoinRelay(string JoinCode)
  {
    try
    {
      Debug.Log("Joining Relay with: " + JoinCode);
      JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(JoinCode);
      NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(
          joinAllocation.RelayServer.IpV4,
          (ushort)joinAllocation.RelayServer.Port,
          joinAllocation.AllocationIdBytes,
          joinAllocation.Key,
          joinAllocation.ConnectionData,
          joinAllocation.HostConnectionData
      );

      StartClient();
    }
    catch (RelayServiceException e)
    {
      Debug.Log(e);
    }
  }

  public void StartHost()
  {
    Debug.Log("Starting Host...");
    NetworkManager.Singleton.StartHost();
    Debug.Log("Host Started.");
  }

  public void StartClient()
  {
    Debug.Log("Starting Client...");
    NetworkManager.Singleton.StartClient();
    Debug.Log("Client Started.");
  }
}