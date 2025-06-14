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
    public Transform containerPanel;

    void Start()
    {
        StartCoroutine(CarregarLoja());
    }

    public IEnumerator CarregarLoja()
    {
        idJogador = PlayerData.Instance.ID_Jogador;
        // Limpa o painel antes de carregar novos itens para evitar duplicatas
        foreach (Transform child in containerPanel)
        {
            Destroy(child.gameObject);
        }

        using (UnityWebRequest request = UnityWebRequest.Get(apiUrl + idJogador))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Erro ao carregar loja: " + request.error);
                yield break;
            }

            PacotesResponse data = JsonUtility.FromJson<PacotesResponse>(request.downloadHandler.text);

            if (data == null || data.pacotes_disponiveis == null)
            {
                Debug.LogError("Erro ao desserializar o JSON da loja ou a lista está vazia.");
                yield break;
            }
            
            // Filtra e cria os itens da loja
            foreach (Pacote pacote in data.pacotes_disponiveis)
            {
                string nomeSkin = pacote.Nome;

                // Filtro 2: O nome é nulo, vazio ou "Standard"? Se sim, não lista.
                if (string.IsNullOrEmpty(nomeSkin) || nomeSkin.Equals("Standard", System.StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log($"Pulando pacote ID {pacote.ID_Pacote} porque é uma skin padrão ou inválida.");
                    continue; // Pula para o próximo pacote
                }

                // Se o pacote passou por todos os filtros, então manda criar o item.
                CriarItemLoja(pacote);
            }
        }
    }

    void CriarItemLoja(Pacote pacote)
    {
        // Agora podemos confiar que 'pacote.Nome' é válido e não é "Standard".
        string nomeSkin = pacote.Nome;

        // Usa o método que não tem fallback para garantir que o asset da thumbnail exista.
        Sprite sprite = SkinManager.TryLoadSkinThumbnail(nomeSkin, out bool success);

        // Se o sprite não foi carregado com sucesso (asset faltando), não cria o item.
        if (!success)
        {
            // O Log de aviso já é feito dentro do TryLoadSkinThumbnail.
            return;
        }

        // Instancia o prefab do item.
        GameObject novoItemObj = Instantiate(prefabItemLoja, containerPanel);
        ItemLojaUI itemUI = novoItemObj.GetComponent<ItemLojaUI>();

        if (itemUI != null)
        {
            // Delega toda a configuração visual e de dados para o próprio item.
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