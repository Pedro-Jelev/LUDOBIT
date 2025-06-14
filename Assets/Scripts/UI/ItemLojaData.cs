using UnityEngine;

public class ItemLojaData : MonoBehaviour
{
    // Será preenchido em runtime pelo LojaManager
    public int IdPacote;
    public int Preco;


    public static ItemLojaData Instance;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
