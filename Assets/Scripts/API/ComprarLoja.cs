using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;

public class LojaManager : MonoBehaviour
{
   
    [System.Serializable]
    public class DadosCompra
    {
        public int ID_Jogador;
        public int ID_Pacote;
        public string forma_pagamento;
        public int preco;
    }

    [System.Serializable]
    public class RespostaCompra
    {
        public string mensagem;
        public float saldo_restante;
    }

    [System.Serializable]
    public class RespostaErro
    {
        public string erro;
    }
    // =============================================================


    [Header("Configurações do Pacote")]
    public int idPacoteParaComprar = 1;
    public string formaDePagamento = "moeda";
    public Text textoPreco; // Ou public TextMeshProUGUI textoPreco;
    public int precoDoPacote;

    [Header("Referências UI (Legacy)")]
    public Button botaoComprar;

    private string urlApiCompra = "https://ludobit.onrender.com/api/comprar_pacote"; // Lembre-se de usar seu IP real se necessário

    void Start()
    {
        // Converte o texto para int e armazena na variável
        if (textoPreco != null)
        {
            precoDoPacote = int.Parse(textoPreco.text);
        }
        else
        {
            Debug.LogError("A referência ao texto do preço não foi definida no Inspector!");
        }
    }

    public void IniciarProcessoDeCompra()
    {
        StartCoroutine(ComprarPacoteCoroutine());
    }

    private IEnumerator ComprarPacoteCoroutine()
    {
        if (botaoComprar != null) botaoComprar.interactable = false;

        // Pega o ID do jogador que fez o login
        int idJogadorLogado = PlayerData.Instance.ID_Jogador;
        int idPacote = ItemLojaData.Instance.IdPacote;
        int precoPacote = ItemLojaData.Instance.Preco;


        // Cria uma instância da nossa classe de dados ANINHADA
        DadosCompra dados = new DadosCompra
        {
            ID_Jogador = idJogadorLogado,
            ID_Pacote = idPacote,
            forma_pagamento = formaDePagamento,
            preco = precoPacote
        };

        string corpoJson = JsonUtility.ToJson(dados);

        using (UnityWebRequest request = new UnityWebRequest(urlApiCompra, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(corpoJson);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Erro na requisição: " + request.error);
                try
                {
                    RespostaErro erro = JsonUtility.FromJson<RespostaErro>(request.downloadHandler.text);
                }
                catch
                {
                    //TODO CATCH
                }
            }
            else
            {
                Debug.Log("Resposta recebida: " + request.downloadHandler.text);
                RespostaCompra resposta = JsonUtility.FromJson<RespostaCompra>(request.downloadHandler.text);
            }
        }

        if (botaoComprar != null) botaoComprar.interactable = true;
    }
}