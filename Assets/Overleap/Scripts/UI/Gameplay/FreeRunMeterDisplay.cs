using UnityEngine;

/// <summary>
/// Gerencia a exibição dos containers de medição baseado no modo de jogo
/// Segue o mesmo padrão do sistema de kcal existente
/// </summary>
public class FreeRunMeterDisplay : MonoBehaviour
{
    void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[FreeRunMeterDisplay] GameManager não encontrado!");
            return;
        }
        
        UpdateDisplay();
    }
    
    private void UpdateDisplay()
    {
        bool isFreeRun = GameManager.Instance.IsFreeRun;
        
        // Ativar/desativar este container baseado no modo
        gameObject.SetActive(isFreeRun); // metros só no modo livre
        
        Debug.Log($"[FreeRunMeterDisplay] Modo livre: {isFreeRun} | Metros: {isFreeRun}");
    }
}
