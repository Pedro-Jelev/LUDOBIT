using UnityEngine;
using UnityEngine.UI;
using System;

public class PlayerUI : MonoBehaviour
{
    [Serializable]
    public class UIField
    {
        public Text targetText;
        public PlayerFieldType fieldType;
    }

    public enum PlayerFieldType
    {
        NomeUsuario,
        Email,
        Moedas,
        Gemas,
        Vitorias,
        PartidasJogadas,
        Tipo_User
    }

    [Header("Campos para exibir")]
    [SerializeField] private UIField[] camposUI;

    void Start()
    {
        AtualizarUI();
    }

    public void AtualizarUI()
    {
        if (PlayerData.Instance == null)
        {
            Debug.LogError("PlayerData.Instance está nulo!");
            return;
        }

        foreach (var campo in camposUI)
        {
            if (campo.targetText == null) continue;

            switch (campo.fieldType)
            {
                case PlayerFieldType.NomeUsuario:
                    campo.targetText.text = PlayerData.Instance.NomeUsuario;
                    break;
                case PlayerFieldType.Email:
                    campo.targetText.text = PlayerData.Instance.Email;
                    break;
                case PlayerFieldType.Moedas:
                    campo.targetText.text = PlayerData.Instance.Moedas.ToString();
                    break;
                case PlayerFieldType.Gemas:
                    campo.targetText.text = PlayerData.Instance.Gemas.ToString();
                    break;
                case PlayerFieldType.Vitorias:
                    campo.targetText.text = PlayerData.Instance.Vitorias.ToString();
                    break;
                case PlayerFieldType.PartidasJogadas:
                    campo.targetText.text = PlayerData.Instance.PartidasJogadas.ToString();
                    break;
                case PlayerFieldType.Tipo_User:
                    campo.targetText.text = PlayerData.Instance.Tipo_User;
                    break;
            }
        }
    }
}
