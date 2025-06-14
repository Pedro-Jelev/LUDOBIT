using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

public class PacoteCompraManager : MonoBehaviour
{
    public static PacoteCompraManager Instance { get; private set; }

    [SerializeField] private string apiUrl = "https://ludobit.onrender.com/api/comprar_pacote";

    [Header("Pop-up de erro")]
    [SerializeField] private PopUp popUpErro;

    public int idPacote;
    public string tipo;
    public int preco;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void ComprarPacote(int idPacote, string formaPagamento, int preco)
    {
        if (PlayerData.Instance == null || PlayerData.Instance.ID_Jogador <= 0)
        {
            Debug.LogError("Jogador inválido ou não carregado.");
            if (popUpErro != null) popUpErro.ShowPopup();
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
            request.timeout = 15;

            Debug.Log("[CompraPacote] Enviando dados: " + json);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[CompraPacote] Sucesso: " + request.downloadHandler.text);

                if (formaPagamento == "moeda")
                    PlayerData.Instance.Moedas -= preco;
                else
                    PlayerData.Instance.Gemas -= preco;

                PlayerUI playerUI = FindObjectOfType<PlayerUI>();
                if (playerUI != null) playerUI.AtualizarUI();
            }
            else
            {
                Debug.LogError($"[CompraPacote] Erro: {request.responseCode} - {request.error}");

                string resposta = request.downloadHandler != null ? request.downloadHandler.text : "Nenhuma resposta.";

                Debug.LogError($"[CompraPacote] Corpo da resposta: {resposta}");

                if (popUpErro != null) popUpErro.ShowPopup();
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
