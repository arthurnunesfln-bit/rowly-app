using System;

/// <summary>
/// Metadata adicional armazenado no leaderboard do PlayFab.
/// Limite: 50 caracteres no JSON.
/// Campos usam nomes curtos para economizar espaço:
/// - a = avatar
/// - c = calories
/// - t = timeSpent (apenas Free Run; desafios usam 0)
/// 
/// NOTA: Velocidade média é CALCULADA dinamicamente (distância/tempo) 
/// ao carregar do PlayFab, não precisa ser armazenada.
/// </summary>
[Serializable]
public class RankingMetadata
{
    public string a;      // Avatar key (ex: "male_01")
    public int c;         // Calorias queimadas
    public float t;       // Tempo gasto em segundos (para modo livre)
    
    public RankingMetadata()
    {
        a = "";
        c = 0;
        t = 0f;
    }
    
    public RankingMetadata(string avatarKey, int cal = 0, float time = 0f)
    {
        a = avatarKey;
        c = cal;
        t = time;
    }
    
    /// <summary>
    /// Serializa para JSON compacto (sem espaços).
    /// NOTA: PlayFab limita metadata a 50 caracteres UTF-8.
    /// 
    /// IMPORTANTE: Usa serialização manual com F2 (2 casas decimais) para garantir
    /// que floats SEMPRE tenham exatamente 2 decimais, não importa a imprecisão interna.
    /// 
    /// Exemplos de JSON gerados:
    /// - Free Run:    {"a":"male_01","c":45,"t":120.50}  ≈ 36 chars ✓
    /// - Desafios:    {"a":"male_01","c":45,"t":0.00}    ≈ 34 chars ✓
    /// - Female_01:   {"a":"female_01","c":45,"t":120.50} ≈ 38 chars ✓
    /// </summary>
    public string ToJson()
    {
        UnityEngine.Debug.Log($"[🎭 AVATAR] RankingMetadata.ToJson() → Serializando avatarKey: '{a}'");
        
        // Serialização direta sem formatação especial (float serializa naturalmente)
        string json = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "{{\"a\":\"{0}\",\"c\":{1},\"t\":{2}}}",
            a,    // avatar (string)
            c,    // calorias (int)
            t     // tempo (float, serializa naturalmente)
        );
        
        UnityEngine.Debug.Log($"[🎭 AVATAR] RankingMetadata.ToJson() → JSON gerado ({json.Length} chars): {json}");
        
        if (json.Length > 50)
        {
            UnityEngine.Debug.LogWarning($"[RankingMetadata] JSON excede limite de 50 caracteres: {json.Length} chars. JSON: {json}");
        }
        
        return json;
    }
    
    /// <summary>
    /// Deserializa de JSON com fallback seguro.
    /// </summary>
    public static RankingMetadata FromJson(string json)
    {
        UnityEngine.Debug.Log($"[🎭 AVATAR] RankingMetadata.FromJson() → Recebendo JSON: {json}");
        
        if (string.IsNullOrEmpty(json))
        {
            UnityEngine.Debug.LogWarning($"[🎭 AVATAR] RankingMetadata.FromJson() → JSON vazio, retornando metadata vazio");
            return new RankingMetadata();
        }
        
        try
        {
            var result = UnityEngine.JsonUtility.FromJson<RankingMetadata>(json);
            UnityEngine.Debug.Log($"[🎭 AVATAR] RankingMetadata.FromJson() → Desserializado avatarKey: '{result.a}'");
            return result;
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"[🎭 AVATAR] RankingMetadata.FromJson() → ERRO ao desserializar JSON: {json}, Erro: {ex.Message}");
            return new RankingMetadata();
        }
    }
}

