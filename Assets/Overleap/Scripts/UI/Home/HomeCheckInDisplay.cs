using UnityEngine;

/// <summary>
/// Wrapper para WeeklyCheckInDisplay na Home.
/// Garante que os botões de check-in não sejam clicáveis (apenas visual).
/// </summary>
public class HomeCheckInDisplay : MonoBehaviour
{
    [SerializeField] private WeeklyCheckInDisplay weeklyDisplay;
    
    void OnEnable()
    {
        if (weeklyDisplay != null)
        {
            weeklyDisplay.RefreshCheckIns();
            // Desabilitar interação dos botões após um frame (para garantir que foram criados)
            StartCoroutine(DisableButtonsAfterFrame());
        }
    }
    
    private System.Collections.IEnumerator DisableButtonsAfterFrame()
    {
        yield return null; // Aguardar um frame para garantir que os botões foram criados
        
        var buttons = weeklyDisplay.GetComponentsInChildren<DailyCheckInButton>();
        foreach (var btn in buttons)
        {
            if (btn != null)
            {
                btn.SetInteractable(false);
            }
        }
    }
}


