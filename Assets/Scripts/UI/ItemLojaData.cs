using UnityEngine;
using UnityEngine.UI;

// Este é o script correto que deve estar no seu prefab do item da loja.
public class ItemLojaUI : MonoBehaviour
{
    [Header("Referências da UI")]
    [Tooltip("A imagem principal que exibe a thumbnail da skin.")]
    [SerializeField] private Image imgPacote;
    [Tooltip("O campo de texto que exibe o preço.")]
    [SerializeField] private Text precoTxt;
    [Tooltip("O GameObject do ícone de moeda.")]
    [SerializeField] private GameObject moedaIcon;
    [Tooltip("O GameObject do ícone de gema.")]
    [SerializeField] private GameObject gemaIcon;

    // Propriedades públicas para armazenar os dados do item. Outros scripts podem ler, mas só este script pode definir.
    public int IdPacote { get; private set; }
    public int PrecoGemas { get; private set; }
    public int PrecoMoedas { get; private set; }

    // Referência privada para o LojaManager, preenchida automaticamente.
    private LojaManager lojaManager;

    void Start()
    {
        if (lojaManager == null)
        {
            Debug.LogError("CRÍTICO: Nenhum LojaManager encontrado na cena! As compras não funcionarão.");
        }
    }

    void Awake()
    {
        // Encontra o LojaManager na cena para não precisar fazer isso a cada clique.
        lojaManager = FindObjectOfType<LojaManager>();
    }

    /// <summary>
    /// Configura todos os dados e a aparência visual do item da loja.
    /// É chamado pelo ListaManager logo após a instanciação do item.
    /// </summary>
    public void Inicializar(Pacote pacote, Sprite thumbnail)
    {
        // 1. Armazena os dados do pacote para uso posterior (na compra).
        this.IdPacote = pacote.ID_Pacote;
        this.PrecoGemas = pacote.ValorGemas;
        this.PrecoMoedas = pacote.ValorMoedas;

        // 2. Define a imagem do pacote (a thumbnail).
        if (imgPacote != null)
        {
            imgPacote.sprite = thumbnail;
        }

        // 3. Define o texto do preço para SEMPRE usar Gemas, conforme solicitado.
        precoTxt.text = this.PrecoGemas.ToString();
        moedaIcon.SetActive(false); // Garante que o ícone de moeda esteja sempre desativado.
        gemaIcon.SetActive(true);   // Garante que o ícone de gema esteja sempre ativado.
    }

    /// <summary>
    /// Este método é chamado pelo evento OnClick do botão de compra deste item.
    /// </summary>
    public void OnBotaoComprarClick()
    {
        if (lojaManager != null)
        {
            // Pede ao LojaManager para iniciar a compra, passando este próprio item como referência.
            lojaManager.IniciarProcessoDeCompra(this);
        }
        else
        {
            Debug.LogError("Não foi possível realizar a compra pois o LojaManager não foi encontrado.");
        }
    }
}