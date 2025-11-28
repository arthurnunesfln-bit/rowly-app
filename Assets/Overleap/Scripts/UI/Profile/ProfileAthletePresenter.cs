using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Orquestra o perfil do atleta, conectando dados e componentes de UI.
/// </summary>
public class ProfileAthletePresenter : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private WeeklyCheckInDisplay weeklyCheckInDisplay;
    [SerializeField] private DailyPerformancePanel performancePanel;
    [SerializeField] private AthleteProgressBar progressBar;
    [SerializeField] private StreakPanel streakPanel;
    [SerializeField] private AvatarThumbnailView avatarThumbnail;
    [SerializeField] private TMP_Text footerReminderText;
    
    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnEnable = true;
    
    private PlayerProfileStats stats;
    private DateTime selectedDate;
    private bool isWeeklyView;
    
    void OnEnable()
    {
        SubscribeEvents();
        
        if (autoRefreshOnEnable)
            LoadAndBind();
    }
    
    void OnDisable()
    {
        UnsubscribeEvents();
    }
    
    private void SubscribeEvents()
    {
        if (weeklyCheckInDisplay != null)
            weeklyCheckInDisplay.DaySelected += OnDaySelected;
        
        if (performancePanel != null)
            performancePanel.OnViewChanged += OnPerformanceViewChanged;
    }
    
    private void UnsubscribeEvents()
    {
        if (weeklyCheckInDisplay != null)
            weeklyCheckInDisplay.DaySelected -= OnDaySelected;
        
        if (performancePanel != null)
            performancePanel.OnViewChanged -= OnPerformanceViewChanged;
    }
    
    private void LoadAndBind()
    {
        var userId = ResolveUserId();
        stats = PlayerProfileStatsStore.Load(userId);
        PlayerProfileStatsStore.EnsureDayReset(stats, DateTime.Now);
        PlayerProfileStatsStore.EnsureWeekReset(stats, DateTime.Now);
        
        selectedDate = DateTime.Now.Date;
        isWeeklyView = false;
        
        UpdateAvatar();
        UpdateStreaks();
        UpdateFooter();
        
        BindWeekUI();
        performancePanel?.SetView(DailyPerformancePanel.PerformanceView.Day);
        ApplyDailySelection(selectedDate);
    }
    
    private void UpdateAvatar()
    {
        if (avatarThumbnail == null)
            return;
        
        var gm = GameManager.Instance;
        var sprite = gm?.GetCurrentAvatarSprite();
        var displayName = gm?.DisplayName ?? "ATLETA";
        
        avatarThumbnail.Configure(sprite, displayName, NavigateToAvatarSelection);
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
    
    private void UpdateFooter()
    {
        if (footerReminderText == null || stats == null)
            return;
        
        if (stats.bestDailyStreak <= 1)
        {
            footerReminderText.SetText("A cada dia treinado você aumentará o seu combo recorde!");
            return;
        }
        
        var remainingDays = PlayerProfileStatsStore.GetRemainingDaysToBeatRecord(stats);
        if (remainingDays > 0)
            footerReminderText.SetText($"Faltam {remainingDays} dias de treino para bater seu recorde.");
        else
            footerReminderText.SetText("Você já bateu seu recorde diário!");
    }
    
    private void BindWeekUI()
    {
        if (weeklyCheckInDisplay == null || stats == null)
            return;
        
        var weekStart = GetWeekStart(selectedDate);
        int index = Mathf.Clamp((int)(selectedDate - weekStart).TotalDays, 0, 6);
        weeklyCheckInDisplay.ConfigureWeek(stats, selectedDate, true, index);
    }
    
    private void OnDaySelected(int index, DateTime date)
    {
        selectedDate = date.Date;
        ApplyDailySelection(selectedDate);
    }
    
    private void OnPerformanceViewChanged(DailyPerformancePanel.PerformanceView view)
    {
        bool requestWeekly = view == DailyPerformancePanel.PerformanceView.Week;
        if (isWeeklyView == requestWeekly)
            return;
        
        isWeeklyView = requestWeekly;
        UpdatePerformanceView();
    }
    
    private void UpdatePerformanceView()
    {
        if (weeklyCheckInDisplay != null)
            weeklyCheckInDisplay.SetDailyView(!isWeeklyView, isWeeklyView ? -1 : GetDayIndex(selectedDate));
        
        if (isWeeklyView)
            ApplyWeeklySelection();
        else
            ApplyDailySelection(selectedDate);
    }
    
    private void ApplyDailySelection(DateTime date)
    {
        if (stats == null || performancePanel == null || progressBar == null)
            return;
        
        var snapshot = PlayerProfileStatsStore.GetSnapshotForDate(stats, date);
        bool hasDailyRecord = PlayerProfileStatsStore.HasDailyRecord(stats);
        
        performancePanel.ShowDaily(snapshot);
        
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
        
        if (!isWeeklyView && weeklyCheckInDisplay != null)
            weeklyCheckInDisplay.SetDailyView(true, GetDayIndex(date));
    }
    
    private void ApplyWeeklySelection()
    {
        if (stats == null || performancePanel == null || progressBar == null)
            return;
        
        bool hasWeeklyRecord = PlayerProfileStatsStore.HasWeeklyRecord(stats);
        
        performancePanel.ShowWeekly(new DailyPerformancePanel.WeeklySummary
        {
            Calories = stats.weekCalories,
            Meters = stats.weekMeters,
            Seconds = stats.weekTimeSeconds
        });
        
        if (hasWeeklyRecord)
        {
            var remainingMeters = Mathf.Max(0, stats.bestWeeklyMeters - stats.weekMeters);
            var targetMeters = Mathf.Max(stats.bestWeeklyMeters, stats.weekMeters);
            bool surpassed = remainingMeters <= 0 && stats.bestWeeklyMeters > 0;
            progressBar.SetProgress(AthleteProgressBar.ProgressContext.Weekly(stats.weekMeters, targetMeters, remainingMeters, stats.bestWeeklyMeters, surpassed));
        }
        else
        {
            progressBar.SetProgress(AthleteProgressBar.ProgressContext.WeeklyNoRecord());
        }
        
        if (weeklyCheckInDisplay != null)
            weeklyCheckInDisplay.SetDailyView(false, -1);
    }
    
    private void NavigateToAvatarSelection()
    {
        // Marcar que o acesso é do perfil (editar avatar)
        GameManager.Instance.avatarFromProfile = true;
        SceneTransitionManager.LoadScene("3.AvatarSelectionScene");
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
    
    private int GetDayIndex(DateTime date)
    {
        var weekStart = GetWeekStart(date);
        return Mathf.Clamp((int)(date - weekStart).TotalDays, 0, 6);
    }
}

