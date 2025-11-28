using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Componente individual de check-in diário.
/// Troca o sprite entre marcado/desmarcado de acordo com o status do dia.
/// </summary>
public class CheckInBox : MonoBehaviour
{
    [Header("Check Sprites")]
    [SerializeField] private Sprite spriteUnmarked;
    [SerializeField] private Sprite spriteMarked;
    [SerializeField] private Image checkImage;
    
    [Header("Background")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite backgroundActiveSprite;
    [SerializeField] private Sprite backgroundInactiveSprite;
    
    private bool currentHasWorkout;
    private bool currentSelected;
    
    void Awake()
    {
        ValidateImages();
    }
    
    void OnEnable()
    {
        ValidateImages();
    }
    
    void OnValidate()
    {
        ValidateImages();
    }
    
    private void ValidateImages()
    {
        if (checkImage == null)
            checkImage = GetComponent<Image>();
        
    }
    
    /// <summary>
    /// Atualiza o estado visual do box.
    /// </summary>
    public void SetState(bool marked, bool selected)
    {
        currentHasWorkout = marked;
        currentSelected = selected;
        ApplyState();
    }
    
    private void ApplyState()
    {
        UpdateBackground();
        UpdateCheckIcon();
    }
    
    public void Refresh()
    {
        ApplyState();
    }
    
    private void UpdateBackground()
    {
        if (backgroundImage == null)
            return;
        
        var targetSprite = currentSelected ? backgroundActiveSprite : backgroundInactiveSprite;
        if (targetSprite != null)
            backgroundImage.sprite = targetSprite;
    }
    
    private void UpdateCheckIcon()
    {
        if (checkImage == null)
            return;
        
        checkImage.sprite = currentHasWorkout ? spriteMarked : spriteUnmarked;
        checkImage.enabled = (currentHasWorkout && spriteMarked != null) || (!currentHasWorkout && spriteUnmarked != null);
    }
    
}

