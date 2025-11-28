using UnityEditor;
using UnityEngine;
using System;
using System.Linq;

/// <summary>
/// Ferramenta de debug para testar PlayerProfileStats sem precisar jogar.
/// Acesso: Rowly > Profile > Stats Debugger
/// </summary>
public class ProfileStatsDebugger : EditorWindow
{
    private string testUserId = "test123";
    private int testCalories = 50;
    private float testTime = 120f;
    private int testDistance = 250;
    private Vector2 scrollPos;
    private PlayerProfileStats currentStats;
    private bool statsLoaded = false;
    
    [MenuItem("Rowly/Profile/Stats Debugger")]
    static void ShowWindow()
    {
        var window = GetWindow<ProfileStatsDebugger>("Profile Stats");
        window.minSize = new Vector2(450, 700);
    }
    
    void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Profile Stats Debugger", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Ferramenta para testar sistema de estatísticas de perfil sem precisar completar corridas.", MessageType.Info);
        
        GUILayout.Space(10);
        
        // ===== CONFIGURAÇÃO =====
        EditorGUILayout.LabelField("Configuração", EditorStyles.boldLabel);
        testUserId = EditorGUILayout.TextField("User ID:", testUserId);
        testDistance = EditorGUILayout.IntField("Distância (teste):", testDistance);
        testCalories = EditorGUILayout.IntField("Calorias (teste):", testCalories);
        testTime = EditorGUILayout.FloatField("Tempo (teste):", testTime);
        
        GUILayout.Space(10);
        
        // ===== AÇÕES PRINCIPAIS =====
        EditorGUILayout.LabelField("Ações", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("📊 Load Stats", GUILayout.Height(30)))
        {
            LoadAndDisplayStats();
        }
        
        if (GUILayout.Button("🔄 Refresh", GUILayout.Height(30), GUILayout.Width(80)))
        {
            LoadAndDisplayStats();
        }
        EditorGUILayout.EndHorizontal();
        
        if (GUILayout.Button("🏋️ Record Workout (Calorias + Tempo)", GUILayout.Height(30)))
        {
            RecordTestWorkout();
        }
        
        if (GUILayout.Button("🏃 Adicionar Distância (DistanceTracker)", GUILayout.Height(30)))
        {
            AddTestDistance();
        }
        
        if (GUILayout.Button("🗑️ Clear Stats", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("Confirmar", 
                $"Deseja limpar todos os stats de '{testUserId}'?", 
                "Sim", "Cancelar"))
            {
                ClearStats();
            }
        }
        
        GUILayout.Space(15);
        
        // ===== VISUALIZAÇÃO DOS DADOS =====
        if (statsLoaded && currentStats != null)
        {
            DrawStatsVisualization();
        }
        else
        {
            EditorGUILayout.HelpBox("Clique em 'Load Stats' para visualizar os dados.", MessageType.Info);
        }
        
        GUILayout.Space(5);
        
        // ===== INFO DISTÂNCIA =====
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "💡 DISTÂNCIA: Rastreada pelo DistanceTracker (existente).\n" +
                "• Editor: Use 'Adicionar Distância' para simular\n" +
                "• PlayMode: Distância será rastreada automaticamente nas corridas",
                MessageType.Info);
        }
        
        GUILayout.Space(15);
        
        // ===== TESTES AVANÇADOS =====
        EditorGUILayout.LabelField("Testes Avançados", EditorStyles.boldLabel);
        
        if (GUILayout.Button("⏭️ Simular Mudança de Dia"))
        {
            SimulateDayChange();
        }
        
        if (GUILayout.Button("⏭️ Simular Mudança de Semana"))
        {
            SimulateWeekChange();
        }
        
        if (GUILayout.Button("💔 Simular Quebra de Streak (3 dias)"))
        {
            SimulateStreakBreak();
        }
        
        if (GUILayout.Button("🔥 Simular Streak de 7 Dias"))
        {
            SimulateWeekLongStreak();
        }
        
        GUILayout.Space(10);
        
        // ===== INFO =====
        EditorGUILayout.HelpBox(
            "Dica: Abra o Console (Ctrl+Shift+C) para ver logs detalhados de todas as operações.",
            MessageType.None);
        
        EditorGUILayout.EndScrollView();
    }
    
    private void DrawStatsVisualization()
    {
        var boxStyle = new GUIStyle(EditorStyles.helpBox);
        boxStyle.padding = new RectOffset(10, 10, 10, 10);
        
        EditorGUILayout.BeginVertical(boxStyle);
        
        // ===== HEADER =====
        var headerStyle = new GUIStyle(EditorStyles.boldLabel);
        headerStyle.fontSize = 14;
        EditorGUILayout.LabelField("📊 DADOS ATUAIS", headerStyle);
        
        GUILayout.Space(5);
        EditorGUILayout.LabelField($"Data: {currentStats.todayDateIso}", EditorStyles.miniLabel);
        EditorGUILayout.LabelField($"Semana: {currentStats.weekStartDateIso}", EditorStyles.miniLabel);
        
        GUILayout.Space(10);
        
        // ===== STREAKS =====
        DrawSection("🔥 Sequências", () =>
        {
            DrawStatRow("Diário:", $"{currentStats.currentDailyStreak} dias", 
                        $"(melhor: {currentStats.bestDailyStreak})");
            DrawStatRow("Semanal:", $"{currentStats.currentWeeklyStreak} semanas", 
                        $"(melhor: {currentStats.bestWeeklyStreak})");
            
            if (!string.IsNullOrEmpty(currentStats.lastWorkoutDateIso))
            {
                GUILayout.Space(3);
                EditorGUILayout.LabelField($"Último treino: {currentStats.lastWorkoutDateIso}", EditorStyles.miniLabel);
            }
        });
        
        GUILayout.Space(8);
        
        // ===== CHECK-INS =====
        DrawSection("✅ Check-ins da Semana", () =>
        {
            DrawCheckInVisual();
        });
        
        GUILayout.Space(8);
        
        // ===== HOJE =====
        DrawSection("📅 Hoje", () =>
        {
            DrawStatRow("Distância:", GetTodayDistance(), "");
            DrawStatRow("Calorias:", $"{currentStats.todayCalories} kcal", "");
            DrawStatRow("Tempo:", FormatTime(currentStats.todayTimeSeconds), "");
        });
        
        GUILayout.Space(8);
        
        // ===== SEMANA =====
        DrawSection("📆 Esta Semana", () =>
        {
            DrawStatRow("Distância:", GetWeekDistance(), "");
            DrawStatRow("Calorias:", $"{currentStats.weekCalories} kcal", "");
            DrawStatRow("Tempo:", FormatTime(currentStats.weekTimeSeconds), "");
        });
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawSection(string title, System.Action content)
    {
        var titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.fontSize = 12;
        EditorGUILayout.LabelField(title, titleStyle);
        
        EditorGUI.indentLevel++;
        content();
        EditorGUI.indentLevel--;
    }
    
    private void DrawStatRow(string label, string value, string extra)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(80));
        EditorGUILayout.LabelField(value, EditorStyles.boldLabel, GUILayout.Width(100));
        if (!string.IsNullOrEmpty(extra))
        {
            EditorGUILayout.LabelField(extra, EditorStyles.miniLabel);
        }
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawCheckInVisual()
    {
        var today = DateTime.Now.Date;
        var monday = GetMonday(today);
        
        string[] dayNames = { "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb", "Dom" };
        int checkInsThisWeek = 0;
        
        EditorGUILayout.BeginHorizontal();
        
        for (int i = 0; i < 7; i++)
        {
            var dayDate = monday.AddDays(i);
            var dayDateIso = dayDate.ToString("yyyy-MM-dd");
            bool hasCheckIn = currentStats.weeklyCheckIns.Contains(dayDateIso);
            bool isFuture = dayDate > today;
            
            // Contar check-ins (loop unificado)
            if (hasCheckIn) checkInsThisWeek++;
            
            EditorGUILayout.BeginVertical(GUILayout.Width(50));
            
            // Nome do dia
            EditorGUILayout.LabelField(dayNames[i], EditorStyles.centeredGreyMiniLabel);
            
            // Ícone
            string icon = isFuture ? "⚪" : (hasCheckIn ? "✅" : "⚫");
            var iconStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel);
            iconStyle.fontSize = 20;
            EditorGUILayout.LabelField(icon, iconStyle, GUILayout.Height(25));
            
            EditorGUILayout.EndVertical();
        }
        
        EditorGUILayout.EndHorizontal();
        
        GUILayout.Space(5);
        EditorGUILayout.LabelField($"{checkInsThisWeek} de 7 dias", EditorStyles.miniLabel);
    }
    
    private DateTime GetMonday(DateTime date)
    {
        int daysSinceMonday = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-daysSinceMonday);
    }
    
    private string GetTodayDistance()
    {
        // DistanceTracker não tem "hoje" separado
        // Na tela de perfil real, usará cálculo local ou acumulador
        return "- (não separado por dia)";
    }
    
    private string GetWeekDistance()
    {
        // Tentar pegar do DistanceTracker
        if (Application.isPlaying && DistanceTracker.Instance != null)
        {
            float meters = DistanceTracker.Instance.WeeklyDistance;
            return FormatDistance(Mathf.RoundToInt(meters));
        }
        
        // No Editor, tentar ler do PlayerPrefs diretamente
        if (PlayerPrefs.HasKey("weekly_distance"))
        {
            float meters = PlayerPrefs.GetFloat("weekly_distance", 0f);
            return FormatDistance(Mathf.RoundToInt(meters)) + " (cache)";
        }
        
        return "0m (vazio)";
    }
    
    private string FormatTime(float seconds)
    {
        if (seconds < 1f) return "0s";
        
        if (seconds < 60)
            return $"{seconds:F0}s";
        
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        
        if (minutes < 60)
            return $"{minutes}min {secs}s";
        
        int hours = minutes / 60;
        minutes = minutes % 60;
        return $"{hours}h {minutes}min";
    }
    
    private string FormatDistance(int meters)
    {
        if (meters < 1000)
            return $"{meters}m";
        
        float km = meters / 1000f;
        return $"{km:F2}km";
    }
    
    private void LoadAndDisplayStats()
    {
        currentStats = PlayerProfileStatsStore.Load(testUserId);
        statsLoaded = true;
        
        Debug.Log("═══════════════════════════════════════");
        Debug.Log($"[ProfileStatsDebugger] STATS DE '{testUserId}'");
        Debug.Log("═══════════════════════════════════════");
        Debug.Log($"📅 Data Hoje: {currentStats.todayDateIso}");
        Debug.Log($"📅 Início da Semana: {currentStats.weekStartDateIso}");
        Debug.Log($"📅 Último Treino: {currentStats.lastWorkoutDateIso}");
        Debug.Log("");
        Debug.Log($"🔥 Streak Diário: {currentStats.currentDailyStreak} dias (melhor: {currentStats.bestDailyStreak})");
        Debug.Log($"🔥 Streak Semanal: {currentStats.currentWeeklyStreak} semanas (melhor: {currentStats.bestWeeklyStreak})");
        Debug.Log("");
        Debug.Log($"📊 Hoje: {currentStats.todayCalories} kcal, {currentStats.todayTimeSeconds:F1}s");
        Debug.Log($"📊 Semana: {currentStats.weekCalories} kcal, {currentStats.weekTimeSeconds:F1}s");
        Debug.Log("");
        Debug.Log($"✅ Check-ins ({currentStats.weeklyCheckIns.Count} dias): {string.Join(", ", currentStats.weeklyCheckIns)}");
        Debug.Log("═══════════════════════════════════════");
        
        Repaint(); // Força repaint da janela para mostrar dados
    }
    
    private void RecordTestWorkout()
    {
        Debug.Log($"[ProfileStatsDebugger] Registrando treino de teste: {testCalories} kcal, {testTime}s, {testDistance}m");
        PlayerProfileStatsStore.RecordWorkout(testUserId, testCalories, testTime, testDistance);
        Debug.Log("[ProfileStatsDebugger] Treino registrado! Atualizando visualização...");
        
        // Auto-refresh após registrar treino
        LoadAndDisplayStats();
    }
    
    private void AddTestDistance()
    {
        if (Application.isPlaying && DistanceTracker.Instance != null)
        {
            // Em PlayMode, usar a instância
            DistanceTracker.Instance.AddDistance(testDistance);
            Debug.Log($"[ProfileStatsDebugger] {testDistance}m adicionados ao DistanceTracker");
        }
        else
        {
            // No Editor, simular adicionando direto no PlayerPrefs
            float currentWeekly = PlayerPrefs.GetFloat("weekly_distance", 0f);
            float currentLifetime = PlayerPrefs.GetFloat("lifetime_distance", 0f);
            
            PlayerPrefs.SetFloat("weekly_distance", currentWeekly + testDistance);
            PlayerPrefs.SetFloat("lifetime_distance", currentLifetime + testDistance);
            PlayerPrefs.Save();
            
            Debug.Log($"[ProfileStatsDebugger] {testDistance}m adicionados ao DistanceTracker (simulado no cache)");
            Debug.Log($"[ProfileStatsDebugger]   Semanal: {currentWeekly}m → {currentWeekly + testDistance}m");
            Debug.Log($"[ProfileStatsDebugger]   Total: {currentLifetime}m → {currentLifetime + testDistance}m");
        }
        
        // Auto-refresh para mostrar nova distância
        LoadAndDisplayStats();
    }
    
    private void ClearStats()
    {
        PlayerProfileStatsStore.Clear(testUserId);
        Debug.Log($"[ProfileStatsDebugger] Stats de '{testUserId}' foram limpos!");
        
        // Limpar visualização
        statsLoaded = false;
        currentStats = null;
        Repaint();
    }
    
    private void SimulateDayChange()
    {
        var stats = PlayerProfileStatsStore.Load(testUserId);
        var yesterday = DateTime.Now.AddDays(-1).Date;
        
        stats.todayDateIso = yesterday.ToString("yyyy-MM-dd");
        stats.todayCalories = 100;
        stats.todayTimeSeconds = 300f;
        stats.lastWorkoutDateIso = yesterday.ToString("yyyy-MM-dd");
        
        PlayerProfileStatsStore.Save(testUserId, stats, false);
        
        Debug.Log("[ProfileStatsDebugger] Simulado: último treino foi ONTEM");
        Debug.Log("[ProfileStatsDebugger] Próximo RecordWorkout vai incrementar streak e resetar totais do dia!");
        
        LoadAndDisplayStats();
    }
    
    private void SimulateWeekChange()
    {
        var stats = PlayerProfileStatsStore.Load(testUserId);
        var lastWeek = DateTime.Now.AddDays(-8).Date;
        var lastWeekStart = GetMonday(lastWeek);
        
        stats.weekStartDateIso = lastWeekStart.ToString("yyyy-MM-dd");
        stats.weekCalories = 500;
        stats.weekTimeSeconds = 1200f;
        
        PlayerProfileStatsStore.Save(testUserId, stats, false);
        
        Debug.Log("[ProfileStatsDebugger] Simulado: última semana foi há 8 dias");
        Debug.Log("[ProfileStatsDebugger] Próximo RecordWorkout vai resetar totais da semana!");
        
        LoadAndDisplayStats();
    }
    
    private void SimulateStreakBreak()
    {
        var stats = PlayerProfileStatsStore.Load(testUserId);
        var threeDaysAgo = DateTime.Now.AddDays(-3).Date;
        
        stats.currentDailyStreak = 5;
        stats.bestDailyStreak = 7;
        stats.lastWorkoutDateIso = threeDaysAgo.ToString("yyyy-MM-dd");
        
        PlayerProfileStatsStore.Save(testUserId, stats, false);
        
        Debug.Log("[ProfileStatsDebugger] Simulado: última atividade foi há 3 dias (streak = 5)");
        Debug.Log("[ProfileStatsDebugger] Próximo RecordWorkout vai QUEBRAR o streak (resetar para 1)!");
        
        LoadAndDisplayStats();
    }
    
    private void SimulateWeekLongStreak()
    {
        Debug.Log("[ProfileStatsDebugger] Simulando 7 dias consecutivos de treino...");
        
        PlayerProfileStatsStore.Clear(testUserId);
        
        for (int i = 6; i >= 0; i--)
        {
            var date = DateTime.Now.AddDays(-i).Date;
            var stats = PlayerProfileStatsStore.Load(testUserId);
            
            // Configurar data manualmente
            stats.todayDateIso = date.ToString("yyyy-MM-dd");
            stats.lastWorkoutDateIso = i < 6 ? DateTime.Now.AddDays(-i - 1).ToString("yyyy-MM-dd") : "";
            
            // Adicionar check-in
            if (!stats.weeklyCheckIns.Contains(date.ToString("yyyy-MM-dd")))
                stats.weeklyCheckIns.Add(date.ToString("yyyy-MM-dd"));
            
            // Atualizar streak
            if (i == 6)
                stats.currentDailyStreak = 1;
            else
                stats.currentDailyStreak++;
            
            stats.bestDailyStreak = Mathf.Max(stats.bestDailyStreak, stats.currentDailyStreak);
            
            // Acumular calorias
            stats.todayCalories = 50;
            stats.weekCalories += 50;
            
            PlayerProfileStatsStore.Save(testUserId, stats, false);
        }
        
        Debug.Log("[ProfileStatsDebugger] ✅ Simulação completa! Streak de 7 dias criado.");
        
        LoadAndDisplayStats();
    }
}

