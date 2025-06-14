using UnityEngine;

public class ComprarLoja : MonoBehaviour
{
    public int idPacote;
    public string formaPagamento;
    public int preco;
    public void ConfirmaCompraLoja()
    {
        Debug.Log("Confirmar compra pressionado!");
        PacoteCompraManager.Instance.ComprarPacote(idPacote, formaPagamento, preco);
    }
}