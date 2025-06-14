using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;

// Este script agora atua como um serviço central de compras.
// Ele deve existir em um único objeto na cena (ex: um objeto "Managers").
public class LojaManager : MonoBehaviour
{
    // --- CLASSES DE DADOS PARA A API ---
    [System.Serializable]
    public class DadosCompra {
        public int ID_Jogador;
        public int ID_Pacote;
        public string forma_pagamento;
        public int preco;
    }

    [System.Serializable]
    public class RespostaCompra {
        public string mensagem;
        public float saldo_restante_moedas; // Supondo que a API possa retornar ambos
        public float saldo_restante_gemas;
    }

    [System.Serializable]
    public class RespostaErro {
        public string erro;
    }
    // =============================================================

    [Header("Configuração da API")]
    [SerializeField] private string urlApiCompra = "https://ludobit.onrender.com/api/comprar_pacote";

    [Header("Referências UI de Feedback")]
    [Tooltip("Um texto na tela para mostrar o status da compra, ex: 'Comprando...'")]
    public Text textoDeStatus; // Opcional, mas recomendado

    // Evita que o jogador clique para comprar vários itens ao mesmo tempo.
    private bool compraEmAndamento = false;

    /// <summary>
    /// Ponto de entrada público para iniciar uma compra.
    /// É chamado pelo ItemLojaUI quando seu botão é clicado.
    /// </summary>
    /// <param name="itemSelecionado">O componente do item que o usuário quer comprar.</param>
    public void IniciarProcessoDeCompra(ItemLojaUI itemSelecionado)
    {
        if (compraEmAndamento)
        {
            Debug.LogWarning("Uma compra já está em andamento.");
            return;
        }

        if (itemSelecionado == null)
        {
            Debug.LogError("Tentativa de compra com um item nulo.");
            return;
        }

        // Inicia a coroutine que fará a chamada web.
        StartCoroutine(ComprarPacoteCoroutine(itemSelecionado));
    }

    private IEnumerator ComprarPacoteCoroutine(ItemLojaUI item)
    {
        compraEmAndamento = true;
        if (textoDeStatus != null) textoDeStatus.text = "Processando compra...";

        // --- PREPARAÇÃO DOS DADOS DINÂMICOS ---
        // Pega o ID do jogador (assumindo que você tem um PlayerData Singleton)
        int idJogadorLogado = PlayerData.Instance.ID_Jogador;

        // Determina o preço e a forma de pagamento baseado nos dados do item
        string formaDePagamento;
        int preco;

        if (item.PrecoMoedas > 0)
        {
            formaDePagamento = "moeda";
            preco = item.PrecoMoedas;
        }
        else if (item.PrecoGemas > 0)
        {
            formaDePagamento = "gema";
            preco = item.PrecoGemas;
        }
        else
        {
            // Lógica para item grátis, se aplicável.
            // Por enquanto, vamos apenas cancelar a compra se não houver preço.
            Debug.LogError("O item não tem um preço definido em Moedas ou Gemas.");
            compraEmAndamento = false;
            if (textoDeStatus != null) textoDeStatus.text = "Erro: item sem preço.";
            yield break;
        }
        
        // Cria o corpo do JSON com os dados dinâmicos do item clicado
        DadosCompra dados = new DadosCompra
        {
            ID_Jogador = idJogadorLogado,
            ID_Pacote = item.IdPacote,
            forma_pagamento = formaDePagamento,
            preco = preco
        };

        string corpoJson = JsonUtility.ToJson(dados);
        Debug.Log("Enviando para API: " + corpoJson);

        // --- CHAMADA À API ---
        using (UnityWebRequest request = new UnityWebRequest(urlApiCompra, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(corpoJson);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                // Tratamento de Erro
                string rawError = request.downloadHandler.text;
                Debug.LogError("Erro na requisição: " + request.error + " | Resposta: " + rawError);
                RespostaErro erro = JsonUtility.FromJson<RespostaErro>(rawError);
                if (textoDeStatus != null) textoDeStatus.text = "Erro: " + (erro?.erro ?? "Falha na comunicação.");
            }
            else
            {
                // Tratamento de Sucesso
                string rawResponse = request.downloadHandler.text;
                Debug.Log("Resposta recebida: " + rawResponse);
                RespostaCompra resposta = JsonUtility.FromJson<RespostaCompra>(rawResponse);
                if (textoDeStatus != null) textoDeStatus.text = resposta.mensagem;

                // TODO: Atualizar a UI do jogador com o novo saldo de moedas/gemas!
                // Ex: PlayerData.Instance.UpdateCurrency(resposta.saldo_restante_moedas, resposta.saldo_restante_gemas);
            }
        }

        compraEmAndamento = false;
    }
}