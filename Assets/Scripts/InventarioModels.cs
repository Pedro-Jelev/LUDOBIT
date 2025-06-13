using System;
using System.Collections.Generic;

// Não precisa colocar em nenhum objeto da Unity.
// Apenas define a estrutura dos dados que vêm do servidor.

[Serializable]
public class PacoteComprado
{
    public int ID_Pacote;
    public string NomePacote;
    // Adicione outros campos se precisar (ex: Descricao)
}

[Serializable]
public class InventarioApiResponse
{
    public int ID_Jogador;
    public int total_pacotes;
    public List<PacoteComprado> pacotes_comprados;
}