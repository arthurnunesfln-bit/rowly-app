using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// Gerencia persistência e lógica de negócio para estatísticas de perfil.
/// Usa PlayerPrefs para cache local e opcionalmente sincroniza com PlayFab.
/// </summary>
public static class PlayerProfileStatsStore
{
    private static string Key(string userId) => $"profilestats:{userId}";
    
    // Configuração de tolerância para streak (regra de negócio)
    private const int streakToleranceDays = 7;
    
    // ===== MÉTODOS PÚBLICOS =====
    
    /// <summary>
    /// Salva estatísticas no PlayerPrefs e opcionalmente sincroniza com PlayFab.
    /// </summary>
    public static void Save(string userId, PlayerProfileStats stats, bool syncToPlayFab = false)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogError("[PlayerProfileStatsStore] userId vazio - não é possível salvar");
            return;
        }
        
        string key = Key(userId);
        string json = JsonUtility.ToJson(stats);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        
        Debug.Log($"[PlayerProfileStatsStore] Stats salvos localmente: {key}");
        Debug.Log($"[PlayerProfileStatsStore]   Streak Diário: {stats.currentDailyStreak} (best: {stats.bestDailyStreak})");
        Debug.Log($"[PlayerProfileStatsStore]   Streak Semanal: {stats.currentWeeklyStreak} (best: {stats.bestWeeklyStreak})");
        Debug.Log($"[PlayerProfileStatsStore]   Hoje: {stats.todayCalories} kcal, {stats.todayTimeSeconds:F1}s, {stats.todayMeters}m");
        Debug.Log($"[PlayerProfileStatsStore]   Semana: {stats.weekCalories} kcal, {stats.weekTimeSeconds:F1}s, {stats.weekMeters}m");
        Debug.Log($"[PlayerProfileStatsStore]   Check-ins: {stats.weeklyCheckIns.Count} dias");
        
        // Sincronização com PlayFab
        if (syncToPlayFab && PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsLoggedIn)
        {
            PlayFabAuthManager.Instance.SyncProfileStatsToPlayFab(stats);
            Debug.Log("[PlayerProfileStatsStore] Sincronizando com PlayFab...");
        }
    }
    
    /// <summary>
    /// Carrega estatísticas do PlayerPrefs ou cria novo se não existir.
    /// </summary>
    public static PlayerProfileStats Load(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogError("[PlayerProfileStatsStore] userId vazio - retornando stats vazio");
            return CreateNew();
        }
        
        string key = Key(userId);
        
        if (!PlayerPrefs.HasKey(key))
        {
            Debug.Log($"[PlayerProfileStatsStore] Criando novo ProfileStats para {userId}");
            return CreateNew();
        }
        
        string json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json))
        {
            Debug.LogWarning($"[PlayerProfileStatsStore] JSON vazio para {key} - criando novo");
            return CreateNew();
        }
        
        try
        {
            var stats = JsonUtility.FromJson<PlayerProfileStats>(json);
            EnsureCollections(stats);
            Debug.Log($"[PlayerProfileStatsStore] Stats carregados: {key}");
            return stats;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlayerProfileStatsStore] Erro ao carregar stats: {e.Message}");
            return CreateNew();
        }
    }
    
    /// <summary>
    /// Registra um treino completo: atualiza check-ins, streaks e totais.
    /// </summary>
    public static void RecordWorkout(string userId, int calories, float timeSeconds, int meters)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogError("[PlayerProfileStatsStore] userId vazio - não é possível registrar treino");
            return;
        }
        
        Debug.Log($"[PlayerProfileStatsStore] Registrando treino: {calories} kcal, {timeSeconds:F1}s, {meters}m");
        
        // 1. Carregar stats existente (ou criar novo)
        var stats = Load(userId);
        var today = DateTime.Now.Date;
        var todayIso = today.ToString("yyyy-MM-dd");
        
        // 2. Atualizar check-in da data atual
        UpdateWeeklyCheckIn(stats, todayIso);
        
        // 3. Atualizar streaks (verifica se é dia consecutivo)
        UpdateStreaks(stats, todayIso);
        
        // 4. Verificar reset diário/semanal (ANTES de acumular)
        ResetIfNeeded(stats, today);
        
        // 5. Acumular totais do dia
        stats.todayCalories += calories;
        stats.todayTimeSeconds += timeSeconds;
        stats.todayMeters += meters;
        
        // 6. Acumular totais da semana
        stats.weekCalories += calories;
        stats.weekTimeSeconds += timeSeconds;
        stats.weekMeters += meters;
        
        // 7. Atualizar snapshots e recordes
        UpdateDailySnapshot(stats, today);
        UpdateRecordes(stats);
        
        // 8. Salvar e sincronizar com PlayFab
        Save(userId, stats, syncToPlayFab: true);
        
        Debug.Log($"[PlayerProfileStatsStore] Treino registrado com sucesso!");
    }
    
    /// <summary>
    /// Limpa estatísticas do usuário (útil para testes).
    /// </summary>
    public static void Clear(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[PlayerProfileStatsStore] userId vazio - nada para limpar");
            return;
        }
        
        string key = Key(userId);
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log($"[PlayerProfileStatsStore] Stats limpos: {key}");
        }
        else
        {
            Debug.Log($"[PlayerProfileStatsStore] Stats não existem: {key}");
        }
    }
    
    // ===== MÉTODOS PRIVADOS =====
    
    /// <summary>
    /// Cria novo PlayerProfileStats com datas de hoje inicializadas.
    /// </summary>
    private static PlayerProfileStats CreateNew()
    {
        var today = DateTime.Now.Date;
        var weekStart = GetWeekStart(today);
        
        return new PlayerProfileStats
        {
            weeklyCheckIns = new List<string>(),
            dailySnapshots = new List<DailyWorkoutSnapshot>(),
            currentDailyStreak = 0,
            currentWeeklyStreak = 0,
            bestDailyStreak = 0,
            bestWeeklyStreak = 0,
            lastWorkoutDateIso = "",
            bestDailyMeters = 0,
            bestDailyDateIso = "",
            bestWeeklyMeters = 0,
            bestWeeklyDateIso = "",
            todayDateIso = today.ToString("yyyy-MM-dd"),
            todayCalories = 0,
            todayTimeSeconds = 0f,
            todayMeters = 0,
            weekStartDateIso = weekStart.ToString("yyyy-MM-dd"),
            weekCalories = 0,
            weekTimeSeconds = 0f,
            weekMeters = 0
        };
    }
    
    /// <summary>
    /// Adiciona data atual ao check-in semanal e filtra apenas a semana atual (segunda a domingo).
    /// </summary>
    private static void UpdateWeeklyCheckIn(PlayerProfileStats stats, string todayIso)
    {
        // 1. Adicionar data de hoje se não existe
        if (!stats.weeklyCheckIns.Contains(todayIso))
        {
            stats.weeklyCheckIns.Add(todayIso);
            Debug.Log($"[PlayerProfileStatsStore] Check-in adicionado: {todayIso}");
        }
        
        // 2. Filtrar apenas a semana atual (segunda a domingo)
        var today = DateTime.Now.Date;
        var weekStart = GetWeekStart(today); // Segunda-feira da semana atual
        var weekEnd = weekStart.AddDays(7); // Próxima segunda-feira
        
        stats.weeklyCheckIns = stats.weeklyCheckIns
            .Where(dateStr => 
            {
                if (DateTime.TryParse(dateStr, out var date))
                {
                    return date >= weekStart && date < weekEnd; // Semana atual apenas
                }
                return false; // Remove datas inválidas
            })
            .OrderBy(d => d) // Ordenar crescente
            .ToList();
        
        Debug.Log($"[PlayerProfileStatsStore] Check-ins da semana atual: {stats.weeklyCheckIns.Count} dias (semana inicia em {weekStart:yyyy-MM-dd})");
    }
    
    /// <summary>
    /// Atualiza contadores de streak diário e semanal.
    /// </summary>
    private static void UpdateStreaks(PlayerProfileStats stats, string todayIso)
    {
        var today = DateTime.Parse(todayIso);
        
        Debug.Log($"[PlayerProfileStatsStore] ⚠️ UPDATE STREAK - Entrando:");
        Debug.Log($"[PlayerProfileStatsStore]   todayIso: {todayIso}");
        Debug.Log($"[PlayerProfileStatsStore]   lastWorkoutDateIso: {stats.lastWorkoutDateIso}");
        Debug.Log($"[PlayerProfileStatsStore]   currentDailyStreak ANTES: {stats.currentDailyStreak}");
        Debug.Log($"[PlayerProfileStatsStore]   streakToleranceDays: {streakToleranceDays}");
        
        // CASO 1: Primeiro treino da vida
        if (string.IsNullOrEmpty(stats.lastWorkoutDateIso))
        {
            Debug.Log($"[PlayerProfileStatsStore] ⚠️ CASO 1: Primeiro treino - RESETANDO streak para 1");
            stats.currentDailyStreak = 1;
            stats.lastWorkoutDateIso = todayIso;
            stats.bestDailyStreak = Mathf.Max(stats.bestDailyStreak, 1);
            
            stats.currentWeeklyStreak = 0;
            stats.bestWeeklyStreak = Mathf.Max(stats.bestWeeklyStreak, stats.currentWeeklyStreak);
            
            Debug.Log("[PlayerProfileStatsStore] Primeiro treino - streak iniciado!");
            return;
        }
        
        // Tentar parsear data do último treino
        if (!DateTime.TryParse(stats.lastWorkoutDateIso, out var lastWorkout))
        {
            Debug.LogWarning($"[PlayerProfileStatsStore] ⚠️ Data inválida: {stats.lastWorkoutDateIso} - RESETANDO streak para 1");
            stats.lastWorkoutDateIso = todayIso;
            stats.currentDailyStreak = 1;
            stats.currentWeeklyStreak = 1;
            return;
        }
        
        var daysDiff = (today - lastWorkout).Days;
        var toleranceLimit = 1 + streakToleranceDays;
        
        Debug.Log($"[PlayerProfileStatsStore]   Calculando diferença:");
        Debug.Log($"[PlayerProfileStatsStore]     today: {today:yyyy-MM-dd}");
        Debug.Log($"[PlayerProfileStatsStore]     lastWorkout: {lastWorkout:yyyy-MM-dd}");
        Debug.Log($"[PlayerProfileStatsStore]     daysDiff: {daysDiff} dias");
        Debug.Log($"[PlayerProfileStatsStore]     toleranceLimit: {toleranceLimit} dias");
        Debug.Log($"[PlayerProfileStatsStore]     Verificando: {daysDiff} <= {toleranceLimit} = {daysDiff <= toleranceLimit}");
        
        // CASO 2: Mesmo dia (segundo treino do dia)
        if (daysDiff == 0)
        {
            Debug.Log("[PlayerProfileStatsStore] CASO 2: Mesmo dia - mantém streak");
            return; // Não faz nada, mantém streak
        }
        // CASO 3: Dentro da tolerância (1 a N dias)
        else if (daysDiff <= toleranceLimit)
        {
            Debug.Log($"[PlayerProfileStatsStore] ✅ CASO 3: Dentro da tolerância - INCREMENTANDO streak");
            stats.currentDailyStreak++;
            stats.bestDailyStreak = Mathf.Max(stats.bestDailyStreak, stats.currentDailyStreak);
            
            if (daysDiff > 1)
            {
                int gapDays = daysDiff - 1;
                Debug.Log($"[PlayerProfileStatsStore] Streak mantido com tolerância! Gap: {gapDays} dia(s), Streak: {stats.currentDailyStreak}");
            }
            else
            {
                Debug.Log($"[PlayerProfileStatsStore] Streak incrementado! Atual: {stats.currentDailyStreak}, Best: {stats.bestDailyStreak}");
            }
        }
        // CASO 4: Quebrou (excedeu tolerância)
        else
        {
            int gapDays = daysDiff - 1;
            Debug.Log($"[PlayerProfileStatsStore] ❌ CASO 4: Quebrou tolerância! Gap de {gapDays} dias excedeu tolerância de {streakToleranceDays} - RESETANDO streak para 1");
            stats.currentDailyStreak = 1; // Reseta
        }
        
        // Atualizar última data de treino
        stats.lastWorkoutDateIso = todayIso;
        Debug.Log($"[PlayerProfileStatsStore]   lastWorkoutDateIso atualizado para: {stats.lastWorkoutDateIso}");
        Debug.Log($"[PlayerProfileStatsStore]   currentDailyStreak DEPOIS: {stats.currentDailyStreak}");
        
        // Calcular weekly streak também
        UpdateWeeklyStreak(stats, today, lastWorkout);
    }
    
    /// <summary>
    /// Atualiza contador de streak semanal.
    /// </summary>
    private static void UpdateWeeklyStreak(PlayerProfileStats stats, DateTime today, DateTime lastWorkout)
    {
        var thisWeekStart = GetWeekStart(today);
        var lastWeekStart = GetWeekStart(lastWorkout);
        
        var weeksDiff = (int)((thisWeekStart - lastWeekStart).TotalDays / 7);
        
        Debug.Log($"[PlayerProfileStatsStore] Diferença de semanas: {weeksDiff}");
        
        // CASO 1: Mesma semana
        if (weeksDiff == 0)
        {
            Debug.Log("[PlayerProfileStatsStore] Mesma semana - mantém weekly streak");
            return; // Não incrementa, já contou esta semana
        }
        // CASO 2: Semana consecutiva
        else if (weeksDiff == 1)
        {
            stats.currentWeeklyStreak = Mathf.Max(1, stats.currentWeeklyStreak + 1);
            stats.bestWeeklyStreak = Mathf.Max(stats.bestWeeklyStreak, stats.currentWeeklyStreak);
            Debug.Log($"[PlayerProfileStatsStore] Weekly streak incrementado! Atual: {stats.currentWeeklyStreak}, Best: {stats.bestWeeklyStreak}");
        }
        // CASO 3: Quebrou (2+ semanas)
        else
        {
            Debug.Log($"[PlayerProfileStatsStore] Weekly streak quebrado após {weeksDiff} semanas - resetando para 1");
            stats.currentWeeklyStreak = 1;
        }
    }
    
    /// <summary>
    /// Reseta totais diários/semanais se mudou de dia/semana.
    /// IMPORTANTE: Deve ser chamado ANTES de acumular novos valores!
    /// </summary>
    private static void ResetIfNeeded(PlayerProfileStats stats, DateTime today)
    {
        var todayIso = today.ToString("yyyy-MM-dd");
        var weekStart = GetWeekStart(today);
        var weekStartIso = weekStart.ToString("yyyy-MM-dd");
        
        // ===== RESET DIÁRIO =====
        if (stats.todayDateIso != todayIso)
        {
            Debug.Log($"[PlayerProfileStatsStore] Reset diário: {stats.todayDateIso} → {todayIso}");
            Debug.Log($"[PlayerProfileStatsStore]   Totais do dia anterior: {stats.todayCalories} kcal, {stats.todayTimeSeconds:F1}s, {stats.todayMeters}m");
            
            stats.todayDateIso = todayIso;
            stats.todayCalories = 0;
            stats.todayTimeSeconds = 0f;
            stats.todayMeters = 0;
            
            Debug.Log("[PlayerProfileStatsStore]   Totais diários resetados para zero");
        }
        
        // ===== RESET SEMANAL =====
        if (stats.weekStartDateIso != weekStartIso)
        {
            Debug.Log($"[PlayerProfileStatsStore] Reset semanal: {stats.weekStartDateIso} → {weekStartIso}");
            Debug.Log($"[PlayerProfileStatsStore]   Totais da semana anterior: {stats.weekCalories} kcal, {stats.weekTimeSeconds:F1}s, {stats.weekMeters}m");
            
            stats.weekStartDateIso = weekStartIso;
            stats.weekCalories = 0;
            stats.weekTimeSeconds = 0f;
            stats.weekMeters = 0;
            
            Debug.Log("[PlayerProfileStatsStore]   Totais semanais resetados para zero");
        }
    }
    
    /// <summary>
    /// Garante que os totais semanais estejam alinhados à semana de referência (sem registrar treino).
    /// </summary>
    public static void EnsureWeekReset(PlayerProfileStats stats, DateTime referenceDate)
    {
        if (stats == null)
            return;
        
        var weekStart = GetWeekStart(referenceDate);
        var weekStartIso = weekStart.ToString("yyyy-MM-dd");
        
        if (stats.weekStartDateIso == weekStartIso)
            return;
        
        stats.weekStartDateIso = weekStartIso;
        stats.weekCalories = 0;
        stats.weekTimeSeconds = 0f;
        stats.weekMeters = 0;
    }
    
    /// <summary>
    /// Garante que os totais diários estejam alinhados ao dia de referência (sem registrar treino).
    /// </summary>
    public static void EnsureDayReset(PlayerProfileStats stats, DateTime referenceDate)
    {
        if (stats == null)
            return;
        
        var todayIso = referenceDate.ToString("yyyy-MM-dd");
        
        if (stats.todayDateIso == todayIso)
            return;
        
        stats.todayDateIso = todayIso;
        stats.todayCalories = 0;
        stats.todayTimeSeconds = 0f;
        stats.todayMeters = 0;
    }
    
    /// <summary>
    /// Calcula a segunda-feira da semana para uma data.
    /// </summary>
    private static DateTime GetWeekStart(DateTime date)
    {
        // Calcular quantos dias desde segunda-feira
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        
        // Voltar para a segunda-feira
        return date.AddDays(-diff).Date;
    }
    
    /// <summary>
    /// Garante que coleções introdutórias estejam inicializadas e remove entradas nulas.
    /// </summary>
    private static void EnsureCollections(PlayerProfileStats stats)
    {
        if (stats.weeklyCheckIns == null)
            stats.weeklyCheckIns = new List<string>();
        
        if (stats.dailySnapshots == null)
            stats.dailySnapshots = new List<DailyWorkoutSnapshot>();
        else
            stats.dailySnapshots = stats.dailySnapshots
                .Where(snapshot => !string.IsNullOrEmpty(snapshot.isoDate))
                .ToList();
        
        // Garantir snapshot do dia atual para compatibilidade retroativa
        if (!string.IsNullOrEmpty(stats.todayDateIso))
        {
            var todaySnapshotIndex = stats.dailySnapshots.FindIndex(s => s.isoDate == stats.todayDateIso);
            var todaySnapshot = new DailyWorkoutSnapshot
            {
                isoDate = stats.todayDateIso,
                calories = stats.todayCalories,
                meters = stats.todayMeters,
                seconds = stats.todayTimeSeconds
            };
            
            if (todaySnapshotIndex >= 0)
                stats.dailySnapshots[todaySnapshotIndex] = todaySnapshot;
            else
                stats.dailySnapshots.Add(todaySnapshot);
        }
        
        TruncateSnapshotWindow(stats);
    }
    
    private static void UpdateDailySnapshot(PlayerProfileStats stats, DateTime date)
    {
        EnsureCollections(stats);
        
        var iso = date.ToString("yyyy-MM-dd");
        var existingIndex = stats.dailySnapshots.FindIndex(s => s.isoDate == iso);
        
        var snapshot = existingIndex >= 0 ? stats.dailySnapshots[existingIndex] : DailyWorkoutSnapshot.Empty(date);
        snapshot.calories = stats.todayCalories;
        snapshot.meters = stats.todayMeters;
        snapshot.seconds = stats.todayTimeSeconds;
        
        if (existingIndex >= 0)
            stats.dailySnapshots[existingIndex] = snapshot;
        else
            stats.dailySnapshots.Add(snapshot);
        
        TruncateSnapshotWindow(stats);
    }
    
    private static void TruncateSnapshotWindow(PlayerProfileStats stats)
    {
        if (stats.dailySnapshots == null) return;
        
        const int maxDays = 7;
        stats.dailySnapshots = stats.dailySnapshots
            .OrderByDescending(s => s.GetDate())
            .Take(maxDays)
            .OrderBy(s => s.GetDate())
            .ToList();
    }
    
    private static void UpdateRecordes(PlayerProfileStats stats)
    {
        if (stats.todayMeters > stats.bestDailyMeters)
        {
            stats.bestDailyMeters = stats.todayMeters;
            stats.bestDailyDateIso = stats.todayDateIso;
        }
        
        if (stats.weekMeters > stats.bestWeeklyMeters)
        {
            stats.bestWeeklyMeters = stats.weekMeters;
            stats.bestWeeklyDateIso = stats.weekStartDateIso;
        }
    }
    
    // ===== MÉTODOS AUXILIARES PÚBLICOS PARA UI =====
    
    public static DailyWorkoutSnapshot GetSnapshotForDate(PlayerProfileStats stats, DateTime date)
    {
        EnsureCollections(stats);
        var iso = date.ToString("yyyy-MM-dd");
        var snapshot = stats.dailySnapshots.FirstOrDefault(s => s.isoDate == iso);
        if (string.IsNullOrEmpty(snapshot.isoDate))
            return DailyWorkoutSnapshot.Empty(date);
        
        return snapshot;
    }
    
    public static IReadOnlyList<DailyWorkoutSnapshot> GetSnapshotsForWeek(PlayerProfileStats stats, DateTime referenceDate)
    {
        EnsureCollections(stats);
        var weekStart = GetWeekStart(referenceDate.Date);
        var weekEnd = weekStart.AddDays(7);
        
        return stats.dailySnapshots
            .Where(s =>
            {
                var day = s.GetDate();
                return day >= weekStart && day < weekEnd;
            })
            .OrderBy(s => s.GetDate())
            .Select(s => s)
            .ToList();
    }
    
    public static int GetRemainingDistanceToRecord(PlayerProfileStats stats, bool weeklyContext)
    {
        if (weeklyContext)
            return Mathf.Max(0, stats.bestWeeklyMeters - stats.weekMeters);
        
        return Mathf.Max(0, stats.bestDailyMeters - stats.todayMeters);
    }
    
    public static int GetRemainingDaysToBeatRecord(PlayerProfileStats stats)
    {
        return Mathf.Max(0, stats.bestDailyStreak - stats.currentDailyStreak);
    }
    
    public static bool HasDailyRecord(PlayerProfileStats stats)
    {
        return stats != null && stats.bestDailyMeters > 0;
    }
    
    public static bool HasWeeklyRecord(PlayerProfileStats stats)
    {
        return stats != null && stats.bestWeeklyMeters > 0;
    }
}


