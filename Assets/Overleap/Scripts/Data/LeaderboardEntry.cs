using System;

[Serializable]
public class LeaderboardEntry
{
    public int Position;
    public string PlayFabId;
    public string DisplayName;
    public int StatValue;
    public float TimeInSeconds;
    public string Metadata; // JSON string com metadata adicional
    
    public LeaderboardEntry()
    {
        Position = 0;
        PlayFabId = "";
        DisplayName = "";
        StatValue = 0;
        TimeInSeconds = 0f;
        Metadata = "";
    }
    
    public LeaderboardEntry(int position, string playFabId, string displayName, int statValue, float timeInSeconds, string metadata = "")
    {
        Position = position;
        PlayFabId = playFabId;
        DisplayName = displayName;
        StatValue = statValue;
        TimeInSeconds = timeInSeconds;
        Metadata = metadata ?? "";
    }
    
    /// <summary>
    /// Obtém metadata deserializado (ou vazio se não houver).
    /// </summary>
    public RankingMetadata GetMetadata()
    {
        return RankingMetadata.FromJson(Metadata);
    }
}
