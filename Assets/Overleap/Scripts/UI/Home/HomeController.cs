using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Controller principal da tela Home.
/// Gerencia carregamento de dados do perfil e navegação.
/// </summary>
public class HomeController : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private WeeklyCheckInDisplay weeklyCheckInDisplay;
    [SerializeField] private StreakPanel streakPanel;
    [SerializeField] private AthleteProgressBar progressBar;
    [SerializeField] private WelcomeMessage welcomeMessage;
    [SerializeField] private AvatarThumbnailView avatarThumbnail;
    
    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnEnable = true;
    
    private PlayerProfileStats stats;
    
    void OnEnable()
    {
        if (autoRefreshOnEnable)
            LoadAndBind();
    }
    
    private void LoadAndBind()
    {
        var userId = ResolveUserId();
        stats = PlayerProfileStatsStore.Load(userId);
        PlayerProfileStatsStore.EnsureDayReset(stats, DateTime.Now);
        PlayerProfileStatsStore.EnsureWeekReset(stats, DateTime.Now);
        
        UpdateAvatar();
        UpdateStreaks();
        UpdateProgress();
        
        // Configurar check-in como não clicável (modo semanal)
        if (weeklyCheckInDisplay != null)
        {
            var weekStart = GetWeekStart(DateTime.Now.Date);
            weeklyCheckInDisplay.ConfigureWeek(stats, DateTime.Now.Date, false, -1);
        }
    }
    
    private void UpdateAvatar()
    {
        if (avatarThumbnail == null)
            return;
        
        var gm = GameManager.Instance;
        var sprite = gm?.GetCurrentAvatarSprite();
        var displayName = gm?.DisplayName ?? "ATLETA";
        
        // Ao clicar no avatar, navegar para o perfil completo
        avatarThumbnail.Configure(sprite, displayName, NavigateToProfile);
    }
    
    private void UpdateStreaks()
    {
        if (streakPanel == null || stats == null)
            return;
        
        streakPanel.SetCombo(new StreakPanel.ComboSummary
        {
            CurrentDaily = stats.currentDailyStreak,
            CurrentWeekly = stats.currentWeeklyStreak
        });
        
        streakPanel.SetRemainingDays(PlayerProfileStatsStore.GetRemainingDaysToBeatRecord(stats));
    }
    
    private void UpdateProgress()
    {
        if (progressBar == null || stats == null)
            return;
        
        bool hasDailyRecord = PlayerProfileStatsStore.HasDailyRecord(stats);
        
        if (hasDailyRecord)
        {
            int currentMeters = Mathf.Max(0, stats.todayMeters);
            var remainingMeters = Mathf.Max(0, stats.bestDailyMeters - currentMeters);
            var targetMeters = Mathf.Max(stats.bestDailyMeters, currentMeters);
            bool surpassed = remainingMeters <= 0 && stats.bestDailyMeters > 0;
            progressBar.SetProgress(AthleteProgressBar.ProgressContext.Daily(currentMeters, targetMeters, remainingMeters, stats.bestDailyMeters, surpassed));
        }
        else
        {
            progressBar.SetProgress(AthleteProgressBar.ProgressContext.DailyNoRecord());
        }
    }
    
    private void NavigateToProfile()
    {
        SceneTransitionManager.LoadScene("7.ProfileScene");
    }
    
    private string ResolveUserId()
    {
        var entity = PlayFabAuthManager.Instance?.CurrentEntityId;
        if (!string.IsNullOrEmpty(entity))
            return entity;
        
        var gm = GameManager.Instance;
        if (gm != null && !string.IsNullOrEmpty(gm.PhoneE164))
            return gm.PhoneE164;
        
        return "localUser";
    }
    
    private static DateTime GetWeekStart(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff).Date;
    }
}


