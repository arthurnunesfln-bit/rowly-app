using TMPro;
using UnityEngine;

/// <summary>
/// Exibe o painel de Streak com dias e semanas consecutivos.
/// Formato: "4 DIAS" | "3 SEMANAS"
/// </summary>
public class StreakPanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text daysText;
    [SerializeField] private TMP_Text weeksText;
    [SerializeField] private TMP_Text remainingText;
    [SerializeField] private TMP_Text daysLabelText;
    [SerializeField] private TMP_Text weeksLabelText;
    
    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnEnable = true;
    [SerializeField] private string daysFormat = "{0}";
    [SerializeField] private string weeksFormat = "{0}";
    
    void OnEnable()
    {
        if (autoRefreshOnEnable)
        {
            RefreshStreak();
        }
    }
    
    /// <summary>
    /// Atualiza o painel com os dados de streak atuais.
    /// </summary>
    public void RefreshStreak()
    {
        // Obter EntityId do PlayFabAuthManager
        var userId = PlayFabAuthManager.Instance?.CurrentEntityId;
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[StreakPanel] EntityId não disponível - exibindo zeros");
            SetStreak(0, 0);
            return;
        }
        
        // Carregar stats do cache local
        var stats = PlayerProfileStatsStore.Load(userId);
        
        // Atualizar UI
        SetCombo(new ComboSummary
        {
            CurrentDaily = stats.currentDailyStreak,
            CurrentWeekly = stats.currentWeeklyStreak
        });
        
        Debug.Log($"[StreakPanel] Atualizado: {stats.currentDailyStreak} dias, {stats.currentWeeklyStreak} semanas");
    }
    
    /// <summary>
    /// Define os valores de streak no painel.
    /// </summary>
    public void SetStreak(int days, int weeks)
    {
        SetCombo(new ComboSummary
        {
            CurrentDaily = days,
            CurrentWeekly = weeks
        });
    }
    
    public void SetCombo(ComboSummary summary)
    {
        if (daysText != null)
            daysText.SetText(string.Format(daysFormat, summary.CurrentDaily));

        if (weeksText != null)
            weeksText.SetText(string.Format(weeksFormat, summary.CurrentWeekly));

        if (daysLabelText != null)
            daysLabelText.SetText(summary.CurrentDaily == 1 ? "DIA" : "DIAS");

        if (weeksLabelText != null)
            weeksLabelText.SetText(summary.CurrentWeekly == 1 ? "SEMANA" : "SEMANAS");
    }
    
    public void SetRemainingDays(int days)
    {
        if (remainingText == null)
            return;
        
        remainingText.SetText(days > 0 ? $"{days} dias" : "A cada dia de treino você aumenta o seu combo.");
    }
    
    public struct ComboSummary
    {
        public int CurrentDaily;
        public int CurrentWeekly;
    }
}


