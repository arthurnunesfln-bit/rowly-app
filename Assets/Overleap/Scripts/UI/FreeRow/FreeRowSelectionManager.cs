using UnityEngine;

/// <summary>
/// Gerencia a seleção de modos de treino livre.
/// Similar ao ChallengeSelectionManager mas para modos livres.
/// </summary>
public class FreeRowSelectionManager : MonoBehaviour
{
    [Header("Slots")]
    [SerializeField] private FreeRowCard[] cards;
    
    [Header("Settings")]
    [SerializeField] private FreeRowMode defaultMode = FreeRowMode.Total;
    
    private FreeRowCard selectedCard;
    
    void Start()
    {
        // Inicializar todos os cards
        foreach (var card in cards)
        {
            if (card != null)
            {
                card.Init(this);
            }
        }
        
        // Selecionar o card padrão (Livre Total)
        SelectCard(defaultMode);
    }
    
    public void SelectCard(FreeRowMode mode)
    {
        FreeRowCard targetCard = null;
        
        foreach (var card in cards)
        {
            if (card != null && card.mode == mode)
            {
                targetCard = card;
                break;
            }
        }
        
        if (targetCard == null || !targetCard.IsEnabled)
        {
            Debug.LogWarning($"[FreeRowSelectionManager] Card {mode} não encontrado ou desabilitado");
            return;
        }
        
        if (selectedCard == targetCard)
            return;
        
        // Deselecionar card anterior
        if (selectedCard != null)
        {
            selectedCard.SetSelected(false);
        }
        
        // Selecionar novo card
        targetCard.SetSelected(true);
        selectedCard = targetCard;
        
        OnCardSelected(mode);
    }
    
    protected virtual void OnCardSelected(FreeRowMode mode)
    {
        // Apenas o modo Total está ativo por enquanto
        if (mode == FreeRowMode.Total)
        {
            GameManager.Instance.SetChallenge(ChallengeId.Livre);
            SceneTransitionManager.LoadScene("5.GameScene");
        }
    }
}

/// <summary>
/// Enum para identificar os modos de treino livre.
/// </summary>
public enum FreeRowMode
{
    Total,  // Livre Total (ativo)
    Meta,   // Livre Meta (desativado - futuro)
    Ritmo   // Livre Ritmo (desativado - futuro)
}


