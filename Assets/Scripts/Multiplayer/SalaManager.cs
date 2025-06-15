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
    [Tooltip("URL base da API de inventário. Deve terminar com uma barra '/'.")]
    [SerializeField] private string apiUrlBase = "https://ludobit.onrender.com/api/inventario/";
    [Tooltip("Painel de UI para mostrar 'Carregando...' durante a chamada da API.")]
    [SerializeField] private GameObject loadingPanel;

    [Header("Botões de Cor")]
    public Button botaoVermelho;
    public Button botaoAzul;
    public Button botaoVerde;
    public Button botaoAmarelo;
    
    [Header("Botão Jogar")]
    public Button botaoJogar;
    
    [Header("Seleção de Skin (Carrossel)")]
    public Image skinThumbnailImage;
    public Button botaoSkinAnterior;
    public Button botaoSkinProxima;
    
    // Esta lista agora será preenchida pela API. Começa vazia.
    private List<string> availableSkinNames = new List<string>();
    private int currentSkinIndex = 0;
    private string selectedSkinName;

    // A função Start é chamada uma vez quando o script é habilitado.
    private void Start()
    {
        // Configura os listeners (ações) de todos os botões da cena
        botaoVermelho.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.red));
        botaoAzul.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.blue));
        botaoVerde.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.green));
        botaoAmarelo.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.yellow));

        botaoJogar.onClick.AddListener(ValidarEJogar);

        botaoSkinAnterior.onClick.AddListener(SelecionarSkinAnterior);
        botaoSkinProxima.onClick.AddListener(SelecionarSkinProxima);

        // Desativa a UI do carrossel por padrão, até termos os dados do servidor
        botaoSkinAnterior.interactable = false;
        botaoSkinProxima.interactable = false;

        // Inicia o processo principal: carregar o inventário do jogador pela internet
        StartCoroutine(CarregarInventarioDoJogador());
    }

    // Coroutine que faz a chamada de rede sem travar o jogo
    private IEnumerator CarregarInventarioDoJogador()
    {
        // Pega o PlayerData singleton (que guarda os dados da conta após o login)
        var accountData = PlayerData.Instance; 
        if (accountData == null)
        {
            Debug.LogError("FATAL: PlayerData (Singleton) não foi encontrado! Não é possível carregar inventário.");
            yield break; // Interrompe a execução se não houver dados do jogador
        }

        if (loadingPanel != null) loadingPanel.SetActive(true);

        // Monta a URL final com o ID do jogador
        string urlFinal = apiUrlBase + accountData.ID_Jogador;

        // Faz a requisição para a API
        using (UnityWebRequest request = UnityWebRequest.Get(urlFinal))
        {
            yield return request.SendWebRequest(); // Aguarda a resposta do servidor

            if (loadingPanel != null) loadingPanel.SetActive(false);

            // --- LÓGICA PRINCIPAL ---
            if (request.result == UnityWebRequest.Result.Success)
            {
                // SE A API RESPONDEU COM SUCESSO
                string jsonResponse = request.downloadHandler.text;
                InventarioApiResponse response = JsonUtility.FromJson<InventarioApiResponse>(jsonResponse);

                if (response != null && response.pacotes_comprados != null)
                {
                    // Limpa a lista e preenche com os nomes dos pacotes vindos da API
                    availableSkinNames.Clear();
                    foreach (var pacote in response.pacotes_comprados)
                    {
                        // Aqui, usamos o nome do pacote retornado pela API
                        availableSkinNames.Add(pacote.Nome);
                    }

                    // Garante que a skin "Standard" (Padrão) sempre exista na lista de opções
                    if (!availableSkinNames.Contains("Standard"))
                    {
                        availableSkinNames.Insert(0, "Standard");
                    }
                    
                    InicializarDisplayCarrossel();
                }
            }
            else
            {
                // PLANO B: SE A API FALHOU (Ex: Erro 500)
                Debug.LogError($"Erro ao buscar inventário: {request.error}. Usando apenas skin Padrão.");
                availableSkinNames.Clear();
                availableSkinNames.Add("Standard");
                InicializarDisplayCarrossel();
            }
        }
    }

    // Função chamada após a lista de skins ser definida (seja por sucesso ou falha da API)
    private void InicializarDisplayCarrossel()
    {
        if (availableSkinNames.Count > 0)
        {
            // Ativa os botões apenas se houver mais de uma skin para navegar
            botaoSkinAnterior.interactable = availableSkinNames.Count > 1;
            botaoSkinProxima.interactable = availableSkinNames.Count > 1;
            
            // Define a skin inicial como a primeira da lista.
            // Uma melhoria futura seria ler o ID da skin equipada e encontrar o nome correspondente.
            currentSkinIndex = 0; 
            AtualizarDisplaySkin();
        }
        else
        {
            Debug.LogError("[SalaManager] Nenhuma skin disponível para exibir!");
            if (skinThumbnailImage != null) skinThumbnailImage.gameObject.SetActive(false);
        }
    }
    
    // --- Funções Originais do Multiplayer (Não foram alteradas) ---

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
        if (availableSkinNames.Count == 0 || currentSkinIndex < 0 || currentSkinIndex >= availableSkinNames.Count) return;

        selectedSkinName = availableSkinNames[currentSkinIndex];
        if (skinThumbnailImage != null)
        {
            // Assume que existe um SkinManager para carregar a imagem. Esta parte não foi alterada.
            skinThumbnailImage.sprite = SkinManager.LoadSkinThumbnail(selectedSkinName);
        }
    }

    private void RegistrarCor(PlayerDataManager.PlayerColor cor)
    {
        //if (!IsClient) return;
    
        string skinParaRegistrar = string.IsNullOrEmpty(selectedSkinName) ? "Standard" : selectedSkinName;
        Debug.Log($"[REGISTRARCOR] COR: {cor}, SKIN: {skinParaRegistrar}");
        PlayerDataManager.Instance.RequestPlayerRegistration(cor, skinParaRegistrar);
    }

    private void ValidarEJogar()
    {
        if (!IsServer) return;
        // Validações...
        NetworkManager.Singleton.SceneManager.LoadScene("Ludo", LoadSceneMode.Single);
    }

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