using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.Networking; // Adicionado para chamadas de API
using System.Collections;      // Adicionado para Coroutines
using System.Linq;             // Adicionado para facilitar buscas na lista

public class SalaManager : NetworkBehaviour
{
    [Header("Configurações da API")]
    [SerializeField] private string apiUrlBase = "https://ludobit.onrender.com/api/inventario/";
    [SerializeField] private GameObject loadingPanel; // Painel para mostrar "Carregando..."

    [Header("Botões de Cor")]
    public Button botaoVermelho;
    public Button botaoAzul;
    public Button botaoVerde;
    public Button botaoAmarelo;

    [Header("Botão Jogar")]
    public Button botaoJogar;

    [Header("Seleção de Skin")]
    public Image skinThumbnailImage;
    public Button botaoSkinAnterior;
    public Button botaoSkinProxima;

    // Esta lista agora será preenchida pela API, não mais fixa no código.
    private List<string> availableSkinNames = new List<string>();
    private int currentSkinIndex = 0;
    private string selectedSkinName;

    private void Start() // Mudamos de Awake para Start para dar tempo de outros sistemas iniciarem
    {
        // Configura os listeners dos botões
        botaoVermelho.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.red));
        botaoAzul.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.blue));
        botaoVerde.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.green));
        botaoAmarelo.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.yellow));

        botaoJogar.onClick.AddListener(ValidarEJogar);

        botaoSkinAnterior.onClick.AddListener(SelecionarSkinAnterior);
        botaoSkinProxima.onClick.AddListener(SelecionarSkinProxima);

        // Desativa a UI do carrossel até termos os dados
        botaoSkinAnterior.interactable = false;
        botaoSkinProxima.interactable = false;

        // Inicia o processo de carregar o inventário do jogador
        StartCoroutine(CarregarInventarioDoJogador());
    }

    private IEnumerator CarregarInventarioDoJogador()
    {
        // Pega o PlayerData singleton (o que guarda os dados da conta)
        var accountData = PlayerData.Instance;
        if (accountData == null)
        {
            Debug.LogError("FATAL: PlayerData (Singleton) não encontrado! Não é possível carregar inventário.");
            yield break;
        }

        if (loadingPanel != null) loadingPanel.SetActive(true);

        string urlFinal = apiUrlBase + accountData.ID_Jogador;

        using (UnityWebRequest request = UnityWebRequest.Get(urlFinal))
        {
            yield return request.SendWebRequest();

            if (loadingPanel != null) loadingPanel.SetActive(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                InventarioApiResponse response = JsonUtility.FromJson<InventarioApiResponse>(jsonResponse);

                if (response != null && response.pacotes_comprados != null)
                {
                    // Limpa a lista e preenche com os nomes dos pacotes vindos da API
                    availableSkinNames.Clear();
                    foreach (var pacote in response.pacotes_comprados)
                    {
                        availableSkinNames.Add(pacote.NomePacote);
                    }

                    // Garante que a skin "Standard" (Padrão) sempre exista na lista
                    if (!availableSkinNames.Contains("Standard"))
                    {
                        availableSkinNames.Insert(0, "Standard");
                    }

                    // Agora que temos os dados, inicializa o display do carrossel
                    InicializarDisplayCarrossel();
                }
            }
            else
            {
                Debug.LogError($"Erro ao buscar inventário: {request.error}. Usando apenas skin Padrão.");
                // Plano B: se a API falhar, garante que pelo menos a skin padrão esteja disponível
                availableSkinNames.Clear();
                availableSkinNames.Add("Standard");
                InicializarDisplayCarrossel();
            }
        }
    }

    private void InicializarDisplayCarrossel()
    {
        if (availableSkinNames.Count > 0)
        {
            // Ativa os botões se houver mais de uma skin
            botaoSkinAnterior.interactable = availableSkinNames.Count > 1;
            botaoSkinProxima.interactable = availableSkinNames.Count > 1;

            // Tenta encontrar a skin que o jogador já tinha equipada
            var accountData = PlayerData.Instance;
            // Precisamos mapear ID_Peao_Equipado para um nome de skin aqui.
            // Por enquanto, vamos começar do índice 0.
            currentSkinIndex = 0;
            AtualizarDisplaySkin();
        }
        else
        {
            Debug.LogError("[SalaManager] Nenhum skin disponível após chamada da API!");
            if (skinThumbnailImage != null) skinThumbnailImage.gameObject.SetActive(false);
        }
    }

    public override void OnNetworkSpawn()
    {
        botaoJogar.gameObject.SetActive(IsServer);
    }

    private void SelecionarSkinAnterior()
    {
        if (availableSkinNames.Count == 0) return;
        currentSkinIndex--;
        if (currentSkinIndex < 0)
        {
            currentSkinIndex = availableSkinNames.Count - 1;
        }
        AtualizarDisplaySkin();
    }

    private void SelecionarSkinProxima()
    {
        if (availableSkinNames.Count == 0) return;
        currentSkinIndex++;
        if (currentSkinIndex >= availableSkinNames.Count)
        {
            currentSkinIndex = 0;
        }
        AtualizarDisplaySkin();
    }
    private void AtualizarDisplaySkin()
    {
        if (availableSkinNames.Count == 0 || currentSkinIndex < 0 || currentSkinIndex >= availableSkinNames.Count)
        {
            Debug.LogError("[SalaManager] Índice de skin inválido ou lista de skins vazia.");
            if (skinThumbnailImage != null) skinThumbnailImage.sprite = null; // Limpa a imagem
            selectedSkinName = "Standard"; // Fallback para Standard se algo der errado
            return;
        }

        selectedSkinName = availableSkinNames[currentSkinIndex];

        if (skinThumbnailImage != null)
        {
            skinThumbnailImage.sprite = SkinManager.LoadSkinThumbnail(selectedSkinName);
            if (skinThumbnailImage.sprite == null)
            {
                Debug.LogWarning($"<color=yellow>[UI]</color> Miniatura para a skin '{selectedSkinName}' não pôde ser carregada. Verifique o caminho e o nome do arquivo.");
                // Poderia definir um sprite padrão aqui se a miniatura não for encontrada
            }
        }
    }

    // Chamado quando um botão de cor é clicado
    private void RegistrarCor(PlayerDataManager.PlayerColor cor)
    {
        if (!IsClient) return;

        string skinParaRegistrar = string.IsNullOrEmpty(selectedSkinName) ? "Standard" : selectedSkinName;
        PlayerDataManager.Instance.RequestPlayerRegistration(cor, skinParaRegistrar);
    }

    // Chamado quando "Jogar" é pressionado
    private void ValidarEJogar()
    {
        if (!IsServer) return;

        var players = PlayerDataManager.Instance.GetAllPlayers();
        string errorMessage = "";

        // Validação
        if (players.Count < 2 || players.Count > 4)
        {
            errorMessage = "Número de jogadores inválido (mín: 2, máx: 4).";
            Debug.LogError($" {errorMessage}");
            return;
        }

        foreach (var player in players.Values)
        {
            if (player.color == PlayerDataManager.PlayerColor.None)
            {
                errorMessage = $"Jogador {player.clientId} não escolheu cor!";
                Debug.LogError($" {errorMessage}");
                return;
            }
        }

        // Se todas as validações passarem
        NetworkManager.Singleton.SceneManager.LoadScene("Ludo", LoadSceneMode.Single);
    }

    // Atualiza UI com cores disponíveis
    private void Update()
    {
        if (!IsClient) return;

        var coresDisponiveis = PlayerDataManager.Instance.GetAvailableColors();
        botaoVermelho.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.red);
        botaoAzul.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.blue);
        botaoVerde.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.green);
        botaoAmarelo.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.yellow);
    }
}