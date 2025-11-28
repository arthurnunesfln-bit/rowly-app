using System;
using UnityEngine;

/// <summary>
/// Controller principal do display de check-in semanal.
/// Gerencia os 7 boxes (segunda a domingo) e atualiza com dados do PlayerProfileStatsStore.
/// </summary>
public class WeeklyCheckInDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DailyCheckInButton[] dayButtons = new DailyCheckInButton[7];
    
    [Header("Settings")]
    [SerializeField] private bool autoRefreshOnEnable = true;
    
    public event Action<int, DateTime> DaySelected;
    
    private bool isDailyView = true;
    private int selectedIndex = -1;
    private PlayerProfileStats cachedStats;
    private DateTime cachedReferenceDate;
    
    private void OnEnable()
    {
        if (autoRefreshOnEnable)
        {
            RefreshCheckIns();
        }
    }
    
    /// <summary>
    /// Atualiza o display de check-ins com base nos dados salvos.
    /// </summary>
    public void RefreshCheckIns()
    {
        // Obter EntityId do PlayFabAuthManager (Progression API)
        var userId = PlayFabAuthManager.Instance?.CurrentEntityId;
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[WeeklyCheckInDisplay] EntityId não disponível - não é possível carregar check-ins");
            Debug.LogWarning("[WeeklyCheckInDisplay] Certifique-se de que PlayFabAuthManager está logado");
            return; // Não continuar sem EntityId válido
        }
        
        // Carregar dados do cache local
        var stats = PlayerProfileStatsStore.Load(userId);
        
        cachedStats = stats;
        cachedReferenceDate = DateTime.Now.Date;
        
        ConfigureWeek(stats, cachedReferenceDate, isDailyView, selectedIndex);
    }
    
    public void ConfigureWeek(PlayerProfileStats stats, DateTime referenceDate, bool dailyView, int newSelectedIndex)
    {
        // Validar botões
        if (dayButtons == null || dayButtons.Length != 7)
        {
            Debug.LogError("[WeeklyCheckInDisplay] É necessário configurar exatamente 7 DailyCheckInButton no inspector!");
            return;
        }
        
        cachedStats = stats;
        cachedReferenceDate = referenceDate.Date;
        isDailyView = dailyView;
        selectedIndex = dailyView ? Mathf.Clamp(newSelectedIndex, -1, dayButtons.Length - 1) : -1;
        
        var weekStart = GetWeekStart(cachedReferenceDate);
        
        Debug.Log($"[WeeklyCheckInDisplay] Atualizando check-ins para semana de {weekStart:yyyy-MM-dd}");
        
        for (int i = 0; i < dayButtons.Length; i++)
        {
            var button = dayButtons[i];
            if (button == null)
            {
                Debug.LogWarning($"[WeeklyCheckInDisplay] dayButtons[{i}] está null!");
                continue;
            }
            
            var dayDate = weekStart.AddDays(i);
            var dayIso = dayDate.ToString("yyyy-MM-dd");
            bool hasWorkout = stats.weeklyCheckIns.Contains(dayIso);
            
            var model = new DailyCheckInButton.DailyCheckInModel
            {
                Index = i,
                Date = dayDate,
                HasWorkout = hasWorkout,
                IsSelected = dailyView && i == selectedIndex,
                IsInteractable = dailyView
            };
            
            button.Configure(model, HandleDaySelected);
            
            Debug.Log($"[WeeklyCheckInDisplay] Dia {i} ({dayIso}): {(hasWorkout ? "marcado" : "desmarcado")} | Selecionado: {model.IsSelected}");
        }
        
        if (!dailyView)
        {
            // Seleciona visualmente todos os botões
            for (int i = 0; i < dayButtons.Length; i++)
            {
                if (dayButtons[i] != null)
                {
                    dayButtons[i].SetSelected(true);
                    dayButtons[i].SetInteractable(false);
                }
            }
        }
    }
    
    public void SetDailyView(bool dailyView, int newSelectedIndex)
    {
        isDailyView = dailyView;
        selectedIndex = dailyView ? newSelectedIndex : -1;
        
        if (cachedStats != null)
        {
            ConfigureWeek(cachedStats, cachedReferenceDate, isDailyView, selectedIndex);
        }
    }
    
    /// <summary>
    /// Calcula a segunda-feira da semana para uma data.
    /// </summary>
    private DateTime GetWeekStart(DateTime date)
    {
        // Calcular quantos dias desde segunda-feira
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        
        // Voltar para a segunda-feira
        return date.AddDays(-diff).Date;
    }
    
    private void HandleDaySelected(DailyCheckInButton.DailyCheckInModel model)
    {
        if (!isDailyView)
            return;
        
        SelectDay(model.Index);
        DaySelected?.Invoke(model.Index, model.Date);
    }
    
    private void SelectDay(int index)
    {
        selectedIndex = Mathf.Clamp(index, -1, dayButtons.Length - 1);
        
        for (int i = 0; i < dayButtons.Length; i++)
        {
            var button = dayButtons[i];
            if (button == null) continue;
            
            var selected = i == selectedIndex && selectedIndex >= 0;
                button.SetInteractable(isDailyView);
                button.SetSelected(isDailyView ? selected : true);
        }
    }
    
}

