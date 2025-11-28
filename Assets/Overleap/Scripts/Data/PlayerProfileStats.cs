using System;
using System.Collections.Generic;

/// <summary>
/// Registro diário serializável com snapshot da performance.
/// </summary>
[Serializable]
public struct DailyWorkoutSnapshot
{
    public string isoDate;
    public int calories;
    public int meters;
    public float seconds;
    
    public DateTime GetDate()
    {
        if (DateTime.TryParse(isoDate, out var parsed))
            return parsed.Date;
        return DateTime.MinValue;
    }
    
    public static DailyWorkoutSnapshot Empty(DateTime date)
    {
        return new DailyWorkoutSnapshot
        {
            isoDate = date.ToString("yyyy-MM-dd"),
            calories = 0,
            meters = 0,
            seconds = 0f
        };
    }
}

/// <summary>
/// Estatísticas de perfil do jogador.
/// Rastreia check-ins semanais, sequências de treino, totais diários/semanais e snapshots históricos.
/// </summary>
[Serializable]
public class PlayerProfileStats
{
    // Check-in semanal (últimos 7 dias com treino)
    public List<string> weeklyCheckIns = new List<string>();
    
    // Snapshots por dia (utilizados para UI de check-ins e abas)
    public List<DailyWorkoutSnapshot> dailySnapshots = new List<DailyWorkoutSnapshot>();
    
    // Sequências de treino
    public int currentDailyStreak;
    public int currentWeeklyStreak;
    public int bestDailyStreak;
    public int bestWeeklyStreak;
    public string lastWorkoutDateIso;
    
    // Recordes
    public int bestDailyMeters;
    public string bestDailyDateIso;
    public int bestWeeklyMeters;
    public string bestWeeklyDateIso;
    
    // Totais do dia atual
    public string todayDateIso;
    public int todayCalories;
    public float todayTimeSeconds;
    public int todayMeters;
    
    // Totais da semana atual
    public string weekStartDateIso;
    public int weekCalories;
    public float weekTimeSeconds;
    public int weekMeters;
}


