using UnityEngine;

[CreateAssetMenu(fileName = "AcademyConfig", menuName = "RowBoost/Academy Configuration")]
public class AcademyConfig : ScriptableObject
{
    [Header("Academy Information")]
    public string academyId = "DEFAULT";
    public string academyName = "Academia Padrão";
    public string academyCity = "";
    public string academyState = "";
    
    [Header("PlayFab Configuration")]
    public string titleId = "";
    public bool useGlobalTitleId = true;
    
    [Header("Ranking Configuration")]
    public bool enableGlobalRankings = false;
    public int maxLocalResults = 50;
    public int maxGlobalResults = 20;
    
    [Header("Visual Customization")]
    public Color primaryColor = Color.blue;
    public Sprite academyLogo;
    public string welcomeMessage = "Bem-vindo!";
    
    /// <summary>
    /// Retorna o nome da STATISTIC no PlayFab (usado no UpdateStatistics).
    /// </summary>
    public string GetStatisticName(int challengeDistance)
    {
        if (challengeDistance == -1) return $"{academyId}_Distance_Free";
        if (challengeDistance == -2) return $"{academyId}_Distance_Weekly";
        if (challengeDistance == -3) return $"{academyId}_Distance_Lifetime";
        return $"{academyId}_BestTime_{challengeDistance}m";
    }
    
    /// <summary>
    /// Retorna o nome do LEADERBOARD no PlayFab (usado no GetLeaderboard).
    /// IMPORTANTE: Statistic e Leaderboard podem ter nomes diferentes no PlayFab!
    /// </summary>
    public string GetLeaderboardName(int challengeDistance)
    {
        if (challengeDistance == -1) return $"{academyId}_Free";
        if (challengeDistance == -2) return $"{academyId}_Weekly";
        if (challengeDistance == -3) return $"{academyId}_Lifetime";
        return $"{academyId}_{challengeDistance}m";
    }
    
    public string GetGlobalStatisticName(int challengeDistance)
    {
        return $"Global_BestTime_{challengeDistance}";
    }
}
