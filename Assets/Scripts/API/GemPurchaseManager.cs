using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class GemPurchaseManager : MonoBehaviour
{

    public static GemPurchaseManager Instance { get; private set; }

    [Header("Configurações")]
    [SerializeField] private string apiUrl = "https://ludobit.onrender.com/api/comprar_gemas";

    private void Awake()
    {
        // Singleton simples
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    public void ComprarGemas(int quantidade)
    {
        Debug.Log($"[GemPurchaseManager] Tentando comprar {quantidade} gemas...");

        if (PlayerData.Instance == null)
        {
            Debug.LogError("[GemPurchaseManager] PlayerData.Instance está nulo!");
            return;
        }

        if (PlayerData.Instance.ID_Jogador <= 0)
        {
            Debug.LogError("[GemPurchaseManager] ID do jogador inválido!");
            return;
        }

        if (quantidade <= 0)
        {
            Debug.LogWarning("[GemPurchaseManager] Quantidade de gemas deve ser maior que zero.");
            return;
        }

        Debug.Log($"[GemPurchaseManager] Enviando requisição para comprar gemas...");
        StartCoroutine(EnviarCompraGemas(PlayerData.Instance.ID_Jogador, quantidade));
    }

    private IEnumerator EnviarCompraGemas(int jogadorId, int quantidade)
    {
        CompraGemasRequest dados = new CompraGemasRequest
        {
            ID_Jogador = jogadorId,
            quantidade = quantidade
        };

        string json = JsonUtility.ToJson(dados);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(json);

        Debug.Log($"[GemPurchaseManager] JSON enviado: {json}");

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[GemPurchaseManager] Requisição concluída com sucesso.");
                Debug.Log($"[GemPurchaseManager] Resposta do servidor: {request.downloadHandler.text}");

                // Atualização local das gemas
                PlayerData.Instance.Gemas += quantidade;
                Debug.Log($"[GemPurchaseManager] Gemas atualizadas localmente: {PlayerData.Instance.Gemas}");

                PlayerUI playerUI = FindObjectOfType<PlayerUI>();
                if (playerUI != null)
                {
                    playerUI.AtualizarUI();
                }
                else
                {
                    Debug.LogWarning("PlayerUI não encontrado na cena.");
                }
            }
            else
            {
                Debug.LogError($"[GemPurchaseManager] Erro na requisição: {request.responseCode} - {request.error}");
                Debug.LogError($"[GemPurchaseManager] Corpo da resposta: {request.downloadHandler.text}");
            }
        }
    }

    [System.Serializable]
    private class CompraGemasRequest
    {
        public int ID_Jogador;
        public int quantidade;
    }
}
