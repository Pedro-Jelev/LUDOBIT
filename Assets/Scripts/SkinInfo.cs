// Este script não é um MonoBehaviour, é apenas uma classe para guardar dados.
// Por isso, ele não vai em nenhum objeto da cena.

[System.Serializable]
public class SkinInfo
{
    public int id;
    public string nomeDaSkin; // Ex: "Harry Potter", "Jungle"
    public string caminhoDaThumbnail; // Ex: "Skins/Harry Potter/Thumbnail/HP_Thumbnail"

    public SkinInfo(int _id, string _nome)
    {
        id = _id;
        nomeDaSkin = _nome;
        // Assumindo que a thumbnail sempre tem o mesmo nome que a pasta dela + "_Thumbnail"
        // E que está dentro de uma pasta Thumbnail. Ajuste se for diferente!
        caminhoDaThumbnail = $"Skins/{_nome}/Thumbnail/{_nome}_Thumbnail";
    }
}