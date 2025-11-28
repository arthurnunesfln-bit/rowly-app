using UnityEngine;
using System;

/// <summary>
/// Rastreia distância semanal e total de vida do jogador
/// </summary>
public class DistanceTracker : MonoBehaviour
{
    public static DistanceTracker Instance { get; private set; }
    
    // Reset será tratado 100% do lado do servidor
    
    // Chaves para PlayerPrefs
    private const string WEEKLY_DISTANCE_KEY = "weekly_distance";
    private const string LIFETIME_DISTANCE_KEY = "lifetime_distance";
    
    // Propriedades públicas
    public float WeeklyDistance { get; private set; }
    public float LifetimeDistance { get; private set; }
    
    // Eventos removidos - não estão sendo utilizados
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    void Start()
    {
        LoadDistances();
    }
    
    /// <summary>
    /// Adiciona distância percorrida (chamado após corrida livre)
    /// </summary>
    public void AddDistance(float meters)
    {
        if (meters <= 0) return;
        
        WeeklyDistance += meters;
        LifetimeDistance += meters;
        
        SaveDistances();
        
        // Submeter para PlayFab se disponível
        if (PlayFabRankingManager.Instance != null)
        {
            // Submeter ambos os rankings (semanal e total)
            PlayFabRankingManager.Instance.SubmitWeeklyDistance(WeeklyDistance);
            PlayFabRankingManager.Instance.SubmitLifetimeDistance(LifetimeDistance);
        }
        
        // Eventos removidos - não estão sendo utilizados
        
        Debug.Log($"[DistanceTracker] Adicionado {meters:F1}m | Semanal: {WeeklyDistance:F1}m | Total: {LifetimeDistance:F1}m");
    }
    
    /// <summary>
    /// Reseta distância semanal (apenas local - reset do servidor é automático)
    /// </summary>
    public void ResetWeeklyDistance()
    {
        WeeklyDistance = 0f;
        SaveDistances();
        // Eventos removidos - não estão sendo utilizados
        
        Debug.Log("[DistanceTracker] Distância semanal resetada localmente");
    }
    
    private void LoadDistances()
    {
        WeeklyDistance = PlayerPrefs.GetFloat(WEEKLY_DISTANCE_KEY, 0f);
        LifetimeDistance = PlayerPrefs.GetFloat(LIFETIME_DISTANCE_KEY, 0f);
        
        Debug.Log($"[DistanceTracker.LoadDistances] Distâncias carregadas do local:");
        Debug.Log($"[DistanceTracker.LoadDistances]   Key Semanal: {WEEKLY_DISTANCE_KEY}");
        Debug.Log($"[DistanceTracker.LoadDistances]   Distância Semanal: {WeeklyDistance:F2}m");
        Debug.Log($"[DistanceTracker.LoadDistances]   Key Total: {LIFETIME_DISTANCE_KEY}");
        Debug.Log($"[DistanceTracker.LoadDistances]   Distância Total: {LifetimeDistance:F2}m");
    }
    
    private void SaveDistances()
    {
        PlayerPrefs.SetFloat(WEEKLY_DISTANCE_KEY, WeeklyDistance);
        PlayerPrefs.SetFloat(LIFETIME_DISTANCE_KEY, LifetimeDistance);
        PlayerPrefs.Save();
        
        Debug.Log($"[DistanceTracker.SaveDistances] Distâncias salvas localmente:");
        Debug.Log($"[DistanceTracker.SaveDistances]   Key Semanal: {WEEKLY_DISTANCE_KEY}");
        Debug.Log($"[DistanceTracker.SaveDistances]   Distância Semanal: {WeeklyDistance:F2}m");
        Debug.Log($"[DistanceTracker.SaveDistances]   Key Total: {LIFETIME_DISTANCE_KEY}");
        Debug.Log($"[DistanceTracker.SaveDistances]   Distância Total: {LifetimeDistance:F2}m");
    }
    
    // Reset automático será tratado 100% do lado do servidor
    
    // Método FormatDistance removido - não está sendo utilizado
}
