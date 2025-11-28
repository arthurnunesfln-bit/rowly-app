using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Exibe o thumbnail do avatar atual e delega clique para seleção.
/// </summary>
public class AvatarThumbnailView : MonoBehaviour
{
    [SerializeField] private Button selectButton;
    [SerializeField] private Image avatarImage;
    [SerializeField] private TMP_Text avatarName;
    
    private Action onAvatarClicked;
    
    void Awake()
    {
        if (selectButton == null)
            selectButton = GetComponent<Button>();
        
        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(HandleClick);
            selectButton.onClick.AddListener(HandleClick);
        }
        else
        {
            Debug.LogWarning("[AvatarThumbnailView] selectButton não configurado");
        }
    }
    
    void OnDestroy()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(HandleClick);
    }
    
    public void Configure(Sprite sprite, string displayName, Action onClick)
    {
        if (avatarImage != null)
            avatarImage.sprite = sprite;
        
        if (avatarName != null)
            avatarName.SetText(displayName ?? string.Empty);
        
        onAvatarClicked = onClick;
    }
    
    private void HandleClick()
    {
        onAvatarClicked?.Invoke();
    }
}






