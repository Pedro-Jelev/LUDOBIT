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
    public int precoDoPacote = 100;

    [Header("Referências UI (Legacy)")]
    public Text textoDeFeedback;
    public Button botaoComprar;

    private string urlApiCompra = "https://ludobit.onrender.com/api/comprar_pacote"; // Lembre-se de usar seu IP real se necessário

    public void IniciarProcessoDeCompra()
    {
        StartCoroutine(ComprarPacoteCoroutine());
    }

    private IEnumerator ComprarPacoteCoroutine()
    {
        if (botaoComprar != null) botaoComprar.interactable = false;
        if (textoDeFeedback != null) textoDeFeedback.text = "Processando...";

        // Pega o ID do jogador que fez o login
        int idJogadorLogado = PlayerData.Instance.ID_Jogador;

        // Cria uma instância da nossa classe de dados ANINHADA
        DadosCompra dados = new DadosCompra
        {
            ID_Jogador = idJogadorLogado,
            ID_Pacote = idPacoteParaComprar,
            forma_pagamento = formaDePagamento,
            preco = precoDoPacote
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
                    if (textoDeFeedback != null) textoDeFeedback.text = "Erro: " + erro.erro;
                }
                catch
                {
                    if (textoDeFeedback != null) textoDeFeedback.text = "Erro de conexão.";
                }
            }
            else
            {
                Debug.Log("Resposta recebida: " + request.downloadHandler.text);
                RespostaCompra resposta = JsonUtility.FromJson<RespostaCompra>(request.downloadHandler.text);
                if (textoDeFeedback != null)
                {
                    textoDeFeedback.text = resposta.mensagem;
                }
            }
        }

        if (botaoComprar != null) botaoComprar.interactable = true;
    }
}