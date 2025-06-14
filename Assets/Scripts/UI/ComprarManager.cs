using UnityEngine;

public class ComprarManager : MonoBehaviour
{
    public void ConfirmarCompra(int valor)
    {
        Debug.Log("Confirmar compra pressionado!");
        GemPurchaseManager.Instance.ComprarGemas(valor);
    }
}
