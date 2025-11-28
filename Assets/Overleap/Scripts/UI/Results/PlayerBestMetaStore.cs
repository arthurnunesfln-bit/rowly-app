using UnityEngine;

[System.Serializable]
public struct PlayerBestMeta
{
    public int calories;
    public float avgSpeedMs;
    public int distanceMeters;
    public float timeSeconds;  // Tempo da corrida (usado principalmente no Free Run)
    public string savedAtIso; // ISO 8601 UTC
}

public static class PlayerBestMetaStore
{
    private static string Key(string userId, int distance) => $"bestmeta:{userId}:{distance}";

    public static void Save(string userId, int distance, PlayerBestMeta meta)
    {
        string key = Key(userId, distance);
        var json = JsonUtility.ToJson(meta);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        
        Debug.Log($"[PlayerBestMetaStore.Save] Melhor tempo salvo localmente:");
        Debug.Log($"[PlayerBestMetaStore.Save]   Key: {key}");
        Debug.Log($"[PlayerBestMetaStore.Save]   UserId: {userId}");
        Debug.Log($"[PlayerBestMetaStore.Save]   Distance: {distance}m");
        Debug.Log($"[PlayerBestMetaStore.Save]   Calories: {meta.calories}");
        Debug.Log($"[PlayerBestMetaStore.Save]   AvgSpeed: {meta.avgSpeedMs:F2} m/s");
        Debug.Log($"[PlayerBestMetaStore.Save]   DistanceMeters: {meta.distanceMeters}m");
        Debug.Log($"[PlayerBestMetaStore.Save]   SavedAt: {meta.savedAtIso}");
        Debug.Log($"[PlayerBestMetaStore.Save]   JSON: {json}");
    }

    public static PlayerBestMeta? Load(string userId, int distance)
    {
        var key = Key(userId, distance);
        if (!PlayerPrefs.HasKey(key))
        {
            Debug.Log($"[PlayerBestMetaStore.Load] Dados não encontrados para key: {key}");
            return null;
        }
        
        var json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json))
        {
            Debug.Log($"[PlayerBestMetaStore.Load] JSON vazio para key: {key}");
            return null;
        }
        
        try 
        { 
            var meta = JsonUtility.FromJson<PlayerBestMeta>(json);
            Debug.Log($"[PlayerBestMetaStore.Load] Melhor tempo carregado do local:");
            Debug.Log($"[PlayerBestMetaStore.Load]   Key: {key}");
            Debug.Log($"[PlayerBestMetaStore.Load]   UserId: {userId}");
            Debug.Log($"[PlayerBestMetaStore.Load]   Distance: {distance}m");
            Debug.Log($"[PlayerBestMetaStore.Load]   Calories: {meta.calories}");
            Debug.Log($"[PlayerBestMetaStore.Load]   AvgSpeed: {meta.avgSpeedMs:F2} m/s");
            Debug.Log($"[PlayerBestMetaStore.Load]   DistanceMeters: {meta.distanceMeters}m");
            Debug.Log($"[PlayerBestMetaStore.Load]   SavedAt: {meta.savedAtIso}");
            return meta;
        }
        catch (System.Exception e)
        { 
            Debug.LogError($"[PlayerBestMetaStore.Load] Erro ao carregar JSON para key {key}: {e.Message}");
            return null; 
        }
    }

    public static void Clear(string userId, int distance)
    {
        var key = Key(userId, distance);
        if (PlayerPrefs.HasKey(key)) PlayerPrefs.DeleteKey(key);
    }
}
