using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class ListaManager : MonoBehaviour
{
    public string apiUrl = "https://ludobit.onrender.com/api/loja/";
    public int idJogador = 2;
    public GameObject prefabItemLoja;
    public Transform containerPanel;  // Arraste aqui seu "Panel" da Hierarchy
    private static readonly int[] allowedIds = { 17, 19, 20, 21 };

    void Start()
    {

        // LISTAGEM MANUAL INICIO
        /*
        List<Pacote> listaTeste = new List<Pacote>
    {
        new Pacote { ID_Pacote = 19, NomePacote = "StarWars", ValorMoedas = 0, ValorGemas = 1000, EhGratis = false },
        new Pacote { ID_Pacote = 20, NomePacote = "HarryPotter", ValorMoedas = 0, ValorGemas = 600, EhGratis = false },
        new Pacote { ID_Pacote = 21, NomePacote = "Jungle", ValorMoedas = 250, ValorGemas = 0, EhGratis = true },
    };

        foreach (Pacote pacote in listaTeste)
        {
            CriarItemLoja(pacote);
        }
        // FIM LISTAGEM MANUAL
        */

        // CHAMADA NA API
        StartCoroutine(CarregarLoja());

        // CHAMADA MANUAL
        //TesteInstanciarVariosItens();
    }
    void TesteInstanciarVariosItens()
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject novoItem = Instantiate(prefabItemLoja, containerPanel);

            // Só pra diferenciar visualmente cada item:
            Image img = novoItem.transform.Find("ImgPacote").GetComponent<Image>();
            img.color = new Color(Random.value, Random.value, Random.value);
        }
    }

    IEnumerator CarregarLoja()
    {
        UnityWebRequest request = UnityWebRequest.Get(apiUrl + idJogador);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Erro ao carregar loja: " + request.error);
            yield break;
        }


        // desserializa diretamente o objeto enviado pela API
        PacotesResponse data = JsonUtility.FromJson<PacotesResponse>(request.downloadHandler.text);


        foreach (Pacote pacote in data.pacotes_disponiveis)
        {
            // se o ID não estiver na lista, pula este pacote
            if (!allowedIds.Contains(pacote.ID_Pacote))
                continue;

            CriarItemLoja(pacote);
        }
    }

    void CriarItemLoja(Pacote pacote)
    {
        string nomeSkin = ObterNomeSkin(pacote.ID_Pacote);
        string caminho = $"Skins/{nomeSkin}/Thumbnail/Thumbnail";
        Sprite sprite = Resources.Load<Sprite>(caminho);

        if (sprite == null)
        {
            Debug.LogWarning($"Sprite não encontrado para: {nomeSkin}");
            return;
        }

        GameObject novoItem = Instantiate(prefabItemLoja, containerPanel);
        novoItem.transform.Find("ImgPacote").GetComponent<Image>().sprite = sprite;


        //PREENCHENDO IdPacote ao instanciar
        var data = novoItem.transform.Find("CompraManager")  // ou "Dados", dependendo de onde colocou
                           .GetComponent<ItemLojaData>();
        if (data != null) { 
            data.IdPacote = pacote.ID_Pacote;
            data.Preco = pacote.ValorGemas;

        }
        // --- NOVA PARTE: Definindo o preço e o ícone ---
        Text precoTxt = novoItem.transform.Find("PrecoTxt").GetComponent<Text>();
        GameObject moedaIcon = novoItem.transform.Find("MoedaIcon").gameObject;
        GameObject gemaIcon = novoItem.transform.Find("GemaIcon").gameObject;

        if (pacote.ValorMoedas > 0)
        {
            precoTxt.text = pacote.ValorMoedas.ToString();
            moedaIcon.SetActive(true);
            gemaIcon.SetActive(false);
        }
        else if (pacote.ValorGemas > 0)
        {
            precoTxt.text = pacote.ValorGemas.ToString();
            moedaIcon.SetActive(false);
            gemaIcon.SetActive(true);
        }
        else
        {
            precoTxt.text = "";
            moedaIcon.SetActive(false);
            gemaIcon.SetActive(false);
        }
    }

    string ObterNomeSkin(int idPacote)
    {
        switch (idPacote)
        {
            case 19: return "StarWars";
            case 20: return "HarryPotter";
            case 21: return "Jungle";
            default: return "Standard";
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
