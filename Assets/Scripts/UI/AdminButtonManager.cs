using UnityEngine;
using UnityEngine.UI;

public class AdminButtonManager : MonoBehaviour
{
    [Header("Botão visível apenas para admin")]
    [SerializeField] private GameObject adminButton; // Pode ser o botão inteiro ou apenas a parte visual

    void Start()
    {
        if (PlayerData.Instance != null && PlayerData.Instance.Tipo_User == "admin")
        {
            adminButton.SetActive(true);
        }
        else
        {
            Destroy(adminButton);
        }
    }
}

