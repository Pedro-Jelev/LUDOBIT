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

public class LobbyManager : NetworkBehaviour
{
  public static LobbyManager Instance;
  private string lobbyName;
  [SerializeField] private TextMeshProUGUI lobbyCode;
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
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;

    DontDestroyOnLoad(gameObject);
  }

  private void Update()
  {
    if (!isServicesInitialized) return;
    HandleRefreshLobbyList();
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
      IsLocked = false
    };
    Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(PlayerData.Instance.NomeUsuario, maxPlayers, options);


    // --- VERIFICAÇÃO PÓS-CRIAÇÃO ---
    Debug.Log($"Lobby criado! HostId retornado pelo serviço: {lobby.HostId}. Meu PlayerId continua sendo: {AuthenticationService.Instance.PlayerId}");


    joinedLobby = lobby;
    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });

    Debug.Log(joinedLobby.LobbyCode);
    PrintPlayers();
  }

  public async void RefreshLobbyList()
  {
    Debug.Log("--- PASSO 1: RefreshLobbyList() FOI CHAMADO. ---");
    try
    {
      QueryLobbiesOptions options = new QueryLobbiesOptions();
      options.Count = 25;
      options.Filters = new List<QueryFilter>
      {new QueryFilter(field: QueryFilter.FieldOptions.AvailableSlots, op: QueryFilter.OpOptions.GT, value: "0")};
      options.Order = new List<QueryOrder>
      {new QueryOrder(asc: false, field: QueryOrder.FieldOptions.Created)};
      QueryResponse lobbyListQueryResponse = await LobbyService.Instance.QueryLobbiesAsync();
      Debug.Log($"--- PASSO 2: Query retornou {lobbyListQueryResponse.Results.Count} lobbies. ---");
      Debug.Log("--- PASSO 3: Disparando o evento OnLobbyListChanged. ---");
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
    Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode.text, new JoinLobbyByCodeOptions { Player = player });
    joinedLobby = lobby;
    OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
    PrintPlayers();
  }

  public async void JoinLobby(Lobby lobby)
  {
    Player player = GetPlayer();
    joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, new JoinLobbyByIdOptions
    {
      Player = player,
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

  public async void StartGame()
  {
    // 1. Apenas o Host pode iniciar o jogo
    if (!IsLobbyHost())
    {
      Debug.LogWarning("Tentativa de iniciar o jogo por um não-host.");
      return;
    }

    try
    {
      Debug.Log("Iniciando o jogo...");

      // 2. Trancar o lobby para impedir novos jogadores
      joinedLobby = await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
      {
        IsLocked = true
      });

      // 3. Carregar a cena do jogo para todos os clientes
      //    Substitua "SuaCenaDeJogo" pelo nome real da sua cena.
      NetworkManager.Singleton.SceneManager.LoadScene("Sala", UnityEngine.SceneManagement.LoadSceneMode.Single);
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
}