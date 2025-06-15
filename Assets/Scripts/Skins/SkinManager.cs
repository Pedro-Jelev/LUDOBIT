using System;
using UnityEngine;

public class SkinManager
{

    public static Sprite LoadPawnSprite(string skinName, string color)
    {
        string path = $"Skins/{skinName}/Pawn/{color}";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogError($"Sprite não encontrado em: Resources/{path}");
            return Resources.Load<Sprite>($"Skins/Standard/Pawn/{color}"); // Fallback
        }
        return sprite;
    }

    public static Sprite LoadBoardBackground(string skinName)
    {
        string path = $"Skins/{skinName}/Board/background";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogError($"Sprite não encontrado em: Resources/{path}");
            return Resources.Load<Sprite>($"Skins/Standard/Board/background"); // Fallback
        }
        return sprite;
    }

    public static Sprite LoadDiceSprite(string faceNumber, string skinName = "Standard")
    {
        string path = $"Skins/{skinName}/Dice/{faceNumber}";
        Sprite sprite = Resources.Load<Sprite>(path);

        if (sprite == null)
        {
            Debug.LogError($"Face {faceNumber} não encontrada em: {path}");
            return Resources.Load<Sprite>($"Skins/Standard/Dice/{faceNumber}"); // Fallback
        }
        return sprite;
    }

    public static Sprite LoadSkinThumbnail(string skinName)
    {
        string path = $"Skins/{skinName}/Thumbnail/Thumbnail";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogError($"Thumbnail não encontrada em: {path}");
            return Resources.Load<Sprite>($"Skins/Standard/Dice/Thumbnail"); // Fallback
        }
        return sprite;
    }

    public static Sprite TryLoadSkinThumbnail(string skinName, out bool success)
    {
        // 1. Monta o caminho esperado para o asset dentro da pasta Resources
        string path = $"Skins/{skinName}/Thumbnail/Thumbnail";

        // 2. Tenta carregar o sprite do caminho especificado
        Sprite sprite = Resources.Load<Sprite>(path);

        // 3. Verifica se o carregamento falhou (sprite é nulo)
        if (sprite == null)
        {
            // Se falhou, avisa no console qual imagem está faltando
            Debug.LogWarning($"Thumbnail para a skin '{skinName}' não foi encontrada no caminho: Resources/{path}");
            
            // Define o parâmetro de saída como 'false'
            success = false;
            
            // Retorna nulo, indicando que nenhum sprite foi carregado
            return null;
        }

        // 4. Se chegou até aqui, o sprite foi encontrado com sucesso
        // Define o parâmetro de saída como 'true'
        success = true;
        
        // Retorna o sprite que foi carregado
        return sprite;
    }

    internal static Sprite LoadBackground(string skinName)
    {
        string path = $"Skins/{skinName}/Background/Fundo";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogError($"Thumbnail não encontrada em: {path}");
            return Resources.Load<Sprite>($"Skins/Standard/Dice/Thumbnail"); // Fallback
        }
        return sprite;
    }
}