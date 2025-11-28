using System;

[Serializable]
public class PlayerData
{
    public string phoneE164;        // login (interno)
    public string displayName;      // nome exibido no app/ranking
    public string internalCode;  // código curto interno (ex.: "XZ1Q")

    // Avatar/opções visuais
    public int characterId;         // 0 = masc, 1 = fem (ou enum)
    public string avatarKey;        // chave p/ Addressables/Resources (opcional)
    
    // Tutorial
    public bool tutorialSeen;      // se o usuário já viu o tutorial
    
    // Scores pessoais (melhor de cada modalidade)
    // Atualizados automaticamente durante preload e após completar corrida
    public float score100m;         // Melhor tempo em 100m (segundos)
    public float score250m;         // Melhor tempo em 250m (segundos)
    public float score500m;         // Melhor tempo em 500m (segundos)
    public float scoreFreeRun;      // Melhor distância no Free Run (metros)
    public float scoreWeekly;       // Distância semanal acumulada (metros)
    public float scoreLifetime;     // Distância total de vida (metros)
    
    /// <summary>
    /// Helper para acessar score por challengeDistance
    /// </summary>
    public float GetScore(int challengeDistance)
    {
        return challengeDistance switch
        {
            100 => score100m,
            250 => score250m,
            500 => score500m,
            -1 => scoreFreeRun,
            -2 => scoreWeekly,
            -3 => scoreLifetime,
            _ => 0f
        };
    }
    
    /// <summary>
    /// Helper para atualizar score por challengeDistance
    /// </summary>
    public void SetScore(int challengeDistance, float value)
    {
        switch (challengeDistance)
        {
            case 100: score100m = value; break;
            case 250: score250m = value; break;
            case 500: score500m = value; break;
            case -1: scoreFreeRun = value; break;
            case -2: scoreWeekly = value; break;
            case -3: scoreLifetime = value; break;
        }
    }
}