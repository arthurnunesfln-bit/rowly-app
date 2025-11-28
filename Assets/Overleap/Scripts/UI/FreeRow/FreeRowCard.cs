using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Card individual para modo de treino livre.
/// Estrutura similar ao ChallengeSlot com active/inactive graphics e recordContainer.
/// </summary>
public class FreeRowCard : MonoBehaviour
{
    [Header("Mode")]
    [SerializeField] public FreeRowMode mode;
    [SerializeField] private bool isEnabled = true;
    
    [Header("Visual")]
    [SerializeField] public GameObject inactiveGraphic; // Gráfico inativo
    [SerializeField] public GameObject activeGraphic;    // Gráfico ativo
    
    [Header("Record")]
    [SerializeField] public GameObject recordContainer;  // Container do ChallengeRecordDisplay
    
    private Button button;
    private FreeRowSelectionManager manager;
    private bool isSelected;
    
    public bool IsEnabled => isEnabled;
    
    void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();
    }
    
    public void Init(FreeRowSelectionManager selectionManager)
    {
        manager = selectionManager;
        
        if (button != null)
        {
            button.onClick.RemoveListener(OnClick);
            button.onClick.AddListener(OnClick);
        }
        
        // Configurar estado inicial
        UpdateVisualState();
    }
    
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        
        if (inactiveGraphic != null)
            inactiveGraphic.SetActive(!selected);
        
        if (activeGraphic != null)
            activeGraphic.SetActive(selected);
    }
    
    public void SetEnabled(bool enabled)
    {
        isEnabled = enabled;
        UpdateVisualState();
    }
    
    private void UpdateVisualState()
    {
        // Desabilitar botão quando desabilitado
        if (button != null)
        {
            button.interactable = isEnabled;
        }
    }
    
    private void OnClick()
    {
        if (!isEnabled)
            return;
        
        if (manager != null)
        {
            manager.SelectCard(mode);
        }
    }
    
    void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnClick);
    }
}

