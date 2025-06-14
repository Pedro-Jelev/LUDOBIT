using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;

// Este script atua como um serviço central de compras.
// Deve existir em um único objeto na cena (ex: um objeto "_Managers").
public class LojaManager : MonoBehaviour
{
    [Header("Configuração da API")]
    [SerializeField] private string urlApiCompra = "https://ludobit.onrender.com/api/comprar_pacote";

    [Header("Referências UI de Feedback")]
    [Tooltip("Um texto na tela para mostrar o status da compra, ex: 'Comprando...'")]
    public Text textoDeStatus; // Opcional, mas recomendado

    // Trava para evitar que o jogador clique para comprar vários itens ao mesmo tempo.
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

        StartCoroutine(ComprarPacoteCoroutine(itemSelecionado));
    }

    private IEnumerator ComprarPacoteCoroutine(ItemLojaUI item)
    {
        compraEmAndamento = true;
        if (textoDeStatus != null) textoDeStatus.text = "Processando compra...";

        // Pega o ID do jogador (assumindo que você tem um PlayerData Singleton).
        // Se seu script de dados do jogador tiver outro nome, ajuste aqui.
        int idJogadorLogado = PlayerData.Instance.ID_Jogador;

        // --- LÓGICA DE COMPRA MODIFICADA: Força a compra a ser sempre em GEMAS ---
        // Isso garante que a lógica de compra seja consistente com a exibição visual.
        string formaDePagamento = "gema";
        int preco = item.PrecoGemas;
        
        // Cria o corpo do JSON com os dados dinâmicos do item clicado.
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
                string rawError = request.downloadHandler.text;
                Debug.LogError($"Erro na requisição: {request.error} | Resposta: {rawError}");
                RespostaErro erro = JsonUtility.FromJson<RespostaErro>(rawError);
                if (textoDeStatus != null) textoDeStatus.text = "Erro: " + (erro?.erro ?? "Falha na comunicação.");
            }
            else
            {
                string rawResponse = request.downloadHandler.text;
                Debug.Log("Resposta recebida: " + rawResponse);
                RespostaCompra resposta = JsonUtility.FromJson<RespostaCompra>(rawResponse);
                if (textoDeStatus != null) textoDeStatus.text = resposta.mensagem;

                // TODO: Chamar um método para atualizar a UI do jogador com o novo saldo de gemas!
                // Ex: UIManager.Instance.AtualizarSaldoDeGemas(resposta.saldo_restante);
            }
        }

        compraEmAndamento = false;
    }

    // --- CLASSES DE DADOS PARA A API ---
    // (É uma boa prática movê-las para seus próprios arquivos .cs se forem usadas em outros lugares)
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
        public float saldo_restante;
    }

    [System.Serializable]
    public class RespostaErro {
        public string erro;
    }
}