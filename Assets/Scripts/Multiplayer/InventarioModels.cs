using System;
using System.Collections.Generic;

// Este script NÃO vai em nenhum objeto na Unity.
// Ele apenas define a "forma" dos dados que vêm do servidor.

[Serializable]
public class PacoteComprado
{
    public int ID_Pacote;
    public string Nome; // Este nome deve bater com o JSON que o servidor envia
    // Se o servidor enviar mais dados (como Descricao), podem ser adicionados aqui.
}

[Serializable]
public class InventarioApiResponse
{
    public int ID_Jogador;
    public int total_pacotes;
    public List<PacoteComprado> pacotes_comprados;
}