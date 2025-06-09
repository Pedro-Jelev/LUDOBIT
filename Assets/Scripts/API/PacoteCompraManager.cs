using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

public class PacoteCompraManager : MonoBehaviour
{
    [SerializeField] private string apiUrl = "https://ludobit.onrender.com/api/comprar_pacote";

    public int idPacote;
    public string tipo;
    public int preco;

    // Esta função pode ser usada no botão
    public void ComprarPacoteMoedasExemplo()
    {
        ComprarPacote(idPacote, tipo, preco);
    }

    public void ComprarPacote(int idPacote, string formaPagamento, int preco)
    {
        if (PlayerData.Instance == null || PlayerData.Instance.ID_Jogador <= 0)
        {
            Debug.LogError("Jogador inválido ou não carregado.");
            return;
        }

        StartCoroutine(ComprarPacoteCoroutine(
            PlayerData.Instance.ID_Jogador, idPacote, formaPagamento.ToLower(), preco));
    }

    private IEnumerator ComprarPacoteCoroutine(int jogadorId, int idPacote, string formaPagamento, int preco)
    {
        CompraPacoteRequest compra = new CompraPacoteRequest
        {
            ID_Jogador = jogadorId,
            ID_Pacote = idPacote,
            forma_pagamento = formaPagamento,
            preco = preco
        };

        string json = JsonUtility.ToJson(compra);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 15; // 15 segundos

            Debug.Log("[CompraPacote] Enviando dados: " + json);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[CompraPacote] Sucesso: " + request.downloadHandler.text);

                // Atualiza o saldo local
                if (formaPagamento == "moeda")
                    PlayerData.Instance.Moedas -= preco;
                else
                    PlayerData.Instance.Gemas -= preco;

                // Atualiza a UI
                PlayerUI playerUI = FindObjectOfType<PlayerUI>();
                if (playerUI != null) playerUI.AtualizarUI();
            }
            else
            {
                Debug.LogError($"[CompraPacote] Erro: {request.responseCode} - {request.error}");

                if (request.downloadHandler != null)
                    Debug.LogError($"[CompraPacote] Corpo da resposta: {request.downloadHandler.text}");
                else
                    Debug.LogError("[CompraPacote] Nenhuma resposta recebida.");
            }
        }
    }

    [System.Serializable]
    private class CompraPacoteRequest
    {
        public int ID_Jogador;
        public int ID_Pacote;
        public string forma_pagamento;
        public int preco;
    }
}