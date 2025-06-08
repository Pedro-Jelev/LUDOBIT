using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class LoginManager : MonoBehaviour
{
    [Header("Configurações")]
    [SerializeField] private string apiUrl = "https://ludobit.onrender.com/api/login";
    [SerializeField] private string sceneToLoad = "HomePage";

    [Header("Referências UI")]
    [SerializeField] private InputField emailInput;
    [SerializeField] private InputField passwordInput;

    [Header("Pop-up de erro")]
    [SerializeField] private PopUp popUp;

    public void AttemptLogin()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowPopup("Preencha todos os campos");
            return;
        }

        StartCoroutine(LoginCoroutine(email, password));
    }

    private IEnumerator LoginCoroutine(string email, string password)
    {
        // 1. Criar o objeto JSON CORRETAMENTE
        LoginRequestData requestData = new LoginRequestData
        {
            email = email,
            senha = password
        };

        string jsonData = JsonUtility.ToJson(requestData);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(jsonData);

        Debug.Log("JSON sendo enviado: " + jsonData);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("Resposta completa: " + request.downloadHandler.text);

                if (!string.IsNullOrEmpty(request.downloadHandler.text) && request.downloadHandler.text != "{}")
                {
                    PlayerData.Instance.LoadData(request.downloadHandler.text);

                    if (PlayerData.Instance.ID_Jogador > 0)
                    {
                        SceneManager.LoadScene(sceneToLoad);
                    }
                    else
                    {
                        ShowPopup("Falha ao carregar dados do jogador");
                    }
                }
                else
                {
                    ShowPopup("Resposta inválida do servidor");
                }
            }
            else
            {
                HandleError(request);
            }
        }
    }

    private void HandleError(UnityWebRequest request)
    {
        string errorMessage = request.responseCode switch
        {
            400 => "Dados inválidos",
            401 => "Credenciais incorretas",
            415 => "Formato de dados não suportado",
            _ => $"Erro: {request.error}"
        };
        ShowPopup(errorMessage);
    }

    private void ShowPopup(string message)
    {
        Debug.LogWarning("Pop-up: " + message); // opcional
        if (popUp != null)
        {
            popUp.ShowPopup(); // Aqui você pode passar a `message` caso queira exibir no popup.
        }
        else
        {
            Debug.LogError("PopUp não está atribuído no inspetor!");
        }
    }

    [System.Serializable]
    private class LoginRequestData
    {
        public string email;
        public string senha;
    }
}
