using System.Text.RegularExpressions;

/// <summary>
/// Utilitários para manipulação de strings.
/// </summary>
public static class StringUtils
{
    /// <summary>
    /// Remove sufixo de 4 dígitos hexadecimais do DisplayName do PlayFab.
    /// Exemplo: "João#A1B2" → "João" ou "João4616" → "João"
    /// </summary>
    /// <param name="displayName">Nome do jogador com possível sufixo do PlayFab</param>
    /// <returns>Nome limpo sem sufixo</returns>
    public static string RemovePlayFabSuffix(string displayName)
    {
        if (string.IsNullOrEmpty(displayName))
            return displayName;
        
        // Padrão: # opcional seguido de exatamente 4 caracteres hexadecimais no final
        // Exemplos: "João#A1B2" → "João" ou "João4616" → "João"
        return Regex.Replace(displayName, @"#?[0-9A-Fa-f]{4}$", "").Trim();
    }
    
    /// <summary>
    /// Extrai o primeiro nome de um nome completo.
    /// Exemplo: "Gizelle Silva" → "Gizelle"
    /// </summary>
    /// <param name="fullName">Nome completo do jogador</param>
    /// <returns>Primeiro nome ou string vazia se inválido</returns>
    public static string GetFirstName(string fullName)
    {
        if (string.IsNullOrEmpty(fullName))
            return "";
        
        string[] parts = fullName.Trim().Split(' ');
        return parts[0];
    }
}

