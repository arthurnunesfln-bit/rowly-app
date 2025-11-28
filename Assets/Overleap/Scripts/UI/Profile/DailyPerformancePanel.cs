using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Exibe performance (calorias, metros, segundos) com navegação entre Dia/Semana.
/// </summary>
public class DailyPerformancePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text caloriesText;
    [SerializeField] private TMP_Text metersText;
    [SerializeField] private TMP_Text secondsText;
    [SerializeField] private Button tabDailyButton;
    [SerializeField] private Button tabWeeklyButton;
    [SerializeField] private Image tabDailyImage;
    [SerializeField] private Image tabWeeklyImage;
    [SerializeField] private Sprite tabActiveSprite;
    [SerializeField] private Sprite tabInactiveSprite;
    [SerializeField] private Color activeTextColor = Color.white;
    [SerializeField] private Color inactiveTextColor = new Color(1f, 1f, 1f, 0.5f);
    
    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnEnable = true;
    
    // Enum para tipo de visualização
    public enum PerformanceView
    {
        Day,
        Week
    }
    
    private PerformanceView currentView = PerformanceView.Day;
    public event Action<PerformanceView> OnViewChanged;
    
    private void OnValidate()
    {
        if (tabDailyButton == null || tabWeeklyButton == null)
        {
            Debug.LogWarning("[DailyPerformancePanel] Tabs não configuradas");
        }
    }
    
    void Awake()
    {
        SetupButton(tabDailyButton, () => SetView(PerformanceView.Day));
        SetupButton(tabWeeklyButton, () => SetView(PerformanceView.Week));
    }
    
    void OnEnable()
    {
        SetupButton(tabDailyButton, () => SetView(PerformanceView.Day));
        SetupButton(tabWeeklyButton, () => SetView(PerformanceView.Week));
        UpdateTabSelection();
        
        if (autoRefreshOnEnable)
            RefreshDisplay();
    }
    
    void OnDisable()
    {
        RemoveButtonListener(tabDailyButton);
        RemoveButtonListener(tabWeeklyButton);
    }
    
    /// <summary>
    /// Atualiza o display com base na visualização atual.
    /// </summary>
    public void RefreshDisplay()
    {
        // Obter EntityId
        var userId = PlayFabAuthManager.Instance?.CurrentEntityId;
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[DailyPerformancePanel] EntityId não disponível");
            SetValues(0, 0, "0s");
            return;
        }
        
        // Carregar stats
        var stats = PlayerProfileStatsStore.Load(userId);
        
        // Debug: mostrar dados brutos carregados
        Debug.Log($"[DailyPerformancePanel] Dados brutos carregados:");
        Debug.Log($"  Today: {stats.todayCalories} kcal, {stats.todayMeters}m, {stats.todayTimeSeconds:F0}s");
        Debug.Log($"  Week: {stats.weekCalories} kcal, {stats.weekMeters}m, {stats.weekTimeSeconds:F0}s");
        
        // Atualizar UI com base na visualização
        switch (currentView)
        {
            case PerformanceView.Day:
                ShowDaily(PlayerProfileStatsStore.GetSnapshotForDate(stats, DateTime.Now.Date));
                break;
                
            case PerformanceView.Week:
                ShowWeekly(new WeeklySummary
                {
                    Calories = stats.weekCalories,
                    Meters = stats.weekMeters,
                    Seconds = stats.weekTimeSeconds
                });
                break;
        }
        
        Debug.Log($"[DailyPerformancePanel] Exibindo: {currentView} (Calorias: {caloriesText.text}, Metros: {metersText.text}, Segundos: {secondsText.text})");
    }
    
    /// <summary>
    /// Define os valores numéricos no painel.
    /// </summary>
    private void SetValues(int calories, int meters, string seconds)
    {
        if (caloriesText != null)
            caloriesText.SetText(calories.ToString());
        
        if (metersText != null)
            metersText.SetText(meters.ToString());
        
        if (secondsText != null)
            secondsText.SetText(seconds);
    }
    
    /// <summary>
    /// Define a visualização ativa e dispara evento de mudança.
    /// </summary>
    public void SetView(PerformanceView view)
    {
        if (currentView == view)
            return;
        
        currentView = view;
        UpdateTabSelection();
        OnViewChanged?.Invoke(currentView);
    }
    
    public void ShowDaily(DailyWorkoutSnapshot snapshot)
    {
        SetValues(
            snapshot.calories,
            snapshot.meters,
            FormatSeconds(snapshot.seconds));
    }
    
    public void ShowWeekly(WeeklySummary summary)
    {
        SetValues(
            summary.Calories,
            summary.Meters,
            FormatSeconds(summary.Seconds));
    }
    
    private void UpdateTabSelection()
    {
        SetTabVisual(tabDailyButton, tabDailyImage, currentView == PerformanceView.Day);
        SetTabVisual(tabWeeklyButton, tabWeeklyImage, currentView == PerformanceView.Week);
    }
    
    private void SetupButton(Button button, Action action)
    {
        if (button == null || action == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action());
    }
    
    private void RemoveButtonListener(Button button)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
    }
    
    private void SetTabVisual(Button button, Image buttonImage, bool active)
    {
        if (button != null)
            button.interactable = !active;
        
        if (buttonImage != null)
            buttonImage.sprite = active ? tabActiveSprite : tabInactiveSprite;
        
        if (button != null)
        {
            var text = button.GetComponentInChildren<TMP_Text>();
            if (text != null)
                text.color = active ? activeTextColor : inactiveTextColor;
        }
    }
    
    private string FormatSeconds(float seconds)
    {
        if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            return "00:00";
        
        if (seconds < 60f)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"00:{s:00}";
        }
        
        if (seconds < 3600f)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            int s = Mathf.FloorToInt(seconds % 60f);
            return $"{minutes:00}:{s:00}";
        }
        
        int hours = Mathf.FloorToInt(seconds / 3600f);
        int remainingSeconds = Mathf.FloorToInt(seconds % 3600f);
        int minutesPart = remainingSeconds / 60;
        int secondsPart = remainingSeconds % 60;
        return $"{hours:00}:{minutesPart:00}:{secondsPart:00}";
    }
    
    [Serializable]
    public struct WeeklySummary
    {
        public int Calories;
        public int Meters;
        public float Seconds;
    }
}

