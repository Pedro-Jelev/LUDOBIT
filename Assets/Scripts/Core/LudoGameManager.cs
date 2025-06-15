using System.Collections.Generic;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using System.Text;

public class LudoGameManager : NetworkBehaviour
{
    public static LudoGameManager Instance { get; private set; }

    private List<ulong> playerTurnOrder = new List<ulong>();
    private int currentTurnIndex = 0;

    public NetworkVariable<ulong> currentPlayerTurnId = new NetworkVariable<ulong>();
    public NetworkVariable<PlayerDataManager.PlayerColor> currentPlayerTurnColor = new NetworkVariable<PlayerDataManager.PlayerColor>();

    private Dictionary<ulong, PlayerDataManager.PlayerInfo> allPlayers;

    private NetworkVariable<int> consecutiveSixes = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> lastDiceRollResult = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> needsToMovePawn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> isGameOver = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private const string API_URL = "https://ludobit.onrender.com/api/registrar_partida";

    public const float TurnDuration = 45f; // Duração de cada turno em segundos.
    private NetworkVariable<float> turnTimer = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private Coroutine serverTurnTimerCoroutine; // Guarda a referência da coroutine do timer no servidor.

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    public override void OnNetworkSpawn()
    {
        currentPlayerTurnColor.OnValueChanged += OnTurnColorChanged;
        turnTimer.OnValueChanged += OnTimerValueChanged;
        if (IsServer)
        {
            allPlayers = PlayerDataManager.Instance.GetAllPlayers();
            InitializeTurnOrder();
            StartFirstGameTurn(); // Modificado para configurar o primeiro turno corretamente

            if (allPlayers.Count > 0) //
            {
                var firstPlayer = allPlayers.First(); //
            }
        }
        else
        {
            // Força a atualização do visual para clientes que entram com o jogo já em andamento.
            if (QuadrantHighlighter.Instance != null)
            {
                OnTurnColorChanged(default, currentPlayerTurnColor.Value);
            }
            if (TurnTimerUI.Instance != null)
            {
                OnTimerValueChanged(default, turnTimer.Value);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        if (currentPlayerTurnColor != null) currentPlayerTurnColor.OnValueChanged -= OnTurnColorChanged;
        if (turnTimer != null) turnTimer.OnValueChanged -= OnTimerValueChanged;
    }

    private void OnTurnColorChanged(PlayerDataManager.PlayerColor previousColor, PlayerDataManager.PlayerColor newColor)
    {
        // Verifica se a instância do QuadrantHighlighter existe na cena.
        if (QuadrantHighlighter.Instance == null) return;

        // Converte o Enum da cor (ex: PlayerColor.Red) para uma string ("RED").
        string colorString = newColor.ToString().ToUpper();

        // Manda o QuadrantHighlighter atualizar o visual.
        QuadrantHighlighter.Instance.Highlight(colorString);
    }

    private void OnTimerValueChanged(float previousValue, float newValue)
    {
        if (TurnTimerUI.Instance != null)
        {
            TurnTimerUI.Instance.UpdateTimer(newValue, TurnDuration);
        }
    }

    private IEnumerator ServerTurnTimerCoroutine()
    {
        turnTimer.Value = TurnDuration;
        while (turnTimer.Value > 0)
        {
            turnTimer.Value -= Time.deltaTime;
            yield return null; // Espera o próximo frame.
        }

        // Se o loop terminar, o tempo acabou.
        Debug.LogWarning($"Jogador {currentPlayerTurnId.Value} não jogou a tempo! Passando o turno.");
        AdvanceToNextPlayerTurn();
    }

    private void ResetAndStartTurnTimer()
    {
        if (serverTurnTimerCoroutine != null)
        {
            StopCoroutine(serverTurnTimerCoroutine);
        }
        serverTurnTimerCoroutine = StartCoroutine(ServerTurnTimerCoroutine());
    }

    private void InitializeTurnOrder()
    {
        playerTurnOrder.Clear();
        foreach (var player in allPlayers.Values.OrderBy(p => p.color))
        {
            playerTurnOrder.Add(player.clientId);
        }
    }
    private void StartFirstGameTurn()
    {
        if (!IsServer || playerTurnOrder.Count == 0) return;

        // Randomiza o primeiro jogador
        currentTurnIndex = Random.Range(0, playerTurnOrder.Count);
        currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];
        var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
        currentPlayerTurnColor.Value = currentPlayerInfo.color;

        // Inicializa as variáveis de estado do turno
        consecutiveSixes.Value = 0;
        lastDiceRollResult.Value = 0;
        needsToMovePawn.Value = false;

        ResetAndStartTurnTimer();
    }

    // Chamado pelo DiceController (no servidor) após o dado ser rolado
    public void ProcessDiceRollResult(int diceResult)
    {
        if (!IsServer) return;

        lastDiceRollResult.Value = diceResult;
        needsToMovePawn.Value = true; // Agora o jogador precisa mover um peão

        if (diceResult == 6)
        {
            consecutiveSixes.Value++;
        }
    }

    public void PlayerActionCompleted()
    {
        if (!IsServer) return;

        CheckForWinner(currentPlayerTurnId.Value);
        if (isGameOver.Value)
        {
            // Para o timer se o jogo acabar.
            if (serverTurnTimerCoroutine != null) StopCoroutine(serverTurnTimerCoroutine);
            return;
        }

        needsToMovePawn.Value = false; // Ação do peão foi concluída

        if (lastDiceRollResult.Value == 6 && consecutiveSixes.Value < 3)
        {
            lastDiceRollResult.Value = 0;
        }
        else
        {
            AdvanceToNextPlayerTurn();
        }
    }

    private void AdvanceToNextPlayerTurn()
    {
        if (!IsServer || isGameOver.Value) return;

        currentTurnIndex++;
        if (currentTurnIndex >= playerTurnOrder.Count)
        {
            currentTurnIndex = 0;
        }
        currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];
        var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
        currentPlayerTurnColor.Value = currentPlayerInfo.color;

        consecutiveSixes.Value = 0;
        lastDiceRollResult.Value = 0;
        needsToMovePawn.Value = false;

        ResetAndStartTurnTimer();
    }

    public void SetNextTurn()
    {
        if (!IsServer) return;
        Debug.LogWarning("[LGM] SetNextTurn() foi chamado diretamente. Isso deve ser gerenciado por PlayerActionCompleted(). Forçando avanço.");
        AdvanceToNextPlayerTurn();
    }


    public ulong GetCurrentPlayerTurnId()
    {
        return currentPlayerTurnId.Value;
    }

    public PlayerDataManager.PlayerColor GetCurrentPlayerTurnColor()
    {
        return currentPlayerTurnColor.Value;
    }

    private void CheckForWinner(ulong playerId)
    {
        if (!IsServer) return;

        // Se o jogo já acabou, não precisamos verificar de novo.
        if (isGameOver.Value) return;

        int pawnsAtGoal = 0;
        const int winningPathIndex = 60; // Onde os peões precisam chegar
        const int requiredPawns = 4;     // Quantos peões precisam chegar

        // Itera por todos os objetos que o NetworkManager conhece
        foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            // Tenta pegar o componente Pawn do objeto
            Pawn pawn = netObj.GetComponent<Pawn>();

            // Verifica se é um peão, se pertence ao jogador que estamos checando,
            // e se ele está no "céu" (índice final do caminho)
            if (pawn != null && pawn.OwnerClientId == playerId && pawn.CurrentPathIndex.Value == winningPathIndex)
            {
                pawnsAtGoal++;
            }
        }

        // Se o número de peões no céu for 4 (ou mais, por segurança), temos um vencedor!
        if (pawnsAtGoal >= requiredPawns)
        {
            EndGame(playerId);
        }
    }
    private void EndGame(ulong winnerId)
    {
        if (!IsServer) return;

        // 1. "Trava" o estado do jogo
        isGameOver.Value = true;

        // 2. Pega as informações do vencedor para anunciar
        PlayerDataManager.PlayerInfo winnerInfo = PlayerDataManager.Instance.GetPlayerInfo(winnerId);

        // 3. Mostra no console do SERVIDOR quem venceu
        Debug.LogWarning($"!!!!!!!!!! FIM DE JOGO !!!!!!!!!!");
        Debug.LogWarning($"O Vencedor é o Jogador {winnerId} (Cor: {winnerInfo.color})!");

        // 4. (NOVO) O servidor registra a partida no banco de dados ANTES de anunciar aos clientes
        StartCoroutine(CallRegisterMatchAPI(winnerId));

        // 5. Envia um comando para TODOS os clientes para que eles também saibam quem venceu
        AnnounceWinnerClientRpc(winnerId, winnerInfo.color);
    }

    private IEnumerator CallRegisterMatchAPI(ulong winnerId)
    {
        // Esta função só deve rodar no servidor
        if (!IsServer) yield break;

        Debug.Log("Servidor está preparando os dados para enviar à API...");

        // 1. Construir a lista de jogadores para enviar
        List<JogadorData> listaDeJogadores = new List<JogadorData>();
        foreach (var client_id in NetworkManager.Singleton.ConnectedClientsIds)
        {
            // Você precisará de uma forma de obter a posição final e a cor de cada jogador.
            // Este é um exemplo, você pode precisar adaptar à sua lógica de "PlayerDataManager"
            // PlayerDataManager.PlayerInfo playerInfo = PlayerDataManager.Instance.GetPlayerInfo(client_id);

            listaDeJogadores.Add(new JogadorData
            {
                ID_Jogador = client_id,
                PosicaoFinal = (client_id == winnerId) ? 1 : 2, // Lógica de exemplo para a posição
                CorPeaoNaPartida = "Azul" // Lógica de exemplo para a cor
                // CorPeaoNaPartida = playerInfo.color.ToString() // Exemplo real
            });
        }

        // 2. Criar o objeto principal da partida
        PartidaData partida = new PartidaData
        {
            ID_Vencedor = winnerId,
            jogadores = listaDeJogadores
        };

        // 3. Serializar para JSON
        string jsonData = JsonUtility.ToJson(partida);
        Debug.Log($"Enviando para a API: {jsonData}");

        // 4. Fazer a requisição POST
        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"Erro ao chamar a API: {request.error}");
                Debug.LogError($"Resposta da API: {request.downloadHandler.text}");
            }
            else
            {
                Debug.Log($"Partida registrada com sucesso! Resposta: {request.downloadHandler.text}");
            }
        }
    }

    // A função EndGameWithoutWinner permanece a mesma, se aplicável
    public void EndGameWithoutWinner()
    {
        // Adicionar uma verificação para garantir que só o servidor execute é uma boa prática.
        if (!IsServer) return;

        isGameOver.Value = true;
        Debug.LogWarning($"!!!!!!!!!! [SERVIDOR] FIM DE JOGO SEM VENCEDOR !!!!!!!!!!");
        
        // O servidor agora APENAS anuncia o fim do jogo para todos os clientes.
        AnnounceGameEndedClientRpc();
    }

    [ClientRpc]
    private void AnnounceGameEndedClientRpc()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopMusic(); // Ou SoundManager.Instance.StopAllSounds();
        }
        // Este código agora executa em TODOS os clientes.
        Debug.Log("[CLIENTE] O jogo terminou sem um vencedor definido.");

        StartCoroutine(LoadSceneAfterDelay("HomePage", 3f));
    }

    [ClientRpc]
    private void AnnounceWinnerClientRpc(ulong winnerId, PlayerDataManager.PlayerColor winnerColor)
    {

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopMusic(); // Ou SoundManager.Instance.StopAllSounds();
        }
        // Pega o ID do cliente local (a máquina que está executando este código)
        ulong localClientId = NetworkManager.Singleton.LocalClientId;

        Debug.LogWarning("-----------------------------------------");
        Debug.Log($"[CLIENTE] RPC AnnounceWinnerClientRpc recebido!");
        Debug.Log($"[CLIENTE] Meu ID local é: {localClientId}");
        Debug.Log($"[CLIENTE] O ID do vencedor anunciado pelo servidor é: {winnerId}");

        // Compara os IDs
        bool souOVencedor = (localClientId == winnerId);

        Debug.Log($"[CLIENTE] Resultado da comparação (souOVencedor): {souOVencedor}");

        if (souOVencedor)
        {
            Debug.LogWarning("[CLIENTE] DECISÃO: EU SOU O VENCEDOR! Preparando para carregar a cena 'Vitoria'.");
            SoundManager.Instance.PlaySomDeVitoria();
            StartCoroutine(LoadSceneAfterDelay("Vitoria", 3f));
        }
        else
        {
            Debug.LogError("[CLIENTE] DECISÃO: EU PERDI! Preparando para carregar a cena 'Derrota'.");
            // SoundManager.Instance.PlaySomDeDerrota(); // Descomente se tiver
            StartCoroutine(LoadSceneAfterDelay("Derrota", 3f));
        }
        Debug.LogWarning("-----------------------------------------");
    }

    private IEnumerator LoadSceneAfterDelay(string sceneName, float delay)
    {
        Debug.Log($"[CLIENTE] Aguardando {delay} segundos para carregar a cena: {sceneName}");
        yield return new WaitForSeconds(delay);

        Debug.LogWarning($"[CLIENTE] FIM DA ESPERA. Desligando NetworkManager e carregando a cena '{sceneName}' AGORA.");
        
        // É crucial desligar a sessão de rede antes de carregar uma cena que não é de rede.
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }
        
        SceneManager.LoadScene(sceneName);
    }
}

[System.Serializable]
public class JogadorData
{
    public ulong ID_Jogador;
    public int PosicaoFinal;
    public string CorPeaoNaPartida;
}

[System.Serializable]
public class PartidaData
{
    public ulong ID_Vencedor;
    public List<JogadorData> jogadores;
}