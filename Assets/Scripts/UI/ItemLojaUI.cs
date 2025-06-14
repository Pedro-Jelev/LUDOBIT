using UnityEngine;
using UnityEngine.UI;

public class ItemLojaUI : MonoBehaviour
{
    // ... (campos [SerializeField] e propriedades que já existem)
    [Header("Referências da UI")]
    [SerializeField] private Image imgPacote;
    [SerializeField] private Text precoTxt;
    [SerializeField] private GameObject moedaIcon;
    [SerializeField] private GameObject gemaIcon;

    public int IdPacote { get; private set; }
    public int PrecoGemas { get; private set; }
    public int PrecoMoedas { get; private set; }

    // Referência para o LojaManager, pode ser preenchida automaticamente.
    private LojaManager lojaManager;

    [System.Obsolete]
    void Start()
    {
        // Encontra o LojaManager na cena para não precisar fazer isso a cada clique.
        lojaManager = FindObjectOfType<LojaManager>();
        if (lojaManager == null)
        {
            Debug.LogError("Nenhum LojaManager encontrado na cena!");
        }
    }

    public void Inicializar(Pacote pacote, Sprite thumbnail)
    {
        // 1. Armazena os dados do pacote para uso posterior (na compra)
        // Os valores originais de moedas e gemas ainda são guardados.
        this.IdPacote = pacote.ID_Pacote;
        this.PrecoGemas = pacote.ValorGemas;
        this.PrecoMoedas = pacote.ValorMoedas;

        // 2. Define a imagem do pacote (a thumbnail)
        if (imgPacote != null)
        {
            imgPacote.sprite = thumbnail;
        }

        // --- LÓGICA DE EXIBIÇÃO MODIFICADA ---
        // 3. Define o texto do preço para SEMPRE usar Gemas, ignorando o valor em moedas.
        precoTxt.text = this.PrecoGemas.ToString();
        moedaIcon.SetActive(false); // Garante que o ícone de moeda esteja sempre desativado
        gemaIcon.SetActive(true);   // Garante que o ícone de gema esteja sempre ativado
    }

    // --- NOVO MÉTODO ---
    // Este método será chamado pelo evento OnClick do botão de compra deste item.
    public void OnBotaoComprarClick()
    {
        Debug.Log("Botao Clicado");
        if (lojaManager != null)
        {
            // Pede ao LojaManager para iniciar a compra, passando a si mesmo como referência.
            lojaManager.IniciarProcessoDeCompra(this);
        }
        else
        {
            Debug.LogError("Não foi possível realizar a compra pois o LojaManager não foi encontrado.");
        }
    }
}