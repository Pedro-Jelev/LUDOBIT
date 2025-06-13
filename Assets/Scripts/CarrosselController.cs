using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking; // Essencial para chamadas de rede
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class CarrosselController : MonoBehaviour
{
    [Header("Configurações da API")]
    [SerializeField] private string apiUrlBase = "http://seu-servidor.com/api/inventario/"; // Coloque a URL base do seu servidor aqui

    [Header("Referências da Interface")]
    [SerializeField] private Image skinDisplayImage;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Text skinNameText;
    [SerializeField] private GameObject loadingPanel; // (Opcional) Um painel que mostra "Carregando..."

    // Esta lista conterá APENAS as skins que o jogador possui, vindo da API.
    private List<PacoteComprado> skinsDisponiveis = new List<PacoteComprado>();
    private int indiceAtualNoCarrossel = 0;

    void Start()
    {
        // Começa o processo de busca do inventário
        StartCoroutine(CarregarInventarioDoJogador());
    }

    private IEnumerator CarregarInventarioDoJogador()
    {
        if (PlayerData.Instance == null)
        {
            Debug.LogError("PlayerData não encontrado! Não é possível carregar o inventário.");
            yield break; // Interrompe a execução da rotina
        }

        if (loadingPanel != null) loadingPanel.SetActive(true);

        int idJogador = PlayerData.Instance.ID_Jogador;
        string urlFinal = apiUrlBase + idJogador; // Monta a URL completa, ex: http://.../api/inventario/123

        using (UnityWebRequest request = UnityWebRequest.Get(urlFinal))
        {
            yield return request.SendWebRequest(); // Aguarda a resposta da rede

            if (loadingPanel != null) loadingPanel.SetActive(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Sucesso! A resposta do servidor está em request.downloadHandler.text
                string jsonResponse = request.downloadHandler.text;
                InventarioApiResponse response = JsonUtility.FromJson<InventarioApiResponse>(jsonResponse);

                if (response != null && response.pacotes_comprados != null)
                {
                    skinsDisponiveis = response.pacotes_comprados;
                    // Adiciona a skin padrão manualmente, pois ela é grátis e pode não vir da tabela de Compras
                    if (!skinsDisponiveis.Any(p => p.ID_Pacote == 0))
                    {
                        skinsDisponiveis.Insert(0, new PacoteComprado { ID_Pacote = 0, NomePacote = "Standart" });
                    }

                    InicializarCarrossel();
                }
            }
            else
            {
                // Erro na chamada
                Debug.LogError($"Erro ao buscar inventário: {request.error}");
                // Poderíamos mostrar uma mensagem de erro para o jogador aqui
            }
        }
    }

    private void InicializarCarrossel()
    {
        if (skinsDisponiveis.Count == 0)
        {
            Debug.LogWarning("Nenhuma skin encontrada para este jogador.");
            return;
        }

        // Define a skin inicial como a que está equipada
        int idEquipado = PlayerData.Instance.ID_Peao_Equipado;
        indiceAtualNoCarrossel = skinsDisponiveis.FindIndex(skin => skin.ID_Pacote == idEquipado);

        if (indiceAtualNoCarrossel == -1) indiceAtualNoCarrossel = 0;

        // Configura os botões
        nextButton.onClick.AddListener(ProximaSkin);
        previousButton.onClick.AddListener(SkinAnterior);

        if (skinsDisponiveis.Count > 1)
        {
            nextButton.interactable = true;
            previousButton.interactable = true;
        }
        else
        {
            nextButton.interactable = false;
            previousButton.interactable = false;
        }

        MostrarSkinAtual();
    }

    public void ProximaSkin()
    {
        indiceAtualNoCarrossel = (indiceAtualNoCarrossel + 1) % skinsDisponiveis.Count;
        MostrarSkinAtual();
    }

    public void SkinAnterior()
    {
        indiceAtualNoCarrossel--;
        if (indiceAtualNoCarrossel < 0)
        {
            indiceAtualNoCarrossel = skinsDisponiveis.Count - 1;
        }
        MostrarSkinAtual();
    }

    private void MostrarSkinAtual()
    {
        PacoteComprado skinAtual = skinsDisponiveis[indiceAtualNoCarrossel];

        // O nome do pacote agora vem da API (ex: "Harry Potter")
        string nomeDaSkin = skinAtual.NomePacote;
        // Montamos o caminho da thumbnail no Resources baseado no nome do pacote
        string caminhoDaThumbnail = $"Skins/{nomeDaSkin}/Thumbnail/{nomeDaSkin}_Thumbnail";

        Sprite thumbnailSprite = Resources.Load<Sprite>(caminhoDaThumbnail);

        if (thumbnailSprite != null)
        {
            skinDisplayImage.sprite = thumbnailSprite;
        }
        else
        {
            Debug.LogError($"Não foi possível encontrar a thumbnail no caminho: {caminhoDaThumbnail}. Verifique se o nome do arquivo/pasta está correto.");
        }

        if (skinNameText != null)
        {
            skinNameText.text = nomeDaSkin;
        }
    }
}