using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Collections;

public class RegisterManager : MonoBehaviour
{
    [Header("Configurações")]
    [SerializeField] private string apiUrl = "https://ludobit.onrender.com/api/registrar_usuario";
    [SerializeField] private string loginUrl = "https://ludobit.onrender.com/api/login";  // Rota de login
    [SerializeField] private string sceneToLoad = "HomePage";

    [Header("Referências UI")]
    [SerializeField] private InputField emailInput;
    [SerializeField] private InputField passwordInput;
    [SerializeField] private InputField nomeInput;

    [Header("Pop-up de erro")]
    [SerializeField] private PopUp popUp;


    [Header("Pop-up de sucesso")]
    [SerializeField] private PopUp popUpSucesso;

    public void RegistrarNovoUsuario()
    {
        string email = emailInput.text.Trim();
        string senha = passwordInput.text.Trim();
        string nome = nomeInput.text.Trim();

        if (string.IsNullOrEmpty(nome) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(senha))
        {
            Debug.LogError("Todos os campos são obrigatórios.");
            popUp.ShowPopup();
            return;
        }

        StartCoroutine(RegistrarCoroutine(nome, email, senha));
    }

    private IEnumerator RegistrarCoroutine(string nome, string email, string senha)
    {
        // Monta o JSON para envio
        RegistroRequest novoUsuario = new RegistroRequest
        {
            NomeUsuario = nome,
            Email = email,
            Senha = senha
        };

        string json = JsonUtility.ToJson(novoUsuario);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("[Registro] Enviando dados: " + json);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[Registro] Sucesso: " + request.downloadHandler.text);

                // Agora efetua o login com os mesmos dados
                StartCoroutine(LoginCoroutine(email, senha));
            }
            else
            {
                Debug.LogError("[Registro] Erro: " + request.responseCode + " - " + request.error);
            }
        }
    }

    private IEnumerator LoginCoroutine(string email, string senha)
    {
        LoginRequest loginData = new LoginRequest
        {
            email = email,
            senha = senha
        };

        string json = JsonUtility.ToJson(loginData);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(loginUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("[Login após registro] Enviando: " + json);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[Login] Resposta: " + request.downloadHandler.text);

                // Carrega os dados no PlayerData
                PlayerData.Instance.LoadData(request.downloadHandler.text);

                if (PlayerData.Instance.ID_Jogador > 0)
                {
                    popUpSucesso.ShowPopup();
                    //SceneManager.LoadScene(sceneToLoad);
                }
                else
                {
                    Debug.LogError("[Login] Dados inválidos retornados.");
                    popUp.ShowPopup();
                }
            }
            else
            {
                Debug.LogError("[Login] Erro: " + request.responseCode + " - " + request.error);
                popUp.ShowPopup();
            }
        }
    }

    [System.Serializable]
    private class RegistroRequest
    {
        public string NomeUsuario;
        public string Email;
        public string Senha;
    }

    [System.Serializable]
    private class LoginRequest
    {
        public string email;
        public string senha;
    }
}
