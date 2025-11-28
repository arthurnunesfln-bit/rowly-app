using UnityEngine;
using UnityEngine.UI;

public class RankingArrowsNav : MonoBehaviour
{
    [SerializeField] private RankingUIController rankingController;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [Header("Ordem das Tabs")]
    [SerializeField] private RankingType[] rankingTabs = 
    { 
        RankingType.Challenge100m, 
        RankingType.Challenge250m, 
        RankingType.Challenge500m,
        RankingType.FreeRun
        // Weekly e Lifetime desabilitados temporariamente
    };

    int activeIndex = 0;

    void Start()
    {
        // Iniciar na tab atual do GameManager (se for desafio fixo)
        if (GameManager.Instance != null && !GameManager.Instance.IsFreeRun)
        {
            int challengeDistance = GameManager.Instance.ChallengeDistance;
            RankingType targetType = (RankingType)challengeDistance;
            
            int idx = System.Array.IndexOf(rankingTabs, targetType);
            activeIndex = idx >= 0 ? idx : 0;
        }
        else
        {
            // Se veio do modo livre, mostrar tab LIVRE
            int idx = System.Array.IndexOf(rankingTabs, RankingType.FreeRun);
            activeIndex = idx >= 0 ? idx : 0;
        }

        Apply();
    }

    public void OnLeft()
    {
        if (activeIndex > 0) { activeIndex--; Apply(); }
    }

    public void OnRight()
    {
        if (activeIndex < rankingTabs.Length - 1) 
        { 
            activeIndex++; 
            Apply(); 
        }
    }

    void Apply()
    {
        RankingType currentType = rankingTabs[activeIndex];
        int challengeMeters = (int)currentType;
        
        string localUserId = GameManager.Instance?.PhoneE164 ?? "";
        
        rankingController.ShowForChallenge(challengeMeters, localUserId);

        if (leftButton) 
            leftButton.interactable = (activeIndex > 0);
        
        if (rightButton) 
            rightButton.interactable = (activeIndex < rankingTabs.Length - 1);
    }
}