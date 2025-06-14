using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;

public class ListaManager : MonoBehaviour
{
    [Header("Configuração da API")]
    public string apiUrl = "https://ludobit.onrender.com/api/loja/";
    public int idJogador;

    [Header("Configuração da Loja")]
    public GameObject prefabItemLoja;
<<<<<<< Updated upstream
    public Transform containerPanel;  // Arraste aqui seu "Panel" da Hierarchy
=======
    public Transform containerPanel;

    // Usar HashSet para buscas O(1) é mais performático que List/Array para .Contains()
    private static readonly HashSet<int> allowedIds = new HashSet<int> { 19, 20, 21 };
>>>>>>> Stashed changes

    void Start()
    {
        StartCoroutine(CarregarLoja());
    }

    IEnumerator CarregarLoja()
    {
        idJogador = PlayerData.Instance.ID_Jogador;
        using (UnityWebRequest request = UnityWebRequest.Get(apiUrl + idJogador))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Erro ao carregar loja: " + request.error);
                yield break;
            }

            PacotesResponse data = JsonUtility.FromJson<PacotesResponse>(request.downloadHandler.text);
            Debug.Log($"Encontrados antes do Destroy: {data.pacotes_disponiveis.Count} pacotes, para o jogador: {idJogador}");
            if (data == null || data.pacotes_disponiveis == null)
            {
                Debug.LogError("Erro ao desserializar o JSON da loja.");
                yield break;
            }

            foreach (Transform child in containerPanel)
            {
                Destroy(child.gameObject);
            }

<<<<<<< Updated upstream

        foreach (Pacote pacote in data.pacotes_disponiveis)
            CriarItemLoja(pacote);
=======
            // --- LÓGICA DE FILTRAGEM ATUALIZADA ---
            Debug.Log($"Encontrados: {data.pacotes_disponiveis.Count} pacotes.");
            foreach (Pacote pacote in data.pacotes_disponiveis)
            {
                string nomeSkin = pacote.Nome;

                // Filtro 2: O nome é nulo, vazio ou "Standard"?
                if (string.IsNullOrEmpty(nomeSkin) || nomeSkin.Equals("Standard", System.StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log($"Pulando pacote ID {pacote.ID_Pacote} porque é uma skin padrão ou inválida.");
                    continue; // Pula para o próximo pacote
                }

                // Se o pacote passou por todos os filtros, então criamos o item.
                CriarItemLoja(pacote);
            }
        }
>>>>>>> Stashed changes
    }

    void CriarItemLoja(Pacote pacote)
    {
        // Agora podemos confiar que 'pacote.Nome' é válido e não é "Standard".
        string nomeSkin = pacote.Nome;

        // Usamos o método que não tem fallback para garantir que o asset exista.
        Sprite sprite = SkinManager.TryLoadSkinThumbnail(nomeSkin, out bool success);

        // Se o sprite não foi carregado com sucesso (asset faltando), não cria o item.
        if (!success)
        {
            // O Log de erro já é feito dentro do TryLoadSkinThumbnail.
            return;
        }

        // Instancia e inicializa o item da loja.
        GameObject novoItemObj = Instantiate(prefabItemLoja, containerPanel);
        ItemLojaUI itemUI = novoItemObj.GetComponent<ItemLojaUI>();

<<<<<<< Updated upstream
        // --- NOVA PARTE: Definindo o pre�o e o �cone ---
        Text precoTxt = novoItem.transform.Find("PrecoTxt").GetComponent<Text>();
        GameObject moedaIcon = novoItem.transform.Find("MoedaIcon").gameObject;
        GameObject gemaIcon = novoItem.transform.Find("GemaIcon").gameObject;

        if (pacote.ValorMoedas > 0)
=======
        if (itemUI != null)
>>>>>>> Stashed changes
        {
            itemUI.Inicializar(pacote, sprite);
        }
        else
        {
            Debug.LogError($"O prefab '{prefabItemLoja.name}' não contém o script 'ItemLojaUI'.");
            Destroy(novoItemObj);
        }
    }

    [System.Serializable]
    public class PacotesResponse
    {
        public int ID_Jogador;
        public int total_disponiveis;
        public List<Pacote> pacotes_disponiveis;
    }
}