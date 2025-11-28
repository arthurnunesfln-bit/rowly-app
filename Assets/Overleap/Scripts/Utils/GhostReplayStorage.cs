using UnityEngine;

/// <summary>
/// Utilitário para salvar e carregar replays de ghost localmente.
/// Ghost replay permanece local (não sincronizado com servidor).
/// </summary>
public static class GhostReplayStorage
{
    /// <summary>
    /// Salva um replay de ghost localmente no PlayerPrefs.
    /// </summary>
    public static void SaveGhostReplay(string userId, int challengeDistance, GhostReplay replay)
    {
        string key = $"ghost_{userId}_{challengeDistance}";
        string json = JsonUtility.ToJson(replay);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        
        string challengeType = GetChallengeType(challengeDistance);
        int pointCount = replay?.dataPoints?.Count ?? 0;
        float sizeKB = json.Length / 1024f;
        
        Debug.Log($"[GhostReplayStorage.Save] Ghost salvo: {challengeType}");
        Debug.Log($"[GhostReplayStorage.Save]   User: {userId}");
        Debug.Log($"[GhostReplayStorage.Save]   Pontos: {pointCount}");
        Debug.Log($"[GhostReplayStorage.Save]   Tamanho: {sizeKB:F2} KB");
    }
    
    /// <summary>
    /// Carrega um replay de ghost do PlayerPrefs.
    /// </summary>
    public static GhostReplay LoadGhostReplay(string userId, int challengeDistance)
    {
        string key = $"ghost_{userId}_{challengeDistance}";
        string challengeType = GetChallengeType(challengeDistance);
        
        if (PlayerPrefs.HasKey(key))
        {
            string json = PlayerPrefs.GetString(key);
            var replay = JsonUtility.FromJson<GhostReplay>(json);
            int pointCount = replay?.dataPoints?.Count ?? 0;
            
            Debug.Log($"[GhostReplayStorage.Load] Ghost carregado: {challengeType}");
            Debug.Log($"[GhostReplayStorage.Load]   User: {userId}");
            Debug.Log($"[GhostReplayStorage.Load]   Pontos: {pointCount}");
            
            return replay;
        }
        
        Debug.Log($"[GhostReplayStorage.Load] Nenhum ghost encontrado: {challengeType} | User: {userId}");
        return null;
    }
    
    /// <summary>
    /// Verifica se existe um ghost salvo.
    /// </summary>
    public static bool HasGhostReplay(string userId, int challengeDistance)
    {
        string key = $"ghost_{userId}_{challengeDistance}";
        return PlayerPrefs.HasKey(key);
    }
    
    /// <summary>
    /// Deleta um ghost salvo.
    /// </summary>
    public static void DeleteGhostReplay(string userId, int challengeDistance)
    {
        string key = $"ghost_{userId}_{challengeDistance}";
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log($"[GhostReplayStorage.Delete] Ghost deletado: {GetChallengeType(challengeDistance)} | User: {userId}");
        }
    }
    
    private static string GetChallengeType(int challengeDistance)
    {
        return challengeDistance switch
        {
            -1 => "Free Run",
            -2 => "Weekly",
            -3 => "Lifetime",
            _ => $"{challengeDistance}m"
        };
    }
}

